// Colours, header picture and the soft light around Glass Start.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GlassDesk
{
    internal sealed class StartLook
    {
        internal Color A,B,C;
        /// <summary>The wallpaper, cut for the header. Belongs to the cache, never dispose it.</summary>
        internal Bitmap Banner;
        internal static readonly string[] Themes={"auto","sakura","aurora","ocean","sunset","mono"};

        static StartLook last; static string lastKey;
        internal static StartLook For(Settings s,Size banner)
        {
            string file=null;
            try { file=Poster.CurrentStill() ?? Backdrop.WallpaperFile(); } catch(Exception ex) { Program.Log(ex); }
            string key=s.StartTheme+"|"+banner+"|"+file+"|"+(file==null?0:File.GetLastWriteTimeUtc(file).Ticks);
            if(last!=null && key==lastKey) return last;
            var look=new StartLook(); Color[] found=null;
            if(file!=null) try {
                using(var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
                using(var image=Image.FromStream(stream,false,false)) {
                    look.Banner=Header(image,banner);
                    using(var tiny=new Bitmap(72,45,PixelFormat.Format32bppRgb)) {
                        using(var g=Graphics.FromImage(tiny)) { g.InterpolationMode=InterpolationMode.HighQualityBilinear; g.DrawImage(image,0,0,72,45); }
                        found=Pick(tiny);
                    }
                }
            } catch(Exception ex) { Program.Log(ex); }
            switch(s.StartTheme) {
                case "sakura": found=new[]{Color.FromArgb(255,128,180),Color.FromArgb(150,130,255),Color.FromArgb(255,190,150)}; break;
                case "aurora": found=new[]{Color.FromArgb(72,232,178),Color.FromArgb(122,120,255),Color.FromArgb(70,190,255)}; break;
                case "ocean": found=new[]{Color.FromArgb(70,180,255),Color.FromArgb(52,226,214),Color.FromArgb(100,120,255)}; break;
                case "sunset": found=new[]{Color.FromArgb(255,150,84),Color.FromArgb(255,88,140),Color.FromArgb(168,96,255)}; break;
                case "mono": found=new[]{Color.FromArgb(214,220,234),Color.FromArgb(150,160,182),Color.FromArgb(190,196,210)}; break;
            }
            if(found==null) found=new[]{Color.FromArgb(104,170,255),Color.FromArgb(255,128,186),Color.FromArgb(90,220,214)};
            look.A=found[0]; look.B=found[1]; look.C=found[2];
            if(last!=null && last.Banner!=null) last.Banner.Dispose();
            last=look; lastKey=key;
            return look;
        }

        /// <summary>The three strongest colours of a picture that are clearly different from each other.</summary>
        internal static Color[] Pick(Bitmap b)
        {
            const int bins=24;
            double[] w=new double[bins],r=new double[bins],gr=new double[bins],bl=new double[bins];
            for(int y=0;y<b.Height;y++) for(int x=0;x<b.Width;x++) {
                Color c=b.GetPixel(x,y); float sat=c.GetSaturation(),light=c.GetBrightness();
                if(sat<.22f || light<.16f || light>.93f) continue;
                int hue=(int)(c.GetHue()/15)%bins;
                // greens are everywhere in landscapes and rarely what one remembers of them
                double weight=sat*(1-Math.Abs(light-.6))*(hue>=4 && hue<=9?.35:1);
                if((hue<4 || hue>=22) && light<.55f) weight*=.2;   // wood, brick and rust look brown, not red
                w[hue]+=weight; r[hue]+=c.R*weight; gr[hue]+=c.G*weight; bl[hue]+=c.B*weight;
            }
            var picked=new List<int>();
            while(picked.Count<3) {
                int best=-1;
                for(int i=0;i<bins;i++) {
                    if(w[i]<=0 || picked.Exists(p=>Math.Min(Math.Abs(p-i),bins-Math.Abs(p-i))<4)) continue;
                    if(best<0 || w[i]>w[best]) best=i;
                }
                if(best<0) break;
                picked.Add(best);
            }
            if(picked.Count==0) return null;
            var result=new List<Color>();
            foreach(int i in picked) result.Add(Vivid(Color.FromArgb((int)(r[i]/w[i]),(int)(gr[i]/w[i]),(int)(bl[i]/w[i]))));
            while(result.Count<3) result.Add(Turn(result[0],result.Count==1?48:-48));
            return result.ToArray();
        }
        internal static Color Vivid(Color c) { return Hsl(c.GetHue()>=322 || c.GetHue()<14?328:c.GetHue(),   // thin red over dark glass is brown; pink stays pink
            Math.Max(.86f,c.GetSaturation()),Math.Max(.63f,Math.Min(.72f,c.GetBrightness()))); }
        static Color Turn(Color c,float by) { return Hsl((c.GetHue()+by+360)%360,c.GetSaturation(),c.GetBrightness()); }
        static Color Hsl(float h,float s,float l)
        {
            Func<float,int> part=n=>{ float q=(n+h/30)%12,a=s*Math.Min(l,1-l); return (int)Math.Round(255*(l-a*Math.Max(-1,Math.Min(q-3,Math.Min(9-q,1))))); };
            return Color.FromArgb(part(0),part(8),part(4));
        }
        internal static Color Mix(Color a,Color b,double t) { return Color.FromArgb((int)(a.R+(b.R-a.R)*t),(int)(a.G+(b.G-a.G)*t),(int)(a.B+(b.B-a.B)*t)); }

        /// <summary>Halfway around the colour wheel, the shorter way. Mixing blue and pink directly gives grey.</summary>
        internal static Color Between(Color a,Color b)
        {
            float d=((b.GetHue()-a.GetHue()+540)%360)-180;
            return Hsl((a.GetHue()+d/2+360)%360,(a.GetSaturation()+b.GetSaturation())/2,(a.GetBrightness()+b.GetBrightness())/2);
        }
        /// <summary>From A over the colour between to B.</summary>
        internal LinearGradientBrush Sweep(RectangleF r,float angle,int alpha,double dark)
        {
            var brush=new LinearGradientBrush(RectangleF.Inflate(r,1,1),A,B,angle);
            Func<Color,Color> tone=c=>Color.FromArgb(alpha,dark>0?Mix(c,Color.Black,dark):Mix(c,Color.White,-dark));
            brush.InterpolationColors=new ColorBlend {Colors=new[]{tone(A),tone(Between(A,B)),tone(B)},Positions=new[]{0f,.5f,1f}};
            return brush;
        }
        /// <summary>The colour an app's icon stands for, or empty for grey ones.</summary>
        internal static Color Of(Bitmap icon)
        {
            double sum=0,r=0,g=0,b=0;
            for(int y=0;y<icon.Height;y+=Math.Max(1,icon.Height/20)) for(int x=0;x<icon.Width;x+=Math.Max(1,icon.Width/20)) {
                Color c=icon.GetPixel(x,y); double weight=c.A/255.0*c.GetSaturation()*(1-Math.Abs(c.GetBrightness()-.5)*1.6);
                if(weight<=.12) continue;
                sum+=weight; r+=c.R*weight; g+=c.G*weight; b+=c.B*weight;
            }
            return sum<6?Color.Empty:Vivid(Color.FromArgb((int)(r/sum),(int)(g/sum),(int)(b/sum)));
        }

        static Bitmap Header(Image image,Size size)
        {
            var result=new Bitmap(size.Width,size.Height,PixelFormat.Format32bppArgb);
            using(var g=Graphics.FromImage(result)) {
                g.InterpolationMode=InterpolationMode.HighQualityBicubic; g.PixelOffsetMode=PixelOffsetMode.HighQuality;
                float scale=Math.Max(size.Width/(float)image.Width,size.Height/(float)image.Height);
                float width=image.Width*scale,height=image.Height*scale;
                g.DrawImage(image,(size.Width-width)/2,(size.Height-height)*.22f,width,height);
                // calmer on the left, where the greeting stands
                using(var shade=new LinearGradientBrush(new Rectangle(-1,0,size.Width+2,size.Height),Color.FromArgb(130,8,8,22),Color.FromArgb(74,8,8,22),0f))
                    g.FillRectangle(shade,0,0,size.Width,size.Height);
            }
            var data=result.LockBits(new Rectangle(Point.Empty,size),ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb);
            try {
                var row=new byte[size.Width*4];
                for(int y=0;y<size.Height;y++) {
                    double t=Math.Max(0,Math.Min(1,(y/(double)size.Height-.38)/.62)); t=1-t*t*(3-2*t);
                    var at=new IntPtr(data.Scan0.ToInt64()+(long)y*data.Stride);
                    Marshal.Copy(at,row,0,row.Length);
                    for(int x=3;x<row.Length;x+=4) row[x]=(byte)(row[x]*t);
                    Marshal.Copy(row,0,at,row.Length);
                }
            } finally { result.UnlockBits(data); }
            return result;
        }
    }

    /// <summary>Shadow and coloured light around the panel: a click-through window right behind it.</summary>
    internal sealed class StartHalo : Form
    {
        readonly Task<Bitmap> making; bool painted;   // made on another core while the panel paints itself
        Bitmap picture { get { return making.Result; } }
        internal StartHalo(Rectangle panel,Rectangle screen,StartLook look,int radius,int reach)
        {
            FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false; StartPosition=FormStartPosition.Manual; TopMost=true;
            Text="Glass Start light";
            var full=Rectangle.Inflate(panel,reach,reach);
            Bounds=Rectangle.Intersect(full,screen);
            var at=new Point(full.Left-Left,full.Top-Top); var size=Size;
            making=Task.Run(()=>Make(full.Size,at,size,reach,radius,look));
        }
        protected override CreateParams CreateParams { get { var p=base.CreateParams; p.ExStyle|=0x80000|0x20|0x80|0x8000000; return p; } }
        protected override bool ShowWithoutActivation { get { return true; } }

        /// <summary>Calculated instead of drawn: GDI+ lets only one thread draw at a time and would hold up the panel.</summary>
        static Bitmap Make(Size size,Point at,Size visible,int reach,int radius,StartLook look)
        {
            Color a=StartLook.Mix(look.A,Color.Black,.12),b=StartLook.Mix(look.B,Color.Black,.12);
            int w=visible.Width,h=visible.Height; var px=new int[w*h];
            var fall=new double[reach*4+2];   // light by distance, in quarters of a pixel
            for(int i=0;i<fall.Length;i++) { double t=Math.Max(0,1-i/(reach*4.0)); fall[i]=t*t*t*200; }
            double hw=size.Width/2.0-reach,hh=size.Height/2.0-reach;
            for(int y=0;y<h;y++) {
                double cy=y-at.Y+.5,qy=Math.Abs(cy-size.Height/2.0)-hh+radius;
                for(int x=0;x<w;x++) {
                    double cx=x-at.X+.5,qx=Math.Abs(cx-size.Width/2.0)-hw+radius;
                    if(qx<=0 && qy<radius-2) { x=Math.Max(x,(int)(at.X+size.Width/2.0+hw-radius)-1); continue; }   // behind the panel
                    double d=qx>0 && qy>0?Math.Sqrt(qx*qx+qy*qy)-radius:Math.Max(qx,qy)-radius;
                    if(d>=reach) continue;
                    int alpha=(int)fall[d<=0?0:(int)(d*4)]; if(alpha==0) continue;
                    double mix=(cx+cy)/(size.Width+size.Height);
                    px[y*w+x]=alpha<<24 | (int)((a.R+(b.R-a.R)*mix)*alpha/255)<<16 | (int)((a.G+(b.G-a.G)*mix)*alpha/255)<<8 | (int)((a.B+(b.B-a.B)*mix)*alpha/255);
                }
            }
            var result=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
            var data=result.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
            Marshal.Copy(px,0,data.Scan0,px.Length);
            result.UnlockBits(data);
            return result;
        }
        internal void Paint(double strength)
        {
            if(!IsHandleCreated || !Native.IsWindows) return;
            if(painted) { Native.SetLayeredAlpha(Handle,(byte)(255*strength)); return; }
            painted=true;
            IntPtr screen=Native.GetDC(IntPtr.Zero),mem=Native.CreateCompatibleDC(screen),bits=IntPtr.Zero,old=IntPtr.Zero;
            try {
                bits=picture.GetHbitmap(Color.FromArgb(0)); old=Native.SelectObject(mem,bits);
                var size=new Native.SIZE(Width,Height); var src=new Native.POINT(0,0); var dst=new Native.POINT(Left,Top);
                var blend=new Native.BLENDFUNCTION {BlendOp=Native.AC_SRC_OVER,SourceConstantAlpha=(byte)(255*strength),AlphaFormat=Native.AC_SRC_ALPHA};
                Native.UpdateLayeredWindow(Handle,screen,ref dst,ref size,mem,ref src,0,ref blend,Native.ULW_ALPHA);
            } finally {
                Native.ReleaseDC(IntPtr.Zero,screen);
                if(bits!=IntPtr.Zero) { Native.SelectObject(mem,old); Native.DeleteObject(bits); }
                Native.DeleteDC(mem);
            }
        }
        protected override void OnPaint(PaintEventArgs e) { }
        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void Dispose(bool disposing) { if(disposing) making.ContinueWith(t=>{ if(t.IsFaulted) Program.Log(t.Exception); else t.Result.Dispose(); }); base.Dispose(disposing); }
    }

    /// <summary>Windows draws its own hint in a grey that cannot be read on dark glass.</summary>
    internal sealed class StartSearchBox : TextBox
    {
        internal string Hint=""; internal Color HintColor=Color.Gray;
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if(m.Msg!=0xF && m.Msg!=0x318 || TextLength!=0) return;
            using(var g=m.Msg==0x318?Graphics.FromHdc(m.WParam):Graphics.FromHwnd(Handle))
                TextRenderer.DrawText(g,Hint,Font,ClientRectangle,HintColor,BackColor,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
        }
    }
}
