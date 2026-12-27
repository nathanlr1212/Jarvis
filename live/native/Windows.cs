using System;
using System.Diagnostics;
using System.Text;
using System.Web.Script.Serialization;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Threading;
using System.Collections.Generic;

public static class Windows {
 const string U="user32.dll";
 [StructLayout(LayoutKind.Sequential)] public struct Rect { public int l,t,r,b; }
 [StructLayout(LayoutKind.Sequential)] struct Last {public uint size,time;}
 [StructLayout(LayoutKind.Sequential)] struct Pt {public int x,y;}
 [DllImport(U)]static extern bool SetThreadDpiAwarenessContext(IntPtr a);
 [DllImport(U)]static extern IntPtr GetForegroundWindow();
 [DllImport(U)]static extern uint GetWindowThreadProcessId(IntPtr h,out int p);
 [DllImport(U)]static extern bool GetWindowRect(IntPtr h,out Rect r);
 [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr h,int a,out Rect r,int size);
 [DllImport(U)]static extern bool IsIconic(IntPtr h);
 [DllImport(U)]static extern bool IsWindowVisible(IntPtr h);
 [DllImport(U)]static extern bool GetWindowDisplayAffinity(IntPtr h,out uint a);
 [DllImport(U)]static extern IntPtr OpenInputDesktop(uint a,bool inherit,uint access);
 [DllImport(U)]static extern bool CloseDesktop(IntPtr desktop);
 [DllImport(U)]static extern bool GetLastInputInfo(ref Last l);
 [DllImport(U)]static extern IntPtr WindowFromPoint(Pt p);
 [DllImport(U)]static extern IntPtr GetAncestor(IntPtr h,int flag);
 [DllImport(U)]static extern bool SetForegroundWindow(IntPtr h);
 [DllImport(U)]static extern bool ShowWindowAsync(IntPtr h,int cmd);
 [DllImport(U)]static extern bool SetWindowPos(IntPtr h,IntPtr a,int x,int y,int w,int height,int flags);
 [DllImport(U)]static extern bool PostMessage(IntPtr h,int m,IntPtr w,IntPtr l);
 [DllImport(U)]static extern bool SetCursorPos(int x,int y);
 [DllImport(U)]static extern bool GetCursorPos(out Pt pos);
 [DllImport(U)]static extern short GetAsyncKeyState(int key);
 [DllImport(U)]static extern void mouse_event(uint flags,int x,int y,int data,UIntPtr info);
 [DllImport(U)]static extern void keybd_event(byte key,byte scan,int flags,UIntPtr info);
 [DllImport(U,CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,StringBuilder s,int max);
 static readonly JavaScriptSerializer json=new JavaScriptSerializer();
 public class Request {public long hwnd;public int self;public string action,key,text,identity;public int x,y,toX,toY,steps,width,height,left,top,frameWidth,frameHeight;public long deadline;}
 static IntPtr h;
 static Request q;
 static Rect bounds;
 static void Check(bool yes){if(!yes)throw new InvalidOperationException();}
 static long Now(){return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();}
 static uint Input(){var v=new Last{size=8};Check(GetLastInputInfo(ref v));return v.time;}
 static void Guard(bool active){
  Check(Now()<q.deadline && (!active||GetForegroundWindow()==h));
  foreach(int k in new[]{1,2,16,17,18,91,92})Check(GetAsyncKeyState(k)>=0);
  var el=AutomationElement.FocusedElement;
  Check(el!=null&&!el.Current.IsPassword);
 }
 static void Hit(int x,int y){Check(GetAncestor(WindowFromPoint(new Pt{x=x,y=y}),2)==h);}
 static void Click(uint a,uint b){
  mouse_event(a,0,0,0,UIntPtr.Zero);
  mouse_event(b,0,0,0,UIntPtr.Zero);
 }
 static void Key(byte v,bool up){keybd_event(v,0,up?2:0,UIntPtr.Zero);}
 static void Perform(){
  var op=q.action;
  if(op=="focus_window"){SetForegroundWindow(h);Thread.Sleep(65);Check(GetForegroundWindow()==h);return;}
  Guard(true);
  if(op=="close"){Check(PostMessage(h,16,IntPtr.Zero,IntPtr.Zero));return;}
  if(op=="resize"){Check(q.width>=320&&q.height>=220&&SetWindowPos(h,IntPtr.Zero,0,0,q.width,q.height,6));return;}
  if(op=="maximize"||op=="minimize"||op=="restore"){ShowWindowAsync(h,op=="maximize"?3:op=="minimize"?6:9);return;}
  if(op=="type_text"||op=="press_key"||op=="keyboard_shortcut"){
   var el=AutomationElement.FocusedElement;
   int pid;GetWindowThreadProcessId(h,out pid);
   Check(el!=null&&el.Current.ProcessId==pid&&!el.Current.IsPassword);
   Guard(true);
   if(op=="type_text"){
    Check(q.text.Length<=300&&q.text.IndexOfAny(new[]{'\r','\n','\t'})<0);
    object p;Check(el.Current.ControlType==ControlType.Edit&&el.TryGetCurrentPattern(ValuePattern.Pattern,out p));
    var value=(ValuePattern)el.GetCurrentPattern(ValuePattern.Pattern);
    Check(!value.Current.IsReadOnly&&value.Current.Value.Length==0&&GetForegroundWindow()==h);
    value.SetValue(q.text);Check(value.Current.Value==q.text);return;
   }
   var keys=new Dictionary<string,byte>{{"Tab",9},{"Enter",13},{"Escape",27},{"End",35},{"Home",36},{"Left",37},{"Up",38},{"Right",39},{"Down",40},{"Ctrl+A",65},{"Ctrl+C",67},{"Ctrl+F",70},{"Ctrl+Z",90},{"Ctrl+S",83}};
   byte vk=keys[q.key];bool ctrl=q.key.StartsWith("Ctrl+");
   if(ctrl)Key(17,false);
   try{Key(vk,false);Key(vk,true);}finally{if(ctrl)Key(17,true);}
   return;
  }
  Hit(q.x,q.y);
  if(op=="click"){
   var control=AutomationElement.FromPoint(new System.Windows.Point(q.x,q.y));
   object pattern;int owner;GetWindowThreadProcessId(h,out owner);
   if(control!=null&&control.Current.ProcessId==owner&&!control.Current.IsPassword&&control.Current.IsEnabled&&
      control.Current.ControlType==ControlType.Button&&control.TryGetCurrentPattern(InvokePattern.Pattern,out pattern)){
    Guard(true);Hit(q.x,q.y);
    ((InvokePattern)pattern).Invoke();return;
   }
  }
  Check(SetCursorPos(q.x,q.y));
  Pt at;Check(GetCursorPos(out at)&&at.x==q.x&&at.y==q.y&&GetForegroundWindow()==h);
  Hit(q.x,q.y);
  if(op=="scroll"){mouse_event(2048,0,0,120*q.steps,UIntPtr.Zero);return;}
  if(op=="drag"){
   for(int i=1;i<=16;i++)Hit(q.x+(q.toX-q.x)*i/16,q.y+(q.toY-q.y)*i/16);
   mouse_event(2,0,0,0,UIntPtr.Zero);
   try{
    for(int i=1;i<=16;i++){
     int x=q.x+(q.toX-q.x)*i/16,y=q.y+(q.toY-q.y)*i/16;
     Pt actual;Check(GetCursorPos(out actual)&&actual.x==at.x&&actual.y==at.y&&GetForegroundWindow()==h&&GetAsyncKeyState(27)>=0);
     Hit(x,y);Check(SetCursorPos(x,y));at.x=x;at.y=y;Thread.Sleep(8);
    }
   }finally{mouse_event(4,0,0,0,UIntPtr.Zero);}
   return;
  }
  Check(op=="click"||op=="double_click"||op=="right_click");
  if(op=="right_click")Click(8,16);else Click(2,4);
  if(op=="double_click"){Thread.Sleep(48);Hit(q.x,q.y);Check(GetForegroundWindow()==h&&GetCursorPos(out at)&&at.x==q.x&&at.y==q.y);Click(2,4);}
 }
 [STAThread]public static int Main(){
  try{
   Console.InputEncoding=new UTF8Encoding(false);Console.OutputEncoding=new UTF8Encoding(false);
   SetThreadDpiAwarenessContext(new IntPtr(-4));
   q=json.Deserialize<Request>(Console.ReadLine());
   var desktop=OpenInputDesktop(0,false,1);Check(desktop!=IntPtr.Zero);CloseDesktop(desktop);
   var front=GetForegroundWindow();h=q.hwnd==0?front:new IntPtr(q.hwnd);
   int pid=0;Check(h!=IntPtr.Zero&&GetWindowThreadProcessId(h,out pid)!=0&&IsWindowVisible(h));
   var app=Process.GetProcessById(pid);
   string identity=pid+"-"+app.StartTime.Ticks+"-"+h.ToInt64();
   uint affinity;Check((q.hwnd==0 && pid==q.self)||!GetWindowDisplayAffinity(h,out affinity)||affinity==0);
   if(DwmGetWindowAttribute(h,9,out bounds,16)!=0)Check(GetWindowRect(h,out bounds));
   var name=new StringBuilder(250);GetWindowText(h,name,250);
   var el=AutomationElement.FocusedElement;
   bool safe=el!=null&&!el.Current.IsPassword&&!IsIconic(h);
   bool active=front==h;
   if(q.action!="probe"){
    Check(q.identity==identity&&safe);
    while(GetAsyncKeyState(17)<0||GetAsyncKeyState(18)<0||GetAsyncKeyState(89)<0){Check(Now()<q.deadline);Thread.Sleep(20);}
    var t=Input();Thread.Sleep(120);Check(Input()==t);
    Rect current;
    if(DwmGetWindowAttribute(h,9,out current,16)!=0)Check(GetWindowRect(h,out current));
    Check(current.l==q.left&&current.t==q.top&&current.r-current.l==q.frameWidth&&current.b-current.t==q.frameHeight);
    Check(Now()<q.deadline);
    Perform();
   }
   Console.WriteLine(json.Serialize(new {identity,active,safe,title=name.ToString(),pid,hwnd=h.ToInt64(),x=bounds.l,y=bounds.t,width=bounds.r-bounds.l,height=bounds.b-bounds.t}));
   return 0;
  }catch{return 2;}
 }
}
