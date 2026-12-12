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

