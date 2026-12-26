using System;
using System.Linq;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Media.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;
using Forms=System.Windows.Forms;
using D=System.Drawing;
[assembly:System.Reflection.AssemblyVersion("5.0.0.0")]
[assembly:System.Reflection.AssemblyProduct("Atalhos de conversa e gravação")]
partial class Atalhos {
    [DllImport("user32.dll",SetLastError=true)]static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint vk);
    [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr h,int id);
    [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr obj);
    static IntPtr hwnd;
    static Forms.NotifyIcon tray;
    static readonly List<int> registered=new List<int>();
    static EventWaitHandle wake;
    static RegisteredWaitHandle watch;
    static Window preview;
    static bool taking,background,previous;
    static Task<BitmapSource> pendingImage;
    static readonly string exe=System.Reflection.Assembly.GetExecutingAssembly().Location;
    const string startKey=@"Software\Microsoft\Windows\CurrentVersion\Run", valueName="AtalhosConversaOBS4";
    static bool FirstInstance(){
        bool first;
        var uid=System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;
        wake=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\AtalhosConversaOBS5_"+uid,out first);
        if(!first)wake.Set();
        else {
            EventWaitHandle old;
            if(EventWaitHandle.TryOpenExisting(@"Local\AtalhosConversaOBS4_"+uid,out old)){
                using(old)old.Set();
                previous=true;
            }
        }
        return first;
    }
    static void ShowPanel(){
        if(closing)return;
        if(preview!=null){preview.Activate();return;}
        win.Show();
        if(win.WindowState==WindowState.Minimized)win.WindowState=WindowState.Normal;
        win.Activate();SetForegroundWindow(hwnd);
    }
    static void HidePanel(){
        if(taking){ShowPanel();return;}
        if(tray!=null && tray.Visible)win.Hide();
        else win.WindowState=WindowState.Minimized;
    }
    static IntPtr KeyProc(IntPtr handle,int message,IntPtr id,IntPtr data,ref bool handled){
        if(message==0x312 && registered.Contains(id.ToInt32())){
            handled=true;
            win.Dispatcher.BeginInvoke(new Action(()=>{
                if(closing||taking||!win.IsEnabled)return;
                switch(id.ToInt32()){
                    case 41:Go(false,false);break;
                    case 42:TakeShot();break;
                    case 43:Go(true,false);break;
                    case 44:Recording(null);break;
                    case 45:BraveScene();break;
                    case 46:TakeShot(true);break;
                    case 47:FocusCommand();break;
                }
            }));
        }
        return IntPtr.Zero;
    }
    static void Startup(){
        var auto=Find<CheckBox>("Auto");
        string cmd="\""+exe+"\" --tray";
        try{
            using(var k=Registry.CurrentUser.OpenSubKey(startKey)){
                string current=k==null?null:k.GetValue(valueName) as string;
                auto.IsChecked=string.Equals(current,cmd,StringComparison.OrdinalIgnoreCase);
                if(current!=null&&auto.IsChecked!=true)
                    auto.Content="Usar esta versão ao entrar no Windows no lugar da anterior";
            }
        }catch{auto.IsEnabled=false;auto.ToolTip="O Windows bloqueou a leitura da inicialização.";}
        auto.Click+=(s,e)=>{
            try{
                using(var k=Registry.CurrentUser.CreateSubKey(startKey)){
                    if(auto.IsChecked==true)k.SetValue(valueName,cmd,RegistryValueKind.String);
                    else if(string.Equals(k.GetValue(valueName) as string,cmd,StringComparison.OrdinalIgnoreCase))k.DeleteValue(valueName,false);
                }
                auto.Content="Iniciar na bandeja ao entrar no Windows";
                Say(auto.IsChecked==true?"Vou iniciar na bandeja ao entrar no Windows.":"Inicialização automática desativada.");
            }catch{auto.IsChecked=auto.IsChecked!=true;Say("O Windows não permitiu salvar a opção.");}
        };
    }
    static readonly string[] names={"J","P","V","R","B","I","D"};
    static void RegisterAvailable(){
        var errors=new List<string>();
        for(int n=0;n<names.Length;n++){
            if(registered.Contains(41+n))continue;
            bool ctrl=n!=0&&n!=2;
            if(RegisterHotKey(hwnd,41+n,ctrl?0x4003u:0x4009u,(uint)names[n][0]))registered.Add(41+n);
            else errors.Add((ctrl?"Ctrl":"Win")+" + Alt + "+names[n]);
        }
        if(previous){
            EventWaitHandle old;
            previous=EventWaitHandle.TryOpenExisting(@"Local\AtalhosConversaOBS4_"+System.Security.Principal.WindowsIdentity.GetCurrent().User.Value,out old);
            if(previous)old.Dispose();
        }
        Find<TextBlock>("Shortcuts").Text=previous?
            "Feche o Atalhos antigo pelo X. A versão 5 vai recuperar as teclas liberadas.":
            errors.Count>0?"Atalhos ocupados neste PC — "+string.Join(", ",errors):
            "Na bandeja, os atalhos continuam ativos. O X fecha o aplicativo.";
    }
    static void DesktopInit(){
        win.MaxHeight=Math.Max(win.MinHeight,SystemParameters.WorkArea.Height);
        var shot=Find<Button>("Shot");
        shot.Click+=(s,e)=>TakeShot();
        Find<Button>("Hide").Click+=(s,e)=>HidePanel();
        Startup();
        win.SourceInitialized+=(s,e)=>{
            hwnd=new WindowInteropHelper(win).Handle;
            HwndSource.FromHwnd(hwnd).AddHook(KeyProc);
            RegisterAvailable();
            if(!testing&&registered.Count<names.Length){
                var retry=new DispatcherTimer{Interval=TimeSpan.FromSeconds(3)};
                retry.Tick+=(a,b)=>{
                    if(closing){retry.Stop();return;}
                    RegisterAvailable();
                    if(!previous&&registered.Count==names.Length)retry.Stop();
                    else if(!previous)retry.Interval=TimeSpan.FromSeconds(15);
                };
                retry.Start();
                win.Closed+=(a,b)=>retry.Stop();
            }
            try{
                var menu=new Forms.ContextMenuStrip();
                menu.Items.Add("Mostrar atalhos",null,(a,b)=>ShowPanel());
                menu.Items.Add("ChatGPT por voz",null,(a,b)=>Go(true,false));
                menu.Items.Add("Capturar tela",null,(a,b)=>TakeShot());
                menu.Items.Add("Print do Brave",null,(a,b)=>TakeShot(true));
                menu.Items.Add("Brave no OBS",null,(a,b)=>BraveScene());
                menu.Items.Add("Digitar ou ditar comando",null,(a,b)=>FocusCommand());
                menu.Items.Add("Ir ao ChatGPT",null,(a,b)=>Go(false,false));
                menu.Items.Add("Gravação do OBS",null,(a,b)=>Recording(null));
                menu.Items.Add(new Forms.ToolStripSeparator());
                menu.Items.Add("Sair",null,(a,b)=>win.Close());
                tray=new Forms.NotifyIcon{Icon=D.Icon.ExtractAssociatedIcon(exe),Text="ChatGPT e OBS • Atalhos",ContextMenuStrip=menu};
                tray.MouseClick+=(a,b)=>{if(b.Button==Forms.MouseButtons.Left)ShowPanel();};
                tray.Visible=true;
            }catch{if(tray!=null)tray.Dispose();tray=null;Find<Button>("Hide").Content="Minimizar";}
            if(!testing)watch=ThreadPool.RegisterWaitForSingleObject(wake,(a,b)=>win.Dispatcher.BeginInvoke(new Action(ShowPanel)),null,Timeout.Infinite,false);
        };
        win.Loaded+=(s,e)=>{if(background&&tray!=null&&!previous){background=false;HidePanel();}};
        win.Closed+=(s,e)=>{
            foreach(int id in registered)UnregisterHotKey(hwnd,id);
            if(watch!=null)watch.Unregister(null);
            if(wake!=null)wake.Dispose();
            if(tray!=null){tray.Visible=false;tray.ContextMenuStrip.Dispose();tray.Icon.Dispose();tray.Dispose();}
            if(preview!=null)preview.Close();
        };
    }
    static BitmapSource ToWpf(D.Bitmap pic){
        var h=pic.GetHbitmap();
        try{
            var bmp=Imaging.CreateBitmapSourceFromHBitmap(h,IntPtr.Zero,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
            bmp.Freeze();return bmp;
        }finally{DeleteObject(h);}
    }
    static BitmapSource Capture(D.Rectangle bounds){
        using(var bitmap=new D.Bitmap(bounds.Width,bounds.Height,D.Imaging.PixelFormat.Format32bppRgb)){
            using(var g=D.Graphics.FromImage(bitmap))g.CopyFromScreen(bounds.Location,D.Point.Empty,bounds.Size);
            return ToWpf(bitmap);
        }
    }
    static async void TakeShot(bool brave=false){
        if(taking||busy||closing||testing)return;
        taking=true;
        bool restore=win.IsVisible&&win.WindowState!=WindowState.Minimized;
        try{
            var screen=Forms.Screen.FromPoint(Forms.Cursor.Position);
            BitmapSource source;
            if(brave){
                if(pendingImage!=null&&!pendingImage.IsCompleted)
                    throw new InvalidOperationException("O Brave ainda não respondeu. Restaure a janela antes de repetir.");
                var target=SingleBrave(true);
                win.Hide();
                if(IsIconic(target)){
                    Focus(target,"brave");
                    await Task.Delay(480);
                }
                if(closing)return;
                var task=pendingImage=Task.Run(()=>BraveImage(target));
                if(await Task.WhenAny(task,Task.Delay(3300))!=task){
                    ReleaseImage(task);
                    throw new InvalidOperationException("O Brave demorou para responder. Restaure a janela e tente de novo.");
                }
                try{source=await task;}finally{pendingImage=null;}
            }else{
                var bounds=screen.Bounds;
                win.Hide();
                await Task.Delay(330);
                if(closing)return;
                source=Capture(bounds);
            }
            if(closing)return;
            preview=Preview(source,brave);
            preview.ShowDialog();
        }catch(Exception e){
            restore=true;Find<TextBlock>("Response").Text="A captura falhou. "+e.Message;
        }finally{
            preview=null;taking=false;
            if(!closing&&(restore||tray==null))ShowPanel();
        }
    }
    static async void ReleaseImage(Task<BitmapSource> task){
        try{await task;}catch{}finally{if(pendingImage==task)pendingImage=null;}
    }
    static Int32Rect Region(Point a,Point b,int w,int h){
        int x=Math.Min(w-1,Math.Max(0,(int)Math.Min(a.X,b.X)));
        int y=Math.Min(h-1,Math.Max(0,(int)Math.Min(a.Y,b.Y)));
        int r=Math.Min(w,(int)Math.Ceiling(Math.Max(a.X,b.X)));
        int t=Math.Min(h,(int)Math.Ceiling(Math.Max(a.Y,b.Y)));
        return new Int32Rect(x,y,Math.Max(1,r-x),Math.Max(1,t-y));
    }
    static Window Preview(BitmapSource source,bool brave=false){
        int w=source.PixelWidth,h=source.PixelHeight;
        var dialog=new Window{Title="Revisar captura",Width=Math.Min(940,SystemParameters.WorkArea.Width*.91),
            Height=Math.Min(675,SystemParameters.WorkArea.Height*.90),MinWidth=480,MinHeight=340,WindowStartupLocation=WindowStartupLocation.CenterScreen,
            Background=win.Background,Foreground=win.Foreground,FontFamily=win.FontFamily,FontSize=14,Resources=win.Resources};
        var panel=new DockPanel{Margin=new Thickness(18)};
        dialog.Content=panel;
        var title=new TextBlock{Text=(brave?"Brave":"Tela")+"  ·  Arraste sobre a imagem para recortar.",FontSize=19,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,8)};
        DockPanel.SetDock(title,Dock.Top);panel.Children.Add(title);
        var row=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};
        DockPanel.SetDock(row,Dock.Bottom);panel.Children.Add(row);
        var status=new TextBlock{Text="Confira o recorte. Anexar coloca a imagem no ChatGPT. Você envia a mensagem.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,0)};
        DockPanel.SetDock(status,Dock.Bottom);panel.Children.Add(status);
        var view=new Viewbox{Stretch=Stretch.Uniform};
        var canvas=new Canvas{Width=w,Height=h,Cursor=Cursors.Cross,ClipToBounds=true};
        view.Child=canvas;panel.Children.Add(view);
        canvas.Children.Add(new Image{Source=source,Width=w,Height=h});
        var box=new Border{BorderBrush=Brushes.Turquoise,BorderThickness=new Thickness(Math.Max(2,w/440)),Background=new SolidColorBrush(Color.FromArgb(35,40,245,220)),Visibility=Visibility.Hidden,IsHitTestVisible=false};
        canvas.Children.Add(box);
        Int32Rect area=new Int32Rect(0,0,w,h);
        Point start=new Point();
        canvas.MouseLeftButtonDown+=(s,e)=>{start=e.GetPosition(canvas);canvas.CaptureMouse();};
        Action<Point> select=end=>{
            area=Region(start,end,w,h);Canvas.SetLeft(box,area.X);Canvas.SetTop(box,area.Y);
            box.Width=area.Width;box.Height=area.Height;box.Visibility=Visibility.Visible;
            title.Text="Recorte de "+area.Width+" × "+area.Height+" pixels";
        };
        canvas.MouseMove+=(s,e)=>{if(canvas.IsMouseCaptured)select(e.GetPosition(canvas));};
        canvas.MouseLeftButtonUp+=(s,e)=>{if(canvas.IsMouseCaptured){select(e.GetPosition(canvas));canvas.ReleaseMouseCapture();}};
        Func<string,Button> add=text=>{var button=new Button{Content=text,Margin=new Thickness(4),Padding=new Thickness(12,9,12,9)};row.Children.Add(button);return button;};
        add("Cancelar").Click+=(s,e)=>dialog.Close();
        dialog.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape)dialog.Close();};
        add("Restaurar").Click+=(s,e)=>{box.Visibility=Visibility.Hidden;area=new Int32Rect(0,0,w,h);title.Text=(brave?"Brave":"Tela")+" • "+w+" × "+h+" pixels";};
        Action<bool> copy=chat=>{
            if(area.Width<5||area.Height<5){status.Text="Seleção pequena demais. Arraste novamente ou escolha Restaurar.";return;}
            try{
                var clip=new CroppedBitmap(source,area);clip.Freeze();
                Clipboard.SetImage(clip);imageSequence=GetClipboardSequenceNumber();
                dialog.Close();
                if(chat)win.Dispatcher.BeginInvoke(new Action(()=>Go(false,true)),DispatcherPriority.Background);
                Find<TextBlock>("Response").Text="Imagem copiada. Use Ctrl + V na conversa e confira antes de enviar.";
            }catch{status.Text="Não foi possível copiar. Tente novamente.";}
        };
        add("Copiar").Click+=(s,e)=>copy(false);
        dialog.PreviewKeyDown+=(s,e)=>{
            if(e.Key==Key.C&&Keyboard.Modifiers==ModifierKeys.Control){e.Handled=true;copy(false);}
        };
        var chatButton=add("Anexar ao ChatGPT");
        chatButton.Background=Brushes.Turquoise;chatButton.Foreground=Brushes.Black;chatButton.Click+=(s,e)=>copy(true);
        return dialog;
    }
    static string DesktopTest(){
        var rect=Region(new Point(240,200),new Point(12,20),200,190);
        if(rect.Width!=188||rect.Height!=170)throw new Exception("Recorte");
        using(var pic=new D.Bitmap(200,190)){
            using(var g=D.Graphics.FromImage(pic))g.Clear(D.Color.Cyan);
            var sample=ToWpf(pic);
            var window=Preview(sample);
            window.Measure(new Size(780,560));window.Arrange(new Rect(0,0,780,560));window.UpdateLayout();
            if(new CroppedBitmap(sample,rect).PixelWidth!=188)throw new Exception("Imagem");
            window.Close();
        }
        if(Environment.GetEnvironmentVariable("ATALHOS_TEST_RENDER")=="1"){
            win.UpdateLayout();
            var canvas=new RenderTargetBitmap((int)win.ActualWidth,(int)win.ActualHeight,96,96,PixelFormats.Pbgra32);
            canvas.Render(win);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(canvas));
            using(var output=File.Create("panel-test.png"))png.Save(output);
        }
        return "Prévia e recorte OK | Atalhos "+string.Join(",",registered)+" | Bandeja "+(tray!=null&&tray.Visible);
    }
}



