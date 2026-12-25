using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using GlassDesk;

// Golden-output benchmark: run it on two builds. Timings may differ, every hash must be the same.
internal static class PixelBench {
    static string Hash(Bitmap b) {
        var d=b.LockBits(new Rectangle(0,0,b.Width,b.Height),ImageLockMode.ReadOnly,b.PixelFormat);
        try {
            var bytes=new byte[b.Width*4*b.Height];
            for(int y=0;y<b.Height;y++) Marshal.Copy(new IntPtr(d.Scan0.ToInt64()+(long)y*d.Stride),bytes,y*b.Width*4,b.Width*4);
            if(b.PixelFormat==PixelFormat.Format32bppRgb) for(int i=3;i<bytes.Length;i+=4) bytes[i]=0; // unused byte
            using(var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes),0,8).Replace("-","");
        } finally { b.UnlockBits(d); }
    }
    static Bitmap Scene(int w,int h,int phase) {
        var b=new Bitmap(w,h,PixelFormat.Format32bppRgb);
        using(var g=Graphics.FromImage(b)) {
            g.Clear(Color.FromArgb(40,30+phase%60,90));
            var random=new Random(77);
            for(int i=0;i<120;i++) using(var brush=new SolidBrush(Color.FromArgb(random.Next(40,255),random.Next(256),random.Next(256),random.Next(256))))
                g.FillEllipse(brush,(random.Next(w)+phase*3)%w-20,random.Next(h)-20,random.Next(12,90),random.Next(12,90));
        }
        return b;
    }
    static void Paint(Bitmap target,float radius) {
        using(var g=Graphics.FromImage(target)) {
            g.Clear(Color.Transparent); g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var r=new RectangleF(30,50,target.Width-60,target.Height-62);
            using(var p=Gfx.Round(r,radius)) using(var brush=new SolidBrush(Color.FromArgb(150,18,20,28))) g.FillPath(brush,p);
            for(int i=0;i*76+90<target.Width;i++) using(var brush=new SolidBrush(Color.FromArgb(255,40+i*17%200,90,200-i*13%190)))
                g.FillEllipse(brush,50+i*76,60,58,58);
        }
    }
    [STAThread] static void Main() {
        CultureInfo.DefaultThreadCurrentCulture=CultureInfo.InvariantCulture;
        System.Threading.Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
        var hashes=new List<string>();
        // Dock shapes: normal, partly off screen, vertical, faded; all through the real clean and glass steps.
        var cases=new[]{ new[]{1000,150,42,20,255}, new[]{640,120,30,-15,255}, new[]{150,820,36,12,255}, new[]{801,133,27,9,180}, new[]{1911,60,16,-16,255} };
        double cleanMs=0,glassMs=0; int frames=0;
        foreach(var c in cases) using(var canvas=new LayeredCanvas()) using(var glass=new LiquidSurface()) {
            int w=c[0],h=c[1],m=c[2];
            var pushed=new Point(100,c[3]);
            Paint(canvas.Ensure(w,h),22);
            canvas.Push(IntPtr.Zero,pushed.X,pushed.Y,(byte)c[4]);
            var area=new Rectangle(pushed.X+30-m,pushed.Y+50-m,w-60+2*m,h-62+2*m);
            var screen=new Rectangle(0,0,1920,1200);
            foreach(bool captured in new[]{true,false}) for(int n=0;n<24;n++) using(var back=Scene(area.Width,area.Height,n)) {
                if(captured) using(var g=Graphics.FromImage(back)) using(var fade=new ImageAttributes()) {
                    fade.SetColorMatrix(new ColorMatrix{Matrix33=c[4]/255f});
                    g.DrawImage(canvas.Bmp,new Rectangle(pushed.X-area.X,pushed.Y-area.Y,w,h),0,0,w,h,GraphicsUnit.Pixel,fade);
                }
                var watch=Stopwatch.StartNew();
                canvas.Clean(back,area,screen);
                cleanMs+=watch.Elapsed.TotalMilliseconds;
                if(n%8==0) hashes.Add("clean "+w+"x"+h+" "+captured+n+" "+Hash(back));
                glass.Saturation=n%3==0?1.4f:1.1f; glass.Exposure=n%5==0?.9f:1f; glass.Bend=n<12?.8f:1f;
                watch.Restart();
                glass.Update(back,m,w-60,h-62,22,n<18?.65f:.4f);
                glassMs+=watch.Elapsed.TotalMilliseconds; frames++;
                if(n%6==0) hashes.Add("glass "+w+"x"+h+" "+captured+n+" "+Hash(glass.Image)+" "+glass.Brightness.ToString("R"));
            }
        }
        // The whole dock, resting and magnified, painted from sample data.
        var app=new App(true); app.StartPreview(true);
        var S=app.Settings; S.DockEdge="bottom"; S.DockRealBlur=true; S.DockBorder=true; S.GlassShadow=true; S.DockMag=150;
        double paintMs=0; int paints=0;
        foreach(string look in new[]{"midnight","clear","light","auto"}) foreach(string icons in new[]{"dark","default"}) {
            S.DockLook=look; S.DockIconStyle=icons;
            foreach(int at in new[]{-1,300}) using(var dock=new DockWindow(app)) {
                dock.Items.RemoveAll(i=>i.Kind==DockKind.Widget); // clocks change between two runs
                dock.Sample(at);
                using(var first=dock.RenderBitmap()) hashes.Add("dock "+look+" "+icons+" "+at+" "+first.Width+"x"+first.Height+" "+Hash(first));
                var paint=typeof(DockWindow).GetMethod("Paint",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.DeclaredOnly);
                using(var target=new Bitmap(dock.Width,dock.Height,PixelFormat.Format32bppPArgb)) {
                    var watch=Stopwatch.StartNew();
                    for(int n=0;n<30;n++,paints++) using(var g=Graphics.FromImage(target)) { Gfx.Setup(g); g.Clear(Color.Transparent); paint.Invoke(dock,new object[]{g}); }
                    paintMs+=watch.Elapsed.TotalMilliseconds;
                    hashes.Add("paint "+look+" "+icons+" "+at+" "+Hash(target));
                }
            }
        }
        foreach(string look in new[]{"black","dark","clear"}) { S.MenuBarLook=look;
            using(var bar=new MenuBar(app)) { bar.CreateControl(); bar.Bounds=new Rectangle(0,0,1920,30);
                using(var b=bar.Render()) using(var part=b.Clone(new Rectangle(0,0,1500,30),b.PixelFormat)) hashes.Add("bar "+look+" "+Hash(part)); } }
        Console.Error.WriteLine("dock paint {0:F2} ms/frame",paintMs/paints);
        foreach(var line in hashes) Console.WriteLine(line);
        Console.Error.WriteLine("clean {0:F2} ms/frame, glass {1:F2} ms/frame, {2} frames",cleanMs/frames,glassMs/frames,frames);
    }
}
