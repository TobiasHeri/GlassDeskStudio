using System;
using System.IO;
using System.Drawing;
using System.Collections.Generic;
using GlassDesk;

internal class StudioTests
{
    static int passed;
    internal static void Check(string name, bool condition)
    {
        if (!condition) throw new Exception(name);
        passed++; Console.WriteLine("PASS " + name);
    }
    [STAThread] static int Main()
    {
        if (!File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "portable.mode")) ||
            Path.GetFileName(AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar)) != "TestSession")
            throw new InvalidOperationException("Run edition/test.ps1 for isolated storage.");
        foreach(string id in new[]{"MIT","Scenes","CC0"}) using(var embedded=typeof(StudioTests).Assembly.GetManifestResourceStream("GlassDesk.License."+id))
            Check("Embedded license "+id,embedded!=null && embedded.Length>100);
        var chatPin=DockItem.Parse("app|"+PackageTarget.Chat+"|Codex|custom.png");
        Check("ChatGPT identity and custom icon",chatPin.Name=="ChatGPT" && chatPin.CustomIcon=="custom.png" && chatPin.ExeKey==PackageTarget.Chat.ToLowerInvariant());
        Check("Calculator host",PackageTarget.Resolve(@"C:\Windows\System32\ApplicationFrameHost.exe","Rechner")==PackageTarget.Calculator);
        Check("Unrelated calculator title untouched",PackageTarget.Resolve(@"C:\Tools\demo.exe","Calculator")==@"C:\Tools\demo.exe");
        Check("Unrelated Codex unchanged",DockItem.Parse(@"app|C:\Tools\Codex.exe|Codex").Name=="Codex");
        Check("App group stable",DockItem.Parse("group|Test|"+PackageTarget.Chat+"*ChatGPT").Save()=="group|Test|"+PackageTarget.Chat+"*ChatGPT");
        var frame = new DockItem { Kind=DockKind.Running, Path=@"C:\Windows\System32\ApplicationFrameHost.exe", Name="Einstellungen" };
        Check("German Settings gear cached",frame.Icon!=null && frame.Icon.Width==128 && Object.ReferenceEquals(frame.Icon,frame.Icon));
        frame.ResetIcon();
        Check("Only Windows Settings gets the gear",DockItem.IsSettings(@"C:\Windows\ImmersiveControlPanel\SystemSettings.exe","")
            && DockItem.IsSettings("ms-settings:display","") && DockItem.IsSettings(frame.Path,"Settings")
            && !DockItem.IsSettings(frame.Path,"Photos") && !DockItem.IsSettings("editor.exe","Settings"));
        Check("Ignore temporary monitor loss",!App.ReadyForLayout(3,2,3200,3200));
        Check("Accept settled reconnect",App.ReadyForLayout(3,3,3500,700));
        Check("Accept real removal",App.ReadyForLayout(3,2,3800,3800));
        Check("Avoid intermediate layout",!App.ReadyForLayout(2,3,1500,300));
        Check("Bound repeated signals",App.ReadyForLayout(2,3,6700,20));
        Check("Never commit empty layout",!App.ReadyForLayout(3,0,8000,8000));
        var ma=new MonitorTarget {Key="A",Bounds=new Rectangle(-3440,0,3440,1440),Scale=1};
        var mb=new MonitorTarget {Key="B",Bounds=new Rectangle(0,0,1920,1080),Scale=1.25f};
        var pair=new List<MonitorTarget>{ma,mb};
        Check("Ignore enumeration order",App.SameDisplays(pair,new List<MonitorTarget>{mb,ma}));
        Check("Detect DPI only",!App.SameDisplays(pair,new List<MonitorTarget>{ma,new MonitorTarget{Key="B",Bounds=mb.Bounds,Scale=1}}));
        var desktop=new Size(7536,1600);
        var laptop=new Size(1536,960);
        Check("Synchronized clouds retain full laptop camera",RainHost.SceneWorld(1,1,desktop,laptop)==laptop);
        Check("Only spanning clouds use virtual desktop",RainHost.SceneWorld(2,1,desktop,laptop)==desktop &&
            RainHost.SceneWorld(0,1,desktop,laptop)==laptop);
        Check("Cloud preview fits ultrawide and portrait",RainHost.FitPreview(new Size(750,144),new Size(3440,1440))==new Rectangle(203,0,344,144)
            && RainHost.FitPreview(new Size(750,144),new Size(1080,1920))==new Rectangle(334,0,81,144));
        var launch=new Settings {StartOpacity=44,StartBlur=19,StartColor="246AFE",StartWidth=570,StartLetter="M",StartKey=false,StartTheme="aurora"};
        var startFile=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"start.ini");
        File.WriteAllText(startFile,launch.Serialize());
        var backStart=Settings.Read(startFile);
        Check("Start appearance and shortcut persist",backStart.StartOpacity==44 && backStart.StartBlur==19 &&
            backStart.StartColor=="246AFE" && backStart.StartWidth==570 && backStart.StartLetter=="M" && !backStart.StartKey && backStart.StartTheme=="aurora");
        Check("Rim refraction falls off",HyperGlass.RimShift(0,12,10)>HyperGlass.RimShift(.5,12,10) && HyperGlass.RimShift(1,12,10)==0);
        var entries=new[]{new StartEntry("GlassDeskStudio.exe","old","file"),new StartEntry("GlassDesk Studio","studio:","app",true),
            new StartEntry("GlassDesk Studio","stale","app"),new StartEntry("Visual Studio Code","code","app")};
        Check("Current Studio wins over stale launchers",StartSearch.Rank(entries,"glassdesk studio","")[0].Path=="studio:");
        Check("File filter and initials",StartSearch.Rank(entries,"glassdesk","file").Count==1 && StartSearch.Rank(entries,"vsc","app")[0].Path=="code");
        var power=new[]{new StartEntry("power","file","file"),new StartEntry("PowerPoint","ppt","app",true),
            new StartEntry("Windows PowerShell","ps","app"),new StartEntry("Power","settings","action")};
        var ranked=StartSearch.Rank(power,"PoWeR","");
        Check("All places PowerShell then apps before exact file",ranked.Count==4 && ranked[0].Path=="ps" && ranked[1].Path=="ppt");
        Check("Files keeps exact match and excludes apps",StartSearch.Rank(power,"power","file")[0].Path=="file");
        Check("Apps win even over exact document names",StartSearch.Rank(new[]{new StartEntry("word","doc","file"),new StartEntry("Microsoft Word","word","app")},"word","")[0].Kind=="app");
        Check("Win Alt Space enabled by default",new Settings().StartLetter=="WinAltSpace" && new Settings().StartKey);
        var launchWork=new Rectangle(-3440,-208,3440,1412);
        Check("Launch clamps oversized window",StartLaunch.Fit(new Size(4800,2000),launchWork)==launchWork);
        Check("Launch centered on negative display",StartLaunch.Fit(new Size(640,412),launchWork)==new Rectangle(-2040,292,640,412));
        Check("Document tab matches full name",StartLaunch.DocumentTitle("Report 2026.pdf - Viewer","Report 2026.pdf"));
        Check("Document tab matches hidden extension",StartLaunch.DocumentTitle("Report 2026 — Word","Report 2026.docx"));
        Check("Different document stays put",!StartLaunch.DocumentTitle("Report 2026 backup.docx - Word","Report 2026.docx")
            && !StartLaunch.DocumentTitle("Annual report.txt - Editor","report.txt"));
        foreach(var command in new[]{System.Windows.Forms.Keys.Tab,System.Windows.Forms.Keys.N}){
            var shortcut=QuickSettings.Shortcut(command);
            Check("Top bar "+command,shortcut[1].data.key==(ushort)command && shortcut[2].data.key==(ushort)command && shortcut[2].data.flags==2);
        }
        var keys=QuickSettings.Shortcut();
        Check("Quick settings Win+A press and release",keys.Length==4 && keys[0].data.key==91 && keys[1].data.key==65 &&
            keys[2].data.key==65 && keys[2].data.flags==2 && keys[3].data.key==91 && keys[3].data.flags==3);
        Check("Native input layout",System.Runtime.InteropServices.Marshal.SizeOf(typeof(QuickSettings.Input))==(IntPtr.Size==8?40:28));
        var chat=new TrayApps.Entry {Key="WhatsApp.Root",Exe=@"C:\Apps\WhatsApp.Root.exe"};
        Check("Store app activation uses model ID",TrayApps.LaunchTarget(chat,"TestFamily!App")==@"shell:AppsFolder\TestFamily!App");
        Check("WhatsApp protocol fallback",TrayApps.LaunchTarget(chat,"")=="whatsapp:");
        chat.Key="ms-teams";
        Check("Teams protocol fallback",TrayApps.LaunchTarget(chat,"")=="msteams:");
        Check("Reject mismatched exit target",!TrayApps.CanEnd(chat));
        Check("Reject Windows exit target",!TrayApps.CanEnd(new TrayApps.Entry {Key="notepad",Exe=Path.Combine(Environment.SystemDirectory,"notepad.exe")}));
        var asset=new Dictionary<string,object> {
            {"name","GlassDeskStudio.exe"},{"browser_download_url",StudioRelease.Site+"/releases/download/v2.0.0/GlassDeskStudio.exe"},
            {"size",3},{"digest","sha256:ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad"} };
        var feed=new Dictionary<string,object> {{"tag_name","v2.0.0"},{"draft",false},{"prerelease",false},{"body","test"},{"assets",new List<object>{asset}}};
        var release=StudioRelease.Parse(feed,false);
        Check("Stable release with exact version",release.Version==new Version(2,0,0,0) && release.Notes=="test");
        feed["prerelease"]=true;
        bool refused=false;
        try { StudioRelease.Parse(feed,false); } catch(InvalidDataException) { refused=true; }
        Check("Reject prerelease",refused);
        feed["prerelease"]=false;
        asset["browser_download_url"]="https://example.org/GlassDeskStudio.exe";
        refused=false;
        try { StudioRelease.Parse(feed,false); } catch(InvalidDataException) { refused=true; }
        Check("Reject unrelated download",refused);
        var sample=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,Guid.NewGuid().ToString("N"));
        File.WriteAllText(sample,"abc"); release.Verify(sample);
        File.WriteAllText(sample,"xyz");
        refused=false;
        try { release.Verify(sample); } catch(InvalidDataException) { refused=true; }
        Check("Reject altered download",refused);
        try { StudioRelease.Swap(sample,sample+".missing",sample+".backup"); } catch(FileNotFoundException) {}
        Check("Rollback if replacement fails",File.ReadAllText(sample)=="xyz");
        File.WriteAllText(sample+".new","new");
        StudioRelease.Swap(sample,sample+".new",sample+".backup");
        Check("Backup retained after swap",File.ReadAllText(sample)=="new" && File.ReadAllText(sample+".backup")=="xyz");
        File.Delete(sample); File.Delete(sample+".backup");
        Check("CPU load colour thresholds", MenuBar.LoadColor(.06f).G>MenuBar.LoadColor(.06f).R &&
            MenuBar.LoadColor(.75f).R>MenuBar.LoadColor(.75f).G && MenuBar.LoadColor(.99f)!=MenuBar.LoadColor(.75f));
        var region=new Rectangle(-3440,0,3440,1440);
        var holes=new List<Rectangle>();
        var pieces=new List<Rectangle>{new Rectangle(0,0,2560,1440),new Rectangle(-3440,0,1720,1440)};
        Check("Other display stays active",!RainHost.Covered(region,pieces,holes));
        Check("Half visible keeps full rate",!RainHost.MostlyCovered(region,holes));
        pieces.Add(new Rectangle(-1719,0,1720,1440));
        Check("One visible column",!RainHost.Covered(region,pieces,holes));
        Check("Sliver limits frame rate",RainHost.MostlyCovered(region,holes));
        pieces.Add(new Rectangle(-1720,0,1,1440));
        Check("Tiled coverage",RainHost.Covered(region,pieces,holes));
        var limits=new RainStyle();
        limits.SetRate(2,60);limits.SetRate(7,17);
        var savedLimits=RainStyle.Decode(limits.Encode());
        Check("Scene limits survive",savedLimits.SceneRate(2)==60 && savedLimits.SceneRate(7)==17);
        var oldLimits=RainStyle.Decode(string.Join(",",limits.Encode().Split(','),0,79));
        Check("Existing profiles",oldLimits.SceneRate(2)==limits.SceneRate(1) && oldLimits[RainOption.Covered]==1 && oldLimits[RainOption.Adaptive]==0);
        var mirrored=new RainSettings{Mode=2};
        mirrored.For("A")[RainOption.Scene]=7;
        mirrored.OverrideRate("A",7,16);
        var round=new RainSettings();mirrored.Write(round.Read);
        Check("Span per-monitor limits",round.ForRender("A").Rate(false)==16 && round.ForRender("B").Rate(false)==30);
        round.OverrideRate("A",7,0);
        Check("Span reset",round.ForRender("A").Rate(false)==30);
        var layout=new RainSettings();
        layout.For("A")[RainOption.Scene]=7;layout.For("B")[RainOption.Scene]=2;
        layout.ChangeMode("A",1);
        Check("Sync selected scene",layout.For("B")[RainOption.Scene]==7);
        layout.ChangeMode("A",2);layout.ChangeMode("A",0);
        Check("Keep independent monitors",layout.For("B")[RainOption.Scene]==2 && layout.For("A")[RainOption.Scene]==7);
        var art=new RainStyle{Landscape=3};
        Check("Standalone Sakura image",RainStyle.Decode(art.Encode()).Landscape==3);
        Check("Legacy Sakura image",RainStyle.Decode(string.Join(",",art.Encode().Split(','),0,89)).Landscape==0);
        var modern=new RainStyle();
        Check("Default effects and sensors are off",modern[RainOption.Wet]+modern[RainOption.Thunder]+modern[RainOption.Audio]+modern[RainOption.SystemLoad]==0);
        foreach(RainOption option in Enum.GetValues(typeof(RainOption))){
            modern[option]=int.MaxValue;
            if(modern[option]!=RainStyle.Max(option))throw new Exception(option.ToString());
        }
        Check("All controls survive encode and decode",RainStyle.Decode(modern.Encode()).Encode()==modern.Encode());
        string oldFields=string.Join(",",modern.Encode().Split(','),0,28);
        Check("Legacy styles cannot accidentally enable capture",RainStyle.Decode(oldFields)[RainOption.Audio]==0);
        var broken=false;
        try{RainStyle.Decode("0,1,2,3");}catch(FormatException){broken=true;}
        Check("Reject truncated wallpaper settings",broken);
        for(int scene=0;scene<RainStyle.Scenes.Length;scene++){
            using(var jpg=typeof(StudioTests).Assembly.GetManifestResourceStream("GlassDesk.thumb"+scene+".jpg"))
            using(var img=Image.FromStream(jpg)) Check("Preview "+RainStyle.Scenes[scene],img.Width==240 && img.Height==135);
        }
        foreach(string sceneFile in new[]{"common.glsl","flow.glsl","board.glsl","rain.glsl","scene3.glsl","scene4.glsl","scene5.glsl","scene6.glsl","scene7.glsl","spring.png","daymap.jpg","nightmap.jpg","clouds.jpg"})
            using(var bytes=typeof(StudioTests).Assembly.GetManifestResourceStream("GlassDesk."+sceneFile)) Check("Embedded "+sceneFile,bytes!=null && bytes.Length>100);
        var legacyRain=RainStyle.Decode("132613,3342217,554817,20,14,90,1,48,22,1,100,100,30,0,1,0,0,0,1,0");
        Check("Legacy styles stay Matrix",legacyRain[RainOption.Scene]==0 && legacyRain[RainOption.Speed]==20);
        var wallpapers=new Settings();
        wallpapers.Rain.For("ultra")[RainOption.Scene]=1;
        wallpapers.Rain.For("ultra").Palette[1]=0xdeadbe;
        wallpapers.Rain.For("side")[RainOption.Speed]=16;
        Directory.CreateDirectory(StudioStorage.Root);
        File.WriteAllText(Path.Combine(StudioStorage.Root,"screens.ini"),wallpapers.Serialize());
        var savedScreens=Settings.Read(Path.Combine(StudioStorage.Root,"screens.ini")).Rain;
        Check("Independent clouds and Matrix persist",savedScreens.For("ultra")[RainOption.Scene]==1 &&
            savedScreens.For("ultra").Palette[1]==0xdeadbe && savedScreens.For("side")[RainOption.Scene]==0 &&
            savedScreens.For("side")[RainOption.Speed]==16);
        var oldCloud=string.Join(",",savedScreens.For("ultra").Encode().Split(','),0,25);
        Check("1.5 cloud palette survives",RainStyle.Decode(oldCloud).Palette[1]==0xdeadbe);
        wallpapers.Rain.For("third")[RainOption.Scene]=2;
        wallpapers.Rain.For("third").Palette[1]=0x8020ff;
        File.WriteAllText(Path.Combine(StudioStorage.Root,"screens.ini"),wallpapers.Serialize());
        var triple=Settings.Read(Path.Combine(StudioStorage.Root,"screens.ini")).Rain;
        Check("Three independent wallpaper choices",triple.For("third")[RainOption.Scene]==2 &&
            triple.For("third").Palette[1]==0x8020ff && triple.For("ultra")[RainOption.Scene]==1 &&
            triple.For("side")[RainOption.Scene]==0);
        Check("Automatic login and open continue silently",!Program.ManualRecovery(new[]{"--startup"}) && !Program.ManualRecovery(new string[0]));
        Check("Explicit safe start remains available",Program.ManualRecovery(new[]{"--safe"}));
        Check("Recognize legacy Studio Run entry without matching unrelated commands",
            StudioLogin.IsStudioRun(StudioLogin.Command(@"C:\Test\GlassDeskStudio.exe")) &&
            !StudioLogin.IsStudioRun(StudioLogin.Command(@"C:\Test\Other.exe")) &&
            !StudioLogin.IsStudioRun(StudioLogin.Command(@"C:\Test\GlassDeskStudio.exe")+" extra"));
        Check("Only remove exact registered executable",StudioLogin.Owns(StudioLogin.Command(@"C:\My Studio\app.exe"),@"C:\My Studio\app.exe") &&
            !StudioLogin.Owns(StudioLogin.Command(@"C:\My Studio\app.exe"),@"D:\Other\app.exe"));
        var fresh=new Settings();
        Check("New profile uses top bar and no desktop groups",fresh.MenuBarOn && !fresh.ShowFences && !fresh.HideDesktopIcons);
        Check("Widgets opt in",!fresh.ShowClock && !fresh.ShowWeather && !fresh.ShowQuick && !fresh.ShowNotes && !fresh.ShowSystem && !fresh.ShowPhotos && !fresh.ShowTodo && !fresh.ShowCalendar && !fresh.ShowDay && !fresh.ShowClip && !fresh.ShowFocus && !fresh.ShowGame && !fresh.ShowCountdown && !fresh.ShowMusic && !fresh.ShowNetwork && !fresh.ShowGitHub && !fresh.ShowQuote);
        FirstRun.SetPins(fresh,new[]{@"C:\Test\One.lnk",@"C:\Test\ONE.lnk"});
        Check("Wizard keeps only selected shortcuts",fresh.DockItems.Count==2 && DockItem.Parse(fresh.DockItems[0]).Kind==DockKind.Start && DockItem.Parse(fresh.DockItems[1]).Path==@"C:\Test\One.lnk");
        FirstRun.SetPins(fresh,new string[0]);
        Check("Start without taskbar shortcuts",fresh.DockItems.Count==1 && fresh.DockItems[0]=="start||Start" && fresh.DockPinsImported && fresh.PinsInitialized);
        var legacy=new Settings { PinsInitialized=true };
        legacy.DockItems.Add("app|demo.exe|Demo");
        var side=legacy.Display("side");
        side.Pins.AddRange(new[]{"app|demo.exe|Demo","start||Start|custom.ico","start||Start"});
        legacy.Display("empty").PinsInitialized=true;
        legacy.Display("new");
        Check("Add Start once to shared and separate pins",DockItem.AddStartToExistingLayouts(legacy) &&
            legacy.DockItems[0]=="start||Start" && side.Pins.Count==2 && side.Pins[1]=="start||Start|custom.ico" &&
            legacy.Display("empty").Pins.Count==1 && legacy.Display("new").Pins.Count==0);
        legacy.DockItems.RemoveAt(0);
        File.WriteAllText(Path.Combine(StudioStorage.Root,"start.ini"),legacy.Serialize());
        var restarted=Settings.Read(Path.Combine(StudioStorage.Root,"start.ini"));
        Check("Remember removed Start after relaunch",!DockItem.AddStartToExistingLayouts(restarted) && restarted.DockItems.Count==1);
        var probe=Path.Combine(StudioStorage.Root,Guid.NewGuid().ToString("N"));
        Check("Wizard on clean install",FirstRun.Needed(probe));
        Directory.CreateDirectory(StudioStorage.Root);
        File.WriteAllText(probe+".bak","backup");
        Check("Wizard respects backup",!FirstRun.Needed(probe));
        File.Delete(probe+".bak");
        fresh.CheckStudioUpdates=false;
        fresh.Save();
        Check("Wizard not repeated and update opt-out persists",!FirstRun.Needed(Settings.FilePath) && !Settings.Load().CheckStudioUpdates);
        var archive=StudioStorage.ArchiveSettings();
        Check("Start over archives settings and unlocks wizard",FirstRun.Needed(Settings.FilePath) && File.Exists(Path.Combine(archive,"settings.ini")));
        var s = new Settings { DockIcon = 39 };
        s.Save(); s.DockIcon = 72; s.Save();
        string file = Path.Combine(StudioStorage.Root, "settings.ini");
        Check("Atomic round trip", Settings.Load().DockIcon == 72);
        Check("Previous generation", Settings.Read(file + ".bak").DockIcon == 39);
        File.WriteAllBytes(file, new byte[] { 255, 255, 255, 255 });
        Check("Malformed settings recover from backup", Settings.Load().DockIcon == 39);
        File.WriteAllText(file, "DockIcon=not numeric\nDockRadius=17\npos.clock=0,0,2147483647,42\n");
        var recovered = Settings.Load();
        Check("Malformed field isolated", recovered.DockRadius == 17 && recovered.DockIcon == 48);
        Check("Oversize allocation rejected", !recovered.Positions.ContainsKey("clock"));
        s = new Settings();
        Check("First launch shell opt-in", !s.HideDesktopIcons && !s.StartWithWindows && s.DockTaskbar == "keep");
        var item = DockItem.Parse("group|Work|editor.exe*Editor*browser.exe*Browser");
        Check("Upstream dock group round trip", item != null && DockItem.Parse(item.Save()).Members.Count == 2);
        Extra();
        Console.WriteLine("Passed " + passed); return 0;
    }
    static void Extra()
    {
        int layouts = 0;
        foreach (Rectangle work in new[] { new Rectangle(-3440, -240, 3440, 1390), new Rectangle(0, 0, 1080, 1870), new Rectangle(-1400, -1400, 1390, 1280) })
        foreach (string edge in new[] { "left", "right", "top", "bottom" })
        foreach (string align in new[] { "start", "center", "end" })
        foreach (int dpi in new[] { 96, 120, 144, 192 }) {
            Rectangle r = MonitorTarget.Place(work, edge, align, 1550 * dpi / 96, 90 * dpi / 96);
            if (!work.Contains(r)) throw new Exception("Dock out of bounds");
            layouts++;
        }
        Check("All 144 monitor placement cases", layouts == 144);
        var screen = new Rectangle(-3440, 0, 3440, 1440); var bar = new Rectangle(-2000, 1330, 600, 80);
        var workWithTaskbar=Rectangle.FromLTRB(screen.Left,35,screen.Right,screen.Bottom-60);
        var usable=MonitorTarget.DockArea(screen,workWithTaskbar,true);
        Check("Hidden taskbar releases all 60 pixels while top bar stays reserved",usable.Top==35 && usable.Bottom==1440);
        Check("Slide uses real monitor bottom",MonitorTarget.Place(usable,"bottom","center",600,125).Bottom==screen.Bottom);
        Check("Visible taskbar retains working area",MonitorTarget.DockArea(screen,workWithTaskbar,false)==workWithTaskbar);
        Check("Old taskbar boundary does not trigger a reveal",!MonitorTarget.AtEdge(screen,workWithTaskbar,bar,new Point(-1750,1379),"bottom",4));
        Check("Physical edge triggers even with reserved space",MonitorTarget.AtEdge(screen,workWithTaskbar,bar,new Point(-1750,1437),"bottom",4));
        Check("Adjacent screen cannot reveal dock", !MonitorTarget.AtEdge(screen,screen,bar,new Point(-1750,1440),"bottom",4));
        Check("Own edge reveals dock", MonitorTarget.AtEdge(screen,screen,bar,new Point(-1750,1439),"bottom",4));
        Check("Empty edge does not reveal dock", !MonitorTarget.AtEdge(screen,screen,bar,new Point(-3200,1439),"bottom",4));
        Check("Reject reservation from adjacent monitor", !DockNative.FitsEdge(screen,new Rectangle(0,0,1920,30),1,30));
        Check("Reject clipped bar height",!DockNative.FitsEdge(screen,new Rectangle(screen.Left,screen.Top,screen.Width,18),1,30));
        Check("Allow offset reservation above another appbar",DockNative.FitsEdge(screen,new Rectangle(screen.Left,screen.Top+42,screen.Width,30),1,30));
        var delay = new HideDelay();
        Check("Conceal dwell", !delay.Update(true, 100, 150, 400) && delay.Update(true, 500, 150, 400));
        Check("Rapid crossing cancels reveal", delay.Update(false, 550, 150, 400) && delay.Update(true, 600, 150, 400));
        Check("Reveal dwell", delay.Update(false, 620, 150, 400) && !delay.Update(false, 770, 150, 400));
        string testFile=Path.Combine(StudioStorage.Root,"case.ini");
        File.WriteAllText(testFile,"dock.2147483647=app|huge\ndock.-1=app|negative\ndock.0=app|editor.exe|Editor");
        Check("Dock index bounds",Settings.Read(testFile).DockItems.Count==1);
        File.WriteAllText(testFile,"# GlassDesk Studio settings 1\nDockIcon=32");
        bool truncated=false; try { Settings.Read(testFile); } catch(InvalidDataException) { truncated=true; }
        Check("Partial Studio write rejected",truncated);
        var recents=new Settings {ShowRecent=true}; for(int i=0;i<10;i++)recents.TrackLaunch("app"+i);
        recents.TrackLaunch("app7");
        Check("Recent list bounded and deduplicated",recents.Recent.Count==8 && recents.Recent[0]=="app7" && recents.Recent.LastIndexOf("app7")==0);
        string wild=string.Concat(System.Linq.Enumerable.Repeat("*a",50))+"Z";
        Check("Long wildcard rule terminates on mismatch", !Organizer.Matches(wild,new string('a',120)));
        Check("Folder rule wildcard semantics", Organizer.Matches("*.p?f","Intro.PDF") && Organizer.Matches("note","Notes.txt") && !Organizer.Matches("ab?","ab"));
        var desk = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        if (!string.IsNullOrEmpty(desk) && Directory.Exists(desk)) {
            string hypothetical = Path.Combine(desk,"Studio-untouched-example.lnk");
            Check("Desktop drag cannot advertise move", (Organizer.ExportEffects(hypothetical) & System.Windows.Forms.DragDropEffects.Move)==0);
        }
        string still=Path.Combine(StudioStorage.Root,"still-test.jpg");
        var bottomUp=new int[64*32]; for(int i=0;i<bottomUp.Length;i++) bottomUp[i]=i<64*16?0x0000ff:0xff0000; // OpenGL starts with the bottom row
        Poster.Save(still,bottomUp,new Size(64,32));
        using(var shot=new Bitmap(still)) Check("Sign-in picture is upright and in colour",shot.Width==64 && shot.GetPixel(32,4).R>230 && shot.GetPixel(32,4).B<25 && shot.GetPixel(32,27).B>230 && shot.GetPixel(32,27).R<25);
        Check("Sign-in picture follows monitor and look",Poster.Name("a","x")==Poster.Name("a","x") && Poster.Name("a","x")!=Poster.Name("b","x") && Poster.Name("a","x")!=Poster.Name("a","y"));
        Poster.Restore();
        Check("Portable copies never touch the Windows wallpaper",!Poster.Active && !Poster.Possible && Poster.OriginalPicture==null);
        string themes=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"Microsoft\Windows\Themes\TranscodedWallpaper");
        Check("Windows' own working copy is never taken for the original",Poster.Lasting(themes).EndsWith("original.jpg") && Poster.Lasting(@"C:\Pictures\a.png")==@"C:\Pictures\a.png");
        var screens2=new Dictionary<string,string>{{"one",@"C:\ours\s.jpg"},{"two",@"C:\new.png"},{"three",@"C:\third.png"}};
        string renewed=Poster.Renew("style=10\r\nposition=4\r\nmonitor=one|C:\\1.png\r\nmonitor=two|C:\\2.png\r\n",screens2,f=>f.StartsWith(@"C:\ours\"));
        Check("A picture chosen for one monitor becomes its original",renewed=="style=10\r\nposition=4\r\nmonitor=one|C:\\1.png\r\nmonitor=two|C:\\new.png\r\nmonitor=three|C:\\third.png\r\n");
        var typed=new Settings { NotesText="old note",TodoText="[ ] a",DockRadius=40 }; string earlier=typed.Serialize();
        typed.NotesText="line 1\nline 2"; typed.TodoText="[x] a\n[ ] b"; typed.DockRadius=60;
        string undone=Path.Combine(StudioStorage.Root,"undone.ini"); File.WriteAllText(undone,StudioPanel.KeepWriting(earlier,typed.Serialize()));
        var back=Settings.Read(undone);
        Check("Undo keeps notes and to-dos written since",back.DockRadius==40 && back.NotesText==typed.NotesText && back.TodoText==typed.TodoText);
        DockItem ia=DockItem.App(@"C:\a.exe"),ib=DockItem.App(@"C:\b.exe"),ic=DockItem.App(@"C:\c.exe"),id=DockItem.App(@"C:\d.exe");
        var kept=DockWindow.KeepUnseen(new List<DockItem>{id,ia,ic},new List<DockItem>{ia,ib,ic,id},id);
        Check("Reordering keeps pins that are not on the dock right now",kept.Count==4 && kept[0]==id && kept[1]==ia && kept[2]==ib && kept[3]==ic);
        ia.BounceUntil=unchecked(Environment.TickCount+500); ib.BounceUntil=unchecked(Environment.TickCount-500);
        Check("Dock bounce ends by itself",ia.Bouncing && !ib.Bouncing && !ic.Bouncing && ib.BounceUntil==0);
        string tree=Path.Combine(StudioStorage.Root,"tree"),locked=Path.Combine(tree,"a-locked"); Directory.CreateDirectory(Path.Combine(tree,"b-open")); Directory.CreateDirectory(locked);
        File.WriteAllText(Path.Combine(tree,"b-open","App.lnk"),"");
        var deny=new System.Security.AccessControl.FileSystemAccessRule(System.Security.Principal.WindowsIdentity.GetCurrent().User,System.Security.AccessControl.FileSystemRights.ListDirectory,System.Security.AccessControl.AccessControlType.Deny);
        var acl=Directory.GetAccessControl(locked); acl.AddAccessRule(deny); Directory.SetAccessControl(locked,acl);
        try { Check("One locked folder does not hide the installed apps",System.Linq.Enumerable.Single(App.FilesBelow(tree)).EndsWith("App.lnk")); }
        finally { acl.RemoveAccessRule(deny); Directory.SetAccessControl(locked,acl); }
        Check("Only files that are really gone lose their fence",Organizer.Gone(Path.Combine(tree,"no.txt")) && !Organizer.Gone(tree) && !Organizer.Gone(Path.Combine(tree,"unplugged","x.txt")));
        var stuck=new Settings(); using(new FileStream(Settings.FilePath,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)) {
            stuck.Save(); bool told=false; try { stuck.SaveOrThrow(); } catch(IOException) { told=true; }
            Check("A locked settings file does not end the program",told);
        }
        File.Delete(Settings.FilePath);
        string busy=Path.Combine(StudioStorage.Root,"busy.ini"); File.WriteAllText(busy,"old");
        var reader=new FileStream(busy,FileMode.Open,FileAccess.Read,FileShare.Read);
        var release=System.Threading.Tasks.Task.Delay(120).ContinueWith(done=>reader.Dispose());
        StudioStorage.Replace(busy,"new",true); release.Wait();
        Check("Saving waits for another reader",File.ReadAllText(busy)=="new" && File.ReadAllText(busy+".bak")=="old");
        using(var lines=StudioStorage.Lines(busy).GetEnumerator()) { lines.MoveNext(); StudioStorage.Replace(busy,"newer",true); Check("Reading does not block a save",File.ReadAllText(busy)=="newer"); }
        using(var self=System.Diagnostics.Process.GetCurrentProcess()) {
            string found; var names=TrayApps.ProcessNames(self.SessionId);
            Check("Running programs are named like Windows names them",names.TryGetValue(self.Id,out found) && found==self.ProcessName && TrayApps.ProcessNames(self.SessionId).ContainsKey(self.Id));
        }
        string folder = Path.Combine(StudioStorage.Root,"pack");
        Directory.CreateDirectory(folder);
        using (var pic=new Bitmap(16,16)) { pic.SetPixel(8,8,Color.Magenta); pic.Save(Path.Combine(folder,"Example.png")); }
        var demo = new DesktopItem(Path.Combine(folder,"Example.lnk"),false);
        var appearance = new Settings { DesktopPack=folder };
        var first = demo.DisplayIcon(appearance,true);
        Check("Desktop pack loaded and cached",first!=null && ReferenceEquals(first,demo.DisplayIcon(appearance,true)) && first.GetPixel(8,8).R>230);
        appearance.DesktopIconStyle="clear";
        Check("Desktop style invalidates cached icon", !ReferenceEquals(first,demo.DisplayIcon(appearance,true)));
        demo.Dispose();
        var settings = new Settings(); var options = settings.Display("monitor1"); options.Edge = "top"; options.SharedPins = false; options.BarHeight=39; options.BarSurface="dark"; options.BarVisibility="auto";
        options.Pins.Add("app|C:\\\\Apps\\\\demo.exe|Demo"); settings.Save(); var restored = Settings.Load().Display("monitor1");
        Check("Per-monitor bar overrides persist", restored.BarHeight==39 && restored.BarSurface=="dark" && restored.BarVisibility=="auto");
        var legacy=new MonitorOptions(); legacy.Decode("1,0,1,1,top,center,default,48,10,8,220,450,18,16,0");
        Check("Older display layouts inherit bar defaults", legacy.Edge=="top" && legacy.BarHeight==0 && legacy.BarSurface=="default" && legacy.BarVisibility=="default");
        Check("Per-monitor settings and pins persist", restored.Edge == "top" && !restored.SharedPins && options.Pins[0] == restored.Pins[0]);
    }
}

