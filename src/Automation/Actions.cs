using System;
using System.Text;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Collections.Generic;
public enum Act { None, Print, Script, Window, Fix, Live, Chat, Screen, Start, Stop, StopScript, Video, Trash, Off, Help, Brave, Obs, Sound, Display, Panel, Crop, Mixer, Frames, Save, Panic, Quiet, Share, EndShare, Studio, Blender, Browser, VSCode, Stats, Code, Explain, Correct, Apply, Send, ScriptSend, VideoStudy, OpenOBS }
public static class Commands {
 public static string Clean(string phrase){
   var s=(phrase??"").ToLowerInvariant().Normalize(NormalizationForm.FormD);
   var b=new StringBuilder();
   foreach(char c in s) if(CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark)b.Append(char.IsLetterOrDigit(c)?c:' ');
   return Regex.Replace(b.ToString()," +"," ").Trim();
 }
 static readonly Dictionary<string,Act> lex=new Dictionary<string,Act>();
 static Commands(){
   Add(Act.Share,"compartilhar tela|compartilhe a tela|compartilhar a tela"); Add(Act.EndShare,"parar compartilhamento|pare de compartilhar|parar de compartilhar");
   Add(Act.Panic,"emergencia|gravis emergencia|parada de emergencia|pare tudo");Add(Act.Quiet,"fica quieto|fique quieto|silencio");
   Add(Act.Studio,"abre o roblox studio|abrir roblox studio|abra o roblox studio"); Add(Act.Blender,"abre o blender|abrir blender|abra o blender");
   Add(Act.Browser,"abre o navegador|abrir navegador|abra o navegador"); Add(Act.VSCode,"abre o vs code|abrir vs code|abre o vscode|abre o visual studio code");
   Add(Act.Stats,"mostra meu desempenho|mostrar desempenho");Add(Act.Code,"cria um script|criar um script");
   Add(Act.Explain,"explica esse codigo|explique esse codigo");Add(Act.Correct,"corrige esse codigo|corrija esse codigo");
   Add(Act.Apply,"aplica a correcao|aplique a correcao"); Add(Act.Send,"manda isso para o chatgpt|manda isso|enviar arquivo");
   Add(Act.ScriptSend,"manda esse script para o chatgpt|manda esse script|envie esse script");Add(Act.VideoStudy,"analisa esse video|analise o video");
   Add(Act.OpenOBS,"abre o obs");
   Add(Act.Print,"olha minha tela|olha o que estou fazendo|capture isso|captura isso|capture isso aqui|captura isso aqui|tirar print|tira print|tira o print|tirar o print|print|tirar um print|tire um print|tira um print|capturar tela|capture a tela|tirar print da tela|tira uma print|tire uma print|print da tela|faz um print|tire print|tirar uma print");
   Add(Act.Script,"olha minha tela e cria um script para esse sistema|print para o script|print para script|print pro script|print e script|tire um print e faca o script|faca o script|faca um script|faca o script disso|faca um script para isso|print pra script|print pra o script");
   Add(Act.Window,"tira print dessa janela|capture a janela|captura a janela|print da janela|capturar janela|capture essa janela");
   Add(Act.Crop,"recortar tela|recortar print");
   Add(Act.Fix,"arruma esse erro|arrume isso|arruma isso|arrume isso aqui|arruma isso aqui|me ajude com isso|corrija isso|diagnosticar tela|diagnosticar problema|me ajuda aqui|me ajuda com isso|faca o script pra arrumar isso|faca o script para arrumar isso");
   Add(Act.Brave,"print do brave|captura o brave|capture o brave|tirar print do brave|capturar o brave|tira um print do brave");
   Add(Act.Live,"ativa o chatgpt voz|conversa comigo|iniciar voz|abrir voz|modo voz");Add(Act.Chat,"abrir chatgpt|voltar ao chat|abra o chat|abrir o chat|abrir chat|abra o chatgpt");
   Add(Act.Screen,"preparar monitor|preparar a tela|monitor no obs|selecionar monitor|captura de monitor|preparar obs");
   Add(Act.Start,"grave isso|grava isso|grave isso aqui|grava isso aqui|iniciar gravacao|comece a gravar|comecar a gravar|gravar tela|grave a tela|gravar a tela|gravar|gravar isso|inicie a gravacao");
   Add(Act.Save,"parar sem enviar|parar e salvar|so salvar|parar e salvar no pc");
   Add(Act.Stop,"parar e enviar|pare e envie|parar gravacao e enviar|parar gravacao e mandar|pare a gravacao e envie|parar gravacao e enviar para o chatgpt|parar gravacao|para a gravacao|para gravacao|parar a gravacao|pare de gravar|pare a gravacao|parar de gravar|para de gravar|pare de gravar a tela");
   Add(Act.StopScript,"pare e prepare o script|pare e faca o script|parar e preparar script|pare e prepare um script|pare e prepare script|parar e preparar o script|pare e faca um script");
   Add(Act.Frames,"quadros do video|resumir video|resumir o video");
   Add(Act.Video,"anexar video|video para o script|escolher video");Add(Act.Off,"desligar escuta|desligue o microfone|parar de ouvir|desligar microfone|desligar o microfone|pare de ouvir");
   Add(Act.Trash,"apague isso|apaga isso|apagar arquivos|apagar arquivo|apague esses arquivos|apague os arquivos|mover para a lixeira|abra a lixeira|apague os");
   Add(Act.Obs,"abrir obs|abrir o obs|abra o obs|conectar obs");Add(Act.Help,"ajuda|mostrar comandos|quais sao os comandos|comandos");
   Add(Act.Panel,"mostra o painel|mostrar painel|abrir painel|abra o painel");Add(Act.Sound,"abrir som|configuracoes de som|ajustar som");Add(Act.Display,"configuracoes de tela|abrir configuracoes de tela");Add(Act.Mixer,"abrir mixer|mixer de volume");
 }
 static void Add(Act action,string variants){foreach(string key in variants.Split('|'))lex.Add(key,action);}
 public static bool Named(string s){return Regex.IsMatch(Clean(s),@"^(jarvis|javis|chat *g *p *t) ");}
 public static void Alias(string key,Act a){key=Clean(key);if(key.Length<4||lex.ContainsKey(key)||a==Act.None)throw new Exception("Escolha outra frase com 4 letras ou mais.");lex.Add(key,a);}
 public static Act Parse(string phrase,bool voice){
  string s=Clean(phrase);
  string cmd=Regex.Replace(s,@"^(chat *g *p *t|jarvis|javis) +| +(chat *g *p *t|jarvis|javis)$","");
  bool named=cmd!=s;
  cmd=Regex.Replace(cmd,@"^por favor +| +por favor$","");
  cmd=Regex.Replace(cmd,@"^(voce pode |pode |por gentileza )| (ai|agora|pra mim)$","");
  Act action;
  if(!lex.TryGetValue(cmd,out action))return Act.None;
  if(voice&&!named&&action!=Act.Panic&&action!=Act.Stop&&action!=Act.Save&&action!=Act.Off&&action!=Act.Help&&cmd!="tirar print"&&cmd!="tira print"&&cmd!="tira o print"&&cmd!="tirar o print"&&cmd!="print para o script")return Act.None;
  return action;
 }
 public const string Script="Analise a referência que anexei. Quero criar algo meu com essa ideia. Identifique a mecânica ou o fluxo visível, escreva o script e diga onde colocar e como testar. Se for Roblox, use Luau no Roblox Studio. Se faltar uma informação essencial, pergunte antes de inventar detalhes.";
 public const string Fix="Ajude a corrigir o problema que aparece no print do meu Windows. Leia o erro, separe o que está confirmado das hipóteses e sugira primeiro os passos reversíveis. Se um script for útil, explique antes o que ele faria, os riscos e como desfazer. Não execute nada automaticamente.";
}
