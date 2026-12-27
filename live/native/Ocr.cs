using System;
using System.Text;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;
public static class Ocr {
 static T Wait<T>(Windows.Foundation.IAsyncOperation<T> op){
  while(op.Status==Windows.Foundation.AsyncStatus.Started)System.Threading.Thread.Sleep(10);
  return op.GetResults();
 }
 [MTAThread]public static int Main(){
  Console.OutputEncoding=new UTF8Encoding(false);
  try{
   var engine=OcrEngine.TryCreateFromUserProfileLanguages();
   if(engine==null)return 2;
   using(var stream=new InMemoryRandomAccessStream()){
    using(var writer=new DataWriter(stream)){
     writer.WriteBytes(Convert.FromBase64String(Console.ReadLine()));
     Wait<uint>(writer.StoreAsync());
     writer.DetachStream();
    }
    stream.Seek(0);
    var decoder=Wait(BitmapDecoder.CreateAsync(stream));
    using(var bitmap=Wait(decoder.GetSoftwareBitmapAsync()))
     Console.WriteLine(Wait(engine.RecognizeAsync(bitmap)).Text);
   }
   return 0;
  }catch{return 3;}
 }
}