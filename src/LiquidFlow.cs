using System;
using System.Drawing;
using R=GlassDesk.RainOption;
namespace GlassDesk {
    internal sealed partial class RainRenderer {
        delegate void GenerateBuffer(int count,out int handle);
        delegate void AttachBuffer(int target,int attachment,int textureTarget,int texture,int level);
        delegate int StatusBuffer(int target);
        delegate void DeleteBuffer(int count,ref int handle);
        int framebuffer,flowW,flowH,front=5;
        double flowLast;
        Point lastMouse;
        Effect flow;
        Attach bindBuffer;
        AttachBuffer attachBuffer;
        void ReleaseFlow(){
            if(framebuffer!=0) { Proc<DeleteBuffer>("DeleteFramebuffers")(1,ref framebuffer); framebuffer=0; }
            if(flow!=null) { Proc<One>("DeleteProgram")(flow.Id); flow=null; }
            Texture(5,1,1,IntPtr.Zero); Texture(6,1,1,IntPtr.Zero);
            glBindTexture(3553,0); flowW=flowH=0;
        }
        void FlowPass(int stage) {
            int back=11-front;
            attachBuffer(36160,36064,3553,TextureName(back),0);
            glBindTexture(3553,front);
            vector(flow.Position,stage,0,0,0);
            Quad(); front=back;
        }
        void Fluid(RainStyle s,Size world,Rectangle area,int q,double seconds,Point mouse,int w,int h){
            if(flow==null){
                flow=new Effect(Header+Source("flow"));
                bindBuffer=Proc<Attach>("BindFramebuffer");
                attachBuffer=Proc<AttachBuffer>("FramebufferTexture2D");
                Proc<GenerateBuffer>("GenFramebuffers")(1,out framebuffer);
                if(framebuffer==0) throw new NotSupportedException("No floating point framebuffer");
            }
            int rows=q==0?160:q==1?288:576;
            int columns=Math.Min(1536,Math.Max(80,(int)(rows*(double)world.Width/world.Height)));
            bindBuffer(36160,framebuffer);
            try {
                glViewport(0,0,columns,rows);
                bool init=seconds<flowLast || flowW!=columns || flowH!=rows;
                if(init) {
                    for(int i=5;i<=6;i++) {
                        Texture(i,1,1,IntPtr.Zero);
                        glTexImage2D(3553,0,0x881A,columns,rows,0,6408,5126,IntPtr.Zero);
                        attachBuffer(36160,36064,3553,TextureName(i),0);
                        if(Proc<StatusBuffer>("CheckFramebufferStatus")(36160)!=36053) throw new NotSupportedException("RGBA16F");
                        glClearColor(0,0,0,0); glClear(16384);
                    }
                    flowW=columns; flowH=rows;
                }
                float dt=(float)(init?1.0/30:Math.Min(.1,Math.Max(0,seconds-flowLast)))*s[R.Speed]/20f;
                flowLast=seconds;
                use(flow.Id);
                vector(flow.View,1f/columns,1f/rows,dt,(float)motion.Motion);
                vector(flow.A,s[R.Vortex]*.01f,s[R.Drag]*.01f,s[R.AutoFlow],init?1:0);
                vector(flow.B,s[R.Audio]>0?Bass:0,columns/(float)rows,0,0);
                float impulse=s[R.Mouse]==0 || init?0: System.Windows.Forms.Control.MouseButtons!=System.Windows.Forms.MouseButtons.None?1:mouse!=lastMouse?.64f:0;
                lastMouse=mouse;
                vector(flow.Pointer,(mouse.X+area.X)/(float)world.Width,1-(mouse.Y+area.Y)/(float)world.Height,impulse,0);
                FlowPass(0); FlowPass(1); FlowPass(2);
                int passes=q==0?4:q==1?8:14;
                for(int i=0;i<passes;i++) FlowPass(3);
                FlowPass(4);
            } finally { bindBuffer(36160,0); glViewport(0,0,w,h); }
            glBindTexture(3553,front);
        }
    }
}