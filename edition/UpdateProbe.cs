using System;
using System.IO;
using GlassDesk;

// Explicit network smoke test. Never launches downloaded programs or installs a package.
internal static class UpdateProbe
{
    static int Main()
    {
        var folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"UpdateProbe-"+Guid.NewGuid().ToString("N"));
        var data=Http.GetJson(StudioRelease.Api);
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
