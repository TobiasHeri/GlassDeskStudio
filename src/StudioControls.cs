using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace GlassDesk {
    internal sealed partial class StudioPanel {
        static readonly Color field=Color.FromArgb(43,55,74);
        readonly Font symbol=new Font("Segoe MDL2 Assets",11);
        static readonly string[] marks={"\uE80F","\uE790","\uECAA","\uE9F9","\uE7F8","\uE7F4","\uECA5","\uE768","\uE9D9","\uE765","\uE77B","\uE713","\uE9D9","\uEB9F","\uE8A5"};
        static void Round(Control control,int radius) {
            control.SizeChanged+=delegate {
                int w=control.Width,h=control.Height;
                int d=Math.Min(radius*2,Math.Min(w,h));
                if(d<2)return;
                using(var path=new GraphicsPath()) {
                    path.AddArc(0,0,d,d,180,90); path.AddArc(w-d,0,d,d,270,90);
                    path.AddArc(w-d,h-d,d,d,0,90); path.AddArc(0,h-d,d,d,90,90);
                    path.CloseFigure();
                    control.Region=new Region(path);
                }
            };
        }
        // Keep WinForms toggle semantics, keyboard access and accessibility state.
        sealed class Switch:CheckBox {
            public Switch(){ SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true); Cursor=Cursors.Hand; }
            protected override void OnPaint(PaintEventArgs e){
                var g=e.Graphics;using(var fill=new SolidBrush(card))g.FillRectangle(fill,ClientRectangle);g.SmoothingMode=SmoothingMode.AntiAlias;
                int x=Width-50,y=(Height-24)/2;
                Gfx.FillRound(g,Checked?mint:Color.FromArgb(73,87,107),new Rectangle(x,y,48,24),12);
                using(var brush=new SolidBrush(Checked?rail:ink))g.FillEllipse(brush,x+(Checked?27:3),y+3,18,18);
                TextRenderer.DrawText(g,Text,Font,new Rectangle(0,0,x-7,Height),Checked?mint:muted,TextFormatFlags.Right|TextFormatFlags.VerticalCenter);
                if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle,ink,card);
            }
        }
        sealed class Choice:ComboBox {
            void Surface(Graphics g){
                if(Width<32 || Height<10)return;
                g.SmoothingMode=SmoothingMode.AntiAlias;
                using(var fill=new SolidBrush(card))g.FillRectangle(fill,ClientRectangle);
                Gfx.FillRound(g,Focused?Color.FromArgb(38,77,81):field,ClientRectangle,10);
                using(var pen=new Pen(mint,1.6f)){
                    int x=Width-17,y=Height/2;
                    g.DrawLines(pen,new[]{new Point(x-4,y-2),new Point(x,y+2),new Point(x+4,y-2)});
                }
                TextRenderer.DrawText(g,Text,Font,new Rectangle(8,0,Width-36,Height),ink,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
            }
            protected override void WndProc(ref Message msg){
                base.WndProc(ref msg);
                if(msg.Msg==15 && IsHandleCreated){using(var g=CreateGraphics())Surface(g);}
                if((msg.Msg==0x317 || msg.Msg==0x318) && msg.WParam!=IntPtr.Zero)
                    using(var g=Graphics.FromHdc(msg.WParam))Surface(g);
            }
        }
        sealed class ShortcutCard:Button {
            internal Font Detail;
            internal Color Accent;
            bool hover;
            protected override void OnMouseEnter(EventArgs e){ base.OnMouseEnter(e); hover=true; Invalidate(); }
            protected override void OnMouseLeave(EventArgs e){ base.OnMouseLeave(e); hover=false; Invalidate(); }
            protected override void OnPaint(PaintEventArgs e) {
                var g=e.Graphics;using(var bgFill=new SolidBrush(bg))g.FillRectangle(bgFill,ClientRectangle);g.SmoothingMode=SmoothingMode.AntiAlias;
                Gfx.FillRound(g,hover||Focused?field:card,ClientRectangle,14);
                string[] lines=Text.Split('\n');
                var flags=TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis;
                TextRenderer.DrawText(g,lines[0],Font,new Rectangle(13,Height/2-24,Width-36,23),Accent,flags);
                if(lines.Length>1) TextRenderer.DrawText(g,lines[1],Detail,new Rectangle(13,Height/2+1,Width-24,23),muted,flags);
                TextRenderer.DrawText(g,"↗",Font,new Rectangle(Width-29,Height/2-24,23,23),Accent,flags);
            }
        }
        sealed class Slider:TrackBar {
            // Keep hit testing and the painted thumb on the same scale.
            internal bool Sliding {get; private set;}
            void MoveThumb(IntPtr packed) {
                int x=unchecked((short)packed.ToInt64());
                double fraction=Math.Max(0,Math.Min(1,(x-9.0)/Math.Max(1,Width-18)));
                Value=Minimum+(int)Math.Round(fraction*(Maximum-Minimum));
                Invalidate();
            }
            protected override void OnMouseCaptureChanged(EventArgs e) {
                if(!Capture) Sliding=false;
                base.OnMouseCaptureChanged(e);
            }
            protected override void OnValueChanged(EventArgs e) {
                base.OnValueChanged(e); Invalidate();
            }
            protected override void WndProc(ref Message msg) {
                if(msg.Msg==0x201 || msg.Msg==0x203) {
                    Focus(); Capture=true; Sliding=Capture; MoveThumb(msg.LParam); return;
                }
                if(Sliding && (msg.Msg==0x200 || msg.Msg==0x202)) {
                    MoveThumb(msg.LParam);
                    if(msg.Msg==0x202) Capture=false;
                    return;
                }
                base.WndProc(ref msg);
                if(!IsHandleCreated || Width<24 || (msg.Msg!=15 && msg.Msg!=0x317 && msg.Msg!=0x318))return;
                if(msg.Msg!=15 && msg.WParam==IntPtr.Zero)return;
                using(var g=msg.Msg==15?CreateGraphics():Graphics.FromHdc(msg.WParam)){
                    using(var fill=new SolidBrush(card))g.FillRectangle(fill,ClientRectangle);g.SmoothingMode=SmoothingMode.AntiAlias;
                    int y=Height/2,run=Width-18;
                    float x=9+run*(Value-Minimum)/(float)Math.Max(1,Maximum-Minimum);
                    Gfx.FillRound(g,field,new Rectangle(6,y-3,Width-12,6),3);
                    Gfx.FillRound(g,mint,new RectangleF(6,y-3,x-3,6),3);
                    using(var brush=new SolidBrush(Focused?ink:mint))g.FillEllipse(brush,x-7,y-7,14,14);
                }
            }
        }
        static void StyleChoice(ComboBox c) {
            bool gallery=c.Items.Contains("Cyber Terrain");
            c.FlatStyle=FlatStyle.Flat;
            c.DrawMode=DrawMode.OwnerDrawFixed; c.ItemHeight=gallery?38:27;
            if(gallery)c.DropDownWidth=310;
            var images=gallery?new Bitmap[RainStyle.Scenes.Length]:null;
            if(gallery)c.Disposed+=delegate {foreach(var img in images) if(img!=null)img.Dispose();};
            c.DrawItem+=delegate(object sender,DrawItemEventArgs e){
                if(e.Index<0 || e.Index>=c.Items.Count)return;
                bool selected=(e.State&DrawItemState.Selected)!=0;
                bool edit=(e.State&DrawItemState.ComboBoxEdit)!=0;
                var r=Rectangle.Inflate(e.Bounds,-6,0);
                using(var brush=new SolidBrush(selected?Color.FromArgb(38,77,81):field))e.Graphics.FillRectangle(brush,e.Bounds);
                if(gallery && !edit){
                    if(images[e.Index]==null){
                        using(var stream=typeof(StudioPanel).Assembly.GetManifestResourceStream("GlassDesk.thumb"+e.Index+".jpg"))
                            if(stream!=null)using(var img=Image.FromStream(stream))images[e.Index]=new Bitmap(img,56,32);
                    }
                    if(images[e.Index]!=null)e.Graphics.DrawImageUnscaled(images[e.Index],r.Left,r.Top+3);
                    r.X+=66; r.Width-=66;
                }
                TextRenderer.DrawText(e.Graphics,c.Items[e.Index].ToString(),c.Font,r,selected?mint:ink,
                    TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
            };
            c.Cursor=Cursors.Hand;
        }
    }
}
