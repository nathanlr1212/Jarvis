using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Input;
using System.Windows.Automation;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Collections.Specialized;
using Forms=System.Windows.Forms;
using RectD=System.Drawing.Rectangle;
using A=Atalhos;
using El=System.Windows.Automation.AutomationElement;
partial class Atalhos {
public static partial class Mesa{
 [StructLayout(LayoutKind.Sequential)]struct Box{public int l,t,r,b;}
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out Box value);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,StringBuilder s,int limit);
 [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr h,uint flag);
 delegate bool Visit(IntPtr h,IntPtr arg);
 [DllImport("user32.dll")]static extern bool EnumWindows(Visit fn,IntPtr arg);
 static string Title(IntPtr h){var b=new StringBuilder(512);GetWindowText(h,b,b.Capacity);return b.ToString();}
 static bool Ready(IntPtr h,string name){return !A.closing&&A.Owned(h,"ChatGPT")&&A.GetForegroundWindow()==h&&Title(h)==name;}
 static IntPtr pin;
 static string pinnedTitle,pinnedId;
 static IntPtr Target(){
   if(pin!=IntPtr.Zero)return A.Owned(pin,"ChatGPT")&&Title(pin)==pinnedTitle?pin:IntPtr.Zero;
   var list=new List<IntPtr>();
   EnumWindows((h,p)=>{try{if(A.IsWindowVisible(h)&&GetWindow(h,4)==IntPtr.Zero&&Title(h).Length>0&&A.Owned(h,"ChatGPT"))list.Add(h);}catch{}return true;},IntPtr.Zero);
   if(list.Count!=1)return IntPtr.Zero;
   return list[0];
 }
 static async void Capture(Act action){
  if(Busy)return;
  occupied=true;A.taking=true;int ticket=cancelId;
  bool restore=bar!=null&&bar.IsVisible;
  try{
   var old=A.GetForegroundWindow();
   var area=Forms.Screen.FromPoint(Forms.Cursor.Position).Bounds;
   if(action==Act.Window){
    if(old==IntPtr.Zero||old==A.hwnd||old==(bar==null?IntPtr.Zero:new WindowInteropHelper(bar).Handle)||A.IsIconic(old))throw new Exception("Deixe a janela que quer capturar em primeiro plano. Use Ctrl + Alt + L.");
    Box box;if(!GetWindowRect(old,out box))throw new Exception("Não consegui medir a janela.");
    area=RectD.Intersect(Forms.SystemInformation.VirtualScreen,RectD.FromLTRB(box.l,box.t,box.r,box.b));
    if(area.Width<36||area.Height<36)throw new Exception("A janela está fora da tela.");
   }
   if(restore)bar.Hide();W.Hide();
   await Task.Delay(225);
   if(A.closing||ticket!=cancelId)return;
   if(action==Act.Window && old!=A.GetForegroundWindow())throw new Exception("A janela em foco mudou. Tente de novo.");
   BitmapSource img=A.Capture(area);
   if(restore&&bar!=null&&!A.closing)bar.Show();
   await Draft(img,null,action==Act.Script?Commands.Script:action==Act.Fix?Commands.Fix:null);
  }catch(Exception e){if(!A.closing){A.ShowPanel();Alert(e.GetBaseException().Message);}}
  finally{if(!A.closing&&restore&&bar!=null&&(Listening||pcBusy||!bar.IsVisible))bar.Show();A.taking=false;occupied=false;}
 }

 class View {
  public El field,send;
  public int attachments;
  public string draft,id;
  public bool named,uploading;
 }
 static string Id(El e){return string.Join(".",e.GetRuntimeId());}
 static string Normal(string s){return s==null?null:s.Replace("\u200B","").Replace("\uFEFF","").Replace("\r\n","\n").Replace('\r','\n').Trim();}
 static string TextOf(El el){
  object p;
  if(el.TryGetCurrentPattern(ValuePattern.Pattern,out p))return Normal(((ValuePattern)p).Current.Value);
  if(el.TryGetCurrentPattern(TextPattern.Pattern,out p))return Normal(((TextPattern)p).DocumentRange.GetText(65000));
  return null;
 }
 static bool Editable(El e){
  var c=e.Current;
  if(!c.IsEnabled||c.IsOffscreen||c.IsPassword||!c.IsKeyboardFocusable||c.BoundingRectangle.IsEmpty)return false;
  if(c.ControlType!=ControlType.Edit&&c.ControlType!=ControlType.Document)return false;
  var n=Commands.Clean(c.Name+" "+c.AutomationId);
  if(n.Contains("search")||n.Contains("pesquis")||n.Contains("buscar"))return false;
  return A.IsComposer(e)||c.ControlType==ControlType.Edit&&c.BoundingRectangle.Width>120;
 }
 static bool CanSend(string n,string id){
  return new[]{"enviar","enviar mensagem","enviar prompt","enviar enter","enviar mensagem enter","send","send message","send prompt","send enter","send message enter","submit prompt"}.Contains(n)||id=="send-button"&&(n==""||n.StartsWith("send ")||n.StartsWith("enviar "));
 }
 static bool Remove(string n,string id){
  return new[]{"remover","remove","desanexar","remove attachment","remover anexo","excluir anexo","clear attachment"}.Contains(n)||new[]{"remover ","desanexar ","excluir arquivo","excluir imagem","remove ","delete attachment","delete file","clear file"}.Any(x=>n.StartsWith(x))||id.Contains("remove-attachment")||id.Contains("remove-file");
 }
 static bool ExactName(string n,string basename){
  if(String.IsNullOrEmpty(basename)||string.IsNullOrEmpty(n))return false;
  return System.Text.RegularExpressions.Regex.IsMatch(n,@"(?:^|[\s""'«“(])"+System.Text.RegularExpressions.Regex.Escape(basename)+@"(?:$|[\s""'»”)])",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
 }
 static View Inspect(IntPtr h,string file=null,string overrideId=null){
  var root=El.FromHandle(h);
  string chosen=overrideId??(pin==h?pinnedId:null);
  var fields=root.FindAll(TreeScope.Descendants,new OrCondition(new PropertyCondition(El.ControlTypeProperty,ControlType.Edit),new PropertyCondition(El.ControlTypeProperty,ControlType.Document))).Cast<El>().Where(e=>chosen==null?A.IsComposer(e):Id(e)==chosen&&Editable(e)).Take(2).ToArray();
  if(fields.Length!=1)return null;
  var field=fields[0];var cr=field.Current.BoundingRectangle;
  var v=new View{field=field,draft=TextOf(field),id=Id(field),named=file==null};
  if(cr.IsEmpty)return null;
  var types=new[]{ControlType.Button,ControlType.ProgressBar};
  var buttons=root.FindAll(TreeScope.Descendants,new OrCondition(types.Select(t=>(System.Windows.Automation.Condition)new PropertyCondition(El.ControlTypeProperty,t)).ToArray()));
  int sends=0;string basename=Path.GetFileName(file);
  Func<El,bool> near=e=>{
   var r=e.Current.BoundingRectangle;
   return !r.IsEmpty&&r.Bottom>cr.Top-240&&r.Top<cr.Bottom+126&&r.Left>cr.Left-150&&r.Left<cr.Right+200&&!e.Current.IsOffscreen;
  };
  foreach(El b in buttons){
   if(!near(b))continue;
   var info=b.Current;string n=Commands.Clean(info.Name),id=info.AutomationId??"";
   if(info.ControlType==ControlType.ProgressBar||n.Contains("cancel upload")||n.Contains("cancelar envio"))v.uploading=true;
   if(info.IsEnabled&&CanSend(n,id)){v.send=b;sends++;}
   if(Remove(n,id)){v.attachments++;if(ExactName(info.Name,basename))v.named=true;}
  }
  if(sends!=1)v.send=null;
  if(!v.named&&v.attachments==1){
   var labels=root.FindAll(TreeScope.Descendants,new PropertyCondition(El.NameProperty,basename,PropertyConditionFlags.IgnoreCase));
   v.named=labels.Cast<El>().Any(e=>near(e)&&e.Current.BoundingRectangle.Top<=cr.Bottom);
  }
  return v;
 }
 static async Task<View> ReadView(IntPtr h,string file=null,string chosen=null){
  var t=Task.Run(()=>Inspect(h,file,chosen));
  if(await Task.WhenAny(t,Task.Delay(5500))!=t)throw new Exception("O ChatGPT demorou para responder.");
  return await t;
 }
 static async void Probe(bool bind){
  if(Busy)return;occupied=true;
  try{
   var h=bind?A.GetForegroundWindow():Target();
   if(h==IntPtr.Zero||!A.Owned(h,"ChatGPT"))throw new Exception("Clique no campo de mensagem do app ChatGPT e aperte Ctrl + Alt + U.");
   var title=Title(h);string chosen=null;
   if(bind)chosen=await Task.Run(()=>{var e=El.FocusedElement;if(e==null||!Editable(e))throw new Exception("Clique na caixa de mensagem do ChatGPT e tente novamente.");return Id(e);});
   var v=await ReadView(h,null,chosen);
   if(v==null||!A.Owned(h,"ChatGPT")||Title(h)!=title||bind&&!Ready(h,title))throw new Exception("Campo não localizado. Abra uma conversa e use Ctrl + Alt + U no campo.");
   if(bind){pin=h;pinnedTitle=title;pinnedId=chosen;}
   Report((bind?"Campo vinculado":"Campo encontrado")+" · "+(v.draft==null?"texto inacessível":v.attachments>0||v.draft!=""?"há um rascunho":"livre")+" · nenhum envio realizado");
  }catch(Exception e){Report(e.GetBaseException().Message);}finally{occupied=false;}
 }
 static bool ModifiersUp(){return new int[]{16,17,18,91,92}.All(i=>A.GetAsyncKeyState(i)>=0);}
 static async Task Paste(IntPtr h,string title,uint seq,string id,int ticket){
  for(int i=0;i<18&&!ModifiersUp();i++)await Task.Delay(70);
  var match=await Task.Run(()=>{var e=El.FocusedElement;return e!=null&&Id(e)==id&&Editable(e);});
  if(!match||!Ready(h,title)||!ModifiersUp()||A.GetClipboardSequenceNumber()!=seq||ticket!=cancelId)throw new Exception("Foco ou conteúdo mudou. Confira o rascunho.");
  Forms.SendKeys.SendWait("^v");
 }
 static async Task<uint> Put(BitmapSource img,string file,string text){
  for(int i=0;;i++){
   try{
    if(file!=null){var files=new StringCollection();files.Add(file);Clipboard.SetFileDropList(files);}
    else if(img!=null){
     var data=new DataObject();data.SetImage(img);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(img));
     using(var s=new MemoryStream()){png.Save(s);s.Position=0;data.SetData("PNG",s);Clipboard.SetDataObject(data,true);}
    }else Clipboard.SetText(text);
    return A.GetClipboardSequenceNumber();
   }catch(ExternalException){if(i>=5)throw;}
   await Task.Delay(90);
  }
 }
 static bool CleanDraft(View v){return v!=null&&v.draft==""&&v.attachments==0&&!v.uploading;}
 static bool Approved(View v,string id,string prompt,bool attachment){
  return v!=null&&v.id==id&&v.draft==Normal(prompt??"")&&v.attachments==(attachment?1:0)&&v.named&&!v.uploading;
 }
 public static void VerifyRules(){
  var v=new View{id="1",draft="",attachments=1,named=true};
  if(!Approved(v,"1",null,true)||Approved(v,"2",null,true)||Approved(v,"1","extra",true)||CleanDraft(v)||!ExactName("Remover ação.mkv","ação.mkv")||ExactName("Remover xação.mkv","ação.mkv")||CanSend("parar","composer-submit-button")||!Remove("remover documento",""))throw new Exception("Validação de envio");
  v.named=false;if(Approved(v,"1",null,true))throw new Exception("Arquivo divergente");
  v.named=true;v.attachments=2;if(Approved(v,"1",null,true))throw new Exception("Anexo extra");
  v.attachments=1;v.draft=null;if(Approved(v,"1",null,true))throw new Exception("Texto ilegível");
  StudioTest();
 }
 static async Task<bool> Authorize(bool automatic,string caption,int ticket){
  var msg=new TextBlock{Text=caption,FontSize=15,Foreground=Brushes.White,TextWrapping=TextWrapping.Wrap,MaxHeight=70};
  var hint=new TextBlock{Foreground=Ink("#91DFFF"),Text="Enter duas vezes para enviar   ·   Esc para cancelar",Margin=new Thickness(0,8,0,0)};
  var layout=new StackPanel{Margin=new Thickness(20)};layout.Children.Add(msg);layout.Children.Add(hint);
  var d=new Window{Title="JARVIS 7",WindowStyle=WindowStyle.None,ShowInTaskbar=false,Topmost=true,Background=Ink("#131C36"),WindowStartupLocation=WindowStartupLocation.CenterScreen,Width=475,SizeToContent=SizeToContent.Height,Content=layout};
  int keys=0;bool active=true;
  d.Deactivated+=(s,e)=>active=false;d.Closed+=(s,e)=>active=false;
  d.PreviewKeyDown+=(s,e)=>{
   e.Handled=true;if(e.Key==Key.Escape)active=false;
   if(!automatic&&e.Key==Key.Enter&&!e.IsRepeat&&Keyboard.Modifiers==ModifierKeys.None){keys++;hint.Text="Mais um Enter para enviar   ·   Esc mantém o rascunho";}
  };
  d.Show();d.Activate();
  var elapsed=System.Diagnostics.Stopwatch.StartNew();
  try{
   while(active&&d.IsActive&&ticket==cancelId&&!A.closing){
    if(automatic){
     if(elapsed.ElapsedMilliseconds>=4000)return true;
     hint.Text="Anexar e enviar em "+(4-(int)elapsed.Elapsed.TotalSeconds)+" s    ·    Esc para cancelar";
    }else if(keys>=2)return true;
    if(elapsed.Elapsed.TotalSeconds>90)return false;
    await Task.Delay(55);
   }
   return false;
  }finally{d.Close();}
 }
 static async Task Draft(BitmapSource img,string file,string prompt,bool automatic=false){
  bool attachment=img!=null||file!=null;int ticket=cancelId;
  if(!attachment&&String.IsNullOrWhiteSpace(prompt))return;
  bool pasted=false,requested=false;string fallback=null;
  try{
   var h=Target();
   if(h==IntPtr.Zero||!A.Focus(h,"ChatGPT"))throw new Exception("Abra o ChatGPT e use Ctrl + Alt + U no campo da conversa.");
   await Task.Delay(420);
   var title=Title(h);
   if(!Ready(h,title)||pin!=IntPtr.Zero&&pinnedTitle!=title)throw new Exception("A janela mudou.");
   var v=await ReadView(h);
   if(!CleanDraft(v))throw new Exception(v==null?"Vincule o campo com Ctrl + Alt + U.":v.draft==null?"Não consegui ler o campo.":"Já há texto ou anexo na conversa.");
   if(!Ready(h,title)||ticket!=cancelId)return;
   if(automatic){
    if(!await Authorize(true,(file==null?"Quadros da gravação":Path.GetFileName(file))+"  →  "+title,ticket)){Report("Envio cancelado antes de anexar.");return;}
    A.Focus(h,"ChatGPT");await Task.Delay(250);
   }
   var check=await ReadView(h);
   if(!CleanDraft(check)||check.id!=v.id||!Ready(h,title)||ticket!=cancelId)throw new Exception("Conversa alterada.");
   await Task.Run(()=>{if(Ready(h,title))check.field.SetFocus();});await Task.Delay(160);
   var seq=await Put(img,file,prompt);
   await Paste(h,title,seq,v.id,ticket);pasted=true;
   await Task.Delay(450);
   if(attachment&&prompt!=null){
    var after=await ReadView(h);
    if(after==null||after.id!=v.id||after.draft!=""||!Ready(h,title)||A.GetClipboardSequenceNumber()!=seq||ticket!=cancelId)throw new Exception("Confira o arquivo antes de adicionar o pedido.");
    seq=await Put(null,null,prompt);await Paste(h,title,seq,v.id,ticket);
   }
   if(!Ready(h,title)||ticket!=cancelId)return;
   if(!automatic){
    if(!await Authorize(false,"Confira o rascunho no ChatGPT",ticket)){Report("Envio cancelado. Confira o rascunho.");return;}
    A.Focus(h,"ChatGPT");await Task.Delay(225);
   }
   A.Say("Conferindo o envio… Ctrl + Alt + Esc interrompe.");
   var until=DateTime.UtcNow.AddSeconds(file==null?26:125);
   do{
    if(!Ready(h,title)||ticket!=cancelId)throw new Exception("O foco mudou ou você cancelou.");
    var snap=await ReadView(h,file);
    if(snap==null||snap.id!=v.id||snap.attachments>1||snap.draft!=Normal(prompt??""))break;
    if(Approved(snap,v.id,prompt,attachment)&&snap.send!=null){
     object p;
     if(!snap.send.TryGetCurrentPattern(InvokePattern.Pattern,out p)||!snap.send.Current.IsEnabled||!Ready(h,title)||ticket!=cancelId)break;
     requested=true;
     await Task.Run(()=>{if(Ready(h,title)&&ticket==cancelId)((InvokePattern)p).Invoke();});
     for(int i=0;i<9;i++){
      await Task.Delay(440);
      if(ticket!=cancelId||!Ready(h,title))break;
      var cleared=await ReadView(h);
      if(CleanDraft(cleared)){Report("Envio solicitado. O campo foi limpo. Confira a resposta no ChatGPT.");return;}
     }
     Report("Cliquei em Enviar uma vez. Confira se a mensagem apareceu.");return;
    }
    if(file!=null&&snap.attachments==0&&(until-DateTime.UtcNow).TotalSeconds<113)break;
    await Task.Delay(550);
   }while(DateTime.UtcNow<until);
   if(file!=null&&file==lastVideo&&automatic&&ticket==cancelId&&Ready(h,title)){
    Report("Não confirmei o vídeo. Preparando seis quadros para revisão local.");
    await MakeFrames(file,prompt==Commands.Script,false);return;
   }
   Report(file==null?"Confira o rascunho. Não confirmei o botão de envio.":"Não confirmei o vídeo. Confira o rascunho ou use Quadros da última gravação.");
  }catch(Exception e){
   if(ticket!=cancelId||A.closing)return;
   if(!pasted&&!requested){
    fallback=e.GetBaseException().Message;
   }else Report("Confira a conversa antes de repetir. "+e.GetBaseException().Message);
  }
  if(fallback!=null&&ticket==cancelId){
   try{await Put(img,file,prompt);Report(fallback+" Copiado para Ctrl + V.");}catch{Report("Não consegui copiar. Tente novamente.");}
  }
 }
}
}
