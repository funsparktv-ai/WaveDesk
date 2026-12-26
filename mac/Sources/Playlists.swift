// YouTube Music playlists somebody saved. WaveDesk only opens them in the browser, where YouTube plays them: it never
// downloads or plays anything from YouTube itself, because YouTube doesn't allow that.
import AppKit
import SwiftUI

struct SavedPlaylist: Codable, Identifiable, Equatable {
    var id = UUID()
    var name: String
    var list: String  // YouTube's own name for the playlist

    /// Finds the playlist in a link, or takes the name of one as it is. Anything else gives nil.
    static func list(in text: String) -> String? {
        let text = text.trimmingCharacters(in: .whitespacesAndNewlines)
        let found = URLComponents(string: text)?.queryItems?.first { $0.name == "list" }?.value ?? text
        let allowed = CharacterSet(
            charactersIn: "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_")
        guard (10...80).contains(found.count), found.unicodeScalars.allSatisfy(allowed.contains) else { return nil }
        return found
    }
    var link: URL { URL(string: "https://music.youtube.com/playlist?list=" + list)! }
    func open() { NSWorkspace.shared.open(link) }
}

struct PlaylistCard: View {
    let accent: Color
    @ObservedObject var store = Store.shared
    @State private var link = ""
    @State private var name = ""

    private func save() {
        guard let list = SavedPlaylist.list(in: link) else { return }
        let typed = name.trimmingCharacters(in: .whitespacesAndNewlines)
        let title = typed.isEmpty ? "Playlist \(store.state.playlists.count + 1)" : typed
        if let same = store.state.playlists.firstIndex(where: { $0.list == list }) {
            store.state.playlists[same].name = title
        } else {
            store.state.playlists.append(SavedPlaylist(name: title, list: list))
        }
        link = ""
        name = ""
    }

    var body: some View {
        VStack(alignment: .leading, spacing: 12) {
            Text("YouTube Music playlists").font(.system(size: 14, weight: .medium))
            ForEach(store.state.playlists) { playlist in
                HStack(spacing: 10) {
                    Image(systemName: "music.note.list").foregroundStyle(accent).frame(width: 20)
                    Text(playlist.name).font(.system(size: 13.5)).lineLimit(1)
                    Spacer()
                    Button("Open") { playlist.open() }
                    Button {
                        store.state.playlists.removeAll { $0.id == playlist.id }
                    } label: {
                        Image(systemName: "trash")
                    }.buttonStyle(.plain).foregroundStyle(Look.dim).accessibilityLabel("Remove \(playlist.name)")
                }
            }
            HStack(spacing: 8) {
                TextField("Paste a playlist link", text: $link).textFieldStyle(.roundedBorder).onSubmit(save)
                TextField("Name", text: $name).textFieldStyle(.roundedBorder).frame(width: 130).onSubmit(save)
                Button("Save", action: save).disabled(SavedPlaylist.list(in: link) == nil)
            }
            Text("They open and play in your browser.").font(.system(size: 12.5)).foregroundStyle(Look.dim)
        }.padding(14).frame(maxWidth: .infinity, alignment: .leading)
            .background(RoundedRectangle(cornerRadius: 12).fill(Look.raised))
    }
}
