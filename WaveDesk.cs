// WaveDesk: drifting wave wallpaper, desktop clock and hover panels for desktop folders.
// Built with the C# compiler that ships with Windows (see README.md).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

static partial class N {
    [StructLayout(LayoutKind.Sequential)] public struct PT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] public struct SZ { public int W, H; }
    [StructLayout(LayoutKind.Sequential)] public struct RC { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLEND { public byte Op, Flags, Alpha, Format; }
    public delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string t);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string t);
    [DllImport("user32.dll")] public static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint ms, out IntPtr r);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint f);
    [DllImport("user32.dll")] public static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte a, uint f);
    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RC r);
    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out PT p);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool GetLayeredWindowAttributes(IntPtr h, out uint key, out byte alpha, out uint f);
    [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(PT p);
    [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr h, uint f);
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int k);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
    [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref PT p, ref SZ s, IntPtr src, ref PT sp, uint key, ref BLEND b, uint f);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr o);
    [DllImport("gdi32.dll")] public static extern int GetDIBits(IntPtr dc, IntPtr bmp, uint s, uint n, IntPtr bits, ref BMI bi, uint u);
    [StructLayout(LayoutKind.Sequential)] public struct BMI { public int Size, W, H; public short Planes, Bits; public int Comp, Img, Xp, Yp, Used, Imp, C0; }
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int s);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out RC v, int s);
    [StructLayout(LayoutKind.Sequential)] public struct LII { public int Size; public uint Time; } [DllImport("user32.dll")] public static extern bool GetLastInputInfo(ref LII l);
    [DllImport("user32.dll")] public static extern IntPtr RegisterPowerSettingNotification(IntPtr h, ref Guid g, int flags);
    [DllImport("oleacc.dll")] public static extern int AccessibleObjectFromPoint(PT p, [MarshalAs(UnmanagedType.Interface)] out Accessibility.IAccessible a, [MarshalAs(UnmanagedType.Struct)] out object child);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    public static extern void SHCreateItemFromParsingName(string path, IntPtr bc, [MarshalAs(UnmanagedType.LPStruct)] Guid iid, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory f);
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IShellItemImageFactory { [PreserveSig] int GetImage(SZ s, int flags, out IntPtr hbm); }

    public static string Class(IntPtr h) { StringBuilder s = new StringBuilder(80); GetClassName(h, s, 80); return s.ToString(); }
}

// Just enough Direct3D 11 to run one full-screen shader.
class Gpu {
    [StructLayout(LayoutKind.Sequential)] struct SCD {
        public int W, H, RN, RD, Fmt, Scan, Scale, SC, SQ, Usage, Count; public IntPtr Wnd; public int Windowed, Effect, Flags; }
    [StructLayout(LayoutKind.Sequential)] struct BD { public int Bytes, Usage, Bind, Cpu, Misc, Stride; }
    [StructLayout(LayoutKind.Sequential)] struct TD { public int W, H, Mips, Arr, Fmt, SC, SQ, Usage, Bind, Cpu, Misc; }
    [StructLayout(LayoutKind.Sequential)] struct VP { public float X, Y, W, H, Min, Max; }

    [DllImport("d3d11.dll")] static extern int D3D11CreateDeviceAndSwapChain(IntPtr ad, int type, IntPtr sw, uint flags, IntPtr lv, uint nlv, uint sdk,
        ref SCD d, out IntPtr swap, out IntPtr dev, out int level, out IntPtr ctx);
    [DllImport("d3dcompiler_47.dll", CharSet = CharSet.Ansi)] static extern int D3DCompile(byte[] src, IntPtr len, string name, IntPtr def, IntPtr inc,
        string entry, string target, uint f1, uint f2, out IntPtr code, out IntPtr err);

    delegate int FPresent(IntPtr t, uint sync, uint flags);
    delegate int FGetBuffer(IntPtr t, uint i, ref Guid iid, out IntPtr o);
    delegate int FCreate3(IntPtr t, ref BD d, IntPtr init, out IntPtr o);
    delegate int FCreateTex(IntPtr t, ref TD d, IntPtr init, out IntPtr o);
    delegate int FCreateView(IntPtr t, IntPtr res, IntPtr desc, out IntPtr o);
    delegate int FCreateShader(IntPtr t, byte[] code, IntPtr len, IntPtr link, out IntPtr o);
    delegate void FSetShader(IntPtr t, IntPtr sh, IntPtr inst, uint n);
    delegate void FSetArr(IntPtr t, uint slot, uint n, ref IntPtr arr);
    delegate void FTopo(IntPtr t, int topo);
    delegate void FOMSet(IntPtr t, uint n, ref IntPtr rtv, IntPtr dsv);
    delegate void FViewport(IntPtr t, uint n, ref VP v);
    delegate void FDraw(IntPtr t, uint n, uint start);
    delegate void FUpdate(IntPtr t, IntPtr res, uint sub, IntPtr box, IntPtr data, uint row, uint depth);
    delegate IntPtr FBlobPtr(IntPtr t);

    internal static T V<T>(IntPtr o, int slot) where T : class {
        IntPtr vt = Marshal.ReadIntPtr(o);
        return (T)(object)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(vt, slot * IntPtr.Size), typeof(T));
    }
    static void Ok(int hr, string what) { if (hr < 0) throw new Exception(what + " failed: 0x" + hr.ToString("X8")); }

    IntPtr swap, dev, ctx, rtv, cb, tex, scene, photo, photoView; Size photoSize; bool photoTarget; readonly string dir; public IntPtr Device { get { return dev; } } public IntPtr Photo { get { return photo; } } FPresent present; FDraw draw; FUpdate update; FOMSet omset;

    public Gpu(IntPtr wnd, int w, int h, int tw, int th, string dir, string first) {
        this.dir = dir;
        SCD d = new SCD(); d.Effect = 1; d.W = w; d.H = h; d.Fmt = 87; d.SC = 1; d.Usage = 0x20; d.Count = 1; d.Wnd = wnd; d.Windowed = 1;
        int lv, hr = D3D11CreateDeviceAndSwapChain(IntPtr.Zero, 1, IntPtr.Zero, 0x20 | 0x800, IntPtr.Zero, 0, 7, ref d, out swap, out dev, out lv, out ctx);     // with video support when the graphics chip has it
        if (hr < 0) hr = D3D11CreateDeviceAndSwapChain(IntPtr.Zero, 1, IntPtr.Zero, 0x20, IntPtr.Zero, 0, 7, ref d, out swap, out dev, out lv, out ctx); Ok(hr, "device");
        Software = Stand(dev);
        IntPtr back; Guid t2d = new Guid("6f15aaf2-d208-4e89-9ab4-489535d34f9c");
        Ok(V<FGetBuffer>(swap, 9)(swap, 0, ref t2d, out back), "back buffer");
        Ok(V<FCreateView>(dev, 9)(dev, back, IntPtr.Zero, out rtv), "target"); Marshal.Release(back);
        byte[] vs = File.ReadAllBytes(Path.Combine(dir, "shaders\\vs.cso")); IntPtr v, srv, smp;
        Ok(V<FCreateShader>(dev, 12)(dev, vs, (IntPtr)vs.Length, IntPtr.Zero, out v), "vertex shader");
        SMP sd = new SMP(); sd.Filter = 0x15; sd.U = sd.V = sd.W = 3; sd.Aniso = 1; sd.Max = 1000; Ok(V<FCreateSampler>(dev, 23)(dev, ref sd, out smp), "sampler"); V<FSetArr>(ctx, 10)(ctx, 0, 1, ref smp);
        BD b = new BD(); b.Bytes = Wall.Floats * 4; b.Bind = 4; Ok(V<FCreate3>(dev, 3)(dev, ref b, IntPtr.Zero, out cb), "constants");
        TD t = new TD(); t.W = tw; t.H = th; t.Mips = 1; t.Arr = 1; t.Fmt = 87; t.SC = 1; t.Bind = 8;
        Ok(V<FCreateTex>(dev, 5)(dev, ref t, IntPtr.Zero, out tex), "clock texture");
        Ok(V<FCreateView>(dev, 7)(dev, tex, IntPtr.Zero, out srv), "clock view");
        V<FSetShader>(ctx, 11)(ctx, v, IntPtr.Zero, 0); SetScene(first);
        V<FSetArr>(ctx, 16)(ctx, 0, 1, ref cb); V<FSetArr>(ctx, 8)(ctx, 0, 1, ref srv);
        V<FTopo>(ctx, 24)(ctx, 4);
        VP vp = new VP(); vp.W = w; vp.H = h; vp.Max = 1; V<FViewport>(ctx, 44)(ctx, 1, ref vp);
        present = V<FPresent>(swap, 8); draw = V<FDraw>(ctx, 13); update = V<FUpdate>(ctx, 48); omset = V<FOMSet>(ctx, 33);
    }
    // With no working graphics card (a virtual machine, a missing driver) Windows quietly hands over "Microsoft Basic Render Driver", where the processor draws every picture.
    public readonly bool Software; delegate int FQuery(IntPtr t, ref Guid iid, out IntPtr o); delegate int FAdapter(IntPtr t, out IntPtr o); delegate int FDesc(IntPtr t, IntPtr d);
    static bool Stand(IntPtr dev) {
        IntPtr dx = IntPtr.Zero, ad = IntPtr.Zero, m = Marshal.AllocHGlobal(512); try {
            Guid g = new Guid("54ec77fa-1377-44e6-8c32-88fd5f44c84c"); if (V<FQuery>(dev, 0)(dev, ref g, out dx) < 0 || V<FAdapter>(dx, 7)(dx, out ad) < 0 || V<FDesc>(ad, 8)(ad, m) < 0) return false;
            return Marshal.ReadInt32(m, 256) == 0x1414 && Marshal.ReadInt32(m, 260) == 0x8c;
        } finally { if (ad != IntPtr.Zero) Marshal.Release(ad); if (dx != IntPtr.Zero) Marshal.Release(dx); Marshal.FreeHGlobal(m); }
    }
    [StructLayout(LayoutKind.Sequential)] struct SMP { public int Filter, U, V, W; public float Bias; public int Aniso, Cmp; public float B0, B1, B2, B3, Min, Max; } delegate int FCreateSampler(IntPtr t, ref SMP d, out IntPtr o);
    public void SetScene(string name) {   // each background is its own small shader; only the one in use is loaded
        byte[] ps = File.ReadAllBytes(Path.Combine(dir, "shaders\\" + name + ".cso")); IntPtr p; Ok(V<FCreateShader>(dev, 15)(dev, ps, (IntPtr)ps.Length, IntPtr.Zero, out p), "background " + name);
        V<FSetShader>(ctx, 9)(ctx, p, IntPtr.Zero, 0); if (scene != IntPtr.Zero) Marshal.Release(scene); scene = p;
    }
    public void NewPhoto(int w, int h, bool target) {   // room for a picture, or for video frames
        if (photoSize.Width == w && photoSize.Height == h && photoTarget == target) return; DropPhoto(); TD t = new TD(); t.W = w; t.H = h; t.Mips = 1; t.Arr = 1; t.Fmt = 87; t.SC = 1; t.Bind = target ? 8 | 32 : 8;
        Ok(V<FCreateTex>(dev, 5)(dev, ref t, IntPtr.Zero, out photo), "picture"); Ok(V<FCreateView>(dev, 7)(dev, photo, IntPtr.Zero, out photoView), "picture view"); V<FSetArr>(ctx, 8)(ctx, 2, 1, ref photoView); photoSize = new Size(w, h); photoTarget = target;
    }
    public void DropPhoto() { if (photo == IntPtr.Zero) return; IntPtr none = IntPtr.Zero; V<FSetArr>(ctx, 8)(ctx, 2, 1, ref none); Marshal.Release(photoView); Marshal.Release(photo); photo = photoView = IntPtr.Zero; photoSize = Size.Empty; }
    public void SetPhoto(Bitmap b) { NewPhoto(b.Width, b.Height, false); BitmapData bd = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb); update(ctx, photo, 0, IntPtr.Zero, bd.Scan0, (uint)bd.Stride, 0); b.UnlockBits(bd); }
    IntPtr old, oldView; delegate void FCopyAll(IntPtr t, IntPtr dst, IntPtr src);
    public void Keep(float[] c, int w, int h) {      // remember what is on screen now, to blend from
        if (old == IntPtr.Zero) { TD t = new TD(); t.W = w; t.H = h; t.Mips = 1; t.Arr = 1; t.Fmt = 87; t.SC = 1; t.Bind = 8; Ok(V<FCreateTex>(dev, 5)(dev, ref t, IntPtr.Zero, out old), "old picture"); Ok(V<FCreateView>(dev, 7)(dev, old, IntPtr.Zero, out oldView), "old view"); }
        IntPtr none = IntPtr.Zero; V<FSetArr>(ctx, 8)(ctx, 3, 1, ref none); Loop(c, 1); IntPtr back; Guid id = new Guid("6f15aaf2-d208-4e89-9ab4-489535d34f9c"); Ok(V<FGetBuffer>(swap, 9)(swap, 0, ref id, out back), "back buffer"); V<FCopyAll>(ctx, 47)(ctx, old, back); Marshal.Release(back); V<FSetArr>(ctx, 8)(ctx, 3, 1, ref oldView);
    }
    public void Forget() { if (old == IntPtr.Zero) return; IntPtr none = IntPtr.Zero; V<FSetArr>(ctx, 8)(ctx, 3, 1, ref none); Marshal.Release(oldView); Marshal.Release(old); old = oldView = IntPtr.Zero; }
    IntPtr dockTex, dockView; Size dockSize;
    public void SetDock(Bitmap bmp) {
        if (bmp.Size != dockSize) {
            if (dockView != IntPtr.Zero) { Marshal.Release(dockView); Marshal.Release(dockTex); }
            dockSize = bmp.Size; TD t = new TD(); t.W = bmp.Width; t.H = bmp.Height; t.Mips = 1; t.Arr = 1; t.Fmt = 87; t.SC = 1; t.Bind = 8;
            Ok(V<FCreateTex>(dev, 5)(dev, ref t, IntPtr.Zero, out dockTex), "dock texture");
            Ok(V<FCreateView>(dev, 7)(dev, dockTex, IntPtr.Zero, out dockView), "dock view");
            V<FSetArr>(ctx, 8)(ctx, 1, 1, ref dockView);
        }
        BitmapData bd = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
        update(ctx, dockTex, 0, IntPtr.Zero, bd.Scan0, (uint)bd.Stride, 0); bmp.UnlockBits(bd);
    }
    public void SetClock(Bitmap bmp, Rectangle r) {   // sends only this part of the widget picture
        if (r.Width <= 0 || r.Height <= 0) return; BitmapData bd = bmp.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        GCHandle box = GCHandle.Alloc(new int[] { r.Left, r.Top, 0, r.Right, r.Bottom, 1 }, GCHandleType.Pinned);
        update(ctx, tex, 0, box.AddrOfPinnedObject(), bd.Scan0, (uint)bd.Stride, 0); box.Free(); bmp.UnlockBits(bd);
    }
    [StructLayout(LayoutKind.Sequential)] struct MAP { public IntPtr Data; public uint Row, Depth; }
    delegate void FCopy(IntPtr t, IntPtr dst, IntPtr src); delegate int FMap(IntPtr t, IntPtr res, uint sub, int type, uint flags, out MAP m); delegate void FUnmap(IntPtr t, IntPtr res, uint sub);
    public Bitmap Read(float[] c, int w, int h) {   // one frame as a picture, for --shot
        GCHandle g = GCHandle.Alloc(c, GCHandleType.Pinned); update(ctx, cb, 0, IntPtr.Zero, g.AddrOfPinnedObject(), 0, 0); g.Free(); omset(ctx, 1, ref rtv, IntPtr.Zero); draw(ctx, 3, 0);
        IntPtr back, st; Guid id = new Guid("6f15aaf2-d208-4e89-9ab4-489535d34f9c"); Ok(V<FGetBuffer>(swap, 9)(swap, 0, ref id, out back), "back buffer");
        TD t = new TD(); t.W = w; t.H = h; t.Mips = 1; t.Arr = 1; t.Fmt = 87; t.SC = 1; t.Usage = 3; t.Cpu = 0x20000; Ok(V<FCreateTex>(dev, 5)(dev, ref t, IntPtr.Zero, out st), "copy");
        V<FCopy>(ctx, 47)(ctx, st, back); MAP m; Ok(V<FMap>(ctx, 14)(ctx, st, 0, 1, 0, out m), "map"); Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppRgb); BitmapData d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
        byte[] row = new byte[w * 4]; for (int y = 0; y < h; y++) { Marshal.Copy((IntPtr)(m.Data.ToInt64() + y * m.Row), row, 0, row.Length); Marshal.Copy(row, 0, (IntPtr)(d.Scan0.ToInt64() + y * d.Stride), row.Length); }
        b.UnlockBits(d); V<FUnmap>(ctx, 15)(ctx, st, 0); Marshal.Release(st); Marshal.Release(back); return b;
    }
    public void Loop(float[] c, int n) {   // for the speed test (window message 0x8006): draw many frames without showing them
        for (int i = 0; i < n; i++) { GCHandle g = GCHandle.Alloc(c, GCHandleType.Pinned); update(ctx, cb, 0, IntPtr.Zero, g.AddrOfPinnedObject(), 0, 0); g.Free(); omset(ctx, 1, ref rtv, IntPtr.Zero); draw(ctx, 3, 0); }
    }
    public int Frame(float[] c) {
        GCHandle g = GCHandle.Alloc(c, GCHandleType.Pinned);
        update(ctx, cb, 0, IntPtr.Zero, g.AddrOfPinnedObject(), 0, 0); g.Free();
        omset(ctx, 1, ref rtv, IntPtr.Zero); draw(ctx, 3, 0);
        return present(swap, 0, 0);
    }
    // Only one part of the picture again. The rest stays as it was, which is what "sequential" (Effect = 1) promises.
    [StructLayout(LayoutKind.Sequential)] struct RD { public int Fill, Cull, Ccw, Bias; public float Clamp, Slope; public int Clip, Scissor, Multi, Lines; } delegate int FRaster(IntPtr t, ref RD d, out IntPtr o); delegate void FSetRaster(IntPtr t, IntPtr s); delegate void FScissor(IntPtr t, uint n, ref N.RC r); IntPtr cutter;
    public int Frame(float[] c, Rectangle part) {
        if (cutter == IntPtr.Zero) { RD d = new RD(); d.Fill = 3; d.Cull = 1; d.Clip = 1; d.Scissor = 1; Ok(V<FRaster>(dev, 22)(dev, ref d, out cutter), "part of a picture"); }
        N.RC r; r.L = part.Left; r.T = part.Top; r.R = part.Right; r.B = part.Bottom; V<FScissor>(ctx, 45)(ctx, 1, ref r); V<FSetRaster>(ctx, 43)(ctx, cutter); try { return Frame(c); } finally { V<FSetRaster>(ctx, 43)(ctx, IntPtr.Zero); }
    }
    public static void Compile(string dir) {
        string sh = Path.Combine(dir, "shaders"), common = File.ReadAllText(Path.Combine(sh, "common.hlsl")), glass = File.ReadAllText(Path.Combine(sh, "glass.hlsl"));
        foreach (string f in Directory.GetFiles(sh, "*.hlsl")) {
            string name = Path.GetFileNameWithoutExtension(f); if (name == "glass") continue; bool v = name == "common"; string s = v ? "vs" : name; byte[] src = Encoding.ASCII.GetBytes(v ? common : common + File.ReadAllText(f) + glass);
            IntPtr code, err; int hr = D3DCompile(src, (IntPtr)src.Length, name, IntPtr.Zero, IntPtr.Zero, v ? "vs" : "ps", v ? "vs_5_0" : "ps_5_0", 1 << 15, 0, out code, out err);
            if (hr < 0) throw new Exception(err == IntPtr.Zero ? "compile failed" : Marshal.PtrToStringAnsi(V<FBlobPtr>(err, 3)(err)));
            byte[] o = new byte[(int)V<FBlobPtr>(code, 4)(code)]; Marshal.Copy(V<FBlobPtr>(code, 3)(code), o, 0, o.Length);
            File.WriteAllBytes(Path.Combine(sh, s + ".cso"), o);
        }
    }
}

partial class Wall : NativeWindow {
    public const int Floats = 252;
    static readonly double[] P1 = { 0.3, 1.5, 2.6, 3.9, 5.0, 6.1 };
    static readonly double[] Speed = { 0.030, -0.037, 0.044, -0.040, 0.050, -0.043 };
    readonly int w, h; readonly Gpu gpu; readonly float[] c = new float[Floats]; public static double FixedHour = -1;
    double t, clock; DateTime last = DateTime.UtcNow, star = DateTime.UtcNow.AddSeconds(8); int second = -1; readonly Random rnd = new Random(); float mxs, mys;

    // The window that holds the desktop icons. Everything you can point at goes in here, in front of the icon layer.
    // From Windows 11 24H2 the wallpaper is in the same window. Before that it has its own, behind this one, where the mouse never reaches.
    public IntPtr Front;
    public Wall(Rectangle s, string dir) {
        w = s.Width; h = s.Height;
        IntPtr prog = N.FindWindow("Progman", null), r;
        N.SendMessageTimeout(prog, 0x052C, (IntPtr)0xD, (IntPtr)1, 0, 1000, out r);   // ask Explorer for a layer behind the icons
        IntPtr view = N.FindWindowEx(prog, IntPtr.Zero, "SHELLDLL_DefView", null), parent = prog; Front = prog;
        if (view == IntPtr.Zero) {   // older layout: icons live in a separate WorkerW
            N.EnumWindows(delegate(IntPtr x, IntPtr l) {
                if (N.FindWindowEx(x, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero) { Front = x; IntPtr b = N.FindWindowEx(IntPtr.Zero, x, "WorkerW", null); if (b != IntPtr.Zero) parent = b; }
                return true; }, IntPtr.Zero);
        }
        CreateParams cp = new CreateParams();
        cp.Caption = "WaveDesk wallpaper"; cp.Parent = parent; cp.Width = w; cp.Height = h;
        cp.Style = 0x40000000; cp.ExStyle = 0x08000000 | 0x80000;   // child; no-activate, layered
        CreateHandle(cp);
        N.SetLayeredWindowAttributes(Handle, 0, (byte)(Motion.On ? 0 : 255), 2);
        gpu = new Gpu(Handle, w, h, TW, TH, dir, "waves");
        c[0] = w; c[1] = h; c[4] = 0; c[5] = 0; c[6] = TW; c[7] = TH;
        Background(); Draw(true);
        N.SetWindowPos(Handle, view, 0, 0, w, h, 0x10 | 0x40);      // just below the icons
    }
    // --scenes folder width height seconds: a picture of every background, without a desktop. Used for the small previews and for checking.
    public static void Scenes(string dir, string to, int w, int h, float at, string only) {
        NativeWindow win = new NativeWindow(); CreateParams cp = new CreateParams(); cp.Width = w; cp.Height = h; cp.Style = unchecked((int)0x80000000); win.CreateHandle(cp); Directory.CreateDirectory(to);
        Gpu g = new Gpu(win.Handle, w, h, 16, 16, dir, "waves"); Wall k = new Wall(w, h, g); StringBuilder o = new StringBuilder();
        foreach (string f in Directory.GetFiles(Path.Combine(dir, "shaders"), "*.cso")) {
            string n = Path.GetFileNameWithoutExtension(f); if (n == "vs" || n == "picture" || (only != "" && only != n)) continue; g.SetScene(n); k.t = k.clock = at; FixedHour = 0; k.palHour = -1; for (int i = 0; i < 6; i++) { k.c[12 + i * 4] = (float)(P1[i] + 0.55 * Math.Sin(at * Math.Abs(Speed[i]) * 1.9 + i) + at * Speed[i]); k.c[13 + i * 4] = (float)(P1[i] * 1.7 - at * Speed[i] * 1.6); } k.c[10] = at; k.Daylight(0); k.c[3] = k.starWeight; k.c[240] = 0.88f; k.c[243] = -1;
            double best = 1e9; for (int j = 0; j < 4; j++) { g.Read(k.c, w, h).Dispose(); Stopwatch s = Stopwatch.StartNew(); g.Loop(k.c, 60); g.Read(k.c, w, h).Dispose(); best = Math.Min(best, s.Elapsed.TotalMilliseconds / 60); } o.AppendLine(n + " " + best.ToString("0.00") + " ms");
            using (Bitmap b = g.Read(k.c, w, h)) b.Save(Path.Combine(to, n + ".png")); }
        File.WriteAllText(Path.Combine(to, "speed.txt"), o.ToString());
    }
    Wall(int w, int h, Gpu g) { this.w = w; this.h = h; gpu = g; c[0] = w; c[1] = h; c[4] = -9999; }
    public bool SecondChanged { get { return TilesDue; } }
    public void Touch() { second = -1; dirty = true; }
    double blend, born; int shownTo; public bool Lively { get { return Sliding || c[155] > 0 || shownTo < 255 || Faces.Moving; } }
    void Blend() { if (!Motion.On || shownTo < 255) return; try { c[155] = 0; gpu.Keep(c, w, h); c[155] = 1; blend = Motion.Now; } catch (Exception e) { Program.Log(e); c[155] = 0; } }
    public void Away() { if (!Motion.On) return; for (int i = 9; i >= 0; i--) { N.SetLayeredWindowAttributes(Handle, 0, (byte)(255 * i / 10), 2); Thread.Sleep(18); } }
    public Bitmap Picture() { return gpu.Read(c, w, h); }
    public void Bench(string dir) {   // the same frame every time: how long one takes to draw, and a picture of it without widget text
        t = 100; clock = 100; Draw(false); float[] f = (float[])c.Clone(); f[6] = f[7] = 0; f[238] = 0; f[241] = f[242] = 0; f[243] = -1; double best = 1e9;
        for (int k = 0; k < 5; k++) { gpu.Read(f, w, h).Dispose(); Stopwatch s = Stopwatch.StartNew(); gpu.Loop(f, 150); gpu.Read(f, w, h).Dispose(); best = Math.Min(best, s.Elapsed.TotalMilliseconds / 150); }
        using (Bitmap b = gpu.Read(f, w, h)) b.Save(Path.Combine(dir, "bench.png")); File.WriteAllText(Path.Combine(dir, "bench.txt"), best.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " ms per frame");
    }

    public void Draw(bool move) {
        DateTime now = DateTime.UtcNow; double dt = Math.Min(0.1, (now - last).TotalSeconds); last = now;
        if (move) { t += dt * Cfg.Num("speed", 1); clock += dt; Sky(now); }
        if (TilesDue) DrawTiles(); if (move) Film(); need = false; double here = Motion.Now; if (c[155] > 0) { float k = (float)((here - blend) / 0.9); if (k >= 1) { c[155] = 0; gpu.Forget(); } else c[155] = 1 - k * k * (3 - 2 * k); }
        if (shownTo < 255) { if (born == 0) born = here; shownTo = Motion.On ? (int)(255 * Motion.Out((float)((here - born) / 0.7))) : 255; if (here - born > 0.7) shownTo = 255; N.SetLayeredWindowAttributes(Handle, 0, (byte)shownTo, 2); }     // fades in over your wallpaper
        for (int i = 0; i < 6; i++) {
            c[12 + i * 4] = (float)Math.IEEERemainder(P1[i] + 0.55 * Math.Sin(t * Math.Abs(Speed[i]) * 1.9 + i) + t * Speed[i], 2 * Math.PI);
            c[13 + i * 4] = (float)Math.IEEERemainder(P1[i] * 1.7 - t * Speed[i] * 1.6, 2 * Math.PI);
        }
        c[10] = (float)(clock % 100000); string th = Cfg.Get("theme", "auto");
        Daylight(FixedHour >= 0 ? FixedHour : th == "dawn" ? 6.8 : th == "day" ? 12 : th == "dusk" ? 17.7 : th == "night" ? 0 : DateTime.Now.TimeOfDay.TotalHours);
        c[240] = Cfg.On("sky.aurora", true) ? Math.Max(0, starWeight - 0.12f) : 0; c[3] = Cfg.On("sky.stars", true) ? starWeight : 0;
        Frames++; int hr = gpu.Frame(c); if (hr < 0) throw new Exception("present failed: 0x" + hr.ToString("X8"));
    }
    // The dock moved. The scene takes its own steps, about 30 a second; between those only the strip around the dock is drawn.
    public void DrawDock(Rectangle part, bool run) {
        if (Lively || TilesDue || need || (run && (DateTime.UtcNow - last).TotalMilliseconds > 29)) { Draw(run); return; }
        part.Intersect(new Rectangle(0, 0, w, h)); if (part.Width <= 0 || part.Height <= 0) return; Frames++; int hr = gpu.Frame(c, part); if (hr < 0) throw new Exception("present failed: 0x" + hr.ToString("X8"));
    }
    void Sky(DateTime now) {   // mouse drift and shooting stars
        float mx = 0, my = 0; if (Cfg.On("sky.mouse", true)) { N.PT p; N.GetCursorPos(out p); mx = Math.Max(-1, Math.Min(1, p.X * 2f / w - 1)); my = Math.Max(-1, Math.Min(1, p.Y * 2f / h - 1)); }
        mxs += (mx - mxs) * 0.05f; mys += (my - mys) * 0.05f; c[241] = mxs; c[242] = mys;
        double s = (now - star).TotalSeconds; if (s < 0) { c[243] = -1; return; } if (s < 1.0) { c[243] = (float)s; return; }
        c[243] = -1; star = now.AddSeconds(10 + rnd.Next(26)); if (starWeight < 0.5f || !Cfg.On("sky.shoot", true)) return;
        bool left = rnd.Next(2) == 0; c[244] = w * (left ? 0.08f + 0.5f * (float)rnd.NextDouble() : 0.92f - 0.5f * (float)rnd.NextDouble()); c[245] = h * (0.03f + 0.12f * (float)rnd.NextDouble()); c[246] = (left ? 1 : -1) * (230 + rnd.Next(170)); c[247] = 80 + rnd.Next(90);
    }
    float starWeight;
    public void SetDock(Dock d) {
        SetGlass(MAXW, d.Visible ? d.Plate : RectangleF.Empty); c[238] = d.Visible ? d.Win.Width : 0;
        if (!d.Visible || d.Canvas == null) return;
        gpu.SetDock(d.Canvas); c[236] = d.Win.X; c[237] = d.Win.Y; c[239] = d.Win.Height;
    }
    public void SetGlass(int i, RectangleF r) {
        int k = 36 + i * 4; c[k] = r.X + r.Width / 2; c[k + 1] = r.Y + r.Height / 2; c[k + 2] = r.Width / 2; c[k + 3] = r.Height / 2;
    }

    // sky x3, glow, then six ribbons left / middle / right
    static readonly string[] Night = "0b1030 1b1a52 3a2170 a23a86 2b2a86 5b2f9e b8408f 24379c 7a37b0 e0568f 1f49b4 6a3cc0 f0708a 1a3f9f 4a35ad c04a9c 15307f 35298c 84389a 0d1f58 221d66 4c2673".Split(' ');
    static readonly string[] Dawn = "2a2c66 7a5a9c f0a49c ffb08a 6a5aa8 b878b0 ffb09a 5c5cb4 c07ab8 ffa08e 5468c0 b07acc ffb48a 4a58ac 8a68be f08ea0 3a4690 6656a4 c4749c 2c3672 4a4488 8e5a8c".Split(' ');
    static readonly string[] Day = "1c56b4 3f86dc 86bdf2 5a96d8 3a78dc 5896f0 92c6ff 2c6cd6 4e86f0 94b4ff 285fca 5a7cf0 ac9cff 2454b6 4668dc 8e86f0 1e489c 3556bc 6e6cd6 183a80 28469c 4c52b4".Split(' ');
    static readonly string[] Dusk = "221a54 6e2e6e e0704e ff7a4a 5a2a7a b03c74 ff7a50 4c2c8c c4407a ff8a4c 40309c b0428e ff9a5a 34288a 8a3688 ec6650 281f70 5e2a74 b84a5c 1c1752 3e1e58 7a3452".Split(' ');
    static readonly double[] KeyHour = { 0, 5.2, 6.8, 9, 15.5, 17.7, 19.5, 24 };
    static readonly string[][] KeyPal = { Night, Night, Dawn, Day, Day, Dusk, Night, Night };
    static readonly double[] KeyStar = { 1, 0.9, 0.15, 0, 0, 0.12, 1, 1 };
    double palHour = -1;
    void Daylight(double hour) {
        c[2] = (float)(0.55 + 0.08 * Math.Sin(t * 0.21)); c[8] = 0.74f; c[9] = 0.24f;
        if (Math.Abs(hour - palHour) < 0.004) return; palHour = hour;      // colours move every 15 seconds
        int i = 0; while (i < KeyHour.Length - 2 && hour >= KeyHour[i + 1]) i++;
        double f = (hour - KeyHour[i]) / (KeyHour[i + 1] - KeyHour[i]); f = f * f * (3 - 2 * f);
        starWeight = (float)(KeyStar[i] + (KeyStar[i + 1] - KeyStar[i]) * f);
        for (int k = 0; k < 22; k++) { int a = Convert.ToInt32(KeyPal[i][k], 16), b = Convert.ToInt32(KeyPal[i + 1][k], 16);
            for (int j = 0; j < 3; j++) { int sh = 16 - 8 * j; c[148 + k * 4 + j] = (float)((((a >> sh) & 255) * (1 - f) + ((b >> sh) & 255) * f) / 255); } }
        if (Back.Id == "plain" && Back.Plain != "") OneColour();
    }
}

// The glass panel that opens beside a desktop folder.
class Panel2 : NativeWindow {
    const int CW = 100, CH = 106, PAD = 12, MAR = 18, HEAD = 28;
    class Item { public string Path, Name; public Bitmap Icon; public Bots.Bot Bot; } int botSeen; bool bots;
    readonly List<Item> items = new List<Item>();
    public string Folder; public Rectangle Bounds, Source; public bool Open;
    int hot = -1, cols; bool up; float a; Bitmap canvas; DateTime lastIn;

    public Panel2() {
        CreateParams cp = new CreateParams(); cp.Caption = "WaveDesk panel"; cp.Style = unchecked((int)0x80000000);
        cp.ExStyle = 0x80000 | 0x8 | 0x80 | 0x08000000; CreateHandle(cp);   // layered, topmost, tool window, no-activate
    }
    protected override void WndProc(ref Message m) {
        if (m.Msg == 0x21) { m.Result = (IntPtr)3; return; }                  // never take focus
        if (m.Msg == 0x202 && Door.Contains((short)(m.LParam.ToInt64() & 0xffff), (short)((m.LParam.ToInt64() >> 16) & 0xffff))) { string f = Folder; Close(); Process.Start(new ProcessStartInfo(f) { UseShellExecute = true }); return; }
        if (m.Msg == 0x205 || m.Msg == 0x202) {   // go by where the click landed
            int ax = (short)(m.LParam.ToInt64() & 0xffff) - MAR - PAD, ay = (short)((m.LParam.ToInt64() >> 16) & 0xffff) - MAR - PAD - HEAD; hot = ax >= 0 && ay >= 0 && ax < cols * CW ? ay / CH * cols + ax / CW : -1; if (hot >= items.Count) hot = -1;
        }
        if (m.Msg == 0x205 && hot >= 0 && hot < items.Count) {
            string f = items[hot].Path; ContextMenuStrip c = Menus.New(); Pinned = true; c.Closed += delegate { Pinned = false; lastIn = DateTime.UtcNow.AddMilliseconds(350); };   // the panel stays while the menu is open
            Menus.Add(c, "Open", delegate { Close(); Process.Start(new ProcessStartInfo(f) { UseShellExecute = true }); });
            Bots.Bot bot = items[hot].Bot; if (bot != null) { Menus.Add(c, bot.On ? "Stop bot" : "Start bot", delegate { Toggle(bot); }); Menus.Add(c, "Show log", delegate { string lg = Bots.LogFile(bot); if (!File.Exists(lg)) { Directory.CreateDirectory(Path.GetDirectoryName(lg)); File.WriteAllText(lg, "This bot hasn't been started from here yet.\r\n"); } Process.Start("notepad.exe", "\"" + lg + "\""); }); }
            if (!Directory.Exists(f)) { string home = Path.GetDirectoryName(f), top = Path.GetDirectoryName(home);
                ToolStripMenuItem mv = new ToolStripMenuItem("Move to"); mv.ForeColor = Color.White; foreach (string d in Directory.GetDirectories(top)) { if (d == home || !Shown(d)) continue; string to = d; ToolStripItem i = mv.DropDownItems.Add(Path.GetFileName(d), null, delegate { try { File.Move(f, Path.Combine(to, Path.GetFileName(f))); Reload(); } catch (Exception x) { Program.Log(x); } }); i.ForeColor = Color.White; }
                Menus.Style((ToolStripDropDownMenu)mv.DropDown, false); c.Items.Add(mv); string x2 = Path.GetExtension(f).ToLowerInvariant(); if (x2 == ".lnk" || x2 == ".url") Menus.Add(c, "Remove from this folder", delegate { N.Recycle(f); Reload(); }); }
            Menus.Pop(c); return;
        }
        if (m.Msg == 0x202 && hot >= 0 && hot < items.Count && items[hot].Bot != null) {
            int mx = (short)(m.LParam.ToInt64() & 0xffff) - MAR - PAD - hot % cols * CW, my = (short)((m.LParam.ToInt64() >> 16) & 0xffff) - MAR - PAD - HEAD - hot / cols * CH;
            if (mx > CW / 2 + 4 && mx < CW / 2 + 40 && my > 33 && my < 69) { Toggle(items[hot].Bot); return; }
        }
        if (m.Msg == 0x202 && hot >= 0 && hot < items.Count) {
            string p = items[hot].Path; Close();
            try { Process.Start(new ProcessStartInfo(p) { UseShellExecute = true }); } catch (Exception e) { Program.Log(e); }
        }
        base.WndProc(ref m);
    }
    // Icons are kept between openings (about 9 KB each) and loaded one at a time while the PC is idle.
    static readonly Dictionary<string, KeyValuePair<DateTime, Bitmap>> cache = new Dictionary<string, KeyValuePair<DateTime, Bitmap>>();
    static Bitmap IconFor(string path) {
        DateTime w = File.GetLastWriteTimeUtc(path); KeyValuePair<DateTime, Bitmap> k;
        if (cache.TryGetValue(path, out k)) { if (k.Key == w) return k.Value; if (k.Value != null) k.Value.Dispose(); }
        Bitmap b = null; try { b = LoadIcon(path); } catch (Exception e) { Program.Log(e); }
        cache[path] = new KeyValuePair<DateTime, Bitmap>(w, b); return b;
    }
    static bool Shown(string p) { return (File.GetAttributes(p) & FileAttributes.Hidden) == 0; }
    public static bool PreloadOne(string desktop) {
        foreach (string d in Directory.GetDirectories(desktop)) { int n = 0;
            foreach (string p in Directory.GetFileSystemEntries(d)) { if (!Shown(p)) continue; if (n++ == 20) break; if (!cache.ContainsKey(p)) { IconFor(p); return true; } } }
        return false;
    }
    static Bitmap LoadIcon(string path) { return LoadIcon(path, 48); }
    public static Bitmap LoadIcon(string path, int px) {
        N.IShellItemImageFactory f; IntPtr hb;
        N.SHCreateItemFromParsingName(path, IntPtr.Zero, typeof(N.IShellItemImageFactory).GUID, out f);
        N.SZ s; s.W = px; s.H = px; int hr = f.GetImage(s, 4, out hb); Marshal.ReleaseComObject(f);
        if (hr < 0) return null;
        Bitmap b = new Bitmap(px, px, PixelFormat.Format32bppArgb);
        BitmapData d = b.LockBits(new Rectangle(0, 0, px, px), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        N.BMI bi = new N.BMI(); bi.Size = 40; bi.W = px; bi.H = -px; bi.Planes = 1; bi.Bits = 32;
        IntPtr dc = N.GetDC(IntPtr.Zero); N.GetDIBits(dc, hb, 0, (uint)px, d.Scan0, ref bi, 0); N.ReleaseDC(IntPtr.Zero, dc);
        b.UnlockBits(d); N.DeleteObject(hb); return b;
    }
    public void Show(string folder, Rectangle src) {
        Clear(); Folder = folder; Source = src; bots = false;
        foreach (string p in Directory.GetFileSystemEntries(folder)) {
            if (items.Count == 20) break;
            if (!Shown(p)) continue;
            Item i = new Item(); i.Path = p; i.Name = Directory.Exists(p) ? Path.GetFileName(p) : Path.GetFileNameWithoutExtension(p);
            i.Icon = IconFor(p); i.Bot = Bots.For(p); if (i.Bot != null) bots = true;
            items.Add(i);
        }
        cols = items.Count > 12 ? 5 : Math.Max(2, Math.Min(4, items.Count)); int rows = Math.Max(1, (items.Count + cols - 1) / cols);
        Size sz = new Size(cols * CW + PAD * 2 + MAR * 2, rows * CH + PAD * 2 + HEAD + MAR * 2 - 6);
        Rectangle wa = Screen.FromRectangle(src).WorkingArea;
        int x = src.Right + 4 - MAR; if (x + sz.Width - MAR > wa.Right) x = src.Left - 4 - sz.Width + MAR;
        int y = Math.Max(wa.Top - MAR + 6, Math.Min(src.Top - PAD - MAR + 6, wa.Bottom - sz.Height + MAR - 6));
        up = src.Top > wa.Top + wa.Height / 2;
        if (up) {
            x = Math.Max(wa.Left - MAR + 6, Math.Min(src.Left + src.Width / 2 - sz.Width / 2, wa.Right - sz.Width + MAR - 6));
            y = src.Top - sz.Height + MAR - 4;
        }
        Bounds = new Rectangle(new Point(x, y), sz); Open = true; Held = false; a = 0; hot = -1; ha = 0; shownAt = Motion.Now; lastIn = DateTime.UtcNow; if (bots) Bots.Scan(true);
        Paint(); Push(); N.ShowWindow(Handle, 8);
    }
    double shownAt; float hx, hy, ha; bool Settling { get { return Motion.On && Open && Motion.Now - shownAt < 0.34 + items.Count * 0.018; } }
    public bool Pinned, Held; bool onRun; Rectangle Door { get { return new Rectangle(Bounds.Width - MAR - PAD - 112, MAR + PAD - 3, 108, 26); } } bool onDoor;
    void Toggle(Bots.Bot b) {
        if (b.On) { Bots.Stop(b); return; } if (!b.Online) { Bots.Start(b); return; }
        ContextMenuStrip c = Menus.New(); Pinned = true; c.Closed += delegate { Pinned = false; lastIn = DateTime.UtcNow.AddMilliseconds(350); };
        ToolStripItem t = c.Items.Add(b.Name + " also runs online. Two copies answer everything twice."); t.Enabled = false; c.Items.Add(new ToolStripSeparator()); Menus.Add(c, "Start it here anyway", delegate { Bots.Start(b); }); Menus.Add(c, "Cancel", delegate { }); Menus.Pop(c);
    }
    void Reload() { if (!Open) return; Show(Folder, Source); a = 1; Push(); }
    public void Close() { Open = false; Held = false; }
    public void PaintOn(Graphics g) { if (Open && canvas != null) g.DrawImage(canvas, Bounds); }
    void Clear() { items.Clear(); if (canvas != null) { canvas.Dispose(); canvas = null; } }
    public bool Busy { get { return Open || a > 0; } }

    public void Tick(Point p) {   // fade, highlight and close
        if (!Busy) return; if (Pinned) { if (bots && botSeen != Bots.Version) { botSeen = Bots.Version; a = 1; Paint(); Push(); } return; }
        Rectangle inner = Rectangle.Inflate(Bounds, -MAR, -MAR);
        Rectangle bridge = Rectangle.FromLTRB(Math.Min(Source.Left, inner.Left), Source.Top, Math.Max(Source.Right, inner.Right), Source.Bottom);
        if (up) bridge = Rectangle.FromLTRB(Source.Left, inner.Bottom - 1, Source.Right, Source.Bottom);
        if (Open) {
            if (inner.Contains(p) || bridge.Contains(p)) lastIn = DateTime.UtcNow; else if (Held) { if (Program.FakeDown || Program.Clicked) Close(); }
            else if ((DateTime.UtcNow - lastIn).TotalMilliseconds > 220) Open = false;
        }
        int n = -1;
        if (Open && inner.Contains(p)) {
            int cx = p.X - inner.X - PAD, cy = p.Y - inner.Y - PAD - HEAD;
            if (cx >= 0 && cy >= 0 && cx < cols * CW) { n = cy / CH * cols + cx / CW; if (n >= items.Count) n = -1; }
        }
        float na = Open ? Math.Min(1, a + 0.13f) : Math.Max(0, a - 0.17f);
        bool fresh = botSeen != Bots.Version; botSeen = Bots.Version; if (bots && Open) Bots.Scan(false);
        bool run = false, door = Open && new Rectangle(Bounds.X + Door.X, Bounds.Y + Door.Y, Door.Width, Door.Height).Contains(p); if (n >= 0 && items[n].Bot != null) { int rx = p.X - inner.X - PAD - n % cols * CW, ry = p.Y - inner.Y - PAD - HEAD - n / cols * CH; run = rx > CW / 2 + 4 && rx < CW / 2 + 40 && ry > 33 && ry < 69; }
        if (n != hot || run != onRun || door != onDoor || (fresh && bots)) { onRun = run; onDoor = door; if (n >= 0 && ha < 0.05f) { hx = n % cols * CW; hy = n / cols * CH; } hot = n; Paint(); if (!Motion.On) ha = n >= 0 ? 1 : 0; } else if (Settling || Glow()) Paint(); else if (na == a) return;
        a = na; Push();
        if (a == 0 && !Open) { N.ShowWindow(Handle, 0); Clear(); Folder = null; }
    }
    bool Glow() {      // the highlight slides from one app to the next
        float ga = hot >= 0 ? 1 : 0, gx = hot >= 0 ? hot % cols * CW : hx, gy = hot >= 0 ? hot / cols * CH : hy; if (Math.Abs(ga - ha) < 0.02f && Math.Abs(gx - hx) < 0.6f && Math.Abs(gy - hy) < 0.6f) { bool more = ha != ga || hx != gx || hy != gy; ha = ga; hx = gx; hy = gy; return more; } ha += (ga - ha) * 0.3f; hx += (gx - hx) * 0.34f; hy += (gy - hy) * 0.34f; return true;
    }
    public static GraphicsPath Round(RectangleF r, float q) {
        GraphicsPath g = new GraphicsPath(); q *= 2;
        g.AddArc(r.X, r.Y, q, q, 180, 90); g.AddArc(r.Right - q, r.Y, q, q, 270, 90);
        g.AddArc(r.Right - q, r.Bottom - q, q, q, 0, 90); g.AddArc(r.X, r.Bottom - q, q, q, 90, 90); g.CloseFigure(); return g;
    }
    void Paint() {
        if (canvas == null) canvas = new Bitmap(Bounds.Width, Bounds.Height, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(canvas)) {
            g.Clear(Color.Transparent); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias;
            RectangleF r = new RectangleF(MAR, MAR, Bounds.Width - MAR * 2 - 1, Bounds.Height - MAR * 2 - 1);
            for (int i = 14; i > 0; i -= 2) { RectangleF s = r; s.Inflate(i, i); s.Offset(0, 3); using (GraphicsPath q = Round(s, 18 + i)) using (Brush b = new SolidBrush(Color.FromArgb(10, 0, 0, 0))) g.FillPath(b, q); }
            using (GraphicsPath q = Round(r, 18)) using (Brush b = new SolidBrush(Color.FromArgb(244, Look.Base))) using (Pen e = new Pen(Color.FromArgb(34, 255, 255, 255))) { g.FillPath(b, q); g.DrawPath(e, q); }
            using (Font f = Look.Text(12, false)) using (StringFormat sf = new StringFormat()) {
                using (Font head = Look.Title(16)) using (Brush hb = new SolidBrush(Look.Ink)) g.DrawString(Path.GetFileName(Folder), head, hb, MAR + PAD + 8, MAR + PAD + 2);
                using (GraphicsPath q = Round(Door, 9)) using (Brush k = new SolidBrush(onDoor ? Look.Lit : Look.Raised)) g.FillPath(k, q); using (Font of = new Font("Segoe UI", 12, GraphicsUnit.Pixel)) using (StringFormat os = new StringFormat()) { os.Alignment = os.LineAlignment = StringAlignment.Center; g.DrawString("Open folder", of, Brushes.White, Door, os); }
                sf.Alignment = StringAlignment.Center; sf.Trimming = StringTrimming.EllipsisCharacter;
                if (items.Count == 0) g.DrawString("Empty folder", f, Brushes.White, r.X + r.Width / 2, r.Y + r.Height / 2 - 8, sf);
                if (ha > 0.02f) using (GraphicsPath q = Round(new RectangleF(MAR + PAD + hx + 3, MAR + PAD + HEAD + hy + 2, CW - 6, CH - 4), 12)) using (Brush b = new SolidBrush(Color.FromArgb((int)(255 * ha), Look.Lit))) g.FillPath(b, q);
                for (int i = 0; i < items.Count; i++) {
                    float x = MAR + PAD + i % cols * CW, y = MAR + PAD + HEAD + i / cols * CH; if (Settling) { float k = Motion.Out((float)((Motion.Now - shownAt - i * 0.018) / 0.3)); y += (1 - k) * 22; if (k <= 0.01f) continue; }
                    if (items[i].Icon != null) g.DrawImage(items[i].Icon, new Rectangle((int)x + (CW - 48) / 2, (int)y + 11, 48, 48));
                    if (items[i].Bot != null) { Bots.Bot t = items[i].Bot; RectangleF k = new RectangleF(x + CW / 2 + 9, y + 38, 26, 26);     // run or stop
                        if (t.On) using (GraphicsPath q = Round(new RectangleF(x + (CW - 48) / 2 - 2.5f, y + 8.5f, 53, 53), 14)) using (Pen e = new Pen(Color.FromArgb(255, 110, 240, 170), 2.4f)) g.DrawPath(e, q);
                        using (Brush s = new SolidBrush(Look.Base)) g.FillEllipse(s, k.X - 2, k.Y - 2, 30, 30); using (Brush s = new SolidBrush(t.Busy ? Color.FromArgb(240, 180, 80) : t.On ? Color.FromArgb(240, 84, 112) : Color.FromArgb(52, 190, 124))) g.FillEllipse(s, k);
                        if (t.Busy) for (int o = 0; o < 3; o++) g.FillEllipse(Brushes.White, k.X + 6 + o * 5.5f, k.Y + 11.5f, 3.4f, 3.4f); else if (t.On) g.FillRectangle(Brushes.White, k.X + 9, k.Y + 9, 8, 8); else g.FillPolygon(Brushes.White, new PointF[] { new PointF(k.X + 10, k.Y + 7.5f), new PointF(k.X + 10, k.Y + 18.5f), new PointF(k.X + 19, k.Y + 13) });
                        if (t.Failed) { using (Brush s = new SolidBrush(Color.FromArgb(240, 84, 112))) g.FillEllipse(s, x + CW / 2 + 14, y + 4, 17, 17); using (Font bf = new Font("Segoe UI", 12, FontStyle.Bold, GraphicsUnit.Pixel)) g.DrawString("!", bf, Brushes.White, x + CW / 2 + 17.5f, y + 3.5f); } }
                    if (i == hot && onRun && items[i].Bot != null) { using (Font rf = new Font("Segoe UI Semibold", 12.5f, GraphicsUnit.Pixel)) using (Brush rb = new SolidBrush(items[i].Bot.On ? Color.FromArgb(255, 150, 168) : Color.FromArgb(130, 240, 180))) g.DrawString(items[i].Bot.Busy ? "Working\u2026" : items[i].Bot.On ? "Stop this bot" : "Start this bot", rf, rb, new RectangleF(x + 1, y + 64, CW - 2, 34), sf); continue; }
                    float widest = 0; foreach (string word in items[i].Name.Split(' ')) widest = Math.Max(widest, g.MeasureString(word, f).Width);
                    using (Font fit = Look.Text(widest > CW - 8 ? 12 * (CW - 8) / widest : 12, false)) g.DrawString(items[i].Name, fit, Brushes.White, new RectangleF(x + 3, y + 64, CW - 6, 34), sf);
                }
            }
        }
    }
    void Push() {
        IntPtr hb = canvas.GetHbitmap(Color.FromArgb(0)), sc = N.GetDC(IntPtr.Zero), dc = N.CreateCompatibleDC(sc), old = N.SelectObject(dc, hb);
        float ease = 1 - (1 - a) * (1 - a);
        N.PT p, z; p.X = Bounds.X - (up ? 0 : (int)((1 - ease) * 14)); p.Y = Bounds.Y + (up ? (int)((1 - ease) * 14) : 0); z.X = 0; z.Y = 0; N.SZ s; s.W = Bounds.Width; s.H = Bounds.Height;
        N.BLEND b; b.Op = 0; b.Flags = 0; b.Alpha = (byte)(ease * 255); b.Format = 1;
        N.UpdateLayeredWindow(Handle, sc, ref p, ref s, dc, ref z, 0, ref b, 2);
        N.SelectObject(dc, old); N.DeleteDC(dc); N.ReleaseDC(IntPtr.Zero, sc); N.DeleteObject(hb);
    }
}

// The glass dock. The wallpaper draws it; this window is invisible and only catches the mouse.
class Dock {
    const string GEAR = "Settings and widgets", FIND = "Search"; int ICON = 52; const int GAP = 14, PADX = 16, PADY = 12, OVER = 72, SIDE = 90; const float GROW = 0.42f, REACH = 125;
    class Item { public string Path, Name; public bool Dir; public Bitmap Img, Quick; public DateTime Launched = DateTime.MinValue; public bool Live; public float Off, Up; }      // Off: how far from its place it is drawn. Up: lifted by the mouse
    readonly List<Item> items = new List<Item>(); readonly string dir, desktop; readonly Rectangle wa; Rectangle win; Bitmap canvas; public Rectangle Win { get { return win; } } public Bitmap Canvas { get { return canvas; } }
    float amt, mx; int hot = -1; string signature = null; float[] xs, ws; public RectangleF Plate; public bool Visible;

    public Dock(string dir, string desktop, IntPtr parent) {
        this.dir = dir; this.desktop = desktop; wa = Screen.PrimaryScreen.WorkingArea;
        hit = new Catch("WaveDesk dock", parent, true); hit.Hit = Clicked; hit.Hovered = delegate { Program.DockTouched(); }; hit.Dragging = Lift; hit.DragDone = delegate { if (carry < 0 || !Down) Drop(); }; hit.CanDrop = delegate(Point p) { int k = At(p); dragged = DateTime.UtcNow; return k >= 0 && items[k].Dir; }; hit.Dropped = Dropped;
    }
    readonly Catch hit; IntPtr Handle { get { return hit.Handle; } }
    static string Find(string name, string desktop) {
        if (name == "Game mode") return "cmd:game"; if (name == GEAR) return "cmd:menu"; if (name == FIND) return "cmd:find";
        foreach (string d in new string[] { desktop, Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory) })
            foreach (string e in new string[] { "", ".lnk", ".url" }) { string p = System.IO.Path.Combine(d, name + e); if (e == "" ? Directory.Exists(p) : File.Exists(p)) return p; }
        return null;
    }
    List<string> Names() {   // dock.txt first, then any other folder or shortcut on the desktop
        List<string> n = new List<string>(); string cfg = System.IO.Path.Combine(dir, "dock.txt");
        if (File.Exists(cfg)) foreach (string l in File.ReadAllLines(cfg)) if (l.Trim() != "" && Find(l.Trim(), desktop) != null) n.Add(l.Trim());
        n.RemoveAll(delegate(string q) { return q == "Game mode" || q == GEAR || q == FIND; }); List<string> more = new List<string>();
        foreach (string d in Directory.GetDirectories(desktop)) if ((File.GetAttributes(d) & FileAttributes.Hidden) == 0) more.Add(System.IO.Path.GetFileName(d));
        foreach (string r in new string[] { desktop, Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory) }) if (Directory.Exists(r))
            foreach (string f in Directory.GetFiles(r)) { string x = System.IO.Path.GetExtension(f).ToLowerInvariant(); if (x == ".lnk" || x == ".url") more.Add(System.IO.Path.GetFileNameWithoutExtension(f)); }
        foreach (string m in more) if (m.IndexOf('|') < 0 && n.Count < 16 && !n.Exists(delegate(string q) { return string.Equals(q, m, StringComparison.OrdinalIgnoreCase); })) n.Add(m);
        List<string> hide = new List<string>(Cfg.Get("dock.hide", "").Split('|')); n.RemoveAll(delegate(string q) { return hide.Contains(q); });
        if (Cfg.On("dock.find", true)) n.Insert(0, FIND); if (Cfg.On("dock.game", true)) n.Add("Game mode"); if (Cfg.On("dock.menu", true)) n.Add(GEAR); return Ordered(n);
    }
    static List<string> Ordered(List<string> n) {      // the order you gave it by moving icons. Something new goes next to its usual neighbour
        string o = Cfg.Get("dock.order", ""); if (o == "") return n; List<string> r = new List<string>(); foreach (string w in o.Split('|')) if (n.Contains(w) && !r.Contains(w)) r.Add(w);
        for (int i = 0; i < n.Count; i++) if (!r.Contains(n[i])) { int at = i == 0 ? 0 : r.Count; for (int j = i - 1; j >= 0; j--) { int k = r.IndexOf(n[j]); if (k >= 0) { at = k + 1; break; } } r.Insert(at, n[i]); } return r;
    }
    // ---- hold an icon and move it: the others make room, and the new order is remembered
    int carry = -1; bool missed; float carryX, grab; public string Order { get { List<string> n = new List<string>(); foreach (Item i in items) n.Add(i.Name); return string.Join("|", n.ToArray()); } } public string Held { get { return carry + " at " + (int)carryX; } } public bool Carrying { get { return carry >= 0; } } float Slot(int i) { return win.Width / 2f - (items.Count * (ICON + GAP) - GAP) / 2f + i * (ICON + GAP) + ICON / 2f; }
    void Lift(Point s) {
        float lx = s.X - win.X; if (carry < 0) {
            if (missed) return; int k = -1; for (int i = 0; i < items.Count; i++) if (lx >= xs[i] - GAP / 2 && lx < xs[i] + ws[i] + GAP / 2) k = i; if (k < 0) { missed = true; return; }
            carry = k; grab = lx - xs[k] - ws[k] / 2; hot = -1; quiet = false; Follow(s, 0); Program.DockLift(); }
        Program.DockTouched();
    }
    // Windows' mouse messages can stop halfway, when another window gets in between. So the held icon goes by where the mouse really is, and by the button itself.
    static bool Down { get { return (N.GetAsyncKeyState(SystemInformation.MouseButtonsSwapped ? 2 : 1) & 0x8000) != 0; } } bool quiet; Point left;
    void Follow(Point s, double dt) { grab *= (float)Math.Exp(-dt * 14); carryX = Math.Max(Slot(0) - 20, Math.Min(Slot(items.Count - 1) + 20, s.X - win.X - grab)); }      // it also moves right under the mouse
    void Drop() {
        missed = false; if (carry < 0) return; carry = -1; quiet = true; left = Cursor.Position; List<string> n = new List<string>(); foreach (Item i in items) n.Add(i.Name); string now = string.Join("|", n.ToArray());
        if (now != string.Join("|", Names().ToArray())) { Cfg.Set("dock.order", now); signature = ICON + "|" + now; Program.Did("dock"); } Program.DockTouched();
    }
    bool Slide(double dt) {      // true while an icon is held or still on its way
        if (carry >= 0) { int to = Math.Max(0, Math.Min(items.Count - 1, (int)Math.Round((carryX - Slot(0)) / (ICON + GAP)))); while (to != carry) { int by = to > carry ? 1 : -1; Item a = items[carry]; items[carry] = items[carry + by]; items[carry].Off += by * (ICON + GAP); items[carry + by] = a; carry += by; } }
        bool on = carry >= 0; float slow = (float)Math.Exp(-dt * 15); for (int i = 0; i < items.Count; i++) { Item t = items[i]; bool held = i == carry; t.Up = held ? 1 - (1 - t.Up) * slow : t.Up * slow; if (t.Up < 0.01f) t.Up = 0; if (!held) { t.Off *= slow; if (Math.Abs(t.Off) < 0.3f) t.Off = 0; } on |= t.Off != 0 || t.Up != 0; } return on;
    }
    public bool Refresh() {   // cheap check, rebuilds only when something changed
        if (carry >= 0) return false;
        List<string> n = Names(); int size = Math.Max(40, Math.Min(68, (int)Cfg.Num("dock.size", 52))); while (size > 36 && n.Count * (size + GAP) > wa.Width - 160) size -= 2; string sig = size + "|" + string.Join("|", n.ToArray()); if (sig == signature) return false; signature = sig; ICON = size; hot = -1; amt = 0;
        foreach (Item i in items) { if (i.Img != null) i.Img.Dispose(); if (i.Quick != null) i.Quick.Dispose(); } items.Clear();
        foreach (string x in n) { Item i = new Item(); i.Name = x; i.Path = Find(x, desktop); i.Dir = Directory.Exists(i.Path); try { i.Img = Tile(i); i.Quick = Sprite(i.Img); } catch (Exception e) { Program.Log(e); } items.Add(i); }
        int w = Math.Min(wa.Width, items.Count * (ICON + GAP) - GAP + PADX * 2 + SIDE * 2), h = ICON + PADY * 2 + OVER;
        win = new Rectangle(wa.Left + (wa.Width - w) / 2, wa.Bottom - 10 - h, w, h);
        if (canvas != null) canvas.Dispose(); canvas = new Bitmap(w, h, PixelFormat.Format32bppPArgb); Layout(); Paint(); if (Visible) Place(); return true;
    }
    Bitmap Tile(Item it) {   // every icon becomes the same rounded square
        string custom = System.IO.Path.Combine(dir, "icons\\dock\\" + it.Name + ".png"); const int S = 160;
        if (File.Exists(custom)) using (Bitmap f = new Bitmap(custom)) return new Bitmap(f, S, S);
        Bitmap b = new Bitmap(S, S, PixelFormat.Format32bppArgb);
        using (Bitmap ic = Panel2.LoadIcon(it.Path, 128)) using (Graphics g = Graphics.FromImage(b)) {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            // an icon with one solid edge colour (like Discord) gets a tile of that colour, anything else a white one
            double r = 0, gr = 0, bl = 0, sq = 0; int n = 0;
            for (int k = 0; k < 72; k++) for (int q = 64; q > 20; q--) {
                Color p = ic.GetPixel((int)Math.Min(127, 64 + Math.Cos(k * Math.PI / 36) * q), (int)Math.Min(127, 64 + Math.Sin(k * Math.PI / 36) * q));
                if (p.A < 250) continue; q = Math.Max(q - 4, 1);
                p = ic.GetPixel((int)(64 + Math.Cos(k * Math.PI / 36) * q), (int)(64 + Math.Sin(k * Math.PI / 36) * q)); r += p.R; gr += p.G; bl += p.B; sq += p.R * p.R + p.G * p.G + p.B * p.B; n++; break; }
            Color bg = Color.FromArgb(250, 250, 253); bool solid = false;
            if (n > 40) { r /= n; gr /= n; bl /= n; solid = sq / n - (r * r + gr * gr + bl * bl) < 500; if (solid) bg = Color.FromArgb((int)r, (int)gr, (int)bl); }
            using (GraphicsPath p = Panel2.Round(new RectangleF(0, 0, S, S), S * 0.235f)) using (Brush f = new SolidBrush(bg)) g.FillPath(f, p);
            float m = solid ? S * 0.02f : S * 0.13f; g.DrawImage(ic, new RectangleF(m, m, S - 2 * m, S - 2 * m));
            using (GraphicsPath p = Panel2.Round(new RectangleF(1.5f, 1.5f, S - 3, S - 3), S * 0.228f)) using (Pen e = new Pen(Color.FromArgb(80, 255, 255, 255), 2.5f)) g.DrawPath(e, p);
        }
        return b;
    }
    // While the dock moves, every icon is drawn at a new size many times a second. From the big picture that took most of a refresh, so each has a copy at the largest size it reaches, with its shadow.
    int SP { get { return (int)Math.Ceiling(ICON * (1 + GROW)); } }
    Bitmap Sprite(Bitmap big) {
        int s = SP; Bitmap b = new Bitmap(s + 2, s + 6, PixelFormat.Format32bppPArgb); using (Graphics g = Graphics.FromImage(b)) { Fine(g); using (GraphicsPath p = Panel2.Round(new RectangleF(2, 5.2f, s - 2, s), s * 0.235f)) using (Brush sh = new SolidBrush(Color.FromArgb(46, 0, 0, 20))) g.FillPath(sh, p); g.DrawImage(big, new RectangleF(1, 1, s, s)); } return b;
    }
    static void Fine(Graphics g) { g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; }
    void Layout() {
        int n = items.Count; xs = new float[n]; ws = new float[n]; float full = n * (ICON + GAP) - GAP, left = win.Width / 2f - full / 2, sum = 0;
        for (int i = 0; i < n; i++) {
            float dx = Math.Min(1, Math.Abs(mx - (left + i * (ICON + GAP) + ICON / 2f)) / REACH), k = (float)Math.Cos(dx * Math.PI / 2);
            ws[i] = ICON * (1 + GROW * amt * k * k); sum += ws[i] + GAP;
        }
        sum -= GAP; float at = Math.Max(0, Math.Min(1, (mx - left) / full)); if (amt == 0) at = 0.5f;
        float x = left - (sum - full) * at; for (int i = 0; i < n; i++) { xs[i] = x; x += ws[i] + GAP; }
        Plate = n == 0 ? RectangleF.Empty : new RectangleF(win.X + xs[0] - PADX, win.Bottom - ICON - PADY * 2, sum + PADX * 2, ICON + PADY * 2);
    }
    public void Dots() {   // which items have an app open
        bool on = Cfg.On("dock.dots", true), ch = false; foreach (Item i in items) { bool v = on && (i.Path == "cmd:game" ? Program.GameOn : Running.Any(i.Path) || Bots.AnyOn(i.Path)); if (v != i.Live) { i.Live = v; ch = true; } } if (ch && Visible) Paint(); DotsChanged = ch;
    }
    public bool DotsChanged;
    DateTime dragged = DateTime.MinValue;
    int At(Point p) { float lx = p.X + SIDE / 2; for (int k = 0; k < items.Count; k++) if (lx >= xs[k] - GAP / 2 && lx < xs[k] + ws[k] + GAP / 2) return k; return -1; }   // which icon is under a point on the dock
    void Clicked(Point p, bool right) {
        int at = At(p); if (at < 0) { if (right) Menu(null); return; } Item i = items[at]; if (right) { Menu(i); return; }
        if (!i.Dir) i.Launched = DateTime.UtcNow; if (i.Path == "cmd:game") { Program.OpenGame(); return; } if (i.Path == "cmd:menu") { Program.OpenSettings(); return; } if (i.Path == "cmd:find") { Program.OpenSearch(); return; }
        if (i.Dir) { Program.HoldPanel(i.Path, new Rectangle((int)(win.X + xs[at]) - GAP / 2, (int)Plate.Top - 14, (int)ws[at] + GAP, (int)Plate.Height + 14)); return; }
        Process.Start(new ProcessStartInfo(i.Path) { UseShellExecute = true });
    }
    void Menu(Item i) {
        ContextMenuStrip m = Menus.New();
        if (i != null && i.Path == "cmd:find") { Menus.Add(m, "Open search (" + Program.HotkeyName + ")", Program.OpenSearch); Menus.Add(m, "Take out of the dock", delegate { Cfg.Set("dock.find", false); Program.SettingsChanged(); }); }
        else if (i != null && i.Path == "cmd:menu") { Menus.Add(m, "Background and music", Program.OpenBack); Menus.Add(m, "Add a widget", Program.OpenGallery); Menus.Add(m, "Layouts", Program.OpenLayouts); Menus.Add(m, "How WaveDesk works", Program.OpenGuide); Menus.Add(m, "Take out of the dock", delegate { Cfg.Set("dock.menu", false); Program.SettingsChanged(); }); }
        else if (i != null && i.Path == "cmd:game") Menus.Add(m, "Take out of the dock", delegate { Cfg.Set("dock.game", false); Program.SettingsChanged(); });
        else if (i != null) {
            Menus.Add(m, i.Dir ? "Open in File Explorer" : "Open " + i.Name, delegate { Process.Start(new ProcessStartInfo(i.Path) { UseShellExecute = true }); });
            if (i.Dir) Menus.Add(m, "Add an app\u2026", delegate { Program.Pick("Add which app to " + i.Name + "?", delegate(Search.Entry e) { Put(e.Launch, e.Name, i.Path); }); });
            m.Items.Add(new ToolStripSeparator());
            if (i.Dir) Menus.Add(m, "Hide from the dock", delegate { string h = Cfg.Get("dock.hide", ""); Cfg.Set("dock.hide", h == "" ? i.Name : h + "|" + i.Name); Program.SettingsChanged(); }); else Menus.Add(m, "Take out of the dock", delegate { N.Recycle(i.Path); Program.SettingsChanged(); });
        }
        if (i != null) m.Items.Add(new ToolStripSeparator()); if (Cfg.Get("dock.order", "") != "") Menus.Add(m, "Put icons back in order", delegate { Cfg.Set("dock.order", ""); Program.SettingsChanged(); }); Menus.Add(m, "New folder\u2026", NewFolder); Menus.Add(m, "WaveDesk settings", Program.OpenSettings); Menus.Pop(m);
    }
    public void TestMenu() { foreach (Item i in items) if (i.Dir) { Menu(i); return; } }   // --menu
    void NewFolder() { string b = System.IO.Path.Combine(desktop, "New folder"), p = b; for (int k = 2; Directory.Exists(p); k++) p = b + " " + k; Directory.CreateDirectory(p); Program.SettingsChanged(); Process.Start(new ProcessStartInfo(p) { UseShellExecute = true }); }
    static void Put(string from, string name, string folder) {
        string x = from.StartsWith("shell:") ? "" : System.IO.Path.GetExtension(from).ToLowerInvariant(); bool link = x == ".lnk" || x == ".url"; foreach (char c in System.IO.Path.GetInvalidFileNameChars()) name = name.Replace(c, ' ');
        string to = System.IO.Path.Combine(folder, name.Trim() + (link ? x : ".lnk")); if (File.Exists(to)) return; if (link) File.Copy(from, to); else Running.Make(from, to);
    }
    void Dropped(Point at, string[] files) { int k = At(at); if (k < 0 || !items[k].Dir) return; string f = items[k].Path; foreach (string p in files) Put(p, System.IO.Path.GetFileNameWithoutExtension(p), f); items[k].Launched = DateTime.UtcNow; }
    public string HotFolder { get { return hot >= 0 && items[hot].Dir ? items[hot].Path : null; } }
    public Rectangle HotRect { get { return new Rectangle((int)(win.X + xs[hot]) - GAP / 2, (int)Plate.Top - 14, (int)ws[hot] + GAP, (int)Plate.Height + 14); } }

    // true while something is moving
    public bool Tick(Point p, bool hold) {
        if (!Visible || items.Count == 0) return false;
        N.PT q; q.X = p.X; q.Y = p.Y; bool over = Plate.Contains(p) && (N.WindowFromPoint(q) == Handle || (DateTime.UtcNow - dragged).TotalMilliseconds < 200); if (carry >= 0 && !Down) Drop();
        // After letting go, nothing opens until the mouse moves on.
        if (quiet && (!Plate.Contains(p) || Math.Abs(p.X - left.X) + Math.Abs(p.Y - left.Y) > 30)) quiet = false; if (carry >= 0 || quiet) over = hold = false; int was = hot; float wasAmt = amt, wasMx = mx;
        hot = -1; if (over) { float lx = p.X - win.X; for (int i = 0; i < items.Count; i++) if (lx >= xs[i] - GAP / 2 && lx < xs[i] + ws[i] + GAP / 2) hot = i; }
        // by the clock, not by the picture: the same speed on every PC
        double now = Motion.Now, dt = Math.Max(0.002, Math.Min(0.05, now - ticked)); ticked = now;
        if (over) mx = amt < 0.05f ? p.X - win.X : mx + (p.X - win.X - mx) * (float)(1 - Math.Exp(-dt * 53));
        float goal = over || hold ? 1 : 0; amt += (goal - amt) * (float)(1 - Math.Exp(-dt * 18.3)); if (Math.Abs(goal - amt) < 0.012f) amt = goal; if (Math.Abs(p.X - win.X - mx) < 0.4f && over) mx = p.X - win.X;
        bool bounce = false; foreach (Item i in items) if ((DateTime.UtcNow - i.Launched).TotalMilliseconds < 900) bounce = true;
        bounce |= Arriving; if (carry >= 0) Follow(p, dt); bounce |= Slide(dt); if (was == hot && wasAmt == amt && wasMx == mx && !bounce && !settle) return false;
        settle = bounce; Layout(); if (carry >= 0) items[carry].Off = carryX - xs[carry] - ws[carry] / 2; Paint(); return true;
    }
    bool settle; double ticked; public Rectangle Reach { get { Rectangle r = win; r.Inflate(50, 50); return r; } }      // everything a moving dock can touch
    void Paint() {
        using (Graphics g = Graphics.FromImage(canvas)) {
            // standing still it is drawn once, with the best quality
            bool rest = amt == 0 && !settle && !Arriving; float full = SP; g.Clear(Color.Transparent); Fine(g); if (!rest) g.InterpolationMode = InterpolationMode.Bilinear;
            for (int o = 0; o <= items.Count; o++) {
                int i = o == items.Count ? carry : o; if (i < 0 || (o < items.Count && i == carry) || items[i].Img == null) continue;      // the one you hold goes on top of the others
                double ms = (DateTime.UtcNow - items[i].Launched).TotalMilliseconds;
                float hop = ms < 900 ? (float)(Math.Abs(Math.Sin(ms / 900 * Math.PI * 2)) * 16 * (1 - ms / 1100)) : 0, y = win.Height - PADY - ws[i] - hop; if (Arriving) y += (1 - Motion.Pop((float)((Motion.Now - bornAt - i * 0.045) / 0.5))) * (ICON + 44);
                float big = 1 + 0.2f * items[i].Up, z = ws[i] * big / full, x0 = xs[i] + items[i].Off - ws[i] * (big - 1) / 2; y -= ws[i] * (big - 1) + 7 * items[i].Up;
                if (!rest && items[i].Quick != null) g.DrawImage(items[i].Quick, new RectangleF(x0 - z, y - z, (full + 2) * z, (full + 6) * z)); else {
                using (GraphicsPath sp = Panel2.Round(new RectangleF(xs[i] + 1, y + 3, ws[i] - 2, ws[i]), ws[i] * 0.235f)) using (Brush sh = new SolidBrush(Color.FromArgb(46, 0, 0, 20))) g.FillPath(sh, sp);
                g.DrawImage(items[i].Img, new RectangleF(xs[i], y, ws[i], ws[i])); }
                if (items[i].Live && items[i].Up == 0) using (Brush dot = new SolidBrush(Color.FromArgb(235, 255, 255, 255))) { float dw = 4.5f + Math.Max(0, ws[i] - ICON) * 0.42f; using (GraphicsPath dp = Look.Round(new RectangleF(xs[i] + items[i].Off + ws[i] / 2 - dw / 2, win.Height - 8.2f, dw, 4.5f), 2.2f)) g.FillPath(dot, dp); }
            }
            if (hot >= 0 && !items[hot].Dir && amt > 0.5f) using (Font f = new Font("Segoe UI Semibold", 13, GraphicsUnit.Pixel)) {
                g.TextRenderingHint = TextRenderingHint.AntiAlias; SizeF z = g.MeasureString(items[hot].Name, f); float cx = xs[hot] + ws[hot] / 2, ty = win.Height - PADY - ICON * (1 + GROW) - 36;
                RectangleF r = new RectangleF(cx - z.Width / 2 - 9, ty, z.Width + 18, 26);
                using (GraphicsPath q = Panel2.Round(r, 9)) using (Brush b = new SolidBrush(Color.FromArgb(240, Look.Base))) using (Pen e = new Pen(Color.FromArgb(34, 255, 255, 255))) { g.FillPath(b, q); g.DrawPath(e, q); }
                g.DrawString(items[hot].Name, f, Brushes.White, r.X + 9, r.Y + 4);
            }
        }
    }
    double bornAt = -9; bool Arriving { get { return Motion.On && Motion.Now - bornAt < 0.6 + items.Count * 0.045; } }
    public void Show(bool on) {
        if (on && !Visible) bornAt = Motion.Now + 0.25;
        Visible = on; if (on) { Layout(); Paint(); Place(); } else hit.Place(Rectangle.Empty);
    }
    void Place() { hit.Place(new Rectangle(win.X + SIDE / 2, win.Bottom - ICON - PADY * 2, win.Width - SIDE, ICON + PADY * 2)); }
}

// Puts the desktop icons in one centred row above the taskbar, through the shell's own folder view interface.
static class Icons {
    [ComImport, Guid("6d5140c1-7436-11ce-8034-00aa006009fa"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISvc { void QueryService([MarshalAs(UnmanagedType.LPStruct)] Guid sid, [MarshalAs(UnmanagedType.LPStruct)] Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
    [ComImport, Guid("000214E2-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IBrowser { void a1(); void a2(); void a3(); void a4(); void a5(); void a6(); void a7(); void a8(); void a9(); void a10(); void a11(); void a12();
        void QueryActiveShellView([MarshalAs(UnmanagedType.IUnknown)] out object v); }
    [ComImport, Guid("1af3a467-214f-4298-908e-06b03e0b39f9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IView2 { void a1(); void a2(); void a3(); void Item(int i, out IntPtr pidl); void ItemCount(uint f, out int n); void a6(); void a7(); void a8(); void GetItemPosition(IntPtr pidl, out N.PT p);
        void GetSpacing(out N.PT p); void a11(); void a12(); void a13();
        void SelectAndPositionItems(uint n, [MarshalAs(UnmanagedType.LPArray)] IntPtr[] items, [MarshalAs(UnmanagedType.LPArray)] N.PT[] pts, uint f);
        void b1(); void b2(); void b3(); void b4(); void b5(); void b6(); void b7(); void SetCurrentFolderFlags(uint mask, uint flags); void GetCurrentFolderFlags(out uint flags); }
    [ComImport, Guid("000214E6-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFolder { void a1(); void a2(); void a3(); void a4(); void a5(); void a6(); void a7(); void a8(); void GetDisplayNameOf(IntPtr pidl, uint f, IntPtr strret); }
    [DllImport("shell32.dll", PreserveSig = false)] static extern void SHGetDesktopFolder(out IFolder f);
    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode, PreserveSig = false)] static extern void StrRetToBuf(IntPtr s, IntPtr pidl, StringBuilder b, uint n);

    public static void ShowIcons(bool on) { View().SetCurrentFolderFlags(0x1000, on ? 0u : 0x1000u); }
    static IView2 View() {
        object shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
        object wins = shell.GetType().InvokeMember("Windows", System.Reflection.BindingFlags.InvokeMethod, null, shell, null);
        object[] a = { 0, "", 8, 0, 1 };   // the desktop, as a dispatch object
        System.Reflection.ParameterModifier pm = new System.Reflection.ParameterModifier(5); pm[3] = true;
        object disp = wins.GetType().InvokeMember("FindWindowSW", System.Reflection.BindingFlags.InvokeMethod, null, wins, a, new System.Reflection.ParameterModifier[] { pm }, null, null);
        object o; ((ISvc)disp).QueryService(new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837"), typeof(IBrowser).GUID, out o);
        object v; ((IBrowser)o).QueryActiveShellView(out v); return (IView2)v;
    }
    static List<KeyValuePair<string, IntPtr>> All(IView2 view) {      // each icon's full name (a path, or a code for things like the Recycle Bin)
        IFolder f; SHGetDesktopFolder(out f); int n; view.ItemCount(2, out n); List<KeyValuePair<string, IntPtr>> all = new List<KeyValuePair<string, IntPtr>>(); IntPtr sr = Marshal.AllocCoTaskMem(1200);
        for (int i = 0; i < n; i++) { IntPtr p; view.Item(i, out p); f.GetDisplayNameOf(p, 0x8000, sr); StringBuilder b = new StringBuilder(1024); StrRetToBuf(sr, p, b, 1024); all.Add(new KeyValuePair<string, IntPtr>(b.ToString(), p)); } Marshal.FreeCoTaskMem(sr); return all;
    }
    // Writes down where every desktop icon is, and puts them back there. The installer's test build uses both.
    public static void Remember(string file) {
        IView2 view = View(); uint flags; view.GetCurrentFolderFlags(out flags); List<string> l = new List<string>(); l.Add("flags\t" + (flags & 0x1005));
        foreach (KeyValuePair<string, IntPtr> k in All(view)) { N.PT p; view.GetItemPosition(k.Value, out p); l.Add(k.Key + "\t" + p.X + "\t" + p.Y); Marshal.FreeCoTaskMem(k.Value); } File.WriteAllLines(file, l.ToArray());
    }
    public static void Restore(string file) {
        Dictionary<string, N.PT> was = new Dictionary<string, N.PT>(StringComparer.OrdinalIgnoreCase); uint flags = 0; foreach (string s in File.ReadAllLines(file)) { string[] p = s.Split('\t'); if (p.Length == 2) flags = uint.Parse(p[1]); else if (p.Length == 3) { N.PT q; q.X = int.Parse(p[1]); q.Y = int.Parse(p[2]); was[p[0]] = q; } }
        IView2 view = View(); view.SetCurrentFolderFlags(5, 0); List<IntPtr> ids = new List<IntPtr>(); List<N.PT> pts = new List<N.PT>(); List<KeyValuePair<string, IntPtr>> all = All(view); foreach (KeyValuePair<string, IntPtr> k in all) { N.PT q; if (was.TryGetValue(k.Key, out q)) { ids.Add(k.Value); pts.Add(q); } }
        if (ids.Count > 0) view.SelectAndPositionItems((uint)ids.Count, ids.ToArray(), pts.ToArray(), 0x80); foreach (KeyValuePair<string, IntPtr> k in all) Marshal.FreeCoTaskMem(k.Value); view.SetCurrentFolderFlags(0x1005, flags);
    }
    public static void Row(string dir, string desktop) {
        IView2 view = View();
        IFolder f; SHGetDesktopFolder(out f);
        int n; view.ItemCount(2, out n); List<KeyValuePair<string, IntPtr>> all = new List<KeyValuePair<string, IntPtr>>();
        IntPtr sr = Marshal.AllocCoTaskMem(600);
        for (int i = 0; i < n; i++) { IntPtr p; view.Item(i, out p); f.GetDisplayNameOf(p, 0, sr); StringBuilder b = new StringBuilder(260); StrRetToBuf(sr, p, b, 260); all.Add(new KeyValuePair<string, IntPtr>(b.ToString(), p)); }
        Marshal.FreeCoTaskMem(sr);
        // dock.txt sets the order, one name per line; anything else goes after it, folders first
        string cfg = Path.Combine(dir, "dock.txt"); List<string> order = new List<string>();
        if (File.Exists(cfg)) foreach (string l in File.ReadAllLines(cfg)) if (l.Trim() != "") order.Add(l.Trim().ToLowerInvariant());
        Func<string, string> key = delegate(string s) { int i = order.IndexOf(s.ToLowerInvariant()); return (i >= 0 ? "0" + i.ToString("D3") : Directory.Exists(Path.Combine(desktop, s)) ? "1" : "2") + s; };
        all.Sort(delegate(KeyValuePair<string, IntPtr> x, KeyValuePair<string, IntPtr> y) { return string.Compare(key(x.Key), key(y.Key), StringComparison.OrdinalIgnoreCase); });
        view.SetCurrentFolderFlags(1 | 4, 0);   // auto arrange and snap to grid off
        N.PT sp; view.GetSpacing(out sp); Rectangle wa = Screen.PrimaryScreen.WorkingArea;
        int step = Math.Max(sp.X, 84), per = Math.Max(1, (wa.Width - 40) / step), rows = (n + per - 1) / per;
        IntPtr[] ids = new IntPtr[n]; N.PT[] pts = new N.PT[n];
        for (int i = 0; i < n; i++) {
            int r = i / per, inRow = Math.Min(per, n - r * per);
            ids[i] = all[i].Value; pts[i].X = wa.Left + (wa.Width - inRow * step) / 2 + i % per * step + (step - 48) / 2; pts[i].Y = wa.Bottom - (rows - r) * 96 - 4;
        }
        view.SelectAndPositionItems((uint)n, ids, pts, 0x80);
        foreach (IntPtr p in ids) Marshal.FreeCoTaskMem(p);
    }
}

static class Program {
    static string dir; static Wall wall; static Panel2 panel; static Dock dock; static WidgetEditor editor; static Gallery gallery; static LayoutsWindow layouts; static Guide guide; static SystemWindow system; static BackWindow back; static Control main; static Toast toast; static Search search; static GameMode game; static SettingsWindow settings; static TodoWindow todo; static Hotkey key; public static string HotkeyName = ""; public static bool GameOn { get { return game != null && game.Active; } } static int beat; static string want, wantOld; static DateTime wantAt; static NotifyIcon tray; static bool userPause, covered, locked, preload = true;
    static Point lastP; static DateTime moved = DateTime.UtcNow; static bool probed = true; static int fails;
    static readonly string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

    public static void Log(Exception e) {
        try { string f = Path.Combine(dir, "log.txt"); if (File.Exists(f) && new FileInfo(f).Length > 100000) File.Delete(f); File.AppendAllText(f, DateTime.Now + " " + e + "\r\n"); } catch { }
    }
    [STAThread] static int Main(string[] args) {
        dir = AppDomain.CurrentDomain.BaseDirectory; Cfg.Load(dir); Todo.Load(dir); Bots.Init(dir); string quit = Path.Combine(dir, "quit.flag");
        if (args.Length > 0 && args[0] == "--compile") { try { Gpu.Compile(dir); return 0; } catch (Exception e) { Log(e); return 1; } }
        if (args.Length > 1 && (args[0] == "--remember" || args[0] == "--restore")) { N.SetProcessDPIAware(); try { if (args[0] == "--remember") Icons.Remember(args[1]); else Icons.Restore(args[1]); return 0; } catch (Exception e) { Log(e); return 1; } }
        if (args.Length > 3 && args[0] == "--import") { Thread w = new Thread(delegate() { Back.Work(args[1], int.Parse(args[2]), int.Parse(args[3])); }); w.SetApartmentState(ApartmentState.MTA); w.Start(); w.Join(); return 0; }
        if (args.Length > 1 && args[0] == "--folders") { ManualResetEvent done = new ManualResetEvent(false); Sorter.SetUp(dir, args[1], delegate(int f, int n) { File.WriteAllText(Path.Combine(dir, "test-folders.txt"), f + " folders, " + n + " shortcuts"); done.Set(); }); done.WaitOne(60000); return 0; }     // tests: use another folder as if it were the desktop
        if (args.Length > 1 && args[0] == "--windows") { N.SetProcessDPIAware(); try { Pictures(args[1]); return 0; } catch (Exception e) { Log(e); return 1; } }
        if (args.Length > 4 && args[0] == "--scenes") { try { Wall.Scenes(dir, args[1], int.Parse(args[2]), int.Parse(args[3]), float.Parse(args[4], System.Globalization.CultureInfo.InvariantCulture), args.Length > 5 ? args[5] : ""); return 0; } catch (Exception e) { Log(e); return 1; } }
        if (args.Length > 0 && args[0] == "--arrange") { N.SetProcessDPIAware(); try { Icons.Row(dir, desktop); return 0; } catch (Exception e) { Log(e); return 1; } }
        for (int i = 0; i + 1 < args.Length; i++) if (args[i] == "--hour") Wall.FixedHour = double.Parse(args[i + 1], System.Globalization.CultureInfo.InvariantCulture);
        if (args.Length > 0 && args[0] == "--panel") { N.PostMessage(N.FindWindow(null, "WaveDesk hotkey"), 0x8004, IntPtr.Zero, IntPtr.Zero); return 0; }
        if (args.Length > 0 && args[0] == "--quit") { IntPtr k = N.FindWindow(null, "WaveDesk hotkey"); if (k != IntPtr.Zero) N.PostMessage(k, 0x8008, IntPtr.Zero, IntPtr.Zero); return 0; }     // used by the installer
        if (args.Length > 0 && args[0] == "--menu") { N.PostMessage(N.FindWindow(null, "WaveDesk hotkey"), 0x8002, IntPtr.Zero, IntPtr.Zero); return 0; }
        if (args.Length > 0 && args[0] == "--shot") { IntPtr k = N.FindWindow(null, "WaveDesk hotkey"); IntPtr r0; N.SendMessageTimeout(k, 0x8001, IntPtr.Zero, IntPtr.Zero, 0, 5000, out r0); return k == IntPtr.Zero ? 1 : 0; }
        Motion.Off = Array.IndexOf(args, "--still") >= 0;
        if (Array.IndexOf(args, "--awake") >= 0) { awake = true; Sorter.Every = 4; GlassWindow.Testing = true; }   // for testing: keep running behind other windows
        if (args.Length > 0 && args[0] == "--ensure") {   // run by a scheduled task: bring WaveDesk back if it stopped, unless you quit it or turned off its start-up
            Mutex o; if (Mutex.TryOpenExisting("WaveDesk.single", out o)) { o.Dispose(); return 0; }
            if (File.Exists(quit) && File.GetLastWriteTimeUtc(quit) > DateTime.UtcNow.AddMilliseconds(-(double)N.GetTickCount64())) return 0;
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run")) if (k == null || k.GetValue("WaveDesk") == null) return 0;
        }
        bool first; Mutex mx = new Mutex(true, "WaveDesk.single", out first);
        if (!first) { try { first = mx.WaitOne(args.Length > 0 && args[0] == "--restart" ? 8000 : 0); } catch (AbandonedMutexException) { first = true; } if (!first) { if (args.Length == 0) N.PostMessage(N.FindWindow(null, "WaveDesk hotkey"), 0x8003, IntPtr.Zero, IntPtr.Zero); return 0; } }
        try { File.Delete(quit); } catch { }
        N.SetProcessDPIAware();
        try { Run(args.Length > 0 && args[0] == "--restart"); } catch (Exception e) { Log(e); if (tray != null) tray.Visible = false; return 1; }
        GC.KeepAlive(mx); return 0;
    }
    static void Relaunch() {   // Explorer restarted or the screen changed: start clean
        tray.Visible = false; Process.Start(Application.ExecutablePath, "--restart"); Environment.Exit(0);
    }
    static void Pictures(string to) {      // --windows folder: a picture of each window in each scene, without opening anything. For checking the design.
        Directory.CreateDirectory(to); Search.Load(desktop); Thread.Sleep(2500); Sys.Read(); Thread.Sleep(300); size = Screen.PrimaryScreen.Bounds.Size; search = new Search(desktop); GuideName(); Widget cd = Widget.Parse("countdown|M|0|0|dark|white|date=2027-02-05&title=Exams"), ck = Widget.Parse("clock|S|0|0|dark|white|");
        foreach (string s in new string[] { "waves", "anime", "gaming", "chill", "lofi" }) { Cfg.Pretend("bg", s); new SettingsWindow().Picture(Path.Combine(to, "settings-" + s + ".png"), delegate(GlassWindow w) { ((SettingsWindow)w).Start(); }); search.Picture(Path.Combine(to, "search-" + s + ".png"), delegate(GlassWindow w) { search.Start(null, null); search.Fill("ga"); }); }
        new BackWindow(dir).Picture(Path.Combine(to, "back.png"), delegate(GlassWindow w) { ((BackWindow)w).Start(false); }); new BackWindow(dir).Picture(Path.Combine(to, "setup.png"), delegate(GlassWindow w) { ((BackWindow)w).Second(); }); new Guide().Picture(Path.Combine(to, "guide.png"), delegate(GlassWindow w) { ((Guide)w).Start(true); }); SystemWindow sy = new SystemWindow(); sy.Picture(Path.Combine(to, "system.png"), delegate(GlassWindow w) { sy.Warm(); sy.Start(); });
        Toast ts = new Toast(); ts.Picture(Path.Combine(to, "toast.png"), delegate(GlassWindow w) { ts.Show("Clock removed"); }); new WidgetEditor().Picture(Path.Combine(to, "editor3.png"), delegate(GlassWindow w) { ((WidgetEditor)w).Edit(Widget.Parse("apps|S|0|0|dark|white|items=a.lnk%09Chrome%0Ab.lnk%09Discord")); }); new WidgetEditor().Picture(Path.Combine(to, "editor4.png"), delegate(GlassWindow w) { ((WidgetEditor)w).Edit(Widget.Parse("instagram|M|0|0|dark|white|")); });
        new GameMode().Picture(Path.Combine(to, "game.png"), delegate(GlassWindow w) { ((GameMode)w).Start(); }); new Gallery().Picture(Path.Combine(to, "gallery.png"), delegate(GlassWindow w) { ((Gallery)w).Start(); }); new TodoWindow().Picture(Path.Combine(to, "todo.png"), delegate(GlassWindow w) { ((TodoWindow)w).Start(); }); new WidgetEditor().Picture(Path.Combine(to, "editor.png"), delegate(GlassWindow w) { ((WidgetEditor)w).Edit(cd); }); new WidgetEditor().Picture(Path.Combine(to, "editor2.png"), delegate(GlassWindow w) { ((WidgetEditor)w).Edit(ck); });
    }
    static void GuideName() { HotkeyName = "Alt + Space"; }
    static void Run(bool again) {
        if (again) Thread.Sleep(3000);
        for (int i = 0; i < 60 && N.FindWindow("Progman", null) == IntPtr.Zero; i++) Thread.Sleep(500);
        Music.Init(dir); wall = new Wall(Screen.PrimaryScreen.Bounds, dir); if (wall.Software) Motion.Off = true; panel = new Panel2();
        IntPtr under = wall.Front; dock = new Dock(dir, desktop, under); dock.Refresh();
        wall.OpenBoard(dir, under, (int)(dock.Plate.Height > 0 ? dock.Plate.Top : Screen.PrimaryScreen.WorkingArea.Bottom - 86));
        search = new Search(desktop); game = new GameMode(); settings = new SettingsWindow(); todo = new TodoWindow(); editor = new WidgetEditor(); gallery = new Gallery(); layouts = new LayoutsWindow(); guide = new Guide(); system = new SystemWindow(); back = new BackWindow(dir); toast = new Toast(); update = new UpdateWindow(); main = new Control(); main.CreateControl(); IntPtr mh = main.Handle; Bots.Warm(desktop); key = new Hotkey(delegate { search.Start(null, null); }); HotkeyName = key.Register(); DeskMenu.Start(key.Handle); Taskbar.Keep(); Media.Start();
        string off = Path.Combine(dir, "dock.off"); UseDock(!File.Exists(off) && Cfg.On("welcomed", false));      // desktop icons stay until the first start has asked

        tray = new NotifyIcon(); tray.Text = "WaveDesk"; tray.Icon = TrayIcon();
        ContextMenuStrip menu = Menus.New(true); Menus.Add(menu, "Search", delegate { search.Start(null, null); }); Menus.Add(menu, "Background and music", OpenBack); Menus.Add(menu, "Add a widget", OpenGallery); Menus.Add(menu, "Layouts", OpenLayouts); Menus.Add(menu, "To-do list", OpenTodo); Menus.Add(menu, "Game mode", OpenGame); Menus.Add(menu, "Settings", OpenSettings); menu.Items.Add(new ToolStripSeparator());
        ToolStripMenuItem pause = new ToolStripMenuItem("Pause animation"); pause.CheckOnClick = true; pause.CheckedChanged += delegate { userPause = pause.Checked; };
        menu.Items.Add(pause); 
        ToolStripMenuItem dk = new ToolStripMenuItem("Glass dock (hides desktop icons)"); dk.CheckOnClick = true; dk.Checked = dock.Visible; dockItem = dk;
        dk.CheckedChanged += delegate { UseDock(dk.Checked); try { if (dk.Checked) File.Delete(off); else File.WriteAllText(off, ""); } catch (Exception e) { Log(e); } };
        menu.Items.Add(dk); menu.Items.Add("Line up desktop icons", null, delegate { try { Icons.Row(dir, desktop); } catch (Exception e) { Log(e); } });
        Menus.Add(menu, "How WaveDesk works", OpenGuide); Menus.Add(menu, "Check for updates", delegate { OpenUpdate(true); }); if (CanGoBack) Menus.Add(menu, "Put my desktop back\u2026", GoBack); menu.Items.Add("Quit WaveDesk", null, delegate { Quit(); });
        foreach (ToolStripItem i in menu.Items) i.ForeColor = Color.White; tray.ContextMenuStrip = menu; tray.Visible = true; tray.MouseClick += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) OpenSettings(); };

        SystemEvents.SessionSwitch += delegate(object s, SessionSwitchEventArgs e) {
            if (e.Reason == SessionSwitchReason.SessionLock) locked = true; if (e.Reason == SessionSwitchReason.SessionUnlock) locked = false; };
        SystemEvents.DisplaySettingsChanged += delegate { Rectangle b = Screen.PrimaryScreen.Bounds; if (b.Size != size) Relaunch(); };
        size = Screen.PrimaryScreen.Bounds.Size;

        System.Windows.Forms.Timer frame = new System.Windows.Forms.Timer(), hover = new System.Windows.Forms.Timer(), check = new System.Windows.Forms.Timer();
        frame.Interval = 28; hover.Interval = 50; check.Interval = 700;
        frame.Tick += delegate {
            if (wall.Software) { if (wall.Lively && frame.Interval > 60) frame.Interval = 60; } else if (wall.Sliding && frame.Interval != 15) frame.Interval = 15; else if (wall.Lively && frame.Interval > 28) frame.Interval = 28;
            bool run = !userPause && !Still && !covered && !locked && wall.Moves;
            if (locked || covered || GameOn || beating || (!run && !wall.Due && !wall.Lively)) return;
            try { wall.Draw(run); fails = 0; } catch (Exception e) { Log(e); if (++fails > 3) Relaunch(); }
        };
        hover.Tick += delegate { try { Hover(); } catch (Exception e) { Log(e); } int pace = panel.Busy || dockMoving ? (wall.Software ? 40 : 15) : covered || locked ? 250 : 40; if (hover.Interval != pace) hover.Interval = pace; };
        check.Tick += delegate {
            if (!N.IsWindow(wall.Handle)) { Relaunch(); return; }
            if (preload && !panel.Busy) try { preload = Panel2.PreloadOne(desktop); } catch (Exception e) { preload = false; Log(e); }
            int pace = preload ? 150 : 700; if (check.Interval != pace) check.Interval = pace;
            if (beat % 4 == 0) Taskbar.Keep(); if (++beat % 6 == 0 && !panel.Busy) try { if (dock.Refresh()) { Plate(); preload = true; } } catch (Exception e) { Log(e); }
            bool full = full2; Music.Quiet(locked || GameOn || full || (Media.Has && Media.Playing)); wall.Watch(covered || locked || GameOn); Media.Rest = (covered || locked || GameOn) && !Music.On; if (!GameOn) Sorter.Tick(dir, desktop); if (!covered && !locked && !GameOn) { Todo.NewDay(); bool we = false, yt = false, ig = false, mu = false; foreach (Widget q in wall.Board) { if (q.Type == "weather") we = true; if (q.Type == "youtube") yt = true; if (q.Type == "instagram") ig = true; if (q.Type == "music") mu = true; } Media.Wanted = mu || Music.On; if (we) Weather.Tick(); if (yt) Channel.Tick();     // nothing is fetched for a widget that isn't there
                 if (ig) Insta.Tick(); int seen = Weather.Version + Channel.Version * 1000; if (weatherSeen != seen) { weatherSeen = seen; settings.Again(); }
                if (beat % 6 == 3 && Cfg.On("dock.dots", true)) ThreadPool.QueueUserWorkItem(delegate { try { Running.Scan(); } catch (Exception e) { Log(e); } }); if (beat % 6 == 5) { dock.Dots(); if (dock.DotsChanged) Plate(); }
            }
            if (!locked && !GameOn) lock (Sorter.News) if (Sorter.News.Count > 0) { string t = Sorter.News.Dequeue(); bool bad = t.StartsWith("!"); tray.ShowBalloonTip(5000, bad ? "Bot stopped" : "New app sorted", t.TrimStart('!'), bad ? ToolTipIcon.Warning : ToolTipIcon.None); preload = true; }
            if (!Cfg.On("welcomed", false) && !full && !locked && !back.Open && ++waited > 4) back.Start(true);
            if (Cfg.On("welcomed", false)) Update.Tick(!covered && !locked && !GameOn && !full && !panel.Busy);
            bool hid = covered; covered = Covered(); if (covered && !awake && panel.Held) panel.Close(); if (hid && !covered) beat = 2;   // desktop is back: refresh the dots soon
            // Every comment here sits above its line: one at the end of a line once swallowed the code after it.
            // Windows' timer moves in steps of about 16 ms, so 28 lands on two steps every time: a steady 30 or so pictures a second. On battery, or when nobody has touched the PC for 3 minutes, half of that.
            int want = SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline || Idle() > 180 ? 60 : 28;
            if (wall.Software) { Ease(); want = Math.Max(want, soft); }
            if (userPause || Still || !wall.Moves) want = 100;
            if (wall.Lively) want = wall.Software ? 60 : 28;
            if (wall.Sliding) want = wall.Software ? 60 : 15;
            if (locked || covered) want = 1000;
            if (frame.Interval != want) frame.Interval = want;
        };
        Update.Start(dir); WatchFull(); frame.Start(); hover.Start(); check.Start();
        Application.Run();
    }
    // Without a graphics card the background may use about a seventh of the processor. This measures what one picture costs and picks the speed to match.
    // Where not even four pictures a second fit, the scene stays still and only the widgets are drawn again. A new background gets a new chance.
    static bool still; static int soft = 125, heavy, framesAt; static double cpuAt; static DateTime softAt = DateTime.MaxValue; static string softFor; static bool Still { get { return still && softFor == Back.Id; } }
    static double Cpu() { using (Process p = Process.GetCurrentProcess()) return p.TotalProcessorTime.TotalMilliseconds; }
    static void Ease() {
        DateTime n = DateTime.UtcNow; if (softFor != Back.Id) { softFor = Back.Id; still = false; soft = 125; heavy = 0; softAt = n.AddSeconds(5); framesAt = -1; return; }
        if (still || userPause || covered || locked || GameOn || !wall.Moves || wall.Sliding || panel.Busy) { framesAt = -1; softAt = n.AddSeconds(1); return; }
        if (n < softAt) return; if (framesAt < 0) { framesAt = wall.Frames; cpuAt = Cpu(); softAt = n.AddSeconds(3); return; }
        double cpu = Cpu(), one = (cpu - cpuAt) / Math.Max(1, wall.Frames - framesAt), fit = 150.0 * Environment.ProcessorCount / Math.Max(1, one); soft = (int)Math.Max(66, Math.Min(250, 1000 / fit)); framesAt = -1; softAt = n;
        if (fit >= 4) heavy = 0; else if (++heavy >= 2) { still = true; if (!Cfg.On("soft.told", false)) { Cfg.Set("soft.told", true); tray.ShowBalloonTip(8000, "Background paused", "This PC has no working graphics card, so WaveDesk keeps the picture still to stay fast.", ToolTipIcon.None); } }
    }
    [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int s);
    // Windows answers this one through the taskbar, so it waits for as long as the taskbar is stuck. On its own thread it can't take the dock with it.
    static volatile bool full2;
    static void WatchFull() { Thread t = new Thread(delegate() { while (true) { try { full2 = Full(); } catch { } Thread.Sleep(700); } }); t.IsBackground = true; t.Start(); }
    // A game, a film or a presentation fills the screen. Windows also says "busy" (2) for an invisible overlay, so then the window in front has to fill the screen too.
    static bool Full() { int s; return SHQueryUserNotificationState(out s) == 0 && Full(s, N.GetForegroundWindow()); }
    static bool Full(int s, IntPtr h) {
        if (s != 2) return s == 3 || s == 4; if (h == IntPtr.Zero || !N.IsWindowVisible(h)) return false; string c = N.Class(h); if (c == "Progman" || c == "WorkerW" || Glassy(h, N.GetWindowLong(h, -20))) return false;
        N.RC r; N.GetWindowRect(h, out r); Rectangle b = Screen.FromHandle(h).Bounds; return r.L <= b.Left && r.T <= b.Top && r.R >= b.Right && r.B >= b.Bottom;
    }
    public static bool FoldersMissing { get { return Sorter.Missing(desktop); } }
    public static void SetUpFolders() { Say("Sorting your apps into folders\u2026"); Sorter.SetUp(dir, desktop, delegate(int f, int n) { OnMain(delegate { dock.Refresh(); Plate(); preload = true; Say(f == 0 ? "No folders were needed" : n + " apps sorted into " + f + " new folders"); }); }); }
    static void Shell(string s) { try { Process.Start(new ProcessStartInfo(s) { UseShellExecute = true }); } catch (Exception e) { Log(e); } }
    // The test installer saves how the desktop was. Only then is there a way back to offer.
    static bool CanGoBack { get { return File.Exists(Path.Combine(dir, "before\\icons.txt")) && File.Exists(Path.Combine(dir, "uninstall.exe")); } }
    static void GoBack() { Process.Start(new ProcessStartInfo(Path.Combine(dir, "uninstall.exe"), "/revert") { UseShellExecute = false, WorkingDirectory = Path.GetTempPath() }); }
    public static void RightClick(Point p) {      // a right-click on the empty desktop
        Did("menu");
        ContextMenuStrip m = Menus.New(); ToolStripMenuItem b = Menus.Sub(m, "Background"); foreach (Back.Kind k0 in Back.All) { Back.Kind k = k0; if ((k.Id == "picture" || k.Id == "video") && !File.Exists(Cfg.Get("bg." + k.Id, ""))) continue; Menus.AddTo(b, (k.Id == Back.Id ? "\u2022 " : "") + k.Name, delegate { UseBackground(k.Id); }); } Menus.AddTo(b, "More\u2026", OpenBack);
        Menus.Add(m, Music.On ? "Turn music off" : "Turn music on", delegate { Music.On = !Music.On; }); Menus.Add(m, "Add a widget", OpenGallery); ToolStripMenuItem l = Menus.Sub(m, "Layouts"); foreach (Sets.Set s0 in Sets.All) { Sets.Set s = s0; Menus.AddTo(l, (wall.Showing(s) ? "\u2022 " : "") + s.Name, delegate { wall.Use(s); }); } if (wall.Layouts().Count > 0) l.DropDownItems.Add(new ToolStripSeparator()); foreach (string n0 in wall.Layouts()) { string n = n0; Menus.AddTo(l, (wall.Showing(n) ? "\u2022 " : "") + n, delegate { wall.UseLayout(n); }); } l.DropDownItems.Add(new ToolStripSeparator()); if (wall.UndoCount > 0) Menus.AddTo(l, "Undo last change", wall.Undo); Menus.AddTo(l, "Save or manage\u2026", OpenLayouts); Menus.Add(m, "To-do list", OpenTodo);
        m.Items.Add(new ToolStripSeparator()); Menus.Add(m, "Open desktop folder", delegate { Shell(desktop); }); Menus.Add(m, "Display settings", delegate { Shell("ms-settings:display"); }); m.Items.Add(new ToolStripSeparator()); Menus.Add(m, "WaveDesk settings", OpenSettings); if (CanGoBack) Menus.Add(m, "Put my desktop back\u2026", GoBack); Menus.Add(m, "Windows menu", delegate { DeskMenu.Windows(p); }); Menus.Pop(m);
    }
    static UpdateWindow update; public static void OpenUpdate(bool ask) { update.Start(ask); } public static void OpenPage(string u) { Shell(u); }
    public static void OnMain(Action a) { main.BeginInvoke(a); } public static void OpenBack() { back.Start(false); } public static void TakeVideo(string f) { back.Take(f); }
    static ToolStripMenuItem dockItem;
    public static bool DockOn { get { return dock != null && dock.Visible; } set { UseDock(value); string off = Path.Combine(dir, "dock.off"); try { if (value) File.Delete(off); else File.WriteAllText(off, ""); } catch (Exception e) { Log(e); } if (dockItem != null && dockItem.Checked != value) dockItem.Checked = value; } }
    public static bool Boot { get { using (RegistryKey k = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run")) return k != null && k.GetValue("WaveDesk") != null; } set { using (RegistryKey k = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run")) if (value) k.SetValue("WaveDesk", "\"" + Application.ExecutablePath + "\""); else k.DeleteValue("WaveDesk", false); } }
    public static void UseBackground(string id) { Cfg.Set("bg", id); Back.Status = ""; wall.Background(); Music.Sync(); } public static Size Screen0 { get { return size; } }
    static Size size; static bool dockMoving, awake; static int weatherSeen, waited;
    public static void OpenGame() { game.Start(); } public static void OpenSettings() { settings.Start(); } public static void OpenTodo() { todo.Start(); } 
    public static void EditWidget(Widget w) { editor.Edit(w); } public static void OpenGallery() { gallery.Start(); } public static void OpenLayouts() { layouts.Start(); } public static Wall Desk { get { return wall; } } public static void Changed(Widget w) { wall.Changed(w); } public static bool Resize(Widget w, string s) { return wall.Resize(w, s); } public static void Drop(Widget w) { wall.Remove(w); } public static void ResetWidgets() { wall.Reset(); }
    public static void OpenGuide() { guide.Start(false); } public static void LastStep() { OnMain(OpenTour); }
    static TourWindow tour; static NewsWindow news; public static void OpenTour() { if (tour == null) tour = new TourWindow(); tour.Start(); } public static void Did(string what) { if (tour != null) tour.Did(what); }
    public static bool OpenNews(string since) { if (news == null) news = new NewsWindow(dir); return news.Start(since); }
    public static void OpenSystem() { system.Start(); }
    public static bool Clicked; public static void OpenSearch() { search.Start(null, null); }
    public static void Offer(string s) { if (toast != null) toast.Show(s); }
    public static void HoldPanel(string f, Rectangle r) { N.GetAsyncKeyState(1); if (panel.Open && panel.Held && panel.Folder == f) { panel.Close(); return; } if (!panel.Open || panel.Folder != f) panel.Show(f, r); panel.Held = true; }
    public static void Quit() { try { File.WriteAllText(Path.Combine(dir, "quit.flag"), ""); } catch { } tray.Visible = false; Taskbar.Back(); wall.Away(); if (dock.Visible) try { Icons.ShowIcons(true); } catch (Exception e) { Log(e); } Application.Exit(); }
    public static void Say(string s) { tray.ShowBalloonTip(4000, "WaveDesk", s, ToolTipIcon.None); }
    public static void AddWidget(string type) { Widget w = wall.Add(type); if (w == null) Say("There's no room left. Remove or shrink a widget first."); else if (w.Info.Fields.Length + w.Info.Styles.Length > 0 || type == "photo" || type == "apps") editor.Edit(w); }
    public static void TestPanel() { panel.Pinned = true; panel.Show(Path.Combine(desktop, "Bots"), new Rectangle(460, 620, 60, 90)); }   // --panel
    public static void Bench() { wall.Bench(dir); }
    public static void Report() {   // tests, only with --awake: write down what is playing, and take in a video named in test-video.txt
        if (!awake) return; string ts = Path.Combine(dir, "test-set.txt"); if (File.Exists(ts)) { string sn = File.ReadAllText(ts).Trim(); File.Delete(ts); foreach (Sets.Set q in Sets.All) if (q.Name == sn) wall.Use(q); } string v = Path.Combine(dir, "test-video.txt"); if (File.Exists(v)) { string f = File.ReadAllText(v).Trim(); File.Delete(v); TakeVideo(f); }
        File.WriteAllText(Path.Combine(dir, "test-state.txt"), "background " + Back.Id + ", software " + wall.Software + " still " + Still + " pause " + soft + " ms, " + wall.About + ", music " + Music.On + " at " + Music.Time.ToString("0.0") + " s, level " + Music.Level.ToString("0.000") + ", from video " + Music.FromVideo + ", busy " + Back.Busy + " " + Back.Done + "%, status: " + Back.Status + Music.Status + "\r\ntour " + (tour == null ? "closed" : tour.Where) + "\r\nheld " + dock.Held + "\r\n" + dock.Order);
    }
    public static void DockMenu() { dock.TestMenu(); }
    public static void Shot() {   // WaveDesk's own picture of itself: wallpaper, dock, tiles and any open WaveDesk window
        Running.Scan(); dock.Dots(); Plate(); if (!awake) wall.Touch(); wall.Draw(true); using (Bitmap b = wall.Picture()) { using (Graphics g = Graphics.FromImage(b)) { panel.PaintOn(g); search.PaintOn(g); game.PaintOn(g); settings.PaintOn(g); todo.PaintOn(g); editor.PaintOn(g); gallery.PaintOn(g); layouts.PaintOn(g); guide.PaintOn(g); system.PaintOn(g); back.PaintOn(g); update.PaintOn(g); toast.PaintOn(g); } b.Save(Path.Combine(dir, "shot.png")); }
    }
    public static void Pick(string title, Action<Search.Entry> then) { search.Start(title, then); }
    public static void GameChanged() { dock.Dots(); Plate(); wall.Touch(); wall.Draw(false); }
    public static void SettingsChanged() { dock.Refresh(); dock.Dots(); Plate(); wall.Touch(); }

    static void UseDock(bool on) {
        try { Icons.ShowIcons(!on); } catch (Exception e) { Log(e); }
        dock.Show(on); Plate();
    }
    static void Plate() { wall.SetDock(dock); }
    public static void DockLift() { want = null; if (panel.Open) panel.Close(); }
    public static void DockTouched() { if (dock != null && main != null && !beating && !GameOn) try { DockStep(Fake ?? Cursor.Position); } catch (Exception e) { Log(e); } }      // no waiting for the next look at the mouse

    static bool Covered() {   // is something maximised or full screen on top of the desktop?
        if (ScreenOff) return true; if (awake) return false; Rectangle wa = Screen.PrimaryScreen.WorkingArea; bool hit = false; int left = GX * GY; Array.Clear(seen, 0, seen.Length); IntPtr desk = N.GetAncestor(wall.Front, 2);
        // Whatever else is open: with the mouse on the desktop, somebody can see it.
        N.PT at; if (N.GetCursorPos(out at) && N.GetAncestor(N.WindowFromPoint(at), 2) == desk) return false;
        N.EnumWindows(delegate(IntPtr h, IntPtr l) {
            // Windows go from front to back, so anything after the desktop is behind it. After Windows + D that is where a full-screen game sits.
            if (h == desk) return false;
            if (!N.IsWindowVisible(h) || N.IsIconic(h)) return true;
            N.RC r; N.GetWindowRect(h, out r);
            bool full = r.L <= wa.Left && r.T <= wa.Top && r.R >= wa.Right && r.B >= wa.Bottom; int ex = N.GetWindowLong(h, -20);
            if ((!full && (ex & 0x80000) != 0) || Glassy(h, ex)) return true;
            int cloak; if (N.DwmGetWindowAttribute(h, 14, out cloak, 4) == 0 && cloak != 0) return true;
            string c = N.Class(h); if (c == "Progman" || c == "WorkerW") return true;
            if (full) { hit = true; return false; }
            N.RC v; if (N.DwmGetWindowAttribute(h, 9, out v, 16) == 0) r = v;      // without the invisible resize border
            left -= Hide(r, wa); hit = left == 0; return !hit; }, IntPtr.Zero);
        return hit;
    }
    // Overlays (NVIDIA, recording and chat tools) keep an invisible window over the whole screen. The desktop shows through it, so it covers nothing.
    static bool Glassy(IntPtr h, int ex) {
        if ((ex & 0x20) != 0) return true; if ((ex & 0x80000) == 0) return false; if ((ex & 0x08000080) != 0) return true;
        uint key, f; byte alpha; return !N.GetLayeredWindowAttributes(h, out key, out alpha, out f) || (f & 1) != 0 || ((f & 2) != 0 && alpha < 250);
    }
    const int GX = 40, GY = 24; static readonly bool[,] seen = new bool[GX, GY];   // several windows side by side can hide the desktop too: a grid of points finds out
    static int Hide(N.RC r, Rectangle wa) {   // how many more points this window hides
        int n = 0; for (int i = 0; i < GX; i++) { int x = wa.Left + (wa.Width - 1) * i / (GX - 1); if (x < r.L || x >= r.R) continue; for (int j = 0; j < GY; j++) { int y = wa.Top + (wa.Height - 1) * j / (GY - 1); if (y >= r.T && y < r.B && !seen[i, j]) { seen[i, j] = true; n++; } } } return n;
    }
    public static bool ScreenOff;
    static double Idle() { N.LII l = new N.LII(); l.Size = 8; return N.GetLastInputInfo(ref l) ? (uint)(Environment.TickCount - (int)l.Time) / 1000.0 : 0; }
    public static Point? Fake; public static bool FakeDown;   // tests can pretend where the mouse is and what is held (only with --awake)
    public static void Pretend(int what, long at) { if (!awake) return; if ((what & 4) != 0) Fake = null; else Fake = new Point((short)(at & 0xffff), (short)((at >> 16) & 0xffff)); FakeDown = (what & 1) != 0; GlassWindow.FakeCtrl = (what & 2) != 0; }
    // While the dock moves it follows the screen's own refresh. A timer can only do steps of 16 ms, and often misses one.
    static volatile bool beating, queued; static bool held; static readonly AutoResetEvent go = new AutoResetEvent(false); static Thread pulse; [DllImport("dwmapi.dll")] static extern int DwmFlush();
    static void DockStep(Point p) {
        bool moving = dock.Tick(p, held); dockMoving = moving; if (moving) { Plate(); if (!locked && !covered) wall.DrawDock(dock.Reach, !userPause && !Still && wall.Moves); }
        if (moving == beating || (wall.Software && !awake)) return; beating = moving; if (!moving) return;
        if (pulse == null) { pulse = new Thread(Pulse); pulse.IsBackground = true; pulse.Start(); } go.Set();
    }
    static void Pulse() {
        while (true) {
            if (!beating) go.WaitOne(); if (DwmFlush() != 0) Thread.Sleep(15); if (!beating || queued) continue; queued = true;
            try { main.BeginInvoke((Action)delegate { queued = false; if (!beating) return; try { DockStep(Fake ?? Cursor.Position); } catch (Exception e) { beating = false; Log(e); } }); } catch (InvalidOperationException) { return; }
        }
    }
    static void Hover() {
        N.PT q; if (!N.GetCursorPos(out q)) return; Point p = Fake ?? new Point(q.X, q.Y);
        int left = N.GetAsyncKeyState(1); bool down = (left & 0x8000) != 0; Clicked = down || (left & 1) != 0;      // the low bit means: pressed since we last asked
        DeskMenu.Listen(!covered && !locked && !GameOn && !awake && Cfg.On("desk.menu", true) && DeskMenu.Desktop(N.WindowFromPoint(q)));
        Rectangle src = panel.Source; RectangleF plate = dock.Plate; bool keep = !dock.Carrying && panel.Open && dock.Visible && src.Bottom >= plate.Bottom - 2;
        held = keep; if (!beating) DockStep(p);
        panel.Tick(p);
        if (dock.Visible) {   // hovering a folder in the dock opens its panel after a short rest
            string f = dock.HotFolder; if (f != wantOld) { wantOld = want = f; wantAt = DateTime.UtcNow; }
            bool pressed = down;
            if (want != null && !pressed && !panel.Pinned && !panel.Held && (DateTime.UtcNow - wantAt).TotalMilliseconds > (panel.Open ? 70 : 130)) { want = null; if (!panel.Open || panel.Folder != f) panel.Show(f, dock.HotRect); }
        }
        if (p != lastP) { lastP = p; moved = DateTime.UtcNow; probed = false; return; }
        if (probed || (DateTime.UtcNow - moved).TotalMilliseconds < 90) return;
        probed = true;
        if (down || (N.GetAsyncKeyState(2) & 0x8000) != 0) return;
        IntPtr h = N.WindowFromPoint(q); if (N.Class(h) != "SysListView32") return;
        string root = N.Class(N.GetAncestor(h, 2)); if (root != "Progman" && root != "WorkerW") return;
        Accessibility.IAccessible acc; object child;
        if (N.AccessibleObjectFromPoint(q, out acc, out child) != 0 || acc == null) return;
        try {
            if (!(child is int) || (int)child == 0) return;
            string name = acc.get_accName(child); if (string.IsNullOrEmpty(name) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return;
            string path = Path.Combine(desktop, name); if (!Directory.Exists(path) || (panel.Open && panel.Folder == path)) return;
            int x, y, w, ht; acc.accLocation(out x, out y, out w, out ht, child);
            panel.Show(path, new Rectangle(x, y, w, ht));
        } finally { Marshal.ReleaseComObject(acc); }
    }
    static Icon TrayIcon() {
        using (Bitmap b = new Bitmap(32, 32)) using (Graphics g = Graphics.FromImage(b)) {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (LinearGradientBrush l = new LinearGradientBrush(new Rectangle(0, 0, 32, 32), Color.FromArgb(240, 100, 150), Color.FromArgb(70, 70, 220), 60f)) g.FillEllipse(l, 1, 1, 30, 30);
            using (Pen p = new Pen(Color.White, 3)) g.DrawBezier(p, 6, 19, 12, 8, 19, 26, 26, 14);
            return Icon.FromHandle(b.GetHicon());
        }
    }
}
