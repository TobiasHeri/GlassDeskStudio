using System;
using GlassDesk;
class PackageProbe {
 [STAThread] static void Main(string[] args){
  var apps=StartSearch.Apps();
  var results=StartSearch.Rank(apps,"ChatGPT","app");
  foreach(var r in results)Console.WriteLine(r.Name+" -> "+r.Path);
  int good=0;
  foreach(var app in apps){
   if(!app.Path.StartsWith(PackageTarget.Shell)||!app.Path.Contains("!"))continue;
   using(var icon=Native.GetLargeIcon(app.Path,96)){
    if(icon==null)Console.WriteLine("Missing: "+app.Name);else good++;
   }
  }
  Console.WriteLine("Loaded: "+good);
  if(args.Length==1&&args[0]=="--open-chat"){
   if(results.Count==0||results[0].Path!=PackageTarget.Chat)throw new Exception("wrong result");
   StartLaunch.Open(results[0],System.Windows.Forms.Screen.PrimaryScreen);StartLaunch.Cancel();return;
  }
  foreach(var path in args){
   string target=PackageTarget.Resolve(path);
   var pin=DockItem.Parse("app|"+path+"|Codex");
   Console.WriteLine(path+" -> "+target+" "+pin.Name+" key="+pin.ExeKey);
   var icon=pin.Icon;
   if(icon!=null)icon.Save("build/"+System.IO.Path.GetFileNameWithoutExtension(path)+".png",System.Drawing.Imaging.ImageFormat.Png);
   Console.WriteLine(icon==null?"missing":icon.Width.ToString());pin.ResetIcon();
  }
 }
}
