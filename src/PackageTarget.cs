using System;
using System.IO;
using System.Text;
using System.Xml;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace GlassDesk {
 internal static class PackageTarget {
  internal const string Shell=@"shell:AppsFolder\";
  internal const string Calculator=Shell+"Microsoft.WindowsCalculator_8wekyb3d8bbwe!App";
  internal const string Chat=Shell+"OpenAI.Codex_2p2nqsd0c76g0!App";
  static readonly Dictionary<string,string> cache=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  [DllImport("kernel32",CharSet=CharSet.Unicode,ExactSpelling=true)]
  static extern int GetPackagesByPackageFamily(string family,ref uint count,[Out] IntPtr[] names,ref uint length,IntPtr buffer);
  [DllImport("kernel32",CharSet=CharSet.Unicode,ExactSpelling=true)]
  static extern int GetPackagePathByFullName(string full,ref uint length,StringBuilder path);

  static string Install(string family){
   uint count=0,length=0;
   if(GetPackagesByPackageFamily(family,ref count,null,ref length,IntPtr.Zero)!=122 || count==0 || length>65536)return null;
   var names=new IntPtr[count];
   IntPtr data=Marshal.AllocHGlobal((int)length*2);
   try{
    if(GetPackagesByPackageFamily(family,ref count,names,ref length,data)!=0)return null;
    for(int i=0;i<count;i++){
     string full=Marshal.PtrToStringUni(names[i]);
     if(full.Split('_').Length!=5 || full.Split('_')[3]!="")continue;
     var root=new StringBuilder(32768);uint size=(uint)root.Capacity;
     if(GetPackagePathByFullName(full,ref size,root)==0)return root.ToString();
    }
   }finally{Marshal.FreeHGlobal(data);}
   return null;
  }
  // Match only registered applications with the same publisher and relative executable.
  internal static string Resolve(string path,string label=""){
   if(string.IsNullOrEmpty(path))return path;
   if(path.EndsWith(@"\ApplicationFrameHost.exe",StringComparison.OrdinalIgnoreCase)){
    if(label=="Rechner"||label=="Calculator"||label=="Taschenrechner")return Calculator;
    if(DockItem.IsSettings(path,label))return "ms-settings:";
   }
   if(path.EndsWith(@"\calc.exe",StringComparison.OrdinalIgnoreCase) &&
     path.Equals(Path.Combine(Environment.SystemDirectory,"calc.exe"),StringComparison.OrdinalIgnoreCase))return Calculator;
   int marker=path.IndexOf(@"\WindowsApps\",StringComparison.OrdinalIgnoreCase);
   if(marker<0||!path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))return path;
   string saved;
   lock(cache)if(cache.TryGetValue(path,out saved))return saved;
   try{
    string tail=path.Substring(marker+@"\WindowsApps\".Length);
    int slash=tail.IndexOf('\\');
    if(slash<=0)return path;
    var fields=tail.Substring(0,slash).Split('_');
    Version version;
    if(fields.Length!=5||!Version.TryParse(fields[1],out version)||fields[4].Length!=13)return path;
    string family=fields[0]+"_"+fields[4],relative=tail.Substring(slash+1);
    string root=Install(family);
    if(root==null)return path;
    var xml=new XmlDocument{XmlResolver=null};
    xml.Load(Path.Combine(root,"AppxManifest.xml"));
    string target=null;
    foreach(XmlElement app in xml.GetElementsByTagName("Application")){
     if(!relative.Equals(app.GetAttribute("Executable").Replace('/','\\'),StringComparison.OrdinalIgnoreCase))continue;
     var visual=app.SelectSingleNode("*[local-name()='VisualElements']") as XmlElement;
     if(visual==null||visual.GetAttribute("AppListEntry")=="none")continue;
     if(target!=null)return path;
     target=Shell+family+"!"+app.GetAttribute("Id");
    }
    lock(cache)cache[path]=target??path;
    return target??path;
   }catch(Exception e){Program.Log(e);}
   return path;
  }
 }
}
