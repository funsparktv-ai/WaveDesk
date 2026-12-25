// The settings window.
using System;
using System.Drawing;
using System.Windows.Forms;

class SettingsWindow : GlassWindow {
    static readonly string[] Theme = { "auto", "dawn", "day", "dusk", "night" }, ThemeName = { "Auto", "Sunrise", "Day", "Sunset", "Night" };
    public SettingsWindow() : base("WaveDesk settings") { }
    bool sure, leave; Bitmap pic; string picOf = ""; public void Start() { if (Open) { Hide(); return; } sure = leave = false; Present(648, Back.Id == "waves" ? 636 : 544, true, -1); }
    public void Again() { if (Open) Redraw(); } protected override void Closed() { if (pic != null) { pic.Dispose(); pic = null; picOf = ""; } }
    void Flip(Graphics g, int x, int y, string label, string key, bool d) { Toggle(g, x, y, 292, label, Cfg.On(key, d), delegate(bool b) { Cfg.Set(key, b); Program.SettingsChanged(); }); }
    protected override void Draw(Graphics g) {
        Head(g, "Settings"); bool waves = Back.Id == "waves", day = waves || Back.Id == "plain" && Back.Plain == ""; int L = 20, R = 336;
        // left: the scene, as a picture you can click
        Rectangle show = new Rectangle(L, 60, 292, 148); if (picOf != Back.Id) { if (pic != null) pic.Dispose(); pic = BackWindow.Preview(Back.Id, 292, 148); picOf = Back.Id; } if (pic != null) using (System.Drawing.Drawing2D.GraphicsPath p = Panel2.Round(show, 12)) using (TextureBrush t = new TextureBrush(pic)) { t.TranslateTransform(show.X, show.Y); g.FillPath(t, p); } else Fill(g, show, 12, Look.Raised);
        Edge(g, show, 12, Color.FromArgb(Over(show) ? 120 : 34, 255, 255, 255), 1); Click(show, delegate { Hide(); Program.OpenBack(); }); TextIn(g, Back.Now.Name, new RectangleF(L, 216, 170, 34), 15, true, 255, StringAlignment.Near); Button(g, new Rectangle(L + 172, 216, 120, 34), "Change", true, delegate { Hide(); Program.OpenBack(); });
        int y = 262; Toggle(g, L - 8, y, 308, "Music", Music.On, delegate(bool b) { Music.On = b; }); y += 44;
        if (day) { string now = Cfg.Get("theme", "auto"); Choice(g, new Rectangle(L, y, 292, 34), ThemeName, Array.IndexOf(Theme, now), delegate(int n) { Cfg.Set("theme", Theme[n]); Program.SettingsChanged(); }, 12.5f); y += 46; }
        if (waves) { float sp = Cfg.Num("speed", 1); Slider(g, L, y, 292, "Wave speed", sp < 0.05f ? "Still" : sp.ToString("0.0") + "x", sp / 3, delegate(float v) { Cfg.Set("speed", (float)Math.Round(v * 3, 1)); }); }
        // right: everything that is on or off
        float sz = Cfg.Num("dock.size", 52); Slider(g, R, 58, 284, "Dock size", ((int)sz).ToString(), (sz - 40) / 28, delegate(float v) { float s = (float)Math.Round(40 + v * 28); if (s != Cfg.Num("dock.size", 52)) { Cfg.Set("dock.size", s); Program.SettingsChanged(); } }); float tb = Taskbar.Level; Slider(g, R, 110, 284, "Clear taskbar", tb >= 0.03f && Taskbar.Broken ? "Not on this PC" : tb < 0.03f ? "Off" : (int)Math.Round(tb * 100) + "%", tb, delegate(float v) { Taskbar.Level = v < 0.03f ? 0 : v; }); y = 170; Toggle(g, R - 8, y, 292, "Glass dock, hides desktop icons", Program.DockOn, delegate(bool b) { Program.DockOn = b; }); y += 36;
        Flip(g, R - 8, y, "Game mode in the dock", "dock.game", true); Flip(g, R - 8, y += 36, "Sort new apps into folders", "sort.auto", true); Flip(g, R - 8, y += 36, "WaveDesk menu on right-click", "desk.menu", true); Toggle(g, R - 8, y += 36, 292, "Start with Windows", Program.Boot, delegate(bool b) { Program.Boot = b; }); Flip(g, R - 8, y += 36, "Tell me about updates", "update.look", true);
        Toggle(g, R - 8, y += 36, 292, "Search bar on the desktop", Cfg.On("search.bar", false), delegate(bool b) { if (!Program.Desk.SetBar(b)) Program.Say("There's no room for the search bar. Remove a widget first."); }); Toggle(g, R - 8, y += 36, 292, "Don't lock widgets to the grid", Cfg.On("widgets.free", false), delegate(bool b) { Program.Desk.SetLoose(b); }); y += 44;
        if (waves) { Rule(g, R, y, 284); y += 8; Toggle(g, R - 8, y, 292, "Stars and aurora at night", Cfg.On("sky.stars", true) || Cfg.On("sky.aurora", true), delegate(bool b) { Cfg.Set("sky.stars", b); Cfg.Set("sky.shoot", b); Cfg.Set("sky.aurora", b); Program.SettingsChanged(); }); Flip(g, R - 8, y += 36, "Waves follow the mouse", "sky.mouse", true); y += 36; }
        if (Cfg.Get("dock.hide", "") != "") Quiet(g, new Rectangle(L - 8, waves ? 412 : day ? 354 : 308, 200, 32), "Show hidden dock items", delegate { Cfg.Set("dock.hide", ""); Program.SettingsChanged(); });
        y = H - 54; Rule(g, L, y - 12, W - 40); Button(g, new Rectangle(L, y, 108, 34), "Add widget", false, delegate { Hide(); Program.OpenGallery(); }); Button(g, new Rectangle(L + 116, y, 84, 34), "Layouts", false, delegate { Hide(); Program.OpenLayouts(); }); Button(g, new Rectangle(L + 208, y, sure ? 158 : 122, 34), sure ? "Click again to reset" : "Reset widgets", false, delegate { if (!sure) { sure = true; Redraw(); return; } sure = false; Program.ResetWidgets(); Hide(); });
        if (leave) { TextIn(g, "Reopen it from the Start menu", new RectangleF(sure ? 392 : 360, y, 180, 34), 12.5f, false, 180, StringAlignment.Near); } else if (!sure) Button(g, new Rectangle(W - 230, y, 112, 34), "How it works", false, delegate { Hide(); Program.OpenGuide(); }); Button(g, new Rectangle(W - 110, y, 90, 34), leave ? "Quit now" : "Quit", leave, delegate { if (!leave) { leave = true; sure = false; Redraw(); return; } Hide(); Program.Quit(); });
    }
    protected override void Key(Keys k, bool ctrl) { if (k == Keys.Escape) Hide(); }
}
