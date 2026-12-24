// To-do list (saved in todo.txt, only on this PC) and the YouTube channel numbers.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

static class Todo {
    public class Item { public string Text; public string Done = ""; }   // Done holds the day it was ticked
    public static readonly List<Item> Items = new List<Item>(); static string file; public static int Version;
    static string Today { get { return DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); } }
    public static void Load(string dir) {
        file = Path.Combine(dir, "todo.txt"); if (!File.Exists(file)) return;
        foreach (string l in File.ReadAllLines(file)) { Match m = Regex.Match(l, "^\\[(.*?)\\] (.+)$"); if (!m.Success) continue; Item i = new Item(); i.Done = m.Groups[1].Value.Trim(); i.Text = m.Groups[2].Value; if (i.Done == "" || i.Done == Today) Items.Add(i); }
    }
    static void Save() { Version++; List<string> o = new List<string>(); foreach (Item i in Items) o.Add("[" + (i.Done == "" ? " " : i.Done) + "] " + i.Text); try { File.WriteAllLines(file, o.ToArray()); } catch (Exception e) { Program.Log(e); } }
    public static void Add(string t) { t = t.Trim(); if (t == "") return; Item i = new Item(); i.Text = t; int at = Items.FindIndex(delegate(Item x) { return x.Done != ""; }); if (at < 0) Items.Add(i); else Items.Insert(at, i); Save(); }
    public static void Tick(Item i) { i.Done = i.Done == "" ? Today : ""; Save(); }
    public static void Rename(Item i, string t) { t = t.Trim(); if (t == "") Items.Remove(i); else i.Text = t; Save(); }
    public static void Remove(Item i) { Items.Remove(i); Save(); }
    public static int Left { get { int n = 0; foreach (Item i in Items) if (i.Done == "") n++; return n; } }
    public static void NewDay() { if (Items.RemoveAll(delegate(Item i) { return i.Done != "" && i.Done != Today; }) > 0) Save(); }   // ticked items go away the next day
}

class TodoWindow : GlassWindow {
    readonly Field add = new Field(200), edit = new Field(200); Todo.Item at; public TodoWindow() : base("WaveDesk to-do") { }
    public void Start() { if (Open) { Hide(); return; } add.Set(""); at = null; Fit(); }
    int Row(Todo.Item i) { return i == at ? 42 : Math.Max(36, (int)Math.Ceiling(Tall(i.Text, W - 114, 15)) + 14); }
    int Shown() { int y = 0, n = 0; foreach (Todo.Item i in Todo.Items) { if ((y += Row(i) + 2) > 500) break; n++; } return n; }
    void Fit() { W = 420; int h = 0, n = Shown(); for (int k = 0; k < n; k++) h += Row(Todo.Items[k]) + 2; Present(420, 118 + Math.Max(38, h) + (n < Todo.Items.Count ? 26 : 0) + 34, !Open, -1); }
    void Done() { if (at == null) return; Todo.Item i = at; at = null; Todo.Rename(i, edit.T); Fit(); }
    protected override void Draw(Graphics g) {
        Head(g, "To do"); RectangleF box = new RectangleF(18, 58, W - 36, 42); Input(g, box, add, "Add a task and press Enter", at == null, 15); Click(Rectangle.Round(box), delegate { Done(); Redraw(); }); int y = 114, n = Shown(); if (Todo.Items.Count == 0) Text(g, "Nothing to do", 26, y + 8, 14.5f, false, 190);
        for (int k = 0; k < n; k++) {
            Todo.Item i = Todo.Items[k]; bool d = i.Done != ""; int h = Row(i); Rectangle r = new Rectangle(14, y, W - 28, h), tick = new Rectangle(14, y, 38, h), x = new Rectangle(W - 48, y + 5, 26, 26); if (Over(r) && i != at) Fill(g, r, 8, Color.FromArgb(12, 255, 255, 255));
            Click(new Rectangle(52, y, W - 66, h), delegate { if (at == i) return; Done(); at = i; edit.Set(i.Text); Fit(); }); Click(tick, delegate { Todo.Tick(i); Redraw(); }); Check(g, 24, y + 9, d, Over(tick), true);
            if (i == at) Input(g, new RectangleF(50, y + 2, W - 106, 36), edit, "", true, 15);
            else using (Font q = Look.Text(15, false)) using (Font f = new Font(q, d ? FontStyle.Strikeout : FontStyle.Regular)) using (Brush br = new SolidBrush(d ? Look.Mute : Look.Ink)) g.DrawString(i.Text, f, br, new RectangleF(54, y + 7, W - 114, h));
            if (Over(x)) Fill(g, x, 7, Look.Lit); if (Over(r)) Glyph(g, "\uE74D", x, 12, 215); Click(x, delegate { if (at == i) at = null; Todo.Remove(i); Fit(); }); y += h + 2; }
        if (n < Todo.Items.Count) TextIn(g, "and " + (Todo.Items.Count - n) + " more", new RectangleF(20, y, W - 40, 24), 13, false, 170, StringAlignment.Center); if (Todo.Items.Count > 0) TextIn(g, "Click a task to change it", new RectangleF(20, H - 32, W - 40, 22), 12, false, 150, StringAlignment.Center);
    }
    protected override void Closed() { at = null; }
    protected override void Key(Keys k, bool ctrl) {
        if (k == Keys.Escape) { if (at != null) { at = null; Fit(); } else Hide(); return; } if (k == Keys.Enter) { if (at != null) Done(); else { Todo.Add(add.T); add.Set(""); Fit(); } return; } if ((at != null ? edit : add).Key(k, ctrl)) Redraw();
    }
    protected override void Typed(char c) { if ((at != null ? edit : add).Typed(c)) Redraw(); }
}

// Reads the channel's public page and video feed, the same things anyone sees without signing in.
static class Channel {
    public static bool Has; public static string Name = "", Subs = "", Latest = "", LatestId = "", Status = ""; public static long Views; public static DateTime Posted; public class Video { public string Id, Title; public long Views; public DateTime At; } public static List<Video> Videos = new List<Video>(); public static int Version;
    static DateTime next = DateTime.MinValue; static volatile bool busy;
    static string Fetch(string url) { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; HttpWebRequest r = (HttpWebRequest)WebRequest.Create(url); r.Timeout = 15000; r.UserAgent = "Mozilla/5.0"; r.Headers["Accept-Language"] = "en"; r.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate; using (WebResponse w = r.GetResponse()) using (StreamReader s = new StreamReader(w.GetResponseStream(), Encoding.UTF8)) return s.ReadToEnd(); }
    public static void Set(string h) { h = h.Trim(); int i = h.LastIndexOf('/'); if (i >= 0) h = h.Substring(i + 1); if (h != "" && !h.StartsWith("@")) h = "@" + h; Cfg.Set("yt.handle", h); Cfg.Set("yt.id", ""); Has = false; Status = h == "" ? "" : "Looking up " + h + "\u2026"; next = DateTime.MinValue; Version++; Tick(); }
    static string Count(string page, string h) {      // the page also lists linked and suggested channels, so only a number that belongs to this channel counts
        Match m = Regex.Match(page, Regex.Escape(h) + "\\W{1,14}([\\d.,]+[KMB]?) subscribers?", RegexOptions.IgnoreCase); if (!m.Success) m = Regex.Match(page, "\"accessibilityLabel\":\"([\\d.,]+(?:[KMB]| thousand| million| billion)?) subscribers?, "); return m.Success ? m.Groups[1].Value.Replace(" thousand", "K").Replace(" million", "M").Replace(" billion", "B") : "";
    }
    public static void Tick() {
        string h = Cfg.Get("yt.handle", ""); if (h == "" || busy || DateTime.UtcNow < next) return; busy = true;
        ThreadPool.QueueUserWorkItem(delegate {
            try {
                string c = Fetch("https://www.youtube.com/" + h), id = Regex.Match(c, "\"externalId\":\"(UC[\\w-]+)\"").Groups[1].Value; if (id == "") throw new FormatException("channel"); Subs = Count(c, h);
                string f = Fetch("https://www.youtube.com/feeds/videos.xml?channel_id=" + id); Name = WebUtility.HtmlDecode(Regex.Match(f, "<title>(.*?)</title>").Groups[1].Value); List<Video> all = new List<Video>();
                foreach (Match e in Regex.Matches(f, "<entry>(.*?)</entry>", RegexOptions.Singleline)) { string x = e.Groups[1].Value; Video v = new Video(); v.At = DateTime.Parse(Regex.Match(x, "<published>(.*?)</published>").Groups[1].Value, CultureInfo.InvariantCulture).ToLocalTime(); v.Title = WebUtility.HtmlDecode(Regex.Match(x, "<title>(.*?)</title>").Groups[1].Value); v.Id = Regex.Match(x, "<yt:videoId>(.*?)</yt:videoId>").Groups[1].Value; long.TryParse(Regex.Match(x, "statistics views=\"(\\d+)\"").Groups[1].Value, out v.Views); all.Add(v); }
                all.Sort(delegate(Video a, Video b) { return b.At.CompareTo(a.At); }); Videos = all; if (all.Count > 0) { Posted = all[0].At; Latest = all[0].Title; LatestId = all[0].Id; Views = all[0].Views; }
                Status = Name; Has = true; next = DateTime.UtcNow.AddMinutes(15);
            } catch (Exception e) { Status = e is FormatException ? "Couldn't find that channel" : "No answer from YouTube, trying again soon"; if (!(e is WebException) && !(e is FormatException)) Program.Log(e); next = DateTime.UtcNow.AddMinutes(e is FormatException ? 60 : 4); }
            busy = false; Version++;
        });
    }
    public static bool Today { get { return Posted.Date == DateTime.Now.Date; } }
    public static string Ago { get { TimeSpan d = DateTime.Now - Posted; return d.TotalMinutes < 60 ? (int)d.TotalMinutes + " min ago" : d.TotalHours < 24 ? (int)d.TotalHours + " h ago" : (int)d.TotalDays == 1 ? "yesterday" : (int)d.TotalDays + " days ago"; } }
}
