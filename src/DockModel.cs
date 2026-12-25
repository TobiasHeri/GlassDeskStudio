// GlassDesk 2.3 - what is in the dock: your apps, groups of apps, fences, folders, widgets and the
// Recycle Bin, plus the apps that are open right now. Saved in settings.ini as dock.N lines.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;

namespace GlassDesk
{
    internal enum DockKind { Start, App, Group, Running, Fence, Folder, Trash, Widget }

    internal class DockItem
    {
        public DockKind Kind;
        public string Path = "";        // app: program or shortcut; folder: the folder; fence: fence id; widget: widget id
        public string Name = "";
        public string CustomIcon = "";  // a picture you chose for it (PNG, ICO, JPG)
        public bool PackIcon;           // its icon came from the icon pack (drawn as it is, no tile)
        public static string IconFolder = "";   // an icon pack: pictures named like the apps
        public List<DockItem> Members;  // a group's apps

        // ---- while GlassDesk runs ----
        public readonly List<IntPtr> Windows = new List<IntPtr>();
        public bool Active;             // one of its windows is in front
        public float Scale = 1f;        // magnification, animated
        public float Appear = 1f;       // 0 → 1 when the item is added
        public float Pre;               // room opening up in front of it while you drag something in
        public int BounceUntil;         // tick count: bounces while the app starts (0 = not at all)
        /// <summary>Windows' tick count turns negative after 24.9 days, so it is never compared directly.</summary>
        public bool Bouncing { get { if (BounceUntil != 0 && unchecked(BounceUntil - Environment.TickCount) <= 0) BounceUntil = 0; return BounceUntil != 0; } }
        public RectangleF Box;          // where it was last drawn (window coordinates, without magnification offset)
        public RectangleF Hit;          // where it can be clicked
        Bitmap icon; bool iconTried; string exeKey;

        /// <summary>What makes two dock items the same app: the program they start, or their name when a
        /// shortcut has no program (File Explorer pinned to the taskbar is like that).</summary>
        public string SameKey
        {
            get
            {
                if (Kind == DockKind.Start) return "system:start";
                if (Kind != DockKind.App) return "";
                string n = (Name ?? "").Trim().ToLowerInvariant();
                string k = ExeKey;
                // the same program with different settings (web apps, folder shortcuts) is a different app
                string args = (Path ?? "").EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) ? DockNative.LinkArgs(Path).Trim().ToLowerInvariant() : "";
                if (args.Length == 0 && (k.EndsWith("\\explorer.exe") || n == "file explorer" || n == "explorer")) return "explorer";
                if (k.Length > 0) return args.Length > 0 ? k + "|" + args : k;
                string ext = System.IO.Path.GetExtension(Path ?? "").ToLowerInvariant();
                if (ext == ".lnk" || ext == ".url" || ext == ".exe") return "name:" + n;
                return "path:" + (Path ?? "").TrimEnd('\\').ToLowerInvariant();
            }
        }

        public bool AppLike { get { return Kind == DockKind.Start || Kind == DockKind.App || Kind == DockKind.Group || Kind == DockKind.Running; } }
        public bool Running { get { return Windows.Count > 0; } }

        /// <summary>The program this item stands for (lower case), used to find its open windows.</summary>
        public string ExeKey
        {
            get
            {
                if (exeKey != null) return exeKey;
                string p = PackageTarget.Resolve(Path ?? "",Name);
                if (Kind == DockKind.Running) exeKey = p.ToLowerInvariant();
                else if (Kind == DockKind.App)
                {
                    string ext = System.IO.Path.GetExtension(p).ToLowerInvariant();
                    if (ext == ".lnk") { string t = DockNative.LinkTarget(p); exeKey = t.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? PackageTarget.Resolve(t,Name).ToLowerInvariant() : ""; }
                    else if (p.StartsWith(PackageTarget.Shell,StringComparison.OrdinalIgnoreCase)) exeKey=p.ToLowerInvariant();
                    else if (ext == ".exe") exeKey = p.ToLowerInvariant();
                    else exeKey = "";
                }
                else exeKey = "";
                return exeKey;
            }
        }

        internal static bool IsSettings(string path, string name)
        {
            return path.StartsWith("ms-settings:", StringComparison.OrdinalIgnoreCase)
                || path.EndsWith(@"\SystemSettings.exe", StringComparison.OrdinalIgnoreCase)
                || (path.EndsWith(@"\ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase)
                    && (name == "Einstellungen" || name == "Settings"));
        }

        Bitmap FrameIcon()
        {
            foreach (var window in Windows)
            {
                var child = Native.FindWindowEx(window, IntPtr.Zero, "Windows.UI.Core.CoreWindow", null);
                if (child == IntPtr.Zero) continue;
                string model;
                string exe = TrayApps.Identity((int)DockNative.ProcessId(child), out model);
                if (IsSettings(exe, "")) return SettingsGear();
                if (model.Contains("!"))
                {
                    var image = Native.GetLargeIcon(@"shell:AppsFolder\" + model, 96);
                    if (image != null) return image;
                }
                if (exe.Length > 0 && !exe.Equals(Path, StringComparison.OrdinalIgnoreCase))
                    return Native.GetShellIcon(exe);
            }
            return null;
        }

        static Bitmap SettingsGear()
        {
            var image = new Bitmap(128,128);
            using (var g = Graphics.FromImage(image))
            using (var metal = new System.Drawing.Drawing2D.LinearGradientBrush(
                new Point(0,0), new Point(0,128), Color.FromArgb(160,185,209), Color.FromArgb(54,74,100)))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                var teeth = new PointF[32];
                for (int i=0; i<teeth.Length; i++) {
                    double angle = (i-0.5)*Math.PI/16, radius = i%4 < 2 ? 61 : 46;
                    teeth[i] = new PointF(64+(float)(radius*Math.Cos(angle)),64+(float)(radius*Math.Sin(angle)));
                }
                g.FillPolygon(metal,teeth);
                g.FillEllipse(Brushes.MidnightBlue,33,33,62,62);
                g.FillEllipse(Brushes.DeepSkyBlue,38,38,52,52);
                g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                g.FillEllipse(Brushes.Transparent,49,49,30,30);
            }
            return image;
        }

        public Bitmap Icon
        {
            get
            {
                if (iconTried) return icon;
                iconTried = true;
                try
                {
                    icon = LoadPicture(CustomIcon);
                    if (icon == null) { icon = FromPack(); PackIcon = icon != null; }
                    if (icon != null) return icon;
                    if (Kind == DockKind.Running || Kind == DockKind.App)
                    {
                        if (IsSettings(Path, Name)) return icon = SettingsGear();
                        string target=PackageTarget.Resolve(Path,Name);
                        if(target.StartsWith(PackageTarget.Shell,StringComparison.OrdinalIgnoreCase)){
                            icon=Native.GetLargeIcon(target,96);
                            if(icon!=null)return icon;
                        }
                        if (Path.EndsWith(@"\ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase))
                            {
                            icon=FrameIcon();
                            if(icon==null && Windows.Count==0)iconTried=false;
                            return icon;
                        }
                    }
                    if (Kind == DockKind.Trash) icon = Native.GetStockIcon(Native.RecycleBinFull() ? 32u : 31u);
                    else if ((Kind == DockKind.App || Kind == DockKind.Running || Kind == DockKind.Folder) && Path.Length > 0 && !Path.Contains("://") && !Path.EndsWith(":"))
                        icon = Native.GetShellIcon(Path);
                }
                catch (Exception ex) { Program.Log(ex); }
                return icon;
            }
        }
        internal static Bitmap LoadPicture(string f)
        {
            try
            {
                if (string.IsNullOrEmpty(f) || !File.Exists(f)) return null;
                if (f.EndsWith(".ico", StringComparison.OrdinalIgnoreCase)) using (var ic = new System.Drawing.Icon(f, 256, 256)) return ic.ToBitmap();
                using (var fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var img = Image.FromStream(fs))
                {
                    // keep it small: icons are drawn at most ~150 px
                    int s = Math.Min(256, Math.Max(img.Width, img.Height));
                    var b = new Bitmap(s, s, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                    using (var g = Graphics.FromImage(b))
                    {
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        float k = (float)s / Math.Max(img.Width, img.Height);
                        g.DrawImage(img, (s - img.Width * k) / 2, (s - img.Height * k) / 2, img.Width * k, img.Height * k);
                    }
                    return b;
                }
            }
            catch { return null; }
        }
        static string Squash(string s) { var sb = new System.Text.StringBuilder(); foreach (char c in (s ?? "").ToLowerInvariant()) if (char.IsLetterOrDigit(c)) sb.Append(c); return sb.ToString(); }
        /// <summary>Looks in the icon pack for a picture named like this app ("Google Chrome.png", "chrome.png", "spotify.png"...).</summary>
        Bitmap FromPack()
        {
            if (string.IsNullOrEmpty(IconFolder) || !Directory.Exists(IconFolder)) return null;
            var want = new List<string>();
            want.Add(Squash(Name));
            if (Path.Length > 0) want.Add(Squash(System.IO.Path.GetFileNameWithoutExtension(Path)));
            // a web app (a browser shortcut that opens one site) is not the browser: only its own name counts
            string exeName = ExeKey.Length > 0 ? System.IO.Path.GetFileNameWithoutExtension(ExeKey).ToLowerInvariant() : "";
            bool webApp = exeName.EndsWith("_proxy") || (Path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) && DockNative.LinkArgs(Path).IndexOf("--app", StringComparison.OrdinalIgnoreCase) >= 0);
            if (webApp) return FindInPack(want);
            if (ExeKey.Length > 0) want.Add(Squash(System.IO.Path.GetFileNameWithoutExtension(ExeKey)));
            if (Kind == DockKind.Trash) { want.Add("trash"); want.Add("recyclebin"); }
            if (Kind == DockKind.Start) { want.Add("start"); want.Add("launchpad"); want.Add("apps"); }
            if (Kind == DockKind.Folder) want.Add("folder");
            // Windows apps and the Mac-style picture that stands for them in most icon packs
            var extra = new List<string>();
            foreach (string w0 in want)
            {
                string a;
                if (Aliases.TryGetValue(w0, out a)) extra.AddRange(a.Split(','));
                foreach (var kv in Aliases) if (kv.Key.Length >= 6 && w0.Contains(kv.Key)) extra.AddRange(kv.Value.Split(','));
            }
            want.AddRange(extra);
            return FindInPack(want);
        }
        Bitmap FindInPack(List<string> want)
        {
            var idx = PackIndex(IconFolder);
            string f;
            foreach (string w in want) if (w.Length > 1 && idx.TryGetValue(w, out f)) return LoadPicture(f);
            return null;
        }
        /// <summary>Every picture in the pack (its sub-folders too), by squashed name. Pictures nearer the top and in a
        /// "macOS 26 style" folder win over older ones with the same name.</summary>
        static readonly Dictionary<string, Dictionary<string, string>> packIndex = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        public static void ForgetPacks() { lock (packIndex) packIndex.Clear(); }
        static Dictionary<string, string> PackIndex(string folder) { lock (packIndex) return ReadPack(folder); }
        static Dictionary<string, string> ReadPack(string folder)
        {
            Dictionary<string, string> idx;
            if (packIndex.TryGetValue(folder, out idx)) return idx;
            idx = new Dictionary<string, string>();
            try
            {
                // GlassDesk's own icons folder holds one pack per sub-folder: there only the pictures right in it count
                bool root = string.Equals(folder.TrimEnd('\\'), System.IO.Path.Combine(Settings.Folder, "icons"), StringComparison.OrdinalIgnoreCase);
                var files = new List<string>(Directory.GetFiles(folder, "*", root ? SearchOption.TopDirectoryOnly : SearchOption.AllDirectories));
                files.Sort((a, b) =>
                {
                    int pa = a.IndexOf("macOS 26 style", StringComparison.OrdinalIgnoreCase) >= 0 ? -1 : a.Split('\\', '/').Length;
                    int pb = b.IndexOf("macOS 26 style", StringComparison.OrdinalIgnoreCase) >= 0 ? -1 : b.Split('\\', '/').Length;
                    return pa.CompareTo(pb);
                });
                foreach (string f in files)
                {
                    string ext = System.IO.Path.GetExtension(f).ToLowerInvariant();
                    if (ext != ".png" && ext != ".ico" && ext != ".jpg" && ext != ".jpeg") continue;
                    string n = Squash(System.IO.Path.GetFileNameWithoutExtension(f));
                    if (!idx.ContainsKey(n)) idx[n] = f;
                }
            }
            catch { }
            packIndex[folder] = idx;
            return idx;
        }
        static readonly string PowerTail = "l";
        static readonly Dictionary<string, string> Aliases = new Dictionary<string, string>
        {
            { "explorer", "finder" }, { "fileexplorer", "finder" }, { "start", "launchpad,apps" },
            { "settings", "systempreferences,systemsettings" }, { "systemsettings", "systemsettings,systempreferences" }, { "controlpanel", "systempreferences" }, { "control", "systempreferences" },
            { "windowsterminal", "terminal" }, { "terminal", "terminal" }, { "wt", "terminal" }, { "cmd", "terminal" }, { "commandprompt", "terminal" }, { string.Concat("power", "shel" + PowerTail), "terminal" },
            { "taskmgr", "activitymonitor" }, { "taskmanager", "activitymonitor" }, { "calc", "calculator" }, { "calculatorapp", "calculator" },
            { "outlook", "mail" }, { "olk", "mail" }, { "hxoutlook", "mail" }, { "thunderbird", "mail" },
            { "microsoftstore", "appstore" }, { "winstore", "appstore" }, { "store", "appstore" },
            { "photos", "photos" }, { "microsoftphotos", "photos" }, { "spotify", "spotify" },
            { "mediaplayer", "music,quicktime" }, { "zunemusic", "music" }, { "itunes", "music" }, { "vlc", "quicktime" }, { "movies", "tv" }, { "zunevideo", "tv" },
            { "notepad", "textedit" }, { "wordpad", "textedit" }, { "snippingtool", "screenshot" }, { "screensketch", "screenshot" }, { "stickynotes", "stickies" },
            { "whatsapp", "messages" }, { "telegram", "messages" }, { "discord", "messages" }, { "teams", "facetime" }, { "zoom", "facetime" }, { "skype", "facetime" },
            { "msedge", "safari" }, { "microsoftedge", "safari" }, { "chrome", "safari" }, { "googlechrome", "safari" }, { "firefox", "safari" }, { "brave", "safari" }, { "opera", "safari" },
            { "copilot", "siri" }, { "cortana", "siri" }, { "calendar", "calendar" }, { "voicerecorder", "voicememos" }, { "soundrecorder", "voicememos" }, { "camera", "photobooth" },
            { "maps", "maps" }, { "news", "news" }, { "people", "contacts" }, { "contacts", "contacts" }, { "fonts", "fontbook" }, { "diskmanagement", "diskutility" },
            { "windowsbackup", "timemachine" }, { "msinfo32", "systeminformation,systeminfo" }, { "systeminformation", "systeminformation,systeminfo" }, { "eventvwr", "console" }, { "eventviewer", "console" }, { "remotedesktop", "screensharing" }, { "mstsc", "screensharing" }, { "phonelink", "iphonemirroring,phone" }, { "yourphone", "iphonemirroring,phone" }, { "xbox", "games,gamecenter" }, { "gamebar", "games,gamecenter" }, { "steam", "games" }, { "clock", "clock" }, { "alarms", "clock" }, { "weather", "weather" }, { "bingweather", "weather" }, { "keepass", "passwords" }, { "bitwarden", "passwords" }, { "1password", "passwords" }, { "whiteboard", "freeform" }, { "journal", "journal" }, { "tips", "tips" }, { "getstarted", "tips" }, { "winrar", "archiveutility" }, { "7zfm", "archiveutility" }, { "7zip", "archiveutility" }, { "printmanagement", "printcenter" }, { "paint", "preview" }, { "mspaint", "preview" }, { "photoshop", "preview" }, { "lightroom", "photos" }, { "clipchamp", "photobooth" }, { "obs64", "photobooth" }, { "obsstudio", "photobooth" }, { "colorpicker", "digitalcolormeter" }, { "voiceaccess", "voiceover" }, { "quickassist", "screensharing" }, { "findmydevice", "findmy" }, { "magnifier", "voiceover" }, { "narrator", "voiceover" },
            { "chess", "chess" }, { "notes", "notes" }, { "onenote", "notes" }, { "todo", "reminders" }, { "reminders", "reminders" }, { "books", "books" }, { "kindle", "books" },
            { "podcasts", "podcasts" }, { "stocks", "stocks" }, { "home", "home" }, { "dictionary", "dictionary" }, { "preview", "preview" }, { "acrobat", "preview" }, { "pdf", "preview" },
            { "downloads", "desktop" }, { "taskview", "missioncontrol" },
        };

        public void ResetIcon() { if (icon != null) icon.Dispose(); icon = null; iconTried = false; Still.Dispose(); }
        /// <summary>This item exactly as it was last scaled onto the dock, for as long as it does not move.</summary>
        internal readonly StillPicture Still = new StillPicture();
        public void SetIcon(Bitmap b) { if (icon != b) ResetIcon(); icon = b; iconTried = true; }

        // ---- saving ----
        static string Esc(string s) { return (s ?? "").Replace("|", "%7C").Replace("*", "%2A").Replace("\n", " "); }
        static string Unesc(string s) { return (s ?? "").Replace("%2A", "*").Replace("%7C", "|"); }

        public string Save()
        {
            switch (Kind)
            {
                case DockKind.Group:
                    var parts = new List<string>();
                    foreach (var m in Members) parts.Add(Esc(PackageTarget.Resolve(m.Path,m.Name)) + "*" + Esc(m.Name));
                    return "group|" + Esc(Name) + "|" + string.Join("*", parts.ToArray());
                default:
                    return Kind.ToString().ToLowerInvariant() + "|" + Esc(Kind==DockKind.App?PackageTarget.Resolve(Path,Name):Path) + "|" + Esc(Name) + (string.IsNullOrEmpty(CustomIcon) ? "" : "|" + Esc(CustomIcon));
            }
        }

        // ---- sign-in: shortcuts and icons are looked up on spare cores while the rest of the program loads ----
        sealed class Ahead { public string Line; public DockItem Item; public readonly System.Threading.ManualResetEventSlim Ready = new System.Threading.ManualResetEventSlim(); }
        static readonly Dictionary<string, Ahead> ahead = new Dictionary<string, Ahead>();
        internal static void LoadAhead(IEnumerable<string> lines, string iconFolder)
        {
            IconFolder = iconFolder;
            var queue = new Queue<Ahead>();
            foreach (string line in lines) if (!ahead.ContainsKey(line)) { var next = new Ahead { Line = line }; ahead[line] = next; queue.Enqueue(next); }
            for (int i = Math.Min(queue.Count, Math.Max(1, Math.Min(4, Environment.ProcessorCount - 1))); i > 0; i--)
            {
                var worker = new System.Threading.Thread(delegate ()
                {
                    while (true)
                    {
                        Ahead next;
                        lock (queue) { if (queue.Count == 0) return; next = queue.Dequeue(); }
                        try
                        {
                            var item = ParseLine(next.Line);
                            if (item != null) { item.Warm(); if (item.Members != null) foreach (var m in item.Members) m.Warm(); }
                            next.Item = item;
                        }
                        catch (Exception ex) { Program.Log(ex); }
                        finally { next.Ready.Set(); }
                    }
                }) { IsBackground = true };
                worker.SetApartmentState(System.Threading.ApartmentState.STA);   // the Windows shell expects this
                worker.Start();
            }
        }
        /// <summary>Once the docks are up: what no dock asked for is not kept.</summary>
        internal static void DropAhead() { ahead.Clear(); }
        void Warm() { string key = SameKey; key = ExeKey; var picture = Icon; }

        public static DockItem Parse(string line)
        {
            Ahead ready;
            if (!ahead.TryGetValue(line, out ready)) return ParseLine(line);
            ahead.Remove(line);   // each item belongs to one dock only
            ready.Ready.Wait();
            return ready.Item ?? ParseLine(line);
        }
        static DockItem ParseLine(string line)
        {
            try
            {
                string[] p = line.Split('|');
                if (p.Length < 2) return null;
                if (p[0] == "group")
                {
                    var g = new DockItem { Kind = DockKind.Group, Name = Unesc(p[1]), Members = new List<DockItem>() };
                    if (p.Length > 2)
                    {
                        string[] m = p[2].Split('*');
                        for (int i = 0; i + 1 < m.Length; i += 2) g.Members.Add(new DockItem { Kind = DockKind.App, Path = Unesc(m[i]), Name = Unesc(m[i + 1]) });
                    }
                    return g.Members.Count == 0 ? null : g;
                }
                DockKind k;
                switch (p[0])
                {
                    case "start": k = DockKind.Start; break;
                    case "app": k = DockKind.App; break;
                    case "fence": k = DockKind.Fence; break;
                    case "folder": k = DockKind.Folder; break;
                    case "trash": k = DockKind.Trash; break;
                    case "widget": k = DockKind.Widget; break;
                    default: return null;
                }
                var pin=new DockItem { Kind = k, Path = Unesc(p[1]), Name = p.Length > 2 ? Unesc(p[2]) : "", CustomIcon = p.Length > 3 ? Unesc(p[3]) : "" };
                if(k==DockKind.App){
                    pin.Path=PackageTarget.Resolve(pin.Path,pin.Name);
                    if(pin.Name=="Codex" && pin.Path.Equals(PackageTarget.Chat,StringComparison.OrdinalIgnoreCase))pin.Name="ChatGPT";
                }
                return pin;
            }
            catch { return null; }
        }

        public static DockItem App(string path)
        {
            string ext = System.IO.Path.GetExtension(path).ToLowerInvariant();
            string name = ext == ".lnk" || ext == ".exe" || ext == ".url" ? System.IO.Path.GetFileNameWithoutExtension(path) : System.IO.Path.GetFileName(path.TrimEnd('\\'));
            if (path.ToLowerInvariant().EndsWith("\\explorer.exe")) name = "File Explorer";
            return new DockItem { Kind = DockKind.App, Path = path, Name = name };
        }

        /// <summary>Widgets that fit in the dock, with their names. Wide ones take two spots.</summary>
        public static readonly string[][] Widgets =
        {
            new[] { "clock", "Clock" }, new[] { "date", "Date" }, new[] { "weather", "Weather" }, new[] { "system", "CPU and memory" },
            new[] { "network", "Network speed" }, new[] { "battery", "Battery" }, new[] { "timer", "Focus timer" }, new[] { "media", "Now playing" },
        };
        public bool Wide { get { return Kind == DockKind.Widget && (Path == "system" || Path == "network" || Path == "media"); } }
        public static string WidgetName(string id) { foreach (var w in Widgets) if (w[0] == id) return w[1]; return id; }
        /// <summary>The dock widget that matches a desktop widget you drag onto the dock.</summary>
        public static string WidgetFor(string desktopId)
        {
            switch (desktopId)
            {
                case "clock": return "clock"; case "calendar": case "day": return "date"; case "weather": return "weather";
                case "system": case "game": return "system"; case "network": return "network"; case "focus": return "timer"; case "music": return "media";
                default: return null;
            }
        }

        internal static DockItem StartButton() { return new DockItem { Kind=DockKind.Start, Name="Start" }; }

        // Upgrade each saved layout once. Later intentional removals must survive a restart.
        internal static bool AddStartToExistingLayouts(Settings s)
        {
            if(s.StartDefaultsApplied) return false;
            AddStart(s.DockItems,s.PinsInitialized);
            foreach(var screen in s.Displays.Values) AddStart(screen.Pins,screen.PinsInitialized);
            s.StartDefaultsApplied=true;
            return true;
        }
        static void AddStart(List<string> pins,bool initialized) {
            if(!initialized && pins.Count==0) return; // Defaults still needs to import taskbar links.
            bool found=false;
            pins.RemoveAll(line=>{
                if(line==null || !line.StartsWith("start|",StringComparison.OrdinalIgnoreCase)) return false;
                if(found) return true;
                found=true;
                return false;
            });
            if(!found) pins.Insert(0,StartButton().Save());
        }
        // Only the preview uses sample apps and widgets.
        public static List<DockItem> Defaults(GlassDesk.App app)
        {
            var l = new List<DockItem> { StartButton() };
            if (!app.Preview) {
                foreach(string path in TaskbarPins()) l.Add(App(path));
                return l;
            }
            foreach (var n in new[] { "File Explorer", "Browser", "Music", "Mail", "Photos", "Code", "Games", "Chat" })
                l.Add(App(n + ".lnk"));
            l.Add(new DockItem { Kind = DockKind.Widget, Path = "clock", Name = "Clock" });
            if (app.Preview || app.Settings.ShowWeather) l.Add(new DockItem { Kind = DockKind.Widget, Path = "weather", Name = "Weather" });
            string dl = DownloadsFolder();
            if (dl != null) l.Add(new DockItem { Kind = DockKind.Folder, Path = dl, Name = "Downloads" });
            l.Add(new DockItem { Kind = DockKind.Trash, Name = "Recycle Bin" });
            return l;
        }

        /// <summary>The shortcuts of the apps pinned to the Windows taskbar, in their order.</summary>
        public static List<string> TaskbarPins()
        {
            var l = new List<string>();
            try
            {
                string dir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");
                if (!Directory.Exists(dir)) return l;
                var files = new List<FileInfo>(new DirectoryInfo(dir).GetFiles("*.lnk"));
                files.Sort((a, b) => a.CreationTime.CompareTo(b.CreationTime));
                foreach (var f in files) l.Add(f.FullName);
            }
            catch (Exception ex) { Program.Log(ex); }
            return l;
        }

        public static string DownloadsFolder()
        {
            try
            {
                string d = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
                return Directory.Exists(d) || GlassDesk.App.Current.Preview ? d : null;
            }
            catch { return null; }
        }

    }

    /// <summary>The scaled copy of a picture at one exact place. Scaling is the slow part of drawing an icon, and
    /// a dock that stands still scales the same pictures to the same pixels every time the glass behind them moves.</summary>
    internal sealed class StillPicture : IDisposable
    {
        Bitmap source, copy; long stamp; RectangleF place; Point origin;
        /// <summary>Draws the kept copy. False (and nothing drawn) when the picture or its place is new.</summary>
        public bool Draw(Graphics g, Bitmap from, long version, RectangleF to)
        {
            if (from != source || version != stamp || to != place)
            {
                Dispose(); source = from; stamp = version; place = to;
                return false;   // moving items change every frame: keep a copy only from the second time on
            }
            if (copy == null)
            {
                var box = Rectangle.FromLTRB(Math.Max(0, (int)Math.Floor(to.X) - 1), Math.Max(0, (int)Math.Floor(to.Y) - 1), (int)Math.Ceiling(to.Right) + 1, (int)Math.Ceiling(to.Bottom) + 1);
                if (box.Width < 1 || box.Height < 1) return false;
                // Scale at the real coordinates and cut it out: moving it to 0,0 first would round differently.
                using (var sheet = new Bitmap(box.Right, box.Bottom, System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
                {
                    using (var c = Graphics.FromImage(sheet)) { Scaled(c); c.DrawImage(from, to); }
                    copy = sheet.Clone(box, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                }
                origin = box.Location;
            }
            var mode = g.InterpolationMode; var offset = g.PixelOffsetMode;
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
            g.DrawImage(copy, new Rectangle(origin, copy.Size), 0, 0, copy.Width, copy.Height, GraphicsUnit.Pixel);
            g.InterpolationMode = mode; g.PixelOffsetMode = offset;
            return true;
        }
        public static void Scaled(Graphics g)
        {
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.Bilinear;
            g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
        }
        public void Dispose() { if (copy != null) { copy.Dispose(); copy = null; } source = null; }
    }

    /// <summary>Keeps the dock's items in step with the windows that are open.</summary>
    internal static class DockApps
    {
        /// <summary>Gives each item its open windows; open apps that aren't pinned come back as Running items.</summary>
        static List<IntPtr> snapshot;
        static int snapshotAt;
        static List<IntPtr> WindowSnapshot()
        {
            int now=Environment.TickCount;
            if (snapshot==null || unchecked((uint)(now-snapshotAt))>=180) {
                snapshot=DockNative.AppWindows(); snapshotAt=now;
            }
            return snapshot;
        }
        public static List<DockItem> Update(List<DockItem> pinned, List<DockItem> oldRunning, Rectangle? monitor, HashSet<string> hidden)
        {
            foreach (var it in pinned) { it.Windows.Clear(); it.Active = false; if (it.Members != null) foreach (var m in it.Members) { m.Windows.Clear(); m.Active = false; } }
            var running = new List<DockItem>();
            if (!Native.IsWindows) return running;
            IntPtr fg = DockNative.GetForegroundWindow();
            var byExe = new Dictionary<string, DockItem>(StringComparer.OrdinalIgnoreCase);
            foreach (var it in pinned)
            {
                if (it.Kind == DockKind.App && it.ExeKey.Length > 0 && !byExe.ContainsKey(it.ExeKey)) byExe[it.ExeKey] = it;
                if (it.Kind == DockKind.Group) foreach (var m in it.Members) if (m.ExeKey.Length > 0 && !byExe.ContainsKey(m.ExeKey)) byExe[m.ExeKey] = m;
            }
            var oldByKey = new Dictionary<string, DockItem>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in oldRunning) oldByKey[r.Path + "|" + r.Name] = r;
            var grouped = new Dictionary<string, DockItem>(StringComparer.OrdinalIgnoreCase);
            foreach (IntPtr h in WindowSnapshot())
            {
                if (monitor.HasValue && System.Windows.Forms.Screen.FromHandle(h).Bounds != monitor.Value) continue;
                string exe = DockNative.ExeOf(h);
                if (hidden.Contains(exe)) continue;
                if(exe.EndsWith(@"\ApplicationFrameHost.exe",StringComparison.OrdinalIgnoreCase)){
                    var child=Native.FindWindowEx(h,IntPtr.Zero,"Windows.UI.Core.CoreWindow",null);
                    if(child!=IntPtr.Zero){
                        string model;
                        TrayApps.Identity((int)DockNative.ProcessId(child),out model);
                        if(!string.IsNullOrEmpty(model)&&model.Contains("!"))exe=PackageTarget.Shell+model;
                    }
                }
                string key = PackageTarget.Resolve(exe,exe.EndsWith(@"\ApplicationFrameHost.exe",StringComparison.OrdinalIgnoreCase)?DockNative.Title(h):"");
                if(hidden.Contains(key.ToLowerInvariant()))continue;
                bool frame = key.EndsWith("\\applicationframehost.exe",StringComparison.OrdinalIgnoreCase);   // Store apps: one per window title
                DockItem owner;
                if (!frame && key.Length > 0 && byExe.TryGetValue(key, out owner)) { }
                else
                {
                    string name = key.Equals(PackageTarget.Chat,StringComparison.OrdinalIgnoreCase)?"ChatGPT":
                        key.Equals(PackageTarget.Calculator,StringComparison.OrdinalIgnoreCase)?"Rechner":
                        frame || exe.StartsWith(PackageTarget.Shell,StringComparison.OrdinalIgnoreCase) ? DockNative.Title(h) : (exe.Length > 0 ? FriendlyName(exe) : DockNative.Title(h));
                    string rk = (exe.Length > 0 ? key : "?") + "|" + (frame ? name : "");
                    if (key.Length == 0 || !grouped.TryGetValue(rk, out owner))
                    {
                        DockItem old;
                        if (!oldByKey.TryGetValue(exe + "|" + name, out old)) old = null;
                        owner = old ?? new DockItem { Kind = DockKind.Running, Path = exe, Name = name, Appear = 0f };
                        owner.Windows.Clear(); owner.Active = false;

                        if (key.Length != 0) grouped[rk] = owner;
                        running.Add(owner);
                    }
                }
                owner.Windows.Add(h);
                if (h == fg) owner.Active = true;
            }
            foreach (var item in oldRunning) if (!running.Contains(item)) item.ResetIcon();
            return running;
        }

        static readonly Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        /// <summary>The name a program calls itself ("Google Chrome" rather than chrome.exe).</summary>
        public static string FriendlyName(string exe)
        {
            string n;
            lock (names) if (names.TryGetValue(exe, out n)) return n;
            n = System.IO.Path.GetFileNameWithoutExtension(exe);
            try
            {
                var v = System.Diagnostics.FileVersionInfo.GetVersionInfo(exe);
                if (!string.IsNullOrEmpty(v.FileDescription) && v.FileDescription.Length < 40) n = v.FileDescription.Trim();
                else if (!string.IsNullOrEmpty(v.ProductName) && v.ProductName.Length < 40) n = v.ProductName.Trim();
            }
            catch { }
            if (exe.EndsWith("\\explorer.exe", StringComparison.OrdinalIgnoreCase)) n = "File Explorer";
            lock (names) { if(names.Count>=512) names.Clear(); names[exe] = n; }
            return n;
        }
    }
}
