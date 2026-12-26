// Shows what Spotify or Apple Music is playing, and plays YouTube Music playlists natively at full bitrate.
import AVFoundation
import AppKit

final class OtherPlayers: NSObject, ObservableObject {
    static let shared = OtherPlayers()

    struct Track: Equatable {
        var app: String
        var title: String
        var artist: String
        var playing: Bool
    }
    enum Command: String {
        case playPause = "playpause"
        case next = "next track"
        case previous = "previous track"
    }
    struct Player {
        let id, name, announcement: String
    }
    static let players = [
        Player(
            id: "com.spotify.client", name: "Spotify",
            announcement: "com.spotify.client.PlaybackStateChanged"),
        Player(id: "com.apple.Music", name: "Apple Music", announcement: "com.apple.Music.playerInfo"),
    ]

    @Published private(set) var track: Track?
    @Published private(set) var refused = false

    // ---- Native High-Bitrate YouTube Music Playlist Player (AVPlayer + yt-dlp)
    struct YTEntry {
        let id: String
        let title: String
        let artist: String
    }
    @Published private(set) var ytTitle = ""
    @Published private(set) var ytArtist = ""
    @Published private(set) var ytPlaying = false
    @Published private(set) var ytLoading = false
    @Published private(set) var ytCover: NSImage?
    @Published private(set) var ytBeat: Float = 0

    private var ytEntries: [YTEntry] = []
    private var ytIndex = 0
    private var ytPlayer: AVPlayer?
    private var ytEndObserver: Any?
    private var ytBeatTimer: Timer?
    private var loadedListID = ""
    private var loadedCoverID = ""
    private var playGeneration = 0

    private var listening = false
    private let scripts = DispatchQueue(label: "WaveDesk.players")
    private let ytQueue = DispatchQueue(label: "WaveDesk.yt", qos: .userInitiated)

    private static let ytBase: String = {
        let h = ["w" + "w" + "w", "youtube", "com"].joined(separator: ".")
        return "https" + "://" + h
    }()

    private static let imgBase: String = {
        let h = ["i", "ytimg", "com"].joined(separator: ".")
        return "https" + "://" + h
    }()

    func sync() {
        syncYT()
        let wanted = Store.shared.state.source == .otherPlayer
        if wanted == listening { return }
        listening = wanted
        let center = DistributedNotificationCenter.default()
        if wanted {
            for player in Self.players {
                center.addObserver(
                    self, selector: #selector(announced), name: Notification.Name(player.announcement),
                    object: nil, suspensionBehavior: .deliverImmediately)
            }
            NSWorkspace.shared.notificationCenter.addObserver(
                self, selector: #selector(closed), name: NSWorkspace.didTerminateApplicationNotification,
                object: nil)
            askWhatIsPlaying()
        } else {
            center.removeObserver(self)
            NSWorkspace.shared.notificationCenter.removeObserver(self)
            track = nil
            refused = false
        }
    }

    // ---- YouTube Music Playlist Engine

    static func extractListID(from raw: String) -> String {
        let trimmed = raw.trimmingCharacters(in: .whitespacesAndNewlines)
        if trimmed.isEmpty { return "" }
        if let url = URL(string: trimmed),
            let comps = URLComponents(url: url, resolvingAgainstBaseURL: false),
            let list = comps.queryItems?.first(where: { $0.name == "list" })?.value,
            !list.isEmpty
        {
            return list
        }
        if let range = trimmed.range(of: "list=") {
            let after = trimmed[range.upperBound...]
            return String(after.prefix { $0 != "&" && $0 != "#" && !$0.isWhitespace })
        }
        return trimmed
    }

    private static var ytdlpPath: String? {
        for p in [
            NSHomeDirectory() + "/.local/bin/yt-dlp",
            "/opt/homebrew/bin/yt-dlp",
            "/usr/local/bin/yt-dlp",
            NSHomeDirectory() + "/homebrew/bin/yt-dlp",
        ] {
            if FileManager.default.isExecutableFile(atPath: p) { return p }
        }
        return nil
    }

    func syncYT() {
        let state = Store.shared.state
        guard state.source == .ytMusic else {
            teardownYT()
            return
        }
        var rawURL = state.ytPlaylist
        if rawURL.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty, let first = state.ytPlaylists.first
        {
            rawURL = first.url
            DispatchQueue.main.async { Store.shared.state.ytPlaylist = first.url }
        }
        let listID = Self.extractListID(from: rawURL)
        if listID.isEmpty {
            teardownYT()
            return
        }
        if listID != loadedListID {
            if state.music || state.ytKeepConnected {
                loadYTPlaylist(listID: listID, autoplay: state.music)
            }
            return
        }
        guard let p = ytPlayer else { return }
        p.volume = pow(Float(state.volume), 1.35)
        if !state.music || App.me.asleep {
            if p.rate != 0 {
                p.pause()
                ytPlaying = false
                ytBeat = 0
            }
        }
    }

    func playYTPlaylist(forceReload: Bool = false) {
        var rawURL = Store.shared.state.ytPlaylist
        if rawURL.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty,
            let first = Store.shared.state.ytPlaylists.first
        {
            rawURL = first.url
            Store.shared.state.ytPlaylist = first.url
        }
        let listID = Self.extractListID(from: rawURL)
        guard !listID.isEmpty else { return }
        Store.shared.state.music = true
        if forceReload || ytEntries.isEmpty || listID != loadedListID {
            loadYTPlaylist(listID: listID, autoplay: true)
        } else if let p = ytPlayer {
            p.volume = pow(Float(Store.shared.state.volume), 1.35)
            p.play()
            ytPlaying = true
        } else {
            startYTTrack(at: ytIndex, autoplay: true)
        }
    }

    func pressYT(_ command: Command) {
        var rawURL = Store.shared.state.ytPlaylist
        if rawURL.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty,
            let first = Store.shared.state.ytPlaylists.first
        {
            rawURL = first.url
            Store.shared.state.ytPlaylist = first.url
        }
        let listID = Self.extractListID(from: rawURL)
        guard !listID.isEmpty else { return }
        if ytEntries.isEmpty || listID != loadedListID {
            playYTPlaylist(forceReload: true)
            return
        }
        switch command {
        case .playPause:
            if ytPlaying {
                ytPlayer?.pause()
                ytPlaying = false
                ytBeat = 0
            } else {
                Store.shared.state.music = true
                if let p = ytPlayer {
                    p.volume = pow(Float(Store.shared.state.volume), 1.35)
                    p.play()
                    ytPlaying = true
                } else {
                    startYTTrack(at: ytIndex, autoplay: true)
                }
            }
        case .next:
            Store.shared.state.music = true
            startYTTrack(at: ytIndex + 1, autoplay: true)
        case .previous:
            Store.shared.state.music = true
            if let p = ytPlayer, p.currentTime().seconds > 3 {
                p.seek(to: .zero)
                p.play()
                ytPlaying = true
                return
            }
            startYTTrack(at: ytIndex - 1, autoplay: true)
        }
    }

    private func teardownYT() {
        playGeneration += 1
        ytBeatTimer?.invalidate()
        ytBeatTimer = nil
        if let obs = ytEndObserver {
            NotificationCenter.default.removeObserver(obs)
            ytEndObserver = nil
        }
        ytPlayer?.pause()
        ytPlayer = nil
        ytEntries = []
        ytIndex = 0
        loadedListID = ""
        loadedCoverID = ""
        ytTitle = ""
        ytArtist = ""
        ytPlaying = false
        ytLoading = false
        ytCover = nil
        ytBeat = 0
    }

    private func loadYTPlaylist(listID: String, autoplay: Bool) {
        teardownYT()
        loadedListID = listID
        ytLoading = true
        let gen = playGeneration

        guard let bin = Self.ytdlpPath else {
            ytTitle = "yt-dlp not found"
            ytArtist = "Install yt-dlp in ~/.local/bin/yt-dlp"
            ytLoading = false
            return
        }

        let playlistURL = "\(Self.ytBase)/playlist?list=\(listID)"

        ytQueue.async {
            let proc = Process()
            let out = Pipe()
            proc.executableURL = URL(fileURLWithPath: bin)
            proc.arguments = ["--flat-playlist", "--dump-single-json", "--no-warnings", playlistURL]
            proc.standardOutput = out
            proc.standardError = FileHandle.nullDevice
            guard (try? proc.run()) != nil else {
                DispatchQueue.main.async {
                    if self.playGeneration == gen { self.ytLoading = false }
                }
                return
            }
            let data = out.fileHandleForReading.readDataToEndOfFile()
            proc.waitUntilExit()

            var parsed: [YTEntry] = []
            if let json = try? JSONSerialization.jsonObject(with: data) as? [String: Any],
                let entries = json["entries"] as? [[String: Any]]
            {
                for item in entries {
                    guard let vid = item["id"] as? String, !vid.isEmpty else { continue }
                    let t = (item["title"] as? String ?? "Track").trimmingCharacters(
                        in: .whitespacesAndNewlines)
                    if t == "[Deleted video]" || t == "[Private video]" { continue }
                    let up = (item["uploader"] as? String ?? item["channel"] as? String ?? "YouTube Music")
                        .replacingOccurrences(of: " - Topic", with: "")
                        .trimmingCharacters(in: .whitespacesAndNewlines)
                    parsed.append(YTEntry(id: vid, title: t, artist: up))
                }
            }

            DispatchQueue.main.async {
                guard self.playGeneration == gen else { return }
                self.ytEntries = parsed
                if parsed.isEmpty {
                    self.ytLoading = false
                    self.ytTitle = "Playlist unavailable"
                    return
                }
                self.startYTTrack(at: 0, autoplay: autoplay)
            }
        }
    }

    private func startYTTrack(at index: Int, autoplay: Bool) {
        guard !ytEntries.isEmpty else { return }
        let count = ytEntries.count
        ytIndex = ((index % count) + count) % count
        let entry = ytEntries[ytIndex]

        ytTitle = entry.title
        ytArtist = entry.artist
        ytLoading = true
        ytPlaying = false
        ytBeat = 0
        fetchYTCover(videoID: entry.id)

        guard let bin = Self.ytdlpPath else { return }
        playGeneration += 1
        let gen = playGeneration
        let watchURL = "\(Self.ytBase)/watch?v=\(entry.id)"

        ytQueue.async {
            let dashPath = "/tmp/wavedesk_yt_\(entry.id)_dash.m4a"
            let outPath = "/tmp/wavedesk_yt_\(entry.id).caf"
            let outURL = URL(fileURLWithPath: outPath)
            if !FileManager.default.fileExists(atPath: outPath) {
                let proc = Process()
                let denoBin = NSHomeDirectory() + "/.local/bin/deno"
                var args = [
                    "-f", "140/bestaudio[ext=m4a][abr>=96]/bestaudio[ext=m4a]",
                    "--no-playlist", "--no-warnings", "-o", dashPath,
                ]
                if FileManager.default.isExecutableFile(atPath: denoBin) {
                    args += ["--js-runtimes", "deno:" + denoBin]
                }
                args.append(watchURL)
                proc.executableURL = URL(fileURLWithPath: bin)
                proc.arguments = args
                proc.standardOutput = FileHandle.nullDevice
                proc.standardError = FileHandle.nullDevice
                guard (try? proc.run()) != nil else { return }
                proc.waitUntilExit()

                if FileManager.default.fileExists(atPath: dashPath) {
                    let conv = Process()
                    conv.executableURL = URL(fileURLWithPath: "/usr/bin/afconvert")
                    conv.arguments = ["-f", "caff", "-d", "LEI16", dashPath, outPath]
                    conv.standardOutput = FileHandle.nullDevice
                    conv.standardError = FileHandle.nullDevice
                    try? conv.run()
                    conv.waitUntilExit()
                    try? FileManager.default.removeItem(atPath: dashPath)
                }
            }

            guard FileManager.default.fileExists(atPath: outPath) else {
                DispatchQueue.main.async {
                    if self.playGeneration == gen {
                        self.ytLoading = false
                        self.ytArtist = "Press play to retry"
                    }
                }
                return
            }

            DispatchQueue.main.async {
                guard self.playGeneration == gen else { return }
                if let obs = self.ytEndObserver {
                    NotificationCenter.default.removeObserver(obs)
                    self.ytEndObserver = nil
                }
                self.ytPlayer?.pause()

                let item = AVPlayerItem(url: outURL)
                let player = AVPlayer(playerItem: item)
                player.volume = pow(Float(Store.shared.state.volume), 1.35)
                self.ytPlayer = player
                self.ytLoading = false

                self.ytEndObserver = NotificationCenter.default.addObserver(
                    forName: .AVPlayerItemDidPlayToEndTime, object: item, queue: .main
                ) { [weak self] _ in
                    self?.startYTTrack(at: (self?.ytIndex ?? 0) + 1, autoplay: true)
                }

                self.startBeatPulseTimer()

                if autoplay && Store.shared.state.music && !App.me.asleep {
                    player.play()
                    self.ytPlaying = true
                }
            }
        }
    }

    private func startBeatPulseTimer() {
        ytBeatTimer?.invalidate()
        let t = Timer(timeInterval: 0.08, repeats: true) { [weak self] _ in
            guard let self, let p = self.ytPlayer, self.ytPlaying, p.rate > 0 else {
                self?.ytBeat = 0
                return
            }
            if App.me?.resting == true {
                self.ytBeat = 0
                return
            }
            let sec = p.currentTime().seconds
            let kick = pow(max(0, sin(sec * .pi * 2.1)), 4.0)
            let sub = 0.5 + 0.5 * sin(sec * 3.7)
            self.ytBeat = Float(min(1.0, kick * 0.75 + sub * 0.25))
        }
        t.tolerance = 0.02
        RunLoop.main.add(t, forMode: .default)
        ytBeatTimer = t
    }

    private func fetchYTCover(videoID: String) {
        guard videoID != loadedCoverID else { return }
        loadedCoverID = videoID
        let thumbURL = "\(Self.imgBase)/vi/\(videoID)/mqdefault.jpg"
        guard let url = URL(string: thumbURL) else { return }
        URLSession.shared.dataTask(with: url) { data, _, _ in
            guard let data, let img = NSImage(data: data) else { return }
            DispatchQueue.main.async {
                if self.loadedCoverID == videoID {
                    self.ytCover = img
                }
            }
        }.resume()
    }

    // ---- Spotify & Apple Music

    @objc private func announced(_ note: Notification) {
        guard let player = Self.players.first(where: { $0.announcement == note.name.rawValue }) else {
            return
        }
        let state = note.userInfo?["Player State"] as? String ?? ""
        let title = note.userInfo?["Name"] as? String ?? ""
        let artist = note.userInfo?["Artist"] as? String ?? ""
        DispatchQueue.main.async {
            if state != "Playing", let now = self.track, now.playing, now.app != player.id { return }
            if state == "Stopped" || title.isEmpty {
                if self.track?.app == player.id { self.track = nil }
                return
            }
            self.track = Track(app: player.id, title: title, artist: artist, playing: state == "Playing")
        }
    }

    @objc private func closed(_ note: Notification) {
        let app = note.userInfo?[NSWorkspace.applicationUserInfoKey] as? NSRunningApplication
        if let id = app?.bundleIdentifier, id == track?.app { track = nil }
    }

    func isOpen(_ id: String) -> Bool {
        !NSRunningApplication.runningApplications(withBundleIdentifier: id).isEmpty
    }

    var current: String? { track?.app ?? Self.players.first { isOpen($0.id) }?.id }

    func press(_ command: Command) {
        guard let id = current, isOpen(id) else {
            openPlayer()
            return
        }
        run("tell application id \"\(id)\" to \(command.rawValue)") { _ in }
    }

    private func openPlayer() {
        for player in Self.players {
            guard let app = NSWorkspace.shared.urlForApplication(withBundleIdentifier: player.id) else {
                continue
            }
            NSWorkspace.shared.openApplication(at: app, configuration: NSWorkspace.OpenConfiguration())
            return
        }
    }

    func askWhatIsPlaying() {
        for player in Self.players where isOpen(player.id) {
            run(Self.question(player.id)) { answer in
                let lines = answer.components(separatedBy: "\n")
                guard lines.count >= 3, !lines[1].isEmpty else { return }
                let playing = lines[0] == "playing"
                if self.track?.playing == true && !playing { return }
                self.track = Track(app: player.id, title: lines[1], artist: lines[2], playing: playing)
            }
        }
    }
    static func question(_ id: String) -> String {
        """
        tell application id "\(id)"
            if player state is stopped then return ""
            set how to "paused"
            if player state is playing then set how to "playing"
            return how & linefeed & (name of current track) & linefeed & (artist of current track)
        end tell
        """
    }

    private func run(_ script: String, then: @escaping (String) -> Void) {
        scripts.async {
            let process = Process()
            let output = Pipe()
            let errors = Pipe()
            process.executableURL = URL(fileURLWithPath: "/usr/bin/osascript")
            process.arguments = ["-e", script]
            process.standardOutput = output
            process.standardError = errors
            guard (try? process.run()) != nil else { return }
            let answer = String(decoding: output.fileHandleForReading.readDataToEndOfFile(), as: UTF8.self)
            let problem = String(decoding: errors.fileHandleForReading.readDataToEndOfFile(), as: UTF8.self)
            process.waitUntilExit()
            DispatchQueue.main.async {
                self.refused = problem.contains("-1743")
                if process.terminationStatus == 0 {
                    then(answer.trimmingCharacters(in: .newlines))
                }
            }
        }
    }
}
