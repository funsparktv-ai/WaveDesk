// The installer. With the program packed inside it, it installs for the current user (no administrator needed).
// Without it, the same code is uninstall.exe, which sits next to the installed program.
// From WaveDesk's own update window: WaveDesk-Setup.exe /update /dir=folder [/portable]. It keeps "Start with Windows" as it was, and /portable replaces only the files.
// Quiet use: WaveDesk-Setup.exe /silent [/dir=folder] [/nostart]      uninstall.exe /silent [/purge]
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
[assembly: AssemblyTitle("WaveDesk Setup")] [assembly: AssemblyProduct("WaveDesk")] [assembly: AssemblyVersion("1.1.9.0")]

static class Setup {
    const string RUN = "Software\\Microsoft\\Windows\\CurrentVersion\\Run", GONE = "Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\"; public const string Version = "1.1.9";
    static string app = "WaveDesk"; public static string Dir; static bool silent, purge, update, portable, start = true, revert; static string kept = ""; [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    static Stream Pack { get { return Assembly.GetExecutingAssembly().GetManifestResourceStream("pack.zip"); } }
    static string Menu { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), app + ".lnk"); } }

    [STAThread] static int Main(string[] args) {
        bool remove; using (Stream s = Pack) remove = s == null; Dir = remove ? AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\') : null;
        foreach (string a in args) { string l = a.ToLowerInvariant(); if (l == "/silent") silent = true; else if (l == "/purge") purge = true; else if (l == "/revert") revert = purge = true; else if (l == "/update") update = silent = true; else if (l == "/portable") portable = true; else if (l == "/nostart") start = false; else if (l.StartsWith("/dir=") && !remove) Dir = Path.GetFullPath(a.Substring(5).Trim('"')); else if (l.StartsWith("/name=")) app = a.Substring(6).Trim('"'); }     // another name keeps a test copy apart from the real one
        if (Dir == null) { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(GONE + app)) Dir = k == null ? null : k.GetValue("InstallLocation") as string; if (string.IsNullOrEmpty(Dir)) Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs\\" + app); }
        if (update && !remove) {
            try { bool boot; using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RUN)) boot = k != null && k.GetValue(app) != null; Install(boot, null); return 0; }
            catch (Exception e) { string exe = Path.Combine(Dir, "WaveDesk.exe"); try { File.AppendAllText(Path.Combine(Dir, "log.txt"), DateTime.Now + " update: " + e + "\r\n"); } catch { } if (start && File.Exists(exe)) Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = Dir, UseShellExecute = true }); return 1; }      // whatever happens, WaveDesk opens again
        }
        if (silent) { try { if (remove) Remove(purge); else Install(true, null); return 0; } catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; } }
        SetProcessDPIAware(); Application.EnableVisualStyles(); Application.Run(new Window(remove)); return 0;
    }
    // ---- the test build: remember the desktop before the first install, so it can be put back exactly
    static string Before { get { return Path.Combine(Dir, "before"); } } static string Desk { get { return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory); } } static string BackLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Put my desktop back (WaveDesk test).lnk"); } }
    static bool Link(string f) { return f.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".url", StringComparison.OrdinalIgnoreCase); }
    static bool Ask(string what) { using (Process p = Process.Start(new ProcessStartInfo(Path.Combine(Dir, "WaveDesk.exe"), what + " \"" + Path.Combine(Before, "icons.txt") + "\"") { UseShellExecute = false, WorkingDirectory = Dir })) return p.WaitForExit(15000) && p.ExitCode == 0; }
#if TEST
    static void Snapshot() {
        if (portable || File.Exists(Path.Combine(Before, "icons.txt"))) return; string to = Path.Combine(Before, "shortcuts"); Directory.CreateDirectory(to); foreach (string f in Directory.GetFiles(Desk)) if (Link(f)) File.Copy(f, Path.Combine(to, Path.GetFileName(f)), true);
        if (!Ask("--remember")) throw new Exception("your desktop couldn't be saved, so nothing was changed.");
    }
#else
    static void Snapshot() { }
#endif
    static void Shortcuts() {      // first the ones that were tidied into a folder, then any that are gone
        string l = Path.Combine(Dir, "moved-shortcuts.txt"); if (File.Exists(l)) foreach (string s in File.ReadAllLines(l)) try { string[] p = s.Split('\t'); if (p.Length == 2 && File.Exists(p[0]) && !File.Exists(p[1])) File.Move(p[0], p[1]); } catch { }
        string b = Path.Combine(Before, "shortcuts"); if (!revert || !Directory.Exists(b)) return; foreach (string f in Directory.GetFiles(b)) try { string name = Path.GetFileName(f), at = Path.Combine(Desk, name); if (File.Exists(at)) continue; string found = null; foreach (string d in Ours()) if (File.Exists(Path.Combine(d, name))) found = Path.Combine(d, name); if (found != null) File.Move(found, at); else File.Copy(f, at); } catch { }
    }
    static List<string> Ours() { List<string> r = new List<string>(); foreach (string d in Directory.GetDirectories(Desk)) try { string i = Path.Combine(d, "desktop.ini"); if (File.Exists(i) && File.ReadAllText(i).IndexOf(Dir + "\\", StringComparison.OrdinalIgnoreCase) >= 0) r.Add(d); } catch { } return r; }      // folders WaveDesk made on the desktop
    static void Folders() {      // WaveDesk's folders go when they are empty. One with your own files in it stays, as a normal folder.
        foreach (string d in Ours()) try { bool empty = Directory.GetFileSystemEntries(d).Length == 1; string i = Path.Combine(d, "desktop.ini"); File.SetAttributes(i, FileAttributes.Normal); File.Delete(i); File.SetAttributes(d, FileAttributes.Directory); if (empty) Directory.Delete(d); else kept += (kept == "" ? "" : ", ") + Path.GetFileName(d); } catch { }
    }
    static void Quit() {   // ask the running copy to close itself, so the desktop icons come back
        string exe = Path.Combine(Dir, "WaveDesk.exe"); if (!File.Exists(exe)) return; foreach (Process p in Process.GetProcessesByName("WaveDesk")) using (p) { string f = ""; try { f = p.MainModule.FileName; } catch { } if (!string.Equals(f, exe, StringComparison.OrdinalIgnoreCase)) continue; try { using (Process q = Process.Start(new ProcessStartInfo(exe, "--quit") { UseShellExecute = false })) q.WaitForExit(6000); if (!p.WaitForExit(6000)) { p.Kill(); p.WaitForExit(3000); } } catch { } }
    }
    public static void Install(bool boot, Action<int> step) {
        Quit(); Directory.CreateDirectory(Dir); string root = Path.GetFullPath(Dir) + "\\"; List<string> files = new List<string>(); long size = 0;
        using (Stream s = Pack) using (ZipArchive z = new ZipArchive(s)) { int n = 0; foreach (ZipArchiveEntry e in z.Entries) {
            string to = Path.GetFullPath(Path.Combine(Dir, e.FullName.Replace('/', '\\'))); if (portable && e.FullName == "uninstall.exe") continue; if (e.Name == "" || !to.StartsWith(root, StringComparison.OrdinalIgnoreCase)) continue; Directory.CreateDirectory(Path.GetDirectoryName(to));
            for (int t = 0; ; t++) try { using (Stream i = e.Open()) using (FileStream o = File.Create(to)) i.CopyTo(o); break; } catch (IOException) { if (t == 10) throw; if (to.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) Aside(to); else Thread.Sleep(300); }     // the old copy may need a moment to close
            files.Add(to.Substring(root.Length)); size += e.Length; if (step != null) step(++n * 100 / z.Entries.Count); } }
        Snapshot(); if (portable) { if (start) Process.Start(new ProcessStartInfo(Path.Combine(Dir, "WaveDesk.exe")) { WorkingDirectory = Dir, UseShellExecute = true }); return; }
        File.WriteAllLines(Path.Combine(Dir, "files.txt"), files.ToArray()); string exe = Path.Combine(Dir, "WaveDesk.exe"), un = Path.Combine(Dir, "uninstall.exe"), extra = app == "WaveDesk" ? "" : " /name=\"" + app + "\"";
        object sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")), link = sh.GetType().InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { Menu }); Put(link, "TargetPath", exe); Put(link, "WorkingDirectory", Dir); Put(link, "Description", "Moving backgrounds, widgets and a glass dock"); link.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
        if (Directory.Exists(Before)) { object back = sh.GetType().InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { BackLink }); Put(back, "TargetPath", un); Put(back, "Arguments", "/revert" + extra); Put(back, "WorkingDirectory", Path.GetTempPath()); Put(back, "Description", "Removes WaveDesk and puts your desktop back"); back.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, back, null); }
        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RUN)) if (boot) k.SetValue(app, "\"" + exe + "\""); else k.DeleteValue(app, false);
        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(GONE + app)) { k.SetValue("DisplayName", app); k.SetValue("DisplayVersion", Version); k.SetValue("Publisher", "WaveDesk"); k.SetValue("DisplayIcon", exe); k.SetValue("InstallLocation", Dir); k.SetValue("UninstallString", "\"" + un + "\"" + extra); k.SetValue("QuietUninstallString", "\"" + un + "\" /silent" + extra); k.SetValue("EstimatedSize", (int)(size / 1024), RegistryValueKind.DWord); k.SetValue("NoModify", 1, RegistryValueKind.DWord); k.SetValue("NoRepair", 1, RegistryValueKind.DWord); }
        if (start) Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = Dir, UseShellExecute = true });
    }
    static void Aside(string f) { try { File.Move(f, Path.Combine(Path.GetTempPath(), "wavedesk-old-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp")); } catch { } }      // Explorer may still be using it. A file in use can't be deleted, but it can be moved out of the way
    static void Put(object o, string p, string v) { o.GetType().InvokeMember(p, BindingFlags.SetProperty, null, o, new object[] { v }); }
    public static void Remove(bool everything) {
        string list = Path.Combine(Dir, "files.txt"); if (!File.Exists(list)) throw new Exception("WaveDesk isn't installed here."); Quit();
        try { File.Delete(Menu); } catch { } try { File.Delete(BackLink); } catch { } using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RUN)) { string v = k.GetValue(app) as string; if (v != null && v.IndexOf(Dir, StringComparison.OrdinalIgnoreCase) >= 0) k.DeleteValue(app, false); } Registry.CurrentUser.DeleteSubKeyTree(GONE + app, false);
        List<string> gone = new List<string>(File.ReadAllLines(list)); gone.Add("files.txt"); gone.Add("log.txt"); gone.Add("quit.flag"); gone.Add("shot.png");
        if (everything) { Shortcuts(); Unsort(); Folders(); if (File.Exists(Path.Combine(Before, "icons.txt"))) { Thread.Sleep(1500); if (!Ask("--restore") && revert) throw new Exception("the icons couldn't be put back in place. Try again."); try { Directory.Delete(Before, true); } catch { } } foreach (string f in new string[] { "settings.txt", "widgets.txt", "todo.txt", "bots.txt", "dock.txt", "dock.off", "known-apps.txt", "sorted-shortcuts.txt", "moved-shortcuts.txt", "ig.key" }) gone.Add(f); foreach (string d in new string[] { "layouts", "videos", "bot-logs" }) try { Directory.Delete(Path.Combine(Dir, d), true); } catch { } }
        string root = Path.GetFullPath(Dir) + "\\", me = Application.ExecutablePath; foreach (string f in gone) { string p = Path.GetFullPath(Path.Combine(Dir, f)); if (!p.StartsWith(root, StringComparison.OrdinalIgnoreCase) || string.Equals(p, me, StringComparison.OrdinalIgnoreCase)) continue; for (int t = 0; t < 8; t++) try { File.Delete(p); break; } catch { if (p.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) { Aside(p); break; } Thread.Sleep(250); } }
        foreach (string d in new string[] { "icons\\dock", "icons", "shaders", "backs", "music", "native" }) try { Directory.Delete(Path.Combine(Dir, d)); } catch { }     // only when empty
        Process.Start(new ProcessStartInfo("cmd.exe", "/d /c ping -n 3 127.0.0.1 >nul & del /q \"" + me + "\" & rd \"" + Dir + "\"") { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetTempPath() });     // this file last, and the folder if nothing of yours is left in it
    }

    static void Unsort() {      // the shortcuts WaveDesk made, and its folders if nothing else is in them
        string l = Path.Combine(Dir, "sorted-shortcuts.txt"); if (!File.Exists(l)) return; Dictionary<string, bool> homes = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        foreach (string f in File.ReadAllLines(l)) try { if (!f.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) continue; homes[Path.GetDirectoryName(f)] = true; if (File.Exists(f)) File.Delete(f); } catch { }
        foreach (string d in homes.Keys) try { string ini = Path.Combine(d, "desktop.ini"); if (Directory.GetFileSystemEntries(d).Length != 1 || !File.Exists(ini) || File.ReadAllText(ini).IndexOf(Dir, StringComparison.OrdinalIgnoreCase) < 0) continue; File.SetAttributes(ini, FileAttributes.Normal); File.Delete(ini); File.SetAttributes(d, FileAttributes.Directory); Directory.Delete(d); } catch { }
    }

    class Window : Form {
        readonly bool remove; bool busy, done, boot = true, wipe, over, onTick; string note; int pct, link; float z, bar; readonly System.Windows.Forms.Timer move = new System.Windows.Forms.Timer(); readonly Stopwatch clock = Stopwatch.StartNew(); Rectangle go, tick, shut, terms, policy; Point grab;
        public Window(bool remove) {
            this.remove = remove; using (Graphics g = CreateGraphics()) z = g.DpiX / 96f; Text = revert ? "Put my desktop back" : remove ? "Uninstall WaveDesk" : "WaveDesk Setup"; FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.CenterScreen; ClientSize = new Size((int)(460 * z), (int)(300 * z)); DoubleBuffered = true; try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            go = R(296, 244, 144, 36); terms = R(186, 210, 80, 24); policy = R(293, 210, 96, 24); tick = R(20, 246, 270, 32); shut = R(418, 6, 34, 30); int round = 2; DwmSetWindowAttribute(Handle, 33, ref round, 4); wipe = revert; note = revert ? "Removes WaveDesk and everything it added. Your icons\ngo back to where they were before you installed it" : remove ? "Your desktop icons come back when it's gone" : "Moving backgrounds, widgets and a glass dock";
            CenterToScreen(); bool lively; if (SystemParametersInfo(0x1042, 0, out lively, 0) && !lively) return;      // Windows' own "Animation effects" switch
            Decor.Up = 0; move.Interval = 40; move.Tick += delegate {
                if (WindowState == FormWindowState.Minimized) return; float t = (float)clock.Elapsed.TotalSeconds; Decor.T = 1.2f + t; Decor.Up = Math.Min(1, t / 0.9f); move.Interval = Decor.Up < 1 ? 15 : 40; Invalidate(new Rectangle(0, 0, ClientSize.Width, (int)(124 * z)));
                if (busy) { bar += (pct - bar) * 0.22f; Invalidate(R(20, 254, 420, 16)); }
            }; Shown += delegate { clock.Restart(); move.Start(); }; FormClosed += delegate { move.Stop(); };
        }
        [DllImport("user32.dll")] static extern bool SystemParametersInfo(uint a, uint n, out bool v, uint f);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int s);
        Rectangle R(int x, int y, int w, int h) { return new Rectangle((int)(x * z), (int)(y * z), (int)(w * z), (int)(h * z)); }
        static string Short(string d) { string h = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); return d.StartsWith(h, StringComparison.OrdinalIgnoreCase) ? "AppData\\Local" + d.Substring(h.Length) : d; }
        static void Read(string name) { try { string f = Path.Combine(Path.GetTempPath(), "WaveDesk " + name.Replace(".md", ".txt")); using (Stream s = Pack) using (ZipArchive a = new ZipArchive(s)) using (Stream i = a.GetEntry(name).Open()) using (StreamReader t = new StreamReader(i)) File.WriteAllText(f, t.ReadToEnd().Replace("\r", "").Replace("\n", "\r\n").Replace("**", "")); Process.Start("notepad.exe", "\"" + f + "\""); } catch { } }
        float Word(Graphics g, string s, float x, bool bold, int a) { Say(g, s, x, 212, 13, bold, a, 300); using (Font f = Look.Text(13 * z, bold)) return g.MeasureString(s, f).Width / z - 1; }
        void Say(Graphics g, string s, float x, float y, float px, bool bold, int a, float w) { using (Font f = Look.Text(px * z, bold)) using (Brush b = new SolidBrush(Look.Tone(a))) g.DrawString(s, f, b, new RectangleF(x * z, y * z, w * z, 60 * z)); }
        static void Pill(Graphics g, RectangleF r, float q, Color c) { using (GraphicsPath p = new GraphicsPath()) using (Brush b = new SolidBrush(c)) { q *= 2; p.AddArc(r.X, r.Y, q, q, 180, 90); p.AddArc(r.Right - q, r.Y, q, q, 270, 90); p.AddArc(r.Right - q, r.Bottom - q, q, q, 0, 90); p.AddArc(r.X, r.Bottom - q, q, q, 90, 90); p.CloseFigure(); g.FillPath(b, p); } }
        protected override void OnPaint(PaintEventArgs e) {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias; g.Clear(Look.Base); GraphicsState keep = g.Save(); g.ScaleTransform(z, z); Decor.Shelf(g, 50, 92, 72); g.Restore(keep); using (Pen p = new Pen(Look.Track, z)) g.DrawLine(p, 0, 92 * z, ClientSize.Width, 92 * z);
            using (Font f = Look.Title(24 * z)) using (Brush b = new SolidBrush(Look.Ink)) g.DrawString(revert ? "Put my desktop back" : remove ? "Uninstall WaveDesk" : "Install WaveDesk", f, b, 20 * z, 106 * z); Say(g, note, 22, 142, 14, false, 200, 416); if (!remove && !busy && !done) { Say(g, "Goes in " + Short(Dir) + "\nAdds a Start menu shortcut. Your files aren't touched", 22, 166, 13, false, 200, 420); float x = 22; x += Word(g, "By installing you agree to the", x, false, 200); terms = R((int)x, 210, 0, 24); x += Word(g, "terms of use", x, true, link == 1 ? 255 : 200); terms.Width = (int)(x * z) - terms.X; x += Word(g, "and", x, false, 200); policy = R((int)x, 210, 0, 24); x += Word(g, "privacy policy", x, true, link == 2 ? 255 : 200); policy.Width = (int)(x * z) - policy.X; } Say(g, "\u2715", 426, 10, 12, false, 200, 30);
            if (busy) { Pill(g, R(24, 260, 412, 4), 2 * z, Look.Track); float full = move.Enabled ? bar : pct; if (full > 2) Pill(g, new RectangleF(24 * z, 260 * z, 412 * z * full / 100, 4 * z), 2 * z, Look.Accent); return; }
            if (!done && !revert) { bool on = remove ? wipe : boot; Pill(g, R(24, 253, 18, 18), 5 * z, on ? Look.Accent : onTick ? Look.Lit : Look.Track); if (on) using (Pen p = new Pen(Look.Dark, 1.8f * z)) g.DrawLines(p, new PointF[] { new PointF(28.5f * z, 262 * z), new PointF(32 * z, 265.5f * z), new PointF(38 * z, 258.5f * z) }); Say(g, remove ? "Delete settings, videos and folders too" : "Start with Windows", 50, 252, 14, false, 235, 240); }
            Pill(g, go, 9 * z, over ? Color.White : Look.Ink); using (Brush ink = new SolidBrush(Look.Dark)) using (Font f = Look.Text(14 * z, true)) using (StringFormat s = new StringFormat()) { s.Alignment = s.LineAlignment = StringAlignment.Center; g.DrawString(done ? "Close" : revert ? "Put it back" : remove ? "Uninstall" : "Install", f, ink, go, s); }
        }
        protected override void OnMouseMove(MouseEventArgs e) { bool a = go.Contains(e.Location), b = tick.Contains(e.Location); if (e.Button == MouseButtons.Left && grab != Point.Empty) Location = new Point(Location.X + e.X - grab.X, Location.Y + e.Y - grab.Y); int l = remove || busy || done ? 0 : terms.Contains(e.Location) ? 1 : policy.Contains(e.Location) ? 2 : 0; Cursor = l > 0 ? Cursors.Hand : Cursors.Default; if (a != over || b != onTick || l != link) { over = a; onTick = b; link = l; Invalidate(); } }
        protected override void OnMouseDown(MouseEventArgs e) { if (!go.Contains(e.Location) && !tick.Contains(e.Location) && !shut.Contains(e.Location)) grab = e.Location; }
        protected override void OnMouseUp(MouseEventArgs e) { bool moved = grab != Point.Empty; grab = Point.Empty; if (moved || busy) return; if (shut.Contains(e.Location) || (done && go.Contains(e.Location))) { Close(); return; } if (done) return; if (!remove && terms.Contains(e.Location)) { Read("TERMS.md"); return; } if (!remove && policy.Contains(e.Location)) { Read("PRIVACY.md"); return; } if (!revert && tick.Contains(e.Location)) { if (remove) wipe = !wipe; else boot = !boot; Invalidate(); } else if (go.Contains(e.Location)) Go(); }
        protected override void OnKeyDown(KeyEventArgs e) { if (busy) return; if (e.KeyCode == Keys.Escape) Close(); if (e.KeyCode == Keys.Enter) { if (done) Close(); else Go(); } }
        protected override void OnFormClosing(FormClosingEventArgs e) { if (busy) e.Cancel = true; }
        void Go() {
            busy = true; note = revert ? "Putting your desktop back\u2026" : remove ? "Removing WaveDesk\u2026" : "Installing\u2026"; Invalidate(); Thread t = new Thread(delegate() { string bad = null; try { if (remove) Remove(wipe); else Install(boot, delegate(int p) { BeginInvoke((Action)delegate { pct = p; Invalidate(); }); }); } catch (Exception x) { bad = x.Message; }
                BeginInvoke((Action)delegate { busy = false; if (bad != null) { note = "That didn't work: " + bad; Invalidate(); return; } done = true; note = revert ? "Done. Your desktop is back to how it was" + (kept == "" ? "" : "\nKept because your own files are in there: " + kept) : remove ? "WaveDesk is removed" : "Done. WaveDesk is opening"; Invalidate(); if (!remove) { System.Windows.Forms.Timer bye = new System.Windows.Forms.Timer(); bye.Interval = 1500; bye.Tick += delegate { Close(); }; bye.Start(); } });/* it gets out of the way by itself */ }); t.SetApartmentState(ApartmentState.STA); t.Start();
        }
    }
}
