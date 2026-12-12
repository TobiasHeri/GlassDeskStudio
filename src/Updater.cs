// Shared HTTP, JSON and version parsing helpers. Studio releases use StudioUpdates.cs.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace GlassDesk
{
    /// <summary>Tiny HTTPS helper. Every request is short, has a timeout and runs off the UI thread.</summary>
    internal static class Http
    {
        static Http()
        {
            // .NET Framework 4.5 needs TLS 1.2 switched on for modern sites
            try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; } catch { }
        }
        class Client : WebClient
        {
            protected override WebRequest GetWebRequest(Uri address)
            {
                var r = base.GetWebRequest(address);
                r.Timeout = 15000;
                var h = r as HttpWebRequest;
                if (h != null) { h.UserAgent = "GlassDesk/" + App.Version; h.Accept = "application/json"; /* .NET 4 "deflate" breaks on some servers */ h.AutomaticDecompression = DecompressionMethods.GZip; }
                return r;
            }
        }
        public static string Get(string url)
        {
            using (var c = new Client()) { c.Encoding = Encoding.UTF8; return c.DownloadString(url); }
        }
        internal static Dictionary<string, object> ReleaseJson(string previous, out string tag)
        {
            using (var c = new Client()) {
                c.Encoding = Encoding.UTF8;
                if (!string.IsNullOrEmpty(previous))
                    c.Headers[HttpRequestHeader.IfNoneMatch] = previous;
                try {
                    var body = c.DownloadString(StudioRelease.Api);
                    tag = c.ResponseHeaders[HttpResponseHeader.ETag];
                    return (Dictionary<string, object>)Json.Parse(body);
                } catch (WebException ex) {
                    using (var r = ex.Response as HttpWebResponse) {
                        if (r == null || r.StatusCode != HttpStatusCode.NotModified || string.IsNullOrEmpty(previous)) throw;
                        tag = previous;
                        return null;
                    }
                }
            }
        }
        public static Dictionary<string, object> GetJson(string url)
        {
            var o = Json.Parse(Get(url)) as Dictionary<string, object>;
            if (o == null) throw new Exception("Not a JSON object");
            return o;
        }
        public static List<object> GetJsonArray(string url)
        {
            var o = Json.Parse(Get(url)) as List<object>;
            if (o == null) throw new Exception("Not a JSON list");
            return o;
        }
        public static WebClient NewDownloader() { return new Client(); }
    }

    /// <summary>Small JSON reader: objects become dictionaries, arrays lists, numbers doubles.</summary>
    internal static class Json
    {
        public static object Parse(string s) { int i = 0; object v = Value(s, ref i); return v; }
        static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
        static object Value(string s, ref int i)
        {
            Ws(s, ref i);
            if (i >= s.Length) throw new FormatException("Unexpected end");
            char c = s[i];
            if (c == '{')
            {
                var d = new Dictionary<string, object>(); i++; Ws(s, ref i);
                if (s[i] == '}') { i++; return d; }
                while (true)
                {
                    Ws(s, ref i); string k = Str(s, ref i); Ws(s, ref i);
                    if (s[i] != ':') throw new FormatException("Expected :"); i++;
                    d[k] = Value(s, ref i); Ws(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == '}') { i++; return d; }
                    throw new FormatException("Expected , or }");
                }
            }
            if (c == '[')
            {
                var l = new List<object>(); i++; Ws(s, ref i);
                if (s[i] == ']') { i++; return l; }
                while (true)
                {
                    l.Add(Value(s, ref i)); Ws(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == ']') { i++; return l; }
                    throw new FormatException("Expected , or ]");
                }
            }
            if (c == '"') return Str(s, ref i);
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
            if (s.Length - i >= 5 && string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
            int st = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            if (st == i) throw new FormatException("Bad value at " + i);
            return double.Parse(s.Substring(st, i - st), NumberStyles.Float, CultureInfo.InvariantCulture);
        }
        static string Str(string s, ref int i)
        {
            if (s[i] != '"') throw new FormatException("Expected string"); i++;
            var sb = new StringBuilder();
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"') return sb.ToString();
                if (c != '\\') { sb.Append(c); continue; }
                char e = s[i++];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break; case 't': sb.Append('\t'); break; case 'r': sb.Append('\r'); break;
                    case 'b': sb.Append('\b'); break; case 'f': sb.Append('\f'); break;
                    case 'u': sb.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber)); i += 4; break;
                    default: sb.Append(e); break;
                }
            }
            throw new FormatException("Unterminated string");
        }
        public static Dictionary<string, object> Obj(Dictionary<string, object> o, string k) { object v; return o != null && o.TryGetValue(k, out v) ? v as Dictionary<string, object> : null; }
        public static List<object> Arr(Dictionary<string, object> o, string k) { object v; return o != null && o.TryGetValue(k, out v) ? v as List<object> : null; }
        public static string Str(Dictionary<string, object> o, string k) { object v; return o != null && o.TryGetValue(k, out v) && v is string ? (string)v : ""; }
        public static bool Bool(Dictionary<string, object> o, string k) { object v; return o != null && o.TryGetValue(k, out v) && v is bool && (bool)v; }
        public static double Num(Dictionary<string, object> o, string k) { object v; return o != null && o.TryGetValue(k, out v) && v is double ? (double)v : double.NaN; }
    }

    /// <summary>Checks GitHub Releases for a newer GlassDesk and installs it when you say so.</summary>
    internal static class Updater
    {
        public static Version ParseVersion(string tag)
        {
            string t = (tag ?? "").Trim().TrimStart('v', 'V', '.');
            int cut = t.IndexOfAny(new[] { '-', '+', ' ', '_' }); if (cut > 0) t = t.Substring(0, cut);
            Version v;
            if (t.IndexOf('.') < 0) t += ".0";
            return Version.TryParse(t, out v) ? Normalize(v) : null;
        }
        static Version Normalize(Version v) { return new Version(v.Major, v.Minor, Math.Max(0, v.Build), Math.Max(0, v.Revision)); }
        public static string Short(Version v) { return v.ToString(3); }
    }
}
