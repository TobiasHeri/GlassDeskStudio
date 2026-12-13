using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GlassDesk {
    internal sealed class WallpaperPower : NativeWindow,IDisposable {
        [DllImport("user32",SetLastError=true)] static extern IntPtr RegisterPowerSettingNotification(IntPtr h,ref Guid setting,int flags);
        [DllImport("user32")] static extern bool UnregisterPowerSettingNotification(IntPtr subscription);
        [DllImport("wtsapi32",SetLastError=true)] static extern bool WTSRegisterSessionNotification(IntPtr h,int flags);
        [DllImport("wtsapi32")] static extern bool WTSUnRegisterSessionNotification(IntPtr h);
        readonly Action<bool> update;
        readonly IntPtr subscription;
        readonly bool session;
        bool displayOff,locked,suspend;
        internal WallpaperPower(Action<bool> change){
            update=change;
            CreateHandle(new CreateParams {Caption="GlassWallpaper power",ExStyle=128});
            Guid display=new Guid("6FE69556-704A-47A0-8F24-C28D936FDA47");
            subscription=RegisterPowerSettingNotification(Handle,ref display,0);
            if(subscription==IntPtr.Zero) Program.Log(new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error()));
            session=WTSRegisterSessionNotification(Handle,0);
            if(!session) Program.Log(new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error()));
        }
        protected override void WndProc(ref Message m) {
            int op=unchecked((int)m.WParam.ToInt64());
            if(m.Msg==0x2b1 && (op==7 || op==8))locked=op==7;
            if(m.Msg==0x218){
                if(op==4 || op==7 || op==18)suspend=op==4;
                if(op==0x8013 && m.LParam!=IntPtr.Zero && Marshal.ReadInt32(m.LParam,16)==4)
                    displayOff=Marshal.ReadInt32(m.LParam,20)==0;
            }
            if(m.Msg==0x2b1 || m.Msg==0x218)update(displayOff||locked||suspend);
            base.WndProc(ref m);
        }
        public void Dispose(){
            if(session) WTSUnRegisterSessionNotification(Handle);
            if(subscription!=IntPtr.Zero) UnregisterPowerSettingNotification(subscription);
            DestroyHandle();
        }
    }
}
