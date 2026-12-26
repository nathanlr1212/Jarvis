using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;
using A=Atalhos;

partial class Atalhos {
 sealed class DeliveryJob {
  public bool Automatic,Stopped;
  public string PathFromObs;
  string log; long offset;
  public void Begin(){
   try{
    var dir=new DirectoryInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"obs-studio\logs"));
    var f=dir.EnumerateFiles("*.txt").OrderByDescending(x=>x.LastWriteTimeUtc).First();
    offset=f.Length;log=f.FullName;
   }catch{}
  }
  public static string FromLog(string tail){
   var matches=Regex.Matches(tail,@"(?im)^\s*\d{1,2}:\d\d:\d\d\.\d+: \[[^\]\r\n]*: '(?:adv_file_output|simple_file_output|adv_ffmpeg_output)'\] Output of file '([^\r\n]+)' stopped\.?\s*$");
   return matches.Count==1?matches[0].Groups[1].Value:null;
  }
  string LogPath(){
   if(log==null)return null;
   using(var fp=new FileStream(log,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
    if(fp.Length<=offset||fp.Length-offset>524288)return null;
    fp.Position=offset;
    using(var sr=new StreamReader(fp,Encoding.UTF8))return FromLog(sr.ReadToEnd());
   }
  }
  public static bool Valid(string s){
   return !string.IsNullOrEmpty(s)&&Regex.IsMatch(s,@"^[A-Za-z]:[\\/][^:\r\n]*\.(mp4|mkv|flv|mov|avi|webm|m4v|ts)$",RegexOptions.IgnoreCase)&&
    new DriveInfo(Path.GetPathRoot(s)).DriveType==DriveType.Fixed&&File.Exists(s)&&(File.GetAttributes(s)&FileAttributes.ReparsePoint)==0;
  }
  public async Task<string> Resolve(){
   if(!Stopped||String.IsNullOrWhiteSpace(PathFromObs)&&log==null)return null;
   string last=null;long bytes=0,t=0;
   for(int i=0;i<24&&!closing;i++){
    try{
     string s=String.IsNullOrWhiteSpace(PathFromObs)?LogPath():PathFromObs;
     if(Valid(s)){
      s=Path.GetFullPath(s);
      using(var f=File.Open(s,FileMode.Open,FileAccess.Read,FileShare.Read)){
       var stamp=File.GetLastWriteTimeUtc(s).Ticks;
       if(last==s&&bytes>0&&f.Length==bytes&&stamp==t)return s;
       bytes=f.Length;t=stamp;last=s;
      }
     }else last=null;
    }catch(IOException){last=null;}catch(UnauthorizedAccessException){return null;}
    await Task.Delay(470);
   }
   return null;
  }
 }
 static void FlowTest(){
  if(Commands.Parse("parar gravação",true)!=Act.Stop||Commands.Parse("Não parar gravação",true)!=Act.None||Commands.Parse("Jarvis, pare de gravar!",true)!=Act.Stop||Commands.Parse("parar sem enviar",true)!=Act.Save)throw new Exception("Comandos de parada");
  string log="17:48:03.225: [ffmpeg muxer: 'adv_file_output'] Output of file 'D:/Jogos/ação.mkv' stopped\n";
  if(DeliveryJob.FromLog(log)!="D:/Jogos/ação.mkv"||DeliveryJob.FromLog(log+log)!=null||DeliveryJob.FromLog(log.Replace("adv_file_output","replay_buffer"))!=null)throw new Exception("Log do OBS");
  var file=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".mkv");
  try{
   File.WriteAllBytes(file,new byte[]{1,2});
   var job=new DeliveryJob{PathFromObs=file};
   if(job.Resolve().Result!=null)throw new Exception("Parada incerta");
   job.Stopped=true;
   if(Task.Run(()=>job.Resolve()).Result!=file)throw new Exception("Estabilidade da saída");
  }finally{File.Delete(file);}
  Mesa.VerifyRules();
 }
 public static partial class Mesa {
  static int cancelId;
  static string lastVideo;
  static CheckBox Fast {get{return Find<CheckBox>("Fast");}}
  static void Report(string s){if(A.closing)return;Find<TextBlock>("Delivery").Text=s;Alert(s);Log(s);}
  static void InitDelivery(){
   Bind("SendStop",()=>Finish(false));Bind("Probe",()=>Probe(false));
   Fast.Checked+=(s,e)=>{
    if(MessageBox.Show(W,"Nesta sessão, “parar gravação” para o OBS e tenta enviar o vídeo à conversa aberta no app ChatGPT. Uma voz de fundo pode acionar o comando. Haverá 4 segundos para cancelar antes de anexar. Confira se o vídeo pode ser compartilhado.\n\nAtivar agora?","Envio automático",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)Fast.IsChecked=false;
   };
   Fast.Unchecked+=(s,e)=>cancelId++;
  }
  static async void Finish(bool script){
   if(Busy)return;
   occupied=true;
   int id=cancelId;
   try{
    var job=new DeliveryJob{Automatic=Fast.IsChecked==true};
    await A.ControlRecording(false,job);
    if(!job.Stopped||id!=cancelId||A.closing)return;
    tracked=false;lastVideo=null;
    Report("OBS parado. Aguardando o arquivo…");Speak("Gravação encerrada.");
    string path=await job.Resolve();
    if(id!=cancelId||A.closing)return;
    if(path==null){Report("Não identifiquei o vídeo com segurança. Ative o WebSocket do OBS para a próxima gravação. Nada enviado.");return;}
    lastVideo=path;
    if(Find<CheckBox>("PreferFrames").IsChecked==true)await MakeFrames(path,script,job.Automatic);
    else await Draft(null,path,script?Commands.Script:null,job.Automatic);
   }catch(Exception ex){Report("Envio interrompido. "+ex.GetBaseException().Message);}
   finally{occupied=false;}
  }
  static async void PickVideo(){
   if(Busy)return;occupied=true;
   try{
    var p=new Microsoft.Win32.OpenFileDialog{Title="Anexar ao ChatGPT",Filter="Vídeos|*.mp4;*.mkv;*.webm;*.mov;*.m4v;*.avi;*.flv;*.ts"};
    if(p.ShowDialog()==true&&DeliveryJob.Valid(p.FileName)){lastVideo=p.FileName;await Draft(null,lastVideo,null);}
   }catch(Exception e){Report(e.Message);}finally{occupied=false;}
  }
 }
}
