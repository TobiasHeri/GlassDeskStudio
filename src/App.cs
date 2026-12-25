// GlassDesk - the application: owns settings, panels, tray icon, timers and file watchers.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace GlassDesk
{
    internal class App : ApplicationContext
    {
        public Settings Settings;
        public Theme Theme;
        Theme macTheme, macFrom;
        /// <summary>The macOS widget look, made from the current theme (light or dark, size).</summary>
        public Theme MacTheme { get { if (macTheme == null || !ReferenceEquals(macFrom, Theme)) { macTheme = Theme.Mac(); macFrom = Theme; } return macTheme; } }
        public float DpiScale = 1f;
        public readonly SysStats Stats = new SysStats();
        public readonly List<GlassWindow> Windows = new List<GlassWindow>();
        public Icon AppIcon;
        public bool Paused;

        /// <summary>Where the updater looks for new versions ("owner/repo" on GitHub). Can also be changed in Settings > About.</summary>
        public const string DefaultRepo = "Stapc-svg/GlassDesk";
        public static Version VersionNumber { get { return typeof(App).Assembly.GetName().Version; } }
        public static string Version { get { return Updater.Short(VersionNumber); } }
        public bool Preview { get { return preview; } }
        public Control Invoker { get { return invoker; } }

        public CleanupWatch Cleanup;
        public WeatherWidget WeatherW { get { return weather; } }
        public DockWindow Dock;
        public ClipWidget ClipW { get { return clip; } }
        StartPanel startPanel;
        internal void ToggleStart(MonitorTarget target)
        {
            if(startPanel!=null && !startPanel.IsDisposed) { startPanel.Close(); return; }
            if(target==null) target=MonitorTarget.Inventory().Find(t=>t.Bounds.Contains(Cursor.Position));
            if(target==null) return;
            Safe("Glass Start",delegate {
                startPanel=new StartPanel(this,target);
                startPanel.FormClosed+=delegate { startPanel=null; };
                startPanel.Show();
                startPanel.Activate();
            });
        }
        string registeredStart;
        internal bool StartConflict { get { return Settings.StartKey && registeredStart==null; } }
        internal void BindStartKey()
        {
            if(hotkey==null) return;
            if(registeredStart!=null && (!Settings.StartKey || registeredStart!=Settings.StartLetter)) {
                hotkey.Set(9,false,Keys.None,3);
                registeredStart=null;
            }
            if(!Settings.StartKey || registeredStart!=null) return;
            bool winSpace=Settings.StartLetter=="WinAltSpace";
            if(hotkey.Set(9,true,winSpace?Keys.Space:(Keys)Settings.StartLetter[0],winSpace?0x9u:0x3u)) registeredStart=Settings.StartLetter;
            else StudioStorage.Log("Glass Start shortcut unavailable");
        }
        SpotlightForm spotlight;
        /// <summary>The key that opens Spotlight on this PC ("Win + Space", or another one when Windows keeps that one).</summary>
        public string SpotlightKey = "Win + Space"; bool spotKeySet;
        public void ShowSpotlight()
        {
            if (spotlight != null && !spotlight.IsDisposed) { spotlight.Close(); return; }
            if (Peeking) EndPeek();
            spotlight = new SpotlightForm(this);
            spotlight.FormClosed += delegate { spotlight = null; };
            spotlight.Open();
        }
        public MenuBar Bar;
        public void ShowTrayMenuAt(Point p) { if (tray != null && tray.ContextMenuStrip != null) tray.ContextMenuStrip.Show(p); }
        public PhotoWidget PhotosW { get { return photos; } }
        public TodoWidget TodoW { get { return todo; } }
        public CountdownWidget CountdownW { get { return countdown; } }
        public CalendarWidget CalendarW { get { return calendar; } }

        readonly bool preview;
        public DateTime? FixedNow;
        public DateTime Now { get { return FixedNow ?? DateTime.Now; } }

        ClockWidget clock; SystemWidget system; CalendarWidget calendar; NotesWidget notes;
        WeatherWidget weather; TodoWidget todo; PhotoWidget photos;
        CountdownWidget countdown; QuoteWidget quote; GitHubWidget github; NetworkWidget network; FocusWidget focus; MusicWidget music; DayWidget day; ClipWidget clip; QuickWidget quick; GameWidget game;
        internal GitHubWidget GitHubW { get { return github; } } internal FocusWidget FocusW { get { return focus; } }
        static RainController early;
        /// <summary>At sign-in: the live wallpaper and the recovery process start before anything else is loaded.</summary>
        internal static void StartEarly()
        {
            var saved = Settings.Load();
            var first = new RainController();
            first.Apply(saved); early = first;
            if (saved.DockOn) Safe("dock icons", delegate { DockItem.LoadAhead(saved.DockItems, DockWindow.PackFolder(saved)); });
            if (saved.HideDesktopIcons || saved.HideWindowsTaskbar && saved.DockOn) ShellRecovery.ArmAsync();
            StudioStorage.Step("wallpaper requested");
        }
        readonly RainController rain = early ?? new RainController();
        public void ApplyRain()
        {
            if (Preview) return;
            Safe("GlassWallpaper", delegate { rain.Apply(Settings); });
            var off = Settings.Rain.Off;
            if (!Settings.Rain.Enabled || off.Count > 0 && MonitorTarget.Inventory().TrueForAll(t => off.Contains(t.Key))) Safe("Windows wallpaper", Poster.Restore);
            else if (off.Count > 0) Poster.RestoreAsync(new List<string>(off));
        }
        int wallpaperDied, wallpaperBack; DateTime wallpaperSeen = DateTime.UtcNow;
        static readonly int[] Patience = { 5, 30, 120, 600 };   // seconds
        /// <summary>Brings the live wallpaper back when its process has gone, with growing pauses if it keeps failing.</summary>
        void WatchWallpaper()
        {
            if (Preview || exiting || DisplayPending || !Settings.Rain.Enabled) return;
            var now = DateTime.UtcNow;
            if (!rain.Died)
            {
                if (wallpaperDied > 0 && (now - wallpaperSeen).TotalMinutes > 5) wallpaperDied = 0;
                wallpaperBack = 0; return;
            }
            if (wallpaperBack == 0) { wallpaperBack = 1; wallpaperSeen = now; }
            if ((now - wallpaperSeen).TotalSeconds < Patience[Math.Min(wallpaperDied, Patience.Length - 1)]) return;
            wallpaperDied++; wallpaperBack = 0; wallpaperSeen = now;
            StudioStorage.Log("GlassWallpaper had ended, starting it again");
            ApplyRain();
        }
        public WallpaperChanger Wallpaper;
        readonly Dictionary<string, FenceWindow> fences = new Dictionary<string, FenceWindow>();
        NotifyIcon tray;
        HotkeyWindow hotkey;
        Control invoker;
        Timer clockTimer, statsTimer, trimTimer, rescanTimer;
        readonly List<FileSystemWatcher> watchers = new List<FileSystemWatcher>();
        string watchKey = "";
        SettingsForm settingsForm;
        StudioPanel studio;
        internal float GpuForBar() { return game.LoadForBar(); }
        internal void ToggleMedia() { music.PlayPause(); }
        public void ChangeProfile(string name)
        {
            Settings = StudioProfiles.Activate(Settings, name);
            Lang.Init(Settings.Language); ApplySettings(); ApplyDock();
            if (studio != null && !studio.IsDisposed) studio.Rebuild();
        }
        internal void NextProfile()
        {
            var profiles = StudioProfiles.Names();
            ChangeProfile(profiles[(profiles.IndexOf(Settings.ProfileName) + 1) % profiles.Count]);
        }
        bool hiddenByUser, iconsHiddenByUs;
        readonly HashSet<GlassWindow> dirty = new HashSet<GlassWindow>();
        DateTime lastDay;

        public static App Current;
        public App(bool preview) { this.preview = preview; Current = this; }

        // =============================================================== start
        internal StudioUpdates Updates;
        bool startingAtLogin;
        Timer startupWork, taskbarMonitor, startupChecks;
        bool NeedsBin { get { return Settings.ShowFences || System.Linq.Enumerable.Any(docks.Values,d=>d.Items.Exists(i=>i.Kind==DockKind.Trash)); } }
        void ScheduleStartupChecks()
        {
            if(Preview || exiting) return;
            if(startupChecks!=null) startupChecks.Dispose();
            int attempt=0;
            startupChecks=new Timer {Interval=1200};
            startupChecks.Tick+=delegate {
                if(exiting) return;
                if(DisplayPending) return;
                if(++attempt>=3) { startupChecks.Dispose(); startupChecks=null; }
                else startupChecks.Interval=attempt==1?3000:6000;
                Safe("login display check",delegate {
                    var connected=MonitorTarget.Inventory();
                    bool retry=false;
                    foreach(var t in connected) {
                        var options=Settings.Display(t.Key);
                        DockWindow dock;
                        MenuBar bar;
                        retry |= Settings.DockOn && options.Enabled && (!docks.TryGetValue(t.Key,out dock) || !dock.RenderReady || dock.Target.Bounds!=t.Bounds || dock.Target.Scale!=t.Scale)
                            || Settings.MenuBarOn && options.TopBar && (!bars.TryGetValue(t.Key,out bar) || bar.NeedsRepair(t));
                    }
                    if(retry) ApplyDock();
                    if(Settings.Rain.Enabled && !rain.Running) ApplyRain();
                });
            };
            startupChecks.Start();
        }
        public void Start(bool login = false)
        {
            Settings = Settings.Load();
            lastLoginPreference=Settings.StartWithWindows;
            Lang.Init(Environment.GetEnvironmentVariable("GLASSDESK_PREVIEW_LANG") ?? Settings.Language);
            try { using (var g = Graphics.FromHwnd(IntPtr.Zero)) DpiScale = g.DpiX / 96f; } catch { DpiScale = 1f; }
            Safe("wallpaper accent", PickWallpaperAccent);
            Theme = Theme.From(Settings, DpiScale);
            AppIcon = MakeIcon(Theme.Accent);
            Safe("monitor layout", delegate { SwitchDisplayLayout(); });

            invoker = new Control(); invoker.CreateControl();

            StudioStorage.Step("settings and theme");
            if (!login) CreateTray();

            // Start desktop binding in parallel with shell and dock setup.
            if(login) ApplyRain();
            CreateWidgets();
            StudioStorage.Step("widgets");
            if (!login) Safe("layout", Rebuild);
            clockTimer = new Timer(); clockTimer.Tick += delegate { ClockTick(); }; ScheduleClock(); clockTimer.Start();
            statsTimer = new Timer(); statsTimer.Tick += delegate { StatsTick(); }; statsTimer.Interval = Settings.LowPower ? 5000 : 2000; statsTimer.Start();
            trimTimer = new Timer { Interval = 15000 }; trimTimer.Tick += delegate { Safe("memory", TidyUp); }; trimTimer.Start();
            rescanTimer = new Timer { Interval = 700 }; rescanTimer.Tick += delegate { rescanTimer.Stop(); Rebuild(); };
            lastDay = Now.Date;

            startingAtLogin=login;
            if(!login) Safe("system settings", ApplySystemSettings);
            Safe("dock", ApplyDock);
            StudioStorage.Step("dock and bar");
            if(login) { Safe("system settings", ApplySystemSettings); Safe("tray icon", CreateTray); StudioStorage.Step("icons, keys and tray"); }
            startingAtLogin=false;
            if(!login) ApplyRain();
            if(login) StudioStorage.Log("Login: dock rendered="+(Dock!=null && Dock.RenderReady)+", wallpaper requested="+Settings.Rain.Enabled);
            StudioStorage.LogSteps();
            ScheduleStartupChecks();
            SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
            SystemEvents.PowerModeChanged += OnPowerChanged;
            SystemEvents.UserPreferenceChanged += OnUserPrefChanged;

            Wallpaper = new WallpaperChanger(this);
            Cleanup = new CleanupWatch(this);
            startupWork = new Timer { Interval = login ? 1500 : 1000 };
            int waited = 0;
            startupWork.Tick += delegate {
                // The fences need Explorer's desktop for their icons. Usually it is there by now.
                if (login && ++waited < 5 && !Native.DesktopVisibility().HasValue) return;
                startupWork.Stop(); startupWork.Dispose(); startupWork = null;
                DockItem.DropAhead();
                if (login) Safe("layout", delegate {
                    Rebuild();
                    if (Settings.DockFences.Count>0) UpdateMonitorWindows();
                });
                if (!Preview && NeedsBin) Safe("recycle bin watcher", WatchRecycleBin);
                if (login && Settings.HideDesktopIcons) Safe("desktop icons", ApplySystemSettings);
                Safe("backup", delegate { Backup.Daily(this); });
            };
            startupWork.Start();
            if(!Preview) Updates=new StudioUpdates(this);
            // Never hold up the first dock or wallpaper for Task Scheduler RPC.
            if(!Preview && !StudioStorage.Portable && Settings.StartWithWindows)
                StudioLogin.EnsureAsync();

        }

        int tidied; bool settingsWereOpen;
        void TidyUp()
        {
            trimTimer.Interval = 60000;
            Backdrop.Trim(150000)   /* longer than the minute between two looks of a clock */; IconLook.Trim(180000);
            bool open = studio != null && studio.Visible || settingsForm != null && settingsForm.Visible;
            // once after the start, once after the settings were closed, and regularly if the user asked for it
            if (tidied++ == 0 || settingsWereOpen && !open || Settings.TrimMemory && !hiddenByUser && tidied % 5 == 0) Memory.Release();
            else Memory.Tidy();
            settingsWereOpen = open;
        }

        // Explorer answers this one, and right after sign-in it can take its time: the dock comes first.
        void CreateTray()
        {
            tray = new NotifyIcon { Icon = AppIcon, Text = "GlassDesk Studio", Visible = true };
            tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) ShowSettings(); };
            tray.BalloonTipClicked += delegate { var a = balloonClick; balloonClick = null; if (a != null) a(); };
            tray.BalloonTipClosed += delegate { balloonClick = null; };
            BuildTrayMenu();
        }

        /// <summary>Runs one start-up step; a failure is logged instead of closing the app.</summary>
        public static void Safe(string what, Action a)
        {
            try { a(); } catch (Exception ex) { Program.Log(new Exception("Step failed: " + what, ex)); }
        }

        void CreateWidgets()
        {
            clock = new ClockWidget(this); system = new SystemWidget(this);
            calendar = new CalendarWidget(this); notes = new NotesWidget(this);
            Windows.Add(clock); Windows.Add(system); Windows.Add(calendar); Windows.Add(notes);
            weather = new WeatherWidget(this); todo = new TodoWidget(this); photos = new PhotoWidget(this);
            Windows.Add(weather); Windows.Add(todo); Windows.Add(photos);
            countdown = new CountdownWidget(this); quote = new QuoteWidget(this);
            Windows.Add(countdown); Windows.Add(quote);
            github = new GitHubWidget(this); network = new NetworkWidget(this); focus = new FocusWidget(this);
            Windows.Add(github); Windows.Add(network); Windows.Add(focus);
            music = new MusicWidget(this); Windows.Add(music);
            day = new DayWidget(this); Windows.Add(day);
            clip = new ClipWidget(this); Windows.Add(clip);
            quick = new QuickWidget(this); Windows.Add(quick);
            game = new GameWidget(this); Windows.Add(game);
        }

        /// <summary>The "What's new" window after an update.</summary>
        public void ShowWhatsNew(Version from)
        {
            var tips = WhatsNew.Since(from, VersionNumber);
            if (tips.Count == 0) return;
            var w = new WelcomeForm(this, string.Format(Lang.L("GlassDesk {0} is here"), Version),
                string.Format(Lang.L("What's new since version {0}, the one you had."), WhatsNew.Short(from)), tips, Lang.L("Got it"));
            w.Show(); w.Activate();
        }

        /// <summary>Asks people who updated whether they want the new dock (once).</summary>
        public void AskAboutDock(Action then)
        {
            var f = new DockAskForm(this, yes =>
            {
                Settings.DockAsked = true;
                if (yes) Settings.DockOn = true;
                Settings.Save();
                if (yes) ApplyDock();
                if (then != null) then();
            });
            f.Show(); f.Activate();
        }

        // =============================================================== the dock
        /// <summary>Starts, updates or stops the dock to match the settings.</summary>
        public void ApplyDock()
        {
            if (preview) return;
            try { UpdateMonitorWindows(); }
            finally { ApplyTaskbar(); }
            // fences that live in the dock leave the desktop (and come back when the dock is off)
            bool any = false;
            foreach (var f in fences.Values) if (Settings.DockFences.Contains(f.Id)) any = true;
            if (any) Rebuild();
        }

        readonly Dictionary<string, DockWindow> docks = new Dictionary<string, DockWindow>();
        readonly Dictionary<string, MenuBar> bars = new Dictionary<string, MenuBar>();
        internal MenuBar BarFor(string key) { MenuBar b; return bars.TryGetValue(key,out b) ? b : null; }
        internal DockWindow DockFor(string key)
        {
            DockWindow value; return key != null && docks.TryGetValue(key,out value) ? value : Dock;
        }
        public void UpdateMonitorWindows()
        {
            if (preview || exiting) return;
            var connected = MonitorTarget.Inventory();
            if(!DisplayPending) stableDisplays=connected;
            if (DockItem.AddStartToExistingLayouts(Settings)) Safe("save Start pin",Settings.Save);
            var desired = new HashSet<string>();
            var desiredBars = new HashSet<string>();
            foreach (var target in connected) {
                var options = Settings.Display(target.Key);
                if (Settings.DockOn && options.Enabled) desired.Add(target.Key);
                if (Settings.MenuBarOn && options.TopBar) desiredBars.Add(target.Key);
            }
            foreach (var key in new List<string>(bars.Keys)) {
                if (desiredBars.Contains(key)) continue;
                var old = bars[key]; bars.Remove(key); old.Shutdown(); old.Dispose();
            }
            foreach (var key in new List<string>(docks.Keys)) {
                if (desired.Contains(key)) continue;
                var old = docks[key]; docks.Remove(key); old.Shutdown(); old.Dispose();
            }
            Dock = null; Bar = null;
            // AppBar registration depends on Explorer. Bring the docks up independently first.
            foreach(var target in connected) {
                if(!desired.Contains(target.Key)) continue;
                DockWindow dock=null;
                try {
                    if(!docks.TryGetValue(target.Key,out dock)) {
                        dock=new DockWindow(this,target);
                        dock.Start(startingAtLogin);
                        docks.Add(target.Key,dock);
                    } else { dock.Target=target; dock.SyncPins(); dock.Relayout(); dock.Kick(); }
                    if(Dock==null) Dock=dock;
                } catch(Exception ex) {
                    Program.Log(ex); docks.Remove(target.Key);
                    if(dock!=null) Safe("discard failed dock",delegate { try { dock.Shutdown(); } finally { dock.Dispose(); } });
                }
            }
            foreach(var target in connected) {
                if(!desiredBars.Contains(target.Key)) continue;
                MenuBar bar=null;
                try {
                    if(!bars.TryGetValue(target.Key,out bar)) {
                        bar=new MenuBar(this,target); bar.Start(); bars.Add(target.Key,bar);
                    } else { bar.Target=target; bar.Place(); }
                    if(Bar==null) Bar=bar;
                } catch(Exception ex) {
                    Program.Log(ex); bars.Remove(target.Key);
                    if(bar!=null) Safe("discard failed bar",delegate { try { bar.Shutdown(); } finally { bar.Dispose(); } });
                }
            }
        }
        internal void PublishPins(DockWindow source)
        {
            foreach (var dock in docks.Values) if (dock != source && dock.Options.SharedPins) dock.SyncPins();
        }
        void StopMonitorWindows()
        {
            foreach (var bar in bars.Values) { bar.Shutdown(); bar.Dispose(); }
            foreach (var dock in docks.Values) { dock.Shutdown(); dock.Dispose(); }
            bars.Clear(); docks.Clear(); Dock = null; Bar = null;
        }

        public string TaskbarMode { get { return !preview && !Settings.HideWindowsTaskbar && Settings.DockTaskbar != "keep" && Settings.DockOn && Dock != null && Screen.AllScreens.Length == 1 ? Settings.DockTaskbar : "keep"; } }
        public void ApplyTaskbar()
        {
            if (preview || exiting) return;
            if (Settings.HideWindowsTaskbar && Settings.DockOn || ShellRecovery.FullTaskbarRestorePending) {
                if (taskbarMonitor == null) {
                    taskbarMonitor = new Timer { Interval = 500 };
                    taskbarMonitor.Tick += delegate { Safe("Windows taskbar", ApplyTaskbar); };
                }
                taskbarMonitor.Start();
                if (Settings.HideWindowsTaskbar && Settings.DockOn &&
                    System.Linq.Enumerable.Any(docks.Values,d=>d.CanReplaceTaskbar)) {
                    ShellRecovery.HideAllTaskbars(); return;
                }
                ShellRecovery.RestoreTaskbar();
                if (Settings.HideWindowsTaskbar && Settings.DockOn || ShellRecovery.FullTaskbarRestorePending) return;
            }
            if (taskbarMonitor != null) taskbarMonitor.Stop();
            ShellRecovery.Taskbar(Dock!=null && Dock.CanReplaceTaskbar ? TaskbarMode : "keep");
        }
        public void KeepTaskbarHidden() { if (TaskbarMode == "hide" && Native.IsWindowVisible(DockNative.Taskbar())) ApplyTaskbar(); }
        public static void RestoreTaskbar() { ShellRecovery.RestoreTaskbar(); }

        /// <summary>Ctrl + Alt + X: when something looks wrong. Turns the dock off, brings the taskbar back
        /// and puts every fence and widget back on the screen.</summary>
        public void Rescue()
        {
            Safe("rescue", delegate
            {
                if (Peeking) EndPeek();
                if (Dock != null) Dock.ClosePopups();
                Settings.Rain.Enabled=false; ApplyRain();
                Settings.DockOn = false; Settings.MenuBarOn = false;
                Settings.DockHideTaskbar = false; Settings.DockTaskbar = "keep"; Settings.HideWindowsTaskbar = false;
                Settings.Save();
                ApplyDock();
                RestoreTaskbar();
                Settings.HideDesktopIcons = false; cleanHidIcons = false; iconsHiddenByUs = false;
                ShellRecovery.SetIcons(false);
                if (hiddenByUser) FinishToggle();
                // panels that ended up off the screen get a new spot
                foreach (var w in Windows)
                {
                    Rectangle r;
                    if (Settings.Positions.TryGetValue(w.Id, out r) && !OnSomeScreen(r)) Settings.Positions.Remove(w.Id);
                }
                Settings.Save();
                Rebuild();
                if (settingsForm != null && !settingsForm.IsDisposed) settingsForm.RefreshPage();
            });
            Notify(Lang.L("GlassDesk: everything is back"), Lang.L("The dock is off and the taskbar is back. Turn the dock on again in Settings › Dock."), delegate { ShowSettings(SettingsForm.DockPage); });
        }

        Action escAction;
        /// <summary>While a dock popup is open, Esc closes it.</summary>
        public void SetEscape(Action a)
        {
            escAction = a;
            if (hotkey != null) hotkey.Set(6, a != null, Keys.Escape, 0);
        }
        void OnEscape()
        {
            var a = escAction;
            if (a != null) { SetEscape(null); a(); }
            else EndPeek();
        }

        public FenceWindow FenceById(string id) { FenceWindow f; return id != null && fences.TryGetValue(id, out f) ? f : null; }
        public List<FenceWindow> AllFences() { var l = new List<FenceWindow>(fences.Values); l.Sort((a, b) => string.Compare(a.Caption, b.Caption, StringComparison.CurrentCultureIgnoreCase)); return l; }

        /// <summary>The list of old files GlassDesk could tidy. Nothing moves until you press Tidy.</summary>
        public void ShowCleanup(bool fromReminder)
        {
            Cleanup.Review(fromReminder);
        }

        Action balloonClick;
        /// <summary>A Windows notification from the tray icon; clicking it runs onClick.</summary>
        public void Notify(string title, string text, Action onClick)
        {
            balloonClick = onClick;
            if (tray == null) return;
            tray.ShowBalloonTip(8000, title, text, ToolTipIcon.Info);
        }

        // =============================================================== rules + search
        /// <summary>Fences that can hold desktop items, as (id, name) pairs for menus and dialogs.</summary>
        /// <summary>After importing a layout: read settings again and redraw everything.</summary>
        public void ReloadSettings()
        {
            Settings = Settings.Load();
            Lang.Init(Settings.Language);
            ApplySettings(); ApplyDock();
            PlaceAll();
            if (settingsForm != null && !settingsForm.IsDisposed) settingsForm.RestyleSoon();
        }

        /// <summary>The wallpaper changed: make a new blurred copy and repaint every panel.</summary>
        public void RefreshBackdrop()
        {
            Backdrop.Clear();
            if (Settings.WallAccent) { ApplySettings(); return; }
            foreach (var w in Windows) if (w.Visible) w.Redraw();
            foreach (var dock in docks.Values) dock.Kick();
        }

        public List<KeyValuePair<string, string>> FenceChoices()
        {
            var list = new List<KeyValuePair<string, string>>();
            foreach (string id in Settings.CustomFences) { string t; list.Add(new KeyValuePair<string, string>(id, Settings.Titles.TryGetValue(id, out t) ? t : "My fence")); }
            foreach (var c in Organizer.Categories) { string t; list.Add(new KeyValuePair<string, string>("cat." + c[0], Settings.Titles.TryGetValue("cat." + c[0], out t) ? t : c[1])); }
            return list;
        }
        public string FenceName(string id)
        {
            foreach (var kv in FenceChoices()) if (kv.Key == id) return kv.Value;
            return "a deleted fence";
        }

        public void AddRule(string preselect)
        {
            using (var d = new RuleDialog(this, FenceChoices(), preselect))
                if (d.ShowDialog() == DialogResult.OK)
                {
                    Settings.Rules.Add(new[] { d.Pattern, d.FenceId });
                    Settings.Save(); Rebuild();
                    if (settingsForm != null && !settingsForm.IsDisposed) settingsForm.RefreshPage();
                }
        }

        LauncherForm search;
        public LauncherForm MakeLauncher()
        {
            var items = new List<KeyValuePair<DesktopItem, string>>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var f in fences.Values)
                foreach (var it in f.Items)
                    if (seen.Add(it.Path)) items.Add(new KeyValuePair<DesktopItem, string>(it, f.Caption));
            items.Sort((a, b) => string.Compare(a.Key.Name, b.Key.Name, StringComparison.CurrentCultureIgnoreCase));
            // every app installed on the PC (its Start menu shortcut), after the desktop items
            var names = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);
            foreach (var kv in items) names.Add(kv.Key.Name);
            var apps = new List<KeyValuePair<DesktopItem, string>>();
            foreach (var it in InstalledApps()) if (names.Add(it.Name)) apps.Add(new KeyValuePair<DesktopItem, string>(it, LauncherForm.AppsTag));
            apps.Sort((a, b) => string.Compare(a.Key.Name, b.Key.Name, StringComparison.CurrentCultureIgnoreCase));
            items.AddRange(apps);
            return new LauncherForm(this, items);
        }

        /// <summary>Every file below a folder. German Windows (and every other translated one) keeps locked signposts such as
        /// "Startmen\u00FC\Programme" next to the real folders; one of those must not end the whole search.</summary>
        internal static IEnumerable<string> FilesBelow(string root)
        {
            var folders = new Stack<string>(); folders.Push(root);
            while (folders.Count > 0)
            {
                string dir = folders.Pop(); string[] files;
                try
                {
                    files = Directory.GetFiles(dir);
                    foreach (var d in new DirectoryInfo(dir).GetDirectories()) if ((d.Attributes & FileAttributes.ReparsePoint) == 0) folders.Push(d.FullName);
                }
                catch (IOException) { continue; }
                catch (UnauthorizedAccessException) { continue; }
                foreach (string f in files) yield return f;
            }
        }

        List<DesktopItem> appCache; DateTime appCacheAt;
        /// <summary>The apps in the Start menu (for everyone and for you), without uninstallers and help files.</summary>
        internal List<DesktopItem> InstalledApps()
        {
            if (preview) return PreviewData.Apps();
            if (appCache != null && (DateTime.Now - appCacheAt).TotalMinutes < 5) return appCache;
            var list = new List<DesktopItem>();
            var seen = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);
            string[] roots =
            {
                Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu),
                Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
            };
            string[] skip = { "uninstall", "deinstall", "remove ", "readme", "read me", "help", "documentation", "manual", "license", "website", "release notes", "changelog" };
            foreach (string root in roots)
            {
                if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) continue;
                try
                {
                    foreach (string f in FilesBelow(root))
                    {
                        string ext = Path.GetExtension(f).ToLowerInvariant();
                        if (ext != ".lnk" && ext != ".url" && ext != ".appref-ms") continue;
                        string n = Path.GetFileNameWithoutExtension(f), nl = n.ToLowerInvariant();
                        bool bad = false; foreach (string s in skip) if (nl.Contains(s)) { bad = true; break; }
                        if (bad || !seen.Add(n)) continue;
                        list.Add(new DesktopItem(f, false));
                    }
                }
                catch (Exception ex) { Program.Log(ex); }
            }
            if (appCache != null) foreach (var it in appCache) it.Dispose();
            appCache = list; appCacheAt = DateTime.Now;
            return list;
        }

        public const string UnsortedId = "cust.unsorted";

        public void ShowOrganize() { MakeOrganize().Show(); }

        public OrganizeForm MakeOrganize()
        {
            var groups = new List<OrganizeForm.Group>();
            var ticked = new HashSet<DesktopItem>();
            var byId = new Dictionary<string, OrganizeForm.Group>();
            foreach (var f in fences.Values)
            {
                if (!f.HoldsDesktopItems || f.Id == UnsortedId) continue;
                var g = new OrganizeForm.Group { Id = f.Id, Title = f.Caption };
                foreach (var it in f.Items) if (!it.IsRecycleBin) { g.Items.Add(it); ticked.Add(it); }
                groups.Add(g); byId[f.Id] = g;
            }
            FenceWindow un;
            if (fences.TryGetValue(UnsortedId, out un))
                foreach (var it in un.Items)
                {
                    string id = "cat." + Organizer.CategoryOf(it);
                    OrganizeForm.Group g;
                    if (!byId.TryGetValue(id, out g)) { g = new OrganizeForm.Group { Id = id, Title = Organizer.CategoryName(Organizer.CategoryOf(it)) }; groups.Add(g); byId[id] = g; }
                    g.Items.Add(it);
                }
            groups.Sort((a, b) => b.Items.Count.CompareTo(a.Items.Count));
            return new OrganizeForm(this, groups, ticked, ApplyOrganize);
        }

        void ApplyOrganize(HashSet<DesktopItem> sorted, List<DesktopItem> unsorted)
        {
            foreach (var it in sorted)
            {
                string pin;
                if (Settings.Pins.TryGetValue(it.Path, out pin) && pin == UnsortedId) Settings.Pins.Remove(it.Path);
            }
            foreach (var it in unsorted) if (!it.IsRecycleBin) Settings.Pins[it.Path] = UnsortedId;
            bool anyUnsorted = Settings.Pins.ContainsValue(UnsortedId);
            if (anyUnsorted && !Settings.CustomFences.Contains(UnsortedId)) { Settings.CustomFences.Add(UnsortedId); Settings.Titles[UnsortedId] = "Unsorted"; }
            if (!anyUnsorted && Settings.CustomFences.Contains(UnsortedId)) { Settings.CustomFences.Remove(UnsortedId); Settings.Positions.Remove(UnsortedId); }
            Settings.Save();
            Rebuild();
        }

        /// <summary>Liquid glass keeps full-size copies of the wallpaper in memory; ask before turning it on.</summary>
        /// <summary>Asks for a folder of your own photos for the clock, and switches the clock to them.</summary>
        /// <summary>Rolls every widget up to a small bar, or opens them all again.</summary>
        public void RollAll(bool up)
        {
            foreach (var w in Windows.ToArray()) { var wd = w as Widget; if (wd != null && !wd.IsDisposed) wd.Roll(up); }
        }

        public bool ChooseClockPhotos()
        {
            using (var fb = new FolderBrowserDialog { Description = Lang.L("Choose a folder with your photos for the clock") })
            {
                if (!string.IsNullOrEmpty(Settings.ClockPhotos)) fb.SelectedPath = Settings.ClockPhotos;
                else fb.SelectedPath = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
                if (fb.ShowDialog() != DialogResult.OK) return false;
                Settings.ClockPhotos = fb.SelectedPath; Settings.ClockStyle = "mine"; Settings.Save(); ApplySettings();
                return true;
            }
        }

        public bool ConfirmLiquid()
        {
            if (Settings.GlassStyle == "liquid") return true;
            foreach (var v in Settings.WidgetStyles.Values) if (v == "mac") return true;   // already using it
            var r = MessageBox.Show(Lang.L("Liquid glass bends and blurs your wallpaper through every panel. To do that, GlassDesk keeps extra copies of your wallpaper in memory, so it uses more RAM (about 100–200 MB more, depending on your screen size).\n\nTurn on liquid glass?"),
                "GlassDesk", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
            return r == DialogResult.Yes;
        }

        public void ShowWelcome()
        {
            var w = new WelcomeForm(this);
            w.Show(); w.Activate();
        }

        public void ShowSearch()
        {
            if (search != null && !search.IsDisposed) { search.Activate(); return; }
            search = MakeLauncher();
            search.FormClosed += delegate { search = null; };
            search.Show(); search.Activate();
        }

        // =============================================================== organizer
        public void RescanSoon()
        {
            if (rescanTimer == null) return;
            rescanTimer.Stop(); rescanTimer.Start();
        }

        public void Rebuild()
        {
            // 1. everything on the desktop (+ the Recycle Bin, since the Windows icons are hidden)
            var all = new List<DesktopItem>();
            if (!preview && Settings.ShowFences)
            {
                foreach (string folder in Organizer.DesktopFolders()) all.AddRange(Organizer.List(folder));
                // A logical group can reference existing files outside Explorer's desktop.
                var listed = new HashSet<string>(all.ConvertAll(x=>x.Path),StringComparer.OrdinalIgnoreCase);
                foreach (var path in Settings.Pins.Keys) {
                    if (listed.Contains(path) || path==DesktopItem.RecycleBinPath) continue;
                    bool dir=Directory.Exists(path); if(dir || File.Exists(path)) all.Add(new DesktopItem(path,dir));
                }
                all.Add(DesktopItem.RecycleBin());
            }
            else if (preview) PreviewData.Fill(all);

            // 2. which fences can hold desktop items
            var holders = new Dictionary<string, List<DesktopItem>>();
            if (Settings.ShowFences)
            {
                foreach (var c in Organizer.Categories) if (Settings.CategoryOn(c[0])) holders["cat." + c[0]] = new List<DesktopItem>();
                foreach (string id in Settings.CustomFences) holders[id] = new List<DesktopItem>();
            }

            // 3. put each item where you dragged it, otherwise in its category
            var present = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var it in all)
            {
                present.Add(it.Path);
                string pin;
                string ruled = null;
                if (!it.IsRecycleBin)
                    foreach (var rule in Settings.Rules)
                        if (holders.ContainsKey(rule[1]) && Organizer.Matches(rule[0], Path.GetFileName(it.Path))) { ruled = rule[1]; break; }
                if (Settings.Pins.TryGetValue(it.Path, out pin) && holders.ContainsKey(pin)) holders[pin].Add(it);
                else if (ruled != null) holders[ruled].Add(it);
                else
                {
                    string id = "cat." + Organizer.CategoryOf(it);
                    if (holders.ContainsKey(id)) holders[id].Add(it);
                }
            }
            if (!preview && Settings.ShowFences)
            {
                bool pruned = false;
                foreach (string path in new List<string>(Settings.Pins.Keys))
                    if (!present.Contains(path) && Organizer.Gone(path)) { Settings.Pins.Remove(path); pruned = true; }
                if (pruned) Settings.Save();
            }

            // 4. create / update fence windows
            var keep = new HashSet<string>();
            foreach (var c in Organizer.Categories)
            {
                string id = "cat." + c[0];
                List<DesktopItem> items;
                if (!holders.TryGetValue(id, out items)) continue;
                if (Settings.HideEmptyFences && items.Count == 0) continue;
                keep.Add(id);
                GetFence(id, c[0], c[1], FenceKind.Category).SetItems(items);
            }
            foreach (string id in Settings.CustomFences)
            {
                List<DesktopItem> items;
                if (!holders.TryGetValue(id, out items)) continue;
                keep.Add(id);
                GetFence(id, id, "New fence", FenceKind.Custom).SetItems(items);
            }
            foreach (string folder in Settings.FolderFences)
            {
                string id = "fold." + Organizer.Hash(folder);
                keep.Add(id);
                string name = Path.GetFileName(folder.TrimEnd('\\', '/'));
                GetFence(id, folder, string.IsNullOrEmpty(name) ? folder : name, FenceKind.Folder)
                    .SetItems(preview ? new List<DesktopItem>() : Organizer.List(folder));
            }
            foreach (var id in new List<string>(fences.Keys))
                if (!keep.Contains(id))
                {
                    var f = fences[id]; fences.Remove(id); Windows.Remove(f);
                    foreach (var it in f.Items) it.Dispose();
                    f.Close(); f.Dispose();
                }
            groupHidden.Clear();   // every panel gets its own wanted state again right below
            foreach (var f in fences.Values) f.Wanted = !(Settings.DockOn && Settings.DockFences.Contains(f.Id) && !preview);
            clock.Wanted = Settings.ShowClock; system.Wanted = Settings.ShowSystem;
            calendar.Wanted = Settings.ShowCalendar; notes.Wanted = Settings.ShowNotes;
            weather.Wanted = Settings.ShowWeather; todo.Wanted = Settings.ShowTodo; photos.Wanted = Settings.ShowPhotos;
            countdown.Wanted = Settings.ShowCountdown; quote.Wanted = Settings.ShowQuote; github.Wanted = Settings.ShowGitHub; network.Wanted = Settings.ShowNetwork; focus.Wanted = Settings.ShowFocus; music.Wanted = Settings.ShowMusic; day.Wanted = Settings.ShowDay; clip.Wanted = Settings.ShowClip; quick.Wanted = Settings.ShowQuick; game.Wanted = Settings.ShowGame;
            ApplyGroups();
            if (!preview) UpdateWatchers();
            PlaceAll();
        }

        FenceWindow GetFence(string id, string key, string caption, FenceKind kind)
        {
            FenceWindow f;
            if (!fences.TryGetValue(id, out f))
            {
                f = new FenceWindow(this, id, key, caption, kind);
                fences[id] = f; Windows.Add(f);
            }
            string t;
            f.Caption = Settings.Titles.TryGetValue(id, out t) ? t : caption;
            return f;
        }

        /// <summary>Fences that hold desktop items (categories + your own), in screen order.</summary>
        public List<FenceWindow> DesktopFences()
        {
            var list = new List<FenceWindow>();
            foreach (var f in fences.Values) if (f.HoldsDesktopItems) list.Add(f);
            list.Sort((a, b) => a.Kind != b.Kind ? (a.Kind == FenceKind.Custom ? -1 : 1) : string.Compare(a.Caption, b.Caption, StringComparison.CurrentCultureIgnoreCase));
            return list;
        }

        public void Pin(string path, string fenceId)
        {
            // pinning an item back into its own category is the same as no pin
            if (fenceId.StartsWith("cat.") && fenceId == "cat." + Organizer.CategoryOf(new DesktopItem(path, Directory.Exists(path) || path == DesktopItem.RecycleBinPath)))
                Settings.Pins.Remove(path);
            else Settings.Pins[path] = fenceId;
        }

        public void Unpin(string path) { Settings.Pins.Remove(path); }

        /// <summary>Moves an item into a fence (from the right-click menu).</summary>
        public void MoveToFence(string path, FenceWindow target)
        {
            if (target.IsFolder) return;
            Pin(path, target.Id); Settings.Save(); Rebuild();
        }

        /// <summary>Asks for a name and creates a new empty fence. Returns it, or null if cancelled.</summary>
        public FenceWindow NewFence()
        {
            string name = InputBox.Ask("New fence", "My fence", Theme);
            if (name == null) return null;
            name = name.Trim();
            if (name.Length == 0) name = "My fence";
            string id = "cust." + Guid.NewGuid().ToString("N").Substring(0, 8);
            Settings.CustomFences.Add(id);
            Settings.Titles[id] = name;
            Settings.ShowFences = true;
            Settings.Save();
            Rebuild();
            if (settingsForm != null && !settingsForm.IsDisposed) settingsForm.RefreshPage();
            FenceWindow f;
            return fences.TryGetValue(id, out f) ? f : null;
        }

        public void DeleteCustomFence(string id)
        {
            string name;
            Settings.Titles.TryGetValue(id, out name);
            if (MessageBox.Show("Delete the fence \"" + (name ?? "fence") + "\"?\n\nIts items go back to their normal fences. No files are deleted.", "GlassDesk",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            Settings.CustomFences.Remove(id);
            foreach (var kv in new List<KeyValuePair<string, string>>(Settings.Pins)) if (kv.Value == id) Settings.Pins.Remove(kv.Key);
            Settings.Titles.Remove(id); Settings.Positions.Remove(id); Settings.Collapsed.Remove(id);
            Settings.Save();
            Rebuild();
            if (settingsForm != null && !settingsForm.IsDisposed) settingsForm.RefreshPage();
        }

        int rescanPosted;
        void PostRescan()
        {
            if (System.Threading.Interlocked.Exchange(ref rescanPosted, 1) != 0) return;
            try { invoker.BeginInvoke(new Action(delegate { System.Threading.Interlocked.Exchange(ref rescanPosted, 0); if (!exiting) RescanSoon(); })); }
            catch (InvalidOperationException ex) { System.Threading.Interlocked.Exchange(ref rescanPosted, 0); if (!exiting) Program.Log(ex); }
        }
        void UpdateWatchers()
        {
            var folders = Settings.ShowFences ? new List<string>(Organizer.DesktopFolders()) : new List<string>();
            foreach (string f in Settings.FolderFences) if (Directory.Exists(f)) folders.Add(f);
            string key = string.Join("|", folders.ToArray());
            if (key == watchKey) return;
            watchKey = key;
            foreach (var w in watchers) w.Dispose();
            watchers.Clear();
            foreach (string f in folders)
            {
                try
                {
                    var w = new FileSystemWatcher(f) { IncludeSubdirectories = false, NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.Attributes, InternalBufferSize = 8192 };
                    FileSystemEventHandler h = (s, e) => { PostRescan(); };
                    w.Created += h; w.Deleted += h; w.Changed += h;
                    w.Renamed += (s, e) => { PostRescan(); };
                    w.Error += (sender, e) => { Program.Log(e.GetException()); PostRescan(); };
                    w.EnableRaisingEvents = true;
                    watchers.Add(w);
                }
                catch { }
            }
        }

        // =============================================================== layout
        public Rectangle WorkArea
        {
            get { return preview ? new Rectangle(0, 0, 1920, 1032) : Screen.PrimaryScreen.WorkingArea; }
        }

        static bool OnSomeScreen(Rectangle r)
        {
            foreach (var s in Screen.AllScreens)
            {
                var i = Rectangle.Intersect(s.WorkingArea, r);
                if (i.Width > 60 && i.Height > 30) return true;
            }
            return false;
        }

        public void PlaceAll()
        {
            Rectangle wa = WorkArea;
            int m = Theme.S(18);
            bool changed = false;
            var taken = new List<Rectangle>();
            var pending = new List<GlassWindow>();
            var placed = new List<KeyValuePair<GlassWindow, Rectangle>>();
            var toHide = new List<GlassWindow>();

            // windows you already placed keep their spot
            foreach (var w in Windows)
            {
                bool show = w.Wanted && !hiddenByUser;
                if (!show) { if (w.Visible) toHide.Add(w); continue; }
                Rectangle saved;
                if (Settings.Positions.TryGetValue(w.Id, out saved) && (preview || OnSomeScreen(saved)))
                {
                    var r = new Rectangle(saved.Location, w.PreferredPanelSize(saved.Size));
                    if (!preview) r = KeepOnScreen(r);
                    taken.Add(r); placed.Add(new KeyValuePair<GlassWindow, Rectangle>(w, r));
                }
                else pending.Add(w);
            }
            // new ones go into free space: widgets from the right, fences from the left
            foreach (var w in pending)
            {
                Size size = w.PreferredPanelSize(Size.Empty);
                var r = new Rectangle(FindFreeSpot(size, w is Widget, taken, wa, m), size);
                taken.Add(r); placed.Add(new KeyValuePair<GlassWindow, Rectangle>(w, r));
                Size store = size;
                if (w is FenceWindow && Settings.Collapsed.Contains(w.Id)) store.Height = Theme.S(220);
                Settings.Positions[w.Id] = new Rectangle(r.Location, store);
                changed = true;
            }
            foreach (var kv in placed)
            {
                var win = kv.Key; var rect = kv.Value;
                Safe("panel " + win.Id, delegate
                {
                    // move and draw it first, then show it: no flash of an old picture in an old spot
                    win.SetPanelBounds(rect);
                    if (!preview && !win.Visible)
                    {
                        win.RedrawBeforeShow();   // a hidden window isn't drawn by SetPanelBounds; without this it would show empty
                        win.Show();
                        win.Redraw();
                    }
                });
            }
            // hide after the others are showing, so switching inside a stack never leaves a gap
            foreach (var w in toHide) w.Hide();
            if (changed && !preview) Settings.Save();
        }

        /// <summary>A panel that hangs past the edge of its screen (after a resolution or monitor change) is moved fully back on.</summary>
        static Rectangle KeepOnScreen(Rectangle r)
        {
            Rectangle wa = Screen.FromRectangle(r).WorkingArea;
            int w = Math.Min(r.Width, wa.Width), h = Math.Min(r.Height, wa.Height);
            int x = Math.Max(wa.Left, Math.Min(r.X, wa.Right - w));
            int y = Math.Max(wa.Top, Math.Min(r.Y, wa.Bottom - h));
            return new Rectangle(x, y, r.Width, r.Height);
        }

        Point FindFreeSpot(Size s, bool fromRight, List<Rectangle> taken, Rectangle wa, int m)
        {
            int colStep = Math.Max(s.Width, Theme.S(fromRight ? 320 : 372)) + m;
            for (int col = 0; col < 20; col++)
            {
                int x = fromRight ? wa.Right - m - s.Width - col * colStep : wa.Left + m + col * colStep;
                if (x < wa.Left || x + s.Width > wa.Right) break;
                int y = wa.Top + m;
                while (y + s.Height <= wa.Bottom - m || y == wa.Top + m)
                {
                    var r = new Rectangle(x, y, s.Width, s.Height);
                    int blockBottom = -1;
                    foreach (var t in taken)
                        if (Rectangle.Inflate(t, m - 1, m - 1).IntersectsWith(r)) blockBottom = Math.Max(blockBottom, t.Bottom);
                    if (blockBottom < 0) return r.Location;
                    y = blockBottom + m;
                    if (y + s.Height > wa.Bottom - m) break;
                }
            }
            return new Point(wa.Left + m + Theme.S(40), wa.Top + m + Theme.S(40));   // screen is full: overlap a little
        }

        public void PlaceWindow(GlassWindow w)
        {
            Rectangle saved;
            if (!Settings.Positions.TryGetValue(w.Id, out saved)) { PlaceAll(); return; }
            w.SetPanelBounds(new Rectangle(saved.Location, w.PreferredPanelSize(saved.Size)));
        }

        public void SaveZoom(string id, float zoom)
        {
            int pct = (int)Math.Round(zoom * 100);
            if (pct == 100) Settings.WidgetZoom.Remove(id); else Settings.WidgetZoom[id] = pct;
        }

        /// <summary>Widgets with their own layouts switch layout; the others zoom (Small 80%, Large 130%).</summary>
        public void SetWidgetSize(Widget w, string kind)
        {
            if (w.HasLayouts) { Settings.WidgetSizes[w.Id] = kind; Settings.WidgetZoom.Remove(w.Id); }
            else { int pct = kind == "small" ? 80 : kind == "large" ? 130 : 100; if (pct == 100) Settings.WidgetZoom.Remove(w.Id); else Settings.WidgetZoom[w.Id] = pct; }
            Settings.Save();
            PlaceWindow(w);
            w.Redraw();
        }

        public void ResetZoom(Widget w)
        {
            Settings.WidgetZoom.Remove(w.Id);
            Settings.Save();
            PlaceWindow(w);
        }

        public void SavePosition(string id, Rectangle r)
        {
            Rectangle old;
            if (Settings.Collapsed.Contains(id) && Settings.Positions.TryGetValue(id, out old)) r.Height = old.Height;
            Settings.Positions[id] = r;
            Settings.Save();
        }

        public void ResetLayout(bool fencesToo)
        {
            foreach (var w in Windows)
                if (fencesToo ? w is FenceWindow : w is Widget) Settings.Positions.Remove(w.Id);
            if (fencesToo) Settings.Collapsed.Clear();
            Settings.Save();
            PlaceAll();
        }

        public int VisibleCount { get { int n = 0; foreach (var w in Windows) if (w.Visible) n++; return n; } }

        // =============================================================== settings
        /// <summary>"Match my wallpaper": take the accent from the wallpaper of the main screen.</summary>
        void PickWallpaperAccent()
        {
            if (!Settings.WallAccent) return;
            try
            {
                Rectangle scr = preview ? new Rectangle(0, 0, 1920, 1080) : Screen.PrimaryScreen.Bounds;
                Color c = Backdrop.Accent(scr);
                if (!c.IsEmpty) Settings.Accent = c;
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        /// <summary>Glass or macOS look for one widget (null id = every widget).</summary>
        public void SetWidgetStyle(string id, string style)
        {
            if (id == null) { foreach (var w in AllWidgetIds()) Settings.WidgetStyles[w] = style; }
            else Settings.WidgetStyles[id] = style;
            Settings.Save(); ApplySettings();
        }
        public string[] AllWidgetIds() { return new[] { "clock", "system", "calendar", "notes", "todo", "countdown", "quote", "github", "network", "focus", "music", "day", "clip", "quick", "game", "weather", "photos" }; }

        public void ApplySettings()
        {
            PickWallpaperAccent();
            bool wasDark = Theme.Dark; Color oldAccent = Theme.Accent; float oldScale = Theme.Scale;
            Theme = Theme.From(Settings, DpiScale);
            if (oldScale != Theme.Scale) Gfx.ClearFonts();
            if (oldAccent.ToArgb() != Theme.Accent.ToArgb())
            {
                var old = AppIcon; AppIcon = MakeIcon(Theme.Accent); if (tray != null) tray.Icon = AppIcon;
                if (settingsForm != null) settingsForm.Icon = AppIcon;
                if (old != null) old.Dispose();
            }
            Rebuild();
            ScheduleClock();
            statsTimer.Interval = Settings.LowPower ? 5000 : 2000;
            photos.IntervalChanged();
            if (Wallpaper != null) Wallpaper.Apply();
            ApplyRain();
            if(!Preview && !StudioStorage.Portable && lastLoginPreference!=Settings.StartWithWindows)
                Safe("Windows startup",delegate { StudioLogin.Set(Settings.StartWithWindows); lastLoginPreference=Settings.StartWithWindows; });
            ApplySystemSettings();
            ApplyDock();
            if (wasDark != Theme.Dark || oldAccent.ToArgb() != Theme.Accent.ToArgb())
            {
                BuildTrayMenu();
                if (settingsForm != null && !settingsForm.IsDisposed) settingsForm.RestyleSoon();
            }
        }

        bool lastLoginPreference;
        void ApplySystemSettings()
        {

            // hotkey
            if (hotkey == null && Native.IsWindows) hotkey = new HotkeyWindow(this);
            BindStartKey();
            if (hotkey != null) { hotkey.Set(1, Settings.Hotkey, Keys.G); hotkey.Set(2, Settings.SearchHotkey, Keys.F); hotkey.Set(3, Settings.PeekHotkey, Keys.Space); hotkey.Set(5, true, Keys.X); hotkey.Set(8, Settings.ProfileHotkey, Keys.P);
                // Spotlight: Win + Space, or Ctrl + Shift + Space when Windows keeps Win + Space for itself
                if (Settings.SpotlightOn) { if (spotKeySet) { } else if (!hotkey.Set(7, true, Keys.Space, 0x8 /*WIN*/)) { hotkey.Set(7, false, Keys.Space, 0); SpotlightKey = hotkey.Set(7, true, Keys.Space, 0x2 | 0x4) ? "Ctrl + Shift + Space" : ""; } else SpotlightKey = "Win + Space"; spotKeySet = true; }
                else { hotkey.Set(7, false, Keys.Space, 0); spotKeySet = false; } }
            // double-click the desktop to hide everything
            if (dblClick == null && Settings.DoubleClickHide && Native.IsWindows && !preview) dblClick = new DesktopDoubleClick(this);
            if (dblClick != null) dblClick.Enabled = Settings.DoubleClickHide;
            // desktop icons
            if (Settings.HideDesktopIcons) { ShellRecovery.SetIcons(true); iconsHiddenByUs = true; }
            else if (iconsHiddenByUs) { ShellRecovery.SetIcons(false); iconsHiddenByUs = false; }
        }

        internal void ShowStartSettings() { ShowSettings(); studio.StartOptions(); }
        public void ShowSettings() { ShowSettings(-1); }
        public void ShowSettings(int page) { ShowSettings(page,null); }
        internal void ShowSettings(int page,Screen target)
        {
            if (studio == null || studio.IsDisposed) studio = new StudioPanel(this);
            if (page >= 0) studio.SelectLegacyPage(page);
            PresentSettings(studio,target);
        }

        static void PresentSettings(Form form,Screen target=null)
        {
            if (form.WindowState == FormWindowState.Minimized) form.WindowState = FormWindowState.Normal;
            if (!form.Visible) form.Show();
            var area = (target ?? Screen.FromPoint(Cursor.Position)).WorkingArea;
            if (form.WindowState == FormWindowState.Maximized && Screen.FromControl(form).WorkingArea != area)
                form.WindowState = FormWindowState.Normal;
            if (form.WindowState == FormWindowState.Normal && !area.Contains(form.Bounds)) {
                int w=Math.Min(form.Width,area.Width), h=Math.Min(form.Height,area.Height);
                form.Bounds = new Rectangle(area.Left+(area.Width-w)/2,area.Top+(area.Height-h)/2,w,h);
            }
            // A host using STARTF_USESHOWWINDOW with SW_HIDE can suppress the
            // first Show even though WinForms considers the form visible.
            // Only override that launch preference on an explicit user request.
            if (!Native.IsWindowVisible(form.Handle)) {
                DockNative.ShowWindow(form.Handle,5 /*SW_SHOW*/);
                if (!Native.IsWindowVisible(form.Handle))
                    StudioStorage.Log("Settings window still hidden after SW_SHOW");
            }
            form.BringToFront();
            form.Activate();
            if (!form.ContainsFocus) DockNative.Activate(form.Handle);
        }
        internal void MoreSettings(int page)
        {
            if (settingsForm == null || settingsForm.IsDisposed)
            {
                settingsForm = new SettingsForm(this, page < 0 ? 0 : page);
                settingsForm.FormClosed += delegate { settingsForm = null; };
                settingsForm.Show();
            }
            else
            {
                if (page >= 0) settingsForm.ShowPage(page);
                if (settingsForm.WindowState == FormWindowState.Minimized) settingsForm.WindowState = FormWindowState.Normal;
            }
            PresentSettings(settingsForm);
        }

        // =============================================================== timers
        void ScheduleClock()
        {
            if (clockTimer == null) return;
            DateTime n = DateTime.Now;
            int ms = Settings.ShowSeconds && Settings.ShowClock ? 1000 - n.Millisecond : (60 - n.Second) * 1000 - n.Millisecond;
            clockTimer.Interval = Math.Max(50, ms + 15);
        }

        int iconCheck;
        void ClockTick()
        {
            ScheduleClock();
            CheckPause();
            if (!Paused && Backdrop.Changed()) RefreshBackdrop();   // e.g. a slideshow changed the wallpaper
            // keep the Windows desktop icons hidden (Explorer can bring them back when it restarts)
            if (Settings.HideDesktopIcons && !hiddenByUser && (++iconCheck % (Settings.ShowSeconds ? 30 : 1)) == 0)
            {
                ShellRecovery.SetIcons(true); iconsHiddenByUs = true;
            }
            if (Paused || hiddenByUser) return;
            if (clock.Visible) clock.Redraw();
            if (Now.Date != lastDay) { lastDay = Now.Date; if (calendar.Visible) calendar.Redraw(); if (countdown.Visible) countdown.Redraw(); if (quote.Visible) quote.Redraw(); Backup.Daily(this); }
        }

        bool? binFull;
        int binTick;
        /// <summary>The Recycle Bin can fill or empty without the desktop changing (deleting from Explorer,
        /// emptying it), so check it every few seconds and swap the full/empty icon when it changes.</summary>
        readonly List<System.IO.FileSystemWatcher> binWatchers = new List<System.IO.FileSystemWatcher>();
        /// <summary>Watch the bin folders too, so the icon changes right away instead of on the next check.</summary>
        void WatchRecycleBin()
        {
            foreach (string dir in Native.RecycleBinFolders())
                try
                {
                    var w = new System.IO.FileSystemWatcher(dir) { IncludeSubdirectories = false, NotifyFilter = System.IO.NotifyFilters.FileName | System.IO.NotifyFilters.DirectoryName };
                    System.IO.FileSystemEventHandler h = delegate { try { BeginInvokeUi(delegate { CheckRecycleBin(true); }); } catch { } };
                    w.Created += h; w.Deleted += h; w.Renamed += delegate { try { BeginInvokeUi(delegate { CheckRecycleBin(true); }); } catch { } };
                    w.EnableRaisingEvents = true;
                    binWatchers.Add(w);
                }
                catch { }
        }
        void BeginInvokeUi(Action a)
        {
            if (!exiting && invoker.IsHandleCreated) invoker.BeginInvoke(a);
        }

        void CheckRecycleBin(bool force = false)
        {
            // Windows reports changes in the bin folders right away; asking is only for drives that came later.
            if (!force && ++binTick % (binWatchers.Count > 0 ? 30 : 2) != 0 && binFull.HasValue) return;
            if (binBusy) { binAgain |= force; return; }
            binBusy = true;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate {
                bool full = Native.RecycleBinFull();
                try { BeginInvokeUi(delegate { binBusy = false; ShowRecycleBin(full); if (binAgain) { binAgain = false; CheckRecycleBin(true); } }); }
                catch (InvalidOperationException) { }   // closing
            });
        }
        bool binBusy, binAgain;
        void ShowRecycleBin(bool full)
        {
            if (exiting) return;
            if (binFull.HasValue && binFull.Value == full) return;
            binFull = full;
            foreach (var f in fences.Values)
            {
                bool hit = false;
                foreach (var it in f.Items) if (it.IsRecycleBin) { it.ResetIcon(); hit = true; }
                if (hit) f.Redraw();
            }
            foreach (var dock in docks.Values) dock.BinChanged();
        }

        void StatsTick()
        {
            WatchWallpaper();
            CheckPause();
            if (!Paused && !hiddenByUser && NeedsBin) CheckRecycleBin();
            bool dockStats = System.Linq.Enumerable.Any(docks.Values, d => d.WantsStats);
            if (Paused || (hiddenByUser || !system.Visible) && !dockStats) return;
            Stats.Sample(system.Visible && !hiddenByUser);
            if (system.Visible && !hiddenByUser) system.Redraw();
        }

        void CheckPause()
        {
            bool p = Settings.PauseFullscreen && Native.FullScreenAppRunning();
            if (p == Paused) return;
            Paused = p;
            if (!Paused)
            {
                var list = new List<GlassWindow>(dirty); dirty.Clear();
                foreach (var w in list) w.Redraw();
                clock.Redraw();
            }
        }

        public void MarkDirty(GlassWindow w) { dirty.Add(w); }

        bool cleanRequest, cleanHidIcons;
        DesktopDoubleClick dblClick;
        /// <summary>Double-click on the desktop: hide (or bring back) every panel and the desktop icons.</summary>
        public void ToggleClean()
        {
            if (fadingOut || Peeking) return;
            cleanRequest = !hiddenByUser;
            ToggleVisible();
        }

        // ---- peek: panels on top of your apps for a moment (Ctrl + Alt + Space) ----
        public static bool Peeking;
        PeekShade shade;
        public void Peek()
        {
            if (Peeking) { EndPeek(); return; }
            if (hiddenByUser) { ToggleVisible(); return; }
            var vis = Windows.FindAll(x => x.Visible && x.IsHandleCreated);
            if (vis.Count == 0 || !Native.IsWindows) return;
            Peeking = true;
            shade = new PeekShade(EndPeek);
            shade.Show();
            foreach (var w in vis)
            {
                Native.SetOwner(w.Handle, IntPtr.Zero);
                Native.SetWindowPos(w.Handle, Native.HWND_TOPMOST, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
            }
            if (hotkey != null) hotkey.Set(4, true, Keys.Escape, 0);
        }
        public void EndPeek()
        {
            if (!Peeking) return;
            Peeking = false;
            if (hotkey != null) hotkey.Set(4, false, Keys.Escape, 0);
            foreach (var w in Windows.ToArray())
            {
                if (w.IsDisposed || !w.IsHandleCreated) continue;
                Native.SetWindowPos(w.Handle, Native.HWND_NOTOPMOST, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
                w.ApplyStyle();
            }
            var s = shade; shade = null;
            if (s != null) { s.Close(); s.Dispose(); }
        }

        bool fadingOut;
        public void ToggleVisible()
        {
            if (fadingOut) return;
            if (!hiddenByUser && !Settings.LowPower)
            {
                // fade every panel out together, then hide them
                var vis = Windows.FindAll(x => x.Visible && x.IsHandleCreated);
                if (vis.Count > 0)
                {
                    fadingOut = true;
                    foreach (var w in vis) w.FadeTo(0f, 170, null);
                    // one clock for all of them: a panel that closes or fades in again meanwhile cannot block this for good
                    var end = new Timer { Interval = 190 };
                    end.Tick += delegate { end.Dispose(); fadingOut = false; if (!exiting) Safe("hide panels", FinishToggle); };
                    end.Start();
                    return;
                }
            }
            FinishToggle();
        }
        void FinishToggle()
        {
            hiddenByUser = !hiddenByUser;
            PlaceAll();
            if (Settings.HideDesktopIcons) ShellRecovery.SetIcons(!hiddenByUser);
            // a double-click on the desktop hides the Windows icons too, for a clean wallpaper
            if (hiddenByUser && cleanRequest) { ShellRecovery.SetIcons(true); cleanHidIcons = true; }
            else if (!hiddenByUser && cleanHidIcons) { ShellRecovery.SetIcons(Settings.HideDesktopIcons); cleanHidIcons = false; }
            cleanRequest = false;
            if (hiddenByUser && Settings.TrimMemory) Native.TrimMemory();
            BuildTrayMenu();
        }

        Timer topologyTimer;
        List<MonitorTarget> stableDisplays, candidate;
        int firstSignal, lastSignal;
        internal bool DisplayPending { get { return topologyTimer!=null && topologyTimer.Enabled; } }
        // Work areas change as a result of our own AppBar reservations.
        internal static bool SameDisplays(List<MonitorTarget> left,List<MonitorTarget> right) {
            return left!=null && right!=null && left.Count==right.Count &&
                left.TrueForAll(a=>right.Exists(b=>a.Key==b.Key && a.Bounds==b.Bounds &&
                    a.Scale==b.Scale && a.Primary==b.Primary));
        }
        internal static bool ReadyForLayout(int previous,int count,uint elapsed,uint quiet) {
            if(count==0) return false;
            if(elapsed>=6500) return true;
            return quiet>=650 && (count>=previous || elapsed>=3700);
        }
        void SettleDisplays() {
            int now=Environment.TickCount;
            var current=MonitorTarget.Inventory();
            uint elapsed=unchecked((uint)(now-firstSignal));
            if(candidate!=null && !SameDisplays(candidate,current)) lastSignal=now;
            candidate=current;
            if(current.Count==0 && elapsed>=6500) {
                topologyTimer.Stop(); ScheduleStartupChecks();
                StudioStorage.Log("Display change: no usable screen, keeping previous layout");
                return;
            }
            if(!ReadyForLayout(stableDisplays==null?0:stableDisplays.Count,current.Count,elapsed,
                unchecked((uint)(now-lastSignal)))) return;
            topologyTimer.Stop();
            bool changed=!SameDisplays(stableDisplays,current);
            Backdrop.Clear();
            if(changed) {
                SwitchDisplayLayout(); PlaceAll(); ApplyDock();
                if(studio!=null && !studio.IsDisposed) studio.Rebuild();
            } else {
                // Explorer may have moved windows while re-enumerating identical screens.
                foreach(var d in docks.Values) d.Relayout();
                foreach(var b in bars.Values) b.Place();
                ApplyTaskbar();
            }
            ApplyRain(); ScheduleStartupChecks();
            StudioStorage.Log("Display settled after "+elapsed+" ms, monitors="+current.Count+", layout changed="+changed);
        }
        void OnPowerChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Resume) OnDisplayChanged(sender, EventArgs.Empty);
        }
        void OnDisplayChanged(object sender, EventArgs e)
        {
            if (exiting) return;
            try { invoker.BeginInvoke(new Action(delegate {
                if (exiting) return;
                if (topologyTimer == null) {
                    topologyTimer = new Timer { Interval = 350 };
                    topologyTimer.Tick += delegate { Safe("display transition",SettleDisplays); };
                }
                lastSignal=Environment.TickCount;
                if(!DisplayPending) {
                    firstSignal=lastSignal; candidate=null;
                    topologyTimer.Start();
                }
            })); } catch (InvalidOperationException ex) { if (!exiting) Program.Log(ex); }
        }

        /// <summary>A short name for the monitors plugged in right now (their sizes and places).</summary>
        static string CurrentDisplayKey()
        {
            var parts = new List<string>();
            foreach (var sc in Screen.AllScreens) parts.Add(sc.Bounds.X + "_" + sc.Bounds.Y + "_" + sc.Bounds.Width + "_" + sc.Bounds.Height);
            parts.Sort(StringComparer.Ordinal);
            uint h = 2166136261;
            foreach (char c in string.Join("|", parts.ToArray())) { h ^= c; h *= 16777619; }
            return "d" + h.ToString("x8");
        }
        public int DisplayCount { get { return Screen.AllScreens.Length; } }
        public int SavedLayouts { get { return Settings.Layouts.Count; } }

        /// <summary>Docked or undocked: keep the old layout for the old monitors, and bring back the one saved for these monitors.</summary>
        void SwitchDisplayLayout()
        {
            if (preview || !Settings.PerDisplayLayouts) return;
            string key = CurrentDisplayKey();
            if (key == Settings.DisplayKey) return;
            if (!string.IsNullOrEmpty(Settings.DisplayKey)) Settings.Layouts[Settings.DisplayKey] = new Dictionary<string, Rectangle>(Settings.Positions);
            Dictionary<string, Rectangle> saved;
            if (Settings.Layouts.TryGetValue(key, out saved) && saved.Count > 0) Settings.Positions = new Dictionary<string, Rectangle>(saved);
            Settings.DisplayKey = key;
            Settings.Save();
        }

        // =============================================================== widget groups
        static readonly Dictionary<string, string> widgetNames = new Dictionary<string, string>
        {
            { "clock", "Clock" }, { "system", "System" }, { "calendar", "Calendar" }, { "notes", "Notes" }, { "weather", "Weather" },
            { "todo", "To-do" }, { "photos", "Photos" }, { "countdown", "Countdown" }, { "quote", "Quote" }, { "github", "GitHub" },
            { "network", "Network" }, { "focus", "Focus timer" }, { "music", "Music" }, { "day", "Today" }, { "clip", "Clipboard" }, { "quick", "Quick settings" }, { "game", "Game stats" },
        };
        public static string WidgetName(string id) { string n; return widgetNames.TryGetValue(id, out n) ? n : id; }

        /// <summary>The fences stacked with this one (as tabs), or null.</summary>
        public List<string> StackOf(string id) { var g = GroupOf(id); return g == null ? null : new List<string>(g); }
        List<string> GroupOf(string id) { foreach (var g in Settings.Groups) if (g.Contains(id)) return g; return null; }
        readonly HashSet<string> groupHidden = new HashSet<string>();   // panels hidden only because another one of their stack shows
        readonly Dictionary<string, List<string>> liveGroups = new Dictionary<string, List<string>>();   // id -> wanted members of its group

        /// <summary>Only the first wanted widget of each group shows; the rest wait in the same spot.</summary>
        void ApplyGroups()
        {
            // panels whose tabs may change must be drawn again, or they keep showing the old title
            var touched = new HashSet<string>(liveGroups.Keys);
            liveGroups.Clear();
            var byId = new Dictionary<string, GlassWindow>();
            foreach (var w in Windows) byId[w.Id] = w;
            // panels this hid last time are wanted again before working out the stacks anew;
            // otherwise switching one stack would break every other stack (and lose its tabs)
            foreach (string id in groupHidden) { GlassWindow hw; if (byId.TryGetValue(id, out hw)) hw.Wanted = true; }
            groupHidden.Clear();
            foreach (var g in Settings.Groups)
            {
                var wanted = new List<string>();
                foreach (string id in g) { GlassWindow w; if (byId.TryGetValue(id, out w) && w.Wanted) wanted.Add(id); }
                if (wanted.Count < 2) continue;
                foreach (string id in wanted) liveGroups[id] = wanted;
                for (int i = 1; i < wanted.Count; i++) { byId[wanted[i]].Wanted = false; groupHidden.Add(wanted[i]); }
            }
            foreach (string id in liveGroups.Keys) touched.Add(id);
            Action redraw = delegate { foreach (string id in touched) { GlassWindow w; if (byId.TryGetValue(id, out w) && w.Visible) w.Redraw(); } };
            // after this, the caller places and shows the panels; draw once that is done
            try { if (invoker != null && invoker.IsHandleCreated) invoker.BeginInvoke(redraw); else redraw(); } catch { redraw(); }
        }

        /// <summary>Which member this is (0-based) and how many show in its group; false when not grouped.</summary>
        public bool GroupInfo(string id, out int index, out int count)
        {
            List<string> g; index = 0; count = 0;
            if (!liveGroups.TryGetValue(id, out g)) return false;
            index = g.IndexOf(id); count = g.Count; return true;
        }

        /// <summary>Whether this panel is switched on in Settings (used by the preview in Settings).</summary>
        public bool WantsShown(GlassWindow w)
        {
            if (!(w is Widget)) return w.Visible || preview;
            if (w == null) return false;
            var S = Settings;
            if (w == clock) return S.ShowClock; if (w == system) return S.ShowSystem; if (w == calendar) return S.ShowCalendar; if (w == notes) return S.ShowNotes;
            if (w == countdown) return S.ShowCountdown; if (w == quote) return S.ShowQuote; if (w == github) return S.ShowGitHub; if (w == network) return S.ShowNetwork;
            if (w == focus) return S.ShowFocus; if (w == music) return S.ShowMusic; if (w == day) return S.ShowDay; if (w == clip) return S.ShowClip; if (w == quick) return S.ShowQuick; if (w == game) return S.ShowGame;
            if (w == weather) return S.ShowWeather; if (w == todo) return S.ShowTodo; if (w == photos) return S.ShowPhotos;
            return w.Visible;
        }
        /// <summary>Puts a widget on the desktop or takes it off (from the search window's Widgets tab).</summary>
        public void SetWidgetShown(GlassWindow w, bool on)
        {
            var S = Settings;
            if (w == clock) S.ShowClock = on; else if (w == system) S.ShowSystem = on; else if (w == calendar) S.ShowCalendar = on; else if (w == notes) S.ShowNotes = on;
            else if (w == countdown) S.ShowCountdown = on; else if (w == quote) S.ShowQuote = on; else if (w == github) S.ShowGitHub = on; else if (w == network) S.ShowNetwork = on;
            else if (w == focus) S.ShowFocus = on; else if (w == music) S.ShowMusic = on; else if (w == day) S.ShowDay = on; else if (w == clip) S.ShowClip = on; else if (w == quick) S.ShowQuick = on; else if (w == game) S.ShowGame = on;
            else if (w == weather) S.ShowWeather = on; else if (w == todo) S.ShowTodo = on; else if (w == photos) S.ShowPhotos = on;
            else return;
            S.Save(); ApplySettings();
        }
        public string PanelName(GlassWindow w) { var f = w as FenceWindow; return Lang.L(f != null ? f.Caption : WidgetName(w.Id)); }

        public void AddGroupItems(ContextMenuStrip m, GlassWindow w)
        {
            int gi, gc;
            var grp = new ToolStripMenuItem(Lang.L("Stack with"));
            foreach (var o in Windows)
                if (o != w && o.Visible && (o is Widget) == (w is Widget)) { var ow = o; grp.DropDownItems.Add(PanelName(ow), null, delegate { JoinGroup(w, ow); }); }
            if (grp.DropDownItems.Count > 0) m.Items.Add(grp);
            if (GroupInfo(w.Id, out gi, out gc)) { m.Items.Add(Lang.L("Next in stack"), null, delegate { SwitchGroup(w, 1); }); m.Items.Add(Lang.L("Take out of stack"), null, delegate { LeaveGroup(w); }); }
            if (m.Items.Count > 0) m.Items.Add(new ToolStripSeparator());
        }

        // ---- drag a panel onto another of the same kind: offer to stack them ----
        GlassWindow dropTarget;
        GlassWindow TargetUnder(GlassWindow w)
        {
            Point c = Cursor.Position;
            foreach (var o in Windows)
                if (o != w && o.Visible && (o is Widget) == (w is Widget) && o.PanelBounds.Contains(c)) return o;
            return null;
        }
        public void DragOver(GlassWindow w)
        {
            foreach (var dock in docks.Values) dock.PanelDragOver(w);
            var t = TargetUnder(w);
            if (t == dropTarget) return;
            if (dropTarget != null) { dropTarget.DropHint = false; dropTarget.Redraw(); }
            dropTarget = t;
            if (t != null) { t.DropHint = true; t.Redraw(); }
        }
        public void DragEnded(GlassWindow w)
        {
            if (new List<DockWindow>(docks.Values).Exists(d => d.PanelDropped(w)))
            {
                if (dropTarget != null) { dropTarget.DropHint = false; dropTarget.Redraw(); dropTarget = null; }
                return;
            }
            var t = dropTarget; dropTarget = null;
            if (t == null) return;
            t.DropHint = false; t.Redraw();
            var mine = GroupOf(w.Id);
            if (mine != null && mine.Contains(t.Id)) return;
            var m = NewMenu();
            m.Items.Add(new ToolStripMenuItem(Lang.L("Stack \u201C") + PanelName(w) + "\u201D with \u201C" + PanelName(t) + "\u201D?") { Enabled = false });
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(Lang.L("Stack them"), null, delegate
            {
                Rectangle spot = t.PanelBounds;
                JoinGroup(w, t);
                // the one you dropped shows on top, in the other one's spot
                var g = GroupOf(w.Id); g.Remove(w.Id); g.Insert(0, w.Id);
                Settings.Positions[w.Id] = new Rectangle(spot.Location, w.PanelBounds.Size);
                Settings.Save(); ApplySettings();
            });
            m.Items.Add(Lang.L("No, just put it here"), null, delegate { });
            m.Show(Cursor.Position);
        }

        /// <summary>The ids and names in this panel's stack, in order (empty when it isn't stacked).</summary>
        public List<KeyValuePair<string, string>> GroupMembers(string id)
        {
            var list = new List<KeyValuePair<string, string>>();
            List<string> live;
            if (!liveGroups.TryGetValue(id, out live)) return list;
            foreach (string m in live)
                foreach (var w in Windows) if (w.Id == m) { list.Add(new KeyValuePair<string, string>(m, PanelName(w))); break; }
            return list;
        }

        public Size GroupSize(string id)
        {
            List<string> live;
            if (!liveGroups.TryGetValue(id, out live)) return Size.Empty;
            int w = 0, h = 0;
            foreach (var win in Windows) { var wd = win as Widget; if (wd != null && live.Contains(wd.Id)) { var s = wd.NaturalSize(); w = Math.Max(w, s.Width); h = Math.Max(h, s.Height); } }
            return new Size(w, h);
        }

        public void SwitchTo(GlassWindow w, string target)
        {
            List<string> live;
            if (!liveGroups.TryGetValue(w.Id, out live) || !live.Contains(target)) return;
            SwitchGroup(w, live.IndexOf(target) - live.IndexOf(w.Id));
        }

        public void SwitchGroup(GlassWindow w, int dir)
        {
            List<string> live; var g = GroupOf(w.Id);
            if (g == null || !liveGroups.TryGetValue(w.Id, out live)) return;
            string next = live[((live.IndexOf(w.Id) + dir) % live.Count + live.Count) % live.Count];
            if (next == w.Id) return;
            // the next one takes this one's spot and moves to the front (stacked fences also keep the same size)
            Rectangle cur = new Rectangle(w.PanelBounds.Location, w.PanelBounds.Size), old;
            Rectangle stored; if (Settings.Positions.TryGetValue(w.Id, out stored) && w is FenceWindow) cur.Size = stored.Size;
            if (w is FenceWindow) Settings.Positions[next] = cur;
            else Settings.Positions[next] = Settings.Positions.TryGetValue(next, out old) ? new Rectangle(cur.Location, old.Size) : new Rectangle(cur.Location, Size.Empty);
            g.Remove(next); g.Insert(0, next);
            Settings.Save();
            // quick: only re-pick who shows in the stack, no full rescan
            foreach (var win in Windows) if (live.Contains(win.Id)) win.Wanted = true;
            // start the slide before it is shown, so its very first picture is already the first frame
            foreach (var win in Windows) if (win.Id == next) { win.PlayEnter(dir, w.Id); break; }
            ApplyGroups();
            PlaceAll();
        }

        public void JoinGroup(GlassWindow w, GlassWindow target)
        {
            var mine = GroupOf(w.Id); if (mine != null) { mine.Remove(w.Id); if (mine.Count < 2) Settings.Groups.Remove(mine); }
            var g = GroupOf(target.Id);
            if (g == null) { g = new List<string> { target.Id }; Settings.Groups.Add(g); }
            g.Add(w.Id);
            Settings.Save();
            ApplySettings();
        }

        public void LeaveGroup(GlassWindow w)
        {
            var g = GroupOf(w.Id); if (g == null) return;
            g.Remove(w.Id); if (g.Count < 2) Settings.Groups.Remove(g);
            Settings.Positions.Remove(w.Id);   // find it a free spot of its own
            Settings.Save();
            ApplySettings();
        }

        void OnUserPrefChanged(object s, UserPreferenceChangedEventArgs e)
        {
            if (e.Category == UserPreferenceCategory.Desktop) { try { invoker.BeginInvoke(new Action(RefreshBackdrop)); } catch { } return; }
            if (e.Category != UserPreferenceCategory.General || Settings.Theme != "Auto") return;
            try { invoker.BeginInvoke(new Action(delegate { if (Theme.Dark == Native.AppsUseLightTheme()) ApplySettings(); })); } catch { }
        }

        // =============================================================== menus
        public ContextMenuStrip NewMenu()
        {
            var m = new ContextMenuStrip
            {
                Renderer = new MenuRenderer(Palette.From(Theme)), ShowImageMargin = false,
                Font = Gfx.SafeFont(Theme.FontName, 13.5f * DpiScale, FontStyle.Regular),
                Padding = new Padding(2, 4, 2, 4)
            };
            m.Opening += delegate { Lang.Menu(m); };
            m.Opened += delegate { Native.SetRoundCorners(m.Handle); };
            m.Closed += delegate { try { invoker.BeginInvoke(new Action(delegate { var f = m.Font; m.Dispose(); f.Dispose(); })); } catch { } };
            return m;
        }

        void BuildTrayMenu()
        {
            if (tray == null) return;
            var m = new ContextMenuStrip
            {
                Renderer = new MenuRenderer(Palette.From(Theme)), ShowImageMargin = false,
                Font = Gfx.SafeFont(Theme.FontName, 13.5f * DpiScale, FontStyle.Regular),
                Padding = new Padding(2, 4, 2, 4)
            };
            m.Opened += delegate { Native.SetRoundCorners(m.Handle); };
            m.Items.Add(Lang.L("Settings"), null, delegate { ShowSettings(); });
            m.Items.Add((hiddenByUser ? "Show" : "Hide") + " panels    Ctrl+Alt+G", null, delegate { ToggleVisible(); });
            m.Items.Add(Lang.L("Find on desktop…    Ctrl+Alt+F"), null, delegate { ShowSearch(); });
            m.Items.Add(Lang.L("Peek at desktop    Ctrl+Alt+Space"), null, delegate { Peek(); });
            m.Items.Add(Lang.L("Spotlight") + (SpotlightKey.Length > 0 ? "    " + SpotlightKey.Replace(" ", "") : ""), null, delegate { ShowSpotlight(); });
            m.Items.Add(new ToolStripMenuItem(Lang.L("Dock"), null, delegate { Settings.DockOn = !Settings.DockOn; Settings.DockAsked = true; Settings.Save(); ApplyDock(); BuildTrayMenu(); }) { Checked = Settings.DockOn });
            m.Items.Add(Lang.L("Rescue: dock off, taskbar back    Ctrl+Alt+X"), null, delegate { Rescue(); });
            m.Items.Add(Lang.L("New fence…"), null, delegate { NewFence(); });
            m.Items.Add(Lang.L("Add a rule…"), null, delegate { AddRule(null); });
            m.Items.Add(Lang.L("Edit note"), null, delegate { if (!notes.Visible) { Settings.ShowNotes = true; ApplySettings(); } notes.Edit(); });
            m.Items.Add(Lang.L("Organize desktop…"), null, delegate { ShowOrganize(); });
            m.Items.Add(Lang.L("Tidy up old files…"), null, delegate { ShowCleanup(false); });
            m.Items.Add(Lang.L("Rescan desktop"), null, delegate { Rebuild(); });

            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(Lang.L("Exit GlassDesk"), null, delegate { Exit(); });
            var previous = tray.ContextMenuStrip;
            tray.ContextMenuStrip = m;
            if (previous != null) { var font = previous.Font; previous.Dispose(); font.Dispose(); }
        }

        public void ShowWidgetMenu(Widget w)
        {
            var m = NewMenu();
            if (w == notes) m.Items.Add(Lang.L("Edit note"), null, delegate { notes.Edit(); });
            if (w == countdown) m.Items.Add(Lang.L("Change event…"), null, delegate { countdown.Edit(); });
            if (w == calendar)
            {
                m.Items.Add(Lang.L(calendar.Connected ? "Change calendar link…" : "Connect a calendar…"), null, delegate { calendar.ChooseFeed(); });
                if (calendar.Connected) { m.Items.Add(Lang.L("Refresh now"), null, delegate { calendar.Fetch(); }); m.Items.Add(Lang.L("Disconnect calendar"), null, delegate { calendar.Disconnect(); }); }
            }
            if (w == quote) m.Items.Add(Lang.L("Another quote"), null, delegate { quote.Next(); });
            if (w == github) { m.Items.Add(Lang.L("Open profile"), null, delegate { github.OpenProfile(); }); m.Items.Add(Lang.L("Change username…"), null, delegate { github.ChooseUser(); }); m.Items.Add(Lang.L("Refresh now"), null, delegate { github.Fetch(); }); }
            m.Items.Add(Lang.L(w.IsRolled ? "Expand" : "Roll up"), null, delegate { w.Roll(!w.IsRolled); });
            m.Items.Add(Lang.L("Roll up all widgets"), null, delegate { RollAll(true); });
            m.Items.Add(Lang.L("Expand all widgets"), null, delegate { RollAll(false); });
            AddGroupItems(m, w);
            if (w == music) { m.Items.Add(Lang.L("Play / pause"), null, delegate { music.PlayPause(); }); m.Items.Add(Lang.L("Next song"), null, delegate { music.Next(); }); m.Items.Add(Lang.L("Previous song"), null, delegate { music.Previous(); }); m.Items.Add(Lang.L("Volume mixer"), null, delegate { music.OpenMixer(); }); }
            if (w == clip) { m.Items.Add(clip.Paused ? "Resume" : "Pause (don't remember copies)", null, delegate { clip.TogglePause(); }); m.Items.Add(Lang.L("Clear history"), null, delegate { clip.Clear(); }); }
            if (w == focus) { m.Items.Add(Lang.L("Start / pause"), null, delegate { focus.Toggle(); }); m.Items.Add(Lang.L("Reset"), null, delegate { focus.Reset(); }); }
            if (w == todo) { m.Items.Add(Lang.L("Edit list"), null, delegate { todo.Edit(); }); m.Items.Add(Lang.L("Clear finished tasks"), null, delegate { todo.ClearDone(); }); }
            if (w == weather)
            {
                m.Items.Add(Lang.L("Refresh"), null, delegate { weather.Fetch(); });
                m.Items.Add(Lang.L("Change city…"), null, delegate { weather.ChooseCity(); });
                m.Items.Add(Settings.WeatherF ? "Use °C" : "Use °F", null, delegate { Settings.WeatherF = !Settings.WeatherF; Settings.Save(); weather.UnitsChanged(); });
            }
            if (w == photos) { m.Items.Add(Lang.L("Next photo"), null, delegate { photos.Next(); }); m.Items.Add(Lang.L("Choose folder…"), null, delegate { photos.ChooseFolder(); }); }
            if (w == clock)
            {
                m.Items.Add((Settings.ShowSeconds ? "Hide" : "Show") + " seconds", null, delegate { Settings.ShowSeconds = !Settings.ShowSeconds; Settings.Save(); ApplySettings(); });
                m.Items.Add(Settings.Clock24 ? "Use 12-hour time" : "Use 24-hour time", null, delegate { Settings.Clock24 = !Settings.Clock24; Settings.Save(); ApplySettings(); });
                m.Items.Add(Lang.L("Choose my clock photos…"), null, delegate { ChooseClockPhotos(); });
            }
            // each widget picks its own look
            var style = new ToolStripMenuItem(Lang.L("Style"));
            foreach (var opt in new[] { new[] { "glass", "Glass" }, new[] { "mac", "Liquid glass" } })
            {
                string id = opt[0];
                var it = new ToolStripMenuItem(Lang.L(opt[1])) { Checked = Settings.StyleOf(w.Id) == id };
                it.Click += delegate { if (id == "mac" && !ConfirmLiquid()) return; SetWidgetStyle(w.Id, id); };
                style.DropDownItems.Add(it);
            }
            if (w == clock && Settings.StyleOf("clock") != "mac")
            {
                style.DropDownItems.Add(new ToolStripSeparator());
                foreach (var opt in new[] { new[] { "photo", "Photos" }, new[] { "mine", "My photos" }, new[] { "drawn", "Drawn sky" }, new[] { "off", "No picture" } })
                {
                    string id = opt[0];
                    var it = new ToolStripMenuItem(Lang.L(opt[1])) { Checked = Settings.ClockStyle == id };
                    it.Click += delegate { if (id == "mine" && string.IsNullOrEmpty(Settings.ClockPhotos) && !ChooseClockPhotos()) return; Settings.ClockStyle = id; Settings.Save(); ApplySettings(); };
                    style.DropDownItems.Add(it);
                }
            }
            if (w == weather && Settings.StyleOf("weather") != "mac")
            {
                style.DropDownItems.Add(new ToolStripSeparator());
                var it = new ToolStripMenuItem(Lang.L("Weather picture")) { Checked = Settings.WeatherScene };
                it.Click += delegate { Settings.WeatherScene = !Settings.WeatherScene; Settings.Save(); ApplySettings(); };
                style.DropDownItems.Add(it);
            }
            m.Items.Add(style);
            // Small / Medium / Large, like widgets on an iPhone or a Mac
            {
                var sizes = new[] { new KeyValuePair<string, string>("small", Lang.L("Small")), new KeyValuePair<string, string>("medium", Lang.L("Medium")), new KeyValuePair<string, string>("large", Lang.L("Large")) };
                int zoom; if (!Settings.WidgetZoom.TryGetValue(w.Id, out zoom)) zoom = 100;
                m.Items.Add(new ToolStripSeparator());
                bool any = false;
                foreach (var sz in sizes)
                {
                    string kind = sz.Key;
                    bool on = w.HasLayouts ? w.SizeKind == kind && zoom == 100 : zoom == (kind == "small" ? 80 : kind == "large" ? 130 : 100);
                    any |= on;
                    var it = new ToolStripMenuItem(sz.Value) { Checked = on };
                    it.Click += delegate { SetWidgetSize(w, kind); };
                    m.Items.Add(it);
                }
                if (!any) m.Items.Add(new ToolStripMenuItem(Lang.L("Custom size") + " (" + zoom + "%)") { Checked = true, Enabled = false });
                m.Items.Add(new ToolStripSeparator());
            }
            m.Items.Add(Lang.L("Hide this widget"), null, delegate
            {
                if (w == clock) Settings.ShowClock = false; else if (w == system) Settings.ShowSystem = false;
                else if (w == calendar) Settings.ShowCalendar = false; else if (w == notes) Settings.ShowNotes = false;
                else if (w == countdown) Settings.ShowCountdown = false; else if (w == quote) Settings.ShowQuote = false; else if (w == github) Settings.ShowGitHub = false; else if (w == network) Settings.ShowNetwork = false; else if (w == focus) Settings.ShowFocus = false; else if (w == music) Settings.ShowMusic = false; else if (w == day) Settings.ShowDay = false; else if (w == clip) Settings.ShowClip = false; else if (w == quick) Settings.ShowQuick = false; else if (w == game) Settings.ShowGame = false;
                else if (w == weather) Settings.ShowWeather = false; else if (w == todo) Settings.ShowTodo = false; else if (w == photos) Settings.ShowPhotos = false;
                Settings.Save(); ApplySettings();
            });
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(Lang.L("Settings…"), null, delegate { ShowSettings(2); });
            m.Show(Cursor.Position);
        }

        // =============================================================== exit
        volatile bool exiting;
        public void Exit()
        {
            if (exiting) return;
            exiting = true;
            try
            {
                if(Updates!=null) Updates.Dispose();
                Safe("stop GlassWallpaper", rain.Dispose);
                Safe("save before exit", Settings.Save);
                SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
                SystemEvents.PowerModeChanged -= OnPowerChanged;
                if (topologyTimer != null) topologyTimer.Dispose();
                if (startupWork != null) startupWork.Dispose();
                if(startupChecks!=null) startupChecks.Dispose();
                if (taskbarMonitor != null) taskbarMonitor.Dispose();
                SystemEvents.UserPreferenceChanged -= OnUserPrefChanged;
                if (iconsHiddenByUs) ShellRecovery.SetIcons(false);
                if (Peeking) EndPeek();
                StopMonitorWindows();
                RestoreTaskbar();
                DockTiles.Music.Stop();
                StartLaunch.Cancel();
                if(startPanel!=null) startPanel.Close();
                if (hotkey != null) { hotkey.Set(9,false,Keys.None,3); hotkey.Set(1, false, Keys.G); hotkey.Set(2, false, Keys.F); hotkey.Set(3, false, Keys.Space); hotkey.Set(5, false, Keys.X); hotkey.Set(6, false, Keys.Escape, 0); hotkey.Set(7, false, Keys.Space, 0); hotkey.Destroy(); }
                if (dblClick != null) dblClick.Dispose();
                foreach (var w in watchers) w.Dispose();
                foreach (var w in binWatchers) w.Dispose();
                foreach (var timer in new[] { clockTimer, statsTimer, trimTimer, rescanTimer }) if (timer != null) timer.Dispose();
                if (tray != null) { tray.Visible = false; tray.Dispose(); }
                Safe("Windows wallpaper", Poster.Restore);
                if (studio != null) studio.Close();
                if (settingsForm != null) settingsForm.Close();
                foreach (var w in Windows.ToArray()) w.Close();
            }
            catch (Exception ex) { Program.Log(ex); }
            finally { Safe("Explorer recovery", ShellRecovery.Restore); ExitThread(); }
        }

        // =============================================================== logo / icon
        static Image logoImg; static bool logoTried;
        public static void DrawLogo(Graphics g, RectangleF r, Color accent)
        {
            if (!logoTried) { logoTried = true; try { var st = typeof(App).Assembly.GetManifestResourceStream("GlassDesk.logo.png"); if (st != null) logoImg = Image.FromStream(st); } catch { } }
            if (logoImg != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(logoImg, r); return;
            }
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color light = Color.FromArgb(255, Math.Min(255, accent.R + 70), Math.Min(255, accent.G + 70), Math.Min(255, accent.B + 70));
            Color dark = Color.FromArgb(255, accent.R * 7 / 10, accent.G * 7 / 10, accent.B * 7 / 10);
            using (var path = Gfx.Round(r, r.Width * 0.26f))
            using (var lg = new LinearGradientBrush(new PointF(r.X, r.Y), new PointF(r.Right, r.Bottom), light, dark))
                g.FillPath(lg, path);
            float p = r.Width * 0.2f, gap = r.Width * 0.09f, cell = (r.Width - 2 * p - gap) / 2;
            for (int i = 0; i < 4; i++)
            {
                float x = r.X + p + (i % 2) * (cell + gap), y = r.Y + p + (i / 2) * (cell + gap);
                Gfx.FillRound(g, Color.FromArgb(i == 3 ? 120 : 235, 255, 255, 255), new RectangleF(x, y, cell, cell), cell * 0.3f);
            }
        }

        public static Bitmap LogoBitmap(int size, Color accent)
        {
            var b = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b)) { g.Clear(Color.Transparent); DrawLogo(g, new RectangleF(0.5f, 0.5f, size - 1, size - 1), accent); }
            return b;
        }

        static Icon MakeIcon(Color accent)
        {
            try
            {
                using (var b = LogoBitmap(32, accent))
                {
                    IntPtr h = b.GetHicon();   // ours to free; the copy frees itself
                    try { using (var borrowed = Icon.FromHandle(h)) return (Icon)borrowed.Clone(); }
                    finally { Native.DestroyIcon(h); }
                }
            }
            catch { return SystemIcons.Application; }
        }

        // =============================================================== hotkey
        class HotkeyWindow : Control
        {
            readonly App app;
            public HotkeyWindow(App app) { this.app = app; CreateControl(); }
            public void Destroy() { Dispose(); }
            readonly bool[] on = new bool[10];
            /// <summary>Turns Ctrl + Alt + key on or off for the given id.</summary>
            public void Set(int id, bool want, Keys key) { Set(id, want, key, (uint)(0x1 | 0x2)); }
            public bool Set(int id, bool want, Keys key, uint mods)
            {
                if (!IsHandleCreated) return false;
                if (want == on[id]) return on[id];
                if (want) on[id] = Native.RegisterHotKey(Handle, id, mods | 0x4000, (uint)key);
                else { Native.UnregisterHotKey(Handle, id); on[id] = false; }
                return on[id];
            }
            protected override void WndProc(ref Message m)
            {
                if (m.Msg == 0x11 && !app.exiting) Safe("save before logoff",app.Settings.Save);
                if (m.Msg == 0x312 && m.WParam.ToInt32() == 1) app.ToggleVisible();
                if (m.Msg == 0x312 && m.WParam.ToInt32() == 2) app.ShowSearch();
                if (m.Msg == 0x312 && m.WParam.ToInt32() == 3) app.Peek();
                if (m.Msg == 0x312 && m.WParam.ToInt32() == 4) app.EndPeek();
                if (m.Msg == 0x312 && m.WParam.ToInt32() == 5) app.Rescue();
                if (m.Msg == 0x312 && m.WParam.ToInt32() == 6) app.OnEscape();
                if (m.Msg == 0x312 && m.WParam.ToInt32() == 7) app.ShowSpotlight();
                if (m.Msg == 0x312 && m.WParam.ToInt32() == 9) app.ToggleStart(null);
                if (m.Msg == 0x312 && m.WParam.ToInt32() == 8) Safe("next profile", app.NextProfile);
                base.WndProc(ref m);
            }
        }

        // =============================================================== preview (used to make screenshots)
        public void StartPreview(bool dark)
        {
            Settings = new Settings();
            Lang.Init(Environment.GetEnvironmentVariable("GLASSDESK_PREVIEW_LANG") ?? "en");
            Settings.Theme = dark ? "Dark" : "Light";
            Settings.GlassStyle = Environment.GetEnvironmentVariable("GLASSDESK_PREVIEW_CLEAR") == "1" ? "clear" : (Environment.GetEnvironmentVariable("GLASSDESK_PREVIEW_STYLE") ?? "frosted");
            Settings.Opacity = dark ? 30 : 34;
            Settings.FolderFences.Clear();
            DpiScale = 1f;
            Backdrop.PreviewWallpaper = Environment.GetEnvironmentVariable("GLASSDESK_PREVIEW_WALL");
            var look = Themes.Find(Environment.GetEnvironmentVariable("GLASSDESK_PREVIEW_LOOK") ?? "");
            string ws = Environment.GetEnvironmentVariable("GLASSDESK_PREVIEW_SIZES");   // e.g. weather:small,calendar:medium
            if (!string.IsNullOrEmpty(ws)) foreach (string part in ws.Split(',')) { var kv = part.Split(':'); if (kv.Length == 2) Settings.WidgetSizes[kv[0]] = kv[1]; }
            string zs = Environment.GetEnvironmentVariable("GLASSDESK_PREVIEW_ZOOM");   // e.g. clock:150,todo:70
            if (!string.IsNullOrEmpty(zs)) foreach (string part in zs.Split(',')) { var kv = part.Split(':'); if (kv.Length == 2) Settings.WidgetZoom[kv[0]] = int.Parse(kv[1]); }
            if (look != null) { Settings.Look = look.Id; Settings.Accent = look.Accent; Settings.Radius = look.Radius; Settings.Opacity = look.Tint; }
            Theme = Theme.From(Settings, DpiScale);
            FixedNow = new DateTime(2026, 10, 22, 9, 41, 0);
            { int ph; if (int.TryParse(Environment.GetEnvironmentVariable("GLASSDESK_PREVIEW_HOUR"), out ph)) FixedNow = new DateTime(2026, 10, 22, ph, 41, 0); }
            PreviewData.FakeStats(Stats);
            string demoDesk = Path.Combine(Path.GetTempPath(), "Desktop");
            Settings.CustomFences.Add("cust.demo");
            Settings.Titles["cust.demo"] = "School";
            foreach (string n in new[] { "Report final.docx", "Notes.txt", "School", "Budget 2026.xlsx" })
                Settings.Pins[Path.Combine(demoDesk, n)] = "cust.demo";
            Settings.Rules.Add(new[] { "*.pdf", "cust.demo" });
            Settings.Sort["cat.images"] = "date";
            Settings.FenceColor["cust.demo"] = "22BE82";
            Settings.FenceIcons["cat.folders"] = "large";
            Settings.CountdownTitle = "Summer trip"; Settings.CountdownDate = "2026-11-29";
            Settings.ShowWeather = Environment.GetEnvironmentVariable("GLASSDESK_PREVIEW_WEATHER") == "1"; Settings.ShowPhotos = false;
            if (Environment.GetEnvironmentVariable("GLASSDESK_PREVIEW_MAC") == "1") foreach (var wid in AllWidgetIds()) Settings.WidgetStyles[wid] = "mac";
            Settings.LiquidKind = Environment.GetEnvironmentVariable("GLASSDESK_PREVIEW_LIQUID") ?? Settings.LiquidKind;
            string cp = Environment.GetEnvironmentVariable("GLASSDESK_PREVIEW_CLOCKPHOTOS");
            if (!string.IsNullOrEmpty(cp)) { Settings.ClockPhotos = cp; Settings.ClockStyle = "mine"; }
            string rl = Environment.GetEnvironmentVariable("GLASSDESK_PREVIEW_ROLL");
            if (!string.IsNullOrEmpty(rl)) foreach (var id in rl.Split(',')) Settings.Collapsed.Add("w:" + id);
            Settings.ShowPhotos = true;
            Settings.ShowGame = Environment.GetEnvironmentVariable("GLASSDESK_PREVIEW_GAME") != "0";
            Settings.TodoText = "[ ] Science project slides\n[ ] Return library books\n[x] Pay phone bill\n[ ] Back up photos\n[x] Install GlassDesk 1.3";
            string grp = Environment.GetEnvironmentVariable("GLASSDESK_PREVIEW_GROUP");   // e.g. music,quote
            if (!string.IsNullOrEmpty(grp)) Settings.Groups.Add(new List<string>(grp.Split(',')));
            CreateWidgets();
            weather.SetSample(); clip.SetSample(); calendar.SetSample(); github.SetSample(); network.SetSample(); focus.SetSample(); music.SetSample(); quick.SetSample(); game.SetSample();
            Rebuild();
            string sample = Environment.GetEnvironmentVariable("GLASSDESK_SAMPLE_PHOTO");
            if (!string.IsNullOrEmpty(sample) && File.Exists(sample)) photos.SetSampleFile(sample);
        }
    }

    internal static class PreviewData
    {
        public static void Fill(List<DesktopItem> all)
        {
            all.Add(DesktopItem.RecycleBin());
            Action<string, string[], bool> add = (cat, names, dir) => { foreach (var n in names) all.Add(new DesktopItem(Path.Combine(Path.Combine(Path.GetTempPath(), "Desktop"), n), dir)); };
            add("apps", new[] { "Chrome.lnk", "Spotify.lnk", "Visual Studio Code.lnk", "Steam.lnk", "Roblox Studio.lnk", "Discord.lnk", "Blender.lnk", "OBS Studio.lnk" }, false);
            add("folders", new[] { "Projects", "School", "Screenshots", "Game assets" }, true);
            add("docs", new[] { "Budget 2026.xlsx", "Notes.txt", "Report final.docx", "Invoice-1042.pdf", "Ideas.md" }, false);
            add("images", new[] { "wallpaper.jpg", "logo.png", "sketch.png", "icon.png", "screenshot-1.png", "photo-0912.heic", "banner.webp" }, false);
            add("media", new[] { "podcast.mp3", "clip.mp4" }, false);
            add("archives", new[] { "backup.zip", "assets.7z" }, false);
        }

        public static List<DesktopItem> Apps()
        {
            var l = new List<DesktopItem>();
            foreach (var n in new[] { "Calculator", "Firefox", "GIMP", "Microsoft Edge", "Notepad", "Paint", "Photos", "Terminal", "VLC media player", "Word", "Excel", "PowerPoint", "Zoom", "WhatsApp", "Minecraft Launcher", "Epic Games Launcher" })
                l.Add(new DesktopItem(Path.Combine(Path.GetTempPath(), "StartMenu", n + ".lnk"), false));
            return l;
        }

        public static void FakeStats(SysStats s)
        {
            for (int i = 0; i < s.CpuHistory.Length; i++)
                s.CpuHistory[i] = (float)(0.16 + 0.09 * Math.Sin(i * 0.55) + 0.06 * Math.Sin(i * 1.7 + 1) + (i > 28 && i < 33 ? 0.18 : 0));
            s.Cpu = s.CpuHistory[s.CpuHistory.Length - 1];
            s.RamTotal = 16UL * 1073741824; s.RamUsed = (ulong)(9.4 * 1073741824);
            s.DiskTotal = 476L * 1073741824; s.DiskFree = 212L * 1073741824; s.DiskName = "C:"; s.Drives = new List<Tuple<string, long, long>> { Tuple.Create("C:", s.DiskTotal, s.DiskFree), Tuple.Create("D: Games", 1863L * 1073741824, 640L * 1073741824), Tuple.Create("E: USB", 58L * 1073741824, 41L * 1073741824) };
            s.Battery = 82; s.Charging = true;
        }
    }
}
