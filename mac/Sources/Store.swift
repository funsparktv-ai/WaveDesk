// Everything WaveDesk remembers, kept in ~/Library/Application Support/WaveDesk. Nothing here leaves the Mac.
import AppKit
import SwiftUI

struct Item: Codable, Identifiable, Equatable {      // one widget on the desktop
    var id = UUID(); var type: String; var size = "S"; var col = 0; var row = 0; var tint = "glass"; var accent = "white"; var opts: [String: String] = [:]
    static let unit: CGFloat = 160, gap: CGFloat = 14, step: CGFloat = 174
    var cols: Int { size == "S" || size == "V" ? 1 : 2 }
    var rows: Int { size == "L" || size == "V" ? 2 : 1 }
    var width: CGFloat { CGFloat(cols) * Self.step - Self.gap }
    var height: CGFloat { CGFloat(rows) * Self.step - Self.gap }
    func opt(_ k: String, _ d: String = "") -> String { let v = opts[k] ?? ""; return v.isEmpty ? d : v }
}
struct Task1: Codable, Identifiable, Equatable { var id = UUID(); var text: String; var done = "" }      // done holds the day it was ticked
struct Layout: Codable, Identifiable, Equatable { var id = UUID(); var name: String; var items: [Item] }

struct Saved: Codable {
    var background = "waves", picture = "", video = "", music = false, volume = 0.5, theme = "auto", speed = 1.0
    var items: [Item] = [], tasks: [Task1] = [], layouts: [Layout] = [], city = "", cityName = "", lat = 0.0, lon = 0.0, celsius = Locale.current.measurementSystem != .us
    var channel = "", welcomed = false, looked = 0.0, lookForUpdates = true
}

struct Kind { let type, name, symbol, about: String; let sizes: [String]; let start: String
    static let all = [
        Kind(type: "clock", name: "Clock", symbol: "clock", about: "The time, round or digital", sizes: ["S", "M"], start: "S"),
        Kind(type: "calendar", name: "Calendar", symbol: "calendar", about: "This month at a glance", sizes: ["S", "V"], start: "S"),
        Kind(type: "weather", name: "Weather", symbol: "cloud.sun", about: "Now, later and this week", sizes: ["S", "M", "L"], start: "M"),
        Kind(type: "system", name: "System", symbol: "cpu", about: "How busy your Mac is", sizes: ["S", "M"], start: "M"),
        Kind(type: "todo", name: "To do", symbol: "checklist", about: "Tasks you can tick off", sizes: ["M", "L"], start: "M"),
        Kind(type: "countdown", name: "Countdown", symbol: "hourglass", about: "Days until something", sizes: ["S", "M"], start: "M"),
        Kind(type: "music", name: "Music", symbol: "music.note", about: "The scene's own song", sizes: ["S", "M"], start: "M"),
        Kind(type: "photo", name: "Photo", symbol: "photo", about: "A picture you choose", sizes: ["S", "M", "V", "L"], start: "M"),
        Kind(type: "quote", name: "Quote", symbol: "quote.opening", about: "A line you like", sizes: ["M"], start: "M"),
        Kind(type: "youtube", name: "YouTube", symbol: "play.rectangle", about: "A channel you follow", sizes: ["S", "M"], start: "M") ]
    static func of(_ t: String) -> Kind { all.first { $0.type == t } ?? all[0] }
}

struct Scene1 { let id, name: String; let song: Bool
    static let all = [Scene1(id: "waves", name: "Waves", song: true), Scene1(id: "anime", name: "Anime", song: true), Scene1(id: "gaming", name: "Gaming", song: true), Scene1(id: "chill", name: "Chill", song: true), Scene1(id: "lofi", name: "Lofi", song: true),
        Scene1(id: "plain", name: "Plain colours", song: false), Scene1(id: "wallpaper", name: "My Mac wallpaper", song: false), Scene1(id: "picture", name: "A picture", song: false), Scene1(id: "video", name: "Your video", song: false)]
    static func of(_ i: String) -> Scene1 { all.first { $0.id == i } ?? all[0] }
}

final class Store: ObservableObject {
    static let shared = Store()
    static var demo = false      // for tests and pictures: sample data, and nothing is written to disk
    @Published var s = Saved() { didSet { later() } }
    var changed: [() -> Void] = []; private var due = false
    static let folder: URL = { let u = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0].appendingPathComponent("WaveDesk"); try? FileManager.default.createDirectory(at: u, withIntermediateDirectories: true); return u }()
    static var file: URL { folder.appendingPathComponent("settings.json") }

    func load() {
        if Store.demo { s = Store.sample(); return }
        if let d = try? Data(contentsOf: Store.file) { if let v = try? JSONDecoder().decode(Saved.self, from: d) { s = v } else { try? FileManager.default.moveItem(at: Store.file, to: Store.folder.appendingPathComponent("settings-unreadable-\(Int(Date().timeIntervalSince1970)).json")) } }
        if s.items.isEmpty && !s.welcomed { s.items = Store.starting }
        newDay()
    }
    private func later() {      // many quick changes, one save
        if due { return }; due = true
        DispatchQueue.main.async { self.due = false; self.changed.forEach { $0() }; self.save() }
    }
    func save() { if Store.demo { return }; let e = JSONEncoder(); e.outputFormatting = [.sortedKeys, .prettyPrinted]; if let d = try? e.encode(s) { try? d.write(to: Store.file, options: .atomic) } }
    static var today: String { let f = DateFormatter(); f.locale = Locale(identifier: "en_US_POSIX"); f.dateFormat = "yyyy-MM-dd"; return f.string(from: Date()) }
    func newDay() { let t = Store.today; if s.tasks.contains(where: { !$0.done.isEmpty && $0.done != t }) { s.tasks.removeAll { !$0.done.isEmpty && $0.done != t } } }

    static let starting = [Item(type: "clock"), Item(type: "calendar", col: 1, accent: "pink"), Item(type: "weather", size: "M", row: 1, accent: "yellow"), Item(type: "system", size: "M", row: 2), Item(type: "countdown", size: "M", col: 2), Item(type: "music", size: "M", col: 2, row: 1), Item(type: "todo", size: "M", col: 2, row: 2)]
    static func sample() -> Saved {
        var v = Saved(); v.welcomed = true; v.background = "lofi"; v.items = starting; v.items[4].opts = ["title": "Exams", "date": "2027-02-05"]; v.city = "Kyoto"; v.cityName = "Kyoto"
        v.tasks = [Task1(text: "Water the plants"), Task1(text: "Finish chapter 4"), Task1(text: "Call Mia back", done: today)]; return v
    }
}

// The look of WaveDesk's own windows: plain charcoal, off-white, and one colour from the scene.
enum Look {
    static let base = Color(red: 0.090, green: 0.090, blue: 0.098), raised = Color(red: 0.129, green: 0.129, blue: 0.141), lit = Color(red: 0.176, green: 0.176, blue: 0.192), well = Color(red: 0.063, green: 0.063, blue: 0.071)
    static let ink = Color(red: 0.933, green: 0.925, blue: 0.906), dim = Color(red: 0.659, green: 0.651, blue: 0.631), line = Color.white.opacity(0.09)
    static func accent(_ scene: String) -> Color {
        switch scene { case "anime": return Color(red: 1, green: 0.643, blue: 0.722); case "gaming": return Color(red: 0.361, green: 0.839, blue: 0.902); case "chill": return Color(red: 0.612, green: 0.827, blue: 0.773); case "lofi": return Color(red: 0.945, green: 0.678, blue: 0.439); default: return Color(red: 1, green: 0.620, blue: 0.486) }
    }
    static let tints = ["glass", "none", "dark", "white", "pink", "purple", "blue", "green", "orange", "red"], accents = ["white", "yellow", "pink", "mint", "sky", "coral"]
    static func tint(_ t: String) -> SIMD4<Float> {
        switch t { case "dark": return [0.055, 0.05, 0.10, 0.66]; case "white": return [0.98, 0.97, 1, 0.88]; case "pink": return [1, 0.50, 0.68, 0.58]; case "purple": return [0.46, 0.30, 0.88, 0.55]; case "blue": return [0.20, 0.45, 0.92, 0.55]
        case "green": return [0.14, 0.62, 0.48, 0.55]; case "orange": return [0.96, 0.54, 0.26, 0.60]; case "red": return [0.88, 0.24, 0.34, 0.55]; default: return [0, 0, 0, 0] }
    }
    static func highlight(_ a: String, light: Bool) -> Color {
        let k: (Double, Double, Double); switch a { case "yellow": k = (1, 0.831, 0.361); case "pink": k = (1, 0.557, 0.745); case "mint": k = (0.494, 0.941, 0.706); case "sky": k = (0.502, 0.800, 1); case "coral": k = (1, 0.502, 0.439); default: return light ? Color(red: 0.478, green: 0.302, blue: 0.922) : .white }
        let d = light ? 0.62 : 1; return Color(red: k.0 * d, green: k.1 * d, blue: k.2 * d)      // darker on white glass, so it can be read
    }
}
