using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using R=GlassDesk.RainOption;

namespace GlassDesk
{
    internal sealed partial class RainRenderer
    {
        // Matrix uses the context-local default texture. Mutable targets always get unique names.
        [DllImport(GL,CharSet=CharSet.Ansi,ExactSpelling=true)] static extern IntPtr wglGetProcAddress(string name);
        [DllImport(GL,EntryPoint="glBindTexture")] static extern void BindRaw(int target,int texture);
        [DllImport(GL)] static extern void glGenTextures(int count,out int id);
        [DllImport(GL)] static extern void glDeleteTextures(int count,ref int id);
        [DllImport(GL)] static extern void glFinish();
        [DllImport(GL)] static extern bool wglShareLists(IntPtr source,IntPtr destination);
        // All contexts are driven by one thread. Publish only complete immutable images.
        sealed class ImageRef { public int Name,Users; }
        System.Collections.Generic.Dictionary<int,ImageRef> images=new System.Collections.Generic.Dictionary<int,ImageRef>();
        readonly int[] names=new int[8],keys=new int[8];
        int TextureName(int slot){
            if(slot!=0 && names[slot]==0)glGenTextures(1,out names[slot]);
            return names[slot];
        }
        void glBindTexture(int target,int slot){BindRaw(target,TextureName(slot));}
        void Drop(int slot,bool current=true){
            int name=names[slot],key=keys[slot];
            names[slot]=keys[slot]=0;
            if(key!=0){
                if(--images[key].Users>0)return;
                images.Remove(key);
            }
            if(current && name!=0)glDeleteTextures(1,ref name);
        }
        bool Reuse(int slot,int key){
            Drop(slot);
            ImageRef item;
            if(!images.TryGetValue(key,out item))return false;
            item.Users++; names[slot]=item.Name; keys[slot]=key;
            glBindTexture(3553,slot);
            return true;
        }
        void Publish(int slot,int key){
            glFinish();
            images.Add(key,new ImageRef{Name=names[slot],Users=1});
            keys[slot]=key;
        }
        internal bool SharesAtlas(RainRenderer other){
            return images==other.images && keys[7]!=0 && names[7]==other.names[7];
        }
        void ReleaseResources(bool current){
            for(int i=1;i<names.Length;i++)Drop(i,current);
            if(!current || use==null)return;
            var delete=Proc<One>("DeleteProgram");
            foreach(var fx in effects)if(fx!=null)delete(fx.Id);
            if(flow!=null)delete(flow.Id);
            if(optics!=null)delete(optics.Id);
            if(blossom!=null)delete(blossom.Id);
            if(rain!=null)delete(rain.Id);
        }
        [DllImport(GL)] static extern void glDisable(int cap);
        [DllImport(GL)] static extern void glBegin(int mode);
        [DllImport(GL)] static extern void glEnd();
        [DllImport(GL)] static extern void glTexCoord2f(float x,float y);
        [DllImport(GL)] static extern void glVertex2f(float x,float y);
        [DllImport(GL)] static extern void glColor4f(float r,float g,float b,float a);
        [DllImport(GL)] static extern void glCopyTexSubImage2D(int target,int level,int dx,int dy,int x,int y,int w,int h);
        delegate int CreateShader(int type);
        delegate int CreateProgram();
        delegate void ShaderSource(int id,int count,ref IntPtr text,IntPtr length);
        delegate void One(int id);
        delegate void Attach(int program,int shader);
        delegate void Query(int id,int key,out int value);
        delegate void Info(int id,int max,out int n,StringBuilder message);
        delegate int Location(int id,string name);
        delegate void Vector(int slot,float x,float y,float z,float w);
        internal bool IsPreview;
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        internal sealed class Globe {
            bool pressed, dragging;
            Point previous;
            internal float Turns, Tilt;
            internal void Update(bool down,Point p,double cx,double cy,double radius,Func<bool> allowed) {
                if(down && !pressed) {
                    double dx=p.X-cx,dy=p.Y-cy;
                    dragging=dx*dx+dy*dy<=radius*radius && allowed();
                } else if(down && dragging) {
                    Turns=(float)((Turns-(p.X-previous.X)/(radius*4))%1);
                    Tilt=(float)Math.Max(-1.55,Math.Min(1.55,Tilt-(p.Y-previous.Y)/radius));
                }
                pressed=down; previous=p;
            }
        }
        Globe globe;
        void RotateEarth(RainStyle s,Point p,Size world,ref float x,ref float y) {
            if(s[R.Mouse]==0) { globe=null; return; }
            if(globe==null) globe=new Globe();
            double radius=(.13+.0039*s[R.Radius])*Math.Min(world.Width,world.Height)/(.8+.005*s[R.Distance]);
            globe.Update(GetAsyncKeyState(1)<0,p,world.Width*(.12+.0076*s[R.East]),
                world.Height*(.88-.0076*s[R.North]),radius,CanRotate);
            x=globe.Turns; y=globe.Tilt;
        }
        bool CanRotate() {
            return IsPreview || DesktopDoubleClick.OnDesktop(System.Windows.Forms.Cursor.Position);
        }
        static T Proc<T>(string name) where T:class {
            IntPtr p=wglGetProcAddress("gl"+name);
            if(p.ToInt64()>=-1 && p.ToInt64()<=3) throw new NotSupportedException(name);
            return (T)(object)Marshal.GetDelegateForFunctionPointer(p,typeof(T));
        }
        static void Verify(int id,bool program) {
            int ok;
            string what=program?"Program":"Shader";
            Proc<Query>("Get"+what+"iv")(id,program?0x8B82:0x8B81,out ok);
            if(ok!=0) return;
            var msg=new StringBuilder(2048);
            Proc<Info>("Get"+what+"InfoLog")(id,2048,out ok,msg);
            throw new InvalidOperationException(what+" "+msg);
        }
        sealed class Effect {
            public int Id,View,Position,Sky,Shade,Light,A,B,C,Pointer;
            public Effect(string code) {
                int shader=Proc<CreateShader>("CreateShader")(0x8B30);
                IntPtr source=Marshal.StringToHGlobalAnsi(code);
                try {
                    Proc<ShaderSource>("ShaderSource")(shader,1,ref source,IntPtr.Zero);
                    Proc<One>("CompileShader")(shader);
                    Verify(shader,false);
                    Id=Proc<CreateProgram>("CreateProgram")();
                    Proc<Attach>("AttachShader")(Id,shader);
                    Proc<One>("LinkProgram")(Id);
                    Verify(Id,true);
                    var loc=Proc<Location>("GetUniformLocation");
                    A=loc(Id,"a"); B=loc(Id,"b"); C=loc(Id,"c"); Pointer=loc(Id,"pointer");
                    View=loc(Id,"view"); Position=loc(Id,"position");
                    Sky=loc(Id,"sky"); Shade=loc(Id,"shade"); Light=loc(Id,"light");
                } catch {
                    if(Id!=0) Proc<One>("DeleteProgram")(Id);
                    throw;
                } finally {
                    Marshal.FreeHGlobal(source);
                    Proc<One>("DeleteShader")(shader);
                }
            }
        }
        readonly Effect[] effects=new Effect[RainStyle.Scenes.Length];
        readonly bool[] failed=new bool[RainStyle.Scenes.Length];
        [DllImport(GL)] static extern void glGetIntegerv(int key,out int value);
        int textureLimit;
        One use;
        Vector vector;
        int bufferWidth,bufferHeight;
        void Texture(int id,int width,int height,IntPtr data) {
            glBindTexture(3553,id);
            glTexParameteri(3553,10241,9729); glTexParameteri(3553,10240,9729);
            glTexParameteri(3553,10242,id==1?10497:33071);
            glTexParameteri(3553,10243,id==1?10497:33071);
            glTexImage2D(3553,0,6408,width,height,0,6408,5121,data);
        }
        void InitEffects() {
            glGetIntegerv(0x0D33,out textureLimit);
            vector=Proc<Vector>("Uniform4f");
            use=Proc<One>("UseProgram");
        }
        bool noiseReady;
        void NoiseTexture() {
            if(noiseReady)return;
            if(Reuse(1,1)){noiseReady=true;return;}
            var noise=new byte[256*256*4];
            new Random(307).NextBytes(noise);
            // Pack the next depth slice alongside this one for a single filtered lookup.
            for(int y=0;y<256;y++) for(int x=0;x<256;x++)
                noise[(y*256+x)*4+1]=noise[(((y+17)&255)*256+((x+37)&255))*4];
            var data=GCHandle.Alloc(noise,GCHandleType.Pinned);
            try { Texture(1,256,256,data.AddrOfPinnedObject()); Publish(1,1); noiseReady=true; }
            finally { data.Free(); }
        }
        static void Quad() {
            glBegin(7);
            glTexCoord2f(0,0); glVertex2f(-1,-1);
            glTexCoord2f(1,0); glVertex2f(1,-1);
            glTexCoord2f(1,1); glVertex2f(1,1);
            glTexCoord2f(0,1); glVertex2f(-1,1);
            glEnd();
        }
        void Colour(int slot,int c,float extra) {
            vector(slot,(c>>16)/255f,((c>>8)&255)/255f,(c&255)/255f,extra);
        }
        Effect blossom;
        // Invert the original cell field once per flake. The GPU only shades its small ellipse.
        static double Fraction(double v){return v-Math.Floor(v);}
        static double CellNoise(int x,int y){
            double u=Fraction(x*.1031),v=Fraction(y*.103),w=Fraction(x*.0973);
            double d=u*(v+33.33)+v*(w+33.33)+w*(u+33.33);
            return Fraction((u+v+2*d)*(w+d));
        }
        static void Corner(double x,double y,int u,int v){
            glTexCoord2f(u,v);glVertex2f((float)x,(float)y);
        }
        void Blossoms(RainStyle s,Rectangle area,Size world,int quality,float mx,float my,float hour){
            if(s[R.Petals]==0)return;
            if(blossom==null) blossom=new Effect(Header+@"void main(){
                float alpha=1.-smoothstep(.56,1.,length(gl_TexCoord[0].xy));
                gl_FragColor=vec4(sky.rgb,alpha);}");
            double aspect=(double)world.Width/world.Height;
            double scale=.978*Math.Min(1,2.4/aspect);
            double width=TrainPanorama?6.8:aspect*scale,height=TrainPanorama?.982:scale;
            double dx=2.0*world.Width/width/area.Width,dy=2.0*world.Height/height/area.Height;
            double night=Math.Max(0,Math.Min(1,(Math.Cos((hour-13)*Math.PI/12)+.45)/.48));
            night=s[R.Day]==3?1-night*night*(3-2*night):s[R.Day]==2?1:0;
            float light=(float)(exposure*.01*(1-.43*night));
            use(blossom.Id);vector(blossom.Sky,light,light*.72f,light*.81f,1);
            glEnable(3042);
            double t=motion.Motion;
            glBegin(7);
            try{
                for(int k=0;k<(quality==0?3:6);k++){
                    double offset=(TrainPanorama?0:.016)+(k>=3?.04:0);
                    double left=1.2+width*((area.Left+shiftX)/world.Width-.5)+offset*mx;
                    double bottom=.5+height*((world.Height-area.Bottom+shiftY)/world.Height-.5)+offset*my;
                    double f=7.5-k*.62,ox=-motion.Wind+k*6.3,oy=t*(.26+.08*k);
                    int xmax=(int)Math.Ceiling((left+2/dx)*f+ox+.34);
                    int ymax=(int)Math.Ceiling((bottom+2/dy)*f+oy);
                    for(int j=(int)Math.Floor(bottom*f+oy);j<ymax;j++)
                    for(int i=(int)Math.Floor(left*f+ox-.34);i<xmax;i++){
                        double n=CellNoise(i+4*k,j+4*k);
                        if(n>s[R.Petals]*.0065) continue;
                        double gy=j+.5-(CellNoise(i,j)-.5)*.6;
                        double gx=i+.5-(n-.5)*.6-.34*Math.Sin(gy+1.5*k+t*.36);
                        double x=((gx-ox)/f-left)*dx-1,y=((gy-oy)/f-bottom)*dy-1;
                        double angle=t*(1.5+n)+23*n,r=(.031+.049*n)/f;
                        double cs=r*Math.Cos(angle),sn=r*Math.Sin(angle),thin=1.45+1.3*Math.Abs(Math.Sin(t+36*n));
                        double ux=cs*dx,uy=-sn*dy,vx=sn*dx/thin,vy=cs*dy/thin;
                        Corner(x-ux-vx,y-uy-vy,-1,-1);Corner(x+ux-vx,y+uy-vy,1,-1);
                        Corner(x+ux+vx,y+uy+vy,1,1);Corner(x-ux+vx,y-uy+vy,-1,1);
                    }
                }
            }finally{glEnd();glDisable(3042);use(0);}
        }
        Effect rain;
        bool rainFailed;
        bool WindowRain(RainStyle style,Rectangle area,Size world,double time,int w,int h) {
            if(style[R.Wet]==0 || style[R.Drops]==0 || rainFailed){
                if(rain!=null){Proc<One>("DeleteProgram")(rain.Id);rain=null;}
                return false;
            }
            try {
                if(use==null) InitEffects();
                if(rain==null) rain=new Effect(Header+Source("common")+Source("rain"));
                if(w>textureLimit || h>textureLimit) throw new NotSupportedException("Rain surface too large");
                glDisable(3042);
                glBindTexture(3553,2);
                if(bufferWidth!=w || bufferHeight!=h) { Texture(2,w,h,IntPtr.Zero); bufferWidth=w; bufferHeight=h; }
                glCopyTexSubImage2D(3553,0,0,0,0,0,w,h);
                glViewport(0,0,area.Width,area.Height);
                use(rain.Id);
                vector(rain.View,1,1,world.Width,world.Height);
                vector(rain.Position,area.Left,world.Height-area.Bottom,(float)time,0);
                vector(rain.A,.01f*style[R.Drops],.01f*style[R.DropSize],(float)motion.Rain,.01f*style[R.Bend]);
                vector(rain.B,.01f*style[R.Blur],style[R.Thunder],world.Height/(float)area.Width,world.Height/(float)area.Height);
                Quad(); return true;
            } catch(Exception ex) {
                rainFailed=true; Program.Log(new InvalidOperationException("Rainy Window disabled",ex)); return false;
            } finally {
                if(use!=null) use(0); glBindTexture(3553,0); glEnable(3042);
            }
        }
        Size boardSize,boardWorld;
        Rectangle boardArea;
        int boardKey;
        void Circuit(RainStyle style,Rectangle area,Size world,int w,int h) {
            int key=style[R.Seed]*101+style[R.Grid];
            glBindTexture(3553,4);
            if(boardSize==new Size(w,h) && boardArea==area && boardWorld==world && key==boardKey) return;
            var fx=new Effect(Header+Source("common")+Source("board"));
            try {
                Texture(4,w,h,IntPtr.Zero);
                glTexParameteri(3553,10240,9728);
                glDisable(0x0BD0);
                use(fx.Id);
                vector(fx.View,area.Width/(float)w,area.Height/(float)h,world.Width,world.Height);
                vector(fx.Position,area.Left,world.Height-area.Bottom,0,0);
                vector(fx.A,style[R.Grid]*.01f,style[R.Seed],0,0);
                Quad();
                glCopyTexSubImage2D(3553,0,0,0,0,0,w,h);
                boardKey=key; boardSize=new Size(w,h); boardWorld=world; boardArea=area;
            } finally { use(0); glEnable(0x0BD0); Proc<One>("DeleteProgram")(fx.Id); }
        }
        int previous=-1;
        public int AutoLevel=1;
        public double AutoScale=1;
        public bool AdjustResolution(bool raise){
            // Use smaller intermediate steps before changing shader detail or simulation size.
            if(raise){
                if(AutoScale<1){ AutoScale=1;return true; }
                if(AutoLevel>=2)return false;
                AutoLevel++;
            }else{
                if(AutoLevel==0)return false;
                if(AutoScale==1){ AutoScale=.86;return true; }
                AutoLevel--; AutoScale=1;
            }
            return true;
        }
        public float Bass,Volume,Load,Memory;
        static string Source(string name) {
            using(var file=typeof(RainRenderer).Assembly.GetManifestResourceStream("GlassDesk."+name+".glsl"))
            using(var reader=new System.IO.StreamReader(file)) return reader.ReadToEnd();
        }
        static string Shader(int scene) {
            if(scene==1) return Clouds;
            if(scene==2) return BlackHole;
            return Source("common")+Source("scene"+scene);
        }
        bool DrawScene(RainStyle style,Rectangle area,Size world,double time,bool low,Point mouse) {
            int scene=style[R.Scene];
            if(failed[scene]) return false;
            try {
                if(use==null) InitEffects();
                if(scene==1 || scene==3)NoiseTexture();
                var effect=effects[scene]??(effects[scene]=new Effect(Header+Shader(scene)));
                int quality=low || style[R.Eco]!=0?0:style[R.Quality];
                if(quality==3) quality=AutoLevel;
                int limit=quality==0?330000:quality==1?1250000:2880000;
                // Keep the photon ring at pixel resolution on 3440 x 1440 displays.
                // The optics texture uses two adjacent maps, each one viewport wide.
                if(scene==3) limit=quality==0?252000:quality==1?950000:2200000;
                if(scene>3) limit=quality==0?516000:quality==1?2080000:8400000;
                if(scene==7 && quality==1)limit=TrainPanorama?5000000:1720000;
                if(scene==2) limit=quality==0?640000:quality==1?5200000:8400000;
                double ratio=Math.Min(1,Math.Sqrt(limit/((double)area.Width*area.Height)));
                if(style[R.Quality]==3 && !low && style[R.Eco]==0)ratio*=AutoScale;
                ratio=Math.Min(ratio,textureLimit/(double)Math.Max((scene==2?2:1)*area.Width,area.Height));
                int w=Math.Max(1,(int)(area.Width*ratio)), h=Math.Max(1,(int)(area.Height*ratio));
                glDisable(3042); if(scene==1 || scene==3)glBindTexture(3553,1); glViewport(0,0,w,h);
                if(scene==2) BindOptics(area,world,w,h);
                if(scene>=6) Artwork(scene,quality,style.Landscape);
                if(scene==5) Fluid(style,world,area,quality,time,mouse,w,h);
                if(scene==4) Circuit(style,area,world,w,h);
                use(effect.Id);
                vector(effect.View,area.Width/(float)w,area.Height/(float)h,world.Width,world.Height);
                vector(effect.Position,area.Left+shiftX,world.Height-area.Bottom+shiftY,(float)motion.Motion,quality);
                var colours=style.Palette;
                Colour(effect.Sky,colours[0],exposure*.01f);
                Colour(effect.Shade,colours[1],0);
                Colour(effect.Light,colours[2],0);
                float hour=scene==7?(float)DateTime.Now.TimeOfDay.TotalHours:0;
                float px=0,py=0;
                if(scene>=3) {
                    float x=style[R.Mouse]>0?(mouse.X+area.X)/(float)world.Width-.5f:0;
                    float y=style[R.Mouse]>0?.5f-(mouse.Y+area.Y)/(float)world.Height:0;
                    if(scene==6) RotateEarth(style,new Point(mouse.X+area.X,mouse.Y+area.Y),world,ref x,ref y);
                    vector(effect.Pointer,x,y,style[R.Audio]>0?Bass:0,style[R.Audio]>0?Volume:0);
                    switch(scene) {
                        case 7:
                            vector(effect.A,style[R.Wind]*.01f,(float)motion.Gap,style[R.Petals]*.01f,style[R.Day]);
                            px=x;py=y;
                            vector(effect.B,hour,(float)motion.Wind,(float)motion.Train,(float)motion.Cycle);
                            break;
                        case 6:
                            Solar(style,effect);
                            vector(effect.B,style[R.Radius]*.01f,style[R.East]*.01f,style[R.North]*.01f,style[R.Distance]*.01f);
                            break;
                        case 5: vector(effect.A,style[R.Dye]*.01f,style[R.ColorMode],flowW,flowH); break;
                        case 4: vector(effect.A,style[R.Pulse]*.01f,0,0,0); break;
                        case 3: vector(effect.A,style[R.Mountain]*.01f,style[R.Camera]*.01f,style[R.Grid]*.01f,style[R.Fog]*.01f); break;
                    }
                    if(scene!=6) vector(effect.C,style[R.Glow]*.01f,scene==7 && TrainPanorama?-1:style[R.Seed],Load,Memory);
                }
                Quad();
                use(0);
                if(scene==7) Blossoms(style,area,world,quality,px,py,hour);
                if(!WindowRain(style,area,world,time,w,h) && (w!=area.Width || h!=area.Height)) {
                    glBindTexture(3553,2);
                    if(w!=bufferWidth || h!=bufferHeight) {
                        Texture(2,w,h,IntPtr.Zero); bufferWidth=w; bufferHeight=h;
                    }
                    glCopyTexSubImage2D(3553,0,0,0,0,0,w,h);
                    glViewport(0,0,area.Width,area.Height);
                    glColor4f(1,1,1,1); Quad();
                } else if(bufferWidth>0 && (style[R.Wet]==0 || style[R.Drops]==0 || rainFailed)) {
                    Texture(2,1,1,IntPtr.Zero);
                    bufferWidth=bufferHeight=0;
                }
                return true;
            } catch(Exception ex) {
                failed[scene]=true;
                Program.Log(new InvalidOperationException("Wallpaper "+RainStyle.Scenes[scene]+" unavailable, using Matrix",ex));
                return false;
            } finally {
                if(use!=null) use(0);
                glBindTexture(3553,0); glEnable(3042);
            }
        }
        const string Header=@"#version 120
uniform vec4 view,position,sky,shade,light;
uniform sampler2D noiseMap;
";
        // Adapted from Vanta CLOUDS2, Copyright 2020 Teng Bao, MIT (LICENSE).
        // Continuous 3D density sampled at fixed depths. No per-pixel jitter.
        const string Clouds=@"
float field(vec3 p) {
    vec3 grid=floor(p),u=fract(p);
    u=u*u*(3.-2.*u);
    vec2 uv=grid.xy+vec2(37.,17.)*grid.z+u.xy;
    vec2 v=texture2D(noiseMap,(uv+.5)/256.).rg;
    return mix(v.x,v.y,u.z);
}
float billow(vec3 p){
    float n=.50*field(p);
    n+=.25*field(p.yzx*2.08+7.4);
    n+=.14*field(p.zxy*4.31+13.1);
    n+=.075*field(p*8.72+5.3);
    n+=.035*field(p.yzx*17.6+12.);
    return n;
}
void main(){
    vec2 xy=gl_FragCoord.xy*view.xy+position.xy;
    vec2 uv=(xy-.5*view.zw)/view.w;
    float aspect=view.z/view.w;
    vec2 source=vec2(.205*aspect,.272);
    float r=length(uv-source)/min(1.,aspect);
    float halo=exp(-5.6*r*r);
    vec3 ray=normalize(vec3(uv.x,uv.y-.118,.84));
    vec3 sun=normalize(vec3(source.x,.40,.76));
    vec3 horizon=mix(sky.rgb,light.rgb,.64);
    vec3 background=mix(horizon,sky.rgb*vec3(.38,.60,.85),smoothstep(.035,.54,uv.y));
    background+=light.rgb*vec3(1.,.86,.66)*(.09*halo+.17*exp(-45.*r*r)+.18*exp(-330.*r*r));
    background=mix(background,light.rgb,1.-smoothstep(.032,.036,r));
    vec3 drift=vec3(-.052,.004,.071)*position.z+vec3(16.4,6.15,2.8);
    float steps=position.w<.5?26.:position.w<1.5?44.:62.;
    float trans=1., dist=.51;
    vec3 col=vec3(0.);
    for(int i=0;i<62;i++) {
        if(float(i)>=steps || trans<.009) break;
        float ds=(2.95+2.16*dist)/steps;
        vec3 p=ray*dist;
        float h=p.y+1.16;
        if(h>=2.1 || dist>=13.) break;
        vec3 q=p*vec3(1.12,1.34,1.12)+drift;
        float base=field(q);
        if(base*1.6+.18<h*.60){dist+=ds;continue;}
        float low=.50*base+.25*field(q.yzx*2.08+7.4);
        if((low-.25)*3.2+.18-h*.60<=-.12){dist+=ds;continue;}
        float n=low+.14*field(q.zxy*4.31+13.1)+.075*field(q*8.72+5.3)+.035*field(q.yzx*17.6+12.);
        float d=(n-.5)*3.2+.18-h*.60;
        if(d>-.12) {
            // Fade sub-step detail into the distance to avoid glitter at the horizon.
            float detail=1.-smoothstep(2.3,7.8,dist);
            n+=.048*detail*(field(q.zxy*34.7+4.)-.5);
            if(position.w>1.5) n+=.014*detail*(field(q*69.4+8.)-.5);
            float density=smoothstep(-.09,.38,(n-.5)*3.2+.18-h*.60)*(1.-smoothstep(1.43,2.1,h));
            if(density<=0.){dist+=ds;continue;}
            float nearLight=billow(q+sun*.13);
            float farLight=.66*field(q+sun*.63)+.34*field((q+sun*.63).yzx*2.08+7.4);
            float fine=detail<=0.?0.:field(q*19.2)-field(q*19.2+sun*.77);
            float diffuse=clamp(.43+5.6*(n-nearLight)+.37*fine*detail,0.,1.);
            float shadow=smoothstep(-.24,.32,(farLight-.5)*3.2-.60*h);
            float height=smoothstep(-.70,.86,h);
            float lit=clamp(.13+.35*height+.49*diffuse-.27*shadow+.11*halo,0.,1.);
            vec3 shadeLit=mix(shade.rgb,light.rgb,lit);
            shadeLit+=vec3(.13,.095,.053)*halo*(1.-density)*light.rgb;
            shadeLit=mix(shadeLit,horizon,smoothstep(2.,13.,dist)*.83);
            float a=1.-exp(-density*ds*7.2*(1.-smoothstep(8.,13.,dist)));
            col+=trans*a*shadeLit;
            trans*=1.-a;
        }
        dist+=ds;
    }
    gl_FragColor=vec4((col+trans*background)*sky.w,1.);
}";
    }
}
