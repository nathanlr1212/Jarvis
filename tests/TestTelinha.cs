using System;
using System.IO;
using System.Diagnostics;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using A=Atalhos;
using Dict=System.Collections.Generic.Dictionary<string,object>;
partial class Atalhos {
 public static partial class Mesa {
  static TaskCompletionSource<string> testEndpoint;
  static bool testingFrames,testConsent;
  static string fixtureJpeg;
  static string SampleJpeg(){
   var bytes=new byte[960*540*3];var rng=new Random(148);
   rng.NextBytes(bytes);
   var image=BitmapSource.Create(960,540,96,96,PixelFormats.Bgr24,null,bytes,960*3);
   var enc=new JpegBitmapEncoder{QualityLevel=79};enc.Frames.Add(BitmapFrame.Create(image));
   using(var m=new MemoryStream()){enc.Save(m);return Convert.ToBase64String(m.ToArray());}
  }
  static async Task<int> FakePulse(string addr,string key,string jpeg,long stamp,string origin){
   string payload=Json().Serialize(new{key=key,action="pulse",live=jpeg!="",source=123,stamp=stamp,audio=false,peers=0,profile="basic",metrics="Teste",frame=jpeg});
   return await Task.Run(()=>{
    var req=(HttpWebRequest)WebRequest.Create(addr+"/desktop");req.Proxy=null;req.Method="POST";req.Timeout=3200;
    req.ContentType="application/json";req.Headers.Add("Origin",origin);req.KeepAlive=false;
    byte[] buf=utf8.GetBytes(payload);req.ContentLength=buf.Length;
    try{
     using(var w=req.GetRequestStream())w.Write(buf,0,buf.Length);
     using(var r=(HttpWebResponse)req.GetResponse())return (int)r.StatusCode;
    }catch(WebException e){if(e.Response==null)throw;using(var r=(HttpWebResponse)e.Response)return (int)r.StatusCode;}
   });
  }
  static Task<string> LocalTest(string input){
   return Task.Run(()=>{
    var start=new ProcessStartInfo(exe,(input==null?"--telinha-quadro":"--mcp-telinha")+" --test-pipe"){UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true,StandardOutputEncoding=utf8,CreateNoWindow=true};
    using(var p=Process.Start(start)){
     var rd=p.StandardOutput.ReadToEndAsync();if(input!=null)p.StandardInput.WriteLine(input);
     p.StandardInput.Close();if(!p.WaitForExit(10000))throw new Exception("Tempo esgotado no cliente");
     if(p.ExitCode!=0&&p.ExitCode!=8)throw new Exception("Cliente de visão "+p.ExitCode);
     return rd.Result;
    }
   });
  }
  public static async Task TestTelinha(){
   if(!A.testing)throw new InvalidOperationException();
   testEndpoint=new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
   testingFrames=true;
   try{
    fixtureJpeg=SampleJpeg();
    if(fixtureJpeg.Length<70000)throw new Exception("Amostra insuficiente");
    grants["get_telinha_frame"].IsChecked=true;
    StartMcp(true);StartEngine(true,true);
    if(await Task.WhenAny(testEndpoint.Task,Task.Delay(6500))!=testEndpoint.Task)throw new Exception("Sem comunicação com o Telinha");
    var info=Json().Deserialize<Dict>(await testEndpoint.Task);
    var addr="http://127.0.0.1:"+info["port"];string key=(string)info["key"];
    if(await FakePulse(addr,"errada","",Millis(),addr)!=401||await FakePulse(addr,key,"",Millis(),"https://example.org")!=403)throw new Exception("Origem ou credencial");
    var schema=await LocalTest("{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"initialize\"}\n{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"tools/list\"}\n{\"jsonrpc\":\"2.0\",\"id\":3,\"method\":\"tools/call\",\"params\":{\"name\":\"open_application\",\"arguments\":{\"app\":\"Browser\"}}}");
    if(!schema.Contains("get_telinha_frame")||schema.Contains("get_screen_snapshot")||!schema.Contains("-32602"))throw new Exception("Escopo MCP");
    if(await FakePulse(addr,key,fixtureJpeg,Millis(),addr)!=200)throw new Exception("POST local");
    for(int i=0;i<55&&!Current();i++)await Task.Delay(70);
    if(!Current()||latest.pixels.PixelWidth!=960||latest.pixels.PixelHeight!=540)throw new Exception("Imagem ausente");
    testConsent=false;
    var denied=await LocalTest(null);
    if(!denied.Contains("isError\":true")||denied.Contains("image/jpeg"))throw new Exception("Recusa");
    testConsent=true;
    long sent=Millis();
    await FakePulse(addr,key,fixtureJpeg,sent,addr);
    var data=await LocalTest(null);
    if(!data.Contains("image/jpeg")||!data.Contains(fixtureJpeg))throw new Exception("Transporte de imagem "+data.Substring(0,Math.Min(130,data.Length)));
    await FakePulse(addr,key,"",Millis(),addr);await Task.Delay(300);
    if(Current()||latest!=null)throw new Exception("Fim de compartilhamento");
    await FakePulse(addr,key,fixtureJpeg,sent,addr);await Task.Delay(400);
    if(Current()||latest!=null||Fresh(Millis()-4200))throw new Exception("Quadro atrasado");
    string empty=await LocalTest(null);
    if(!empty.Contains("isError\":true")||empty.Contains("image/jpeg"))throw new Exception("Sem fonte");
    File.WriteAllText("telinha-test.txt","OK. Rust /desktop + WPF + MCP stdio. JPEG sintético 960x540, "+fixtureJpeg.Length+" caracteres idênticos. Escopo, origem, chave, recusa, encerramento e descarte de quadro atrasado.");
   }finally{
    testConsent=false;testingFrames=false;fixtureJpeg=null;StopShare();RevokeMcp();
   }
  }
 }
}
