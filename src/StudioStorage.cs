using System;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace GlassDesk
{
    internal static class StudioStorage
    {
        public static bool Portable { get { return File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "portable.mode")); } }
        public static string Root {
            get {
                string app = AppDomain.CurrentDomain.BaseDirectory;
                if (Portable) return Path.Combine(app, "StudioData");
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GlassDesk Studio");
            }
        }
        internal static string ArchiveSettings()
        {
            string archive=Path.Combine(Root,"Recovery","Setup-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(archive);
            var moved=new System.Collections.Generic.Stack<Action>();
            try {
                foreach(string name in new[]{"settings.ini","settings.ini.bak","Profiles","update-check.utc"}) {
                    string from=Path.Combine(Root,name), to=Path.Combine(archive,name);
                    if(name=="Profiles") {
                        if(!Directory.Exists(from)) continue;
                        Directory.Move(from,to);
                        moved.Push(()=>Directory.Move(to,from));
                    } else if(File.Exists(from)) {
                        File.Move(from,to);
                        moved.Push(()=>File.Move(to,from));
                    }
                }
                return archive;
            } catch {
                while(moved.Count>0) {
                    try { moved.Pop()(); } catch(Exception rollback) { Program.Log(rollback); }
                }
                throw;
            }
        }
        public static void Replace(string path, string content, bool backup)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try {
                using (var stream = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (var writer = new StreamWriter(stream, new UTF8Encoding(false))) {
                    writer.Write(content); writer.Flush(); stream.Flush(true);
                }
                // The wallpaper process, a virus scanner or a backup may be reading the file at this very moment.
                for (int attempt = 0; ; attempt++) {
                    try {
                        if (File.Exists(path)) File.Replace(tmp, path, backup ? path + ".bak" : null);
                        else File.Move(tmp, path);
                        break;
                    } catch (Exception ex) {
                        // sharing or lock violation, or one of the three ways replacing a file can stop half way
                        int code = ex.HResult & 0xffff;
                        bool busy = ex is UnauthorizedAccessException || ex is IOException && (code == 32 || code == 33 || code >= 1175 && code <= 1177);
                        if (attempt >= 20 || !busy || !File.Exists(tmp)) throw;
                        System.Threading.Thread.Sleep(20);
                    }
                }
            } finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }

        // Where the time between sign-in and the finished desktop goes. One line per start.
        static readonly System.Text.StringBuilder steps = new System.Text.StringBuilder();
        internal static void Step(string name)
        {
            if (steps.Length > 0) steps.Append(", ");
            using (var self = Process.GetCurrentProcess()) steps.Append(name).Append(' ').Append((int)(DateTime.Now - self.StartTime).TotalMilliseconds);
        }
        internal static void LogSteps() { Log("Start (ms since the process began): " + steps); steps.Length = 0; }

        /// <summary>Reads line by line without standing in the way of a save.</summary>
        internal static System.Collections.Generic.IEnumerable<string> Lines(string path)
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var reader = new StreamReader(stream, new UTF8Encoding(false, true)))
                for (string line; (line = reader.ReadLine()) != null; ) yield return line;
        }

        static readonly object gate = new object();
        internal static void Log(string message)
        {
            lock (gate) try {
                Directory.CreateDirectory(Root);
                string path = Path.Combine(Root, "studio.log");
                if (File.Exists(path) && new FileInfo(path).Length > 1024 * 1024) {
                    string older = path + ".1"; File.Copy(path, older, true); File.Delete(path);
                }
                File.AppendAllText(path, DateTime.UtcNow.ToString("o") + "  " + message + Environment.NewLine);
            } catch (Exception ex) { Trace.WriteLine(ex); }
        }
        public static void Crash(Exception ex)
        {
            Log("Fatal: " + ex);
            try {
                string dir = Path.Combine(Root, "Crashes");
                string name = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff") + ".txt";
                Replace(Path.Combine(dir, name), "GlassDesk Studio " + App.Version + Environment.NewLine +
                    Environment.OSVersion + " / CLR " + Environment.Version + Environment.NewLine + ex, false);
            } catch (Exception io) { Trace.WriteLine(io); }
        }
    }
}

