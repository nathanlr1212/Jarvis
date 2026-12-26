using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Threading;
using System.Windows.Markup;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Linq;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using Forms=System.Windows.Forms;

partial class Atalhos {
    static Window win;
    static bool busy,testing;
    static volatile bool closing;
    static T Find<T>(string name) where T:FrameworkElement {return (T)win.FindName(name);}
    static void Say(string s){Find<TextBlock>("Response").Text=s;}
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h,int how);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
    delegate bool WindowVisitor(IntPtr h,IntPtr param);
    [DllImport("user32.dll")] static extern bool EnumWindows(WindowVisitor visitor,IntPtr param);
    static bool Owned(IntPtr h,string name){
        int pid;GetWindowThreadProcessId(h,out pid);
        try{using(var p=Process.GetProcessById(pid))return p.ProcessName.Equals(name,StringComparison.OrdinalIgnoreCase);}
        catch{return false;}
    }
    static IntPtr Locate(string name){
        IntPtr found=IntPtr.Zero;
        EnumWindows((h,p)=>{
            if(!IsWindowVisible(h)||!Owned(h,name))return true;
            found=h;return false;
        },IntPtr.Zero);
        return found;
    }
    static bool Focus(IntPtr h,string name){
        if(h==IntPtr.Zero||!Owned(h,name))return false;
        if(IsIconic(h))ShowWindowAsync(h,9);
        SetForegroundWindow(h);
        return true;
    }
    static readonly string[] voiceNames={"iniciar voz","iniciar o modo voz","iniciar uma conversa por voz","iniciar voz ao vivo","start live voice","voice","voz","iniciar o modo de voz","iniciar modo de voz","iniciar modo voz","iniciar conversa por voz","iniciar conversa de voz","usar modo de voz","modo de voz","modo voz","start voice","start voice chat","start voice mode","start voice conversation","voice mode","use voice mode"};
    static string Normalize(string label){
        var s=(label??"").Trim().Replace("&","").Replace("_","").ToLowerInvariant();
        int pos=s.IndexOf(" (",StringComparison.Ordinal);
        return (pos>0?s.Substring(0,pos):s).Trim();
    }
    static AutomationElement ButtonNamed(IntPtr h,string proc,string[] names){
        if(!Owned(h,proc))return null;
        var root=AutomationElement.FromHandle(h);
        if(proc=="obs64"){
            var direct=root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.AutomationIdProperty,"OBSApp.OBSBasic.controlsDock.OBSBasicControls.controlsFrame.recordButton"));
            if(direct!=null&&direct.Current.IsEnabled&&names.Contains(Normalize(direct.Current.Name)))return direct;
        }
        var list=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button));
        AutomationElement hit=null;
        foreach(AutomationElement el in list){
            try{
                if(!el.Current.IsEnabled||el.Current.IsOffscreen||!names.Contains(Normalize(el.Current.Name)))continue;
                if(hit!=null)return null;
                hit=el;
            }catch(ElementNotAvailableException){}
        }
        return hit;
    }
    static bool InvokeButton(IntPtr h,string proc,AutomationElement el,string[] names){
        object p;
        if(el==null||!Owned(h,proc)||!el.Current.IsEnabled||el.Current.IsOffscreen||!names.Contains(Normalize(el.Current.Name)))return false;
        if(!el.TryGetCurrentPattern(InvokePattern.Pattern,out p))return false;
        ((InvokePattern)p).Invoke();return true;
    }
    static bool IsComposer(AutomationElement el){
        if(el==null||el.Current.IsOffscreen||!el.Current.IsEnabled||el.Current.IsPassword)return false;
        if(el.Current.ControlType!=ControlType.Edit&&el.Current.ControlType!=ControlType.Document)return false;
        string id=el.Current.AutomationId??"",n=Normalize(el.Current.Name);
        return id=="prompt-textarea"||id=="composer-input"||id=="chat-composer"||n=="pergunte algo"||n=="envie uma mensagem"||n=="digite sua mensagem"||n=="digite uma mensagem"||n=="message"||n=="ask chatgpt"||n=="mensagem"||n=="escreva uma mensagem"||n=="what’s on your mind?"||n=="o que você quer fazer?"||id=="chat-input"||new[]{"trabalhe com o chatgpt","work with chatgpt","pergunte ao chatgpt","ask anything","pergunte alguma coisa","pergunte qualquer coisa","message chatgpt","mensagem para o chatgpt","envie uma mensagem ao chatgpt","send a message","enviar uma mensagem","chat input","composer"}.Contains(n);
    }
    static bool PreparePaste(IntPtr h){
        if(GetForegroundWindow()!=h||!Owned(h,"ChatGPT"))return false;
        var root=AutomationElement.FromHandle(h);
        var list=root.FindAll(TreeScope.Descendants,new OrCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit),new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Document)));
        var boxes=list.Cast<AutomationElement>().Where(IsComposer).ToArray();
        if(boxes.Length!=1)return false;
        boxes[0].SetFocus();return true;
    }
    static bool VerifyPaste(IntPtr h,uint seq){
        if(GetForegroundWindow()!=h||!Owned(h,"ChatGPT")||seq!=GetClipboardSequenceNumber())return false;
        var el=AutomationElement.FocusedElement;
        if(!IsComposer(el))return false;
        var walker=TreeWalker.RawViewWalker;
        var root=AutomationElement.FromHandle(h);
        for(int i=0;i<60&&el!=null;i++,el=walker.GetParent(el)){
            if(Automation.Compare(el,root))return true;
        }
        return false;
    }
    static void Notice(string message){
        Say(message);
        if(tray!=null&&tray.Visible&&!win.IsActive)tray.ShowBalloonTip(3500,"Atalhos",message,Forms.ToolTipIcon.Info);
    }
    static uint imageSequence;
    static async void Go(bool voice,bool paste){
        if(voice)Mesa.StopMic();
        if(busy||taking||closing||testing)return;
        busy=true;
        string help=paste?"Imagem copiada. Use Ctrl + V no chat desejado.":voice?"Clique em Iniciar voz no ChatGPT.":"Se preferir o app, deixe a conversa aberta no ChatGPT.";
        try{
            IntPtr h=Locate("ChatGPT");
            if(h==IntPtr.Zero){
                Process.Start(new ProcessStartInfo("https://chatgpt.com/"){UseShellExecute=true});
                Notice(help);return;
            }
            Focus(h,"ChatGPT");
            if(!voice&&!paste)return;
            await Task.Delay(400);
            if(GetForegroundWindow()!=h){Notice(help);return;}
            if(voice){
                var lookup=Task.Run(()=>ButtonNamed(h,"ChatGPT",voiceNames));
                if(await Task.WhenAny(lookup,Task.Delay(2800))!=lookup||closing||GetForegroundWindow()!=h){Notice(help);return;}
                var button=await lookup;
                bool requested=await Task.Run(()=>GetForegroundWindow()==h&&InvokeButton(h,"ChatGPT",button,voiceNames));
                if(!requested)Notice(help);else Say("Solicitei o início da voz no ChatGPT.");
            }else{
                uint seq=imageSequence;
                if(seq==0||seq!=GetClipboardSequenceNumber()){Notice("A área de transferência mudou. Capture de novo.");return;}
                var prep=Task.Run(()=>PreparePaste(h));
                if(await Task.WhenAny(prep,Task.Delay(2500))!=prep||!await prep){Notice(help);return;}
                await Task.Delay(160);
                bool ok=await Task.Run(()=>VerifyPaste(h,seq));
                if(!closing&&ok&&GetForegroundWindow()==h&&GetClipboardSequenceNumber()==seq&&new[]{16,17,18,91,92}.All(k=>GetAsyncKeyState(k)>=0)){
                    Forms.SendKeys.SendWait("^v");
                    Say("Confira o anexo na conversa e envie quando quiser.");
                }else Notice(help);
            }
        }catch{Notice(help);}
        finally{busy=false;}
    }
    [STAThread] static int Main(string[] args){
        if(args.Contains("--mcp")||args.Contains("--mcp-telinha")||args.Contains("--telinha-quadro")){
            testing=args.Contains("--test-pipe");return Mesa.Client(!args.Contains("--mcp"),args.Contains("--telinha-quadro"));
        }
        testing=args.Contains("--test-telinha")||args.Contains("--test-voice")||args.Contains("--test")||args.Contains("--test-obs")||args.Contains("--test-controls");
        try{
            if(args.Contains("--test-voice")){VoiceTest();return 0;}
            if(args.Contains("--test-controls"))return TestControls();
            if(args.Contains("--test-obs")){ObsSelfTest().GetAwaiter().GetResult();return 0;}
            if(args.Contains("--status-obs")){
                try{using(var c=new ObsClient()){
                    Task.Run(async ()=>{await c.Link();bool on=await c.Status();File.WriteAllText("status-obs.txt",on?"Gravando":"Parado");}).GetAwaiter().GetResult();
                }}catch{File.WriteAllText("status-obs.txt","WebSocket local indisponível");}
                return 0;
            }
            if(!testing && !FirstInstance())return 0;
            var app=new Application();
            background=args.Contains("--tray");
            using(var stream=typeof(Atalhos).Assembly.GetManifestResourceStream("Main.xaml"))win=(Window)XamlReader.Load(stream);
            DesktopInit();
            Mesa.Init();
            Find<Button>("Voice").Click+=(s,e)=>Go(true,false);
            Find<Button>("Chat").Click+=(s,e)=>Go(false,false);
            Find<Button>("Connect").Click+=(s,e)=>Connect();
            Find<Button>("Start").Click+=(s,e)=>Recording(true);
            Find<Button>("Stop").Click+=(s,e)=>Recording(false);
            win.Closed+=(s,e)=>{closing=true;};
            if(testing){
                win.ContentRendered+=async (s,e)=>{
                    try{
                        if(voiceNames.Contains(Normalize("Dictate"))||voiceNames.Contains(Normalize("Ditar"))||starts.Contains(Normalize("Iniciar transmissão"))||!stops.Contains(Normalize("Interromper gravação"))||!voiceNames.Contains(Normalize("Iniciar voz (Ctrl+V)")))throw new Exception("Rótulo de voz");
                        if(args.Contains("--test-telinha")){await Mesa.TestTelinha();win.Close();return;}
                        FlowTest();await Mesa.Proof();
                        BraveTest();
                        File.WriteAllText("test-result.txt",DesktopTest()+" | Voz, vídeos e proteções OK");
                    }catch(Exception ex){File.WriteAllText(args.Contains("--test-telinha")?"telinha-test.txt":"test-result.txt",ex.ToString());Environment.ExitCode=1;}
                    win.Close();
                };
            }else{
                win.Loaded+=(s,e)=>UpdateStatus();
                var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(8)};
                timer.Tick+=(s,e)=>{if(win.IsVisible)UpdateStatus();};
                timer.Start();
            }
            int code=app.Run(win);return testing?Environment.ExitCode:code;
        }catch(Exception ex){
            if(testing)File.WriteAllText("test-error.txt",ex.ToString());
            else MessageBox.Show(ex.GetBaseException().Message,"Atalhos");
            return 1;
        }
    }
}
