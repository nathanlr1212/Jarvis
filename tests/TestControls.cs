using System;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Threading.Tasks;

// Janela de teste autocontida. Nenhuma janela externa é pesquisada ou acionada.
partial class Atalhos {
    static int TestControls(){
        var app=new Application();
        var panel=new StackPanel();
        var target=new Window{Content=panel,ShowInTaskbar=false,ShowActivated=false,
            WindowStyle=WindowStyle.None,Width=300,Height=280,Left=-8000,Top=-8000};
        var scenes=new ListBox();
        var sources=new ListBox();
        Action<ListBox,string,string> item=(list,name,dock)=>{
            var entry=new ListBoxItem{Content=name};
            AutomationProperties.SetName(entry,name);
            AutomationProperties.SetAutomationId(entry,"OBSApp.OBSBasic."+dock+"Dock.items");
            list.Items.Add(entry);
        };
        item(scenes,"Outra","scenes");item(scenes,Scene,"scenes");scenes.SelectedIndex=0;
        scenes.SelectionChanged+=(sender,e)=>{
            sources.Items.Clear();if(scenes.SelectedIndex==1)item(sources,Source,"sources");
        };
        panel.Children.Add(scenes);panel.Children.Add(sources);
        var controls=new ButtonBase[]{new Button(),new Button(),new Button(),new ToggleButton()};
        string[] ids={"recordButton","streamButton","virtualCamButton","modeSwitch"};
        string[] labels={"Iniciar gravação","Iniciar transmissão","Iniciar câmera virtual","Modo estúdio"};
        string[] running={"Parar gravação","Parar transmissão","Parar câmera virtual"};
        int clicks=0,exit=1;
        for(int i=0;i<controls.Length;i++){
            AutomationProperties.SetAutomationId(controls[i],"OBSApp.OBSBasic.controlsDock.OBSBasicControls.controlsFrame."+ids[i]);
            controls[i].Content=labels[i];
            controls[i].Click+=(s,e)=>clicks++;
            panel.Children.Add(controls[i]);
        }
        target.ContentRendered+=async (s,e)=>{
            var h=new WindowInteropHelper(target).Handle;
            Func<Task<bool>> select=()=>Task.Run(()=>SelectObsTarget(AutomationElement.FromHandle(h),()=>true));
            try{
                for(int n=0;n<4;n++){
                    if(n==3)((ToggleButton)controls[n]).IsChecked=true;
                    else controls[n].Content=running[n];
                    try{await select();throw new Exception("Faltou bloqueio "+n);}
                    catch(InvalidOperationException err){
                        if(err.Message!=OutputBusy&&!err.Message.StartsWith("Modo estúdio"))throw;
                    }
                    if(scenes.SelectedIndex!=0)throw new Exception("Troca indevida");
                    if(n==3)((ToggleButton)controls[n]).IsChecked=false;
                    else controls[n].Content=labels[n];
                }
                if(!await select()||scenes.SelectedIndex!=1||await select()||clicks!=0)throw new Exception("Cena");
                File.WriteAllText("test-controls.txt","OK • seleção, repetição, quatro bloqueios, nenhum clique nos botões de saída");
                exit=0;
            }catch(Exception error){File.WriteAllText("test-controls.txt",error.ToString());}
            finally{target.Close();}
        };
        app.Run(target);
        return exit;
    }
}
