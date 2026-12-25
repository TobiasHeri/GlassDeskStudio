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
            rainRow.Height=id==null?0:Math.Min(182,Math.Max(100,ClientSize.Height/4));
            rainPanel.Visible=id!=null;
            if(id!=null) {
                if(sample==null) sample=new RainController();
                App.Safe("rain preview",()=>sample.Apply(S,rainPanel.Handle,id));
            }
        }

        Action RainCopy(RainStyle from,R option)
        {
            if(S.Rain.Mode!=0) return null;
            if(option==R.Fps) return AllDisplays(id=>S.Rain.For(id).SetRate(from[R.Scene],from[R.Fps]));
            return AllDisplays(id=>S.Rain.For(id)[option]=from[option]);
        }
        void RainSlider(RainStyle style,R option,string title,string unit)
        {
            if(!Matches(title,unit)) return;
            var panel=new Panel { Height=38 };
            var amount=new Label { Dock=DockStyle.Right, Width=46, TextAlign=ContentAlignment.MiddleRight,ForeColor=mint };
            var bar=new Slider { Minimum=RainStyle.Min(option),Maximum=RainStyle.Max(option),Value=style[option],
                AccessibleName=title,TickStyle=TickStyle.None,AutoSize=false,Dock=DockStyle.Fill,BackColor=card };
            amount.Text=bar.Value.ToString();
            panel.Controls.Add(bar); panel.Controls.Add(amount);
            bool local=option==R.Fps && S.Rain.Mode!=0;
            string monitor=selected.Key;
            int scene=style[R.Scene];
            Action<int> set=value=>{
                if(local)S.Rain.OverrideRate(monitor,scene,value);
                style[option]=value;
            };
            Action commit=delegate {
                if(style[option]!=bar.Value) Change(()=>set(bar.Value),false,13);
            };
            bar.MouseCaptureChanged+=delegate { if(!bar.Capture) { commit(); } };
            bar.ValueChanged+=delegate { amount.Text=bar.Value.ToString(); if(!bar.Sliding) commit(); };
            if(local) Row(title,unit,panel,()=>S.Rain.OverrideRate(monitor,scene,0),
                AllDisplays(key=>S.Rain.OverrideRate(key,scene,bar.Value)));
            else Row(title,unit,panel,()=>style[option]=new RainStyle()[option],RainCopy(style,option));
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

        readonly Random variations=new Random();
        void Variation(RainStyle style,int scene){
            if(scene<6) {
                var colours=new[]{new[]{0xff4055,0x922040},new[]{0x44dfec,0x164697},new[]{0xc599ff,0x8427bc},new[]{0xf9ab61,0x992e35}};
                var pair=colours[variations.Next(colours.Length)];
                if(scene==1){style.Palette[0]=pair[0];style.Palette[1]=pair[1];}
                else {style.Palette[1]=pair[0];style.Palette[2]=pair[1];}
            }
            var choices=new[]{R.Trail,R.Speed,R.Brightness,R.Mountain,R.Seed,R.Vortex,R.Radius,R.Wind};
            style[choices[scene]]=scene==2?variations.Next(80,116):scene==1?variations.Next(8,34):variations.Next(32,84);
        }
        void SceneOptions(RainStyle s,int scene){
            Action<R,string,string> slider=(k,en,de)=>RainSlider(s,k,L(en,de),"%");
            Action<R,string,string> flag=(k,en,de)=>Toggle(L(en,de),RainStyle.Scenes[scene],s[k]!=0,
                v=>s[k]=v?1:0,new RainStyle()[k]!=0,RainCopy(s,k));
            if(scene<6){
                if(scene!=5 || s[R.ColorMode]<2) RainColor(s,1,L("Primary colour","Primärfarbe"));
                if(scene!=5 || s[R.ColorMode]==1) RainColor(s,2,L("Secondary colour","Sekundärfarbe"));
                RainColor(s,0,L("Background","Hintergrund"));
            }
            switch(scene){
                case 3:
                    slider(R.Mountain,"Mountain height","Berghöhe"); slider(R.Camera,"Camera height","Kamerahöhe");
                    slider(R.Grid,"Grid density","Gitterdichte"); slider(R.Fog,"Horizon haze","Nebel");
                    slider(R.Glow,"Glow","Leuchten"); break;
                case 4:
                    slider(R.Grid,"Trace density","Leiterbahndichte"); slider(R.Pulse,"Signal count","Datenimpulse");
                    slider(R.Glow,"Glow","Leuchten"); flag(R.SystemLoad,"React to CPU and RAM","Auf CPU und RAM reagieren");
                    ActionRow(L("Board layout","Platinenstruktur"),"Living Circuit Board",L("Generate","Neu erzeugen"),
                        ()=>Change(()=>s[R.Seed]=(s[R.Seed]+variations.Next(1,101))%101,false,13)); break;
                case 5:
                    Select(L("Colour mode","Farbmodus"),"Liquid Fluid",s[R.ColorMode].ToString(),new[]{"0","1","2","3"},
                        German?new[]{"Einfarbig","Zweifarbig","Mehrfarbig","Zufällig"}:new[]{"Mono","Two colours","Spectrum","Random"},
                        v=>s[R.ColorMode]=int.Parse(v),"1",RainCopy(s,R.ColorMode));
                    slider(R.Vortex,"Vortex strength","Wirbelstärke"); slider(R.Drag,"Viscosity","Viskosität"); slider(R.Dye,"Ink intensity","Farbintensität");
                    flag(R.AutoFlow,"Automatic flow","Automatische Strömung"); break;
                case 6:
                    slider(R.Radius,"Earth size","Erdgrösse"); slider(R.East,"Horizontal position","Position horizontal");
                    slider(R.North,"Vertical position","Position vertikal"); slider(R.Distance,"Camera distance","Kameradistanz");
                    slider(R.Clouds,"Clouds","Wolken"); slider(R.Atmosphere,"Atmosphere","Atmosphäre"); slider(R.Stars,"Stars","Sterne");
                    Select(L("Lighting","Beleuchtung"),"Realistic Earth",s[R.RealTime].ToString(),new[]{"0","1"},
                        German?new[]{"Filmisch","Echtzeit"}:new[]{"Cinematic","Real time"},v=>s[R.RealTime]=int.Parse(v),"0",RainCopy(s,R.RealTime));
                    if(s[R.RealTime]==0) slider(R.Sun,"Sun position","Sonnenposition"); break;
                case 7:
                    if(S.Rain.Mode!=2)Select(L("Landscape","Landschaft"),"Sakura Train",s.Landscape.ToString(),new[]{"0","1","2","3"},
                        German?new[]{"Original","Wassermühle","Fuji","Torii"}:new[]{"Original","Watermill","Fuji","Torii"},
                        v=>s.Landscape=int.Parse(v),"0",S.Rain.Mode==0?AllDisplays(id=>S.Rain.For(id).Landscape=s.Landscape):null);
                    Select(L("Time of day","Tageszeit"),"Sakura Train",s[R.Day].ToString(),new[]{"0","1","2","3"},
                        German?new[]{"Tag","Sonnenuntergang","Nacht","Automatisch"}:new[]{"Day","Sunset","Night","Automatic"},
                        v=>s[R.Day]=int.Parse(v),"0",RainCopy(s,R.Day));
                    slider(R.Wind,"Wind","Wind"); slider(R.Petals,"Petals","Blütenblätter"); slider(R.Train,"Train frequency","Zughäufigkeit"); break;
            }
            if(scene==6) Toggle(L("Mouse interaction","Mausinteraktion"),L("Drag the Earth with the left mouse button","Erde mit gedrückter linker Maustaste drehen"),s[R.Mouse]!=0,
                v=>s[R.Mouse]=v?1:0,false,RainCopy(s,R.Mouse));
            else if(scene!=4)flag(R.Mouse,"Mouse interaction","Mausinteraktion");
            if(scene<=5)Toggle(L("React to music","Auf Musik reagieren"),L("Local playback only · no recording","Nur lokale Wiedergabe · keine Speicherung"),s[R.Audio]!=0,
                v=>s[R.Audio]=v?1:0,false,RainCopy(s,R.Audio));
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
            int scene=style[R.Scene];
            Select(L("Wallpaper type","Hintergrundtyp"),L("Choose a scene","Szene auswählen"),RainStyle.Scenes[scene],
                RainStyle.Scenes,RainStyle.Scenes,v=>style[R.Scene]=Array.IndexOf(RainStyle.Scenes,v),RainStyle.Scenes[0],RainCopy(style,R.Scene));
            Toggle(L("On this monitor","Auf diesem Monitor"),selected.Name,!r.Off.Contains(id),v=>{if(v)r.Off.Remove(id);else r.Off.Add(id);},true,
                AllDisplays(key=>{if(r.Off.Contains(id))r.Off.Add(key);else r.Off.Remove(key);}));
            Select(L("Layout","Anordnung"),L("Mirrored and span use a shared style","Synchron und Panorama teilen sich einen Stil"),r.Mode.ToString(),new[]{"0","1","2"},
                German?new[]{"Individuell","Synchron","Panorama"}:new[]{"Individual","Synchronized","Span"},v=>r.ChangeMode(id,int.Parse(v)),"0");


            if(full) SectionLabel(L("Styles & profiles","Stile und Profile"));
            ActionRow(L("New variation","Neue Variante"),RainStyle.Scenes[scene],L("Randomize","Zufällig"),()=>Change(()=>Variation(style,scene),true,13));
            var names=(scene==0?RainStyle.Names:new string[0]).Concat(r.Profiles.Keys.OrderBy(x=>x)).ToArray();
            Func<string,RainStyle> get=name=>r.Profiles.ContainsKey(name)?r.Profiles[name]:RainStyle.Preset(Array.IndexOf(RainStyle.Names,name));
            string encoded=style.Encode();
            string current=names.FirstOrDefault(n=>get(n)[R.Scene]==scene && get(n).Encode()==encoded);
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
            if(full) SectionLabel(scene>=3?RainStyle.Scenes[scene]:L("Colour & light","Farbe und Licht"));
            if(scene!=0) {
                if(scene>=3) SceneOptions(style,scene);
                else if(scene==2) {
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
            if(full) SectionLabel(L("Effects","Effekte"));
            Select("Rainy Window",L("Raindrops on the wallpaper","Regentropfen auf dem Hintergrund"),style[R.Wet].ToString(),new[]{"0","1"},
                German?new[]{"Aus","Ein"}:new[]{"Off","On"},v=>style[R.Wet]=int.Parse(v),"0",RainCopy(style,R.Wet));
            if(style[R.Wet]!=0 || !full) {
                RainSlider(style,R.Drops,L("Rain intensity","Regenintensität"),"%");
                RainSlider(style,R.DropSize,L("Drop size","Tropfengrösse"),"%");
                RainSlider(style,R.Fall,L("Rain speed","Regengeschwindigkeit"),"%");
                RainSlider(style,R.Blur,L("Window blur","Scheibenunschärfe"),"%");
                RainSlider(style,R.Bend,L("Light bending","Lichtbrechung im Regen"),"%");
                Toggle(L("Lightning","Gewitter"),L("Slow, subtle flashes","Langsame, dezente Lichtblitze"),style[R.Thunder]==1,
                    v=>style[R.Thunder]=v?1:0,false,RainCopy(style,R.Thunder));
            }
            if(full) SectionLabel(L("Performance","Leistung"));
            Select(L("Render quality","Renderqualität"),L("Auto adapts to frame times","Auto passt sich der Bilddauer an"),style[R.Quality].ToString(),
                new[]{"0","1","2","3"},German?new[]{"Eco","Ausgewogen","Ultra","Auto"}:new[]{"Eco","Balanced","Ultra","Auto"},
                v=>style[R.Quality]=int.Parse(v),"1",RainCopy(style,R.Quality));
            RainSlider(r.Mode==0?style:RainStyle.Decode(r.ForRender(id).Encode()),R.Fps,L("FPS limit","FPS-Limit"),RainStyle.Scenes[scene]+L(" · frames per second"," · Bilder pro Sekunde"));
            Toggle(L("Adaptive FPS","Adaptive Bildrate"),L("Lower FPS when idle or under load","Bei Inaktivität oder hoher Last reduzieren"),style[R.Adaptive]!=0,v=>style[R.Adaptive]=v?1:0,false,RainCopy(style,R.Adaptive));
            Toggle(L("Pause when covered","Bei Verdeckung pausieren"),L("Pause when covered, limit to 15 FPS from 80% coverage","Ab 80 % Verdeckung höchstens 15 FPS, bei voller Verdeckung pausieren"),style[R.Covered]!=0,v=>style[R.Covered]=v?1:0,true,RainCopy(style,R.Covered));
            Toggle(L("Energy saver","Energiesparmodus"),L("Reduced detail, up to 12 FPS","Weniger Details, maximal 12 FPS"),style[R.Eco]==1,v=>style[R.Eco]=v?1:0,false,RainCopy(style,R.Eco));
            Select(L("Pause when gaming","Spielpause"),L("Fullscreen apps and games","Vollbildanwendungen und Spiele"),style[R.Pause].ToString(),new[]{"0","1","2"},
                German?new[]{"Nie","Dieser Monitor","Alle Monitore"}:new[]{"Never","This monitor","All monitors"},v=>style[R.Pause]=int.Parse(v),"1",RainCopy(style,R.Pause));
            Toggle(L("Pause when maximized","Bei maximierten Fenstern pausieren"),L("If the work area is covered","Wenn die Arbeitsfläche verdeckt ist"),
                style[R.MaxPause]!=0,v=>style[R.MaxPause]=v?1:0,false,RainCopy(style,R.MaxPause));
            Toggle(L("OLED care","OLED-Schonmodus"),L("Lower brightness and subtle pixel shift","Helligkeit begrenzen und Pixel leicht versetzen"),
                style[R.Oled]!=0,v=>style[R.Oled]=v?1:0,false,RainCopy(style,R.Oled));
            Toggle(L("Dim when idle","Bei Inaktivität dimmen"),L("After 3 minutes","Nach 3 Minuten"),
                style[R.Dim]!=0,v=>style[R.Dim]=v?1:0,false,RainCopy(style,R.Dim));
            ActionRow(L("Reset style","Stil zurücksetzen"),RainStyle.Scenes[scene],L("Reset","Zurücksetzen"),()=>Change(()=>{ var reset=new RainStyle(); reset[R.Scene]=scene; r.Displays[r.Key(id)]=reset; },true,13));
        }
    }
}
