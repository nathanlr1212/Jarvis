using System;
using System.IO;
using System.IO.Compression;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;
using System.Text;
using System.Collections.Generic;

partial class Jarvis {
    static bool testing, listening, closing;
    static string folder;
    static Process capture,speaker;
    static List<string> keys=new List<string>();
    static ComboBox devices;
    static Button mic;
    static TextBlock note;
    static CheckBox aloud;
    static ProgressBar meter;
    static readonly string py=Path.Combine(local,@"Programs\Python\Python314\python.exe");
    static void Prepare(){
        if(folder!=null)return;
        var path=Path.Combine(Path.GetTempPath(),"JarvisVoz-"+Guid.NewGuid().ToString("N"));
        using(var blob=typeof(Jarvis).Assembly.GetManifestResourceStream("voice.zip"))
        using(var zip=new ZipArchive(blob,ZipArchiveMode.Read))zip.ExtractToDirectory(path);
        folder=path;
    }
    static Process Worker(string mode){
        Prepare();
        var info=new ProcessStartInfo(py,"-I -B -X utf8 -u voz.py "+mode){
            UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=folder,RedirectStandardInput=true,
            RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8};
        var p=Process.Start(info);
        p.ErrorDataReceived+=(s,e)=>{};p.BeginErrorReadLine();
        return p;
    }
    static void End(Process p){try{if(p!=null&&!p.HasExited)p.Kill();}catch{}}
    static async void Speak(string line){
        if(testing||closing||listening||aloud.IsChecked!=true)return;
        End(speaker);
        try{
            using(var p=Worker("speak")){
                speaker=p;
                var bytes=Encoding.UTF8.GetBytes(line.Replace("OBS","ó bê ésse").Replace("ChatGPT","Chat Gê Pê Tê"));
                p.StandardInput.BaseStream.Write(bytes,0,bytes.Length);
                p.StandardInput.Close();
                await Task.Run(()=>p.WaitForExit());
                if(speaker==p&&p.ExitCode!=0&&aloud.IsChecked==true)note.Text="Falha na saída. Confira o dispositivo de som.";
                if(speaker==p)speaker=null;
            }
        }catch{note.Text="Falha ao reproduzir voz. Confira o Python 3.14 e a saída de áudio.";}
    }
    static void OpenPage(string uri){
        try{Process.Start(new ProcessStartInfo(uri){UseShellExecute=true});}
        catch{note.Text="Abra manualmente: "+uri;}
    }
    static async Task ListDevices(){
        mic.IsEnabled=false;
        Find<Button>("Reload").IsEnabled=false;
        note.Text="Buscando entradas de áudio…";
        devices.Items.Clear();keys.Clear();
        try{
            using(var p=Worker("devices")){
                string line;
                while((line=await p.StandardOutput.ReadLineAsync())!=null){
                    var parts=line.Split('|');
                    if(parts.Length!=2)continue;
                    keys.Add(parts[0]);devices.Items.Add(parts[1]);
                }
            }
            if(keys.Count==0){note.Text="Nenhuma entrada disponível. Confira as permissões.";return;}
            int idx=0;
            try{idx=Math.Max(0,keys.IndexOf(File.ReadAllText(Path.Combine(config,"entrada.txt"))));}catch{}
            devices.SelectedIndex=idx;mic.IsEnabled=true;
            note.Text="Clique em Falar, aguarde “Ouvindo” e fale por até 8 segundos.";
        }catch{note.Text="Voz indisponível. Verifique o Python 3.14 e os arquivos locais.";}
        finally{Find<Button>("Reload").IsEnabled=true;Find<Button>("WebMic").IsEnabled=true;}
    }
    static async Task Listen(bool browser=false){
        if(listening){
            if(mic.Content.ToString()=="Cancelar"){End(capture);note.Text="Sessão cancelada.";return;}
            try{if(capture!=null)capture.StandardInput.WriteLine("stop");}catch{}
            mic.IsEnabled=false;return;
        }
        if(busy||taking||(!browser&&devices.SelectedIndex<0))return;
        End(speaker);speaker=null;
        listening=true;
        mic.Content="Aguarde";mic.IsEnabled=false;
        devices.IsEnabled=false;Find<Button>("Reload").IsEnabled=false;
        note.Text="Abrindo microfone…";
        var key=browser?"":keys[devices.SelectedIndex];var web=Find<Button>("WebMic"); web.IsEnabled=false;
        try{
            if(!browser)try{Directory.CreateDirectory(config);File.WriteAllText(Path.Combine(config,"entrada.txt"),key);}catch{}
            using(var p=Worker(browser?"browser":"record "+key)){
                capture=p;
                var timeout=Task.Delay(browser?235000:60000);
                bool finished=false;
                while(true){
                    var read=p.StandardOutput.ReadLineAsync();
                    if(await Task.WhenAny(read,timeout)!=read){End(p);note.Text="Tempo esgotado. Tente novamente.";return;}
                    string s=await read;if(s==null){if(browser&&note.Text=="Sessão cancelada.")finished=true;break;}
                    if(browser&&s.StartsWith("URL http://127.0.0.1:")){
                        mic.Content="Cancelar";mic.IsEnabled=true;note.Text="Grave na página local. A sessão expira em 2 min e 30 s.";
                        OpenPage(s.Substring(4));
                    }
                    else if(s=="READY"){mic.Content="Parar";mic.IsEnabled=true;note.Text="Ouvindo… clique em Parar quando terminar.";}
                    else if(s.StartsWith("VOL ")){int level;if(int.TryParse(s.Substring(4),out level))meter.Value=level;}
                    else if(s=="DONE"){mic.IsEnabled=false;mic.Content="Aguarde";meter.Value=0;note.Text="Transcrevendo no computador…";}
                    else if(s.StartsWith("ERR ")){note.Text=s.Substring(4);finished=true;}
                    else if(s.StartsWith("TEXT ")){
                        if(browser)ShowPanel();input.Text=s.Substring(5).Trim();input.Focus();input.CaretIndex=input.Text.Length;
                        note.Text=input.Text.Length>0?"Revise e pressione Enter para executar.":"Não entendi. Tente novamente.";
                        finished=true;
                    }
                }
                if(!finished)note.Text="Falha de áudio. Confira o microfone, o Whisper e o modelo base.pt.";
            }
        }catch{End(capture);note.Text="Não consegui usar a entrada. Confira as permissões e o Python.";}
        finally{capture=null;listening=false;mic.Content="Falar";mic.IsEnabled=keys.Count>0;web.IsEnabled=true;meter.Value=0;
            devices.IsEnabled=true;Find<Button>("Reload").IsEnabled=true;}
    }
    static void VoiceInit(){
        devices=Find<ComboBox>("Devices");mic=Find<Button>("Mic");note=Find<TextBlock>("Note");
        meter=Find<ProgressBar>("Volume");aloud=Find<CheckBox>("Aloud");
        mic.Click+=async(s,e)=>await Listen();
        Find<Button>("WebMic").Click+=async(s,e)=>await Listen(true);
        Find<Button>("Reload").Click+=async(s,e)=>await ListDevices();
        Find<Button>("TestVoice").Click+=(s,e)=>{aloud.IsChecked=true;Speak("Olá, eu sou o Jarvis. Este é um teste de voz em português.");};
        aloud.Unchecked+=(s,e)=>{End(speaker);speaker=null;};
        Find<Button>("Chat").Click+=(s,e)=>{OpenChat();};
        Find<Button>("Privacy").Click+=(s,e)=>OpenPage("ms-settings:privacy-microphone");
        win.Closed+=(s,e)=>{closing=true;End(capture);End(speaker);
            if(folder!=null && Path.GetDirectoryName(Path.GetFullPath(folder)).TrimEnd(Path.DirectorySeparatorChar).Equals(Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar),StringComparison.OrdinalIgnoreCase) && Path.GetFileName(folder).StartsWith("JarvisVoz-"))try{Directory.Delete(folder,true);}catch{}};
        mic.IsEnabled=false;
        if(!testing)win.Loaded+=async(s,e)=>{await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.Background);await ListDevices();};
    }
}

