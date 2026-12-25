using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace GlassDesk
{
    internal static class TaskbarVisibility
    {
        const string Original = "GlassDeskStudio.Taskbar.Original.v1";
        static readonly IntPtr Hidden = new IntPtr(1), Visible = new IntPtr(2);
        const uint ObjectShow = 0x8002;
        delegate void WindowEvent(IntPtr hook, uint type, IntPtr window, int obj, int child, uint thread, uint time);
        // A capture overlay can make Explorer show several taskbars in a burst.
        // Keep the event queue independent of rendering and modal UI work.
        static readonly object gate = new object();
        static Listener listener;
        sealed class Listener
        {
            internal readonly uint Owner;
            System.Windows.Forms.Control pump;
            internal Listener(uint owner) { Owner=owner; }
            internal void Start()
            {
                new System.Threading.Thread(Run) { IsBackground=true, Name="Studio taskbar events" }.Start();
            }
            internal void Stop()
            {
                if (pump!=null) pump.BeginInvoke(new Action(System.Windows.Forms.Application.ExitThread));
            }
            void Run()
            {
                IntPtr show=IntPtr.Zero, location=IntPtr.Zero;
                WindowEvent callback=OnEvent;
                try {
                    using(var control=new System.Windows.Forms.Control()) {
                        control.CreateControl();
                        lock(gate) {
                            if(listener!=this) return;
                            pump=control;
                            show=SetWinEventHook(ObjectShow,ObjectShow,IntPtr.Zero,callback,Owner,0,2);
                            // LOCATIONCHANGE also covers taskbars sliding back from an edge.
                            location=SetWinEventHook(0x800B,0x800B,IntPtr.Zero,callback,Owner,0,2);
                            if(show==IntPtr.Zero && location==IntPtr.Zero)
                                throw new Win32Exception(Marshal.GetLastWin32Error());
                        }
                        System.Windows.Forms.Application.Run();
                    }
                } catch(Exception ex) { Program.Log(ex); }
                finally {
                    lock(gate) { pump=null; if(listener==this) listener=null; }
                    if(show!=IntPtr.Zero) UnhookWinEvent(show);
                    if(location!=IntPtr.Zero) UnhookWinEvent(location);
                    GC.KeepAlive(callback);
                }
            }
            void OnEvent(IntPtr hook,uint type,IntPtr window,int obj,int child,uint thread,uint time)
            {
                if(window==IntPtr.Zero || obj!=0 || child!=0 || !Native.IsWindowVisible(window)) return;
                try {
                    if(GetProp(window,Original)==IntPtr.Zero) return;
                    lock(gate) {
                        // Never enqueue a hide after restoration starts.
                        if(listener==this && DockNative.ProcessId(window)==Owner && Native.IsWindowVisible(window))
                            SetVisibility(window,false);
                    }
                } catch(Exception ex) { Program.Log(ex); }
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool SetProp(IntPtr window, string name, IntPtr value);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr GetProp(IntPtr window, string name);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr RemoveProp(IntPtr window, string name);
        [DllImport("user32.dll", SetLastError = true)]
        static extern bool ShowWindowAsync(IntPtr window, int command);
        [DllImport("user32.dll")]
        static extern IntPtr SetWinEventHook(uint first, uint last, IntPtr module, WindowEvent callback, uint pid, uint thread, uint flags);
        [DllImport("user32.dll")]
        static extern bool UnhookWinEvent(IntPtr hook);

        internal static List<IntPtr> Windows()
        {
            var windows = new List<IntPtr>();
            var primary = DockNative.Taskbar();
            if (primary == IntPtr.Zero) return windows;
            windows.Add(primary);
            var owner = DockNative.ProcessId(primary);
            var window = IntPtr.Zero;
            while ((window = Native.FindWindowEx(IntPtr.Zero, window, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero)
                if (DockNative.ProcessId(window) == owner) windows.Add(window);
            return windows;
        }

        internal static void Suppress()
        {
            var windows=Windows();
            if(windows.Count==0) return;
            uint owner=DockNative.ProcessId(windows[0]);
            if(owner==0) return;
            lock(gate) {
                if(listener==null || listener.Owner!=owner) {
                    StopListening();
                    listener=new Listener(owner);
                    listener.Start();
                }
            }
            foreach (var window in windows) Hide(window);
        }

        static void Hide(IntPtr window)
        {
            bool visible = Native.IsWindowVisible(window);
            // While Explorer starts, its main taskbar exists for a moment before it is shown. That is not "hidden by
            // the user": remembering it like that would leave Windows without a taskbar after Studio closes.
            bool before = visible || window == DockNative.Taskbar();
            if (GetProp(window, Original) == IntPtr.Zero &&
                !SetProp(window, Original, before ? Visible : Hidden)) {
                if (DockNative.IsWindow(window)) throw new Win32Exception(Marshal.GetLastWin32Error());
                return;
            }
            Shield(window);
            Mask(window,false);
            if (visible) SetVisibility(window, false);
        }

        // Windows capture can replace the taskbar region before our SHOW event.
        // Protect only originally non-layered windows. Preserve unrelated style
        // bits and never take over a layered window owned by another utility.
        const int Layered=0x80000;
        const string AlphaKey=Original+".alpha";
        [DllImport("user32.dll")] static extern int GetWindowLongW(IntPtr h,int index);
        [DllImport("user32.dll")] static extern int SetWindowLongW(IntPtr h,int index,int value);
        [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h,uint key,byte alpha,uint flags);
        [DllImport("user32.dll")] static extern bool GetLayeredWindowAttributes(IntPtr h,out uint key,out byte alpha,out uint flags);

        internal static bool Shielded(IntPtr window)
        {
            uint key,flags; byte alpha;
            return GetLayeredWindowAttributes(window,out key,out alpha,out flags) && (flags&2)!=0 && alpha==0;
        }
        static void Shield(IntPtr window)
        {
            int style=GetWindowLongW(window,-20);
            bool owned=GetProp(window,AlphaKey)!=IntPtr.Zero;
            if((style&Layered)!=0 && (!owned || Shielded(window))) return;
            if(!owned && !SetProp(window,AlphaKey,Hidden)) return;
            if((style&Layered)==0) SetWindowLongW(window,-20,style|Layered);
            if(!SetLayeredWindowAttributes(window,0,0,2)) Unshield(window);
        }
        static bool Unshield(IntPtr window)
        {
            if(GetProp(window,AlphaKey)==IntPtr.Zero) return true;
            int style=GetWindowLongW(window,-20);
            if((style&Layered)!=0) {
                SetWindowLongW(window,-20,style&~Layered);
                if((GetWindowLongW(window,-20)&Layered)!=0) {
                    SetLayeredWindowAttributes(window,0,255,2);
                    return false;
                }
            }
            RemoveProp(window,AlphaKey);
            return true;
        }

        // SW_HIDE alone can lose one composited frame to the capture overlay.
        // Keep an empty paint/hit region while hidden. Store simple regions on
        // their HWND so the independent recovery process can undo the mask.
        const string MaskKey = Original+".mask";
        [StructLayout(LayoutKind.Sequential)] struct Box { public int L,T,R,B; }
        [DllImport("user32.dll")] static extern int GetWindowRgn(IntPtr window,IntPtr region);
        [DllImport("gdi32.dll")] static extern IntPtr CreateRectRgn(int l,int t,int r,int b);
        [DllImport("gdi32.dll")] static extern int GetRgnBox(IntPtr region,out Box box);

        internal static bool Masked(IntPtr window)
        {
            var r=CreateRectRgn(0,0,0,0);
            try { return GetWindowRgn(window,r)==1; }
            finally { Native.DeleteObject(r); }
        }

        static bool Mask(IntPtr window,bool restore)
        {
            int saved=GetProp(window,MaskKey).ToInt32();
            if(restore && saved==0) return true;
            var region=CreateRectRgn(0,0,0,0);
            if(region==IntPtr.Zero) return false;
            try {
                int kind=GetWindowRgn(window,region);
                if(restore) {
                    // If Explorer has since replaced the region, keep its new geometry.
                    if(kind==1) {
                        IntPtr prior=IntPtr.Zero;
                        if(saved==2) {
                            int[] coords=new int[4];
                            for(int i=0;i<4;i++) {
                                int value=GetProp(window,MaskKey+i).ToInt32();
                                if(value==0) return false;
                                coords[i]=value-1000000;
                            }
                            prior=CreateRectRgn(coords[0],coords[1],coords[2],coords[3]);
                            if(prior==IntPtr.Zero) return false;
                        }
                        if(Native.SetWindowRgn(window,prior,true)==0) {
                            if(prior!=IntPtr.Zero) Native.DeleteObject(prior);
                            return false;
                        }
                    }
                    RemoveProp(window,MaskKey);
                    for(int i=0;i<4;i++) RemoveProp(window,MaskKey+i);
                    return true;
                }
                if(kind==1 || kind==3) return true; // Never replace a complex Explorer region.
                if(kind==2) {
                    Box b;
                    if(GetRgnBox(region,out b)!=2) return false;
                    var coords=new[]{b.L,b.T,b.R,b.B};
                    for(int i=0;i<4;i++)
                        if(coords[i]<=-1000000 || coords[i]>=1000000 ||
                           !SetProp(window,MaskKey+i,new IntPtr(coords[i]+1000000))) return false;
                }
                if(!SetProp(window,MaskKey,new IntPtr(kind==2?2:1))) return false;
                var empty=CreateRectRgn(0,0,0,0);
                if(empty==IntPtr.Zero) return false;
                if(Native.SetWindowRgn(window,empty,true)!=0) return true;
                Native.DeleteObject(empty);
                return false;
            } finally { Native.DeleteObject(region); }
        }

        static void StopListening()
        {
            var previous=listener;
            listener=null;
            if(previous!=null) previous.Stop();
        }

        static void SetVisibility(IntPtr window, bool visible)
        {
            if (!ShowWindowAsync(window, visible ? 8 : 0) && DockNative.IsWindow(window) &&
                Native.IsWindowVisible(window) != visible)
                throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        internal static bool Restore()
        {
            lock(gate) StopListening();
            var windows = Windows();
            if (windows.Count == 0) return false;
            var pending = new Dictionary<IntPtr, bool>();
            foreach (var window in windows) {
                var original = GetProp(window, Original);
                if (original != Visible && original != Hidden) continue;
                bool visible = original == Visible;
                try {
                    bool restored=Mask(window,true);
                    restored &= Unshield(window);
                    SetVisibility(window,visible);
                    if(restored) pending.Add(window,visible);
                }
                catch (Win32Exception ex) { Program.Log(ex); }
            }
            // ShowWindowAsync may still have a queued hide. Queue the inverse first, then let Explorer drain it.
            if (pending.Count > 0) System.Threading.Thread.Sleep(80);
            foreach (var entry in pending)
                if (Native.IsWindowVisible(entry.Key) == entry.Value) RemoveProp(entry.Key, Original);
            foreach (var window in windows)
                if (GetProp(window, Original) != IntPtr.Zero) return false;
            return true;
        }
    }
}
