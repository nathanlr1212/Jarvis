using System;
using System.Linq;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Threading;
using System.Windows.Media;
using Microsoft.Win32;

partial class Jarvis {
    static Window win;
    static TextBox input;
    static bool busy;
    static string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    static string config = Path.Combine(local, "JarvisDesktop");
    static T Find<T>(string name) where T:FrameworkElement { return (T)win.FindName(name); }
    static void Say(string s) { Find<TextBlock>("Response").Text = s; if(s!="Verificando a abertura…")Speak(s); }
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr handle);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr handle, int mode);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr handle);
    static readonly int session = Process.GetCurrentProcess().SessionId;
    static bool Active(string name, bool focus=false) {
        bool any = false;
        foreach (var p in Process.GetProcessesByName(name)) using(p) {
            try {
                if (p.SessionId != session) continue;
                any = true;
                if (!focus) continue;
                var h=p.MainWindowHandle;
                if(h!=IntPtr.Zero) {
                    if(IsIconic(h)) ShowWindowAsync(h,9);
                    SetForegroundWindow(h);
                    return true;
                }
            } catch (InvalidOperationException) {} catch (System.ComponentModel.Win32Exception) {}
        }
        return !focus && any;
    }
    class Target {
        public string label, process, path, state;
        public bool discord;
        string setting;
        public Target(bool d) {
            discord=d; label=d?"Discord":"OBS"; process=d?"Discord":"obs64"; state=d?"StateD":"StateO";
            setting=Path.Combine(config,process+".txt");
            path=d?Path.Combine(local,@"Discord\Update.exe"):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"obs-studio\bin\64bit\obs64.exe");
            try {
                if(File.Exists(setting)) {
                    string custom=File.ReadAllText(setting).Trim();
                    if(Valid(custom)) path=custom;
                }
            } catch(IOException) {} catch(UnauthorizedAccessException) {}
            if(d && (!File.Exists(path) || Path.GetFileName(path)=="Update.exe")) {
                try {
                    string root=Path.Combine(local,"Discord");
                    var exe=Directory.GetDirectories(root,"app-*").Select(x=>Path.Combine(x,"Discord.exe")).Where(File.Exists).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
                    if(exe!=null) path=exe;
                } catch(IOException) {} catch(UnauthorizedAccessException) {}
            }
        }
        bool Valid(string s) {
            return Path.IsPathRooted(s) && File.Exists(s) && string.Equals(Path.GetFileName(s),process+".exe",StringComparison.OrdinalIgnoreCase);
        }
        public void Pick() {
            var file = new OpenFileDialog {Title="Selecione "+process+".exe",Filter=label+"|"+process+".exe",CheckFileExists=true};
            if(file.ShowDialog(win)!=true) return;
            if(!Valid(file.FileName)) {Say("Selecione o arquivo "+process+".exe.");return;}
            path=file.FileName;
            try {
                Directory.CreateDirectory(config);
                File.WriteAllText(setting,path);
                Say(label+" localizado. Clique em Abrir para testar.");
            } catch(Exception e) {Say("Caminho válido nesta sessão. Falha ao salvar: "+e.Message);}
            Refresh();
        }
        public void Refresh() {
            var el=Find<TextBlock>(state);
            bool running=Active(process);
            el.Text=running?"●  Em execução":File.Exists(path)?"Disponível":"Use Localizar";
            el.Foreground=running?Brushes.Turquoise:File.Exists(path)?Brushes.LightSteelBlue:Brushes.Orange;
            el.ToolTip=path;
        }
        public async Task<string> Launch() {
            try {
                if(Active(process,true)) return label+" já está aberto.";
                bool wasRunning=Active(process);
                if(wasRunning && !discord) return "OBS em execução. Confira a bandeja do Windows.";
                if(wasRunning && discord && !Environment.UserInteractive) return "Discord em execução.";
                if(!File.Exists(path)) return label+" não encontrado. Use Localizar.";
                string args=discord && Path.GetFileName(path).Equals("Update.exe",StringComparison.OrdinalIgnoreCase)?"--processStart Discord.exe":"";
                var info=new ProcessStartInfo(path,args){WorkingDirectory=Path.GetDirectoryName(path),UseShellExecute=true};
                using(var p=Process.Start(info)) {
                    for(int i=0;i<30;i++) {
                        await Task.Delay(400);
                        if(i>=2 && Active(process,true)) return label+" aberto.";
                        if(p!=null && p.HasExited && p.ExitCode!=0 && !Active(process))
                            return label+" fechou (0x"+p.ExitCode.ToString("X8")+"). Teste pelo menu Iniciar.";
                        if(wasRunning && i>=6) break;
                    }
                    if(Active(process)) return label+" em execução. Confira a bandeja.";
                    return "Não confirmei a abertura do "+label+". Use Localizar.";
                }
            } catch(Exception e) {
                if(Active(process))return label+" em execução. Confira a bandeja.";
                return label+": "+e.Message;
            }
        }
    }
    static Target d,o;
    static int Parse(string text) {
        string q=Regex.Replace(text.ToLowerInvariant().Normalize(NormalizationForm.FormD),@"\p{Mn}",""); 
        q=Regex.Replace(q,@"[^a-z0-9]+"," ").Trim();
        if(Regex.IsMatch(q,@"\b(nao|nem|pare|parar|fecha|feche|fechar|cancele|cancelar|cancela|sem|exceto)\b"))return -1;
        if(Regex.IsMatch(q,@"^(jarvis )?(capturar|capture|captura) (a )?tela$"))return 5;
        if(Regex.IsMatch(q,@"^(jarvis )?((tira|tire|tirar|faz|faca|fazer|captura|capturar|capture) )?((um|uma|a) )?(print|captura de tela|screenshot)( da tela)?( por favor)?$"))return 5;
        if(Regex.IsMatch(q,@"^(jarvis )?(abrir |abre |abra |conversar com o |falar com o )?chat ?g ?p ?t$"))return 6;
        if(Regex.IsMatch(q,@"\b(hora|horas|horario)\b"))return 4;
        if(Regex.IsMatch(q,@"\b(prepara|prepare|preparar|modo)\b.*\b(gravacao|gravar)\b"))return 3;
        if(!Regex.IsMatch(q,@"\b(abrir|abre|abra|iniciar|inicia|inicie|liga|ligar)\b")&&!Regex.IsMatch(q,@"^(jarvis )?(discord|o *b *s( studio)?)$"))return 0;
        return (Regex.IsMatch(q,@"\b(discor[dt]|dis cord)\b")?1:0) | (Regex.IsMatch(q,@"\bo *b *s\b")?2:0);
    }
    static async Task Execute(string text) {
        if(busy||listening)return;
        if(Regex.IsMatch(text.Trim(),@"^(oi|olá|ola)(,? jarvis)?[!.?]*$",RegexOptions.IgnoreCase)){Say("Oi! Estou aqui. O que você quer abrir?");input.Clear();return;}
        int action=Parse(text);
        if(action==-1){Say("Comando cancelado. Nenhum programa foi aberto.");return;}
        if(action==0){Say("Para conversar, clique em Abrir ChatGPT e escolha Iniciar voz.");return;}
        input.Clear();
        if(action==5){TakeShot();return;}
        if(action==6){OpenChat();return;}
        if(action==4){Say("Agora são "+DateTime.Now.ToString("HH:mm")+".");return;}
        busy=true;
        var buttons=new[]{"Both","Discord","Obs","PickD","PickO","Send"}.Select(Find<Button>).ToArray();
        foreach(var b in buttons)b.IsEnabled=false;
        try {
            Say("Verificando a abertura…");
            var result=await Task.WhenAll(new[]{d,o}.Where(t=>(action & (t.discord?1:2))!=0).Select(t=>t.Launch()));
            Say(string.Join(" ",result));
        } finally {
            busy=false;
            foreach(var b in buttons)b.IsEnabled=true;
            Refresh();
        }
    }
    static void Refresh() {
        Find<TextBlock>("Clock").Text=DateTime.Now.ToString("HH:mm");
        d.Refresh();o.Refresh();
    }
    static void Init() {
        using(var stream=typeof(Jarvis).Assembly.GetManifestResourceStream("Main.xaml"))win=(Window)XamlReader.Load(stream);
        VoiceInit();DesktopInit();
        d=new Target(true);o=new Target(false);
        input=Find<TextBox>("Input");
        input.TextChanged+=(s,e)=>Find<TextBlock>("Hint").Visibility=input.Text.Length==0?Visibility.Visible:Visibility.Hidden;
        input.KeyDown+=async(s,e)=>{if(e.Key==Key.Enter){e.Handled=true;await Execute(input.Text);}};
        Find<Button>("Send").Click+=async(s,e)=>await Execute(input.Text);
        Find<Button>("Discord").Click+=async(s,e)=>await Execute("abrir Discord");
        Find<Button>("Obs").Click+=async(s,e)=>await Execute("abrir OBS");
        Find<Button>("Both").Click+=async(s,e)=>await Execute("preparar gravação");
        Find<Button>("PickD").Click+=(s,e)=>d.Pick();
        Find<Button>("PickO").Click+=(s,e)=>o.Pick();
        var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(4)};
        timer.Tick+=(s,e)=>{if(win.IsVisible)Refresh();};timer.Start();Refresh();
        win.Loaded+=(s,e)=>input.Focus();
    }
    [STAThread] static int Main(string[] args) {
        bool test=args.Contains("--test")||args.Contains("--test-launch");
        try {
            if(!test&&!FirstInstance())return 0;
            background=args.Contains("--tray");
            var app=new Application();
            testing=test;Init();
            if(test) {
                if(Parse("não abra o OBS")!=-1||Parse("preparar gravação")!=3||Parse("abre discord e o b s")!=3||Parse("obs")!=2||Parse("Que horas são?")!=4||Parse("Discord")!=1||Parse("apagar arquivos")!=0)throw new Exception("Parser");
                win.ContentRendered+=async(s,e)=>{
                    await ListDevices();
                    string extra="";
                    try{extra=DesktopTest();}catch(Exception err){extra=err.ToString();}
                    if(args.Contains("--audio-test")){
                        using(var p=Worker("test")){extra+=" | "+await p.StandardOutput.ReadToEndAsync();}
                        using(var p=Worker("speak")){
                            var bytes=Encoding.UTF8.GetBytes("Olá. Teste de voz do Jarvis.");
                            p.StandardInput.BaseStream.Write(bytes,0,bytes.Length);p.StandardInput.Close();
                            await Task.Run(()=>p.WaitForExit());extra+=" Saída "+p.ExitCode;
                        }
                    }
                    await Execute("que horas são?");
                    if(args.Contains("--test-launch"))await Execute("preparar gravação");
                    File.WriteAllText("test-result.txt",keys.Count+" entradas | "+Find<TextBlock>("Response").Text+" | "+Find<TextBlock>("StateD").Text+" | "+Find<TextBlock>("StateO").Text+" | "+extra);
                    win.Close();
                };
            }
            return app.Run(win);
        } catch(Exception e) {
            if(test)File.WriteAllText("test-result.txt",e.ToString());
            else MessageBox.Show(e.GetBaseException().Message,"Erro ao abrir Jarvis");
            return 1;
        }
    }
}





