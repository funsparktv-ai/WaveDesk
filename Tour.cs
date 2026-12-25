// The first minutes with WaveDesk: four small things to try for real, and after an update what is new in it.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

class TourWindow : GlassWindow {
    readonly Timer tick = new Timer(); List<string> steps = new List<string>(); int at; double done = -1, born; const int WIDE = 470, HIGH = 226;
    public TourWindow() : base("WaveDesk tour") { CloseOnBlur = false; tick.Interval = 33; tick.Tick += delegate { if (!Open) { tick.Stop(); return; } if (done >= 0 && Motion.Now - done > 1.3) Next(); else if (Motion.On || done >= 0) Redraw(); }; }
    protected override bool Plain { get { return true; } } protected override bool Shy { get { return true; } }
    public void Start() {
        steps = new List<string>(); if (Program.Desk.Board.Count > 0) steps.Add("widget"); if (Program.DockOn) steps.Add("dock"); if (Cfg.On("desk.menu", true)) steps.Add("menu"); steps.Add("search"); steps.Add("end");
        at = 0; done = -1; born = Motion.Now; Rectangle wa = Screen.PrimaryScreen.WorkingArea; Present(WIDE, HIGH, true, wa.Y + (int)((wa.Height - HIGH) * 0.42)); tick.Start();
    }
    // The rest of WaveDesk says what you just did. If it is what this step asked for, the step is ticked off.
    public void Did(string what) { if (!Open || done >= 0 || at >= steps.Count || steps[at] != what) return; done = Motion.Now; Redraw(); }
    public string Where { get { return Open ? steps[Math.Min(at, steps.Count - 1)] + (done >= 0 ? " done" : "") : "closed"; } }
    void Next() { done = -1; born = Motion.Now; if (++at >= steps.Count) { at = steps.Count - 1; Hide(); return; } Redraw(); }
    static string Title(string s) { switch (s) { case "widget": return "Move a widget"; case "dock": return "Rearrange the dock"; case "menu": return "Open the menu"; case "search": return "Find anything"; default: return "You're all set"; } }
    static string Text(string s) {
        switch (s) { case "widget": return "Hold any widget and drag it somewhere else. Try it now."; case "dock": return "Hold an icon in the dock and slide it left or right."; case "menu": return "Right-click an empty part of the desktop to change the background, music and widgets.";
            case "search": return (Program.HotkeyName.Length < 20 ? "Press " + Program.HotkeyName + ", or click the magnifier" : "Click the magnifier in the dock") + ". Type an app, a file or a sum."; default: return (Program.DockOn ? "The gear in the dock opens Settings." : "Right-click the desktop for Settings.") + " You can take this tour again from \u201CHow it works\u201D."; }
    }
    protected override void Draw(Graphics g) {
        string s = steps[Math.Min(at, steps.Count - 1)]; bool ok = done >= 0, end = s == "end"; Head(g, end ? "Ready" : "Quick tour"); Rectangle box = new Rectangle(20, 58, 128, 104); Fill(g, box, 12, Look.Raised); Edge(g, box, 12, ok ? Accent : Look.Line, 1);
        if (ok || end) { float k = Motion.On ? Motion.Pop((float)((Motion.Now - (ok ? done : born)) / 0.35)) : 1; Fill(g, new RectangleF(84 - 24 * k, 110 - 24 * k, 48 * k, 48 * k), 24, Accent); if (k > 0.5f) using (Pen p = new Pen(Look.Dark, 4)) { p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round; g.DrawLines(p, new PointF[] { new PointF(74, 111), new PointF(81, 118), new PointF(95, 103) }); } }
        else { GraphicsState q = g.Save(); g.SetClip(box); g.TranslateTransform(20, 58); Show(g, s, Motion.On ? (float)((Motion.Now - born) % 2.6 / 2.6) : 0.55f); g.Restore(q); }
        TextIn(g, ok ? "Nice, that's it" : Title(s), new RectangleF(164, 58, W - 184, 28), 16, true, 255, StringAlignment.Near); using (Font f = F(14, false)) using (Brush b = new SolidBrush(Look.Tone(205))) g.DrawString(Text(s), f, b, new RectangleF(166, 88, W - 186, 78));
        for (int i = 0; i < steps.Count; i++) Fill(g, new RectangleF(24 + i * 14, H - 34, 7, 7), 3.4f, i < at || i == at ? Accent : Look.Track);
        if (!end) Quiet(g, new Rectangle(W - 206, H - 48, 90, 34), "Skip tour", delegate { Hide(); }); Button(g, new Rectangle(W - 108, H - 48, 88, 34), end ? "Done" : "Next", end, delegate { Next(); });
    }
    // Small moving pictures of what to do, 128 x 104. t runs from 0 to 1.
    static float Ease(float t) { t = Math.Max(0, Math.Min(1, t)); return t * t * (3 - 2 * t); }
    void Arrow(Graphics g, float x, float y, bool down) { PointF[] p = { new PointF(x, y), new PointF(x, y + 17), new PointF(x + 4.4f, y + 13), new PointF(x + 7.4f, y + 19.5f), new PointF(x + 10.4f, y + 18), new PointF(x + 7.6f, y + 11.8f), new PointF(x + 13, y + 11.5f) }; if (down) using (Brush b = new SolidBrush(Color.FromArgb(70, Accent))) g.FillEllipse(b, x - 10, y - 10, 20, 20); g.FillPolygon(Brushes.White, p); using (Pen o = new Pen(Look.Dark, 1.2f)) { o.LineJoin = LineJoin.Round; g.DrawPolygon(o, p); } }
    void Show(Graphics g, string s, float t) {
        float m = Ease((t - 0.25f) / 0.45f); bool held = t > 0.16f && t < 0.78f; if (s == "widget") {
            Edge(g, new RectangleF(14, 16, 44, 30), 7, Look.Track, 1); Edge(g, new RectangleF(70, 58, 44, 30), 7, Look.Track, 1); float x = 14 + 56 * m, y = 16 + 42 * m, z = held ? 1.5f : 0; Fill(g, new RectangleF(x - z, y - z, 44 + z * 2, 30 + z * 2), 7, Mix(Look.Lit, Accent, 0.75f)); Arrow(g, x + 24, y + 16, held); }
        else if (s == "dock") {
            Fill(g, new RectangleF(8, 44, 112, 34), 10, Look.Well); Color[] c = { Accent, Color.FromArgb(120, 190, 255), Color.FromArgb(126, 240, 176), Color.FromArgb(255, 142, 190) }; for (int i = 1; i < 4; i++) { float back = i < 3 ? Ease((m * 2.4f - (i - 1)) / 0.9f) : 0; Fill(g, new RectangleF(14 + (i - back) * 26, 50, 21, 22), 6, c[i]); }
            float hx = 14 + 52 * m; Fill(g, new RectangleF(hx - (held ? 1 : 0), 50 - (held ? 7 : 0), 21 + (held ? 2 : 0), 22 + (held ? 2 : 0)), 6, c[0]); Arrow(g, hx + 11, 58 - (held ? 7 : 0), held); }
        else if (s == "menu") { Arrow(g, 34, 26, t > 0.24f && t < 0.34f); float a = Ease((t - 0.3f) / 0.14f); if (a > 0) { Fill(g, new RectangleF(40, 34, 70, 58 * a), 7, Look.Lit); for (int i = 0; i < 4; i++) if (58 * a > 14 + i * 12) Fill(g, new RectangleF(48, 43 + i * 12, i == 1 ? 40 : 52 - i * 4, 4), 2, i == 0 && t > 0.6f ? Accent : Look.Dim); } }
        else { string[] k = Program.HotkeyName.Length < 20 ? Program.HotkeyName.Split('+') : new string[] { "\u2315" }; float w = k.Length > 1 ? 104 : 40, x = 64 - w / 2; bool press = t > 0.3f && t < 0.55f; for (int i = 0; i < k.Length; i++) { float kw = k.Length > 1 ? (i == 0 ? 42 : 56) : 40; RectangleF r = new RectangleF(x, 22 + (press ? 2 : 0), kw, 28); Fill(g, r, 7, press ? Mix(Look.Lit, Accent, 0.5f) : Look.Lit); Edge(g, r, 7, Look.Track, 1); TextIn(g, k[i].Trim(), r, 12, true, 255, StringAlignment.Center); x += kw + 6; }
            float a = Ease((t - 0.42f) / 0.16f); if (a > 0) { Fill(g, new RectangleF(64 - 50 * a, 64, 100 * a, 24), 8, Look.Well); if (a > 0.9f) { Edge(g, new RectangleF(14, 64, 100, 24), 8, Look.Dim, 1); Fill(g, new RectangleF(24, 74, 44 * Ease((t - 0.6f) / 0.25f) + 2, 4), 2, Look.Ink); } } }
    }
    protected override void Key(Keys k, bool ctrl) { if (k == Keys.Escape) Hide(); }
}

// CHANGES.md says what is new in each version, newest first. After an update people see everything since the version they had.
static class News {
    public class Entry { public string Version; public List<string> Points = new List<string>(); }
    public static List<Entry> All(string dir) {
        List<Entry> r = new List<Entry>(); string f = Path.Combine(dir, "CHANGES.md"); if (!File.Exists(f)) return r; foreach (string s0 in File.ReadAllLines(f)) { string s = s0.Trim(); if (s.StartsWith("## ")) { Entry e = new Entry(); e.Version = Update.Plain(s.Substring(3).Trim()); r.Add(e); } else if (s.StartsWith("- ") && r.Count > 0) r[r.Count - 1].Points.Add(s.Substring(2).Replace("**", "").Replace("`", "").Trim()); }
        r.RemoveAll(delegate(Entry e) { return e.Version == "" || e.Points.Count == 0; }); return r;
    }
    public static List<Entry> Since(string dir, string was) { List<Entry> r = All(dir); if (was == "") return r; r.RemoveAll(delegate(Entry e) { return !Update.Newer(e.Version, was); }); return r; }
}
class NewsWindow : GlassWindow {
    const int WIDE = 480; readonly string dir; List<News.Entry> list = new List<News.Entry>(); int more; public NewsWindow(string dir) : base("WaveDesk news") { this.dir = dir; CloseOnBlur = false; }
    int High(News.Entry e) { int h = 34; foreach (string s in e.Points) h += (int)Tall(s, WIDE - 92, 14) + 7; return h + 14; }
    public bool Start(string was) {
        if (Open) { Hide(); return false; } List<News.Entry> all = News.Since(dir, was); if (all.Count == 0) return false; list = new List<News.Entry>(); int h = 62, room = Screen.PrimaryScreen.WorkingArea.Height - 170; foreach (News.Entry e in all) { int t = High(e); if (list.Count > 0 && h + t > room) break; list.Add(e); h += t; } more = all.Count - list.Count; Present(WIDE, h + 60, true, -1); return true;
    }
    protected override void Draw(Graphics g) {
        Head(g, "What's new"); int y = 58; using (Font f = F(14, false)) using (Brush b = new SolidBrush(Look.Tone(230))) foreach (News.Entry e in list) {
            int h = High(e); Card(g, new RectangleF(20, y, W - 40, h - 10)); TextIn(g, "WaveDesk " + e.Version, new RectangleF(32, y + 8, 240, 24), 14, true, 255, StringAlignment.Near); int q = y + 36; foreach (string s in e.Points) { int t = (int)Tall(s, WIDE - 92, 14); Fill(g, new RectangleF(37, q + 8, 5, 5), 2.4f, Accent); g.DrawString(s, f, b, new RectangleF(50, q, WIDE - 92, t + 4)); q += t + 7; } y += h; }
        y = H - 50; Quiet(g, new Rectangle(12, y, 112, 34), "Take the tour", delegate { Hide(); Program.OpenTour(); }); Quiet(g, new Rectangle(128, y, 116, 34), more > 0 ? "Older versions" : "On the web", delegate { Program.OpenPage("https://github.com/funsparktv-ai/WaveDesk/releases"); }); Button(g, new Rectangle(W - 128, y, 108, 34), "Got it", true, Hide);
    }
    protected override void Key(Keys k, bool ctrl) { if (k == Keys.Escape || k == Keys.Enter) Hide(); }
}
