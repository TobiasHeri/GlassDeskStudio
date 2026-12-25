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
        static readonly Color bg = Color.FromArgb(16,18,24), rail = Color.FromArgb(22,24,32), card = Color.FromArgb(30,33,43),
            ink = Color.FromArgb(241,243,248), mint = Color.FromArgb(94,224,196), muted = Color.FromArgb(158,167,184);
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
        readonly Font body = new Font("Segoe UI", 10f), titleFont = new Font(FontName("Segoe UI Variable Display Semib","Segoe UI Semibold"), 23f),
            brandFont = new Font("Segoe UI Semibold", 13f), rowFont = new Font("Segoe UI Semibold", 10f);
        List<MonitorTarget> targets;
        MonitorTarget selected;
        int page, section, rowCount;
        bool building, advancedMonitor;
        int lastSearchSection;
        PictureBox dockPreview;
        readonly Timer previewDelay = new Timer { Interval=250 }, searchDelay = new Timer { Interval=140 };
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
            side.Controls.Add(new Label { Text = "GlassDesk Studio", Font = brandFont, ForeColor = mint, Dock = DockStyle.Fill },0,0);
            searchLabel.Dock = DockStyle.Fill; searchLabel.ForeColor = muted; side.Controls.Add(searchLabel,0,1);
            search.AccessibleName = "Search"; search.Dock = DockStyle.Top; search.BackColor = card; search.ForeColor = ink;
            search.BorderStyle = BorderStyle.None;
            var finder=new Panel { Dock=DockStyle.Fill, Margin=new Padding(0,0,0,6), Padding=new Padding(10,8,10,3),BackColor=card };
            Round(finder,10); finder.Controls.Add(search); side.Controls.Add(finder,0,2);
            navigation.AccessibleName = L("Settings categories","Einstellungskategorien");
            navigation.BorderStyle = BorderStyle.None; navigation.BackColor = rail; navigation.ForeColor = ink;
            navigation.Dock = DockStyle.Fill; navigation.IntegralHeight = false; navigation.ItemHeight = 35;
            navigation.DrawMode = DrawMode.OwnerDrawFixed;
            navigation.DrawItem += delegate(object sender, DrawItemEventArgs e) {
                if (e.Index < 0 || e.Index >= navigation.Items.Count) return;
                bool active = (e.State & DrawItemState.Selected) != 0;
                using (var b = new SolidBrush(rail)) e.Graphics.FillRectangle(b,e.Bounds);
                var tile = Rectangle.Inflate(e.Bounds,-2,-2);
                if (active) {
                    Gfx.FillRound(e.Graphics, field, tile, 9);
                }
                int box=tile.Height-9;
                var badge=new Rectangle(tile.Left+7,tile.Top+(tile.Height-box)/2,box,box);
                e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                Gfx.FillRound(e.Graphics,badges[e.Index],badge,box*.28f);
                TextRenderer.DrawText(e.Graphics, marks[e.Index], symbol, badge, Color.White,TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter|TextFormatFlags.NoPadding);
                var r=Rectangle.FromLTRB(badge.Right+7,tile.Top,tile.Right-4,tile.Bottom);
                TextRenderer.DrawText(e.Graphics, navigation.Items[e.Index].ToString(), active ? rowFont : body, r, active ? Color.White : ink, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
                if ((e.State & DrawItemState.Focus) != 0) e.DrawFocusRectangle();
            };
            side.Controls.Add(navigation,0,3); shell.Controls.Add(side,0,0);
            var main = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(20,15,14,12) };
            main.RowStyles.Add(new RowStyle(SizeType.Absolute,60)); main.RowStyles.Add(rainRow); main.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            var head = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount=2 };
            head.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100)); head.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            heading.Font = titleFont; heading.Dock = DockStyle.Fill; heading.AutoEllipsis = true;
            StyleButton(undo); undo.Anchor = AnchorStyles.Right | AnchorStyles.Top;
            undo.Click += delegate {
                if (history.Count == 0) return;
                try {
                    StudioStorage.Replace(ConfigFile,KeepWriting(history[history.Count-1],S.Serialize()),true);
                    history.RemoveAt(history.Count-1); app.ReloadSettings(); Rebuild();
                } catch(Exception ex) { Program.Log(ex); MessageBox.Show(this,ex.Message,Text); }
            };
            head.Controls.Add(heading,0,0); head.Controls.Add(undo,1,0); main.Controls.Add(head,0,0);
            scroll.Dock = DockStyle.Fill; scroll.AutoScroll = true; Smooth(scroll); Smooth(rows); Smooth(navigation);
            DarkBars(scroll); DarkBars(navigation);
            rows.ColumnCount=1; rows.Dock=DockStyle.Top; rows.AutoSize=true; rows.AutoSizeMode=AutoSizeMode.GrowAndShrink;
            rows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100)); scroll.Controls.Add(rows); main.Controls.Add(rainPanel,0,1); main.Controls.Add(scroll,0,2);
            shell.Controls.Add(main,1,0); Controls.Add(shell);
            navigation.SelectedIndexChanged += delegate {
                if (building || navigation.SelectedIndex < 0) return;
                page=navigation.SelectedIndex;
                if (search.Text.Length > 0) search.Clear(); else Populate();
            };
            // While somebody types, wait for a short pause instead of building the list again for every letter.
            bool typed=false;
            search.KeyDown += delegate { typed=true; };
            search.TextChanged += delegate {
                bool wait=typed && search.Text.Length>0; typed=false;
                if (building) return;
                searchDelay.Stop(); if (wait) searchDelay.Start(); else Populate();
            };
            searchDelay.Tick += delegate { searchDelay.Stop(); Populate(); };
            KeyPreview = true;
            KeyDown += delegate(object sender, KeyEventArgs e) {
                if (e.Control && e.KeyCode == Keys.F) { search.Focus(); search.SelectAll(); e.SuppressKeyPress = true; }
            };
            Shown += delegate { Native.ThemeTitleBar(Handle,true,rail,ink); };
            previewDelay.Tick+=delegate { RefreshPreview(); };
            Rebuild();
        }
        string ConfigFile { get { return Path.Combine(StudioStorage.Root,"settings.ini"); } }
        /// <summary>Undo takes back settings, never what somebody wrote in the meantime.</summary>
        internal static string KeepWriting(string snapshot,string current)
        {
            var now=current.Split(new[]{"\r\n"},StringSplitOptions.None);
            var lines=snapshot.Split(new[]{"\r\n"},StringSplitOptions.None);
            for(int i=0;i<lines.Length;i++) foreach(string key in new[]{"NotesText=","TodoText="})
                if(lines[i].StartsWith(key,StringComparison.Ordinal)) lines[i]=Array.Find(now,l=>l.StartsWith(key,StringComparison.Ordinal)) ?? lines[i];
            return string.Join("\r\n",lines);
        }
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
            bool drawn=scroll.IsHandleCreated && scroll.Visible;
            if(drawn) Native.SendMessage(scroll.Handle,0x0B,IntPtr.Zero,IntPtr.Zero);   // no half-built page on screen
            building=true; rows.SuspendLayout(); scroll.SuspendLayout();
            try {
                for(int index=rows.Controls.Count-1;index>=0;index--) rows.Controls[index].Dispose();
                rows.RowStyles.Clear(); rows.RowCount=0; rowCount=0; lastSearchSection=-1;
                string query=search.Text.Trim(); heading.Text=query.Length==0 ? PageName(page) : L("Search results","Suchergebnisse");
                ShowSample(query.Length==0 && page==13);
                dockPreview=null;
                if(query.Length==0 && (page==1 || page==2 || page==5)) {
                    var dock=app.DockFor(selected==null?null:selected.Key);
                    if(dock!=null && dock.Visible) {
                        var image=dock.SettingsPreview();
                        if(image!=null) {
                            var picture=new PictureBox {SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.FromArgb(38,43,54),Image=image,AccessibleName=L("Live dock preview","Live-Dockvorschau")};
                            picture.Disposed+=delegate {if(picture.Image!=null) picture.Image.Dispose();};
                            dockPreview=picture; Add(picture,90);
                        }
                    }
                }
                for(section=0; section<pages.Length; section++) if(section==page || query.Length>0) Page(section);
                if(rowCount==0) Add(new Label {Text=L("No matching settings","Keine passenden Einstellungen"),AutoSize=true},46);
                undo.Enabled=history.Count>0;
            } finally {
                rows.ResumeLayout(true); scroll.ResumeLayout(true); building=false;
                if(drawn) { Native.SendMessage(scroll.Handle,0x0B,new IntPtr(1),IntPtr.Zero); scroll.Refresh(); }
            }
        }
        bool Matches(string name, string detail)
        {
            string q=search.Text.Trim();
            if (q.Length==0) return true;
            string keywords=PageName(section)+" "+pages[section]+" "+name+" "+detail;
            if(section==13 && (name=="Wallpaper type" || name=="Hintergrundtyp")) keywords+=" "+string.Join(" ",RainStyle.Scenes);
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
                var button = new ShortcutCard { Detail=body, Accent=item.Page==5?mint:item.Page==2?Color.FromArgb(164,196,255):Color.FromArgb(205,177,255), Cursor=Cursors.Hand, Text=item.Label+"\n"+item.Detail, TextAlign=ContentAlignment.MiddleLeft,
                    Padding=new Padding(10,4,4,4), Margin=new Padding(0,0,8,0), Font=rowFont, Dock=DockStyle.Fill };
                StyleButton(button); button.AutoSize=false; button.BackColor=card;
                button.ForeColor=mint;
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
        static void StyleButton(Button b) { b.FlatStyle=FlatStyle.Flat; b.FlatAppearance.BorderSize=0; Round(b,9);
            b.FlatAppearance.MouseOverBackColor=Color.FromArgb(62,69,86); b.BackColor=field; b.ForeColor=ink; b.AutoSize=true; }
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
            var grid = new Panel { Margin = new Padding(0,0,3,6), BackColor=bg };
            Smooth(grid); bool hot=false;
            grid.Paint += delegate(object sender, PaintEventArgs e) {
                e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                Gfx.FillRound(e.Graphics,card,grid.ClientRectangle,11);
                Outline(e.Graphics,grid.ClientRectangle,11,hot?edgeHot:edge);
            };
            EventHandler watch=delegate { bool now=grid.ClientRectangle.Contains(grid.PointToClient(Cursor.Position)); if(now!=hot){hot=now;grid.Invalidate();} };
            var label = new Label { Text=name, Font=rowFont, TextAlign=ContentAlignment.MiddleLeft, AutoEllipsis=true, BackColor=Color.Transparent };
            var description = new Label { Text=detail, TextAlign=ContentAlignment.MiddleLeft, AutoEllipsis=true, ForeColor=muted, BackColor=Color.Transparent };
            editor.AccessibleName=name;
            editor.BackColor=editor is Button || editor is ComboBox || editor is NumericUpDown?field:card;
            editor.ForeColor=ink;
            var combo=editor as ComboBox;
            if(combo!=null) StyleChoice(combo);
            var number=editor as NumericUpDown;
            if(number!=null) {
                number.BorderStyle=BorderStyle.None; number.TextAlign=HorizontalAlignment.Center;
                Round(number,8);
                if(number.Controls.Count>0)number.Controls[0].Paint+=delegate(object sender,PaintEventArgs e) {
                    var ctl=(Control)sender;
                    var g=e.Graphics;using(var f=new SolidBrush(field))g.FillRectangle(f,ctl.ClientRectangle);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    using(var pen=new Pen(mint,1.45f)){
                        int x=ctl.Width/2,y=ctl.Height/2;
                        for(int side=-1;side<=1;side+=2)
                            g.DrawLines(pen,new[]{new Point(x-3,y+3*side),new Point(x,y+6*side),new Point(x+3,y+3*side)});
                    }
                };
            }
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
                int eh=editor is Button || editor is Switch || editor is Panel ? 34 : Math.Min(h-6,Math.Max(24,editor.PreferredSize.Height));
                editor.SetBounds(x,(h-eh)/2,Math.Max(1,right-x),eh);
                if(resetButton!=null) resetButton.SetBounds(w-8-resetWidth,(h-30)/2,resetWidth,30);
            };
            grid.MouseEnter+=watch; grid.MouseLeave+=watch;
            foreach(Control c in grid.Controls){ c.MouseEnter+=watch; c.MouseLeave+=watch; }
            Add(grid,66);
        }
        bool Change(Action apply, bool rebuild, int category = -1)
        {
            if(building) return false;
            int pos=-scroll.AutoScrollPosition.Y;
            try {
                Remember(); apply(); S.SaveOrThrow();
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
            var c=new Switch {Checked=value,Text=value?L("On","Ein"):L("Off","Aus"),AutoSize=false};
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
            var c=new Choice {DropDownStyle=ComboBoxStyle.DropDownList,DropDownWidth=240,FlatStyle=FlatStyle.Flat};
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
        protected override void Dispose(bool disposing) { if(disposing && sample!=null) ShowSample(false); base.Dispose(disposing); if(disposing) { symbol.Dispose(); previewDelay.Dispose(); searchDelay.Dispose(); body.Dispose(); titleFont.Dispose(); brandFont.Dispose(); rowFont.Dispose(); } }
    }
}

