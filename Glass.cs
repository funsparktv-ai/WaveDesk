// Settings store and the base for WaveDesk's own glass windows (search, game mode, settings).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class Cfg {
    static readonly Dictionary<string, string> v = new Dictionary<string, string>(); static string file;
    public static int Version;   // goes up with every change
    public static void Load(string dir) {
        file = Path.Combine(dir, "settings.txt"); if (!File.Exists(file)) return;
        foreach (string l in File.ReadAllLines(file)) { int i = l.IndexOf('='); if (i > 0) v[l.Substring(0, i).Trim()] = l.Substring(i + 1).Trim(); }
    }
    public static string Get(string k, string d) { string s; return v.TryGetValue(k, out s) ? s : d; }
    public static void Pretend(string k, string s) { v[k] = s; }      // for this run only
    public static bool On(string k, bool d) { return Get(k, d ? "1" : "0") == "1"; }
    public static float Num(string k, float d) { float f; return float.TryParse(Get(k, ""), NumberStyles.Float, CultureInfo.InvariantCulture, out f) ? f : d; }
    public static void Set(string k, string s) {
        v[k] = s.Replace("\r", " ").Replace("\n", " "); Version++;
        List<string> o = new List<string>(); foreach (KeyValuePair<string, string> p in v) o.Add(p.Key + "=" + p.Value); o.Sort();
        try { File.WriteAllLines(file, o.ToArray()); } catch (Exception e) { Program.Log(e); }
    }
    public static void Set(string k, bool b) { Set(k, b ? "1" : "0"); }
    public static void Set(string k, float f) { Set(k, f.ToString("0.###", CultureInfo.InvariantCulture)); }
}

// Windows Forms treats keys sent to a bare window as dialog shortcuts and drops the letters, so take them first.
class Typing : IMessageFilter {
    [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr H; public int M; public IntPtr W, L; public int T; public N.PT P; }
    [DllImport("user32.dll")] static extern bool TranslateMessage(ref MSG m);
    static readonly Dictionary<IntPtr, Action<Message>> to = new Dictionary<IntPtr, Action<Message>>(); static Typing me;
    public static void Watch(IntPtr h, Action<Message> a) { if (me == null) { me = new Typing(); Application.AddMessageFilter(me); } to[h] = a; }
    public bool PreFilterMessage(ref Message m) {
        Action<Message> a; if (m.Msg < 0x100 || m.Msg > 0x109 || !to.TryGetValue(m.HWnd, out a)) return false;
        MSG n = new MSG(); n.H = m.HWnd; n.M = m.Msg; n.W = m.WParam; n.L = m.LParam; TranslateMessage(ref n); a(m); return true;
    }
}

// Movement. It follows the "Animation effects" switch in Windows, so people who turned that off get none.
static class Motion {
    [DllImport("user32.dll")] static extern bool SystemParametersInfo(uint a, uint n, out bool v, uint f); static bool on = true; static readonly System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew(); static int looked = -9999;
    public static bool Off; public static bool On { get { if (Off) return false; int t = Environment.TickCount; if (unchecked(t - looked) > 3000 || looked == -9999) { looked = t; bool v; on = !SystemParametersInfo(0x1042, 0, out v, 0) || v; } return on; } }
    public static double Now { get { return w.Elapsed.TotalSeconds; } }
    public static float Out(float t) { t = Math.Max(0, Math.Min(1, t)); t = 1 - t; return 1 - t * t * t; }                                     // quick, then gentle
    public static float Pop(float t) { t = Math.Max(0, Math.Min(1, t)) - 1; return 1 + 2.4f * t * t * t + 1.4f * t * t; }                  // goes a touch too far, then settles
}

abstract class GlassWindow : NativeWindow {
    public const int MAR = 58; protected int W, H; protected Point At; public bool Open; protected bool CloseOnBlur = true;
    protected static Color Accent { get { return Look.Accent; } } protected virtual bool Plain { get { return false; } } protected virtual bool Shy { get { return false; } } protected virtual bool Slim { get { return false; } }     // Plain: no scene art. Slim: only the right corner
    Bitmap canvas, back, face; IntPtr dib, mem, was; float a; readonly Timer fade = new Timer(), run = new Timer(); double drawn, opened; bool lively; readonly Dictionary<string, float> glide = new Dictionary<string, float>(); protected bool Down; protected Point Mouse; Action<Point> drag; bool moving; Point grab;
    class Zone { public Rectangle R; public Action<Point> Hit; public bool Slide; }
    readonly List<Zone> zones = new List<Zone>();

    protected GlassWindow(string name) {
        CreateParams cp = new CreateParams(); cp.Caption = name; cp.Style = unchecked((int)0x80000000); cp.ExStyle = 0x80000 | 0x8 | 0x80; CreateHandle(cp); Typing.Watch(Handle, delegate(Message m) { WndProc(ref m); });
        fade.Interval = 15; fade.Tick += delegate {
            float st = Motion.On ? 0.085f : 1; a = Open ? Math.Min(1, a + st) : Math.Max(0, a - st * 1.8f); Push();
            if (Open && a >= 1) fade.Stop(); if (!Open && a <= 0) { fade.Stop(); run.Stop(); N.ShowWindow(Handle, 0); Free(); glide.Clear(); Closed(); }
        };
        run.Interval = 15; run.Tick += delegate {      // while something is still moving: the whole window. After that only the drawings on the top edge
            if (!Open) return; if (lively) { Redraw(); return; } if (Plain || !Motion.On) { run.Stop(); return; } if (run.Interval != 45) run.Interval = 45; Compose(true); Push();
        };
    }
    protected abstract void Draw(Graphics g);
    public static bool Testing, FakeCtrl; Point rest; protected virtual void Hover() { }
    protected virtual void Key(Keys k, bool ctrl) { } protected virtual void Typed(char c) { } protected virtual void Closed() { }

    protected Rectangle Beside = Rectangle.Empty;   // open next to this instead of on top of it
    Point Next(int w, int h) {
        Rectangle wa = Screen.PrimaryScreen.WorkingArea; int x = Beside.Right + 16; if (x + w > wa.Right - 8) x = Beside.X - 16 - w; if (x < wa.X + 8) x = Beside.X + Beside.Width / 2 < wa.X + wa.Width / 2 ? wa.Right - w - 12 : wa.X + 12;
        return new Point(x, Math.Max(wa.Y + 10, Math.Min(Beside.Y, wa.Bottom - h - 10)));
    }
    protected void Input(Graphics g, RectangleF r, Field f, string hint, bool on, float px) {
        Fill(g, r, 9, Look.Well); Edge(g, r, 9, on ? Color.FromArgb(120, Look.Ink) : Look.Line, 1); RectangleF t = new RectangleF(r.X + 12, r.Y, r.Width - 24, r.Height); if (f.T == "" && !on) { TextIn(g, hint, t, px, false, 130, StringAlignment.Near); return; }
        if (f.T == "") { TextIn(g, hint, new RectangleF(t.X + 5, t.Y, t.Width - 5, t.Height), px, false, 105, StringAlignment.Near); Fill(g, new RectangleF(t.X + 3, r.Y + r.Height / 2 - px * 0.62f, 1.6f, px * 1.24f), 0.7f, Look.Accent); return; }
        using (Font q = F(px, false)) { float w = g.MeasureString(f.T.Replace(' ', '\u00A0'), q).Width; bool far = on && w > t.Width - 4; if (on && f.All) Fill(g, new RectangleF(t.X, r.Y + 6, Math.Min(w, t.Width), r.Height - 12), 5, Color.FromArgb(90, Accent)); if (far) { g.SetClip(t); TextIn(g, f.T, new RectangleF(t.Right - w - 6, t.Y, w + 4, t.Height), px, false, 255, StringAlignment.Far); g.ResetClip(); } else TextIn(g, f.T, t, px, false, 255, StringAlignment.Near); if (on && !f.All) Fill(g, new RectangleF(far ? t.Right - 2 : Math.Min(t.Right - 2, t.X + w - 3), r.Y + r.Height / 2 - px * 0.62f, 1.6f, px * 1.24f), 0.7f, Look.Accent); }
    }
    protected static float Tall(string s, float w, float px) { using (Bitmap b = new Bitmap(1, 1)) using (Graphics m = Graphics.FromImage(b)) using (Font q = F(px, false)) return m.MeasureString(s, q, (int)w).Height; }
    protected void Present(int w, int h, bool centre, int top) {
        W = w; H = h; Rectangle wa = Screen.PrimaryScreen.WorkingArea; if (centre || !Open) At = new Point(wa.X + (wa.Width - w) / 2, top >= 0 ? top : wa.Y + (wa.Height - h) / 2);
        if (!Open && Beside != Rectangle.Empty) At = Next(w, h); if (!Plain && !moving) At.Y = Math.Max(At.Y, Math.Min(wa.Y + 54, wa.Bottom - h - 6));     // room for whatever sits on top
        if (!Open) { Open = true; a = 0; opened = drawn = Motion.Now; glide.Clear(); Mouse = new Point(-1, -1); rest = Cursor.Position; Redraw(); if (still) return; if (Shy) N.ShowWindow(Handle, 8); else { N.ShowWindow(Handle, 5); N.SetForegroundWindow(Handle); N.SetFocus(Handle); } fade.Start(); } else Redraw();
    }
    bool still; public void Picture(string file, Action<GlassWindow> open) { still = true; open(this); if (canvas != null) canvas.Save(file); Open = false; fade.Stop(); still = false; }
    public void Hide() { if (!Open) return; Open = false; drag = null; fade.Start(); }

    // ---- a window is three layers: the plain panel with its shadow, the scene's drawings, and what you read and click
    protected float Glide(string key, float to) { return Glide(key, to, to); }
    protected float Glide(string key, float to, float from) {      // a number that moves towards where it should be
        float v; if (still || !Motion.On) return to; if (!glide.TryGetValue(key, out v)) v = from; float left = to - v; if (Math.Abs(left) < 0.004f * Math.Max(1, Math.Abs(to))) v = to; else { v += left * step; lively = true; } glide[key] = v; return v;
    }
    float step = 1; protected float Hot(Rectangle r) { return Glide("h" + r.X + "." + r.Y + "." + r.Width, Over(r) ? 1 : 0); } protected float Push(Rectangle r) { return Glide("p" + r.X + "." + r.Y, Down && Over(r) ? 1 : 0); }
    protected static Color Mix(Color a, Color b, float t) { t = Math.Max(0, Math.Min(1, t)); return Color.FromArgb((int)(a.A + (b.A - a.A) * t), (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t)); }
    static void Soft(Graphics g) { g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; }
    void Free() { if (canvas == null) return; canvas.Dispose(); back.Dispose(); face.Dispose(); canvas = back = face = null; N.SelectObject(mem, was); N.DeleteObject(dib); N.DeleteDC(mem); }
    [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc, ref N.BMI b, uint u, out IntPtr bits, IntPtr s, uint o);
    void Make(Size s) {
        Free(); N.BMI b = new N.BMI(); b.Size = 40; b.W = s.Width; b.H = -s.Height; b.Planes = 1; b.Bits = 32; IntPtr px; mem = N.CreateCompatibleDC(IntPtr.Zero); dib = CreateDIBSection(mem, ref b, 0, out px, IntPtr.Zero, 0); was = N.SelectObject(mem, dib);
        canvas = new Bitmap(s.Width, s.Height, s.Width * 4, PixelFormat.Format32bppPArgb, px); back = new Bitmap(s.Width, s.Height, PixelFormat.Format32bppPArgb); face = new Bitmap(s.Width, s.Height, PixelFormat.Format32bppPArgb);      // the screen reads the canvas directly, without a copy
        using (Graphics g = Graphics.FromImage(back)) { Soft(g); RectangleF r = new RectangleF(MAR, MAR, W - 1, H - 1);
            for (int i = 24; i > 0; i -= 2) { RectangleF q = r; q.Inflate(i, i); q.Offset(0, 8); using (GraphicsPath p = Panel2.Round(q, 18 + i)) using (Brush k = new SolidBrush(Color.FromArgb(7, 0, 0, 0))) using (Region o = new Region(p)) using (GraphicsPath u = Panel2.Round(r, 18)) { o.Exclude(u); g.FillRegion(k, o); } }
            using (GraphicsPath p = Panel2.Round(r, 18)) using (Brush k = new SolidBrush(Look.Base)) using (Pen e = new Pen(Color.FromArgb(34, 255, 255, 255))) { g.FillPath(k, p); g.DrawPath(e, p); } }
    }
    protected void Redraw() {
        if (!Open) return; zones.Clear(); Size s = new Size(W + MAR * 2, H + MAR * 2); if (canvas == null || canvas.Size != s) Make(s);
        double now = Motion.Now; step = 1 - (float)Math.Exp(-Math.Min(0.05, now - drawn) * 17); drawn = now; lively = false; Look.Scene = Back.Now.Scene == "picture" || Back.Now.Scene == "plain" ? "waves" : Back.Now.Scene;
        using (Graphics g = Graphics.FromImage(face)) { g.Clear(Color.Transparent); Soft(g); g.TranslateTransform(MAR, MAR); Draw(g); } Compose(false); Push(); if (!still && (lively || !Plain)) { if (lively) run.Interval = 15; run.Start(); }
    }
    void Compose(bool top) {      // top: only the strip where the drawings are
        if (canvas == null) return; using (Graphics g = Graphics.FromImage(canvas)) {
            Rectangle all = new Rectangle(0, 0, canvas.Width, top ? Math.Min(canvas.Height, MAR + 34) : canvas.Height); g.SetClip(all); g.CompositingMode = CompositingMode.SourceCopy; g.DrawImage(back, all, all, GraphicsUnit.Pixel); g.CompositingMode = CompositingMode.SourceOver;
            if (!Plain) { Soft(g); RectangleF r = new RectangleF(MAR, MAR, W - 1, H - 1); Decor.T = still || !Motion.On ? 1.2f : (float)Motion.Now; Decor.Up = still || !Motion.On ? 1 : (float)((Motion.Now - opened - 0.10) / 0.42); GraphicsState q = g.Save(); g.SetClip(new RectangleF(0, 0, canvas.Width, MAR + 0.5f), CombineMode.Intersect); Decor.Behind(g, Look.Scene, r.X, r.Right, r.Y); g.Restore(q); Decor.Over(g, Look.Scene, r.X, r.Right, r.Y, Slim); }
            g.DrawImage(face, all, all, GraphicsUnit.Pixel); }
    }
    public void PaintOn(Graphics g) { if (Open && canvas != null) g.DrawImage(canvas, At.X - MAR, At.Y - MAR, canvas.Width, canvas.Height); }
    void Push() {
        if (canvas == null || still) return; IntPtr sc = N.GetDC(IntPtr.Zero); float e = Motion.Out(a);
        N.PT p, z; p.X = At.X - MAR; p.Y = At.Y - MAR + (int)((1 - e) * (Open ? 26 : 12)); z.X = z.Y = 0; N.SZ s; s.W = canvas.Width; s.H = canvas.Height; N.BLEND b; b.Op = 0; b.Flags = 0; b.Alpha = (byte)(255 * e); b.Format = 1;
        N.UpdateLayeredWindow(Handle, sc, ref p, ref s, mem, ref z, 0, ref b, 2); N.ReleaseDC(IntPtr.Zero, sc);
    }

    // ---- small drawing kit; every control registers where it can be clicked
    protected static Font F(float px, bool bold) { return Look.Text(px, bold); }
    protected void Text(Graphics g, string s, float x, float y, float px, bool bold, int alpha) { using (Font f = F(px, bold)) using (Brush b = new SolidBrush(Look.Tone(alpha))) g.DrawString(s, f, b, x, y); }
    protected void TextIn(Graphics g, string s, RectangleF r, float px, bool bold, int alpha, StringAlignment al) {
        using (Font f = F(px, bold)) using (Brush b = new SolidBrush(Look.Tone(alpha))) using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap)) { sf.Alignment = al; sf.LineAlignment = StringAlignment.Center; sf.Trimming = StringTrimming.EllipsisCharacter; g.DrawString(s, f, b, r, sf); }
    }
    protected void Glyph(Graphics g, string s, RectangleF r, float px, int alpha) { using (Font f = Faces.Face("Segoe Fluent Icons", "Segoe MDL2 Assets", px)) using (Brush b = new SolidBrush(Look.Tone(alpha))) using (StringFormat sf = new StringFormat()) { sf.Alignment = sf.LineAlignment = StringAlignment.Center; g.DrawString(s, f, b, r, sf); } }
    protected void Fill(Graphics g, RectangleF r, float q, Color c) { using (GraphicsPath p = Panel2.Round(r, Math.Min(q, Math.Min(r.Width, r.Height) / 2 - 0.1f))) using (Brush b = new SolidBrush(c)) g.FillPath(b, p); }
    protected void Click(Rectangle r, Action<Point> hit) { Zone z = new Zone(); z.R = r; z.Hit = hit; zones.Add(z); }
    protected bool Over(Rectangle r) { return r.Contains(Mouse); }
    protected void Say(Graphics g, string s, RectangleF r, float px, bool bold, Color c, StringAlignment al) { using (Font f = F(px, bold)) using (Brush b = new SolidBrush(c)) using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap)) { sf.Alignment = al; sf.LineAlignment = StringAlignment.Center; sf.Trimming = StringTrimming.EllipsisCharacter; g.DrawString(s, f, b, r, sf); } }
    protected void Edge(Graphics g, RectangleF r, float q, Color c, float w) { using (GraphicsPath p = Panel2.Round(new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1), q)) using (Pen e = new Pen(c, w)) g.DrawPath(e, p); }
    protected void Card(Graphics g, RectangleF r) { Fill(g, r, 12, Look.Raised); Edge(g, r, 12, Look.Line, 1); }
    protected void Head(Graphics g, string title) {
        using (Font f = Look.Title(20)) using (Brush b = new SolidBrush(Look.Ink)) g.DrawString(title, f, b, 20, 17); Rectangle x = new Rectangle(W - 44, 16, 28, 28); float hx = Hot(x); if (hx > 0.01f) Fill(g, x, 8, Color.FromArgb((int)(255 * hx), Look.Lit)); Glyph(g, "\uE711", x, 11, Over(x) ? 255 : 180); Click(x, delegate { Hide(); });
    }
    protected void Step(Graphics g, int n) { TextIn(g, "Step " + n + " of 3", new RectangleF(W - 240, 17, 104, 26), 13, false, 180, StringAlignment.Far); }
    protected void Switch(Graphics g, float x, float y, bool on) { float k = Glide("s" + (int)x + "." + (int)y, on ? 1 : 0), wide = 14 + 5 * 4 * k * (1 - k); RectangleF t = new RectangleF(x, y, 36, 20); Fill(g, t, 10, Mix(Look.Track, Accent, k)); Fill(g, new RectangleF(t.X + 3 + 16 * k - (wide - 14) / 2, t.Y + 3, wide, 14), 7, Mix(Look.Dim, Look.Dark, k)); }      // the knob stretches a little on its way
    protected void Toggle(Graphics g, int x, int y, int w, string label, bool on, Action<bool> set) {
        Rectangle all = new Rectangle(x, y, w, 36); float ha = Hot(all); if (ha > 0.01f) Fill(g, all, 8, Color.FromArgb((int)(12 * ha), 255, 255, 255)); TextIn(g, label, new RectangleF(x + 8, y, w - 60, 36), 14, false, 255, StringAlignment.Near); Switch(g, x + w - 44, y + 8, on); Click(all, delegate { set(!on); Redraw(); });
    }
    protected void Slider(Graphics g, int x, int y, int w, string label, string shown, float v, Action<float> set) {      // 48 tall
        if (label != "") { TextIn(g, label, new RectangleF(x, y, w - 60, 24), 14, false, 255, StringAlignment.Near); TextIn(g, shown, new RectangleF(x + w - 80, y, 80, 24), 13, false, 180, StringAlignment.Far); }
        v = Math.Max(0, Math.Min(1, v)); if (drag == null) v = Glide("v" + x + "." + y, v); else glide["v" + x + "." + y] = v; int l = x + 2, n = w - 4; float ty = y + 32; Fill(g, new RectangleF(l, ty, n, 4), 2, Look.Track); if (v > 0.02f) Fill(g, new RectangleF(l, ty, n * v, 4), 2, Accent); float kr = 7 + 2 * Hot(new Rectangle(l - 8, y + 20, n + 16, 28)); Fill(g, new RectangleF(l + n * v - kr, ty + 2 - kr, kr * 2, kr * 2), kr, Look.Ink); Slide(new Rectangle(l - 8, y + 20, n + 16, 28), delegate(Point p) { set(Math.Max(0, Math.Min(1, (p.X - l) / (float)n))); Redraw(); });
    }
    protected void Choice(Graphics g, Rectangle r, string[] names, int on, Action<int> pick, float px) {      // one of a few, side by side
        Fill(g, r, 10, Look.Well); float w = (r.Width - 6) / (float)names.Length; if (on >= 0) { RectangleF q = new RectangleF(r.X + 3 + Glide("c" + r.X + "." + r.Y, on) * w, r.Y + 3, w, r.Height - 6); Fill(g, q, 7, Look.Lit); Edge(g, q, 7, Look.Line, 1); }      // the marker slides across
        for (int i = 0; i < names.Length; i++) { int n = i; Rectangle q = new Rectangle((int)(r.X + 3 + i * w), r.Y + 3, (int)w, r.Height - 6); Say(g, names[i], q, px, i == on, Mix(Look.Dim, Look.Ink, i == on ? 1 : Hot(q)), StringAlignment.Center); Click(q, delegate { pick(n); Redraw(); }); }
    }
    protected void Mark(Graphics g, string s, RectangleF r, float px, Color c) { using (Font f = Faces.Face("Segoe Fluent Icons", "Segoe MDL2 Assets", px)) using (Brush b = new SolidBrush(c)) using (StringFormat sf = new StringFormat()) { sf.Alignment = sf.LineAlignment = StringAlignment.Center; g.DrawString(s, f, b, r, sf); } }
    protected void Check(Graphics g, float x, float y, bool on, bool over, bool round) { RectangleF r = new RectangleF(x, y, 18, 18); float q = round ? 9 : 5; float k = Glide("k" + (int)x + "." + (int)y, on ? 1 : 0); if (on || k > 0.05f) { if (k < 0.98f) { Fill(g, r, q, Look.Well); Edge(g, r, q, Look.Track, 1.4f); } float z = 9 * Motion.Pop(k); if (z > 0.6f) Fill(g, new RectangleF(x + 9 - z, y + 9 - z, z * 2, z * 2), q, Accent); if (k > 0.4f) Mark(g, "\uE73E", r, 11 * k, Look.Dark); } else { Fill(g, r, q, over ? Look.Lit : Look.Well); Edge(g, r, q, Look.Track, 1.4f); } }
    protected void Rule(Graphics g, int x, int y, int w) { using (Pen p = new Pen(Look.Line)) g.DrawLine(p, x, y, x + w, y); }
    // a small picture of where widgets sit on this screen, each with its own sign
    protected void Mini(Graphics g, RectangleF r, List<Widget> all, int cols, int rows) {
        int low = 1; foreach (Widget x in all) low = Math.Max(low, x.Row + x.CH); rows = Math.Max(Math.Min(3, rows), Math.Min(rows, low)); float u = Math.Min(r.Width / cols, r.Height / rows), x0 = r.X + (r.Width - u * cols) / 2, y0 = r.Y + (r.Height - u * rows) / 2;
        if (all.Count == 0) { Glyph(g, "\uE710", r, 20, 180); return; }
        foreach (Widget x in all) { float[] c4 = Widget.TintOf(x.Tint); bool own = c4[3] > 0 && x.Tint != "dark"; Color c = own ? Color.FromArgb(235, (int)(c4[0] * 255), (int)(c4[1] * 255), (int)(c4[2] * 255)) : Color.FromArgb(x.Tint == "none" ? 34 : 62, 255, 255, 255);
            RectangleF q = new RectangleF(x0 + x.Col * u, y0 + x.Row * u, x.CW * u - 2, x.CH * u - 2); Fill(g, q, Math.Min(5, u * 0.24f), c); if (u >= 11) Glyph(g, x.Info.Glyph, q, Math.Min(16, u * (x.CH == 2 ? 0.8f : 0.58f)), own ? 255 : 225); }
    }
    protected void SetTiles(Graphics g, int x, int y, int w, int h, int gap, int across, Action picked) {
        for (int i = 0; i < Sets.All.Length; i++) { Sets.Set s = Sets.All[i]; Rectangle r = new Rectangle(x + i % across * (w + gap), y + i / across * (h + gap), w, h); bool on = Program.Desk.Showing(s); Fill(g, r, 10, on ? Look.Lit : Mix(Look.Raised, Look.Lit, Hot(r))); Edge(g, r, 10, on ? Accent : Look.Line, on ? 1.5f : 1);
            Mini(g, new RectangleF(r.X + 10, r.Y + 10, r.Width - 20, r.Height - 62), Wall.Plan(s, 6, 3), 6, 3); TextIn(g, s.Name, new RectangleF(r.X + 6, r.Bottom - 48, r.Width - 12, 22), 14, true, 255, StringAlignment.Center); TextIn(g, s.About, new RectangleF(r.X + 4, r.Bottom - 27, r.Width - 8, 20), 12, false, 180, StringAlignment.Center);
            Click(r, delegate { Program.Desk.Use(s); if (picked != null) picked(); Redraw(); }); }
    }
    protected void Quiet(Graphics g, Rectangle r, string s, Action hit) { float h = Hot(r); if (h > 0.01f) Fill(g, r, 8, Color.FromArgb((int)(16 * h), 255, 255, 255)); Say(g, s, r, 13.5f, false, Mix(Look.Dim, Look.Ink, h), StringAlignment.Center); Click(r, delegate { hit(); }); }
    protected void Slide(Rectangle r, Action<Point> set) { Zone z = new Zone(); z.R = r; z.Slide = true; z.Hit = set; zones.Add(z); }
    protected void Button(Graphics g, Rectangle r, string s, bool main, Action hit) {
        float h = Hot(r), d = Push(r) * 1.6f; RectangleF b = new RectangleF(r.X + d, r.Y + d * 0.7f, r.Width - d * 2, r.Height - d * 1.4f); Fill(g, b, 9, main ? Mix(Look.Ink, Color.White, h) : Mix(Look.Raised, Look.Lit, h)); if (!main) Edge(g, b, 9, Look.Line, 1); Say(g, s, b, 14, true, main ? Look.Dark : Look.Ink, StringAlignment.Center); Click(r, delegate { hit(); });
    }

    protected override void WndProc(ref Message m) {
        try {
            int lx = (short)(m.LParam.ToInt64() & 0xffff) - MAR, ly = (short)((m.LParam.ToInt64() >> 16) & 0xffff) - MAR;
            switch (m.Msg) {
                case 0x87: m.Result = (IntPtr)0x87; return;                             // we want every key
                case 0x20: Cursor.Current = Cursors.Arrow; m.Result = (IntPtr)1; return;
                case 0x200: Point real = Cursor.Position; if (real == rest && drag == null && !moving) return; rest = real;     // Windows also sends this when a window appears under a still mouse
                    Point was = Mouse; Mouse = new Point(lx, ly); if (Down && ((int)m.WParam.ToInt64() & 1) == 0) Down = false; Hover();
                    if (drag != null) drag(Mouse); else if (moving) { At = new Point(At.X + lx - grab.X, At.Y + ly - grab.Y); Mouse = grab; Push(); }
                    else { string b = Under(was), c = Under(Mouse); if (b != c) Redraw(); } return;
                case 0x201: Mouse = new Point(lx, ly); Down = true; Redraw(); for (int i = zones.Count - 1; i >= 0; i--) if (zones[i].R.Contains(Mouse)) { if (zones[i].Slide) { drag = zones[i].Hit; N.SetCapture(Handle); drag(Mouse); } return; }
                    if (ly < 54 && ly > -MAR) { moving = true; grab = Mouse; N.SetCapture(Handle); } return;
                case 0x202: Mouse = new Point(lx, ly); if (Down) { Down = false; Redraw(); } if (drag != null || moving) { drag = null; moving = false; N.ReleaseCapture(); return; }
                    for (int i = zones.Count - 1; i >= 0; i--) if (zones[i].R.Contains(Mouse) && !zones[i].Slide) { zones[i].Hit(Mouse); return; } return;
                case 0x100: case 0x104: Key((Keys)(int)m.WParam, FakeCtrl || (N.GetAsyncKeyState(0x11) & 0x8000) != 0); return;
                case 0x102: Typed((char)(int)m.WParam); return;
                case 0x106: return;                                                   // no system beep for Alt+key
                case 0x6: if (((int)m.WParam.ToInt64() & 0xffff) == 0 && CloseOnBlur && !Testing) Hide(); break;
            }
        } catch (Exception e) { Program.Log(e); }
        base.WndProc(ref m);
    }
    string Under(Point p) { for (int i = zones.Count - 1; i >= 0; i--) if (zones[i].R.Contains(p)) return zones[i].R.ToString(); return ""; }
}

// A short message with a way back. It never takes the keyboard.
class Toast : GlassWindow {
    readonly Timer gone = new Timer(); string text = ""; public Toast() : base("WaveDesk message") { CloseOnBlur = false; gone.Interval = 8000; gone.Tick += delegate { gone.Stop(); Hide(); }; }
    protected override bool Plain { get { return true; } } protected override bool Shy { get { return true; } }
    public void Show(string s) { text = s; gone.Stop(); gone.Start(); Rectangle wa = Screen.PrimaryScreen.WorkingArea; Hide(); Present(340, 52, true, wa.Bottom - 178); }
    protected override void Draw(Graphics g) { TextIn(g, text, new RectangleF(16, 0, 220, H), 14, false, 255, StringAlignment.Near); Button(g, new Rectangle(W - 92, 9, 80, 34), "Undo", false, delegate { Hide(); Program.Desk.Undo(); }); }
}
