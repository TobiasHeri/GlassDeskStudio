// Gives memory back that was only needed for a moment (loading pictures, compiling shaders, an open window).
// Nothing in here changes what is drawn: whatever is let go is either garbage or made again from the same source.
using System;
using System.Runtime;
using System.Runtime.InteropServices;

namespace GlassDesk
{
    internal static class Memory
    {
        [StructLayout(LayoutKind.Sequential)] struct Optimize { public uint Version, Flags; }
        [DllImport("kernel32.dll")] static extern bool HeapSetInformation(IntPtr heap, int kind, ref Optimize data, UIntPtr size);

        /// <summary>After something big has finished. Takes a few milliseconds.</summary>
        internal static void Release()
        {
            GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            if (!Native.IsWindows) return;
            // Windows keeps freed blocks of every heap in reserve; ask for them back (Windows 8.1 and later)
            var ask = new Optimize { Version = 1 };
            try { HeapSetInformation(IntPtr.Zero, 3 /*HeapOptimizeResources*/, ref ask, new UIntPtr((uint)Marshal.SizeOf(ask))); }
            catch (EntryPointNotFoundException) { }
            Native.TrimMemory();
        }

        /// <summary>.NET lets rubbish pile up to the size of the processor's cache (often 16 MB and more) before it
        /// tidies up on its own. The program itself needs about 3 MB.</summary>
        internal static void Tidy() { if (GC.GetTotalMemory(false) > 7 * 1024 * 1024) GC.Collect(); }
    }
}
