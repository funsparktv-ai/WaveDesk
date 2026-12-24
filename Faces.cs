// What each widget shows, in every size.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

// Pictures from the web or from disk, loaded in the background and kept small
static class Art {
    static readonly Dictionary<string, Bitmap> got = new Dictionary<string, Bitmap>(); static readonly Dictionary<string, DateTime> tried = new Dictionary<string, DateTime>(); public static volatile int Version;
    public static Bitmap Get(string src, int w, int h) {
        string k = src.Split('?')[0] + "|" + w + "x" + h; lock (got) { Bitmap b; if (got.TryGetValue(k, out b)) return b; DateTime t; if (tried.TryGetValue(k, out t) && (DateTime.UtcNow - t).TotalMinutes < 5) return null; tried[k] = DateTime.UtcNow; }
        ThreadPool.QueueUserWorkItem(delegate {
            try {
                Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppArgb); Stream s; if (src.StartsWith("http")) { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; using (WebClient c = new WebClient()) s = new MemoryStream(c.DownloadData(src)); } else s = new MemoryStream(File.ReadAllBytes(src));
                using (s) using (Image i = Image.FromStream(s)) using (Graphics g = Graphics.FromImage(b)) {
                    foreach (PropertyItem p in i.PropertyItems) if (p.Id == 0x112) { int o = p.Value[0]; if (o == 3) i.RotateFlip(RotateFlipType.Rotate180FlipNone); else if (o == 6) i.RotateFlip(RotateFlipType.Rotate90FlipNone); else if (o == 8) i.RotateFlip(RotateFlipType.Rotate270FlipNone); break; }
                    float z = Math.Max(w / (float)i.Width, h / (float)i.Height), sw = w / z, sh = h / z; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(i, new RectangleF(0, 0, w, h), new RectangleF((i.Width - sw) / 2, (i.Height - sh) / 2, sw, sh), GraphicsUnit.Pixel); }
                lock (got) { if (got.Count > 40) got.Clear(); got[k] = b; }
            } catch (Exception e) { if (!(e is WebException)) Program.Log(e); }
            Version++;
        });
        return null;
    }
}

// Processor, memory, battery and disk
static class Sys {
    [StructLayout(LayoutKind.Sequential)] struct MEM { public int Len, Load; public ulong a, b, c, d, e, f, g; } [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MEM m); [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long i, out long k, out long u);
    static long li, lk, lu; static DateTime at = DateTime.MinValue; public static float Cpu, Mem, Bat, Disk; public static readonly float[] Seen = new float[4]; public static void Follow() { float[] to = { Cpu, Mem, Bat, Disk }; for (int i = 0; i < 4; i++) { float d = to[i] - Seen[i]; if (Math.Abs(d) < 0.004f || !Motion.On) Seen[i] = to[i]; else { Seen[i] += d * 0.16f; Faces.Moving = true; } } }      // what the rings show, on its way to the real value
    public static bool Plugged; public static readonly float[] Past = new float[40];
    public static void Read() {
        if ((DateTime.UtcNow - at).TotalMilliseconds < 1900) return; at = DateTime.UtcNow; long i, k, u; GetSystemTimes(out i, out k, out u); long all = k - lk + u - lu; if (lk != 0 && all > 0) Cpu = Math.Max(0, Math.Min(1, 1 - (i - li) / (float)all)); li = i; lk = k; lu = u; Array.Copy(Past, 1, Past, 0, Past.Length - 1); Past[Past.Length - 1] = Cpu;
        MEM m = new MEM(); m.Len = 64; GlobalMemoryStatusEx(ref m); Mem = m.Load / 100f; PowerStatus p = SystemInformation.PowerStatus; Bat = Math.Min(1, p.BatteryLifePercent); Plugged = p.PowerLineStatus == PowerLineStatus.Online; try { DriveInfo d = new DriveInfo("C"); Disk = 1 - d.AvailableFreeSpace / (float)d.TotalSize; } catch { }
    }
}

static class Faces {
    static Color ink, acc; static bool light; public static bool Moving;
    static Color Ink(int a) { return Color.FromArgb(light ? Math.Min(255, a + 20) : a, ink); }
    public static Font Face(string name, string fallback, float px) { Font f = new Font(name, px, GraphicsUnit.Pixel); if (f.Name == name) return f; f.Dispose(); return new Font(fallback, px, GraphicsUnit.Pixel); }
    static Font Semi(float px) { return Face("Segoe UI Variable Display Semib", "Segoe UI Semibold", px); } static Font Reg(float px) { return Face("Segoe UI Variable Text", "Segoe UI", px); }
    static void Put(Graphics g, string s, Font f, Color c, float x, float y, float w, float h, StringAlignment al) { using (f) using (Brush b = new SolidBrush(c)) using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap)) { sf.Alignment = al; sf.LineAlignment = StringAlignment.Center; sf.Trimming = StringTrimming.EllipsisCharacter; g.DrawString(s, f, b, new RectangleF(x, y, w, h), sf); } }
    static void L(Graphics g, string s, Font f, int a, float x, float y, float w, float h) { Put(g, s, f, Ink(a), x, y, w, h, StringAlignment.Near); } static void C(Graphics g, string s, Font f, int a, float x, float y, float w, float h) { Put(g, s, f, Ink(a), x, y, w, h, StringAlignment.Center); } static void R(Graphics g, string s, Font f, int a, float x, float y, float w, float h) { Put(g, s, f, Ink(a), x, y, w, h, StringAlignment.Far); }
    static void Icon(Graphics g, string s, float px, Color c, float x, float y, float w, float h) { Put(g, s, Face("Segoe Fluent Icons", "Segoe MDL2 Assets", px), c, x, y, w, h, StringAlignment.Center); }
    static void Box(Graphics g, Color c, float x, float y, float w, float h, float r) { using (GraphicsPath p = Panel2.Round(new RectangleF(x, y, w, h), Math.Min(r, Math.Min(w, h) / 2 - 0.05f))) using (Brush b = new SolidBrush(c)) g.FillPath(b, p); }
    static void Pic(Graphics g, Bitmap b, float x, float y, float w, float h, float r) { using (GraphicsPath p = Panel2.Round(new RectangleF(x, y, w, h), r)) { if (b == null) { using (Brush q = new SolidBrush(Ink(36))) g.FillPath(q, p); return; } lock (b) using (TextureBrush t = new TextureBrush(b)) { t.TranslateTransform(x, y); t.ScaleTransform(w / b.Width, h / b.Height); g.FillPath(t, p); } } }
    static void Line(Graphics g, float x, float y, float w) { using (Pen p = new Pen(Ink(44))) g.DrawLine(p, x, y, x + w, y); }
    static string Short(long n) { return n >= 1000000 ? (n / 1000000.0).ToString("0.#", CultureInfo.InvariantCulture) + "M" : n >= 10000 ? (n / 1000.0).ToString("0.#", CultureInfo.InvariantCulture) + "K" : n.ToString("N0"); }
    static string Tiny(long n) { return n >= 1000 && n < 10000 ? (n / 1000.0).ToString("0.#", CultureInfo.InvariantCulture) + "K" : Short(n); }
    static string Ago(DateTime t) { TimeSpan d = DateTime.Now - t; return d.TotalMinutes < 60 ? Math.Max(1, (int)d.TotalMinutes) + " min ago" : d.TotalHours < 24 ? (int)d.TotalHours + " h ago" : (int)d.TotalDays == 1 ? "yesterday" : (int)d.TotalDays + " days ago"; }

    // changes when the widget needs drawing again
    static string Beat(DateTime d) { if (!Motion.On) return ""; Moving = true; return "." + d.Millisecond / 100; }      // the bars move ten times a second
    public static string State(Widget w, DateTime d) {
        switch (w.Type) {
            case "clock": if (w.Style == "analog" && Motion.On && d.Millisecond < 200) { Moving = true; return d.ToString("HHmmss") + d.Millisecond / 34; } return w.Style == "analog" ? d.ToString("HHmmss") : d.ToString("ddHHmm"); case "calendar": return d.ToString("yyMMdd"); case "weather": return Weather.Version + d.ToString("HH"); case "system": Sys.Read(); Sys.Follow(); return Math.Round(Sys.Seen[1] * 250) + "," + Math.Round(Sys.Seen[2] * 250) + Sys.Plugged + (w.Size == "S" ? "" : Math.Round(Sys.Seen[0] * 250) + "," + Math.Round(Sys.Seen[3] * 250) + "," + d.Second / 2);
            case "todo": return Todo.Version + d.ToString("dd"); case "youtube": return Channel.Version + "," + Art.Version + d.ToString("HHmm"); case "instagram": return Insta.Version + "," + Art.Version + d.ToString("HHmm"); case "music": { bool own = !Media.Has && global::Music.On; return Media.Version + (own ? global::Music.Title + global::Music.Held : "") + ((own ? !global::Music.Held : Media.Playing) ? d.ToString("ss") + Beat(d) : ""); }
            case "photo": return Art.Version + "," + (int)(d.TimeOfDay.TotalMinutes / 5); case "countdown": return d.ToString("yyMMddHH"); default: return ""; }
    }
    public static void Draw(Widget w, DateTime d) {
        light = w.Tint == "white"; ink = light ? Color.FromArgb(38, 30, 72) : Color.White; acc = Widget.AccentOf(w.Accent); if (light && w.Accent == "white") acc = Color.FromArgb(122, 77, 235);
        using (Graphics g = Graphics.FromImage(w.Pic)) {
            g.Clear(Color.Transparent); g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.TextRenderingHint = TextRenderingHint.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            switch (w.Type) { case "clock": Clock(g, w, d); break; case "calendar": Calendar(g, w, d); break; case "weather": WeatherFace(g, w); break; case "system": SystemFace(g, w); break; case "todo": TodoFace(g, w); break; case "youtube": YouTube(g, w); break; case "instagram": Instagram(g, w); break; case "music": Music(g, w, d); break; case "photo": Photo(g, w, d); break; case "quote": Quote(g, w); break; case "apps": Apps(g, w); break; case "countdown": Countdown(g, w, d); break; }
            if (w.Hot) { RectangleF k = Gear(w); using (Brush b = new SolidBrush(Color.FromArgb(225, 23, 23, 25))) g.FillEllipse(b, k); Icon(g, "\uE713", 15, Look.Ink, k.X, k.Y, k.Width, k.Height); }      // options, in the same place on every widget
        }
    }

    // ------------------------------------------------------------ clock and calendar
    static void Hand(Graphics g, float cx, float cy, double turns, float len, float back, float width, Color c) { float sx = (float)Math.Sin(turns * 2 * Math.PI), sy = (float)Math.Cos(turns * 2 * Math.PI); using (Pen p = new Pen(c, width)) { p.StartCap = p.EndCap = LineCap.Round; g.DrawLine(p, cx - sx * back, cy + sy * back, cx + sx * len, cy - sy * len); } }
    static void Dial(Graphics g, float cx, float cy, float r, DateTime d) {
        using (Brush b = new SolidBrush(Color.FromArgb(244, 250, 248, 255))) g.FillEllipse(b, cx - r, cy - r, r * 2, r * 2);
        for (int i = 0; i < 60; i++) { bool h = i % 5 == 0; if (r < 40 && !h) continue; double a = i * Math.PI / 30; float o = r * 0.94f, n = r * (h ? 0.82f : 0.89f), x = (float)Math.Sin(a), y = (float)Math.Cos(a); using (Pen p = new Pen(Color.FromArgb(h ? 255 : 105, 40, 30, 80), h ? r * 0.033f : 1)) g.DrawLine(p, cx + x * n, cy - y * n, cx + x * o, cy - y * o); }
        double m = d.Minute + d.Second / 60.0, hr = d.Hour % 12 + m / 60; Color k = Color.FromArgb(34, 26, 74), red = acc.ToArgb() == Color.White.ToArgb() ? Color.FromArgb(240, 72, 130) : acc; Hand(g, cx, cy, hr / 12, r * 0.53f, 0, r * 0.09f, k); Hand(g, cx, cy, m / 60, r * 0.78f, 0, r * 0.063f, k); if (r >= 40) Hand(g, cx, cy, (d.Second - 1 + (Motion.On && d.Millisecond < 200 ? Motion.Pop(d.Millisecond / 200f) : 1)) / 60.0, r * 0.84f, r * 0.18f, 1.8f, red); using (Brush p = new SolidBrush(red)) g.FillEllipse(p, cx - r * 0.06f, cy - r * 0.06f, r * 0.12f, r * 0.12f);
    }
    static readonly string[,] Zones = { { "new york", "Eastern Standard Time" }, { "los angeles", "Pacific Standard Time" }, { "chicago", "Central Standard Time" }, { "toronto", "Eastern Standard Time" }, { "london", "GMT Standard Time" }, { "paris", "Romance Standard Time" }, { "berlin", "W. Europe Standard Time" }, { "madrid", "Romance Standard Time" }, { "dubai", "Arabian Standard Time" }, { "mumbai", "India Standard Time" }, { "delhi", "India Standard Time" }, { "new delhi", "India Standard Time" }, { "singapore", "Singapore Standard Time" }, { "hong kong", "China Standard Time" }, { "beijing", "China Standard Time" }, { "seoul", "Korea Standard Time" }, { "tokyo", "Tokyo Standard Time" }, { "sydney", "AUS Eastern Standard Time" }, { "auckland", "New Zealand Standard Time" }, { "sao paulo", "E. South America Standard Time" }, { "moscow", "Russian Standard Time" }, { "istanbul", "Turkey Standard Time" }, { "cairo", "Egypt Standard Time" }, { "riyadh", "Arab Standard Time" }, { "karachi", "Pakistan Standard Time" }, { "dhaka", "Bangladesh Standard Time" } };
    static void Clock(Graphics g, Widget w, DateTime d) {
        if (w.Style == "world") {
            List<string> cs = new List<string>(); foreach (string s in w.Opt("cities", "New York, London, Tokyo, Dubai").Split(',')) if (s.Trim() != "") cs.Add(s.Trim()); bool thin = w.CW == 1; int max = w.Size == "S" ? 3 : w.Size == "V" ? 6 : 4, n = 0;
            foreach (string s in cs) { string id = null; for (int i = 0; i < Zones.GetLength(0); i++) if (Zones[i, 0] == s.ToLowerInvariant()) id = Zones[i, 1]; if (id == null || n >= max) continue; DateTime t; try { t = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(d, id); } catch { continue; }
                float x = thin ? 0 : n % 2 * 164, y = w.Size == "V" ? 16 + n * 51 : thin ? 14 + n * 45 : 18 + n / 2 * 64; Dial(g, x + 32, y + 21, 18, t); L(g, s, Reg(12), 200, x + 56, y + 2, 104, 17); L(g, t.ToString("t"), Semi(18), 255, x + 56, y + 17, 104, 24); n++; }
            if (n == 0) C(g, "Add cities in Edit", Reg(13), 210, 0, w.H / 2 - 14, w.W, 24); return; }
        if (w.Style == "digital" && w.Size == "V") { string[] p = d.ToString("t").Split(' ')[0].Split(':'); C(g, p[0].PadLeft(2, '0'), Semi(108), 255, -10, 22, 180, 112); Put(g, p.Length > 1 ? p[1] : "", Semi(108), acc, -10, 124, 180, 112, StringAlignment.Center); C(g, d.ToString("dddd"), Semi(17), 255, 0, 254, 160, 24); C(g, d.ToString("d MMMM"), Reg(14), 210, 0, 278, 160, 22); return; }   // hours over minutes
        if (w.Style == "digital") {
            if (w.Size == "S") { Put(g, d.ToString("dddd"), Semi(15), acc, 0, 24, 160, 22, StringAlignment.Center); C(g, d.ToString("t").Replace(" ", ""), Semi(d.ToString("t").Length > 5 ? 36 : 52), 255, -10, 46, 180, 64); C(g, d.ToString("d MMMM"), Reg(14), 215, 0, 114, 160, 22); return; }
            L(g, d.ToString("t"), Semi(d.ToString("t").Length > 5 ? 66 : 86), 255, 14, 14, 320, 96); Put(g, d.ToString("dddd"), Semi(17), acc, 22, 114, 130, 26, StringAlignment.Near); R(g, d.ToString("d MMMM yyyy"), Reg(15), 215, 130, 114, 184, 26); return; }
        if (w.CW == 1) { Dial(g, 80, 80, 66, d); if (w.Size == "V") { C(g, d.ToString("t"), Semi(d.ToString("t").Length > 5 ? 32 : 46), 255, 0, 174, 160, 56); Put(g, d.ToString("dddd"), Semi(17), acc, 0, 238, 160, 24, StringAlignment.Center); C(g, d.ToString("d MMMM"), Reg(14), 215, 0, 262, 160, 22); } return; }
        Dial(g, 80, 80, 64, d); L(g, d.ToString("t"), Semi(d.ToString("t").Length > 5 ? 32 : 44), 255, 160, 34, 172, 52); Put(g, d.ToString("dddd"), Semi(16), acc, 164, 86, 166, 22, StringAlignment.Near); L(g, d.ToString("d MMMM"), Reg(14), 215, 164, 107, 166, 20);
    }
    static void Month(Graphics g, DateTime d, float x, float y, float w, float h, float px) {
        DateTime one = new DateTime(d.Year, d.Month, 1); int first = (int)CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek, off = ((int)one.DayOfWeek - first + 7) % 7, days = DateTime.DaysInMonth(d.Year, d.Month), rows = (off + days + 6) / 7; float cw = w / 7, rh = h / (rows + 1);
        for (int i = 0; i < 7; i++) { int wd = (i + first) % 7; C(g, "SMTWTFS"[wd].ToString(), Semi(px * 0.92f), wd == 0 || wd == 6 ? 130 : 195, x + i * cw - 3, y, cw + 6, rh); }
        for (int n = 1; n <= days; n++) { int k = off + n - 1, wd = (k + first) % 7; float a = x + k % 7 * cw, b = y + (k / 7 + 1) * rh; bool now = n == d.Day; if (now) { float r = Math.Min(cw, rh) * 0.56f; using (Brush q = new SolidBrush(acc)) g.FillEllipse(q, a + cw / 2 - r, b + rh / 2 - r, r * 2, r * 2); }
            Put(g, n.ToString(), Semi(px), now ? (acc.GetBrightness() > 0.62f ? Color.FromArgb(40, 28, 84) : Color.White) : Ink(wd == 0 || wd == 6 ? 150 : 250), a - 4, b, cw + 8, rh, StringAlignment.Center); }
    }
    static void Calendar(Graphics g, Widget w, DateTime d) {
        if (w.Size == "S" && w.Style == "month") { Put(g, d.ToString("MMMM").ToUpper(), Semi(12), acc, 14, 9, 134, 20, StringAlignment.Near); Month(g, d, 10, 29, 140, 122, 10.5f); return; }
        Put(g, d.ToString("dddd").ToUpper(), Semi(15), acc, 0, 20, 160, 24, StringAlignment.Center); C(g, d.Day.ToString(), Semi(74), 255, -10, 36, 180, 88); C(g, d.ToString("MMMM"), Semi(15), 255, 0, 119, 160, 24); if (w.Size == "M") Month(g, d, 168, 12, 154, 136, 11.5f); if (w.Size == "V") { Line(g, 16, 160, 128); Month(g, d, 10, 170, 140, 150, 11); }
    }

    // ------------------------------------------------------------ weather
    static double T(Widget w, double c) { return w.Style == "f" ? c * 9 / 5 + 32 : c; } static string Deg(Widget w, double c) { return Math.Round(T(w, c)) + "\u00B0"; }
    static void Cloud(Graphics g, float x, float y, float k, Color c) { using (Brush b = new SolidBrush(c)) using (GraphicsPath p = new GraphicsPath(FillMode.Winding)) { p.AddEllipse(x, y + 16 * k, 28 * k, 28 * k); p.AddEllipse(x + 14 * k, y, 38 * k, 38 * k); p.AddEllipse(x + 38 * k, y + 12 * k, 32 * k, 32 * k); p.AddRectangle(new RectangleF(x + 14 * k, y + 22 * k, 40 * k, 22 * k)); g.FillPath(b, p); } }
    static void Sky(Graphics g, int code, bool day, float cx, float cy, float size) {   // drawn in a 70 x 70 box, then scaled
        GraphicsState s = g.Save(); g.TranslateTransform(cx - size / 2, cy - size / 2); g.ScaleTransform(size / 70, size / 70); Color sun = Color.FromArgb(255, 214, 92), white = light ? Color.FromArgb(255, 150, 156, 190) : Color.FromArgb(248, 255, 255, 255);
        if (code <= 2 || (code >= 80 && code <= 82)) { bool only = code == 0; float r = only ? 36 : 30, x = only ? 17 : 34, y = only ? 17 : 6;
            if (day) { using (Brush b = new SolidBrush(sun)) g.FillEllipse(b, x, y, r, r); using (Pen p = new Pen(sun, 3.4f)) { p.StartCap = p.EndCap = LineCap.Round; for (int i = 0; i < 8; i++) { float a = i * (float)Math.PI / 4, q = r / 2, c = (float)Math.Cos(a), z = (float)Math.Sin(a); g.DrawLine(p, x + q + c * (q + 5), y + q + z * (q + 5), x + q + c * (q + 10), y + q + z * (q + 10)); } } }
            else using (GraphicsPath o = new GraphicsPath()) using (Brush b = new SolidBrush(light ? Color.FromArgb(122, 110, 200) : Color.FromArgb(255, 238, 228, 190))) { o.AddEllipse(x, y, r, r); using (Region n = new Region(o)) using (GraphicsPath cut = new GraphicsPath()) { cut.AddEllipse(x + r * 0.36f, y - r * 0.12f, r * 0.9f, r * 0.9f); n.Exclude(cut); g.FillRegion(b, n); } } }
        if (code >= 1) Cloud(g, 3, code <= 2 ? 26 : 10, code <= 2 ? 0.76f : 0.9f, white);
        if (code >= 95) using (Brush b = new SolidBrush(sun)) g.FillPolygon(b, new PointF[] { new PointF(36, 44), new PointF(25, 60), new PointF(34, 60), new PointF(29, 72), new PointF(46, 54), new PointF(37, 54), new PointF(42, 44) });
        else if (code >= 51) { bool snow = (code >= 71 && code <= 77) || code == 85 || code == 86; for (int i = 0; i < 3; i++) if (snow) using (Brush b = new SolidBrush(white)) g.FillEllipse(b, 14 + i * 17, 56 + i % 2 * 6, 6.5f, 6.5f); else using (Pen p = new Pen(Color.FromArgb(120, 196, 255), 4)) { p.StartCap = p.EndCap = LineCap.Round; g.DrawLine(p, 20 + i * 16, 55, 15 + i * 16, 66); } }
        else if (code >= 45) using (Pen p = new Pen(white, 3.4f)) { p.StartCap = p.EndCap = LineCap.Round; g.DrawLine(p, 8, 57, 60, 57); g.DrawLine(p, 16, 65, 52, 65); }
        g.Restore(s);
    }
    static void WeatherFace(Graphics g, Widget w) {
        if (!Weather.Has) { Sky(g, 2, true, w.W / 2, w.H / 2 - 20, 54); C(g, Cfg.Get("weather.city", "") == "" ? "Click to set your city" : Weather.Status == "" ? "Getting the weather" : Weather.Status, Reg(13), 225, 6, w.H / 2 + 20, w.W - 12, 24); return; }
        Put(g, Weather.Place, Semi(16), acc, 16, 11, w.CW == 1 ? 130 : 180, 24, StringAlignment.Near);
        if (w.CW == 1) { L(g, Deg(w, Weather.Temp), Semi(44), 255, 10, 34, 100, 54); Sky(g, Weather.Code, Weather.Day, 124, 62, 42); L(g, Weather.Words, Semi(14), 255, 16, 98, 136, 20); L(g, "H " + Deg(w, Weather.High) + "  L " + Deg(w, Weather.Low), Reg(13), 205, 16, 119, 136, 20); if (w.Size == "S") return; Line(g, 16, 152, 128);
            for (int i = 0; i < Math.Min(5, Weather.Hours.Count); i++) { Weather.Slot h = Weather.Hours[i]; float y = 160 + i * 33; L(g, h.At.ToString(CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern.Contains("H") ? "HH:00" : "h tt"), Semi(13.5f), 205, 16, y, 60, 30); Sky(g, h.Code, h.Day, 90, y + 15, 24); R(g, Deg(w, h.Temp), Semi(14.5f), 255, 96, y, 50, 30); } return; }
        L(g, Deg(w, Weather.Temp), Semi(40), 255, 11, 30, 110, 48); Sky(g, Weather.Code, Weather.Day, 303, 26, 30); R(g, Weather.Words, Semi(14), 255, 150, 42, 170, 20); R(g, "H " + Deg(w, Weather.High) + "  L " + Deg(w, Weather.Low), Reg(13), 210, 150, 60, 170, 18); Line(g, 16, 84, 302);
        for (int i = 0; i < Math.Min(6, Weather.Hours.Count); i++) { Weather.Slot h = Weather.Hours[i]; float x = 12 + i * 52; C(g, h.At.ToString(CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern.Contains("H") ? "HH:00" : "h tt"), Semi(11.5f), 190, x, 89, 50, 16); Sky(g, h.Code, h.Day, x + 25, 119, 24); C(g, Deg(w, h.Temp), Semi(13.5f), 255, x, 134, 50, 18); }
        if (w.Size != "L") return; Line(g, 16, 162, 302); for (int i = 0; i < Math.Min(5, Weather.Days.Count); i++) { Weather.Slot h = Weather.Days[i]; float y = 168 + i * 32; L(g, i == 0 ? "Today" : h.At.ToString("dddd"), Semi(14.5f), 255, 16, y, 120, 30); Sky(g, h.Code, true, 178, y + 15, 24); R(g, Deg(w, h.Temp), Semi(14.5f), 255, 210, y, 58, 30); R(g, Deg(w, h.Low), Semi(14.5f), 165, 262, y, 56, 30); }
    }

    // ------------------------------------------------------------ system and to-do
    static void Ring(Graphics g, float x, float y, float r, float v, Color c, string glyph, string val, string name) {
        float t = r * 0.26f; using (Pen b = new Pen(Ink(50), t)) g.DrawEllipse(b, x - r, y - r, r * 2, r * 2); using (Pen p = new Pen(c, t)) { p.StartCap = p.EndCap = LineCap.Round; if (v > 0.005f) g.DrawArc(p, x - r, y - r, r * 2, r * 2, -90, 360 * v); }
        Icon(g, glyph, r * 0.74f, Ink(255), x - r, y - r + 1, r * 2, r * 2); C(g, val, Semi(16), 255, x - 38, y + r + 10, 76, 22); C(g, name, Reg(11.5f), 205, x - 38, y + r + 30, 76, 17);
    }
    static void SystemFace(Graphics g, Widget w) {
        Color mint = Color.FromArgb(light ? 40 : 126, light ? 180 : 240, light ? 120 : 176), gold = Sys.Mem >= 0.9f ? Color.FromArgb(255, 110, 100) : Color.FromArgb(255, 206, 110); string bolt = Sys.Plugged ? "\uE945" : "\uE83F"; Func<float, string> pc = delegate(float v) { return Math.Round(v * 100) + "%"; };
        if (w.Size == "S") { Ring(g, 44, 58, 26, Sys.Seen[2], mint, bolt, pc(Sys.Seen[2]), "Battery"); Ring(g, 116, 58, 26, Sys.Seen[1], gold, "\uE950", pc(Sys.Seen[1]), "Memory"); return; }
        if (w.Size == "V") { Ring(g, 44, 62, 26, Sys.Seen[0], Color.FromArgb(120, 190, 255), "\uE9D9", pc(Sys.Seen[0]), "Processor"); Ring(g, 116, 62, 26, Sys.Seen[1], gold, "\uE950", pc(Sys.Seen[1]), "Memory"); Line(g, 16, 167, 128); Ring(g, 44, 222, 26, Sys.Seen[2], mint, bolt, pc(Sys.Seen[2]), "Battery"); Ring(g, 116, 222, 26, Sys.Seen[3], Color.FromArgb(255, 142, 190), "\uEDA2", pc(Sys.Seen[3]), "Disk"); return; }
        PointF[] q = new PointF[Sys.Past.Length + 2]; for (int i = 0; i < Sys.Past.Length; i++) q[i + 1] = new PointF(i * 334f / (Sys.Past.Length - 1), 160 - Sys.Past[i] * 60); q[0] = new PointF(0, 160); q[q.Length - 1] = new PointF(334, 160); using (GraphicsPath clip = Panel2.Round(new RectangleF(0, 0, 334, 160), 29)) { g.SetClip(clip); using (Brush b = new SolidBrush(Color.FromArgb(46, 120, 190, 255))) g.FillPolygon(b, q); g.ResetClip(); }   // the last minute or so of processor use
        Ring(g, 48, 58, 26, Sys.Seen[0], Color.FromArgb(120, 190, 255), "\uE9D9", pc(Sys.Seen[0]), "Processor"); Ring(g, 127, 58, 26, Sys.Seen[1], gold, "\uE950", pc(Sys.Seen[1]), "Memory"); Ring(g, 207, 58, 26, Sys.Seen[2], mint, bolt, pc(Sys.Seen[2]), "Battery"); Ring(g, 286, 58, 26, Sys.Seen[3], Color.FromArgb(255, 142, 190), "\uEDA2", pc(Sys.Seen[3]), "Disk");
    }
    static int TodoRows(Widget w) { return w.CH == 2 ? 9 : 3; }
    static void TodoFace(Graphics g, Widget w) {
        Put(g, "To do", Semi(17), acc, 16, 10, 90, 26, StringAlignment.Near); int left = Todo.Left; R(g, left > 0 ? left + " left" : Todo.Items.Count > 0 ? "All done" : "", Reg(13), 200, w.W - 88, 11, 74, 26);
        if (Todo.Items.Count == 0) { C(g, "Nothing to do", Semi(14), 240, 0, w.H / 2 - 14, w.W, 22); C(g, "Click to add a task", Reg(12.5f), 185, 0, w.H / 2 + 8, w.W, 20); return; }
        for (int i = 0; i < Math.Min(TodoRows(w), Todo.Items.Count); i++) { Todo.Item t = Todo.Items[i]; bool d = t.Done != ""; float y = 41 + i * 32; if (d) { using (Brush b = new SolidBrush(Color.FromArgb(150, 104, 255))) g.FillEllipse(b, 17, y + 7, 18, 18); Icon(g, "\uE73E", 10, Color.White, 15, y + 5.5f, 22, 22); } else using (Pen p = new Pen(Ink(200), 1.8f)) g.DrawEllipse(p, 18, y + 8, 16, 16);
            Font f = Reg(14); if (d) { Font s = new Font(f, FontStyle.Strikeout); f.Dispose(); f = s; } L(g, t.Text, f, d ? 130 : 245, 42, y, w.W - 54, 32); }
    }

    // ------------------------------------------------------------ YouTube and Instagram
    static void Posted(Graphics g, bool ok, float x, float y, float w) { using (Brush b = new SolidBrush(ok ? Color.FromArgb(light ? 40 : 126, light ? 180 : 240, light ? 120 : 176) : Color.FromArgb(255, 200, 100))) g.FillEllipse(b, x + 1, y + 6, 8, 8); L(g, ok ? "Posted today" : "Not posted today", Reg(12.5f), 240, x + 13, y, w - 13, 20); }
    static void Badge(Graphics g, bool tube, float x, float y) {
        if (tube) { Box(g, Color.FromArgb(255, 48, 64), x, y + 3, 24, 17, 5); g.FillPolygon(Brushes.White, new PointF[] { new PointF(x + 9, y + 7.2f), new PointF(x + 9, y + 15.8f), new PointF(x + 16.5f, y + 11.5f) }); return; }
        using (GraphicsPath p = Panel2.Round(new RectangleF(x, y, 23, 23), 6.5f)) using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(x, y, 23, 23), Color.FromArgb(255, 188, 70), Color.FromArgb(170, 50, 200), -45f)) { ColorBlend m = new ColorBlend(); m.Colors = new Color[] { Color.FromArgb(255, 190, 80), Color.FromArgb(240, 60, 100), Color.FromArgb(150, 60, 220) }; m.Positions = new float[] { 0, 0.5f, 1 }; b.InterpolationColors = m; g.FillPath(b, p); }
        using (Pen p = new Pen(Color.White, 1.8f)) { using (GraphicsPath q = Panel2.Round(new RectangleF(x + 4.6f, y + 4.6f, 13.8f, 13.8f), 4)) g.DrawPath(p, q); g.DrawEllipse(p, x + 8.2f, y + 8.2f, 6.6f, 6.6f); } g.FillEllipse(Brushes.White, x + 14.7f, y + 6.4f, 2, 2);
    }
    static void Account(Graphics g, bool tube, string name, string count, string word, bool today, string help) {   // the left part, the same in every size
        Badge(g, tube, 16, 14); L(g, name, Semi(name.Length > 12 ? 12.5f : 14), 255, 43, 13, 118, 24); if (help != null) { C(g, help, Reg(12.5f), 215, 8, 70, 144, 40); return; }
        Put(g, count, Semi(count.Length > 5 ? 34 : 44), acc, 11, 42, 146, 54, StringAlignment.Near); L(g, word, Reg(13), 205, 16, 92, 140, 20); Posted(g, today, 16, 126, 140);
    }
    static void YouTube(Graphics g, Widget w) {
        string help = Channel.Has ? null : Cfg.Get("yt.handle", "") == "" ? "Click to add\nyour channel" : "Loading\u2026"; Account(g, true, Channel.Has ? Channel.Name : "YouTube", Channel.Subs == "" ? "\u2013" : Channel.Subs, Channel.Subs == "1" ? "subscriber" : "subscribers", Channel.Has && Channel.Today, help); if (w.Size == "S" || help != null) return;
        if (w.Size == "V") { Line(g, 16, 157, 128); for (int i = 0; i < Math.Min(3, Channel.Videos.Count); i++) { Channel.Video v = Channel.Videos[i]; float y = 168 + i * 54; Pic(g, Art.Get("https://i.ytimg.com/vi/" + v.Id + "/mqdefault.jpg", 96, 96), 14, y, 44, 44, 9); L(g, v.Title, Semi(12.5f), 250, 64, y + 3, 88, 19); L(g, Tiny(v.Views) + " views", Reg(11.5f), 195, 64, y + 21, 90, 18); } return; }
        int n = w.Size == "M" ? 3 : 3, more = w.Size == "L" ? Math.Min(6, Channel.Videos.Count) : Math.Min(3, Channel.Videos.Count);
        for (int i = 0; i < more; i++) { Channel.Video v = Channel.Videos[i]; bool low = i >= n; float x = low ? 14 : 166, y = low ? 168 + (i - n) * 53 : 13 + i * 46, s = low ? 44 : 38, tw = w.W - x - s - 22; Pic(g, Art.Get("https://i.ytimg.com/vi/" + v.Id + "/mqdefault.jpg", 96, 96), x, y, s, s, 9); L(g, v.Title, Semi(low ? 13.5f : 12), 250, x + s + 7, y + (low ? 3 : 1), tw, 19); L(g, Short(v.Views) + " views, " + Ago(v.At), Reg(low ? 12.5f : 11), 195, x + s + 7, y + (low ? 21 : 18), tw + 6, 18); }
    }
    static void Instagram(Graphics g, Widget w) {
        string help = Insta.Has ? null : !Insta.Keyed ? "Needs a key.\nClick to set up" : Insta.Status == "" ? "Loading\u2026" : Insta.Status; Account(g, false, Insta.Has ? Insta.Name : "Instagram", Short(Insta.Followers), Insta.Followers == 1 ? "follower" : "followers", Insta.Has && Insta.Today, help); if (w.Size == "S" || help != null) return;
        if (w.Size == "V") { for (int i = 0; i < Math.Min(2, Insta.Posts.Count); i++) { Insta.Post p = Insta.Posts[i]; float x = 14 + i * 69; Pic(g, p.Thumb == "" ? null : Art.Get(p.Thumb, 98, 224), x, 162, 63, 134, 11); Icon(g, "\uEB52", 10, Color.FromArgb(255, 110, 150), x + 2, 301, 14, 18); L(g, Tiny(p.Likes), Semi(13), 250, x + 16, 301, 50, 18); } return; }
        int k = w.Size == "M" ? 3 : 6; for (int i = 0; i < Math.Min(k, Insta.Posts.Count); i++) { Insta.Post p = Insta.Posts[i]; bool low = i >= 3; float x = low ? 14 + (i - 3) * 104 : 164 + i * 54, y = low ? 166 : 14, tw = low ? 98 : 49, th = low ? 132 : 112; Pic(g, p.Thumb == "" ? null : Art.Get(p.Thumb, 98, low ? 132 : 224), x, y, tw, th, 10); float q = y + th + (low ? 3 : 2); Icon(g, "\uEB52", low ? 11 : 9, Color.FromArgb(255, 110, 150), x, q, 14, 18); L(g, Tiny(p.Likes), Semi(low ? 13 : 11.5f), 250, x + 13, q, tw - 10, 18); if (low && p.Views > 0) { string vs = Tiny(p.Views); Icon(g, "\uE768", 8.5f, Ink(210), x + tw - 14 - vs.Length * 7.2f - 9, q, 14, 18); R(g, vs, Semi(12.5f), 225, x + 40, q, tw - 38, 18); } }
    }

    // ------------------------------------------------------------ music, photo, quote, apps, countdown
    static Bitmap scene; static string sceneOf = "";
    static void Music(Graphics g, Widget w, DateTime d) {
        bool m = w.Size == "M"; lock (Media.Lock) {
            bool own = !Media.Has && global::Music.On, play = own ? !global::Music.Held : Media.Playing; string title = own ? global::Music.Title : Media.Title == "" ? "Playing" : Media.Title, by = own ? "WaveDesk" : Media.Artist; Bitmap art = Media.Cover;      // WaveDesk's own music, when nothing else plays
            if (own) { if (sceneOf != Back.Id) { if (scene != null) scene.Dispose(); scene = BackWindow.Preview(Back.Id, 128, 128); sceneOf = Back.Id; } art = scene; }
            if (!Media.Has && !own) { Icon(g, "\uE8D6", 34, Ink(210), 0, w.H / 2 - 38, w.W, 44); C(g, "Click for background music", Reg(w.CW == 1 ? 11.5f : 13), 210, 0, w.H / 2 + 14, w.W, 22); return; }
            bool v = w.Size == "V"; float s = m || v ? 128 : 54; if (art != null) Pic(g, art, 16, 16, s, s, s > 60 ? 16 : 11); else { Box(g, Ink(40), 16, 16, s, s, s > 60 ? 16 : 11); Icon(g, "\uE8D6", s * 0.42f, Ink(230), 16, 16, s, s); }
            float bx = v ? 32 : m ? 162 : 90, by0 = v ? 174 : m ? 30 : 43; for (int i = 0; i < (v ? 9 : 4); i++) { float h = play ? 6 + (v ? 20 : 17) * (float)Math.Abs(Math.Sin((d.Second + d.Millisecond / 1000.0) * (3.1 + i % 3) + i * 1.3)) : 4; Box(g, Color.FromArgb(220, acc), bx + i * 11, by0 - h / 2, 5, h, 2.4f); }
            float cx, cy; if (v) { C(g, title, Semi(16), 255, 10, 198, 140, 26); C(g, by, Reg(13), 205, 10, 222, 140, 20); cx = 16; cy = 262; } else { float x = m ? 160 : 14, tw = m ? 160 : 134; L(g, title, Semi(m ? 17 : 14.5f), 255, x, m ? 46 : 75, tw, 24); L(g, by, Reg(m ? 14 : 12), 205, x + 1, m ? 69 : 94, tw, 20); cx = m ? 162 : 16; cy = m ? 98 : 116; }
            if (!own) { Icon(g, "\uE892", 18, Ink(240), cx, cy, 42, 38); Icon(g, "\uE893", 18, Ink(240), cx + 86, cy, 42, 38); } Icon(g, play ? "\uE769" : "\uE768", v ? 24 : 20, Ink(255), own && !v ? cx - 6 : cx + 43, cy, 42, 38);
        }
    }
    static readonly Dictionary<string, string[]> albums = new Dictionary<string, string[]>();
    static void Photo(Graphics g, Widget w, DateTime d) {
        string p = w.Opt("path", ""); if (p != "" && Directory.Exists(p)) { string[] f; if (!albums.TryGetValue(p, out f)) { List<string> l = new List<string>(); foreach (string x in Directory.GetFiles(p)) { string e = Path.GetExtension(x).ToLowerInvariant(); if (e == ".jpg" || e == ".jpeg" || e == ".png" || e == ".bmp") l.Add(x); if (l.Count > 400) break; } albums[p] = f = l.ToArray(); } p = f.Length == 0 ? "" : f[(int)(d.TimeOfDay.TotalMinutes / 5 + d.DayOfYear * 7 + w.Col * 3 + w.Row) % f.Length]; }
        Bitmap b = p != "" && File.Exists(p) ? Art.Get(p, w.W, w.H) : null; if (b != null) { Pic(g, b, 0, 0, w.W, w.H, 29); using (GraphicsPath q = Panel2.Round(new RectangleF(0.5f, 0.5f, w.W - 1, w.H - 1), 29)) using (Pen e = new Pen(Color.FromArgb(70, 255, 255, 255))) g.DrawPath(e, q); return; }
        Icon(g, "\uE91B", 34, Ink(210), 0, w.H / 2 - 38, w.W, 44); C(g, p == "" ? "Click to choose a photo" : "Loading\u2026", Reg(12.5f), 215, 0, w.H / 2 + 12, w.W, 22);
    }
    static void Quote(Graphics g, Widget w) {
        string t = w.Opt("text", "Click to write something"), by = w.Opt("by", ""), st = w.Style; if (st == "wide") t = t.ToUpper(); float room = w.H - (by == "" ? 28 : 52), size = w.CH == 2 ? 64 : 46;
        using (StringFormat sf = new StringFormat()) { sf.Alignment = sf.LineAlignment = StringAlignment.Center; for (; size > 11; size -= 1.5f) using (Font f = QuoteFont(st, size)) { SizeF z = g.MeasureString(t, f, w.W - 28, sf); if (z.Height > room) continue; bool fits = true; foreach (string x in t.Split(' ')) if (g.MeasureString(x, f).Width > w.W - 26) fits = false; if (fits) break; } using (Font f = QuoteFont(st, size)) using (Brush b = new SolidBrush(acc)) g.DrawString(t, f, b, new RectangleF(14, 14, w.W - 28, room), sf); }
        if (by != "") C(g, by, Reg(13), 205, 14, w.H - 36, w.W - 28, 22);
    }
    static Font QuoteFont(string s, float px) { return s == "serif" ? Face("Sitka Display", "Georgia", px) : s == "hand" ? Face("Segoe Script", "Segoe UI", px * 0.9f) : s == "type" ? Face("Cascadia Mono", "Consolas", px * 0.86f) : s == "wide" ? Face("Bahnschrift", "Segoe UI", px) : Semi(px); }
    static readonly Dictionary<string, Bitmap> icons = new Dictionary<string, Bitmap>();
    public static string AppName(string item) {      // each line is what to open, then its name
        string[] p = item.Split('\t'); if (p.Length > 1 && p[1] != "") return p[1]; string s = p[0]; if (s.StartsWith("shell:")) { s = s.Substring(s.LastIndexOf('\\') + 1); int i = s.IndexOf('!'); if (i > 0) s = s.Substring(0, i); i = s.IndexOf('_'); if (i > 0) s = s.Substring(0, i); return s.Substring(s.LastIndexOf('.') + 1); } return Path.GetFileNameWithoutExtension(s);
    }
    static List<string> AppList(Widget w) { List<string> r = new List<string>(); int max = w.Size == "S" ? 4 : w.Size == "L" ? 16 : 8; string s = w.Opt("items", ""); if (s != "") foreach (string x in s.Split('\n')) r.Add(x.Split('\t')[0]); if (r.Count > max) r.RemoveRange(max, r.Count - max); return r; }
    static void Apps(Graphics g, Widget w) {
        string[] all = w.Opt("items", "").Split('\n'); List<string> a = AppList(w); if (a.Count == 0) { Icon(g, "\uE71D", 34, Ink(210), 0, w.H / 2 - 38, w.W, 44); C(g, "Click to add apps", Reg(13), 215, 0, w.H / 2 + 12, w.W, 22); return; }
        int n = w.CW == 1 ? 2 : 4, rows = w.CH == 2 ? 4 : 2; float cw = (w.W - 20f) / n, ch = (w.H - 20f) / rows; for (int i = 0; i < a.Count; i++) { Bitmap b; if (!icons.TryGetValue(a[i], out b)) { try { b = Panel2.LoadIcon(a[i], 96); } catch { b = null; } icons[a[i]] = b; } if (b != null) g.DrawImage(b, new RectangleF(10 + i % n * cw + (cw - 42) / 2, 10 + i / n * ch + (ch - 60) / 2, 42, 42)); C(g, AppName(all[i]), Reg(11), 225, 10 + i % n * cw, 10 + i / n * ch + (ch - 60) / 2 + 44, cw, 16); }
    }
    static void Countdown(Graphics g, Widget w, DateTime d) {
        DateTime to; string t = w.Opt("title", "New Year"); if (!Dates.Read(w.Opt("date", w.Opt("title", "") == "" ? Dates.Save(new DateTime(d.Year + 1, 1, 1)) : ""), out to)) { C(g, t, Semi(16), 255, 8, w.H / 2 - 28, w.W - 16, 26); C(g, "Click to pick a day", Reg(12.5f), 220, 0, w.H / 2, w.W, 24); return; }     // a title on its own never gets a date you didn't choose
        int n = (int)(to.Date - d.Date).TotalDays; if (w.Size == "V") { Icon(g, "\uE916", 30, Ink(215), 0, 26, 160, 40); Put(g, Math.Abs(n).ToString("N0"), Semi(Math.Abs(n) > 999 ? 52 : 82), acc, -10, 78, 180, 100, StringAlignment.Center); C(g, n == 0 ? "It's today" : (Math.Abs(n) == 1 ? "day" : "days") + (n > 0 ? " to go" : " ago"), Reg(14), 210, 0, 176, 160, 22); C(g, t, Semi(18), 255, 8, 230, 144, 28); C(g, to.ToString("d MMM yyyy"), Reg(13.5f), 205, 0, 258, 160, 22); return; }
        Put(g, Math.Abs(n).ToString("N0"), Semi(Math.Abs(n) > 999 ? 48 : 66), acc, w.Size == "S" ? -10 : 8, 20, w.Size == "S" ? 180 : 150, 82, StringAlignment.Center); string word = n == 0 ? "It's today" : (Math.Abs(n) == 1 ? "day" : "days") + (n > 0 ? " to go" : " ago");
        if (w.Size == "S") { C(g, word, Reg(13), 210, 0, 95, 160, 20); C(g, t, Semi(15), 255, 8, 116, 144, 24); } else { C(g, word, Reg(13), 210, 8, 98, 150, 20); L(g, t, Semi(20), 255, 166, 46, 158, 32); L(g, to.ToString("d MMMM yyyy"), Reg(14), 210, 167, 76, 158, 22); }
    }

    // ------------------------------------------------------------ what a click does
    static void Go(string s) { Process.Start(new ProcessStartInfo(s) { UseShellExecute = true }); }
    static RectangleF Gear(Widget w) { return new RectangleF(w.W - 40, 10, 30, 30); }
    public static void Click(Widget w, Point p) {
        if (Gear(w).Contains(p)) { Program.EditWidget(w); return; }
        switch (w.Type) {
            case "system": Program.OpenSystem(); break; case "weather": case "clock": case "calendar": case "photo": case "quote": case "countdown": Program.EditWidget(w); break;
            case "todo": { int k = (p.Y - 41) / 32; if (p.Y < 41 || k >= Math.Min(TodoRows(w), Todo.Items.Count)) Program.OpenTodo(); else Todo.Tick(Todo.Items[k]); break; }
            case "music": { bool m = w.Size == "M"; int x = p.X - (m ? 162 : 16); if (Media.Has) { if (p.Y > (m ? 94 : w.Size == "V" ? 256 : 112) && x >= 0 && x < 130) Media.Do(x / 43 + 1); } else if (global::Music.On && p.Y > (m ? 94 : w.Size == "V" ? 256 : 112)) global::Music.Held = !global::Music.Held; else Program.OpenBack(); break; }
            case "youtube": { if (!Channel.Has) { Program.EditWidget(w); break; } int i = -1; if (w.Size == "V") { if (p.Y > 164) i = (p.Y - 166) / 54; } else if (w.Size != "S") { if (p.X > 162 && p.Y < 154) i = (p.Y - 10) / 46; else if (p.Y > 164) i = 3 + (p.Y - 166) / 53; } Go(i >= 0 && i < Channel.Videos.Count ? "https://www.youtube.com/watch?v=" + Channel.Videos[i].Id : "https://www.youtube.com/" + Cfg.Get("yt.handle", "")); break; }
            case "instagram": { if (!Insta.Has) { Program.EditWidget(w); break; } int i = -1; if (w.Size == "V") { if (p.Y > 158) i = Math.Min(1, (p.X - 12) / 69); } else if (w.Size != "S") { if (p.X > 162 && p.Y < 156) i = (p.X - 163) / 54; else if (p.Y > 162) i = 3 + (p.X - 12) / 104; } Go(i >= 0 && i < Insta.Posts.Count && Insta.Posts[i].Link != "" ? Insta.Posts[i].Link : "https://www.instagram.com/" + Insta.User + "/"); break; }
            case "apps": { List<string> a = AppList(w); int n = w.CW == 1 ? 2 : 4, rows = w.CH == 2 ? 4 : 2, i = Math.Min(n - 1, Math.Max(0, (int)((p.X - 10) / ((w.W - 20f) / n)))) + n * Math.Min(rows - 1, Math.Max(0, (int)((p.Y - 10) / ((w.H - 20f) / rows)))); if (i < a.Count) Go(a[i]); else Program.EditWidget(w); break; }
        }
    }
}
