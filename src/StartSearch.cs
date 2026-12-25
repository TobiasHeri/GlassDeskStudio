using System;
using System.IO;
using System.Linq;
using System.Data.OleDb;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace GlassDesk
{
    internal sealed class StartEntry
    {
        internal readonly string Name,Path,Kind,Executable;
        internal readonly bool Pin;
        internal StartEntry(string name,string path,string kind,bool pin=false,string executable=null) {
            Name=name; Path=path; Kind=kind; Pin=pin; Executable=executable;
        }
    }

    internal static class StartSearch
    {
        static readonly object gate=new object();
        static List<StartEntry> cache;
        static DateTime expires;
        static string Compact(string text) {
            return new string(text.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
        }
        internal static int Score(string name,string query)
        {
            if(query.Length==0) return 1;
            string a=name.ToLowerInvariant(),b=query.ToLowerInvariant();
            if(a==b) return 1000;
            string compact=Compact(b);
            if(compact.Length>0 && Compact(a)==compact) return 960;
            if(a.StartsWith(b,StringComparison.Ordinal)) return 850-Math.Min(90,a.Length);
            if(a.Contains(b)) return 700;
            if(compact.Length>0 && Compact(a).Contains(compact)) return 650;
            string[] words=a.Split(new[]{' ','.','_','-'},StringSplitOptions.RemoveEmptyEntries);
            if(b.Length>=2 && new string(words.Select(w=>w[0]).ToArray()).StartsWith(b,StringComparison.Ordinal)) return 600;
            if(b.Split(' ').All(w=>a.Contains(w))) return 550;
            return 0;
        }
        internal static List<StartEntry> Rank(IEnumerable<StartEntry> items,string q,string kind) {
            bool all=kind=="";
            bool studio=Compact(q)=="glassdesk";
            bool power=all && q.Equals("power",StringComparison.OrdinalIgnoreCase);
            return items.Where(i=>all || i.Kind==kind)
                .Select(i=>new {Item=i,Points=i.Path=="studio:" && studio?1100:Score(i.Name,q)})
                .Where(x=>x.Points>0)
                .OrderByDescending(x=>all && x.Item.Kind=="app")
                .ThenByDescending(x=>power && x.Item.Kind=="app" &&
                    (x.Item.Name.Equals("PowerShell",StringComparison.OrdinalIgnoreCase) ||
                     x.Item.Name.Equals("Windows PowerShell",StringComparison.OrdinalIgnoreCase) ||
                     x.Item.Name.StartsWith("PowerShell 7",StringComparison.OrdinalIgnoreCase)))
                .ThenByDescending(x=>x.Points+(x.Item.Path=="studio:"?25:x.Item.Pin?10:0))
                .ThenBy(x=>x.Item.Name,StringComparer.CurrentCultureIgnoreCase)
                .GroupBy(x=>x.Item.Path,StringComparer.OrdinalIgnoreCase)
                .Select(g=>g.First().Item).Take(200).ToList();
        }
        static void Release(object o) { if(o!=null && Marshal.IsComObject(o)) Marshal.ReleaseComObject(o); }
        internal static List<StartEntry> Apps()
        {
            lock(gate) {
                if(cache!=null && DateTime.UtcNow<expires) return cache;
                var list=new List<StartEntry>();
                dynamic shell=null,folder=null,items=null;
                try {
                    shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
                    folder=shell.NameSpace("shell:AppsFolder");
                    items=folder.Items();
                    int count=items.Count;
                    for(int i=0;i<count;i++) {
                        dynamic item=items.Item(i);
                        try {
                            if(item==null) continue;
                            string name=item.Name,path=item.Path;
                            if(string.IsNullOrEmpty(name) || string.IsNullOrEmpty(path)) continue;
                            if(!Path.IsPathRooted(path)) path=@"shell:AppsFolder\"+path;
                            // Desktop apps in AppsFolder often expose an ID instead of
                            // an exe. Keep the actual launch command intact for arguments.
                            string executable=null;
                            if(path.StartsWith("shell:",StringComparison.OrdinalIgnoreCase)) {
                                try {
                                    string link=item.ExtendedProperty("System.Link.TargetParsingPath") as string;
                                    if(!string.IsNullOrEmpty(link) && link.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))
                                        executable=Environment.ExpandEnvironmentVariables(link);
                                } catch(COMException) { executable=null; } // virtual shell item
                            }
                            if(executable!=null && executable.IndexOf(@"\WindowsApps\",StringComparison.OrdinalIgnoreCase)>=0)
                                {
                                    string resolved=PackageTarget.Resolve(executable,name);
                                    if(resolved.StartsWith(PackageTarget.Shell,StringComparison.OrdinalIgnoreCase))path=resolved;
                                }
                            list.Add(new StartEntry(name,path,"app",false,executable));
                        } finally { Release(item); }
                    }
                } catch(Exception ex) { Program.Log(ex); }
                finally { Release(items); Release(folder); Release(shell); }
                foreach(var root in new[]{Environment.SpecialFolder.Programs,Environment.SpecialFolder.CommonPrograms}) {
                    string dir=Environment.GetFolderPath(root);
                    if(string.IsNullOrEmpty(dir)) continue;
                    try {
                        foreach(string path in Directory.EnumerateFiles(dir,"*.lnk",SearchOption.AllDirectories)) {
                            string name=Path.GetFileNameWithoutExtension(path);
                            if(!list.Any(i=>i.Name.Equals(name,StringComparison.OrdinalIgnoreCase))) list.Add(new StartEntry(name,path,"app"));
                        }
                    } catch(IOException) { continue; } catch(UnauthorizedAccessException) { continue; }
                }
                cache=list; expires=DateTime.UtcNow.AddMinutes(2);
                return list;
            }
        }
        static readonly SemaphoreSlim slot=new SemaphoreSlim(1,1);
        internal static List<StartEntry> Files(string q,CancellationToken token,out bool indexed)
        {
            var list=new List<StartEntry>();
            indexed=false;
            if(q.Length<2 || token.IsCancellationRequested) return list;
            slot.Wait(token);
            try {
                foreach(string dir in new[]{Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads")}) {
                    if(string.IsNullOrEmpty(dir) || dir.StartsWith(@"\\")) continue;
                    try {
                        foreach(string file in Directory.EnumerateFileSystemEntries(dir).Take(5000)) {
                            token.ThrowIfCancellationRequested();
                            string name=Path.GetFileName(file);
                            if(Score(name,q)>0) list.Add(new StartEntry(name,file,"file"));
                        }
                    } catch(IOException) { continue; } catch(UnauthorizedAccessException) { continue; }
                }
                token.ThrowIfCancellationRequested();
                string[] words=q.Split(new[]{' ','_','%','*','[',']'},StringSplitOptions.RemoveEmptyEntries);
                if(words.Length==0) return list;
                string where=string.Join(" AND ",words.Take(8).Select(w=>"System.FileName LIKE '%"+w.Replace("'","''")+"%'"));
                using(var db=new OleDbConnection("Provider=Search.CollatorDSO;Extended Properties='Application=Windows';")) {
                    db.Open();
                    using(var cmd=db.CreateCommand()) {
                        cmd.CommandTimeout=3;
                        cmd.CommandText="SELECT TOP 200 System.ItemPathDisplay, System.FileName FROM SystemIndex WHERE scope='file:' AND "+where+" ORDER BY System.DateModified DESC";
                        using(var reader=cmd.ExecuteReader()) {
                            while(reader.Read()) {
                                token.ThrowIfCancellationRequested();
                                string path=reader[0] as string,name=reader[1] as string;
                                if(!string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(path) && path.Length>2 && path[1]==':')
                                    list.Add(new StartEntry(name,path,"file"));
                            }
                        }
                        indexed=true;
                    }
                }
            } catch(OleDbException) { indexed=false; }
              catch(InvalidOperationException) { indexed=false; }
            finally { slot.Release(); }
            return list;
        }
    }
}
