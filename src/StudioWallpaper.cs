using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using R=GlassDesk.RainOption;

namespace GlassDesk
{
    internal sealed partial class StudioPanel
    {
        readonly Panel rainPanel=new Panel { Dock=DockStyle.Fill, BackColor=Color.Black, Visible=false, Margin=new Padding(0,0,16,10), AccessibleName="GlassWallpaper" };
        readonly RowStyle rainRow=new RowStyle(SizeType.Absolute,0);
        RainController sample;
        string sampleId;

        void ShowSample(bool show)
        {
            string id=show && selected!=null?selected.Key:null;
            if(sample!=null && sampleId!=id) {
                var old=sample; sample=null;
                System.Threading.ThreadPool.QueueUserWorkItem(delegate { App.Safe("close rain preview",old.Dispose); });
            }
            sampleId=id;
            rainRow.Height=id==null?0:S.Rain.For(id)[R.Scene]==1?196:128;
            rainPanel.Visible=id!=null;
            if(id!=null) {
                if(sample==null) sample=new RainController();
                App.Safe("rain preview",()=>sample.Apply(S,rainPanel.Handle,id));
            }
        }

        Action RainCopy(RainStyle from,R option)
        {
            if(S.Rain.Mode!=0) return null;
            return AllDisplays(id=>S.Rain.For(id)[option]=from[option]);
        }
        void RainSlider(RainStyle style,R option,string title,string unit)
        {
            if(!Matches(title,unit)) return;
            var panel=new Panel { Height=38 };
            var amount=new Label { Dock=DockStyle.Right, Width=46, TextAlign=ContentAlignment.MiddleRight,ForeColor=mint };
            var bar=new TrackBar { Minimum=RainStyle.Min(option),Maximum=RainStyle.Max(option),Value=style[option],
                AccessibleName=title,TickStyle=TickStyle.None,AutoSize=false,Dock=DockStyle.Fill,BackColor=card };
            amount.Text=bar.Value.ToString();
            panel.Controls.Add(bar); panel.Controls.Add(amount);
            bool dragging=false;
            bar.MouseDown+=delegate { dragging=true; };
            Action commit=delegate {
                if(style[option]!=bar.Value) Change(()=>style[option]=bar.Value,false,13);
            };
            bar.MouseCaptureChanged+=delegate { if(!bar.Capture) { dragging=false; commit(); } };
            bar.ValueChanged+=delegate { amount.Text=bar.Value.ToString(); if(!dragging) commit(); };
            Row(title,unit,panel,()=>style[option]=new RainStyle()[option],RainCopy(style,option));
        }

        static int DefaultColor(RainStyle style,int slot) {
            var defaults=new RainStyle(); defaults[R.Scene]=style[R.Scene]; return defaults.Palette[slot];
        }

        void RainColor(RainStyle style,int slot,string name)
        {
            if(!Matches(name,"RGB")) return;
            var button=new Button { Text="#"+style.Palette[slot].ToString("X6") };
            StyleButton(button);
            button.Paint+=delegate(object sender,PaintEventArgs e) {
                using(var brush=new SolidBrush(Color.FromArgb(style.Palette[slot]|unchecked((int)0xff000000))))
                    e.Graphics.FillEllipse(brush,10,button.Height/2-7,14,14);
            };
            button.Click+=delegate {
                using(var d=new ColorDialog {FullOpen=true,Color=ColorTranslator.FromHtml(button.Text)})
                    if(d.ShowDialog(this)==DialogResult.OK) {
                        Change(()=>style.Palette[slot]=d.Color.ToArgb()&0xffffff,false,13);
                        button.Text="#"+style.Palette[slot].ToString("X6");
                    }
            };
            Row(name,style[R.Scene]==0 && slot==1 && style[R.Tint]==1?L("Dock tint overrides this colour","Dock-Farbe hat Vorrang"):"RGB",button,()=>style.Palette[slot]=DefaultColor(style,slot),
                S.Rain.Mode==0?AllDisplays(key=>S.Rain.For(key).SceneColours(style[R.Scene])[slot]=style.Palette[slot]):null);
        }

        void RainPage()
        {
            if(selected==null) return;
            var r=S.Rain;
            string id=selected.Key;
            var style=r.For(id);
            bool full=search.Text.Trim().Length==0;
            Toggle(L("Enable GlassWallpaper","GlassWallpaper aktivieren"),L("Turn off Lively first. Preview stays available.","Zuerst Lively beenden. Vorschau bleibt verfügbar."),r.Enabled,v=>r.Enabled=v,false);
            DisplayPicker();
            Toggle(L("On this monitor","Auf diesem Monitor"),selected.Name,!r.Off.Contains(id),v=>{if(v)r.Off.Remove(id);else r.Off.Add(id);},true,
                AllDisplays(key=>{if(r.Off.Contains(id))r.Off.Add(key);else r.Off.Remove(key);}));
            Select(L("Layout","Anordnung"),L("Mirrored and span use a shared style","Synchron und Panorama teilen sich einen Stil"),r.Mode.ToString(),new[]{"0","1","2"},
                German?new[]{"Individuell","Synchron","Panorama"}:new[]{"Individual","Synchronized","Span"},v=>r.Mode=int.Parse(v),"0");

            int scene=style[R.Scene];
            Select(L("Wallpaper type","Hintergrundtyp"),string.Join(" · ",RainStyle.Scenes),RainStyle.Scenes[scene],
                RainStyle.Scenes,RainStyle.Scenes,v=>style[R.Scene]=Array.IndexOf(RainStyle.Scenes,v),RainStyle.Scenes[0],RainCopy(style,R.Scene));
            var names=(scene==0?RainStyle.Names:new string[0]).Concat(r.Profiles.Keys.OrderBy(x=>x)).ToArray();
            Func<string,RainStyle> get=name=>r.Profiles.ContainsKey(name)?r.Profiles[name]:RainStyle.Preset(Array.IndexOf(RainStyle.Names,name));
            string encoded=style.Encode();
            string current=names.FirstOrDefault(n=>get(n).Encode()==encoded);
            string custom=L("Modified","Angepasst");
            var options=new[]{custom}.Concat(names).ToArray();
            if(names.Length>0) Select(L("Wallpaper profile","Wallpaper-Profil"),RainStyle.Scenes[scene],current??custom,options,options,v=>{
                if(v!=custom) r.Displays[r.Key(id)]=RainStyle.Decode(get(v).Encode());
            },scene==0?RainStyle.Names[0]:custom);
            ActionRow(L("Save wallpaper profile","Wallpaper-Profil speichern"),L("Includes motion and performance","Mit Bewegung und Leistung"),L("Save as…","Speichern als…"),delegate {
                var name=InputBox.Ask(L("Profile name","Profilname"),"",app.Theme);
                if(string.IsNullOrWhiteSpace(name)) return;
                name=name.Trim();
                if(name.Length>40 || options.Concat(RainStyle.Names).Concat(RainStyle.Scenes).Contains(name,StringComparer.OrdinalIgnoreCase) || r.Profiles.Count>=64) {
                    MessageBox.Show(this,L("Choose a unique name (40 characters, up to 64 profiles).","Eindeutiger Name mit maximal 40 Zeichen, bis zu 64 Profile.")); return;
                }
                Change(()=>r.Profiles[name]=RainStyle.Decode(style.Encode()),true,13);
            });
            if(r.Profiles.Count>0) {
                string prompt=L("Choose profile…","Profil auswählen…");
                var saved=new[]{prompt}.Concat(r.Profiles.Keys.OrderBy(x=>x)).ToArray();
                Select(L("Delete saved profile","Profil löschen"),L("Your current style is kept","Aktueller Stil bleibt erhalten"),prompt,saved,saved,v=>{
                    if(v!=prompt && MessageBox.Show(this,v+" – "+L("Delete?","Löschen?"),"GlassWallpaper",MessageBoxButtons.YesNo)==DialogResult.Yes)
                        r.Profiles.Remove(v);
                },prompt);
            }
            if(full) SectionLabel(L("Colour & light","Farbe und Licht"));
            if(scene!=0) {
                if(scene==2) {
                    RainColor(style,0,L("Space","Weltraum"));
                    RainColor(style,1,L("Accretion disk","Akkretionsscheibe"));
                    RainColor(style,2,L("Photon ring","Lichtring"));
                } else {
                RainColor(style,0,L("Sky","Himmel"));
                RainColor(style,1,L("Cloud shadows","Wolkenschatten"));
                RainColor(style,2,L("Sunlight","Sonnenlicht"));
                }
                RainSlider(style,R.Speed,L("Speed","Geschwindigkeit"),L("20 = normal","20 = normal"));
                RainSlider(style,R.Brightness,L("Brightness","Helligkeit"),"%");
                Select(L("Render quality","Renderqualität"),L("Internal resolution","Interne Auflösung"),style[R.Quality].ToString(),
                    new[]{"0","1","2"},German?new[]{"Sparsam","Ausgewogen","Hoch"}:new[]{"Low","Balanced","High"},
                    v=>style[R.Quality]=int.Parse(v),"1",RainCopy(style,R.Quality));
            } else {
            RainColor(style,0,L("Background","Hintergrund"));
            RainColor(style,1,L("Primary colour","Primärfarbe"));
            RainColor(style,2,L("Secondary colour","Sekundärfarbe"));
            Toggle(L("Match GlassDock","GlassDock-Farbe übernehmen"),L("Use the dock tint as primary colour","Dock-Farbton als Primärfarbe"),style[R.Tint]==1,v=>style[R.Tint]=v?1:0,false,RainCopy(style,R.Tint));
            Select(L("Gradient","Farbverlauf"),"Matrix Rain",style[R.Gradient].ToString(),new[]{"0","1","2"},
                German?new[]{"Einfarbig","Zweifarbig","Regenbogen"}:new[]{"Solid","Two colours","Rainbow"},v=>style[R.Gradient]=int.Parse(v),"1",RainCopy(style,R.Gradient));
            RainSlider(style,R.Opacity,L("Rain opacity","Deckkraft der Zeichen"),"%");
            RainSlider(style,R.Brightness,L("Brightness","Helligkeit"),"%");
            RainSlider(style,R.Glow,L("Glow","Leuchten"),"%");
            if(full) SectionLabel(L("Characters & motion","Zeichen und Bewegung"));
            Select(L("Character set","Zeichensatz"),"Matrix Rain",style[R.Alphabet].ToString(),new[]{"0","1","2","3","4"},
                German?new[]{"Katakana + 0–9","Ziffern","Binär","Lateinisch","Symbole"}:new[]{"Katakana + 0–9","Digits","Binary","Latin","Symbols"},v=>style[R.Alphabet]=int.Parse(v),"0",RainCopy(style,R.Alphabet));
            RainSlider(style,R.Speed,L("Speed","Geschwindigkeit"),L("Rows per second","Zeilen pro Sekunde"));
            RainSlider(style,R.Size,L("Character size","Zeichengrösse"),"px");
            RainSlider(style,R.Density,L("Density","Dichte"),"%");
            RainSlider(style,R.Gap,L("Column gap","Spaltenabstand"),"px");
            RainSlider(style,R.Trail,L("Trail length","Spurlänge"),L("Characters","Zeichen"));
            RainSlider(style,R.Mutation,L("Character changes","Zeichenwechsel"),L("Per second","Pro Sekunde"));
            Toggle(L("Mouse interaction","Mausinteraktion"),L("Push characters aside","Zeichen zur Seite schieben"),style[R.Mouse]==1,v=>style[R.Mouse]=v?1:0,false,RainCopy(style,R.Mouse));
            Toggle(L("Depth","Tiefe"),L("Second layer of rain","Zweite Regenebene"),style[R.Depth]==1,v=>style[R.Depth]=v?1:0,false,RainCopy(style,R.Depth));
            }
            if(full) SectionLabel(L("Performance","Leistung"));
            RainSlider(style,R.Fps,L("FPS limit","FPS-Limit"),L("Frames per second","Bilder pro Sekunde"));
            Toggle(L("Energy saver","Energiesparmodus"),L("Reduced detail, up to 12 FPS","Weniger Details, maximal 12 FPS"),style[R.Eco]==1,v=>style[R.Eco]=v?1:0,false,RainCopy(style,R.Eco));
            Select(L("Pause when gaming","Spielpause"),L("Fullscreen apps and games","Vollbildanwendungen und Spiele"),style[R.Pause].ToString(),new[]{"0","1","2"},
                German?new[]{"Nie","Dieser Monitor","Alle Monitore"}:new[]{"Never","This monitor","All monitors"},v=>style[R.Pause]=int.Parse(v),"1",RainCopy(style,R.Pause));
            ActionRow(L("Reset style","Stil zurücksetzen"),RainStyle.Scenes[scene],L("Reset","Zurücksetzen"),()=>Change(()=>{ var reset=new RainStyle(); reset[R.Scene]=scene; r.Displays[r.Key(id)]=reset; },true,13));
        }
    }
}
