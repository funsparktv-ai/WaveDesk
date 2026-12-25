// The numbers of this PC: processor, graphics cards, memory, battery and disks. They stay on this PC.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

static class Sys {
    [StructLayout(LayoutKind.Sequential)] struct MEM { public int Len, Load; public ulong a, b, c, d, e, f, g; } [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MEM m); [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long i, out long k, out long u); [DllImport("kernel32.dll")] static extern bool GetNumaHighestNodeNumber(out uint n);
    static long li, lk, lu; static DateTime at = DateTime.MinValue; public static float Cpu, Mem, Bat; public static bool Plugged, HasBattery = true; public static int Version;
    // A number has a key: cpu, cpu:1, gpu (the busiest card), gpu:name, mem, bat, disk, disk:D. -1 means there is none.
    static readonly Dictionary<string, float> seen = new Dictionary<string, float>(); static readonly Dictionary<string, float[]> past = new Dictionary<string, float[]>();
    public static float Get(string key) {
        string[] k = key.Split(new char[] { ':' }, 2); string which = k.Length > 1 ? k[1] : ""; switch (k[0]) {
            case "cpu": int n; if (which == "" || !int.TryParse(which, out n)) return Cpu; lock (nodes) { wantNodes = DateTime.UtcNow; float v; return nodes.TryGetValue(n, out v) ? v : 0; }
            case "gpu": wantCards = DateTime.UtcNow; lock (Cards) { float top = Cards.Count == 0 ? -1 : 0; foreach (Card c in Cards) { if (which == c.Name) return c.Load; top = Math.Max(top, c.Load); } return top; }      // a card that is gone counts as "the busiest"
            case "mem": return Mem; case "bat": return HasBattery ? Bat : -1;
            default: float d; lock (drives) return drives.TryGetValue(which == "" ? "C" : which, out d) ? d : -1; }
    }
    // What the rings show, on its way to the real value
    public static float Seen(string key) { float v; return seen.TryGetValue(key, out v) ? v : 0; }
    public static void Follow(string key) { float to = Math.Max(0, Get(key)), v = Seen(key), d = to - v; if (Math.Abs(d) < 0.004f || !Motion.On) v = to; else { v += d * 0.16f; Faces.Moving = true; } seen[key] = v; }
    public static float[] Past(string key) { float[] p; if (!past.TryGetValue(key, out p)) past[key] = p = new float[40]; return p; }
    public static void Read() {
        if ((DateTime.UtcNow - at).TotalMilliseconds < 1900) return; at = DateTime.UtcNow; long i, k, u; GetSystemTimes(out i, out k, out u); long all = k - lk + u - lu; if (lk != 0 && all > 0) Cpu = Math.Max(0, Math.Min(1, 1 - (i - li) / (float)all)); li = i; lk = k; lu = u;
        MEM m = new MEM(); m.Len = 64; GlobalMemoryStatusEx(ref m); Mem = m.Load / 100f; PowerStatus p = SystemInformation.PowerStatus; HasBattery = (p.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery) == 0 && p.BatteryLifePercent <= 1; Bat = Math.Min(1, p.BatteryLifePercent); Plugged = p.PowerLineStatus == PowerLineStatus.Online;
        foreach (KeyValuePair<string, float[]> h in past) { Array.Copy(h.Value, 1, h.Value, 0, h.Value.Length - 1); h.Value[h.Value.Length - 1] = Math.Max(0, Get(h.Key)); }
        if (busy) return; busy = true; ThreadPool.QueueUserWorkItem(delegate { try { Slow(); } catch (Exception e) { if (!told) { told = true; Program.Log(e); } } busy = false; });
    }
    static volatile bool busy; static bool told;

    // ---- the slower ones, on another thread and only while something shows them
    public class Card { public string Name, Id; public float Load; } public static readonly List<Card> Cards = new List<Card>(); static readonly Dictionary<int, float> nodes = new Dictionary<int, float>(); static readonly Dictionary<string, float> drives = new Dictionary<string, float>(); static DateTime wantCards, wantNodes, disksAt; static bool listed;
    public static int Processors { get { uint n; return GetNumaHighestNodeNumber(out n) ? (int)n + 1 : 1; } }
    public static List<string> Drives { get { lock (drives) { List<string> l = new List<string>(drives.Keys); l.Sort(); return l; } } }
    public static List<string> CardNames { get { wantCards = DateTime.UtcNow; lock (Cards) { List<string> l = new List<string>(); foreach (Card c in Cards) l.Add(c.Name); return l; } } }
    static void Slow() {
        DateTime n = DateTime.UtcNow; if ((n - disksAt).TotalSeconds > 20) { disksAt = n; Dictionary<string, float> f = new Dictionary<string, float>(); foreach (DriveInfo d in DriveInfo.GetDrives()) try { if (d.DriveType == DriveType.Fixed && d.IsReady && d.TotalSize > 0) f[d.Name.Substring(0, 1).ToUpperInvariant()] = 1 - d.AvailableFreeSpace / (float)d.TotalSize; } catch (IOException) { } catch (UnauthorizedAccessException) { } lock (drives) { bool more = f.Count != drives.Count; drives.Clear(); foreach (KeyValuePair<string, float> x in f) drives[x.Key] = x.Value; if (more) Version++; } }
        bool cards = (n - wantCards).TotalSeconds < 15, each = (n - wantNodes).TotalSeconds < 15; if (cards && !listed) { listed = true; List(); }
        if (!cards && !each) { if (query != IntPtr.Zero) { PdhCloseQuery(query); query = gpus = cpus = IntPtr.Zero; } return; }
        if (query == IntPtr.Zero) { if (PdhOpenQuery(null, IntPtr.Zero, out query) != 0) { query = IntPtr.Zero; return; } PdhAddEnglishCounter(query, "\\GPU Engine(*)\\Utilization Percentage", IntPtr.Zero, out gpus); PdhAddEnglishCounter(query, "\\Processor Information(*)\\% Processor Time", IntPtr.Zero, out cpus); PdhCollectQueryData(query); return; }
        PdhCollectQueryData(query); if (cards) {      // a card is as busy as its busiest part, added up over all programs, like in Task Manager
            Dictionary<string, double> part = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase); foreach (KeyValuePair<string, double> v in Values(gpus)) { int a = v.Key.IndexOf("luid_"), b = v.Key.IndexOf("_engtype"); if (a < 0) continue; string k = v.Key.Substring(a + 5, (b < 0 ? v.Key.Length : b) - a - 5); double o; part.TryGetValue(k, out o); part[k] = o + v.Value; }
            lock (Cards) foreach (Card c in Cards) { double top = 0; foreach (KeyValuePair<string, double> x in part) if (x.Key.StartsWith(c.Id, StringComparison.OrdinalIgnoreCase)) top = Math.Max(top, x.Value); c.Load = (float)Math.Min(1, top / 100); } }
        if (each) { Dictionary<int, float> f = new Dictionary<int, float>(); foreach (KeyValuePair<string, double> v in Values(cpus)) { int c = v.Key.IndexOf(",_Total"), id; if (c > 0 && int.TryParse(v.Key.Substring(0, c), out id)) f[id] = (float)Math.Max(0, Math.Min(1, v.Value / 100)); } lock (nodes) { nodes.Clear(); foreach (KeyValuePair<int, float> x in f) nodes[x.Key] = x.Value; } }
    }
    static IntPtr query, gpus, cpus; [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern int PdhOpenQuery(string from, IntPtr user, out IntPtr q); [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern int PdhAddEnglishCounter(IntPtr q, string path, IntPtr user, out IntPtr c); [DllImport("pdh.dll")] static extern int PdhCollectQueryData(IntPtr q); [DllImport("pdh.dll")] static extern int PdhCloseQuery(IntPtr q); [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern int PdhGetFormattedCounterArray(IntPtr c, uint f, ref int size, out int n, IntPtr items);
    static List<KeyValuePair<string, double>> Values(IntPtr c) {
        List<KeyValuePair<string, double>> r = new List<KeyValuePair<string, double>>(); if (c == IntPtr.Zero) return r; int size = 0, n; PdhGetFormattedCounterArray(c, 0x200, ref size, out n, IntPtr.Zero); if (size <= 0) return r; IntPtr m = Marshal.AllocHGlobal(size);
        try { if (PdhGetFormattedCounterArray(c, 0x200, ref size, out n, m) == 0) for (int i = 0; i < n; i++) { IntPtr e = (IntPtr)(m.ToInt64() + i * 24); if (Marshal.ReadInt32(e, 8) > 1) continue; r.Add(new KeyValuePair<string, double>(Marshal.PtrToStringUni(Marshal.ReadIntPtr(e)), BitConverter.Int64BitsToDouble(Marshal.ReadInt64(e, 16)))); } } finally { Marshal.FreeHGlobal(m); } return r;
    }

    // ---- the names of the graphics cards
    [DllImport("dxgi.dll")] static extern int CreateDXGIFactory1(ref Guid id, out IntPtr f); delegate int FEnum(IntPtr t, uint i, out IntPtr a); delegate int FDesc(IntPtr t, IntPtr d);
    static void List() {
        Guid id = new Guid("770aae78-f26f-4dba-a829-253c83d1b387"); IntPtr f, a, m = Marshal.AllocHGlobal(512); if (CreateDXGIFactory1(ref id, out f) < 0) { Marshal.FreeHGlobal(m); return; } List<Card> l = new List<Card>();
        try { for (uint i = 0; i < 16 && Gpu.V<FEnum>(f, 12)(f, i, out a) >= 0; i++) { if (Gpu.V<FDesc>(a, 8)(a, m) >= 0 && !(Marshal.ReadInt32(m, 256) == 0x1414 && Marshal.ReadInt32(m, 260) == 0x8c)) {
                Card c = new Card(); c.Name = Marshal.PtrToStringUni(m).Trim(); c.Id = "0x" + Marshal.ReadInt32(m, 300).ToString("X8") + "_0x" + Marshal.ReadInt32(m, 296).ToString("X8"); if (!l.Exists(delegate(Card q) { return q.Id == c.Id; })) l.Add(c); } Marshal.Release(a); } } finally { Marshal.Release(f); Marshal.FreeHGlobal(m); }
        foreach (Card c in l.ToArray()) { List<Card> same = l.FindAll(delegate(Card q) { return q.Name == c.Name; }); if (same.Count > 1) for (int i = 0; i < same.Count; i++) same[i].Name += " #" + (i + 1); }      // two of the same
        lock (Cards) { Cards.Clear(); Cards.AddRange(l); } Version++;
    }
    public static string Short(string n) {      // "NVIDIA GeForce GTX 960M" is "GTX 960M" under a small ring
        foreach (string x in new string[] { "(R)", "(TM)", "(C)", "NVIDIA", "GeForce", "Intel", "AMD", "Radeon", "Graphics", "Laptop GPU", "Series" }) { string t = System.Text.RegularExpressions.Regex.Replace(n, System.Text.RegularExpressions.Regex.Escape(x), " ", System.Text.RegularExpressions.RegexOptions.IgnoreCase); t = System.Text.RegularExpressions.Regex.Replace(t, " +", " ").Trim(); if (t != "") n = t; } return n;
    }
}

// What one System widget shows. Everything is a choice you can make in its options.
static class Parts {
    public static readonly string[] All = { "cpu", "gpu", "mem", "bat", "disk" }, Names = { "Processor", "Graphics", "Memory", "Battery", "Disk" };
    public static int Most(Widget w) { return w.Size == "S" ? 2 : 5; }
    public static List<string> Of(Widget w) {
        string s = w.Opt("show", ""); if (s == "") s = w.Size == "S" ? (Sys.HasBattery ? "bat,mem" : "cpu,mem") : Sys.HasBattery ? "cpu,mem,bat,disk" : "cpu,gpu,mem,disk";
        List<string> r = new List<string>(); foreach (string p in s.Split(',')) if (Array.IndexOf(All, p) >= 0 && !r.Contains(p)) r.Add(p); if (r.Count == 0) r.Add("cpu"); while (r.Count > Most(w)) r.RemoveAt(r.Count - 1); return r;
    }
    public static void Toggle(Widget w, string p) {
        List<string> r = Of(w); if (r.Contains(p)) { if (r.Count > 1) r.Remove(p); } else { if (r.Count >= Most(w)) r.RemoveAt(0); r.Add(p); } if (w.Size != "S") r.Sort(delegate(string a, string b) { return Array.IndexOf(All, a) - Array.IndexOf(All, b); }); w.O["show"] = string.Join(",", r.ToArray());
    }
    public static string Key(Widget w, string p) { string v = p == "cpu" || p == "gpu" || p == "disk" ? w.Opt(p, "") : ""; return v == "" ? p : p + ":" + v; }
    public static string Name(Widget w, string p) { string v = w.Opt(p, ""); int n; if (p == "gpu" && v != "") return Sys.Short(v); if (p == "cpu" && int.TryParse(v, out n)) return "Processor " + (n + 1); if (p == "disk" && v != "") return "Disk " + v; return Names[Array.IndexOf(All, p)]; }
}
