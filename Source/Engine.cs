using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Microsoft.Win32;

static class Engine {
 public const string Name="Assembly-CSharp.dll", Game="Internet Cafe Simulator 2", Current="2.5.3";
 public static bool Ru=true;
 public static string L(string r,string e){return Ru?r:e;}
 public static string Version(byte[] data){
  string version;
  using(var sha=SHA256.Create())
   return Builds.Known.TryGetValue(BitConverter.ToString(sha.ComputeHash(data)).Replace("-","").ToLowerInvariant(),out version)?version:"?";
 }
 public static string Find(string root){
  if(String.IsNullOrWhiteSpace(root))return null;
  foreach(string folder in new[]{root,Path.Combine(root,"windows_content"),Path.Combine(root,Game)})
   foreach(string sub in new[]{"","Managed",Path.Combine(Game+"_Data","Managed")}){
    var file=Path.Combine(folder,sub,Name);
    if(File.Exists(file))return Path.GetFullPath(file);
   }
  return null;
 }
 static IEnumerable<string> Entries(string file,string key){
  var list=new List<string>();
  try{
   foreach(Match m in Regex.Matches(File.ReadAllText(file),"\""+key+"\"\\s*\"([^\"]+)\"", RegexOptions.IgnoreCase))
    list.Add(m.Groups[1].Value.Replace(@"\\",@"\"));
  }catch(IOException){}catch(UnauthorizedAccessException){}
  return list;
 }
 public static IEnumerable<string> Search(string steam){
  var libs=new HashSet<string>(StringComparer.OrdinalIgnoreCase){steam};
  libs.UnionWith(Entries(Path.Combine(steam,"steamapps","libraryfolders.vdf"),"path"));
  foreach(var lib in libs){
   var apps=Path.Combine(lib,"steamapps");
   var dirs=new List<string>{Game,"InternetCafeSimulator2"};
   try{
    foreach(var acf in Directory.GetFiles(apps,"appmanifest_*.acf"))
     if(Entries(acf,"name").Any(n=>n.Equals(Game,StringComparison.OrdinalIgnoreCase)))
      dirs.AddRange(Entries(acf,"installdir").Where(n=>Path.GetFileName(n)==n));
   }catch(IOException){}catch(UnauthorizedAccessException){}
   foreach(var dir in dirs){
    var found=Find(Path.Combine(apps,"common",dir));
    if(found!=null)yield return found;
   }
  }
 }
 public static string Detect(){
  var roots=new List<string>();
  foreach(var key in new[]{@"HKEY_CURRENT_USER\Software\Valve\Steam",@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam",@"HKEY_LOCAL_MACHINE\SOFTWARE\Valve\Steam"})
   try{roots.Add(Registry.GetValue(key,key.Contains("CURRENT_USER")?"SteamPath":"InstallPath",null) as string);}catch(System.Security.SecurityException){}
  roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam"));
  return roots.Where(x=>Directory.Exists(x)).Distinct().SelectMany(Search).FirstOrDefault();
 }
 public static string Save=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"AppData","LocalLow","Cheesecake Dev",Game,"save-data.save");
 public static string Home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ICS2-QuickSave","Backups");
 public static string Backup(string file){
  var choices=new List<string>{file+".bak",file+".original",Path.Combine(Path.GetDirectoryName(file),"Assembly-CSharp.original.dll"),Path.Combine(AppDomain.CurrentDomain.BaseDirectory,Name)};
  if(Directory.Exists(Home))choices.AddRange(Directory.GetDirectories(Home).OrderByDescending(x=>x).Select(x=>Path.Combine(x,"original.dll")));
  return choices.FirstOrDefault(x=>File.Exists(x)&&new FileInfo(x).Length==3044352&&Version(File.ReadAllBytes(x))=="Steam");
 }
 static void CheckGame(){
  foreach(var p in Process.GetProcesses())using(p){
   try{
    if(p.ProcessName.Replace(" ","").Equals("InternetCafeSimulator2",StringComparison.OrdinalIgnoreCase))
     throw new IOException(L("Сначала закрой игру.","Close the game first."));
   }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
  }
 }
 public static string Apply(string file,string expected,string original,bool remove){
  CheckGame();
  var before=File.ReadAllBytes(file);
  var v=Version(before);
  if(v=="?"||v!=expected||v==(remove?"Steam":Current)||(File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)
   throw new IOException(L("Неизвестная или изменённая DLL.","Unknown or changed DLL."));
  var clean=v=="Steam"||v=="1"?QuickSave.Original((byte[])before.Clone()):File.ReadAllBytes(original);
  if(Version(clean)!="Steam")throw new IOException(L("Нужен оригинал Steam 1.2.5.","Original Steam 1.2.5 DLL required."));
  var result=remove?clean:QuickSave.Build(clean);
  var target=remove?"Steam":Current;
  if(Version(result)!=target)throw new IOException(L("Ошибка проверки результата.","Output verification failed."));
  var dir=Path.Combine(Home,DateTime.Now.ToString("yyyyMMdd-HHmmss-")+Guid.NewGuid().ToString("N").Substring(0,8));
  Directory.CreateDirectory(dir);
  File.WriteAllBytes(Path.Combine(dir,"original.dll"),clean);
  File.WriteAllBytes(Path.Combine(dir,"before.dll"),before);
  try{File.Copy(Save,Path.Combine(dir,"save-data.save"));}catch(FileNotFoundException){}catch(DirectoryNotFoundException){}
  var tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   File.WriteAllBytes(tmp,result);
   CheckGame();
   if(Version(File.ReadAllBytes(tmp))!=target||Version(File.ReadAllBytes(file))!=v||Version(File.ReadAllBytes(Path.Combine(dir,"original.dll")))!="Steam")
    throw new IOException(L("Файлы изменились. Повтори проверку.","Files changed. Check again."));
   File.Replace(tmp,file,null);
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
  return dir;
 }
}
