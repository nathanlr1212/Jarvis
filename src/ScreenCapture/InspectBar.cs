using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Runtime.InteropServices;
using Forms=System.Windows.Forms;
using A=Atalhos;
partial class Atalhos {
public static partial class Mesa{
 [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(System.Drawing.Point point);
 [DllImport("user32.dll",EntryPoint="GetWindowThreadProcessId")]static extern uint OwnerProcess(IntPtr handle,out uint pid);
 static async void Identify(){
  if(Busy)return;occupied=true;
  try{
   Off();if(bar!=null)bar.Hide();
   for(int i=5;i>0;--i){A.Say("Ponha o ponteiro sobre a barra antiga sem clicar. Identificação em "+i+" s…");await Task.Delay(1000);if(A.closing)return;}
   uint pid;
   if(OwnerProcess(WindowFromPoint(Forms.Cursor.Position),out pid)==0||pid==0)throw new Exception("Não achei o aplicativo. Tente novamente.");
   using(var proc=Process.GetProcessById((int)pid)){
    string name=proc.ProcessName;
    if(pid==(uint)Process.GetCurrentProcess().Id){Alert("Você apontou para o próprio Atalhos 6. Tente de novo na barra antiga.");return;}
    string file="";try{file=proc.MainModule.FileName;}catch{}
    string msg="Aplicativo sob o ponteiro\n"+name+"   •   PID "+pid+"\n\n"+file+"\n\n";
    if(name.StartsWith("python",StringComparison.OrdinalIgnoreCase))msg+="Este é o interpretador. No Gerenciador de Tarefas, abra Detalhes e ative a coluna Linha de comando para ver o caminho do script. Não apague o interpretador.";
    else if(file!=""&&Original(file))msg+="Essa versão do Jarvis foi reconhecida. Feche-a pelo X e use Jarvis antigo no painel.";
    else msg+="A origem não foi confirmada como uma versão conhecida do Jarvis. Não remova componentes do Windows ou do ChatGPT.";
    ReviewText("Identificar barra • nenhuma alteração",msg);
   }
  }catch(Exception e){Alert(e.Message);}finally{occupied=false;}
 }
}

}
