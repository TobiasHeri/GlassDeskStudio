using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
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
        readonly TextBox search=new TextBox();
        readonly System.Windows.Forms.Timer debounce=new System.Windows.Forms.Timer {Interval=160};
        readonly List<StartEntry> local=new List<StartEntry>();
        readonly Dictionary<string,Bitmap> icons=new Dictionary<string,Bitmap>(StringComparer.OrdinalIgnoreCase);
        readonly string[] kinds={"","app","file","action"};
        readonly Font title,body,small,iconsFont;
        readonly Bitmap glass;
        List<StartEntry> matches=new List<StartEntry>(),catalog=new List<StartEntry>(),files=new List<StartEntry>();
        int tab,selected,first,hover=-1;
        bool loading=true,pending,limited;
        volatile bool done;
        CancellationTokenSource cancel=new CancellationTokenSource();
        string L(string en,string de) {return Lang.Code=="de"?de:en;}
        string Query {get{return search.Text.Trim();}}
        bool Home {get{return tab==0 && Query.Length==0;}}
        int Rows {get{return Math.Max(1,(Height-D(186))/D(56));}}
        int D(double d){return (int)Math.Round(d*k);}
        Color white=Color.FromArgb(249,250,255),muted=Color.FromArgb(199,206,226),accent=Color.FromArgb(137,232,223);
        readonly Color field=Color.FromArgb(25,31,53);

        internal StartPanel(App owner,MonitorTarget target)
        {
            app=owner; s=app.Settings;
            var work=target.Work;
            k=Math.Min(target.Scale,Math.Min((work.Width-24f)/s.StartWidth,(work.Height-36f)/600));
            k=Math.Max(.25f,k);
            FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false; TopMost=true;
            StartPosition=FormStartPosition.Manual; KeyPreview=true; DoubleBuffered=true;
            Text="Glass Start";
            int width=D(s.StartWidth),height=D(584);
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
            using(var shape=Gfx.Round(ClientRectangle,D(s.StartRadius))) Region=new Region(shape);
            title=new Font("Segoe UI Semibold",D(16),GraphicsUnit.Pixel);
            body=new Font("Segoe UI",D(14),GraphicsUnit.Pixel);
            small=new Font("Segoe UI",D(12),GraphicsUnit.Pixel);
            iconsFont=new Font("Segoe MDL2 Assets",D(19),GraphicsUnit.Pixel);
            BackColor=Color.FromArgb(12,17,35);
            try { glass=HyperGlass.Make(Bounds,s,k); } catch(Exception ex) { Program.Log(ex); }
            search.Font=title; search.BorderStyle=BorderStyle.None; search.BackColor=field; search.ForeColor=white;
            search.MaxLength=160; search.AccessibleName=L("Search apps and files","Apps und Dateien suchen");
            search.SetBounds(D(65),D(23)+(D(52)-search.PreferredHeight)/2,Width-D(148),search.PreferredHeight);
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
                if(path.Length>0) local.Add(new StartEntry(Path.GetFileName(path),path,"action"));
            }
            local.Add(new StartEntry("Downloads",Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads"),"action"));
            local.Add(new StartEntry(L("Display settings","Anzeigeeinstellungen"),"ms-settings:display","action"));
            local.Add(new StartEntry("Bluetooth","ms-settings:bluetooth","action"));
            local.Add(new StartEntry(L("Sound","Sound"),"ms-settings:sound","action"));
            local.Add(new StartEntry("Windows Update","ms-settings:windowsupdate","action"));
            Shown+=delegate {
                SendMessage(search.Handle,0x1501,new IntPtr(1),L("Search apps, files and settings","Apps, Dateien und Einstellungen suchen"));
                search.Focus();
                CheckUpdates();
                RefreshQuery();
                ThreadPool.QueueUserWorkItem(delegate {
                    try { var all=StartSearch.Apps(); Post(delegate { catalog=all; loading=false; UpdateResults(); }); }
                    catch(Exception ex) { Program.Log(ex); Post(delegate { loading=false; UpdateResults(); }); }
                });
            };
            Deactivate+=delegate { if(!done && Visible && powerMenu==null) Close(); };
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
                if(matches.Count==10) matches.AddRange(local.Where(i=>i.Kind=="action").Take(2));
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
                if(path=="studio:") { icons[path]=app.AppIcon.ToBitmap(); lock(images) images.Add(icons[path]); continue; }
                ThreadPool.QueueUserWorkItem(delegate {
                    if(done) return;
                    try {
                        var image=path.StartsWith("shell:")?Native.GetLargeIcon(path,64):Native.GetShellIcon(path);
                        if(image==null) return;
                        lock(images) {
                            if(done) { image.Dispose(); return; }
                            images.Add(image);
                        }
                        Post(delegate { icons[path]=image; Invalidate(); });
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
            RefreshQuery(); search.Focus();
        }
        protected override bool ProcessCmdKey(ref Message m,Keys key)
        {
            if(key==(Keys.Alt|Keys.P)) { ShowPower(); return true; }
            if(key==Keys.Escape) { Close(); return true; }
            if(key==Keys.Enter) { OpenEntry(selected); return true; }
            if(key==Keys.Tab) { SetTab((tab+1)%4); return true; }
            if(key==Keys.Down || key==Keys.Up || (Home && (key==Keys.Left || key==Keys.Right))) {
                int step=(key==Keys.Left || key==Keys.Right)?1:Home?5:1;
                if(key==Keys.Up || key==Keys.Left) step=-step;
                selected=Math.Max(0,Math.Min(matches.Count-1,selected+step));
                if(!Home) first=Math.Max(0,Math.Min(selected,Math.Max(first,selected-Rows+1)));
                LoadIcons(); Invalidate(); return true;
            }
            return base.ProcessCmdKey(ref m,key);
        }
        [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr h,int message,IntPtr parameter,string text);

        Rectangle TabRect(int i) {
            int width=(Width-D(48))/4;
            return new Rectangle(D(24)+width*i,D(88),width-D(4),D(34));
        }
        Rectangle Row(int i) {
            if(!Home) return new Rectangle(D(20),D(140)+(i-first)*D(56),Width-D(40),D(54));
            if(i>=10) return new Rectangle(D(24),D(405)+(i-10)*D(56),Width-D(48),D(52));
            int width=(Width-D(44))/5;
            return new Rectangle(D(22)+width*(i%5),D(170)+(i/5)*D(94),width-D(3),D(90));
        }
        int End { get{return Home?matches.Count:Math.Min(matches.Count,first+Rows);} }
        int Hit(Point p) {
            for(int i=0;i<4;i++) if(TabRect(i).Contains(p) && (i!=2 || s.StartFiles)) return 1000+i;
            if(PowerBox.Contains(p)) return 2001;
            if(p.Y>Height-D(48) && p.X>Width-D(190)) return 2000;
            for(int i=first;i<End;i++) if(Row(i).Contains(p)) return i;
            return -1;
        }
        protected override void OnMouseMove(MouseEventArgs e) {
            int h=Hit(e.Location); if(h==hover) return;
            hover=h; Cursor=h<0?Cursors.Default:Cursors.Hand; Invalidate();
        }
        protected override void OnMouseDown(MouseEventArgs e) {
            if(e.Button!=MouseButtons.Left) return;
            int i=Hit(e.Location);
            if(i==2001) ShowPower();
            else if(i==2000) { Close(); app.ShowStartSettings(); }
            else if(i>=1000) SetTab(i-1000);
            else if(i>=0) OpenEntry(i);
            else search.Focus();
        }
        protected override void OnMouseWheel(MouseEventArgs e) {
            if(Home || matches.Count==0) return;
            first=Math.Max(0,Math.Min(matches.Count-Rows,first-Math.Sign(e.Delta)*3));
            selected=first; hover=-1; LoadIcons(); Invalidate();
        }
        void Label(Graphics g,string text,Font f,Color color,Rectangle r,bool center=false) {
            TextRenderer.DrawText(g,text,f,r,color,TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|
                TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|(center?TextFormatFlags.HorizontalCenter:TextFormatFlags.Left));
        }
        void Head(Graphics g,string text,int y) {
            Label(g,text,title,white,new Rectangle(D(30),D(y),Width-D(60),D(30)));
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics; Gfx.Setup(g);
            if(glass!=null) g.DrawImageUnscaled(glass,0,0);
            int shade=48+(int)(ColorTranslator.FromHtml("#"+s.StartColor).GetBrightness()*104);
            using(var veil=new SolidBrush(Color.FromArgb(shade,4,8,22))) g.FillRectangle(veil,ClientRectangle);
            var box=new Rectangle(D(22),D(23),Width-D(44),D(52));
            Gfx.FillRound(g,field,box,D(16));
            Label(g,"\uE721",iconsFont,accent,new Rectangle(D(32),D(23),D(31),D(52)),true);
            Label(g,"ESC",small,muted,new Rectangle(Width-D(78),D(23),D(48),D(52)),true);
            string[] tabs={L("All","Alle"),"Apps",L("Files","Dateien"),L("Shortcuts","Direktzugriff")};
            for(int i=0;i<4;i++) {
                if(i==2 && !s.StartFiles) continue;
                var r=TabRect(i);
                if(tab==i || hover==1000+i) Gfx.FillRound(g,Color.FromArgb(tab==i?42:20,accent),r,D(12));
                Label(g,tabs[i],body,tab==i?accent:muted,r,true);
            }
            if(Home) { Head(g,s.StartPins?L("Favourites","Favoriten"):"Apps",133); if(matches.Count>10) Head(g,L("Quick access","Schnellzugriff"),367); }
            if(matches.Count==0) Head(g,loading || pending?L("Searching…","Suche läuft…"):tab==2 && Query.Length<2?
                L("Type at least two characters","Mindestens zwei Zeichen eingeben"):L("No results","Keine Treffer"),155);
            for(int i=first;i<End;i++) {
                var item=matches[i]; var r=Row(i);
                bool tile=Home && i<10;
                if(hover==i || selected==i || Home && !tile)
                    Gfx.FillRound(g,Color.FromArgb(hover==i?46:selected==i?34:15,Color.White),r,D(14));
                int size=D(tile?42:30);
                var ir=new Rectangle(tile?r.X+(r.Width-size)/2:r.X+D(12),tile?r.Y+D(10):r.Y+(r.Height-size)/2,size,size);
                Bitmap icon;
                if(icons.TryGetValue(item.Path,out icon) && icon!=null) g.DrawImage(icon,ir);
                else Label(g,item.Path.StartsWith("ms-settings:")?"\uE713":item.Kind=="action"?"\uE8B7":item.Kind=="app"?"\uE71D":"\uE8A5",iconsFont,accent,ir,true);
                if(tile) Label(g,item.Name,small,white,new Rectangle(r.X,r.Y+D(55),r.Width,D(27)),true);
                else {
                    var label=new Rectangle(r.X+D(54),r.Y+D(4),r.Width-D(70),D(24));
                    Label(g,item.Name,body,white,label);
                    label.Y+=D(22); label.Height=D(19);
                    Label(g,item.Path=="studio:"?L("Open Studio settings","Studio-Einstellungen öffnen"):item.Path.StartsWith("shell:")?"Windows App":item.Path,small,muted,label);
                }
            }
            if(!Home && matches.Count>Rows) {
                int rail=D(56)*Rows;
                Gfx.FillRound(g,accent,new Rectangle(Width-D(13),D(140)+first*rail/matches.Count,D(3),Math.Max(D(9),Rows*rail/matches.Count)),D(1));
            }
            int bottom=Height-D(47);
            using(var line=new Pen(Color.FromArgb(48,white))) g.DrawLine(line,D(25),bottom,Width-D(25),bottom);
            string hint=pending?L("Searching files…","Dateisuche läuft…"):limited?L("Local folders only","Nur lokale Ordner"):
                Home?"Glass Start   ·   HyperGlass":matches.Count+L(" results"," Treffer")+"   ·   ↵ "+L("Open","Öffnen");
            Label(g,hint,small,muted,new Rectangle(D(27),bottom,Width-D(224),D(43)));
            PaintPower(g);
            Label(g,L("Customise","Anpassen"),body,hover==2000?white:accent,new Rectangle(Width-D(190),bottom,D(120),D(43)),true);
            using(var path=Gfx.Round(new Rectangle(1,1,Width-3,Height-3),D(s.StartRadius)))
            using(var outline=new Pen(Color.FromArgb(71,white),1.5f)) g.DrawPath(outline,path);
        }
        protected override void Dispose(bool disposing) {
            if(disposing && !done) {
                done=true; if(powerMenu!=null) powerMenu.Dispose(); cancel.Cancel(); cancel.Dispose(); debounce.Dispose();
                lock(images) foreach(var image in images) image.Dispose();
                if(glass!=null) glass.Dispose();
                title.Dispose(); body.Dispose(); small.Dispose(); iconsFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
