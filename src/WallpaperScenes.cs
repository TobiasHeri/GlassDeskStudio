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
            vector=Proc<Vector>("Uniform4f");
            use=Proc<One>("UseProgram");
            var noise=new byte[256*256*4];
            new Random(307).NextBytes(noise);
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
                double ratio=Math.Min(1,Math.Sqrt(limit/((double)area.Width*area.Height)));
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
        // Explicit octave weights avoid GLSL evaluation-order differences between vendors.
        const string Clouds=@"
float sampleCloud(vec3 p,float s) {
    return texture2D(noiseMap,(s*p.yz+ceil(s*p.x))/200.).g*(2./s);
}
void main(){
    vec2 xy=gl_FragCoord.xy*view.xy+position.xy;
    vec3 dir=vec3(.8,xy/view.w-.65);
    vec3 color=sky.rgb-dir.z;
    float t=position.z;
    vec3 drift=vec3(t*.5+sin(t*.25)*.25,t*.5,0.);
    float stepSize=position.w<.5?4.:position.w<1.5?2.8:2.;
    float depth=200.+(texture2D(noiseMap,xy/256.).r-.5)*stepSize;
    for(int i=0;i<100;i++){
        depth-=stepSize;
        if(depth<0.) break;
        vec3 p=.05*depth*dir+drift;
        float f=p.z+1.-sampleCloud(p,2.)-sampleCloud(p,4.)-sampleCloud(p,8.)-sampleCloud(p,16.);
        if(f<0.) color=mix(color,mix(light.rgb,shade.rgb,-f),min(1.,-f*.2*stepSize));
    }
    gl_FragColor=vec4(max(color,vec3(0.))*sky.w,1.);
}";
    }
}
