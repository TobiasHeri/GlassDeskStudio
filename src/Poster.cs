// A still of the live wallpaper, handed to Windows as its own desktop picture. Windows paints it the moment the
// desktop appears, long before any program can run, so signing in never shows a different picture first.
// What Windows showed before is written down first and put back when the live wallpaper is turned off.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace GlassDesk
{
    internal static class Poster
    {
        [ComImport, Guid("C2CF3110-460E-4fc1-B9D0-8A1C0C9CC4BD")] class DesktopWallpaperCo { }
        [ComImport, Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDesktopWallpaper
        {
            void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitor, [MarshalAs(UnmanagedType.LPWStr)] string file);
            [return: MarshalAs(UnmanagedType.LPWStr)] string GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitor);
            [return: MarshalAs(UnmanagedType.LPWStr)] string GetMonitorDevicePathAt(uint index);
            uint GetMonitorDevicePathCount();
            void GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)] string monitor, out DockNative.RECT rect);
            void SetBackgroundColor(uint color);
            uint GetBackgroundColor();
            void SetPosition(int position);
            int GetPosition();
        }
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool SystemParametersInfo(int action, int param, string value, int update);
        const int Fill = 4;

        static string Folder { get { return Path.Combine(StudioStorage.Root, "Poster"); } }
        static string Record { get { return Path.Combine(Folder, "original.ini"); } }
        static string Picture { get { return Path.Combine(Folder, "original.jpg"); } }
        // Portable copies and private desktops (tests) must never touch the user's Windows settings.
        static bool Allowed { get { return Native.IsWindows && !StudioStorage.Portable && ShellRecovery.MainDesktop; } }
        /// <summary>Whether this process may take a still at all (tests set the variable to get files, never a change to Windows).</summary>
        internal static bool Possible { get { return Allowed || Environment.GetEnvironmentVariable("GLASSDESK_TEST_STILLS") == "1"; } }
        /// <summary>The newest still of the live wallpaper, or null.</summary>
        internal static string CurrentStill()
        {
            string test = Environment.GetEnvironmentVariable("GLASSDESK_START_PICTURE"); if (!string.IsNullOrEmpty(test)) return test;
            if (!Active) return null;
            string best = null; DateTime at = DateTime.MinValue;
            foreach (string file in Directory.GetFiles(Folder, "still-*.jpg")) { var when = File.GetLastWriteTimeUtc(file); if (when > at) { at = when; best = file; } }
            return best;
        }
        internal static bool Active { get { return File.Exists(Record); } }

        // ---- what the rest of the app should treat as "the Windows wallpaper" ----
        static int readAt; static bool readOnce; static string style, picture;
        static void Read()
        {
            int now = Environment.TickCount;
            if (readOnce && unchecked((uint)(now - readAt)) < 1000) return;
            readOnce = true; readAt = now; style = picture = null;
            try
            {
                if (!Active || !File.Exists(Picture)) return;
                foreach (string line in File.ReadAllLines(Record)) if (line.StartsWith("style=")) style = line.Substring(6);
                picture = Picture;
            }
            catch (IOException) { }
        }
        /// <summary>The user's own picture while a still stands in for it (glass that blurs the wallpaper keeps its look), or null.</summary>
        internal static string OriginalPicture { get { Read(); return picture; } }
        internal static string OriginalStyle { get { Read(); return picture == null ? null : style; } }

        // ---- taking the still (wallpaper process) ----
        internal static string Name(string monitor, string look)
        {
            using (var sha = SHA256.Create())
                return "still-" + BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(monitor + "|" + look + "|" + App.Version)), 0, 12).Replace("-", "") + ".jpg";
        }
        internal static bool Has(string name) { return File.Exists(Path.Combine(Folder, name)); }

        static readonly object gate = new object();
        /// <summary>Saves the pixels (bottom-up BGRX from OpenGL) and hands the stills to Windows, all off the render thread.</summary>
        internal static void SaveAsync(string name, int[] pixels, Size size, Dictionary<string, string> current)
        {
            Work(delegate { Save(Path.Combine(Folder, name), pixels, size); pixels = null; Show(current); });
        }
        internal static void ShowAsync(Dictionary<string, string> current) { Work(delegate { Show(current); }); }
        static void Work(Action action)
        {
            var thread = new Thread(delegate () { lock (gate) { App.Safe("sign-in picture", action); } GC.Collect(); }) { IsBackground = true, Priority = ThreadPriority.BelowNormal };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
        }
        internal static void Save(string path, int[] pixels, Size size)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var pin = GCHandle.Alloc(pixels, GCHandleType.Pinned);
            string tmp = path + ".tmp";
            try
            {
                using (var bmp = new Bitmap(size.Width, size.Height, size.Width * 4, PixelFormat.Format32bppRgb, pin.AddrOfPinnedObject()))
                using (var quality = new EncoderParameters(1))
                {
                    bmp.RotateFlip(RotateFlipType.RotateNoneFlipY);
                    quality.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 97L);
                    bmp.Save(tmp, Array.Find(ImageCodecInfo.GetImageEncoders(), c => c.FormatID == ImageFormat.Jpeg.Guid), quality);
                }
            }
            finally { pin.Free(); }
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }

        static bool OursFile(string file) { return !string.IsNullOrEmpty(file) && file.StartsWith(Folder + "\\", StringComparison.OrdinalIgnoreCase); }
        static List<string> Monitors(IDesktopWallpaper desk)
        {
            var list = new List<string>();
            uint n = desk.GetMonitorDevicePathCount();
            for (uint i = 0; i < n; i++) { string id = desk.GetMonitorDevicePathAt(i); if (!string.IsNullOrEmpty(id)) list.Add(id); }
            return list;
        }
        static string Decode(string key)
        {
            var bytes = new byte[key.Length / 2];
            for (int i = 0; i < bytes.Length; i++) bytes[i] = Convert.ToByte(key.Substring(i * 2, 2), 16);
            return Encoding.UTF8.GetString(bytes);
        }

        // A slideshow or Windows Spotlight cannot be put back by naming one file: leave those alone.
        static bool Replaceable()
        {
            using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Wallpapers"))
            {
                object kind = k == null ? null : k.GetValue("BackgroundType");
                return !(kind is int) || (int)kind < 2;
            }
        }

        static void Show(Dictionary<string, string> stills)
        {
            if (!Allowed) return;
            var desk = (IDesktopWallpaper)new DesktopWallpaperCo();
            try
            {
                var monitors = Monitors(desk);
                var now = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                bool foreign = false;
                foreach (string id in monitors) { now[id] = desk.GetWallpaper(id) ?? ""; if (!OursFile(now[id])) foreign = true; }
                // First time, or the user picked a new Windows wallpaper since: that is the one to put back later.
                if (!Active || foreign && !AnyOurs(now))
                {
                    if (now.Count == 0) return;
                    if (!Replaceable() || !File.Exists(Shown))
                    {
                        if (Active) { File.Delete(Record); readOnce = false; }   // the user moved on to a slideshow: nothing to put back
                        StudioStorage.Log("Sign-in picture skipped: Windows shows no single picture");
                        return;
                    }
                    Remember(desk, now);
                }
                else if (foreign) Update(now);
                bool changed = false;
                foreach (var still in stills)
                {
                    string id = monitors.Find(m => string.Equals(m, Decode(still.Key), StringComparison.OrdinalIgnoreCase));
                    string file = Path.Combine(Folder, still.Value);
                    if (id == null || !File.Exists(file) || string.Equals(now[id], file, StringComparison.OrdinalIgnoreCase)) continue;
                    Put(desk, id, file, monitors.Count == 1); changed = true;
                }
                if (changed) { if (desk.GetPosition() != Fill) desk.SetPosition(Fill); StudioStorage.Log("Sign-in picture updated"); }
                // Old stills are only removed once nothing shows them any more.
                var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (string id in monitors) used.Add(desk.GetWallpaper(id) ?? "");
                foreach (string name in stills.Values) used.Add(Path.Combine(Folder, name));
                foreach (string file in Directory.GetFiles(Folder, "still-*.jpg")) if (!used.Contains(file)) File.Delete(file);
            }
            finally { Marshal.ReleaseComObject(desk); }
        }
        /// <summary>With a single monitor also as the picture "for all": Windows falls back to that one while it is still finding
        /// out which monitors there are, and would show the previous picture for a moment.</summary>
        static void Put(IDesktopWallpaper desk, string id, string file, bool alone)
        {
            if (alone) desk.SetWallpaper(null, file);
            if (!alone || !string.Equals(desk.GetWallpaper(id), file, StringComparison.OrdinalIgnoreCase)) desk.SetWallpaper(id, file);
        }
        static bool AnyOurs(Dictionary<string, string> now) { foreach (string f in now.Values) if (OursFile(f)) return true; return false; }

        // The picture Windows is showing right now, whatever it was made from.
        static string Shown { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Themes\TranscodedWallpaper"); } }

        static void Remember(IDesktopWallpaper desk, Dictionary<string, string> now)
        {
            Directory.CreateDirectory(Folder);
            string named;
            using (var k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop")) named = k == null ? "" : k.GetValue("Wallpaper") as string ?? "";
            // Put back from our copy last time: it is the original already, copying Windows' version of it only loses quality.
            bool same = File.Exists(Picture) && (string.Equals(named, Picture, StringComparison.OrdinalIgnoreCase) || now.ContainsValue(Picture));
            if (!same) File.Copy(Shown, Picture, true);
            var text = new StringBuilder("; What Windows showed before GlassDesk Studio\r\n");
            text.Append("style=").Append(Backdrop.WindowsStyle()).Append("\r\nposition=").Append(desk.GetPosition()).Append("\r\n");
            foreach (var pair in now) text.Append("monitor=").Append(pair.Key).Append('|').Append(Lasting(pair.Value.Length > 0 || named.Length == 0 ? pair.Value : Shown)).Append("\r\n");
            StudioStorage.Replace(Record, text.ToString(), false);
        }
        // (Windows also names nothing at all when the picture's file was moved or deleted, although it still shows it.)
        /// <summary>Windows sometimes names its own working copy. That file is overwritten by the next picture, so our copy counts.</summary>
        internal static string Lasting(string file)
        {
            string themes = Path.GetDirectoryName(Shown) + "\\";
            return file.StartsWith(themes, StringComparison.OrdinalIgnoreCase) ? Picture : file;
        }
        /// <summary>Another monitor was connected, or the user chose a new picture for one of several: that one is theirs now.</summary>
        static void Update(Dictionary<string, string> now)
        {
            string text = File.ReadAllText(Record), next = Renew(text, now, OursFile);
            if (next != text) StudioStorage.Replace(Record, next, false);
        }
        internal static string Renew(string record, Dictionary<string, string> now, Predicate<string> ours)
        {
            var lines = new List<string>(record.Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries));
            foreach (var pair in now)
            {
                if (pair.Value.Length == 0 || ours(pair.Value)) continue;
                string head = "monitor=" + pair.Key + "|", line = head + Lasting(pair.Value);
                int at = lines.FindIndex(l => l.StartsWith(head, StringComparison.OrdinalIgnoreCase));
                if (at < 0) lines.Add(line); else lines[at] = line;
            }
            return string.Join("\r\n", lines) + "\r\n";
        }

        /// <summary>Puts the user's own wallpaper back. Safe to call when nothing was changed.</summary>
        internal static void Restore()
        {
            if (!Active || !Allowed) return;
            Exception failure = null;
            var thread = new Thread(delegate () { try { lock (gate) RestoreNow(null); } catch (Exception ex) { failure = ex; } }) { IsBackground = true };
            thread.SetApartmentState(ApartmentState.STA); thread.Start();
            if (!thread.Join(4000)) throw new TimeoutException("Windows did not take the original wallpaper back in time");
            if (failure != null) throw new InvalidOperationException("Original wallpaper", failure);
        }
        /// <summary>The live wallpaper is off on these monitors only: they get their own picture back, the others keep the still.</summary>
        internal static void RestoreAsync(List<string> keys)
        {
            if (!Active || !Allowed) return;
            Work(delegate {
                var only = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (string key in keys) try { only.Add(Decode(key)); } catch (FormatException) { } catch (ArgumentException) { }
                if (Active) RestoreNow(only);
            });
        }
        static void RestoreNow(HashSet<string> only)
        {
            int position = Fill;
            var saved = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string line in File.ReadAllLines(Record))
            {
                if (line.StartsWith("position=")) int.TryParse(line.Substring(9), out position);
                int bar = line.IndexOf('|');
                if (line.StartsWith("monitor=") && bar > 0) saved[line.Substring(8, bar - 8)] = line.Substring(bar + 1);
            }
            var desk = (IDesktopWallpaper)new DesktopWallpaperCo();
            bool copyInUse = false, restored = false; Exception failure = null;
            try
            {
                string any = null; foreach (string file in saved.Values) any = any ?? file;
                var plan = new List<KeyValuePair<string, string>>(); bool plain = false;
                foreach (string id in Monitors(desk))
                {
                    if (only != null && !only.Contains(id)) continue;
                    string shown = desk.GetWallpaper(id) ?? "";
                    if (string.Equals(shown, Picture, StringComparison.OrdinalIgnoreCase)) { copyInUse = true; continue; }   // done already
                    if (!OursFile(shown)) continue;   // the user already chose another one
                    string file;
                    if (!saved.TryGetValue(id, out file)) file = any ?? "";
                    if (file.Length > 0 && !File.Exists(file)) { file = File.Exists(Picture) ? Picture : ""; }
                    if (file.Length > 0) plan.Add(new KeyValuePair<string, string>(id, file)); else plain = true;
                }
                // "No picture" can only be set for all monitors at once, so it goes first and never for a single one.
                if (plain && only == null)
                {
                    if (!SystemParametersInfo(20 /*SPI_SETDESKWALLPAPER*/, 0, "", 3)) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                    restored = true;
                }
                foreach (var step in plan)
                {
                    copyInUse |= string.Equals(step.Value, Picture, StringComparison.OrdinalIgnoreCase);
                    try { Put(desk, step.Key, step.Value, only == null && Monitors(desk).Count == 1); restored = true; }
                    catch (Exception ex) { Program.Log(ex); if (Connected(desk, step.Key)) failure = ex; }   // the others still get theirs
                }
                if (only != null) return;
                if (restored) desk.SetPosition(position);
            }
            finally { Marshal.ReleaseComObject(desk); }
            if (failure != null) throw new InvalidOperationException("One monitor did not take its picture back", failure);   // the record stays for the next try
            File.Delete(Record); readOnce = false;
            foreach (string file in Directory.GetFiles(Folder, "still-*.jpg")) File.Delete(file);
            if (!copyInUse && File.Exists(Picture)) File.Delete(Picture);
            StudioStorage.Log("Original Windows wallpaper restored");
        }
        static bool Connected(IDesktopWallpaper desk, string id)
        {
            try { DockNative.RECT r; desk.GetMonitorRECT(id, out r); return r.Right > r.Left; }
            catch (Exception) { return false; }
        }
    }
}
