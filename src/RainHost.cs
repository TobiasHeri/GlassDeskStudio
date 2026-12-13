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
        internal bool Running { get { return child!=null && !child.HasExited; } }
        EventWaitHandle reload,stop;
        static string Signal(int pid) { return @"Local\GlassStudio.Rain."+pid; }
        public void Apply(Settings settings,IntPtr preview=default(IntPtr),string key=null)
        {
            if(preview==IntPtr.Zero && !settings.Rain.Enabled) { Dispose(); return; }
            if(child!=null && !child.HasExited) { reload.Set(); return; }
            Dispose();
            int pid=Process.GetCurrentProcess().Id;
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
                    if(args.Length==5) host.Preview(parent,reload,stop,new IntPtr(long.Parse(args[3])),args[4]);
                    else host.Loop(parent,reload,stop);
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
        [DllImport("user32")] static extern uint MsgWaitForMultipleObjectsEx(uint n,IntPtr handles,uint timeout,uint mask,uint flags);
        static readonly IntPtr Zero=IntPtr.Zero;
        IntPtr parent,after,worker;
        readonly List<Surface> views=new List<Surface>();
        Settings settings;
        int tint;
        bool announced,firstFrame;
        readonly Stopwatch clock=Stopwatch.StartNew();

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
            if(parent!=host || worker!=back || after!=z) Dispose();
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
            public double Next;
            public bool Paused;
            public void Attach(IntPtr host,IntPtr after,bool preview=false)
            {
                Point p=ScreenBounds.Location;
                if(!preview && !ScreenToClient(host,ref p)) throw new InvalidOperationException("Desktop mapping failed");
                CreateHandle(new CreateParams { ClassName="STATIC",Caption="GlassWallpaper",Parent=host,
                    Style=0x4C000000,ExStyle=0x080000A0|(after==Zero?0:0x80000),
                    X=p.X,Y=p.Y,Width=Area.Width,Height=Area.Height });
                if(GetParent(Handle)!=host || (after!=Zero && !SetLayeredWindowAttributes(Handle,0,255,2)))
                    throw new InvalidOperationException("Wallpaper attachment refused");
                Renderer=new RainRenderer(Handle);
                if(!SetWindowPos(Handle,after,p.X,p.Y,Area.Width,Area.Height,0x50))
                    throw new InvalidOperationException("Wallpaper positioning failed");
            }
            protected override void WndProc(ref Message m) {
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
            foreach(var t in targets) {
                if(config.Off.Contains(t.Key)) continue;
                var v=new Surface { Id=t.Key,ScreenBounds=t.Bounds,Style=config.For(t.Key),Scale=config.Mode==0?t.Scale:1 };
                v.Area=config.Mode==2?new Rectangle(t.Bounds.X-all.X,t.Bounds.Y-all.Y,t.Bounds.Width,t.Bounds.Height):new Rectangle(Point.Empty,t.Bounds.Size);
                v.World=config.Mode==2?all.Size:config.Mode==1?new Size(all.Width,all.Height):t.Bounds.Size;
                views.Add(v);
                v.Attach(parent,after);
                if(!announced) { StudioStorage.Log("GlassWallpaper renderer: "+v.Renderer.Driver); announced=true; }
            }
        }
        internal static bool ShouldPause(int mode,bool busy,Rectangle active,Rectangle monitor)
        {
            return busy && (mode==2 || (mode==1 && active.IntersectsWith(monitor)));
        }
        void CheckForeground()
        {
            var fg=DockNative.GetForegroundWindow();
            bool busy=DockNative.FullscreenInFront() || DockNative.GameInFront();
            Rectangle focus=Screen.FromHandle(fg).Bounds;
            bool global=busy && views.Exists(v=>v.Style[RainOption.Pause]==2);
            foreach(var v in views) v.Paused=global || ShouldPause(v.Style[RainOption.Pause],busy,focus,v.ScreenBounds);
        }
        [DllImport("user32")] static extern bool GetClientRect(IntPtr window,out Rectangle size);
        void ReadSettings()
        {
            settings=System.IO.File.Exists(Settings.FilePath)?Settings.Read(Settings.FilePath):new Settings();
            tint=Convert.ToInt32(settings.GlassTint,16);
        }
        void UpdateStyles()
        {
            foreach(var v in views) v.Style=settings.Rain.For(v.Id);
        }
        public void Preview(Process owner,EventWaitHandle reload,EventWaitHandle stop,IntPtr panel,string id)
        {
            using(var v=new Surface { Id=id }) {
                while(!stop.WaitOne(0) && !owner.HasExited && DockNative.ProcessId(panel)==owner.Id) {
                    Application.DoEvents();
                    if(reload.WaitOne(0) || settings==null) { ReadSettings(); v.Style=settings.Rain.For(id); }
                    Rectangle size;
                    if(!GetClientRect(panel,out size)) break;
                    if(size.Width<2 || size.Height<2 || !IsWindowVisible(panel)) { stop.WaitOne(120); continue; }
                    if(v.Renderer==null) {
                        v.Area=size;
                        v.ScreenBounds=new Rectangle(Point.Empty,size.Size);
                        v.Attach(panel,Zero,true);
                    } else if(v.Area!=size) {
                        v.Area=size;
                        SetWindowPos(v.Handle,Zero,0,0,size.Width,size.Height,0x14);
                    }
                    Point mouse=Cursor.Position;
                    ScreenToClient(panel,ref mouse);
                    v.Renderer.Frame(v.Style,tint,size,size.Size,1,clock.Elapsed.TotalSeconds,mouse,settings.LowPower);
                    stop.WaitOne(1000/Math.Min(24,v.Style.Rate(settings.LowPower)));
                }
            }
        }
        public void Loop(Process owner,EventWaitHandle reload,EventWaitHandle stop)
        {
            double check=0,focus=0,retry=0;
            int failures=0;
            while(!stop.WaitOne(0)) {
                Application.DoEvents();
                double now=clock.Elapsed.TotalSeconds;
                if(reload.WaitOne(0) || settings==null) {
                    var old=settings;
                    ReadSettings();
                    if(!settings.Rain.Enabled) break;
                    var targets=MonitorTarget.Inventory();
                    targets.RemoveAll(t=>settings.Rain.Off.Contains(t.Key));
                    if(old==null || old.Rain.Mode!=settings.Rain.Mode || targets.Count!=views.Count ||
                        targets.Exists(t=>!views.Exists(v=>v.Id==t.Key && v.ScreenBounds==t.Bounds &&
                            (settings.Rain.Mode!=0 || v.Scale==t.Scale)))) Dispose();
                    else UpdateStyles();
                    check=focus=0;
                }
                try {
                    if(now>=check) {
                        if(owner.HasExited) break;
                        check=now+1;
                        if(!Locate(now>=retry && parent==Zero)) {
                            Dispose();
                            if(now<6) check=now+.2;
                            if(now>=retry) { if(retry==0) StudioStorage.Log("GlassWallpaper waiting for desktop host");
                                // Explorer can appear after our logon trigger. Probe briefly, then back off.
                                retry=now+(now<6?1:5); }
                        } else {
                            retry=0;
                            if(views.Exists(v=>v.Handle==Zero || GetParent(v.Handle)!=parent || !IsWindowVisible(v.Handle))) {
                                Dispose(); continue;
                            }
                            if(views.Count==0) { Refresh(); focus=0; }
                        }
                    }
                    if(now>=focus) { CheckForeground(); focus=now+.35; }
                    double wait=.1;
                    foreach(var v in views) {
                        if(v.Paused) continue;
                        if(now>=v.Next) {
                            Point mouse=v.Style[RainOption.Mouse]==1?Cursor.Position:Point.Empty;
                            mouse.Offset(-v.ScreenBounds.X,-v.ScreenBounds.Y);
                            v.Renderer.Frame(v.Style,tint,v.Area,v.World,v.Scale,now,mouse,settings.LowPower);
                            if(!firstFrame) {
                                firstFrame=true;
                                StudioStorage.Log("GlassWallpaper first frame after "+clock.ElapsedMilliseconds+" ms");
                            }
                            double interval=1.0/v.Style.Rate(settings.LowPower);
                            v.Next=Math.Max(now,v.Next+interval);
                            if(v.Next<=now) v.Next=now+interval;
                        }
                        wait=Math.Min(wait,v.Next-clock.Elapsed.TotalSeconds);
                    }
                    if(views.Count>0) failures=0;
                    MsgWaitForMultipleObjectsEx(0,Zero,(uint)Math.Max(1,Math.Ceiling(wait*1000)),0x4ff,4);
                } catch(Exception ex) {
                    Program.Log(ex); Dispose();
                    if(++failures>=3) throw;
                    check=0; stop.WaitOne(500);
                }
            }
        }
        public void Dispose() {
            foreach(var v in views) v.Dispose();
            views.Clear(); parent=after=worker=Zero;
        }
    }
}
