using System;
using System.Globalization;
using System.Text;
using System.Windows.Controls;
using System.Windows.Input;

partial class Atalhos {
    enum Command { Unknown, Brave, Shot, Window, Voice, Chat, Start, Stop }
    static Command ParseCommand(string value){
        var words=new StringBuilder();
        foreach(char c in (value??"").ToLowerInvariant().Normalize(NormalizationForm.FormD)){
            if(CharUnicodeInfo.GetUnicodeCategory(c)==UnicodeCategory.NonSpacingMark)continue;
            if(char.IsLetterOrDigit(c))words.Append(c);
            else if(words.Length>0&&words[words.Length-1]!=' ')words.Append(' ');
        }
        var s=words.ToString().Trim();
        foreach(var prefix in new[]{"chat g p t ","chat gpt ","chatgpt ","chat "})
            if(s.StartsWith(prefix,StringComparison.Ordinal)){s=s.Substring(prefix.Length);break;}
        switch(s){
            case "captura o brave":case "capturar o brave":case "capture o brave":
            case "captura a tela do brave":case "captura essa tela aqui do brave":
            case "captura essa tela do brave":case "captura a janela do brave":
            case "brave no obs":case "abre o brave no obs":case "preparar brave":case "captura o brave no obs":
                return Command.Brave;
            case "tira um print do brave":case "print do brave":case "print brave":return Command.Window;
            case "print":case "tira um print":case "print da tela":case "recortar tela":return Command.Shot;
            case "iniciar voz":case "inicia a voz":case "abrir voz":case "modo voz":return Command.Voice;
            case "abrir chatgpt":case "abrir chat gpt":case "abre o chatgpt":case "voltar ao chat":return Command.Chat;
            case "iniciar gravacao":case "comeca a gravar":case "comecar a gravar":case "gravar":return Command.Start;
            case "parar gravacao":case "para de gravar":case "parar de gravar":case "parar a gravacao":return Command.Stop;
            default:return Command.Unknown;
        }
    }
    static void FocusCommand(){
        if(taking||busy||closing||testing)return;
        ShowPanel();
        var input=Find<TextBox>("CommandBox");
        input.BringIntoView();input.Focus();input.SelectAll();
        Say("Use Win + H para ditar. Revise o texto e pressione Enter.");
    }
    static void ExecuteCommand(){
        if(taking||busy||closing||testing)return;
        var input=Find<TextBox>("CommandBox");
        var command=ParseCommand(input.Text);
        if(command==Command.Unknown){
            Say("Tente “captura o Brave”, “print do Brave”, “iniciar voz”, “iniciar gravação” ou “parar gravação”.");
            input.Focus();input.SelectAll();return;
        }
        input.Clear();
        switch(command){
            case Command.Brave:BraveScene();break;
            case Command.Window:TakeShot(true);break;
            case Command.Shot:TakeShot();break;
            case Command.Voice:Go(true,false);break;
            case Command.Chat:Go(false,false);break;
            case Command.Start:Recording(true);break;
            case Command.Stop:Recording(false);break;
        }
    }
    static void CommandsInit(){
        Find<Button>("Brave").Click+=(s,e)=>BraveScene();
        Find<Button>("BraveShot").Click+=(s,e)=>TakeShot(true);
        Find<Button>("Run").Click+=(s,e)=>ExecuteCommand();
        var input=Find<TextBox>("CommandBox");
        input.PreviewKeyDown+=(s,e)=>{
            if(e.Key==Key.Enter){e.Handled=true;if(!e.IsRepeat)ExecuteCommand();}
            else if(e.Key==Key.Escape){e.Handled=true;input.Clear();}
        };
    }
    static void CommandTest(){
        if(ParseCommand("ChatGPT, captura essa tela aqui do Brave!")!=Command.Brave||
           ParseCommand("Chat GPT, captura o Brave.")!=Command.Brave||
           ParseCommand("print do Brave")!=Command.Window||ParseCommand("print")!=Command.Shot||
           ParseCommand("Iniciar gravação.")!=Command.Start||ParseCommand("parar de gravar")!=Command.Stop||
           ParseCommand("não iniciar gravação")!=Command.Unknown||ParseCommand("transmitir")!=Command.Unknown||
           ParseCommand("print e gravar")!=Command.Unknown||ParseCommand(null)!=Command.Unknown)
            throw new Exception("Comandos");
    }
}
