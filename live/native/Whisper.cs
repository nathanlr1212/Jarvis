using System;
using System.Text;
using System.Linq;
using Whisper.net;
public class WhisperWorker{
 public static int Main(){
  Console.OutputEncoding=new UTF8Encoding(false);
  using(var model=WhisperFactory.FromPath("voz.bin")){
  string line;
  while((line=Console.ReadLine())!=null){
   if(line.Length>700000)return 2;
   var b=Convert.FromBase64String(line);
   var samples=new float[b.Length/2];
   for(int i=0;i<samples.Length;i++)samples[i]=BitConverter.ToInt16(b,i*2)/32768f;
   var output=new StringBuilder();
   float peak=samples.Max(x=>Math.Abs(x));
   if(samples.Length>=5500&&peak>.012f){
    float gain=Math.Min(4,.8f/peak);
    for(int i=0;i<samples.Length;i++)samples[i]*=gain;
    var builder=model.CreateBuilder().WithLanguage("pt").WithThreads(Math.Min(4,Math.Max(1,Environment.ProcessorCount-1)))
     .WithNoContext().WithTemperature(0).WithTemperatureInc(0).WithProbabilities()
     .WithPrompt("Olá, Jarvis. ChatGPT, explique o que aparece nesta janela. Vamos gravar a tela e parar a gravação pelo OBS.")
     .WithSegmentEventHandler(s=>{if(s.NoSpeechProbability<.65f&&s.Probability>=.35f)output.Append(s.Text);});
    using(var processor=builder.Build())processor.Process(samples);
   }
   Console.WriteLine(Convert.ToBase64String(Encoding.UTF8.GetBytes(output.ToString())));
   }
  }
  return 0;
 }
}