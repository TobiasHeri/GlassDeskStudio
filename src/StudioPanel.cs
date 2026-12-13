using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace GlassDesk
{
    internal sealed partial class StudioPanel : Form, IMessageFilter
    {
        readonly App app;
        Settings S { get { return app.Settings; } }
        bool German { get { return S.Language == "de" || S.Language == "auto" && System.Globalization.CultureInfo.InstalledUICulture.TwoLetterISOLanguageName == "de"; } }
        string L(string en, string de) { return German ? de : en; }
        static readonly Color bg = Color.FromArgb(14,20,29), rail = Color.FromArgb(20,29,41), card = Color.FromArgb(28,40,55),
            ink = Color.FromArgb(239,245,250), mint = Color.FromArgb(130,231,211), muted = Color.FromArgb(179,199,216);
        static readonly string[] pages = { "General","Appearance","Dock","Top Bar","Desktop","Monitors","Widgets","Animations","Performance","Shortcuts","Profiles","Advanced","Diagnostics","Wallpaper","Start menu" };
        static readonly string[] dePages = { "Übersicht","Darstellung","Dock","Obere Leiste","Desktop","Monitore","Widgets","Animationen","Leistung","Tastenkürzel","Profile","Erweitert","Diagnose","Wallpaper","Startmenü" };
        string PageName(int i) { return German ? dePages[i] : pages[i]; }
        readonly ListBox navigation = new ListBox();
        readonly TextBox search = new TextBox();
        readonly Label heading = new Label(), searchLabel = new Label();
        readonly Button undo = new Button();
        readonly Panel scroll = new Panel();
        readonly TableLayoutPanel rows = new TableLayoutPanel();
        readonly List<string> history = new List<string>();
        readonly Font body = new Font("Segoe UI", 10f), titleFont = new Font("Segoe UI Semibold", 23f),
            brandFont = new Font("Segoe UI Semibold", 13f), rowFont = new Font("Segoe UI Semibold", 10f);
        List<MonitorTarget> targets;
        MonitorTarget selected;
        int page, section, rowCount;
        bool building, advancedMonitor;
        int lastSearchSection;
        PictureBox dockPreview;
        readonly Timer previewDelay = new Timer { Interval=250 };
        void RefreshPreview() {
            previewDelay.Stop(); if (dockPreview==null || dockPreview.IsDisposed) return;
            var dock=app.DockFor(selected==null? null : selected.Key);
            var img=dock==null?null:dock.SettingsPreview();
            var old=dockPreview.Image; dockPreview.Image=img; if(old!=null) old.Dispose();
            dockPreview.Visible=img!=null;
        }
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Application.AddMessageFilter(this);
        }
        protected override void OnHandleDestroyed(EventArgs e)
        {
            Application.RemoveMessageFilter(this);
            base.OnHandleDestroyed(e);
        }

        // Wheel messages can target a numeric editor's inner text box or spinner.
        // Forward the original delta once to the page, before WinForms edits a value.
        bool IMessageFilter.PreFilterMessage(ref Message message)
        {
            if (message.Msg!=0x020A || !Visible || !scroll.IsHandleCreated) return false;
            var target=Control.FromChildHandle(message.HWnd);
            if(target==null || !scroll.Contains(target)) return false;
            for(var c=target;c!=null && c!=scroll;c=c.Parent) {
                if(!(c is UpDownBase || c is TrackBar || c is ComboBox)) continue;
                var combo=c as ComboBox;
                if(combo==null || !combo.DroppedDown)
                    Native.SendMessage(scroll.Handle,message.Msg,message.WParam,message.LParam);
                return true;
            }
            return false;
        }

        internal StudioPanel(App app)
        {
            this.app = app;
            Text = "GlassDesk Studio"; Icon = app.AppIcon; Font = body;
            BackColor = bg; ForeColor = ink; AutoScaleMode = AutoScaleMode.Dpi;
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(750,470); ClientSize = new Size(1010,700);
            var shell = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 206)); shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            var side = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = rail, RowCount = 4, ColumnCount = 1, Padding = new Padding(12,14,12,8) };
            foreach (int h in new[] { 53, 24, 42 }) side.RowStyles.Add(new RowStyle(SizeType.Absolute,h));
            side.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            side.Controls.Add(new Label { Text = "GlassDesk", Font = brandFont, ForeColor = mint, Dock = DockStyle.Fill },0,0);
            searchLabel.Dock = DockStyle.Fill; searchLabel.ForeColor = muted; side.Controls.Add(searchLabel,0,1);
            search.AccessibleName = "Search"; search.Dock = DockStyle.Top; search.BackColor = card; search.ForeColor = ink;
            search.BorderStyle = BorderStyle.FixedSingle; side.Controls.Add(search,0,2);
            navigation.AccessibleName = L("Settings categories","Einstellungskategorien");
            navigation.BorderStyle = BorderStyle.None; navigation.BackColor = rail; navigation.ForeColor = ink;
            navigation.Dock = DockStyle.Fill; navigation.IntegralHeight = false; navigation.ItemHeight = 34;
            navigation.DrawMode = DrawMode.OwnerDrawFixed;
            navigation.DrawItem += delegate(object sender, DrawItemEventArgs e) {
                if (e.Index < 0 || e.Index >= navigation.Items.Count) return;
                bool active = (e.State & DrawItemState.Selected) != 0;
                using (var b = new SolidBrush(rail)) e.Graphics.FillRectangle(b,e.Bounds);
                var tile = Rectangle.Inflate(e.Bounds,-2,-2);
                if (active) {
                    Gfx.FillRound(e.Graphics, Color.FromArgb(34,59,69), tile, 8);
                    Gfx.FillRound(e.Graphics, mint, new Rectangle(tile.Left+3,tile.Top+8,3,tile.Height-16), 2);
                }
                var r = Rectangle.Inflate(tile,-13,0);
                TextRenderer.DrawText(e.Graphics, navigation.Items[e.Index].ToString(), active ? rowFont : body, r, active ? mint : ink, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
                if ((e.State & DrawItemState.Focus) != 0) e.DrawFocusRectangle();
            };
            side.Controls.Add(navigation,0,3); shell.Controls.Add(side,0,0);
            var main = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(20,15,14,12) };
            main.RowStyles.Add(new RowStyle(SizeType.Absolute,60)); main.RowStyles.Add(rainRow); main.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            var head = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount=2 };
            head.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100)); head.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            heading.Font = titleFont; heading.Dock = DockStyle.Fill; heading.AutoEllipsis = true;
            StyleButton(undo); undo.Anchor = AnchorStyles.Right | AnchorStyles.Top;
            undo.Click += delegate { if (history.Count > 0) { var snapshot = history[history.Count-1]; history.RemoveAt(history.Count-1); StudioStorage.Replace(ConfigFile,snapshot,true); app.ReloadSettings(); Rebuild(); } };
            head.Controls.Add(heading,0,0); head.Controls.Add(undo,1,0); main.Controls.Add(head,0,0);
            scroll.Dock = DockStyle.Fill; scroll.AutoScroll = true;
            rows.ColumnCount=1; rows.Dock=DockStyle.Top; rows.AutoSize=true; rows.AutoSizeMode=AutoSizeMode.GrowAndShrink;
            rows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100)); scroll.Controls.Add(rows); main.Controls.Add(rainPanel,0,1); main.Controls.Add(scroll,0,2);
            shell.Controls.Add(main,1,0); Controls.Add(shell);
            navigation.SelectedIndexChanged += delegate {
                if (building || navigation.SelectedIndex < 0) return;
                page=navigation.SelectedIndex;
                if (search.Text.Length > 0) search.Clear(); else Populate();
            };
            search.TextChanged += delegate { if (!building) Populate(); };
            KeyPreview = true;
            KeyDown += delegate(object sender, KeyEventArgs e) {
                if (e.Control && e.KeyCode == Keys.F) { search.Focus(); search.SelectAll(); e.SuppressKeyPress = true; }
            };
            Shown += delegate { Native.ThemeTitleBar(Handle,true,rail,ink); };
            previewDelay.Tick+=delegate { RefreshPreview(); };
            Rebuild();
        }
        string ConfigFile { get { return Path.Combine(StudioStorage.Root,"settings.ini"); } }
        void Remember()
        {
            history.Add(S.Serialize());
            if (history.Count > 10) history.RemoveAt(0);
        }
        internal void StartOptions() { search.Clear(); navigation.SelectedIndex=14; }
        internal void SelectLegacyPage(int i) { page = new[] { 0,1,6,4,2,8,11 }[Math.Min(6,Math.Max(0,i))]; Rebuild(); }
        internal void Rebuild() { Rebuild(MonitorTarget.Inventory()); }
        internal void Rebuild(List<MonitorTarget> inventory)
        {
            building=true;
            try {
                var key=selected == null ? "" : selected.Key;
                targets=inventory; selected=targets.Find(t=>t.Key==key) ?? targets.FirstOrDefault();
                searchLabel.Text=L("Search settings","Einstellungen suchen"); undo.Text=L("Undo","Rückgängig");
                navigation.Items.Clear(); for(int i=0;i<pages.Length;i++) navigation.Items.Add(PageName(i));
                navigation.SelectedIndex=page;
            } finally { building=false; }
            Populate();
        }
        void Populate()
        {
            if (building) return;
            building=true; rows.SuspendLayout(); scroll.SuspendLayout();
            try {
                while(rows.Controls.Count>0) rows.Controls[0].Dispose();
                rows.RowStyles.Clear(); rows.RowCount=0; rowCount=0; lastSearchSection=-1;
                string query=search.Text.Trim(); heading.Text=query.Length==0 ? PageName(page) : L("Search results","Suchergebnisse");
                ShowSample(query.Length==0 && page==13);
                dockPreview=null;
                if(query.Length==0 && (page==1 || page==2 || page==5)) {
                    var dock=app.DockFor(selected==null?null:selected.Key);
                    if(dock!=null && dock.Visible) {
                        var image=dock.SettingsPreview();
                        if(image!=null) {
                            var picture=new PictureBox {SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.FromArgb(52,66,69),Image=image,AccessibleName=L("Live dock preview","Live-Dockvorschau")};
                            picture.Disposed+=delegate {if(picture.Image!=null) picture.Image.Dispose();};
                            dockPreview=picture; Add(picture,90);
                        }
                    }
                }
                for(section=0; section<pages.Length; section++) if(section==page || query.Length>0) Page(section);
                if(rowCount==0) Add(new Label {Text=L("No matching settings","Keine passenden Einstellungen"),AutoSize=true},46);
                undo.Enabled=history.Count>0;
            } finally { rows.ResumeLayout(true); scroll.ResumeLayout(true); building=false; }
        }
        bool Matches(string name, string detail)
        {
            string q=search.Text.Trim();
            if (q.Length==0) return true;
            string keywords=PageName(section)+" "+pages[section]+" "+name+" "+detail;
            return q.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries)
                .All(word=>keywords.IndexOf(word,StringComparison.CurrentCultureIgnoreCase)>=0);
        }
        void SectionLabel(string name)
        {
            Add(new Label { Text=name, Font=rowFont, ForeColor=mint, TextAlign=ContentAlignment.MiddleLeft,
                Padding=new Padding(4,0,0,0) }, 34);
        }

        void QuickLinks()
        {
            var links = new TableLayoutPanel { ColumnCount = 3, RowCount = 1, Margin = new Padding(0,0,0,8) };
            foreach (var item in new[] { new { Page=5, Label=L("Monitors","Monitore"), Detail=L("Position and size","Position und Grösse") },
                new { Page=2, Label="Dock", Detail=L("Apps and taskbar","Apps und Taskleiste") },
                new { Page=1, Label=L("Appearance","Darstellung"), Detail=L("Glass and colour","Glas und Farbe") } }) {
                links.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f/3));
                var button = new Button { Text=item.Label+"\n"+item.Detail, TextAlign=ContentAlignment.MiddleLeft,
                    Padding=new Padding(10,4,4,4), Margin=new Padding(0,0,8,0), Font=rowFont, Dock=DockStyle.Fill };
                StyleButton(button); button.AutoSize=false;
                button.Click+=delegate { navigation.SelectedIndex=item.Page; };
                links.Controls.Add(button);
            }
            Add(links,78);
            SectionLabel(L("Windows and startup","Windows und Anmeldung"));
        }
        void Add(Control control, int height)
        {
            rows.RowCount=rowCount+1; rows.RowStyles.Add(new RowStyle(SizeType.Absolute,height)); control.Dock=DockStyle.Fill;
            rows.Controls.Add(control,0,rowCount++);
        }
        static void StyleButton(Button b) { b.FlatStyle=FlatStyle.Flat; b.FlatAppearance.BorderColor=Color.FromArgb(59,83,104);
            b.FlatAppearance.MouseOverBackColor=Color.FromArgb(41,65,82); b.BackColor=card; b.ForeColor=ink; b.AutoSize=true; }
        Action AllDisplays(Action<string> copy)
        {
            if(targets.Count<2) return null;
            string source=selected.Key;
            return delegate {
                foreach(var target in targets) if(target.Key!=source) copy(target.Key);
            };
        }
        Action MonitorCopy(Action<MonitorOptions> copy)
        {
            return AllDisplays(key=>copy(S.Display(key)));
        }
        void Row(string name, string detail, Control editor, Action reset, Action copy=null)
        {
            if (search.Text.Trim().Length>0 && lastSearchSection!=section) {
                lastSearchSection=section; SectionLabel(PageName(section));
            }
            var grid = new Panel { Margin = new Padding(0,0,3,7), BackColor=bg };
            grid.Paint += delegate(object sender, PaintEventArgs e) {
                e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                Gfx.FillRound(e.Graphics,card,grid.ClientRectangle,9);
            };
            var label = new Label { Text=name, Font=rowFont, TextAlign=ContentAlignment.MiddleLeft, AutoEllipsis=true, BackColor=Color.Transparent };
            var description = new Label { Text=detail, TextAlign=ContentAlignment.MiddleLeft, AutoEllipsis=true, ForeColor=muted, BackColor=Color.Transparent };
            editor.AccessibleName=name;
            editor.BackColor=card; editor.ForeColor=ink;
            grid.Controls.AddRange(new Control[] {label,description,editor});
            int category=section;
            Button resetButton=null, allButton=null;
            if(copy!=null) {
                var hint=new ToolTip();
                string why=L("Copy only this setting to all connected displays","Nur diesen Wert auf alle angeschlossenen Monitore übertragen");
                allButton=new Button {Text=L("All","Alle"), AccessibleName=L("Apply to all: ","Für alle: ")+name,AccessibleDescription=why};
                StyleButton(allButton); allButton.AutoSize=false; allButton.ForeColor=mint;
                hint.SetToolTip(allButton,why);
                allButton.Disposed+=delegate { hint.Dispose(); };
                allButton.Click+=delegate {
                    if(Change(copy,false,category) && !allButton.IsDisposed)
                        hint.Show(L("Applied to all displays","Auf alle Monitore übertragen"),allButton,0,allButton.Height,1500);
                };
                grid.Controls.Add(allButton);
            }
            if (reset!=null) {
                resetButton=new Button {Text="↺", AccessibleName=L("Reset ","Zurücksetzen: ")+name};
                StyleButton(resetButton); resetButton.AutoSize=false;
                resetButton.Click+=delegate { Change(reset,true,category); }; grid.Controls.Add(resetButton);
            }
            grid.Resize+=delegate {
                int h=grid.ClientSize.Height, w=grid.ClientSize.Width, gap=8;
                int resetWidth=30, editorWidth=Math.Min(190, Math.Max(96,w/3));
                int right=w-8-resetWidth-gap;
                if(allButton!=null) {
                    int width=Math.Max(52,TextRenderer.MeasureText(allButton.Text,allButton.Font).Width+16);
                    allButton.SetBounds(right-width,(h-32)/2,width,32);
                    right-=width+gap;
                    editorWidth=Math.Min(editorWidth,Math.Max(92,(right-12)/2));
                }
                int x=Math.Max(12,right-editorWidth);
                int mid=h/2;
                label.SetBounds(12,2,Math.Max(1,x-20),mid);
                description.SetBounds(12,mid,Math.Max(1,x-20),Math.Max(1,h-mid-2));
                int eh=Math.Min(h-6,Math.Max(24,editor.PreferredSize.Height));
                editor.SetBounds(x,(h-eh)/2,Math.Max(1,right-x),eh);
                if(resetButton!=null) resetButton.SetBounds(w-8-resetWidth,(h-30)/2,resetWidth,30);
            };
            Add(grid,65);
        }
        bool Change(Action apply, bool rebuild, int category = -1)
        {
            if(building) return false;
            int pos=-scroll.AutoScrollPosition.Y;
            try {
                Remember(); apply(); S.Save();
                if(category==14) app.BindStartKey();
                else if(category==13) { app.ApplyRain(); if(sample!=null) sample.Apply(S,rainPanel.Handle,sampleId); }
                else if(category==5 || category==2) app.ApplyDock();
                else if(category==1 || category==3 || category==7) { app.UpdateMonitorWindows(); if(category==1) app.ApplyRain(); }
                else { Lang.Init(S.Language); app.ApplySettings(); }
                undo.Enabled=true; previewDelay.Stop(); previewDelay.Start();
                if(rebuild) { Rebuild(); scroll.AutoScrollPosition=new Point(0,pos); }
                return true;
            } catch(Exception ex) { Program.Log(ex); MessageBox.Show(this,ex.Message,Text); return false; }
        }
        void Toggle(string name,string detail,bool value,Action<bool> set,bool defaultValue,Action copy=null)
        {
            if(!Matches(name,detail)) return;
            var c=new CheckBox {Checked=value,Text=value?L("On","Ein"):L("Off","Aus"),AutoSize=true};
            int category=section;
            c.CheckedChanged+=delegate { c.Text=c.Checked?L("On","Ein"):L("Off","Aus"); Change(()=>set(c.Checked),false,category); };
            Row(name,detail,c,()=>set(defaultValue),copy);
        }
        void Number(string name,string detail,int value,int min,int max,Action<int> set,int defaultValue,Action copy=null)
        {
            if(!Matches(name,detail)) return;
            var c=new NumericUpDown {Minimum=min,Maximum=max,Value=Math.Max(min,Math.Min(max,value)),TextAlign=HorizontalAlignment.Right};
            int category=section;
            c.ValueChanged+=delegate { Change(()=>set((int)c.Value),false,category); }; Row(name,detail,c,()=>set(defaultValue),copy);
        }
        void Select(string name,string detail,string value,string[] keys,string[] labels,Action<string> set,string defaultValue,Action copy=null)
        {
            if(!Matches(name,detail)) return;
            var c=new ComboBox {DropDownStyle=ComboBoxStyle.DropDownList,DropDownWidth=240,FlatStyle=FlatStyle.Flat};
            c.Items.AddRange(labels); c.SelectedIndex=Array.IndexOf(keys,value);
            int category=section;
            c.SelectionChangeCommitted+=delegate { string next=keys[c.SelectedIndex]; Change(()=>set(next),true,category); };
            Row(name,detail,c,()=>set(defaultValue),copy);
        }
        void ActionRow(string name,string detail,string label,Action action)
        {
            if(!Matches(name,detail)) return;
            var b=new Button {Text=label}; StyleButton(b);
            b.Click+=delegate { try { action(); } catch(Exception ex) { Program.Log(ex); MessageBox.Show(this,ex.Message,Text); } }; Row(name,detail,b,null);
        }
        protected override void Dispose(bool disposing) { if(disposing && sample!=null) ShowSample(false); base.Dispose(disposing); if(disposing) { previewDelay.Dispose(); body.Dispose(); titleFont.Dispose(); brandFont.Dispose(); rowFont.Dispose(); } }
    }
}

