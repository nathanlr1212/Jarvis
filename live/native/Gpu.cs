using System;
using System.Diagnostics;
using System.Threading;
using System.Globalization;
using System.Linq;
using System.Collections.Generic;
public class Gpu{
 public static int Main(string[] args){
  var counts=new List<PerformanceCounter>();
  try{
   var ids=new HashSet<string>(args);
   const string category="GPU Engine";
   foreach(string name in new PerformanceCounterCategory(category).GetInstanceNames()){
    var parts=name.Split('_');
    if(parts.Length<3||parts[0]!="pid"||!ids.Contains(parts[1]))continue;
    var counter=new PerformanceCounter(category,"Utilization Percentage",name,true);
    counts.Add(counter);counter.NextValue();
   }
   if(counts.Count==0)return 2;
   Thread.Sleep(500);
   Console.WriteLine(Math.Min(100,counts.Max(c=>c.NextValue())).ToString("0.0",CultureInfo.InvariantCulture));return 0;
  }catch{return 1;}finally{foreach(var c in counts)c.Dispose();}
 }
}