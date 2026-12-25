using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace GlassDesk
{
    internal sealed class StudioRelease
    {
        internal const string Site="https://github.com/TobiasHeri/GlassDeskStudio";
        internal const string Api="https://api.github.com/repos/TobiasHeri/GlassDeskStudio/releases/latest";
        internal string Tag, Notes, Url, Hash;
        internal bool Installer;
        internal long Size;
        internal Version Version;

        internal static StudioRelease Parse(Dictionary<string,object> json,bool installer)
        {
            string tag=json["tag_name"] as string;
            var version=Updater.ParseVersion(tag);
            if(version==null || tag!="v"+version.ToString(3) || !object.Equals(json["draft"],false) ||
                !object.Equals(json["prerelease"],false)) throw new InvalidDataException("Unexpected release");
            string name=installer?"GlassDeskStudio.msi":"GlassDeskStudio.exe";
            string url=Site+"/releases/download/"+tag+"/"+name;
            foreach(Dictionary<string,object> asset in (List<object>)json["assets"]) {
                if(!object.Equals(asset["name"],name)) continue;
                string digest=asset["digest"] as string;
                long size=Convert.ToInt64(asset["size"]);
                if(!object.Equals(asset["browser_download_url"],url) || digest==null ||
                    !System.Text.RegularExpressions.Regex.IsMatch(digest,@"\Asha256:[0-9a-f]{64}\z") ||
                    size<=0 || size>128*1024*1024) throw new InvalidDataException("Invalid GitHub release asset");
                return new StudioRelease {Tag=tag,Version=version,Installer=installer,Size=size,
                    Url=url,Hash=digest.Substring(7),Notes=(json["body"] as string ?? "").Trim()};
            }
            throw new InvalidDataException("Missing release asset");
        }
        internal void Verify(string path)
        {
            using(var input=File.OpenRead(path))
            using(var sha=SHA256.Create()) {
                if(input.Length!=Size || !string.Equals(BitConverter.ToString(sha.ComputeHash(input)).Replace("-",""),Hash,StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("SHA-256 mismatch");
            }
        }
        internal string Download(string directory)
        {
            Directory.CreateDirectory(directory);
            string path=Path.Combine(directory,"GlassDeskStudio-"+Guid.NewGuid().ToString("N")+(Installer?".msi":".exe"));
            try {
                using(var client=Http.NewDownloader())
                using(var input=client.OpenRead(Url))
                using(var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
                    if(input.CanTimeout) input.ReadTimeout=30000;
                    byte[] bytes=new byte[65536]; int read;
                    while((read=input.Read(bytes,0,bytes.Length))>0) {
                        if(file.Length+read>Size) throw new InvalidDataException("Unexpected file size");
                        file.Write(bytes,0,read);
                    }
                }
                Verify(path);
                if(!Installer && System.Reflection.AssemblyName.GetAssemblyName(path).Version!=Version)
                    throw new InvalidDataException("Unexpected EXE version");
                return path;
            } catch {
                if(File.Exists(path)) File.Delete(path);
                throw;
            }
        }
        internal static void Swap(string current,string staged,string backup)
        {
            if(File.Exists(backup)) File.Delete(backup);   // left from an earlier update of the same version
            File.Move(current,backup);
            try { File.Move(staged,current); }
            catch { File.Move(backup,current); throw; }
        }
        internal static bool Installed()
        {
            if(StudioStorage.Portable) return false;
            using(var key=Registry.CurrentUser.OpenSubKey(@"Software\GlassDesk Studio")) {
                string path=key==null?null:key.GetValue("InstallDirectory") as string;
                return !string.IsNullOrEmpty(path) && string.Equals(Path.Combine(path,"GlassDeskStudio.exe"),
                    Application.ExecutablePath,StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    internal sealed class StudioUpdates : IDisposable
    {
        readonly App app;
        readonly Timer timer=new Timer { Interval=30000 };
        Form dialog;
        Label status;
        TextBox notes;
        Button install;
        StudioRelease release;
        bool busy,disposed,downloading;
        string L(string de,string en) { return Lang.Code=="de"?de:en; }
        public StudioUpdates(App owner) {
            app=owner;
            timer.Tick+=delegate {
                timer.Interval=3600000;
                if(!app.Settings.CheckStudioUpdates || busy || dialog!=null) return;
                string stamp=Path.Combine(StudioStorage.Root,"update-check.utc");
                App.Safe("scheduled update check",delegate {
                    var age=DateTime.UtcNow-File.GetLastWriteTimeUtc(stamp);
                    if(age.TotalHours>=24 || age.TotalHours<0) Check(false);
                });
            };
            timer.Start();
        }
        public void Show() {
            if(disposed) return;
            if(dialog!=null) { dialog.Activate(); return; }
            if(downloading) return;
            dialog=new Form {Text="GlassDesk Studio · Updates",StartPosition=FormStartPosition.CenterScreen,
                ClientSize=new Size(554,366),FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,
                BackColor=Color.FromArgb(16,25,38),ForeColor=Color.WhiteSmoke,Font=new Font("Segoe UI",10)};
            status=new Label {Bounds=new Rectangle(22,18,508,48),Text=L("Suche nach Updates…","Checking for updates…")};
            notes=new TextBox {Bounds=new Rectangle(22,71,510,212),ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,
                BorderStyle=BorderStyle.None,BackColor=Color.FromArgb(32,45,61),ForeColor=Color.WhiteSmoke};
            install=new Button {Bounds=new Rectangle(302,302,230,42),Text=L("Jetzt aktualisieren","Update now"),
                BackColor=Color.FromArgb(117,235,211),ForeColor=dialog.BackColor,FlatStyle=FlatStyle.Flat,Enabled=false};
            var link=new Button {Bounds=new Rectangle(22,302,206,42),Text=L("Releases auf GitHub","GitHub releases"),FlatStyle=FlatStyle.Flat};
            link.Click+=delegate { App.Safe("release page",()=>Process.Start(StudioRelease.Site+"/releases")); };
            install.Click+=delegate { Install(); };
            dialog.Controls.AddRange(new Control[]{status,notes,install,link});
            dialog.FormClosed+=delegate { dialog=null; };
            dialog.Show();
            if(!busy) Check(true);
        }
        async void Check(bool manual)
        {
            busy=true;
            try {
                string stamp=Path.Combine(StudioStorage.Root,"update-check.utc");
                string previous=null, tag=null;
                if(!manual) App.Safe("read update timestamp",delegate {
                    if(!File.Exists(stamp) || new FileInfo(stamp).Length>512) return;
                    string[] parts=File.ReadAllLines(stamp);
                    if(parts.Length==2 && parts[0]==App.Version &&
                        System.Text.RegularExpressions.Regex.IsMatch(parts[1],"^(W/)?\"[a-fA-F0-9]+\"$")) previous=parts[1];
                });
                release=await Task.Run(()=>{
                    var data=Http.ReleaseJson(previous,out tag);
                    return data==null?null:StudioRelease.Parse(data,StudioRelease.Installed());
                });
                if(disposed) return;
                // The user may have opened the manager while an automatic request was in flight.
                if(release==null && dialog!=null)
                    release=await Task.Run(()=>StudioRelease.Parse(Http.ReleaseJson(null,out tag),StudioRelease.Installed()));
                if(disposed) return;
                App.Safe("update timestamp",()=>StudioStorage.Replace(stamp,App.Version+"\n"+
                    (release==null || release.Version<=App.VersionNumber?tag:""),false));
                if(release==null) return;
                bool newer=release.Version>App.VersionNumber;
                if(dialog!=null) {
                    status.Text="GlassDesk Studio "+App.Version+"   ·   "+(newer?release.Tag+L(" verfügbar"," available"):L("Auf dem neuesten Stand","Up to date"));
                    notes.Text=release.Notes.Replace("\r","").Replace("\n",Environment.NewLine);
                    install.Enabled=newer;
                } else if(!manual && app.Settings.CheckStudioUpdates && newer)
                    app.Notify("GlassDesk Studio "+release.Tag,L("Update verfügbar. Änderungen ansehen.","Update available. View changes."),Show);
            } catch(Exception ex) {
                Program.Log(ex);
                if(!disposed && dialog!=null) status.Text=L("Update-Suche fehlgeschlagen. Bitte später erneut versuchen.","Update check failed. Please try again later.");
            } finally { busy=false; }
        }
        async void Install()
        {
            if(busy || release==null || release.Version<=App.VersionNumber) return;
            string message=release.Installer?L("Studio schliessen und den MSI-Installer öffnen?","Close Studio and open the MSI installer?"):
                L("Programmdatei ersetzen und Studio neu starten?","Replace the executable and restart Studio?");
            if(MessageBox.Show(dialog,message+"\n"+L("Nicht signierte Testversion von GitHub.","Unsigned test build from GitHub."),release.Tag,
                MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes) return;
            downloading=busy=true; install.Enabled=false;
            status.Text=L("Download und Prüfung der Datei…","Downloading and checking the file…");
            string path=null;
            var owner=dialog;
            try {
                string current=Application.ExecutablePath;
                string directory=release.Installer?Path.Combine(StudioStorage.Root,"Updates"):Path.GetDirectoryName(current);
                path=await Task.Run(()=>release.Download(directory));
                if(disposed || dialog!=owner) return;
                app.Settings.SaveOrThrow();
                if(release.Installer) {
                    Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"msiexec.exe"),"/i \""+path+"\"") { UseShellExecute=false });
                } else {
                    string backup=current+"."+App.Version+".previous";
                    StudioRelease.Swap(current,path,backup);
                    Program.RestartStudio=true;
                }
                path=null;
                app.Exit();
            } catch(Exception ex) {
                Program.Log(ex);
                if(!disposed && dialog!=null) {
                    status.Text=L("Update fehlgeschlagen. Manuelle Downloads auf GitHub.","Update failed. Manual downloads are available on GitHub.");
                    install.Enabled=true;
                }
            } finally {
                downloading=busy=false;
                if(path!=null && File.Exists(path)) App.Safe("cancelled download",()=>File.Delete(path));
            }
        }
        public void Dispose() {
            disposed=true; timer.Dispose();
            if(dialog!=null) dialog.Close();
        }
    }
}
