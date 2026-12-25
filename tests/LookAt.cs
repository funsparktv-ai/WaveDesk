// Pictures of the windows that show widget sets, for a small and a large screen, without opening anything. LookAt.exe <folder>
using System; using System.Collections.Generic; using System.IO; using System.Reflection; using System.Windows.Forms;
static class LookAt {
    const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static void Set(object o, Type t, string f, object v) { t.GetField(f, All).SetValue(o, v); }
    [STAThread] static void Main(string[] a) {
        N.SetProcessDPIAware(); string dir = AppDomain.CurrentDomain.BaseDirectory, to = a[0], shelf = Path.Combine(Path.GetTempPath(), "wavedesk-look"); if (Directory.Exists(shelf)) Directory.Delete(shelf, true); Directory.CreateDirectory(shelf); Directory.CreateDirectory(to); Cfg.Pretend("bg", "lofi"); Set(null, typeof(Program), "HotkeyName", "Alt + Space");
        Form f = new Form(); foreach (int[] s in new int[][] { new int[] { 1366, 768, 7, 3 }, new int[] { 1920, 1080, 10, 5 } }) {
            Gpu g = new Gpu(f.Handle, s[0], s[1], 16, 16, dir, "waves"); Wall w = (Wall)typeof(Wall).GetConstructor(All, null, new Type[] { typeof(int), typeof(int), typeof(Gpu) }, null).Invoke(new object[] { s[0], s[1], g }); Set(w, typeof(Wall), "cols", s[2]); Set(w, typeof(Wall), "rows", s[3]); Set(w, typeof(Wall), "file", Path.Combine(shelf, "widgets.txt")); Set(null, typeof(Program), "wall", w);
            foreach (Widget x in w.Plan(Sets.All[2])) w.Board.Add(x); string n = s[0] + "-"; new LayoutsWindow().Picture(Path.Combine(to, n + "layouts.png"), delegate(GlassWindow k) { ((LayoutsWindow)k).Start(); }); w.SaveLayout("Work"); w.SaveLayout("Weekend"); new LayoutsWindow().Picture(Path.Combine(to, n + "layouts2.png"), delegate(GlassWindow k) { ((LayoutsWindow)k).Start(); });
            foreach (Sets.Set q in Sets.All) { List<string> l = new List<string>(); foreach (Widget x in w.Plan(q)) l.Add(x.Type + " " + x.Size + " " + x.Col + "," + x.Row); Console.WriteLine(n + q.Name + ": " + string.Join("; ", l.ToArray())); }
            new BackWindow(dir).Picture(Path.Combine(to, n + "first2.png"), delegate(GlassWindow k) { Set(k, typeof(BackWindow), "first", true); typeof(BackWindow).GetMethod("Second2", All).Invoke(k, null); }); }
        new Guide().Picture(Path.Combine(to, "guide.png"), delegate(GlassWindow k) { ((Guide)k).Start(true); }); new Gallery().Picture(Path.Combine(to, "gallery.png"), delegate(GlassWindow k) { ((Gallery)k).Start(); }); Environment.Exit(0);
    }
}
