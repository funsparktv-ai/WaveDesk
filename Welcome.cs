// Choosing a background and its music, and the few questions WaveDesk asks the first time it starts.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

class BackWindow : GlassWindow {
    readonly string dir; readonly Dictionary<string, Bitmap> pics = new Dictionary<string, Bitmap>(); bool first, folders, dock; int page, seen; readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer();
    public BackWindow(string dir) : base("WaveDesk background") { this.dir = dir; tick.Interval = 200; tick.Tick += delegate { if (!Open) { tick.Stop(); return; } if (seen != Back.Version) { seen = Back.Version; Redraw(); } }; }
    public void Start(bool firstTime) { if (Open && !firstTime) { Hide(); return; } first = firstTime; dock = true; folders = Program.FoldersMissing; page = 0; CloseOnBlur = !first; if (!Back.Busy) Back.Status = ""; Load(); Present(BW, BH, true, -1); tick.Start(); }
    public void Second() { first = folders = true; page = 1; Present(460, 296, true, -1); }
    protected override void Closed() { foreach (Bitmap b in pics.Values) if (b != null) b.Dispose(); pics.Clear(); if (first && page != 1) { page = 1; Load(); Present(460, 296, true, -1); return; } if (first) { first = false; CloseOnBlur = true;     // closing the first step still asks about the desktop icons
             Cfg.Set("bg", Back.Id); Cfg.Set("welcomed", true); Program.DockOn = dock; } }

    public static Bitmap Preview(string id, int pw, int ph) {      // a small picture of a background, or null when there is none yet
        if (id == "plain" && Back.Plain != "") { Color c = Back.Hex(Back.Plain); Bitmap b = new Bitmap(pw, ph); using (Graphics g = Graphics.FromImage(b)) using (LinearGradientBrush l = new LinearGradientBrush(new Rectangle(0, 0, pw, ph), Color.FromArgb(c.R * 5 / 8, c.G * 5 / 8, c.B * 5 / 8), c, 60f)) g.FillRectangle(l, 0, 0, pw, ph); return b; }
        try { string f = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "backs\\" + id + ".jpg"); if (id == "wallpaper") return Back.Load(Back.Wallpaper(), pw, ph); if (id == "picture") f = Cfg.Get("bg.picture", ""); return File.Exists(f) ? Back.Load(f, pw, ph) : null; } catch (Exception e) { Program.Log(e); return null; }
    }
    const int TW = 188, TH = 104; void Load() { foreach (Back.Kind k in Back.All) Load(k.Id); }
    void Load(string id) { Bitmap old; if (pics.TryGetValue(id, out old) && old != null) old.Dispose(); pics[id] = Preview(id, TW, TH); }
    void Tile(Graphics g, Back.Kind k, int x, int y) {
        Rectangle r = new Rectangle(x, y, TW, TH), all = new Rectangle(x, y, TW, TH + 28); bool on = Back.Id == k.Id, over = Over(all); float h = Hot(all), pick = Glide("t" + k.Id, on ? 1 : 0);
        Bitmap b; if (pics.TryGetValue(k.Id, out b) && b != null) using (GraphicsPath p = Panel2.Round(r, 10)) using (TextureBrush t = new TextureBrush(b)) { float z = 1 + 0.06f * h; t.TranslateTransform(x - TW * (z - 1) / 2, y - TH * (z - 1) / 2); t.ScaleTransform(z, z); g.FillPath(t, p); } else { Fill(g, r, 10, Mix(Look.Raised, Look.Lit, h)); Glyph(g, k.Glyph, new RectangleF(x, y, TW, TH - 24), 22, 180); }
        Edge(g, r, 10, Color.FromArgb((int)(28 + 100 * h * (1 - pick)), 255, 255, 255), 1); if (pick > 0.02f) { float o = 4 * Motion.Pop(pick); Edge(g, new RectangleF(x - o, y - o, TW + o * 2, TH + o * 2), 10 + o, Color.FromArgb((int)(255 * pick), Look.Ink), 2); }
        if (b == null) TextIn(g, k.Id == "picture" ? "Choose a picture" : Back.Busy ? "Compressing " + Back.Done + "%" : Cfg.Get("bg.video", "") == "" ? "Choose a video or GIF" : "Use your video", new RectangleF(x, y + 60, TW, 22), 12.5f, false, 180, StringAlignment.Center);
        TextIn(g, k.Name, new RectangleF(x - 2, y + TH + 5, TW, 22), 13, on, on || over ? 255 : 180, StringAlignment.Near);
        Click(all, delegate { if (k.Id == "picture" && !File.Exists(Cfg.Get("bg.picture", ""))) { Choose(false); return; } if (k.Id == "video" && !File.Exists(Cfg.Get("bg.video", ""))) { Choose(true); return; } Program.UseBackground(k.Id); Redraw(); });
    }
    protected override void Draw(Graphics g) {
        if (page == 1) { Choices(g); return; } if (page == 2) { Widgets(g); return; }
        Head(g, first ? "Welcome to WaveDesk. Pick a background" : "Background and music"); if (first) Step(g, 1); for (int i = 0; i < Back.All.Length; i++) Tile(g, Back.All[i], 20 + i % 3 * 206, 62 + i / 3 * 138);
        string id = Back.Id; bool own = Music.Custom != ""; int y = 476; Card(g, new RectangleF(20, y, W - 40, 88)); Toggle(g, 28, y + 6, 280, "Music", Music.On, delegate(bool b) { Music.On = b; }); Glyph(g, "\uE767", new RectangleF(334, y + 12, 22, 24), 14, 180); Slider(g, 364, y - 10, 240, "", "", Music.Loud, delegate(float v) { Music.Loud = v; });
        string about = Music.Status != "" ? Music.Status : own ? Path.GetFileName(Music.Custom) : id == "video" && Music.FromVideo ? "The sound in your video" : Back.Find(id).Moves && id != "video" ? "Original track for " + Back.Find(id).Name : "Waves, an original track"; TextIn(g, about, new RectangleF(36, y + 46, 330, 32), 13, false, 180, StringAlignment.Near);
        if (own) Quiet(g, new Rectangle(388, y + 46, 82, 32), "Undo", delegate { Music.Custom = ""; }); Quiet(g, new Rectangle(476, y + 46, 132, 32), "Choose music", ChooseMusic);
        y = H - 50; string note = Back.Status != "" ? Back.Status + (Back.Busy ? ", " + Back.Done + "%" : "") : id == "video" ? "Up to 2 minutes, made smaller for you" : id == "wallpaper" ? "Follows the wallpaper you set in Windows" : id == "waves" ? "Changes colour through the day" : "";
        TextIn(g, note, new RectangleF(18, y, id == "picture" || id == "video" ? 300 : 440, 34), 13, false, 180, StringAlignment.Near); if (id == "picture") Button(g, new Rectangle(330, y, 134, 34), "Change picture", false, delegate { Choose(false); }); if (id == "video" && !Back.Busy) Button(g, new Rectangle(330, y, 134, 34), "Change video", false, delegate { Choose(true); });
        if (id == "plain") for (int i = 0; i < Back.Plains.Length; i++) { string c = Back.Plains[i]; Rectangle q = new Rectangle(20 + i * 38, y + 2, 30, 30); if (Back.Plain == c) using (Pen p = new Pen(Look.Ink, 2)) g.DrawEllipse(p, q.X - 1, q.Y - 1, 32, 32); using (Brush b = c != "" ? (Brush)new SolidBrush(Back.Hex(c)) : new LinearGradientBrush(q, Color.FromArgb(240, 160, 110), Color.FromArgb(50, 60, 140), 60f)) g.FillEllipse(b, q.X + 3, q.Y + 3, 24, 24); Click(q, delegate { Cfg.Set("bg.plain", c); Program.UseBackground("plain"); Load("plain"); Redraw(); }); }     // the first one follows the time of day
        Button(g, new Rectangle(476, y, 144, 34), first ? "Next" : "Done", true, delegate { if (first) Second2(); else Hide(); });
    }
    void Second2() { page = 2; Present(BW, 392, true, -1); }
    void Widgets(Graphics g) {      // second page of the first start
        Head(g, "Pick your widgets"); Step(g, 2); SetTiles(g, 20, 58, 192, 124, 12, 3, null);
        TextIn(g, "You can move, add and remove them later", new RectangleF(100, H - 50, 340, 34), 13, false, 180, StringAlignment.Near); Quiet(g, new Rectangle(12, H - 50, 72, 34), "Back", delegate { page = 0; Present(BW, BH, true, -1); }); Button(g, new Rectangle(W - 164, H - 50, 144, 34), "Next", true, delegate { page = 1; Present(460, 296, true, -1); });
    }
    void Choices(Graphics g) {      // third page of the first start
        Head(g, "Your desktop"); Step(g, 3); int y = 60; Line(g, y, "Glass dock", "Hides your desktop icons. Turn it off in Settings", dock, delegate(bool b) { dock = b; });
        Line(g, y += 56, "Sort my apps into folders", folders ? "Makes Games, Code, Create and more for you" : "Adds new apps to folders like Games and Tools", Cfg.On("sort.auto", true), delegate(bool b) { Cfg.Set("sort.auto", b); });
        Line(g, y += 56, "Clear taskbar", "Your background shows behind the Windows taskbar", Taskbar.Level > 0, delegate(bool b) { Taskbar.Level = b ? 1 : 0; });
        Quiet(g, new Rectangle(12, H - 50, 72, 34), "Back", delegate { Second2(); }); Button(g, new Rectangle(W - 164, H - 50, 144, 34), "Next", true, delegate { Hide(); if (folders && Cfg.On("sort.auto", true)) Program.SetUpFolders(); Program.LastStep(); });
    }
    const int BW = 640, BH = 632;
    void Line(Graphics g, int y, string a, string b, bool on, Action<bool> set) { Rectangle all = new Rectangle(12, y, W - 24, 52); float ho = Hot(all); if (ho > 0.01f) Fill(g, all, 8, Color.FromArgb((int)(12 * ho), 255, 255, 255)); TextIn(g, a, new RectangleF(20, y + 5, W - 110, 22), 14, false, 255, StringAlignment.Near); TextIn(g, b, new RectangleF(20, y + 26, W - 110, 20), 12.5f, false, 180, StringAlignment.Near); Switch(g, W - 56, y + 16, on); Click(all, delegate { set(!on); Redraw(); }); }

    string Ask(string title, string filter) { CloseOnBlur = false; try { using (OpenFileDialog d = new OpenFileDialog()) { d.Title = title; d.Filter = filter; return d.ShowDialog(new Owner(Handle)) == DialogResult.OK ? d.FileName : null; } } finally { CloseOnBlur = !first; } }
    void Choose(bool video) {
        if (video) { if (Back.Busy) return; string v = Ask("Choose a video or GIF", "Videos and GIFs|*.mp4;*.mov;*.m4v;*.wmv;*.avi;*.mkv;*.webm;*.gif|All files|*.*"); if (v != null) Take(v); return; }
        string f = Ask("Choose a picture", "Pictures|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tif;*.tiff"); if (f == null) return; Cfg.Set("bg.picture", f); Load("picture"); Program.UseBackground("picture"); Redraw();
    }
    public void Take(string v) {
        Size s = Program.Screen0; Back.Import(v, s.Width, s.Height, delegate(string made) { if (made == null) return; try { Program.OnMain(delegate { string said = Back.Status; Cfg.Set("bg.video", made); Program.UseBackground("video"); Back.Status = said; Back.Version++; Back.Tidy(made); }); } catch (Exception e) { Program.Log(e); } }); Redraw();
    }
    void ChooseMusic() { string f = Ask("Choose music for this background", "Music|*.mp3;*.m4a;*.aac;*.wav;*.wma;*.flac|All files|*.*"); if (f == null) return; Music.Custom = f; Music.On = true; Redraw(); }
    class Owner : IWin32Window { readonly IntPtr h; public Owner(IntPtr h) { this.h = h; } public IntPtr Handle { get { return h; } } }
    protected override void Key(Keys k, bool ctrl) { if (k == Keys.Escape) Hide(); else if (k == Keys.Enter && first && page == 0) Second2(); else if (k == Keys.Enter && first && page == 2) { page = 1; Present(460, 296, true, -1); } }
}
