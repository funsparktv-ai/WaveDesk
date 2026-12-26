// Shows what Spotify or Apple Music is playing, and controls it. Both apps announce every change on this Mac, and
// WaveDesk listens. Asking for the current song and pressing the buttons use AppleScript, which macOS allows only
// after the person says yes. Nothing about the music leaves the Mac.
import AppKit

final class OtherPlayers: ObservableObject {
    static let shared = OtherPlayers()

    struct Track: Equatable {
        var app: String  // the player's bundle identifier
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
    @Published private(set) var refused = false  // macOS was told not to let WaveDesk control the player

    private var listening = false
    private let scripts = DispatchQueue(label: "WaveDesk.players")  // one at a time, away from the drawing

    /// Listens only while the settings ask for it.
    func sync() {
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

    @objc private func announced(_ note: Notification) {
        guard let player = Self.players.first(where: { $0.announcement == note.name.rawValue }) else { return }
        let state = note.userInfo?["Player State"] as? String ?? ""
        let title = note.userInfo?["Name"] as? String ?? ""
        let artist = note.userInfo?["Artist"] as? String ?? ""
        DispatchQueue.main.async {
            // a paused player doesn't push away one that is playing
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

    /// The player the buttons work on: the one with a song, or else one that is open.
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
            guard let app = NSWorkspace.shared.urlForApplication(withBundleIdentifier: player.id) else { continue }
            NSWorkspace.shared.openApplication(at: app, configuration: NSWorkspace.OpenConfiguration())
            return
        }
    }

    /// Players only announce changes, so a song that is already on has to be asked for.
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

    /// Runs one of the fixed scripts above and hands over what it printed.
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
