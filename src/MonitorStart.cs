using System;
using System.Runtime.InteropServices;

namespace GlassDesk
{
    // Explorer's optional immersive shell services. Only ask on a user click.
    internal static class MonitorStart
    {
        [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr window, uint flags);

        [ComImport, Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Services {
            void QueryService(ref Guid service, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object value);
        }
        [ComImport, Guid("4d4c1e64-e410-4faa-bafa-59ca069bfec2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Monitors {
            void Count(out uint n);
            void Connected(out uint n);
            void At(uint index,out IntPtr monitor);
            void FromHandle(IntPtr handle,out IntPtr monitor);
        }
        [ComImport, Guid("d8d60399-a0f1-f987-5551-321fd1b49864"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Launcher {
            void ShowView(int source,int flags);
            void Dismiss(int source);
            void DismissToDesktop(int source);
            void DismissImmediately();
            void Visible(out int visible);
            void Press(int source,int dismiss);
            void Foreground();
            void Connect(IntPtr monitor);
        }
        static object Service(Services shell,string key,Type type)
        {
            object result;
            Guid id = new Guid(key), iid = type.GUID;
            shell.QueryService(ref id,ref iid,out result);
            return result;
        }

        internal static bool Request(IntPtr dock,bool probe)
        {
            IntPtr handle = MonitorFromWindow(dock,0);
            if (handle == IntPtr.Zero) return false;
            object shell=null, manager=null, start=null;
            IntPtr monitor=IntPtr.Zero;
            try {
                shell=Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("C2F03A33-21F5-47FA-B4BB-156362A2F239")));
                manager=Service((Services)shell,"47094e3a-0cf2-430f-806f-cf9e4f0f12dd",typeof(Monitors));
                ((Monitors)manager).FromHandle(handle,out monitor);
                if(monitor==IntPtr.Zero) return false;
                start=Service((Services)shell,"6f86e01c-c649-4d61-be23-f1322ddeca9d",typeof(Launcher));
                var launcher=(Launcher)start;
                int visible;
                launcher.Visible(out visible);
                if(!probe) {
                    if(visible==0) launcher.Connect(monitor);
                    launcher.Press(11,2);
                }
                return true;
            } catch(Exception ex) {
                Program.Log(ex);
                return false;
            } finally {
                if(monitor!=IntPtr.Zero) Marshal.Release(monitor);
                if(start!=null) Marshal.ReleaseComObject(start);
                if(manager!=null) Marshal.ReleaseComObject(manager);
                if(shell!=null) Marshal.ReleaseComObject(shell);
            }
        }
    }
}
