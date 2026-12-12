using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace GlassDesk
{
    internal sealed class MonitorOptions
    {
        internal bool Enabled = true, LocalWindows, SharedPins = true, TopBar = true, FullLength;
        internal string Edge = "default", Align = "center", Visibility = "default";
        internal int Icon, Opacity = -1, Offset = 8, Reveal = 220, Conceal = 450, Gap = 18, Padding = 16;
        internal int Length, Thickness, BarHeight;
        internal string BarVisibility = "default", BarSurface = "default";
        internal bool PinsInitialized;
        internal readonly List<string> Pins = new List<string>();

        internal string Encode()
        {
            return string.Join(",", new object[] { Enabled ? 1 : 0, LocalWindows ? 1 : 0, SharedPins ? 1 : 0, TopBar ? 1 : 0, Edge, Align,
                Visibility, Icon, Opacity, Offset, Reveal, Conceal, Gap, Padding, FullLength ? 1 : 0, Length, Thickness, PinsInitialized ? 1 : 0, BarHeight, BarVisibility, BarSurface });
        }
        internal void Decode(string value)
        {
            string[] p = value.Split(',');
            if (p.Length != 15 && p.Length != 18 && p.Length != 21) throw new FormatException("Monitor configuration");
            Enabled = p[0] == "1"; LocalWindows = p[1] == "1"; SharedPins = p[2] == "1"; TopBar = p[3] == "1";
            Edge = Choice(p[4], "default", "bottom", "top", "left", "right");
            Align = Choice(p[5], "center", "start", "end");
            Visibility = Choice(p[6], "default", "always", "auto", "smart", "maximized", "fullscreen", "inactive");
            Icon = Number(p[7], 0, 96, 0); Opacity = Number(p[8], -1, 100, -1); Offset = Number(p[9], 0, 100, 8);
            Reveal = Number(p[10], 0, 3000, 220); Conceal = Number(p[11], 0, 5000, 450);
            Gap = Number(p[12], 0, 100, 18); Padding = Number(p[13], 0, 100, 16); FullLength = p[14] == "1";
            if (p.Length >= 18) { Length = Number(p[15],0,8192,0); Thickness = Number(p[16],0,256,0); PinsInitialized = p[17]=="1"; }
            if (p.Length == 21) {
                BarHeight = Number(p[18],0,44,0);
                BarVisibility = Choice(p[19],"default","always","auto");
                BarSurface = Choice(p[20],"default","auto","dark","light","clear","black");
            }
        }
        static int Number(string s, int min, int max, int fallback)
        {
            int i; return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out i) ? Math.Max(min, Math.Min(max, i)) : fallback;
        }
        static string Choice(string s, params string[] choices) { return Array.IndexOf(choices, s) >= 0 ? s : choices[0]; }
    }

    internal sealed class HideDelay
    {
        bool candidate;
        int since;
        public bool Hidden { get; private set; }
        public bool Update(bool hide, int now, int reveal, int conceal)
        {
            if (hide != candidate) { candidate = hide; since = now; }
            if (candidate != Hidden && unchecked((uint)(now - since)) >= (uint)(hide ? conceal : reveal)) Hidden = hide;
            return Hidden;
        }
    }

    internal sealed class MonitorTarget
    {
        public string Key, Name;
        public Rectangle Bounds, Work;
        public float Scale;
        public bool Primary;
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct Device {
            public int size;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string name;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string description;
            public int flags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string id;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string registry;
        }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplayDevices(string name, int index, ref Device device, int flags);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(Point pt, uint flags);
        [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint x, out uint y);

        public static List<MonitorTarget> Inventory()
        {
            var list = new List<MonitorTarget>();
            foreach (var s in Screen.AllScreens) {
                var d = new Device { size = Marshal.SizeOf(typeof(Device)) };
                string id = s.DeviceName, name = s.DeviceName;
                if (EnumDisplayDevices(s.DeviceName, 0, ref d, 1) && !string.IsNullOrEmpty(d.id)) { id = d.id; name = d.description + " · " + s.DeviceName; }
                var mon = MonitorFromPoint(new Point(s.Bounds.Left + s.Bounds.Width / 2, s.Bounds.Top + s.Bounds.Height / 2), 2);
                uint x, y; float scale = GetDpiForMonitor(mon, 0, out x, out y) == 0 ? x / 96f : 1f;
                // Hex keeps the device interface path reversible and safe in an INI key.
                string key = BitConverter.ToString(Encoding.UTF8.GetBytes(id)).Replace("-", "");
                list.Add(new MonitorTarget { Key = key, Name = name, Bounds = s.Bounds, Work = s.WorkingArea,
                    Scale = Math.Max(1f, Math.Min(5f, scale)), Primary = s.Primary });
            }
            list.Sort((a,b) => b.Primary.CompareTo(a.Primary)); return list;
        }

        internal static Rectangle DockArea(Rectangle screen,Rectangle work,bool taskbarHidden)
        {
            var area=Rectangle.Intersect(screen,work);
            if(area.Width<=0 || area.Height<=0) return screen;
            return taskbarHidden?Rectangle.FromLTRB(area.Left,area.Top,area.Right,screen.Bottom):area;
        }

        public static Rectangle Place(Rectangle work, string edge, string align, int length, int thickness)
        {
            bool v = edge == "left" || edge == "right";
            int main = v ? work.Height : work.Width, cross = v ? work.Width : work.Height;
            int len = Math.Max(1, Math.Min(main, length)), thick = Math.Max(1, Math.Min(cross, thickness));
            int a = align == "start" ? 0 : align == "end" ? main - len : (main - len) / 2;
            if (v) return new Rectangle(edge == "left" ? work.Left : work.Right - thick, work.Top + a, thick, len);
            return new Rectangle(work.Left + a, edge == "top" ? work.Top : work.Bottom - thick, len, thick);
        }
        public static bool AtEdge(Rectangle screen, Rectangle work, Rectangle bar, Point point, string edge, int band)
        {
            if (!screen.Contains(point)) return false;
            if (edge == "left" || edge == "right") {
                if (point.Y < bar.Top || point.Y >= bar.Bottom) return false;
                return edge == "left" ? Math.Abs(point.X - work.Left) < band || point.X == screen.Left
                    : Math.Abs(point.X - (work.Right - 1)) < band || point.X == screen.Right - 1;
            }
            if (point.X < bar.Left || point.X >= bar.Right) return false;
            return edge == "top" ? Math.Abs(point.Y - work.Top) < band || point.Y == screen.Top
                : screen.Bottom-point.Y <= band;
        }
    }
}

