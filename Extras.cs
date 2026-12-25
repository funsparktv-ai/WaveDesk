// Small shared pieces: extra Windows calls, the invisible mouse catcher, dark menus, the hotkey, the Recycle Bin.
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

static partial class N {
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("kernel32.dll")] public static extern ulong GetTickCount64();
    [DllImport("user32.dll")] public static extern IntPtr SetFocus(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr SetCapture(IntPtr h);
    [DllImport("user32.dll")] public static extern bool ReleaseCapture();
    [DllImport("user32.dll")] public static extern bool LockWorkStation();
    [DllImport("user32.dll")] public static extern int GetWindowTextLength(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint id);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint key);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct FOP { public IntPtr Wnd; public uint Func; [MarshalAs(UnmanagedType.LPWStr)] public string From; [MarshalAs(UnmanagedType.LPWStr)] public string To; public ushort Flags; public bool Aborted; public IntPtr Map; [MarshalAs(UnmanagedType.LPWStr)] public string Title; }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHFileOperation(ref FOP o);
    public static bool Recycle(string path) { FOP o = new FOP(); o.Func = 3; o.From = path + "\0\0"; o.Flags = 0x40 | 0x10 | 0x4 | 0x400; return SHFileOperation(ref o) == 0; }   // Recycle Bin, quiet
}

// The wallpaper draws everything, so the parts you can click are covered by one of these: a window you can't see.
class Catch : Control {
    readonly IntPtr parent; public Action<Point, bool> Hit; public Action<Point, string[]> Dropped; public Func<Point, bool> CanDrop;
    public Catch(string name, IntPtr parent, bool drops) { Text = name; this.parent = parent; SetStyle(ControlStyles.Selectable, false); BackColor = Color.Black; AllowDrop = drops; CreateHandle(); N.ShowWindow(Handle, 0); }
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.Parent = parent; c.Style = 0x40000000; c.ExStyle = 0x80000 | 0x08000000; return c; } }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); N.SetLayeredWindowAttributes(Handle, 0, 1, 2); }
    public Action<Point> Dragging; public Action DragDone; Point down; bool held, drag;
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left && Dragging != null) { down = PointToScreen(e.Location); held = true; drag = false; } }
    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (!held) return; Point p = Cursor.Position; if (!drag && Math.Abs(p.X - down.X) + Math.Abs(p.Y - down.Y) > 7) { drag = true; Dragging(down); } if (drag) Dragging(p); }
    public Action<bool> Hovered; protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); if (Hovered != null) Hovered(true); } protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); if (Hovered != null) Hovered(false); }
    protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if (drag) { drag = held = false; DragDone(); } }
    public void Place(Rectangle r) { if (r.Width <= 0) N.ShowWindow(Handle, 0); else N.SetWindowPos(Handle, IntPtr.Zero, r.X, r.Y, r.Width, r.Height, 0x10 | 0x40); }
    protected override void WndProc(ref Message m) {
        if (m.Msg == 0x21) { m.Result = (IntPtr)3; return; }                    // never take focus
        if (m.Msg == 0x20) { Cursor.Current = Cursors.Arrow; m.Result = (IntPtr)1; return; }
        base.WndProc(ref m);
    }
    protected override void OnMouseUp(MouseEventArgs e) { bool was = drag; held = drag = false; base.OnMouseUp(e); try { if (was) { DragDone(); return; } if (Hit != null && (e.Button == MouseButtons.Left || e.Button == MouseButtons.Right)) Hit(e.Location, e.Button == MouseButtons.Right); } catch (Exception x) { Program.Log(x); } }
    protected override void OnDragOver(DragEventArgs e) { e.Effect = CanDrop != null && CanDrop(PointToClient(new Point(e.X, e.Y))) && e.Data.GetDataPresent(DataFormats.FileDrop) ? ((e.AllowedEffect & DragDropEffects.Link) != 0 ? DragDropEffects.Link : DragDropEffects.Copy) : DragDropEffects.None; }
    protected override void OnDragDrop(DragEventArgs e) { try { string[] f = e.Data.GetData(DataFormats.FileDrop) as string[]; if (f != null && Dropped != null) Dropped(PointToClient(new Point(e.X, e.Y)), f); } catch (Exception x) { Program.Log(x); } }
}

class Hotkey : NativeWindow {
    readonly Action hit; public Hotkey(Action hit) { this.hit = hit; CreateParams c = new CreateParams(); c.Caption = "WaveDesk hotkey"; CreateHandle(c); Guid screen = new Guid("6fe69556-704a-47a0-8f24-c28d936fda47"); N.RegisterPowerSettingNotification(Handle, ref screen, 0); }
    public string Register() { if (N.RegisterHotKey(Handle, 1, 0x4001, 0x20)) return "Alt + Space"; if (N.RegisterHotKey(Handle, 1, 0x4002, 0x20)) return "Ctrl + Space"; return "not available, another app uses Alt + Space and Ctrl + Space"; }
    protected override void WndProc(ref Message m) { try { if (m.Msg == 0x218 && (int)m.WParam == 0x8013) Program.ScreenOff = Marshal.ReadInt32(m.LParam, 20) == 0;     // the screen turned off or on
        if (m.Msg == 0x312) { hit(); return; } if (m.Msg == 0x8001) { Program.Shot(); return; } if (m.Msg == 0x8006) { Program.Bench(); return; } if (m.Msg == 0x8009) { long at = m.LParam.ToInt64(); Program.RightClick(new Point((short)(at & 0xffff), (short)((at >> 16) & 0xffff))); return; } if (m.Msg == 0x8008) { Program.Quit(); return; } if (m.Msg == 0x8007) { Program.Report(); return; } if (m.Msg == 0x8002) { Program.DockMenu(); return; } if (m.Msg == 0x8005) { Program.Pretend((int)m.WParam, m.LParam.ToInt64()); return; } if (m.Msg == 0x8004) { Program.TestPanel(); return; } if (m.Msg == 0x8003) { Program.OpenSettings(); return; } } catch (Exception x) { Program.Log(x); return; } base.WndProc(ref m); }
}

// WaveDesk's own menu on the empty desktop. It listens for right-clicks only while the mouse is over the desktop, so games and other apps never notice it.
static class DeskMenu {
    [StructLayout(LayoutKind.Sequential)] struct INFO { public N.PT P; public uint Data, Flags, Time; public IntPtr Extra; } [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr H; public uint M; public IntPtr W, L; public uint T; public N.PT P; }
    delegate IntPtr Proc(int n, IntPtr w, IntPtr l); [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id, Proc p, IntPtr m, uint t); [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h); [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int n, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId(); [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string n); [DllImport("user32.dll")] static extern bool PostThreadMessage(uint t, uint m, IntPtr w, IntPtr l); [DllImport("user32.dll")] static extern int GetMessage(out MSG m, IntPtr h, uint a, uint b); [DllImport("user32.dll")] static extern void mouse_event(uint f, int x, int y, uint d, IntPtr e); [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    static uint thread; static IntPtr hook, tell; static readonly Proc keep = Seen; static bool on, took; static int until;
    public static void Start(IntPtr w) { tell = w; System.Threading.Thread t = new System.Threading.Thread(delegate() { thread = GetCurrentThreadId(); MSG m; while (GetMessage(out m, IntPtr.Zero, 0, 0) > 0) { if (m.M == 0x401 && hook == IntPtr.Zero) hook = SetWindowsHookEx(14, keep, GetModuleHandle(null), 0); if (m.M == 0x402 && hook != IntPtr.Zero && !took) { UnhookWindowsHookEx(hook); hook = IntPtr.Zero; } } }); t.IsBackground = true; t.SetApartmentState(System.Threading.ApartmentState.STA); t.Start(); }
    public static void Listen(bool b) { if (b == on || thread == 0) return; on = b; PostThreadMessage(thread, b ? 0x401u : 0x402u, IntPtr.Zero, IntPtr.Zero); }
    public static bool Desktop(IntPtr h) { string c = N.Class(h); if (c != "SHELLDLL_DefView" && c != "SysListView32" && c != "Progman" && c != "WorkerW") return false; string r = N.Class(N.GetAncestor(h, 2)); return r == "Progman" || r == "WorkerW"; }
    static bool Icon(N.PT p, IntPtr h) {     // when the normal icons are showing, a right-click on one of them still belongs to Windows
        if (N.Class(h) != "SysListView32") return false; Accessibility.IAccessible a; object c; if (N.AccessibleObjectFromPoint(p, out a, out c) != 0 || a == null) return false; try { return c is int && (int)c != 0; } finally { Marshal.ReleaseComObject(a); }
    }
    static IntPtr Seen(int n, IntPtr w, IntPtr l) {
        try { if (n >= 0 && ((int)w == 0x204 || (int)w == 0x205) && unchecked(Environment.TickCount - until) > 0) {
            INFO i = (INFO)Marshal.PtrToStructure(l, typeof(INFO)); if ((int)w == 0x204) { IntPtr h = N.WindowFromPoint(i.P); took = Desktop(h) && (N.GetAsyncKeyState(0x10) & 0x8000) == 0 && !Icon(i.P, h); if (took) return (IntPtr)1; }
            else if (took) { took = false; N.PostMessage(tell, 0x8009, IntPtr.Zero, (IntPtr)((i.P.Y << 16) | (i.P.X & 0xffff))); return (IntPtr)1; } } } catch { took = false; }
        return CallNextHookEx(hook, n, w, l);
    }
    public static void Windows(Point p) { until = Environment.TickCount + 700; SetCursorPos(p.X, p.Y); mouse_event(8, 0, 0, 0, IntPtr.Zero); mouse_event(16, 0, 0, 0, IntPtr.Zero); }      // the normal menu, at the same place
}

// A clear taskbar with bright icons. Windows has no setting for it. On Windows 11 native/taskbar.dll is loaded into Explorer through XAML Diagnostics, Windows' own door for tools. On Windows 10 see Older.
static class Taskbar {
    static readonly Guid Id = new Guid("5b1f6a0e-3c74-4e0b-9d52-7a1e660fd242"); [DllImport("Windows.UI.Xaml.dll", CharSet = CharSet.Unicode)] static extern int InitializeXamlDiagnosticsEx(string end, uint pid, string x, string dll, Guid c, string init);
    static IntPtr bar; static int tries; static volatile bool busy; static DateTime again; static int sent = -1; static IntPtr heard; public static bool Broken { get { return tries >= 3; } }
    public static float Level { get { return Cfg.Num("taskbar", 0); } set { Cfg.Set("taskbar", (float)Math.Round(value, 2)); tries = 0; again = DateTime.MinValue; Keep(); } }
    static IntPtr Ear(IntPtr after) { return N.FindWindowEx((IntPtr)(-3), after, "WaveDeskClearTaskbar", null); }
    static void Tell(int solid) { IntPtr h = Ear(IntPtr.Zero); if (h == heard && solid == sent) return; heard = h; sent = solid; for (; h != IntPtr.Zero; h = Ear(h)) N.PostMessage(h, 0x8001, (IntPtr)solid, IntPtr.Zero); }
    public static void Keep() {      // Explorer starts fresh now and then, so this looks again every few seconds
        float v = Level; if (Ten) { Older(v); return; } if (v < 0.03f) { Back(); return; } if (Ear(IntPtr.Zero) != IntPtr.Zero) { tries = 0; Tell((int)Math.Round(100 * (1 - Math.Min(1, v)))); return; }
        IntPtr h = N.FindWindow("Shell_TrayWnd", null); if (h == IntPtr.Zero || busy || DateTime.UtcNow < again) return; if (h != bar) { bar = h; tries = 0; } if (tries >= 3) return; tries++; again = DateTime.UtcNow.AddSeconds(6); busy = true; uint pid; N.GetWindowThreadProcessId(h, out pid);
        string dll = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "native\\taskbar.dll"); System.Threading.ThreadPool.QueueUserWorkItem(delegate { try { int r = 0; for (int i = 1; i < 6; i++) { r = InitializeXamlDiagnosticsEx("VisualDiagConnection" + i, pid, null, dll, Id, null); if (r != unchecked((int)0x80070490)) break; } if (r < 0) Program.Log(new Exception("taskbar 0x" + r.ToString("X8"))); } catch (Exception e) { tries = 3; Program.Log(e); } busy = false; });
    }
    // Windows 10 draws its taskbar the older way, which the system can make see-through by itself. Explorer puts its own look back now and then (when Start opens, for one), so this repeats.
    public static readonly bool Ten = Environment.OSVersion.Version.Build < 22000;
    [StructLayout(LayoutKind.Sequential)] struct Accent { public int State, Flags, Colour, Animation; } [StructLayout(LayoutKind.Sequential)] struct Composition { public int Attribute; public IntPtr Data; public int Size; }
    [DllImport("user32.dll")] static extern int SetWindowCompositionAttribute(IntPtr h, ref Composition c); static System.Windows.Forms.Timer paint; static bool cleared;
    static System.Collections.Generic.IEnumerable<IntPtr> Bars() { IntPtr h = N.FindWindow("Shell_TrayWnd", null); if (h != IntPtr.Zero) yield return h; for (h = N.FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Shell_SecondaryTrayWnd", null); h != IntPtr.Zero; h = N.FindWindowEx(IntPtr.Zero, h, "Shell_SecondaryTrayWnd", null)) yield return h; }
    static void Older(float v) {
        if (v < 0.03f) { if (paint != null) paint.Stop(); if (cleared) { cleared = false; foreach (IntPtr h in Bars()) N.PostMessage(h, 0x031E, (IntPtr)1, IntPtr.Zero); } return; }      // asks Explorer to draw its own look again
        if (paint == null) { paint = new System.Windows.Forms.Timer(); paint.Interval = 250; paint.Tick += delegate { Older(Level); }; } if (!paint.Enabled) paint.Start(); cleared = true;
        Accent a = new Accent(); a.State = 2; a.Flags = 2; a.Colour = (int)Math.Round(255 * (1 - Math.Min(1, v))) << 24 | 0x181010; IntPtr m = Marshal.AllocHGlobal(16); try { Marshal.StructureToPtr(a, m, false); Composition c = new Composition(); c.Attribute = 19; c.Data = m; c.Size = 16; foreach (IntPtr h in Bars()) SetWindowCompositionAttribute(h, ref c); } finally { Marshal.FreeHGlobal(m); }
    }
    public static void Back() { if (Ten) { Older(0); return; } if (Ear(IntPtr.Zero) != IntPtr.Zero) Tell(100); }
}

static class Menus {
    class Dark : ProfessionalColorTable {
        static readonly Color Bg = Look.Raised, Hi = Look.Lit, Line = Look.Track;
        public override Color ToolStripDropDownBackground { get { return Bg; } } public override Color ImageMarginGradientBegin { get { return Bg; } } public override Color ImageMarginGradientMiddle { get { return Bg; } } public override Color ImageMarginGradientEnd { get { return Bg; } }
        public override Color MenuBorder { get { return Bg; } } public override Color MenuItemBorder { get { return Hi; } } public override Color MenuItemSelected { get { return Hi; } } public override Color MenuItemSelectedGradientBegin { get { return Hi; } } public override Color MenuItemSelectedGradientEnd { get { return Hi; } }
        public override Color SeparatorDark { get { return Line; } } public override Color SeparatorLight { get { return Line; } } public override Color CheckBackground { get { return Hi; } } public override Color CheckSelectedBackground { get { return Hi; } } public override Color ButtonSelectedBorder { get { return Hi; } }
    }
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int s);
    class Painter : ToolStripProfessionalRenderer {
        public Painter() : base(new Dark()) { RoundedEdges = false; }
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e) { e.ArrowColor = Look.Dim; base.OnRenderArrow(e); }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) { e.TextRectangle = new Rectangle(e.TextRectangle.X, 0, e.TextRectangle.Width, e.Item.Height); e.TextFormat = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine; base.OnRenderItemText(e); }
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e) {
            if (!e.Item.Selected || !e.Item.Enabled) return; e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (System.Drawing.Drawing2D.GraphicsPath p = Panel2.Round(new RectangleF(5 - e.Item.Bounds.X, 1, e.ToolStrip.Width - 11, e.Item.Height - 2), 7)) using (Brush b = new SolidBrush(Look.Lit)) e.Graphics.FillPath(b, p);
        }
    }
    public static void Style(ToolStripDropDownMenu m, bool margin) {
        m.Renderer = new Painter(); m.ForeColor = Color.White; m.Font = new Font("Segoe UI", 10f); m.ShowImageMargin = margin; m.Padding = new Padding(3, 7, 3, 7);
        EventHandler round = delegate { int v = 2; DwmSetWindowAttribute(m.Handle, 33, ref v, 4); v = 0x00B4786A; DwmSetWindowAttribute(m.Handle, 34, ref v, 4); }; m.HandleCreated += round; if (m.IsHandleCreated) round(null, null);
        m.Opening += delegate { foreach (ToolStripItem i in m.Items) { i.ForeColor = Color.White; if (i is ToolStripMenuItem) i.Padding = new Padding(4, 5, 10, 5); } };
    }
    public static ContextMenuStrip New() { return New(false); }
    public static ContextMenuStrip New(bool margin) { ContextMenuStrip m = new ContextMenuStrip(); Style(m, margin); return m; }
    public static void Add(ContextMenuStrip m, string s, Action a) { ToolStripItem i = m.Items.Add(s, null, delegate { try { a(); } catch (Exception e) { Program.Log(e); } }); i.ForeColor = Color.White; }
    public static ToolStripMenuItem Sub(ContextMenuStrip m, string s) { ToolStripMenuItem i = new ToolStripMenuItem(s); i.ForeColor = Color.White; Style((ToolStripDropDownMenu)i.DropDown, false); m.Items.Add(i); return i; }
    public static void AddTo(ToolStripMenuItem p, string s, Action a) { ToolStripItem i = p.DropDownItems.Add(s, null, delegate { try { a(); } catch (Exception e) { Program.Log(e); } }); i.ForeColor = Color.White; }
    public static void Pop(ContextMenuStrip m) { m.Closed += delegate { m.BeginInvoke((MethodInvoker)delegate { m.Dispose(); }); }; IntPtr h = m.Handle; N.SetForegroundWindow(h); m.Show(Cursor.Position); N.SetForegroundWindow(m.Handle); }
}
