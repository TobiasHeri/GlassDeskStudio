// GlassDesk 2.5 - live liquid glass for the dock, the menu bar and Spotlight.
// A few times a second it copies what is on screen behind the glass (apps included; when Windows puts the
// glass's own window in the copy, it is taken back out), blurs it, makes the colors a little richer (about 1.4x, like Apple's
// recipe), and bends it near the rounded rim like a thick lens: what is just outside the glass shows up
// squeezed inside the edge, with a hint of rainbow. Drawn with a hairline highlight on top.
// The work is done at half size on a small strip, so it stays cheap.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace GlassDesk
{
    internal sealed class LiquidSurface : IDisposable
    {
        public Bitmap Image;                 // the finished glass (shape size, half resolution)
        public float Brightness = 0.5f;      // how bright it is behind (for picking text color)
        public float Bend = 1f;              // how strongly the rim bends what's outside into the glass (big panels: less)
        public float Saturation = 1.4f, Exposure = 1f;
        float lastSaturation, lastExposure, bend2 = 1f;
        int w, h; float radius;              // the map was made for this size
        int[] mapG, mapR, mapB;      // where each pixel looks (middle, red and blue for the rim rainbow)
        byte[] mapA;                         // inside the shape (anti-aliased edge)
        float[] mapL;                        // extra light near the rim

        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr dst, int x, int y, int w, int hh, IntPtr src, int sx, int sy, int rop);

        /// <summary>What is on screen in that rectangle, without GlassDesk's layered windows (dock, bars, Spotlight).</summary>
        public static Bitmap Capture(Rectangle r)
        {
            var b = new Bitmap(Math.Max(1, r.Width), Math.Max(1, r.Height), PixelFormat.Format32bppRgb);
            if (!Native.IsWindows) return b;
            IntPtr scr = IntPtr.Zero;
            try
            {
                scr = GetDC(IntPtr.Zero);
                using (var g = Graphics.FromImage(b))
                {
                    IntPtr dc = g.GetHdc();
                    try { BitBlt(dc, 0, 0, r.Width, r.Height, scr, r.X, r.Y, 0x00CC0020 /*SRCCOPY, no CAPTUREBLT*/); }
                    finally { g.ReleaseHdc(dc); }
                }
            }
            catch { }
            finally { if (scr != IntPtr.Zero) ReleaseDC(IntPtr.Zero, scr); }
            return b;
        }

        readonly ScreenGrab grab = new ScreenGrab();
        long grabHash; int grabPushed; Size grabSize;
        /// <summary>Like Capture, into a surface this glass keeps and reuses. The caller must not dispose it.
        /// same: the screen and the window over it are exactly as last time, so the glass would come out the same.</summary>
        public Bitmap Grab(Rectangle r, int pushedAt, out bool same)
        {
            long hash;
            var b = grab.Take(r, out hash);
            same = Image != null && hash == grabHash && pushedAt == grabPushed && b.Size == grabSize;
            grabHash = hash; grabPushed = pushedAt; grabSize = b.Size;
            return b;
        }

        /// <summary>Makes the glass for a shape of size sw x sh (screen pixels) from a picture of what's behind it.
        /// back covers the shape plus margin pixels on every side (the rim borrows from just outside).
        /// clear: 0 = frosted (regular), 1 = clear glass.</summary>
        public unsafe bool Update(Bitmap back, int margin, int sw, int sh, float rad, float clear)
        {
            // half resolution: four times less work, and the blur hides it
            int W = Math.Max(2, sw / 2), H = Math.Max(2, sh / 2), M = margin / 2;
            float R = rad / 2f;
            bool fresh = false;
            if (W != w || H != h || Math.Abs(R - radius) > 0.5f || M != margin2 || Math.Abs(clear - clear2) > 0.01f || bend2 != Bend) { BuildMap(W, H, R, M); fresh = true; margin2 = M; clear2 = clear; bend2 = Bend; }
            int BW = W + 2 * M, BH = H + 2 * M;
            if (sampling == null || sampling.Width != BW || sampling.Height != BH) {
                if (sampling != null) sampling.Dispose();
                sampling = new Bitmap(BW, BH, PixelFormat.Format32bppRgb);
                input = new int[BW * BH]; scratch = new ulong[BW * BH]; wide = new ulong[BW * BH]; columns = new ulong[BW];
            }
            var small = sampling;
            {
                int[] px = input;
                using (var g = Graphics.FromImage(small)) { g.InterpolationMode = InterpolationMode.Bilinear; g.DrawImage(back, new Rectangle(0, 0, BW, BH)); }
                Read(small, px);
                // nothing behind changed: keep the glass as it is (saves the work and a redraw)
                long sum = 0; for (int i = 0; i < px.Length; i += 7) sum = sum * 31 + px[i];
                if (!fresh && sum == lastSum && Image != null && lastSaturation == Saturation && lastExposure == Exposure) return false;
                lastSaturation = Saturation; lastExposure = Exposure;
                lastSum = sum;
                int blur = (int)Math.Round((1f - clear) * 9f + 3f);   // ~ 6 to 24 px at full size
                Blur(px, BW, BH, blur);
                long lum = 0;
                if (output == null || output.Length != W * H) output = new int[W * H];
                float saturation = Saturation, exposure = Exposure;
                int count = W * H;
                fixed (int* outp = output, iR = mapR, iG = mapG, iB = mapB) fixed (byte* alpha = mapA) fixed (float* light = mapL) fixed (ulong* soft = wide)
                    for (int i = 0; i < count; i++)
                    {
                        byte a = alpha[i];
                        if (a == 0) { outp[i] = 0; continue; }
                        float r = (int)(soft[iR[i]] >> 42), gg = (int)(soft[iG[i]] >> 21) & 255, b = (int)soft[iB[i]] & 255;
                        // richer colors (saturation 1.4)
                        float l = 0.299f * r + 0.587f * gg + 0.114f * b;
                        r = (l + (r - l) * saturation) * exposure; gg = (l + (gg - l) * saturation) * exposure; b = (l + (b - l) * saturation) * exposure;
                        // light gathers in the curved rim
                        float lift = light[i];
                        r += (255 - r) * lift; gg += (255 - gg) * lift; b += (255 - b) * lift;
                        lum += (long)l;
                        outp[i] = (a << 24) | (Clamp(r * a / 255f) << 16) | (Clamp(gg * a / 255f) << 8) | Clamp(b * a / 255f);
                    }
                Brightness = lum / (float)Math.Max(1, W * H) / 255f;
                if (Image == null || Image.Width != W || Image.Height != H) { if (Image != null) Image.Dispose(); Image = new Bitmap(W, H, PixelFormat.Format32bppPArgb); }
                var bd = Image.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
                try { if(bd.Stride==W*4) Marshal.Copy(output,0,bd.Scan0,W*H); else for (int y = 0; y < H; y++) Marshal.Copy(output, y * W, bd.Scan0 + y * bd.Stride, W); }
                finally { Image.UnlockBits(bd); }
            }
            return true;
        }
        // These buffers belong to this surface and are only accessed by its UI thread.
        Bitmap sampling;
        int[] input, output;
        ulong[] scratch, wide, columns; byte[] shares; int sharesFor;
        long lastSum; int margin2 = -1; float clear2 = -1;

        static int Clamp(float v) { return v < 0 ? 0 : v > 255 ? 255 : (int)v; }

        static void Read(Bitmap b, int[] px)
        {

            var bd = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
            try { if(bd.Stride==b.Width*4) Marshal.Copy(bd.Scan0,px,0,px.Length); else for (int y = 0; y < b.Height; y++) Marshal.Copy(bd.Scan0 + y * bd.Stride, px, y * b.Width, b.Width); }
            finally { b.UnlockBits(bd); }
        }

        static int SampleIndex(int w, int h, float x, float y)
        {
            int ix = (int)x, iy = (int)y;
            if (ix < 0) ix = 0; else if (ix >= w) ix = w - 1;
            if (iy < 0) iy = 0; else if (iy >= h) iy = h - 1;
            return iy * w + ix;
        }

        // Three color sums travel in one 64-bit number (21 bits each, no field can overflow or borrow).
        const ulong Field = (1UL << 21) - 1;

        /// <summary>Two box blurs (running sums), each horizontal then vertical, from px into wide.</summary>
        unsafe void Blur(int[] source, int w, int h, int r)
        {
            int n = w * h, div = 2 * r + 1;
            if (r > 0 && sharesFor != div)
            {
                shares = new byte[255 * div + 1]; sharesFor = div;
                for (int i = 0; i < shares.Length; i++) shares[i] = (byte)(i / div);
            }
            fixed (int* from = source) fixed (ulong* px = wide)
                for (int i = 0; i < n; i++) { uint c = (uint)from[i]; px[i] = (ulong)(c >> 16 & 255) << 42 | (ulong)(c >> 8 & 255) << 21 | (c & 255); }
            if (r < 1) return;
            fixed (ulong* px = wide, tmp = scratch, sums = columns) fixed (byte* share = shares)
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int y = 0; y < h; y++)
                    {
                        ulong* row = px + y * w; ulong* dst = tmp + y * w;
                        ulong sum = 0;
                        for (int i = -r; i <= r; i++) sum += row[Math.Min(w - 1, Math.Max(0, i))];
                        for (int x = 0; x < w; x++)
                        {
                            dst[x] = (ulong)share[sum >> 42] << 42 | (ulong)share[sum >> 21 & Field] << 21 | share[sum & Field];
                            int add = x + r + 1, sub = x - r;
                            sum += row[add < w ? add : w - 1]; sum -= row[sub > 0 ? sub : 0];
                        }
                    }
                    // All columns at once, row by row: the same sums, read in the order memory likes.
                    for (int x = 0; x < w; x++) sums[x] = 0;
                    for (int i = -r; i <= r; i++) { ulong* row = tmp + Math.Min(h - 1, Math.Max(0, i)) * w; for (int x = 0; x < w; x++) sums[x] += row[x]; }
                    for (int y = 0; y < h; y++)
                    {
                        ulong* dst = px + y * w; ulong* add = tmp + Math.Min(h - 1, y + r + 1) * w; ulong* sub = tmp + Math.Max(0, y - r) * w;
                        for (int x = 0; x < w; x++)
                        {
                            ulong sum = sums[x];
                            dst[x] = (ulong)share[sum >> 42] << 42 | (ulong)share[sum >> 21 & Field] << 21 | share[sum & Field];
                            sums[x] = sum + add[x] - sub[x];
                        }
                    }
                }
        }

        /// <summary>The lens: for each pixel of the rounded shape, where it looks. Near the rim it looks outward
        /// (the glass is thick and curved there), a little more for red than for blue.</summary>
        void BuildMap(int W, int H, float R, int M)
        {
            w = W; h = H; radius = R;
            int n = W * H;
            mapG = new int[n]; mapR = new int[n]; mapB = new int[n]; mapA = new byte[n]; mapL = new float[n];
            R = Math.Min(R, Math.Min(W, H) / 2f);
            float band = Math.Max(3f, Math.Min(Math.Min(W, H) * 0.42f, R * 1.1f + 2));
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    float px = x + 0.5f, py = y + 0.5f;
                    // nearest point of the inner rectangle (the shape is that rectangle grown by R)
                    float cx = Math.Max(R, Math.Min(W - R, px)), cy = Math.Max(R, Math.Min(H - R, py));
                    float dx = px - cx, dy = py - cy, len = (float)Math.Sqrt(dx * dx + dy * dy);
                    float d;              // distance to the edge, inside positive
                    float nx, ny;
                    if (len > 0.001f) { d = R - len; nx = dx / len; ny = dy / len; }
                    else
                    {
                        // in the flat middle: the nearest straight side
                        float l = px - R, r = W - R - px, t = py - R, b = H - R - py, m = Math.Min(Math.Min(l, r), Math.Min(t, b));
                        d = R + m;
                        if (m == l) { nx = -1; ny = 0; } else if (m == r) { nx = 1; ny = 0; } else if (m == t) { nx = 0; ny = -1; } else { nx = 0; ny = 1; }
                    }
                    float a = Math.Max(0f, Math.Min(1f, d + 0.5f));
                    mapA[i] = (byte)(a * 255);
                    float tt = Math.Max(0f, 1f - d / band);          // 0 in the middle, 1 at the edge
                    float off = band * 0.95f * tt * tt * tt * Bend;   // how far outward it looks
                    // Geometry and margin stay fixed between frames. Store clamped pixel indices once.
                    int bw=W+2*M,bh=H+2*M;
                    mapG[i]=SampleIndex(bw,bh,px+nx*off+M,py+ny*off+M);
                    mapR[i]=SampleIndex(bw,bh,px+nx*off*1.12f+M,py+ny*off*1.12f+M);
                    mapB[i]=SampleIndex(bw,bh,px+nx*off*.86f+M,py+ny*off*.86f+M);
                    // brighter toward the top-left rim, where light falls on it
                    float facing = Math.Max(0f, -0.6f * nx - 0.8f * ny);
                    mapL[i] = tt * tt * (0.10f + 0.22f * facing);
                }
        }

        /// <summary>Draws the glass into r. When r is wider or taller than the glass was made for (icons growing),
        /// the ends keep their shape and only the middle stretches.</summary>
        public void Draw(Graphics g, RectangleF r, float rad)
        {
            if (Image == null) return;
            var st = g.Save();
            g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            float iw = Image.Width, ih = Image.Height;
            using (var ia = new ImageAttributes())
            {
                ia.SetWrapMode(WrapMode.TileFlipXY);   // no light seams where the pieces meet
                if (Math.Abs(r.Width - iw * 2) < 4 && Math.Abs(r.Height - ih * 2) < 4)
                {
                    g.DrawImage(Image, Rectangle.Round(r), 0, 0, iw, ih, GraphicsUnit.Pixel, ia);
                    g.Restore(st);
                    return;
                }
            }
            bool horiz = r.Width >= r.Height;
            float cap = Math.Min(horiz ? iw / 2f : ih / 2f, Math.Max(2f, rad / 2f + 2));   // in image pixels
            if (horiz)
            {
                float capD = cap * r.Height / ih;
                g.DrawImage(Image, new RectangleF(r.X, r.Y, capD, r.Height), new RectangleF(0, 0, cap, ih), GraphicsUnit.Pixel);
                g.DrawImage(Image, new RectangleF(r.X + capD, r.Y, Math.Max(0, r.Width - 2 * capD), r.Height), new RectangleF(cap, 0, Math.Max(1, iw - 2 * cap), ih), GraphicsUnit.Pixel);
                g.DrawImage(Image, new RectangleF(r.Right - capD, r.Y, capD, r.Height), new RectangleF(iw - cap, 0, cap, ih), GraphicsUnit.Pixel);
            }
            else
            {
                float capD = cap * r.Width / iw;
                g.DrawImage(Image, new RectangleF(r.X, r.Y, r.Width, capD), new RectangleF(0, 0, iw, cap), GraphicsUnit.Pixel);
                g.DrawImage(Image, new RectangleF(r.X, r.Y + capD, r.Width, Math.Max(0, r.Height - 2 * capD)), new RectangleF(0, cap, iw, Math.Max(1, ih - 2 * cap)), GraphicsUnit.Pixel);
                g.DrawImage(Image, new RectangleF(r.X, r.Bottom - capD, r.Width, capD), new RectangleF(0, ih - cap, iw, cap), GraphicsUnit.Pixel);
            }
            g.Restore(st);
        }

        /// <summary>The finishing touches every liquid glass shape gets: a soft shadow under it, a bright hairline
        /// that is strongest at the top, a fainter inner line, and a small glint on the top-left curve.</summary>
        public static void Rim(Graphics g, RectangleF r, float rad, bool dark, float k)
        {
            using (var p = Gfx.Round(RectangleF.Inflate(r, -0.5f, -0.5f), Math.Max(0, rad - 0.5f)))
            using (var lg = new LinearGradientBrush(new PointF(r.X, r.Y - 1), new PointF(r.X, r.Bottom + 1), Color.FromArgb(dark ? 150 : 220, 255, 255, 255), Color.FromArgb(dark ? 40 : 90, 255, 255, 255)))
            using (var pen = new Pen(lg, Math.Max(1f, 1.1f * k))) g.DrawPath(pen, p);
            var inner = RectangleF.Inflate(r, -2.2f * k, -2.2f * k);
            using (var p = Gfx.Round(inner, Math.Max(0, rad - 2.2f * k)))
            using (var lg = new LinearGradientBrush(new PointF(r.X, r.Y - 1), new PointF(r.X, r.Bottom + 1), Color.FromArgb(0, 255, 255, 255), Color.FromArgb(dark ? 45 : 70, 255, 255, 255)))
            using (var pen = new Pen(lg, Math.Max(1f, 0.9f * k))) g.DrawPath(pen, p);
            float gl = Math.Min(r.Height, r.Width) * 0.9f;
            var st = g.Save();
            using (var clip = Gfx.Round(r, rad)) g.SetClip(clip, CombineMode.Intersect);
            Gfx.Glow(g, new PointF(r.X + rad * 0.9f, r.Y + rad * 0.35f), gl * 0.7f, Color.FromArgb(dark ? 50 : 80, 255, 255, 255));
            using (var lg = new LinearGradientBrush(new PointF(0, r.Y - 1), new PointF(0, r.Y + r.Height * 0.5f), Color.FromArgb(dark ? 26 : 45, 255, 255, 255), Color.FromArgb(0, 255, 255, 255)))
                g.FillRectangle(lg, r.X, r.Y, r.Width, r.Height * 0.5f);
            g.Restore(st);
        }

        /// <summary>A barely-there edge (no white outline, no glint): for the dock.</summary>
        public static void SoftRim(Graphics g, RectangleF r, float rad, bool dark, float k)
        {
            using (var p = Gfx.Round(RectangleF.Inflate(r, -0.5f, -0.5f), Math.Max(0, rad - 0.5f)))
            using (var pen = new Pen(dark ? Color.FromArgb(34, 255, 255, 255) : Color.FromArgb(28, 0, 0, 0), Math.Max(1f, 0.8f * k))) g.DrawPath(pen, p);
        }

        public static void Shadow(Graphics g, RectangleF r, float rad, float k)
        {
            for (int i = 1; i <= 6; i++)
                using (var p = Gfx.Round(new RectangleF(r.X - i, r.Y - i + 2 * k, r.Width + 2 * i, r.Height + 2 * i), rad + i))
                using (var pen = new Pen(Color.FromArgb(14 - i * 2, 0, 0, 0), 1.4f)) g.DrawPath(pen, p);
        }

        public void Dispose() {
            if (Image != null) { Image.Dispose(); Image = null; }
            if (sampling != null) { sampling.Dispose(); sampling = null; }
            input = output = null; scratch = wide = columns = null;
            grab.Dispose(); grabHash = 0;
            mapG=mapR=mapB=null; mapA=null; mapL=null; w=h=0;
        }
    }

    /// <summary>A copy of part of the screen in memory that is kept between copies.</summary>
    internal sealed class ScreenGrab : IDisposable
    {
        [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr dst, int x, int y, int w, int hh, IntPtr src, int sx, int sy, int rop);
        readonly LayeredCanvas surface = new LayeredCanvas();
        Bitmap view;
        public unsafe Bitmap Take(Rectangle r, out long hash)
        {
            int w = Math.Max(1, r.Width), h = Math.Max(1, r.Height);
            if (view == null || view.Width != w || view.Height != h)
            {
                Dispose();
                surface.Ensure(w, h);
                view = new Bitmap(w, h, w * 4, PixelFormat.Format32bppRgb, surface.Bits);
            }
            IntPtr screen = Native.GetDC(IntPtr.Zero);
            try { BitBlt(surface.Dc, 0, 0, r.Width, r.Height, screen, r.X, r.Y, 0x00CC0020 /*SRCCOPY, no CAPTUREBLT*/); GdiFlush(); }
            finally { Native.ReleaseDC(IntPtr.Zero, screen); }
            ulong sum = 14695981039346656037UL; int n = w * h;
            uint* p = (uint*)surface.Bits;
            for (int i = 0; i < n; i++) sum = (sum ^ (p[i] & 0xffffff)) * 1099511628211UL;
            hash = (long)sum;
            return view;
        }
        [DllImport("gdi32.dll")] static extern bool GdiFlush();
        public void Dispose() { if (view != null) { view.Dispose(); view = null; } surface.Dispose(); }
    }

    /// <summary>A drawing surface that Windows shows directly as a layered window: drawn into once, no copies.</summary>
    internal sealed class LayeredCanvas : IDisposable
    {
        [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFOHEADER bi, uint usage, out IntPtr bits, IntPtr section, uint offset);
        [StructLayout(LayoutKind.Sequential)] struct BITMAPINFOHEADER { public int biSize, biWidth, biHeight; public short biPlanes, biBitCount; public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant; }
        IntPtr mem, hbmp, old, bits;
        public Bitmap Bmp;
        public int Width, Height;
        internal IntPtr Bits { get { return bits; } }
        internal IntPtr Dc { get { return mem; } }

        /// <summary>A canvas of this size (made again only when the size changes).</summary>
        public Bitmap Ensure(int w, int h)
        {
            w = Math.Max(1, w); h = Math.Max(1, h);
            if (Bmp != null && w == Width && h == Height) return Bmp;
            Dispose();
            Width = w; Height = h;
            if (!Native.IsWindows) { Bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb); return Bmp; }
            IntPtr scr = Native.GetDC(IntPtr.Zero);
            mem = Native.CreateCompatibleDC(scr);
            Native.ReleaseDC(IntPtr.Zero, scr);
            var bi = new BITMAPINFOHEADER { biSize = 40, biWidth = w, biHeight = -h, biPlanes = 1, biBitCount = 32 };
            hbmp = CreateDIBSection(mem, ref bi, 0, out bits, IntPtr.Zero, 0);
            try {
                if (mem == IntPtr.Zero || hbmp == IntPtr.Zero || bits == IntPtr.Zero) throw new InvalidOperationException("Cannot allocate layered drawing surface");
                old = Native.SelectObject(mem, hbmp);
                if (old == IntPtr.Zero || old == new IntPtr(-1)) throw new InvalidOperationException("Cannot select layered drawing surface");
                Bmp = new Bitmap(w, h, checked(w * 4), PixelFormat.Format32bppPArgb, bits);
            } catch { Dispose(); throw; }
            return Bmp;
        }

        public int PushedAt; public Point PushedTo; public byte PushedAlpha = 255;
        bool? inCapture;           // does a screen copy include this window? (it depends on the Windows version)
        bool[] known;
        int[] mine, near; float[] sr, sg, sb, sw, tmp, share; readonly float[] seen = new float[256];

        /// <summary>A copy of the screen around this window may contain the window itself (newer Windows copies
        /// layered windows too). Then the glass would blur its own icons, again and again: smears of the apps
        /// inside the dock. This takes the window's last picture back out: where it was see-through, what was
        /// behind is worked out exactly; where it was solid (icons, the glass), it is filled in from around it,
        /// which the blur that follows makes look the same. Parts of the copy that are off the screen are filled too.</summary>
        public unsafe void Clean(Bitmap cap, Rectangle capRect, Rectangle screen)
        {
            if (cap == null || Bmp == null) return;
            int W = cap.Width, H = cap.Height;
            var o = Rectangle.Intersect(capRect, new Rectangle(PushedTo.X, PushedTo.Y, Width, Height));
            int ow = Math.Max(0, o.Width), oh = Math.Max(0, o.Height);
            bool off = !screen.Contains(capRect);
            if ((ow == 0 || oh == 0) && !off) return;
            var bd = cap.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.ReadWrite, PixelFormat.Format32bppRgb);
            try
            {
                int stride = bd.Stride / 4;
                int* px = (int*)bd.Scan0;
                float ga = PushedAlpha / 255f;
                bool un = false;
                if (ow > 0 && oh > 0)
                {
                    ReadMine(o, ow, oh);
                    long diff = 0; int n = 0;
                    for (int y = 0; y < oh; y += 2)
                        for (int x = 0; x < ow; x += 3)
                        {
                            int m = mine[y * ow + x];
                            if (((m >> 24) & 255) * ga < 250) continue;
                            int c = px[(o.Y - capRect.Y + y) * stride + (o.X - capRect.X + x)];
                            diff += Math.Abs(((c >> 16) & 255) - ((m >> 16) & 255)) + Math.Abs(((c >> 8) & 255) - ((m >> 8) & 255)) + Math.Abs((c & 255) - (m & 255));
                            n++;
                        }
                    if (n >= 40) inCapture = diff < 16L * 3 * n;
                    un = inCapture == true;
                }
                if (!un && !off) return;
                // small grid (1/4 size) of what we know, used to fill the rest
                int q = 4, gw = (W + q - 1) / q, gh = (H + q - 1) / q, gn = gw * gh;
                if (sr == null || sr.Length < gn) { sr = new float[gn]; sg = new float[gn]; sb = new float[gn]; sw = new float[gn]; tmp = new float[gn]; }
                Array.Clear(sr, 0, gn); Array.Clear(sg, 0, gn); Array.Clear(sb, 0, gn); Array.Clear(sw, 0, gn);
                if(known==null || known.Length<W*H) known=new bool[W*H]; else Array.Clear(known,0,W*H);
                if (tmp.Length < Math.Max(gn, gw)) tmp = new float[Math.Max(gn, gw)];
                if (share == null || share.Length < Math.Max(W, gw)) { share = new float[Math.Max(W, gw)]; near = new int[Math.Max(W, gw)]; }
                for (int i = 0; i < 256; i++) seen[i] = i * ga / 255f;
                // the part of the copy that is on the screen, and the part of that under the window
                int left = Math.Max(0, screen.X - capRect.X), right = Math.Min(W, screen.Right - capRect.X);
                int first = Math.Max(0, screen.Y - capRect.Y), last = Math.Min(H, screen.Bottom - capRect.Y);
                int oy = o.Y - capRect.Y, ox = o.X - capRect.X;
                fixed (float* fr = sr, fg = sg, fb = sb, fw = sw, see = seen) fixed (bool* know = known) fixed (int* own = mine)
                {
                    for (int y = first; y < last; y++)
                    {
                        int* line = px + y * stride; bool* knows = know + y * W;
                        int grid = (y / q) * gw;
                        bool under = un && y >= oy && y < oy + oh;
                        int* window = under ? own + (y - oy) * ow - ox : null;
                        for (int x = left; x < right; )
                        {
                            int gi = grid + x / q, end = Math.Min(right, (x / q + 1) * q);
                            float cr = fr[gi], cg = fg[gi], cb = fb[gi], cw = fw[gi];
                            for (; x < end; x++)
                            {
                                int c = line[x];
                                float r = (c >> 16) & 255, g = (c >> 8) & 255, b = c & 255;
                                if (under && x >= ox && x < ox + ow)
                                {
                                    int m = window[x];
                                    float a = see[(m >> 24) & 255];
                                    if (a > 0.82f) continue;
                                    if (a > 0.004f)
                                    {
                                        float inv = 1f / (1f - a);
                                        r = Clamp((r - ((m >> 16) & 255) * ga) * inv); g = Clamp((g - ((m >> 8) & 255) * ga) * inv); b = Clamp((b - (m & 255) * ga) * inv);
                                        line[x] = (255 << 24) | ((int)r << 16) | ((int)g << 8) | (int)b;
                                    }
                                }
                                knows[x] = true;
                                cr += r; cg += g; cb += b; cw += 1;
                            }
                            fr[gi] = cr; fg[gi] = cg; fb[gi] = cb; fw[gi] = cw;
                        }
                    }
                }
                // spread what we know over the gaps (a wide blur that only counts known pixels), twice
                int rad = Math.Max(3, Math.Min(gw, gh) / 2);
                for (int pass = 0; pass < 2; pass++)
                { Spread(sr, gw, gh, rad); Spread(sg, gw, gh, rad); Spread(sb, gw, gh, rad); Spread(sw, gw, gh, rad); }
                for (int x = 0; x < W; x++)
                {
                    float fx = Math.Max(0, Math.Min(gw - 1.001f, (x + 0.5f) / q - 0.5f));
                    near[x] = (int)fx; share[x] = fx - near[x];
                }
                fixed (float* fr = sr, fg = sg, fb = sb, fw = sw, along = share) fixed (bool* know = known) fixed (int* cell = near)
                    for (int y = 0; y < H; y++)
                    {
                        int* line = px + y * stride; bool* knows = know + y * W;
                        float fy = Math.Max(0, Math.Min(gh - 1.001f, (y + 0.5f) / q - 0.5f));
                        int y0 = (int)fy, y1 = Math.Min(gh - 1, y0 + 1);
                        float ty = fy - y0;
                        for (int x = 0; x < W; x++)
                        {
                            if (knows[x]) continue;
                            // bilinear from the grid
                            int x0 = cell[x], x1 = Math.Min(gw - 1, x0 + 1);
                            float tx = along[x];
                            int p0 = y0 * gw + x0, p1 = y0 * gw + x1, p2 = y1 * gw + x0, p3 = y1 * gw + x1;
                            float f0 = (1 - tx) * (1 - ty), f1 = tx * (1 - ty), f2 = (1 - tx) * ty, f3 = tx * ty;
                            float r = fr[p0] * f0 + fr[p1] * f1 + fr[p2] * f2 + fr[p3] * f3;
                            float g = fg[p0] * f0 + fg[p1] * f1 + fg[p2] * f2 + fg[p3] * f3;
                            float b = fb[p0] * f0 + fb[p1] * f1 + fb[p2] * f2 + fb[p3] * f3;
                            float w = fw[p0] * f0 + fw[p1] * f1 + fw[p2] * f2 + fw[p3] * f3;
                            if (w > 1e-4f) { r /= w; g /= w; b /= w; } else { r = g = b = 40; }
                            line[x] = (255 << 24) | ((int)Clamp(r) << 16) | ((int)Clamp(g) << 8) | (int)Clamp(b);
                        }
                    }
            }
            finally { cap.UnlockBits(bd); }
        }
        static float Clamp(float v) { return v < 0 ? 0 : v > 255 ? 255 : v; }

        void ReadMine(Rectangle o, int ow, int oh)
        {
            if (mine == null || mine.Length < ow * oh) mine = new int[ow * oh];
            if (bits != IntPtr.Zero)
            {
                for (int y = 0; y < oh; y++)
                    Marshal.Copy(new IntPtr(bits.ToInt64() + (((long)(o.Y - PushedTo.Y + y)) * Width + (o.X - PushedTo.X)) * 4), mine, y * ow, ow);
                return;
            }
            var bd = Bmp.LockBits(new Rectangle(o.X - PushedTo.X, o.Y - PushedTo.Y, ow, oh), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            try { for (int y = 0; y < oh; y++) Marshal.Copy(new IntPtr(bd.Scan0.ToInt64() + (long)y * bd.Stride), mine, y * ow, ow); }
            finally { Bmp.UnlockBits(bd); }
        }

        // One wide box blur of the small grid: rows, then all columns side by side.
        unsafe void Spread(float[] data, int w, int h, int r)
        {
            fixed (float* a = data, t = tmp, sums = share)
            {
                for (int y = 0; y < h; y++)
                {
                    float* row = a + y * w; float* dst = t + y * w; float sum = 0;
                    for (int x = -r; x <= r; x++) sum += row[Math.Max(0, Math.Min(w - 1, x))];
                    for (int x = 0; x < w; x++) { dst[x] = sum; sum += row[Math.Min(w - 1, x + r + 1)] - row[Math.Max(0, x - r)]; }
                }
                for (int x = 0; x < w; x++) sums[x] = 0;
                for (int y = -r; y <= r; y++) { float* row = t + Math.Max(0, Math.Min(h - 1, y)) * w; for (int x = 0; x < w; x++) sums[x] += row[x]; }
                for (int y = 0; y < h; y++)
                {
                    float* dst = a + y * w; float* add = t + Math.Min(h - 1, y + r + 1) * w; float* sub = t + Math.Max(0, y - r) * w;
                    for (int x = 0; x < w; x++) { dst[x] = sums[x]; sums[x] += add[x] - sub[x]; }
                }
            }
        }

        public bool Push(IntPtr window, int x, int y, byte alpha)
        {
            PushedAt = Environment.TickCount; PushedTo = new Point(x, y); PushedAlpha = alpha;
            if (mem == IntPtr.Zero) return false;
            IntPtr scr = Native.GetDC(IntPtr.Zero);
            try
            {
                var size = new Native.SIZE(Width, Height); var src = new Native.POINT(0, 0); var dst = new Native.POINT(x, y);
                var blend = new Native.BLENDFUNCTION { BlendOp = Native.AC_SRC_OVER, SourceConstantAlpha = alpha, AlphaFormat = Native.AC_SRC_ALPHA };
                return Native.UpdateLayeredWindow(window, scr, ref dst, ref size, mem, ref src, 0, ref blend, Native.ULW_ALPHA);
            }
            finally { Native.ReleaseDC(IntPtr.Zero, scr); }
        }

        public void Dispose()
        {
            if (Bmp != null) { Bmp.Dispose(); Bmp = null; }
            if (mem != IntPtr.Zero && old != IntPtr.Zero && old != new IntPtr(-1)) Native.SelectObject(mem, old);
            if (hbmp != IntPtr.Zero) Native.DeleteObject(hbmp);
            if (mem != IntPtr.Zero) Native.DeleteDC(mem);
            mem = hbmp = old = bits = IntPtr.Zero;
        }
    }
}
