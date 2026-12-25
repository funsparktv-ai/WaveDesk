// Quick search: a hotkey opens a glass bar that finds apps, projects and WaveDesk actions, and does small sums.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

class Search : GlassWindow {
    public class Entry { public string Name, Launch, Kind, Icon; public Bitmap Img; public bool Tried; public Action Run; }
    static List<Entry> all = new List<Entry>(); static DateTime loaded = DateTime.MinValue; static bool loading;
    readonly string desktop; readonly Field f = new Field(80); string q { get { return f.T; } set { f.Set(value); } } int sel; List<Entry> hits = new List<Entry>(); Action<Entry> pick; string pickTitle;
    const int BAR = 60, ROW = 44, WIDE = 620; protected override bool Slim { get { return true; } }

    public Search(string desktop) : base("WaveDesk search") { this.desktop = desktop; }

    public static void Load(string desktop) {   // on its own thread; the shell needs a single-threaded one
        if (loading || (DateTime.UtcNow - loaded).TotalMinutes < 5) return; loading = true;
        Thread t = new Thread(delegate() {
            try {
                List<Entry> n = new List<Entry>(); Dictionary<string, bool> seen = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase); const BindingFlags I = BindingFlags.InvokeMethod, G = BindingFlags.GetProperty;
                foreach (string d in Directory.GetDirectories(desktop)) foreach (string f in Directory.GetFiles(d)) {
                    string x = Path.GetExtension(f).ToLowerInvariant(); if (x != ".lnk" && x != ".url") continue;
                    Entry e = new Entry(); e.Name = Path.GetFileNameWithoutExtension(f); e.Launch = e.Icon = f; e.Kind = Path.GetFileName(d); if (seen.ContainsKey(e.Name)) continue; seen[e.Name] = true; n.Add(e); }
                object sh = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
                object items = Get(Call(sh, "NameSpace", "shell:AppsFolder"), "Items", I); int c = (int)Get(items, "Count", G);
                for (int i = 0; i < c; i++) { object it = Call(items, "Item", i); string name = (string)Get(it, "Name", G), id = (string)Get(it, "Path", G); if (string.IsNullOrEmpty(name) || seen.ContainsKey(name)) continue; seen[name] = true;
                    Entry e = new Entry(); e.Name = name; e.Launch = e.Icon = "shell:AppsFolder\\" + id; e.Kind = "App"; n.Add(e); }
                all = n; loaded = DateTime.UtcNow;
            } catch (Exception e) { Program.Log(e); }
            loading = false;
        });
        t.IsBackground = true; t.SetApartmentState(ApartmentState.STA); t.Start();
    }
    static object Call(object o, string m, object a) { return o.GetType().InvokeMember(m, BindingFlags.InvokeMethod, null, o, new object[] { a }); }
    static object Get(object o, string m, BindingFlags f) { return o.GetType().InvokeMember(m, f, null, o, null); }

    public void Start(string title, Action<Entry> picker) {
        if (picker == null) Program.Did("search");
        if (Open) { Hide(); return; } Load(desktop); q = ""; sel = 0; pick = picker; pickTitle = title; Find(); Size();
    }
    public void Fill(string s) { q = s; Find(); Size(); }
    void Size() { Rectangle wa = Screen.PrimaryScreen.WorkingArea; Present(WIDE, BAR + (hits.Count > 0 ? hits.Count * ROW + 12 : 0), true, wa.Y + (int)(wa.Height * 0.385)); }
    protected override void Closed() { foreach (Entry e in all) if (e.Img != null) { e.Img.Dispose(); e.Img = null; e.Tried = false; } }

    static int Uses(Entry e) { return (int)Cfg.Num("use." + e.Name.Replace("=", ""), 0); }
    static int Score(string name, string s) {
        string n = name.ToLowerInvariant(); if (n == s) return 130; if (n.StartsWith(s)) return 100; string init = "";
        foreach (string w in n.Split(' ', '-', '.')) { if (w.Length > 0) init += w[0]; if (w.StartsWith(s)) return 80; }
        if (init.StartsWith(s)) return 75; if (n.Contains(s)) return 60;
        int k = 0; foreach (char c in n) if (k < s.Length && c == s[k]) k++; return k == s.Length && s.Length > 2 ? 25 : 0;
    }
    Entry Act(string name, string kind, Action run) { Entry e = new Entry(); e.Name = name; e.Kind = kind; e.Run = run; return e; }
    void Find() {
        string s = q.Trim().ToLowerInvariant(); List<KeyValuePair<int, Entry>> r = new List<KeyValuePair<int, Entry>>(); List<Entry> pool = new List<Entry>(all);
        if (pick == null) { pool.Add(Act("Game mode", "WaveDesk", Program.OpenGame)); pool.Add(Act("Layouts", "WaveDesk", Program.OpenLayouts)); if (Program.Desk != null && Program.Desk.UndoCount > 0) pool.Add(Act("Undo layout change", "Layout", Program.Desk.Undo)); pool.Add(Act("Help: how WaveDesk works", "WaveDesk", Program.OpenGuide)); pool.Add(Act("Check for updates", "WaveDesk", delegate { Program.OpenUpdate(true); })); pool.Add(Act("Quit WaveDesk", "WaveDesk", Program.Quit)); if (Program.FoldersMissing) pool.Add(Act("Set up dock folders", "WaveDesk", Program.SetUpFolders)); pool.Add(Act("System details", "WaveDesk", Program.OpenSystem)); foreach (string l0 in Program.Desk == null ? new List<string>() : Program.Desk.Layouts()) { string l = l0; pool.Add(Act("Layout: " + l, "Layout", delegate { Program.Desk.UseLayout(l); })); } pool.Add(Act("Background and music", "WaveDesk", Program.OpenBack)); pool.Add(Act(Music.On ? "Turn music off" : "Turn music on", "WaveDesk", delegate { Music.On = !Music.On; })); foreach (Back.Kind k0 in Back.All) { Back.Kind k = k0; if (k.Id != Back.Id && (k.Id != "picture" && k.Id != "video" || Cfg.Get("bg." + k.Id, "") != "")) pool.Add(Act("Background: " + k.Name, "Background", delegate { Program.UseBackground(k.Id); })); } pool.Add(Act("Add a widget", "WaveDesk", Program.OpenGallery)); pool.Add(Act("To-do list", "WaveDesk", Program.OpenTodo)); pool.Add(Act("WaveDesk settings", "WaveDesk", Program.OpenSettings)); pool.Add(Act("Lock the PC", "Windows", delegate { N.LockWorkStation(); })); }
        foreach (Entry e in pool) {
            int u = Uses(e), v = s == "" ? (u > 0 ? 1 : 0) : Score(e.Name, s); if (v == 0) continue; v += Math.Min(u, 12) * 2 + (s != "" && e.Kind != "App" ? 9 : 0);   // things you sorted into folders come first
            if (e.Kind == "Background" && s.IndexOf(':') < 0 && !e.Name.ToLowerInvariant().Contains(": " + s)) v -= 30;
            if (e.Kind == "Layout" && s.IndexOf(':') < 0) v -= 30;      // plain "layout" opens the Layouts window; it must not rearrange the desktop
            if (e.Name.StartsWith("Uninstall", StringComparison.OrdinalIgnoreCase) || e.Launch != null && e.Launch.Contains("://")) v -= 45; r.Add(new KeyValuePair<int, Entry>(v, e)); }
        r.Sort(delegate(KeyValuePair<int, Entry> x, KeyValuePair<int, Entry> y) { int c = y.Key.CompareTo(x.Key); return c != 0 ? c : string.Compare(x.Value.Name, y.Value.Name, StringComparison.OrdinalIgnoreCase); });
        hits = new List<Entry>(); foreach (KeyValuePair<int, Entry> p in r) { if (hits.Count == (s == "" ? 5 : 6)) break; hits.Add(p.Value); }
        if (pick == null && s != "") {
            string raw = q.Trim(), task = raw.StartsWith("+") ? raw.Substring(1).Trim() : s.StartsWith("todo ") ? raw.Substring(5).Trim() : s.StartsWith("to do ") ? raw.Substring(6).Trim() : "";
            if (task != "") { hits.Insert(0, Act("Add to-do: " + task, "To do", delegate { Todo.Add(task); })); }
            double val; if (Sum.Try(s, out val)) { string t = val.ToString("0.##########", CultureInfo.InvariantCulture); hits.Insert(0, Act("= " + t, "Enter copies it", delegate { Clipboard.SetText(t); })); }
            while (hits.Count > 6) hits.RemoveAt(6); string ask = q.Trim(); hits.Add(Act("Search Google for \u201C" + ask + "\u201D", "Web", delegate { Process.Start("https://www.google.com/search?q=" + Uri.EscapeDataString(ask)); }));
        }
        sel = Math.Max(0, Math.Min(sel, hits.Count - 1));
    }
    void Go(int i) {
        if (i < 0 || i >= hits.Count) return; Entry e = hits[i]; Action<Entry> p = pick; Hide(); if (p != null) { p(e); return; }
        if (e.Launch != null) Cfg.Set("use." + e.Name.Replace("=", ""), Uses(e) + 1f);
        try { if (e.Run != null) e.Run(); else Process.Start(new ProcessStartInfo(e.Launch) { UseShellExecute = true }); } catch (Exception x) { Program.Log(x); }
    }
    protected override void Key(Keys k, bool ctrl) {
        if (k == Keys.Escape) Hide(); else if (k == Keys.Enter) Go(sel); else if (k == Keys.Down || k == Keys.Tab) { if (hits.Count > 0) sel = (sel + 1) % hits.Count; Redraw(); } else if (k == Keys.Up) { if (hits.Count > 0) sel = (sel + hits.Count - 1) % hits.Count; Redraw(); }
        else if (f.Key(k, ctrl)) { sel = 0; Find(); Size(); }
    }
    protected override void Hover() { int i = Mouse.X < 10 || Mouse.X > W - 10 || Mouse.Y < BAR + 6 ? -1 : (Mouse.Y - BAR - 6) / ROW; if (i >= 0 && i < hits.Count && i != sel) { sel = i; Redraw(); } }
    protected override void Typed(char c) { if (f.Typed(c)) { sel = 0; Find(); Size(); } }

    protected override void Draw(Graphics g) {
        Glyph(g, "\uE721", new RectangleF(18, 0, 30, BAR), 18, 180); string hint = pick != null ? pickTitle : "Search";
        if (q == "") TextIn(g, hint, new RectangleF(58, 0, W - 84, BAR), 19, false, 120, StringAlignment.Near); else TextIn(g, q, new RectangleF(58, 0, W - 84, BAR), 19, false, 255, StringAlignment.Near);
        float cx = 62; if (q != "") using (Font ff = F(19, false)) cx = Math.Min(W - 24, 58 + g.MeasureString(q.Replace(' ', '\u00A0'), ff).Width - 2);
        if (f.All) Fill(g, new RectangleF(58, 15, cx - 58, 30), 5, Color.FromArgb(90, Accent)); else Fill(g, new RectangleF(cx, 19, 2, 22), 1, Accent);
        if (hits.Count > 0) using (Pen p = new Pen(Look.Line)) g.DrawLine(p, 0, BAR, W - 1, BAR);
        if (hits.Count > 0) Fill(g, new RectangleF(8, BAR + 6 + Glide("sel", sel) * ROW, W - 16, ROW), 9, Look.Lit);      // the marker slides to where you are
        for (int i = 0; i < hits.Count; i++) {
            Entry e = hits[i]; Rectangle r = new Rectangle(8, BAR + 6 + i * ROW, W - 16, ROW);
            if (!e.Tried && e.Icon != null) { e.Tried = true; try { e.Img = Panel2.LoadIcon(e.Icon, 48); } catch { } }
            if (e.Img != null) g.DrawImage(e.Img, new Rectangle(20, r.Y + 8, 28, 28)); else Glyph(g, e.Kind == "Web" ? "\uE774" : e.Name.StartsWith("= ") ? "\uE8EF" : e.Kind == "To do" || e.Name == "To-do list" ? "\uE73A" : e.Name == "Game mode" ? "\uE7FC" : e.Kind == "Windows" ? "\uE72E" : "\uE713", new RectangleF(20, r.Y + 8, 28, 28), 17, 180);
            TextIn(g, e.Name, new RectangleF(58, r.Y, W - 220, ROW), 14.5f, false, 255, StringAlignment.Near); TextIn(g, e.Kind, new RectangleF(W - 150, r.Y, 130, ROW), 12.5f, false, 120, StringAlignment.Far);
            int n = i; Click(r, delegate { Go(n); });
        }
    }
}

// + - * / ( ) and decimals
class Sum {
    string s; int i;
    public static bool Try(string t, out double v) {
        v = 0; bool op = false, num = false; foreach (char c in t) { if ("+-*/x%".IndexOf(c) >= 0) op = true; else if (char.IsDigit(c)) num = true; else if (" .()".IndexOf(c) < 0) return false; } if (!op || !num) return false;
        try { Sum p = new Sum(); p.s = t.Replace(" ", "").Replace('x', '*'); v = p.Add(); return p.i == p.s.Length && !double.IsInfinity(v) && !double.IsNaN(v); } catch { return false; }
    }
    double Add() { double v = Mul(); while (i < s.Length && (s[i] == '+' || s[i] == '-')) { char c = s[i++]; double r = Mul(); v = c == '+' ? v + r : v - r; } return v; }
    double Mul() { double v = One(); while (i < s.Length && (s[i] == '*' || s[i] == '/')) { char c = s[i++]; double r = One(); v = c == '*' ? v * r : v / r; } return v; }
    double One() {
        if (s[i] == '-') { i++; return -One(); } double v; if (s[i] == '(') { i++; v = Add(); if (s[i++] != ')') throw new FormatException(); } else { int b = i; while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.')) i++; v = double.Parse(s.Substring(b, i - b), CultureInfo.InvariantCulture); }
        while (i < s.Length && s[i] == '%') { i++; v /= 100; } return v;
    }
}
