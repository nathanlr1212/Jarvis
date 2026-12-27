using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Automation;
using System.Windows.Forms;

// Accessibility fallback for a single, explicitly selected window.
// PrintWindow never falls back to a monitor. No drawing over the real pointer.
public static class WindowFrame {
 const string User="user32.dll";
 [DllImport(User)]static extern bool PrintWindow(IntPtr h,IntPtr dc,int flags);
 [DllImport(User)]static extern bool GetWindowRect(IntPtr h,out Rectangle r);
 [DllImport(User)]static extern bool GetWindowDisplayAffinity(IntPtr h,out uint affinity);
 [DllImport(User)]static extern uint GetWindowThreadProcessId(IntPtr h,out int p);
 [DllImport(User)]static extern bool IsWindowVisible(IntPtr h);
 [DllImport(User)]static extern bool IsIconic(IntPtr h);
 [DllImport(User)]static extern IntPtr OpenInputDesktop(uint flags,bool inherit,uint access);
 [DllImport(User)]static extern bool CloseDesktop(IntPtr desktop);
 public static string Id(IntPtr h){
  int pid;if(GetWindowThreadProcessId(h,out pid)==0)return null;
  using(var proc=Process.GetProcessById(pid))return pid+"-"+proc.StartTime.Ticks+"-"+h;
 }
 public static Bitmap Take(IntPtr h,string id){
  IntPtr desktop=OpenInputDesktop(0,false,1);
  if(desktop==IntPtr.Zero)throw new Exception();
  CloseDesktop(desktop);
  Rectangle r;uint affinity;
  if(!IsWindowVisible(h)||IsIconic(h)||Id(h)!=id||!GetWindowRect(h,out r)||(GetWindowDisplayAffinity(h,out affinity)&&affinity!=0))throw new Exception();
  int w=r.Width-r.X,ht=r.Height-r.Y;
  if(w<20||ht<20||w>7680||ht>4320)throw new Exception();
  var root=AutomationElement.FromHandle(h);
  var secure=root.FindFirst(TreeScope.Subtree,new PropertyCondition(AutomationElement.IsPasswordProperty,true));
  if(secure!=null)throw new Exception();
  using(var b=new Bitmap(w,ht,PixelFormat.Format24bppRgb)){
   using(var g=Graphics.FromImage(b)){
    var dc=g.GetHdc();bool ok;
    try{ok=PrintWindow(h,dc,2);}finally{g.ReleaseHdc(dc);}
    if(!ok||Id(h)!=id)throw new Exception();
   }
   double scale=Math.Min(1,Math.Min(1280.0/w,720.0/ht));
   var dest=new Bitmap((int)(w*scale),(int)(ht*scale),PixelFormat.Format24bppRgb);
   using(var g=Graphics.FromImage(dest)){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(b,0,0,dest.Width,dest.Height);}
   for(int i=0;i<dest.Width;i+=10)for(int j=0;j<dest.Height;j+=10)if(dest.GetPixel(i,j).GetBrightness()>.06)return dest;
   dest.Dispose();throw new Exception();
  }
 }
}
public class WindowPicker:Form {
 class Item {public IntPtr h;public string name,id;public override string ToString(){return name;}}
 delegate bool Visit(IntPtr h,IntPtr l);
 [DllImport("user32.dll")]static extern bool EnumWindows(Visit v,IntPtr l);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,StringBuilder s,int n);
 [DllImport("user32.dll")]static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);
 [DllImport("user32.dll")]static extern bool SetWindowDisplayAffinity(IntPtr h,uint a);
 readonly ComboBox choices=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=460,Left=20,Top=60};
 readonly PictureBox pic=new PictureBox{Left=20,Top=105,Width=620,Height=345,SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.Black};
 readonly Label hint=new Label{Left=20,Top=16,Width=625,Height=40,Text="Um cliente MCP solicitou uma imagem. Selecione uma janela e revise antes de enviar."};
 readonly Button ok=new Button{Text="Enviar este quadro",Left=425,Top=462,Width=214,Height=42,Enabled=false};
 readonly Timer timer=new Timer{Interval=500};
 long stamp=0,deadline;
 static long Now(){return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();}
 void Clear(){ok.Enabled=false;stamp=0;if(pic.Image!=null){var old=pic.Image;pic.Image=null;old.Dispose();}}
 public WindowPicker(){
  Text="Jarvis Live 9 • Visão local para o Codex";ClientSize=new Size(660,522);StartPosition=FormStartPosition.CenterScreen;
  Font=new Font("Segoe UI",10);BackColor=Color.FromArgb(13,24,39);ForeColor=Color.White;FormBorderStyle=FormBorderStyle.FixedDialog;
  MaximizeBox=false;TopMost=true;
  var get=new Button{Text="Ver prévia",Left=490,Top=57,Width=150,Height=34};
  var no=new Button{Text="Cancelar · Esc",Left=20,Top=462,Width=154,Height=42,DialogResult=DialogResult.Cancel};
  CancelButton=no;
  foreach(var b in new[]{get,no,ok}){b.FlatStyle=FlatStyle.Flat;b.ForeColor=Color.Cyan;}
  Controls.AddRange(new Control[]{choices,pic,hint,get,no,ok});
  Shown+=(s,e)=>{
   SetWindowDisplayAffinity(Handle,17);deadline=Now()+52000;timer.Start();
   EnumWindows((h,_)=>{try{
    if(h!=Handle&&IsWindowVisible(h)){var label=new StringBuilder(180);
     if(GetWindowText(h,label,180)>0)choices.Items.Add(new Item{h=h,name=label.ToString(),id=WindowFrame.Id(h)});
    }
   }catch{}return true;},IntPtr.Zero);
  };
  timer.Tick+=(s,e)=>{if(Now()>deadline)Close();if(stamp!=0&&Now()-stamp>12000){Clear();hint.Text="A prévia venceu. Atualize antes de compartilhar.";}};
  choices.SelectedIndexChanged+=(s,e)=>Clear();
  get.Click+=(s,e)=>{
   Clear();var item=choices.SelectedItem as Item;if(item==null)return;
   try{
    pic.Image=WindowFrame.Take(item.h,item.id);stamp=Now();ok.Enabled=true;
    hint.Text="Confira se há dados pessoais. Só esta imagem irá ao cliente MCP e poderá chegar ao provedor dele.";
   }catch{hint.Text="Janela protegida, minimizada ou indisponível. Nada enviado.";}
  };
  ok.Click+=(s,e)=>{
   var item=choices.SelectedItem as Item;
   if(stamp==0||Now()-stamp>12000||Now()>deadline||item==null)return;
   using(var stream=new MemoryStream()){
    pic.Image.Save(stream,ImageFormat.Jpeg);
    var output=new {width=pic.Image.Width,height=pic.Image.Height,time=stamp,image=Convert.ToBase64String(stream.ToArray())};
    Console.WriteLine(new JavaScriptSerializer{MaxJsonLength=4500000}.Serialize(output));
   }
   DialogResult=DialogResult.OK;Close();
  };
  FormClosed+=(s,e)=>{timer.Stop();Clear();};
 }
 [STAThread]public static int Main(){
  SetThreadDpiAwarenessContext(new IntPtr(-4));
  Console.OutputEncoding=new UTF8Encoding(false);Application.EnableVisualStyles();
  using(var f=new WindowPicker())return f.ShowDialog()==DialogResult.OK?0:1;
 }
}