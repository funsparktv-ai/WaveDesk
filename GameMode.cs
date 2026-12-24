// Game mode: closes the apps you tick, pauses the wallpaper, and says how much memory came free.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

class GameMode : GlassWindow {
    class App { public string Proc, Name; public long MB; public bool Tick; }
    public bool Active; List<App> apps = new List<App>(); volatile bool busy; string note = "";
    readonly System.Windows.Forms.Timer poll = new System.Windows.Forms.Timer(); volatile string result, asking = "";
    [StructLayout(LayoutKind.Sequential)] struct MEM { public int Len, Load; public ulong Total, Free, c, d, e, f, g; }
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MEM m);
    static long FreeMB() { MEM m = new MEM(); m.Len = 64; GlobalMemoryStatusEx(ref m); return (long)(m.Free >> 20); }

    public GameMode() : base("WaveDesk game mode") {
        poll.Interval = 200; poll.Tick += delegate { if (busy) return; poll.Stop(); note = result; Active = true; Program.GameChanged(); Resize(); };
    }
    public void Start() { if (Open) { Hide(); return; } if (!Active) { note = ""; Scan(); } Resize(); }
    void Resize() { Present(440, Active || busy ? 188 : 178 + Math.Max(1, apps.Count) * 36 + (WarnClaude() ? 24 : 0), !Open, -1); }
    bool WarnClaude() { foreach (App a in apps) if (a.Tick && a.Proc == "claude") return true; return false; }

    void Scan() {
        string want = "," + Cfg.Get("game.apps", "") + ",", win = Environment.GetFolderPath(Environment.SpecialFolder.Windows); Dictionary<string, App> m = new Dictionary<string, App>();
        foreach (Process p in Process.GetProcesses()) using (p) {
            string n = p.ProcessName.ToLowerInvariant(); if (n == "wavedesk" || n == "translucenttb" || n == "msedgewebview2") continue; App a;
            if (!m.TryGetValue(n, out a)) {
                string file; try { file = p.MainModule.FileName; } catch { continue; } if (file.StartsWith(win, StringComparison.OrdinalIgnoreCase)) continue;
                string d = null; try { d = FileVersionInfo.GetVersionInfo(file).FileDescription; } catch { } a = new App(); a.Proc = n; a.Name = string.IsNullOrEmpty(d) || d.Trim() == "" ? p.ProcessName : d; a.Tick = want.Contains("," + n + ","); m[n] = a; }
            a.MB += p.PrivateMemorySize64 >> 20;
        }
        apps = new List<App>(); foreach (App a in m.Values) if (a.MB >= 80 || a.Tick) apps.Add(a);
        apps.Sort(delegate(App x, App y) { return y.MB.CompareTo(x.MB); }); if (apps.Count > 8) apps.RemoveRange(8, apps.Count - 8);
    }
    static List<IntPtr> Windows(string proc) {
        Dictionary<uint, bool> ids = new Dictionary<uint, bool>(); foreach (Process p in Process.GetProcessesByName(proc)) using (p) ids[(uint)p.Id] = true;
        List<IntPtr> w = new List<IntPtr>(); N.EnumWindows(delegate(IntPtr h, IntPtr l) { uint id; N.GetWindowThreadProcessId(h, out id); int c; if (ids.ContainsKey(id) && N.IsWindowVisible(h) && N.GetWindowTextLength(h) > 0 && !(N.DwmGetWindowAttribute(h, 14, out c, 4) == 0 && c != 0)) w.Add(h); return true; }, IntPtr.Zero); return w;
    }
    void Begin() {
        List<string> close = new List<string>(), keep = new List<string>(); foreach (App a in apps) (a.Tick ? close : keep).Add(a.Proc);
        List<string> saved = new List<string>(); foreach (string s in Cfg.Get("game.apps", "").Split(',')) if (s != "" && !keep.Contains(s) && !close.Contains(s)) saved.Add(s); saved.AddRange(close); Cfg.Set("game.apps", string.Join(",", saved.ToArray()));
        busy = true; Resize(); Thread t = new Thread(delegate() {
            long before = FreeMB(); List<string> stuck = new List<string>();
            try {
                foreach (string p in close) foreach (IntPtr h in Windows(p)) N.PostMessage(h, 0x112, (IntPtr)0xF060, IntPtr.Zero);     // the same as clicking the X, so apps still ask about unsaved work
                for (int i = 0; i < 30; i++) { bool left = false; foreach (string p in close) if (Windows(p).Count > 0) left = true; if (!left) break; Thread.Sleep(200); }
                foreach (string p in close) {
                    if (Windows(p).Count > 0) { string nm = p; foreach (App q in apps) if (q.Proc == p) nm = q.Name; stuck.Add(nm); continue; }                                                          // it is asking something, so leave it alone
                    foreach (Process x in Process.GetProcessesByName(p)) using (x) try { x.Kill(); } catch { } }                     // only a tray icon or background part remains
                Thread.Sleep(1500);
            } catch (Exception e) { Program.Log(e); }
            long got = Math.Max(0, FreeMB() - before); result = (got >= 1000 ? (got / 1024.0).ToString("0.0") + " GB" : got + " MB") + " freed"; asking = stuck.Count > 0 ? "Still open, maybe with a question for you: " + string.Join(", ", stuck.ToArray()) : ""; busy = false;
        });
        t.IsBackground = true; t.Start(); poll.Start();
    }
    protected override void Key(Keys k, bool ctrl) { if (k == Keys.Escape) Hide(); }
    protected override void Draw(Graphics g) {
        Head(g, "Game mode");
        if (busy) { Text(g, "Closing your apps\u2026", 20, 72, 15, false, 230); return; }
        if (Active) { TextIn(g, note, new RectangleF(18, 56, W - 40, 30), 15, true, 255, StringAlignment.Near); TextIn(g, asking != "" ? asking : "The background is paused. End it here or from the green dock icon", new RectangleF(18, 84, W - 40, 26), 13.5f, false, 190, StringAlignment.Near);
            Button(g, new Rectangle(20, H - 54, W - 40, 38), "End game mode", true, delegate { Active = false; Program.GameChanged(); Hide(); }); return; }
        Text(g, "Tick the apps to close, and save your work in them first", 20, 48, 13, false, 190); int y = 80;
        if (apps.Count == 0) Text(g, "Nothing big is open, so you can just play", 20, y + 6, 14, false, 220);
        foreach (App a in apps) { App k = a; Rectangle r = new Rectangle(12, y, W - 24, 34); if (Over(r)) Fill(g, r, 8, Color.FromArgb(12, 255, 255, 255)); Check(g, 20, y + 8, a.Tick, Over(r), false);
            TextIn(g, a.Name, new RectangleF(48, y, W - 180, 34), 14, false, 245, StringAlignment.Near); TextIn(g, a.MB.ToString("N0") + " MB", new RectangleF(W - 130, y, 110, 34), 13, false, 180, StringAlignment.Far); Click(r, delegate { k.Tick = !k.Tick; Resize(); }); y += 36; }
        if (apps.Count == 0) y += 36; if (WarnClaude()) { Text(g, "Claude will stop anything it's working on", 20, y + 4, 13, false, 200); y += 24; }
        TextIn(g, "They stay closed until you open them again", new RectangleF(18, H - 86, W - 36, 24), 12.5f, false, 180, StringAlignment.Near); Button(g, new Rectangle(20, H - 54, W - 40, 38), "Start game mode", true, Begin);
    }
}
