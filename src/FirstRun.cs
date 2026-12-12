using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace GlassDesk
{
    internal sealed class FirstRun : Form
    {
        readonly List<string> shortcuts=DockItem.TaskbarPins();
        readonly List<MonitorTarget> monitors=MonitorTarget.Inventory();
        readonly ComboBox language=new ComboBox(), glass=new ComboBox();
        readonly CheckedListBox apps=new CheckedListBox(), displays=new CheckedListBox();
        readonly CheckBox hide=new CheckBox(), login=new CheckBox(), rain=new CheckBox(), updates=new CheckBox(), running=new CheckBox();
        readonly Label title=new Label(), hint=new Label(), caption=new Label(), material=new Label();
        readonly Button next=new Button(), back=new Button();
        readonly Panel[] pages={new Panel(),new Panel(),new Panel()};
        readonly Color mint=Color.FromArgb(117,235,211), card=Color.FromArgb(32,45,61);
        int step;
        public static bool Needed(string file) { return !File.Exists(file) && !File.Exists(file+".bak"); }
        string L(string de,string en) { return language.SelectedIndex==0?de:en; }
        void Put(Control parent,Control c,int x,int y,int w,int h) {
            c.SetBounds(x,y,w,h); c.ForeColor=ForeColor;
            c.BackColor=c is Panel || c is Label || c is CheckBox?BackColor:card;
            parent.Controls.Add(c);
        }
        public FirstRun() {
            Text="GlassDesk Studio"; Font=new Font("Segoe UI",10);
            BackColor=Color.FromArgb(16,25,38); ForeColor=Color.WhiteSmoke;
            FormBorderStyle=FormBorderStyle.FixedDialog; StartPosition=FormStartPosition.CenterScreen;
            AutoScaleMode=AutoScaleMode.Dpi; AutoScaleDimensions=new SizeF(96,96);
            MaximizeBox=false; MinimizeBox=false; ClientSize=new Size(586,492);
            var brand=new Label { Text="G L A S S D E S K    /    S T U D I O" };
            Put(this,brand,32,24,470,24); brand.ForeColor=mint;
            Put(this,title,30,58,532,46); title.Font=new Font("Segoe UI",19,FontStyle.Bold);
            Put(this,hint,33,110,522,54); hint.ForeColor=Color.LightSteelBlue;
            foreach(var page in pages) Put(this,page,32,167,522,245);
            foreach(var box in new[]{language,glass}) {
                box.DropDownStyle=ComboBoxStyle.DropDownList; box.FlatStyle=FlatStyle.Flat;
            }
            Put(pages[0],caption,0,6,230,28); Put(pages[0],language,240,3,275,30);
            Put(pages[0],material,0,54,230,28); Put(pages[0],glass,240,51,275,30);
            language.Items.AddRange(new[]{"Deutsch","English"});
            language.SelectedIndex=System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="de"?0:1;
            glass.Items.AddRange(new[]{"Liquid Clear","Liquid Dark","Frosted Glass","Tinted Glass","Color Glass","OLED Black","Minimal"});
            glass.SelectedIndex=0;
            Put(pages[0],rain,0,107,520,32);
            Put(pages[0],login,0,151,520,32); login.Visible=!StudioStorage.Portable;
            Put(pages[0],updates,0,195,520,32); updates.Checked=true;
            foreach(var list in new[]{apps,displays}) {
                list.CheckOnClick=true; list.BorderStyle=BorderStyle.None; list.IntegralHeight=false;
            }
            Put(pages[1],apps,0,0,520,190);
            foreach(string path in shortcuts) apps.Items.Add(Path.GetFileNameWithoutExtension(path),true);
            Put(pages[1],running,0,203,520,32); running.Checked=true;
            Put(pages[2],displays,0,0,520,160);
            foreach(var t in monitors) displays.Items.Add(t.Name+" · "+t.Bounds.Width+" × "+t.Bounds.Height,true);
            Put(pages[2],hide,0,176,520,50);
            Put(this,back,32,427,152,42); Put(this,next,354,427,200,42);
            next.FlatStyle=back.FlatStyle=FlatStyle.Flat; back.FlatAppearance.BorderSize=next.FlatAppearance.BorderSize=0;
            next.BackColor=mint; next.ForeColor=BackColor;
            language.SelectedIndexChanged+=delegate { Render(); };
            back.Click+=delegate { if(step==0) Close(); else { step--; Render(); } };
            next.Click+=delegate { if(step<2) { step++; Render(); } else Complete(); };
            AcceptButton=next;
            Render();
        }
        void Render() {
            for(int i=0;i<3;i++) pages[i].Visible=step==i;
            title.Text=(step+1)+" / 3    "+new[]{L("Dein Studio","Your studio"),L("Apps im Dock","Dock apps"),L("Deine Bildschirme","Your displays")}[step];
            hint.Text=step==0?L("Wähle Sprache und Design. Alles lässt sich später ändern.","Choose your language and style. You can change these later."):
                step==1?(shortcuts.Count==0?L("Keine Taskleisten-Verknüpfungen gefunden. Ziehe Apps später direkt ins Dock.","No taskbar shortcuts found. Drag apps onto the dock later."):
                    L("Nur erkannte Windows-Taskleisten-Verknüpfungen. Einige Store-Apps können fehlen.","Only detected Windows taskbar shortcuts. Some Store apps may be missing.")):
                L("Wähle die Monitore für das Dock. Strg + Alt + X stellt die Windows-Taskleiste wieder her.","Choose displays for the dock. Ctrl + Alt + X restores the Windows taskbar.");
            caption.Text=L("Sprache","Language"); material.Text=L("Glasdesign","Glass style");
            rain.Text=L("Matrix-Hintergrund aktivieren (Lively vorher beenden)","Enable Matrix wallpaper (close Lively first)");
            login.Text=L("Mit Windows starten","Start with Windows");
            updates.Text=L("Automatisch auf GitHub nach Updates suchen","Automatically check GitHub for updates");
            running.Text=L("Auch laufende Apps anzeigen","Also show running apps");
            hide.Text=L("Windows-Taskleiste auf allen Monitoren ausblenden","Hide the Windows taskbar on all displays");
            back.Text=step==0?L("Abbrechen","Cancel"):L("Zurück","Back");
            next.Text=step==2?L("Studio starten","Start Studio"):L("Weiter","Next");
        }
        internal static void SetPins(Settings s,IEnumerable<string> links) {
            s.DockItems.Clear();
            var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(string path in links) if(seen.Add(path)) s.DockItems.Add(DockItem.App(path).Save());
            s.PinsInitialized=true; s.DockPinsImported=true;
        }
        void Complete() {
            if(displays.CheckedIndices.Count==0) {
                MessageBox.Show(this,L("Wähle mindestens einen Bildschirm.","Select at least one display.")); return;
            }
            try {
                var s=new Settings { Language=L("de","en"),StartWithWindows=login.Checked && !StudioStorage.Portable,
                    CheckStudioUpdates=updates.Checked, DockRunning=running.Checked, HideWindowsTaskbar=hide.Checked };
                s.Preset(glass.Text); s.Rain.Enabled=rain.Checked;
                var selected=new List<string>();
                foreach(int i in apps.CheckedIndices) selected.Add(shortcuts[i]);
                SetPins(s,selected);
                for(int i=0;i<monitors.Count;i++) s.Display(monitors[i].Key).Enabled=displays.GetItemChecked(i);
                if(Needed(Settings.FilePath)) s.Save();
                DialogResult=DialogResult.OK;
            } catch(Exception ex) { Program.Log(ex); MessageBox.Show(this,ex.Message,Text); }
        }
    }
}
