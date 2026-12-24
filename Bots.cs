// Run and stop Python bots from their dock folder. A bot is a VS Code project shortcut whose folder has a main.py, bot.py or a package that can be run.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

static class Bots {
    public class Bot { public string Name, Dir, Run; public bool Online; public volatile bool On, Busy; public volatile int Pid; public bool Failed; public DateTime Started; }
    static readonly Dictionary<string, Bot> all = new Dictionary<string, Bot>(StringComparer.OrdinalIgnoreCase); static volatile bool scanning; static DateTime scanned; public static volatile int Version; static string home;
    public static void Init(string dir) { home = dir; }
    [DllImport("kernel32.dll")] static extern bool AttachConsole(int pid); [DllImport("kernel32.dll")] static extern bool FreeConsole(); [DllImport("kernel32.dll")] static extern bool SetConsoleCtrlHandler(IntPtr h, bool add); [DllImport("kernel32.dll")] static extern bool GenerateConsoleCtrlEvent(uint e, uint group);

    // null when the shortcut is not a bot
    public static Bot For(string shortcut) {
        string n = Path.GetFileNameWithoutExtension(shortcut); Bot b; lock (all) if (all.TryGetValue(shortcut, out b)) return b; b = null;
        try { string dir = Running.Project(shortcut); if (dir != "" && Directory.Exists(dir)) b = Detect(n, dir, string.Equals(Path.GetFileName(Path.GetDirectoryName(shortcut)), "Bots", StringComparison.OrdinalIgnoreCase)); } catch (Exception e) { Program.Log(e); }
        lock (all) all[shortcut] = b; return b;
    }
    static Bot Detect(string name, string dir, bool guess) {   // only guess inside the Bots folder, so ordinary projects never get a run button
        // bots.txt can say it exactly: Name | folder | script.py or -m package | online
        string cfg = Path.Combine(home, "bots.txt"); if (File.Exists(cfg)) foreach (string l in File.ReadAllLines(cfg)) { string[] p = l.Split('|'); if (p.Length < 3 || !string.Equals(p[0].Trim(), name, StringComparison.OrdinalIgnoreCase)) continue; Bot k = new Bot(); k.Name = name; k.Dir = p[1].Trim(); k.Run = p[2].Trim(); k.Online = p.Length > 3 && p[3].Trim() == "online"; return Directory.Exists(k.Dir) ? k : null; }
        if (!guess) return null;
        List<string> look = new List<string>(); look.Add(dir); foreach (string d in Directory.GetDirectories(dir)) { string q = Path.GetFileName(d); if (!q.StartsWith(".") && q != "node_modules") look.Add(d); }
        foreach (string d in look) foreach (string f in new string[] { "bot.py", "main.py" }) { string p = Path.Combine(d, f); if (File.Exists(p) && File.ReadAllText(p).Contains("discord")) { Bot k = new Bot(); k.Name = name; k.Dir = d; k.Run = f; return k; } }
        return null;
    }
    static string Python(Bot b) { string v = Path.Combine(b.Dir, ".venv\\Scripts\\python.exe"); return File.Exists(v) ? v : "python.exe"; }
    public static string LogFile(Bot b) { string s = b.Name; foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_'); return Path.Combine(home, "bot-logs\\" + s + ".log"); }

    static bool Match(Bot b, string cmd) { cmd = cmd.ToLowerInvariant(); string d = b.Dir.ToLowerInvariant().TrimEnd('\\') + "\\"; return cmd.Contains(d) && (b.Run.StartsWith("-m") ? cmd.Contains(b.Run.ToLowerInvariant()) : cmd.Contains(b.Run.ToLowerInvariant())); }
    public static void Scan(bool now) {   // which bots are running, including ones started earlier
        if (scanning || (!now && (DateTime.UtcNow - scanned).TotalSeconds < 2)) return; scanning = true;
        ThreadPool.QueueUserWorkItem(delegate {
            try {
                List<KeyValuePair<int, string>> r = new List<KeyValuePair<int, string>>();
                using (ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name='python.exe' OR Name='pythonw.exe'")) foreach (ManagementObject o in s.Get()) using (o) { string c = o["CommandLine"] as string; if (c != null) r.Add(new KeyValuePair<int, string>(Convert.ToInt32(o["ProcessId"]), c)); }
                List<Bot> bs; lock (all) bs = new List<Bot>(all.Values);
                foreach (Bot b in bs) { if (b == null || b.Busy || (b.On && (DateTime.UtcNow - b.Started).TotalSeconds < 4)) continue; int pid = 0; foreach (KeyValuePair<int, string> p in r) if (Match(b, p.Value)) { pid = p.Key; break; } if (b.On != (pid != 0)) { b.On = pid != 0; Version++; } b.Pid = pid; if (pid != 0) b.Failed = false; }
            } catch (Exception e) { Program.Log(e); }
            scanned = DateTime.UtcNow; scanning = false;
        });
    }
    public static bool AnyOn(string folder) { lock (all) foreach (KeyValuePair<string, Bot> p in all) if (p.Value != null && p.Value.On && p.Key.StartsWith(folder + "\\", StringComparison.OrdinalIgnoreCase)) return true; return false; }
    public static void Warm(string desktop) { ThreadPool.QueueUserWorkItem(delegate { try { foreach (string d in Directory.GetDirectories(desktop)) foreach (string f in Directory.GetFiles(d, "*.lnk")) For(f); Scan(true); } catch (Exception e) { Program.Log(e); } }); }
    public static void Start(Bot b) {
        if (b.On || b.Busy) return; b.Busy = true; b.Failed = false; Version++;
        ThreadPool.QueueUserWorkItem(delegate {
            try {
                string log = LogFile(b); Directory.CreateDirectory(Path.GetDirectoryName(log)); if (File.Exists(log) && new FileInfo(log).Length > 2000000) File.Delete(log);
                string run = "\"" + Python(b) + "\" -u " + (b.Run.StartsWith("-m") ? b.Run : "\"" + Path.Combine(b.Dir, b.Run) + "\""); File.AppendAllText(log, "==== started " + DateTime.Now + "\r\n");
                ProcessStartInfo i = new ProcessStartInfo("cmd.exe", "/d /c \"" + run + " >> \"" + log + "\" 2>&1\""); i.WorkingDirectory = b.Dir; i.UseShellExecute = false; i.CreateNoWindow = true; i.EnvironmentVariables["PYTHONUTF8"] = "1"; i.EnvironmentVariables["WAVEDESK_BOT"] = b.Dir;   // through cmd, so the bot keeps running if WaveDesk closes
                Process p = new Process(); p.StartInfo = i; p.EnableRaisingEvents = true;
                p.Exited += delegate { int code = 0; try { code = p.ExitCode; File.AppendAllText(log, "==== stopped " + DateTime.Now + ", code " + code + "\r\n"); } catch { }
                    bool asked = b.Busy; b.On = false; b.Pid = 0; if (!asked) { b.Failed = true; lock (Sorter.News) Sorter.News.Enqueue("!" + b.Name + " stopped by itself. Right-click it in the Bots folder to see its log."); } Version++; p.Dispose(); };
                p.Start(); b.Pid = p.Id; b.Started = DateTime.UtcNow; b.On = true;
            } catch (Exception e) { b.Failed = true; Program.Log(e); lock (Sorter.News) Sorter.News.Enqueue("!" + b.Name + " couldn't start: " + e.Message); }
            b.Busy = false; Version++;
        });
    }
    public static void Stop(Bot b) {   // Ctrl+C first, so the bot can save and sign out; closed for good if it ignores that
        if (!b.On || b.Busy) return; b.Busy = true; Version++; int pid = b.Pid;
        ThreadPool.QueueUserWorkItem(delegate {
            try {
                Process p = null; try { p = Process.GetProcessById(pid); } catch { }
                if (p != null) {
                    if (AttachConsole(pid)) { SetConsoleCtrlHandler(IntPtr.Zero, true); GenerateConsoleCtrlEvent(0, 0); p.WaitForExit(6000); FreeConsole(); Thread.Sleep(100); SetConsoleCtrlHandler(IntPtr.Zero, false); }
                    if (!p.HasExited) { ProcessStartInfo k = new ProcessStartInfo("taskkill.exe", "/pid " + pid + " /t /f"); k.UseShellExecute = false; k.CreateNoWindow = true; using (Process x = Process.Start(k)) x.WaitForExit(5000); }
                }
                Thread.Sleep(300);
            } catch (Exception e) { Program.Log(e); }
            b.On = false; b.Pid = 0; b.Failed = false; b.Busy = false; Version++; Scan(true);
        });
    }
}
