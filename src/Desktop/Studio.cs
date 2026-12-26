using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using System.Speech.Synthesis;
using NAudio.CoreAudioApi;
using Forms=System.Windows.Forms;
using A=Atalhos;
using Dict=System.Collections.Generic.Dictionary<string,object>;
partial class Atalhos {
 public static partial class Mesa {
  public static int Generation {get{return cancelId;}}
  public static void StopMic(){Off();}
  public static void Indicator(){if(!A.testing&&!A.closing)VisibleBar();Update(now);}
  static string root=AppDomain.CurrentDomain.BaseDirectory;
  static string audioText="",streamInfo="Desligado",quality="basic";
  static SpeechSynthesizer speech;
  static Process engine;
  static bool live,peek;
  static DateTime pulse;
  static List<MMDevice> devices=new List<MMDevice>();
  static Dictionary<string,string> apps=new Dictionary<string,string>{{"Studio","RobloxStudioBeta.exe"},{"Blender","blender.exe"},{"VSCode","Code.exe"},{"OBS","obs64.exe"}};
  static Dictionary<string,string> chosenApps=new Dictionary<string,string>();
  static string[] profiles={"basic","light","slow","lite","small","eco","film","text","smooth","auto"};
  static string[] profileLabels={"720p · 30 FPS · econômico","720p · 60 FPS","720p · 15 FPS","480p · 15 FPS","480p · 30 FPS","480p · 60 FPS","1080p · 15 FPS","1080p · 30 FPS","1080p · 60 FPS","Automático"};
  static string[] phrases={"tirar print","capture a janela","gravar tela","parar gravação","parar sem enviar","abrir obs","compartilhar tela","parar compartilhamento","abrir chatgpt","abrir blender","abrir roblox studio","abrir vs code","abrir navegador","print para script","mostrar painel","desligar microfone","emergência"};
  static void Tab(int n){Find<TabControl>("Nav").SelectedIndex=n;}
  static TextBox BoxText(string id){return Find<TextBox>(id);}
  static ComboBox Menu(string id){return Find<ComboBox>(id);}
  static void Set(string id,string value){Find<TextBlock>(id).Text=value;}
  static void Log(string s){if(A.closing)return;var lines=Find<ListBox>("Events").Items;lines.Insert(0,DateTime.Now.ToString("HH:mm:ss")+"   "+s);if(lines.Count>150)lines.RemoveAt(150);}
  static void Silence(){if(speech!=null)speech.SpeakAsyncCancelAll();Listener.Mute=false;}
  public static void Speak(string text){
   if(A.closing||Find<CheckBox>("Silent").IsChecked==true)return;
   try{
    if(speech==null)throw new Exception("Voz do Windows indisponível.");
    Silence();if(Menu("Voices").SelectedItem!=null)speech.SelectVoice((string)Menu("Voices").SelectedItem);
    speech.Volume=(int)Find<Slider>("Volume").Value;speech.Rate=(int)Find<Slider>("Speed").Value;
    Listener.Mute=true;speech.SpeakAsync(text.Substring(0,Math.Min(text.Length,5000)));
   }catch(Exception e){Listener.Mute=false;Alert(e.Message);}
  }
  static void Repin(){
   pin=IntPtr.Zero;pinnedTitle=pinnedId=null;Fast.IsChecked=false;
   Set("Delivery","Use Ctrl + Alt + U na caixa de mensagem do app ChatGPT");
  }
  static async void Panic(){
   cancelId++;Off();Silence();StopShare();StopPeek();RevokeMcp();Repin();recentSheet=null;audioText="";lastVideo=null;
   var stop=tracked;Report("Acessos interrompidos. Verifique eventuais gravações no OBS.");
   if(stop){
    try{
     using(var c=new ObsClient()){await c.Link();await c.Change(false);if(!await c.Status()){tracked=false;Report("Emergência · o OBS confirmou a parada.");}}
    }catch{Report("Emergência · confira o OBS! Não consegui confirmar que parou.");}
   }
  }
  static void Share(){StartEngine(false,false);}
  static bool VisionMode;
  static void StartEngine(bool vision,bool check){
   if(engine!=null&&!engine.HasExited){
    if(VisionMode==vision){Alert("O Telinha já está aberto. Escolha uma fonte na janela dele.");return;}
    throw new Exception("Encerre a transmissão anterior antes de mudar de modo.");
   }
   if(A.testing&&!check)return;
   var dir=Path.Combine(root,"Motor");
   var args="--jarvis"+(vision?" --visao":"")+(check?" --check-local":"");
   var p=new Process{StartInfo=new ProcessStartInfo(Path.Combine(dir,"Telinha.exe"),args){WorkingDirectory=dir,UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true,StandardOutputEncoding=System.Text.Encoding.UTF8,CreateNoWindow=true}};
   p.OutputDataReceived+=(sender,e)=>{
    if(e.Data==null)return;
    if(e.Data=="J7QUIT"){UI(()=>{if(engine==p)StopShare();});return;}
    if(check&&e.Data.StartsWith("J7CHECK ")){testEndpoint.TrySetResult(e.Data.Substring(8));return;}
    if(!e.Data.StartsWith("J7 "))return;
    try{
     var packet=DecodePulse(e.Data.Substring(3));
     UI(()=>{if(engine==p)AcceptPulse(packet);});
    }catch{UI(()=>{if(engine==p){ClearImage();Set("StreamInfo","Quadro inválido. Confira a fonte.");}});}
   };
   p.EnableRaisingEvents=true;p.Exited+=(s,e)=>UI(()=>{if(engine==p){StopShare();Set("StreamInfo",streamInfo="Telinha encerrado. Abra de novo para compartilhar.");}p.Dispose();});
   ClearImage();lastStamp=0;pulse=DateTime.UtcNow;VisionMode=vision;
   p.Start();engine=p;p.BeginOutputReadLine();WriteQuality();Set("StreamInfo",streamInfo="Iniciando o Telinha…");Log("Abertura do Telinha");
  }
  static void WriteQuality(){
   if(engine==null||engine.HasExited){Alert("A qualidade será aplicada quando abrir o Telinha.");return;}
   engine.StandardInput.WriteLine(profiles[Math.Max(0,Menu("Quality").SelectedIndex)]);engine.StandardInput.Flush();
  }
  static void StopShare(){
   if(VisionMode)cancelId++;var p=engine;engine=null;live=false;VisionMode=false;ClearImage();if(limited)RevokeMcp();
   if(p!=null)try{p.StandardInput.WriteLine("stop");p.StandardInput.Close();}catch{}
   Set("StreamInfo",streamInfo=p==null?"Desligado":"Encerramento solicitado. Confira a janela do Telinha.");
  }
  static async void Pause(bool pause){
   if(Busy)return;occupied=true;
   try{using(var c=new ObsClient()){await c.Link();if(!await c.Status())throw new Exception();if(await c.Paused()!=pause)await c.Pause(pause);
    if(await c.Paused()!=pause)throw new Exception();Report(pause?"OBS pausado":"OBS retomado");}}
   catch{Report("Confira a gravação e o WebSocket do OBS.");}finally{occupied=false;}
  }
  static Queue<BitmapSource> recent=new Queue<BitmapSource>();
  static void StopPeek(){recent.Clear();peek=false;Find<Image>("Live").Source=null;B("PreviewScreen").Content="Iniciar prévia local";}
  static void Launch(string key){
   if(key=="Browser"){Process.Start("https://chatgpt.com/");return;}
   if(key=="OBS"){A.Connect();return;}
   var name=apps[key];string p;
   if(!chosenApps.TryGetValue(key,out p)){
    string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),pf=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
    string folder=key=="Studio"?Path.Combine(local,@"Roblox\Versions"):key=="Blender"?Path.Combine(pf,"Blender Foundation"):Path.Combine(local,@"Programs\Microsoft VS Code");
    p=Path.Combine(folder,name);
    if(!File.Exists(p)&&Directory.Exists(folder))p=Directory.GetDirectories(folder).Select(x=>Path.Combine(x,name)).Where(File.Exists).OrderByDescending(x=>File.GetLastWriteTimeUtc(x)).FirstOrDefault();
    if(!File.Exists(p)){
     var d=new Microsoft.Win32.OpenFileDialog{Title="Escolha o aplicativo instalado",Filter=name+"|"+name};
     if(d.ShowDialog()!=true)return;p=d.FileName;
    }
    if(!String.Equals(Path.GetFileName(p),name,StringComparison.OrdinalIgnoreCase)||p.StartsWith(@"\\")||!File.Exists(p))throw new Exception("Aplicativo não permitido.");
    if(MessageBox.Show("Autorizar este aplicativo nesta sessão?\n"+p,"Aplicativos",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
    chosenApps[key]=p;
   }
   Process.Start(new ProcessStartInfo(p){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(p)});Log("Abrir · "+key);
  }
  static async void Ask(string text){
   if(String.IsNullOrWhiteSpace(text)||Busy)return;
   A.ShowPanel();Tab(2);BoxText("Question").Text=text;
   if(MessageBox.Show(W,"Preparar esta mensagem no ChatGPT?\n\n"+text.Substring(0,Math.Min(text.Length,400)),"Revisar texto",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
   occupied=true;try{await Draft(null,null,text);}finally{occupied=false;}
  }
  static async void Attach(){
   if(Busy)return;occupied=true;
   try{
    var pick=new Microsoft.Win32.OpenFileDialog{Title="Escolha um arquivo para o ChatGPT",Filter="Arquivos|*.*",DereferenceLinks=false};
    if(pick.ShowDialog()==true&&!pick.FileName.StartsWith(@"\\")&&(File.GetAttributes(pick.FileName)&FileAttributes.ReparsePoint)==0)await Draft(null,pick.FileName,null);
   }catch(Exception ex){Alert(ex.Message);}finally{occupied=false;}
  }
  static async void LastFrames(){
   if(Busy)return;
   if(lastVideo==null){Frames();return;}
   occupied=true;try{await MakeFrames(lastVideo,false,false);}catch(Exception ex){Report(ex.Message);}finally{occupied=false;}
  }
  static void Extra(Act a){
   switch(a){
    case Act.Share:ConnectVision();break;case Act.EndShare:StopShare();break;
    case Act.Stats:A.ShowPanel();Tab(0);Speak(Find<TextBlock>("Perf").Text);break;
    case Act.Studio:case Act.Blender:case Act.Browser:case Act.VSCode:Launch(a.ToString());break;
    case Act.OpenOBS:Launch("OBS");break;case Act.Send:Attach();break;case Act.VideoStudy:LastFrames();break;
    case Act.Code:A.ShowPanel();Tab(4);NewFile();break;case Act.Apply:ReviewEdit();break;
    case Act.ScriptSend:case Act.Explain:case Act.Correct:SendCode(a);break;
   }
  }
  [StructLayout(LayoutKind.Sequential)]class Mem{public uint length=64,load;public ulong total,free,page,freePage,virt,freeVirt,ext;}
  [DllImport("kernel32")]static extern bool GlobalMemoryStatusEx([In,Out]Mem m);
  [DllImport("kernel32")]static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
  static long idlePrev,totalPrev;
  static string Stats(){
   long i,k,u;var m=new Mem();if(!GlobalMemoryStatusEx(m)||!GetSystemTimes(out i,out k,out u))return "Métricas indisponíveis";
   long total=k+u;var cpu=total>totalPrev&&totalPrev>0?Math.Round(100*(1-(i-idlePrev)/(double)(total-totalPrev)))+"%":"…";
   idlePrev=i;totalPrev=total;return "CPU  "+cpu+"     RAM  "+m.load+"%";
  }
  static void UpdateBar(){
   if(bar==null)return;
   double z=Find<Slider>("Scale").Value/100;bar.Opacity=Find<Slider>("Opacity").Value/100;
   ((FrameworkElement)bar.Content).LayoutTransform=new ScaleTransform(z,z);bar.Width=578*z;bar.Height=58*z;
   bar.Left=Math.Min(bar.Left,SystemParameters.WorkArea.Right-bar.Width);
  }
  static void InitStudio(){
   W.SourceInitialized+=(s,e)=>{if(!A.RegisterHotKey(A.hwnd,607,0x4003,69))Log("Ctrl + Alt + E ocupado");};
   W.Closed+=(s,e)=>A.UnregisterHotKey(A.hwnd,607);
   Menu("Quality").ItemsSource=profileLabels;Menu("Monitor").ItemsSource=Forms.Screen.AllScreens.Select(x=>x.DeviceName+"  ·  "+x.Bounds.Width+" × "+x.Bounds.Height).ToArray();
   Menu("AliasAction").ItemsSource=phrases;
   Menu("HotAction").ItemsSource=new[]{"ChatGPT","Print","ChatGPT Voz","Gravação","Cena","Brave","Comando"};
   InitEditor();InitMcp();InitVision();
   Bind("HotApply",()=>{
    int i=Menu("HotAction").SelectedIndex;var key=BoxText("HotLetter").Text.ToUpperInvariant();
    if(i<0||key.Length!=1||key[0]<'A'||key[0]>'Z')throw new Exception("Digite uma letra.");
    string old=names[i];if(key==old)return;
    uint mod=i==0||i==2?0x4009u:0x4003u;
    if(!RegisterHotKey(hwnd,690,mod,key[0]))throw new Exception("Atalho ocupado.");
    UnregisterHotKey(hwnd,690);UnregisterHotKey(hwnd,41+i);registered.Remove(41+i);names[i]=key;RegisterAvailable();
    if(!registered.Contains(41+i)){names[i]=old;RegisterAvailable();throw new Exception("Atalho ocupado.");}
    Report("Atalho da sessão · "+(mod==0x4009?"Win":"Ctrl")+" + Alt + "+key);
   });
   Bind("AddAlias",()=>{Commands.Alias(BoxText("Alias").Text,Commands.Parse((string)Menu("AliasAction").SelectedItem,false));Alert("Frase adicionada nesta sessão.");});
   Bind("ClearLog",()=>Find<ListBox>("Events").Items.Clear());
   Bind("Panic",Panic);Bind("Revoke",()=>{Panic();ClearFolder();chosenApps.Clear();});
   Bind("Share",Share);Bind("EndShare",StopShare);Bind("SetQuality",WriteQuality);
   Bind("PreviewScreen",()=>{if(peek)StopPeek();else{peek=true;B("PreviewScreen").Content="Parar prévia";}});
   Bind("Pause",()=>Pause(true));Bind("Resume",()=>Pause(false));Bind("LastFrames",LastFrames);
   Bind("AskNow",()=>Ask(BoxText("Question").Text));Bind("Unpin",Repin);Bind("FilePick",Attach);Bind("Attach",Attach);
   Bind("Import",()=>{var s=Clipboard.GetText();if(String.IsNullOrWhiteSpace(s)||s.Length>64000)throw new Exception("Copie uma resposta em texto.");BoxText("Reply").Text=s;Set("LastReply","Resposta importada · "+s.Substring(0,Math.Min(s.Length,67)).Replace("\n"," "));});
   Bind("ReadReply",()=>Speak(BoxText("Reply").Text));Bind("UseReply",()=>PasteProposal(BoxText("Reply").Text));
   Bind("PasteCode",()=>PasteProposal(Clipboard.GetText()));Bind("VoiceTest",()=>Speak("Olá. Eu sou o Jarvis. Comandos locais prontos."));Bind("Quiet",Silence);
   Bind("Transcribe",Transcribe);Bind("SendTranscript",()=>{if(audioText=="")throw new Exception("Primeiro faça uma transcrição.");Tab(2);BoxText("Question").Text=audioText;});
   foreach(var key in new[]{"Studio","Blender","VSCode","Browser","LaunchObs"}){string app=key;Bind(key,()=>Launch(app=="LaunchObs"?"OBS":app));}
   if(A.testing)return;
   try{
    speech=new SpeechSynthesizer();
    var voices=speech.GetInstalledVoices().Where(x=>x.Enabled).Select(x=>x.VoiceInfo).OrderByDescending(x=>x.Culture.Name=="pt-BR").Select(x=>x.Name).ToArray();
    Menu("Voices").ItemsSource=voices;speech.SpeakCompleted+=(s,e)=>UI(()=>Listener.Mute=speech.State==SynthesizerState.Speaking);
    Find<CheckBox>("Silent").Checked+=(s,e)=>Silence();
   }catch{Log("Síntese do Windows indisponível");}
   Menu("Devices").Items.Add("Padrão do Windows");
   try{using(var en=new MMDeviceEnumerator())foreach(var d in en.EnumerateAudioEndPoints(DataFlow.Capture,DeviceState.Active)){devices.Add(d);Menu("Devices").Items.Add(d.FriendlyName);}}catch{}
   Menu("Devices").SelectionChanged+=(s,e)=>{Off();int i=Menu("Devices").SelectedIndex;Listener.Selected=i>0?devices[i-1]:null;};
   B("PTT").PreviewMouseLeftButtonDown+=(s,e)=>{if(Busy||Listening)return;e.Handled=true;StartAudio(false);if(Listening&&System.Windows.Input.Mouse.LeftButton==System.Windows.Input.MouseButtonState.Pressed)B("PTT").CaptureMouse();else if(Listening)Off();};
   B("PTT").PreviewMouseLeftButtonUp+=(s,e)=>{if(B("PTT").IsMouseCaptured)B("PTT").ReleaseMouseCapture();};
   B("PTT").LostMouseCapture+=async(s,e)=>{int id=epoch;await Task.Delay(900);for(int j=0;j<50&&id==epoch&&mic!=null&&mic.Decoding;j++)await Task.Delay(150);if(id==epoch)Off();};
   foreach(string name in new[]{"Scale","Opacity"})Find<Slider>(name).ValueChanged+=(s,e)=>UpdateBar();
   var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(500)};
   timer.Tick+=(s,e)=>{
    if(A.closing)return;
    if(latest!=null&&!Current())ClearImage();if(engine!=null&&(DateTime.UtcNow-pulse).TotalSeconds>5){live=false;ClearImage();Set("StreamInfo",streamInfo="Sem sinal do Telinha. Encerre e abra novamente se a janela foi fechada.");}
    if(bar!=null&&bar.IsVisible)Update(now);if(W.IsVisible){Set("Perf",Stats());Set("Overview","Telinha · "+streamInfo+"     /     MCP · "+Find<TextBlock>("McpInfo").Text);}
    if(peek){
     if(!W.IsVisible||Find<TabControl>("Nav").SelectedIndex!=1){StopPeek();return;}
     try{var frame=A.Capture(Forms.Screen.AllScreens[Menu("Monitor").SelectedIndex].Bounds);Find<Image>("Live").Source=frame;recent.Enqueue(frame);while(recent.Count>3)recent.Dequeue();}catch{StopPeek();}
    }
   };timer.Start();
   var meter=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(85)};
   meter.Tick+=(s,e)=>{
    if(A.closing||!W.IsVisible||Find<TabControl>("Nav").SelectedIndex!=3)return;
    var orb=Find<System.Windows.Shapes.Ellipse>("Orb");orb.Width=orb.Height=68+Math.Min(42,Listener.Level*300)*(Listening?1:0);
    Set("ListeningState",Listener.Mute?"FALA":starting?"…":mic!=null?mic.Decoding?"LENDO":"MIC":pcBusy?"PC":"OFF");
   };meter.Start();
   W.Closed+=(s,e)=>{timer.Stop();meter.Stop();StopShare();RevokeMcp();if(speech!=null)speech.Dispose();foreach(var d in devices)d.Dispose();};
  }
 }
}
