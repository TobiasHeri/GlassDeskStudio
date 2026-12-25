using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GlassDesk {
    // The power page: four large buttons over the blurred menu.
    internal sealed partial class StartPanel {
        internal enum UpdateState { None, Available, Restart }
        internal sealed class PowerItem { internal string Name,Glyph; internal Color From,To; internal Action Run; internal float Heat; }
        static Task<UpdateState> probe;
        static DateTime checkedAt;
        UpdateState updates;
        List<PowerItem> power;
        Bitmap frost;
        float powerT,updateHeat; bool powerOpen; int powerSelected=-1;
        internal bool PowerOpen { get { return powerOpen; } }
        Rectangle PowerBox { get { return new Rectangle(Width-D(70),Height-D(54),D(46),D(46)); } }

        // Query only the local Windows Update Agent cache. Never initiate a scan or install.
        static UpdateState LocalUpdates() {
            dynamic info=null,session=null,searcher=null,result=null,list=null;
            try {
                info=Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.SystemInfo",true));
                if(info.RebootRequired) return UpdateState.Restart;
                session=Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.Session",true));
                searcher=session.CreateUpdateSearcher();
                searcher.Online=false;
                result=searcher.Search("IsInstalled=0 and IsHidden=0 and Type='Software'");
                list=result.Updates;
                return list.Count>0 ? UpdateState.Available : UpdateState.None;
            } catch(Exception ex) { Program.Log(ex); return UpdateState.None; }
            finally {
                foreach(object obj in new object[]{list,result,searcher,session,info})
                    if(obj!=null && Marshal.IsComObject(obj)) Marshal.ReleaseComObject(obj);
            }
        }
        void CheckUpdates() {
            if(probe==null || (probe.IsCompleted && DateTime.UtcNow>=checkedAt)) {
                checkedAt=DateTime.UtcNow.AddMinutes(2);
                probe=Task.Run(new Func<UpdateState>(LocalUpdates));
            }
            probe.ContinueWith(t=>{
                if(t.IsFaulted) { Program.Log(t.Exception); return; }
                Post(delegate { updates=t.Result; Invalidate(); });
            });
        }
        internal static string UpdateText(UpdateState state) {
            bool de=Lang.Code=="de";
            return state==UpdateState.Restart?(de?"Windows Update · Neustart nötig":"Windows Update · Restart required"):
                state==UpdateState.Available?(de?"Windows-Updates verfügbar":"Windows updates available"):null;
        }
        [DllImport("user32.dll",SetLastError=true)] static extern bool LockWorkStation();
        internal List<PowerItem> PowerOptions() {
            return new List<PowerItem> {
                new PowerItem {Name=L("Lock","Sperren"),Glyph="\uE72E",From=Color.FromArgb(112,190,255),To=Color.FromArgb(52,98,255),Run=delegate {
                    if(!LockWorkStation()) throw new System.ComponentModel.Win32Exception();
                }},
                new PowerItem {Name=L("Sleep","Energie sparen"),Glyph="\uE708",From=Color.FromArgb(196,164,255),To=Color.FromArgb(112,72,240),Run=delegate {
                    if(!Application.SetSuspendState(PowerState.Suspend,false,false))
                        throw new InvalidOperationException(L("Sleep unavailable","Energiesparmodus nicht verfügbar"));
                }},
                new PowerItem {Name=L("Restart","Neu starten"),Glyph="\uE72C",From=Color.FromArgb(255,208,96),To=Color.FromArgb(255,120,48),Run=()=>Shutdown(true)},
                new PowerItem {Name=L("Shut down","Herunterfahren"),Glyph="\uE7E8",From=Color.FromArgb(255,130,150),To=Color.FromArgb(232,30,92),Run=()=>Shutdown(false)}
            };
        }
        static void Shutdown(bool restart) {
            using(Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"shutdown.exe"),
                restart?"/r /t 0":"/s /t 0"){UseShellExecute=false,CreateNoWindow=true})) {}
        }
        void RunAndClose(Action action) {
            Close();
            try { action(); }
            catch(Exception ex) { Program.Log(ex); MessageBox.Show(ex.Message,"Glass Start"); }
        }

        void ShowPower() {
            if(powerOpen) { HidePower(); return; }
            if(power==null) power=PowerOptions();
            // the menu as it is now, as if seen through frosted glass
            if(frost!=null) frost.Dispose();
            frost=new Bitmap(Width,Height,PixelFormat.Format32bppRgb);
            using(var sharp=new Bitmap(Width,Height,PixelFormat.Format32bppRgb))
            using(var small=new Bitmap(Math.Max(2,Width/22),Math.Max(2,Height/22),PixelFormat.Format32bppRgb)) {
                using(var g=Graphics.FromImage(sharp)) { Gfx.Setup(g); g.DrawImageUnscaled(back,0,0); PaintMenu(g); }
                using(var g=Graphics.FromImage(small)) { g.InterpolationMode=InterpolationMode.HighQualityBilinear; g.DrawImage(sharp,new Rectangle(Point.Empty,small.Size)); }
                using(var g=Graphics.FromImage(frost)) using(var edge=new ImageAttributes()) {
                    Gfx.Setup(g); edge.SetWrapMode(WrapMode.TileFlipXY);
                    g.DrawImage(small,new Rectangle(Point.Empty,Size),0,0,small.Width,small.Height,GraphicsUnit.Pixel,edge);
                    using(var veil=new SolidBrush(Color.FromArgb(150,8,8,20))) g.FillRectangle(veil,ClientRectangle);
                    Gfx.Glow(g,new PointF(Width*.2f,Height*.3f),Width*.55f,Color.FromArgb(46,look.A));
                    Gfx.Glow(g,new PointF(Width*.85f,Height*.7f),Width*.55f,Color.FromArgb(46,look.B));
                }
            }
            powerOpen=true; powerSelected=-1; hover=-1; search.Visible=false; Focus();
            foreach(var item in power) item.Heat=0;
            Animate(); Invalidate();
        }
        void HidePower() {
            powerOpen=false; hover=-1; search.Visible=true; search.Focus();
            Animate(); Invalidate();
        }
        bool PowerKey(Keys key) {
            if(key==Keys.Escape || key==(Keys.Alt|Keys.P)) { HidePower(); return true; }
            if(key==Keys.Left || key==Keys.Up) powerSelected=powerSelected<0?power.Count-1:Math.Max(0,powerSelected-1);
            else if(key==Keys.Right || key==Keys.Down || key==Keys.Tab) powerSelected=Math.Min(power.Count-1,powerSelected+1);
            else if(key==Keys.Enter && powerSelected>=0) { RunAndClose(power[powerSelected].Run); return true; }
            if(powerSelected>=0) { AccessibleName=power[powerSelected].Name; AccessibilityNotifyClients(AccessibleEvents.NameChange,-1); }
            Animate(); Invalidate(); return true;
        }

        RectangleF PowerDisc(int i) {
            float cell=(Width-D(56))/4f,size=Math.Min(D(98),cell-D(20));
            return new RectangleF(D(28)+cell*i+(cell-size)/2,Height*.44f-size/2,size,size);
        }
        Rectangle UpdateCard { get { int w=Math.Min(Width-D(80),D(360)); return new Rectangle((Width-w)/2,Height-D(170),w,D(50)); } }
        Rectangle BackChip { get { return new Rectangle((Width-D(150))/2,Height-D(70),D(150),D(38)); } }
        int HitPower(Point p) {
            for(int i=0;i<power.Count;i++) { var d=PowerDisc(i); if(RectangleF.FromLTRB(d.Left-D(10),d.Top-D(10),d.Right+D(10),d.Bottom+D(46)).Contains(p)) return 3000+i; }
            if(updates!=UpdateState.None && UpdateCard.Contains(p)) return 3100;
            return BackChip.Contains(p)?3200:-1;
        }
        void PowerClick(int hit) {
            if(hit==3100) RunAndClose(()=>Process.Start("ms-settings:windowsupdate"));
            else if(hit>=3000 && hit<3000+power.Count) RunAndClose(power[hit-3000].Run);
            else HidePower();
        }

        void PaintPowerPage(Graphics g) {
            float t=Ease(powerT);
            var fade=new ColorMatrix {Matrix33=t};
            using(var look2=new ImageAttributes()) {
                look2.SetColorMatrix(fade);
                using(var fill=new TextureBrush(frost,new Rectangle(Point.Empty,Size),look2)) using(var path=Shape()) g.FillPath(fill,path);
            }
            Write(g,L("See you soon?","Bis gleich?"),greetFont,Fade(white,t),new RectangleF(0,Height*.14f,Width,D(42)),Gfx.Center);
            Write(g,L("What should your PC do?","Was soll dein PC tun?"),body,Fade(muted,t),new RectangleF(0,Height*.14f+D(42),Width,D(26)),Gfx.Center);
            for(int i=0;i<power.Count;i++) {
                var item=power[i];
                float pop=Pop((powerT*1.6f-i*.16f)); if(pop<=0) continue;
                float grow=pop*(1+.09f*item.Heat);
                var d=PowerDisc(i); var c=new PointF(d.X+d.Width/2,d.Y+d.Height/2-D(4)*item.Heat);
                float r=d.Width/2*grow; if(r<2) continue;
                int alpha=(int)(255*t);
                Gfx.Glow(g,new PointF(c.X,c.Y+D(6)),r*(1.55f+.45f*item.Heat),Color.FromArgb((int)((92+100*item.Heat)*t),item.To));
                var disc=new RectangleF(c.X-r,c.Y-r,r*2,r*2);
                using(var fill=new LinearGradientBrush(RectangleF.Inflate(disc,1,1),Color.FromArgb(alpha,item.From),Color.FromArgb(alpha,item.To),65f)) g.FillEllipse(fill,disc);
                var shine=new RectangleF(c.X-r*.78f,c.Y-r*.94f,r*1.56f,r*1.02f);
                using(var gloss=new LinearGradientBrush(RectangleF.Inflate(shine,1,1),Color.FromArgb((int)(105*t),Color.White),Color.FromArgb(0,Color.White),90f)) g.FillEllipse(gloss,shine);
                using(var ring=new Pen(Color.FromArgb((int)((110+110*item.Heat)*t),Color.White),D(1.4))) g.DrawEllipse(ring,disc);
                if(powerSelected==i) using(var ring=new Pen(Color.FromArgb(alpha,Color.White),D(2.4))) g.DrawEllipse(ring,RectangleF.Inflate(disc,D(6),D(6)));
                Write(g,item.Glyph,powerFont,Fade(Color.White,t),new RectangleF(disc.X,disc.Y+D(1),disc.Width,disc.Height),Gfx.Center);
                Write(g,item.Name,bodyBold,Fade(StartLook.Mix(muted,Color.White,.4+.6*item.Heat),t*Math.Min(1,pop)),new RectangleF(d.X-D(30),d.Bottom+D(16),d.Width+D(60),D(26)),Gfx.Center);
            }
            if(updates!=UpdateState.None) {
                var card=UpdateCard; var amber=Color.FromArgb(255,190,84);
                Card(g,card,D(18),amber,.35f+.65f*updateHeat,t);
                Write(g,"\uE895",iconsFont,Fade(amber,t),new RectangleF(card.X+D(12),card.Y,D(34),card.Height),Gfx.Center);
                Write(g,UpdateText(updates),body,Fade(white,t),new RectangleF(card.X+D(52),card.Y,card.Width-D(64),card.Height),Gfx.Left);
            }
            var chip=BackChip;
            Gfx.FillRound(g,Color.FromArgb((int)((hover==3200?52:26)*t),Color.White),chip,chip.Height/2f);
            Write(g,L("Esc  ·  Back","Esc  ·  Zurück"),small,Fade(hover==3200?white:muted,t),chip,Gfx.Center);
        }
    }
}
