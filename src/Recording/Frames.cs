using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Threading.Tasks;
using A=Atalhos;
partial class Atalhos {
public static partial class Mesa{
 static BitmapSource recentSheet;
 static async void Frames(){
  if(Busy)return;
  occupied=true;try{
   var pick=new Microsoft.Win32.OpenFileDialog{Title="Escolha um vídeo local para resumir em seis imagens",Filter="Vídeos|*.mp4;*.m4v;*.mov;*.mkv;*.webm;*.avi",CheckFileExists=true};
   if(pick.ShowDialog()!=true)return;
   await MakeFrames(pick.FileName,true,false);
  }catch(Exception e){Report(e.Message);}finally{occupied=false;}
 }
 static async Task MakeFrames(string path,bool script,bool automatic,bool onlyExtract=false){
  int id=cancelId;
  var player=new MediaPlayer();
  try{
   if(path.StartsWith(@"\\")||new DriveInfo(Path.GetPathRoot(path)).DriveType!=DriveType.Fixed||(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new Exception("Escolha um vídeo salvo no disco local.");
   var ready=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
   player.MediaOpened+=(s,e)=>ready.TrySetResult(true);
   player.MediaFailed+=(s,e)=>ready.TrySetResult(false);
   player.ScrubbingEnabled=true;player.IsMuted=true;player.Volume=0;
   A.Say("Lendo o vídeo localmente…");
   player.Open(new Uri(path,UriKind.Absolute));
   if(await Task.WhenAny(ready.Task,Task.Delay(7000))!=ready.Task||!await ready.Task||!player.NaturalDuration.HasTimeSpan||player.NaturalVideoWidth==0||player.NaturalVideoHeight==0)throw new Exception("O Windows não leu o vídeo. Experimente uma cópia em MP4 com vídeo H.264.");
   var duration=player.NaturalDuration.TimeSpan.TotalSeconds;
   if(duration<=0)throw new Exception("Duração inválida.");
   int width=880,height=(int)Math.Round(Math.Min(780,Math.Max(340,width*(double)player.NaturalVideoHeight/player.NaturalVideoWidth)));
   double scale=Math.Min(width/(double)player.NaturalVideoWidth,height/(double)player.NaturalVideoHeight);
   var w=player.NaturalVideoWidth*scale;var ht=player.NaturalVideoHeight*scale;
   var result=new RenderTargetBitmap((width+8)*2+8,(height+42)*3+8,96,96,PixelFormats.Pbgra32);
   player.Play();await Task.Delay(140);player.Pause();
   for(int i=0;i<6;i++){
    if(A.closing||id!=cancelId)return;
    A.Say("Preparando quadro "+(i+1)+" de 6…");
    var pos=TimeSpan.FromSeconds(duration*(i+.5)/6);
    player.Position=pos;
    await Task.Delay(530);
    var visual=new DrawingVisual();double x=8+(i%2)*(width+8),y=8+(i/2)*(height+42);
    using(var g=visual.RenderOpen()){
     g.DrawRectangle(Ink("#141F2B"),null,new Rect(x,y,width,height+34));
     g.DrawVideo(player,new Rect(x+(width-w)/2,y+(height-ht)/2,w,ht));
     g.DrawText(new FormattedText("0"+(i+1)+"    ·    "+pos.ToString(@"hh\:mm\:ss\.f"),System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI"),18,Ink("#9BEAD8"),1.0),new Point(x+10,y+height+5));
    }
    result.Render(visual);
   }
   player.Close();result.Freeze();
   if(id!=cancelId)return;
   recentSheet=result;
   if(onlyExtract)return;
   string prompt="Estes são seis quadros do vídeo em ordem, sem o áudio. "+(script?Commands.Script:"Analise o que está acontecendo e me ajude com o que aparece no vídeo.");
   if(automatic){await Draft(result,null,prompt,true);return;}
   var preview=new Window{Title="Conferir seis quadros • "+Path.GetFileName(path),Width=Math.Min(SystemParameters.WorkArea.Width*.89,940),Height=SystemParameters.WorkArea.Height*.84,WindowStartupLocation=WindowStartupLocation.CenterScreen,Background=Ink("#0B131F"),Topmost=true};
   var grid=new System.Windows.Controls.DockPanel{Margin=new Thickness(12)};
   var btn=new System.Windows.Controls.Button{Content="Anexar os seis quadros",FontSize=16,Padding=new Thickness(10),Margin=new Thickness(0,8,0,0),Foreground=Ink("#082C22"),Background=Ink("#82EBCD"),Style=(Style)W.FindResource(typeof(System.Windows.Controls.Button))};
   btn.Click+=(s,e)=>preview.DialogResult=true;System.Windows.Controls.DockPanel.SetDock(btn,System.Windows.Controls.Dock.Bottom);
   grid.Children.Add(btn);grid.Children.Add(new System.Windows.Controls.Image{Source=result,Stretch=Stretch.Uniform});
   preview.Content=grid;preview.PreviewKeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Escape)preview.Close();};
   A.Say("Confira se os seis quadros representam o vídeo antes de anexar.");
   if(preview.ShowDialog()==true)await Draft(result,null,prompt);
  }catch(Exception ex){Alert(ex.GetBaseException().Message);}
  finally{player.Close();}
 }
}

}
