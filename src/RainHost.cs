using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace GlassDesk
{
    // Rendering lives in a separate instance of the same binary. No shell changes to undo.
    internal sealed class RainController : IDisposable
    {
        Process child;
        /// <summary>It was started, is still wanted, and is gone: driver reset, or it gave up after repeated errors.</summary>
        internal bool Died { get { return child!=null && child.HasExited; } }
        internal bool Running { get { return child!=null && !child.HasExited; } }
        EventWaitHandle reload,stop;
        static string Signal(int pid) { return @"Local\GlassStudio.Rain."+pid; }
        public void Apply(Settings settings,IntPtr preview=default(IntPtr),string key=null)
        {
            if(preview==IntPtr.Zero && (!settings.Rain.Enabled || (settings.Rain.Off.Count>0 && MonitorTarget.Inventory().TrueForAll(t=>settings.Rain.Off.Contains(t.Key))))) { Dispose(); return; }
            if(child!=null && !child.HasExited) { reload.Set(); return; }
            Dispose();
            int pid; using(var self=Process.GetCurrentProcess()) pid=self.Id;
            string name=Signal(pid)+"."+Guid.NewGuid().ToString("N");
            reload=new EventWaitHandle(false,EventResetMode.AutoReset,name);
            stop=new EventWaitHandle(false,EventResetMode.ManualReset,name+".stop");
            string extra=preview==IntPtr.Zero?"":" "+preview.ToInt64()+" "+key;
            child=Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--wallpaper "+pid+" "+name+extra) { UseShellExecute=false });
        }
        public void Dispose()
        {
            if(stop!=null) { stop.Set(); stop.Dispose(); stop=null; }
            if(reload!=null) { reload.Dispose(); reload=null; }
            if(child!=null) {
                using(var p=child) {
                    child=null;
                    if(!p.WaitForExit(350) && !p.HasExited) p.Kill();
                }
            }
        }
        public static int Run(string[] args)
        {
            try {
                int pid=int.Parse(args[1]);
                if(!args[2].StartsWith(Signal(pid)+".",StringComparison.Ordinal)) return 2;
                using(var parent=Process.GetProcessById(pid))
                using(var reload=EventWaitHandle.OpenExisting(args[2]))
                using(var stop=EventWaitHandle.OpenExisting(args[2]+".stop"))
                using(var host=new RainHost()) {
                    Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                    using(var notifications=new WallpaperPower(value=>host.asleep=value)) {
                    if(args.Length==5) host.Preview(parent,reload,stop,new IntPtr(long.Parse(args[3])),args[4]);
                    else host.Loop(parent,reload,stop);
                    }
                }
                return 0;
            } catch(Exception ex) { Program.Log(ex); return 1; }
        }
    }

    internal sealed class RainHost : IDisposable
    {
        [DllImport("user32")] static extern IntPtr SendMessageTimeout(IntPtr h,int msg,IntPtr w,IntPtr l,int flags,int ms,out IntPtr result);
        [DllImport("user32")] static extern int GetWindowLongW(IntPtr h,int index);
        [DllImport("user32")] static extern bool ScreenToClient(IntPtr h,ref Point p);
        [DllImport("user32")] static extern IntPtr GetParent(IntPtr h);
        [DllImport("user32")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32")] static extern bool SetLayeredWindowAttributes(IntPtr h,uint color,byte alpha,int flags);
        [DllImport("user32")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,int flags);
        static readonly IntPtr Zero=IntPtr.Zero;
        IntPtr parent,after,worker;
        readonly List<Surface> views=new List<Surface>();
        Settings settings;
        int tint;
        bool announced,firstFrame;
        readonly Stopwatch clock=Stopwatch.StartNew();

        // Until Explorer has a desktop to draw on, load the driver, pictures and shaders on a hidden window.
        // The first real surface then shares them and is on screen a moment after the desktop is.
        sealed class WarmUp : NativeWindow, IDisposable {
            internal RainRenderer Renderer;
            internal WarmUp(RainStyle style,int tint) {
                CreateHandle(new CreateParams { ClassName="STATIC",Caption="GlassWallpaper warm-up",Style=unchecked((int)0x80000000),ExStyle=0x08000080,Width=64,Height=64 });
                try {
                    Renderer=new RainRenderer(Handle);
                    Renderer.Frame(style,tint,new Rectangle(0,0,64,64),new Size(64,64),1,0,Point.Empty,false);
                } catch { Dispose(); throw; }
            }
            public void Dispose() {
                if(Renderer!=null) { Renderer.Dispose(); Renderer=null; }
                if(Handle!=Zero) DestroyHandle();
            }
        }
        WarmUp warm; bool warmed;
        void Warm() {
            if(warmed || settings==null) return;
            warmed=true;
            App.Safe("wallpaper warm-up",delegate {
                var target=MonitorTarget.Inventory().Find(t=>!settings.Rain.Off.Contains(t.Key));
                if(target!=null) warm=new WarmUp(settings.Rain.ForRender(target.Key),tint);
            });
        }
        void Cool() { if(warm!=null) { warm.Dispose(); warm=null; } }

        // Classic Explorer has two top-level siblings. Raised desktops have layered siblings inside Progman.
        bool Locate(bool request)
        {
            var shell=Native.FindWindow("Progman",null);
            if(shell==Zero) return false;
            if(request) {
                IntPtr ignored;
                SendMessageTimeout(shell,0x52c,new IntPtr(13),IntPtr.Zero,2,400,out ignored);
                SendMessageTimeout(shell,0x52c,new IntPtr(13),new IntPtr(1),2,400,out ignored);
            }
            uint pid=DockNative.ProcessId(shell);
            var icons=Native.FindWindowEx(shell,Zero,"SHELLDLL_DefView",null);
            IntPtr host=shell,back=Zero,z=Zero;
            if((GetWindowLongW(shell,-20)&0x200000)!=0 && icons!=Zero) {
                back=Native.FindWindowEx(shell,Zero,"WorkerW",null);
                z=icons;
            } else {
                if(icons==Zero) {
                    host=Zero;
                    while((host=Native.FindWindowEx(Zero,host,"WorkerW",null))!=Zero)
                        if(DockNative.ProcessId(host)==pid && Native.FindWindowEx(host,Zero,"SHELLDLL_DefView",null)!=Zero) break;
                }
                if(host==Zero) return false;
                back=Native.FindWindowEx(Zero,host,"WorkerW",null);
                host=back;
            }
            if(back==Zero || pid==0 || DockNative.ProcessId(back)!=pid || !IsWindowVisible(back) ||
                Native.FindWindowEx(back,Zero,"SHELLDLL_DefView",null)!=Zero) return false;
            if(parent!=Zero && (parent!=host || worker!=back || after!=z)) Dispose();   // the first time there is only the warm-up, which is needed now
            parent=host; worker=back; after=z;
            return true;
        }

        sealed class Surface : NativeWindow, IDisposable
        {
            public string Id;
            public RainRenderer Renderer;
            public RainStyle Style;
            public Rectangle Area,ScreenBounds;
            public Size World;
            public float Scale;
            public double Next,Time,Last,Period,RenderSeconds;
            public int Frames,Good;
            public void Step(double now) {
                if(Last>0) Time+=Math.Min(.25,now-Last);
                Last=now;
            }
            public bool Sliver;
            double rateFactor=1;
            public int Rate(bool low,bool idle){
                int cap=Style.Rate(low);
                if(Sliver)cap=Math.Min(cap,15);
                if(Style[RainOption.Adaptive]==0)return cap;
                return Math.Max(5,(int)Math.Round(cap*Math.Min(idle?.5:1,rateFactor)));
            }
            public void Tune(double now,double elapsed,int rate){
                bool auto=Style[RainOption.Quality]==3 && Style[RainOption.Scene]!=0 && Style[RainOption.Eco]==0,adaptive=Style[RainOption.Adaptive]!=0;
                if(!adaptive)rateFactor=1;
                if(!auto && !adaptive){ Period=0; return; }
                if(Period==0){ Period=now; Frames=0; RenderSeconds=0; }
                Frames++; RenderSeconds+=elapsed;
                if(now-Period<4) return;
                double fill=Frames/(rate*(now-Period));
                if(fill<.91 || RenderSeconds/Frames>.85/rate){
                    if(!(auto && Renderer.AdjustResolution(false)) && adaptive)
                        rateFactor=Math.Max(.5,rateFactor-.125);
                    Good=0;
                }else if(fill>.986 && RenderSeconds/Frames<.42/rate) {
                    if(++Good>=5){
                        if(adaptive && rateFactor<1)rateFactor+=.125;
                        else if(auto)Renderer.AdjustResolution(true);
                        Good=0;
                    }
                }else Good=0;
                Period=0;
            }
            public bool Paused,Detached;
            // The still Windows shows at the next sign-in: which look it has, and since when that look is settled.
            public string Still; public double StillAt;
            public void Attach(IntPtr host,IntPtr after,bool preview=false,RainRenderer shared=null)
            {
                Point p=ScreenBounds.Location;
                if(!preview && !ScreenToClient(host,ref p)) throw new InvalidOperationException("Desktop mapping failed");
                CreateHandle(new CreateParams { ClassName="STATIC",Caption="GlassWallpaper",Parent=host,
                    Style=0x4C000000,ExStyle=0x080000A0|(after==Zero?0:0x80000),
                    X=p.X,Y=p.Y,Width=Area.Width,Height=Area.Height });
                if(GetParent(Handle)!=host || (after!=Zero && !SetLayeredWindowAttributes(Handle,0,255,2)))
                    throw new InvalidOperationException("Wallpaper attachment refused");
                Renderer=new RainRenderer(Handle,shared) { IsPreview=preview };
                if(!SetWindowPos(Handle,after,p.X,p.Y,Area.Width,Area.Height,0x50))
                    throw new InvalidOperationException("Wallpaper positioning failed");
            }
            protected override void WndProc(ref Message m) {
                if(m.Msg==2 || m.Msg==0x82) Detached=true;
                if(m.Msg==0x84) { m.Result=new IntPtr(-1); return; }
                if(m.Msg==0x14) { m.Result=new IntPtr(1); return; }
                base.WndProc(ref m);
            }
            public void Dispose() {
                if(Renderer!=null) { Renderer.Dispose(); Renderer=null; }
                if(Handle!=Zero) DestroyHandle();
            }
        }
        void Refresh()
        {
            var targets=MonitorTarget.Inventory();
            if(targets.Count==0) return;
            Rectangle all=targets[0].Bounds;
            foreach(var t in targets) all=Rectangle.Union(all,t.Bounds);
            var config=settings.Rain;
            for(int i=views.Count-1;i>=0;i--) {
                var old=views[i];
                if(!config.Off.Contains(old.Id) && targets.Exists(t=>t.Key==old.Id)) continue;
                views.RemoveAt(i); old.Dispose();
            }
            foreach(var t in targets) {
                if(config.Off.Contains(t.Key)) continue;
                var v=views.Find(item=>item.Id==t.Key);
                bool added=v==null;
                if(added) v=new Surface { Id=t.Key };
                v.ScreenBounds=t.Bounds; v.Style=config.ForRender(t.Key); v.Scale=config.Mode==0?t.Scale:1;
                v.Area=config.Mode==2?new Rectangle(t.Bounds.X-all.X,t.Bounds.Y-all.Y,t.Bounds.Width,t.Bounds.Height):new Rectangle(Point.Empty,t.Bounds.Size);
                // Synchronized screens share time, only a span shares the camera.
                v.World=all.Size;
                if(added) {
                    views.Add(v); v.Attach(parent,after,false,views.Count>1?views[0].Renderer:warm!=null?warm.Renderer:null);
                } else if(DockNative.Bounds(v.Handle)!=t.Bounds) {
                    Point origin=t.Bounds.Location;
                    if(!ScreenToClient(parent,ref origin) ||
                       !SetWindowPos(v.Handle,Zero,origin.X,origin.Y,t.Bounds.Width,t.Bounds.Height,0x14))
                        throw new InvalidOperationException("Wallpaper realignment failed");
                }
                v.Renderer.TrainPanorama=config.Mode==2 && t.Bounds.Width<all.Width;
                if(!announced) { StudioStorage.Log("GlassWallpaper renderer: "+v.Renderer.Driver); announced=true; }
            }
        }
        const double Settled=6;
        // A new look is photographed once: on its very first frame, so that the live picture takes over from the
        // still without a jump, or else when nobody has changed the settings for a few seconds.
        bool StillDue(Surface v,double now)
        {
            int scene=v.Style[RainOption.Scene];
            bool daily=(scene==7 && v.Style[RainOption.Day]==3) || (scene==6 && v.Style[RainOption.RealTime]!=0);
            string name=Poster.Name(v.Id,v.Style.Encode()+"|"+tint+"|"+settings.Rain.Mode+"|"+v.Area+"|"+v.World+"|"+v.Scale+(daily?"|"+DateTime.Now.Hour/2:""));
            if(name!=v.Still) {
                bool first=v.Still==null && v.Time==0 && scene!=0 && scene!=5; // these two start empty
                v.Still=name; v.StillAt=Poster.Has(name)?-1:first?now:now+Settled;
                if(v.StillAt<0) ShowStills();
            }
            return v.StillAt>=0 && now>=v.StillAt;
        }
        Dictionary<string,string> Stills() {
            var all=new Dictionary<string,string>();
            foreach(var v in views) if(v.Still!=null) all[v.Id]=v.Still;
            return all;
        }
        void ShowStills() { Poster.ShowAsync(Stills()); }
        double nextStill;

        internal static Size SceneWorld(int mode,int scene,Size desktop,Size display)
        {
            return mode==2 || (mode==1 && scene==0) ? desktop : display;
        }
        internal static bool ShouldPause(int mode,bool busy,Rectangle active,Rectangle monitor)
        {
            return busy && (mode==2 || (mode==1 && active.IntersectsWith(monitor)));
        }
        [DllImport("user32")] static extern bool GetLastInputInfo(ref InputInfo last);
        [StructLayout(LayoutKind.Sequential)] struct InputInfo {public uint Size,Tick;}
        readonly Sound.PlaybackLevels sound=new Sound.PlaybackLevels();
        readonly SysStats meters=new SysStats();
        double nextMeters;
        bool idle;
        internal bool asleep;
        void Inputs(double now){
            bool audio=false,meter=false,dim=false;
            foreach(var v in views){
                if(v.Paused) continue;
                int scene=v.Style[RainOption.Scene];
                audio|=scene>=3 && scene<=5 && v.Style[RainOption.Audio]!=0;
                meter|=scene==4 && v.Style[RainOption.SystemLoad]!=0;
                dim|=v.Style[RainOption.Dim]!=0 || v.Style[RainOption.Adaptive]!=0;
            }
            sound.Update(audio,now);
            if(now<nextMeters)return;
            nextMeters=now+1;
            var last=new InputInfo{Size=8};
            idle=dim && GetLastInputInfo(ref last) && unchecked((uint)Environment.TickCount-last.Tick)>180000;
            if(meter) meters.SampleLoad();
            foreach(var v in views){
                bool reactive=v.Style[RainOption.SystemLoad]>0 && meter;
                v.Renderer.Load=reactive?.55f*v.Renderer.Load+.45f*meters.Cpu:0;
                v.Renderer.Memory=reactive && meters.RamTotal>0?(float)meters.RamUsed/meters.RamTotal:0;
                v.Renderer.Dim=idle && v.Style[RainOption.Dim]>0;
            }
        }
        readonly List<Rectangle> covers=new List<Rectangle>(), uncovered=new List<Rectangle>();
        // Subtract complete rectangles, not just sampled corners. Fail open on complex layouts.
        internal static bool Covered(Rectangle area,List<Rectangle> windows,List<Rectangle> gaps){
            if(area.Width<=0||area.Height<=0)return false;
            gaps.Clear(); gaps.Add(area);
            foreach(var win in windows){
                for(int i=gaps.Count-1;i>=0;i--){
                    Rectangle box=gaps[i],cut=Rectangle.Intersect(box,win);
                    if(cut.Width<=0||cut.Height<=0)continue;
                    gaps.RemoveAt(i);
                    if(cut.Top>box.Top)gaps.Add(Rectangle.FromLTRB(box.Left,box.Top,box.Right,cut.Top));
                    if(cut.Bottom<box.Bottom)gaps.Add(Rectangle.FromLTRB(box.Left,cut.Bottom,box.Right,box.Bottom));
                    if(cut.Left>box.Left)gaps.Add(Rectangle.FromLTRB(box.Left,cut.Top,cut.Left,cut.Bottom));
                    if(cut.Right<box.Right)gaps.Add(Rectangle.FromLTRB(cut.Right,cut.Top,box.Right,cut.Bottom));
                    if(gaps.Count>128)return false;
                }
                if(gaps.Count==0)return true;
            }
            return false;
        }
        internal static bool MostlyCovered(Rectangle area,List<Rectangle> gaps){
            if(gaps.Count==0 || gaps.Count>128 || area.Width<=0 || area.Height<=0)return false;
            long pixels=0;
            foreach(var gap in gaps)pixels+=(long)gap.Width*gap.Height;
            return pixels<=(long)area.Width*area.Height/5;
        }
        void CheckForeground()
        {
            var fg=DockNative.GetForegroundWindow();
            bool busy=DockNative.FullscreenInFront() || DockNative.GameInFront();
            Rectangle focus=Screen.FromHandle(fg).Bounds;
            if(!asleep && views.Exists(v=>v.Style[RainOption.Covered]!=0))DockNative.OpaqueWindows(covers);
            bool global=busy && views.Exists(v=>v.Style[RainOption.Pause]==2);
            bool zoomed=DockNative.IsZoomed(fg) && !DockNative.IsIconic(fg);
            foreach(var v in views) {
                Rectangle work=Screen.FromRectangle(v.ScreenBounds).WorkingArea;
                bool scan=!asleep && !global && v.Style[RainOption.Covered]!=0;
                bool hidden=scan && Covered(work,covers,uncovered);
                v.Sliver=scan && !hidden && MostlyCovered(work,uncovered);
                v.Paused=asleep || global || hidden || ShouldPause(v.Style[RainOption.Pause],busy,focus,v.ScreenBounds)
                    || (v.Style[RainOption.MaxPause]!=0 && zoomed && focus==v.ScreenBounds &&
                        DockNative.Bounds(fg).Contains(Screen.FromHandle(fg).WorkingArea));
                if(v.Paused){v.Last=v.Next=v.Period=0;v.Good=0;}
            }
        }
        [DllImport("user32")] static extern IntPtr GetAncestor(IntPtr h,int flags);
        [DllImport("user32")] static extern bool GetClientRect(IntPtr window,out Rectangle size);
        int unread;
        /// <summary>False while the file is just being replaced: keep the settings that are in use and ask again.</summary>
        bool ReadSettings()
        {
            try {
                string path=Settings.FilePath;
                Settings next=null;
                if(System.IO.File.Exists(path)) next=Settings.Read(path);
                else if(settings==null && ++unread>10) next=System.IO.File.Exists(path+".bak")?Settings.Read(path+".bak"):new Settings();
                if(next==null) return false;
                tint=Convert.ToInt32(next.GlassTint,16); settings=next; unread=0;
                return true;
            } catch(Exception ex) {
                if(unread++==0) Program.Log(ex);
                if(settings==null && unread>40) throw;
                return false;
            }
        }
        internal static Rectangle FitPreview(Size box,Size display)
        {
            if(display.Width<=0 || display.Height<=0) return new Rectangle(Point.Empty,box);
            double ratio=Math.Min((double)box.Width/display.Width,(double)box.Height/display.Height);
            int w=Math.Max(1,(int)Math.Round(display.Width*ratio));
            int h=Math.Max(1,(int)Math.Round(display.Height*ratio));
            return new Rectangle((box.Width-w)/2,(box.Height-h)/2,w,h);
        }
        public void Preview(Process owner,EventWaitHandle reload,EventWaitHandle stop,IntPtr panel,string id)
        {
            Size display=Size.Empty;
            using(var v=new Surface { Id=id }) {
                while(!stop.WaitOne(0) && !owner.HasExited && DockNative.ProcessId(panel)==owner.Id) {
                    Application.DoEvents();
                    if(reload.WaitOne(0) || settings==null) {
                        if(!ReadSettings()) { reload.Set(); stop.WaitOne(50); continue; }
                        v.Style=settings.Rain.ForRender(id);
                        var screens=MonitorTarget.Inventory();
                        var selected=screens.Find(t=>t.Key==id);
                        display=selected==null?Size.Empty:selected.Bounds.Size;
                        if(settings.Rain.Mode==2 && screens.Count>0) {
                            var desktop=screens[0].Bounds;
                            foreach(var screen in screens) desktop=Rectangle.Union(desktop,screen.Bounds);
                            display=desktop.Size;
                        }
                    }
                    Rectangle size;
                    if(!GetClientRect(panel,out size)) break;
                    if(v.Detached) break;
                    if(asleep || DockNative.IsIconic(GetAncestor(panel,2)) || size.Width<2 || size.Height<2 || !IsWindowVisible(panel)) { v.Last=0; stop.WaitOne(320); continue; }
                    var box=v.Style[RainOption.Scene]!=0?FitPreview(size.Size,display):size;
                    size=new Rectangle(Point.Empty,box.Size);
                    if(v.Renderer==null) {
                        v.Area=size;
                        v.ScreenBounds=box;
                        v.Attach(panel,Zero,true);
                    } else if(v.ScreenBounds!=box) {
                        v.Area=size;
                        v.ScreenBounds=box;
                        SetWindowPos(v.Handle,Zero,box.X,box.Y,size.Width,size.Height,0x14);
                    }
                    Point mouse=Cursor.Position;
                    ScreenToClient(v.Handle,ref mouse);
                    v.Step(clock.Elapsed.TotalSeconds);
                    v.Renderer.TrainPanorama=settings.Rain.Mode==2;
                    v.Renderer.Frame(v.Style,tint,size,size.Size,1,v.Time,mouse,settings.LowPower);
                    stop.WaitOne(1000/Math.Min(15,v.Style.Rate(settings.LowPower)));
                }
            }
        }
        public void Loop(Process owner,EventWaitHandle reload,EventWaitHandle stop)
        {
            double check=0,focus=0,retry=0,sharedTime=0,sharedLast=0;
            bool synced=false;
            int failures=0;
            bool pending=true; double again=0,pause=.05;
            bool stills=Poster.Possible;
            double tidy=10;   // pictures and shaders are loaded by then
            using(var pacer=new WallpaperPacer())
            while(!stop.WaitOne(0)) {
                Application.DoEvents();
                double now=clock.Elapsed.TotalSeconds;
                try {
                    if(reload.WaitOne(0)) { pending=true; again=0; pause=.05; }
                    bool refresh=pending && now>=again && ReadSettings();
                    if(refresh) pending=false;
                    else if(pending && now>=again) { again=now+pause; pause=Math.Min(5,pause*1.5); }
                    if(settings==null) { if(owner.HasExited) break; pause=.05; stop.WaitOne(50); continue; }
                    if(refresh) {
                        if(!settings.Rain.Enabled) break;
                        check=focus=0;
                    }
                    // Explorer can destroy its child HWNDs between the slower shell checks.
                    // Rebuild on the render thread before binding any obsolete device context.
                    if(views.Count>0 && views.Exists(v=>v.Detached || v.Handle==Zero)) { Dispose(); check=focus=0; }
                    if(now>=check) {
                        if(owner.HasExited) break;
                        check=now+1;
                        if(!Locate(now>=retry && parent==Zero)) {
                            if(views.Count>0) Dispose();
                            Warm();
                            // Looking for Explorer's window costs next to nothing; every pause here is a visible one.
                            if(now<30) check=now+.05;
                            if(now>=retry) { if(retry==0) StudioStorage.Log("GlassWallpaper waiting for desktop host");
                                // Explorer can appear after our logon trigger. Probe briefly, then back off.
                                retry=now+(now<30?.4:5); }
                        } else {
                            retry=0;
                            if(views.Exists(v=>v.Handle==Zero || GetParent(v.Handle)!=parent || !IsWindowVisible(v.Handle))) {
                                Dispose(); continue;
                            }
                            if(refresh || views.Count==0) { Refresh(); focus=0; tidy=now+10; }
                        }
                    }
                    if(views.Count>0 && now>=tidy) { tidy=double.MaxValue; Memory.Release(); }
                    if(now>=focus) { CheckForeground(); focus=now+.35; }
                    Inputs(now);
                    double deadline=views.Count==0?Math.Min(focus,check):focus;
                    if(pending) deadline=Math.Min(deadline,again);
                    // Shaders count in single precision: after a day in view motion gets jerky. Start over while nobody
                    // can see it. Matrix (0) and Fluid (5) build up from an empty picture and are left alone.
                    if(views.Count>0 && views.TrueForAll(v=>v.Paused && v.Style[RainOption.Scene]!=0 && v.Style[RainOption.Scene]!=5) &&
                       (sharedTime>7200 || views.Exists(v=>v.Time>7200))) {
                        foreach(var v in views) v.Time=0;
                        sharedTime=0;
                    }
                    // A covered span must rejoin the same time axis as its visible neighbours.
                    if(settings.Rain.Mode!=0){
                        if(!synced && views.Count>0)sharedTime=views[0].Time;
                        synced=true;
                        if(views.Exists(item=>!item.Paused)){
                            if(sharedLast>0)sharedTime+=Math.Min(.25,now-sharedLast);
                            sharedLast=now;
                        }else sharedLast=0;
                    }else{
                        if(synced)foreach(var item in views)item.Renderer.Clock=item.Renderer.Clock.Copy();
                        synced=false;sharedLast=0;
                    }
                    foreach(var v in views) {
                        if(v.Paused) continue;
                        if(now>=v.Next) {
                            if(v.Detached || v.Handle==Zero || GetParent(v.Handle)!=parent) {
                                v.Detached=true; deadline=now; break;
                            }
                            Point mouse=v.Style[RainOption.Mouse]==1?Cursor.Position:Point.Empty;
                            var bounds=v.ScreenBounds;
                            mouse.Offset(-bounds.X,-bounds.Y);
                            if(synced){
                                v.Time=sharedTime;v.Last=now;
                                v.Renderer.Clock=views[0].Renderer.Clock;
                            }else v.Step(now);
                            v.Renderer.Bass=sound.Bass; v.Renderer.Volume=sound.Volume;
                            double started=clock.Elapsed.TotalSeconds;
                            int[] still=null; var area=v.Area;
                            Action keep=null;
                            if(stills && (v.Still==null || now>=nextStill) && !v.Renderer.Dim && StillDue(v,now)) keep=()=>still=RainRenderer.Pixels(area.Size);
                            v.Renderer.Frame(v.Style,tint,v.Area,SceneWorld(settings.Rain.Mode,v.Style[RainOption.Scene],v.World,bounds.Size),v.Scale,v.Time,mouse,settings.LowPower,keep);
                            if(still!=null) { v.StillAt=-1; Poster.SaveAsync(v.Still,still,area.Size,Stills()); }
                            int rate=v.Rate(settings.LowPower,idle);
                            v.Tune(now,clock.Elapsed.TotalSeconds-started,rate);
                            if(!firstFrame) {
                                firstFrame=true;
                                StudioStorage.Log("GlassWallpaper first frame after "+clock.ElapsedMilliseconds+" ms");
                            }
                            double interval=1.0/rate;
                            v.Next=Math.Max(now,v.Next+interval);
                            if(v.Next<=now) v.Next=now+interval;
                        }
                        deadline=Math.Min(deadline,v.Next);
                    }
                    if(views.Count>0) { failures=0; if(now>=nextStill) nextStill=now+2; if(warm!=null && firstFrame) Cool(); }
                    pacer.Wait(deadline-clock.Elapsed.TotalSeconds);
                } catch(Exception ex) {
                    // A shell replacement can race the bind/swap. A genuine GL error with a
                    // live parent retains the bounded retry budget and the complete exception.
                    if(views.Exists(v=>v.Renderer!=null && (v.Detached || v.Handle==Zero || GetParent(v.Handle)!=parent))){
                        StudioStorage.Log("Wallpaper host removed during frame, reconnecting");
                        Dispose(); check=focus=0; stop.WaitOne(120); continue;
                    }
                    Program.Log(ex); Dispose();
                    if(++failures>=6) throw;   // the main process starts a fresh one after a while
                    check=0; stop.WaitOne(250<<failures);
                }
            }
        }
        public void Dispose() {
            sound.Dispose(); Cool();
            foreach(var v in views) v.Dispose();
            views.Clear(); parent=after=worker=Zero;
        }
    }
}
