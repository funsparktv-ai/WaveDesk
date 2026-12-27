// Shows what Spotify or Apple Music is playing, and plays YouTube Music playlists natively with real-time audio metering.
import AVFoundation
import AppKit
import WebKit

final class OtherPlayers: NSObject, ObservableObject, WKScriptMessageHandler, WKNavigationDelegate {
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

    // ---- Native YouTube Music Playlist Player (AVAudioEngine + Real-Time Metering + WKWebView Fallback)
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
    private var audioEngine: AVAudioEngine?
    private var playerNode: AVAudioPlayerNode?
    private var audioFile: AVAudioFile?
    private var trackLengthFrames: AVAudioFramePosition = 0
    private var startFrameOffset: AVAudioFramePosition = 0
    private var loadedListID = ""
    private var loadedCoverID = ""
    private var playGeneration = 0

    // Zero-setup WKWebView fallback when yt-dlp is not installed on the user's Mac
    private var fallbackWin: NSWindow?
    private var fallbackWeb: WKWebView?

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
        let vol = pow(Float(state.volume), 1.35)
        if let node = playerNode {
            node.volume = vol
            if (!state.music || App.me.asleep) && node.isPlaying {
                node.pause()
                ytPlaying = false
                ytBeat = 0
            }
        } else if let web = fallbackWeb {
            let shouldPlay = state.music && !App.me.asleep
            web.evaluateJavaScript(
                """
                (() => {
                    const v = document.querySelector('video');
                    if (!v) return;
                    v.muted = false;
                    v.volume = \(vol);
                    if (\(!shouldPlay ? "true" : "false") && !v.paused) { v.pause(); }
                })()
                """)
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
        if forceReload || (ytEntries.isEmpty && fallbackWeb == nil) || listID != loadedListID {
            loadYTPlaylist(listID: listID, autoplay: true)
        } else if let node = playerNode, let engine = audioEngine {
            if !engine.isRunning { try? engine.start() }
            node.volume = pow(Float(Store.shared.state.volume), 1.35)
            node.play()
            ytPlaying = true
        } else if let web = fallbackWeb {
            let vol = pow(Float(Store.shared.state.volume), 1.35)
            web.evaluateJavaScript(
                "const v = document.querySelector('video'); if(v){v.muted=false;v.volume=\(vol);v.play();}")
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
        if (ytEntries.isEmpty && fallbackWeb == nil) || listID != loadedListID {
            playYTPlaylist(forceReload: true)
            return
        }
        if let web = fallbackWeb {
            pressFallbackWeb(web, command: command)
            return
        }
        switch command {
        case .playPause:
            if ytPlaying {
                playerNode?.pause()
                ytPlaying = false
                ytBeat = 0
            } else {
                Store.shared.state.music = true
                if let node = playerNode, let engine = audioEngine {
                    if !engine.isRunning { try? engine.start() }
                    node.volume = pow(Float(Store.shared.state.volume), 1.35)
                    node.play()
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
            if currentPlaybackSeconds() > 3 {
                startYTTrack(at: ytIndex, autoplay: true)
                return
            }
            startYTTrack(at: ytIndex - 1, autoplay: true)
        }
    }

    private func currentPlaybackSeconds() -> Double {
        guard let node = playerNode,
            let nodeTime = node.lastRenderTime,
            let playerTime = node.playerTime(forNodeTime: nodeTime),
            playerTime.sampleRate > 0
        else { return 0 }
        return Double(startFrameOffset + playerTime.sampleTime) / playerTime.sampleRate
    }

    private func stopAudioEngine() {
        playerNode?.stop()
        if let engine = audioEngine {
            engine.mainMixerNode.removeTap(onBus: 0)
            engine.stop()
        }
        playerNode = nil
        audioEngine = nil
        audioFile = nil
    }

    private func teardownYT() {
        playGeneration += 1
        stopAudioEngine()
        fallbackWeb?.stopLoading()
        fallbackWeb?.configuration.userContentController.removeScriptMessageHandler(forName: "wdYT")
        fallbackWeb = nil
        fallbackWin?.orderOut(nil)
        fallbackWin?.close()
        fallbackWin = nil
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
            loadFallbackWebPlaylist(listID: listID, autoplay: autoplay)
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
                    if self.playGeneration == gen {
                        self.loadFallbackWebPlaylist(listID: listID, autoplay: autoplay)
                    }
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
                    self.loadFallbackWebPlaylist(listID: listID, autoplay: autoplay)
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

            guard FileManager.default.fileExists(atPath: outPath),
                let file = try? AVAudioFile(forReading: outURL)
            else {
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
                self.playAudioFileWithMetering(file: file, gen: gen, autoplay: autoplay)
            }
        }
    }

    private func playAudioFileWithMetering(file: AVAudioFile, gen: Int, autoplay: Bool) {
        stopAudioEngine()

        let engine = AVAudioEngine()
        let node = AVAudioPlayerNode()
        engine.attach(node)
        engine.connect(node, to: engine.mainMixerNode, format: file.processingFormat)

        node.volume = pow(Float(Store.shared.state.volume), 1.35)
        audioEngine = engine
        playerNode = node
        audioFile = file
        trackLengthFrames = file.length
        startFrameOffset = 0
        ytLoading = false

        // Real-time RMS acoustic amplitude tap on mainMixerNode
        let mixer = engine.mainMixerNode
        let format = mixer.outputFormat(forBus: 0)
        mixer.installTap(onBus: 0, bufferSize: 1024, format: format) { [weak self] buffer, _ in
            guard let self, self.ytPlaying else { return }
            if App.me?.resting == true {
                if self.ytBeat != 0 {
                    DispatchQueue.main.async { self.ytBeat = 0 }
                }
                return
            }
            guard let channelData = buffer.floatChannelData?[0] else { return }
            let frameCount = Int(buffer.frameLength)
            if frameCount == 0 { return }
            var sumSq: Float = 0
            for i in 0..<frameCount {
                let s = channelData[i]
                sumSq += s * s
            }
            let rms = sqrt(sumSq / Float(frameCount))
            // Normalize against current volume so quiet slider levels still animate visibly
            let vol = max(0.08, pow(Float(Store.shared.state.volume), 1.35))
            let normalized = min(1.0, pow((rms / vol) * 3.2, 1.4))
            DispatchQueue.main.async {
                if self.playGeneration == gen {
                    self.ytBeat = self.ytPlaying ? normalized : 0
                }
            }
        }

        node.scheduleFile(file, at: nil, completionCallbackType: .dataPlayedBack) { [weak self] _ in
            DispatchQueue.main.async {
                guard let self, self.playGeneration == gen, self.ytPlaying else { return }
                self.startYTTrack(at: self.ytIndex + 1, autoplay: true)
            }
        }

        do {
            try engine.start()
            if autoplay && Store.shared.state.music && !App.me.asleep {
                node.play()
                ytPlaying = true
            }
        } catch {
            ytPlaying = false
        }
    }

    // ---- Zero-Setup WKWebView Fallback (for Macs without yt-dlp installed)

    private func loadFallbackWebPlaylist(listID: String, autoplay: Bool) {
        let cfg = WKWebViewConfiguration()
        cfg.mediaTypesRequiringUserActionForPlayback = []
        cfg.allowsAirPlayForMediaPlayback = false
        cfg.applicationNameForUserAgent = "Version/26.0 Safari/605.1.15"

        let vol = pow(Float(Store.shared.state.volume), 1.35)
        let injectJS = """
            (function() {
                let started = false;
                setInterval(() => {
                    const v = document.querySelector('video');
                    const consent = document.querySelector('button[aria-label*="Accept"], form[action*="consent"] button');
                    if (consent) consent.click();
                    if (v) {
                        v.muted = false;
                        v.volume = \(vol);
                        if (\(autoplay ? "true" : "false") && v.paused && !started) {
                            started = true;
                            v.play().catch(() => {
                                document.querySelector('.ytp-play-button')?.click();
                            });
                        }
                    }
                    const titleEl = document.querySelector('h1.ytd-watch-metadata yt-formatted-string, .ytp-title-link');
                    const artistEl = document.querySelector('#owner #channel-name a');
                    let rawTitle = (titleEl?.textContent || document.title || '').replace(' - YouTube', '').trim();
                    let rawArtist = (artistEl?.textContent || '').replace(' - Topic', '').trim();
                    const vid = new URLSearchParams(location.search).get('v') || '';
                    const playing = v ? (!v.paused && !v.ended && v.readyState > 2) : false;
                    const beat = playing ? (0.35 + 0.35 * Math.abs(Math.sin(performance.now() * 0.0065))) : 0;
                    if (window.webkit?.messageHandlers?.wdYT) {
                        window.webkit.messageHandlers.wdYT.postMessage({
                            playing: playing,
                            hasVideo: !!v,
                            title: rawTitle,
                            author: rawArtist,
                            videoId: vid,
                            beat: beat
                        });
                    }
                }, 250);
            })();
            """
        let script = WKUserScript(source: injectJS, injectionTime: .atDocumentEnd, forMainFrameOnly: true)
        let ucc = WKUserContentController()
        ucc.addUserScript(script)
        ucc.add(self, name: "wdYT")
        cfg.userContentController = ucc

        let win = NSWindow(
            contentRect: CGRect(x: 0, y: 0, width: 2, height: 2),
            styleMask: .borderless, backing: .buffered, defer: false)
        win.level = NSWindow.Level(rawValue: Int(CGWindowLevelForKey(.desktopWindow)))
        win.collectionBehavior = [.canJoinAllSpaces, .stationary, .ignoresCycle]
        win.ignoresMouseEvents = true
        win.isOpaque = false
        win.alphaValue = 0.01
        win.isReleasedWhenClosed = false

        let web = WKWebView(frame: CGRect(x: 0, y: 0, width: 1280, height: 800), configuration: cfg)
        web.navigationDelegate = self
        win.contentView = web
        win.orderFront(nil)

        fallbackWin = win
        fallbackWeb = web

        let safeList = listID.addingPercentEncoding(withAllowedCharacters: .urlQueryAllowed) ?? listID
        if let url = URL(string: "\(Self.ytBase)/watch?list=\(safeList)") {
            web.load(URLRequest(url: url))
        }
    }

    private func pressFallbackWeb(_ web: WKWebView, command: Command) {
        let vol = pow(Float(Store.shared.state.volume), 1.35)
        switch command {
        case .playPause:
            if ytPlaying {
                web.evaluateJavaScript("document.querySelector('video')?.pause();")
            } else {
                Store.shared.state.music = true
                web.evaluateJavaScript(
                    "const v = document.querySelector('video'); if(v){v.muted=false;v.volume=\(vol);v.play();}"
                )
            }
        case .next:
            Store.shared.state.music = true
            web.evaluateJavaScript("document.querySelector('.ytp-next-button')?.click();")
        case .previous:
            Store.shared.state.music = true
            web.evaluateJavaScript(
                "const v = document.querySelector('video'); if(v && v.currentTime > 3){v.currentTime=0;} else {document.querySelector('.ytp-prev-button')?.click();}"
            )
        }
    }

    func userContentController(
        _ userContentController: WKUserContentController, didReceive message: WKScriptMessage
    ) {
        guard message.name == "wdYT", let dict = message.body as? [String: Any] else { return }
        let playing = dict["playing"] as? Bool ?? false
        let hasVideo = dict["hasVideo"] as? Bool ?? false
        let title = (dict["title"] as? String ?? "").trimmingCharacters(in: .whitespacesAndNewlines)
        let author = (dict["author"] as? String ?? "").trimmingCharacters(in: .whitespacesAndNewlines)
        let videoID = dict["videoId"] as? String ?? ""
        let beat = Float(dict["beat"] as? Double ?? 0)

        DispatchQueue.main.async {
            self.ytPlaying = playing
            self.ytBeat = (playing && App.me?.resting != true) ? beat : 0
            if playing || hasVideo { self.ytLoading = false }
            if !title.isEmpty && title != "YouTube" { self.ytTitle = title }
            if !author.isEmpty { self.ytArtist = author }
            if !videoID.isEmpty { self.fetchYTCover(videoID: videoID) }
        }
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
