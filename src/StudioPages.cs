using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace GlassDesk
{
    internal sealed partial class StudioPanel
    {
        static readonly string[] materials = { "Liquid Clear","Liquid Dark","Frosted Glass","Tinted Glass","Color Glass","OLED Black","Minimal","Custom" };
        static readonly string[] edges = { "default","bottom","top","left","right" };
        static readonly string[] modes = { "default","always","auto","smart","maximized","fullscreen","inactive" };
        void Page(int n)
        {
            switch(n) {
                case 0:
                    if (search.Text.Trim().Length == 0) QuickLinks();
                    TaskbarToggle();
                    ActionRow(L("Update manager","Update-Manager"),"GlassDesk Studio "+App.Version,L("Check for updates","Updates suchen"),delegate { if(app.Updates!=null) app.Updates.Show(); });
                    Toggle(L("Check for updates automatically","Automatische Update-Suche"),L("Daily on GitHub · install on request","Täglich auf GitHub · Installation nach Bestätigung"),S.CheckStudioUpdates,v=>S.CheckStudioUpdates=v,true);
                    Select(L("Language","Sprache"),L("Settings and regional formats","Oberfläche und regionale Formate"),S.Language,new[]{"auto","de","en"},new[]{"Windows","Deutsch","English"},v=>S.Language=v,"auto");
                    Toggle(L("Start with Windows","Bei Anmeldung starten"),L("Open Studio when you sign in","Studio beim Windows-Login öffnen"),S.StartWithWindows,v=>{if(StudioStorage.Portable) StudioLogin.Set(v);S.StartWithWindows=v;},false);
                    Toggle(L("Dock enabled","Dock aktiv"),L("Show the dock on selected displays","Dock auf ausgewählten Monitoren anzeigen"),S.DockOn,v=>S.DockOn=v,true);
                    break;
                case 1:
                    Select(L("Glass material","Glasmaterial"),L("Surface preset for all docks","Materialvorgabe für alle Docks"),S.Material,materials,materials,S.Preset,"Liquid Clear");
                    Number(L("Transparency tint","Deckkraft der Tönung"),"%",S.DockOpacity,0,100,v=>S.DockOpacity=v,45);
                    Number(L("Corner radius","Eckenradius"),"px · 96 DPI",S.DockRadius,0,40,v=>S.DockRadius=v,22);
                    Number(L("Blur","Unschärfe"),"%",S.GlassBlur,0,100,v=>S.GlassBlur=v,35);
                    Number(L("Refraction","Lichtbrechung"),"%",S.Refraction,0,150,v=>S.Refraction=v,80);
                    Number(L("Saturation","Sättigung"),"%",S.Saturation,0,200,v=>S.Saturation=v,115);
                    Number(L("Brightness","Helligkeit"),"%",S.Brightness,30,160,v=>S.Brightness=v,100);
                    Toggle(L("Glass rim","Glasrahmen"),L("Thin contour around the glass","Feine Kontur am Glasrand"),S.DockBorder,v=>S.DockBorder=v,true);
                    Number(L("Border width","Rahmenstärke"),"px · 96 DPI",S.BorderSize,1,5,v=>S.BorderSize=v,1);
                    Toggle(L("Shadow","Schatten"),L("Soft outline behind the dock","Weicher Schatten hinter dem Dock"),S.GlassShadow,v=>S.GlassShadow=v,true);
                    Toggle(L("Reflections","Reflexionen"),L("Light on icon surfaces","Licht auf den Icon-Oberflächen"),S.DockShine,v=>S.DockShine=v,false);
                    ActionRow(L("Custom tint","Eigener Farbton"),"#"+S.GlassTint,L("Choose…","Auswählen…"),delegate {
                        using(var d=new ColorDialog { Color=ColorTranslator.FromHtml("#"+S.GlassTint),FullOpen=true }) if(d.ShowDialog(this)==DialogResult.OK)
                            Change(delegate {S.Material="Custom"; S.DockRealBlur=true; S.DockLook="clear"; S.GlassTint=(d.Color.ToArgb() & 0xffffff).ToString("X6");},true);
                    });
                    break;
                case 2:
                    if (search.Text.Trim().Length == 0) TaskbarToggle();
                    Toggle(L("Running apps","Laufende Apps"),L("Group windows by executable","Fenster nach Anwendung gruppieren"),S.DockRunning,v=>S.DockRunning=v,true);
                    Toggle(L("Recently launched","Zuletzt geöffnet"),L("Keep eight launches in the dock menu","Acht über das Dock gestartete Apps im Dockmenü"),S.ShowRecent,v=>{S.ShowRecent=v;if(!v)S.Recent.Clear();},false);
                    Toggle(L("Window previews","Fenstervorschauen"),L("Show DWM thumbnails on hover","DWM-Vorschau beim Darüberfahren"),S.DockPreviews,v=>S.DockPreviews=v,true);
                    Toggle(L("Reserve dock space","Platz für Dock reservieren"),L("For the always-visible mode","Für dauerhaft sichtbare Docks"),S.DockReserve,v=>S.DockReserve=v,true);
                    Number(L("Default icon size","Standard-Icongrösse"),"px · 96 DPI",S.DockIcon,28,96,v=>S.DockIcon=v,48);
                    ActionRow(L("Hidden applications","Ausgeblendete Apps"),S.HiddenApps.Count.ToString(),L("Show all again","Alle einblenden"),()=>Change(S.HiddenApps.Clear,true));
                    ActionRow(L("Pinned apps and groups","Angeheftete Apps und Gruppen"),L("Edit the first active dock","Erstes aktives Dock bearbeiten"),L("Manage…","Verwalten…"),()=>app.MoreSettings(SettingsForm.DockPage));
                    break;
                case 3:
                    Select(L("Top bar surface","Leistenmaterial"),L("Glass, tint or solid black","Glas, Tönung oder sattes Schwarz"),S.MenuBarLook,new[]{"auto","dark","light","clear","black"},new[]{L("Match dock","Wie Dock"),L("Dark","Dunkel"),L("Light","Hell"),L("Clear","Klar"),"OLED Black"},v=>S.MenuBarLook=v,"auto");
                    Toggle(L("Top bar","Obere Leiste"),L("Reserve space above maximized windows","Reserviert Platz über maximierten Fenstern"),S.MenuBarOn,v=>S.MenuBarOn=v,true);
                    Toggle(L("Auto-hide top bar","Leiste automatisch ausblenden"),L("Reveal at the top edge","Am oberen Bildschirmrand einblenden"),S.BarAutoHide,v=>S.BarAutoHide=v,false);
                    Number(L("Bar height","Leistenhöhe"),"px · 96 DPI",S.MenuBarHeight,22,44,v=>S.MenuBarHeight=v,28);
                    Toggle(L("Background apps and arrow","Hintergrund-Apps und Pfeil"),L("Click to open · right-click for actions","Klick öffnet die App · Rechtsklick zeigt Aktionen"),MenuBar.Shows(S,"tray"),v=>MenuBar.TogglePart(S,"tray",v),true);
                    ActionRow(L("Status items","Statusanzeigen"),L("Enable and reorder items","Anzeigen aktivieren und verschieben"),L("Arrange…","Anordnen…"),BarEditor);
                    Select(L("Center display","Anzeige in der Mitte"),L("CPU, RAM, network and media","CPU, RAM, GPU, Netzwerk und Medien"),S.MenuBarIsland,new[]{"off","pill","notch"},new[]{L("Off","Aus"),"Pill","Notch"},v=>S.MenuBarIsland=v,"notch");
                    Toggle("GPU · Notch",L("Purple GPU ring","GPU-Auslastung in Violett"),S.MenuBarIslandShows.Split(',').Contains("gpu"),v=>{
                        var parts=S.MenuBarIslandShows.Split(',').Where(x=>x!="" && x!="gpu").ToList();
                        if(v)parts.Add("gpu");
                        S.MenuBarIslandShows=string.Join(",",parts);
                    },true);
                    break;
                case 4:
                    Select(L("Desktop icon style","Desktop-Icon-Stil"),L("Appearance of icons inside desktop areas","Darstellung der Icons in Desktop-Bereichen"),S.DesktopIconStyle,Array.ConvertAll(IconLook.Styles,s=>s[0]),Array.ConvertAll(IconLook.Styles,s=>s[1]),v=>S.DesktopIconStyle=v,"default");
                    ActionRow(L("Desktop icon pack","Desktop-Iconpaket"),L("PNG files named after the shortcuts","PNG-Dateien mit dem Namen der Verknüpfung"),L("Folder…","Ordner…"),delegate {
                        using (var folder=new FolderBrowserDialog()) if(folder.ShowDialog(this)==DialogResult.OK) Change(()=>S.DesktopPack=folder.SelectedPath,true);
                    });
                    if (S.DesktopPack.Length>0) ActionRow(L("Selected icon folder","Gewählter Iconordner"),S.DesktopPack,L("Reset","Zurücksetzen"),()=>Change(()=>S.DesktopPack="",true));
                    Toggle(L("Desktop areas","Desktop-Bereiche"),L("Group existing shortcuts by category","Vorhandene Verknüpfungen nach Kategorie gruppieren"),S.ShowFences,v=>S.ShowFences=v,false);
                    Toggle(L("Hide Explorer icons","Explorer-Icons ausblenden"),L("Restore original visibility when Studio exits","Ursprüngliche Sichtbarkeit beim Beenden wiederherstellen"),S.HideDesktopIcons,v=>S.HideDesktopIcons=v,false);
                    Toggle(L("Remember display layouts","Monitorlayouts merken"),L("Save desktop panel positions per setup","Positionen pro Bildschirmkonfiguration speichern"),S.PerDisplayLayouts,v=>S.PerDisplayLayouts=v,true);
                    ActionRow(L("New desktop area","Neuer Desktop-Bereich"),L("Create a named group for shortcuts","Gruppe für Verknüpfungen erstellen"),L("Create…","Erstellen…"),()=>app.NewFence());
                    ActionRow(L("Rules and icon sizes","Regeln und Icongrössen"),L("Edit folder areas, sorting and layouts","Ordnerbereiche, Sortierung und Layouts bearbeiten"),L("Organize…","Organisieren…"),()=>app.MoreSettings(3));
                    break;
                case 5: Monitors(); break;
                case 6:
                    foreach(var w in app.Windows.OfType<Widget>().ToList()) {
                        var widget=w; Toggle(app.PanelName(w),L("Desktop widget","Desktop-Widget"),app.WantsShown(w),v=>app.SetWidgetShown(widget,v),false);
                    }
                    break;
                case 7:
                    Number(L("Animation speed","Animationsgeschwindigkeit"),L("0 switches off interpolation","0 schaltet die Interpolation aus"),S.MotionSpeed,0,250,v=>S.MotionSpeed=v,100);
                    Number(L("Target frame rate","Zielbildrate"),L("Frames per second while moving","Bilder pro Sekunde bei Bewegung"),S.FrameLimit,30,144,v=>S.FrameLimit=v,120);
                    Select(L("Hover effect","Hover-Effekt"),L("Pointer interaction with icons","Icon-Verhalten unter dem Mauszeiger"),S.DockEffect,new[]{"none","grow","magnify","bounce"},new[]{L("Off","Aus"),L("Grow","Vergrössern"),L("Magnify","Lupe"),L("Bounce","Springen")},v=>S.DockEffect=v,"magnify");
                    break;
                case 8:
                    Toggle(L("Performance mode","Leistungsmodus"),L("Lower animation and sampling rates","Weniger Animationsbilder und Abtastungen"),S.LowPower,v=>S.LowPower=v,false);
                    Toggle(L("Gaming mode","Gaming-Modus"),L("Reduce effects on the active game display","Effekte auf dem aktiven Spielmonitor reduzieren"),S.DockLiteGames,v=>S.DockLiteGames=v,true);
                    Toggle(L("Live glass","Dynamisches Glas"),L("Sample the desktop behind the dock","Desktop hinter dem Dock für den Glaseffekt abtasten"),S.DockRealBlur,v=>S.DockRealBlur=v,true);
                    Toggle(L("Pause widgets in fullscreen","Widgets bei Vollbild pausieren"),L("Pause desktop widget activity","Aktivität der Desktop-Widgets reduzieren"),S.PauseFullscreen,v=>S.PauseFullscreen=v,true);
                    break;
                case 9:
                    ActionRow("Glass Start",S.StartKey?(S.StartLetter=="WinAltSpace"?L("Win + Alt + Space","Win + Alt + Leertaste"):"Ctrl + Alt + "+S.StartLetter):L("Off","Aus"),L("Customise","Anpassen"),StartOptions);
                    Toggle(L("Switch profile","Profil wechseln"),"Ctrl + Alt + P",S.ProfileHotkey,v=>S.ProfileHotkey=v,true);
                    Toggle(L("Toggle desktop panels","Desktop-Bereiche umschalten"),"Ctrl + Alt + G",S.Hotkey,v=>S.Hotkey=v,true);
                    Toggle(L("Search desktop","Desktop durchsuchen"),"Ctrl + Alt + F",S.SearchHotkey,v=>S.SearchHotkey=v,true);
                    Toggle("Spotlight",app.SpotlightKey,S.SpotlightOn,v=>S.SpotlightOn=v,false);
                    break;
                case 10:
                    var names=StudioProfiles.Names().ToArray();
                    Select(L("Active profile","Aktives Profil"),L("Includes monitors, design, widgets and pins","Enthält Monitore, Design, Widgets und Pins"),S.ProfileName,names,names,v=>app.ChangeProfile(v),"Custom");
                    ActionRow(L("Save as profile","Als Profil speichern"),L("Start with the current layout","Aktuelles Layout übernehmen"),L("Name…","Benennen…"),delegate {
                        string name=InputBox.Ask(L("Profile name","Profilname"),"",app.Theme);
                        if(name==null) return;
                        if(!StudioProfiles.Valid(name) || StudioProfiles.Names().Contains(name,StringComparer.OrdinalIgnoreCase)) { MessageBox.Show(this,L("Choose a new name with letters, digits or spaces.","Neuen Namen mit Buchstaben, Ziffern oder Leerzeichen wählen.")); return; }
                        Change(()=>app.ChangeProfile(name),true);
                    }); break;
                case 11:
                    ActionRow(L("Export layout","Layout exportieren"),L("Save a copy of the active profile","Kopie des aktiven Profils speichern"),L("Export…","Exportieren…"),delegate {
                        using(var d=new SaveFileDialog {Filter="Studio layout (*.studio)|*.studio",FileName=S.ProfileName+".studio"}) if(d.ShowDialog(this)==DialogResult.OK) { S.Save(); File.Copy(ConfigFile,d.FileName,true); }
                    });
                    ActionRow(L("Import layout","Layout importieren"),L("Undo restores your previous layout","Rückgängig stellt das vorherige Layout wieder her"),L("Import…","Importieren…"),delegate {
                        using(var d=new OpenFileDialog {Filter="Studio layout (*.studio;*.ini)|*.studio;*.ini"}) if(d.ShowDialog(this)==DialogResult.OK) {
                            var loaded=Settings.Read(d.FileName); Change(()=>app.Settings=loaded,true);
                        }
                    });
                    ActionRow(L("Start setup again","Neu einrichten"),L("Archive settings and profiles, then restart","Einstellungen und Profile sichern und neu starten"),L("Set up…","Einrichten…"),delegate {
                        var question=L("Archive all current Studio settings and profiles, then restart with the setup wizard? Your desktop files stay in place.",
                            "Alle Studio-Einstellungen und Profile sichern und mit der Starthilfe neu beginnen? Deine Desktop-Dateien bleiben erhalten.");
                        if(MessageBox.Show(this,question,Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes) {
                            Program.ResetOnExit=true;
                            app.Exit();
                        }
                    });
                    ActionRow(L("Reset settings","Einstellungen zurücksetzen"),L("Your previous layout stays in Undo","Vorheriges Layout bleibt über Rückgängig verfügbar"),L("Reset…","Zurücksetzen…"),delegate {
                        if(MessageBox.Show(this,L("Reset all settings of the active layout?","Alle Einstellungen des aktiven Layouts zurücksetzen?"),Text,MessageBoxButtons.YesNo)==DialogResult.Yes) Change(()=>app.Settings=new Settings(),true);
                    });
                    break;
                case 13: RainPage(); break;
                case 14:
                    Toggle(L("Glass Start","Glass Start"),L("Use HyperGlass on the dock Start button","HyperGlass am Startknopf im Dock verwenden"),S.StartGlass,v=>S.StartGlass=v,true);
                    Select(L("Keyboard shortcut","Tastenkürzel"),app.StartConflict?L("Already in use. Choose another key.","Bereits belegt. Andere Taste wählen."):"Glass Start",
                        S.StartKey?S.StartLetter:"off",new[]{"WinAltSpace","S","A","M","off"},new[]{L("Win + Alt + Space","Win + Alt + Leertaste"),"Ctrl + Alt + S","Ctrl + Alt + A","Ctrl + Alt + M",L("Off","Aus")},
                        v=>{ S.StartKey=v!="off"; if(S.StartKey) S.StartLetter=v; },"WinAltSpace");
                    ActionRow(L("Preview","Vorschau"),"Glass Start",L("Open","Öffnen"),()=>app.ToggleStart(null));
                    Toggle(L("Dock favourites","Dock-Favoriten"),L("Show pinned apps first","Angeheftete Apps zuerst anzeigen"),S.StartPins,v=>S.StartPins=v,true);
                    Toggle(L("File search","Dateisuche"),L("Windows index and local folders","Windows-Index und lokale Ordner"),S.StartFiles,v=>S.StartFiles=v,true);
                    Select(L("Colours","Farben"),L("Automatic takes them from your wallpaper","Automatisch nimmt sie aus deinem Wallpaper"),S.StartTheme,StartLook.Themes,
                        new[]{L("Automatic","Automatisch"),"Sakura","Aurora",L("Ocean","Ozean"),L("Sunset","Sonnenuntergang"),L("Silver","Silber")},v=>S.StartTheme=v,"auto");
                    if(Matches(L("Glass tint","Glasfarbe"),"HyperGlass")) {
                        var choose=new Button {Text="#"+S.StartColor}; StyleButton(choose);
                        choose.Click+=delegate {
                            using(var d=new ColorDialog {Color=ColorTranslator.FromHtml("#"+S.StartColor),FullOpen=true})
                                if(d.ShowDialog(this)==DialogResult.OK) Change(()=>S.StartColor=(d.Color.ToArgb()&0xffffff).ToString("X6"),true,14);
                        };
                        Row(L("Glass tint","Glasfarbe"),"HyperGlass",choose,()=>S.StartColor="0B1027");
                    }
                    Number(L("Tint opacity","Deckkraft"),"%",S.StartOpacity,10,100,v=>S.StartOpacity=v,58);
                    Number(L("Blur","Unschärfe"),"HyperGlass",S.StartBlur,0,30,v=>S.StartBlur=v,10);
                    Number(L("Corners","Rundungen"),"px",S.StartRadius,2,48,v=>S.StartRadius=v,24);
                    Number(L("Menu width","Menübreite"),"px",S.StartWidth,480,880,v=>S.StartWidth=v,640);
                    break;
                case 12:
                    using(var proc=System.Diagnostics.Process.GetCurrentProcess()) ActionRow(L("Process memory","Prozessspeicher"),(proc.WorkingSet64/1048576)+" MiB · PID "+proc.Id,L("Refresh","Aktualisieren"),Populate);
                    ActionRow(L("Logs and crash reports","Logs und Absturzberichte"),"studio.log · Crashes",L("Open folder","Ordner öffnen"),()=>System.Diagnostics.Process.Start("explorer.exe","\""+StudioStorage.Root+"\""));
                    ActionRow(L("Restore desktop","Desktop wiederherstellen"),"Ctrl + Alt + X",L("Restore","Wiederherstellen"),delegate { Remember(); app.Rescue(); Rebuild(); });
                    ActionRow(L("Licenses and photo credits","Lizenzen und Bildnachweise"),"MIT · CC0",L("Read","Lesen"),Licenses);
                    ActionRow(L("Exit Studio","Studio beenden"),"GlassDesk Studio "+App.Version,L("Exit","Beenden"),app.Exit);
                    break;
            }
        }
        void TaskbarToggle()
        {
            Toggle(L("Hide the Windows taskbar completely","Windows-Taskleiste vollständig ausblenden"),
                L("All monitors · Restored when Studio closes",
                  "Alle Monitore · Beim Beenden wieder sichtbar"),
                S.HideWindowsTaskbar, value => {
                    S.HideWindowsTaskbar = value;
                    S.DockTaskbar = "keep";
                    S.DockHideTaskbar = false;
                }, false);
        }
        void Licenses()
        {
            var text = new System.Text.StringBuilder();
            var assembly=typeof(StudioPanel).Assembly;
            foreach (string resource in new[] {"MIT","Scenes","CC0"}) {
                using(var stream=assembly.GetManifestResourceStream("GlassDesk.License."+resource))
                using(var reader=new StreamReader(stream)) text.AppendLine(reader.ReadToEnd()).AppendLine();
            }
            using(var dialog=new Form {Text=L("Licenses and photo credits","Lizenzen und Bildnachweise"),StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(640,450)})
            using(var body=new TextBox {Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill,Text=text.ToString().Replace("\r\n","\n").Replace("\n",Environment.NewLine)}) {
                dialog.Controls.Add(body); body.Select(0,0); dialog.ShowDialog(this);
            }
        }

        void DisplayPicker()
        {
            if(selected==null) return;
            string title=L("Display","Bildschirm");
            if(Matches(title,"Monitor")) {
                var c=new Choice {DropDownStyle=ComboBoxStyle.DropDownList,DropDownWidth=450};
                foreach(var t in targets) c.Items.Add(t.Name+" · "+t.Bounds.Width+" × "+t.Bounds.Height);
                c.SelectedIndex=targets.IndexOf(selected);
                c.SelectionChangeCommitted+=delegate { selected=targets[c.SelectedIndex]; Populate(); };
                Row(title,selected.Bounds.Width+" × "+selected.Bounds.Height+" · "+Math.Round(selected.Scale*100)+" %",c,null);
            }
        }
        void SetSharedPins(MonitorOptions target,bool enabled)
        {
            if(target.SharedPins==enabled) return;
            if(!enabled && !target.PinsInitialized && target.Pins.Count==0) {
                target.Pins.AddRange(S.DockItems);
                target.PinsInitialized=true;
            }
            target.SharedPins=enabled;
        }
        void Monitors()
        {
            if(selected==null) return;
            DisplayPicker();
            var m=S.Display(selected.Key);
            Toggle(L("Dock on this display","Dock auf diesem Monitor"),selected.Name,m.Enabled,v=>m.Enabled=v,true,MonitorCopy(t=>t.Enabled=m.Enabled));
            Select(L("Screen edge","Bildschirmkante"),L("Position on this display","Position auf diesem Monitor"),m.Edge,edges,new[]{L("Default","Standard"),L("Bottom","Unten"),L("Top","Oben"),L("Left","Links"),L("Right","Rechts")},v=>m.Edge=v,"default",MonitorCopy(t=>t.Edge=m.Edge));
            Select(L("Alignment","Ausrichtung"),L("Along the selected edge","Entlang der gewählten Kante"),m.Align,new[]{"start","center","end"},new[]{L("Start","Anfang"),L("Center","Mitte"),L("End","Ende")},v=>m.Align=v,"center",MonitorCopy(t=>t.Align=m.Align));
            Select(L("Visibility","Sichtbarkeit"),L("Dock visibility on this display","Dock-Sichtbarkeit auf diesem Monitor"),m.Visibility,modes,new[]{L("Default","Standard"),L("Always visible","Immer sichtbar"),L("Edge only","Nur am Rand"),L("Window overlap","Bei Überlappung"),L("Maximized","Bei Maximierung"),L("Fullscreen","Bei Vollbild"),L("Inactive","Bei Inaktivität")},v=>m.Visibility=v,"default",MonitorCopy(t=>t.Visibility=m.Visibility));
            Number(L("Icon size override","Eigene Icongrösse"),L("0 uses the dock default","0 übernimmt den Dock-Standard"),m.Icon,0,96,v=>m.Icon=v,0,MonitorCopy(t=>t.Icon=m.Icon));
            Number(L("Edge distance","Randabstand"),"px · 96 DPI",m.Offset,0,100,v=>m.Offset=v,8,MonitorCopy(t=>t.Offset=m.Offset));
            Toggle(L("Only local windows","Nur lokale Fenster"),L("Group windows on this monitor","Fenster dieses Monitors gruppieren"),m.LocalWindows,v=>m.LocalWindows=v,false,MonitorCopy(t=>t.LocalWindows=m.LocalWindows));
            Toggle(L("Shared pinned apps","Gemeinsame angeheftete Apps"),L("Use the same pins across monitors","Angeheftete Apps auf Monitoren teilen"),m.SharedPins,v=>SetSharedPins(m,v),true,MonitorCopy(t=>SetSharedPins(t,m.SharedPins)));
            Toggle(L("Top bar on this display","Obere Leiste auf diesem Monitor"),L("Applies when top bar is enabled","Wirkt bei aktivierter oberer Leiste"),m.TopBar,v=>m.TopBar=v,true,MonitorCopy(t=>t.TopBar=m.TopBar));
            if (search.Text.Trim().Length==0) {
                ActionRow(L("Advanced monitor options","Weitere Monitoroptionen"),L("Spacing, tint, delays and top bar","Abstände, Tönung, Verzögerungen und Leiste"),
                    advancedMonitor ? L("Collapse","Einklappen") : L("Expand","Aufklappen"),delegate {
                        int position = -scroll.AutoScrollPosition.Y;
                        advancedMonitor = !advancedMonitor; Populate(); scroll.AutoScrollPosition = new Point(0,position);
                    });
                if (!advancedMonitor) return;
            }
            Number(L("Tint override","Eigene Deckkraft"),L("−1 uses the material default","−1 übernimmt den Materialwert"),m.Opacity,-1,100,v=>m.Opacity=v,-1,MonitorCopy(t=>t.Opacity=m.Opacity));
            Number(L("Icon spacing","Icon-Abstand"),L("Percent of icon size","Prozent der Icongrösse"),m.Gap,0,100,v=>m.Gap=v,18,MonitorCopy(t=>t.Gap=m.Gap));
            Number(L("Dock length","Dock-Länge"),L("0 fits the content","0 passt die Länge an den Inhalt an"),m.Length,0,8192,v=>m.Length=v,0,MonitorCopy(t=>t.Length=m.Length));
            Number(L("Minimum dock height","Minimale Dock-Dicke"),L("Across the edge, in logical pixels","Quer zur Kante, in logischen Pixeln"),m.Thickness,0,256,v=>m.Thickness=v,0,MonitorCopy(t=>t.Thickness=m.Thickness));
            Number(L("Inner padding","Innenabstand"),L("Percent of icon size","Prozent der Icongrösse"),m.Padding,0,100,v=>m.Padding=v,16,MonitorCopy(t=>t.Padding=m.Padding));
            Toggle(L("Full edge length","Gesamte Kantenlänge"),L("Extend the glass to both ends","Glas bis an beide Enden ausdehnen"),m.FullLength,v=>m.FullLength=v,false,MonitorCopy(t=>t.FullLength=m.FullLength));
            Number(L("Local top bar height","Lokale Leistenhöhe"),L("0 uses the default, 22–44 logical pixels","0 übernimmt den Standard, 22–44 logische Pixel"),m.BarHeight,0,44,v=>m.BarHeight=v,0,MonitorCopy(t=>t.BarHeight=m.BarHeight));
            Select(L("Local top bar visibility","Lokale Leistensichtbarkeit"),selected.Name,m.BarVisibility,new[]{"default","always","auto"},new[]{L("Default","Standard"),L("Always visible","Immer sichtbar"),L("Auto-hide","Automatisch ausblenden")},v=>m.BarVisibility=v,"default",MonitorCopy(t=>t.BarVisibility=m.BarVisibility));
            Select(L("Local bar material","Lokales Leistenmaterial"),selected.Name,m.BarSurface,new[]{"default","auto","light","dark","clear","black"},new[]{L("Default","Standard"),L("Match dock","Wie Dock"),L("Light","Hell"),L("Dark","Dunkel"),L("Clear","Klar"),"OLED Black"},v=>m.BarSurface=v,"default",MonitorCopy(t=>t.BarSurface=m.BarSurface));
            Number(L("Reveal delay","Einblendverzögerung"),"ms",m.Reveal,0,3000,v=>m.Reveal=v,220,MonitorCopy(t=>t.Reveal=m.Reveal));
            Number(L("Hide delay","Ausblendverzögerung"),"ms",m.Conceal,0,5000,v=>m.Conceal=v,450,MonitorCopy(t=>t.Conceal=m.Conceal));
        }
        void BarEditor()
        {
            using(var d=new Form {Text=L("Status items · right to left","Statusanzeigen · von rechts nach links"),StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(385,400),Font=body})
            using(var list=new CheckedListBox {Bounds=new Rectangle(12,12,270,330),CheckOnClick=true}) {
                var order=MenuBar.Order(S.BarOrder);
                foreach(var key in order) list.Items.Add(key,MenuBar.Shows(S,key));
                foreach(int step in new[]{-1,1}) {
                    int delta=step; var move=new Button {Text=step<0?"↑":"↓",Bounds=new Rectangle(300,step<0?12:55,60,35)};
                    move.Click+=delegate { int i=list.SelectedIndex,j=i+delta;if(i<0||j<0||j>=list.Items.Count)return;
                        object text=list.Items[i];bool on=list.GetItemChecked(i); list.Items.RemoveAt(i);list.Items.Insert(j,text);list.SetItemChecked(j,on);list.SelectedIndex=j;};
                    d.Controls.Add(move);
                }
                var ok=new Button {Text="OK",Bounds=new Rectangle(270,354,90,32),DialogResult=DialogResult.OK};d.Controls.Add(ok);d.Controls.Add(list);
                if(d.ShowDialog(this)==DialogResult.OK) Change(delegate {
                    var values=new List<string>(S.MenuBarShows.Split(','));
                    foreach(string item in order) {values.RemoveAll(x=>x==item || x=="-"+item);}
                    for(int i=0;i<list.Items.Count;i++) values.Add((list.GetItemChecked(i)?"":"-")+list.Items[i]);
                    S.MenuBarShows=string.Join(",",values.ToArray());S.BarOrder=string.Join(",",list.Items.Cast<string>().ToArray());
                },true);
            }
        }
    }
}

