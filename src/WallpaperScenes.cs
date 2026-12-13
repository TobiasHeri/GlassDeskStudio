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
            public int Id,View,Position,Sky,Shade,Light;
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
            var noise=new byte[256*256*4];
            new Random(307).NextBytes(noise);
            // Pack the next depth slice alongside this one for a single filtered lookup.
            for(int y=0;y<256;y++) for(int x=0;x<256;x++)
                noise[(y*256+x)*4+1]=noise[(((y+17)&255)*256+((x+37)&255))*4];
            var data=GCHandle.Alloc(noise,GCHandleType.Pinned);
            try { Texture(1,256,256,data.AddrOfPinnedObject()); }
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
        bool DrawScene(RainStyle style,Rectangle area,Size world,double time,bool low) {
            int scene=style[R.Scene];
            if(failed[scene]) return false;
            try {
                if(use==null) InitEffects();
                var effect=effects[scene]??(effects[scene]=new Effect(Header+(scene==2?BlackHole:Clouds)));
                int quality=low || style[R.Eco]!=0?0:style[R.Quality];
                int limit=quality==0?220000:quality==1?640000:1600000;
                // Keep the photon ring at pixel resolution on 3440 x 1440 displays.
                // The optics texture uses two adjacent maps, each one viewport wide.
                if(scene==2) limit=quality==0?640000:quality==1?5200000:8400000;
                double ratio=Math.Min(1,Math.Sqrt(limit/((double)area.Width*area.Height)));
                ratio=Math.Min(ratio,textureLimit/(double)Math.Max((scene==2?2:1)*area.Width,area.Height));
                int w=Math.Max(1,(int)(area.Width*ratio)), h=Math.Max(1,(int)(area.Height*ratio));
                glDisable(3042); glBindTexture(3553,1); glViewport(0,0,w,h);
                if(scene==2) BindOptics(area,world,w,h);
                use(effect.Id);
                vector(effect.View,area.Width/(float)w,area.Height/(float)h,world.Width,world.Height);
                vector(effect.Position,area.Left,world.Height-area.Bottom,(float)(time*style[R.Speed]/20.0),quality);
                var colours=style.Palette;
                Colour(effect.Sky,colours[0],style[R.Brightness]*.01f);
                Colour(effect.Shade,colours[1],0);
                Colour(effect.Light,colours[2],0);
                Quad();
                use(0);
                if(w!=area.Width || h!=area.Height) {
                    glBindTexture(3553,2);
                    if(w!=bufferWidth || h!=bufferHeight) {
                        Texture(2,w,h,IntPtr.Zero); bufferWidth=w; bufferHeight=h;
                    }
                    glCopyTexSubImage2D(3553,0,0,0,0,0,w,h);
                    glViewport(0,0,area.Width,area.Height);
                    glColor4f(1,1,1,1); Quad();
                } else if(bufferWidth>0) {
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
        if(h>1.89) break;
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
