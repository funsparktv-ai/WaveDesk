// The backgrounds: moving scenes, your Windows wallpaper, a picture, a video, or plain colours.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Windows.Foundation;
using Windows.Media.MediaProperties;
using Windows.Media.Transcoding;
using Windows.Storage;
using Windows.Storage.FileProperties;

static class Back {
    public class Kind { public string Id, Name, Scene, Track, Glyph; public bool Moves; }
    static Kind K(string id, string name, string scene, string track, bool moves, string glyph) { Kind k = new Kind(); k.Id = id; k.Name = name; k.Scene = scene; k.Track = track; k.Moves = moves; k.Glyph = glyph; return k; }
    public static readonly Kind[] All = { K("waves", "Waves", "waves", "waves", true, ""), K("anime", "Anime", "anime", "anime", true, ""), K("gaming", "Gaming", "gaming", "gaming", true, ""), K("chill", "Chill", "chill", "chill", true, ""), K("lofi", "Lofi", "lofi", "lofi", true, ""),
        K("video", "Your video", "picture", "chill", true, "\uE714"), K("wallpaper", "My Windows wallpaper", "picture", "waves", false, "\uE7F4"), K("picture", "A picture", "picture", "waves", false, "\uEB9F"), K("plain", "Plain colours", "plain", "waves", false, "") };
    public static Kind Find(string id) { foreach (Kind k in All) if (k.Id == id) return k; return All[0]; }
    // A new install starts on the wallpaper that is already there, until something else is picked
    public static string Id { get { return Find(Cfg.Get("bg", Cfg.On("welcomed", false) ? "waves" : "wallpaper")).Id; } } public static Kind Now { get { return Find(Id); } }
    public static readonly string[] Plains = { "", "2f5d9e", "2f7f86", "3f7a57", "7a7f3a", "a8643a", "a34a52", "8d4a7c", "5b4c9a", "4a4d55" };      // "" follows the time of day
    public static string Plain { get { return Cfg.Get("bg.plain", ""); } } public static Color Hex(string h) { int v = Convert.ToInt32(h, 16); return Color.FromArgb(255, v >> 16 & 255, v >> 8 & 255, v & 255); }
    public static bool Set { get { string f = Id == "picture" ? Cfg.Get("bg.picture", "") : Id == "video" ? Cfg.Get("bg.video", "") : "-"; return f == "-" || File.Exists(f); } }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SystemParametersInfo(uint a, uint n, StringBuilder s, uint f); [DllImport("user32.dll")] static extern uint GetSysColor(int i);
    public static string Wallpaper() {   // the picture Windows is showing right now
        string t = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Microsoft\\Windows\\Themes\\TranscodedWallpaper"); StringBuilder s = new StringBuilder(600); SystemParametersInfo(0x73, 600, s, 0); if (s.Length == 0) return ""; return File.Exists(t) ? t : File.Exists(s.ToString()) ? s.ToString() : "";
    }
    public static string Stamp(string f) { return f == "" ? "colour " + GetSysColor(1) : f + File.GetLastWriteTimeUtc(f).Ticks; }
    public static Bitmap Load(string f, int w, int h) {   // sized to cover the screen, so a huge photo takes no more memory than a small one
        Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppArgb); using (Graphics g = Graphics.FromImage(b)) {
            if (f == "") { uint c = GetSysColor(1); g.Clear(Color.FromArgb(255, (int)(c & 255), (int)(c >> 8 & 255), (int)(c >> 16 & 255))); return b; }
            using (MemoryStream m = new MemoryStream(File.ReadAllBytes(f))) using (Image i = Image.FromStream(m)) {
                if (Array.IndexOf(i.PropertyIdList, 0x112) >= 0) { int o = i.GetPropertyItem(0x112).Value[0]; if (o == 3) i.RotateFlip(RotateFlipType.Rotate180FlipNone); else if (o == 6) i.RotateFlip(RotateFlipType.Rotate90FlipNone); else if (o == 8) i.RotateFlip(RotateFlipType.Rotate270FlipNone); }
                float z = Math.Max(w / (float)i.Width, h / (float)i.Height), sw = w / z, sh = h / z; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.Clear(Color.Black); g.DrawImage(i, new RectangleF(0, 0, w, h), new RectangleF((i.Width - sw) / 2, (i.Height - sh) / 2, sw, sh), GraphicsUnit.Pixel); }
        } return b;
    }

    // ---- your own video: made smaller once, so it stays light every time it plays
    public const int MaxSeconds = 120; public static volatile bool Busy; public static volatile int Done; public static string Status = ""; public static int Version;
    public static string Folder { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "videos"); } }
    static T Wait<T>(IAsyncOperation<T> o) { while (o.Status == AsyncStatus.Started) Thread.Sleep(10); return o.GetResults(); }
    static string Mb(long n) { return n >= 10485760 ? (n / 1048576.0).ToString("0") + " MB" : (n / 1048576.0).ToString("0.0") + " MB"; }
    public static void Import(string src, int sw, int sh, Action<string> then) {
        if (Busy) return; Busy = true; Done = 0; Status = "Getting your video ready"; Version++;
        Thread t = new Thread(delegate() {
            string made = null; try { made = Helper(src, sw, sh); Status = "Ready. " + Mb(new FileInfo(src).Length) + " made into " + Mb(new FileInfo(made).Length); } catch (Exception e) { Program.Log(e); Status = e is NotSupportedException ? e.Message : "Windows couldn't read this video. Try an MP4."; made = null; }
            Busy = false; Version++; then(made);
        }); t.IsBackground = true; t.SetApartmentState(ApartmentState.MTA); t.Start();
    }
    // The work happens in a second WaveDesk that closes afterwards, so its memory is given back and a broken file can't take the desktop down
    static string Helper(string src, int sw, int sh) {
        ProcessStartInfo i = new ProcessStartInfo(System.Windows.Forms.Application.ExecutablePath, "--import \"" + src + "\" " + sw + " " + sh); i.UseShellExecute = false; i.CreateNoWindow = true; i.RedirectStandardOutput = true; i.StandardOutputEncoding = Encoding.UTF8; string made = null, why = null, l;
        using (Process p = Process.Start(i)) { try { p.PriorityClass = ProcessPriorityClass.BelowNormal; } catch { } while ((l = p.StandardOutput.ReadLine()) != null) { if (l.StartsWith("%")) { int d; if (int.TryParse(l.Substring(1), out d)) { Done = d; Version++; } } else if (l.StartsWith("+")) made = l.Substring(1); else if (l.StartsWith("-")) why = l.Substring(1); } p.WaitForExit(); }
        if (made != null && File.Exists(made)) return made; throw new NotSupportedException(why ?? "Windows couldn't read this video. Try an MP4.");
    }
    public static void Work(string src, int sw, int sh) {      // --import
        StreamWriter o = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)); o.AutoFlush = true; bool end = false; Thread t = new Thread(delegate() { int was = -1; while (!end) { if (Done != was) { was = Done; lock (o) o.WriteLine("%" + was); } Thread.Sleep(150); } }); t.IsBackground = true; t.Start();
        string r; try { r = "+" + Shrink(src, sw, sh); } catch (NotSupportedException e) { r = "-" + e.Message; } catch (Exception e) { Program.Log(e); r = "-Windows couldn't read this video. Try an MP4."; } end = true; lock (o) o.WriteLine(r);
    }
    static string Shrink(string src, int sw, int sh) {
        Directory.CreateDirectory(Folder); string name = "background-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".mp4", to = Path.Combine(Folder, name);
        try { if (Path.GetExtension(src).ToLowerInvariant() == ".gif") { Gif(src, to, sw, sh); return to; }
            StorageFile f = Wait(StorageFile.GetFileFromPathAsync(src)), o = Wait(Wait(StorageFolder.GetFolderFromPathAsync(Folder)).CreateFileAsync(name, CreationCollisionOption.ReplaceExisting)); VideoProperties v = Wait(f.Properties.GetVideoPropertiesAsync()); bool side = v.Orientation == VideoOrientation.Rotate90 || v.Orientation == VideoOrientation.Rotate270; int w = (int)(side ? v.Height : v.Width), h = (int)(side ? v.Width : v.Height);
            if (w == 0) try { MediaEncodingProfile q = Wait(MediaEncodingProfile.CreateFromFileAsync(f)); if (q.Video != null) { w = (int)q.Video.Width; h = (int)q.Video.Height; } } catch { }     // MKV and WebM only tell when they are opened
            if (w == 0) throw new NotSupportedException("Windows can't read this video. Try an MP4."); Size s = Fit(w, h, sw, sh);
            MediaEncodingProfile p = MediaEncodingProfile.CreateMp4(VideoEncodingQuality.HD720p); p.Video.Width = (uint)s.Width; p.Video.Height = (uint)s.Height; p.Video.Bitrate = Rate(s); p.Video.FrameRate.Numerator = 30; p.Video.FrameRate.Denominator = 1; if (p.Audio != null) p.Audio.Bitrate = 128000;
            MediaTranscoder m = new MediaTranscoder(); m.HardwareAccelerationEnabled = true; if (v.Duration.TotalSeconds > MaxSeconds) m.TrimStopTime = TimeSpan.FromSeconds(MaxSeconds);
            PrepareTranscodeResult r = Wait(m.PrepareFileTranscodeAsync(f, o, p)); if (!r.CanTranscode) throw new NotSupportedException(r.FailureReason == TranscodeFailureReason.CodecNotFound ? "Windows has no decoder for this kind of video. Try an MP4." : "Windows couldn't convert this video. Try an MP4.");
            IAsyncActionWithProgress<double> a = r.TranscodeAsync(); a.Progress = delegate(IAsyncActionWithProgress<double> x, double d) { Done = (int)d; Version++; }; while (a.Status == AsyncStatus.Started) Thread.Sleep(30); a.GetResults();
            long was = new FileInfo(src).Length; if (new FileInfo(to).Length > was && Path.GetExtension(src).ToLowerInvariant() == ".mp4" && w <= s.Width * 1.1 && v.Duration.TotalSeconds <= MaxSeconds) File.Copy(src, to, true);    // it was already small enough
            return to;
        } catch { try { File.Delete(to); } catch { } throw; }
    }
    static uint Rate(Size s) { return (uint)Math.Max(1200000, s.Width * (long)s.Height * 30 * 7 / 100); }
    static Size Fit(int w, int h, int sw, int sh) { double z = Math.Min(1, Math.Max(Math.Min(sw, 1920) / (double)w, Math.Min(sh, 1080) / (double)h)); return new Size(Math.Max(64, (int)(w * z / 2 + 0.5) * 2), Math.Max(64, (int)(h * z / 2 + 0.5) * 2)); }     // big enough to cover the screen, never bigger than the original

    delegate int FAdd(IntPtr t, IntPtr type, out uint i); delegate int FIn(IntPtr t, uint i, IntPtr type, IntPtr attr); delegate int FGo(IntPtr t); delegate int FWrite(IntPtr t, uint i, IntPtr s); delegate int FLong(IntPtr t, long v); delegate int FPtr(IntPtr t, IntPtr p); delegate int FLock(IntPtr t, out IntPtr p, out int max, out int cur); delegate int FLen(IntPtr t, int n);
    static IntPtr Kindly(Guid sub, Size s) { IntPtr t; Mf.Ok(Mf.MFCreateMediaType(out t), "type"); Mf.Set(t, "48eba18e-f8c9-4687-bf11-0a74c9f96a8f", new Guid("73646976-0000-0010-8000-00aa00389b71")); Mf.Set(t, "f7e34c9a-42e8-4714-b74b-cb29d72c35e5", sub); Mf.Set(t, "1652c33d-d6b2-4012-b834-72030849a37d", ((ulong)s.Width << 32) | (uint)s.Height); Mf.Set(t, "c459a2e8-3d2c-4e44-b132-fee5156c7bb0", (30UL << 32) | 1); Mf.Set(t, "c6376a1e-8d0a-4027-be45-6d9a0ad39bb6", (1UL << 32) | 1); Mf.Set(t, "e2724bb8-e676-4806-b4b2-a8d6efb44ccd", 2u); return t; }
    static void Gif(string src, string to, int sw, int sh) {   // Windows' converter doesn't read GIFs, so the frames are written one by one
        Mf.Start(); using (MemoryStream m = new MemoryStream(File.ReadAllBytes(src))) using (Image i = Image.FromStream(m)) {
            FrameDimension fd = new FrameDimension(i.FrameDimensionsList[0]); int n = i.GetFrameCount(fd); if (n < 2) throw new NotSupportedException("That GIF doesn't move. Use it as a picture instead."); byte[] times = i.GetPropertyItem(0x5100).Value; Size s = Fit(i.Width, i.Height, sw, sh); IntPtr w; uint si;
            Mf.Ok(Mf.MFCreateSinkWriterFromURL(to, IntPtr.Zero, IntPtr.Zero, out w), "video file"); IntPtr o = Kindly(new Guid("34363248-0000-0010-8000-00aa00389b71"), s), q = Kindly(new Guid("00000016-0000-0010-8000-00aa00389b71"), s); Mf.Set(o, "20332624-fb0d-4d9e-bd0d-cbf6786c102e", Rate(s)); Mf.Set(q, "644b4e48-1e02-4516-b0eb-c01ca9d49ac6", (uint)(s.Width * 4));
            Mf.Ok(Gpu.V<FAdd>(w, 3)(w, o, out si), "video stream"); Mf.Ok(Gpu.V<FIn>(w, 4)(w, si, q, IntPtr.Zero), "video input"); Mf.Ok(Gpu.V<FGo>(w, 5)(w), "video start"); long at = 0, limit = MaxSeconds * 10000000L, least = 10 * 10000000L; bool more = true;
            using (Bitmap b = new Bitmap(s.Width, s.Height, PixelFormat.Format32bppRgb)) while (more) {
                for (int k = 0; k < n && at < limit; k++) {
                    i.SelectActiveFrame(fd, k); using (Graphics g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.Clear(Color.Black); g.DrawImage(i, 0, 0, s.Width, s.Height); }
                    int cs = BitConverter.ToInt32(times, k * 4); long d = (cs < 2 ? 10 : cs) * 100000L, left = d; int bytes = s.Width * s.Height * 4; BitmapData bd = b.LockBits(new Rectangle(0, 0, s.Width, s.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb); byte[] px = new byte[bytes]; Marshal.Copy(bd.Scan0, px, 0, bytes); b.UnlockBits(bd);
                    while (left > 0) {   // at least 30 frames a second, so it seeks and loops cleanly
                        long step = left > 500000 ? 333333 : left; IntPtr buf, sm, ptr; int max, cur; Mf.Ok(Mf.MFCreateMemoryBuffer(bytes, out buf), "frame"); Gpu.V<FLock>(buf, 3)(buf, out ptr, out max, out cur); Marshal.Copy(px, 0, ptr, bytes); Gpu.V<FGo>(buf, 4)(buf); Gpu.V<FLen>(buf, 6)(buf, bytes);
                        Mf.Ok(Mf.MFCreateSample(out sm), "frame"); Gpu.V<FPtr>(sm, 42)(sm, buf); Gpu.V<FLong>(sm, 36)(sm, at); Gpu.V<FLong>(sm, 38)(sm, step); int hr = Gpu.V<FWrite>(w, 6)(w, si, sm); Marshal.Release(sm); Marshal.Release(buf); Mf.Ok(hr, "frame"); at += step; left -= step; }
                    Done = (int)Math.Min(99, (k + 1) * 100L / n); Version++; }
                more = at < least; }     // a very short GIF is repeated, so it loops smoothly
            Mf.Ok(Gpu.V<FGo>(w, 11)(w), "video end"); Marshal.Release(o); Marshal.Release(q); Marshal.Release(w);
        }
    }
    // Finished videos that no longer belong to a background go to the Recycle Bin
    public static void Tidy(string keep) { if (!Directory.Exists(Folder)) return; foreach (string f in Directory.GetFiles(Folder, "background-*.mp4")) if (!string.Equals(f, keep, StringComparison.OrdinalIgnoreCase)) try { N.Recycle(f); } catch (Exception e) { Program.Log(e); } }
}

partial class Wall {
    Player clip; string shown = "", stamp = ""; bool need = true; DateTime looked, calm; public bool Moves { get { return clip != null || Back.Now.Moves && Back.Set; } }
    public bool Software { get { return gpu.Software; } }
    public bool Filming { get { return clip != null; } } public bool Due { get { return need || TilesDue; } }
    public int Frames; public string About { get { return Frames + " frames, " + (clip == null ? "no video" : "video " + clip.Native.Width + "x" + clip.Native.Height + " at " + clip.Time.ToString("0.0") + " s"); } }
    public void Background() {   // switch to the chosen background
        Back.Kind k = Back.Now; string want = k.Id + "|" + (k.Id == "plain" ? Back.Plain : k.Id == "picture" ? Cfg.Get("bg.picture", "") : k.Id == "video" ? Cfg.Get("bg.video", "") : ""); if (want == shown) return; if (shown != "") Blend(); shown = want; need = true; palHour = -1; c[151] = k.Id == "waves" || k.Id == "plain" ? 0 : 0.62f; if (clip != null) { Music.Attach(null); clip.Dispose(); clip = null; } stamp = "";
        try {
            if (!Back.Set) { gpu.SetScene("plain"); gpu.DropPhoto(); }      // nothing chosen yet
            else if (k.Id == "video") { clip = new Player(Cfg.Get("bg.video", ""), gpu.Device); clip.Play(true); gpu.SetScene("plain"); }      // the first frame switches it over
            else if (k.Scene == "picture") { Picture(k.Id == "picture" ? Cfg.Get("bg.picture", "") : Back.Wallpaper()); gpu.SetScene("picture"); }
            else { gpu.SetScene(k.Scene); gpu.DropPhoto(); }
        } catch (Exception e) { Program.Log(e); Back.Status = "This background couldn't be shown"; gpu.SetScene("plain"); }
        Music.Attach(clip); GC.Collect();
    }
    void Paint(int k, Color a, float f, float up) { c[148 + k * 4] = Math.Min(1, a.R / 255f * f + up); c[149 + k * 4] = Math.Min(1, a.G / 255f * f + up); c[150 + k * 4] = Math.Min(1, a.B / 255f * f + up); }
    void OneColour() { Color a = Back.Hex(Back.Plain); Paint(0, a, 0.62f, 0); Paint(1, a, 0.82f, 0); Paint(2, a, 1f, 0); for (int i = 10; i < 13; i++) Paint(i, a, 1.12f, 0.04f); for (int i = 13; i < 16; i++) Paint(i, a, 0.45f, 0); }
    void Picture(string f) { stamp = Back.Stamp(f); using (Bitmap b = Back.Load(f, w, h)) gpu.SetPhoto(b); c[248] = c[249] = 1; c[250] = c[251] = 0; need = true; }
    void Film() {
        if (clip == null) return; if (clip.Failed) { Program.Log(new Exception("video " + clip.Why)); Back.Status = "This video couldn't be played"; Music.Attach(null); clip.Dispose(); clip = null; return; }
        if (!clip.Frame(gpu)) return; float z = Math.Max(w / (float)clip.Native.Width, h / (float)clip.Native.Height), u = w / z / clip.Native.Width, v = h / z / clip.Native.Height; c[248] = u; c[249] = v; c[250] = (1 - u) / 2; c[251] = (1 - v) / 2; if (filmed != clip) { filmed = clip; if (c[155] <= 0) Blend(); gpu.SetScene("picture"); Music.Sync(); }
    }
    Player filmed;
    public void Watch(bool hidden) {   // called about once a second
        if (clip != null) clip.Play(!hidden || Music.VideoTalks); if (hidden) return; DateTime n = DateTime.UtcNow;
        if (Back.Id == "wallpaper" && (n - looked).TotalSeconds > 3) { looked = n; try { string f = Back.Wallpaper(); if (stamp != "" && Back.Stamp(f) != stamp) { Blend(); Picture(f); } } catch (IOException) { } catch (Exception e) { Program.Log(e); } }      // Windows is still writing the new one: next time
        if ((n - calm).TotalSeconds > 20) { calm = n; if (Back.Id == "plain") need = true; }
    }
}
