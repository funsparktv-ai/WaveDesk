// The widget board: a grid of small, medium and large widgets that can be dragged, coloured, added and removed.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

class Widget {
    public const int U = 160, GAP = 14, STEP = U + GAP;
    public string Type, Size = "S", Tint = "glass", Accent = "white"; public int Col, Row; public readonly Dictionary<string, string> O = new Dictionary<string, string>();
    public float X = -1, Y; public Bitmap Pic; public bool Hot; public float Show = 1, Lift; public string Key = ""; public Catch Hit; public bool Drag; public Point Grab;
    public int CW { get { return Size == "S" || Size == "V" ? 1 : 2; } } public int CH { get { return Size == "L" || Size == "V" ? 2 : 1; } }
    public int W { get { return Type == "search" ? 420 : CW * STEP - GAP; } } public int H { get { return Type == "search" ? 46 : CH * STEP - GAP; } }
    public string Opt(string k, string d) { string v; return O.TryGetValue(k, out v) && v != "" ? v : d; }
    public string Look { get { string s = Size + Tint + Accent + (Hot ? "*" : ""); foreach (KeyValuePair<string, string> p in O) s += "|" + p.Key + "=" + p.Value; return s; } }

    public class Kind { public string Type, Name, Glyph, Sizes, Start; public string About { get { switch (Type) { case "clock": return "The time here, or in other cities"; case "calendar": return "This month, or just today"; case "weather": return "Now, the next hours and days"; case "system": return "Processor, graphics, memory, battery, disk"; case "todo": return "Tasks you can tick off"; case "youtube": return "A channel's subscribers and videos"; case "instagram": return "Your followers and posts. Needs a key"; case "music": return "What is playing, with controls"; case "photo": return "One photo, or a slideshow"; case "quote": return "Any words you like, in big letters"; case "apps": return "Buttons that open your apps"; default: return "Days until something"; } } } public string[] Styles = new string[0], StyleNames = new string[0]; public string[] Fields = new string[0]; }   // a field is key:label:hint
    static Kind K(string t, string n, string g, string z, string st, string styles, string names, params string[] f) { Kind k = new Kind(); k.Type = t; k.Name = n; k.Glyph = g; k.Sizes = z; k.Start = st; if (styles != "") { k.Styles = styles.Split(','); k.StyleNames = names.Split(','); } k.Fields = f; return k; }
    public static readonly Kind[] Kinds = {
        K("clock", "Clock", "\uE823", "SMV", "S", "analog,digital,world", "Round,Digital,World", "cities:Cities:New York, London, Tokyo, Dubai"),
        K("calendar", "Calendar", "\uE787", "SMV", "S", "month,day", "Month,Big day"),
        K("weather", "Weather", "\uE706", "SMVL", "M", "c,f", "Celsius,Fahrenheit", "@city:City:Type your city"),
        K("system", "System", "\uE950", "SMV", "M", "mixed,one", "Colourful,Highlight colour"),
        K("todo", "To do", "\uE73A", "SMVL", "M", "", ""),
        K("youtube", "YouTube", "\uE714", "SMVL", "M", "", "", "@youtube:Channel:@name"),
        K("instagram", "Instagram", "\uE722", "SMVL", "M", "", "", "@igkey:Access key:Paste your key here", "@iguser:Account number:Your Instagram account number"),
        K("music", "Music", "\uE8D6", "SMV", "S", "", ""),
        K("photo", "Photo", "\uE91B", "SMVL", "M", "", ""),
        K("quote", "Quote", "\uE8BD", "SMVL", "M", "modern,serif,hand,type,wide", "Plain,Serif,Script,Typed,Capitals", "text:Text:Something you like", "by:From:Who said it (optional)"),
        K("apps", "Apps", "\uE71D", "SMVL", "S", "", ""),
        K("countdown", "Countdown", "\uE916", "SMV", "S", "", "", "title:Title:What are you waiting for?", "date:Date:Pick a day below, or type one") };
    public static string SizeName(string s) { return s == "S" ? "Small" : s == "M" ? "Wide" : s == "V" ? "Tall" : "Large"; }
    public Kind Info { get { foreach (Kind k in Kinds) if (k.Type == Type) return k; return Kinds[0]; } }
    public string Style { get { return Info.Styles.Length == 0 ? "" : Opt("style", Info.Styles[0]); } }

    public static readonly string[] Tints = { "glass", "none", "dark", "white", "pink", "purple", "blue", "green", "orange", "red" }, Accents = { "white", "yellow", "pink", "mint", "sky", "coral" };
    public static float[] TintOf(string t) {
        switch (t) { case "dark": return new float[] { 0.055f, 0.05f, 0.10f, 0.66f }; case "white": return new float[] { 0.98f, 0.97f, 1f, 0.88f }; case "pink": return new float[] { 1f, 0.50f, 0.68f, 0.58f }; case "purple": return new float[] { 0.46f, 0.30f, 0.88f, 0.55f }; case "blue": return new float[] { 0.20f, 0.45f, 0.92f, 0.55f };
            case "green": return new float[] { 0.14f, 0.62f, 0.48f, 0.55f }; case "orange": return new float[] { 0.96f, 0.54f, 0.26f, 0.60f }; case "red": return new float[] { 0.88f, 0.24f, 0.34f, 0.55f }; default: return new float[] { 0, 0, 0, 0 }; }
    }
    public static Color AccentOf(string a) { switch (a) { case "yellow": return Color.FromArgb(255, 212, 92); case "pink": return Color.FromArgb(255, 142, 190); case "mint": return Color.FromArgb(126, 240, 180); case "sky": return Color.FromArgb(128, 204, 255); case "coral": return Color.FromArgb(255, 128, 112); default: return Color.White; } }

    public string Line() { List<string> o = new List<string>(); foreach (KeyValuePair<string, string> p in O) o.Add(Uri.EscapeDataString(p.Key) + "=" + Uri.EscapeDataString(p.Value)); return string.Join("|", new string[] { Type, Size, Col.ToString(), Row.ToString(), Tint, Accent, string.Join("&", o.ToArray()) }); }
    public static Widget Parse(string l) {
        string[] p = l.Split('|'); if (p.Length < 6) return null; Widget w = new Widget(); w.Type = p[0]; w.Size = p[1]; int c, r; if (!int.TryParse(p[2], out c) || !int.TryParse(p[3], out r)) return null; w.Col = c; w.Row = r; w.Tint = p[4]; w.Accent = p[5];
        if (p.Length > 6) foreach (string s in p[6].Split('&')) { int i = s.IndexOf('='); if (i > 0) w.O[Uri.UnescapeDataString(s.Substring(0, i))] = Uri.UnescapeDataString(s.Substring(i + 1)); }
        bool known = false; foreach (Kind k in Kinds) if (k.Type == w.Type) known = true; return known ? w : null;
    }
}

partial class Wall {
    public const int MAXW = 13; int TW { get { return w; } } int TH { get { return h; } }      // widgets can be anywhere on the screen, however tall it is
    public readonly List<Widget> Board = new List<Widget>(); int cols, rows, ox, oy; Bitmap board; string file; IntPtr under; bool dirty = true; public bool Sliding;
    int seenMedia = -1, seenWeather = -1, seenTodo = -1, seenChannel = -1, seenInsta = -1, seenArt = -1;

    public void OpenBoard(string dir, IntPtr parent, int dockTop) {
        under = parent; file = Path.Combine(dir, "widgets.txt"); cols = Math.Max(1, (w - 40 + Widget.GAP) / Widget.STEP); rows = Math.Max(1, (dockTop - 44 + Widget.GAP) / Widget.STEP); ox = (w - (cols * Widget.STEP - Widget.GAP)) / 2; oy = 36;
        string was = FileOf("Before the last switch"); if (File.Exists(was)) try { Directory.CreateDirectory(Past); File.Move(was, Path.Combine(Past, "00000000000000000.txt")); } catch { }     // older versions kept one step under this name
        if (Cfg.On("search.bar", false)) bar = NewBar();
        if (File.Exists(file)) foreach (string l in File.ReadAllLines(file)) { Widget x = Widget.Parse(l); if (x != null && Board.Count < Most) { if (!Put(x)) continue; Board.Add(x); } } else Reset();
        int late = 0; if (bar != null) Hook(bar); foreach (Widget x in Board) { Hook(x); if (Motion.On) x.Show = -0.35f - 0.16f * late++; } dirty = true;      // one after another when WaveDesk opens
    }
    // ---- "Don't lock widgets": a widget stays where you drop it, kept as "at" in its options. Its place on the grid is remembered too, for when the lock comes back.
    static bool Loose { get { return Cfg.On("widgets.free", false); } }
    PointF Home(Widget x) {
        float px, py; string at = Loose ? (x.Type == "search" ? Cfg.Get("search.at", "") : x.Opt("at", "")) : ""; string[] p = at.Split(','); if (p.Length == 2 && float.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out px) && float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out py)) return Keep(x, px, py);
        return x.Type == "search" ? new PointF((w - x.W) / 2, oy) : new PointF(ox + x.Col * Widget.STEP, oy + x.Row * Widget.STEP);
    }
    PointF Keep(Widget x, float px, float py) { Rectangle wa = Screen.PrimaryScreen.WorkingArea; return new PointF(Math.Max(0, Math.Min(w - x.W, px)), Math.Max(0, Math.Min(wa.Bottom - x.H, py))); }
    bool Put(Widget x) { return (Loose && (x.Opt("at", "") != "" || (x.Col >= 0 && x.Row >= 0 && x.Col + x.CW <= cols && x.Row + x.CH <= rows))) || Fits(x, x.Col, x.Row) || Place(x); }
    public void SetLoose(bool on) {
        if (on == Loose) return; if (!on) Remember(); Cfg.Set("widgets.free", on); if (!on) {      // back on the grid: everyone goes to the closest free place
            List<Widget> all = new List<Widget>(Board); Board.Clear(); List<Widget> lost = new List<Widget>(); foreach (Widget x in all) { x.O.Remove("at"); if (Close(x)) Board.Add(x); else lost.Add(x); } foreach (Widget x in lost) { Board.Add(x); Drop(x); } if (lost.Count > 0) Program.Offer(lost.Count == 1 ? "1 widget had no room" : lost.Count + " widgets had no room"); }
        if (bar != null) { bar.Hit.Dragging = on ? Pull(bar) : null; } Sliding = true; dirty = true; Save();
    }
    bool Close(Widget x) {
        double best = 1e18; int bc = -1, br = 0; for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++) if (Fits(x, c, r)) { double d = Math.Pow(ox + c * Widget.STEP - x.X, 2) + Math.Pow(oy + r * Widget.STEP - x.Y, 2); if (d < best) { best = d; bc = c; br = r; } } if (bc < 0) return false; x.Col = bc; x.Row = br; return true;
    }
    // ---- the search bar on the desktop: drawn and moved like a widget, but not part of layouts
    Widget bar; int Most { get { return bar == null ? MAXW : MAXW - 1; } } static Widget NewBar() { Widget b = new Widget(); b.Type = "search"; b.Tint = "glass"; b.Accent = "white"; return b; }
    IEnumerable<Widget> Everything() { foreach (Widget x in Board.ToArray()) yield return x; if (bar != null) yield return bar; }
    public bool SetBar(bool on) {
        if (on == (bar != null)) return true; if (on && Board.Count >= MAXW) return false; Cfg.Set("search.bar", on); if (!on) { Widget old = bar; bar = null; Board.Add(old); Drop(old); return true; }
        bar = NewBar(); if (Motion.On) bar.Show = 0; Hook(bar); if (!Loose) foreach (Widget x in Board.ToArray()) if (!Fits(x, x.Col, x.Row)) Close(x); Sliding = true; dirty = true; Save(); return true;
    }
    public void Reset() {   // the starting layout: widgets on both sides, the middle left open
        if (Board.Count > 0) Remember(); foreach (Widget x in Board.ToArray()) Drop(x); int r = cols - 2;
        string[] start = { "clock|S|0|0|glass|white|", "calendar|S|1|0|glass|pink|", "weather|M|0|1|glass|yellow|", "system|M|0|2|glass|white|", "countdown|M|" + r + "|0|glass|white|", "music|M|" + r + "|1|glass|white|", "todo|M|" + r + "|2|glass|white|" };
        foreach (string s in start) { Widget x = Widget.Parse(s); if (Put(x)) { Board.Add(x); if (Motion.On) x.Show = -0.12f * Board.Count; if (under != IntPtr.Zero) Hook(x); } } Save(); if (UndoCount > 0) Program.Offer("Widgets reset");
    }
    // ---- saved layouts: one small file each
    string Shelf { get { return Path.Combine(Path.GetDirectoryName(file), "layouts"); } }
    static string Clean(string n) { foreach (char ch in Path.GetInvalidFileNameChars()) n = n.Replace(ch, ' '); n = n.Trim(' ', '.'); return n.Length > 24 ? n.Substring(0, 24).Trim() : n; }
    public string FileOf(string n) { return Path.Combine(Shelf, n + ".txt"); }
    public List<string> Layouts() { List<string> r = new List<string>(); if (Directory.Exists(Shelf)) foreach (string f in Directory.GetFiles(Shelf, "*.txt")) r.Add(Path.GetFileNameWithoutExtension(f)); r.Sort(StringComparer.OrdinalIgnoreCase); return r; }
    List<string> Lines() { List<string> o = new List<string>(); foreach (Widget x in Board) o.Add(x.Line()); return o; }
    public string SaveLayout(string n) { n = Clean(n); if (n == "") return ""; Directory.CreateDirectory(Shelf); File.WriteAllLines(FileOf(n), Lines().ToArray()); return n; }
    public static List<Widget> ReadLayout(string f) { List<Widget> r = new List<Widget>(); if (File.Exists(f)) foreach (string l in File.ReadAllLines(f)) { Widget x = Widget.Parse(l); if (x != null) r.Add(x); } return r; }
    public bool Showing(string n) { List<string> a = Lines(), b = new List<string>(); foreach (Widget x in ReadLayout(FileOf(n))) b.Add(x.Line()); a.Sort(StringComparer.Ordinal); b.Sort(StringComparer.Ordinal); return string.Join("\n", a.ToArray()) == string.Join("\n", b.ToArray()); }   // is this layout really what is on the screen?

    // ---- undo: the last ten arrangements
    string Past { get { return Path.Combine(Shelf, "undo"); } }
    string[] Steps() { if (!Directory.Exists(Past)) return new string[0]; string[] f = Directory.GetFiles(Past, "*.txt"); Array.Sort(f, StringComparer.Ordinal); return f; }
    public int UndoCount { get { return Steps().Length; } }
    public void Remember() {
        string[] f = Steps(), now = Lines().ToArray(); if (f.Length > 0 && string.Join("\n", File.ReadAllLines(f[f.Length - 1])) == string.Join("\n", now)) return;
        Directory.CreateDirectory(Past); File.WriteAllLines(Path.Combine(Past, DateTime.UtcNow.ToString("yyyyMMddHHmmssfff") + ".txt"), now); for (int i = 0; i < f.Length - 9; i++) File.Delete(f[i]);
    }
    public void Undo() { string[] f = Steps(); if (f.Length == 0) return; string p = f[f.Length - 1]; List<Widget> l = ReadLayout(p); File.Delete(p); Show(l); }
    public void UseLayout(string n) { if (!File.Exists(FileOf(n)) || Showing(n)) return; List<Widget> l = ReadLayout(FileOf(n)); Remember(); Show(l); Program.Offer("Using " + n); }
    public void Remove(Widget x) { Remember(); Drop(x); Program.Offer(x.Info.Name + " removed"); }
    void Show(List<Widget> want) {
        List<Widget> old = new List<Widget>(Board); Dictionary<Widget, PointF> from = new Dictionary<Widget, PointF>();
        foreach (Widget x in want) { Widget o = old.Find(delegate(Widget q) { return q.Type == x.Type; }); if (o != null) { from[x] = new PointF(o.X, o.Y); old.Remove(o); } }     // the same kind of widget glides to its new place
        foreach (Widget x in Board.ToArray()) Drop(x, old.Contains(x)); foreach (Widget x in want) { if (Board.Count >= Most || !Put(x)) continue; Board.Add(x); Hook(x); PointF p; if (from.TryGetValue(x, out p)) { x.X = p.X; x.Y = p.Y; } else if (Motion.On) x.Show = -0.1f; }
        Sliding = true; dirty = true; Save();
    }
    void Hook(Widget x) {
        PointF h = Home(x); x.X = h.X; x.Y = h.Y; x.Hit = new Catch("WaveDesk widget", under, false);
        x.Hit.Hit = delegate(Point p, bool right) { if (right && x == bar) BarMenu(); else if (right) WidgetMenu(x); else Faces.Click(x, p); };
        x.Hit.Hovered = delegate(bool on) { x.Hot = on; second = -1; };
        x.Hit.Dragging = x != bar || Loose ? Pull(x) : null;
        x.Hit.DragDone = delegate { x.Drag = false; Land(x); }; x.Hit.Place(new Rectangle((int)x.X, (int)x.Y, x.W, x.H));
    }
    Action<Point> Pull(Widget x) { return delegate(Point s) { if (!x.Drag) { x.Drag = true; x.Grab = new Point(s.X - (int)x.X, s.Y - (int)x.Y); if (x != bar) { Board.Remove(x); Board.Add(x); } } x.X = s.X - x.Grab.X; x.Y = s.Y - x.Grab.Y; Sliding = true; dirty = true; }; }
    void BarMenu() { ContextMenuStrip m = Menus.New(); Menus.Add(m, "Open search", Program.OpenSearch); Menus.Add(m, "Hide the search bar", delegate { SetBar(false); }); Menus.Add(m, "WaveDesk settings", Program.OpenSettings); Menus.Pop(m); }
    static bool Cross(float ax, float ay, Widget a, PointF b, Widget o) { return ax < b.X + o.W && b.X < ax + a.W && ay < b.Y + o.H && b.Y < ay + a.H; }
    bool Fits(Widget x, int c, int r) { if (c < 0 || r < 0 || c + x.CW > cols || r + x.CH > rows) return false; float px = ox + c * Widget.STEP, py = oy + r * Widget.STEP; if (bar != null && Cross(px, py, x, Home(bar), bar)) return false; if (Loose) { foreach (Widget o in Board) if (o != x && Cross(px, py, x, Home(o), o)) return false; return true; } foreach (Widget o in Board) if (o != x && c < o.Col + o.CW && o.Col < c + x.CW && r < o.Row + o.CH && o.Row < r + x.CH) return false; return true; }
    bool Place(Widget x) { for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++) if (Fits(x, c, r)) { x.Col = c; x.Row = r; return true; } return false; }
    void Land(Widget x) {   // snap to the nearest free spot, or trade places with a widget of the same size
        Program.Did("widget"); if (Loose) {      // not locked: it stays right here
            PointF k = Keep(x, x.X, x.Y); string at = ((int)Math.Round(k.X)).ToString() + "," + ((int)Math.Round(k.Y)).ToString(); if (x == bar) Cfg.Set("search.at", at); else { x.O["at"] = at; x.Col = Math.Max(0, Math.Min(cols - x.CW, (int)Math.Round((k.X - ox) / Widget.STEP))); x.Row = Math.Max(0, Math.Min(rows - x.CH, (int)Math.Round((k.Y - oy) / Widget.STEP))); } Sliding = true; dirty = true; Save(); return; }
        int c = Math.Max(0, Math.Min(cols - x.CW, (int)Math.Round((x.X - ox) / Widget.STEP))), r = Math.Max(0, Math.Min(rows - x.CH, (int)Math.Round((x.Y - oy) / Widget.STEP)));
        if (!Fits(x, c, r)) {
            Widget swap = null; foreach (Widget o in Board) if (o != x && o.Col == c && o.Row == r && o.Size == x.Size) swap = o;
            if (swap != null) { swap.Col = x.Col; swap.Row = x.Row; }
            else { double best = 1e9; int bc = x.Col, br = x.Row; for (int i = 0; i < rows; i++) for (int j = 0; j < cols; j++) if (Fits(x, j, i)) { double d = Math.Pow(j * Widget.STEP + ox - x.X, 2) + Math.Pow(i * Widget.STEP + oy - x.Y, 2); if (d < best) { best = d; bc = j; br = i; } } c = bc; r = br; }
        }
        x.Col = c; x.Row = r; Sliding = true; dirty = true; Save();
    }
    public void Save() { List<string> o = new List<string>(); foreach (Widget x in Board) o.Add(x.Line()); try { File.WriteAllLines(file, o.ToArray()); } catch (Exception e) { Program.Log(e); } }
    public void Changed(Widget x) { x.Key = ""; dirty = true; Save(); }
    public bool Resize(Widget x, string size) {
        string was = x.Size; int c = x.Col, r = x.Row; x.Size = size; if (!(Loose && x.Opt("at", "") != "") && !Fits(x, c, r)) { bool ok = false; for (int dc = 0; dc >= -1 && !ok; dc--) for (int dr = 0; dr >= -1 && !ok; dr--) if (Fits(x, c + dc, r + dr)) { x.Col = c + dc; x.Row = r + dr; ok = true; } if (!ok && !Place(x)) { x.Size = was; return false; } }
        if (x.Pic != null) { x.Pic.Dispose(); x.Pic = null; } if (Motion.On) x.Show = 0.45f; Sliding = true; Changed(x); return true;
    }
    public Widget Add(string type) {
        if (Board.Count >= Most) return null; Widget x = new Widget(); x.Type = type; x.Size = x.Info.Start; if (type == "photo") x.Tint = "dark"; if (!Place(x)) { x.Size = "S"; if (!Place(x)) return null; } Board.Add(x); Hook(x); if (Motion.On) x.Show = 0; Changed(x); return x;
    }
    readonly List<Widget> leaving = new List<Widget>(); double tiled;
    public void Drop(Widget x) { Drop(x, true); }
    void Drop(Widget x, bool seen) { Board.Remove(x); if (seen && x.Pic != null && Motion.On && leaving.Count < 6) { Widget o = new Widget(); o.Type = x.Type; o.Size = x.Size; o.Tint = x.Tint; o.X = x.X; o.Y = x.Y; o.Pic = x.Pic; x.Pic = null; leaving.Add(o); } if (x.Hit != null) { Catch h = x.Hit; x.Hit = null; h.Place(Rectangle.Empty); h.BeginInvoke((MethodInvoker)delegate { h.Dispose(); }); } if (x.Pic != null) { x.Pic.Dispose(); x.Pic = null; } dirty = true; if (file != null && x.Type != "search") Save(); }

    void WidgetMenu(Widget x) {
        ContextMenuStrip m = Menus.New(); Menus.Add(m, "Edit " + x.Info.Name.ToLowerInvariant(), delegate { Program.EditWidget(x); }); ToolStripMenuItem z = Menus.Sub(m, "Size"), t = Menus.Sub(m, "Colour");
        foreach (char q in x.Info.Sizes) { string s = q.ToString(); Menus.AddTo(z, (s == x.Size ? "\u2022 " : "") + (s == "M" ? "Medium, wide" : s == "V" ? "Medium, tall" : Widget.SizeName(s)), delegate { if (!Resize(x, s)) Program.Say("There's no room for that size. Move or remove a widget first."); }); }
        foreach (string s0 in Widget.Tints) { string s = s0; Menus.AddTo(t, (s == x.Tint ? "\u2022 " : "") + (s == "none" ? "No background" : char.ToUpper(s[0]) + s.Substring(1)), delegate { x.Tint = s; Changed(x); }); }
        Menus.Add(m, "Remove", delegate { Remove(x); }); m.Items.Add(new ToolStripSeparator()); ToolStripMenuItem y = Menus.Sub(m, "Layouts"); foreach (string n0 in Layouts()) { string n = n0; Menus.AddTo(y, (Showing(n) ? "\u2022 " : "") + n, delegate { UseLayout(n); }); } if (UndoCount > 0) Menus.AddTo(y, "Undo last change", Undo); Menus.AddTo(y, "Save or manage\u2026", Program.OpenLayouts); Menus.Add(m, "Add a widget\u2026", Program.OpenGallery); Menus.Add(m, "WaveDesk settings", Program.OpenSettings); Menus.Pop(m);
    }

    bool TilesDue { get { return dirty || Sliding || Faces.Moving || DateTime.Now.Second != second || seenMedia != Media.Version || seenWeather != Weather.Version || seenTodo != Todo.Version || seenChannel != Channel.Version || seenInsta != Insta.Version || seenArt != Art.Version; } }
    static RectangleF Place(Widget x, bool gone) {      // where it is drawn right now: growing, lifted, or shrinking away
        if (x.Show <= 0) return RectangleF.Empty; float z = x.Show >= 1 ? 1 + 0.035f * x.Lift : gone ? 0.82f + 0.18f * x.Show : 0.62f + 0.38f * Motion.Pop(x.Show); float px = (float)Math.Round(x.X), py = (float)Math.Round(x.Y); return z == 1 ? new RectangleF(px, py, x.W, x.H) : new RectangleF(px + x.W * (1 - z) / 2, py + x.H * (1 - z) / 2, x.W * z, x.H * z);
    }
    static void Stamp(Graphics g, Widget x, Rectangle part, bool gone) {
        if (x.Pic == null) return; RectangleF at = Place(x, gone); if (at.IsEmpty || !at.IntersectsWith(part)) return; if (x.Show >= 1) { g.DrawImage(x.Pic, at.X, at.Y, at.Width, at.Height); return; }
        using (ImageAttributes a = new ImageAttributes()) { ColorMatrix m = new ColorMatrix(); m.Matrix33 = Math.Min(1, x.Show * (gone ? 1 : 1.7f)); a.SetColorMatrix(m); g.DrawImage(x.Pic, new PointF[] { new PointF(at.X, at.Y), new PointF(at.Right, at.Y), new PointF(at.X, at.Bottom) }, new RectangleF(0, 0, x.W, x.H), GraphicsUnit.Pixel, a); }
    }
    void DrawTiles() {
        DateTime d = DateTime.Now; second = d.Second; seenMedia = Media.Version; seenWeather = Weather.Version; seenTodo = Todo.Version; seenChannel = Channel.Version; seenInsta = Insta.Version; seenArt = Art.Version;
        bool all = dirty || board == null, slide = false; dirty = false; double clock2 = Motion.Now; float dt = (float)Math.Min(0.05, clock2 - tiled); tiled = clock2; Faces.Moving = false; Rectangle part = Rectangle.Empty;     // part: the only area that needs new pixels
        foreach (Widget x in Everything()) {
            string k = x.Look + Faces.State(x, d); if (k != x.Key || x.Pic == null) { x.Key = k; Rectangle at = new Rectangle((int)Math.Round(x.X), (int)Math.Round(x.Y), x.W, x.H); part = part.IsEmpty ? at : Rectangle.Union(part, at); if (x.Pic == null) x.Pic = new Bitmap(x.W, x.H, PixelFormat.Format32bppArgb); try { Faces.Draw(x, d); } catch (Exception e) { Program.Log(e); } }
            if (x.Show < 1) { x.Show = Motion.On ? Math.Min(1, x.Show + dt / 0.36f) : 1; slide = all = true; } float up = x.Drag ? 1 : 0; if (Math.Abs(up - x.Lift) > 0.01f) { x.Lift += (up - x.Lift) * Math.Min(1, dt * 14); all = true; if (!x.Drag) slide = true; } else x.Lift = up;
            if (x.Drag) { slide = all = true; continue; } PointF ho = Home(x); float tx = ho.X, ty = ho.Y, dx = tx - x.X, dy = ty - x.Y; if (dx == 0 && dy == 0) { if (x.Hit != null) x.Hit.Place(new Rectangle((int)tx, (int)ty, x.W, x.H)); continue; }
            all = true; if (Math.Abs(dx) + Math.Abs(dy) < 1) { x.X = tx; x.Y = ty; } else { x.X += dx * 0.26f; x.Y += dy * 0.26f; } slide = true;
        }
        for (int i = leaving.Count - 1; i >= 0; i--) { Widget o = leaving[i]; o.Show -= dt / 0.20f; all = slide = true; if (o.Show <= 0) { o.Pic.Dispose(); leaving.RemoveAt(i); } }
        Sliding = slide; if (!all && part.IsEmpty) return; if (board == null) board = new Bitmap(TW, TH, PixelFormat.Format32bppArgb);
        if (all) part = new Rectangle(0, 0, TW, TH); else part.Intersect(new Rectangle(0, 0, TW, TH));
        using (Graphics g = Graphics.FromImage(board)) { g.SetClip(part); g.Clear(Color.Transparent); foreach (Widget x in Everything()) Stamp(g, x, part, false); foreach (Widget x in leaving) Stamp(g, x, part, true); }
        for (int i = 0; i < MAXW; i++) { int k = bar == null ? i : i - 1, gone = k - Board.Count; Widget x = k < 0 ? bar : gone < 0 ? Board[k] : gone < leaving.Count ? leaving[gone] : null; SetGlass(i, x == null || x.Tint == "none" ? RectangleF.Empty : Place(x, gone >= 0)); float[] q = Widget.TintOf(x == null ? "" : x.Tint); for (int j = 0; j < 4; j++) c[92 + i * 4 + j] = q[j]; }
        c[11] = Math.Min(MAXW, Board.Count + leaving.Count + (bar == null ? 0 : 1)); gpu.SetClock(board, part);     // when nothing moved, only the changed part is sent
    }
}

// Change one widget. Opens beside it, so you can see what you are doing.
class WidgetEditor : GlassWindow {
    Widget w; int focus = -1; readonly Field f = new Field(400); string note = ""; DateTime month = DateTime.Now; public WidgetEditor() : base("WaveDesk widget") { }
    string[] Fs { get { List<string> l = new List<string>(); foreach (string s in w.Info.Fields) if (!(s.StartsWith("cities") && w.Style != "world") && !(s.StartsWith("@iguser") && !Insta.Lost && Cfg.Get("ig.user", "") == "")) l.Add(s); return l.ToArray(); } }      // only what matters right now
    string[] Apps { get { string s = w.Opt("items", ""); return s == "" ? new string[0] : s.Split('\n'); } }
    int Need() { int h = 58 + 62 + 70 + 62; if (w.Type != "photo") h += 62; if (w.Info.Styles.Length > 0) h += 62; h += Fs.Length * 62; if (w.Type == "photo") h += 48; if (w.Type == "apps") h += 48 + Math.Min(8, Apps.Length) * 32; if (w.Type == "countdown") h += 176; if (w.Type == "instagram") h += 78; if (w.Type == "system") { h += 62; foreach (string p in Several) h += 21 + 30 * (Options(p).Count + (p == "disk" ? 0 : 1)) + 10; if (w.Size == "M") h += 62; } return h + (note != "" ? 20 : 0); }
    void Fit() { if (Need() != H) Present(420, Need(), false, -1); else Redraw(); }
    public void Edit(Widget x) {
        Commit(); w = x; focus = -1; note = ""; DateTime d; month = Dates.Read(w.Opt("date", ""), out d) ? d : DateTime.Now; if (Fs.Length > 0 && Read(w, Fs[0].Split(':')[0]) == "") { focus = 0; f.Set(""); }     // empty: start typing straight away
        Open = false; Beside = new Rectangle((int)x.X, (int)x.Y, x.W, x.H); CloseOnBlur = true; Present(420, Need(), true, -1);
    }
    static string Read(Widget w, string key) { DateTime d; return key == "@city" ? Cfg.Get("weather.city", "") : key == "@youtube" ? Cfg.Get("yt.handle", "") : key == "@igkey" ? (Cfg.Get("ig.keyfile", "") != "" ? "From " + System.IO.Path.GetFileName(Cfg.Get("ig.keyfile", "")) : Insta.Keyed ? "\u2022\u2022\u2022\u2022\u2022\u2022\u2022\u2022 saved" : "") : key == "@iguser" ? Cfg.Get("ig.user", "") : key == "date" && Dates.Read(w.Opt(key, ""), out d) ? d.ToString("dddd, d MMMM yyyy") : w.Opt(key, ""); }
    void Commit() {
        if (w == null || focus < 0) return; string key = Fs[Math.Min(focus, Fs.Length - 1)].Split(':')[0], t = f.T.Trim(); focus = -1; note = ""; if (t == Read(w, key)) return;
        if (key == "@city") Weather.SetCity(t); else if (key == "@youtube") Channel.Set(t); else if (key == "@igkey") Insta.Paste(t); else if (key == "@iguser") { Cfg.Set("ig.user", t); Insta.Set(Cfg.Get("ig.keyfile", "")); } else if (key == "date") { DateTime d; if (t == "") w.O[key] = ""; else if (Dates.Read(t, out d)) { w.O[key] = Dates.Save(d); month = d; } else note = "I couldn't read \u201C" + t + "\u201D as a date"; } else w.O[key] = t; Program.Changed(w);
    }
    int Row(Graphics g, string title, int y) { Text(g, title, 22, y, 13, true, 165); return y + 21; }
    static string TintName(string t) { return t == "none" ? "No background" : t == "glass" ? "Clear glass" : char.ToUpper(t[0]) + t.Substring(1); }
    protected override void Draw(Graphics g) {
        Head(g, w.Info.Name); int y = 58, x; string[] fs = Fs;
        for (int i = 0; i < fs.Length; i++) { int n = i; string[] p = fs[i].Split(new char[] { ':' }, 3); y = Row(g, p[1], y); Rectangle r = new Rectangle(22, y, W - 44, 34); Field v = f; if (focus != i) { v = new Field(400); v.Set(Read(w, p[0])); } Input(g, r, v, p[2], focus == i, 14.5f); Click(r, delegate { if (focus == n) return; Commit(); focus = n; f.Set(p[0] == "@igkey" ? "" : Read(w, p[0])); f.All = f.T != ""; Redraw(); }); y += 41; }
        if (w.Type == "countdown") { Calendar(g, y + 2); y += 176; }
        if (w.Type == "instagram") { TextIn(g, "Instagram only gives numbers to apps with a key. It's free", new RectangleF(18, y, W - 36, 20), 12.5f, false, 185, StringAlignment.Near); TextIn(g, "from Meta, for creator and business accounts.", new RectangleF(18, y + 18, W - 36, 20), 12.5f, false, 185, StringAlignment.Near); Button(g, new Rectangle(22, y + 40, 184, 32), "How to get a key", false, delegate { System.Diagnostics.Process.Start("https://developers.facebook.com/docs/instagram-platform/"); }); Button(g, new Rectangle(214, y + 40, 184, 32), "Use a key file", false, delegate { Pick(2); }); y += 78; }
        if (w.Type == "system") y = SystemOptions(g, y);
        if (w.Type == "photo") { Button(g, new Rectangle(22, y, 184, 36), "Choose a photo", false, delegate { Pick(0); }); Button(g, new Rectangle(214, y, 184, 36), "Slideshow of a folder", false, delegate { Pick(1); }); y += 48; }
        if (w.Type == "apps") { string[] a = Apps; for (int i = 0; i < Math.Min(8, a.Length); i++) { int n = i; Rectangle r = new Rectangle(14, y, W - 28, 30), del = new Rectangle(W - 48, y + 2, 26, 26); if (Over(r)) Fill(g, r, 8, Color.FromArgb(12, 255, 255, 255)); TextIn(g, Faces.AppName(a[i]), new RectangleF(18, y, W - 80, 30), 14, false, 255, StringAlignment.Near); if (Over(del)) Fill(g, del, 7, Look.Lit); Glyph(g, "\uE711", del, 10, Over(del) ? 255 : 180); Click(del, delegate { List<string> l = new List<string>(Apps); if (n < l.Count) l.RemoveAt(n); w.O["items"] = string.Join("\n", l.ToArray()); Program.Changed(w); Fit(); }); y += 32; }
            Button(g, new Rectangle(22, y, W - 44, 36), "Add an app", false, delegate { Widget me = w; Program.Pick("Which app?", delegate(Search.Entry e) { if (e.Launch == null) return; string s = me.Opt("items", ""), one = e.Launch + "\t" + e.Name; me.O["items"] = s == "" ? one : s + "\n" + one; Program.Changed(me); Program.EditWidget(me); }); }); y += 48; }
        if (w.Info.Styles.Length > 0) { y = Row(g, w.Type == "weather" ? "Units" : w.Type == "quote" ? "Letters" : w.Type == "system" ? "Colours" : "Style", y); Choice(g, new Rectangle(22, y, W - 44, 34), w.Info.StyleNames, Array.IndexOf(w.Info.Styles, w.Style), delegate(int n) { Commit(); w.O["style"] = w.Info.Styles[n]; Program.Changed(w); Fit(); }, 13); y += 41; }
        y = Row(g, "Size", y); string[] sz = new string[w.Info.Sizes.Length]; for (int i = 0; i < sz.Length; i++) sz[i] = Widget.SizeName(w.Info.Sizes[i].ToString()); Choice(g, new Rectangle(22, y, W - 44, 34), sz, w.Info.Sizes.IndexOf(w.Size), delegate(int n) { Commit(); note = Program.Resize(w, w.Info.Sizes[n].ToString()) ? "" : "No room for that size. Move or remove a widget first"; Fit(); }, 13); y += 41;
        string over = w.Tint; for (int i = 0; i < Widget.Tints.Length; i++) if (Over(new Rectangle(22 + i * 38, y + 21, 30, 30))) over = Widget.Tints[i]; y = Row(g, "Background: " + TintName(over), y); x = 22;
        foreach (string t0 in Widget.Tints) { string t = t0; float[] c4 = Widget.TintOf(t); Color c = t == "glass" ? Color.FromArgb(70, 255, 255, 255) : t == "none" ? Color.FromArgb(0, 255, 255, 255) : Color.FromArgb(255, (int)(c4[0] * 255), (int)(c4[1] * 255), (int)(c4[2] * 255)); Swatch(g, x, y, c, w.Tint == t, t == "none", delegate { w.Tint = t; Program.Changed(w); Redraw(); }); x += 38; } y += 49;
        if (w.Type != "photo") { y = Row(g, "Highlight", y); x = 22; foreach (string a0 in Widget.Accents) { string a = a0; Swatch(g, x, y, Widget.AccentOf(a), w.Accent == a, false, delegate { w.Accent = a; Program.Changed(w); Redraw(); }); x += 38; } y += 41; }
        if (note != "") TextIn(g, note, new RectangleF(20, H - 80, W - 40, 22), 12.5f, true, 255, StringAlignment.Center);
        Quiet(g, new Rectangle(14, H - 52, 130, 36), "Remove widget", delegate { focus = -1; Hide(); Program.Drop(w); }); Button(g, new Rectangle(W - 166, H - 52, 144, 36), "Done", true, delegate { Commit(); if (note == "") Hide(); else Fit(); });
    }
    // ---- System: what to show, and which one when there are several
    static List<string> Options(string p) { if (p == "gpu") return Sys.CardNames; if (p == "disk") return Sys.Drives; List<string> l = new List<string>(); for (int i = 0; i < Sys.Processors; i++) l.Add(i.ToString()); return l; }
    List<string> Several { get { List<string> r = new List<string>(), on = Parts.Of(w); foreach (string p in new string[] { "gpu", "cpu", "disk" }) { int n = Options(p).Count; if (n > 1 && n < 7 && on.Contains(p)) r.Add(p); } return r; } }
    int SystemOptions(Graphics g, int y) {
        List<string> on = Parts.Of(w); y = Row(g, w.Size == "S" ? "Show two of these" : "Show", y); float cw = (W - 44) / 5f; for (int i = 0; i < 5; i++) { string p = Parts.All[i]; bool yes = on.Contains(p); Rectangle r = new Rectangle((int)(22 + i * cw), y, (int)cw - 4, 34); Fill(g, r, 9, yes ? Look.Lit : Mix(Look.Well, Look.Raised, Hot(r))); Edge(g, r, 9, yes ? Accent : Look.Line, yes ? 1.4f : 1); Say(g, Parts.Names[i], r, 12, yes, yes ? Look.Ink : Look.Dim, StringAlignment.Center); Click(r, delegate { Parts.Toggle(w, p); Program.Changed(w); Fit(); }); } y += 41;
        foreach (string p0 in Several) { string p = p0; y = Row(g, p == "gpu" ? "Graphics card" : p == "cpu" ? "Processor" : "Disk", y); string now = w.Opt(p, ""); List<string> o = Options(p); if (p != "disk") o.Insert(0, ""); foreach (string v0 in o) { string v = v0; bool me = now == v || (p == "disk" && now == "" && v == "C"); Rectangle r = new Rectangle(14, y, W - 28, 28); if (Over(r)) Fill(g, r, 8, Color.FromArgb(12, 255, 255, 255)); Check(g, 24, y + 5, me, Over(r), true); TextIn(g, v == "" ? (p == "gpu" ? "Whichever is busiest" : "All together") : p == "cpu" ? "Processor " + (int.Parse(v) + 1) : p == "disk" ? "Disk " + v : v.Replace("(R)", "").Replace("(TM)", ""), new RectangleF(52, y, W - 80, 28), 14, me, 255, StringAlignment.Near); Click(r, delegate { w.O[p] = v; Program.Changed(w); Redraw(); }); y += 30; } y += 10; }
        if (w.Size == "M") { y = Row(g, "Moving graph", y); string[] k = { "cpu", "gpu", "mem", "none" }; Choice(g, new Rectangle(22, y, W - 44, 34), new string[] { "Processor", "Graphics", "Memory", "None" }, Array.IndexOf(k, w.Opt("graph", "cpu")), delegate(int n) { w.O["graph"] = k[n]; Program.Changed(w); }, 13); y += 41; } return y;
    }
    void Calendar(Graphics g, int y) {   // click a day instead of typing one
        DateTime one = new DateTime(month.Year, month.Month, 1), on; bool has = Dates.Read(w.Opt("date", ""), out on); Rectangle a = new Rectangle(22, y, 28, 26), b = new Rectangle(W - 50, y, 28, 26); if (Over(a)) Fill(g, a, 9, Color.FromArgb(60, 255, 255, 255)); if (Over(b)) Fill(g, b, 9, Color.FromArgb(60, 255, 255, 255)); Glyph(g, "\uE76B", a, 12, 235); Glyph(g, "\uE76C", b, 12, 235); Click(a, delegate { month = one.AddMonths(-1); Redraw(); }); Click(b, delegate { month = one.AddMonths(1); Redraw(); });
        TextIn(g, one.ToString("MMMM yyyy"), new RectangleF(60, y, W - 120, 26), 14, true, 255, StringAlignment.Center); int first = (int)System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek, off = ((int)one.DayOfWeek - first + 7) % 7, n = DateTime.DaysInMonth(one.Year, one.Month); float cw = (W - 44) / 7f;
        for (int i = 0; i < 7; i++) TextIn(g, "SMTWTFS"[(i + first) % 7].ToString(), new RectangleF(22 + i * cw, y + 27, cw, 18), 11, true, 140, StringAlignment.Center);
        for (int k = 1; k <= n; k++) { int c = off + k - 1; DateTime d = one.AddDays(k - 1); Rectangle r = new Rectangle((int)(22 + c % 7 * cw + cw / 2 - 17), y + 46 + c / 7 * 21, 34, 20); bool me = has && d == on.Date; if (me) Fill(g, r, 7, Accent); else if (Over(r)) Fill(g, r, 7, Look.Lit); Say(g, k.ToString(), r, 12.5f, me || d == DateTime.Now.Date, me ? Look.Dark : d < DateTime.Now.Date ? Look.Mute : Look.Ink, StringAlignment.Center); Click(r, delegate { focus = -1; note = ""; w.O["date"] = Dates.Save(d); Program.Changed(w); Redraw(); }); }
    }
    void Swatch(Graphics g, int x, int y, Color c, bool on, bool none, Action a) {
        Rectangle r = new Rectangle(x, y, 30, 30); if (on) using (Pen p = new Pen(Look.Ink, 2)) g.DrawEllipse(p, x - 1.5f, y - 1.5f, 33, 33); using (Brush b = new SolidBrush(c)) g.FillEllipse(b, x + 2, y + 2, 26, 26); using (Pen p = new Pen(Color.FromArgb(40, 255, 255, 255))) g.DrawEllipse(p, x + 2, y + 2, 26, 26);
        if (none) using (Pen p = new Pen(Color.FromArgb(200, 255, 255, 255), 1.6f)) { g.DrawEllipse(p, x + 3, y + 3, 24, 24); g.DrawLine(p, x + 6.8f, y + 23.2f, x + 23.2f, y + 6.8f); } Click(r, delegate { a(); });     // an empty ring with a line through it: no background
    }
    void Pick(int what) {   // 0 photo, 1 folder, 2 Instagram key
        string p = null; CloseOnBlur = false; try { if (what == 1) using (FolderBrowserDialog d = new FolderBrowserDialog()) { d.Description = "Show a different picture from this folder every few minutes"; if (d.ShowDialog(new Owner(Handle)) == DialogResult.OK) p = d.SelectedPath; } else using (OpenFileDialog d = new OpenFileDialog()) { d.Filter = what == 0 ? "Pictures|*.jpg;*.jpeg;*.png;*.bmp;*.gif" : "All files|*.*"; if (d.ShowDialog(new Owner(Handle)) == DialogResult.OK) p = d.FileName; } } finally { CloseOnBlur = true; }
        if (p == null) return; focus = -1; if (what == 2) Insta.Set(p); else w.O["path"] = p; Program.Changed(w); Fit();
    }
    class Owner : IWin32Window { readonly IntPtr h; public Owner(IntPtr h) { this.h = h; } public IntPtr Handle { get { return h; } } }
    protected override void Closed() { Commit(); }
    protected override void Key(Keys k, bool ctrl) {
        if (k == Keys.Escape) { if (focus >= 0) { focus = -1; Redraw(); } else Hide(); return; } if (focus < 0) return;
        if (k == Keys.Enter) { Commit(); Fit(); } else if (k == Keys.Tab) { int n = (focus + 1) % Fs.Length; Commit(); focus = n; string k0 = Fs[n].Split(':')[0]; f.Set(k0 == "@igkey" ? "" : Read(w, k0)); f.All = f.T != ""; Redraw(); } else if (f.Key(k, ctrl)) Redraw();
    }
    protected override void Typed(char c) { if (focus >= 0 && f.Typed(c)) Redraw(); }
}

// Add a widget
class Gallery : GlassWindow {
    public Gallery() : base("WaveDesk gallery") { }
    public void Start() { if (Open) { Hide(); return; } Present(600, 64 + (Widget.Kinds.Length + 1) / 2 * 66 + 12, true, -1); }
    protected override void Draw(Graphics g) {
        Head(g, "Add a widget"); Quiet(g, new Rectangle(W - 262, 14, 140, 32), "Ready-made sets", delegate { Hide(); Program.OpenLayouts(); }); for (int i = 0; i < Widget.Kinds.Length; i++) { Widget.Kind k = Widget.Kinds[i]; Rectangle r = new Rectangle(20 + i % 2 * 284, 60 + i / 2 * 66, 276, 58); Fill(g, r, 10, Mix(Look.Raised, Look.Lit, Hot(r))); Edge(g, r, 10, Look.Line, 1); Glyph(g, k.Glyph, new RectangleF(r.X + 8, r.Y, 40, r.Height), 20, Over(r) ? 255 : 180); TextIn(g, k.Name, new RectangleF(r.X + 52, r.Y + 8, 216, 22), 14, true, 255, StringAlignment.Near); TextIn(g, k.About, new RectangleF(r.X + 52, r.Y + 29, 220, 20), 12.5f, false, 180, StringAlignment.Near); Click(r, delegate { Hide(); Program.AddWidget(k.Type); }); }
    }
    protected override void Key(Keys k, bool ctrl) { if (k == Keys.Escape) Hide(); }
}

// Save the arrangement under a name, switch between saved ones, and undo
class LayoutsWindow : GlassWindow {
    readonly Field f = new Field(24); string note = ""; public LayoutsWindow() : base("WaveDesk layouts") { }
    public void Start() { if (Open) { Hide(); return; } f.Set(""); note = ""; Fit(); }
    const int LW = 640, TOP = 366; void Fit() { int n = Math.Min(8, Program.Desk.Layouts().Count); Present(LW, TOP + 98 + (n == 0 ? 0 : (n + 3) / 4 * 122), !Open, -1); }
    void Keep() { string n = Program.Desk.SaveLayout(f.T); if (n == "") { note = "Type a name first"; Redraw(); return; } f.Set(""); note = "Saved as " + n; Fit(); }
    protected override void Draw(Graphics g) {
        Head(g, "Layouts"); TextIn(g, "Ready-made. Click one, then move or change anything you like", new RectangleF(20, 50, W - 190, 24), 13, false, 185, StringAlignment.Near); if (Program.Desk.UndoCount > 0) Button(g, new Rectangle(W - 150, 48, 130, 28), "Undo last change", false, delegate { Program.Desk.Undo(); note = "Undone"; Fit(); });
        SetTiles(g, 20, 84, 192, 124, 12, 3, delegate { note = ""; Fit(); }); int y = TOP; Rule(g, 20, y - 8, W - 40);
        TextIn(g, "Your own", new RectangleF(20, y + 2, 200, 24), 14, true, 255, StringAlignment.Near); TextIn(g, note != "" ? note : "Save how your widgets sit now, and come back to it later", new RectangleF(110, y + 2, W - 130, 24), 13, false, 185, StringAlignment.Near);
        Input(g, new RectangleF(20, y + 34, W - 160, 40), f, "Give it a name", true, 15); Button(g, new Rectangle(W - 130, y + 34, 110, 40), "Save", true, Keep); List<string> all = Program.Desk.Layouts();
        for (int i = 0; i < Math.Min(8, all.Count); i++) {
            string n = all[i]; Rectangle r = new Rectangle(20 + i % 4 * 152, y + 88 + i / 4 * 122, 144, 112); bool on = Program.Desk.Showing(n); Fill(g, r, 10, on ? Look.Lit : Mix(Look.Raised, Look.Lit, Hot(r))); Edge(g, r, 10, on ? Accent : Look.Line, on ? 1.5f : 1);
            Mini(g, new RectangleF(r.X + 10, r.Y + 10, r.Width - 20, r.Height - 44), Wall.ReadLayout(Program.Desk.FileOf(n)), Program.Desk.Cols, Program.Desk.Rows);
            TextIn(g, n, new RectangleF(r.X + 8, r.Bottom - 31, r.Width - 16, 26), 13, on, 250, StringAlignment.Center); Click(r, delegate { Program.Desk.UseLayout(n); note = "Using " + n; Fit(); });
            if (Over(r)) { Rectangle d = new Rectangle(r.Right - 27, r.Y + 5, 22, 22); Fill(g, d, 7, Over(d) ? Look.Bad : Look.Base); Glyph(g, "\uE711", d, 9, 255); Click(d, delegate { N.Recycle(Program.Desk.FileOf(n)); note = "Moved " + n + " to the Recycle Bin"; Fit(); }); } }
    }
    protected override void Key(Keys k, bool ctrl) { if (k == Keys.Escape) Hide(); else if (k == Keys.Enter) Keep(); else if (f.Key(k, ctrl)) Redraw(); }
    protected override void Typed(char c) { if (f.Typed(c)) Redraw(); }
}
