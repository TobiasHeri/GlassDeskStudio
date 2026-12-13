using System;
using System.Runtime.InteropServices;

namespace GlassDesk
{
    // One timer per rendering thread, shared by all monitors. No system-wide timer resolution change.
    internal sealed class WallpaperPacer : IDisposable
    {
        [DllImport("kernel32",EntryPoint="CreateWaitableTimerExW")]
        static extern IntPtr CreateTimer(IntPtr security,IntPtr name,uint flags,uint access);
        [DllImport("kernel32")] static extern bool SetWaitableTimer(IntPtr timer,ref long due,int period,IntPtr callback,IntPtr arg,bool resume);
        [DllImport("kernel32")] static extern bool CloseHandle(IntPtr handle);
        [DllImport("user32")] static extern uint MsgWaitForMultipleObjectsEx(uint count,ref IntPtr handle,uint timeout,uint mask,uint flags);
        IntPtr timer=CreateTimer(IntPtr.Zero,IntPtr.Zero,2,0x100002);
        public void Wait(double seconds)
        {
            if(seconds<=0) return;
            uint ms=(uint)Math.Ceiling(seconds*1000);
            if(timer!=IntPtr.Zero && seconds<.05) {
                long due=-Math.Max(1L,(long)(seconds*10000000));
                if(SetWaitableTimer(timer,ref due,0,IntPtr.Zero,IntPtr.Zero,false)) {
                    if(MsgWaitForMultipleObjectsEx(1,ref timer,ms+3,0x4ff,4)!=uint.MaxValue) return;
                }
                Dispose();
            }
            MsgWaitForMultipleObjectsEx(0,ref timer,ms,0x4ff,4);
        }
        public void Dispose() {
            if(timer!=IntPtr.Zero) { CloseHandle(timer); timer=IntPtr.Zero; }
        }
    }
}
