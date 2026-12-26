using System;
using System.Linq;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Text;
using NAudio.Wave;
using NAudio.CoreAudioApi;
using Whisper.net;
public static class LocalModel {
 static readonly object gate=new object();
 public static bool DebugSynthetic;
 static WhisperFactory factory;
 public static void Ready(string model){
  lock(gate) if(factory==null)factory=WhisperFactory.FromPath(model);
 }
 public static string Decode(float[] samples,bool commands){
  lock(gate){
   if(samples.Length<5500 || factory==null)return "";
   float peak=samples.Max(s=>Math.Abs(s));
   if(peak<.012f)return "";
   if(peak<.75f){float gain=Math.Min(5,.78f/peak);for(int i=0;i<samples.Length;i++)samples[i]*=gain;}
   var text=new StringBuilder();
   var b=factory.CreateBuilder().WithLanguage("pt").WithThreads(Math.Min(4,Math.Max(1,Environment.ProcessorCount-1))).WithNoContext().WithTemperature(0).WithTemperatureInc(0).WithProbabilities();
   if(commands)b.WithSingleSegment().WithMaxTokensPerSegment(36).WithPrompt("Jarvis, grave isso. ChatGPT, capture isso. Jarvis, gravar tela. Tirar print. Parar sem enviar. Emergência. Parar gravação.");
   using(var p=b.WithSegmentEventHandler(s=>{if(DebugSynthetic)File.AppendAllText("synthetic-test.txt",s.Text+" "+s.NoSpeechProbability+" "+s.Probability+"\n");if(!commands || (s.NoSpeechProbability<0.60f && s.Probability>=.52f))text.Append(s.Text);}).Build())p.Process(samples);
   return text.ToString().Trim();
  }
 }
}
public sealed class Listener : IDisposable {
 readonly WasapiCapture device;
 readonly bool loop;
 readonly List<float> buffer=new List<float>();
 readonly Queue<float> pre=new Queue<float>();
 int quiet,voiced;
 volatile bool closed;
 int decoding;
 public bool Decoding {get{return Volatile.Read(ref decoding)!=0;}}
 public Action<string> Text;
 public Action<string> Status;
 public Action Failure;
 readonly int n,rate,width;readonly bool fp;
 double position;
 public static MMDevice Selected;
 public static volatile float Level;
 public static volatile bool Mute;
 public Listener(bool output){
  loop=output;
  device=loop?(WasapiCapture)new WasapiLoopbackCapture():Selected==null?new WasapiCapture():new WasapiCapture(Selected);
  var f=device.WaveFormat;n=f.Channels;rate=f.SampleRate;width=f.BitsPerSample/8;fp=f.Encoding==WaveFormatEncoding.IeeeFloat || (f is WaveFormatExtensible && ((WaveFormatExtensible)f).SubFormat.ToString().StartsWith("00000003"));
  if(n<1||rate<8000||width<2||width>4){device.Dispose();throw new InvalidOperationException("Formato de áudio incompatível.");}
  device.DataAvailable+=Data;
  device.RecordingStopped+=(s,e)=>{if(!closed&&Failure!=null)Failure();};
 }
 public void Start(){device.StartRecording();}
 float Read(byte[] b,int j){
  if(width==4&&fp)return BitConverter.ToSingle(b,j);
  if(width==4)return BitConverter.ToInt32(b,j)/2147483648f;
  if(width==3)return (b[j]<<8|b[j+1]<<16|b[j+2]<<24)/2147483648f;
  return BitConverter.ToInt16(b,j)/32768f;
 }
 void Data(object sender,WaveInEventArgs e){
  try {
   if(closed||e.BytesRecorded==0)return;
   int frames=e.BytesRecorded/(width*n);
   var a=new List<float>();double energy=0;
   for(;position<frames;position+=rate/16000.0){
    int j=(int)position*width*n;
    var x=Read(e.Buffer,j);
    if(n>1){
     var right=Read(e.Buffer,j+width);
     x=loop?(x+right)/2:Math.Abs(right)>Math.Abs(x)?right:x;
    }
    if(float.IsNaN(x)||float.IsInfinity(x))x=0;
    x=Math.Max(-1,Math.Min(1,x));energy+=x*x;a.Add(x);
   }
   position-=frames;if(a.Count==0)return;
   lock(buffer){
    if(closed)return;
    if(loop){if(buffer.Count<240000)buffer.AddRange(a.Take(240000-buffer.Count));return;}
    Level=(float)Math.Sqrt(energy/a.Count);
    if(Mute){buffer.Clear();pre.Clear();voiced=quiet=0;return;}
    if(Volatile.Read(ref decoding)!=0)return;
    bool speech=Math.Sqrt(energy/a.Count)>.009;
    if(!speech&&buffer.Count==0){foreach(var x in a){pre.Enqueue(x);if(pre.Count>4300)pre.Dequeue();}return;}
    if(buffer.Count==0){buffer.AddRange(pre);pre.Clear();}
    buffer.AddRange(a);
    if(speech){voiced+=a.Count;quiet=0;}else quiet+=a.Count;
    if(quiet<10240&&buffer.Count<112000)return;
    var audio=buffer.ToArray();buffer.Clear();var len=voiced;voiced=quiet=0;
    if(len<4400||audio.Length>=112000)return;
    Interlocked.Exchange(ref decoding,1);
    Task.Run(()=>{
      try{if(!closed)Status("Entendendo…");string t=LocalModel.Decode(audio,true);if(!closed)Text(t);}
      catch{if(!closed)Failure();}finally{Array.Clear(audio,0,audio.Length);Interlocked.Exchange(ref decoding,0);}
    });
   }
  }catch{if(!closed)Failure();}
 }
 public float[] Output(){lock(buffer)return buffer.ToArray();}
 public void Dispose(){if(closed)return;closed=true;try{device.StopRecording();}catch{}try{device.Dispose();}catch{}lock(buffer){buffer.Clear();pre.Clear();}}
}
