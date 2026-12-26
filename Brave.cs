using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Windows.Media.Imaging;
using Dict=System.Collections.Generic.Dictionary<string,object>;
using D=System.Drawing;

partial class Atalhos {
    const string Scene="ChatGPT", Source="Brave - ChatGPT";
    const string OutputBusy="Confira o OBS. Só troco de cena com gravação, transmissão e câmera virtual paradas.";
    const string CheckSource="Confira a cena ChatGPT no OBS. Deixe só a fonte Brave - ChatGPT visível e aponte para o Brave.";
    const string SelectManually="Selecione ChatGPT no painel Cenas do OBS e confira a prévia do Brave.";
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder s,int n);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h,int cmd);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h,out Bounds r);
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h,IntPtr dc,uint flags);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int key,out int value,int bytes);
    [StructLayout(LayoutKind.Sequential)] struct Bounds {public int left,top,right,bottom;}
    static bool IsBrave(IntPtr h){
        if(h==IntPtr.Zero||!IsWindowVisible(h)||GetWindow(h,4)!=IntPtr.Zero||!Owned(h,"brave"))return false;
        var name=new StringBuilder(80);
        GetClassName(h,name,name.Capacity);
        int hidden;
        return name.ToString()=="Chrome_WidgetWin_1"&&DwmGetWindowAttribute(h,14,out hidden,4)==0&&hidden==0;
    }
    static IntPtr SingleBrave(bool preferActive){
        var current=GetForegroundWindow();
        if(preferActive&&IsBrave(current))return current;
        var found=new List<IntPtr>();
        EnumWindows((h,p)=>{if(IsBrave(h))found.Add(h);return found.Count<2;},IntPtr.Zero);
        if(found.Count==0)throw new InvalidOperationException("Abra uma janela do Brave e tente novamente.");
        if(found.Count>1)throw new InvalidOperationException(preferActive?
            "Há várias janelas. Na janela desejada, use Ctrl + Alt + I.":
            "Há várias janelas do Brave. Deixe uma só aberta ou selecione a janela nas propriedades da fonte do OBS.");
        return found[0];
    }
    static bool LooksBlank(D.Bitmap image){
        for(int i=1;i<17;i++)for(int j=1;j<13;j++){
            var pixel=image.GetPixel(image.Width*i/17,image.Height*j/13);
            if(pixel.R>8||pixel.G>8||pixel.B>8)return false;
        }
        return true;
    }
    // Só pede os pixels da janela. Nunca substitui uma falha por uma captura do monitor.
    static BitmapSource BraveImage(IntPtr h){
        Bounds r;
        const string fail="Não recebi a imagem do Brave. Restaure a janela e confira se o conteúdo permite captura.";
        if(!IsBrave(h)||IsIconic(h)||!GetClientRect(h,out r)||r.right<100||r.bottom<80||(long)r.right*r.bottom>36000000)
            throw new InvalidOperationException(fail);
        using(var pic=new D.Bitmap(r.right,r.bottom,D.Imaging.PixelFormat.Format32bppRgb)){
            using(var g=D.Graphics.FromImage(pic)){
                var dc=g.GetHdc();
                try{if(!PrintWindow(h,dc,3))throw new InvalidOperationException(fail);}
                finally{g.ReleaseHdc(dc);}
            }
            if(!IsBrave(h)||LooksBlank(pic))throw new InvalidOperationException(fail);
            return ToWpf(pic);
        }
    }

    // A troca de cena é independente dos comandos de gravação.
    sealed partial class ObsClient {
        public async Task<bool> SelectBrave(){
            var items=(System.Collections.IEnumerable)(await Request("GetSceneItemList",new {sceneName=Scene}))["sceneItems"];
            var active=items.Cast<Dict>().Where(i=>(bool)i["sceneItemEnabled"]).ToArray();
            if(active.Length!=1||(string)active[0]["sourceName"]!=Source)throw new InvalidOperationException(CheckSource);
            var input=await Request("GetInputSettings",new {inputName=Source});
            var settings=(Dict)input["inputSettings"];
            object target;
            if((string)input["inputKind"]!="window_capture"||!settings.TryGetValue("window",out target)||
                !Convert.ToString(target).EndsWith(":brave.exe",StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(CheckSource);
            if((bool)(await Request("GetStudioModeEnabled"))["studioModeEnabled"])
                throw new InvalidOperationException("Modo estúdio ativo. Escolha a cena na prévia do OBS.");
            if((string)(await Request("GetCurrentProgramScene"))["currentProgramSceneName"]==Scene)return false;
            if((bool)(await Request("GetStreamStatus"))["outputActive"]||
               (bool)(await Request("GetVirtualCamStatus"))["outputActive"]||await Status()||closing)
                throw new InvalidOperationException(OutputBusy);
            await Request("SetCurrentProgramScene",new {sceneName=Scene});
            if((string)(await Request("GetCurrentProgramScene"))["currentProgramSceneName"]!=Scene)
                throw new InvalidOperationException(SelectManually);
            return true;
        }
    }
    static AutomationElement ObsItem(AutomationElement root,string name,string dock){
        var elements=root.FindAll(TreeScope.Descendants,new AndCondition(
            new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.ListItem),
            new PropertyCondition(AutomationElement.NameProperty,name)));
        return elements.Cast<AutomationElement>().SingleOrDefault(el=>
            el.Current.IsEnabled&&(el.Current.AutomationId??"").StartsWith("OBSApp.OBSBasic."+dock+"Dock.",StringComparison.Ordinal));
    }
    static bool IdleControl(AutomationElement root,string id,params string[] names){
        var el=root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.AutomationIdProperty,
            "OBSApp.OBSBasic.controlsDock.OBSBasicControls.controlsFrame."+id));
        return el!=null&&el.Current.IsEnabled&&names.Contains(Normalize(el.Current.Name));
    }
    static bool SelectObsItem(IntPtr h){
        if(!Owned(h,"obs64"))throw new InvalidOperationException(SelectManually);
        return SelectObsTarget(AutomationElement.FromHandle(h),()=>Owned(h,"obs64"));
    }
    static bool SelectObsTarget(AutomationElement root,Func<bool> valid){
        var el=ObsItem(root,Scene,"scenes");
        if(el==null)throw new InvalidOperationException(SelectManually);
        object obj;
        var selection=el.TryGetCurrentPattern(SelectionItemPattern.Pattern,out obj)?(SelectionItemPattern)obj:null;
        if(selection!=null&&selection.Current.IsSelected){
            if(ObsItem(root,Source,"sources")==null)throw new InvalidOperationException(CheckSource);
            return false;
        }
        // Algumas versões do Qt expõem a lista sem o padrão de seleção.
        if(selection==null){
            if(ObsItem(root,Source,"sources")!=null)return false;
            throw new InvalidOperationException(SelectManually);
        }
        var studio=root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.AutomationIdProperty,
            "OBSApp.OBSBasic.controlsDock.OBSBasicControls.controlsFrame.modeSwitch"));
        if(studio!=null&&studio.TryGetCurrentPattern(TogglePattern.Pattern,out obj)&&
            ((TogglePattern)obj).Current.ToggleState!=ToggleState.Off)
            throw new InvalidOperationException("Modo estúdio ativo. Escolha a cena na prévia do OBS.");
        if(!IdleControl(root,"streamButton","iniciar transmissão","start streaming","iniciar transmisión")||
           !IdleControl(root,"virtualCamButton","iniciar câmera virtual","start virtual camera","iniciar cámara virtual")||
           !IdleControl(root,"recordButton",starts)||closing||!valid())
            throw new InvalidOperationException(OutputBusy);
        selection.Select();
        for(int i=0;i<9&&!closing;i++){
            Thread.Sleep(120);
            if(selection.Current.IsSelected&&ObsItem(root,Source,"sources")!=null)return true;
        }
        throw new InvalidOperationException(SelectManually);
    }
    static async void BraveScene(){
        if(busy||testing||taking||closing)return;
        busy=true;
        try{
            var browser=SingleBrave(false);
            if(IsIconic(browser)){Focus(browser,"brave");await Task.Delay(460);}
            if(closing)return;
            Say("Conferindo o Brave e a cena ChatGPT…");
            var before=await PrepareObs();
            if(closing)return;
            if(before==null){ShowPanel();State(Failure());Say(SelectManually);return;}
            State(before.Label);
            if(before.active)throw new InvalidOperationException(OutputBusy);
            var h=before.socket?Locate("obs64"):before.handle;
            if(browser!=SingleBrave(false)||IsIconic(browser))throw new InvalidOperationException("Restaure o Brave e repita.");
            if(h!=IntPtr.Zero)Focus(h,"obs64");
            if(before.socket){
                using(var client=new ObsClient()){await client.Link();await client.SelectBrave();}
            }else{
                await Task.Delay(260);
                await Task.Run(()=>SelectObsItem(h));
            }
            if(!closing)Notice("Confira a prévia do Brave no OBS. Para gravar, use Ctrl + Alt + R.");
        }catch(InvalidOperationException e){if(!closing){ShowPanel();Say(e.Message);}}
        catch{if(!closing){ShowPanel();Say(SelectManually);}}
        finally{busy=false;}
    }
    static void BraveTest(){
        using(var b=new D.Bitmap(100,100)){
            if(!LooksBlank(b))throw new Exception("Imagem vazia");
            using(var g=D.Graphics.FromImage(b))g.Clear(D.Color.Aqua);
            if(LooksBlank(b))throw new Exception("Imagem válida");
        }
        if(IsBrave(IntPtr.Zero))throw new Exception("Janela inválida");
    }
}
