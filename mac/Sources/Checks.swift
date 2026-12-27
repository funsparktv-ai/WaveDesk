// Test help. Started with --demo, WaveDesk uses sample data, saves nothing, and does what the lines in --do <file> say.
import AppKit

enum Checks {
    static var calls = 0, drawing = 0.0, waiting = 0.0, gpu = 0.0
    private static var from = (0.0, 0)  // where the time goes
    static var online = false  // real weather and channel numbers instead of the samples
    private static var path = "", done = 0, timer: Timer?
    static func start() {
        guard Store.demo, let i = CommandLine.arguments.firstIndex(of: "--do"),
            i + 1 < CommandLine.arguments.count
        else { return }
        path = CommandLine.arguments[i + 1]
        let t = Timer(timeInterval: 0.1, repeats: true) { _ in read() }
        RunLoop.main.add(t, forMode: .common)
        timer = t
    }
    private static func read() {
        let l = ((try? String(contentsOfFile: path, encoding: .utf8)) ?? "").split(separator: "\n").map(
            String.init)
        while done < l.count {
            let p = l[done].split(separator: " ").map(String.init)
            done += 1
            run(p)
        }
    }
    private static func out(_ s: String) {
        print(s)
        fflush(stdout)
    }
    private static func run(_ p: [String]) {
        let s = Store.shared
        switch p[0] {
        case "background": s.state.background = p[1]
        case "open": Windows.open(Windows.Page(rawValue: p[1])!)
        case "edit": if let i = s.state.items.first(where: { $0.type == p[1] }) { Windows.edit(i.id) }
        case "close":
            NSApp.windows.filter { $0.styleMask.contains(.titled) }.forEach { $0.close() }
            NSApp.deactivate()
        case "tint": Board.shared.change(s.state.items[Int(p[1])!].id) { $0.tint = p[2] }
        case "add": Board.shared.add(p[1])
        case "remove": if let i = s.state.items.first(where: { $0.type == p[1] }) { Board.shared.remove(i.id) }
        case "size":
            if let i = s.state.items.first(where: { $0.type == p[1] }) {
                Board.shared.change(i.id) { $0.size = p[2] }
            }
        case "opt":
            if let i = s.state.items.first(where: { $0.type == p[1] }) {
                Board.shared.change(i.id) { $0.opts[p[2]] = p[3...].joined(separator: " ") }
            }
        case "rate":
            let r = p[1...].compactMap { Float($0) }
            App.me.link?.preferredFrameRateRange = CAFrameRateRange(
                minimum: r[0], maximum: r[1], preferred: r[2])
            calls = 0
            drawing = 0
            waiting = 0
            gpu = 0
            from = (CACurrentMediaTime(), App.me.walls[0].frames)
        case "speed":
            let t = CACurrentMediaTime() - from.0
            let n = App.me.walls[0].frames - from.1
            let k = 1000 / Double(max(1, n))
            out(
                String(
                    format:
                        "speed %@ calls %.1f a second, pictures %.1f a second, each: work %.1f ms, of which waiting for a free picture %.1f ms, graphics card %.1f ms; screen %d Hz",
                    p[1], Double(calls) / t, Double(n) / t, drawing * k, waiting * k, gpu * k,
                    App.me.walls[0].screen.maximumFramesPerSecond))
        case "showing":
            if let i = s.state.items.first(where: { $0.type == "system" }) {
                out("showing \(Parts.of(i).joined(separator: ",")) graph \(i.opt("graph"))")
            }
        case "read":  // what a settings file would turn into
            let r = (try? Data(contentsOf: URL(fileURLWithPath: p[1]))).flatMap(SavedState.read)
            out("read \(r.map { "\($0.source.rawValue) items \($0.items.count) lists \($0.playlists.map { $0.name + "=" + $0.list })" } ?? "nothing")")
        case "online":
            online = true
            Live.shared.cards = []
            if !s.state.items.contains(where: { $0.type == "system" }) { Board.shared.add("system") }
            Live.shared.weather = nil
            Live.shared.setCity(p[1])
            Live.shared.setChannel(p[2])
        case "live":
            out(
                "live city \(s.state.cityName) temp \(Live.shared.weather.map { "\($0.temp) hours \($0.hours.count) days \($0.days.count)" } ?? "none") channel \(Live.shared.channel.map { "\($0.name) subs \($0.subs) videos \($0.videos.count)" } ?? "none") cards \(Live.shared.cards.map { "\($0.name) \($0.load)" }) battery \(Live.shared.hasBattery) notes \(Live.shared.weatherNote) / \(Live.shared.channelNote)"
            )
        case "picture":
            s.state.picture = p[1]
            s.state.background = "picture"
        case "video":
            s.state.video = p[1]
            s.state.background = "video"
        case "save": s.state.layouts.append(Layout(name: p[1], items: s.state.items))
        case "use": if let l = s.state.layouts.first(where: { $0.name == p[1] }) { s.state.items = l.items }
        case "music": s.state.music = p[1] == "on"
        case "songs": MusicChoice.use([p[1...].joined(separator: " ")])
        case "source": s.state.source = MusicSource(rawValue: p[1])!
        case "shuffle": s.state.shuffle = p[1] == "on"
        case "skip": SongPlayer.shared.skip(Int(p[1])!)
        case "song":
            let songs = SongPlayer.shared
            let track = OtherPlayers.shared.track
            out(
                "song \(p[1]) count \(songs.songCount) playing \(songs.playing) title [\(songs.title)] artist [\(songs.artist)] other [\(track.map { "\($0.app) \($0.title) by \($0.artist) \($0.playing)" } ?? "none")] beat \(String(format: "%.2f", songs.beat)) of \(songs.beatsFound) calm \(NSWorkspace.shared.accessibilityDisplayShouldReduceMotion) links \(SavedPlaylist.list(in: "https://music.youtube.com/playlist?list=PLabc_123-XYZ&si=x") ?? "none") \(SavedPlaylist.list(in: "https://example.com/;rm -rf") ?? "none") refused \(OtherPlayers.shared.refused)"
            )
        case "state":
            let w = App.me.walls[0]
            out(
                "state \(p.count > 1 ? p[1] : "") solid \(NSWorkspace.shared.accessibilityDisplayShouldReduceTransparency) frames \(w.frames) resting \(App.me.resting) saving \(App.me.low) music \(String(format: "%.1f", SongPlayer.shared.time)) playing \(SongPlayer.shared.playing) glass \(w.glass.count) carried \(Board.shared.carried.count) tasks \(s.state.tasks.map { $0.text + ($0.done.isEmpty ? "" : "*") }) widgets \(Board.shared.frames.map { "\($0.0) \(Int($0.1.minX)),\(Int($0.1.minY)) \(Int($0.1.width))x\(Int($0.1.height))" }.sorted())"
            )
        default: out("unknown \(p[0])")
        }
    }
}
