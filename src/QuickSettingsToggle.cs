using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GlassDesk
{
    internal static class QuickSettings
    {
        // INPUT's union must be large enough for MOUSEINPUT on both x86 and x64.
        [StructLayout(LayoutKind.Sequential)]
        internal struct Input {
            internal uint type;
            internal Payload data;
        }
        [StructLayout(LayoutKind.Explicit)]
        internal struct Payload {
            [FieldOffset(0)] internal ushort key;
            [FieldOffset(4)] internal uint flags;
            [FieldOffset(0)] internal Mouse size;
        }
        [StructLayout(LayoutKind.Sequential)]
        internal struct Mouse { internal int x,y; internal uint data,flags,time; internal UIntPtr extra; }
        [DllImport("user32",SetLastError=true)]
        static extern uint SendInput(uint count,Input[] input,int size);
        [DllImport("user32")] static extern short GetAsyncKeyState(int key);

        static Input Key(Keys key,bool up) {
            return new Input { type=1,data=new Payload { key=(ushort)key,flags=(key==Keys.LWin?1u:0u)|(up?2u:0u) } };
        }
        internal static Input[] Shortcut(Keys action=Keys.A) {
            return new[]{Key(Keys.LWin,false),Key(action,false),Key(action,true),Key(Keys.LWin,true)};
        }
        internal static void Toggle() { Send(Keys.A); }
        internal static void TaskView() { Send(Keys.Tab); }
        internal static void Notifications() { Send(Keys.N); }
        static void Send(Keys action) {
            foreach(var key in new[]{Keys.ControlKey,Keys.Menu,Keys.ShiftKey,Keys.LWin,Keys.RWin,action})
                if(GetAsyncKeyState((int)key)<0) return;
            var sequence=Shortcut(action);
            int size=Marshal.SizeOf(typeof(Input));
            uint sent=SendInput(4,sequence,size);
            if(sent==4) return;
            var failure=new Win32Exception(Marshal.GetLastWin32Error(),"Windows shortcut Win+"+action);
            if(sent==2) SendInput(2,new[]{sequence[2],sequence[3]},size);
            else if(sent>0) SendInput(1,new[]{sequence[3]},size);
            Program.Log(failure);
        }
    }
}
