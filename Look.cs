// How WaveDesk's own windows look: plain charcoal, one accent from the scene, and a few small things from that scene sitting on the window's top edge.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

static class Look {
    public static readonly Color Base = Color.FromArgb(23, 23, 25), Well = Color.FromArgb(16, 16, 18), Raised = Color.FromArgb(33, 33, 36), Lit = Color.FromArgb(45, 45, 49), Track = Color.FromArgb(62, 62, 67), Line = Color.FromArgb(22, 255, 255, 255);
    public static readonly Color Ink = Color.FromArgb(238, 236, 231), Dim = Color.FromArgb(168, 166, 161), Mute = Color.FromArgb(133, 131, 127), Dark = Color.FromArgb(23, 23, 25), Bad = Color.FromArgb(229, 104, 100), Good = Color.FromArgb(104, 196, 146);
    public static Color Tone(int a) { return a >= 235 ? Ink : a >= 175 ? Dim : Mute; }      // three kinds of text, no more
    public static string Scene = "waves";
    public static Color Accent { get { return Scene == "anime" ? Color.FromArgb(255, 164, 184) : Scene == "gaming" ? Color.FromArgb(92, 214, 230) : Scene == "chill" ? Color.FromArgb(156, 211, 197) : Scene == "lofi" ? Color.FromArgb(241, 173, 112) : Color.FromArgb(255, 158, 124); } }
    static bool? variable; static bool Var { get { if (variable == null) using (Font f = new Font("Segoe UI Variable Text", 12)) variable = f.Name == "Segoe UI Variable Text"; return variable.Value; } }
    public static Font Text(float px, bool strong) { return new Font(Var ? (strong ? "Segoe UI Variable Text Semibold" : "Segoe UI Variable Text") : strong ? "Segoe UI Semibold" : "Segoe UI", px, GraphicsUnit.Pixel); }
    public static Font Title(float px) { return new Font(Var ? "Segoe UI Variable Display Semib" : "Segoe UI Semibold", px, GraphicsUnit.Pixel); }
    public static GraphicsPath Round(RectangleF r, float q) { GraphicsPath p = new GraphicsPath(); q = Math.Max(0.1f, Math.Min(q, Math.Min(r.Width, r.Height) / 2 - 0.05f)) * 2; p.AddArc(r.X, r.Y, q, q, 180, 90); p.AddArc(r.Right - q, r.Y, q, q, 270, 90); p.AddArc(r.Right - q, r.Bottom - q, q, q, 0, 90); p.AddArc(r.X, r.Bottom - q, q, q, 90, 90); p.CloseFigure(); return p; }
}

// The small drawings. (0, 0) is a point on the window's top edge, and up is negative.
static class Decor {
    public static float T = 1.2f, Up = 1;      // seconds, and how far the drawings have climbed into place
    static float Wave(float speed, float shift) { return (float)Math.Sin(T * speed + shift); }
    static float Rise(float late) { float t = Math.Max(0, Math.Min(1, Up * 1.25f - late)); t -= 1; return (1 - (1 + 2.4f * t * t * t + 1.4f * t * t)) * 58; }
    static Color H(int rgb) { return Color.FromArgb(255, rgb >> 16 & 255, rgb >> 8 & 255, rgb & 255); }
    static void Oval(Graphics g, int c, float x, float y, float w, float h) { using (Brush b = new SolidBrush(H(c))) g.FillEllipse(b, x - w / 2, y - h / 2, w, h); }
    static void Poly(Graphics g, int c, params float[] v) { PointF[] p = new PointF[v.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = new PointF(v[i * 2], v[i * 2 + 1]); using (Brush b = new SolidBrush(H(c))) using (Pen e = new Pen(H(c), 1.2f)) { e.LineJoin = LineJoin.Round; g.FillPolygon(b, p); g.DrawPolygon(e, p); } }
    static void Bar(Graphics g, int c, float x, float y, float w, float h, float r) { using (GraphicsPath p = Look.Round(new RectangleF(x, y, w, h), r)) using (Brush b = new SolidBrush(H(c))) g.FillPath(b, p); }
    static Pen P(int c, float w) { Pen p = new Pen(H(c), w); p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round; return p; }
    static void Curve(Graphics g, int c, float w, float a, float b, float d, float e, float f, float h, float i, float j) { using (Pen p = P(c, w)) g.DrawBezier(p, a, b, d, e, f, h, i, j); }

    // behind: things that rise from behind the window. over: things that stand on it.
    public static void Behind(Graphics g, string scene, float left, float right, float y) {
        GraphicsState s = g.Save(); g.TranslateTransform(right - 112, y + Rise(0)); if (scene == "chill") Moon(g); if (scene == "gaming") Sun(g); g.Restore(s);
    }
    public static void Over(Graphics g, string scene, float left, float right, float y, bool small) {
        GraphicsState s = g.Save(); if (Up < 1) g.SetClip(new RectangleF(0, 0, right + 60, y + (Up > 0.7f ? 60 : 1)), CombineMode.Intersect); g.TranslateTransform(right - 112, y + (scene == "anime" ? 0 : Rise(0))); if (scene == "lofi") Cat(g); else if (scene == "anime") { g.TranslateTransform(112 + Rise(0) * 1.6f, 0); Branch(g); } else if (scene != "chill" && scene != "gaming") Boat(g); g.Restore(s);
        if (small) return; s = g.Save(); if (Up < 1) g.SetClip(new RectangleF(0, 0, right + 60, y + 2.6f), CombineMode.Intersect); g.TranslateTransform(left + 56, y + Rise(0.22f)); if (scene == "lofi") Mug(g); else if (scene == "chill") Pines(g); else if (scene == "gaming") Sprites(g); else if (scene == "anime") Cloud(g); else Lighthouse(g); g.Restore(s);
    }
    public static void Shelf(Graphics g, float x, float y, float step) {      // one thing from every scene in a row, for the installer
        Action<Graphics>[] a = { Lighthouse, Boat, Pines, Sprites, Mug, Cat }; for (int i = 0; i < a.Length; i++) { GraphicsState s = g.Save(); g.TranslateTransform(x + i * step, y); if (Up < 1) { g.SetClip(new RectangleF(-step, -90, step * 2, 90)); g.TranslateTransform(0, Rise(i * 0.05f)); } a[i](g); g.Restore(s); }
    }

    static void Cat(Graphics g) {
        float w = Wave(1.7f, 0) * 5 + Wave(3.1f, 1) * 1.2f; Curve(g, 0xC98349, 6.5f, 13, -5, 26, -4, 27 + w * 0.5f, 12, 21 + w, 22 - Math.Abs(w) * 0.25f); Curve(g, 0xF2E3CE, 6.5f, 22.4f + w * 0.86f, 17.6f, 22 + w * 0.92f, 19.5f, 21.5f + w * 0.97f, 21 - Math.Abs(w) * 0.2f, 21 + w, 22 - Math.Abs(w) * 0.25f); float blink = T % 4.6f, ear = Math.Max(0, 1 - Math.Abs(T % 7.3f - 3) * 9) * 2.4f; bool shut = blink < 0.16f || (blink > 0.34f && blink < 0.46f);      // tail over the edge
        using (GraphicsPath p = new GraphicsPath()) { p.AddBezier(-17, 0, -19, -20, -10, -31, 0, -31); p.AddBezier(0, -31, 10, -31, 19, -20, 17, 0); p.CloseFigure(); using (Brush b = new SolidBrush(H(0xE3A063))) g.FillPath(b, p); }
        using (Pen p = P(0xC98349, 2.2f)) { g.DrawLine(p, -15.2f, -15, -10.5f, -14); g.DrawLine(p, -15.8f, -9.5f, -11.5f, -9); g.DrawLine(p, 15.2f, -15, 10.5f, -14); g.DrawLine(p, 15.8f, -9.5f, 11.5f, -9); }
        Oval(g, 0xF2E3CE, 0, -10, 14, 19); Poly(g, 0xE3A063, -13, -35, -12.5f, -50, -3, -43); Poly(g, 0xE3A063, 13, -35, 12.5f + ear, -50 + ear * 0.6f, 3, -43); Poly(g, 0xE8978B, -10.8f, -40, -10.6f, -46.4f, -6, -43); Poly(g, 0xE8978B, 10.8f, -40, 10.6f + ear * 0.8f, -46.4f + ear * 0.5f, 6, -43);
        Oval(g, 0xE3A063, 0, -34, 30, 23); Oval(g, 0xF2E3CE, 0, -28.8f, 14, 9.5f); using (Pen p = P(0xC98349, 1.9f)) { g.DrawLine(p, 0, -44, 0, -40.6f); g.DrawLine(p, -4.2f, -43.2f, -3.7f, -40.6f); g.DrawLine(p, 4.2f, -43.2f, 3.7f, -40.6f); }
        using (Pen p = P(0x3A2A24, 1.5f)) { if (shut) { g.DrawArc(p, -10, -36.5f, 5.6f, 4.6f, 200, 140); g.DrawArc(p, 4.4f, -36.5f, 5.6f, 4.6f, 200, 140); } g.DrawArc(p, -3.6f, -30.4f, 3.6f, 3.2f, 20, 140); g.DrawArc(p, 0, -30.4f, 3.6f, 3.2f, 20, 140); } if (!shut) { Oval(g, 0x3A2A24, -7.2f, -34.6f, 4.4f, 5.4f); Oval(g, 0x3A2A24, 7.2f, -34.6f, 4.4f, 5.4f); Oval(g, 0xFFFFFF, -6.4f, -35.8f, 1.5f, 1.7f); Oval(g, 0xFFFFFF, 8, -35.8f, 1.5f, 1.7f); } Poly(g, 0xD9776C, -1.5f, -31.2f, 1.5f, -31.2f, 0, -29.8f);
        Oval(g, 0xF2E3CE, -6, -0.5f, 9.5f, 6.5f); Oval(g, 0xF2E3CE, 6, -0.5f, 9.5f, 6.5f);
    }
    static void Mug(Graphics g) {
        Bar(g, 0x5F8F8A, -23, -6, 46, 6, 1.6f); Bar(g, 0xEDE6D8, 18, -4.6f, 5, 3.2f, 0.5f); Bar(g, 0xC9695A, -20, -12, 41, 6, 1.6f); Bar(g, 0xEDE6D8, -20, -10.6f, 4.5f, 3.2f, 0.5f);
        using (Pen p = P(0xEDE6D8, 2.8f)) g.DrawArc(p, 5, -25.5f, 10, 9.5f, -80, 170); Bar(g, 0xEDE6D8, -11, -29, 20, 17, 4.5f); Bar(g, 0xEDE6D8, -11, -29, 20, 8, 1.5f); Bar(g, 0xE0A15F, -11, -21.5f, 20, 3.4f, 0.1f); Oval(g, 0x6B4433, -1, -28.6f, 16.5f, 3.4f);
        using (Pen p = new Pen(Color.FromArgb(120, 238, 236, 231), 1.7f)) { p.StartCap = p.EndCap = LineCap.Round; float a = Wave(2.1f, 0) * 3, b = Wave(2.1f, 1.7f) * 3; g.DrawBezier(p, -5, -33, -9 - a, -38, -1 + a, -41, -5 + b, -47); g.DrawBezier(p, 2.5f, -33, -1 - b, -37, 6 + b, -40, 3 + a, -45); }
    }
    static void Moon(Graphics g) { Oval(g, 0xEFEBDC, 0, -13, 50, 50); Oval(g, 0xDDD7C3, -9, -22, 10, 9); Oval(g, 0xDDD7C3, 8, -15, 13, 12); Oval(g, 0xDDD7C3, 5, -30, 6, 5); Oval(g, 0xDDD7C3, -13, -8, 5, 5); float d = Wave(0.5f, 0) * 6; Bar(g, 0x9CC4BF, -36 + d, -11, 44, 4, 2); Bar(g, 0xBFD9D3, -10 - d, -18.5f, 44, 3.4f, 1.7f); }
    static void Pine(Graphics g, float x, float h, int a, int b) { Bar(g, 0x6B4E3D, x - 1.6f, -5, 3.2f, 5.5f, 0.4f); for (int i = 0; i < 3; i++) { float y = -4 - h * 0.27f * i, w = h * (0.30f - 0.065f * i), t = y - h * 0.42f; Poly(g, a, x - w, y, x + w, y, x, t); Poly(g, b, x, y, x + w, y, x, t); } }
    static void Pines(Graphics g) { Pine(g, 20, 30, 0x3F7F78, 0x336B66); Pine(g, -19, 38, 0x3F7F78, 0x336B66); Pine(g, 1, 50, 0x5AA095, 0x468A80); foreach (float[] f in new float[][] { new float[] { -33, -20 }, new float[] { 34, -27 }, new float[] { 13, -48 } }) { float z = 1.6f + 1.6f * Math.Abs(Wave(1.3f, f[0])); Oval(g, 0xF6D987, f[0] + Wave(0.9f, f[1]) * 3, f[1] + Wave(1.1f, f[0]) * 2, z, z); } }
    static void Sun(Graphics g) {
        GraphicsState s = g.Save(); for (int i = 0; i < 4; i++) g.ExcludeClip(new RectangleF(-40, -20 + i * 5, 80, 1 + i * 0.5f).Snap()); using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(-31, -41, 62, 64), H(0xFFD95E), H(0xFF5FA2), 90f)) { b.InterpolationColors = Mix(); g.FillEllipse(b, -31, -40, 62, 62); } g.Restore(s);
    }
    static ColorBlend Mix() { ColorBlend m = new ColorBlend(3); m.Colors = new Color[] { H(0xFFD95E), H(0xFF6A92), H(0xFF5FA2) }; m.Positions = new float[] { 0, 0.6f, 1 }; return m; }
    static Rectangle Snap(this RectangleF r) { return new Rectangle((int)r.X, (int)Math.Round(r.Y), (int)r.Width, Math.Max(1, (int)Math.Round(r.Height))); }
    static void Pixels(Graphics g, float x, float y, float s, int c, int d, params string[] rows) { SmoothingMode m = g.SmoothingMode; g.SmoothingMode = SmoothingMode.None; for (int r = 0; r < rows.Length; r++) for (int k = 0; k < rows[r].Length; k++) { char q = rows[r][k]; if (q == '.') continue; using (Brush b = new SolidBrush(q == '#' ? H(c) : q == 'o' ? H(d) : q == 'w' ? H(0xFFFFFF) : H(0x17171A))) g.FillRectangle(b, x + k * s, y + r * s, s, s); } g.SmoothingMode = m; }
    static void Sprites(Graphics g) {      // moves in whole pixels, like the games it comes from
        int hop = T % 1.6f < 0.4f ? 3 : 0, turn = (int)(T * 5) % 6; bool beat = T % 1.1f < 0.22f;
        Pixels(g, -34, -27 - hop, 3, 0x5CD6E6, 0x35A3BC, "...####...", "..######..", ".#w####w#.", ".#wx##wx#.", "##########", "##########", "o########o", "o########o", ".oo####oo."); Pixels(g, 4, -25 - (beat ? 2 : 0), 3, 0xFF6F9F, beat ? 0xFF6F9F : 0xD94B7E, ".##.##.", "#w#####", "#######", ".#####.", "..o#o..", "...o...");
        if (turn == 2) Pixels(g, 34.5f, -22, 3, 0xE0A233, 0xE0A233, "#", "#", "#", "#", "#"); else if (turn == 1 || turn == 3) Pixels(g, 33, -22, 3, 0xFFD15C, 0xE0A233, "##", "#o", "#o", "#o", "##"); else Pixels(g, 30, -22, 3, 0xFFD15C, 0xE0A233, ".##.", "#wo#", "##o#", "##o#", ".##.");
    }
    static void Flower(Graphics g, float x, float y, float r, float turn, int c) { GraphicsState s = g.Save(); g.TranslateTransform(x, y); g.RotateTransform(turn); for (int i = 0; i < 5; i++) { Oval(g, c, 0, -r * 0.62f, r * 0.92f, r * 1.05f); g.RotateTransform(72); } Oval(g, 0xE8708F, 0, 0, r * 0.62f, r * 0.62f); Oval(g, 0xFFE3A3, 0, 0, r * 0.28f, r * 0.28f); g.Restore(s); }
    static void Branch(Graphics g) {      // hangs in from the right corner
        GraphicsState all = g.Save(); g.TranslateTransform(34, -30); g.RotateTransform(Wave(0.9f, 0) * 1.7f + Wave(2.2f, 1) * 0.5f); g.TranslateTransform(-34, 30);
        Curve(g, 0x6E4A45, 5, 34, -30, 14, -32, -16, -20, -44, -23); Curve(g, 0x6E4A45, 3.2f, -8, -23, -24, -14, -34, -4, -56, -7); Curve(g, 0x6E4A45, 3, 8, -28, -2, -38, -18, -40, -32, -39); Curve(g, 0x6E4A45, 2.4f, -44, -23, -56, -24, -66, -28, -78, -26); Curve(g, 0x6E4A45, 3, 18, -29, 16, -10, 8, 2, -4, 12);
        float[][] f = { new float[] { 10, -34, 9.5f, 10, 0xFFC1CF }, new float[] { -12, -20, 10, 40, 0xFFD6DF }, new float[] { -31, -39, 8, 0, 0xFFD6DF }, new float[] { -40, -22, 9.5f, 25, 0xFFB3C6 }, new float[] { -57, -7, 8.5f, 50, 0xFFC1CF }, new float[] { -78, -26, 6.5f, 15, 0xFFD6DF }, new float[] { -4, 12, 8.5f, 30, 0xFFC1CF }, new float[] { 12, -8, 7.5f, 60, 0xFFD6DF }, new float[] { -27, -9, 6.5f, 5, 0xFFD6DF }, new float[] { 25, -24, 8, 35, 0xFFB3C6 } };
        foreach (float[] q in f) Flower(g, q[0], q[1], q[2], q[3], (int)q[4]); g.Restore(all);
        for (int i = 0; i < 4; i++) { float t = (T * 0.16f + i * 0.27f) % 1, x = -18 - i * 24 - t * 34 + Wave(2, i) * 4, y = -26 + t * 62; g.SmoothingMode = SmoothingMode.AntiAlias; GraphicsState f1 = g.Save(); g.TranslateTransform(x, y); g.RotateTransform(t * 300 + i * 50); using (Brush b = new SolidBrush(Color.FromArgb((int)(255 * Math.Min(1, Math.Min(t * 6, (1 - t) * 4))), 255, 193, 207))) g.FillEllipse(b, -3.5f, -2, 7, 4); g.Restore(f1); }      // petals let go one by one
    }
    static void Cloud(Graphics g) {
        GraphicsState s = g.Save(); g.TranslateTransform(-4 + Wave(0.6f, 0) * 5, -11); Oval(g, 0xE7A6B8, -20, 4, 26, 18); Oval(g, 0xE7A6B8, 23, 5, 24, 16); Bar(g, 0xE7A6B8, -31, 2, 64, 11.5f, 5.7f);
        Oval(g, 0xFFE9DF, -19, 0, 25, 19); Oval(g, 0xFFE9DF, 0, -8, 33, 31); Oval(g, 0xFFE9DF, 20, 1, 23, 17); Bar(g, 0xFFE9DF, -28, -1, 56, 9.5f, 4.7f); Oval(g, 0xFFF6F0, -4, -13, 17, 13); g.Restore(s);
    }
    static void Boat(Graphics g) {
        Swell(g, 0x4C7BD9, 46, 11, T * 1.6f); GraphicsState s = g.Save(); g.TranslateTransform(-2, -10 + Wave(1.6f, 0) * 1.6f); g.RotateTransform(Wave(1.3f, 0.6f) * 7); Poly(g, 0xFFFFFF, 0, -28, -11, -5, 0, -5); Poly(g, 0xD9DCE6, 0, -28, 11, -5, 0, -5); Poly(g, 0xF3F2EE, -23, -9, 0, -3, 0, 7, -12, 7); Poly(g, 0xCFD3E0, 23, -9, 0, -3, 0, 7, 12, 7); g.Restore(s); Swell(g, 0x7FA6F2, 40, 6.5f, 2.1f - T * 2.1f);
    }
    static void Swell(Graphics g, int c, float half, float h, float turn) { using (GraphicsPath p = new GraphicsPath()) { PointF[] v = new PointF[33]; for (int i = 0; i <= 32; i++) { float t = i / 32f, x = -half + 2 * half * t; double e = Math.Sin(t * Math.PI); v[i] = new PointF(x, 0.6f - (float)(e * e * h * (0.72 + 0.28 * Math.Sin(t * 13 + turn)))); } p.AddCurve(v, 0.5f); p.CloseFigure(); using (Brush b = new SolidBrush(H(c))) g.FillPath(b, p); } }
    static void Lighthouse(Graphics g) {
        Poly(g, 0x5B5E6B, -21, 0, -15, -6, -4, -9, 9, -7, 18, 0); Poly(g, 0xF3F0E8, -7, -7, 7, -7, 4.6f, -34, -4.6f, -34); Poly(g, 0xE2604F, -6.4f, -14, 6.4f, -14, 5.7f, -21, -5.7f, -21); Poly(g, 0xE2604F, -5.1f, -28, 5.1f, -28, 4.7f, -33, -4.7f, -33);
        using (GraphicsPath p = new GraphicsPath()) { float turn = (float)Math.Cos(T * 0.9f), len = 40 * turn; p.AddPolygon(new PointF[] { new PointF(4 * Math.Sign(turn), -39), new PointF(4 * Math.Sign(turn) + len, -39 - 10 * Math.Abs(turn) - 1), new PointF(4 * Math.Sign(turn) + len, -39 + 8 * Math.Abs(turn) + 1) }); float lo = Math.Min(0, len) - 6, wi = Math.Abs(len) + 12; using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(lo, -52, wi, 24), Color.FromArgb(turn > 0 ? 170 : 0, 255, 224, 140), Color.FromArgb(turn > 0 ? 0 : 170, 255, 224, 140), 0f)) g.FillPath(b, p); }
        Bar(g, 0x3B3D48, -6.6f, -36.4f, 13.2f, 2.8f, 1); Bar(g, 0xFFE08C, -3.8f, -42, 7.6f, 6, 0.8f); Poly(g, 0xE2604F, -5.6f, -42, 5.6f, -42, 0, -48);
    }
}
