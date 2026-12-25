// The welcome guide, the system details window, and small helpers shared by the windows: text boxes and dates.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;

// One line of text with the keys people expect: Ctrl+A, C, X, V and Backspace
class Field {
    public string T = ""; public int Max = 120; public bool All;
    public Field(int max) { Max = max; }
    public void Set(string s) { T = s ?? ""; All = false; }
    public bool Key(Keys k, bool ctrl) {
        if (ctrl && k == Keys.A) { All = T != ""; return true; }
        if (ctrl && (k == Keys.C || k == Keys.X) && T != "") { Clipboard.SetText(T); if (k == Keys.X) Set(""); return true; }
        if (ctrl && k == Keys.V && Clipboard.ContainsText()) { string c = (All ? "" : T) + Clipboard.GetText().Replace("\r", "").Replace("\n", " "); Set(c.Length > Max ? c.Substring(0, Max) : c); return true; }
        if (k == Keys.Back || k == Keys.Delete) { if (All) Set(""); else if (k == Keys.Back && T.Length > 0) Set(ctrl ? T.Substring(0, T.TrimEnd().LastIndexOf(' ') + 1) : T.Substring(0, T.Length - 1)); return true; }
        if (All && (k == Keys.Left || k == Keys.Right || k == Keys.Home || k == Keys.End)) { All = false; return true; } return false;
    }
    public bool Typed(char c) { if (c < ' ' || c == 127) return false; if (All) Set(""); if (T.Length >= Max) return false; T += c; return true; }
}

static class Dates {
    // 2027-02-05 always means the same thing; anything else is read the way this PC writes dates, so 05/02/2027 is 5 February in India
    public static bool Read(string s, out DateTime d) {
        s = s.Trim(); if (DateTime.TryParseExact(s, "yyyy-M-d", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) return true;
        return DateTime.TryParse(s, CultureInfo.CurrentCulture, DateTimeStyles.None, out d) || DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out d);
    }
    public static string Save(DateTime d) { return d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
}

class Guide : GlassWindow {
    public Guide() : base("WaveDesk guide") { }
    bool last; public void Start(bool step) { if (Open) { Hide(); return; } last = step; Present(520, 424, true, -1); }
    void Row(Graphics g, int y, string glyph, string a, string b) { Glyph(g, glyph, new RectangleF(20, y + 2, 24, 20), 16, 180); TextIn(g, a, new RectangleF(56, y, W - 80, 22), 14, true, 255, StringAlignment.Near); TextIn(g, b, new RectangleF(56, y + 20, W - 76, 20), 13, false, 180, StringAlignment.Near); }
    void Keys2(Graphics g, float right, float y, string all) { string[] k = all.Split('+'); for (int i = k.Length - 1; i >= 0; i--) { string s = k[i].Trim(); float w = s.Length > 3 ? 48 : 32; right -= w; RectangleF r = new RectangleF(right, y, w, 24); Fill(g, r, 6, Look.Raised); Edge(g, r, 6, Color.FromArgb(40, 255, 255, 255), 1); TextIn(g, s, r, 12, false, 255, StringAlignment.Center); right -= 5; } }
    protected override void Draw(Graphics g) {
        Head(g, "How it works"); if (last) Step(g, 4); int y = 62; Row(g, y, "\uE721", "Search", "The magnifier in the dock, or these keys"); if (Program.HotkeyName.Length < 20) Keys2(g, W - 22, y + 8, Program.HotkeyName); Row(g, y += 50, "\uE8B7", "Dock", "Hold an icon and move it to rearrange. Point at a folder to look inside");
        Row(g, y += 50, "\uE80A", "Widgets", "Drag to move. Point at one for its options gear"); Row(g, y += 50, "\uE8A9", "Layouts", "Ready-made widget sets, and your own saved ones"); Row(g, y += 50, "\uE7FC", "Game mode", "Closes the apps you tick before you play"); Row(g, y += 50, "\uE713", "Settings", "Backgrounds, music and everything else");
        y = H - 50; Quiet(g, new Rectangle(12, y, 104, 34), "Add widget", delegate { Hide(); Program.OpenGallery(); }); Quiet(g, new Rectangle(120, y, 84, 34), "Settings", delegate { Hide(); Program.OpenSettings(); }); Button(g, new Rectangle(W - 164, y, 144, 34), "Got it", true, delegate { Hide(); });
    }
    protected override void Key(Keys k, bool ctrl) { if (k == Keys.Escape || k == Keys.Enter) Hide(); }
}

// What a click on the System widget shows
class SystemWindow : GlassWindow {
    readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer(); List<KeyValuePair<string, long>> top = new List<KeyValuePair<string, long>>(); volatile bool busy;
    static readonly Dictionary<string, string> names = new Dictionary<string, string>();
    public SystemWindow() : base("WaveDesk system") { tick.Interval = 2000; tick.Tick += delegate { if (!Open) { tick.Stop(); return; } Scan(); if (H != 324 + Lines * 92) Present(440, 324 + Lines * 92, true, -1); else Redraw(); }; }
    public void Start() { if (Open) { Hide(); return; } Scan(); Present(440, 324 + Lines * 92, true, -1); tick.Start(); }
    static List<string> Cells { get { List<string> l = new List<string>(); l.Add("cpu"); List<string> c = Sys.CardNames; if (c.Count == 0) l.Add("gpu"); foreach (string n in c) if (l.Count < 4) l.Add("gpu:" + n); l.Add("mem"); if (Sys.HasBattery) l.Add("bat"); foreach (string d in Sys.Drives) if (l.Count < 8) l.Add("disk:" + d); return l; } }
    static int Lines { get { return (Cells.Count + 1) / 2; } }
    public void Warm() { Scan(); while (busy) Thread.Sleep(20); }
    void Scan() {
        if (busy) return; busy = true; ThreadPool.QueueUserWorkItem(delegate {
            try {
                Dictionary<string, long> m = new Dictionary<string, long>(); foreach (Process p in Process.GetProcesses()) using (p) { string n = p.ProcessName, d; lock (names) if (!names.TryGetValue(n, out d)) { try { d = FileVersionInfo.GetVersionInfo(p.MainModule.FileName).FileDescription; } catch { d = null; } if (string.IsNullOrEmpty(d) || d.Trim() == "") d = n == "svchost" ? "Windows services" : n == "MsMpEng" ? "Windows Security" : n == "Memory Compression" ? "Compressed memory" : n; names[n] = d; } long v; m.TryGetValue(d, out v); m[d] = v + (p.PrivateMemorySize64 >> 20); }
                List<KeyValuePair<string, long>> l = new List<KeyValuePair<string, long>>(m); l.Sort(delegate(KeyValuePair<string, long> a, KeyValuePair<string, long> b) { return b.Value.CompareTo(a.Value); }); if (l.Count > 6) l.RemoveRange(6, l.Count - 6); top = l;
            } catch (Exception e) { Program.Log(e); } busy = false;
        });
    }
    void Stat(Graphics g, int i, string name, string val, string more, float v, bool bad) {
        bool none = v < 0; v = Glide("n" + i, Math.Max(0, v), 0); val = none ? "\u2013" : Math.Round(v * 100) + "%";
        RectangleF r = new RectangleF(20 + i % 2 * 204, 60 + i / 2 * 92, 196, 84); Card(g, r); TextIn(g, name, new RectangleF(r.X + 12, r.Y + 8, 100, 20), 13, false, 180, StringAlignment.Near); TextIn(g, more, new RectangleF(r.X + 80, r.Y + 8, r.Width - 94, 20), 12, false, 120, StringAlignment.Far);
        using (Font f = Look.Title(24)) using (Brush b = new SolidBrush(Look.Ink)) g.DrawString(val, f, b, r.X + 10, r.Y + 28); Fill(g, new RectangleF(r.X + 14, r.Bottom - 13, r.Width - 28, 4), 2, Look.Track); if (v > 0.02f) Fill(g, new RectangleF(r.X + 14, r.Bottom - 13, (r.Width - 28) * Math.Min(1, v), 4), 2, bad ? Look.Bad : Look.Dim);
    }
    protected override void Draw(Graphics g) {
        Head(g, "System"); Sys.Read(); List<string> all = Cells; for (int i = 0; i < all.Count; i++) {
            string k = all[i], t = k.Split(':')[0]; float v = Sys.Get(k); string more = t == "gpu" && k.Length > 4 ? Sys.Short(k.Substring(4)) : t == "bat" && Sys.Plugged ? "Plugged in" : t == "disk" ? k.Substring(5) + ":" : ""; Stat(g, i, Parts.Names[Array.IndexOf(Parts.All, t)], "", more, v, t == "bat" ? v < 0.15f && !Sys.Plugged : v > (t == "disk" ? 0.95f : 0.9f)); }
        int y = 68 + Lines * 92; TextIn(g, "Most memory", new RectangleF(18, y, 200, 22), 13, false, 180, StringAlignment.Near); y += 26; long most = top.Count > 0 ? Math.Max(1, top[0].Value) : 1;
        for (int i = 0; i < top.Count; i++) { KeyValuePair<string, long> p = top[i]; TextIn(g, p.Key, new RectangleF(18, y, 210, 28), 14, false, 255, StringAlignment.Near); Fill(g, new RectangleF(236, y + 12, 100, 4), 2, Look.Raised); Fill(g, new RectangleF(236, y + 12, Math.Max(4, Glide("b" + i, 100f * p.Value / most, 0)), 4), 2, i == 0 ? Accent : Look.Track); TextIn(g, p.Value.ToString("N0") + " MB", new RectangleF(340, y, W - 358, 28), 13, false, 180, StringAlignment.Far); y += 28; }
        Quiet(g, new Rectangle(12, H - 50, 120, 34), "Task Manager", delegate { Hide(); Process.Start(new ProcessStartInfo("taskmgr.exe") { UseShellExecute = true }); }); Button(g, new Rectangle(W - 164, H - 50, 144, 34), "Game mode", false, delegate { Hide(); Program.OpenGame(); });
    }
    protected override void Key(Keys k, bool ctrl) { if (k == Keys.Escape) Hide(); }
}
