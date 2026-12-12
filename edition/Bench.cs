using System;
using System.Drawing;
using System.Diagnostics;
using GlassDesk;
class Bench {
    static void Main() {
        using (var background = new Bitmap(840, 120))
        using (var g = Graphics.FromImage(background))
        using (var glass = new LiquidSurface()) {
            for (int pass=0; pass<4; pass++) {
                GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                int before=GC.CollectionCount(0);
                var sw=Stopwatch.StartNew();
                for(int i=0;i<160;i++){
                    g.Clear(Color.FromArgb(30,i,80));
                    glass.Update(background,20,800,80,22,0.5f);
                }
                sw.Stop();
                Console.WriteLine("160 updates, ms={0}, gen0={1}, sample={2}", sw.ElapsedMilliseconds,GC.CollectionCount(0)-before,glass.Image.GetPixel(200,20).ToArgb());
            }
        }
    }
}
