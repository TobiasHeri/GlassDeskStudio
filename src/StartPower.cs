using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GlassDesk {
    internal sealed partial class StartPanel {
        internal enum UpdateState { None, Available, Restart }
        static Task<UpdateState> probe;
        static DateTime checkedAt;
        UpdateState updates;
        ContextMenuStrip powerMenu;
        Rectangle PowerBox { get { return new Rectangle(Width-D(67),Height-D(45),D(44),D(40)); } }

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
        void PaintPower(Graphics g) {
            var box=PowerBox;
            if(hover==2001) Gfx.FillRound(g,Color.FromArgb(55,accent),box,D(12));
            Label(g,"\uE7E8",iconsFont,hover==2001?accent:white,box,true);
            if(updates!=UpdateState.None)
                using(var dot=new SolidBrush(Color.FromArgb(255,184,72))) g.FillEllipse(dot,box.Right-D(12),box.Top+D(4),D(8),D(8));
        }
        [DllImport("user32.dll",SetLastError=true)] static extern bool LockWorkStation();
        internal ContextMenuStrip PowerOptions(UpdateState state) {
            var menu=new ContextMenuStrip { ShowImageMargin=false, BackColor=Color.FromArgb(26,32,46),
                ForeColor=Color.White, Renderer=new PowerRenderer(), Font=body };
            Action<string,Action> add=(name,action)=>{
                var item=menu.Items.Add(name);
                item.Padding=new Padding(D(14),D(8),D(14),D(8));
                item.Click+=delegate {
                    menu.Dispose(); Close();
                    try { action(); }
                    catch(Exception ex) { Program.Log(ex); MessageBox.Show(ex.Message,"Glass Start"); }
                };
            };
            if(state!=UpdateState.None) {
                add(state==UpdateState.Restart?L("Windows Update · Restart required","Windows Update · Neustart nötig"):
                    L("Windows updates available","Windows-Updates verfügbar"),()=>Process.Start("ms-settings:windowsupdate"));
                menu.Items.Add(new ToolStripSeparator());
            }
            add(L("Lock","Sperren"),delegate {
                if(!LockWorkStation()) throw new System.ComponentModel.Win32Exception();
            });
            add(L("Sleep","Energie sparen"),delegate {
                if(!Application.SetSuspendState(PowerState.Suspend,false,false))
                    throw new InvalidOperationException(L("Sleep unavailable","Energiesparmodus nicht verfügbar"));
            });
            add(L("Shut down","Herunterfahren"),()=>Shutdown(false));
            add(L("Restart","Neu starten"),()=>Shutdown(true));
            return menu;
        }
        static void Shutdown(bool restart) {
            using(Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"shutdown.exe"),
                restart?"/r /t 0":"/s /t 0"){UseShellExecute=false,CreateNoWindow=true})) {}
        }
        sealed class PowerRenderer:ToolStripSystemRenderer {
            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e) {
                using(var fill=new SolidBrush(e.Item.Selected?Color.FromArgb(55,79,100):e.ToolStrip.BackColor))
                    e.Graphics.FillRectangle(fill,new Rectangle(Point.Empty,e.Item.Size));
            }
        }
        internal ContextMenuStrip ActivePower { get { return powerMenu; } }
        void ShowPower() {
            if(powerMenu!=null) return;
            var menu=powerMenu=PowerOptions(updates);
            menu.Closed+=delegate {
                powerMenu=null;
                Post(delegate { menu.Dispose(); if(!ContainsFocus) Close(); });
            };
            menu.Show(this,new Point(PowerBox.Right,PowerBox.Top),ToolStripDropDownDirection.AboveLeft);
        }
    }
}
