using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using R = GlassDesk.RainOption;

namespace GlassDesk
{
    // One small glyph texture per context. All visible glyphs are submitted in batches.
    internal sealed partial class RainRenderer : IDisposable
    {
        const string GL="opengl32.dll";
        [DllImport("user32")] static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32")] static extern int ReleaseDC(IntPtr h,IntPtr dc);
        [DllImport("gdi32")] static extern int ChoosePixelFormat(IntPtr dc,byte[] p);
        [DllImport("gdi32")] static extern int GetPixelFormat(IntPtr dc);
        [DllImport("gdi32")] static extern bool SetPixelFormat(IntPtr dc,int id,byte[] p);
        [DllImport("gdi32")] static extern bool SwapBuffers(IntPtr dc);
        [DllImport(GL)] static extern IntPtr wglCreateContext(IntPtr dc);
        [DllImport(GL)] static extern bool wglDeleteContext(IntPtr rc);
        [DllImport(GL)] static extern bool wglMakeCurrent(IntPtr dc,IntPtr rc);
        [DllImport(GL)] static extern IntPtr glGetString(int key);
        [DllImport(GL)] static extern void glEnable(int cap);
        [DllImport(GL)] static extern void glBlendFunc(int a,int b);
        [DllImport(GL)] static extern void glTexParameteri(int target,int param,int value);
        [DllImport(GL)] static extern void glTexImage2D(int target,int level,int format,int w,int h,int border,int input,int type,IntPtr data);
        [DllImport(GL)] static extern void glViewport(int x,int y,int w,int h);
        [DllImport(GL)] static extern void glClearColor(float r,float g,float b,float a);
        [DllImport(GL)] static extern void glClear(int mask);
        [DllImport(GL)] static extern void glInterleavedArrays(int format,int stride,IntPtr ptr);
        [DllImport(GL)] static extern void glReadPixels(int x,int y,int w,int h,int format,int type,[Out] int[] data);
        /// <summary>The finished frame, bottom row first. Only valid from Frame's beforeSwap.</summary>
        internal static int[] Pixels(Size size) {
            var data=new int[size.Width*size.Height];
            glReadPixels(0,0,size.Width,size.Height,0x80E1,5121,data);
            return data;
        }
        [DllImport(GL)] static extern void glDrawArrays(int mode,int first,int count);

        struct Vertex { public float U,V; public uint Color; public float X,Y,Z; }
        Vertex[] mesh;
        GCHandle pin;
        int count,alphabet=-1,glow=-1,glyphs;
        IntPtr hwnd,dc,rc;
        public string Driver;
        public int Quads;
        public bool Dim;
        int exposure;
        float shiftX,shiftY;
        public RainRenderer(IntPtr window,RainRenderer shared=null)
        {
            hwnd=window;
            try {
                dc=GetDC(hwnd);
                var p=new byte[40]; p[0]=40; p[2]=1; p[4]=37; p[9]=32; // draw to window, GL, double buffered
                if(dc==IntPtr.Zero || (GetPixelFormat(dc)==0 && !SetPixelFormat(dc,ChoosePixelFormat(dc,p),p)))
                    throw new InvalidOperationException("Wallpaper pixel format");
                rc=wglCreateContext(dc);
                if(shared!=null && rc!=IntPtr.Zero && shared.rc!=IntPtr.Zero && wglShareLists(shared.rc,rc))
                    images=shared.images;
                if(rc==IntPtr.Zero || !wglMakeCurrent(dc,rc)) throw new InvalidOperationException("Wallpaper GL context");
                Driver=Marshal.PtrToStringAnsi(glGetString(0x1F01));
                glEnable(3553); glEnable(3042); glBlendFunc(770,771);
                glTexParameteri(3553,10241,9729); glTexParameteri(3553,10240,9729);
            } catch { Dispose(); throw; }
        }
        public void Dispose() {
            if(rc!=IntPtr.Zero){
                try{ ReleaseResources(wglMakeCurrent(dc,rc)); }
                catch(Exception e){Program.Log(e);}
            }
            wglMakeCurrent(IntPtr.Zero,IntPtr.Zero);
            if(rc!=IntPtr.Zero) { wglDeleteContext(rc); rc=IntPtr.Zero; }
            if(dc!=IntPtr.Zero) { ReleaseDC(hwnd,dc); dc=IntPtr.Zero; }
            if(pin.IsAllocated) pin.Free();
        }
        void Atlas(int set,int halo)
        {
            if(set==alphabet && halo==glow) return;
            const string digits="0123456789";
            string chars=new[]{"アイウエオカキクケコサシスセソタチツテトナニヌネノハヒフヘホマミムメモヤユヨラリルレロワヲン"+digits,
                digits,"01","ABCDEFGHIJKLMNOPQRSTUVWXYZ"+digits,"<>/{[]}?!@#$%&*+=~:;"}[set];
            glyphs=chars.Length;
            using(var img=new Bitmap(256,256,PixelFormat.Format32bppArgb)) {
                using(var g=Graphics.FromImage(img))
                using(var font=new Font(set==0?"Yu Gothic UI":"Consolas",21,FontStyle.Regular,GraphicsUnit.Pixel))
                using(var fmt=new StringFormat { Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center }) {
                    g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    for(int i=0;i<glyphs;i++) g.DrawString(chars[i].ToString(),font,Brushes.White,16+i%8*32,16+i/8*32,fmt);
                }
                var bits=img.LockBits(new Rectangle(0,0,256,256),ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb);
                try {
                    var pixels=new int[65536];
                    Marshal.Copy(bits.Scan0,pixels,0,pixels.Length);
                    var mask=new int[65536];
                    for(int i=0;i<mask.Length;i++) mask[i]=(int)((uint)pixels[i]>>24);
                    for(int i=0;i<mask.Length;i++) {
                        int a=mask[i],x=i%32,y=i/256%32;
                        if(halo>0 && x>=3 && x<29 && y>=3 && y<29) {
                            int sum=0;
                            for(int j=-3;j<=3;j++) for(int k=-3;k<=3;k++) sum+=mask[i+j*256+k];
                            a=Math.Min(255,a+sum*halo/3150);
                        }
                        pixels[i]=(a<<24)|0xffffff;
                    }
                    Marshal.Copy(pixels,0,bits.Scan0,pixels.Length);
                    glTexImage2D(3553,0,6408,256,256,0,6408,5121,bits.Scan0);
                } finally { img.UnlockBits(bits); }
            }
            alphabet=set; glow=halo;
        }
        static uint Mix(uint n) {
            unchecked { n^=n>>16; n*=0x7feb352d; n^=n>>15; n*=0x846ca68b; return n^(n>>16); }
        }
        void Flush() { if(count>0) { glDrawArrays(7,0,count); Quads+=count/4; count=0; } }
        void Glyph(int id,float x,float y,float w,float h,uint c) {
            float u=id%8*.125f,v=id/8*.125f;
            mesh[count++]=new Vertex{Z=0,U=u,V=v,X=x,Y=y,Color=c};
            mesh[count++]=new Vertex{Z=0,U=u+.125f,V=v,X=x+w,Y=y,Color=c};
            mesh[count++]=new Vertex{Z=0,U=u+.125f,V=v+.125f,X=x+w,Y=y-h,Color=c};
            mesh[count++]=new Vertex{Z=0,U=u,V=v+.125f,X=x,Y=y-h,Color=c};
            if(count==mesh.Length) Flush();
        }
        static int Channel(int a,int b,float t,float bright) {
            return Math.Min(255,(int)(((a&255)*(1-t)+(b&255)*t)*bright));
        }
        readonly uint[] palette=new uint[100];
        int cachedLength, cachedGradient, cachedA, cachedB, cachedBrightness, cachedOpacity;
        void UpdatePalette(RainStyle s,int length,int gradient,int a,int b) {
            if(length==cachedLength && gradient==cachedGradient && a==cachedA && b==cachedB &&
                cachedBrightness==exposure && cachedOpacity==s[R.Opacity]) return;
            cachedLength=length; cachedGradient=gradient; cachedA=a; cachedB=b;
            cachedOpacity=s[R.Opacity]; cachedBrightness=exposure;
            float opacity=cachedOpacity*2.55f, bright=cachedBrightness*.01f;
            for(int j=0;j<length;j++) {
                float f=j/(float)(length-1), t=gradient==0?0:f;
                int color=Channel(a>>16,b>>16,t,bright)|(Channel(a>>8,b>>8,t,bright)<<8)|(Channel(a,b,t,bright)<<16);
                palette[j]=(uint)(color|((int)(opacity*Math.Pow(1-f,1.65))<<24));
            }
        }
        // Integrate only elapsed time. Re-scaling the entire session jumps the camera.
        internal sealed class MotionClock {
            double last;
            public double Motion, Mutation, Rain, Wind, Train, Gap;
            public void Advance(double now,RainStyle s) {
                if(now<last) { Cycle=last=Motion=Mutation=Rain=Wind=Train=Gap=0; }
                double dt=now-last;
                last=now;
                double step=dt*s[R.Speed]/20.0;
                Motion+=step;
                Mutation+=dt*s[R.Mutation];
                Rain+=dt*(.25+.018*s[R.Fall]);
                Wind+=step*(.07+.0029*s[R.Wind]);
                // Finish the current train before adopting a new timetable.
                if(Gap==0) Gap=50-.32*s[R.Train];
                Train+=step;
                if(Train>=Gap) {
                    double cycles=Math.Floor(Train/Gap);
                    Cycle+=cycles;
                    Train%=Gap;
                    Gap=50-.32*s[R.Train];
                }
            }
            public double Cycle;
            public MotionClock Copy(){return (MotionClock)MemberwiseClone();}
        }
        MotionClock motion=new MotionClock();
        internal MotionClock Clock {get{return motion;} set{motion=value;}}
        public void Frame(RainStyle s,int tint,Rectangle area,Size world,float scale,double seconds,Point mouse,bool low,Action beforeSwap=null)
        {
            if(area.Width<=0 || area.Height<=0) return;
            if(!wglMakeCurrent(dc,rc)) throw new InvalidOperationException("Lost wallpaper context");
            motion.Advance(seconds,s);
            bool protect=s[R.Oled]!=0;
            exposure=Dim?Math.Min(52,s[R.Brightness]/2):protect?Math.Min(85,s[R.Brightness]):s[R.Brightness];
            shiftX=protect?(float)Math.Sin(seconds*.028)*2:0;
            shiftY=protect?(float)Math.Sin(seconds*.037)*2:0;
            if(previous!=s[R.Scene]) {
                if(previous>0 && s[R.Scene]==0 && bufferWidth>0){
                    Texture(2,1,1,IntPtr.Zero);glBindTexture(3553,0);bufferWidth=bufferHeight=0;
                }
                if(previous==0 && pin.IsAllocated) { pin.Free(); mesh=null; }
                if(noiseReady && s[R.Scene]!=1 && s[R.Scene]!=3){Drop(1);noiseReady=false;}
                if(previous>=6) { Drop(7); artworkWidth=0; glBindTexture(3553,0); }
                if(previous==5) ReleaseFlow();
                if(previous==4) { Texture(4,1,1,IntPtr.Zero); boardSize=Size.Empty; glBindTexture(3553,0); }
                if(previous==2) { Texture(3,1,1,IntPtr.Zero); cachedBuffer=Size.Empty; glBindTexture(3553,0); }
                if(previous>0 && effects[previous]!=null) {
                    Proc<One>("DeleteProgram")(effects[previous].Id); effects[previous]=null;
                }
                previous=s[R.Scene];
            }
            if(s[R.Scene]!=0 && DrawScene(s,area,world,seconds,low,mouse)) {
                Quads=0;
                if(beforeSwap!=null) beforeSwap();
                if(!SwapBuffers(dc)) throw new InvalidOperationException("Wallpaper swap failed");
                return;
            }
            if(mesh==null) {
                mesh=new Vertex[4096*4];
                pin=GCHandle.Alloc(mesh,GCHandleType.Pinned);
                glInterleavedArrays(0x2A29,0,pin.AddrOfPinnedObject());
            }
            Atlas(s[R.Alphabet],s[R.Glow]);
            glViewport(0,0,area.Width,area.Height);
            int bg=s.Colors[0],a=s[R.Tint]==1?tint:s.Colors[1],b=s.Colors[2];
            float background=(protect || Dim)?exposure/25500f:1/255f;
            glClearColor((bg>>16)*background,((bg>>8)&255)*background,(bg&255)*background,1);
            glClear(16384); Quads=0;
            int length=s[R.Trail],gradient=s[R.Gradient];
            UpdatePalette(s,length,gradient,a,b);
            float sx=2f/area.Width,sy=2f/area.Height;
            int layers=low || s[R.Quality]==0 || s[R.Eco]>0?1:1+s[R.Depth];
            for(int layer=layers-1;layer>=0;layer--) {
                float cell=Math.Max(7,s[R.Size]*scale*(layer==0?1:.72f)), step=cell+s[R.Gap]*scale;
                int rows=(int)Math.Ceiling(world.Height/cell);
                double travel=motion.Motion*20*(layer==0?1:.56);
                for(int col=Math.Max(0,(int)(area.X/step)-1);col*step<area.Right+cell;col++) {
                    uint seed=Mix((uint)(col+37+layer*65536));
                    if(seed%100>=s[R.Density]) continue;
                    int period=rows+length+(int)(seed>>16)%32;
                    double phase=travel+(seed>>8)%period;
                    int head=(int)(phase%period);
                    float x=col*step-area.X;
                    int first=Math.Max(0,head-(int)(area.Bottom/cell)-1),last=Math.Min(length,head-(int)(area.Top/cell)+2);
                    first=Math.Max(first,head-rows+1);last=Math.Min(last,head+1);
                    if(last<=first)continue;
                    uint shift=(uint)(motion.Mutation+seed%100*.01);
                    uint rainbow=0;
                    if(gradient==2) {
                        double q=seconds*.8+col*.023;
                        float factor=exposure*.01f;
                        rainbow=(uint)(Math.Min(255,(int)(factor*(128+127*Math.Cos(q))))|
                            (Math.Min(255,(int)(factor*(128+127*Math.Cos(q+2.1))))<<8)|
                            (Math.Min(255,(int)(factor*(128+127*Math.Cos(q+4.2))))<<16));
                    }
                    for(int j=first;j<last;j++) {
                        int row=head-j;
                        if(palette[j]<0x01000000)continue;
                        float y=row*cell-area.Y,dx=x;
                        if(s[R.Mouse]!=0) {
                            float mx=x-mouse.X,my=y-mouse.Y,d=mx*mx+my*my;
                            if(d<14400) { float push=(14400-d)/16000; dx+=mx*push; y+=my*push; }
                        }
                        uint c=palette[j];
                        if(gradient==2) c=(c&0xff000000)|rainbow;
                        if(layer!=0) c=(c&0xffffff)|(((c>>24)/3)<<24);
                        if(c<0x01000000) continue;
                        int glyph=(int)(Mix(seed+(uint)row*701+shift+(uint)(phase/period)*293)%glyphs);
                        Glyph(glyph,-1+(dx-cell*.24f+shiftX)*sx,1-(y-cell*.24f+shiftY)*sy,cell*1.48f*sx,cell*1.48f*sy,c);
                    }
                }
            }
            Flush();
            if(!WindowRain(s,area,world,seconds,area.Width,area.Height) && bufferWidth>0){
                Texture(2,1,1,IntPtr.Zero);glBindTexture(3553,0);bufferWidth=bufferHeight=0;
            }
            if(beforeSwap!=null) beforeSwap();
            if(!SwapBuffers(dc)) throw new InvalidOperationException("Wallpaper swap failed");
        }
    }
}
