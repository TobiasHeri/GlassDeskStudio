// GlassDesk - entry point
using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("GlassDesk Studio")]
[assembly: System.Reflection.AssemblyCompany("GlassDesk Studio")]
[assembly: System.Reflection.AssemblyCopyright("Copyright (c) 2026 Stapc-svg")]
[assembly: System.Reflection.AssemblyProduct("GlassDesk Studio")]
[assembly: System.Reflection.AssemblyDescription("Glass desktop organizer with widgets")]
[assembly: System.Reflection.AssemblyVersion("1.9.14.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.9.14.0")]

namespace GlassDesk
{
    internal static class Program
    {
        internal static bool RestartStudio, ResetOnExit;
        internal static bool ManualRecovery(string[] args) { return Array.IndexOf(args,"--safe")>=0; }
        [STAThread]
        static int Main(string[] args)
        {
            CompileAhead(args.Length > 0 && args[0].StartsWith("--w") ? args[0].Substring(2) : "main");
            if (args.Length >= 2 && args[0] == "--preview") return Preview(args[1], args.Length > 2 && args[2] == "light");
            if (args.Length >= 2 && args[0] == "--preview-forms") return PreviewForms(args[1], args.Length > 2 && args[2] == "light");
            if (args.Length >= 2 && args[0] == "--preview-settings") return PreviewSettings(args[1], args.Length > 2 && args[2] == "light");
            if (args.Length >= 2 && args[0] == "--preview-dock") return PreviewDock(args[1], args.Length > 2 && args[2] == "light");

            if ((args.Length == 3 || args.Length == 5) && args[0] == "--wallpaper") return RainController.Run(args);
            if (args.Length == 4 && args[0] == "--watch") return ShellRecovery.Watch(args);
            if (args.Length==1 && args[0]=="--configure-login") {
                try {
                    if (!Settings.Load().StartWithWindows) return 3;
                    return StudioLogin.Set(true) ? 0 : 2;
                } catch(Exception ex) { Log(ex); return 1; }
            }
            string instance = ShellRecovery.Instance;
            if (Array.IndexOf(args, "--exit") >= 0) return AskRunningToExit(instance);
            if (Array.IndexOf(args, "--uninstall") >= 0) {
                int result = AskRunningToExit(instance);
                if (result != 0) return result;
                App.Safe("Windows wallpaper", Poster.Restore);
                StudioLogin.Set(false);
                return 0;
            }
            using (var mutex = new Mutex(false, instance))
            using (var settingsSignal = new EventWaitHandle(false, EventResetMode.AutoReset, instance + ".Settings"))
            using (var exitSignal = new EventWaitHandle(false, EventResetMode.AutoReset, instance + ".Exit")) {
                bool owns;
                try { owns = mutex.WaitOne(0); } catch (AbandonedMutexException) { owns = true; }
                if (!owns) { if (Array.IndexOf(args, "--startup") < 0) RequestSettings(settingsSignal); return 0; }
                string marker = Path.Combine(StudioStorage.Root, "session.open");
                try {
                    bool login = Array.IndexOf(args, "--startup") >= 0;
                    StudioStorage.Step("entry");
                    if (login) App.Safe("early wallpaper", App.StartEarly);   // first of all: it takes longest and needs nothing else
                    ShellRecovery.Restore();
                    if (Array.IndexOf(args, "--recover") >= 0) return 0;
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                    AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e) {
                        StudioStorage.Crash(e.ExceptionObject as Exception);
                    };
                    if (File.Exists(marker)) App.Safe("interrupted session report",delegate {
                        string prior = new FileInfo(marker).Length<=128 ? File.ReadAllText(marker) : "unknown";
                        string report = Path.Combine(StudioStorage.Root, "Crashes", "last-interrupted-session.txt");
                        StudioStorage.Replace(report, "GlassDesk Studio " + App.Version + "\r\nPrevious session started: " + prior +
                            "\r\nNo clean shutdown was recorded. No managed stack trace is available.\r\n", false);
                    });
                    if (ManualRecovery(args)) {
                        using (var recovery = new RecoveryForm()) {
                            var handle = recovery.Handle;
                            var stopRecovery = Register(exitSignal, recovery, recovery.Close);
                            try { if (recovery.ShowDialog() != DialogResult.OK) return 0; }
                            finally { stopRecovery.Unregister(null); }
                        }
                    }
                    if (FirstRun.Needed(Settings.FilePath) && Array.IndexOf(args,"--startup")<0) {
                        using (var wizard=new FirstRun()) {
                            var stopWizard=Register(exitSignal,wizard,wizard.Close);
                            try { if (wizard.ShowDialog()!=DialogResult.OK) return 0; }
                            finally { stopWizard.Unregister(null); }
                        }
                    }
                    // Waiting for the disk here would hold up the whole start; it only has to be there before we leave.
                    var marked = System.Threading.Tasks.Task.Run(delegate { App.Safe("session marker", delegate { StudioStorage.Replace(marker, DateTime.UtcNow.ToString("o"), false); }); });
                    Microsoft.Win32.SessionEndedEventHandler ended=delegate {
                        App.Safe("session ending",delegate { marked.Wait(2000); File.Delete(marker); });
                    };
                    Microsoft.Win32.SystemEvents.SessionEnded+=ended;
                    StudioStorage.Log("Session started " + App.Version);
                    using (var app = new App(false))
                    using (var invoker = new Control()) {
                        invoker.CreateControl(); app.Start(login);
                        var show = Register(settingsSignal, invoker, app.ShowSettings);
                        var stop = Register(exitSignal, invoker, app.Exit);
                        if (args.Length==0 || Array.IndexOf(args,"--settings")>=0) invoker.BeginInvoke(new Action(app.ShowSettings));
                        try { Application.Run(app); }
                        finally { show.Unregister(null); stop.Unregister(null); }
                    }
                    Microsoft.Win32.SystemEvents.SessionEnded-=ended;
                    ShellRecovery.Restore();
                    marked.Wait();
                    File.Delete(marker);
                    StudioStorage.Log("Session closed");
                    if(ResetOnExit) {
                        StudioLogin.Set(false);
                        StudioStorage.ArchiveSettings();
                        RestartStudio=true;
                    }
                    return 0;
                } catch (Exception ex) {
                    StudioStorage.Crash(ex);
                    try { ShellRecovery.Restore(); } catch (Exception failure) { Log(failure); }
                    MessageBox.Show("GlassDesk Studio\n\n" + ex.Message + "\n\n" + StudioStorage.Root, "GlassDesk Studio", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return 1;
                } finally {
                    try { ShellRecovery.Restore(); } catch (Exception ex) { Log(ex); }
                    mutex.ReleaseMutex();
                    if(RestartStudio) {
                        try { System.Diagnostics.Process.Start(Application.ExecutablePath); }
                        catch(Exception ex) { Log(ex); MessageBox.Show("Please reopen GlassDesk Studio."); }
                    }
                }
            }
        }
        // Windows remembers which code each kind of process needed and compiles it on the spare cores next time.
        static void CompileAhead(string kind)
        {
            try {
                string dir = Path.Combine(StudioStorage.Root, "Cache");
                Directory.CreateDirectory(dir);
                System.Runtime.ProfileOptimization.SetProfileRoot(dir);
                System.Runtime.ProfileOptimization.StartProfile(kind + "-" + App.Version + ".profile");
            } catch (Exception ex) { Log(ex); }
        }
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool AllowSetForegroundWindow(uint pid);
        static void RequestSettings(EventWaitHandle signal)
        {
            // The second instance was launched by the user. Pass activation to
            // the matching local binary before notifying its UI thread.
            foreach (var title in new[]{"GlassDesk Studio","GlassDesk Dock","GlassDesk Menu bar"}) {
                var window = Native.FindWindow(null,title);
                if (window == IntPtr.Zero || !String.Equals(DockNative.ExeOf(window),Application.ExecutablePath,StringComparison.OrdinalIgnoreCase)) continue;
                uint pid=DockNative.ProcessId(window);
                if (pid!=0) AllowSetForegroundWindow(pid);
                break;
            }
            signal.Set();
        }

        static RegisteredWaitHandle Register(WaitHandle signal, Control invoker, Action action)
        {
            return ThreadPool.RegisterWaitForSingleObject(signal, delegate {
                try { if (!invoker.IsDisposed) invoker.BeginInvoke(action); }
                catch (InvalidOperationException ex) { if (!invoker.IsDisposed) Log(ex); }
            }, null, Timeout.Infinite, false);
        }
        static int AskRunningToExit(string instance)
        {
            using (var mutex = new Mutex(false, instance)) {
                EventWaitHandle ev;
                if (EventWaitHandle.TryOpenExisting(instance + ".Exit", out ev)) using (ev) ev.Set();
                try { if (!mutex.WaitOne(8000)) return 3; } catch (AbandonedMutexException) { }
                try { ShellRecovery.Restore(); } finally { mutex.ReleaseMutex(); }
            }
            return 0;
        }
        internal static void Log(Exception ex) { if (ex != null) StudioStorage.Log(ex.ToString()); }

        // Renders every panel to PNG files (used to make the screenshots in the guide).
        static int Preview(string dir, bool light)
        {
            Directory.CreateDirectory(dir);
            var app = new App(true);
            app.StartPreview(!light);
            var sb = new StringBuilder();
            foreach (var w in app.Windows)
            {
                if (!w.Wanted) continue;
                using (var bmp = w.RenderBitmap()) bmp.Save(Path.Combine(dir, w.Id + ".png"), ImageFormat.Png);
                sb.AppendLine(w.Id + " " + w.Left + " " + w.Top + " " + w.Width + " " + w.Height);
            }
            File.WriteAllText(Path.Combine(dir, "layout.txt"), sb.ToString());
            using (var logo = App.LogoBitmap(256, app.Theme.Accent)) logo.Save(Path.Combine(dir, "logo.png"), ImageFormat.Png);
            return 0;
        }

        static int PreviewForms(string dir, bool light)
        {
            Directory.CreateDirectory(dir);
            var app = new App(true);
            app.StartPreview(!light);
            var l = app.MakeLauncher(); l.Location = new System.Drawing.Point(610, 230);
            using (var b = l.Render()) b.Save(Path.Combine(dir, "launcher.png"), ImageFormat.Png);
            l.SetQuery("o");
            using (var b = l.Render()) b.Save(Path.Combine(dir, "launcher-search.png"), ImageFormat.Png);
            l.SetQuery("12*(3+4)");
            using (var b = l.Render()) b.Save(Path.Combine(dir, "launcher-calc.png"), ImageFormat.Png);
            l.SetQuery("ocea");
            using (var b = l.Render()) b.Save(Path.Combine(dir, "launcher-theme.png"), ImageFormat.Png);
            l.SetQuery(""); l.SetFilter(3); using (var b = l.Render()) b.Save(Path.Combine(dir, "launcher-widgets.png"), ImageFormat.Png);
            var o = app.MakeOrganize(); o.Location = new System.Drawing.Point(500, 220);
            using (var b = o.Render()) b.Save(Path.Combine(dir, "organize.png"), ImageFormat.Png);
            var w = new WelcomeForm(app); w.Location = new System.Drawing.Point(640, 290);
            using (var b = w.Render()) b.Save(Path.Combine(dir, "welcome.png"), ImageFormat.Png);
            {
                var from = new Version(2, 0, 0);
                var wn = new WelcomeForm(app, string.Format(Lang.L("GlassDesk {0} is here"), App.Version), string.Format(Lang.L("What's new since version {0}, the one you had."), WhatsNew.Short(from)), WhatsNew.Since(from, App.VersionNumber), Lang.L("Got it"));
                using (var b = wn.Render()) b.Save(Path.Combine(dir, "whatsnew.png"), ImageFormat.Png);
                var from2 = new Version(2, 1, 1);
                var wn2 = new WelcomeForm(app, string.Format(Lang.L("GlassDesk {0} is here"), App.Version), string.Format(Lang.L("What's new since version {0}, the one you had."), WhatsNew.Short(from2)), WhatsNew.Since(from2, App.VersionNumber), Lang.L("Got it"));
                using (var b = wn2.Render()) b.Save(Path.Combine(dir, "whatsnew-from-2.1.1.png"), ImageFormat.Png);
            }
            {
                var items = new List<CleanItem>();
                Func<string, string, string, int, long, CleanItem> it = (n, rule, target, days, size) => new CleanItem { Path = Path.Combine(Path.GetTempPath(), n), Rule = rule, Target = target, When = DateTime.Now.AddDays(-days), Size = size };
                items.Add(it("Screenshot 2026-09-02 181455.png", "shots", "x", 85, 412000)); items.Add(it("Screenshot 2026-10-11 092210.png", "shots", "x", 46, 1210000));
                items.Add(it("Screenshot 2026-10-28 204512.png", "shots", "x", 29, 880000)); items.Add(it("Capture.PNG", "shots", "x", 21, 230000));
                items.Add(it("SteamSetup.exe", "installers", "x", 120, 2400000)); items.Add(it("ChromeSetup.exe", "installers", "x", 64, 1350000)); items.Add(it("python-3.13.0-amd64.exe", "installers", "x", 40, 27300000)); items.Add(it("GlassDesk-Setup-2.0.0.msi", "installers", "x", 16, 814000));
                items.Add(it("old notes.txt", "desktop", "x", 140, 4000)); items.Add(it("Report draft v1.docx", "desktop", "x", 95, 61000));
                items.Add(it("ubuntu-26.04-desktop-amd64.iso", "big", null, 62, 6482409472));
                var c = new CleanupForm(app, items);
                using (var b = c.Render()) b.Save(Path.Combine(dir, "cleanup.png"), ImageFormat.Png);
            }
            return 0;
        }

        /// <summary>Pictures of the dock for the guide: GLASSDESK_PREVIEW_DOCK=look,edge,hoverIndex,extra</summary>
        static int PreviewDock(string dir, bool light)
        {
            Directory.CreateDirectory(dir);
            var app = new App(true);
            app.StartPreview(!light);
            string[] o = (Environment.GetEnvironmentVariable("GLASSDESK_PREVIEW_DOCK") ?? "auto,bottom,4,").Split(',');
            var S = app.Settings;
            S.DockLook = o[0]; S.DockEdge = o[1];
            if (o.Length > 4 && o[4].Length > 0) S.DockEffect = o[4];
            if (o.Length > 5 && o[5].Length > 0) { S.DockIconStyle = o[5]; if (o.Length > 6) S.DockIconTint = o[6]; }
            var dock = new DockWindow(app);
            string extra = o.Length > 3 ? o[3] : "";
            if (extra.Contains("fence")) dock.Items.Insert(dock.Items.Count - 2, new DockItem { Kind = DockKind.Fence, Path = "cust.demo", Name = "School" });
            if (extra.Contains("widgets"))
            {
                dock.Items.RemoveAll(x => x.Kind == DockKind.Widget);
                int at = dock.Items.FindIndex(x => x.Kind == DockKind.Folder);
                foreach (var w in new[] { "clock", "date", "weather", "system", "network", "battery", "timer", "media" }) dock.Items.Insert(at++, new DockItem { Kind = DockKind.Widget, Path = w, Name = w });
            }
            if (extra.Contains("group"))
            {
                var a = dock.Items.Find(x => x.Name == "Games"); var b = dock.Items.Find(x => x.Name == "Chat");
                if (a != null && b != null) { int i = dock.Items.IndexOf(a); dock.Items.Remove(a); dock.Items.Remove(b); dock.Items.Insert(i, new DockItem { Kind = DockKind.Group, Name = "Play", Members = new List<DockItem> { a, b, new DockItem { Kind = DockKind.App, Path = "Music.lnk", Name = "Music" } } }); }
            }
            if (extra.Contains("lite")) dock.Lite = true;
            { string bl = Environment.GetEnvironmentVariable("GLASSDESK_PREVIEW_BARLOOK"); if (!string.IsNullOrEmpty(bl)) S.MenuBarLook = bl; }
            { string il = Environment.GetEnvironmentVariable("GLASSDESK_PREVIEW_ISLAND"); if (!string.IsNullOrEmpty(il)) S.MenuBarIsland = il; }
            if (extra.Contains("sizes")) { S.DockStartSize = 70; S.DockWidgetSize = 75; S.DockAppSize = 100; dock.Relayout(); }
            float hoverF = -1; float.TryParse(o.Length > 2 ? o[2] : "-1", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out hoverF);
            int hover = hoverF < 0 ? -1 : (int)Math.Floor(hoverF);
            dock.Sample(-1);
            int mainAt = -1;
            if (hover >= 0 && hover < dock.Shown.Count)
            {
                // a position between two icons (for smooth pictures of the mouse gliding along the dock)
                Func<int, float> center = i => { var b = dock.Shown[Math.Min(dock.Shown.Count - 1, i)].Box; return o[1] == "bottom" ? b.X + b.Width / 2 : b.Y + b.Height / 2; };
                float fr = hoverF - hover;
                mainAt = (int)(center(hover) + (center(hover + 1) - center(hover)) * fr);
            }
            dock.Sample(mainAt);
            using (var bmp = dock.RenderBitmap()) bmp.Save(Path.Combine(dir, "dock.png"), ImageFormat.Png);
            var sb = new StringBuilder();
            sb.AppendLine("dock " + dock.Left + " " + dock.Top + " " + dock.Width + " " + dock.Height);
            if (extra.Contains("preview") && hover >= 0)
            {
                var it = dock.Shown[hover];
                var pf = new DockPreviewForm(app, dock, it);
                pf.Place(new System.Drawing.Rectangle((int)(dock.Left + it.Box.X), (int)(dock.Top + it.Box.Y), (int)it.Box.Width, (int)it.Box.Height), o[1]);
                using (var b = pf.Render()) b.Save(Path.Combine(dir, "popup.png"), ImageFormat.Png);
                sb.AppendLine("popup " + pf.Left + " " + pf.Top + " " + pf.Width + " " + pf.Height);
            }
            if (extra.Contains("stack"))
            {
                string wantW = extra.Contains("stackweather") ? "weather" : extra.Contains("stackmedia") ? "media" : extra.Contains("stackclock") ? "clock" : extra.Contains("stacksystem") ? "system" : null;
                var it = wantW != null ? dock.Shown.Find(x => x.Kind == DockKind.Widget && x.Path == wantW) : dock.Shown.Find(x => x.Kind == (extra.Contains("stackgroup") ? DockKind.Group : extra.Contains("stackfolder") ? DockKind.Folder : DockKind.Fence));
                if (it != null)
                {
                    var sf = new DockStackForm(app, dock, it);
                    sf.Place(new System.Drawing.Rectangle((int)(dock.Left + it.Box.X), (int)(dock.Top + it.Box.Y), (int)it.Box.Width, (int)it.Box.Height), o[1]);
                    using (var b = sf.Render()) b.Save(Path.Combine(dir, "popup.png"), ImageFormat.Png);
                    sb.AppendLine("popup " + sf.Left + " " + sf.Top + " " + sf.Width + " " + sf.Height);
                }
            }
            if (extra.Contains("ask"))
            {
                var af = new DockAskForm(app, delegate { });
                using (var b = af.Render()) b.Save(Path.Combine(dir, "popup.png"), ImageFormat.Png);
                sb.AppendLine("popup " + af.Left + " " + af.Top + " " + af.Width + " " + af.Height);
            }
            if (extra.Contains("good"))
            {
                var gf = new GoodToKnowForm(app); gf.Location = new System.Drawing.Point((1920 - gf.Width) / 2, 120); gf.CreateControl();
                using (var b = gf.Render()) b.Save(Path.Combine(dir, "good.png"), ImageFormat.Png);
                sb.AppendLine("good " + gf.Left + " " + gf.Top + " " + gf.Width + " " + gf.Height);
            }
            if (extra.Contains("spot"))
            {
                app.Dock = dock; var sp = new SpotlightForm(app); sp.CreateControl();
                sp.Open(); sp.SampleQuery(Environment.GetEnvironmentVariable("GLASSDESK_PREVIEW_QUERY") ?? "s", "");
                using (var b = sp.Render()) b.Save(Path.Combine(dir, "spot.png"), ImageFormat.Png);
                sb.AppendLine("spot " + sp.Left + " " + sp.Top + " " + sp.Width + " " + sp.Height);
            }
            if (extra.Contains("bar"))
            {
                var mb = new MenuBar(app); mb.CreateControl(); mb.Bounds = new System.Drawing.Rectangle(0, 0, 1920, (int)(30 * app.DpiScale));
                using (var b = mb.Render()) b.Save(Path.Combine(dir, "bar.png"), ImageFormat.Png);
                sb.AppendLine("bar 0 0 1920 " + mb.Height);
            }
            File.WriteAllText(Path.Combine(dir, "layout.txt"), sb.ToString());
            return 0;
        }

        static int PreviewSettings(string dir, bool light)
        {
            Directory.CreateDirectory(dir);
            Application.EnableVisualStyles();
            var app = new App(true);
            app.StartPreview(!light);
            app.Dock = new DockWindow(app);
            var f = new SettingsForm(app, 0);
            f.StartPosition = FormStartPosition.Manual; f.Location = new System.Drawing.Point(0, 0);
            f.Show();
            string tall = Environment.GetEnvironmentVariable("GLASSDESK_PREVIEW_HEIGHT");
            if (tall != null) f.Height = int.Parse(tall);
            for (int i = 0; i < 7; i++)
            {
                f.ShowPage(i);
                var until = DateTime.Now.AddMilliseconds(700);
                while (DateTime.Now < until) { Application.DoEvents(); Thread.Sleep(20); }
                var psi = new System.Diagnostics.ProcessStartInfo("import", "-window root -crop " + f.Width + "x" + f.Height + "+" + f.Left + "+" + f.Top + " " + Path.Combine(dir, "settings" + i + ".png")) { UseShellExecute = false };
                using (var pr = System.Diagnostics.Process.Start(psi)) pr.WaitForExit();
            }
            return 0;
        }
    }
}
