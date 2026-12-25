using System;
using System.Runtime.InteropServices;

namespace GlassDesk {
    internal static partial class Sound {
        // Render endpoint loopback only. Never request the capture (microphone) endpoint.
        [ComImport,Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface AudioClient {
            void Initialize(int mode,uint flags,long duration,long period,IntPtr format,IntPtr guid);
            void GetBufferSize(out uint frames); void GetStreamLatency(out long time); void GetCurrentPadding(out uint frames);
            void IsFormatSupported(int mode,IntPtr format,out IntPtr match);
            void GetMixFormat(out IntPtr format);
            void GetDevicePeriod(out long normal,out long minimum);
            void Start(); void Stop(); void Reset(); void SetEventHandle(IntPtr handle);
            void GetService(ref Guid iid,[MarshalAs(UnmanagedType.IUnknown)] out object service);
        }
        [ComImport,Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface AudioPackets {
            void GetBuffer(out IntPtr data,out int frames,out int flags,IntPtr device,IntPtr time);
            void ReleaseBuffer(int frames);
            void GetNextPacketSize(out int count);
        }
        internal sealed class PlaybackLevels : IDisposable {
            AudioClient client;
            AudioPackets packets;
            int channels;
            float[] buffer;
            float bass,mid,slow,fast;
            double next;
            bool logged;
            internal float Volume,Bass;
            void Open(){
                var devices=(IMMDeviceEnumerator)new MMDeviceEnumeratorCo();
                IMMDevice device=null;
                IntPtr fmt=IntPtr.Zero;
                try{
                    Marshal.ThrowExceptionForHR(devices.GetDefaultAudioEndpoint(0,1,out device));
                    Guid id=typeof(AudioClient).GUID; object obj;
                    Marshal.ThrowExceptionForHR(device.Activate(ref id,23,IntPtr.Zero,out obj));
                    client=(AudioClient)obj;
                    client.GetMixFormat(out fmt);
                    int tag=Marshal.ReadInt16(fmt);
                    channels=Marshal.ReadInt16(fmt,2);
                    if((tag!=3 && !(tag==-2 && Marshal.ReadInt32(fmt,24)==3)) || Marshal.ReadInt16(fmt,14)!=32 || channels<1 || channels>32)
                        throw new NotSupportedException("Playback mix is not floating point");
                    float hz=Marshal.ReadInt32(fmt,4);
                    slow=1-(float)Math.Exp(-2*Math.PI*140/hz);
                    fast=1-(float)Math.Exp(-2*Math.PI*2400/hz);
                    client.Initialize(0,0x20000,3000000,0,fmt,IntPtr.Zero);
                    id=typeof(AudioPackets).GUID;
                    client.GetService(ref id,out obj); packets=(AudioPackets)obj;
                    client.Start();
                } finally{
                    if(fmt!=IntPtr.Zero) Marshal.FreeCoTaskMem(fmt);
                    if(device!=null) Marshal.ReleaseComObject(device);
                    Marshal.ReleaseComObject(devices);
                }
            }
            double heard;
            internal void Update(bool needed,double now){
                if(!needed){if(client!=null) Dispose();return;}
                if(now<next)return;
                next=now+.032;
                try{
                    // Silence also looks like this, but so does a switch to other speakers: ask for the current ones again.
                    if(client!=null && now-heard>10) Dispose();
                    if(client==null) { Open(); heard=now; }
                    float lo=0,center=0,hi=0;
                    for(int packet=0;packet<32;packet++){
                        int count,flags; IntPtr data;
                        packets.GetNextPacketSize(out count);
                        if(count==0)break;
                        heard=now;
                        packets.GetBuffer(out data,out count,out flags,IntPtr.Zero,IntPtr.Zero);
                        try {
                            if((flags&2)!=0)continue;
                            int size=checked(count*channels);
                            if(buffer==null || buffer.Length<size) buffer=new float[size];
                            Marshal.Copy(data,buffer,0,size);
                            for(int i=0;i<size;i+=channels){
                                float x=buffer[i];
                                bass+=slow*(x-bass); mid+=fast*(x-mid);
                                lo=Math.Max(lo,Math.Abs(bass)); center=Math.Max(center,Math.Abs(mid-bass)); hi=Math.Max(hi,Math.Abs(x-mid));
                            }
                        } finally {packets.ReleaseBuffer(count);}
                    }
                    Bass=.68f*Bass+.32f*Math.Min(1,lo*3);
                    Volume=.72f*Volume+.28f*Math.Min(1,(lo+center+hi)*1.7f);
                }catch(Exception e){
                    if(!logged){Program.Log(e); logged=true;}
                    Dispose(); next=now+30;
                }
            }
            public void Dispose(){
                if(packets!=null){ Marshal.ReleaseComObject(packets); packets=null; }
                if(client!=null){ Marshal.ReleaseComObject(client); client=null; }
                bass=mid=Bass=Volume=0; buffer=null;
            }
        }
    }
}
