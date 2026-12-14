using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using R=GlassDesk.RainOption;

namespace GlassDesk
{
    internal sealed partial class RainRenderer
    {
        // All resources are local to this monitor's WGL context. Texture 0 belongs to Matrix.
        [DllImport(GL,CharSet=CharSet.Ansi,ExactSpelling=true)] static extern IntPtr wglGetProcAddress(string name);
        [DllImport(GL)] static extern void glBindTexture(int target,int texture);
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
            var noise=new byte[256*256*4];
            new Random(307).NextBytes(noise);
            // Pack the next depth slice alongside this one for a single filtered lookup.
            for(int y=0;y<256;y++) for(int x=0;x<256;x++)
                noise[(y*256+x)*4+1]=noise[(((y+17)&255)*256+((x+37)&255))*4];
            var data=GCHandle.Alloc(noise,GCHandleType.Pinned);
            try { Texture(1,256,256,data.AddrOfPinnedObject()); noiseReady=true; }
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
                int limit=quality==0?220000:quality==1?640000:1600000;
                // Keep the photon ring at pixel resolution on 3440 x 1440 displays.
                // The optics texture uses two adjacent maps, each one viewport wide.
                if(scene==3) limit=quality==0?252000:quality==1?950000:2200000;
                if(scene>3) limit=quality==0?516000:quality==1?2080000:8400000;
                if(scene==7 && quality==1)limit=1720000;
                if(scene==2) limit=quality==0?640000:quality==1?5200000:8400000;
                double ratio=Math.Min(1,Math.Sqrt(limit/((double)area.Width*area.Height)));
                ratio=Math.Min(ratio,textureLimit/(double)Math.Max((scene==2?2:1)*area.Width,area.Height));
                int w=Math.Max(1,(int)(area.Width*ratio)), h=Math.Max(1,(int)(area.Height*ratio));
                glDisable(3042); if(scene==1 || scene==3)glBindTexture(3553,1); glViewport(0,0,w,h);
                if(scene==2) BindOptics(area,world,w,h);
                if(scene>=6) Artwork(scene,quality);
                if(scene==5) Fluid(style,world,area,quality,time,mouse,w,h);
                if(scene==4) Circuit(style,area,world,w,h);
                use(effect.Id);
                vector(effect.View,area.Width/(float)w,area.Height/(float)h,world.Width,world.Height);
                vector(effect.Position,area.Left+shiftX,world.Height-area.Bottom+shiftY,(float)motion.Motion,quality);
                var colours=style.Palette;
                Colour(effect.Sky,colours[0],exposure*.01f);
                Colour(effect.Shade,colours[1],0);
                Colour(effect.Light,colours[2],0);
                if(scene>=3) {
                    float x=style[R.Mouse]>0?(mouse.X+area.X)/(float)world.Width-.5f:0;
                    float y=style[R.Mouse]>0?.5f-(mouse.Y+area.Y)/(float)world.Height:0;
                    if(scene==6) RotateEarth(style,new Point(mouse.X+area.X,mouse.Y+area.Y),world,ref x,ref y);
                    vector(effect.Pointer,x,y,style[R.Audio]>0?Bass:0,style[R.Audio]>0?Volume:0);
                    switch(scene) {
                        case 7:
                            vector(effect.A,style[R.Wind]*.01f,(float)motion.Gap,style[R.Petals]*.01f,style[R.Day]);
                            vector(effect.B,(float)DateTime.Now.TimeOfDay.TotalHours,(float)motion.Wind,(float)motion.Train,(float)motion.Cycle);
                            break;
                        case 6:
                            Solar(style,effect);
                            vector(effect.B,style[R.Radius]*.01f,style[R.East]*.01f,style[R.North]*.01f,style[R.Distance]*.01f);
                            break;
                        case 5: vector(effect.A,style[R.Dye]*.01f,style[R.ColorMode],flowW,flowH); break;
                        case 4: vector(effect.A,style[R.Pulse]*.01f,0,0,0); break;
                        case 3: vector(effect.A,style[R.Mountain]*.01f,style[R.Camera]*.01f,style[R.Grid]*.01f,style[R.Fog]*.01f); break;
                    }
                    if(scene!=6) vector(effect.C,style[R.Glow]*.01f,style[R.Seed],Load,Memory);
                }
                Quad();
                use(0);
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
    float n=.54*field(p);
    n+=.265*field(p*2.08+7.4);
    n+=.13*field(p*4.31+13.1);
    n+=.065*field(p*8.72+5.3);
    return n;
}
void main(){
    vec2 xy=gl_FragCoord.xy*view.xy+position.xy;
    vec2 uv=(xy-.5*view.zw)/view.w;
    // Compose in screen space. The sun stays circular even on portrait displays.
    float aspect=view.z/view.w;
    vec2 source=vec2(.205*aspect,.272);
    float r=length(uv-source)/min(1.,aspect);
    float halo=exp(-4.6*r*r);
    float corona=exp(-54.*r*r);
    vec3 ray=normalize(vec3(uv.x,uv.y-.105,.76));
    vec3 sun=normalize(vec3(source.x,source.y-.105,.76));
    vec3 horizon=mix(sky.rgb,light.rgb,.68);
    vec3 background=mix(horizon,sky.rgb*vec3(.51,.68,.89),smoothstep(-.09,.49,uv.y));
    background+=light.rgb*(halo*.16+corona*.27+.26*exp(-230.*r*r));
    background=mix(background,light.rgb,1.-smoothstep(.025,.053,r));
    vec3 drift=vec3(-.083,.007,.107)*position.z+vec3(16.4,6.15,2.8);
    float steps=position.w<.5?22.:position.w<1.5?36.:54.;
    float trans=1., dist=.65;
    vec3 col=vec3(0.);
    for(int i=0;i<54;i++) {
        if(float(i)>=steps || trans<.008) break;
        float ds=(4.4+1.92*dist)/steps;
        vec3 p=ray*dist;
        vec3 q=p*vec3(1.34,1.52,1.36)+drift;
        float h=p.y+1.68;
        if(h>=1.88 || dist>=13.) break;
        float n=billow(q);
        if(position.w>1.5) n+=.042*(field(q*16.1+12.)-.5);
        float density=clamp((n-.48)*2.85+.21-h*.52,0.,1.);
        density*=1.-smoothstep(.94,1.88,h);
        if(density>0.) {
            float bright=smoothstep(-.95,.83,h+.72*(n-.5));
            vec3 toward=q+sun*.28;
            float blocker=.68*field(toward)+.32*field(toward*2.08+7.4);
            float edge=clamp((n-blocker)*1.65+.45,0.,1.);
            float lit=clamp(.035+.56*bright+.36*edge+.12*halo,0.,1.);
            vec3 shadeLit=mix(shade.rgb,light.rgb,lit*lit*.56+lit*.44);
            shadeLit+=light.rgb*vec3(.08,.055,.025)*halo*bright;
            shadeLit+=light.rgb*pow(1.-density,3.)*(.03+.09*halo);
            shadeLit=mix(shadeLit,horizon,smoothstep(3.,13.,dist)*.65);
            float a=1.-exp(-density*ds*3.7*(1.-smoothstep(8.,13.,dist)));
            col+=trans*a*shadeLit;
            trans*=1.-a;
        }
        dist+=ds;
    }
    gl_FragColor=vec4((col+trans*background)*sky.w,1.);
}";
    }
}
