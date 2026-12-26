using System;
using System.Linq;
using System.IO;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using System.Windows;
using System.Collections.Generic;
using Microsoft.Win32;
using A=Atalhos;
partial class Atalhos {
public static partial class Mesa{
 const string startup=@"Software\Microsoft\Windows\CurrentVersion\Run";
 static readonly HashSet<string> known=new HashSet<string>{
   "7d08aca8be8944611bb958a3f0bfe90cd08814b4429678d583137b4de786949b",
   "18c648f1c97112874fa122819d37f1c5c32f8d540494e39d195aa8eafa353f14",
   "4290d24f1e3b641ff45205bbb3dbb237b29bb922dc2213a7c8c2c242f40400f7",
   "63b5faa715dea7ccd0b05f05fe2cf04464a3069179793f37dd5b7f151f030d23"
 };
 static bool Original(string file){
  try{
   var info=new FileInfo(file);if(!info.Exists||info.Length>12000000||info.Length<5000||(info.Attributes&FileAttributes.ReparsePoint)!=0)return false;
   using(var algo=SHA256.Create())using(var stream=File.OpenRead(file))return known.Contains(BitConverter.ToString(algo.ComputeHash(stream)).Replace("-","").ToLowerInvariant());
  }catch{return false;}
 }
 static string[] Old(){
  var dirs=new List<string>{Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads"),Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),AppDomain.CurrentDomain.BaseDirectory};
  var list=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  using(var k=Registry.CurrentUser.OpenSubKey(startup)){
   string entry=k==null?null:k.GetValue("JarvisDesktop3") as string;
   if(entry!=null&&entry.StartsWith("\"")&&entry.EndsWith("\" --tray")){
    string exe=entry.Substring(1,entry.Length-9);
    if(exe.Length>3&&exe[1]==':'&&new DriveInfo(Path.GetPathRoot(exe)).DriveType==DriveType.Fixed&&Original(exe))list.Add(exe);
   }
  }
  foreach(var dir in dirs.Where(x=>!String.IsNullOrEmpty(x))){
   try{
    if(dir.StartsWith(@"\\")||!Directory.Exists(dir))continue;
    foreach(var path in Directory.EnumerateFiles(dir,"Jarvis*",SearchOption.TopDirectoryOnly).Where(x=>x.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)||x.EndsWith(".pyw",StringComparison.OrdinalIgnoreCase)).Take(30))if(Original(path))list.Add(path);
   }catch{}
  }
  return list.ToArray();
 }
 static void Files(bool old){
  if(Busy)return;occupied=true;
  try{
   if(Listening||pcBusy)Off();
   var paths=old?Old():new string[0];
   if(paths.Length==0){
    var dlg=new OpenFileDialog{Title=old?"Selecione o Jarvis antigo. Só aceito as versões originais reconhecidas.":"Selecione arquivos locais para revisar",Filter=old?"Jarvis antigo|*.exe;*.pyw":"Arquivos|*.*",Multiselect=true,CheckFileExists=true,DereferenceLinks=false};
    if(dlg.ShowDialog()!=true)return;paths=dlg.FileNames;
   }
   paths=paths.Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
   if(paths.Length==0||paths.Length>10){Alert("Escolha de 1 a 10 arquivos por vez.");return;}
   string home=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile).TrimEnd('\\')+"\\";
   var info=new List<FileInfo>();
   foreach(string p in paths){
    if(!p.StartsWith(home,StringComparison.OrdinalIgnoreCase)||p.StartsWith(Path.Combine(home,"AppData")+"\\",StringComparison.OrdinalIgnoreCase)||p.StartsWith(AppDomain.CurrentDomain.BaseDirectory,StringComparison.OrdinalIgnoreCase)&&!old||new DriveInfo(Path.GetPathRoot(p)).DriveType!=DriveType.Fixed||p.IndexOf(':',2)>=0||!File.Exists(p)||p.Any(x=>char.IsControl(x)||char.GetUnicodeCategory(x)==System.Globalization.UnicodeCategory.Format))
        throw new Exception("Use arquivos locais do seu perfil, fora da pasta do Atalhos e do AppData.");
    var f=new FileInfo(p);
    if((f.Attributes&(FileAttributes.ReparsePoint|FileAttributes.System|FileAttributes.Hidden|FileAttributes.ReadOnly))!=0||f.Length>1024L*1024*1024)throw new Exception("Arquivo protegido, vinculado ou maior que 1 GB. Revise no Explorador.");
    for(var dir=f.Directory;dir!=null;dir=dir.Parent)if((dir.Attributes&FileAttributes.ReparsePoint)!=0)throw new Exception("Escolha arquivos fora de pastas vinculadas.");
    if(old&&!Original(p))throw new Exception("Esse arquivo não corresponde a uma versão verificada do Jarvis. Nada foi movido.");
    info.Add(f);
   }
   string msg=(old?"Feche o Jarvis antigo pelo X antes de continuar. Se ele iniciar com o Windows, a entrada correspondente também será retirada. O Python e o Atalhos ficam instalados.\n\n":"")+"Mover para a Lixeira?\n\n"+string.Join("\n\n",info.Select(f=>f.FullName+"  ("+(f.Length/1024.0).ToString("N1")+" KB)"));
   if(MessageBox.Show(msg,old?"Revisar Jarvis antigo":"Confirmar arquivos",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
   foreach(var f in info){
    long bytes=f.Length;var time=f.LastWriteTimeUtc;f.Refresh();
    if(!f.Exists||f.Length!=bytes||time!=f.LastWriteTimeUtc||(f.Attributes&FileAttributes.ReparsePoint)!=0||old&&!Original(f.FullName))throw new Exception("Um arquivo mudou. Selecione novamente.");
   }
   Recycle(paths);
   int count=0;
   foreach(string p in paths)if(!File.Exists(p)){
    count++;
    if(old)using(var k=Registry.CurrentUser.OpenSubKey(startup,true)){
      if(k!=null&&String.Equals(k.GetValue("JarvisDesktop3")as string,"\""+p+"\" --tray",StringComparison.OrdinalIgnoreCase))k.DeleteValue("JarvisDesktop3",false);
    }
   }
   Alert(count+" de "+paths.Length+" arquivo(s) movido(s). Confira a Lixeira do Windows.");
  }catch(Exception e){A.ShowPanel();Alert("Confira os arquivos e a Lixeira. "+e.GetBaseException().Message);}
  finally{occupied=false;}
 }
 [ComImport,Guid("947AAB5F-0A5C-4C13-B4D6-4BF7836FC9F8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IFiles{
  void Advise();void Unadvise();void SetOperationFlags(uint flags);void SetProgressMessage();void SetProgressDialog();void SetProperties();void SetOwnerWindow(IntPtr hwnd);
  void ApplyPropertiesToItem();void ApplyPropertiesToItems();void RenameItem();void RenameItems();void MoveItem();void MoveItems();void CopyItem();void CopyItems();
  void DeleteItem(IntPtr item,IntPtr sink);void DeleteItems();void NewItem();void PerformOperations();void GetAnyOperationsAborted([MarshalAs(UnmanagedType.Bool)]out bool aborted);
 }
 [DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true,PreserveSig=false)]
 static extern void SHCreateItemFromParsingName(string path,IntPtr ctx,ref Guid id,out IntPtr item);
 static void Recycle(string[] paths){
  var op=(IFiles)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("3AD05575-8857-4850-9277-11B85BDB8E09")));
  try{
   // RECYCLEONDELETE, ADDUNDORECORD, ALLOWUNDO e WANTNUKEWARNING. Sem modo silencioso.
   op.SetOperationFlags(0x00080000|0x20000000|0x0040|0x4000);
   if(W.IsVisible)op.SetOwnerWindow(A.hwnd);
   var iid=new Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE");
   foreach(string path in paths){
    IntPtr item;SHCreateItemFromParsingName(path,IntPtr.Zero,ref iid,out item);
    try{op.DeleteItem(item,IntPtr.Zero);}finally{Marshal.Release(item);}
   }
   op.PerformOperations();
  }finally{Marshal.ReleaseComObject(op);}
 }
}

}
