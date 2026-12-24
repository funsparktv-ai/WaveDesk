// Plays a looping video or a music track with the media engine built into Windows. Videos are decoded by the graphics chip when it can.
using System;
using System.Drawing;
using System.Runtime.InteropServices;

[ComImport, Guid("fee7c112-e776-42b5-9bbf-0048524e2bd5"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMediaNotify { [PreserveSig] int EventNotify(uint what, IntPtr a, uint b); }

static class Mf {
    [DllImport("mfplat.dll")] static extern int MFStartup(int version, int flags); [DllImport("mfplat.dll")] public static extern int MFCreateAttributes(out IntPtr a, int n); [DllImport("mfplat.dll")] public static extern int MFCreateDXGIDeviceManager(out uint token, out IntPtr m);
    [DllImport("mfplat.dll")] public static extern int MFCreateMediaType(out IntPtr t); [DllImport("mfplat.dll")] public static extern int MFCreateSample(out IntPtr s); [DllImport("mfplat.dll")] public static extern int MFCreateMemoryBuffer(int n, out IntPtr b);
    [DllImport("mfreadwrite.dll", CharSet = CharSet.Unicode)] public static extern int MFCreateSinkWriterFromURL(string url, IntPtr stream, IntPtr attr, out IntPtr w);
    [DllImport("ole32.dll")] public static extern int CoCreateInstance(ref Guid c, IntPtr outer, int ctx, ref Guid iid, out IntPtr o);
    public delegate int FUnk(IntPtr t, ref Guid k, IntPtr v); public delegate int FU32(IntPtr t, ref Guid k, uint v); public delegate int FU64(IntPtr t, ref Guid k, ulong v); public delegate int FGuid(IntPtr t, ref Guid k, ref Guid v);
    static bool up; public static void Start() { if (up) return; Ok(MFStartup(0x20070, 0), "media start"); up = true; }
    public static void Ok(int hr, string what) { if (hr < 0) throw new Exception(what + " failed: 0x" + hr.ToString("X8")); }
    public static void Set(IntPtr a, string key, uint v) { Guid k = new Guid(key); Ok(Gpu.V<FU32>(a, 21)(a, ref k, v), "media setting"); }
    public static void Set(IntPtr a, string key, ulong v) { Guid k = new Guid(key); Ok(Gpu.V<FU64>(a, 22)(a, ref k, v), "media setting"); }
    public static void Set(IntPtr a, string key, Guid v) { Guid k = new Guid(key); Ok(Gpu.V<FGuid>(a, 24)(a, ref k, ref v), "media setting"); }
    public static void SetUnknown(IntPtr a, string key, IntPtr v) { Guid k = new Guid(key); Ok(Gpu.V<FUnk>(a, 27)(a, ref k, v), "media setting"); }
}

class Player : IDisposable {
    delegate int FCreate(IntPtr t, uint flags, IntPtr attr, out IntPtr e); delegate int FSource(IntPtr t, [MarshalAs(UnmanagedType.BStr)] string url); delegate int FInt(IntPtr t, int v); delegate int FNone(IntPtr t); delegate int FVol(IntPtr t, double v); delegate double FTime(IntPtr t);
    delegate int FTick(IntPtr t, out long pts); delegate int FSize(IntPtr t, out uint w, out uint h); delegate int FCopy(IntPtr t, IntPtr tex, IntPtr src, ref N.RC dst, IntPtr border); delegate int FReset(IntPtr t, IntPtr dev, uint token); delegate int FProtect(IntPtr t, int on);
    [ComVisible(true), ClassInterface(ClassInterfaceType.None)] class Notify : IMediaNotify { public volatile bool Ready, Failed; public volatile uint Code; public int EventNotify(uint what, IntPtr a, uint b) { if (what == 14 || what == 11) Ready = true; if (what == 5) { Code = b; Failed = true; } return 0; } }

    readonly Notify note = new Notify(); IntPtr eng, mgr; readonly FTick tick; readonly FCopy copy; readonly FSize size; bool playing; public readonly bool Video; public Size Native;
    public bool Ready { get { return note.Ready; } } public bool Failed { get { return note.Failed; } } public string Why { get { return "0x" + note.Code.ToString("X8"); } }

    public Player(string file, IntPtr device) {   // device: the graphics device for video, or none for music
        Mf.Start(); Video = device != IntPtr.Zero; IntPtr at, fac, cb = Marshal.GetComInterfaceForObject(note, typeof(IMediaNotify)); Mf.Ok(Mf.MFCreateAttributes(out at, 4), "attributes"); Mf.SetUnknown(at, "c60381b8-83a4-41f8-a3d0-de05076849a9", cb); Marshal.Release(cb);
        if (Video) {
            Guid mt = new Guid("9B7E4E00-342C-4106-A19F-4F2704F689F0"); IntPtr p; if (Marshal.QueryInterface(device, ref mt, out p) == 0) { Gpu.V<FProtect>(p, 5)(p, 1); Marshal.Release(p); }     // the decoder works on its own thread
            uint token; Mf.Ok(Mf.MFCreateDXGIDeviceManager(out token, out mgr), "video device"); Mf.Ok(Gpu.V<FReset>(mgr, 7)(mgr, device, token), "video device"); Mf.SetUnknown(at, "065702da-1094-486d-8617-ee7cc4ee4648", mgr); Mf.Set(at, "5066893c-8cf9-42bc-8b8a-472212e52726", 87u);
        }
        Guid c = new Guid("B44392DA-499B-446b-A4CB-005FEAD0E6D5"), i = new Guid("4D645ACE-26AA-4688-9BE1-DF3516990B93"); Mf.Ok(Mf.CoCreateInstance(ref c, IntPtr.Zero, 1, ref i, out fac), "media engine");
        int hr = Gpu.V<FCreate>(fac, 3)(fac, Video ? 0u : 1u, at, out eng); Marshal.Release(fac); Marshal.Release(at); Mf.Ok(hr, "media engine");
        tick = Gpu.V<FTick>(eng, 44); copy = Gpu.V<FCopy>(eng, 43); size = Gpu.V<FSize>(eng, 40); Gpu.V<FInt>(eng, 31)(eng, 1); Volume(0); if (Video) Mute(true); Mf.Ok(Gpu.V<FSource>(eng, 6)(eng, file), "open media");
    }
    public void Play(bool on) { if (eng == IntPtr.Zero || playing == on) return; playing = on; Gpu.V<FNone>(eng, on ? 32 : 33)(eng); }
    public void Volume(double v) { if (eng != IntPtr.Zero) Gpu.V<FVol>(eng, 37)(eng, Math.Max(0, Math.Min(1, v))); }
    public void Mute(bool m) { if (eng != IntPtr.Zero) Gpu.V<FInt>(eng, 35)(eng, m ? 1 : 0); }
    public double Time { get { return eng == IntPtr.Zero ? 0 : Gpu.V<FTime>(eng, 16)(eng); } }
    public bool HasAudio { get { return eng != IntPtr.Zero && Gpu.V<FNone>(eng, 39)(eng) != 0; } }
    public bool Frame(Gpu g) {   // copies the newest video frame, if there is one
        long pts; if (eng == IntPtr.Zero || !Ready || tick(eng, out pts) != 0) return false;
        if (Native.Width == 0) { uint w, h; if (size(eng, out w, out h) < 0 || w == 0) return false; Native = new Size((int)w, (int)h); }
        g.NewPhoto(Native.Width, Native.Height, true); N.RC r; r.L = r.T = 0; r.R = Native.Width; r.B = Native.Height; return copy(eng, g.Photo, IntPtr.Zero, ref r, IntPtr.Zero) >= 0;
    }
    public void Dispose() { if (eng != IntPtr.Zero) { Gpu.V<FNone>(eng, 42)(eng); Marshal.Release(eng); eng = IntPtr.Zero; } if (mgr != IntPtr.Zero) { Marshal.Release(mgr); mgr = IntPtr.Zero; } }
}

// The music that goes with the background. Quiet by default, and it makes way for games, calls to other players, and a locked PC.
static class Music {
    static string dir, now = ""; static Player own, video; static double level; static readonly System.Windows.Forms.Timer fade = new System.Windows.Forms.Timer(); static bool hush; public static string Status = "";
    public static void Init(string d) { dir = d; fade.Interval = 50; fade.Tick += delegate { Step(); }; }
    static string Key { get { return "music." + Back.Id; } }
    public static bool On { get { return Cfg.On(Key, false); } set { Cfg.Set(Key, value); held = false; Sync(); } }
    static bool held; public static bool Held { get { return held; } set { held = value; fade.Start(); } }      // paused from the music widget
    public static string Title { get { string c = Custom; return c != "" ? System.IO.Path.GetFileNameWithoutExtension(c) : FromVideo ? "Your video" : Back.Find(Back.Now.Track).Name; } }
    public static float Loud { get { return Cfg.Num("music.volume", 0.4f); } set { Cfg.Set("music.volume", (float)Math.Round(value, 2)); fade.Start(); } }
    public static string Custom { get { return Cfg.Get("music.file." + Back.Id, ""); } set { Cfg.Set("music.file." + Back.Id, value); Sync(); } }
    static string Track { get { string c = Custom; if (c != "" && System.IO.File.Exists(c)) return c; string t = Back.Now.Track; return t == "" ? "" : System.IO.Path.Combine(dir, "music\\" + t + ".m4a"); } }
    public static bool FromVideo { get { return video != null && Custom == "" && video.Ready && video.HasAudio; } }
    public static void Attach(Player v) { video = v; Sync(); }     // the background video, which may bring its own sound
    public static void Sync() {
        string want = On && !FromVideo ? Track : ""; if (want != now) { if (own != null) { own.Dispose(); own = null; } now = want; level = 0; Status = ""; if (want != "") try { own = new Player(want, IntPtr.Zero); } catch (Exception e) { Program.Log(e); Status = "This music couldn't be played"; } }
        fade.Start();
    }
    public static void Quiet(bool q) { if (own != null && own.Failed && Status == "") { Status = "This music couldn't be played"; Program.Log(new Exception("music " + own.Why)); } if (q != hush) { hush = q; fade.Start(); } }
    public static bool VideoTalks { get { return On && FromVideo && !hush && !held; } }
    static void Step() {
        double goal = On && !hush && !held ? Loud * Loud : 0; double d = goal - level; level = Math.Abs(d) < 0.012 ? goal : level + Math.Sign(d) * Math.Max(0.010, Math.Abs(d) * 0.10);
        if (own != null) { if (level > 0) own.Play(true); own.Volume(level); if (level == 0) own.Play(false); } if (video != null) { bool talk = On && FromVideo && level > 0; video.Mute(!talk); if (talk) video.Volume(level); } if (level == goal) fade.Stop();
    }
    public static double Time { get { return own == null ? -1 : own.Time; } } public static double Level { get { return level; } }
}
