using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Interop;
using System.Windows.Input;
using System.Windows.Automation;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using A=Atalhos;
partial class Atalhos {
public static partial class Mesa{
 static Window W {get{return A.win;}}
 static Button B(string name){return (Button)W.FindName(name);}
 static void Bind(string name,Action action){B(name).Click+=(s,e)=>Safe(action);}
 static void Safe(Action fn){try{fn();}catch(Exception ex){Alert(ex.GetBaseException().Message);}}
 static Brush Ink(string c){return (Brush)new BrushConverter().ConvertFrom(c);}
 static bool occupied;
 static bool Busy{get{return occupied||A.taking||A.busy||A.closing||!W.IsEnabled;}}
 static Window bar;
 static Button modeButton;
 static TextBlock subtitle;
 static int epoch;
 static Listener mic,loop;
 static bool starting;
 static bool micKey,explained;
 static bool Listening{get{return mic!=null||starting;}}
 static bool pcBusy;
 static string modelPath{get{return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"voz.bin");}}
 static void Alert(string x){if(!A.closing)A.Notice(x);}
 static void UI(Action a){if(!A.closing)W.Dispatcher.BeginInvoke(new Action(()=>{if(!A.closing)Safe(a);}));}
 static string now="";
 static void Update(string status){
  now=status;
  bool on=Listening||pcBusy;
  string label=tracked?"Gravando":pcBusy?"Som do PC":starting?"Preparando…":mic!=null?"Ouvindo":"Desligado";
  B("ToggleMic").Content=on?"Desligar":"Ligar microfone";
  B("Pc").Content=pcBusy?"Cancelar áudio":"Som do PC";
  ((TextBlock)W.FindName("LocalStatus")).Text=status;
  if(bar==null)return;
  modeButton.Content=(on?"●  ":"○  ")+label;
  modeButton.Background=Ink(on?"#79E8C7":"#33445C");modeButton.Foreground=Ink(on?"#082821":"#E5EBF6");
  subtitle.Text=status;subtitle.ToolTip=status;
 }
 static void FloatBar(){
  if(bar!=null){if(bar.IsVisible)bar.Hide();else bar.Show();return;}
  var r=SystemParameters.WorkArea;
  bar=new Window{Title="JARVIS 7 • Controle local",ShowActivated=false,Topmost=true,ShowInTaskbar=false,WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,ResizeMode=ResizeMode.NoResize,Width=344,Height=58,Left=r.Right-362,Top=r.Top+20,FontFamily=new FontFamily("Segoe UI")};
  var wrap=new DockPanel{Margin=new Thickness(7,6,7,6)};
  var shell=new Border{Background=Ink("#111D2B"),BorderBrush=Ink("#40516A"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(16),Child=wrap};
  bar.Content=shell;
  Func<string,int,string,Action,Button> btn=(label,width,tip,fn)=>{
    var x=new Button{Content=label,ToolTip=tip,Cursor=Cursors.Hand,FontWeight=FontWeights.SemiBold,FontSize=13,Width=width,Padding=new Thickness(1),Margin=new Thickness(2),Background=Ink("#213149"),Foreground=Brushes.White,Style=(Style)W.FindResource(typeof(Button))};
    x.Click+=(s,e)=>Safe(fn);return x;};
  modeButton=btn("",115,"Ligar ou desligar o microfone local",Toggle);
  wrap.Children.Add(modeButton);
  foreach(var extra in new[]{
    btn("P",29,"Print",()=>Run(Act.Print)),btn("●",30,"Gravar ou parar",()=>A.Recording(null)),btn("T",29,"Telinha",()=>{if(engine==null)ConnectVision();else StopShare();}),
    btn("V",29,"ChatGPT Voz",()=>Run(Act.Live)),btn("</>",38,"Scripts",()=>{A.ShowPanel();Tab(4);}),btn("■",31,"Emergência",Panic)
   }){if(extra.Content.ToString()=="■")extra.Background=Ink("#8E3456");wrap.Children.Add(extra);}
  var close=btn("×",27,"Desligar e esconder a barra",()=>{Off();bar.Hide();});
  DockPanel.SetDock(close,Dock.Right);wrap.Children.Add(close);
  var menu=btn("•••",34,"Abrir painel",A.ShowPanel);DockPanel.SetDock(menu,Dock.Right);wrap.Children.Add(menu);
  subtitle=new TextBlock{Margin=new Thickness(7,0,2,0),VerticalAlignment=VerticalAlignment.Center,Foreground=Ink("#D0DEEE"),TextTrimming=TextTrimming.CharacterEllipsis,TextWrapping=TextWrapping.Wrap,MaxHeight=38,FontSize=12,Cursor=Cursors.SizeAll};
  subtitle.MouseLeftButtonDown+=(s,e)=>{if(e.LeftButton==MouseButtonState.Pressed)Safe(()=>bar.DragMove());};
  wrap.Children.Add(subtitle);
  bar.Closing+=(s,e)=>{if(!A.closing){e.Cancel=true;Off();bar.Hide();}};
  UpdateBar();Update(now);bar.Show();
 }
 static void VisibleBar(){if(bar==null)FloatBar();else if(!bar.IsVisible)bar.Show();}
 static string idle {get{return micKey?"Microfone desligado  ·  Ctrl + Alt + M":"Microfone desligado  ·  use o botão";}}
 static void Off(){
  epoch++;starting=false;pcBusy=false;
  var x=mic;mic=null;var y=loop;loop=null;
  if(x!=null)x.Dispose();if(y!=null)y.Dispose();
  if(!A.closing)Update(idle);
 }
 static void Toggle(){if(Listening||pcBusy)Off();else StartAudio(false);}
 static async void StartAudio(bool pc){
  if(A.closing||A.testing||Busy)return;
  if(!pc&&!explained){
   if(MessageBox.Show("Ligar os comandos pelo microfone deste PC?\n\nQuando você pedir um print, ele poderá ser anexado à conversa aberta no app ChatGPT. O anexo pode começar a carregar antes do envio. Confira a conversa e a tela. A voz pode ser reconhecida por engano.\n\nPara desligar, use a barra ou Ctrl + Alt + M. A escuta começa desligada sempre que você abrir o programa.","JARVIS 7 • Comandos locais",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
   explained=true;
  }
  Off();int id=++epoch;starting=!pc;pcBusy=pc;
  try{
    VisibleBar();Update("Carregando voz local…");
    var path=modelPath;await Task.Run(()=>LocalModel.Ready(path));if(id!=epoch||A.closing)return;
    var local=new Listener(pc);if(pc)loop=local;else mic=local;
    local.Failure=()=>UI(()=>{if(epoch==id){Off();Alert("Áudio interrompido. Confira o dispositivo padrão do Windows.");}});
    local.Status=s=>UI(()=>{if(epoch==id)Update(s);});
    local.Text=text=>UI(()=>{
     if(id!=epoch||mic!=local)return;
     Set("Recognized",text==""?"Não identifiquei palavras com confiança.":"Última frase ouvida · "+text);
     Act a=Commands.Parse(text,true);
     if(a==Act.None){if(!Busy&&Commands.Named(text))Ask(text);else Update(text==""?"Não reconheci • tente de novo":"Ouvi “"+text+"” · tente de novo");return;}
     if(a==Act.Print&&VisionMode){AttachFrame();return;}
     if(Busy&&a!=Act.Off&&a!=Act.Panic&&a!=Act.Quiet){Update("Aguarde a ação atual.");return;}
     Update("Ouvi “"+text+"”");Run(a);
    });
    local.Start();starting=false;
    if(!pc){Update("Diga “ChatGPT, capture isso”");return;}
    for(int sec=15;sec>0;--sec){
     if(epoch!=id)return;Update("Transcrevendo PC  ·  "+sec+" s");await Task.Delay(1000);
    }
    if(epoch!=id)return;
    var data=local.Output();loop=null;local.Dispose();Update("Processando no PC…");
    string transcript=data.Length<5500||!data.Any(x=>Math.Abs(x)>.007f)?"":await Task.Run(()=>LocalModel.Decode(data,false));
    Array.Clear(data,0,data.Length);
    if(epoch!=id)return;Off();
    if(String.IsNullOrWhiteSpace(transcript)){Alert("Não detectei fala na saída de som padrão.");return;}
    audioText=transcript;ReviewText("Som do computador • 15 s",transcript);
  }catch(Exception ex){if(epoch==id){Off();A.ShowPanel();Alert("Não consegui abrir o áudio local. Confira o microfone, a pasta extraída e o Visual C++ x64. "+ex.GetBaseException().Message);}}
 }
 static void ReviewText(string title,string content){
   var box=new TextBox{Text=content,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,IsReadOnly=true,FontSize=16,Padding=new Thickness(12)};
   var d=new Window{Title=title,Width=530,Height=260,WindowStartupLocation=WindowStartupLocation.CenterScreen,Content=box,Topmost=true};d.ShowDialog();
 }
 public static void Init(){
  B("Brave").Click+=(s,e)=>Run(Act.Screen);
  B("BraveShot").Click+=(s,e)=>Run(Act.Brave);
  Bind("Run",Typed);
  var input=(TextBox)W.FindName("CommandBox");
  input.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Enter){e.Handled=true;if(!e.IsRepeat)Typed();}else if(e.Key==Key.Escape)input.Clear();};
  InitStudio();
  InitDelivery();
  Bind("ToggleMic",Toggle);Bind("Float",()=>{if(bar!=null&&bar.IsVisible)Off();FloatBar();});
  Bind("ScriptShot",()=>Run(Act.Script));Bind("Fix",()=>Run(Act.Fix));Bind("Crop",()=>Run(Act.Crop));
  Bind("Trash",()=>Run(Act.Trash));Bind("Identify",Identify);Bind("Guide",Guide);
  Bind("Pc",()=>{if(pcBusy)Off();else if(MessageBox.Show("Transcrever os próximos 15 segundos da saída de som padrão? O microfone de comandos será desligado. A transcrição só aparece neste PC.","Som do PC",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes)StartAudio(true);});
  Bind("Frames",Frames);Bind("Video",()=>Run(Act.Video));Bind("StopScript",()=>Run(Act.StopScript));
  W.SourceInitialized+=(s,e)=>{
    HwndSource.FromHwnd(A.hwnd).AddHook(Keys);
    micKey=A.RegisterHotKey(A.hwnd,601,0x4003,77);
    if(!A.RegisterHotKey(A.hwnd,602,0x4003,75))A.Say("Ctrl + Alt + K já está em uso. Use Print para script.");
    if(!A.RegisterHotKey(A.hwnd,603,0x4003,76))A.Say("Ctrl + Alt + L já está em uso. Use o comando de voz.");
    if(!A.RegisterHotKey(A.hwnd,604,0x4003,85))A.Say("Ctrl + Alt + U está ocupado.");
    if(!A.RegisterHotKey(A.hwnd,605,0x4003,84))A.Say("Ctrl + Alt + T está ocupado.");
    if(!A.RegisterHotKey(A.hwnd,608,0x4003,71))Log("Ctrl + Alt + G ocupado");
    if(!A.RegisterHotKey(A.hwnd,606,0x4003,27))A.Say("Ctrl + Alt + Esc ocupado. Use o botão Emergência.");
    Update(idle);
  };
  if(!A.testing)Microsoft.Win32.SystemEvents.SessionSwitch+=Session;
  W.Closing+=(s,e)=>{if(!A.testing)Microsoft.Win32.SystemEvents.SessionSwitch-=Session;Off();if(bar!=null){var b=bar;bar=null;A.closing=true;b.Close();}for(int i=601;i<=608;i++)A.UnregisterHotKey(A.hwnd,i);};
 }
 static void Session(object s,Microsoft.Win32.SessionSwitchEventArgs e){
   if(e.Reason==Microsoft.Win32.SessionSwitchReason.SessionLock||e.Reason==Microsoft.Win32.SessionSwitchReason.SessionLogoff)UI(Panic);
 }
 static IntPtr Keys(IntPtr h,int msg,IntPtr id,IntPtr p,ref bool handled){
  if(msg==0x312&&id.ToInt64()>=601&&id.ToInt64()<=608){
   handled=true;UI(()=>{if(A.testing)return;if(id.ToInt32()==608)AttachFrame();else if(id.ToInt32()==607)Finish(false);else if(id.ToInt32()==606)Panic();else if(id.ToInt32()==604)Probe(true);else if(id.ToInt32()==605)ConnectVision();else if(id.ToInt32()==601)Toggle();else Run(id.ToInt32()==602?Act.Script:Act.Window);});
  }return IntPtr.Zero;
 }
 public static void Typed(){
   var box=(TextBox)W.FindName("CommandBox");var a=Commands.Parse(box.Text,false);
   if(a==Act.None){Ask(box.Text);return;}box.Clear();Safe(()=>Run(a));
 }
 public static void Shot(bool brave){if(brave)A.TakeShot(true);else Run(Act.Print);}
 static void Run(Act a){
   if(a==Act.Panic){Panic();return;}if(a==Act.Quiet){Silence();return;}if(a==Act.Off){Off();return;}if(Busy)return;
   Log("Comando · "+a);
   switch(a){
    default:Extra(a);break;
    case Act.Print:case Act.Script:case Act.Fix:case Act.Window:Capture(a);break;
    case Act.Brave:A.TakeShot(true);break;
    case Act.Crop:A.TakeShot(false);break;
    case Act.Chat:A.Go(false,false);break;
    case Act.Live:Off();A.Go(true,false);break;
    case Act.Start:A.Recording(true);break;
    case Act.Stop:Finish(false);break;
    case Act.Save:A.Recording(false);break;
    case Act.StopScript:Finish(true);break;
    case Act.Screen:A.BraveScene();break;
    case Act.Obs:A.Connect();break;
    case Act.Trash:Files(false);break;
    case Act.Panel:A.ShowPanel();break;
    case Act.Help:Guide();break;
    case Act.Video:PickVideo();break;
    case Act.Frames:Frames();break;
    case Act.Sound:Process.Start("ms-settings:sound");break;
    case Act.Mixer:Process.Start("ms-settings:apps-volume");break;
    case Act.Display:Process.Start("ms-settings:display");break;
   }
 }
 static void Guide(){ReviewText("JARVIS 7 • Comandos",File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"LEIA-ME.txt")));}
 public static AutomationElement MonitorItem(AutomationElement root,string name,string dock){
  if(dock!="sources")return A.ObsItem(root,name,dock);
  var list=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.ListItem));
  var valid=list.Cast<AutomationElement>().Where(x=>x.Current.IsEnabled&&(x.Current.AutomationId??"").StartsWith("OBSApp.OBSBasic.sourcesDock.",StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
  if(valid.Length!=1)return null;
  return valid[0];
 }

 public static bool Occupied {get{return occupied;}}
 public static void FocusCommand(){if(Busy)return; A.ShowPanel();Tab(0);var b=(TextBox)W.FindName("CommandBox");b.BringIntoView();b.Focus();b.SelectAll();}
}
}
