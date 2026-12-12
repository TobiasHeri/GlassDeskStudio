using GlassDesk;
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

class RainBench
{
    [DllImport("opengl32.dll")] static extern int glGetError();
    [DllImport("opengl32.dll")] static extern void glFinish();
    [DllImport("opengl32.dll")] static extern void glReadPixels(int x,int y,int w,int h,int format,int type,int[] data);
    static void Check(bool b,string name) { if(!b) throw new Exception(name); }
    static void Log(string s) { File.AppendAllText("rain.txt",s+Environment.NewLine); }
    static void Bench()
    {
        var a=new Rectangle(-1920,0,1920,1080);
        var b=new Rectangle(0,0,3440,1440);
        Check(!RainHost.ShouldPause(1,true,a,b) && RainHost.ShouldPause(2,true,a,b) &&
            RainHost.ShouldPause(1,true,a,a) && !RainHost.ShouldPause(0,true,b,b),"pause");
        var config=new Settings();
        config.Rain.Mode=2; config.Rain.Enabled=true; config.Rain.Off.Add("B");
        config.Rain.Profiles["Grün = 1"]=RainStyle.Preset(2);
        config.Rain.For("A")[RainOption.Speed]=999;
        File.WriteAllText("roundtrip.ini",config.Serialize());
        var copy=Settings.Read("roundtrip.ini").Rain;
        Check(copy.Enabled && copy.Mode==2 && copy.Off.Contains("B") && copy.For("C")[RainOption.Speed]==60 &&
            copy.Profiles["Grün = 1"].Encode()==RainStyle.Preset(2).Encode(),"config");
        Check(copy.For("C").Rate(true)==12,"power");
        Log("PASS pause, profiles, span sharing, bounds, power");
        using(var f=new Form { FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.Manual,Bounds=b }) {
            f.Show(); Application.DoEvents();
            using(var r=new RainRenderer(f.Handle)) {
                Log(r.Driver+" "+f.ClientSize);
                for(int i=0;i<6;i++) {
                    var style=RainStyle.Preset(i);
                    if(i==1) { style[RainOption.Alphabet]=1; style[RainOption.Gradient]=0; }
                    if(i==3) style[RainOption.Alphabet]=2;
                    if(i==4) style[RainOption.Alphabet]=3;
                    if(i==5) { style[RainOption.Alphabet]=4; style[RainOption.Gradient]=2; }
                    style[RainOption.Depth]=i%2;
                    int[] px=new int[512*512];
                    r.Frame(style,0,b,b.Size,1,4.5,Point.Empty,false,()=>glReadPixels(0,0,512,512,6408,5121,px));
                    glFinish();
                    Check(r.Quads>100 && glGetError()==0,"GL draw");

                    using(var shot=new Bitmap(512,512)) {
                        for(int y=0;y<512;y++) for(int x=0;x<512;x++) {
                            int c=px[y*512+x];
                            shot.SetPixel(x,511-y,Color.FromArgb(c&255,(c>>8)&255,(c>>16)&255));
                        }
                        shot.Save("rain-"+i+".png");
                    }
                    int changed=Array.FindAll(px,v=>v!=px[0]).Length;
                    Log("preset "+i+" base "+px[0]+" different pixels "+changed);
                    Check(changed>200 && glGetError()==0,"pixel test");
                    int[] tile=new int[512*512];
                    r.Frame(style,0,new Rectangle(0,928,512,512),b.Size,1,4.5,Point.Empty,false,
                        ()=>glReadPixels(0,0,512,512,6408,5121,tile));
                    int different=0;
                    for(int j=0;j<tile.Length;j++) if(px[j]!=tile[j]) different++;
                    Check(different<tile.Length/100,"span continuity "+different);
                }
                foreach(bool eco in new[]{false,true}) {
                    var s=new RainStyle(); s[RainOption.Depth]=1;
                    r.Frame(s,0,b,b.Size,1,1,Point.Empty,eco); glFinish();
                    var p=Process.GetCurrentProcess();
                    var cpu=p.TotalProcessorTime;
                    var sw=Stopwatch.StartNew();
                    int frames=0;
                    while(sw.ElapsedMilliseconds<3000) {
                        r.Frame(s,0,b,b.Size,1,sw.Elapsed.TotalSeconds,Point.Empty,eco);
                        frames++;
                        int ms=(int)(frames*1000.0/s.Rate(eco)-sw.Elapsed.TotalMilliseconds);
                        if(ms>0) Thread.Sleep(ms);
                        Application.DoEvents();
                    }
                    glFinish(); p.Refresh();
                    Log(string.Format("eco={0} frames={1} elapsed={2}ms cpu={3}ms private={4}MiB quads={5}",eco,frames,sw.ElapsedMilliseconds,(p.TotalProcessorTime-cpu).TotalMilliseconds,p.PrivateMemorySize64>>20,r.Quads));
                }
            }
        }
    }
    [STAThread] static int Main(string[] args)
    {
        if(args.Length==3) return RainController.Run(args);
        try {
            if(args.Length==0) Bench();
            else using(var c=new RainController()) {
                var s=Settings.Read(Settings.FilePath);
                s.Rain.Enabled=true; s.Save(); c.Apply(s);
                var targets=MonitorTarget.Inventory();
                File.WriteAllText("count",targets.Count.ToString());
                int stage=0;
                for(int i=0;i<600 && !File.Exists("disable");i++) {
                    if(stage==0 && File.Exists("exclude")) {
                        s.Rain.Off.Add(targets[0].Key); s.Save(); c.Apply(s); stage++;
                    } else if(stage==1 && File.Exists("span")) {
                        s.Rain.Off.Clear(); s.Rain.Mode=2; s.Save(); c.Apply(s); stage++;
                    }
                    Thread.Sleep(100);
                }
                s.Rain.Enabled=false; s.Save(); c.Apply(s);
            }
            return 0;
        } catch(Exception ex) { Log(ex.ToString()); return 1; }
    }
}
