// What the music looks like: the widget on the desktop, and the Music page.
import SwiftUI
import UniformTypeIdentifiers

struct MusicFace: View {
    let small: Bool
    let preview: Bool
    let ink: Color
    let accent: Color
    let font: (CGFloat, Font.Weight) -> Font
    @ObservedObject var live = Live.shared
    @ObservedObject var store = Store.shared
    @ObservedObject var songs = SongPlayer.shared
    @ObservedObject var others = OtherPlayers.shared

    private var source: MusicSource { store.state.source }
    private var scene: Backdrop { Backdrop.of(store.state.background) }
    private var soft: Color { ink.opacity(0.78) }

    private var playing: Bool {
        if source == .ytMusic { return others.ytPlaying }
        if source == .otherPlayer { return others.track?.playing ?? false }
        return store.state.music && !songs.held && (source == .background ? scene.song : songs.songCount > 0)
    }
    private var title: String {
        switch source {
        case .background: return scene.song ? scene.name : "Music"
        case .songs: return songs.title.isEmpty ? "My songs" : songs.title
        case .ytMusic: return others.ytTitle.isEmpty ? "YouTube Music" : others.ytTitle
        case .otherPlayer: return others.track?.title ?? "Nothing playing"
        }
    }
    private var detail: String {
        switch source {
        case .background:
            return !scene.song ? "No song for this one" : store.state.music ? "WaveDesk" : "Music is off"
        case .songs:
            if store.state.songs.isEmpty { return "Press play to choose" }
            if !store.state.music { return "Music is off" }
            if songs.searching { return "Looking for songs" }
            return songs.songCount == 0 ? "No songs found" : songs.artist
        case .ytMusic:
            if store.state.ytPlaylist.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty {
                return "Paste a playlist in Music"
            }
            if others.ytLoading { return "Loading playlist…" }
            if !others.ytArtist.isEmpty { return others.ytArtist }
            return "Press play to start"
        case .otherPlayer:
            if others.refused { return "Not allowed yet" }
            if let track = others.track { return track.artist }
            return "Spotify or Apple Music"
        }
    }

    private func press() {
        if preview { return }
        switch source {
        case .ytMusic:
            if store.state.ytPlaylist.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty {
                if let first = store.state.ytPlaylists.first {
                    store.state.ytPlaylist = first.url
                    others.playYTPlaylist(forceReload: true)
                } else {
                    Windows.open(.music)
                }
            } else {
                others.pressYT(.playPause)
            }
        case .otherPlayer: others.press(.playPause)
        case .songs where store.state.songs.isEmpty: MusicChoice.chooseSongs()
        default:
            if store.state.music {
                songs.held.toggle()
                songs.sync()
            } else {
                songs.held = false
                store.state.music = true
            }
        }
    }
    private func skip(_ step: Int) {
        if preview { return }
        if source == .ytMusic {
            others.pressYT(step > 0 ? .next : .previous)
        } else if source == .otherPlayer {
            others.press(step > 0 ? .next : .previous)
        } else {
            songs.skip(step)
        }
    }

    var body: some View {
        if small {
            VStack(alignment: .leading, spacing: 5) {
                HStack {
                    art.frame(width: 54, height: 54).clipShape(RoundedRectangle(cornerRadius: 11))
                    Spacer()
                    bars
                    Spacer()
                }
                Text(title).font(font(14.5, .semibold)).lineLimit(1)
                buttons
            }.padding(14)
        } else {
            HStack(spacing: 16) {
                art.frame(width: 128, height: 128).clipShape(RoundedRectangle(cornerRadius: 16))
                VStack(alignment: .leading, spacing: 4) {
                    bars
                    Text(title).font(font(17, .semibold)).lineLimit(1)
                    Text(detail).font(font(13, .regular)).foregroundStyle(soft).lineLimit(1)
                        .padding(.bottom, 4)
                    buttons
                }
                Spacer(minLength: 0)
            }.padding(.horizontal, 16)
        }
    }

    @ViewBuilder private var art: some View {
        if source == .songs, let cover = songs.cover {
            Image(nsImage: cover).resizable().aspectRatio(contentMode: .fill)
        } else if source == .ytMusic, let cover = others.ytCover {
            Image(nsImage: cover).resizable().aspectRatio(contentMode: .fill)
        } else if source == .otherPlayer, let icon = playerIcon {
            ZStack {
                ink.opacity(0.14)
                Image(nsImage: icon).resizable().aspectRatio(contentMode: .fit).padding(small ? 6 : 18)
            }
        } else if source == .background, let picture = Thumbs.of(scene.id) {
            Image(decorative: picture, scale: 2).resizable().aspectRatio(contentMode: .fill)
        } else {
            ZStack {
                ink.opacity(0.14)
                Image(systemName: "music.note").font(.system(size: small ? 20 : 40)).foregroundStyle(soft)
            }
        }
    }
    private var playerIcon: NSImage? {
        guard let id = others.track?.app else { return nil }
        if let icon = Self.icons[id] { return icon }
        guard let app = NSWorkspace.shared.urlForApplication(withBundleIdentifier: id) else { return nil }
        let icon = NSWorkspace.shared.icon(forFile: app.path)
        Self.icons[id] = icon
        return icon
    }
    private static var icons: [String: NSImage] = [:]

    private var bars: some View {
        HStack(alignment: .center, spacing: 5) {
            ForEach(0..<4, id: \.self) { i in
                Capsule().fill(accent.opacity(0.9)).frame(width: 5, height: barHeight(i))
            }
        }.frame(height: 24).animation(.easeInOut(duration: 0.9), value: live.now)
    }
    private func barHeight(_ i: Int) -> CGFloat {
        if !playing { return 4 }
        let t = live.now.timeIntervalSince1970.truncatingRemainder(dividingBy: 1000)
        let angle = t * (1.1 + Double(i % 3)) + Double(i) * 1.3
        return 7 + 15 * CGFloat(abs(sin(angle)))
    }

    private var buttons: some View {
        HStack(spacing: 6) {
            if canSkip && !small { button("backward.fill", 14, "Previous song") { skip(-1) } }
            button(playing ? "pause.fill" : "play.fill", 19, playing ? "Pause" : "Play", action: press)
                .disabled(source == .background && !scene.song)
            if canSkip { button("forward.fill", 14, "Next song") { skip(1) } }
        }
    }
    private var canSkip: Bool {
        if source == .ytMusic {
            return !store.state.ytPlaylist.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty
                || !store.state.ytPlaylists.isEmpty
        }
        return source == .otherPlayer ? others.track != nil : source == .songs && songs.songCount > 1
    }
    private func button(_ symbol: String, _ size: CGFloat, _ label: String, action: @escaping () -> Void)
        -> some View
    {
        Button(action: action) {
            Image(systemName: symbol).font(.system(size: size)).frame(width: 40, height: 34)
                .background(Capsule().fill(ink.opacity(0.16)))
        }.buttonStyle(.plain).accessibilityLabel(label)
    }
}

enum MusicChoice {
    @discardableResult static func chooseSongs() -> Bool {
        let panel = NSOpenPanel()
        panel.message = "Choose songs, or a folder with songs in it"
        panel.prompt = "Use these"
        panel.allowedContentTypes = [.audio]
        panel.canChooseDirectories = true
        panel.allowsMultipleSelection = true
        NSApp.activate(ignoringOtherApps: true)
        guard panel.runModal() == .OK, !panel.urls.isEmpty else { return false }
        use(panel.urls.map(\.path))
        return true
    }
    static func use(_ paths: [String]) {
        var state = Store.shared.state
        state.songs = paths
        state.source = .songs
        state.music = true
        SongPlayer.shared.held = false
        Store.shared.state = state
    }
    static func pick(_ source: MusicSource) {
        if source == .songs && Store.shared.state.songs.isEmpty {
            chooseSongs()
        } else {
            SongPlayer.shared.held = false
            Store.shared.state.source = source
        }
    }
}

struct MusicCard: View {
    let accent: Color
    @ObservedObject var store = Store.shared
    @ObservedObject var songs = SongPlayer.shared
    @ObservedObject var others = OtherPlayers.shared
    @State private var playlistName = ""

    private func savePlaylist() {
        let raw = store.state.ytPlaylist.trimmingCharacters(in: .whitespacesAndNewlines)
        guard !raw.isEmpty else { return }
        let title = playlistName.trimmingCharacters(in: .whitespacesAndNewlines)
        let label = title.isEmpty ? "Playlist \(store.state.ytPlaylists.count + 1)" : title
        if let idx = store.state.ytPlaylists.firstIndex(where: { $0.name.lowercased() == label.lowercased() })
        {
            store.state.ytPlaylists[idx].url = raw
        } else {
            store.state.ytPlaylists.append(SavedPlaylist(name: label, url: raw))
        }
        playlistName = ""
    }

    var body: some View {
        VStack(alignment: .leading, spacing: 14) {
            Picker(
                "Play",
                selection: Binding {
                    store.state.source
                } set: {
                    MusicChoice.pick($0)
                }
            ) {
                ForEach(MusicSource.allCases, id: \.self) { Text($0.name).tag($0) }
            }.pickerStyle(.segmented).labelsHidden().accessibilityLabel("Where the music comes from")
            Toggle("Play music when WaveDesk opens", isOn: $store.state.playOnLaunch)
                .toggleStyle(.checkbox)
                .font(.system(size: 12.5))
            if store.state.source == .otherPlayer {
                Text(otherPlayerNote).font(.system(size: 12.5)).foregroundStyle(Look.dim)
                    .fixedSize(horizontal: false, vertical: true)
            } else if store.state.source == .ytMusic {
                sound
                ytMusicCard
            } else {
                sound
                if store.state.source == .songs { mySongs }
            }
        }.padding(14).frame(maxWidth: .infinity, alignment: .leading)
            .background(RoundedRectangle(cornerRadius: 12).fill(Look.raised))
    }

    private var ytMusicCard: some View {
        VStack(alignment: .leading, spacing: 12) {
            HStack(spacing: 8) {
                TextField("Paste YouTube Music playlist URL or ID…", text: $store.state.ytPlaylist)
                    .textFieldStyle(.roundedBorder)
                Button("Play") { others.playYTPlaylist(forceReload: true) }
                    .disabled(store.state.ytPlaylist.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty)
            }

            VStack(alignment: .leading, spacing: 8) {
                HStack(spacing: 8) {
                    TextField("Playlist name (e.g. Chill, Study)…", text: $playlistName)
                        .textFieldStyle(.roundedBorder)
                        .onSubmit(savePlaylist)
                    Button("Save playlist", action: savePlaylist)
                        .disabled(
                            store.state.ytPlaylist.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty)
                }
                Toggle("Keep connected in background", isOn: $store.state.ytKeepConnected)
                    .toggleStyle(.checkbox)
                    .font(.system(size: 12.5))

                Divider().overlay(Look.line).padding(.vertical, 2)
                Text("Saved playlists").font(.system(size: 13, weight: .semibold))

                if store.state.ytPlaylists.isEmpty {
                    Text(
                        "No saved playlists yet. Paste a link above, give it a name, and click Save playlist."
                    )
                    .font(.system(size: 12)).foregroundStyle(Look.dim)
                } else {
                    ForEach(store.state.ytPlaylists) { p in
                        HStack(spacing: 10) {
                            VStack(alignment: .leading, spacing: 2) {
                                Text(p.name).font(.system(size: 13.5, weight: .medium))
                                Text(p.url).font(.system(size: 11)).foregroundStyle(Look.dim).lineLimit(1)
                            }
                            Spacer()
                            Button("Play") {
                                store.state.ytPlaylist = p.url
                                others.playYTPlaylist(forceReload: true)
                            }
                            Button {
                                store.state.ytPlaylists.removeAll { $0.id == p.id }
                            } label: {
                                Image(systemName: "trash")
                            }.buttonStyle(.plain).foregroundStyle(Look.dim)
                        }
                        .padding(10)
                        .background(RoundedRectangle(cornerRadius: 8).fill(Look.well))
                    }
                }
            }
            .padding(12)
            .background(RoundedRectangle(cornerRadius: 10).fill(Look.base.opacity(0.6)))
        }
    }

    private var sound: some View {
        HStack(spacing: 14) {
            Toggle(
                "Music",
                isOn: Binding {
                    store.state.music
                } set: {
                    songs.held = false
                    store.state.music = $0
                }
            ).toggleStyle(.switch).tint(accent)
            Slider(value: $store.state.volume, in: 0.05...1).tint(accent).frame(width: 180)
                .disabled(!store.state.music).accessibilityLabel("Volume")
            Text(soundNote).font(.system(size: 12.5)).foregroundStyle(Look.dim).lineLimit(1)
        }
    }
    private var mySongs: some View {
        HStack(spacing: 14) {
            Button("Choose songs or a folder…") { MusicChoice.chooseSongs() }
            Toggle("Shuffle", isOn: $store.state.shuffle).toggleStyle(.checkbox)
        }
    }
    private var soundNote: String {
        if store.state.source == .background {
            return Backdrop.of(store.state.background).song
                ? "Each background has its own song" : "This background has no song"
        }
        if store.state.source == .ytMusic {
            return others.ytTitle.isEmpty ? "Paste a playlist link below" : others.ytTitle
        }
        if !store.state.music { return "" }
        if songs.searching { return "Looking for songs" }
        return songs.songCount == 0
            ? "No songs found there" : songs.songCount == 1 ? "1 song" : "\(songs.songCount) songs"
    }
    private var otherPlayerNote: String {
        if others.refused {
            return "WaveDesk isn't allowed to control the player yet. Turn it on in System Settings, "
                + "Privacy & Security, Automation."
        }
        return "The Music widget shows what is playing, and can pause it or skip a song. "
            + "The first time, your Mac asks if WaveDesk may control the app."
    }
}
