using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;

namespace GlassDesk
{
    internal enum RainOption { Speed, Size, Density, Gap, Trail, Glow, Mutation, Brightness, Opacity, Fps, Alphabet, Gradient, Mouse, Depth, Eco, Pause, Tint, Scene, Quality, Mountain, Camera, Grid, Fog, Pulse, Seed, SystemLoad, Audio, Vortex, Drag, Dye, AutoFlow, ColorMode, Radius, East, North, Distance, Clouds, Atmosphere, Stars, RealTime, Sun, Day, Wind, Train, Petals, Wet, Drops, DropSize, Fall, Blur, Bend, Thunder, Oled, Dim, MaxPause, Covered, Adaptive }

    internal sealed class RainStyle
    {
        public int[] Colors = { 0x020605, 0x32FF89, 0x087741 };
        public static readonly string[] Scenes={"Matrix Rain","Clouds 2","Black Hole","Cyber Terrain","Living Circuit Board","Liquid Fluid","Realistic Earth","Sakura Train"};
        readonly int[] clouds={0x5ca6ca,0x334d80,0xffffff};
        readonly int[] space={0x030411,0xff772e,0xffefd3};
        readonly int[][] extra={
            new[]{0x030208,0xff2444,0x831331},new[]{0x06070b,0xff2940,0x771c2a},new[]{0x030206,0xfb2346,0x811432},
            new[]{0,0,0},new[]{0,0,0}
        };
        public int[] SceneColours(int scene) { return scene>=3 ? extra[scene-3] : scene==2 ? space : scene==1 ? clouds : Colors; }
        public int[] Palette { get { return SceneColours(this[RainOption.Scene]); } }
        readonly int[] values = { 20,14,90,1,48,22,1,100,100,30,0,1,0,0,0,1,0,0,1, 56,46,46,40,50,17,0,0,64,28,60,1,1,75,54,50,40,72,48,34,0,73,0,42,40,55,0,50,50,50,12,58,0,0,0,0,1,0 };
        static readonly int[] min = { 1,9,5,0,2,0,0,5,0,5,0,0,0,0,0,0,0,0,0, 0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0 };
        static readonly int[] max = { 60,60,100,36,100,100,20,180,100,144,4,2,1,1,1,2,1,7,3, 100,100,100,100,100,100,1,1,100,100,100,1,3,100,100,100,100,100,100,100,1,100,3,100,100,100,1,100,100,100,100,100,1,1,1,1,1,1 };
        public static int Min(RainOption k) { return min[(int)k]; }
        public static int Max(RainOption k) { return max[(int)k]; }
        public int Landscape;
        readonly int[] rates=new int[Scenes.Length];
        public bool HasRate(int scene){return rates[scene]!=0;}
        public void ClearRate(int scene){rates[scene]=0;}
        public int SceneRate(int scene) { return rates[scene]==0?values[(int)RainOption.Fps]:rates[scene]; }
        public void SetRate(int scene,int fps){ rates[scene]=Math.Max(5,Math.Min(144,fps)); }
        public int this[RainOption k] {
            get { return k==RainOption.Fps?SceneRate(values[(int)RainOption.Scene]):values[(int)k]; }
            set { if(k==RainOption.Fps){SetRate(values[(int)RainOption.Scene],value);return;} values[(int)k]=Math.Max(Min(k), Math.Min(Max(k),value)); }
        }
        public int Rate(bool low) { return low || this[RainOption.Eco]>0 ? Math.Min(12,this[RainOption.Fps]) : this[RainOption.Fps]; }
        public string Encode() { return string.Join(",",Colors.Concat(values.Take(19)).Concat(clouds).Concat(space).Concat(values.Skip(19).Take(36)).Concat(extra.SelectMany(c=>c)).Concat(values.Skip(55)).Concat(rates).Concat(new[]{Landscape})); }
        public static RainStyle Decode(string s)
        {
            var a=s.Split(',');
            var r=new RainStyle();
            // Keep offsets 0..27 stable for the three previously released formats.
            const int end=64; // The original 55 settings end before the five RGB triples.
            bool extended=a.Length==end+15+2+Scenes.Length || a.Length==90;
            if(!extended && a.Length!=end+15 && a.Length!=20 && a.Length!=25 && a.Length!=28) throw new FormatException("GlassWallpaper style length");
            for(int i=0;i<a.Length;i++) {
                int n=int.Parse(a[i]);
                if(i<3) r.Colors[i]=n & 0xffffff;
                else if(i<22) {
                    if(a.Length<=28 && i==20)n=Math.Min(2,n);
                    if(a.Length<=28 && i==21)n=Math.Min(2,n);
                    if(i==12)r.values[9]=Math.Max(5,Math.Min(144,n));
                    else r[(RainOption)(i-3)]=n;
                }
                else if(i<25) r.clouds[i-22]=n & 0xffffff;
                else if(i<28) r.space[i-25]=n & 0xffffff;
                else if(i<end) r[(RainOption)(19+i-28)]=n;
                else if(i<79)r.extra[(i-end)/3][(i-end)%3]=n & 0xffffff;
                else if(i<81)r[(RainOption)(i-24)]=n;
                else if(i==89)r.Landscape=Math.Max(0,Math.Min(3,n));
                else if(n!=0)r.SetRate(i-81,n);
            }
            return r;
        }
        public static readonly string[] Names={"Matrix Classic","Crimson","Neon Purple","Ice Blue","Minimal Dark","OLED Black"};
        public static RainStyle Preset(int n)
        {
            var r=new RainStyle();
            switch(n) {
                case 1: r.Colors=new[]{0x0D0205,0xFF545B,0x990029}; break;
                case 2: r.Colors=new[]{0x090414,0xFF57DF,0x7141FF}; r[RainOption.Glow]=65; break;
                case 3: r.Colors=new[]{0x03101C,0xAEFEFF,0x238CF6}; break;
                case 4: r.Colors=new[]{0x090C11,0x96A9C1,0x526380}; r[RainOption.Density]=32; r[RainOption.Speed]=7; r[RainOption.Glow]=0; break;
                case 5: r.Colors=new[]{0,0x58FFA0,0x07523A}; r[RainOption.Density]=50; r[RainOption.Glow]=0; break;
            }
            return r;
        }
    }

    internal sealed class RainSettings
    {
        public bool Enabled;
        public int Mode; // individual, mirrored, virtual desktop
        public readonly HashSet<string> Off=new HashSet<string>();
        public readonly Dictionary<string,RainStyle> Displays=new Dictionary<string,RainStyle>();
        public readonly Dictionary<string,RainStyle> Profiles=new Dictionary<string,RainStyle>();
        public void ChangeMode(string id,int mode){
            if(mode==Mode)return;
            var current=RainStyle.Decode(ForRender(id).Encode());
            Mode=mode;
            if(mode!=0 || !Displays.ContainsKey(id))Displays[Key(id)]=current;
        }
        public string Key(string id) { return Mode==0?id:"all"; }
        public RainStyle For(string id) {
            string key=Key(id);
            RainStyle style;
            if(!Displays.TryGetValue(key,out style)) Displays[key]=style=new RainStyle();
            return style;
        }
        // Mirroring shares artwork and motion, but a slow panel can sample the clock less often.
        public RainStyle ForRender(string id) {
            var style=For(id);
            RainStyle caps;
            if(Mode==0 || !Displays.TryGetValue("rate."+id,out caps))return style;
            int scene=style[RainOption.Scene];
            if(!caps.HasRate(scene))return style;
            var result=RainStyle.Decode(style.Encode());
            result.SetRate(scene,caps.SceneRate(scene));
            return result;
        }
        public void OverrideRate(string id,int scene,int value){
            RainStyle caps;
            string key="rate."+id;
            if(!Displays.TryGetValue(key,out caps))Displays[key]=caps=new RainStyle();
            if(value==0)caps.ClearRate(scene);
            else caps.SetRate(scene,value);
        }
        public void Write(Action<string,string> w) {
            w("Rain.enabled",Enabled?"1":"0"); w("Rain.mode",Mode.ToString());
            foreach(var key in Off) w("Rain.off."+key,"1");
            foreach(var pair in Displays) w("Rain.screen."+pair.Key,pair.Value.Encode());
            foreach(var pair in Profiles) w("Rain.profile."+BitConverter.ToString(Encoding.UTF8.GetBytes(pair.Key)).Replace("-",""),pair.Value.Encode());
        }
        public void Read(string key,string value) {
            if(key=="Rain.enabled") Enabled=value=="1";
            if(key=="Rain.mode") Mode=Math.Max(0,Math.Min(2,int.Parse(value)));
            if(key.StartsWith("Rain.off.") && value=="1") Off.Add(key.Substring(9));
            if(key.StartsWith("Rain.screen.")) Displays[key.Substring(12)]=RainStyle.Decode(value);
            if(key.StartsWith("Rain.profile.") && Profiles.Count<64) {
                var hex=key.Substring(13);
                if(hex.Length<2 || hex.Length>320 || hex.Length%2!=0) return;
                byte[] data=new byte[hex.Length/2];
                for(int i=0;i<data.Length;i++) data[i]=Convert.ToByte(hex.Substring(i*2,2),16);
                Profiles[Encoding.UTF8.GetString(data)]=RainStyle.Decode(value);
            }
        }
    }
}
