using System;
using System.Text;
public class WhisperWorker{
 public static int Main(){
  Console.OutputEncoding=new UTF8Encoding(false);
  LocalModel.Ready("voz.bin");
  string line;
  while((line=Console.ReadLine())!=null){
   if(line.Length>700000)return 2;
   var b=Convert.FromBase64String(line);
   var samples=new float[b.Length/2];
   for(int i=0;i<samples.Length;i++)samples[i]=BitConverter.ToInt16(b,i*2)/32768f;
   Console.WriteLine(Convert.ToBase64String(Encoding.UTF8.GetBytes(LocalModel.Decode(samples,false))));
  }
  return 0;
 }
}