using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.IO;
using System.Net.WebSockets;
using System.Linq;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Security.Cryptography;
using System.Text;
using Dict=System.Collections.Generic.Dictionary<string,object>;

partial class Atalhos {
    static bool checking,linked=true,tracked;
    static string obsPath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"obs-studio\bin\64bit\obs64.exe");
    static readonly string[] starts={"iniciar gravação","começar a gravar","start recording","iniciar grabación"};
    static readonly string[] stops={"interromper gravação","parar gravação","stop recording","detener grabación"};
    static bool Running(){
        int sid=Process.GetCurrentProcess().SessionId;
        return Process.GetProcessesByName("obs64").Any(p=>{using(p){try{return p.SessionId==sid;}catch{return false;}}});
    }
    static void State(string label){
        var block=Find<TextBlock>("ObsState");
        block.Text=label;
        if(label.StartsWith("Pronto"))tracked=false;
        block.Foreground=label.StartsWith("●")?System.Windows.Media.Brushes.LightSalmon:label.StartsWith("Pronto")?System.Windows.Media.Brushes.Turquoise:System.Windows.Media.Brushes.LightSteelBlue;
    }
    static string B64Hash(string s){
        using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(s)));
    }
    sealed partial class ObsClient:IDisposable {
        readonly ClientWebSocket ws=new ClientWebSocket();
        readonly JavaScriptSerializer json=new JavaScriptSerializer();
        async Task Send(object payload,CancellationToken token){
            var b=Encoding.UTF8.GetBytes(json.Serialize(payload));
            await ws.SendAsync(new ArraySegment<byte>(b),WebSocketMessageType.Text,true,token);
        }
        async Task<Dict> Receive(int expected,CancellationToken token){
            byte[] b=new byte[65536];int n=0;
            while(true){
                if(n>=b.Length)throw new IOException();
                var msg=await ws.ReceiveAsync(new ArraySegment<byte>(b,n,b.Length-n),token);
                if(msg.MessageType!=WebSocketMessageType.Text)throw new IOException();
                n+=msg.Count;
                if(msg.EndOfMessage)break;
            }
            var packet=json.Deserialize<Dict>(Encoding.UTF8.GetString(b,0,n));
            if((int)packet["op"]!=expected)throw new IOException();
            return (Dict)packet["d"];
        }
        public async Task Link(){
            int port=4455;string password=null;
            if(testing){port=54671;password="example-test-only";}
            else {
                if(!Running())throw new IOException();
                string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"obs-studio\plugin_config\obs-websocket\config.json");
                var conf=json.Deserialize<Dict>(File.ReadAllText(file));
                if(!conf.ContainsKey("server_enabled")||!(bool)conf["server_enabled"])throw new IOException();
                if(conf.ContainsKey("server_port"))port=Convert.ToInt32(conf["server_port"]);
                if(conf.ContainsKey("server_password"))password=conf["server_password"] as string;
            }
            if(port<1||port>65535)throw new IOException();
            using(var limit=new CancellationTokenSource(3500)){
                ws.Options.Proxy=null;
                ws.Options.AddSubProtocol("obswebsocket.json");
                await ws.ConnectAsync(new Uri("ws://127.0.0.1:"+port),limit.Token);
                var hello=await Receive(0,limit.Token);
                if(testing&&(!hello.ContainsKey("mock")||!(bool)hello["mock"]))throw new IOException();
                var data=new Dict{{"rpcVersion",1},{"eventSubscriptions",0}};
                if(hello.ContainsKey("authentication")){
                    if(string.IsNullOrEmpty(password))throw new IOException();
                    var auth=(Dict)hello["authentication"];
                    data["authentication"]=B64Hash(B64Hash(password+(string)auth["salt"])+(string)auth["challenge"]);
                }
                await Send(new {op=1,d=data},limit.Token);await Receive(2,limit.Token);
            }
        }
        async Task<Dict> Request(string cmd,object parameters=null){
            string id=Guid.NewGuid().ToString("N");
            using(var limit=new CancellationTokenSource(5500)){
                var request=new Dict{{"requestType",cmd},{"requestId",id}};
                if(parameters!=null)request["requestData"]=parameters;
                await Send(new {op=6,d=request},limit.Token);
                var r=await Receive(7,limit.Token);
                if((string)r["requestId"]!=id||(string)r["requestType"]!=cmd||!(bool)((Dict)r["requestStatus"])["result"])throw new IOException();
                return r.ContainsKey("responseData")?(Dict)r["responseData"]:new Dict();
            }
        }
        public async Task Pause(bool pause){await Request(pause?"PauseRecord":"ResumeRecord");}
        public async Task<bool> Paused(){return (bool)(await Request("GetRecordStatus"))["outputPaused"];}
        public async Task<bool> Status(){return (bool)(await Request("GetRecordStatus"))["outputActive"];}
        public async Task<string> Change(bool start){
            if(await Status()==start)return null;
            var response=await Request(start?"StartRecord":"StopRecord");
            object path;
            return !start&&response.TryGetValue("outputPath",out path)?path as string:null;
        }
        public void Dispose(){ws.Dispose();}
    }
    class ObsState {
        public bool active,socket;
        public IntPtr handle;
        public string Label {get{return (active?"● Gravando":"Pronto para gravar")+(socket?"  •  OBS WebSocket":"  •  Controles do OBS");}}
    }
    static async Task<ObsState> ReadObs(){
        if(!Running())return null;
        if(linked){
            try{using(var c=new ObsClient()){await c.Link();return new ObsState{active=await c.Status(),socket=true};}}catch{}
        }
        IntPtr h=Locate("obs64");
        if(h==IntPtr.Zero)return null;
        var search=Task.Run(()=>{
            try{
                var button=ButtonNamed(h,"obs64",starts.Concat(stops).ToArray());
                if(button==null)return null;
                object control; if(!button.TryGetCurrentPattern(InvokePattern.Pattern,out control))return null;
                return new ObsState{active=stops.Contains(Normalize(button.Current.Name)),handle=h};
            }catch{return null;}
        });
        if(await Task.WhenAny(search,Task.Delay(2200))!=search)return null;
        return await search;
    }
    static string Failure(){
        return Running()?"Feche os avisos do OBS, exiba o painel Controles e clique em Conectar.":"OBS fechado. Clique em Conectar para abri-lo.";
    }
    static async void UpdateStatus(){
        if(testing||checking||busy||closing)return;
        checking=true;
        try{
            var st=await ReadObs();
            if(!busy&&!closing)State(st==null?Failure():st.Label);
        }catch{if(!busy)State("Não consegui verificar a gravação.");}
        finally{checking=false;}
    }
    static async Task<ObsState> PrepareObs(){
        linked=true;
        if(!Running()){
            State("Abrindo o OBS…");
            if(!File.Exists(obsPath)){
                var picker=new Microsoft.Win32.OpenFileDialog{Title="Localizar OBS",Filter="OBS Studio|obs64.exe"};
                if(picker.ShowDialog()!=true||!Path.GetFileName(picker.FileName).Equals("obs64.exe",StringComparison.OrdinalIgnoreCase))return null;
                obsPath=picker.FileName;
            }
            using(var p=Process.Start(new ProcessStartInfo(obsPath){WorkingDirectory=Path.GetDirectoryName(obsPath),UseShellExecute=true})){
                for(int n=0;n<25&&!closing;n++){
                    await Task.Delay(450);
                    if(Locate("obs64")!=IntPtr.Zero)break;
                    if(p!=null&&p.HasExited&&!Running())break;
                }
            }
        }
        if(closing)return null;
        var state=await ReadObs();
        if(state==null&&Running()){
            Focus(Locate("obs64"),"obs64");await Task.Delay(850);state=await ReadObs();
        }
        return state;
    }
    static async void Connect(){
        if(busy||testing||taking||closing)return;
        busy=true;
        try{State("Conectando…");var st=await PrepareObs();State(st==null?Failure():st.Label);}
        catch{State("Abra o OBS pelo menu Iniciar e clique em Conectar.");}
        finally{busy=false;}
    }
    static async void Recording(bool? requested){
        if(Mesa.Occupied)return;
        await ControlRecording(requested,null);
    }
    static async Task ControlRecording(bool? requested,DeliveryJob job){
        if(busy||testing||taking||closing)return;
        int opId=Mesa.Generation;
        busy=true;
        try{
            if(job!=null&&!Running()){Notice("O OBS está fechado. Nenhum vídeo enviado.");return;}
            var before=await PrepareObs();
            if(closing)return;
            if(before==null){ShowPanel();State(Failure());return;}
            bool start=requested??!before.active;
            State(before.Label);
            if(start==before.active){Notice(start?"O OBS já está gravando.":"O OBS já está parado.");return;}
            if(job==null||!job.Automatic)ShowPanel();
            string prompt=start?"Gravar a cena atual do OBS? Confira a prévia e o mixer. A captura de monitor inclui outras janelas e notificações.":job==null?"Parar a gravação atual do OBS e salvar o vídeo?":"Parar o OBS e preparar este vídeo para o ChatGPT? Você confirma o envio depois.";
            if((job==null||!job.Automatic)&&MessageBox.Show(win,prompt,"OBS Studio",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes||closing)return;
            if(opId!=Mesa.Generation)return;
            if(job!=null)job.Begin();
            if(before.socket){
                using(var c=new ObsClient()){await c.Link();var output=await c.Change(start);if(job!=null)job.PathFromObs=output;}
            }else{
                var labels=start?starts:stops;
                var h=before.handle;
                Focus(h,"obs64");await Task.Delay(180);
                bool ok=await Task.Run(()=>{
                    var el=ButtonNamed(h,"obs64",labels);
                    return !closing&&InvokeButton(h,"obs64",el,labels);
                });
                if(!ok){State("A situação mudou. Confira o OBS antes de tentar novamente.");return;}
            }
            for(int n=0;n<18&&!closing;n++){
                await Task.Delay(650);
                var now=await ReadObs();
                if(now!=null&&now.active==start){State(now.Label);tracked=start;if(start){Mesa.Speak("Gravação iniciada.");Mesa.Indicator();}if(job!=null){job.Stopped=true;return;}Notice(start?"O OBS confirmou a gravação.":"O OBS confirmou o fim da gravação.");return;}
            }
            State("Sem confirmação. Verifique o indicador de gravação no OBS.");
        }catch{State("Sem confirmação. Confira o OBS antes de repetir.");}
        finally{busy=false;}
    }
    static async Task ObsSelfTest(){
        using(var client=new ObsClient()){
            await client.Link();
            if(await client.Status())throw new Exception("Initial");
            await client.Change(true);await client.Change(true);
            if(!await client.Status())throw new Exception("Start");
            if(await client.Change(false)!="C:/Videos/gravacao-teste.mkv")throw new Exception("Saída do OBS");
            if(await client.Status())throw new Exception("Stop");
            if(!await client.SelectMonitor())throw new Exception("Troca de cena");
            if(await client.SelectMonitor())throw new Exception("Repetição de cena");
            for(int i=0;i<7;i++){
                try{await client.SelectMonitor();throw new Exception("Faltou bloqueio "+i);}
                catch(InvalidOperationException){}
            }
        }
        File.WriteAllText("obs-test.txt","OK • OBS simulado, autenticação, gravação, cena, repetição e 7 bloqueios");
    }
}

