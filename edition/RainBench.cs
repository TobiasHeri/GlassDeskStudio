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
    [DllImport("opengl32.dll",CharSet=CharSet.Ansi,ExactSpelling=true)] static extern IntPtr wglGetProcAddress(string name);
    delegate void Generate(int n,out uint id);
    delegate void Begin(int target,uint id);
    delegate void End(int target);
    delegate void Read(uint id,int name,out ulong value);
    static T Extension<T>(string name) where T:class {
        return (T)(object)Marshal.GetDelegateForFunctionPointer(wglGetProcAddress(name),typeof(T));
    }
    static long Engine(int pid) {
        long max=0;
        using(var q=new System.Management.ManagementObjectSearcher(
            "SELECT Name,RunningTime FROM Win32_PerfRawData_GPUPerformanceCounters_GPUEngine WHERE Name LIKE 'pid_"+pid+"[_]%'"))
        using(var rows=q.Get()) foreach(System.Management.ManagementObject row in rows) using(row){
            if(row["Name"].ToString().StartsWith("pid_"+pid+"_"))
                max=Math.Max(max,Convert.ToInt64(row["RunningTime"]));
        }
        return max;
    }
    static void Monitors(int count,int hz){
        Thread.CurrentThread.CurrentCulture=System.Globalization.CultureInfo.InvariantCulture;
        var cfg=Settings.Read(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GlassDesk Studio","settings.ini"));
        var targets=MonitorTarget.Inventory();
        targets.Sort((x,y)=>y.Bounds.Width.CompareTo(x.Bounds.Width));
        Check(count<=targets.Count,"Not enough monitors");
        var forms=new Form[count];var render=new RainRenderer[count];var styles=new RainStyle[count];
        string label="";
        using(var pacer=new WallpaperPacer())
        using(var proc=Process.GetCurrentProcess())try{
            for(int i=0;i<count;i++){
                var t=targets[i];var s=styles[i]=cfg.Rain.ForRender(t.Key);
                label+=t.Bounds.Size.Width+"x"+t.Bounds.Height+" "+RainStyle.Scenes[s[RainOption.Scene]]+" Q"+s[RainOption.Quality]+" ";
                var f=forms[i]=new Form{FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.Manual,Bounds=t.Bounds};
                f.Show();Application.DoEvents();Check(f.ClientSize==t.Bounds.Size,"DPI");
                render[i]=new RainRenderer(f.Handle,i>0?render[0]:null);
            }
            Action<double> draw=time=>{
                for(int i=0;i<count;i++){
                    var t=targets[i];
                    render[i].Frame(styles[i],0,new Rectangle(Point.Empty,t.Bounds.Size),t.Bounds.Size,t.Scale,time,Point.Empty,false);
                }
            };
            for(int j=0;j<18;j++)draw(j/30.0);
            glFinish();
            long initial=Engine(proc.Id);
            var cpu=proc.TotalProcessorTime;int frames=0;var sw=Stopwatch.StartNew();
            while(sw.Elapsed.TotalSeconds<8){
                Application.DoEvents();
                draw(.6+frames/(double)hz);frames++;
                pacer.Wait(frames/(double)hz-sw.Elapsed.TotalSeconds);
            }
            glFinish();sw.Stop();proc.Refresh();double seconds=sw.Elapsed.TotalSeconds;
            double ms=(proc.TotalProcessorTime-cpu).TotalMilliseconds;
            double mem=proc.PrivateMemorySize64/1048576.0;
            long used=Engine(proc.Id)-initial;
            Log(string.Format("{0} screens {1} fps={2:F2} CPU_ms/s={3:F2} private_MiB={4:F1} GPU_engine_pct={5:F2}",count,label,frames/seconds,ms/seconds,mem,used>0?used/1e5/seconds:double.NaN));
        }finally{
            foreach(var r in render)if(r!=null)r.Dispose();
            foreach(var f in forms)if(f!=null)f.Dispose();
        }
    }
    static void Measure(int scene,int fps,int quality) {
        System.Threading.Thread.CurrentThread.CurrentCulture=System.Globalization.CultureInfo.InvariantCulture;
        var bounds=new Rectangle(0,0,3440,1440);
        using(var form=new Form {FormBorderStyle=FormBorderStyle.None, StartPosition=FormStartPosition.Manual, Bounds=bounds})
        using(var pacer=new WallpaperPacer())
        using(var process=Process.GetCurrentProcess()) {
            form.Show(); Application.DoEvents();
            using(var r=new RainRenderer(form.Handle)) {
                var s=new RainStyle();
                s[RainOption.Scene]=scene%10; if(scene>=10)s[RainOption.Wet]=1; s[RainOption.Fps]=fps; s[RainOption.Quality]=quality;
                for(int i=0;i<12;i++) r.Frame(s,0,bounds,bounds.Size,1,i/30.0,Point.Empty,false);
                glFinish();
                Check(form.ClientSize==bounds.Size && glGetError()==0 && (scene%10==0 || r.Quads==0),"surface or shader");
                var gen=Extension<Generate>("glGenQueries");
                var begin=Extension<Begin>("glBeginQuery");
                var end=Extension<End>("glEndQuery");
                var read=Extension<Read>("glGetQueryObjectui64v");
                var queries=new uint[8];
                for(int i=0;i<queries.Length;i++) gen(1,out queries[i]);
                Action finish=()=>end(0x88BF);
                double total=0, next=0,previous=0;
                int frames=0;
                var gaps=new System.Collections.Generic.List<double>();
                var cpu=process.TotalProcessorTime;
                var clock=Stopwatch.StartNew();
                while(clock.Elapsed.TotalSeconds<6) {
                    Application.DoEvents();
                    double now=clock.Elapsed.TotalSeconds;
                    if(now>=next) {
                        if(frames>0) gaps.Add((now-previous)*1000);
                        previous=now;
                        uint q=queries[frames%queries.Length];
                        if(frames>=queries.Length) {
                            ulong ns; read(q,0x8866,out ns);
                            total+=ns/1000000.0;
                        }
                        begin(0x88BF,q);
                        r.Frame(s,0,bounds,bounds.Size,1,now,Point.Empty,false,finish);
                        frames++;
                        next+=1.0/fps;
                        if(next<=now) next=now+1.0/fps;
                    }
                    pacer.Wait(next-clock.Elapsed.TotalSeconds);
                }
                clock.Stop(); process.Refresh();
                for(int i=0;i<queries.Length;i++) {
                    ulong ns; read(queries[i],0x8866,out ns); total+=ns/1000000.0;
                }
                gaps.Sort();
                Check(glGetError()==0 && total>0,"GPU timer");
                Log(string.Format("{0} q{1} {2}fps: actual={3:F2} CPU_ms/s={4:F1} private_MiB={5:F1} GPU_ms/frame={6:F3} p95_interval_ms={7:F2} p05={8:F2} {9}",
                    RainStyle.Scenes[scene%10]+(scene>=10?" + rain":""),quality,fps,frames/clock.Elapsed.TotalSeconds,
                    (process.TotalProcessorTime-cpu).TotalMilliseconds/clock.Elapsed.TotalSeconds,
                    process.PrivateMemorySize64/1048576.0,total/frames,gaps[gaps.Count*95/100],gaps[gaps.Count*5/100],r.Driver));
            }
        }
    }
    static void Gallery(int scene) {
        using(var f=new Form {FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.Manual,Bounds=new Rectangle(0,0,1920,1080)}) {
            f.Show(); Application.DoEvents();
            using(var r=new RainRenderer(f.Handle)) {
                var s=new RainStyle(); s[RainOption.Scene]=scene%10;
                r.TrainPanorama=scene==37;
                if(scene==37){
                    f.Size=new Size(3440,1440);Application.DoEvents();
                    Check(f.ClientSize==f.Size,"native panorama surface");
                    var spans=new[]{new Rectangle(0,0,2560,1440),new Rectangle(2560,0,3440,1440),new Rectangle(6000,120,1920,1200)};
                    foreach(var part in spans){
                        var pixels=new int[512*320];
                        r.Frame(s,0,part,new Size(7920,1440),1,1,Point.Empty,false,()=>glReadPixels(part.Width/2-256,part.Height/2-160,512,320,32993,5121,pixels));
                        Check(glGetError()==0 && r.Quads==0 && pixels[100]!=pixels[10000],"native panorama");
                        using(var crop=new Bitmap(512,320,System.Drawing.Imaging.PixelFormat.Format32bppRgb)){
                            var bits=crop.LockBits(new Rectangle(0,0,512,320),System.Drawing.Imaging.ImageLockMode.WriteOnly,crop.PixelFormat);
                            Marshal.Copy(pixels,0,bits.Scan0,pixels.Length);crop.UnlockBits(bits);
                            crop.RotateFlip(RotateFlipType.RotateNoneFlipY);
                            crop.Save("crop"+part.Width+".png");
                        }
                    }
                    Log("PASS 7920x1440 panorama on three surfaces");
                }
                if(scene==21) s[RainOption.Quality]=2;
                else if(scene==25) s.Palette[0]=0xffffff;
                else if(scene==35) s.Palette[0]=s.Palette[1]=s.Palette[2]=0x81909e;
                else if(scene==27) s[RainOption.Day]=2;
                else if(scene>=10 && scene!=37) s[RainOption.Wet]=1;
                if(scene==98) {
                    f.Size=new Size(3840,2160); Application.DoEvents();
                    Check(f.ClientSize==f.Size && f.Width==3840,"4k surface");
                    foreach(var size in new[]{new Size(1080,1920),new Size(1920,1080),new Size(2560,1440),new Size(3440,1440),new Size(3840,2160)}){
                        var rect=new Rectangle(Point.Empty,size);
                        int[] pixels=new int[256*256];
                        for(int k=0;k<RainStyle.Scenes.Length;k++){
                            s[RainOption.Scene]=k;
                            s[RainOption.Day]=2;
                            s[RainOption.RealTime]=1;
                            s[RainOption.Quality]=3;
                            s[RainOption.Mouse]=1;
                            s[RainOption.Oled]=1;
                            s[RainOption.Wet]=1;
                            r.Frame(s,0,rect,size,1.25f,4,new Point(400,380),false,()=>glReadPixels(size.Width/2-128,size.Height/2-128,256,256,32993,5121,pixels));
                            Check((k==0 || r.Quads==0) && glGetError()==0 && Array.Exists(pixels,v=>v!=pixels[0]),"layout "+size+" "+k);
                            s[RainOption.Wet]=0;
                            r.Frame(s,0,rect,size,1.25f,4.033,new Point(402,380),false);
                            Check(glGetError()==0,"release rain "+k);
                        }
                        Log("PASS eight scenes and rain on/off "+size);
                    }
                    return;
                }
                if(scene==99) {
                    for(int k=0;k<RainStyle.Scenes.Length;k++) {
                        s[RainOption.Scene]=k;
                        var frame=new Rectangle(0,0,856,480);
                        var pixels=new int[856*480];
                        for(int i=0;i<(k==5?100:1);i++) r.Frame(s,0,frame,frame.Size,1,2+i/30.0,Point.Empty,false);
                        r.Frame(s,0,frame,frame.Size,1,5.7,Point.Empty,false,()=>glReadPixels(0,0,856,480,32993,5121,pixels));
                        Check((k==0 || r.Quads==0) && glGetError()==0,"thumbnail "+k);
                        using(var bmp=new Bitmap(856,480,System.Drawing.Imaging.PixelFormat.Format32bppRgb)){
                            var bits=bmp.LockBits(frame,System.Drawing.Imaging.ImageLockMode.WriteOnly,bmp.PixelFormat);
                            Marshal.Copy(pixels,0,bits.Scan0,pixels.Length);bmp.UnlockBits(bits);
                            bmp.RotateFlip(RotateFlipType.RotateNoneFlipY);
                            using(var thumb=new Bitmap(bmp,240,135))thumb.Save("thumb"+k+".jpg",System.Drawing.Imaging.ImageFormat.Jpeg);
                        }
                    }
                    Log("All thumbnails ready");
                    return;
                }
                foreach(int h in scene==37?new[]{156,157}:new[]{360,480}) {
                    var rect=new Rectangle(0,0,856,h);
                    var data=new int[856*h];
                    for(int i=0;i<(scene%10==5?110:2);i++) r.Frame(s,0,rect,rect.Size,1,2+i/30.0,Point.Empty,false);
                    r.Frame(s,0,rect,rect.Size,1,scene==37?(h==156?12:62):scene==21?42.0:5.7,Point.Empty,false,()=>glReadPixels(0,0,856,h,32993,5121,data));
                    Check((scene%10==0 || r.Quads==0) && glGetError()==0,"render failure "+scene);
                    if(scene==37){
                        int left=0, different=0;
                        foreach(int width in new[]{277,372,207}){
                            var part=new Rectangle(left,0,width,h);
                            int[] slice=new int[width*h];
                            r.Frame(s,0,part,rect.Size,1,h==156?12:62,Point.Empty,false,()=>glReadPixels(0,0,width,h,32993,5121,slice));
                            for(int j=0;j<slice.Length;j++)if(slice[j]!=data[j/width*856+left+j%width])different++;
                            left+=width;
                        }
                        Log("Panorama split pixel differences "+different);
                        Check(different<856*h/100,"panorama continuity");
                    }
                    using(var bmp=new Bitmap(856,h,System.Drawing.Imaging.PixelFormat.Format32bppRgb)) {
                        var bits=bmp.LockBits(rect,System.Drawing.Imaging.ImageLockMode.WriteOnly,bmp.PixelFormat);
                        Marshal.Copy(data,0,bits.Scan0,data.Length); bmp.UnlockBits(bits);
                        bmp.RotateFlip(RotateFlipType.RotateNoneFlipY);
                        bmp.Save("gallery"+h+".png");
                    }
                    Log("Rendered "+scene+" "+h);
                }
            }
        }
    }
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
        using(var left=new Form())
        using(var right=new Form()){
            left.FormBorderStyle=right.FormBorderStyle=FormBorderStyle.None;
            left.StartPosition=right.StartPosition=FormStartPosition.Manual;
            left.Bounds=new Rectangle(30,30,320,240);
            right.Bounds=new Rectangle(350,30,320,240);
            left.Show();right.Show();Application.DoEvents();
            var boxes=new System.Collections.Generic.List<Rectangle>();
            var holes=new System.Collections.Generic.List<Rectangle>();
            DockNative.OpaqueWindows(boxes);
            var area=Rectangle.Union(left.Bounds,right.Bounds);
            Check(RainHost.Covered(area,boxes,holes),"opaque tiled windows");
            right.Hide();Application.DoEvents();
            DockNative.OpaqueWindows(boxes);
            Check(!RainHost.Covered(area,boxes,holes),"hidden window ignored");
            right.Show();Application.DoEvents();
            Log("PASS native tiled windows and uncover");
            var small=new Rectangle(0,0,192,96);
            var shader=new RainStyle();
            using(var first=new RainRenderer(left.Handle))
            using(var second=new RainRenderer(right.Handle,first)){
                foreach(int scene in new[]{1,3,6,7,5,2,4,0,6}){
                    shader[RainOption.Scene]=scene;
                    first.Frame(shader,0,small,small.Size,1,2,Point.Empty,false);
                    Check(glGetError()==0 && (scene==0 || first.Quads==0),"context A "+scene);
                    second.Frame(shader,0,small,small.Size,1,2,Point.Empty,false);
                    Check(glGetError()==0 && (scene==0 || second.Quads==0),"context B "+scene);
                }
                Log("Shared Earth texture: "+first.SharesAtlas(second));
                Check(second.AdjustResolution(false) && second.AutoScale<1 && second.AdjustResolution(true) && second.AutoScale==1,"auto resolution");
                first.Dispose();
                second.Frame(shader,0,small,small.Size,1,3,Point.Empty,false);
                Check(glGetError()==0 && second.Quads==0,"surviving context");
            }
        }
        using(var f=new Form { FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.Manual,Bounds=b }) {
            f.Show(); Application.DoEvents();
            using(var r=new RainRenderer(f.Handle)) {
                Log(r.Driver+" "+f.ClientSize);
                for(int scene=1;scene<RainStyle.Scenes.Length;scene++) {
                    var sceneStyle=new RainStyle(); sceneStyle[RainOption.Scene]=scene;
                    var rect=new Rectangle(0,0,768,324);
                    var values=new int[768*324]; var later=new int[values.Length];
                    r.Frame(sceneStyle,0,rect,rect.Size,1,2,Point.Empty,false,()=>glReadPixels(0,0,768,324,6408,5121,values));
                    Check(r.Quads==0 && glGetError()==0,"shader failed "+scene);
                    r.Frame(sceneStyle,0,rect,rect.Size,1,5,Point.Empty,false,()=>glReadPixels(0,0,768,324,6408,5121,later));
                    int motion=0;
                    using(var image=new Bitmap(768,324)) {
                        for(int i=0;i<values.Length;i++) {
                            if(values[i]!=later[i]) motion++;
                            int rgb=values[i];
                            image.SetPixel(i%768,323-i/768,Color.FromArgb(rgb&255,(rgb>>8)&255,(rgb>>16)&255));
                        }
                        image.Save("scene-"+scene+".png");
                    }
                    Log("motion "+scene+" = "+motion);
                    Check(motion>300,"static scene "+scene);
                    if(scene==1) {
                        // Luminance high-frequency residual in the lower cloud bank.
                        double sum=0;
                        for(int y=1;y<=100;y++) for(int x=1;x<=766;x++) {
                            int k=y*768+x;
                            int d=4*((values[k]>>8)&255)-((values[k-1]>>8)&255)-((values[k+1]>>8)&255)
                                -((values[k-768]>>8)&255)-((values[k+768]>>8)&255);
                            sum+=d*d;
                        }
                        double noise=Math.Sqrt(sum/76600)/4;
                        Log("Cloud detail residual "+noise);
                        Check(noise<1.0,"cloud grain");
                        foreach(var size in new[]{new Size(768,480),new Size(768,432),new Size(768,324),new Size(240,432)}) {
                            var pixels=new int[size.Width*size.Height];
                            var area=new Rectangle(Point.Empty,size);
                            r.Frame(sceneStyle,0,area,size,1,2,Point.Empty,false,
                                ()=>glReadPixels(0,0,size.Width,size.Height,6408,5121,pixels));
                            int cx=(int)(size.Width*.705),cy=(int)(size.Height*.772);
                            int radius=(int)(.11*Math.Min(size.Width,size.Height));
                            int center=cy*size.Width+cx;
                            Check((pixels[center]&255)>245 && (pixels[center-radius]&255)<235 &&
                                (pixels[center+radius]&255)<235 && (pixels[center+radius*size.Width]&255)<235 &&
                                (pixels[center-radius*size.Width]&255)<235,"sun outside viewport "+size);
                            Log("PASS sun framed "+size);
                        }
                    }
                    var tile=new int[384*324];
                    r.Frame(sceneStyle,0,new Rectangle(384,0,384,324),rect.Size,1,2,Point.Empty,false,
                        ()=>glReadPixels(0,0,384,324,6408,5121,tile));
                    int mismatch=0;
                    for(int i=0;i<tile.Length;i++) if(tile[i]!=values[i/384*768+384+i%384]) mismatch++;
                    Check(mismatch<tile.Length/100,"seam "+scene+": "+mismatch);
                    sceneStyle[RainOption.Wet]=1;
                    r.Frame(sceneStyle,0,rect,rect.Size,1,2,Point.Empty,false,()=>glReadPixels(0,0,768,324,6408,5121,later));
                    int drops=0;
                    for(int i=0;i<values.Length;i++) if(later[i]!=values[i]) drops++;
                    Check(drops>500 && glGetError()==0,"rain effect "+scene);
                    sceneStyle[RainOption.Wet]=0;
                    if(scene==2 && f.ClientSize==b.Size) {
                        var crop=new int[768*400];
                        r.Frame(sceneStyle,0,b,b.Size,1,2,Point.Empty,false,()=>glReadPixels(1376,590,768,400,6408,5121,crop));
                        using(var shot=new Bitmap(768,400)) {
                            for(int i=0;i<crop.Length;i++) {
                                int rgb=crop[i];
                                shot.SetPixel(i%768,399-i/768,Color.FromArgb(rgb&255,(rgb>>8)&255,(rgb>>16)&255));
                            }
                            shot.Save("ring-native.png");
                        }
                    }
                    foreach(bool eco in new[]{false,true}) {
                        r.Frame(sceneStyle,0,b,b.Size,1,1,Point.Empty,eco); glFinish();
                        var timer=Stopwatch.StartNew();
                        for(int fnum=0;fnum<24;fnum++) r.Frame(sceneStyle,0,b,b.Size,1,1+fnum/24.0,Point.Empty,eco);
                        glFinish();
                        Log("PASS "+RainStyle.Scenes[scene]+" animated pixels="+motion+" 24 frames "+timer.ElapsedMilliseconds+"ms eco="+eco+" mismatch="+mismatch);
                        Check(glGetError()==0 && r.Quads==0,"scaled render");
                    }
                }
                using(var proc=Process.GetCurrentProcess()){
                    var rect=new Rectangle(0,0,1920,1080);
                    for(int cycle=0;cycle<5;cycle++){
                        var timer=Stopwatch.StartNew();
                        for(int scene=0;scene<RainStyle.Scenes.Length;scene++){
                            var style=new RainStyle(); style[RainOption.Scene]=scene;
                            style[RainOption.Wet]=cycle%2;
                            r.Frame(style,0,rect,rect.Size,1,2,Point.Empty,false); glFinish();
                            Check(glGetError()==0 && (scene==0 || r.Quads==0),"switch "+scene);
                        }
                        proc.Refresh(); Log("cycle "+cycle+" ms="+timer.ElapsedMilliseconds+" privateMiB="+(proc.PrivateMemorySize64>>20)+" handles="+proc.HandleCount);
                    }
                }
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
            if(args.Length==2 && args[0]=="--gallery") Gallery(int.Parse(args[1]));
            else if(args.Length==2 && args[0]=="--monitors") Monitors(int.Parse(args[1]),30);
            else if(args.Length==1 && args[0]=="--idle-test") Monitors(3,15);
            else if(args.Length==4 && args[0]=="--measure") Measure(int.Parse(args[1]),int.Parse(args[2]),int.Parse(args[3]));
            else if(args.Length==0) Bench();
            else using(var c=new RainController()) {
                var s=Settings.Read(Settings.FilePath);
                var targets=MonitorTarget.Inventory();
                for(int i=0;i<targets.Count;i++) s.Rain.For(targets[i].Key)[RainOption.Scene]=(i+1)%RainStyle.Scenes.Length;
                s.Rain.Enabled=true; s.Save(); c.Apply(s);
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
