// Measures the dock: how long one step of its movement takes to draw, and what one picture costs the graphics card. DockBench.exe <width> <height> <scene>
using System; using System.Diagnostics; using System.Drawing; using System.IO; using System.Reflection; using System.Windows.Forms;
static class DockBench {
    const BindingFlags All = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    [STAThread] static void Main(string[] a) {
        N.SetProcessDPIAware(); int w = int.Parse(a[0]), h = int.Parse(a[1]); string dir = AppDomain.CurrentDomain.BaseDirectory, desk = Path.Combine(Path.GetTempPath(), "dockbench"); Directory.CreateDirectory(desk);
        string[] exe = { "notepad", "mspaint", "calc", "cmd", "explorer", "regedit", "write", "taskmgr", "charmap", "magnify", "osk", "winver", "control", "msinfo32", "cleanmgr", "dxdiag" };
        object sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); foreach (string e in exe) { object l = sh.GetType().InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { Path.Combine(desk, e + ".lnk") }); l.GetType().InvokeMember("TargetPath", BindingFlags.SetProperty, null, l, new object[] { e + ".exe" }); l.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, l, null); }
        Cfg.Pretend("dock.size", "49"); Form f = new Form(); IntPtr p = f.Handle; Dock d = new Dock(dir, desk, p); d.Visible = true; d.Refresh(); Rectangle win = d.Win; FieldInfo dragged = typeof(Dock).GetField("dragged", All);
        Stopwatch s = new Stopwatch(); int n = 0; double worst = 0; for (int k = 0; k < 240; k++) {      // the mouse sweeps over the dock
            dragged.SetValue(d, DateTime.UtcNow); Point m = new Point(win.X + 150 + (int)((win.Width - 300) * (0.5 + 0.5 * Math.Sin(k * 0.06))), win.Bottom - 30); double was = s.Elapsed.TotalMilliseconds; s.Start(); bool moved = d.Tick(m, false); s.Stop(); double one = s.Elapsed.TotalMilliseconds - was; if (k > 5) { worst = Math.Max(worst, one); } if (moved) n++; if (k == 120) d.Canvas.Save(Path.Combine(dir, "bench-dock.png")); }
        Console.WriteLine("drawing the dock: " + (s.Elapsed.TotalMilliseconds / n).ToString("0.0") + " ms a step, slowest " + worst.ToString("0.0") + " ms, " + n + " steps, " + win.Width + "x" + win.Height);
        Gpu g = new Gpu(p, w, h, 64, 64, dir, a[2]); g.SetDock(d.Canvas); ConstructorInfo ci = typeof(Wall).GetConstructor(All, null, new Type[] { typeof(int), typeof(int), typeof(Gpu) }, null); Wall x = (Wall)ci.Invoke(new object[] { w, h, g }); x.Draw(true); float[] c = (float[])((float[])typeof(Wall).GetField("c", All).GetValue(x)).Clone();
        c[236] = (w - win.Width) / 2; c[237] = h - win.Height; c[238] = win.Width; c[239] = win.Height; double best = 1e9; for (int k = 0; k < 4; k++) { g.Read(c, w, h).Dispose(); s.Restart(); g.Loop(c, 60); g.Read(c, w, h).Dispose(); best = Math.Min(best, s.Elapsed.TotalMilliseconds / 60); }
        Console.WriteLine("graphics, " + a[2] + " at " + w + "x" + h + ": " + best.ToString("0.0") + " ms a picture, software " + g.Software);
        Environment.Exit(0);
    }
}
