using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace GlassDesk
{
    // C# port of HeightProfile, RimShift, ShapeDist and ApplyGradeTint from
    // rustyfiles rf-glass/glass.hlsl (MIT, see LICENSE). Snapshot at open:
    // no persistent screen capture or rendering while the menu is idle.
    internal static class HyperGlass
    {
        static double HeightProfile(double t)
        {
            return Math.Pow(Math.Max(0,t*(4-t*(6-t*(4-t)))),.25);
        }
        internal static double RimShift(double t,double width,double thickness)
        {
            if(t>=1) return 0;
            double a=Math.Max(t,.001), b=Math.Min(a+.001,1);
            double angle=Math.Atan((HeightProfile(b)-HeightProfile(a))/.001*thickness/width);
            return thickness*Math.Tan(angle-Math.Asin(Math.Sin(angle)/1.5));
        }
        static int Grade(int c,double luma,int tint,double opacity)
        {
            double sat=Math.Min(255,Math.Max(0,luma+(c-luma)*1.28));
            return (int)((sat*.80*.85+127.5*.15)*(1-opacity)+tint*opacity);
        }
        internal static Bitmap Make(Rectangle bounds,Settings s,float scale)
        {
            int step=Math.Max(1,(int)Math.Round(s.StartBlur*scale*.65));
            int w=Math.Max(2,bounds.Width/step),h=Math.Max(2,bounds.Height/step);
            var tint=ColorTranslator.FromHtml("#"+s.StartColor);
            using(var capture=LiquidSurface.Capture(bounds))
            using(var tiny=new Bitmap(w,h,PixelFormat.Format32bppRgb)) {
                using(var g=Graphics.FromImage(tiny)) {
                    g.InterpolationMode=InterpolationMode.HighQualityBilinear;
                    g.DrawImage(capture,new Rectangle(0,0,w,h));
                }
                var data=tiny.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadWrite,PixelFormat.Format32bppRgb);
                try {
                    int[] pixels=new int[w*h],output=new int[w*h];
                    Marshal.Copy(data.Scan0,pixels,0,pixels.Length);
                    double radius=s.StartRadius*scale/step, rim=12*scale/step, alpha=s.StartOpacity*.01;
                    for(int i=0;i<pixels.Length;i++) {
                        int p=pixels[i],r=(p>>16)&255,g=(p>>8)&255,b=p&255;
                        double lum=r*.2126+g*.7152+b*.0722;
                        pixels[i]=(Grade(r,lum,tint.R,alpha)<<16)|(Grade(g,lum,tint.G,alpha)<<8)|Grade(b,lum,tint.B,alpha);
                    }
                    for(int y=0;y<h;y++) for(int x=0;x<w;x++) {
                        double dx=x+.5-w*.5,dy=y+.5-h*.5;
                        double qx=Math.Abs(dx)-w*.5+radius,qy=Math.Abs(dy)-h*.5+radius;
                        double nx=Math.Max(qx,0),ny=Math.Max(qy,0),length=Math.Sqrt(nx*nx+ny*ny);
                        double depth=radius-length-Math.Min(0,Math.Max(qx,qy));
                        if(depth>=rim) { output[y*w+x]=pixels[y*w+x]; continue; }
                        if(length>0) { nx/=length; ny/=length; }
                        else if(qx>qy) nx=1; else ny=1;
                        double shift=RimShift(depth/rim,rim,rim*.9);
                        int sx=(int)Math.Round(x-Math.Sign(dx)*nx*shift),sy=(int)Math.Round(y-Math.Sign(dy)*ny*shift);
                        output[y*w+x]=pixels[Math.Max(0,Math.Min(h-1,sy))*w+Math.Max(0,Math.Min(w-1,sx))];
                    }
                    Marshal.Copy(output,0,data.Scan0,output.Length);
                } finally { tiny.UnlockBits(data); }
                var result=new Bitmap(bounds.Width,bounds.Height);
                using(var g=Graphics.FromImage(result))
                using(var edges=new ImageAttributes()) {
                    edges.SetWrapMode(WrapMode.TileFlipXY);
                    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    g.DrawImage(tiny,new Rectangle(Point.Empty,bounds.Size),0,0,w,h,GraphicsUnit.Pixel,edges);
                }
                return result;
            }
        }
    }
}
