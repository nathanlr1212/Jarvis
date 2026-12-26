using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.IO.Pipes;
partial class Atalhos {
 static void VoiceTest(){
  LocalModel.DebugSynthetic=true;LocalModel.Ready(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"voz.bin"));
  using(var b=new BinaryReader(File.OpenRead("samples-test.bin")))using(var w=new StreamWriter("voice-test.txt")){
   while(b.BaseStream.Position<b.BaseStream.Length){
    var n=b.ReadInt32();if(n<1||n>160000)throw new Exception();
    var audio=new float[n];for(int i=0;i<n;i++)audio[i]=b.ReadSingle();
    var text=LocalModel.Decode(audio,true);w.WriteLine(text+" => "+Commands.Parse(text,true));
   }
  }
 }
 public static partial class Mesa {
  public static async Task Proof(){
   for(int tab=0;tab<12;tab++){Tab(tab);W.UpdateLayout();}
   Tab(0);
   var field=new TextBox{Width=350,Height=44};
   AutomationProperties.SetName(field,"Pergunte algo");AutomationProperties.SetAutomationId(field,"prompt-textarea");
   var send=new Button{Content="Enviar",Width=60};
   int hits=0;send.Click+=(s,e)=>hits++;
   var remove=new Button{Content="Remover arquivo ação.mkv",Width=225};
   var layout=new StackPanel();layout.Children.Add(remove);layout.Children.Add(field);layout.Children.Add(send);
   var w=new Window{Width=430,Height=190,Content=layout,ShowActivated=false,ShowInTaskbar=false,Left=-8000,Top=-8000,WindowStyle=WindowStyle.None};
   w.Show();await Task.Delay(350);
   try{
    var h=new WindowInteropHelper(w).Handle;
    var v=await ReadView(h,"ação.mkv");
    if(v==null||!Approved(v,v.id,null,true)||v.send==null)throw new Exception("UIA · não reconheceu arquivo de teste "+(v==null?"sem campo":v.draft+" "+v.attachments+" "+v.named+" send "+(v.send!=null)));
    await Task.Run(()=>((InvokePattern)v.send.GetCurrentPattern(InvokePattern.Pattern)).Invoke());await Task.Delay(150);
    if(hits!=1)throw new Exception("Clique duplicado");
    field.Text="rascunho";if(Approved(await ReadView(h,"ação.mkv"),v.id,null,true))throw new Exception("Texto alheio");
    field.Clear();if(Approved(await ReadView(h,"outro.mkv"),v.id,null,true))throw new Exception("Arquivo alheio");
   }finally{w.Close();}
   File.WriteAllText("uia-test.txt","OK · campo, nome do arquivo, um clique, texto alheio, vídeo errado");
   StartMcp();await Task.Delay(400);
   try{
    var token=secret;
    await Task.Run(()=>{
     foreach(bool valid in new[]{false,true}){
      var start=new ProcessStartInfo(exe,"--mcp --test-pipe"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,StandardOutputEncoding=utf8};
      start.EnvironmentVariables["JARVIS7_TOKEN"]=valid?token:SessionKey();
      using(var p=Process.Start(start)){
       p.StandardInput.WriteLine("{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"initialize\"}");
       p.StandardInput.WriteLine("{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"tools/list\"}");
       p.StandardInput.WriteLine("{\"jsonrpc\":\"2.0\",\"id\":3,\"method\":\"tools/call\",\"params\":{\"name\":\"get_system_status\",\"arguments\":{\"bad\":1}}}");
       p.StandardInput.Close();var output=p.StandardOutput.ReadToEndAsync();
       if(!p.WaitForExit(9000))throw new Exception("stdio timeout");
       var data=output.Result;if(valid?p.ExitCode!=0||!data.Contains("protocolVersion")||!data.Contains("emergency_stop")||!data.Contains("-32602"):p.ExitCode!=4||data.Length!=0)throw new Exception("Falha de transporte MCP "+valid+" "+p.ExitCode+" "+data.Length);
      }
     }
    });
   }finally{RevokeMcp();}
   using(var proc=Process.GetCurrentProcess()){
    File.WriteAllText("perf-test.txt","WorkingSet MiB="+(proc.WorkingSet64/1048576)+" Peak MiB="+(proc.PeakWorkingSet64/1048576)+" CPU ms="+(int)proc.TotalProcessorTime.TotalMilliseconds);
   }
   File.WriteAllText("stdio-test.txt","OK · autenticação local, chave inválida recusada, stdio, catálogo e rejeição de argumento extra.");
  }
 }
}
