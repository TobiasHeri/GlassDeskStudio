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
            if (GetProp(window, Original) == IntPtr.Zero &&
                !SetProp(window, Original, visible ? Visible : Hidden)) {
                if (DockNative.IsWindow(window)) throw new Win32Exception(Marshal.GetLastWin32Error());
                return;
            }
            if (visible) SetVisibility(window, false);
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
                try { SetVisibility(window, visible); pending.Add(window, visible); }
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
