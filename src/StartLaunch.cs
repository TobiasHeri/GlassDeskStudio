using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GlassDesk
{
    // Bound to the UI thread. A newer launch supersedes any pending placement.
    internal sealed class StartLaunch
    {
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        struct LaunchInfo {
            public int Size,Mask;
            public IntPtr Owner;
            public string Verb,File,Parameters,Directory;
            public int Show;
            public IntPtr Instance,IdList,Class,ClassKey;
            public uint HotKey;
            public IntPtr Monitor,Process;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct Placement {
            public int Size,Flags,Show;
            public Point Min,Max;
            public DockNative.RECT Normal;
        }
        [DllImport("shell32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool ShellExecuteEx(ref LaunchInfo info);
        [DllImport("kernel32.dll")] static extern uint GetProcessId(IntPtr process);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(Point point,int flags);
        [DllImport("user32.dll")] static extern bool GetWindowPlacement(IntPtr window,ref Placement placement);

        [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h,int command);
        [DllImport("shlwapi.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
        static extern int AssocQueryStringW(uint flags,uint kind,string extension,string verb,
            System.Text.StringBuilder result,ref uint length);

        internal static string Association(string extension,uint kind)
        {
            if(string.IsNullOrEmpty(extension) || extension.Length>128) return null;
            var text=new System.Text.StringBuilder(2048);
            uint length=(uint)text.Capacity;
            return AssocQueryStringW(0,kind,extension,null,text,ref length)==0 ? text.ToString() : null;
        }

        internal static bool DocumentTitle(string title,string name)
        {
            if(string.IsNullOrEmpty(title) || string.IsNullOrEmpty(name)) return false;
            title=title.TrimStart('*',' ');
            foreach(string token in new[]{name,Path.GetFileNameWithoutExtension(name)}) {
                if(string.IsNullOrEmpty(token)) continue;
                if(title.Equals(token,StringComparison.OrdinalIgnoreCase)) return true;
                foreach(string separator in new[]{" - "," — "," – "," | "})
                    if(title.StartsWith(token+separator,StringComparison.OrdinalIgnoreCase) ||
                       title.EndsWith(separator+token,StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        const string Apps=@"shell:AppsFolder\";
        static StartLaunch current;
        readonly Timer watch=new Timer {Interval=100};
        readonly HashSet<IntPtr> before;
        readonly string exe,model,document;
        readonly Screen screen;
        readonly IntPtr previous;
        readonly int started;
        uint pid;
        IntPtr candidate;
        int stable;

        internal static void Cancel() {
            if(current==null) return;
            current.watch.Dispose();
            current=null;
        }
        internal static void Open(StartEntry item,Screen target,string arguments=null) {
            Cancel();
            var job=new StartLaunch(item,target,arguments);
            if(Screen.AllScreens.Length<2) {job.watch.Dispose(); return;}
            current=job;
            job.watch.Tick+=job.Check;
            job.watch.Start();
        }
        StartLaunch(StartEntry item,Screen target,string arguments) {
            screen=target;
            before=new HashSet<IntPtr>(DockNative.AppWindows());
            previous=DockNative.GetForegroundWindow();
            string path=item.Path;
            if(path.StartsWith(Apps,StringComparison.OrdinalIgnoreCase)) {
                model=path.Substring(Apps.Length);
                exe=item.Executable;
            }
            else if(path.StartsWith("ms-settings:",StringComparison.OrdinalIgnoreCase))
                exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),@"ImmersiveControlPanel\SystemSettings.exe");
            else if(path.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase)) exe=DockNative.LinkTarget(path);
            else if(path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)) exe=path;
            else if(item.Kind=="file" && Screen.AllScreens.Length>1) {
                // Resolve the registered handler only for window matching. The shell
                // opens the original document, including its normal verb and prompts.
                document=Path.GetFileName(path);
                string extension=Path.GetExtension(path);
                exe=Association(extension,2); // ASSOCSTR_EXECUTABLE
                model=Association(extension,21); // ASSOCSTR_APPID
            }
            var r=target.Bounds;
            var info=new LaunchInfo {Size=Marshal.SizeOf(typeof(LaunchInfo)),File=path,Parameters=arguments,Show=1,
                Mask=0x00200000 | 0x40 | (item.Kind=="file" ? 0 : 0x400), // Keep Windows Open With for documents.
                Monitor=MonitorFromPoint(new Point(r.Left+r.Width/2,r.Top+r.Height/2),2)};
            try {
                if(!ShellExecuteEx(ref info)) throw new Win32Exception(Marshal.GetLastWin32Error());
                if(info.Process!=IntPtr.Zero) pid=GetProcessId(info.Process);
            } finally { if(info.Process!=IntPtr.Zero) CloseHandle(info.Process); }
            started=Environment.TickCount;
        }

        bool Matches(IntPtr h,bool fresh,bool focus) {
            if(DockNative.Ours(h) || DockNative.IsIconic(h)) return false;
            if(pid!=0 && fresh && DockNative.ProcessId(h)==pid) return true;
            if(!focus || DockNative.ClassOf(h)=="#32770") return false;
            if(document!=null) {
                // Reused editors may open a new tab without creating a new HWND.
                if(!fresh && !DocumentTitle(DockNative.Title(h),document)) return false;
            } else if(!fresh && (h==previous || unchecked((uint)(Environment.TickCount-started))>1800)) return false;
            var child=Native.FindWindowEx(h,IntPtr.Zero,"Windows.UI.Core.CoreWindow",null);
            string id;
            string path=TrayApps.Identity((int)DockNative.ProcessId(child==IntPtr.Zero?h:child),out id);
            if(!string.IsNullOrEmpty(model) && model.Equals(id,StringComparison.OrdinalIgnoreCase)) return true;
            if(document!=null && fresh && string.IsNullOrEmpty(exe) && string.IsNullOrEmpty(model)
                && DocumentTitle(DockNative.Title(h),document)) return true;
            if(string.IsNullOrEmpty(exe)) return false;
            if(exe.Equals(path,StringComparison.OrdinalIgnoreCase)) {
                // Explorer hosts many unrelated folders in the same process.
                return !path.EndsWith(@"\explorer.exe",StringComparison.OrdinalIgnoreCase) || fresh;
            }
            if(document!=null) return false;
            // Modern Windows launches command-line programs in a new Terminal host.
            string name=Path.GetFileName(exe).ToLowerInvariant();
            return fresh && unchecked((uint)(Environment.TickCount-started))<2500 && (name=="powershell.exe" || name=="pwsh.exe" || name=="cmd.exe")
                && DockNative.ClassOf(h)=="CASCADIA_HOSTING_WINDOW_CLASS"
                && path.EndsWith(@"\WindowsTerminal.exe",StringComparison.OrdinalIgnoreCase);
        }

        void Check(object sender,EventArgs e) {
            if(current!=this) return;
            try {
                uint elapsed=unchecked((uint)(Environment.TickCount-started));
                if(elapsed>6500) {Cancel(); return;}
                if(elapsed>1800 && watch.Interval<250) watch.Interval=250;
                var fg=DockNative.GetForegroundWindow();
                var windows=DockNative.AppWindows();
                IntPtr found=IntPtr.Zero;
                foreach(var h in windows) {
                    if(!Matches(h,!before.Contains(h),h==fg)) continue;
                    if(h==fg) {found=h;break;}
                    if(found!=IntPtr.Zero) {found=IntPtr.Zero;break;}
                    found=h;
                }
                if(found==IntPtr.Zero || found!=candidate) {candidate=found;stable=0;return;}
                if(++stable<2) return;
                if(Screen.FromHandle(found).DeviceName==screen.DeviceName) {Cancel();return;}
                var live=Array.Find(Screen.AllScreens,t=>t.DeviceName==screen.DeviceName && t.Bounds==screen.Bounds);
                if(live!=null && !DockNative.FullscreenWindow(found)) Place(found,live);
                Cancel();
            } catch(Exception ex) {Cancel();Program.Log(ex);}
        }

        internal static Rectangle Fit(Size size,Rectangle work) {
            int width=Math.Min(size.Width,work.Width),height=Math.Min(size.Height,work.Height);
            return new Rectangle(work.Left+(work.Width-width)/2,work.Top+(work.Height-height)/2,width,height);
        }
        internal static void Place(IntPtr h,Screen target) {
            var p=new Placement {Size=Marshal.SizeOf(typeof(Placement))};
            if(!GetWindowPlacement(h,ref p) || DockNative.IsIconic(h)) return;
            var size=new Size(p.Normal.Right-p.Normal.Left,p.Normal.Bottom-p.Normal.Top);
            if(size.Width<1 || size.Height<1) return;
            var rect=Fit(size,target.WorkingArea);
            // Queue restore, placement and maximize on the receiving thread.
            // Use physical screen coordinates for SetWindowPos (workspace
            // offsets from GetWindowPlacement are used only to get the size).
            bool maximized=DockNative.IsZoomed(h);
            if(maximized && !ShowWindowAsync(h,9)) return;
            bool queued=Native.SetWindowPos(h,IntPtr.Zero,rect.Left,rect.Top,rect.Width,rect.Height,
                Native.SWP_NOZORDER | Native.SWP_NOACTIVATE | 0x4000 /*ASYNCWINDOWPOS*/);
            if(maximized) ShowWindowAsync(h,3);
            if(!queued && DockNative.IsWindow(h)) StudioStorage.Log("Glass Start: target window declined placement");
        }
    }
}
