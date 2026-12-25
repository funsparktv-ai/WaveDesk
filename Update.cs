// New versions: asks GitHub for the newest release, shows a window, and with one click downloads and installs it.
// A download is only ever run when it comes from WaveDesk's own release page and matches the SHA-256 fingerprint GitHub gives for it.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

static class Update {
    const string ASK = "https://api.github.com/repos/funsparktv-ai/WaveDesk/releases/latest", FROM = "https://github.com/funsparktv-ai/WaveDesk/releases/download/", FILE = "WaveDesk-Setup.exe"; public const string PAGE = "https://github.com/funsparktv-ai/WaveDesk/releases/latest";
    public enum Step { Idle, Looking, Newest, Ready, Loading, Installing, Failed }
    public static volatile Step At = Step.Idle; public static volatile int Done, Version; public static string Problem = "", Latest = "", Size = ""; public static List<string> Notes = new List<string>();
    static string url = "", hash = "", dir = ""; static long bytes; static volatile bool stop; static DateTime first = DateTime.MaxValue; static bool shown; static string since = "";      // the version before this one, right after an update
    public static readonly string Mine = Plain(System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString(3));
    static void Now(Step s) { At = s; Version++; } static void Fail(string s) { Problem = s; Now(Step.Failed); }

    public static string Plain(string tag) { Match m = Regex.Match(tag ?? "", @"^v?(\d{1,5})\.(\d{1,5})(?:\.(\d{1,5}))?$"); return m.Success ? int.Parse(m.Groups[1].Value) + "." + int.Parse(m.Groups[2].Value) + "." + (m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0) : ""; }
    public static bool Newer(string a, string b) { a = Plain(a); b = Plain(b); return a != "" && b != "" && new Version(a) > new Version(b); }
    static List<string> Points(string body) {      // the first few points of the release text, without its formatting
        List<string> l = new List<string>(); foreach (string s0 in (body ?? "").Replace("\r", "").Split('\n')) { string s = s0.Trim(); if (s.StartsWith("#") && l.Count > 0) break; if (!s.StartsWith("- ") || l.Count == 4) continue; s = Regex.Replace(s.Substring(2), @"\[(.+?)\]\(.+?\)", "$1").Replace("**", "").Replace("`", "").Trim(); if (s != "") l.Add(s); } return l;
    }

    // Starting: say so once after an update, and clear away the installer it used
    public static void Start(string d) {
        dir = d.TrimEnd('\\'); first = DateTime.UtcNow.AddSeconds(40); string was = Cfg.Get("version", ""); if (was != Mine) { Cfg.Set("version", Mine); if (Newer(Mine, was)) { since = was; } }
        try { foreach (string f in Directory.GetFiles(Path.GetTempPath(), "WaveDesk-Setup-*.exe")) File.Delete(f); } catch { }
    }
    // Once a day. calm: the desktop is showing and nothing else is going on
    public static void Tick(bool calm) {
        if (since != "" && calm && DateTime.UtcNow > first.AddSeconds(-34)) { string w = since; since = ""; if (!Program.OpenNews(w)) Program.Say("Updated to WaveDesk " + Mine); return; }
        if (DateTime.UtcNow < first || !Cfg.On("update.look", true) || File.Exists(Path.Combine(dir, "WaveDesk.cs"))) return;
        long at; long.TryParse(Cfg.Get("update.at", "0"), out at); long now = DateTime.UtcNow.Ticks; if (At == Step.Idle && Math.Abs(now - at) > TimeSpan.TicksPerDay) { Cfg.Set("update.at", now.ToString()); Look(false); return; }
        if (At != Step.Ready || shown || !calm) return; string[] l = Cfg.Get("update.later", "").Split('|'); long till; if (l.Length == 2 && l[0] == Latest && long.TryParse(l[1], out till) && now < till) { shown = true; return; }
        shown = true; Program.OpenUpdate(false);
    }
    public static void Later() { stop = true; if (At == Step.Ready || At == Step.Loading) Cfg.Set("update.later", Latest + "|" + DateTime.UtcNow.AddDays(3).Ticks); }
    static HttpWebRequest Web(string u) { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; HttpWebRequest r = (HttpWebRequest)WebRequest.Create(u); r.UserAgent = "WaveDesk"; r.Timeout = 20000; r.ReadWriteTimeout = 30000; return r; }

    public static void Look(bool asked) {
        if (At == Step.Looking || At == Step.Loading || At == Step.Installing) return; Now(Step.Looking);
        ThreadPool.QueueUserWorkItem(delegate {
            try {
                object o; using (WebResponse w = Web(ASK).GetResponse()) using (StreamReader s = new StreamReader(w.GetResponseStream(), Encoding.UTF8)) o = Json.Parse(s.ReadToEnd());
                string v = Plain(Json.Str(o, "tag_name")); if (!Newer(v, Mine)) { Now(Step.Newest); if (!asked) At = Step.Idle; return; } url = hash = ""; bytes = 0;
                foreach (object a in Json.List(Json.At(o, "assets"))) if (Json.Str(a, "name") == FILE) { url = Json.Str(a, "browser_download_url"); hash = Json.Str(a, "digest"); bytes = (long)Json.Num(a, "size"); }
                if (!url.StartsWith(FROM, StringComparison.Ordinal) || !Regex.IsMatch(hash, "^sha256:[0-9a-f]{64}$") || bytes <= 0 || bytes > 200000000) throw new Exception("the release has no usable setup file");
                Latest = v; Notes = Points(Json.Str(o, "body")); Size = Math.Max(1, Math.Round(bytes / 1048576.0)) + " MB"; Now(Step.Ready);
            } catch (Exception e) { if (!(e is WebException)) Program.Log(new Exception("update: " + e.Message)); if (asked) Fail("Couldn't reach GitHub. Check your internet and try again"); else Now(Step.Idle); }
        });
    }
    public static void Get() {
        if (At == Step.Loading || At == Step.Installing || url == "") return; stop = false; Done = 0; Now(Step.Loading); string file = Path.Combine(Path.GetTempPath(), "WaveDesk-Setup-" + Latest + "-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".exe");
        ThreadPool.QueueUserWorkItem(delegate {
            try {
                string got; using (System.Security.Cryptography.SHA256 h = System.Security.Cryptography.SHA256.Create()) {
                    using (WebResponse w = Web(url).GetResponse()) using (Stream i = w.GetResponseStream()) using (FileStream o = new FileStream(file, FileMode.CreateNew)) {
                        byte[] b = new byte[65536]; long all = 0; int n; while ((n = i.Read(b, 0, b.Length)) > 0) { if (stop) break; all += n; if (all > bytes) throw new InvalidDataException(); o.Write(b, 0, n); h.TransformBlock(b, 0, n, null, 0); int p = (int)(all * 100 / bytes); if (p != Done) { Done = p; Version++; } } }
                    if (stop) { File.Delete(file); Now(Step.Ready); return; } h.TransformFinalBlock(new byte[0], 0, 0); got = "sha256:" + BitConverter.ToString(h.Hash).Replace("-", "").ToLowerInvariant();
                }
                if (got != hash) throw new InvalidDataException(); Now(Step.Installing); Thread.Sleep(900);
                // a copy without an uninstaller is the standalone folder: only its files are replaced
                Process.Start(new ProcessStartInfo(file, "/update \"/dir=" + dir + "\"" + (File.Exists(Path.Combine(dir, "uninstall.exe")) ? "" : " /portable")) { UseShellExecute = false }); Program.OnMain(Program.Quit);
            } catch (Exception e) {
                try { File.Delete(file); } catch { } Program.Log(new Exception("update: " + e.GetType().Name + " " + e.Message));
                Fail(e is InvalidDataException ? "The download was damaged, so it wasn't installed" : e is WebException || e is IOException ? "The download stopped. Check your internet and try again" : "Windows didn't let the update start");
            }
        });
    }
}

class UpdateWindow : GlassWindow {
    readonly System.Windows.Forms.Timer look = new System.Windows.Forms.Timer(); int seen = -1; const int WIDE = 440;
    public UpdateWindow() : base("WaveDesk update") { CloseOnBlur = false; look.Interval = 80; look.Tick += delegate { if (!Open) { look.Stop(); return; } if (seen != Update.Version) { seen = Update.Version; Fit(); } }; }
    int Tall() { int h = 0; if (Update.At == Update.Step.Ready) { foreach (string s in Update.Notes) h += (int)Tall(s, WIDE - 90, 14) + 8; return 92 + (h > 0 ? h + 32 : 0) + 34 + 54; } return Update.At == Update.Step.Failed ? 172 : 166; }
    void Fit() { Present(WIDE, Tall(), H != Tall(), -1); }
    public void Start(bool ask) { if (Open) return; if (ask && (Update.At == Update.Step.Idle || Update.At == Update.Step.Newest || Update.At == Update.Step.Failed)) Update.Look(true); seen = Update.Version; Present(WIDE, Tall(), true, -1); look.Start(); }
    protected override void Closed() { if (Update.At == Update.Step.Loading) Update.Later(); if (Update.At == Update.Step.Newest || Update.At == Update.Step.Failed) Update.At = Update.Latest != "" && Update.Newer(Update.Latest, Update.Mine) ? Update.Step.Ready : Update.Step.Idle; }
    void Later() { Update.Later(); Hide(); }
    protected override void Draw(Graphics g) {
        Update.Step s = Update.At; Head(g, s == Update.Step.Ready ? "Update available" : s == Update.Step.Loading || s == Update.Step.Installing ? "Updating to " + Update.Latest : s == Update.Step.Failed ? "Update problem" : "Updates"); int y = H - 54;
        if (s == Update.Step.Ready) {
            TextIn(g, "WaveDesk " + Update.Latest + " is out. You have " + Update.Mine, new RectangleF(20, 50, W - 40, 26), 14, false, 210, StringAlignment.Near);
            if (Update.Notes.Count > 0) { float h = 0; foreach (string n in Update.Notes) h += (int)Tall(n, WIDE - 90, 14) + 8; Card(g, new RectangleF(20, 88, W - 40, h + 20)); float q = 98; using (Font f = F(14, false)) using (Brush b = new SolidBrush(Look.Tone(235))) foreach (string n in Update.Notes) { int t = (int)Tall(n, WIDE - 90, 14); Fill(g, new RectangleF(36, q + 9, 5, 5), 2.4f, Accent); g.DrawString(n, f, b, new RectangleF(50, q, WIDE - 90, t + 4)); q += t + 8; } }
            TextIn(g, "Downloads " + Update.Size + " from GitHub. Your settings stay", new RectangleF(20, y - 32, W - 40, 24), 13, false, 170, StringAlignment.Near); Button(g, new Rectangle(W - 150, y, 130, 34), "Update now", true, Update.Get); Button(g, new Rectangle(W - 240, y, 82, 34), "Later", false, Later);
        } else if (s == Update.Step.Loading || s == Update.Step.Installing) {
            bool put = s == Update.Step.Installing; TextIn(g, put ? "Installing. WaveDesk closes and opens again by itself" : "Downloading from GitHub", new RectangleF(20, 50, W - 100, 26), 14, false, 210, StringAlignment.Near); if (!put) TextIn(g, Update.Done + "%", new RectangleF(W - 80, 50, 60, 26), 14, false, 210, StringAlignment.Far);
            Fill(g, new RectangleF(20, 86, W - 40, 6), 3, Look.Track); float v = Glide("load", put ? 1 : Update.Done / 100f, 0); if (v > 0.015f) Fill(g, new RectangleF(20, 86, (W - 40) * v, 6), 3, Accent); if (!put) Button(g, new Rectangle(W - 102, y, 82, 34), "Cancel", false, delegate { Update.Later(); });
        } else if (s == Update.Step.Failed) {
            TextIn(g, Update.Problem, new RectangleF(20, 50, W - 40, 26), 14, false, 230, StringAlignment.Near); TextIn(g, "WaveDesk still works as before", new RectangleF(20, 74, W - 40, 22), 13, false, 170, StringAlignment.Near); Button(g, new Rectangle(W - 130, y, 110, 34), "Try again", true, delegate { if (Update.Latest != "" && Update.Newer(Update.Latest, Update.Mine)) Update.Get(); else Update.Look(true); }); Button(g, new Rectangle(W - 290, y, 152, 34), "Open the web page", false, delegate { Hide(); Program.OpenPage(Update.PAGE); });
        } else {
            bool wait = s == Update.Step.Looking; TextIn(g, wait ? "Asking GitHub for the newest version\u2026" : "You have the newest version", new RectangleF(20, 50, W - 40, 26), 14, false, 230, StringAlignment.Near); TextIn(g, "WaveDesk " + Update.Mine, new RectangleF(20, 74, W - 40, 22), 13, false, 170, StringAlignment.Near); if (!wait) { Button(g, new Rectangle(W - 102, y, 82, 34), "Done", true, Hide); Quiet(g, new Rectangle(12, y, 108, 34), "What's new", delegate { Hide(); Program.OpenNews(""); }); }
        }
    }
    protected override void Key(Keys k, bool ctrl) { if (k == Keys.Escape) { if (Update.At == Update.Step.Ready) Later(); else if (Update.At != Update.Step.Installing) Hide(); } if (k == Keys.Enter && Update.At == Update.Step.Ready) Update.Get(); }
}
