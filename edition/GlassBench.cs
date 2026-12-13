using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;
using System.IO;
using System.Security.Cryptography;

internal class GlassBench {
    static void Main(){
        using(var a=new Bitmap(3512,120))
        using(var b=new Bitmap(a.Width,a.Height)){
            using(var g=Graphics.FromImage(a)) using(var h=Graphics.FromImage(b)){
                h.Clear(Color.Navy);
                for(int x=0;x<a.Width;x+=12){
                    using(var brush=new SolidBrush(Color.FromArgb(x%251,x%117,x%193))){
                        g.FillRectangle(brush,x,0,12,a.Height); h.FillRectangle(brush,x,22,12,54);
                    }
                }
            }
            using(var glass=new GlassDesk.LiquidSurface()){
                glass.Update(a,36,3440,48,22,.56f);
                long map=0;
                foreach(var f in glass.GetType().GetFields(BindingFlags.NonPublic|BindingFlags.Instance))
                    if(f.Name.StartsWith("map"))map+=Buffer.ByteLength((Array)f.GetValue(glass));
                for(int trial=0;trial<5;trial++){
                    var watch=Stopwatch.StartNew();
                    for(int i=0;i<200;i++)
                        if(!glass.Update(i%2==0?b:a,36,3440,48,22,.56f))throw new Exception("Expected animated input");
                    Console.WriteLine("{0:F3} ms/frame, map {1} bytes",watch.Elapsed.TotalMilliseconds/200,map);
                }
                using(var stream=new MemoryStream()){
                    glass.Image.Save(stream,ImageFormat.Png);
                    using(var hash=SHA256.Create()) Console.WriteLine(BitConverter.ToString(hash.ComputeHash(stream.ToArray())));
                }
            }
        }
    }
}
