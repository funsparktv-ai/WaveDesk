// Ready-made sets of widgets, for people who don't want to place each one by hand.
using System;
using System.Collections.Generic;
using System.IO;

static class Sets {
    public class Set { public string Name, About; public string[] Lines; }
    static Set S(string n, string a, params string[] l) { Set s = new Set(); s.Name = n; s.About = a; s.Lines = l; return s; }
    // A column below zero counts from the right side of the screen, so every set fits small and large screens. "quote" gets its line only when you have none of your own.
    public static readonly Set[] All = {
        S("Everyday", "A bit of everything", "clock|S|0|0|glass|white|", "calendar|S|1|0|glass|pink|", "weather|M|0|1|glass|yellow|", "system|M|0|2|glass|white|", "countdown|M|-2|0|glass|white|", "music|M|-2|1|glass|white|", "todo|M|-2|2|glass|white|"),
        S("Simple", "Just the time and weather", "clock|M|0|0|none|white|style=digital", "weather|M|-2|0|none|white|"),
        S("Study", "Tasks, dates and a countdown", "todo|L|0|0|glass|mint|", "clock|S|0|2|glass|white|", "calendar|S|1|2|glass|mint|", "countdown|M|-2|0|glass|yellow|", "music|M|-2|1|glass|white|", "quote|M|-2|2|glass|white|text=One%20thing%20at%20a%20time"),
        S("Gaming", "Your PC, games and music", "clock|M|0|0|dark|sky|style=digital", "system|M|0|1|dark|white|show=cpu%2Cgpu%2Cmem%2Cdisk&graph=gpu", "music|M|0|2|dark|sky|", "apps|M|-2|0|dark|white|"),
        S("Creator", "Your channel and your plans", "youtube|L|0|0|glass|coral|", "todo|M|0|2|glass|white|", "clock|S|-2|0|glass|white|", "calendar|S|-1|0|glass|coral|", "countdown|M|-2|1|glass|white|", "music|M|-2|2|glass|white|"),
        S("Empty", "Start from nothing") };
    static readonly string[] Yours = { "text", "by", "title", "date", "cities", "path", "items", "gpu", "cpu", "disk" };      // what you typed or chose, not how it looks
    public static bool Has(Widget w) { foreach (string k in Yours) if (w.Opt(k, "") != "") return true; return false; }
    public static void Keep(Widget from, Widget to) { bool first = true; foreach (string k in Yours) { string v = from.Opt(k, ""); if (v == "") continue; if (first) { foreach (string q in Yours) to.O.Remove(q); first = false; } to.O[k] = v; } }
}

partial class Wall {
    public int Cols { get { return cols; } } public int Rows { get { return rows; } }
    public List<Widget> Plan(Sets.Set s) { return Plan(s, cols, rows); }
    public static List<Widget> Plan(Sets.Set s, int cols, int rows) {      // where each widget of a set goes on a screen this big
        List<Widget> r = new List<Widget>(); foreach (string l in s.Lines) {
            Widget x = Widget.Parse(l); if (x.Col < 0) x.Col += cols; x.Col = Math.Max(0, x.Col); if (Free(r, x, x.Col, x.Row, cols, rows)) { r.Add(x); continue; }
            bool put = false; for (int c = 0; c < cols && !put; c++) for (int w = 0; w < rows && !put; w++) if (Free(r, x, c, w, cols, rows)) { x.Col = c; x.Row = w; put = true; } if (put) r.Add(x); }
        return r;
    }
    static bool Free(List<Widget> all, Widget x, int c, int r, int cols, int rows) { if (c + x.CW > cols || r + x.CH > rows) return false; foreach (Widget o in all) if (c < o.Col + o.CW && o.Col < c + x.CW && r < o.Row + o.CH && o.Row < r + x.CH) return false; return true; }
    static string Shape(List<Widget> l) { List<string> a = new List<string>(); foreach (Widget w in l) a.Add(w.Type + w.Size + w.Col + "," + w.Row); a.Sort(StringComparer.Ordinal); return string.Join(" ", a.ToArray()); }
    public bool Showing(Sets.Set s) { return Shape(Board) == Shape(Plan(s)); }
    Widget Last(string type) {      // the newest widget of this kind that held something of yours, also when it isn't on the desktop now
        foreach (Widget w in Board) if (w.Type == type && Sets.Has(w)) return w; List<string> f = new List<string>(Steps()); f.Reverse(); foreach (string n in Layouts()) f.Add(FileOf(n));
        foreach (string p in f) foreach (Widget w in ReadLayout(p)) if (w.Type == type && Sets.Has(w)) return w; return null;
    }
    public void Use(Sets.Set s) {
        if (Showing(s)) return; List<Widget> want = Plan(s); foreach (Widget x in want) { Widget o = Last(x.Type); if (o != null) Sets.Keep(o, x); } if (Board.Count > 0) Remember(); Show(want); Program.Offer(want.Count == 0 ? "Widgets removed" : "Using " + s.Name);
    }
}
