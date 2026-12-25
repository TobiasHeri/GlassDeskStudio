// GlassDesk 2.5.1 - your background apps (the ones with an icon by the clock: Discord, Steam, OneDrive...)
// for the top bar, because with the taskbar hidden you can't reach them any more. Windows 11 keeps a list of
// them with a picture of each icon (Control Panel\NotifyIconSettings); Windows 10 keeps a similar list
// (TrayNotify\IconStreams). Only apps that are running right now are shown.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;
using System.Windows.Forms;

namespace GlassDesk
{
    internal static class TrayApps
    {
        public class Entry { public string Exe = "", Name = "", Key = ""; public Bitmap Icon; public bool Promoted; }

        static List<Entry> list = new List<Entry>();
        static int at;
        static bool loaded, reading;
        static int generation;
        static string filter;
        static readonly Dictionary<string, Bitmap> icons = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);

        /// <summary>The running background apps, the ones shown by the clock first. Checked every few seconds.</summary>
        public static List<Entry> Get(App app)
        {
            if (app.Preview) return Samples();
            if (filter != app.Settings.MenuBarTrayHidden) {
                filter = app.Settings.MenuBarTrayHidden;
                Forget();
            }
            if (!reading && (!loaded || unchecked((uint)(Environment.TickCount - at)) >= 4000))
                Refresh(filter, generation);
            return list;
        }

        // One scanner for all bars. Publish a complete snapshot back on the WinForms thread.
        static async void Refresh(string hiddenNames, int request)
        {
            reading = true;
            try {
                var next = await System.Threading.Tasks.Task.Run(() => Read(hiddenNames));
                if (generation == request) list = next;
            } catch (Exception ex) { Program.Log(ex); }
            finally {
                reading = false;
                loaded = generation == request;
                at = Environment.TickCount;
            }
        }

        static List<Entry> Read(string hiddenNames)
        {
            var running = new Dictionary<string,List<int>>(StringComparer.OrdinalIgnoreCase);
            var resolved = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            int session;
            using(var own=Process.GetCurrentProcess()) session=own.SessionId;
            foreach (var p in ProcessNames(session)) {
                List<int> ids;
                if(!running.TryGetValue(p.Value,out ids)) running[p.Value]=ids=new List<int>();
                ids.Add(p.Key);
            }
            var hidden = new HashSet<string>(hiddenNames.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries), StringComparer.OrdinalIgnoreCase);
            string self = Path.GetFileNameWithoutExtension(System.Windows.Forms.Application.ExecutablePath);
            var found = new List<Entry>();
            var byName = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
            Action<string, byte[], string, bool> add = (exe, png, tip, promoted) =>
            {
                exe = Resolve(exe);
                if (exe.Length == 0 || !exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return;
                string name = Path.GetFileNameWithoutExtension(exe);
                if (!running.ContainsKey(name) || hidden.Contains(name) || string.Equals(name, self, StringComparison.OrdinalIgnoreCase) || string.Equals(name, "explorer", StringComparison.OrdinalIgnoreCase)) return;
                // Prefer the live package path over old notification records left by Store updates.
                string live;
                if(!resolved.TryGetValue(name,out live)) resolved[name]=live=RunningPath(name,running[name]);
                if(!string.IsNullOrEmpty(live)) exe=live;
                // Windows keeps an entry for every version an app ever had (Store apps move to a new folder on
                // each update): one per app, the newest one that is still there
                Entry e;
                if (byName.TryGetValue(name, out e))
                {
                    e.Promoted |= promoted;
                    if (!File.Exists(e.Exe) && File.Exists(exe)) { e.Exe = exe; e.Icon = IconFor(exe, png) ?? e.Icon; }
                    return;
                }
                e = new Entry { Exe = exe, Key = name, Promoted = promoted };
                string friendly = DockApps.FriendlyName(File.Exists(exe) ? exe : name + ".exe");
                string t = (tip ?? "").Split('\n')[0].Trim();
                // names like "WhatsApp.Root" are file names, not app names: the app's own tooltip reads better
                bool poor = string.IsNullOrEmpty(friendly) || friendly.Contains(".") || string.Equals(friendly, name, StringComparison.OrdinalIgnoreCase);
                e.Name = poor && t.Length > 0 && t.Length < 40 ? t : string.IsNullOrEmpty(friendly) ? name : friendly;
                if (e.Name.EndsWith(".Root")) e.Name = e.Name.Substring(0, e.Name.Length - 5);
                e.Icon = IconFor(exe, png);
                byName[name] = e;
                found.Add(e);
            };
            // Windows 11
            foreach (var r in Records()) add(r.Exe, r.Png, r.Tip, r.Promoted);
            // Windows 10
            if (found.Count == 0)
                foreach (string exe in Win10List()) add(exe, null, "", false);
            found.Sort((a, b) => a.Promoted != b.Promoted ? (a.Promoted ? -1 : 1) : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            return found;
        }

        // ---- the two expensive questions, asked again only when the answer can have changed ----
        // Both run on the one scanner at a time.
        [DllImport("psapi.dll", SetLastError = true)] static extern bool EnumProcesses([Out] int[] ids, int size, out int used);
        [DllImport("kernel32.dll")] static extern bool ProcessIdToSessionId(int id, out int session);
        static Dictionary<int, string> known = new Dictionary<int, string>(); static int knownAt;
        /// <summary>Every program of this sign-in with its name. Only programs that are new since the last look are opened.</summary>
        internal static Dictionary<int, string> ProcessNames(int session)
        {
            var ids = new int[1024]; int used;
            while (true)
            {
                if (!EnumProcesses(ids, ids.Length * 4, out used)) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                if (used < ids.Length * 4) break;
                ids = new int[ids.Length * 2];
            }
            // Windows gives numbers of closed programs to new ones, so look at all of them afresh now and then
            if (unchecked((uint)(Environment.TickCount - knownAt)) > 60000) { known.Clear(); knownAt = Environment.TickCount; }
            var now = new Dictionary<int, string>();
            for (int i = 0; i < used / 4; i++)
            {
                int id = ids[i], belongs; string name;
                if (id == 0 || !ProcessIdToSessionId(id, out belongs) || belongs != session) continue;
                if (!known.TryGetValue(id, out name))
                {
                    string model;
                    name = Path.GetFileName(Identity(id, out model));
                    if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name = name.Substring(0, name.Length - 4);
                    if (name.Length == 0)
                        try { using (var p = Process.GetProcessById(id)) name = p.ProcessName; }
                        catch (ArgumentException) { continue; }
                        catch (InvalidOperationException) { continue; }
                        catch (System.ComponentModel.Win32Exception) { continue; }
                }
                now[id] = name;
            }
            known = now;
            return now;
        }

        sealed class Record { public string Exe, Tip; public byte[] Png; public bool Promoted; }
        [DllImport("advapi32.dll")]
        static extern int RegNotifyChangeKeyValue(Microsoft.Win32.SafeHandles.SafeRegistryHandle key, bool subtree, int filter, Microsoft.Win32.SafeHandles.SafeWaitHandle signal, bool asynchronous);
        static RegistryKey watched; static System.Threading.ManualResetEvent changed; static List<Record> records;
        /// <summary>Windows 11's list. Windows says when something in it changes; until then the last copy is right.</summary>
        static List<Record> Records()
        {
            if (records != null && changed != null && !changed.WaitOne(0)) return records;
            records = null;   // whatever goes wrong below, the old list is not passed off as the new one
            try { return ReadRecords(); }
            catch { if (watched != null) { watched.Dispose(); watched = null; } throw; }   // the key was deleted: open the new one next time
        }
        static List<Record> ReadRecords()
        {
            var next = new List<Record>();
            if (watched == null) watched = Registry.CurrentUser.OpenSubKey(@"Control Panel\NotifyIconSettings");
            if (watched == null) return next;
            if (changed == null) changed = new System.Threading.ManualResetEvent(false);
            changed.Reset();
            // ask before reading, so a change while reading is not missed; without an answer the list is read every time
            bool told = RegNotifyChangeKeyValue(watched.Handle, true, 0x1 | 0x4 | 0x10000000 /*thread agnostic*/, changed.SafeWaitHandle, true) == 0;
            foreach (string sub in watched.GetSubKeyNames())
                using (var s = watched.OpenSubKey(sub))
                {
                    if (s == null) continue;
                    object pr = s.GetValue("IsPromoted");
                    next.Add(new Record { Exe = s.GetValue("ExecutablePath") as string ?? "", Png = s.GetValue("IconSnapshot") as byte[],
                        Tip = s.GetValue("InitialTooltip") as string ?? "", Promoted = pr is int && (int)pr != 0 });
                }
            if (told) records = next; else { watched.Dispose(); watched = null; }
            return next;
        }

        static Bitmap IconFor(string exe, byte[] png)
        {
            string key = exe + "|" + (png == null ? 0 : png.Length);
            Bitmap b;
            if (icons.TryGetValue(key, out b)) return b;
            b = null;
            if (png != null && png.Length > 8)
                try { using (var ms = new MemoryStream(png)) using (var img = Image.FromStream(ms)) b = new Bitmap(img); } catch { b = null; }
            if (b == null && File.Exists(exe))
                try { using (var ic = Icon.ExtractAssociatedIcon(exe)) if (ic != null) b = ic.ToBitmap(); } catch { }
            icons[key] = b;
            return b;
        }

        // ---- paths: Windows writes some folders as {GUID}\rest ----
        [DllImport("shell32.dll")] static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid id, uint flags, IntPtr token, out IntPtr path);
        static string Resolve(string p)
        {
            p = (p ?? "").Trim();
            if (p.StartsWith("{") && p.IndexOf('}') > 0)
            {
                int e = p.IndexOf('}');
                try
                {
                    IntPtr ptr;
                    if (SHGetKnownFolderPath(new Guid(p.Substring(1, e - 1)), 0, IntPtr.Zero, out ptr) == 0)
                    {
                        string root = Marshal.PtrToStringUni(ptr); Marshal.FreeCoTaskMem(ptr);
                        p = root + p.Substring(e + 1);
                    }
                }
                catch { return ""; }
            }
            return Environment.ExpandEnvironmentVariables(p);
        }

        /// <summary>Windows 10's list: 1640-byte records after a 20-byte header; each starts with the path,
        /// in UTF-16 with the letters shifted by 13 (ROT13).</summary>
        static List<string> Win10List()
        {
            var l = new List<string>();
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\TrayNotify"))
                {
                    var data = k == null ? null : k.GetValue("IconStreams") as byte[];
                    if (data == null || data.Length < 20) return l;
                    int count = BitConverter.ToInt32(data, 12);
                    for (int i = 0; i < count; i++)
                    {
                        int o = 20 + i * 1640;
                        if (o + 528 > data.Length) break;
                        string s = Encoding.Unicode.GetString(data, o, 528);
                        int z = s.IndexOf('\0'); if (z >= 0) s = s.Substring(0, z);
                        var sb = new StringBuilder(s.Length);
                        foreach (char c in s)
                            sb.Append(c >= 'a' && c <= 'z' ? (char)('a' + (c - 'a' + 13) % 26) : c >= 'A' && c <= 'Z' ? (char)('A' + (c - 'A' + 13) % 26) : c);
                        l.Add(sb.ToString());
                    }
                }
            }
            catch { }
            return l;
        }

        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access,bool inherit,int id);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h,int flags,StringBuilder path,ref int length);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
        static extern int GetApplicationUserModelId(IntPtr h,ref uint length,StringBuilder id);

        internal static string Identity(int pid,out string model)
        {
            model="";
            IntPtr h=OpenProcess(0x1000,false,pid);
            if(h==IntPtr.Zero) return "";
            try {
                var path=new StringBuilder(2048); int size=path.Capacity;
                if(!QueryFullProcessImageName(h,0,path,ref size)) return "";
                var id=new StringBuilder(256); uint length=(uint)id.Capacity;
                if(GetApplicationUserModelId(h,ref length,id)==0) model=id.ToString();
                return path.ToString();
            } finally { CloseHandle(h); }
        }
        static string RunningPath(string name,List<int> ids)
        {
            string result="";
            foreach(int id in ids) {
                string model,path=Identity(id,out model);
                if(!Same(name,Path.GetFileNameWithoutExtension(path))) continue;
                if(result.Length>0 && !Same(result,path)) return "";
                result=path;
            }
            return result;
        }
        static bool Same(string a,string b) { return !string.IsNullOrEmpty(a) && string.Equals(a,b,StringComparison.OrdinalIgnoreCase); }
        internal static string LaunchTarget(Entry e,string model)
        {
            if(!string.IsNullOrEmpty(model) && model.Contains("!")) return @"shell:AppsFolder\"+model;
            if(Same(e.Key,"WhatsApp") || Same(e.Key,"WhatsApp.Root")) return "whatsapp:";
            if(Same(e.Key,"ms-teams")) return "msteams:";
            return e.Exe;
        }
        static List<IntPtr> Windows(Entry e)
        {
            var windows=DockNative.AppWindows();
            windows.RemoveAll(h=>!Same(DockNative.ExeOf(h),e.Exe));
            return windows;
        }
        static void Feedback(string de,string en)
        {
            MessageBox.Show(Lang.Code=="de"?de:en,"GlassDesk Studio",MessageBoxButtons.OK,MessageBoxIcon.Information);
        }
        public static void Open(Entry e)
        {
            try {
                var windows=Windows(e);
                if(windows.Count!=0) { DockNative.Activate(windows[0]); return; }
                string target=null;
                using(var own=Process.GetCurrentProcess())
                foreach(var p in Process.GetProcessesByName(e.Key)) using(p) {
                    try {
                        string model;
                        if(p.SessionId!=own.SessionId || !Same(Identity(p.Id,out model),e.Exe)) continue;
                        if(target==null || model.Contains("!")) target=LaunchTarget(e,model);
                    } catch(InvalidOperationException) { continue; }
                }
                if(target==null) {
                    Forget();
                    Feedback("Keine passende laufende App gefunden.","No matching running app found."); return;
                }
                using(Process.Start(new ProcessStartInfo(target) { UseShellExecute=true })) {}
            } catch(Exception ex) {
                Program.Log(ex);
                Feedback(e.Name+" konnte nicht geöffnet werden.", "Could not open "+e.Name+".");
            }
        }
        public static void CloseWindows(Entry e)
        {
            var windows=Windows(e);
            if(windows.Count==0) Feedback("Keine offenen Fenster. Die App läuft im Hintergrund.","No windows open. The app is running in the background.");
            foreach(var h in windows) DockNative.CloseWindow(h);
        }
        internal static bool CanEnd(Entry e)
        {
            if(string.IsNullOrEmpty(e.Exe) || !Path.IsPathRooted(e.Exe) || Same(e.Exe,Application.ExecutablePath)) return false;
            string system=Environment.GetFolderPath(Environment.SpecialFolder.Windows)+Path.DirectorySeparatorChar;
            return !Path.GetFullPath(e.Exe).StartsWith(system,StringComparison.OrdinalIgnoreCase) &&
                Same(e.Key,Path.GetFileNameWithoutExtension(e.Exe)) && !Same(e.Key,"explorer");
        }
        public static void ConfirmExit(Entry e)
        {
            if(!CanEnd(e)) return;
            var matches=new List<Process>();
            try {
                using(var own=Process.GetCurrentProcess())
                foreach(var p in Process.GetProcessesByName(e.Key)) {
                    bool keep=false;
                    try {
                        string model;
                        if(p.Id!=own.Id && p.SessionId==own.SessionId && !p.HasExited &&
                            Same(Identity(p.Id,out model),e.Exe)) { matches.Add(p); keep=true; }
                    } catch(InvalidOperationException) { continue; }
                    finally { if(!keep) p.Dispose(); }
                }
                if(matches.Count==0) { Forget(); Feedback("App nicht mehr aktiv.","App no longer running."); return; }
                string warning=Lang.Code=="de"?
                    "Alle laufenden Instanzen dieser App sofort beenden? Ungespeicherte Änderungen können verloren gehen.":
                    "Force quit all running instances of this app? Unsaved changes may be lost.";
                if(MessageBox.Show(e.Name+"\n"+e.Exe+"\n\n"+warning,"GlassDesk Studio",MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes) return;
                foreach(var p in matches) {
                    string model;
                    try {
                        if(!p.HasExited && Same(Identity(p.Id,out model),e.Exe)) p.Kill();
                    } catch(InvalidOperationException) { if(!p.HasExited) throw; }
                }
                Forget();
            } catch(Exception ex) {
                Program.Log(ex);
                Feedback("Die App konnte nicht vollständig beendet werden.","Could not quit the entire app.");
            } finally { foreach(var p in matches) p.Dispose(); }
        }
        public static void Forget() { generation++; loaded=false; list=new List<Entry>(); }

        // ---- pictures for the preview ----
        static List<Entry> samples;
        static List<Entry> Samples()
        {
            if (samples != null) return samples;
            samples = new List<Entry>();
            var defs = new[] { new object[] { "Discord", Color.FromArgb(255, 88, 101, 242) }, new object[] { "Steam", Color.FromArgb(255, 23, 26, 33) }, new object[] { "OneDrive", Color.FromArgb(255, 0, 120, 212) }, new object[] { "Spotify", Color.FromArgb(255, 30, 215, 96) } };
            foreach (var d in defs)
            {
                var b = new Bitmap(32, 32);
                using (var g = Graphics.FromImage(b))
                {
                    Gfx.Setup(g);
                    Gfx.FillRound(g, (Color)d[1], new RectangleF(1, 1, 30, 30), 8);
                    var f = Gfx.F("Segoe UI", 14, FontStyle.Bold); using (var br = new SolidBrush(Color.White)) g.DrawString(((string)d[0]).Substring(0, 1), f, br, new RectangleF(0, 0, 32, 32), Gfx.Center);
                }
                samples.Add(new Entry { Name = (string)d[0], Key = (string)d[0], Icon = b, Promoted = true });
            }
            return samples;
        }
    }
}
