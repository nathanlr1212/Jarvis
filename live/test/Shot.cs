using System;
using System.Diagnostics;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using System.Windows.Automation;
using System.Runtime.InteropServices;
class Shot {
 [DllImport("user32.dll")]static extern IntPtr GetParent(IntPtr h);
 [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,int m,IntPtr w,IntPtr l);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,StringBuilder s,int size);
 [MTAThread]public static int Main(string[] args){
  var pid=int.Parse(Console.ReadLine());
  using(var p=Process.GetProcessById(pid)){
   var handle=new IntPtr(long.Parse(Console.ReadLine()));
   var token=WindowFrame.Id(handle);
   if(p.ProcessName!="Fixture"||!token.StartsWith(pid+"-")||Path.GetFullPath(p.MainModule.FileName)!=Path.GetFullPath("runtime/Fixture.exe"))return 2;
   if(args.Length==1&&args[0]=="--button"){
    var exact=new IntPtr(long.Parse(Console.ReadLine()));
    if(GetParent(exact)!=handle||!WindowFrame.Id(exact).StartsWith(pid+"-"))return 4;
    return PostMessage(exact,0x00F5,IntPtr.Zero,IntPtr.Zero)?0:5;
   }
   if(args.Length==1&&args[0]=="--uia"){
    var root=AutomationElement.FromHandle(handle);
    var button=root.FindFirst(TreeScope.Descendants,new AndCondition(new PropertyCondition(AutomationElement.NameProperty,"Continuar"),new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button)));
    if(button==null||button.Current.ProcessId!=pid||button.Current.IsPassword||!button.Current.IsEnabled)return 4;
    ((InvokePattern)button.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
    return 0;
   }
   using(var bitmap=WindowFrame.Take(handle,token))
   using(var stream=new MemoryStream()){
    bitmap.Save(stream,ImageFormat.Jpeg);
    Console.Write(Convert.ToBase64String(stream.ToArray()));
   }
  }
  return 0;
 }
}