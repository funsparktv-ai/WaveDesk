// Instagram numbers through Meta's official API. The key stays in the file you point to: it is read when needed, sent only to Meta, and never copied or logged.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;

static class Insta {
    public class Post { public string Id, Link, Thumb, Caption; public long Likes, Comments, Views; public DateTime At; }
    public static volatile bool Has; public static string Name = "", User = "", Status = ""; public static long Followers; public static List<Post> Posts = new List<Post>(); public static volatile int Version; static DateTime next = DateTime.MinValue; static volatile bool busy;
    public static bool Today { get { return Posts.Count > 0 && Posts[0].At.Date == DateTime.Now.Date; } }
    static string Box { get { return System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ig.key"); } }      // a pasted key, encrypted by Windows so only this account on this PC can read it
    public static bool Keyed { get { return Cfg.Get("ig.keyfile", "") != "" || File.Exists(Box); } } public static bool Lost { get { return Status.StartsWith("No account"); } }
    public static void Paste(string k) { k = k.Trim(); Cfg.Set("ig.user", ""); if (k == "") { if (File.Exists(Box)) File.Delete(Box); } else File.WriteAllBytes(Box, System.Security.Cryptography.ProtectedData.Protect(Encoding.UTF8.GetBytes(k), null, System.Security.Cryptography.DataProtectionScope.CurrentUser)); Set(""); }
    static string KeyText(string f) { return f != "" ? File.ReadAllText(f).Trim() : Encoding.UTF8.GetString(System.Security.Cryptography.ProtectedData.Unprotect(File.ReadAllBytes(Box), null, System.Security.Cryptography.DataProtectionScope.CurrentUser)); }
    public static void Set(string f) { Cfg.Set("ig.keyfile", f.Trim('"')); Has = false; Status = ""; next = DateTime.MinValue; Version++; Tick(); }
    static object Ask(string root, string path, string key) {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; HttpWebRequest r = (HttpWebRequest)WebRequest.Create(root + path); r.Timeout = 20000; r.UserAgent = "WaveDesk"; r.Headers["Authorization"] = "Bearer " + key;
        using (WebResponse w = r.GetResponse()) using (StreamReader s = new StreamReader(w.GetResponseStream(), Encoding.UTF8)) return Json.Parse(s.ReadToEnd());
    }
    public static void Tick() {
        string f = Cfg.Get("ig.keyfile", ""); if (!Keyed || busy || DateTime.UtcNow < next) return; if (f != "" && !File.Exists(f)) { if (Status == "") { Status = "Key file not found"; Version++; } next = DateTime.UtcNow.AddMinutes(1); return; } busy = true;
        ThreadPool.QueueUserWorkItem(delegate {
            try {
                string key = KeyText(f); bool fb = key.StartsWith("EAA"); string root = (fb ? "https://graph.facebook.com" : "https://graph.instagram.com") + "/v23.0/", me = fb ? Cfg.Get("ig.user", "") : "me";
                if (me == "") { try { me = Json.Str(Json.At(Ask(root, "me?fields=instagram_business_account", key), "instagram_business_account"), "id"); if (me != "") Cfg.Set("ig.user", me); } catch { } }     // a page key knows its own account
                if (me == "") { foreach (object p in Json.List(Json.At(Ask(root, "me/accounts?fields=instagram_business_account", key), "data"))) { string id = Json.Str(Json.At(p, "instagram_business_account"), "id"); if (id != "") { me = id; Cfg.Set("ig.user", id); break; } } if (me == "") { Status = "No account found.\nClick to set up"; next = DateTime.UtcNow.AddMinutes(30); busy = false; Version++; return; } }   // find the account by itself
                object a = Ask(root, me + "?fields=username,name,followers_count", key); Name = Json.Str(a, "name"); User = Json.Str(a, "username"); if (Name == "") Name = User; Followers = (long)Json.Num(a, "followers_count"); List<Post> l = new List<Post>();
                foreach (object o in Json.List(Json.At(Ask(root, me + "/media?limit=6&fields=id,caption,permalink,thumbnail_url,media_url,timestamp,like_count,comments_count", key), "data"))) {
                    Post p = new Post(); p.Id = Json.Str(o, "id"); p.Link = Json.Str(o, "permalink"); p.Thumb = Json.Str(o, "thumbnail_url"); if (p.Thumb == "") p.Thumb = Json.Str(o, "media_url"); p.Caption = Json.Str(o, "caption"); p.Likes = (long)Json.Num(o, "like_count"); p.Comments = (long)Json.Num(o, "comments_count"); p.At = DateTime.Parse(Json.Str(o, "timestamp").Replace("+0000", "Z"), CultureInfo.InvariantCulture).ToLocalTime(); l.Add(p); }
                foreach (Post p in l) try { List<object> d = Json.List(Json.At(Ask(root, p.Id + "/insights?metric=views", key), "data")); if (d.Count > 0) { List<object> v = Json.List(Json.At(d[0], "values")); p.Views = (long)(v.Count > 0 ? Json.Num(v[0], "value") : Json.Num(Json.At(d[0], "total_value"), "value")); } } catch (WebException) { break; }   // views need an extra permission; likes work without it
                Posts = l; Has = true; Status = ""; next = DateTime.UtcNow.AddMinutes(15);
            } catch (WebException e) { HttpWebResponse r = e.Response as HttpWebResponse; bool no = r != null && ((int)r.StatusCode == 400 || (int)r.StatusCode == 401 || (int)r.StatusCode == 403); if (!Has) Status = no ? "Key not accepted" : "No answer yet"; next = DateTime.UtcNow.AddMinutes(no ? 30 : 4); }
            catch (Exception e) { if (!Has) Status = "Couldn't read it"; Program.Log(new Exception("instagram: " + e.GetType().Name)); next = DateTime.UtcNow.AddMinutes(10); }
            busy = false; Version++;
        });
    }
}

// Just enough JSON: objects become dictionaries, arrays become lists
class Json {
    string s; int i;
    public static object Parse(string t) { Json j = new Json(); j.s = t; return j.Any(); }
    public static object At(object o, string k) { Dictionary<string, object> d = o as Dictionary<string, object>; object v; return d != null && d.TryGetValue(k, out v) ? v : null; }
    public static string Str(object o, string k) { object v = At(o, k); return v == null ? "" : Convert.ToString(v, CultureInfo.InvariantCulture); }
    public static double Num(object o, string k) { object v = At(o, k); return v is double ? (double)v : 0; }
    public static List<object> List(object o) { return o as List<object> ?? new List<object>(); }
    void Sp() { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
    object Any() {
        Sp(); char c = s[i]; if (c == '{') { Dictionary<string, object> d = new Dictionary<string, object>(); i++; Sp(); while (s[i] != '}') { Sp(); string k = Text(); Sp(); i++; d[k] = Any(); Sp(); if (s[i] == ',') i++; Sp(); } i++; return d; }
        if (c == '[') { List<object> l = new List<object>(); i++; Sp(); while (s[i] != ']') { l.Add(Any()); Sp(); if (s[i] == ',') i++; Sp(); } i++; return l; } if (c == '"') return Text();
        int b = i; while (i < s.Length && ",}] \r\n\t".IndexOf(s[i]) < 0) i++; string t = s.Substring(b, i - b); double n; return t == "true" ? (object)true : t == "false" ? (object)false : t == "null" ? null : double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out n) ? (object)n : t;
    }
    string Text() {
        StringBuilder b = new StringBuilder(); i++; while (s[i] != '"') { if (s[i] == '\\') { i++; char c = s[i++]; switch (c) { case 'n': b.Append('\n'); break; case 't': b.Append('\t'); break; case 'r': break; case 'b': break; case 'f': break; case 'u': b.Append((char)Convert.ToInt32(s.Substring(i, 4), 16)); i += 4; break; default: b.Append(c); break; } } else b.Append(s[i++]); } i++; return b.ToString();
    }
}
