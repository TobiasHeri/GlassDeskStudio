using System;
using System.Drawing;
using System.Drawing.Imaging;
using R=GlassDesk.RainOption;
namespace GlassDesk {
    internal sealed partial class RainRenderer {
        [System.Runtime.InteropServices.DllImport(GL)]
        static extern void glTexSubImage2D(int target,int level,int x,int y,int width,int height,int format,int type,IntPtr pixels);
        int artworkWidth;
        public bool TrainPanorama;
        void Artwork(int scene,int quality,int landscape){
            bool wide=scene==7 && TrainPanorama;
            int width=quality==0?1024:scene==7?1942:2048;
            int stamp=wide?-width:width+(scene==7?landscape*2048:0);
            if(artworkWidth==stamp){glBindTexture(3553,7);return;}
            int key=scene*10000+stamp;
            artworkWidth=0;
            if(Reuse(7,key)){artworkWidth=stamp;return;}
            var files=scene==6?new[]{"daymap.jpg","nightmap.jpg","clouds.jpg"}:wide?new[]{"springLeft.png","springWide.png","springRight.png"}:new[]{new[]{"spring.png","springLeft.png","springWide.png","springRight.png"}[landscape]};
            int tile=scene==6?width/2:width*809/1942;
            // Upload one row of the atlas at a time instead of staging a second complete Earth map.
            Texture(7,width,tile*files.Length,IntPtr.Zero);
            if(scene==6) glTexParameteri(3553,10242,10497);
            using(var row=new Bitmap(width,tile,PixelFormat.Format32bppArgb)){
                var rect=new Rectangle(Point.Empty,row.Size);
                for(int i=0;i<files.Length;i++){
                    using(var g=Graphics.FromImage(row))
                    using(var stream=typeof(RainRenderer).Assembly.GetManifestResourceStream("GlassDesk."+files[i]))
                    using(var image=Image.FromStream(stream))g.DrawImage(image,rect);
                    var bits=row.LockBits(rect,ImageLockMode.ReadOnly,row.PixelFormat);
                    try{glTexSubImage2D(3553,0,0,i*tile,width,tile,32993,5121,bits.Scan0);}
                    finally{row.UnlockBits(bits);}
                }
            }
            Publish(7,key);
            artworkWidth=stamp;
        }
        long minute=-1;
        float longitude,declination;
        void Solar(RainStyle style,Effect fx){
            var utc=DateTime.UtcNow;
            if(style[R.RealTime]>0 && minute!=utc.Ticks/TimeSpan.TicksPerMinute){
                minute=utc.Ticks/TimeSpan.TicksPerMinute;
                double season=(utc.DayOfYear-81)*Math.PI*2/365.2422;
                double correction=9.87*Math.Sin(2*season)-7.53*Math.Cos(season)-1.5*Math.Sin(season);
                longitude=(float)(.5-(utc.TimeOfDay.TotalMinutes+correction)/1440);
                declination=(float)(.4091*Math.Sin(season));
            }
            vector(fx.A,style[R.Clouds]*.01f,style[R.Atmosphere]*.01f,style[R.Stars]*.01f,style[R.RealTime]>0?longitude:style[R.Sun]*.01f);
            vector(fx.C,style[R.RealTime],declination,0,0);
        }
    }
}