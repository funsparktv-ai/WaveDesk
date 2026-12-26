// WaveDesk's own music: the background's song, or songs you choose. It fades in and out, and goes quiet while
// the Mac sleeps. For Spotify and Apple Music, see OtherPlayers.swift.
import AVFoundation
import AppKit

/// Where the music comes from.
enum MusicSource: String, CaseIterable, Codable {
    case background, songs, otherPlayer

    var name: String {
        switch self {
        case .background: return "Background's song"
        case .songs: return "My songs"
        case .otherPlayer: return "Spotify or Apple Music"
        }
    }
}

/// Finds songs in the files and folders somebody chose.
enum SongFinder {
    static let types: Set<String> = ["mp3", "m4a", "aac", "wav", "aif", "aiff", "flac", "caf"]
    static let most = 5000

    static func songs(in paths: [String]) -> [URL] {
        var found: [URL] = []
        for path in paths {
            let url = URL(fileURLWithPath: path)
            var isFolder: ObjCBool = false
            guard FileManager.default.fileExists(atPath: path, isDirectory: &isFolder) else { continue }
            if isFolder.boolValue {
                found += songs(inFolder: url)
            } else if types.contains(url.pathExtension.lowercased()) {
                found.append(url)
            }
        }
        return Array(found.prefix(most))
    }

    private static func songs(inFolder folder: URL) -> [URL] {
        let files = FileManager.default.enumerator(
            at: folder, includingPropertiesForKeys: nil, options: [.skipsHiddenFiles, .skipsPackageDescendants])
        var found: [URL] = []
        while found.count < most, let file = files?.nextObject() as? URL {
            if types.contains(file.pathExtension.lowercased()) { found.append(file) }
        }
        return found.sorted { $0.path.localizedStandardCompare($1.path) == .orderedAscending }
    }
}

/// Finds the beats in a song: the moments when the bass is louder than it was during the last second.
enum BeatFinder {
    static let perSecond = 40.0
    static let longest = 20.0 * 60  // seconds. Longer files, like mixes, are only read this far.

    static func beats(in song: URL) -> [Float] {
        guard let file = try? AVAudioFile(forReading: song),
            let part = AVAudioPCMBuffer(pcmFormat: file.processingFormat, frameCapacity: 65536)
        else { return [] }
        let rate = file.processingFormat.sampleRate
        let step = max(1, Int(rate / perSecond))
        let soft = Float(1 - exp(-2 * Double.pi * 150 / rate))  // lets only the bass through
        var low: Float = 0
        var lower: Float = 0
        var sum: Float = 0
        var count = 0
        var bass: [Float] = []
        while Double(bass.count) < longest * perSecond, (try? file.read(into: part)) != nil,
            part.frameLength > 0, let sound = part.floatChannelData?[0]
        {
            for i in 0..<Int(part.frameLength) {
                low += (sound[i] - low) * soft
                lower += (low - lower) * soft
                sum += lower * lower
                count += 1
                if count == step {
                    bass.append((sum / Float(step)).squareRoot())
                    sum = 0
                    count = 0
                }
            }
        }
        let second = Int(perSecond)
        var recent: Float = 0
        var jumps: [Float] = []
        jumps.reserveCapacity(bass.count)
        for i in bass.indices {
            recent += bass[i]
            if i > second { recent -= bass[i - second - 1] }
            jumps.append(max(0, bass[i] - recent / Float(min(i, second) + 1) * 1.15))
        }
        let sorted = jumps.filter { $0 > 0 }.sorted()
        guard !sorted.isEmpty, sorted[sorted.count * 9 / 10] > 0 else { return [] }
        let strong = sorted[sorted.count * 9 / 10]
        return jumps.map { min(1, $0 / strong) }
    }
}

final class SongPlayer: NSObject, ObservableObject, AVAudioPlayerDelegate {
    static let shared = SongPlayer()

    @Published var held = false  // paused with the button on the widget
    @Published private(set) var title = ""
    @Published private(set) var artist = ""
    @Published private(set) var cover: NSImage?
    @Published private(set) var songCount = 0
    @Published private(set) var searching = false

    private var player: AVAudioPlayer?
    private var playlist: [URL] = []
    private var position = 0
    private var shuffled = false
    private var loaded = ""  // what the playlist was made for

    var playing: Bool { player?.isPlaying ?? false }
    var time: Double { player?.currentTime ?? -1 }

    // ---- the beat of the song that is really playing
    private var beats: [Float] = []  // the beats of this song, 40 numbers for every second of it
    private(set) var beat: Float = 0  // 0 to 1, right now
    var beatsFound: Int { beats.count }
    func listen() {
        var now: Float = 0
        if let player, player.isPlaying, !held, Store.shared.state.moveWithMusic,
            !NSWorkspace.shared.accessibilityDisplayShouldReduceMotion
        {
            let place = Int(player.currentTime * BeatFinder.perSecond)
            if beats.indices.contains(place) { now = beats[place] }
        }
        beat += (now - beat) * (now > beat ? 0.6 : 0.16)  // quick to rise, slow to fall
        if beat < 0.005 { beat = 0 }
    }

    /// Makes the sound match the settings. Called after every change, so it does nothing when nothing changed.
    func sync() {
        let state = Store.shared.state
        let wanted = playlistName(state)
        if wanted != loaded {
            loaded = wanted
            load(state)
        } else if state.shuffle != shuffled && state.source == .songs {
            reorder(state.shuffle)
        }
        updateSound()
    }

    /// Goes to another song: 1 is the next one, -1 the one before.
    func skip(_ step: Int) {
        guard !playlist.isEmpty else { return }
        if step < 0, let player, player.currentTime > 3 {  // like most players: first back to the start
            player.currentTime = 0
            return
        }
        held = false
        start(position + step, step: step < 0 ? -1 : 1)
        updateSound()
    }

    // ---- choosing what to play

    private func playlistName(_ state: SavedState) -> String {
        guard state.music else { return "" }
        switch state.source {
        case .background: return Backdrop.of(state.background).song ? "background " + state.background : ""
        case .songs: return state.songs.isEmpty ? "" : "songs " + state.songs.joined(separator: "\n")
        case .otherPlayer: return ""
        }
    }

    private func load(_ state: SavedState) {
        fadeOutAndForget()
        playlist = []
        songCount = 0
        title = ""
        artist = ""
        cover = nil
        searching = false
        guard !loaded.isEmpty else { return }
        if state.source == .background {
            if let song = Bundle.main.url(forResource: state.background, withExtension: "m4a") { play([song]) }
            return
        }
        let wanted = loaded
        searching = true
        DispatchQueue.global(qos: .userInitiated).async {  // a big folder can take a moment
            let songs = SongFinder.songs(in: state.songs)
            DispatchQueue.main.async {
                guard self.loaded == wanted else { return }
                self.searching = false
                self.shuffled = Store.shared.state.shuffle
                self.songCount = songs.count
                self.play(self.shuffled ? songs.shuffled() : songs)
                self.updateSound()
            }
        }
    }

    private func play(_ songs: [URL]) {
        playlist = songs
        start(0, step: 1)
    }

    /// Starts a song. One that can't be played (a protected file, for example) is passed over.
    private func start(_ index: Int, step: Int) {
        guard !playlist.isEmpty else { return }
        fadeOutAndForget()
        for attempt in 0..<min(playlist.count, 50) {
            let count = playlist.count
            position = ((index + attempt * step) % count + count) % count
            let song = playlist[position]
            guard let next = try? AVAudioPlayer(contentsOf: song) else { continue }
            next.delegate = self
            next.numberOfLoops = count == 1 ? -1 : 0
            next.volume = 0
            player = next
            readTags(song)
            beats = []
            DispatchQueue.global(qos: .utility).async {  // takes a moment, the song is already playing
                let found = BeatFinder.beats(in: song)
                DispatchQueue.main.async { if self.player === next { self.beats = found } }
            }
            return
        }
        songCount = 0  // nothing in there can be played
    }

    private func reorder(_ shuffle: Bool) {
        shuffled = shuffle
        guard playlist.indices.contains(position) else { return }
        let current = playlist[position]
        if shuffle {
            playlist = [current] + playlist.filter { $0 != current }.shuffled()
        } else {
            playlist = SongFinder.songs(in: Store.shared.state.songs)
        }
        position = playlist.firstIndex(of: current) ?? 0
    }

    func audioPlayerDidFinishPlaying(_ finished: AVAudioPlayer, successfully: Bool) {
        guard finished === player else { return }
        start(position + 1, step: 1)
        updateSound()
    }

    // ---- sound

    private func updateSound() {
        guard let player else { return }
        let volume = Store.shared.state.volume
        if !held && !App.me.asleep {
            if !player.isPlaying { player.play() }
            player.setVolume(Float(volume * volume), fadeDuration: 0.8)
        } else if player.isPlaying {
            player.setVolume(0, fadeDuration: 0.4)
            DispatchQueue.main.asyncAfter(deadline: .now() + 0.45) { [weak self] in
                if let self, self.held || App.me.asleep { player.pause() }
            }
        }
    }

    private func fadeOutAndForget() {
        guard let old = player else { return }
        player = nil
        old.delegate = nil
        old.setVolume(0, fadeDuration: 0.4)
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.5) { old.stop() }
    }

    // ---- the name, artist and cover saved inside the file

    private func readTags(_ song: URL) {
        cover = nil
        artist = ""
        if Store.shared.state.source == .background {
            title = Backdrop.of(Store.shared.state.background).name
            return
        }
        title = song.deletingPathExtension().lastPathComponent
        Task { @MainActor in
            let tags = (try? await AVURLAsset(url: song).load(.commonMetadata)) ?? []
            var name: String?
            var by: String?
            var picture: NSImage?
            for tag in tags {
                switch tag.commonKey ?? AVMetadataKey(rawValue: "") {
                case .commonKeyTitle: name = try? await tag.load(.stringValue)
                case .commonKeyArtist: by = try? await tag.load(.stringValue)
                case .commonKeyArtwork:
                    if let data = try? await tag.load(.dataValue) { picture = NSImage(data: data) }
                default: break
                }
            }
            guard self.playlist.indices.contains(self.position), self.playlist[self.position] == song else {
                return  // another song started meanwhile
            }
            if let name, !name.isEmpty { self.title = name }
            self.artist = by ?? ""
            self.cover = picture
        }
    }
}
