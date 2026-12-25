using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GlassDesk
{
    internal static class ShellRecovery
    {
        internal static string Instance {
            get {
                using (var identity = System.Security.Principal.WindowsIdentity.GetCurrent()) {
                    string instance = @"Local\GlassDeskStudio.Instance." + identity.User.Value;
                    string desktop = desktopName.Value;
                    return desktop == "DEFAULT" ? instance : instance + "." + DesktopKey(desktop);
                }
            }
        }
        internal static bool MainDesktop { get { return desktopName.Value == "DEFAULT"; } }
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        [DllImport("user32.dll")] static extern IntPtr GetThreadDesktop(uint thread);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool GetUserObjectInformation(IntPtr desktop, int index, StringBuilder value, int bytes, out int needed);

        static string DesktopKey(string desktop) { return BitConverter.ToString(Encoding.UTF8.GetBytes(desktop)).Replace("-", ""); }
        static readonly Lazy<string> desktopName = new Lazy<string>(delegate {
            var name = new StringBuilder(256);
            int needed;
            if (!GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()), 2, name, name.Capacity * 2, out needed))
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            return name.ToString().ToUpperInvariant();
        });

        // Shell state belongs to a Windows desktop, including when the next owner runs a portable copy.
        static readonly Lazy<string> journal = new Lazy<string>(delegate {
            using (var process = Process.GetCurrentProcess()) {
                string id = process.SessionId.ToString(CultureInfo.InvariantCulture) + "-" +
                    DesktopKey(desktopName.Value);
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GlassDesk Studio", "Shell", id);
            }
        });

        static string Record(string kind) { return Path.Combine(journal.Value, kind + ".restore"); }
        internal static bool FullTaskbarRestorePending { get { return File.Exists(Record("taskbars-all")); } }
        static void Quarantine(string path)
        {
            string saved = path + "." + Guid.NewGuid().ToString("N") + ".invalid";
            File.Move(path, saved);
            StudioStorage.Log("Invalid shell recovery record archived at " + saved);
        }
        static Process guard;
        static readonly object arming = new object();
        /// <summary>Starts the waiter while the rest of the program loads, so the first change need not wait for it.</summary>
        internal static void ArmAsync() { ThreadPool.QueueUserWorkItem(delegate { App.Safe("recovery process", Arm); }); }

        // Start the independent waiter before the first change to Explorer in this session.
        static void Arm() { lock (arming) StartGuard(); }
        static void StartGuard()
        {
            if (guard != null && !guard.HasExited) return;
            if (guard != null) guard.Dispose();
            string name = @"Local\GlassDeskStudio.Ready." + Guid.NewGuid().ToString("N");
            using (var ready = new EventWaitHandle(false, EventResetMode.AutoReset, name))
            using (var self = Process.GetCurrentProcess()) {
                var args = "--watch " + self.Id + " " + self.StartTime.ToUniversalTime().Ticks + " " + name;
                guard = Process.Start(new ProcessStartInfo(Application.ExecutablePath, args) { UseShellExecute = false, CreateNoWindow = true });
                if (!ready.WaitOne(8000)) {
                    guard.Dispose(); guard = null;
                    throw new IOException("Shell recovery process did not acknowledge startup.");
                }
            }
        }
        public static int Watch(string[] args)
        {
            try {
                using (var parent = Process.GetProcessById(int.Parse(args[1], CultureInfo.InvariantCulture)))
                using (var ready = EventWaitHandle.OpenExisting(args[3])) {
                    if (parent.StartTime.ToUniversalTime().Ticks != long.Parse(args[2], CultureInfo.InvariantCulture)) return 2;
                    var handle = parent.Handle;
                    ready.Set();
                    // From here on it only waits, for days: keep nothing in memory for that.
                    if (!parent.WaitForExit(4000)) { App.Safe("memory", Memory.Release); parent.WaitForExit(); }
                }
                // A new owner always recovers pending records before changing the shell.
                using (var mutex = new Mutex(false, Instance)) {
                    bool owns;
                    try { owns = mutex.WaitOne(0); } catch (AbandonedMutexException) { owns = true; }
                    if (owns) try {
                        Restore();
                    } finally { mutex.ReleaseMutex(); }
                }
                return 0;
            } catch (Exception ex) { StudioStorage.Log("Recovery waiter: " + ex); return 2; }
        }
        public static void SetIcons(bool hide)
        {
            string path = Record("icons");
            if (!hide) { RestoreIcons(); return; }
            bool? shown = Native.DesktopVisibility();
            if (!shown.HasValue || !shown.Value) return;
            Arm();
            if (!File.Exists(path)) StudioStorage.Replace(path, "visible", false);
            Native.SetDesktopIconsVisible(false);
        }
        static void RestoreIcons()
        {
            string path = Record("icons");
            if (!File.Exists(path)) return;
            if (File.ReadAllText(path) != "visible") { Quarantine(path); return; }
            Native.SetDesktopIconsVisible(true);
            if (Native.DesktopVisibility() == true) File.Delete(path);
        }
        public static void Taskbar(string mode)
        {
            string path = Record("taskbar");
            if (mode == "keep") { RestoreTaskbar(); return; }
            // Explorer's auto-hide preference applies to the whole desktop.
            if (Screen.AllScreens.Length != 1) { RestoreTaskbar(); return; }
            var bar = DockNative.Taskbar();
            if (bar == IntPtr.Zero) return;
            Arm();
            if (!File.Exists(path)) StudioStorage.Replace(path,
                (DockNative.TaskbarAutoHidden() ? "1" : "0") + (Native.IsWindowVisible(bar) ? "1" : "0"), false);
            DockNative.TaskbarAutoHide(true);
            DockNative.ShowMainTaskbar(mode != "hide");
        }
        public static void HoverTaskbar(bool hide)
        {
            if (File.Exists(Record("taskbar"))) DockNative.ShowMainTaskbar(!hide);
        }

        internal static void HideAllTaskbars()
        {
            var path = Record("taskbars-all");
            if (!File.Exists(path)) {
                if (TaskbarVisibility.Windows().Count == 0) return;
                RestoreLegacyTaskbar();
                if (File.Exists(Record("taskbar"))) return;
                Arm();
                StudioStorage.Replace(path, "window-properties-v1", false);
            }
            TaskbarVisibility.Suppress();
        }

        public static void RestoreTaskbar()
        {
            string path = Record("taskbars-all");
            if (File.Exists(path)) {
                if (File.ReadAllText(path) != "window-properties-v1") Quarantine(path);
                else if (TaskbarVisibility.Restore()) File.Delete(path);
            }
            RestoreLegacyTaskbar();
        }

        static void RestoreLegacyTaskbar()
        {
            string path = Record("taskbar");
            if (!File.Exists(path)) return;
            string v = File.ReadAllText(path);
            if (v != "00" && v != "01" && v != "10" && v != "11") { Quarantine(path); return; }
            IntPtr h = DockNative.Taskbar();
            if (h == IntPtr.Zero) return;
            DockNative.TaskbarAutoHide(v[0] == '1');
            DockNative.ShowMainTaskbar(v[1] == '1');
            if (DockNative.TaskbarAutoHidden() == (v[0] == '1') && Native.IsWindowVisible(h) == (v[1] == '1')) File.Delete(path);
        }
        public static void Restore()
        {
            try { RestoreTaskbar(); } finally { RestoreIcons(); }
        }
    }
}

