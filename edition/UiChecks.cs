using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using GlassDesk;

internal static class UiChecks
{
    static readonly List<string> checks = new List<string>();
    static IEnumerable<Control> Descendants(Control root) {
        foreach (Control control in root.Controls) {
            yield return control;
            foreach (Control child in Descendants(control)) yield return child;
        }
    }
    static void Check(string name,bool value) { if (!value) throw new Exception(name); checks.Add("PASS " + name); File.AppendAllText(Path.Combine(StudioStorage.Root,"steps.txt"),DateTime.UtcNow.ToString("T")+" "+name+Environment.NewLine); }
    static bool Until(Func<bool> predicate, int milliseconds)
    {
        var timer = System.Diagnostics.Stopwatch.StartNew();
        do {
            Application.DoEvents();
            if (predicate()) return true;
            System.Threading.Thread.Sleep(25);
        } while(timer.ElapsedMilliseconds< milliseconds);
        return false;
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool PostMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
    static void Wheel(Control target) {
        if(!PostMessage(target.Handle,0x020A,new IntPtr(-120 << 16),IntPtr.Zero))
            throw new Exception("Posting wheel event failed");
        Application.DoEvents();
    }
    static int Fixture()
    {
        var targets=MonitorTarget.Inventory();
        var first=targets[0].Bounds;
        var last=targets[targets.Count-1].Bounds;
        using(var max=new Form {Text="Studio QA maximized", StartPosition=FormStartPosition.Manual, Bounds=new Rectangle(first.X+80,first.Y+80,400,300)})
        using(var full=new Form {Text="Studio QA borderless", StartPosition=FormStartPosition.Manual, FormBorderStyle=FormBorderStyle.None, Bounds=last}) {
            max.Show(); max.WindowState=FormWindowState.Maximized;
            full.Show(); full.Bounds=last;
            for(int i=0;i<40;i++) using(var transient=new Form {Text="Studio QA transient"}) {transient.Show(); transient.Close();}
            StudioStorage.Replace(Path.Combine(StudioStorage.Root,"fixture.ready"),max.Handle.ToInt64()+"|"+full.Handle.ToInt64(),false);
            Application.Run(max);
        }
        return 0;
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr w, IntPtr l);

    static int LaunchFixture() {
        var r=Screen.PrimaryScreen.WorkingArea;
        using(var f=new Form { Text="Studio QA launch",StartPosition=FormStartPosition.Manual,
            Bounds=new Rectangle(r.Left+40,r.Top+40,490,320) }) {
            var limit=new Timer {Interval=9500};
            limit.Tick+=delegate {f.Close();};
            limit.Start();
            Application.Run(f);
            limit.Dispose();
        }
        return 0;
    }

    static void CheckPlacement(App app,List<MonitorTarget> targets) {
        if(targets.Count<2) return;
        string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"LaunchFixture.exe");
        File.Copy(Application.ExecutablePath,path);
        var screen=Screen.FromPoint(targets.Last().Bounds.Location);
        var old=Screen.PrimaryScreen.Bounds;
        IntPtr h=IntPtr.Zero;
        try {
            StartLaunch.Open(new StartEntry("QA",path,"app"),screen);
            Check("Shell launch fixture created",Until(()=> (h=Native.FindWindow(null,"Studio QA launch"))!=IntPtr.Zero,4000));
            Check("New application follows search display",Until(()=>Screen.FromHandle(h).Bounds==screen.Bounds,3000));
            Check("Launched window fits work area",screen.WorkingArea.Contains(DockNative.Bounds(h)));
            DockNative.ShowWindow(h,3);
            Check("Launch fixture maximized",Until(()=>DockNative.IsZoomed(h),1500));
            StartLaunch.Place(h,Screen.PrimaryScreen);
            bool moved=Until(()=>DockNative.MaximizedOnScreen(h,old),2000);
            Check("Maximized window retains state after transfer "+DockNative.Bounds(h)+" zoomed="+DockNative.IsZoomed(h)+" target="+old,moved);
            DockNative.ShowWindow(h,9);
            Check("Restore retains launch screen",Until(()=>!DockNative.IsZoomed(h) && Screen.FromHandle(h).Bounds==old,1500));
            var dock=app.DockFor(targets.Last().Key);
            var entry=DockItem.App(path);
            entry.Windows.Add(h);
            dock.ActivateHere(entry);
            Check("Running app follows external dock",Until(()=>Screen.FromHandle(h).Bounds==screen.Bounds,2000));
            DockNative.Minimize(h);
            Check("Minimize before dock transfer",Until(()=>DockNative.IsIconic(h),1500));
            app.DockFor(targets[0].Key).ActivateHere(h);
            Check("Dock restores minimized app locally",Until(()=>!DockNative.IsIconic(h) && Screen.FromHandle(h).Bounds==old,2000));
            DockNative.CloseWindow(h);
            Check("First fixture closed",Until(()=>!DockNative.IsWindow(h),2000));
            h=IntPtr.Zero;
            dock.Launch(DockItem.App(path),null);
            Check("New app follows external dock",Until(()=>(h=Native.FindWindow(null,"Studio QA launch"))!=IntPtr.Zero &&
                Screen.FromHandle(h).Bounds==screen.Bounds,4500));
            DockNative.CloseWindow(h);
            Check("Dock fixture closed",Until(()=>!DockNative.IsWindow(h),2000));
            h=IntPtr.Zero;
            string link=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Document test.lnk");
            dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            dynamic shortcut=shell.CreateShortcut(link);
            shortcut.TargetPath=path;
            shortcut.Save();
            StartLaunch.Open(new StartEntry("Document test.lnk",link,"file"),screen);
            Check("File result follows search display",Until(()=>(h=Native.FindWindow(null,"Studio QA launch"))!=IntPtr.Zero &&
                Screen.FromHandle(h).Bounds==screen.Bounds,4500));
        } finally {
            StartLaunch.Cancel();
            if(h!=IntPtr.Zero) DockNative.CloseWindow(h);
        }
    }

    static void CheckWindows(App app, List<MonitorTarget> targets)
    {
        string ready=Path.Combine(StudioStorage.Root,"fixture.ready");
        string fixtureExe=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"WindowFixture.exe");
        File.Copy(Application.ExecutablePath,fixtureExe);
        using(var worker=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(fixtureExe,"--window-fixture") {UseShellExecute=false,CreateNoWindow=true})) {
            try {
                Check("Window churn fixture completed",Until(()=>File.Exists(ready),8000));
                var handles=File.ReadAllText(ready).Split('|').Select(s=>new IntPtr(long.Parse(s))).ToArray();
                Check("Native maximization belongs to its monitor",DockNative.MaximizedOnScreen(handles[0],targets[0].Bounds));
                if(targets.Count>1) Check("Maximization leaves the other monitor alone",!DockNative.MaximizedOnScreen(handles[0],targets.Last().Bounds));
                Check("Captioned maximized window stays distinct from borderless fullscreen",!DockNative.FullscreenWindow(handles[0]) && DockNative.FullscreenWindow(handles[1]));
                var running=new List<DockItem>();
                Check("Two real windows grouped by application",Until(delegate {
                    running=DockApps.Update(new List<DockItem>(),running,null,new HashSet<string>());
                    return running.Any(item=>handles.All(h=>item.Windows.Contains(h)));
                },2500));
                if(targets.Count>1) {
                    var local=DockApps.Update(new List<DockItem>(),new List<DockItem>(),targets.Last().Bounds,new HashSet<string>());
                    Check("Monitor filter selects only its application window",local.Any(item=>item.Windows.Contains(handles[1])) && !local.Any(item=>item.Windows.Contains(handles[0])));
                }
                var dock=app.Dock;
                Check("Dock shows both fixture windows",Until(()=>dock.Shown.Any(item=>handles.All(item.Windows.Contains)),3000));
                var entry=dock.Shown.First(item=>handles.All(item.Windows.Contains));
                dock.OpenPreview(entry);
                var popup=Application.OpenForms.OfType<DockPreviewForm>().Single();
                var trayEntry=new TrayApps.Entry {Name="Fixture",Key="WindowFixture",Exe=fixtureExe};
                DockNative.CloseWindow(handles[1]);
                Check("One window remains after external close",Until(()=>entry.Windows.Count==1,3000));
                DockNative.Minimize(handles[0]);
                Check("Tray fixture minimized",Until(()=>DockNative.IsIconic(handles[0]),2000));
                TrayApps.Open(trayEntry);
                Check("Tray click restores existing app window",Until(()=>!DockNative.IsIconic(handles[0]),2000));
                File.Copy(fixtureExe,fixtureExe+".next");
                StudioRelease.Swap(fixtureExe,fixtureExe+".next",fixtureExe+".previous");
                Check("Replace live test executable and retain backup",File.Exists(fixtureExe) && File.Exists(fixtureExe+".previous") && !worker.HasExited);
                if (!popup.IsDisposed) dock.ClosePreview();
                dock.OpenPreview(entry);
                popup=Application.OpenForms.OfType<DockPreviewForm>().Single();
                int x=(int)(dock.MonitorScale*230), y=(int)(dock.MonitorScale*53);
                var position=new IntPtr(x | (y << 16));
                SendMessage(popup.Handle,0x0200,IntPtr.Zero,position);
                SendMessage(popup.Handle,0x0202,IntPtr.Zero,position);
                Check("Closing the last window dismisses its preview immediately",popup.IsDisposed);
                Check("Window fixture exits",Until(()=>worker.HasExited,4000));
                Check("Closed windows are removed from dock snapshot",Until(()=>!DockApps.Update(new List<DockItem>(),running,null,new HashSet<string>()).Any(item=>handles.Any(h=>item.Windows.Contains(h))),3000));
            } finally {
                if(!worker.HasExited) {worker.Kill();worker.WaitForExit(4000);}
            }
        }
    }

    [STAThread] static int Main(string[] args) {
        if (!StudioStorage.Portable || !Path.GetFileName(AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\')).StartsWith("Smoke-")) return 2;
        if (args.Length>=3 && args[0]=="--wallpaper") return RainController.Run(args);
        if (args.Length==4 && args[0]=="--watch") return ShellRecovery.Watch(args);
        string report=Path.Combine(StudioStorage.Root,"ui-checks.txt");
        try {
            Application.EnableVisualStyles();
            if(Path.GetFileName(Application.ExecutablePath)=="LaunchFixture.exe") return LaunchFixture();
            if(args.Length==1 && args[0]=="--window-fixture") return Fixture();
            var clock=new RainRenderer.MotionClock();
            var styleTest=new RainStyle();
            styleTest[RainOption.Speed]=20;
            clock.Advance(3601,styleTest);
            double train=clock.Train,wind=clock.Wind,rain=clock.Rain;
            styleTest[RainOption.Speed]=40; styleTest[RainOption.Train]=95;
            styleTest[RainOption.Wind]=90; styleTest[RainOption.Fall]=10;
            clock.Advance(3601,styleTest);
            Check("No position jump after one hour",clock.Motion==3601 && train==clock.Train && wind==clock.Wind && rain==clock.Rain);
            clock.Advance(3601.125,styleTest);
            Check("Speed applies to new frames only",clock.Motion==3601.25);
            var globe=new RainRenderer.Globe();
            globe.Update(true,new Point(100,100),100,100,50,()=>true);
            globe.Update(true,new Point(200,100),100,100,50,()=>true);
            Check("Half turn on drag",globe.Turns==-.5f);
            globe.Update(false,Point.Empty,100,100,50,()=>true);
            globe.Update(true,new Point(100,100),100,100,50,()=>false);
            globe.Update(true,new Point(200,200),100,100,50,()=>true);
            Check("Ignore drag started over application",globe.Turns==-.5f && globe.Tilt==0);
            using(var welcome=new FirstRun()) {
                welcome.Show(); Application.DoEvents();
                var lang=Descendants(welcome).OfType<ComboBox>().Single(c=>c.Items.Contains("English"));
                lang.SelectedIndex=1;
                var advance=Descendants(welcome).OfType<Button>().Single(c=>c.Text=="Next");
                advance.PerformClick(); Application.DoEvents();
                Check("Wizard lists taskbar shortcuts only",Descendants(welcome).OfType<CheckedListBox>().Single(x=>x.Visible).Items.Count==DockItem.TaskbarPins().Count);
                advance.PerformClick(); Application.DoEvents();
                var choices=Descendants(welcome).OfType<CheckedListBox>().Single(x=>x.Visible);
                Check("Wizard desktop starts empty",choices.Items.Count==18 && choices.CheckedItems.Count==0);
                choices.SetItemChecked(1,true);
                advance.PerformClick(); Application.DoEvents();
                Descendants(welcome).OfType<Button>().Single(c=>c.Text=="Back").PerformClick();
                Check("Widget selection survives navigation",choices.GetItemChecked(1) && choices.CheckedItems.Count==1);
                choices.SetItemChecked(1,false);
                advance.PerformClick(); Application.DoEvents();
                Check("Top bar is on by default",Descendants(welcome).OfType<CheckBox>().Single(x=>x.Text=="Show top bar").Checked);
                Check("Wizard display selection",advance.Text=="Start Studio" && Descendants(welcome).OfType<CheckedListBox>().Single(x=>x.Visible).CheckedItems.Count==MonitorTarget.Inventory().Count);
                if(args.Contains("--welcome")) {
                    Check("Clean wizard storage",FirstRun.Needed(Settings.FilePath));
                    advance.PerformClick(); Application.DoEvents();
                    var saved=Settings.Load();
                    Check("Clean desktop saved with top bar",!saved.ShowFences && !saved.HideDesktopIcons && !saved.ShowClock && saved.MenuBarOn);
                    Check("First run saved",!FirstRun.Needed(Settings.FilePath) && saved.Language=="en" && saved.PinsInitialized && saved.DockPinsImported);
                    var links=DockItem.TaskbarPins();
                    Check("No desktop or widget pins",saved.DockItems.First()=="start||Start" && saved.DockItems.Skip(1).All(x=>links.Contains(DockItem.Parse(x).Path)) && saved.DockItems.Count==1+links.Count);
                    File.WriteAllLines(report,checks.ToArray()); return 0;
                }
                welcome.Close();
            }
            var settings=Settings.Load(); settings.Language="en"; settings.DockShow="always"; settings.HideDesktopIcons=false; settings.Save();
            using(var app=new App(false)) {
                app.Start();
                try {
                    app.ShowSettings();
                    var form=Application.OpenForms.OfType<StudioPanel>().Single();
                    form.Hide();
                    form.Location=new Point(-30000,-30000);
                    app.ShowSettings();
                    Check("Recover hidden off-screen Studio",form.Visible && Screen.FromPoint(Cursor.Position).WorkingArea.IntersectsWith(form.Bounds));
                    form.WindowState=FormWindowState.Minimized;
                    app.ShowSettings();
                    Check("Restore single Studio panel",form.WindowState!=FormWindowState.Minimized && Application.OpenForms.OfType<StudioPanel>().Single()==form);
                    var nav=Descendants(form).OfType<ListBox>().Single();
                    if (args.Contains("--taskbar-toggle")) {
                        var bars=TaskbarVisibility.Windows();
                        Check("Private fixture available",bars.Count==3 && bars.Count(Native.IsWindowVisible)==2);
                        var option=Descendants(form).OfType<CheckBox>().Single(c=>c.AccessibleName=="Hide the Windows taskbar completely");
                        option.Checked=true;
                        Check("UI hides all taskbars",Until(()=>bars.All(h=>!Native.IsWindowVisible(h)),3000));
                        // Simulate Explorer raising taskbars while the UI queue is blocked.
                        System.Threading.Thread.Sleep(150);
                        for(int burst=0;burst<3;burst++) {
                            foreach(var bar in bars) DockNative.ShowWindow(bar,8);
                            Check("Transparent during capture",bars.All(TaskbarVisibility.Shielded));
                            Check("Taskbars keep an empty paint region during capture",bars.All(h=>TaskbarVisibility.Masked(h)));
                            System.Threading.Thread.Sleep(120);
                            Check("Taskbar burst handled without UI pump",bars.All(h=>!Native.IsWindowVisible(h)));
                        }
                        option.Checked=false;
                        Check("Transparency cleared",bars.All(h=>!TaskbarVisibility.Shielded(h)));
                        Check("Original paint regions restored",bars.All(h=>!TaskbarVisibility.Masked(h)));
                        Check("UI restores taskbar visibility",Until(()=>bars.Count(Native.IsWindowVisible)==2,3000));
                        return 0;
                    }
                    var search=Descendants(form).OfType<TextBox>().First(t=>t.AccessibleName=="Search");
                    Check("15 settings categories",nav.Items.Count==15);
                    app.Settings.Language="de"; form.Rebuild(); Application.DoEvents();
                    Check("German overview exposes the taskbar switch",Descendants(form).OfType<CheckBox>()
                        .Any(c=>c.AccessibleName=="Windows-Taskleiste vollständig ausblenden"));
                    using(var image=new Bitmap(form.Width,form.Height)) {
                        form.DrawToBitmap(image,new Rectangle(0,0,form.Width,form.Height));
                        image.Save(Path.Combine(StudioStorage.Root,"uebersicht.png"));
                    }
                    app.Settings.Language="en"; form.Rebuild();
                    var shortcut=Descendants(form).OfType<Button>().Single(b=>b.Text=="Monitors\nPosition and size");
                    shortcut.PerformClick();
                    Check("Overview opens monitor positioning",nav.SelectedIndex==5);
                    Check("Advanced monitor options start collapsed",!Descendants(form).Any(c=>c.AccessibleName=="Reveal delay"));
                    var screens=MonitorTarget.Inventory();
                    var signal=typeof(App).GetMethod("OnDisplayChanged",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                    var existingDock=app.Dock;
                    for(int n=0;n<3;n++) {
                        signal.Invoke(app,new object[]{app,EventArgs.Empty});
                        Until(()=>false,150);
                    }
                    Check("Coalesce display burst",app.DisplayPending);
                    Check("Settle without replacing dock",Until(()=>!app.DisplayPending,3000) && existingDock!=null && app.Dock==existingDock);
                    while(screens.Count<3) screens.Add(new MonitorTarget { Key="QA"+screens.Count,Name="Test display",Bounds=new Rectangle(0,0,1920,1080),Scale=1 });
                    if(screens.Count>1) {
                        for(int i=0;i<screens.Count;i++) {
                            var options=app.Settings.Display(screens[i].Key);
                            options.Offset=8+i;
                            options.Icon=30+i;
                            app.Settings.Rain.For(screens[i].Key)[RainOption.Speed]=15+i;
                        }
                        app.Settings.Save();
                        form.Rebuild(screens); Application.DoEvents();
                        var size=Descendants(form).OfType<NumericUpDown>().Single(c=>c.AccessibleName=="Icon size override");
                        var before=size.Value;
                        Wheel(size);
                        Wheel(size.Controls.OfType<TextBox>().First());
                        Check("Wheel preserves numeric field and its editor",size.Value==before);
                        size.Value=57;
                        var copy=Descendants(form).OfType<Button>().Single(c=>c.AccessibleName=="Apply to all: Icon size override");
                        copy.PerformClick(); Application.DoEvents();
                        var stored=Settings.Load();
                        Check("Copy just icon size to connected displays",screens.All(t=>stored.Display(t.Key).Icon==57) &&
                            screens.Select(t=>stored.Display(t.Key).Offset).Distinct().Count()==screens.Count);
                        Descendants(form).OfType<Button>().Single(b=>b.Text=="Undo").PerformClick(); Application.DoEvents();
                        stored=Settings.Load();
                        Check("Undo only the cross-display copy",screens.Count(t=>stored.Display(t.Key).Icon==57)==1);
                    }
                    search.Text="reveal delay";
                    Check("Search finds collapsed options",Descendants(form).Any(c=>c.AccessibleName=="Reveal delay"));
                    search.Clear();
                    for(int i=0;i<nav.Items.Count;i++) {
                        nav.SelectedIndex=i; Application.DoEvents();
                        Check("Settings page "+nav.SelectedItem,Descendants(form).OfType<Button>().Count()>=2);
                    }
                    app.ShowStartSettings();
                    Check("Start page navigation",nav.SelectedIndex==14);
                    // The placeholders that fill up to three displays are for the settings page only: no window can open on them.
                    foreach(var target in screens.Where(t=>!t.Key.StartsWith("QA"))) {
                        var dockStart=app.DockFor(target.Key);
                        if(dockStart!=null) typeof(DockWindow).GetMethod("Click",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic,
                            null,new[]{typeof(DockItem),typeof(Point)},null).Invoke(dockStart,new object[]{DockItem.StartButton(),Point.Empty});
                        else app.ToggleStart(target);
                        Application.DoEvents();
                        var start=Application.OpenForms.OfType<StartPanel>().Single();
                        Check("Glass Start on target",start.Visible && target.Bounds.Contains(start.Bounds));
                        Check("Power page offers four actions",start.PowerOptions().Select(x=>x.Name).Distinct().Count()==4);
                        Check("Power page hides absent updates",StartPanel.UpdateText(StartPanel.UpdateState.None)==null);
                        Check("Power page update states",StartPanel.UpdateText(StartPanel.UpdateState.Available)!=null &&
                            StartPanel.UpdateText(StartPanel.UpdateState.Restart)!=StartPanel.UpdateText(StartPanel.UpdateState.Available));
                        var powerKey=Message.Create(start.Handle,0x100,new IntPtr(80),IntPtr.Zero);
                        typeof(StartPanel).GetMethod("ProcessCmdKey",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
                            .Invoke(start,new object[]{powerKey,Keys.Alt|Keys.P});
                        Application.DoEvents();
                        Check("Power page opens inside the menu",start.PowerOpen && start.Visible);
                        // Enter must do nothing before one of the actions was chosen.
                        foreach(var key in new[]{Keys.Enter,Keys.Escape}) {
                            var press=Message.Create(start.Handle,0x100,new IntPtr((int)key),IntPtr.Zero);
                            if(key==Keys.Escape) {
                                Until(()=>false,700);
                                using(var image=new Bitmap(start.Width,start.Height)) { start.DrawToBitmap(image,start.ClientRectangle); image.Save(Path.Combine(StudioStorage.Root,"start-power.png")); }
                            }
                            typeof(StartPanel).GetMethod("ProcessCmdKey",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(start,new object[]{press,key});
                            Application.DoEvents();
                            Check("Power page after "+key,start.Visible && start.PowerOpen==(key==Keys.Enter));
                        }
                        var query=Descendants(start).OfType<TextBox>().Single();
                        if(target==screens[0]) {
                            Until(()=>false,850);
                            using(var image=new Bitmap(start.Width,start.Height)) {
                                start.DrawToBitmap(image,start.ClientRectangle);
                                image.Save(Path.Combine(StudioStorage.Root,"start.png"));
                            }
                        }
                        if(target==screens[0]) {
                            query.Text="s"; Until(()=>false,900);
                            using(var image=new Bitmap(start.Width,start.Height)) { start.DrawToBitmap(image,start.ClientRectangle); image.Save(Path.Combine(StudioStorage.Root,"start-search.png")); }
                        }
                        query.Text="glassdesk"; query.Text="GlassDesk Studio";
                        Application.DoEvents();
                        if(target==screens[0]) {
                            var enter=Message.Create(start.Handle,0x100,new IntPtr(13),IntPtr.Zero);
                            typeof(StartPanel).GetMethod("ProcessCmdKey",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
                                .Invoke(start,new object[]{enter,Keys.Enter});
                            Check("GlassDesk Studio result opens current settings",form.Visible && !form.IsDisposed);
                        } else app.ToggleStart(target);
                        Check("Close Start while search pending",start.IsDisposed);
                    }
                    nav.SelectedIndex=13;
                    form.Rebuild(screens); Application.DoEvents();
                    var sample=Descendants(form).OfType<Panel>().Single(x=>x.AccessibleName=="GlassWallpaper");
                    Check("Preview panel "+sample.Bounds,sample.Visible && sample.Height>5);
                    Check("Wallpaper preview child",Until(()=>Native.FindWindowEx(sample.Handle,IntPtr.Zero,null,null)!=IntPtr.Zero,6000));
                    var fps=Descendants(form).OfType<TrackBar>().Single(x=>x.AccessibleName=="FPS limit");
                    var pagePanel=Descendants(form).OfType<Panel>().Single(x=>x.AutoScroll && x.VerticalScroll.Visible);
                    pagePanel.AutoScrollPosition=Point.Empty;
                    var beforeFps=fps.Value;
                    var readout=fps.Parent.Controls.OfType<Label>().Single();
                    pagePanel.ScrollControlIntoView(fps);
                    SendMessage(fps.Handle,0x201,(IntPtr)1,(IntPtr)(fps.Width-9));
                    Check("Slider right limit",fps.Value==fps.Maximum && readout.Text==fps.Value.ToString());
                    SendMessage(fps.Handle,0x200,(IntPtr)1,(IntPtr)9);
                    Check("Slider reverse and live value",fps.Value==fps.Minimum && readout.Text==fps.Value.ToString());
                    SendMessage(fps.Handle,0x202,IntPtr.Zero,(IntPtr)9);
                    Check("Slider releases mouse",!fps.Capture);
                    Check("Drag saved on release",Settings.Load().Rain.Displays.Values.Any(v=>v[RainOption.Fps]==fps.Minimum));
                    fps.Value=beforeFps;
                    pagePanel.AutoScrollPosition=Point.Empty;
                    Wheel(fps);
                    Check("Wheel scrolls wallpaper page without changing slider",fps.Value==beforeFps && pagePanel.AutoScrollPosition.Y<0);
                    var dropdown=Descendants(form).OfType<ComboBox>().First(x=>x.Items.Count>1);
                    var previousIndex=dropdown.SelectedIndex;
                    Wheel(dropdown);
                    Check("Wheel preserves dropdown selection",dropdown.SelectedIndex==previousIndex);
                    fps.Value=39; Application.DoEvents();
                    Check("Wallpaper FPS saved",Settings.Load().Rain.Displays.Values.Any(v=>v[RainOption.Fps]==39));
                    if(screens.Count>1) {
                        var copy=Descendants(form).OfType<Button>().Single(c=>c.AccessibleName=="Apply to all: FPS limit");
                        copy.PerformClick(); Application.DoEvents();
                        var stored=Settings.Load();
                        Check("Wallpaper FPS copy preserves other monitor styles",screens.All(t=>stored.Rain.For(t.Key)[RainOption.Fps]==39) &&
                            screens.Select(t=>stored.Rain.For(t.Key)[RainOption.Speed]).Distinct().Count()==screens.Count);
                    }
                    for(int scene=1;scene<RainStyle.Scenes.Length;scene++) {
                        var combo=Descendants(form).OfType<ComboBox>().Single(c=>c.Items.Contains("Matrix Rain") && c.Items.Contains("Clouds 2"));
                        combo.SelectedIndex=scene;
                        typeof(ComboBox).GetMethod("OnSelectionChangeCommitted",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(combo,new object[]{EventArgs.Empty});
                        Application.DoEvents();
                        var state=Settings.Load().Rain;
                        Check("Select wallpaper "+RainStyle.Scenes[scene],state.Displays.Values.Count(v=>v[RainOption.Scene]==scene)==1 &&
                            Descendants(form).OfType<TrackBar>().All(c=>c.AccessibleName!="Character size"));
                    }
                    var rainy=Descendants(form).OfType<ComboBox>().Single(c=>c.AccessibleName=="Rainy Window");
                    rainy.SelectedIndex=1;
                    typeof(ComboBox).GetMethod("OnSelectionChangeCommitted",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(rainy,new object[]{EventArgs.Empty});
                    Application.DoEvents();
                    Check("Rain exposes drop controls",Descendants(form).Any(c=>c.AccessibleName=="Drop size"));
                    Check("Sakura hides colour and audio controls",!Descendants(form).Any(c=>c.AccessibleName=="Primary colour" || c.AccessibleName=="React to music"));
                    var beforeStyle=Settings.Load().Rain.Displays.Values.Single(v=>v[RainOption.Scene]==7);
                    Descendants(form).OfType<Button>().Single(c=>c.AccessibleName=="New variation").PerformClick();
                    Application.DoEvents();
                    var afterStyle=Settings.Load().Rain.Displays.Values.Single(v=>v[RainOption.Scene]==7);
                    Check("Variation preserves FPS, OLED, quality and rain",new[]{RainOption.Wet,RainOption.Oled,RainOption.Fps,RainOption.Quality,RainOption.Pause}.All(k=>beforeStyle[k]==afterStyle[k]));
                    search.Text="Refraction"; Application.DoEvents();
                    var value=Descendants(form).OfType<NumericUpDown>().Single();
                    int old=(int)value.Value; value.Value=42; Application.DoEvents();
                    Check("Search, live edit and save",app.Settings.Refraction==42 && Settings.Load().Refraction==42);
                    Descendants(form).OfType<Button>().Single(b=>b.Text=="Undo").PerformClick(); Application.DoEvents();
                    Check("Undo restores saved setting",app.Settings.Refraction==old && Settings.Load().Refraction==old);
                    search.Clear(); nav.SelectedIndex=1; Application.DoEvents();
                    using(var b=new Bitmap(form.Width,form.Height)) { form.DrawToBitmap(b,new Rectangle(0,0,b.Width,b.Height)); b.Save(Path.Combine(StudioStorage.Root,"settings.png")); }
                    foreach(var name in new[]{"Liquid Clear","Liquid Dark","Frosted Glass","Tinted Glass","Color Glass","OLED Black","Minimal","Custom"}) {
                        app.Settings.Preset(name); app.ApplyDock(); using(var b=app.Dock.RenderBitmap()) Check("Render "+name,b.Width>64 && b.Height>20);
                    }
                    var displays=MonitorTarget.Inventory();
                    Check("Detected displays "+string.Join(", ",displays.Select(t=>t.Bounds.Width+"x"+t.Bounds.Height+" @ "+t.Scale.ToString("0.##")).ToArray()),displays.Count>0);
                    CheckPlacement(app,displays);
                    CheckWindows(app,displays);
                    foreach(var target in displays) {
                        var options=app.Settings.Display(target.Key); options.SharedPins=false;
                        foreach(var edge in new[]{"top","bottom","left","right"}) {
                            options.Edge=edge; app.ApplyDock(); var dock=app.DockFor(target.Key);
                            Check("One Start button "+edge,dock.Shown.Count(x=>x.Kind==DockKind.Start)==1);
                            Check("Real HWND "+edge+" contained on display",target.Bounds.Contains(dock.Bounds));
                        }
                        options.Edge=Cursor.Position.Y < target.Bounds.Top+target.Bounds.Height/2 ? "bottom" : "top";
                        options.Visibility="auto"; options.Reveal=0; options.Conceal=0; app.Settings.MotionSpeed=0;
                        app.ApplyDock(); var activeDock=app.DockFor(target.Key);
                        Check("Auto-hide removes the actual HWND from hit testing",Until(()=>!Native.IsWindowVisible(activeDock.Handle),4000));
                        options.Visibility="always"; app.ApplyDock();
                        Check("Always-visible restores HWND",Until(()=>Native.IsWindowVisible(activeDock.Handle),4000));
                        options.Enabled=false;app.ApplyDock(); Check("Deselect removes dock",!Application.OpenForms.OfType<DockWindow>().Any(d=>d.Target.Key==target.Key));
                        options.Enabled=true; app.ApplyDock();
                    }
                    app.ChangeProfile("School"); app.Settings.DockRadius=29;app.Settings.Save();
                    app.ChangeProfile("Custom");app.ChangeProfile("School");
                    Check("Profile switches restore saved content",app.Settings.DockRadius==29 && app.Settings.ProfileName=="School");
                    app.Settings.DockOn=false; app.Settings.MenuBarOn=true; app.ApplyDock(); Application.DoEvents();
                    Check("Top bar operates with dock disabled", app.Dock==null && app.Bar!=null);
                    using(var menu=app.Bar.BackgroundMenu(new List<TrayApps.Entry>())) {
                        Check("Tray always offers Studio settings and exit",menu.Items.Count==2);
                    }
                    var testEntry=new TrayApps.Entry {Name="Window fixture",Key="WindowFixture",Exe=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"WindowFixture.exe")};
                    using(var menu=app.Bar.BackgroundMenu(new List<TrayApps.Entry>{testEntry})) {
                        var actions=((ToolStripMenuItem)menu.Items[3]).DropDownItems;
                        Check("Tray app open, close and confirmed quit actions",actions.Count==3);
                    }
                    foreach(var display in displays) {
                        var bar=app.BarFor(display.Key);
                        Check("Top bar allocated on requested display",bar!=null && bar.Target.Bounds==display.Bounds);
                        if(bar.Reserved) Check("Registered top bar is on target display",bar.Visible && display.Bounds.Contains(bar.Bounds));
                        else {
                            Check("Bar declines to overlay caption area without shell reservation",!bar.Visible);
                            checks.Add("BLOCKED Explorer appbar reservation on private desktop");
                        }
                    }
                } finally { app.Exit(); }
            }
            Directory.CreateDirectory(StudioStorage.Root);File.WriteAllLines(report,checks.ToArray()); return 0;
        } catch(Exception ex) { checks.Add(ex.ToString());File.WriteAllLines(report,checks.ToArray());return 1; }
    }
}

