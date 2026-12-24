// Things that change on their own: the song playing, the weather, and which apps are open.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Windows.Foundation;
using Windows.Media.Control;
using Windows.Storage.Streams;

// Reads the same "now playing" information Windows shows on the lock screen. Nothing leaves the PC.
static class Media {
    public static volatile bool Has, Playing; public static string Title = "", Artist = ""; public static Bitmap Cover; public static readonly object Lock = new object(); public static int Version;
    static GlobalSystemMediaTransportControlsSessionManager man; static GlobalSystemMediaTransportControlsSession ses; static Thread th; static DateTime heard; static string key = ""; static int coverTries; public static volatile bool Rest, Wanted;
    static readonly AutoResetEvent wake = new AutoResetEvent(false); static volatile int cmd;
    public static void Start() { if (th != null) return; th = new Thread(Loop); th.IsBackground = true; th.Start(); }
    public static void Do(int c) { cmd = c; wake.Set(); }   // 1 previous, 2 play or pause, 3 next

    static void Loop() {
        int bad = 0; while (true) {
            try { if (!Rest) Step(); bad = 0; } catch (Exception e) { if (bad++ == 0) Program.Log(e); man = null; if (Has) { Has = false; Version++; } }
            wake.WaitOne(bad > 0 ? 15000 : Has ? 1000 : Rest || !Wanted ? 5000 : 2500);
        }
    }
    static T Wait<T>(IAsyncOperation<T> o) { for (int i = 0; o.Status == AsyncStatus.Started; i++) { if (i > 600) throw new TimeoutException("media"); Thread.Sleep(5); } return o.GetResults(); }
    static Stream Bytes(IRandomAccessStreamWithContentType s) { uint n = (uint)Math.Min(s.Size, 8000000); DataReader r = new DataReader(s.GetInputStreamAt(0)); Wait(r.LoadAsync(n)); byte[] b = new byte[r.UnconsumedBufferLength]; r.ReadBytes(b); return new MemoryStream(b); }
    static void Step() {
        if (!Wanted) { if (Has) { Has = false; Version++; } return; }
        if (man == null) man = Wait(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
        ses = man.GetCurrentSession(); if (ses == null) { if (Has) { Has = false; Version++; } return; }
        int c = cmd; cmd = 0; if (c == 1) Wait(ses.TrySkipPreviousAsync()); else if (c == 2) Wait(ses.TryTogglePlayPauseAsync()); else if (c == 3) Wait(ses.TrySkipNextAsync()); if (c != 0) Thread.Sleep(250);
        bool play = ses.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing; if (play || c != 0) heard = DateTime.UtcNow;
        bool show = play || (DateTime.UtcNow - heard).TotalSeconds < 90; if (!show) { if (Has) { Has = false; Version++; } return; }
        GlobalSystemMediaTransportControlsSessionMediaProperties p = Wait(ses.TryGetMediaPropertiesAsync()); string t = p.Title ?? "", a = p.Artist ?? "", k = t + "\n" + a;
        if (k != key) { key = k; coverTries = 0; lock (Lock) { Title = t; Artist = a; if (Cover != null) { Cover.Dispose(); Cover = null; } } Version++; }
        if (Cover == null && coverTries++ < 4 && p.Thumbnail != null) try {
            using (Stream s = Bytes(Wait(p.Thumbnail.OpenReadAsync()))) using (Image i = Image.FromStream(s)) {
                Bitmap b = new Bitmap(128, 128); int m = Math.Min(i.Width, i.Height);
                using (Graphics g = Graphics.FromImage(b)) { g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; g.DrawImage(i, new Rectangle(0, 0, 128, 128), new Rectangle((i.Width - m) / 2, (i.Height - m) / 2, m, m), GraphicsUnit.Pixel); }
                lock (Lock) Cover = b; Version++; }
        } catch (Exception e) { if (coverTries == 4) Program.Log(e); }
        if (Playing != play || !Has) { Playing = play; Has = true; Version++; }
    }
}

// Open-Meteo: free, no account. Only the city you type and its rounded position are sent.
static class Weather {
    public static bool Has; public static double Temp, High, Low; public static int Code; public static bool Day = true; public static int Version; public static string Place = "", Status = ""; public class Slot { public DateTime At; public double Temp, Low; public int Code; public bool Day; } public static List<Slot> Hours = new List<Slot>(), Days = new List<Slot>();
    static DateTime next = DateTime.MinValue; static volatile bool busy;
    static string Fetch(string url) {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; HttpWebRequest r = (HttpWebRequest)WebRequest.Create(url); r.Timeout = 12000; r.UserAgent = "WaveDesk";
        using (WebResponse w = r.GetResponse()) using (StreamReader s = new StreamReader(w.GetResponseStream(), Encoding.UTF8)) return s.ReadToEnd();
    }
    static string Str(string j, string k) { Match m = Regex.Match(j, "\"" + k + "\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\""); return m.Success ? Regex.Unescape(m.Groups[1].Value) : ""; }
    static double Num(string j, string k) { return double.Parse(Regex.Match(j, "\"" + k + "\"\\s*:\\s*\\[?\\s*(-?[0-9.]+)").Groups[1].Value, CultureInfo.InvariantCulture); }
    public static void SetCity(string c) {
        Cfg.Set("weather.city", c); Has = false; Version++; if (c == "") { Cfg.Set("weather.at", ""); Status = ""; return; } Status = "Looking up " + c + "\u2026";
        Run(delegate {
            string j = Fetch("https://geocoding-api.open-meteo.com/v1/search?count=1&language=en&format=json&name=" + Uri.EscapeDataString(c)); if (!j.Contains("\"latitude\"")) { Status = "City not found. Click to change it"; return; }
            string where = Str(j, "name"), reg = Str(j, "admin1"), land = Str(j, "country"); Cfg.Set("weather.name", where); Cfg.Set("weather.full", where + (reg != "" ? ", " + reg : "") + (land != "" ? ", " + land : ""));
            Cfg.Set("weather.at", Num(j, "latitude").ToString("0.00", CultureInfo.InvariantCulture) + "," + Num(j, "longitude").ToString("0.00", CultureInfo.InvariantCulture)); Update();
        });
    }
    static void Run(Action a) { if (busy) return; busy = true; ThreadPool.QueueUserWorkItem(delegate { try { a(); } catch (Exception e) { if (!(e is WebException)) Program.Log(e); Status = "No weather right now, trying again soon"; next = DateTime.UtcNow.AddMinutes(3); } busy = false; Version++; }); }
    public static void Tick() { if (DateTime.UtcNow < next || busy || Cfg.Get("weather.at", "") == "" ) return; Run(Update); }
    static void Update() {
        string[] at = Cfg.Get("weather.at", "").Split(','); if (at.Length != 2) return;
        object o = Json.Parse(Fetch("https://api.open-meteo.com/v1/forecast?latitude=" + at[0] + "&longitude=" + at[1] + "&current=temperature_2m,weather_code,is_day&hourly=temperature_2m,weather_code,is_day&forecast_hours=7&daily=temperature_2m_max,temperature_2m_min,weather_code&forecast_days=6&timezone=auto")), cur = Json.At(o, "current"), hr = Json.At(o, "hourly"), dy = Json.At(o, "daily");
        Temp = Json.Num(cur, "temperature_2m"); Code = (int)Json.Num(cur, "weather_code"); Day = Json.Num(cur, "is_day") > 0; List<Slot> h = new List<Slot>(), d = new List<Slot>(); Func<object, string, int, double> N1 = delegate(object x, string k, int i) { object v = Json.List(Json.At(x, k))[i]; return v is double ? (double)v : 0; };
        List<object> t = Json.List(Json.At(hr, "time")); for (int i = 0; i < t.Count; i++) { Slot s = new Slot(); s.At = DateTime.Parse((string)t[i], CultureInfo.InvariantCulture); s.Temp = N1(hr, "temperature_2m", i); s.Code = (int)N1(hr, "weather_code", i); s.Day = N1(hr, "is_day", i) > 0; h.Add(s); }
        t = Json.List(Json.At(dy, "time")); for (int i = 0; i < t.Count; i++) { Slot s = new Slot(); s.At = DateTime.Parse((string)t[i], CultureInfo.InvariantCulture); s.Temp = N1(dy, "temperature_2m_max", i); s.Low = N1(dy, "temperature_2m_min", i); s.Code = (int)N1(dy, "weather_code", i); d.Add(s); }
        Hours = h; Days = d; if (d.Count > 0) { High = d[0].Temp; Low = d[0].Low; }
        Place = Cfg.Get("weather.name", ""); Status = Cfg.Get("weather.full", ""); Has = true; next = DateTime.UtcNow.AddMinutes(20);
    }
    public static string Words { get { int c = Code; return c == 0 ? (Day ? "Sunny" : "Clear") : c == 1 ? "Mostly clear" : c == 2 ? "Partly cloudy" : c == 3 ? "Cloudy" : c <= 48 ? "Fog" : c <= 57 ? "Drizzle" : c <= 67 ? "Rain" : c <= 77 ? "Snow" : c <= 82 ? "Showers" : c <= 86 ? "Snow showers" : "Storm"; } }
}

// Which shortcuts belong to an app that is open right now.
static class Running {
    class Link { public string Exe = "", Id = "", Arg = "", Name = ""; }
    class Win { public string Exe, Desc, Id, Title; }
    static readonly Dictionary<string, Link> links = new Dictionary<string, Link>(); static readonly Dictionary<string, string> desc = new Dictionary<string, string>(); static List<Win> wins = new List<Win>();
    [ComImport, Guid("00021401-0000-0000-C000-000000000046")] class CLink { }
    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ILink { void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder f, int n, IntPtr d, uint fl); void GetIDList(out IntPtr p); void SetIDList(IntPtr p); void a4(); void a5(); void a6(); void a7(); void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n); void a9(); void a10(); void a11(); void a12(); void a13(); void a14(); void a15(); void a16(); void a17(); void SetPath([MarshalAs(UnmanagedType.LPWStr)] string p); }
    [DllImport("shell32.dll")] static extern int SHGetNameFromIDList(IntPtr p, uint n, out IntPtr s);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)] static extern void SHParseDisplayName(string n, IntPtr b, out IntPtr p, uint a, out uint o);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool i, uint id); [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, uint f, StringBuilder s, ref int n);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetApplicationUserModelId(IntPtr h, ref int n, StringBuilder s);

    // Makes a shortcut to a file, a folder or an installed app ("shell:AppsFolder\...")
    public static void Make(string target, string file) {
        CLink c = new CLink(); if (target.StartsWith("shell:")) { IntPtr p; uint o; SHParseDisplayName(target, IntPtr.Zero, out p, 0, out o); ((ILink)c).SetIDList(p); Marshal.FreeCoTaskMem(p); } else ((ILink)c).SetPath(target);
        ((System.Runtime.InteropServices.ComTypes.IPersistFile)c).Save(file, true); Marshal.ReleaseComObject(c);
    }
    public static string Target(string file) { CLink c = new CLink(); try { ((System.Runtime.InteropServices.ComTypes.IPersistFile)c).Load(file, 0); StringBuilder s = new StringBuilder(600); ((ILink)c).GetPath(s, 600, IntPtr.Zero, 0); return s.ToString(); } finally { Marshal.ReleaseComObject(c); } }
    public static string AppId(string file) {   // the installed-app id a shortcut points to, or "" for an ordinary shortcut
        CLink c = new CLink(); try { ((System.Runtime.InteropServices.ComTypes.IPersistFile)c).Load(file, 0); StringBuilder s = new StringBuilder(600); ((ILink)c).GetPath(s, 600, IntPtr.Zero, 0); if (s.Length > 0) return "";
            IntPtr p, n; string t = ""; ((ILink)c).GetIDList(out p); if (SHGetNameFromIDList(p, 0x80028000, out n) == 0) { t = Marshal.PtrToStringUni(n); Marshal.FreeCoTaskMem(n); } Marshal.FreeCoTaskMem(p); return t.StartsWith("::") ? "" : t;
        } finally { Marshal.ReleaseComObject(c); }
    }
    public static string Project(string file) {
        if (!file.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) return ""; CLink c = new CLink(); try { ((System.Runtime.InteropServices.ComTypes.IPersistFile)c).Load(file, 0); StringBuilder s = new StringBuilder(600), a = new StringBuilder(1024); ((ILink)c).GetPath(s, 600, IntPtr.Zero, 0);
            if (!s.ToString().EndsWith("\\code.exe", StringComparison.OrdinalIgnoreCase)) return ""; ((ILink)c).GetArguments(a, 1024); return a.ToString().Trim('"', ' '); } finally { Marshal.ReleaseComObject(c); }
    }
    static Link Read(string file) {
        Link l; string k = file + File.GetLastWriteTimeUtc(file).Ticks; if (links.TryGetValue(k, out l)) return l; l = new Link(); l.Name = Path.GetFileNameWithoutExtension(file); links[k] = l; if (!file.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) return l;
        CLink c = new CLink(); try {
            ((System.Runtime.InteropServices.ComTypes.IPersistFile)c).Load(file, 0); StringBuilder s = new StringBuilder(600); ((ILink)c).GetPath(s, 600, IntPtr.Zero, 0); l.Exe = Path.GetFileName(s.ToString()).ToLowerInvariant();
            if (l.Exe == "code.exe") { StringBuilder a = new StringBuilder(1024); ((ILink)c).GetArguments(a, 1024); l.Arg = Path.GetFileName(a.ToString().Trim('"', ' ')); }
            if (l.Exe == "") { IntPtr p, n; ((ILink)c).GetIDList(out p); if (SHGetNameFromIDList(p, 0x80028000, out n) == 0) { string t = Marshal.PtrToStringUni(n); Marshal.FreeCoTaskMem(n); t = t.Substring(t.LastIndexOf('\\') + 1); if (t.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) l.Exe = t.ToLowerInvariant(); else l.Id = t; } Marshal.FreeCoTaskMem(p); }
        } catch (Exception e) { Program.Log(e); } finally { Marshal.ReleaseComObject(c); }
        return l;
    }
    public static void Scan() {
        List<Win> w = new List<Win>(); Dictionary<uint, Win> seen = new Dictionary<uint, Win>();
        N.EnumWindows(delegate(IntPtr h, IntPtr l) {
            int c; if (!N.IsWindowVisible(h) || N.GetWindowTextLength(h) == 0 || (N.GetWindowLong(h, -20) & 0x80) != 0 || (N.DwmGetWindowAttribute(h, 14, out c, 4) == 0 && c != 0)) return true;
            uint id; N.GetWindowThreadProcessId(h, out id); Win x = new Win(); StringBuilder t = new StringBuilder(300); N.GetWindowText(h, t, 300); x.Title = t.ToString(); Win old;
            if (seen.TryGetValue(id, out old)) { x.Exe = old.Exe; x.Desc = old.Desc; x.Id = old.Id; w.Add(x); return true; } x.Exe = x.Desc = x.Id = "";
            IntPtr p = OpenProcess(0x1000, false, id); if (p != IntPtr.Zero) { StringBuilder s = new StringBuilder(600); int n = 600; if (QueryFullProcessImageName(p, 0, s, ref n)) { string f = s.ToString(), d; x.Exe = Path.GetFileName(f).ToLowerInvariant(); if (!desc.TryGetValue(f, out d)) { try { d = FileVersionInfo.GetVersionInfo(f).FileDescription ?? ""; } catch { d = ""; } desc[f] = d; } x.Desc = d; }
                n = 400; StringBuilder u = new StringBuilder(400); if (GetApplicationUserModelId(p, ref n, u) == 0) x.Id = u.ToString(); CloseHandle(p); }
            seen[id] = x; w.Add(x); return true; }, IntPtr.Zero);
        wins = w;
    }
    static bool IsOpen(Link l) {
        foreach (Win w in wins) {
            if (l.Exe == "code.exe" && l.Arg != "") { if (w.Exe == "code.exe" && w.Title.IndexOf(l.Arg, StringComparison.OrdinalIgnoreCase) >= 0) return true; continue; }
            if (l.Exe != "" && l.Exe == w.Exe && l.Exe != "chrome_proxy.exe" && l.Exe != "pythonw.exe") return true; if (l.Id != "" && string.Equals(l.Id, w.Id, StringComparison.OrdinalIgnoreCase)) return true;
            if (l.Name.Length > 2 && (string.Equals(l.Name, w.Desc, StringComparison.OrdinalIgnoreCase) || string.Equals(l.Name, w.Title, StringComparison.OrdinalIgnoreCase))) return true; }
        return false;
    }
    public static bool Any(string path) { try { if (!Directory.Exists(path)) return IsOpen(Read(path)); foreach (string f in Directory.GetFiles(path)) if (IsOpen(Read(f))) return true; } catch { } return false; }
}
