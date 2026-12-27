using System;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using System.Runtime.InteropServices;
public class Fixture:Form {
 [DllImport("user32.dll")]static extern bool PrintWindow(IntPtr h,IntPtr dc,int flags);
 public Fixture(){
  Text="Jarvis • teste isolado";
  ClientSize=new Size(600,310);BackColor=Color.FromArgb(14,33,53);
  ShowInTaskbar=false;StartPosition=FormStartPosition.CenterScreen;
  var title=new Label{ForeColor=Color.White,Font=new Font("Segoe UI",18),Left=30,Top=22,Width=540,Height=48,Text="Verificação do Jarvis Live"};
  var rnd=new Random();
  var number=new Label{ForeColor=Color.Cyan,Font=new Font("Segoe UI",48,FontStyle.Bold),Left=28,Top=76,Width=525,Height=100,Text="J9-"+rnd.Next(100000,999999)};
  var button=new Button{AccessibleName="Continuar",Text="Continuar",BackColor=Color.LightGreen,Font=new Font("Segoe UI",16),Left=32,Top=201,Width=175,Height=64};
  button.Click+=(s,e)=>{button.Text="Confirmado";button.BackColor=Color.Gold;};
  Controls.AddRange(new Control[]{title,number,button});
  var timer=new Timer{Interval=25000};timer.Tick+=(s,e)=>Close();timer.Start();
  Shown+=(s,e)=>{
   Console.WriteLine(Handle.ToInt64());
   Console.WriteLine(button.Handle.ToInt64());
   var thread=new System.Threading.Thread(()=>{
    for(string line;(line=Console.ReadLine())!=null;){
     if(line=="stop")break;
     Invoke((Action)(()=>{Refresh();
      using(var b=new Bitmap(ClientSize.Width,ClientSize.Height)){
       using(var g=Graphics.FromImage(b)){var dc=g.GetHdc();var ok=PrintWindow(Handle,dc,3);g.ReleaseHdc(dc);if(!ok)throw new Exception();}
       using(var ms=new System.IO.MemoryStream()){b.Save(ms,System.Drawing.Imaging.ImageFormat.Png);Console.WriteLine(Convert.ToBase64String(ms.ToArray()));}
      }
     }));
    }
    BeginInvoke((Action)Close);
   });
   thread.IsBackground=true;thread.Start();
  };
 }
 [STAThread]public static void Main(){Console.OutputEncoding=new UTF8Encoding(false);Application.Run(new Fixture());}
}