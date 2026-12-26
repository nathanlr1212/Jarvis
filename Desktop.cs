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
[assembly:System.Reflection.AssemblyVersion("3.0.0.0")]
[assembly:System.Reflection.AssemblyProduct("Jarvis Desktop")]
partial class Jarvis {
    [DllImport("user32.dll",SetLastError=true)]static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint vk);
    [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr h,int id);
    [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr obj);
    static IntPtr hwnd;
    static Forms.NotifyIcon tray;
    static readonly List<int> registered=new List<int>();
    static EventWaitHandle wake;
    static RegisteredWaitHandle watch;
    static Window preview;
    static bool taking,background;
    static readonly string exe=System.Reflection.Assembly.GetExecutingAssembly().Location;
    const string startKey=@"Software\Microsoft\Windows\CurrentVersion\Run", valueName="JarvisDesktop3";
    static bool FirstInstance(){
        bool first;
        wake=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\JarvisDesktop3_"+System.Security.Principal.WindowsIdentity.GetCurrent().User.Value,out first);
        if(!first)wake.Set();
        return first;
    }
    static void ShowPanel(){
        if(closing)return;
        if(preview!=null){preview.Activate();return;}
        win.Show();
        if(win.WindowState==WindowState.Minimized)win.WindowState=WindowState.Normal;
        win.Activate();SetForegroundWindow(hwnd);input.Focus();
    }
    static void HidePanel(){
        if(listening||taking){ShowPanel();return;}
        if(tray!=null && tray.Visible)win.Hide();
        else win.WindowState=WindowState.Minimized;
    }
    static void Toggle(){
        if(win.IsVisible&&win.IsActive&&win.WindowState!=WindowState.Minimized)HidePanel();
        else ShowPanel();
    }
    static void Talk(){
        ShowPanel();
        if(mic.IsEnabled)mic.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
    static IntPtr KeyProc(IntPtr handle,int message,IntPtr id,IntPtr data,ref bool handled){
        if(message==0x312 && registered.Contains(id.ToInt32())){
            handled=true;
            win.Dispatcher.BeginInvoke(new Action(()=>{
                if(closing||taking||!win.IsEnabled)return;
                switch(id.ToInt32()){
                    case 41:Toggle();break;
                    case 42:TakeShot();break;
                    case 43:Talk();break;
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
                auto.IsChecked=k!=null && string.Equals(k.GetValue(valueName) as string,cmd,StringComparison.OrdinalIgnoreCase);
            }
        }catch{auto.IsEnabled=false;auto.ToolTip="O Windows bloqueou a leitura da inicialização.";}
        auto.Click+=(s,e)=>{
            try{
                using(var k=Registry.CurrentUser.CreateSubKey(startKey)){
                    if(auto.IsChecked==true)k.SetValue(valueName,cmd,RegistryValueKind.String);
                    else if(string.Equals(k.GetValue(valueName) as string,cmd,StringComparison.OrdinalIgnoreCase))k.DeleteValue(valueName,false);
                }
                Say(auto.IsChecked==true?"Vou iniciar na bandeja ao entrar no Windows.":"Inicialização automática desativada.");
            }catch{auto.IsChecked=auto.IsChecked!=true;Say("O Windows não permitiu salvar a opção.");}
        };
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
            var errors=new List<string>();
            string[] names={"J","P","V"};
            for(int n=0;n<names.Length;n++){
                if(RegisterHotKey(hwnd,41+n,n==1?0x4003u:0x4009u,(uint)names[n][0]))registered.Add(41+n);
                else errors.Add((n==1?"Ctrl":"Win")+" + Alt + "+names[n]);
            }
            if(errors.Count>0)Find<TextBlock>("Shortcuts").Text="Atalho indisponível neste PC: "+string.Join(", ",errors);
            try{
                var menu=new Forms.ContextMenuStrip();
                menu.Items.Add("Mostrar Jarvis",null,(a,b)=>ShowPanel());
                menu.Items.Add("Falar um comando",null,(a,b)=>Talk());
                menu.Items.Add("Capturar tela",null,(a,b)=>TakeShot());
                menu.Items.Add("Abrir ChatGPT",null,(a,b)=>OpenChat());
                menu.Items.Add(new Forms.ToolStripSeparator());
                menu.Items.Add("Sair",null,(a,b)=>win.Close());
                tray=new Forms.NotifyIcon{Icon=D.Icon.ExtractAssociatedIcon(exe),Text="Jarvis 3.0",ContextMenuStrip=menu};
                tray.MouseClick+=(a,b)=>{if(b.Button==Forms.MouseButtons.Left)ShowPanel();};
                tray.Visible=true;
            }catch{if(tray!=null)tray.Dispose();tray=null;Find<Button>("Hide").Content="Minimizar";}
            if(!testing)watch=ThreadPool.RegisterWaitForSingleObject(wake,(a,b)=>win.Dispatcher.BeginInvoke(new Action(ShowPanel)),null,Timeout.Infinite,false);
        };
        win.Loaded+=(s,e)=>{if(background&&tray!=null){background=false;HidePanel();}};
        win.Closed+=(s,e)=>{
            foreach(int id in registered)UnregisterHotKey(hwnd,id);
            if(watch!=null)watch.Unregister(null);
            if(wake!=null)wake.Dispose();
            if(tray!=null){tray.Visible=false;tray.ContextMenuStrip.Dispose();tray.Icon.Dispose();tray.Dispose();}
            if(preview!=null)preview.Close();
        };
    }
    static void OpenChat(){
        if(listening){ShowPanel();note.Text="Pare o microfone local antes de conversar.";return;}
        End(speaker);speaker=null;
        OpenPage("https://chatgpt.com/");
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
    static async void TakeShot(){
        if(taking||listening||busy||closing||testing)return;
        taking=true;
        bool restore=win.IsVisible&&win.WindowState!=WindowState.Minimized;
        try{
            var screen=Forms.Screen.FromPoint(Forms.Cursor.Position);
            win.Hide();
            await Task.Delay(330);
            if(closing)return;
            var source=Capture(screen.Bounds);
            preview=Preview(source);
            preview.ShowDialog();
        }catch(Exception e){
            restore=true;Find<TextBlock>("Response").Text="A captura falhou. "+e.Message;
        }finally{
            preview=null;taking=false;
            if(!closing&&(restore||tray==null))ShowPanel();
        }
    }
    static Int32Rect Region(Point a,Point b,int w,int h){
        int x=Math.Min(w-1,Math.Max(0,(int)Math.Min(a.X,b.X)));
        int y=Math.Min(h-1,Math.Max(0,(int)Math.Min(a.Y,b.Y)));
        int r=Math.Min(w,(int)Math.Ceiling(Math.Max(a.X,b.X)));
        int t=Math.Min(h,(int)Math.Ceiling(Math.Max(a.Y,b.Y)));
        return new Int32Rect(x,y,Math.Max(1,r-x),Math.Max(1,t-y));
    }
    static Window Preview(BitmapSource source){
        int w=source.PixelWidth,h=source.PixelHeight;
        var dialog=new Window{Title="Jarvis  •  Revisar captura",Width=Math.Min(940,SystemParameters.WorkArea.Width*.91),
            Height=Math.Min(675,SystemParameters.WorkArea.Height*.90),MinWidth=480,MinHeight=340,WindowStartupLocation=WindowStartupLocation.CenterScreen,
            Background=win.Background,Foreground=win.Foreground,FontFamily=win.FontFamily,FontSize=14,Resources=win.Resources};
        var panel=new DockPanel{Margin=new Thickness(18)};
        dialog.Content=panel;
        var title=new TextBlock{Text="Arraste sobre a imagem para recortar.",FontSize=19,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,8)};
        DockPanel.SetDock(title,Dock.Top);panel.Children.Add(title);
        var row=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};
        DockPanel.SetDock(row,Dock.Bottom);panel.Children.Add(row);
        var status=new TextBlock{Text="Nada enviado. Após copiar, use Ctrl + V no chat e confira antes de enviar.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,0)};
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
        add("Tela inteira").Click+=(s,e)=>{box.Visibility=Visibility.Hidden;area=new Int32Rect(0,0,w,h);title.Text="Tela inteira • "+w+" × "+h+" pixels";};
        Action<bool> copy=chat=>{
            if(area.Width<5||area.Height<5){status.Text="Seleção pequena demais. Arraste novamente ou escolha Tela inteira.";return;}
            try{
                var clip=new CroppedBitmap(source,area);clip.Freeze();
                Clipboard.SetImage(clip);
                dialog.Close();
                if(chat)win.Dispatcher.BeginInvoke(new Action(OpenChat),DispatcherPriority.Background);
                Find<TextBlock>("Response").Text="Imagem copiada. Use Ctrl + V na conversa e confira antes de enviar.";
            }catch{status.Text="Não foi possível copiar. Tente novamente.";}
        };
        add("Copiar").Click+=(s,e)=>copy(false);
        var chatButton=add("Copiar e abrir ChatGPT");
        chatButton.Background=Brushes.Turquoise;chatButton.Foreground=Brushes.Black;chatButton.Click+=(s,e)=>copy(true);
        return dialog;
    }
    static string DesktopTest(){
        if(Parse("Jarvis, tira um print da tela.")!=5||Parse("não tire print")!=-1||Parse("abrir ChatGPT")!=6)throw new Exception("Comandos da versão 3");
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
        if(Environment.GetEnvironmentVariable("JARVIS_TEST_RENDER")=="1"){
            win.UpdateLayout();
            var canvas=new RenderTargetBitmap((int)win.ActualWidth,(int)win.ActualHeight,96,96,PixelFormats.Pbgra32);
            canvas.Render(win);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(canvas));
            using(var output=File.Create("panel-test.png"))png.Save(output);
        }
        return "Prévia e recorte OK | Atalhos "+string.Join(",",registered)+" | Bandeja "+(tray!=null&&tray.Visible);
    }
}


