// Watches for newly installed apps and puts a shortcut in the desktop folder that fits. Everything is decided on this PC.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;

static class Sorter {
    public static int Every = 45;
    static volatile bool busy; static DateTime next = DateTime.UtcNow.AddSeconds(6); static Dictionary<string, bool> known; static string file; static string stamp = "";
    public static readonly Queue<string> News = new Queue<string>();   // messages for the user

    static readonly string[] Junk = { "uninstall", "readme", "read me", "release notes", "documentation", " manual", "website", "help", "license", "faq", "what's new", "changelog", "module docs", "support center" };
    static readonly string[][] Rules = {
        new string[] { "Games", "steam", "epic games", "riot", "valorant", "league of legends", "fortnite", "minecraft", "roblox", "bloxstrap", "fishstrap", "gog galaxy", "ubisoft", "ea app", "origin", "battle.net", "blizzard", "rockstar", "xbox", "playstation", "ps remote", "geforce now", "itch", "genshin", "hoyoplay", "overwatch", "osu!", "chess", "emulator", "retroarch", "dolphin", "ppsspp", "pcsx", "rpcs3", "ryujinx", "bluestacks", "ldplayer", "nox", "tlauncher", "prism launcher", "modrinth", "curseforge", "lunar client", "badlion", "hollow knight", "silksong", "moonlight", "parsec", "solitaire", "game" },
        new string[] { "Code", "visual studio", "vs code", "cursor", "windsurf", "zed", "jetbrains", "intellij", "pycharm", "webstorm", "rider", "clion", "goland", "android studio", "sublime", "notepad++", "github", "gitkraken", "sourcetree", "git ", "docker", "postman", "insomnia", "node.js", "python", "anaconda", "jupyter", "claude", "chatgpt", "codex", "copilot", "ollama", "lm studio", "unity", "unreal", "godot", "roblox studio", "dbeaver", "pgadmin", "mongodb", "mysql", "redis", "putty", "winscp", "filezilla", "termius", "warp", "powershell", "terminal", "arduino", "eclipse", "xampp", "wireshark", "virtualbox", "vmware", "compiler", "developer", " ide" },
        new string[] { "Create", "photoshop", "illustrator", "premiere", "after effects", "lightroom", "indesign", "adobe express", "audition", "davinci", "capcut", "shotcut", "kdenlive", "openshot", "filmora", "vegas pro", "clipchamp", "obs studio", "streamlabs", "blender", "gimp", "inkscape", "krita", "figma", "canva", "affinity", "clip studio", "medibang", "paint", "aseprite", "audacity", "fl studio", "ableton", "bandlab", "reaper", "cinema 4d", "maya", "zbrush", "sketchup", "autocad", "handbrake", "photo editor", "video editor", "screen record", "sharex", "snipping" },
        new string[] { "Social", "whatsapp", "telegram", "discord", "vesktop", "slack", "microsoft teams", "zoom", "skype", "signal", "messenger", "instagram", "facebook", "snapchat", "tiktok", "twitter", "reddit", "threads", "bluesky", "outlook", "thunderbird", "mail", "google meet", "webex", "viber", "wechat", "line desktop", "phone link", "teamspeak", "guilded" },
        new string[] { "Media", "spotify", "vlc", "netflix", "youtube", "prime video", "disney", "hotstar", "jiocinema", "crunchyroll", "twitch", "itunes", "apple music", "apple tv", "plex", "kodi", "jellyfin", "mpc-hc", "mpv", "foobar", "winamp", "musicbee", "aimp", "deezer", "tidal", "soundcloud", "media player", "potplayer", "stremio", "podcast", "audible", "kindle", "calibre" } };

    class App { public string Name, Id; }

    public static string Folder(string name, string id, out string exe) {
        exe = ""; string low = " " + name.ToLowerInvariant() + " ", path = id.ToLowerInvariant();
        if (path.Contains("steam://") || path.Contains("com.epicgames") || path.Contains("steamapps\\common") || path.Contains("\\xboxgames\\") || path.Contains("\\epic games\\") || path.Contains("\\riot games\\") || path.Contains("gog games")) return "Games";
        // a more specific name wins over a shorter one ("roblox studio" beats "roblox")
        string best = null; int len = 0; foreach (string[] r in Rules) for (int i = 1; i < r.Length; i++) if (r[i].Length > len && Word(low, r[i])) { best = r[0]; len = r[i].Length; }
        return best;
    }
    static bool Word(string s, string w) { w = w.Trim(); int i = s.IndexOf(w, StringComparison.Ordinal); while (i >= 0) { bool a = i == 0 || !char.IsLetterOrDigit(s[i - 1]), b = i + w.Length >= s.Length || !char.IsLetterOrDigit(s[i + w.Length]) || char.IsDigit(s[i + w.Length]); if (a && b) return true; i = s.IndexOf(w, i + 1, StringComparison.Ordinal); } return false; }

    // Windows Store games carry a MicrosoftGame.config file, and an installed program says who made it
    static string Deeper(string name, string shortcut) {
        try {
            string exe = shortcut == null ? "" : Running.Target(shortcut); if (exe == "" || !File.Exists(exe)) return null; string f = exe.ToLowerInvariant(), dir = Path.GetDirectoryName(exe), x;
            if (f.Contains("steamapps\\common") || f.Contains("\\xboxgames\\") || f.Contains("\\epic games\\") || f.Contains("gog games") || File.Exists(Path.Combine(dir, "MicrosoftGame.config")) || File.Exists(Path.Combine(dir, "UnityPlayer.dll")) || File.Exists(Path.Combine(dir, "steam_api64.dll")) || File.Exists(Path.Combine(dir, "steam_api.dll"))) return "Games";
            FileVersionInfo v = FileVersionInfo.GetVersionInfo(exe); return Folder((v.FileDescription ?? "") + " " + (v.CompanyName ?? "") + " " + (v.ProductName ?? ""), "", out x);
        } catch { return null; }
    }

    public static void Tick(string dir, string desktop) {
        if (busy || DateTime.UtcNow < next || !Cfg.On("sort.auto", true)) return; next = DateTime.UtcNow.AddSeconds(Every); busy = true; file = Path.Combine(dir, "known-apps.txt");
        Thread t = new Thread(delegate() { try { Look(desktop); } catch (Exception e) { Program.Log(e); } busy = false; }); t.IsBackground = true; t.SetApartmentState(ApartmentState.STA); t.Start();
    }
    // ---- the first start: make the dock folders and fill them with apps that are already here
    static readonly string[] Six = { "Games", "Code", "Create", "Social", "Media", "Tools" };
    public static bool Missing(string desktop) { foreach (string n in Six) if (!Directory.Exists(Path.Combine(desktop, n))) return true; return false; }
    static void MakeFolder(string desktop, string name) {
        string d = Path.Combine(desktop, name), ini = Path.Combine(d, "desktop.ini"), ico = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "icons\\" + name + ".ico"); Directory.CreateDirectory(d); if (!File.Exists(ico) || File.Exists(ini)) return;
        File.WriteAllText(ini, "[.ShellClassInfo]\r\nIconResource=" + ico + ",0\r\n", Encoding.Unicode); File.SetAttributes(ini, FileAttributes.Hidden | FileAttributes.System); File.SetAttributes(d, File.GetAttributes(d) | FileAttributes.ReadOnly);      // read-only on a folder only tells Windows to look for its icon
    }
    public static void SetUp(string dir, string desktop, Action<int, int> then) {     // then: folders made, shortcuts made
        file = Path.Combine(dir, "known-apps.txt"); Thread t = new Thread(delegate() {
            while (busy) Thread.Sleep(50); busy = true; int made = 0, put = 0; try {
                List<App> now = Installed(); now.Sort(delegate(App a, App b) { return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase); }); Dictionary<string, List<App>> plan = new Dictionary<string, List<App>>(); foreach (string n in Six) if (!Directory.Exists(Path.Combine(desktop, n))) plan[n] = new List<App>();      // folders you already have stay exactly as they are
                foreach (App a in now) { if (IsJunk(a) || Clutter(a.Name) || Has(desktop, a.Name)) continue; string x, lnk = Shortcut(a.Name), to = Folder(a.Name, a.Id, out x) ?? Deeper(a.Name, lnk) ?? (Yours(lnk) ? "Tools" : null); List<App> l; if (to != null && plan.TryGetValue(to, out l) && l.Count < 20) l.Add(a); }     // a dock folder shows 20
                foreach (KeyValuePair<string, List<App>> p in plan) { if (p.Value.Count == 0 && p.Key != "Tools") continue; MakeFolder(desktop, p.Key); made++; foreach (App a in p.Value) try { string dest = Path.Combine(Path.Combine(desktop, p.Key), Safe(a.Name) + ".lnk"); Running.Make("shell:AppsFolder\\" + a.Id, dest); Mine(dest, true); put++; } catch (Exception e) { Program.Log(e); } }
                if (now.Count > 0) { known = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase); foreach (App a in now) known[a.Name] = true; Save(); } Cfg.Set("folders.made", true);
            } catch (Exception e) { Program.Log(e); } busy = false; then(made, put);
        }); t.IsBackground = true; t.SetApartmentState(ApartmentState.STA); t.Start();
    }
    static bool Clutter(string n) { n = n.ToLowerInvariant(); foreach (string c in new string[] { "wavedesk", "(x86)", "powershell ise", "troubleshoot", "safe mode", "install additional", "reload configuration", "stack builder", "command prompt", "git cmd", "legacy" }) if (n.Contains(c)) return true; return false; }     // side entries nobody opens from a dock
    static bool Yours(string lnk) {     // something you installed, not one of Windows' own tools
        if (lnk == null) return false; try { string t = Running.Target(lnk); return t.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && File.Exists(t) && !t.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows), StringComparison.OrdinalIgnoreCase); } catch { return false; }
    }
    static string Safe(string s) { foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, ' '); return s.Trim(); }
    static string[] StartMenus { get { return new string[] { Environment.GetFolderPath(Environment.SpecialFolder.Programs), Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms) }; } }
    static int slow;
    static void Look(string desktop) {
        StringBuilder sb = new StringBuilder(); foreach (string r in StartMenus) if (Directory.Exists(r)) { sb.Append(Directory.GetLastWriteTimeUtc(r).Ticks); foreach (string d in Directory.GetDirectories(r, "*", SearchOption.AllDirectories)) sb.Append(Directory.GetLastWriteTimeUtc(d).Ticks); }
        foreach (string f in Directory.GetFiles(desktop, "*.url")) sb.Append(f); string s = sb.ToString();
        if (s == stamp && known != null && ++slow % 6 != 0) return; stamp = s;   // Store apps don't touch the Start menu folders, so take a full look every few minutes too
        List<App> now = Installed(); if (now.Count == 0) return;
        if (known == null) { known = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase); if (File.Exists(file)) foreach (string l in File.ReadAllLines(file)) known[l] = true; }
        if (known.Count == 0) { foreach (App a in now) known[a.Name] = true; Save(); return; }      // first run: everything here now counts as already sorted
        if (now.Count > 30) Heal(desktop, now);
        Dictionary<string, List<string>> put = new Dictionary<string, List<string>>(); bool changed = false;
        foreach (string u in Directory.GetFiles(desktop, "*.url")) { string body = File.ReadAllText(u); if (body.Contains("steam://") || body.Contains("com.epicgames")) { string g = Path.Combine(desktop, "Games"); if (Directory.Exists(g) && !File.Exists(Path.Combine(g, Path.GetFileName(u)))) { File.Move(u, Path.Combine(g, Path.GetFileName(u))); Moved(u, Path.Combine(g, Path.GetFileName(u))); Note(put, "Games", Path.GetFileNameWithoutExtension(u)); known[Path.GetFileNameWithoutExtension(u)] = true; changed = true; } } }
        foreach (App a in now) {
            if (known.ContainsKey(a.Name)) continue; known[a.Name] = true; changed = true; if (IsJunk(a) || Has(desktop, a.Name)) continue;
            string x, lnk = Shortcut(a.Name), to = Folder(a.Name, a.Id, out x) ?? Deeper(a.Name, lnk) ?? "Tools", home = Path.Combine(desktop, to); if (!Directory.Exists(home)) { if (!Cfg.On("folders.made", false)) continue; MakeFolder(desktop, to); }     // made when the first app for it turns up
            string safe = Safe(a.Name), dest = Path.Combine(home, safe + ".lnk"), left = Path.Combine(desktop, safe + ".lnk");
            if (File.Exists(left)) { File.Move(left, dest); Moved(left, dest); } else Running.Make("shell:AppsFolder\\" + a.Id, dest); Mine(dest, true); Note(put, to, a.Name);   // a shortcut the installer left on the desktop is moved in
        }
        if (changed) Save(); foreach (KeyValuePair<string, List<string>> p in put) lock (News) News.Enqueue((p.Value.Count > 3 ? p.Value.Count + " new apps" : string.Join(", ", p.Value.ToArray())) + " added to " + p.Key);
    }
    // An update can move an app (Roblox does), which breaks its shortcut: point it at the new place. Shortcuts made here go when their app is uninstalled.
    static void Heal(string desktop, List<App> now) {
        Dictionary<string, string> name = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); Dictionary<string, bool> id = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase); foreach (App a in now) { name[a.Name] = a.Id; id[a.Id] = true; }
        List<string> mine = new List<string>(File.Exists(Own) ? File.ReadAllLines(Own) : new string[0]); bool save = false;
        foreach (string d in Directory.GetDirectories(desktop)) foreach (string f in Directory.GetFiles(d, "*.lnk")) {
            string was = Running.AppId(f), n = Path.GetFileNameWithoutExtension(f), at; if (was == "" || id.ContainsKey(was)) continue;
            if (name.TryGetValue(n, out at)) { File.Delete(f); Running.Make("shell:AppsFolder\\" + at, f); } else if (mine.Contains(f)) { N.Recycle(f); Mine(f, false); known.Remove(n); save = true; } }
        if (save) Save();
    }
    static string Own { get { return Path.Combine(Path.GetDirectoryName(file), "sorted-shortcuts.txt"); } }
    static void Moved(string from, string to) { try { File.AppendAllText(Path.Combine(Path.GetDirectoryName(Own), "moved-shortcuts.txt"), to + "\t" + from + "\r\n"); } catch (Exception e) { Program.Log(e); } }      // so uninstalling can put them back on the desktop instead of deleting them
    static void Mine(string f, bool add) { List<string> l = new List<string>(File.Exists(Own) ? File.ReadAllLines(Own) : new string[0]); l.Remove(f); if (add) l.Add(f); File.WriteAllLines(Own, l.ToArray()); }
    static void Note(Dictionary<string, List<string>> m, string k, string v) { List<string> l; if (!m.TryGetValue(k, out l)) m[k] = l = new List<string>(); l.Add(v); }
    static bool IsJunk(App a) { if (a.Name.IndexOf("WaveDesk", StringComparison.OrdinalIgnoreCase) >= 0) return true; string n = a.Name.ToLowerInvariant(); if (a.Id.Contains("://") && !a.Id.StartsWith("steam://")) return true; foreach (string j in Junk) if (n.Contains(j)) return true; return false; }
    static bool Has(string desktop, string name) { foreach (string d in Directory.GetDirectories(desktop)) if (File.Exists(Path.Combine(d, name + ".lnk")) || File.Exists(Path.Combine(d, name + ".url"))) return true; return false; }
    static string Shortcut(string name) { foreach (string r in StartMenus) if (Directory.Exists(r)) foreach (string f in Directory.GetFiles(r, "*.lnk", SearchOption.AllDirectories)) if (string.Equals(Path.GetFileNameWithoutExtension(f), name, StringComparison.OrdinalIgnoreCase)) return f; return null; }
    static void Save() { List<string> l = new List<string>(known.Keys); l.Sort(); File.WriteAllLines(file, l.ToArray()); }
    static List<App> Installed() {
        List<App> r = new List<App>(); const BindingFlags I = BindingFlags.InvokeMethod, G = BindingFlags.GetProperty; object sh = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")), f = sh.GetType().InvokeMember("NameSpace", I, null, sh, new object[] { "shell:AppsFolder" }), items = f.GetType().InvokeMember("Items", I, null, f, null);
        int n = (int)items.GetType().InvokeMember("Count", G, null, items, null); for (int i = 0; i < n; i++) { object it = items.GetType().InvokeMember("Item", I, null, items, new object[] { i }); App a = new App(); a.Name = (string)it.GetType().InvokeMember("Name", G, null, it, null); a.Id = (string)it.GetType().InvokeMember("Path", G, null, it, null); if (!string.IsNullOrEmpty(a.Name)) r.Add(a); }
        return r;
    }
}
