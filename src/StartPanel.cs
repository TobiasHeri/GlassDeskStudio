using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace GlassDesk
{
    internal sealed partial class StartPanel : Form
    {
        readonly App app;
        readonly Settings s;
        readonly float k;
        readonly StartSearchBox search=new StartSearchBox();
        readonly System.Windows.Forms.Timer debounce=new System.Windows.Forms.Timer {Interval=160};
        readonly List<StartEntry> local=new List<StartEntry>();
        readonly Dictionary<string,Bitmap> icons=new Dictionary<string,Bitmap>(StringComparer.OrdinalIgnoreCase);
        readonly string[] kinds={"","app","file","action"};
        readonly Font title,body,bodyBold,small,iconsFont,greetFont,clockFont,powerFont;
        readonly Bitmap back; readonly StartLook look; readonly StartHalo halo;
        readonly Dictionary<string,Color> tints=new Dictionary<string,Color>(StringComparer.OrdinalIgnoreCase);
        List<StartEntry> matches=new List<StartEntry>(),catalog=new List<StartEntry>(),files=new List<StartEntry>();
        int tab,selected,first,hover=-1;
        bool loading=true,pending,limited;
        volatile bool done;
        CancellationTokenSource cancel=new CancellationTokenSource();
        string L(string en,string de) {return Lang.Code=="de"?de:en;}
        string Query {get{return search.Text.Trim();}}
        bool Home {get{return tab==0 && Query.Length==0;}}
        int Rows {get{return Math.Max(1,(Height-D(ListTop+66))/D(56));}}
        int D(double d){return (int)Math.Round(d*k);}
        static readonly Color white=Color.FromArgb(250,250,255),muted=Color.FromArgb(196,200,220);
        readonly Color field;
        const int PanelHeight=650,BannerHeight=212,ListTop=238;

        internal StartPanel(App owner,MonitorTarget target)
        {
            app=owner; s=app.Settings;
            var work=target.Work;
            k=Math.Min(target.Scale,Math.Min((work.Width-24f)/s.StartWidth,(work.Height-36f)/(PanelHeight+16)));
            k=Math.Max(.25f,k);
            FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false; TopMost=true;
            StartPosition=FormStartPosition.Manual; KeyPreview=true; DoubleBuffered=true;
            Text="Glass Start";
            int width=D(s.StartWidth),height=D(PanelHeight);
            var dock=app.DockFor(target.Key);
            int gap=Math.Max(0,Math.Min(D(92),work.Height-height-8));
            int x=work.X+(work.Width-width)/2,y=work.Bottom-gap-height;
            string edge=dock==null?"bottom":dock.StartEdge;
            if(edge=="top") y=work.Top+gap;
            if(edge=="left" || edge=="right") {
                y=work.Y+(work.Height-height)/2;
                gap=Math.Min(gap,Math.Max(0,work.Width-width-8));
                x=edge=="left"?work.Left+gap:work.Right-width-gap;
            }
            Bounds=new Rectangle(x,y,width,height);
            // One pixel larger than what is painted: the painted edge is smooth, a window edge never is.
            using(var shape=Gfx.Round(new RectangleF(-1,-1,Width+2,Height+2),D(s.StartRadius)+1)) Region=new Region(shape);
            title=Face(D(16),"Segoe UI Variable Text Semibold","Segoe UI Semibold");
            body=Face(D(14),"Segoe UI Variable Text","Segoe UI");
            bodyBold=Face(D(14),"Segoe UI Variable Text Semibold","Segoe UI Semibold");
            small=Face(D(12),"Segoe UI Variable Small","Segoe UI");
            greetFont=Face(D(29),"Segoe UI Variable Display Semib","Segoe UI Semibold");
            clockFont=Face(D(44),"Segoe UI Variable Display Semil","Segoe UI Semilight");
            iconsFont=Face(D(18),"Segoe Fluent Icons","Segoe MDL2 Assets");
            powerFont=Face(D(36),"Segoe Fluent Icons","Segoe MDL2 Assets");
            look=StartLook.For(s,new Size(width,D(BannerHeight)));
            field=StartLook.Mix(Color.FromArgb(22,21,36),look.A,.09);
            BackColor=Color.FromArgb(14,14,28);
            smooth=!s.LowPower;
            halo=new StartHalo(Bounds,target.Bounds,look,D(s.StartRadius),D(44));
            Owner=halo;   // keeps the light right behind the panel
            back=Backing();
            tabAt=TabRect(0).X;
            search.Font=title; search.BorderStyle=BorderStyle.None; search.BackColor=field; search.ForeColor=white;
            search.Hint=L("Search apps, files and settings","Apps, Dateien und Einstellungen suchen"); search.HintColor=StartLook.Mix(field,Color.White,.58);
            search.MaxLength=160; search.AccessibleName=L("Search apps and files","Apps und Dateien suchen");
            search.SetBounds(D(76),SearchBox.Y+(SearchBox.Height-search.PreferredHeight)/2,Width-D(172),search.PreferredHeight);
            Controls.Add(search);
            search.TextChanged+=delegate { RefreshQuery(); };
            debounce.Tick+=delegate { debounce.Stop(); QueryFiles(); };
            var options=s.Display(target.Key);
            if(s.StartPins) foreach(string line in options.SharedPins?s.DockItems:options.Pins) {
                var pin=DockItem.Parse(line);
                if(pin==null || pin.Kind!=DockKind.App || string.IsNullOrEmpty(pin.Path)) continue;
                AddPin(pin.Name,pin.Path);
            }
            AddPin("GlassDesk Studio","studio:");
            AddPin(L("Settings","Einstellungen"),"ms-settings:");
            AddPin(L("Explorer","Explorer"),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"));
            foreach(var folder in new[]{Environment.SpecialFolder.MyDocuments,Environment.SpecialFolder.MyPictures,Environment.SpecialFolder.DesktopDirectory}) {
                var path=Environment.GetFolderPath(folder);
                string name=folder==Environment.SpecialFolder.MyDocuments?L("Documents","Dokumente"):folder==Environment.SpecialFolder.MyPictures?L("Pictures","Bilder"):"Desktop";
                if(path.Length>0) local.Add(new StartEntry(name,path,"action"));
            }
            local.Add(new StartEntry("Downloads",Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads"),"action"));
            local.Add(new StartEntry(L("Display settings","Anzeigeeinstellungen"),"ms-settings:display","action"));
            local.Add(new StartEntry("Bluetooth","ms-settings:bluetooth","action"));
            local.Add(new StartEntry(L("Sound","Sound"),"ms-settings:sound","action"));
            local.Add(new StartEntry("Windows Update","ms-settings:windowsupdate","action"));
            Shown+=delegate {
                search.Focus(); Animate();
                CheckUpdates();
                RefreshQuery();
                ThreadPool.QueueUserWorkItem(delegate {
                    try { var all=StartSearch.Apps(); Post(delegate { catalog=all; loading=false; UpdateResults(); }); }
                    catch(Exception ex) { Program.Log(ex); Post(delegate { loading=false; UpdateResults(); }); }
                });
            };
            Deactivate+=delegate { if(!done && Visible) Close(); };
        }
        void AddPin(string name,string path) {
            if(string.IsNullOrEmpty(name)) name=Path.GetFileNameWithoutExtension(path);
            if(name=="GlassDesk Studio" || path.EndsWith(@"\GlassDeskStudio.exe",StringComparison.OrdinalIgnoreCase)) { path="studio:"; name="GlassDesk Studio"; }
            if(!local.Any(i=>i.Path.Equals(path,StringComparison.OrdinalIgnoreCase)))
                local.Add(new StartEntry(name,path,"app",true));
        }
        void Post(Action action) {
            if(done) return;
            try { BeginInvoke(new Action(delegate { if(!done) action(); })); }
            catch(InvalidOperationException ex) { if(!done) Program.Log(ex); }
        }
        void RefreshQuery()
        {
            debounce.Stop(); cancel.Cancel(); cancel.Dispose(); cancel=new CancellationTokenSource();
            files.Clear(); first=selected=0; hover=-1; limited=false;
            pending=s.StartFiles && (tab==0 || tab==2) && Query.Length>=2;
            if(pending) debounce.Start();
            UpdateResults();
        }
        void QueryFiles()
        {
            var token=cancel.Token; string q=Query;
            ThreadPool.QueueUserWorkItem(delegate {
                bool indexed=false; var found=new List<StartEntry>();
                try { found=StartSearch.Files(q,token,out indexed); }
                catch(OperationCanceledException) { return; }
                catch(Exception ex) { Program.Log(ex); }
                Post(delegate {
                    if(token.IsCancellationRequested) return;
                    files=found; pending=false; limited=!indexed; UpdateResults();
                });
            });
        }
        void UpdateResults()
        {
            if(Home) {
                matches=local.Where(i=>i.Pin).Concat(catalog.OrderBy(i=>i.Name))
                    .GroupBy(i=>i.Name,StringComparer.OrdinalIgnoreCase).Select(g=>g.First()).Take(10).ToList();
                if(matches.Count==10) matches.AddRange(local.Where(i=>i.Kind=="action").Take(Cards));
            } else {
                var apps=catalog.Where(i=>!local.Any(p=>p.Pin && p.Name.Equals(i.Name,StringComparison.OrdinalIgnoreCase)));
                // A cold AppsFolder query can finish after the file index.
                // Don't let Enter launch a temporary file hit ahead of an app.
                var entries=local.Concat(apps);
                if(!loading || tab!=0) entries=entries.Concat(files);
                matches=StartSearch.Rank(entries,Query,kinds[tab]);
            }
            selected=Math.Max(0,Math.Min(selected,matches.Count-1));
            first=Math.Min(first,Math.Max(0,matches.Count-Rows));
            LoadIcons(); Invalidate();
        }
        void LoadIcons()
        {
            foreach(var item in matches.Skip(first).Take(Home?10:Rows)) {
                string path=item.Path;
                if(icons.Count>=180 || icons.ContainsKey(path) || path.StartsWith("ms-settings:")) continue;
                icons[path]=null;
                if(path=="studio:") { icons[path]=App.LogoBitmap(96,app.Theme.Accent); tints[path]=look.A; lock(images) images.Add(icons[path]); continue; }
                ThreadPool.QueueUserWorkItem(delegate {
                    if(done) return;
                    try {
                        var image=path.StartsWith("shell:")?Native.GetLargeIcon(path,64):Native.GetShellIcon(path);
                        if(image==null) return;
                        var tint=StartLook.Of(image);
                        lock(images) {
                            if(done) { image.Dispose(); return; }
                            images.Add(image);
                        }
                        Post(delegate { icons[path]=image; tints[path]=tint; Invalidate(); });
                    } catch(Exception ex) { Program.Log(ex); }
                });
            }
        }
        readonly List<Bitmap> images=new List<Bitmap>();
        void OpenEntry(int index)
        {
            if(index<0 || index>=matches.Count || done) return;
            var item=matches[index];
            var target=Screen.FromHandle(Handle);
            Close();
            try {
                StartLaunch.Cancel();
                if(item.Path=="studio:") app.ShowSettings(-1,target);
                else if(item.Kind=="app" || item.Kind=="file") StartLaunch.Open(item,target);
                else using(Process started=Process.Start(new ProcessStartInfo(item.Path){UseShellExecute=true})) { }
            } catch(Exception ex) { Program.Log(ex); MessageBox.Show(ex.Message,"Glass Start"); }
        }
        void SetTab(int index)
        {
            tab=index;
            if(!s.StartFiles && tab==2) tab=3;
            RefreshQuery(); search.Focus(); Animate();
        }
        protected override bool ProcessCmdKey(ref Message m,Keys key)
        {
            if(powerOpen) return PowerKey(key);
            if(key==(Keys.Alt|Keys.P)) { ShowPower(); return true; }
            if(key==Keys.Escape) { Close(); return true; }
            if(key==Keys.Enter) { OpenEntry(selected); return true; }
            if(key==Keys.Tab) { SetTab((tab+1)%4); return true; }
            if(key==Keys.Down || key==Keys.Up || (Home && (key==Keys.Left || key==Keys.Right))) {
                int step=(key==Keys.Left || key==Keys.Right)?1:Home?5:1;
                if(key==Keys.Up || key==Keys.Left) step=-step;
                if(Home && !keys) step=0;   // the first press only shows where one is
                keys=true;
                selected=Math.Max(0,Math.Min(matches.Count-1,selected+step));
                if(!Home) first=Math.Max(0,Math.Min(selected,Math.Max(first,selected-Rows+1)));
                LoadIcons(); Invalidate(); return true;
            }
            return base.ProcessCmdKey(ref m,key);
        }
        bool keys;                    // somebody uses the arrow keys, so show the selection
        readonly bool smooth;
        readonly System.Windows.Forms.Timer motion=new System.Windows.Forms.Timer {Interval=15};
        readonly Stopwatch age=new Stopwatch();
        readonly Dictionary<int,float> heat=new Dictionary<int,float>();
        double lastTick; float tabAt; double turn; int minute=-1; double awake;

        static Font Face(int px,params string[] names)
        {
            foreach(string name in names) {
                var font=new Font(name,Math.Max(1,px),GraphicsUnit.Pixel);
                if(font.Name.Equals(name,StringComparison.OrdinalIgnoreCase)) return font;
                font.Dispose();
            }
            return new Font("Segoe UI",Math.Max(1,px),GraphicsUnit.Pixel);
        }
        static Color Fade(Color c,float t) { return Color.FromArgb((int)(c.A*Math.Max(0,Math.Min(1,t))),c); }
        static float Ease(float t) { t=Math.Max(0,Math.Min(1,t)); return 1-(1-t)*(1-t)*(1-t); }
        /// <summary>Goes a little too far and swings back.</summary>
        static float Pop(float t) { t=Math.Max(0,Math.Min(1,t)); float u=t-1; return 1+2.2f*u*u*u+1.2f*u*u; }
        GraphicsPath Shape() { return Gfx.Round(new RectangleF(.5f,.5f,Width-1,Height-1),D(s.StartRadius)); }

        /// <summary>Everything that stays the same while the menu is open, painted once.</summary>
        Bitmap Backing()
        {
            var result=new Bitmap(Width,Height,PixelFormat.Format32bppPArgb);
            var all=new Rectangle(0,0,Width,Height);
            using(var behind=LiquidSurface.Capture(Bounds))
            using(var g=Graphics.FromImage(result)) {
                g.Clear(BackColor);
                try { using(var glass=HyperGlass.Make(Bounds,s,k)) g.DrawImageUnscaled(glass,0,0); } catch(Exception ex) { Program.Log(ex); }
                // The coloured light has no edges, so a quarter of the size is enough for it.
                int w=Math.Max(4,Width/4),h=Math.Max(4,Height/4);
                using(var soft=new Bitmap(w,h,PixelFormat.Format32bppPArgb)) {
                    using(var c=Graphics.FromImage(soft)) {
                        c.PixelOffsetMode=PixelOffsetMode.HighQuality;
                        var tint=ColorTranslator.FromHtml("#"+s.StartColor); int veil=150+(int)(s.StartOpacity*.9);
                        using(var b=new LinearGradientBrush(new Rectangle(0,-1,w,h+2),Color.FromArgb(veil,StartLook.Mix(Color.FromArgb(20,18,36),tint,.18)),Color.FromArgb(Math.Min(250,veil+18),StartLook.Mix(Color.FromArgb(10,10,22),tint,.18)),90f)) c.FillRectangle(b,0,0,w,h);
                        Gfx.Glow(c,new PointF(w*.04f,h*.52f),w*.66f,Color.FromArgb(84,look.A));
                        Gfx.Glow(c,new PointF(w*.98f,h*.86f),w*.7f,Color.FromArgb(92,look.B));
                        Gfx.Glow(c,new PointF(w*.6f,h*.62f),w*.5f,Color.FromArgb(44,StartLook.Between(look.A,look.B)));
                    }
                    using(var edge=new ImageAttributes()) {
                        edge.SetWrapMode(WrapMode.TileFlipXY);
                        g.InterpolationMode=InterpolationMode.Bilinear; g.PixelOffsetMode=PixelOffsetMode.Half;
                        g.DrawImage(soft,all,0,0,w,h,GraphicsUnit.Pixel,edge);
                    }
                }
                Gfx.Setup(g);
                if(look.Banner!=null) g.DrawImageUnscaled(look.Banner,0,0);
                using(var path=Shape()) {
                    using(var corners=Shape()) using(var fill=new TextureBrush(behind)) { corners.AddRectangle(new Rectangle(-2,-2,Width+4,Height+4)); g.FillPath(fill,corners); }
                    using(var edge=new LinearGradientBrush(new Rectangle(-1,-1,Width+2,Height+2),Color.FromArgb(150,StartLook.Mix(look.A,Color.White,.5)),Color.FromArgb(90,look.B),60f))
                    using(var pen=new Pen(edge,Math.Max(1f,1.2f*k))) g.DrawPath(pen,path);
                }
            }
            return result;
        }

        // ---- motion: fast while something moves, slow for the light around the search field, off with the menu ----
        void Animate()
        {
            if(done) return;
            if(!motion.Enabled) {
                if(!age.IsRunning) { age.Start(); motion.Tick+=delegate { Step(); }; }
                motion.Start();
            }
            motion.Interval=15; awake=age.Elapsed.TotalSeconds+.1;
        }
        static bool Toward(ref float value,float goal,float step)
        {
            if(value==goal) return false;
            value=Math.Abs(goal-value)<=step?goal:value+Math.Sign(goal-value)*step; return true;
        }
        void Step()
        {
            double now=age.Elapsed.TotalSeconds; float dt=smooth?(float)Math.Min(.05,now-lastTick):10; lastTick=now;
            bool busy=false;
            if(shown<1) {
                Toward(ref shown,1,dt/.16f); busy=true;
                Opacity=Ease(shown); halo.Paint(Ease(shown));
            }
            if(now<Arrival || arriving) { busy=true; arriving=now<Arrival; }
            foreach(int id in heat.Keys.ToArray()) {
                float h=heat[id]; busy|=Toward(ref h,hover==id?1:0,dt/.13f);
                if(h==0 && hover!=id) heat.Remove(id); else heat[id]=h;
            }
            float goal=TabRect(tab).X,gone=goal-tabAt;
            if(gone!=0) { tabAt=Math.Abs(gone)<1?goal:tabAt+gone*Math.Min(1,dt*18); busy=true; }
            busy|=Toward(ref powerT,powerOpen?1:0,dt/(powerOpen?.34f:.16f));
            if(power!=null) for(int i=0;i<power.Count;i++) busy|=Toward(ref power[i].Heat,hover==3000+i || powerSelected==i?1:0,dt/.13f);
            busy|=Toward(ref updateHeat,hover==3100?1:0,dt/.13f);
            turn=(now*42)%360;
            if(DateTime.Now.Minute!=minute) busy=true;
            if(busy) { awake=now+.1; Invalidate(); motion.Interval=15; return; }
            if(now<awake) return;
            if(!smooth) { motion.Interval=1000; return; }
            motion.Interval=66;
            if(now>awake+30) { motion.Stop(); return; }   // nobody is looking any more
            if(powerT==0) Invalidate(Rectangle.Inflate(SearchBox,D(7),D(7)));
        }
        float shown; bool arriving=true;
        const double Arrival=.62;
        /// <summary>The tiles come in one after the other when the menu opens.</summary>
        float Come(int i) { return smooth && age.IsRunning?Ease((float)((age.Elapsed.TotalSeconds-.05-i*.022)/.3)):1; }
        float Heat(int id) { float h; return heat.TryGetValue(id,out h)?Ease(h):0; }

        Rectangle SearchBox { get { return new Rectangle(D(24),D(120),Width-D(48),D(54)); } }
        Rectangle TabRect(int i) {
            int width=(Width-D(56))/4;
            return new Rectangle(D(28)+width*i,D(190),width,D(34));
        }
        Rectangle Row(int i) {
            if(!Home) return new Rectangle(D(24),D(ListTop)+(i-first)*D(56),Width-D(48),D(52));
            if(i>=10) { int card=(Width-D(48)-(Cards-1)*D(8))/Cards; return new Rectangle(D(24)+(i-10)*(card+D(8)),D(518),card,D(54)); }
            int width=(Width-D(48)-4*D(8))/5;
            return new Rectangle(D(24)+(width+D(8))*(i%5),D(268)+(i/5)*D(108),width,D(100));
        }
        Rectangle CustomBox { get { return new Rectangle(D(24),Height-D(50),D(130),D(38)); } }
        int Cards { get { return s.StartWidth<600?3:4; } }   // a narrow menu has room for three names
        int End { get{return Home?matches.Count:Math.Min(matches.Count,first+Rows);} }
        int Hit(Point p) {
            if(powerOpen) return HitPower(p);
            for(int i=0;i<4;i++) if(TabRect(i).Contains(p) && (i!=2 || s.StartFiles)) return 1000+i;
            if(PowerBox.Contains(p)) return 2001;
            if(CustomBox.Contains(p)) return 2000;
            for(int i=first;i<End;i++) if(Row(i).Contains(p)) return i;
            return -1;
        }
        protected override void OnMouseMove(MouseEventArgs e) {
            int h=Hit(e.Location); if(h==hover) return;
            hover=h; if(h>=0) { heat[h]=heat.ContainsKey(h)?heat[h]:0; keys=false; powerSelected=-1; }
            Cursor=h<0?Cursors.Default:Cursors.Hand; Animate(); Invalidate();
        }
        protected override void OnMouseLeave(EventArgs e) {
            base.OnMouseLeave(e);
            if(hover!=-1) { hover=-1; Animate(); }
        }
        protected override void OnMouseDown(MouseEventArgs e) {
            if(e.Button!=MouseButtons.Left) return;
            int i=Hit(e.Location);
            if(powerOpen) { if(i>=0) PowerClick(i); return; }
            if(i==2001) ShowPower();
            else if(i==2000) { Close(); app.ShowStartSettings(); }
            else if(i>=1000) SetTab(i-1000);
            else if(i>=0) OpenEntry(i);
            else search.Focus();
        }
        protected override void OnMouseWheel(MouseEventArgs e) {
            if(powerOpen || Home || matches.Count==0) return;
            first=Math.Max(0,Math.Min(matches.Count-Rows,first-Math.Sign(e.Delta)*3));
            selected=first; hover=-1; LoadIcons(); Invalidate();
        }

        static void Write(Graphics g,string text,Font f,Color color,RectangleF r,StringFormat format) {
            if(color.A==0 || string.IsNullOrEmpty(text)) return;
            using(var b=new SolidBrush(color)) g.DrawString(text,f,b,r,format);
        }
        /// <summary>A pane of tinted glass: lit from above, brighter while the mouse is on it.</summary>
        void Card(Graphics g,RectangleF r,float radius,Color tint,float h,float alpha) {
            using(var path=Gfx.Round(r,radius)) {
                var area=RectangleF.Inflate(r,1,1);
                using(var fill=new LinearGradientBrush(area,Fade(Color.FromArgb((int)(34+66*h),StartLook.Mix(tint,Color.White,.25)),alpha),Fade(Color.FromArgb((int)(13+26*h),tint),alpha),90f)) g.FillPath(fill,path);
                using(var light=new LinearGradientBrush(area,Fade(Color.FromArgb((int)(52+130*h),StartLook.Mix(tint,Color.White,.6)),alpha),Fade(Color.FromArgb((int)(10+50*h),tint),alpha),90f))
                using(var pen=new Pen(light,Math.Max(1f,k))) g.DrawPath(pen,path);
            }
        }
        static void Picture(Graphics g,Bitmap b,RectangleF r,float alpha) {
            if(alpha>=1) { g.DrawImage(b,r); return; }
            using(var a=new ImageAttributes()) {
                a.SetColorMatrix(new ColorMatrix {Matrix33=Math.Max(0,alpha)});
                g.DrawImage(b,Rectangle.Round(r),0,0,b.Width,b.Height,GraphicsUnit.Pixel,a);
            }
        }
        void Chip(Graphics g,string glyph,RectangleF r,Color a,Color b,float alpha) {
            using(var path=Gfx.Round(r,r.Width*.3f)) {
                using(var fill=new LinearGradientBrush(RectangleF.Inflate(r,1,1),Fade(a,alpha),Fade(b,alpha),60f)) g.FillPath(fill,path);
                using(var pen=new Pen(Fade(Color.FromArgb(90,Color.White),alpha),1)) g.DrawPath(pen,path);
            }
            Write(g,glyph,iconsFont,Fade(Color.White,alpha),new RectangleF(r.X,r.Y+1,r.Width,r.Height),Gfx.Center);
        }
        static readonly string[] quickGlyphs={"\uE8A5","\uE91B","\uE7F4","\uE896"};
        static readonly Color[] quickColors={Color.FromArgb(82,156,255),Color.FromArgb(255,112,166),Color.FromArgb(150,116,255),Color.FromArgb(48,206,166)};
        int Quick(string path) { return local.Where(i=>i.Kind=="action").Take(4).ToList().FindIndex(i=>i.Path==path); }
        void Symbol(Graphics g,StartEntry item,RectangleF r,float alpha) {
            Bitmap icon; if(icons.TryGetValue(item.Path,out icon) && icon!=null) { Picture(g,icon,r,alpha); return; }
            int quick=Quick(item.Path);
            if(quick>=0) { Chip(g,quickGlyphs[quick],r,StartLook.Mix(quickColors[quick],Color.White,.18),StartLook.Mix(quickColors[quick],Color.Black,.22),alpha); return; }
            Chip(g,item.Path.StartsWith("ms-settings:")?"\uE713":item.Kind=="app"?"\uE71D":item.Kind=="action"?"\uE8B7":"\uE8A5",r,StartLook.Mix(look.A,Color.Black,.1),StartLook.Mix(look.B,Color.Black,.2),alpha);
        }
        static string Greeting() {
            int h=DateTime.Now.Hour; bool de=Lang.Code=="de";
            return h<5 || h>=22?(de?"Gute Nacht":"Good night"):h<11?(de?"Guten Morgen":"Good morning"):h<17?(de?"Guten Tag":"Good afternoon"):de?"Guten Abend":"Good evening";
        }
        void Head(Graphics g,string text,int y,float alpha=1) { Write(g,text,bodyBold,Fade(StartLook.Mix(muted,Color.White,.45),alpha),new RectangleF(D(28),D(y),Width-D(56),D(26)),Gfx.Left); }

        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics; Gfx.Setup(g);
            g.CompositingMode=CompositingMode.SourceCopy; g.InterpolationMode=InterpolationMode.NearestNeighbor;
            g.DrawImage(back,e.ClipRectangle,e.ClipRectangle,GraphicsUnit.Pixel);
            g.CompositingMode=CompositingMode.SourceOver; Gfx.Setup(g);
            if(powerT<1) PaintMenu(g);
            if(powerT>0 && frost!=null) PaintPowerPage(g);
        }
        void PaintMenu(Graphics g)
        {
            var clip=g.VisibleClipBounds;
            PaintSearch(g);
            if(clip.Height<Height*.5f && clip.Top>D(100) && clip.Bottom<D(186)) return;   // only the light around the search field
            minute=DateTime.Now.Minute;
            var now=DateTime.Now; var culture=System.Globalization.CultureInfo.GetCultureInfo(Lang.Code=="de"?"de-DE":"en-US");
            Write(g,Greeting(),greetFont,white,new RectangleF(D(28),D(26),Width*.62f,D(42)),Gfx.Left);
            Write(g,now.ToString(Lang.Code=="de"?"dddd, d. MMMM":"dddd, MMMM d",culture),body,Color.FromArgb(225,white),new RectangleF(D(30),D(68),Width*.6f,D(24)),Gfx.Left);
            Write(g,now.ToString("HH:mm"),clockFont,white,new RectangleF(Width*.55f,D(26),Width*.45f-D(26),D(62)),Gfx.Right);

            var bar=new Rectangle(D(24),D(186),Width-D(48),D(42));
            Gfx.FillRound(g,Color.FromArgb(24,Color.White),bar,bar.Height/2f);
            var pill=new RectangleF(tabAt,TabRect(0).Y,TabRect(0).Width,TabRect(0).Height);
            using(var path=Gfx.Round(pill,pill.Height/2)) using(var fill=look.Sweep(pill,0,238,.2)) g.FillPath(fill,path);
            string[] tabs={L("All","Alle"),"Apps",L("Files","Dateien"),L("Shortcuts","Direktzugriff")};
            for(int i=0;i<4;i++) {
                if(i==2 && !s.StartFiles) continue;
                Write(g,tabs[i],tab==i?bodyBold:body,tab==i?white:StartLook.Mix(muted,Color.White,Heat(1000+i)),TabRect(i),Gfx.Center);
            }
            if(Home) { Head(g,s.StartPins?L("Favourites","Favoriten"):"Apps",236); if(matches.Count>10) Head(g,L("Quick access","Schnellzugriff"),486,Come(9)); }
            if(matches.Count==0) Write(g,loading || pending?L("Searching…","Suche läuft…"):tab==2 && Query.Length<2?
                L("Type at least two characters","Mindestens zwei Zeichen eingeben"):L("No results","Keine Treffer"),title,muted,new RectangleF(0,D(300),Width,D(40)),Gfx.Center);
            for(int i=first;i<End;i++)
                if(!Home) PaintRow(g,i); else if(i<10) PaintTile(g,i); else PaintQuick(g,i);
            if(!Home && matches.Count>Rows) {
                int rail=D(56)*Rows;
                Gfx.FillRound(g,Color.FromArgb(210,look.A),new Rectangle(Width-D(13),D(ListTop)+first*rail/matches.Count,D(4),Math.Max(D(16),Rows*rail/matches.Count)),D(2));
            }
            PaintFooter(g);
        }
        void PaintSearch(Graphics g)
        {
            var box=SearchBox;
            using(var path=Gfx.Round(box,box.Height/2f)) {
                using(var fill=new SolidBrush(field)) g.FillPath(fill,path);
                // a light that wanders around the field
                using(var light=new LinearGradientBrush(Rectangle.Inflate(box,D(8),D(8)),look.A,look.B,(float)(turn+30))) {
                    light.InterpolationColors=new ColorBlend {Colors=new[]{look.A,StartLook.Between(look.A,look.B),look.B,StartLook.Mix(look.B,Color.White,.5),look.A},Positions=new[]{0f,.3f,.6f,.75f,1f}};
                    for(int i=3;i>=1;i--) using(var glow=new Pen(Color.FromArgb(17,i==2?look.A:look.B),D(2.6)*i)) g.DrawPath(glow,path);
                    using(var pen=new Pen(light,Math.Max(1.5f,1.8f*k))) g.DrawPath(pen,path);
                }
            }
            Write(g,"\uE721",iconsFont,StartLook.Mix(look.A,Color.White,.35),new RectangleF(box.X+D(14),box.Y,D(34),box.Height),Gfx.Center);
            var esc=new RectangleF(box.Right-D(62),box.Y+D(15),D(44),box.Height-D(30));
            Gfx.FillRound(g,Color.FromArgb(26,Color.White),esc,D(7));
            Write(g,"ESC",small,muted,esc,Gfx.Center);
        }
        void PaintTile(Graphics g,int i)
        {
            var item=matches[i]; float come=Come(i),h=Heat(i); bool chosen=keys && selected==i;
            if(chosen) h=1;
            Color tint; if(!tints.TryGetValue(item.Path,out tint) || tint.IsEmpty) tint=StartLook.Mix(look.A,Color.White,.3);
            RectangleF r=Row(i); r.Y+=(1-come)*D(20)-D(3)*h;
            if(h>0) Gfx.Glow(g,new PointF(r.X+r.Width/2,r.Y+r.Height*.45f),r.Width*.82f,Color.FromArgb((int)(120*h),tint));
            Card(g,r,D(20),tint,h,come);
            if(chosen) Ring(g,r,D(20));
            float size=D(44)*(1+.12f*h);
            var at=new RectangleF(r.X+(r.Width-size)/2,r.Y+D(36)-size/2,size,size);
            Gfx.Glow(g,new PointF(at.X+size/2,at.Bottom-size*.12f),size*.62f,Color.FromArgb((int)(74*come),0,0,0));
            Symbol(g,item,at,come);
            Write(g,item.Name,small,Fade(StartLook.Mix(Color.FromArgb(232,234,244),Color.White,h),come),new RectangleF(r.X+D(5),r.Y+D(66),r.Width-D(10),D(26)),centered);
        }
        static readonly StringFormat centered=new StringFormat(Gfx.Center) {Trimming=StringTrimming.EllipsisCharacter};
        void Ring(Graphics g,RectangleF r,float radius)
        {
            using(var path=Gfx.Round(r,radius)) using(var light=look.Sweep(r,30,255,-.25))
            using(var pen=new Pen(light,Math.Max(2f,2f*k))) g.DrawPath(pen,path);
        }
        void PaintQuick(Graphics g,int i)
        {
            var item=matches[i]; float come=Come(i),h=Heat(i); bool chosen=keys && selected==i; if(chosen) h=1;
            int quick=Math.Max(0,Quick(item.Path)); RectangleF r=Row(i); r.Y+=(1-come)*D(20)-D(2)*h;
            if(h>0) Gfx.Glow(g,new PointF(r.X+D(28),r.Y+r.Height/2),r.Width*.55f,Color.FromArgb((int)(90*h),quickColors[quick]));
            Card(g,r,D(18),quickColors[quick],h,come);
            if(chosen) Ring(g,r,D(18));
            float size=D(34); Symbol(g,item,new RectangleF(r.X+D(11),r.Y+(r.Height-size)/2,size,size),come);
            Write(g,item.Name,body,Fade(white,come),new RectangleF(r.X+D(53),r.Y,r.Width-D(58),r.Height),Gfx.Left);
        }
        void PaintRow(Graphics g,int i)
        {
            var item=matches[i]; RectangleF r=Row(i); float h=Heat(i); bool chosen=selected==i;
            if(chosen) {
                using(var path=Gfx.Round(r,D(16))) using(var fill=look.Sweep(r,0,92,.1)) g.FillPath(fill,path);
                Ring(g,r,D(16));
            } else Card(g,r,D(16),look.A,h*.8f,.75f);
            float size=D(34); Symbol(g,item,new RectangleF(r.X+D(12),r.Y+(r.Height-size)/2,size,size),1);
            string kind=item.Kind=="app"?"App":item.Path.StartsWith("ms-settings:")?L("Setting","Einstellung"):item.Kind=="file"?L("File","Datei"):L("Folder","Ordner");
            float side=D(104);
            Write(g,item.Name,bodyBold,white,new RectangleF(r.X+D(58),r.Y+D(5),r.Width-D(66)-side,D(23)),Gfx.Left);
            Write(g,item.Path=="studio:"?L("Open Studio settings","Studio-Einstellungen öffnen"):item.Path.StartsWith("shell:")?"Windows App":item.Path.StartsWith("ms-settings:")?"Windows":item.Path,
                small,muted,new RectangleF(r.X+D(58),r.Y+D(26),r.Width-D(66)-side,D(20)),Gfx.Left);
            Write(g,chosen?L("Open  ↵","Öffnen  ↵"):kind,small,chosen?white:muted,new RectangleF(r.Right-side-D(14),r.Y,side,r.Height),Gfx.Right);
        }
        void PaintFooter(Graphics g)
        {
            var custom=CustomBox; float h=Heat(2000);
            Card(g,custom,custom.Height/2f,look.A,.15f+.85f*h,1);
            Write(g,"\uE790",iconsFont,StartLook.Mix(look.A,Color.White,.4),new RectangleF(custom.X+D(10),custom.Y,D(30),custom.Height),Gfx.Center);
            Write(g,L("Customise","Anpassen"),body,white,new RectangleF(custom.X+D(42),custom.Y,custom.Width-D(44),custom.Height),Gfx.Left);
            string hint=pending?L("Searching files…","Dateisuche läuft…"):limited?L("Local folders only","Nur lokale Ordner"):Home?"":matches.Count+L(" results"," Treffer");
            Write(g,hint,small,muted,new RectangleF(custom.Right,custom.Y,PowerBox.X-custom.Right,custom.Height),Gfx.Center);

            var box=PowerBox; float p=Heat(2001); var c=new PointF(box.X+box.Width/2f,box.Y+box.Height/2f);
            Color hot=Color.FromArgb(255,86,122),one=StartLook.Mix(look.B,hot,p),two=StartLook.Mix(look.A,Color.FromArgb(220,24,84),p);
            Gfx.Glow(g,c,box.Width*(.85f+.35f*p),Color.FromArgb((int)(80+90*p),one));
            RectangleF disc=RectangleF.Inflate(box,-D(3)+D(2)*p,-D(3)+D(2)*p);
            using(var fill=new LinearGradientBrush(RectangleF.Inflate(disc,1,1),StartLook.Mix(one,Color.White,.12),StartLook.Mix(two,Color.Black,.12),60f)) g.FillEllipse(fill,disc);
            using(var ring=new Pen(Color.FromArgb((int)(120+100*p),Color.White),Math.Max(1f,1.2f*k))) g.DrawEllipse(ring,disc);
            Write(g,"\uE7E8",iconsFont,Color.White,new RectangleF(disc.X,disc.Y+1,disc.Width,disc.Height),Gfx.Center);
            if(updates!=UpdateState.None) {
                var dot=new RectangleF(box.Right-D(14),box.Top+D(1),D(12),D(12));
                using(var rim=new SolidBrush(Color.FromArgb(20,18,34))) g.FillEllipse(rim,RectangleF.Inflate(dot,D(1.6),D(1.6)));
                using(var fill=new SolidBrush(Color.FromArgb(255,190,84))) g.FillEllipse(fill,dot);
            }
        }
        protected override void SetVisibleCore(bool value)
        {
            if(value && !Visible && !done) {
                if(smooth) { Opacity=0; halo.Show(); halo.Paint(0); }
                else { shown=1; halo.Show(); halo.Paint(1); }
            }
            base.SetVisibleCore(value);
        }
        protected override void Dispose(bool disposing) {
            if(disposing && !done) {
                done=true; motion.Dispose(); halo.Dispose(); if(frost!=null) frost.Dispose(); cancel.Cancel(); cancel.Dispose(); debounce.Dispose();
                lock(images) foreach(var image in images) image.Dispose();
                if(back!=null) back.Dispose();
                foreach(var font in new[]{title,body,bodyBold,small,iconsFont,greetFont,clockFont,powerFont}) font.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
