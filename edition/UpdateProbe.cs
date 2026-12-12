using System;
using System.IO;
using GlassDesk;

// Explicit network smoke test. Never launches downloaded programs or installs a package.
internal static class UpdateProbe
{
    static int Main()
    {
        var folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"UpdateProbe-"+Guid.NewGuid().ToString("N"));
        string tag, repeated;
        var data=Http.ReleaseJson(null,out tag);
        if(string.IsNullOrEmpty(tag) || Http.ReleaseJson(tag,out repeated)!=null || repeated!=tag)
            throw new Exception("Conditional check failed");
        Console.WriteLine("PASS unchanged release returned HTTP 304");
        foreach(bool installer in new[]{false,true}) {
            var release=StudioRelease.Parse(data,installer);
            string file=release.Download(folder);
            Console.WriteLine("Verified "+release.Tag+" "+Path.GetExtension(file)+" "+release.Size);
            File.Delete(file);
        }
        Directory.Delete(folder);
        return 0;
    }
}
