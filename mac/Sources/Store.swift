// Everything WaveDesk remembers, kept in ~/Library/Application Support/WaveDesk. Nothing here leaves the Mac.
import AppKit
import SwiftUI

struct WidgetItem: Codable, Identifiable, Equatable {  // one widget on the desktop
    var id = UUID()
    var type: String
    var size = "S"
    var col = 0
    var row = 0
    var tint = "glass"
    var accent = "white"
    var opts: [String: String] = [:]
    static let unit: CGFloat = 160, gap: CGFloat = 14, step: CGFloat = 174
    var cols: Int { size == "S" || size == "V" ? 1 : 2 }
    var rows: Int { size == "L" || size == "V" ? 2 : 1 }
    var width: CGFloat { CGFloat(cols) * Self.step - Self.gap }
    var height: CGFloat { CGFloat(rows) * Self.step - Self.gap }
    func opt(_ k: String, _ d: String = "") -> String {
        let v = opts[k] ?? ""
        return v.isEmpty ? d : v
    }
}
struct TodoTask: Codable, Identifiable, Equatable {
    var id = UUID()
    var text: String
    var done = ""
}  // done holds the day it was ticked
struct Layout: Codable, Identifiable, Equatable {
    var id = UUID()
    var name: String
    var items: [WidgetItem]
}

struct SavedState: Codable {
    var background = "waves"
    var picture = ""
    var video = ""
    var theme = "auto"
    var speed = 1.0

    var music = false
    var volume = 0.5
    var source = MusicSource.background
    var songs: [String] = []  // files and folders
    var shuffle = false
    var playOnLaunch = true  // off: the music waits until it is turned on again
    var moveWithMusic = true
    var playlists: [SavedPlaylist] = []

    var items: [WidgetItem] = []
    var tasks: [TodoTask] = []
    var layouts: [Layout] = []

    var city = ""
    var cityName = ""
    var lat = 0.0
    var lon = 0.0
    var celsius = Locale.current.measurementSystem != .us
    var channel = ""

    var welcomed = false
    var looked = 0.0
    var lookForUpdates = true

    /// Reads a settings file. One from an older version doesn't have every setting yet, and gets the usual values
    /// for those, so nobody loses their widgets with an update.
    static func read(_ data: Data) -> SavedState? {
        guard let usual = try? JSONEncoder().encode(SavedState()),
            var all = try? JSONSerialization.jsonObject(with: usual) as? [String: Any],
            let saved = try? JSONSerialization.jsonObject(with: data) as? [String: Any]
        else { return nil }
        all.merge(saved) { _, saved in saved }
        // Betas from late December could play from YouTube Music. Those playlists are kept as links.
        if let source = saved["source"] as? String, MusicSource(rawValue: source) == nil {
            all["source"] = MusicSource.background.rawValue
        }
        if saved["playlists"] == nil, let old = saved["ytPlaylists"] as? [[String: Any]] {
            all["playlists"] = old.compactMap { playlist -> [String: Any]? in
                guard let list = SavedPlaylist.list(in: playlist["url"] as? String ?? "") else { return nil }
                return [
                    "id": UUID().uuidString, "name": playlist["name"] as? String ?? "Playlist", "list": list,
                ]
            }
        }
        guard let merged = try? JSONSerialization.data(withJSONObject: all) else { return nil }
        return try? JSONDecoder().decode(SavedState.self, from: merged)
    }
}

struct WidgetKind {
    let type, name, symbol, about: String
    let sizes: [String]
    let start: String
    static let all = [
        WidgetKind(
            type: "clock", name: "Clock", symbol: "clock", about: "The time, round or digital",
            sizes: ["S", "M"], start: "S"),
        WidgetKind(
            type: "calendar", name: "Calendar", symbol: "calendar", about: "This month at a glance",
            sizes: ["S", "V"], start: "S"),
        WidgetKind(
            type: "weather", name: "Weather", symbol: "cloud.sun", about: "Now, later and this week",
            sizes: ["S", "M", "L"], start: "M"),
        WidgetKind(
            type: "system", name: "System", symbol: "cpu", about: "How busy your Mac is", sizes: ["S", "M"],
            start: "M"),
        WidgetKind(
            type: "todo", name: "To do", symbol: "checklist", about: "Tasks you can tick off",
            sizes: ["M", "L"], start: "M"),
        WidgetKind(
            type: "countdown", name: "Countdown", symbol: "hourglass", about: "Days until something",
            sizes: ["S", "M"], start: "M"),
        WidgetKind(
            type: "music", name: "Music", symbol: "music.note", about: "Your songs, or the background's",
            sizes: ["S", "M"], start: "M"),
        WidgetKind(
            type: "photo", name: "Photo", symbol: "photo", about: "A picture you choose",
            sizes: ["S", "M", "V", "L"], start: "M"),
        WidgetKind(
            type: "quote", name: "Quote", symbol: "quote.opening", about: "A line you like", sizes: ["M"],
            start: "M"),
        WidgetKind(
            type: "youtube", name: "YouTube", symbol: "play.rectangle", about: "A channel you follow",
            sizes: ["S", "M"], start: "M"),
    ]
    static func of(_ t: String) -> WidgetKind { all.first { $0.type == t } ?? all[0] }
}

struct Backdrop {
    let id, name: String
    let song: Bool
    static let all = [
        Backdrop(id: "waves", name: "Waves", song: true), Backdrop(id: "anime", name: "Anime", song: true),
        Backdrop(id: "gaming", name: "Gaming", song: true), Backdrop(id: "chill", name: "Chill", song: true),
        Backdrop(id: "lofi", name: "Lofi", song: true),
        Backdrop(id: "plain", name: "Plain colours", song: false),
        Backdrop(id: "wallpaper", name: "My Mac wallpaper", song: false),
        Backdrop(id: "picture", name: "A picture", song: false),
        Backdrop(id: "video", name: "Your video", song: false),
    ]
    static func of(_ i: String) -> Backdrop { all.first { $0.id == i } ?? all[0] }
}

final class Store: ObservableObject {
    static let shared = Store()
    static var demo = false  // for tests and pictures: sample data, and nothing is written to disk
    @Published var state = SavedState() { didSet { later() } }
    var changed: [() -> Void] = []
    private var due = false
    static let folder: URL = {
        let u = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0]
            .appendingPathComponent("WaveDesk")
        try? FileManager.default.createDirectory(at: u, withIntermediateDirectories: true)
        return u
    }()
    static var file: URL { folder.appendingPathComponent("settings.json") }

    func load() {
        defer { loaded = true }
        if Store.demo {
            state = Store.sample()
            return
        }
        if let d = try? Data(contentsOf: Store.file) {
            if let v = SavedState.read(d) {
                state = v
            } else {
                try? FileManager.default.moveItem(
                    at: Store.file,
                    to: Store.folder.appendingPathComponent(
                        "settings-unreadable-\(Int(Date().timeIntervalSince1970)).json"))
            }
        }
        if state.items.isEmpty && !state.welcomed { state.items = Store.starting }
        newDay()
    }
    private func later() {  // many quick changes, one save
        if due { return }
        due = true
        DispatchQueue.main.async {
            self.due = false
            self.changed.forEach { $0() }
            self.save()
        }
    }
    private var loaded = false
    func save() {
        if Store.demo || !loaded { return }  // never write over settings that were not read yet
        let e = JSONEncoder()
        e.outputFormatting = [.sortedKeys, .prettyPrinted]
        if let d = try? e.encode(state) { try? d.write(to: Store.file, options: .atomic) }
    }
    static var today: String {
        let f = DateFormatter()
        f.locale = Locale(identifier: "en_US_POSIX")
        f.dateFormat = "yyyy-MM-dd"
        return f.string(from: Date())
    }
    func newDay() {
        let t = Store.today
        if state.tasks.contains(where: { !$0.done.isEmpty && $0.done != t }) {
            state.tasks.removeAll { !$0.done.isEmpty && $0.done != t }
        }
    }

    static let starting = [
        WidgetItem(type: "clock"), WidgetItem(type: "calendar", col: 1, accent: "pink"),
        WidgetItem(type: "weather", size: "M", row: 1, accent: "yellow"), WidgetItem(type: "system", size: "M", row: 2),
        WidgetItem(type: "countdown", size: "M", col: 2), WidgetItem(type: "music", size: "M", col: 2, row: 1),
        WidgetItem(type: "todo", size: "M", col: 2, row: 2),
    ]
    static func sample() -> SavedState {
        var v = SavedState()
        v.welcomed = true
        v.background = "lofi"
        v.items = starting
        v.items[4].opts = ["title": "Exams", "date": "2027-02-05"]
        v.city = "Kyoto"
        v.cityName = "Kyoto"
        v.tasks = [
            TodoTask(text: "Water the plants"), TodoTask(text: "Finish chapter 4"),
            TodoTask(text: "Call Mia back", done: today),
        ]
        return v
    }
}

// The look of WaveDesk's own windows: plain charcoal, off-white, and one colour from the scene.
enum Look {
    static let base = Color(red: 0.090, green: 0.090, blue: 0.098),
        raised = Color(red: 0.129, green: 0.129, blue: 0.141),
        lit = Color(red: 0.176, green: 0.176, blue: 0.192),
        well = Color(red: 0.063, green: 0.063, blue: 0.071)
    static let ink = Color(red: 0.933, green: 0.925, blue: 0.906),
        dim = Color(red: 0.659, green: 0.651, blue: 0.631), line = Color.white.opacity(0.09)
    static func accent(_ scene: String) -> Color {
        switch scene {
        case "anime": return Color(red: 1, green: 0.643, blue: 0.722)
        case "gaming": return Color(red: 0.361, green: 0.839, blue: 0.902)
        case "chill": return Color(red: 0.612, green: 0.827, blue: 0.773)
        case "lofi": return Color(red: 0.945, green: 0.678, blue: 0.439)
        default: return Color(red: 1, green: 0.620, blue: 0.486)
        }
    }
    static let
        tints = ["glass", "none", "dark", "white", "pink", "purple", "blue", "green", "orange", "red"],
        accents = ["white", "yellow", "pink", "mint", "sky", "coral"]
    static func tint(_ t: String) -> SIMD4<Float> {
        switch t {
        case "dark": return [0.055, 0.05, 0.10, 0.66]
        case "white": return [0.98, 0.97, 1, 0.88]
        case "pink": return [1, 0.50, 0.68, 0.58]
        case "purple": return [0.46, 0.30, 0.88, 0.55]
        case "blue": return [0.20, 0.45, 0.92, 0.55]
        case "green": return [0.14, 0.62, 0.48, 0.55]
        case "orange": return [0.96, 0.54, 0.26, 0.60]
        case "red": return [0.88, 0.24, 0.34, 0.55]
        default: return [0, 0, 0, 0]
        }
    }
    static func highlight(_ a: String, light: Bool) -> Color {
        let k: (Double, Double, Double)
        switch a {
        case "yellow": k = (1, 0.831, 0.361)
        case "pink": k = (1, 0.557, 0.745)
        case "mint": k = (0.494, 0.941, 0.706)
        case "sky": k = (0.502, 0.800, 1)
        case "coral": k = (1, 0.502, 0.439)
        default: return light ? Color(red: 0.478, green: 0.302, blue: 0.922) : .white
        }
        let d = light ? 0.62 : 1
        return Color(red: k.0 * d, green: k.1 * d, blue: k.2 * d)  // darker on white glass, so it can be read
    }
}
