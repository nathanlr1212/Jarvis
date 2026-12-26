using System;
using System.IO;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Input;
using A=Atalhos;
using Dict=System.Collections.Generic.Dictionary<string,object>;
partial class Atalhos {
 public static partial class Mesa{
  sealed class Sample{
   public long stamp,source;
   public string encoded,metrics,profile;
   public bool live;
   public BitmapSource pixels;
  }
  static Sample latest;
  static long lastStamp;
  static bool approving;
  static void InitVision(){
   Bind("VisionHome",ConnectVision);Bind("VisionConnect",ConnectVision);
   Bind("VisionStop",StopShare);Bind("FrameChat",AttachFrame);
   B("FrameChat").IsEnabled=false;
   var gate=new CheckBox{Content="get_telinha_frame · sessão Telinha",ToolTip="Exclusivo do botão Conectar Telinha + MCP. Desmarcar encerra a sessão.",IsEnabled=false};
   grants.Add("get_telinha_frame",gate);
   Find<ListBox>("Grants").Items.Insert(0,gate);
   gate.Unchecked+=(s,e)=>{if(limited)RevokeMcp();};
  }
  static void ConnectVision(){
   if(A.testing||Busy)return;
   Tab(1);A.ShowPanel();
   if(engine!=null&&!engine.HasExited){
    Alert(VisionMode?"O Telinha já está aberto. Confira a prévia e escolha Anexar ao ChatGPT.":"Encerre o Telinha antes de trocar de modo.");return;
   }
   if(secret!=null){Alert("Revogue a sessão MCP anterior em Automações antes de conectar.");return;}
   try{
    grants["get_telinha_frame"].IsEnabled=true;grants["get_telinha_frame"].IsChecked=true;
    StartMcp(true);StartEngine(true,false);
    Set("VisionStatus","Escolha Compartilhar tela na janela do Telinha e selecione a fonte. Não precisa de convite ou chave.");
    Set("McpInfo","Sessão local · apenas Telinha · até 30 min");
   }catch(Exception e){StopShare();Report("Falha ao abrir o Telinha. "+e.GetBaseException().Message);}
  }
  static BitmapSource DecodeJpeg(string encoded){
   if(encoded==null||encoded.Length<20||encoded.Length>880000||!encoded.StartsWith("/9j/"))throw new InvalidDataException();
   var bytes=Convert.FromBase64String(encoded);
   using(var s=new MemoryStream(bytes,false)){
    var d=new JpegBitmapDecoder(s,BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnDemand);
    var first=d.Frames[0];int w=first.PixelWidth,h=first.PixelHeight;
    if(w<1||h<1||w>1440||h>900)throw new InvalidDataException();
    var convert=new FormatConvertedBitmap(first,PixelFormats.Bgr24,null,0);
    var pixels=new byte[w*h*3];convert.CopyPixels(pixels,w*3,0);
    var pic=BitmapSource.Create(w,h,96,96,PixelFormats.Bgr24,null,pixels,3*w);
    pic.Freeze();return pic;
   }
  }
  static Sample DecodePulse(string line){
   if(line.Length>910000)throw new InvalidDataException();
   var j=Json().Deserialize<Dict>(line);
   var packet=new Sample{stamp=Convert.ToInt64(j["stamp"]),source=Convert.ToInt64(j["source"]),live=(bool)j["live"],
    metrics=j["peers"]+" assistindo · "+((bool)j["audio"]?"com áudio":"sem áudio")+"   "+j["metrics"],
    profile=(string)j["profile"],encoded=(string)j["frame"]};
   if(packet.live&&packet.source>0&&packet.encoded!="")packet.pixels=DecodeJpeg(packet.encoded);
   return packet;
  }
  static long Millis(){return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();}
  static bool Fresh(long stamp){var age=Millis()-stamp;return age>=-500&&age<=3800;}
  static bool Current(){return latest!=null&&limited&&secret!=null&&VisionMode&&live&&engine!=null&&!engine.HasExited&&Fresh(latest.stamp)&&!A.closing;}
  static void ClearImage(){
   latest=null;Find<Image>("SourceImage").Source=null;B("FrameChat").IsEnabled=false;
   Find<TextBlock>("NoFrame").Visibility=Visibility.Visible;
   Set("VisionStatus",VisionMode?"Sem imagem atual. Confira a fonte e a opção Prévia no JARVIS.":"Desligado · nenhum quadro disponível");
  }
  static void AcceptPulse(Sample p){
   if(p.stamp<=lastStamp)return;
   if(!Fresh(p.stamp)){ClearImage();return;}
   lastStamp=p.stamp;pulse=DateTime.UtcNow;live=p.live;quality=p.profile;
   streamInfo=live?"● Telinha · "+p.metrics:"Telinha aberto · aguardando seleção";
   Set("StreamInfo",streamInfo);
   if(!VisionMode)return;
   if(latest!=null&&(latest.source!=p.source||!p.live))cancelId++;
   if(p.pixels==null||!limited){ClearImage();return;}
   latest=p;
   Find<Image>("SourceImage").Source=p.pixels;B("FrameChat").IsEnabled=true;
   Find<TextBlock>("NoFrame").Visibility=Visibility.Collapsed;
   Set("VisionStatus","●  Fonte ativa   ·   "+p.pixels.PixelWidth+" × "+p.pixels.PixelHeight+"   ·   "+DateTime.Now.ToString("HH:mm:ss")+"   ·   MCP local, só com aprovação");
  }
  static object ApproveFrame(int session){
   if(!limited||!Current()||approving||session!=lease)throw new InvalidOperationException("Nenhuma imagem atual autorizada. Selecione a fonte no Telinha.");
   var captured=latest;
   var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(180)};
   approving=true;
   try{
    Func<bool> valid=()=>session==lease&&Current()&&captured.source==latest.source&&grants["get_telinha_frame"].IsChecked==true;
    if(A.testing){
     if(!testingFrames||captured.encoded!=fixtureJpeg||!testConsent)throw new InvalidOperationException("Recusado no teste.");
    }else{
     var layout=new DockPanel{Margin=new Thickness(18)};
     var popup=new Window{Title="JARVIS 7.1 • Imagem solicitada",Topmost=true,Width=Math.Min(840,SystemParameters.WorkArea.Width*.88),Height=Math.Min(640,SystemParameters.WorkArea.Height*.84),Content=layout,Background=Ink("#0D1730"),WindowStartupLocation=WindowStartupLocation.CenterScreen};
     var title=new TextBlock{Text="Liberar esta imagem para o cliente MCP local?",Foreground=Brushes.White,FontWeight=FontWeights.SemiBold,FontSize=20,Margin=new Thickness(2,0,0,7)};
     var subtitle=new TextBlock{Text="Apenas este quadro. O cliente poderá encaminhá-lo ao ChatGPT. Recuse se você não fez o pedido.",TextWrapping=TextWrapping.Wrap,Foreground=Ink("#B9CFF2"),Margin=new Thickness(2,0,2,12)};
     DockPanel.SetDock(title,Dock.Top);layout.Children.Add(title);DockPanel.SetDock(subtitle,Dock.Top);layout.Children.Add(subtitle);
     var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};
     var no=new Button{Content="Cancelar   ·   Esc",Margin=new Thickness(6),Style=(Style)W.FindResource(typeof(Button))};
     var yes=new Button{Content="Liberar este quadro",Background=Ink("#3956CE"),Margin=new Thickness(6),Style=(Style)W.FindResource(typeof(Button))};
     no.Click+=(s,e)=>popup.DialogResult=false;yes.Click+=(s,e)=>popup.DialogResult=true;
     popup.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape)popup.DialogResult=false;};
     actions.Children.Add(no);actions.Children.Add(yes);DockPanel.SetDock(actions,Dock.Bottom);layout.Children.Add(actions);
     layout.Children.Add(new Image{Source=captured.pixels,Stretch=Stretch.Uniform});
     var watch=Stopwatch.StartNew();timer.Tick+=(s,e)=>{if(!valid()||watch.Elapsed.TotalSeconds>=25)popup.Close();};timer.Start();
     if(popup.ShowDialog()!=true)throw new InvalidOperationException("Imagem recusada ou autorização expirada.");
    }
    if(!valid())throw new InvalidOperationException("A fonte mudou ou foi desligada.");
    return new{type="image",mimeType="image/jpeg",data=captured.encoded};
   }finally{timer.Stop();approving=false;}
  }
  static async void AttachFrame(){
   if(Busy||approving||A.testing)return;
   if(!Current()){Report("Abra Tela ao vivo e conecte o Telinha + MCP antes de anexar.");return;}
   var shot=latest;int ticket=cancelId;int session=lease;
   occupied=true;
   try{
    if(ticket==cancelId&&session==lease&&Current())await Draft(shot.pixels,null,null);
   }catch(Exception ex){Report("Não foi possível preparar o quadro. "+ex.GetBaseException().Message);}
   finally{occupied=false;}
  }
 }
}
