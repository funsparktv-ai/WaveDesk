// The WaveDesk window (backgrounds, widgets, layouts, settings), the widget editor and the menu bar icon.
import AppKit
import ServiceManagement
import SwiftUI
import UniformTypeIdentifiers

enum Windows {
    private static var main: NSWindow?, editor: NSWindow?
    static var page = Page.backgrounds
    enum Page: String, CaseIterable, Identifiable {
        case backgrounds = "Backgrounds"
        case music = "Music"
        case widgets = "Widgets"
        case layouts = "Layouts"
        case settings = "Settings"
        var id: String { rawValue }
        var symbol: String {
            switch self {
            case .backgrounds: return "photo.on.rectangle"
            case .music: return "music.note"
            case .widgets: return "square.grid.2x2"
            case .layouts: return "rectangle.3.group"
            case .settings: return "gearshape"
            }
        }
    }
    private static func make<V: View>(_ v: V, _ size: CGSize, _ title: String) -> NSWindow {
        let w = NSWindow(
            contentRect: CGRect(origin: .zero, size: size),
            styleMask: [.titled, .closable, .miniaturizable, .resizable, .fullSizeContentView], backing: .buffered,
            defer: false)
        w.isReleasedWhenClosed = false
        w.titlebarAppearsTransparent = true
        w.titleVisibility = .hidden
        w.title = title
        w.appearance = NSAppearance(named: .darkAqua)
        w.backgroundColor = NSColor(Look.base)
        let h = NSHostingView(rootView: v)
        h.sizingOptions = []
        w.contentView = h
        w.setContentSize(size)
        w.center()
        return w
    }
    static func open(_ p: Page) {
        page = p
        main?.close()
        main = make(Main(page: p), CGSize(width: 820, height: 580), "WaveDesk")
        main?.contentMinSize = CGSize(width: 700, height: 460)
        front(main!)
    }
    static func edit(_ id: UUID) {
        editor?.close()
        editor = make(Editor(id: id), CGSize(width: 380, height: height(id)), "Edit widget")
        editor?.styleMask.remove(.resizable)
        front(editor!)
    }
    private static func height(_ id: UUID) -> CGFloat {
        guard let i = Store.shared.state.items.first(where: { $0.id == id }) else { return 400 }
        let own: [String: CGFloat] = [
            "clock": 58, "weather": 86, "youtube": 86, "countdown": 100, "quote": 190, "photo": 34,
            "system": 122 + (i.size == "S" ? 0 : 58) + (Live.shared.cards.count > 1 ? 58 : 0),
        ]
        return 290 + (own[i.type] ?? 0) + (WidgetKind.of(i.type).sizes.count > 1 ? 58 : 0)
    }
    static func closeEditor() { editor?.close() }
    private static func front(_ w: NSWindow) {
        NSApp.activate(ignoringOtherApps: true)
        w.makeKeyAndOrderFront(nil)
    }
    static func say(_ t: String, _ more: String) {
        if Store.demo {
            print("message: \(t)")
            fflush(stdout)
            return
        }
        let a = NSAlert()
        a.messageText = t
        a.informativeText = more
        NSApp.activate(ignoringOtherApps: true)
        a.runModal()
    }
    static func choose(_ t: [UTType]) -> String? {
        let p = NSOpenPanel()
        p.allowedContentTypes = t
        p.allowsMultipleSelection = false
        NSApp.activate(ignoringOtherApps: true)
        return p.runModal() == .OK ? p.url?.path : nil
    }
    static func use(_ id: String) {
        let s = Store.shared
        if id == "picture", s.state.picture.isEmpty || s.state.background == "picture" {
            guard let p = choose([.image]) else { return }
            s.state.picture = p
        }
        if id == "video", s.state.video.isEmpty || s.state.background == "video" {
            guard let p = choose([.movie, .mpeg4Movie, .quickTimeMovie]) else { return }
            s.state.video = p
        }
        s.state.background = id
    }
}

struct Main: View {
    @State var page: Windows.Page
    @ObservedObject var store = Store.shared
    var accent: Color { Look.accent(store.state.background) }
    var body: some View {
        HStack(spacing: 0) {
            VStack(alignment: .leading, spacing: 2) {
                Text("WaveDesk").font(.system(size: 17, weight: .semibold)).padding(.horizontal, 10).padding(
                    .bottom, 14)
                ForEach(Windows.Page.allCases) { p in
                    Button {
                        page = p
                    } label: {
                        HStack(spacing: 10) {
                            Image(systemName: p.symbol).font(.system(size: 14)).foregroundStyle(
                                p == page ? accent : Look.dim
                            ).frame(width: 20)
                            Text(p.rawValue).font(.system(size: 13.5))
                            Spacer()
                        }.padding(.horizontal, 10).frame(height: 34).background(
                            RoundedRectangle(cornerRadius: 8).fill(p == page ? Look.lit : .clear)
                        ).contentShape(Rectangle())
                    }.buttonStyle(.plain)
                }
                Spacer()
            }.padding(EdgeInsets(top: 48, leading: 12, bottom: 12, trailing: 12)).frame(width: 196)
                .background(Look.well)
            ScrollView {
                Group {
                    switch page {
                    case .backgrounds: backgrounds
                    case .music:
                        VStack(alignment: .leading, spacing: 16) {
                            title("Music")
                            MusicCard(accent: accent)
                            PlaylistCard(accent: accent)
                        }
                    case .widgets: widgets
                    case .layouts: LayoutsPage(accent: accent)
                    case .settings: SettingsPage(accent: accent)
                    }
                }.padding(EdgeInsets(top: 44, leading: 28, bottom: 28, trailing: 28)).frame(
                    maxWidth: .infinity, alignment: .leading)
            }.background(Look.base)
        }.foregroundStyle(Look.ink).frame(maxWidth: .infinity, maxHeight: .infinity).ignoresSafeArea()
    }
    func title(_ t: String) -> some View {
        Text(t).font(.system(size: 22, weight: .semibold)).padding(.bottom, 4)
    }
    var backgrounds: some View {
        VStack(alignment: .leading, spacing: 16) {
            title("Backgrounds")
            LazyVGrid(columns: [GridItem(.adaptive(minimum: 168), spacing: 14)], spacing: 16) {
                ForEach(Backdrop.all, id: \.id) { s in
                    Button {
                        Windows.use(s.id)
                    } label: {
                        VStack(alignment: .leading, spacing: 7) {
                            ZStack {
                                if let i = Thumbs.of(s.id) {
                                    Image(decorative: i, scale: 2).resizable().aspectRatio(contentMode: .fill)
                                } else {
                                    Look.raised
                                    Image(
                                        systemName: s.id == "video"
                                            ? "film" : s.id == "picture" ? "photo" : "desktopcomputer"
                                    ).font(.system(size: 24)).foregroundStyle(Look.dim)
                                }
                            }.frame(height: 105).clipShape(RoundedRectangle(cornerRadius: 10)).overlay(
                                RoundedRectangle(cornerRadius: 10).strokeBorder(
                                    s.id == store.state.background ? accent : Look.line,
                                    lineWidth: s.id == store.state.background ? 2 : 1))
                            Text(s.name).font(.system(size: 13)).foregroundStyle(
                                s.id == store.state.background ? Look.ink : Look.dim)
                        }.contentShape(Rectangle())
                    }.buttonStyle(.plain)
                }
            }
        }
    }
    var widgets: some View {
        VStack(alignment: .leading, spacing: 16) {
            title("Widgets")
            Text(
                "Click one to put it on your desktop. Drag it anywhere, and right-click it to change or remove it."
            ).font(.system(size: 13)).foregroundStyle(Look.dim)
            LazyVGrid(columns: [GridItem(.adaptive(minimum: 260), spacing: 12)], spacing: 12) {
                ForEach(WidgetKind.all, id: \.type) { k in
                    Button {
                        Board.shared.add(k.type)
                    } label: {
                        HStack(spacing: 13) {
                            Image(systemName: k.symbol).font(.system(size: 18)).foregroundStyle(accent).frame(
                                width: 26)
                            VStack(alignment: .leading, spacing: 2) {
                                Text(k.name).font(.system(size: 14, weight: .medium))
                                Text(k.about).font(.system(size: 12)).foregroundStyle(Look.dim).lineLimit(1)
                            }
                            Spacer()
                            Image(systemName: "plus").foregroundStyle(Look.dim)
                        }.padding(14).background(RoundedRectangle(cornerRadius: 12).fill(Look.raised))
                            .contentShape(Rectangle())
                    }.buttonStyle(.plain).accessibilityLabel("Add \(k.name)")
                }
            }
        }
    }
}

struct LayoutsPage: View {
    let accent: Color
    @ObservedObject var store = Store.shared
    @State private var name = ""
    func save() {
        let n = name.trimmingCharacters(in: .whitespaces)
        if n.isEmpty { return }
        if let i = store.state.layouts.firstIndex(where: { $0.name.lowercased() == n.lowercased() }) {
            store.state.layouts[i].items = store.state.items
        } else {
            store.state.layouts.append(Layout(name: n, items: store.state.items))
        }
        name = ""
    }
    var body: some View {
        VStack(alignment: .leading, spacing: 16) {
            Text("Layouts").font(.system(size: 22, weight: .semibold))
            Text("Save where your widgets are now, and come back to it later.").font(.system(size: 13))
                .foregroundStyle(Look.dim)
            HStack {
                TextField("Name, like Work or Weekend", text: $name).textFieldStyle(.roundedBorder).onSubmit(
                    save)
                Button("Save", action: save).disabled(name.trimmingCharacters(in: .whitespaces).isEmpty)
            }
            if store.state.layouts.isEmpty {
                Text("Nothing saved yet").font(.system(size: 13)).foregroundStyle(Look.dim).padding(.top, 8)
            }
            ForEach(store.state.layouts) { l in
                HStack {
                    VStack(alignment: .leading, spacing: 2) {
                        Text(l.name).font(.system(size: 14, weight: .medium))
                        Text(l.items.count == 1 ? "1 widget" : "\(l.items.count) widgets").font(
                            .system(size: 12)
                        ).foregroundStyle(Look.dim)
                    }
                    Spacer()
                    Button("Use") { store.state.items = l.items }
                    Button {
                        store.state.layouts.removeAll { $0.id == l.id }
                    } label: {
                        Image(systemName: "trash")
                    }.help("Delete this layout").accessibilityLabel("Delete \(l.name)")
                }.padding(14).background(RoundedRectangle(cornerRadius: 12).fill(Look.raised))
            }
        }
    }
}

struct SettingsPage: View {
    let accent: Color
    @ObservedObject var store = Store.shared
    @State private var login = SMAppService.mainApp.status == .enabled
    @State private var note = ""
    func row<V: View>(_ t: String, _ sub: String = "", @ViewBuilder _ v: () -> V) -> some View {
        HStack {
            VStack(alignment: .leading, spacing: 2) {
                Text(t).font(.system(size: 14))
                if !sub.isEmpty { Text(sub).font(.system(size: 12)).foregroundStyle(Look.dim) }
            }
            Spacer()
            v()
        }.padding(.horizontal, 14).frame(minHeight: 52)
    }
    var body: some View {
        VStack(alignment: .leading, spacing: 16) {
            Text("Settings").font(.system(size: 22, weight: .semibold))
            VStack(spacing: 0) {
                row("Open when you log in", note) {
                    Toggle(
                        "",
                        isOn: Binding {
                            login
                        } set: { v in
                            do {
                                if v {
                                    try SMAppService.mainApp.register()
                                } else {
                                    try SMAppService.mainApp.unregister()
                                }
                                note = ""
                            } catch {
                                note = "macOS didn't allow this. Move WaveDesk to Applications and try again."
                            }
                            login = SMAppService.mainApp.status == .enabled
                        }
                    ).labelsHidden().toggleStyle(.switch).tint(accent)
                }
                Divider().overlay(Look.line)
                row("Colours of the waves", "Automatic follows the time of day") {
                    Picker("", selection: $store.state.theme) {
                        Text("Automatic").tag("auto")
                        Text("Sunrise").tag("dawn")
                        Text("Day").tag("day")
                        Text("Sunset").tag("dusk")
                        Text("Night").tag("night")
                    }.labelsHidden().frame(width: 140)
                }
                Divider().overlay(Look.line)
                row("Speed of the waves") {
                    Slider(value: $store.state.speed, in: 0.3...2).tint(accent).frame(width: 160)
                        .accessibilityLabel("Speed")
                }
                Divider().overlay(Look.line)
                row("Temperature") {
                    Picker("", selection: $store.state.celsius) {
                        Text("Celsius").tag(true)
                        Text("Fahrenheit").tag(false)
                    }.labelsHidden().frame(width: 140)
                }
            }.background(RoundedRectangle(cornerRadius: 12).fill(Look.raised))
            Text("WaveDesk rests while windows cover your desktop, and draws less often on battery.").font(
                .system(size: 12.5)
            ).foregroundStyle(Look.dim)
            HStack {
                Text(
                    "WaveDesk for Mac \(Bundle.main.infoDictionary?["CFBundleShortVersionString"] as? String ?? ""), beta"
                ).font(.system(size: 12.5)).foregroundStyle(Look.dim)
                Spacer()
                Button("Check for updates") { News.look(true) }
            }
        }
    }
}

struct Editor: View {
    let id: UUID
    @ObservedObject var store = Store.shared
    @ObservedObject var live = Live.shared
    @State private var field = ""
    @State private var day = Date()
    @State private var ready = false
    var item: WidgetItem? { store.state.items.first { $0.id == id } }
    func opt(_ k: String) -> Binding<String> {
        Binding {
            item?.opt(k) ?? ""
        } set: { v in
            Board.shared.change(id) { $0.opts[k] = String(v.prefix(300)) }
        }
    }
    func head(_ t: String) -> some View { Text(t).font(.system(size: 12.5)).foregroundStyle(Look.dim) }
    var body: some View {
        ScrollView {
            if let i = item {
                let k = WidgetKind.of(i.type)
                VStack(alignment: .leading, spacing: 12) {
                    Text(k.name).font(.system(size: 20, weight: .semibold))
                    own(i)
                    if k.sizes.count > 1 {
                        head("Size")
                        Picker(
                            "",
                            selection: Binding {
                                i.size
                            } set: { v in
                                Board.shared.change(id) { $0.size = v }
                            }
                        ) { ForEach(k.sizes, id: \.self) { Text(Board.sizeName($0)).tag($0) } }.pickerStyle(
                            .segmented
                        ).labelsHidden()
                    }
                    head("Glass")
                    dots(Look.tints, i.tint) { t in
                        let c = Look.tint(t)
                        return t == "glass"
                            ? Color.white.opacity(0.28)
                            : t == "none"
                                ? .clear : Color(red: Double(c.x), green: Double(c.y), blue: Double(c.z))
                    } pick: { t in
                        Board.shared.change(id) { $0.tint = t }
                    }
                    head("Highlight")
                    dots(Look.accents, i.accent) {
                        Look.highlight($0, light: false)
                    } pick: { a in
                        Board.shared.change(id) { $0.accent = a }
                    }
                    HStack {
                        Button("Remove") {
                            Board.shared.remove(id)
                            Windows.closeEditor()
                        }
                        Spacer()
                        Button("Done") { Windows.closeEditor() }.keyboardShortcut(.defaultAction)
                    }.padding(.top, 10)
                }.padding(EdgeInsets(top: 44, leading: 24, bottom: 24, trailing: 24)).frame(
                    maxWidth: .infinity, alignment: .leading)
            }
        }
        .foregroundStyle(Look.ink).frame(maxWidth: .infinity, maxHeight: .infinity).background(Look.base)
        .ignoresSafeArea()
        .onAppear {
            guard let i = item else { return }
            field = i.type == "weather" ? store.state.city : i.type == "youtube" ? store.state.channel : ""
            if let d = Face.day.date(from: i.opt("date")) { day = d }
            ready = true
        }
    }
    func dots(
        _ all: [String], _ now: String, _ c: @escaping (String) -> Color, pick: @escaping (String) -> Void
    ) -> some View {
        HStack(spacing: 8) {
            ForEach(all, id: \.self) { t in
                Button {
                    pick(t)
                } label: {
                    Circle().fill(c(t)).overlay(Circle().strokeBorder(.white.opacity(0.25), lineWidth: 1))
                        .overlay {
                            if t == "none" {
                                Image(systemName: "nosign").font(.system(size: 13)).foregroundStyle(Look.dim)
                            }
                        }.frame(width: 23, height: 23).padding(3).overlay(
                            Circle().strokeBorder(t == now ? Look.ink : .clear, lineWidth: 2))
                }.buttonStyle(.plain).help(t.capitalized).accessibilityLabel(t.capitalized)
            }
        }
    }
    @ViewBuilder func own(_ i: WidgetItem) -> some View {
        switch i.type {
        case "clock":
            head("Style")
            Picker(
                "",
                selection: Binding {
                    i.opt("style", "analog")
                } set: { v in
                    opt("style").wrappedValue = v
                }
            ) {
                Text("Round").tag("analog")
                Text("Digital").tag("digital")
            }.pickerStyle(.segmented).labelsHidden()
        case "weather":
            head("City")
            HStack {
                TextField("Type your city", text: $field).textFieldStyle(.roundedBorder).onSubmit {
                    live.setCity(field)
                }
                Button("Set") { live.setCity(field) }
            }
            if !live.weatherNote.isEmpty { head(live.weatherNote) }
        case "youtube":
            head("Channel")
            HStack {
                TextField("@name", text: $field).textFieldStyle(.roundedBorder).onSubmit {
                    live.setChannel(field)
                }
                Button("Set") { live.setChannel(field) }
            }
            if !live.channelNote.isEmpty { head(live.channelNote) }
        case "countdown":
            head("What are you waiting for?")
            TextField("Title", text: opt("title")).textFieldStyle(.roundedBorder)
            DatePicker("Day", selection: $day, displayedComponents: .date).onChange(of: day) { _, d in
                if ready { opt("date").wrappedValue = Face.day.string(from: d) }
            }
        case "quote":
            head("Text")
            TextField("Something you like", text: opt("text"), axis: .vertical).lineLimit(2...4)
                .textFieldStyle(.roundedBorder)
            TextField("Who said it (optional)", text: opt("by")).textFieldStyle(.roundedBorder)
            Picker(
                "Letters",
                selection: Binding {
                    i.opt("style", "plain")
                } set: { v in
                    opt("style").wrappedValue = v
                }
            ) {
                Text("Plain").tag("plain")
                Text("Serif").tag("serif")
                Text("Round").tag("round")
                Text("Typed").tag("typed")
            }
        case "system":
            head(i.size == "S" ? "Show two of these" : "Show")
            HStack(spacing: 5) {
                ForEach(Parts.all.filter { $0 != "bat" || live.hasBattery }, id: \.self) { p in
                    let yes = Parts.of(i).contains(p)
                    Button {
                        Board.shared.change(id) { Parts.toggle(&$0, p) }
                    } label: {
                        Text(Parts.names[p] ?? "").font(
                            .system(size: 11.5, weight: yes ? .semibold : .regular)
                        ).lineLimit(1).minimumScaleFactor(0.8).foregroundStyle(yes ? Look.ink : Look.dim)
                            .frame(maxWidth: .infinity).frame(height: 30).background(
                                RoundedRectangle(cornerRadius: 8).fill(yes ? Look.lit : Look.well)
                            ).overlay(
                                RoundedRectangle(cornerRadius: 8).strokeBorder(
                                    yes ? Look.accent(store.state.background) : Look.line, lineWidth: 1)
                            ).contentShape(Rectangle())
                    }.buttonStyle(.plain)
                }
            }
            if live.cards.count > 1 {
                head("Graphics card")
                Picker("", selection: opt("gpu")) {
                    Text("Whichever is busiest").tag("")
                    ForEach(live.cards.map(\.name), id: \.self) { Text($0).tag($0) }
                }.labelsHidden()
            }
            if i.size != "S" {
                head("Moving graph")
                Picker(
                    "",
                    selection: Binding {
                        i.opt("graph", "cpu")
                    } set: { v in
                        opt("graph").wrappedValue = v
                    }
                ) {
                    Text("Processor").tag("cpu")
                    Text("Graphics").tag("gpu")
                    Text("Memory").tag("mem")
                    Text("None").tag("none")
                }.pickerStyle(.segmented).labelsHidden()
            }
            head("Colours")
            Picker(
                "",
                selection: Binding {
                    i.opt("style", "mixed")
                } set: { v in
                    opt("style").wrappedValue = v
                }
            ) {
                Text("Colourful").tag("mixed")
                Text("Highlight colour").tag("one")
            }.pickerStyle(.segmented).labelsHidden()
        case "photo":
            Button(i.opt("path").isEmpty ? "Choose a photo…" : "Choose another photo…") {
                if let p = Windows.choose([.image]) { opt("path").wrappedValue = p }
            }
        default: EmptyView()
        }
    }
}

// Looks for a newer Mac version on the public release page. It only opens the page, nothing installs by itself.
enum News {
    static func newer(_ a: String, _ b: String) -> Bool {
        a.compare(b, options: .numeric) == .orderedDescending
    }
    static func look(_ loud: Bool) {
        Task { @MainActor in
            do {
                var r = URLRequest(
                    url: URL(
                        string: "https://api.github.com/repos/funsparktv-ai/WaveDesk/releases?per_page=30")!,
                    timeoutInterval: 15)
                r.setValue("WaveDesk", forHTTPHeaderField: "User-Agent")
                let (d, _) = try await URLSession.shared.data(for: r)
                guard let l = try JSONSerialization.jsonObject(with: d) as? [[String: Any]] else {
                    throw URLError(.cannotParseResponse)
                }
                let have = Bundle.main.infoDictionary?["CFBundleShortVersionString"] as? String ?? "0"
                let tags = l.compactMap { $0["tag_name"] as? String }.filter { $0.hasPrefix("mac-v") }.map {
                    String($0.dropFirst(5))
                }
                let best = tags.max { newer($1, $0) } ?? have
                if newer(best, have) {
                    let a = NSAlert()
                    a.messageText = "WaveDesk \(best) is out"
                    a.informativeText = "You have \(have). The download page opens in your browser."
                    a.addButton(withTitle: "Open the page")
                    a.addButton(withTitle: "Later")
                    NSApp.activate(ignoringOtherApps: true)
                    if a.runModal() == .alertFirstButtonReturn {
                        NSWorkspace.shared.open(
                            URL(
                                string: "https://github.com/funsparktv-ai/WaveDesk/releases/tag/mac-v\(best)")!
                        )
                    }
                } else if loud {
                    Windows.say("You have the newest version", "WaveDesk \(have)")
                }
            } catch {
                if loud { Windows.say("Couldn't check for updates", "Check your internet and try again.") }
            }
        }
    }
}

final class Bar: NSObject, NSMenuDelegate {
    let item = NSStatusBar.system.statusItem(withLength: NSStatusItem.squareLength)
    override init() {
        super.init()
        item.button?.image = NSImage(systemSymbolName: "water.waves", accessibilityDescription: "WaveDesk")
        let m = NSMenu()
        m.delegate = self
        item.menu = m
    }
    func menuNeedsUpdate(_ m: NSMenu) {
        m.removeAllItems()
        let s = Store.shared
        func sub(_ t: String, _ i: [NSMenuItem]) {
            let a = NSMenuItem(title: t, action: nil, keyEquivalent: "")
            let n = NSMenu()
            i.forEach { n.addItem($0) }
            a.submenu = n
            m.addItem(a)
        }
        sub(
            "Background",
            Backdrop.all.map { b in
                let a = Act(b.name + (b.id == "picture" || b.id == "video" ? "…" : "")) { Windows.use(b.id) }
                a.state = b.id == s.state.background ? .on : .off
                return a
            })
        if s.state.source != .otherPlayer {
            let u = Act("Music") {
                SongPlayer.shared.held = false
                s.state.music.toggle()
            }
            u.state = s.state.music ? .on : .off
            m.addItem(u)
        }
        sub(
            "Play",
            MusicSource.allCases.map { source in
                let a = Act(source.name) { MusicChoice.pick(source) }
                a.state = source == s.state.source ? .on : .off
                return a
            })
        m.addItem(.separator())
        sub("Add a widget", WidgetKind.all.map { k in Act(k.name) { Board.shared.add(k.type) } })
        m.addItem(
            Act(Board.shared.hidden ? "Show widgets" : "Hide widgets") {
                Board.shared.hidden.toggle()
                Board.shared.tidy()
            })
        sub(
            "Layouts",
            s.state.layouts.map { l in Act(l.name) { s.state.items = l.items } }
                + (s.state.layouts.isEmpty ? [] : [NSMenuItem.separator()]) + [
                    Act("Save this layout…") { Windows.open(.layouts) }
                ])
        m.addItem(.separator())
        m.addItem(Act("Open WaveDesk…") { Windows.open(.backgrounds) })
        m.addItem(Act("Music…") { Windows.open(.music) })
        m.addItem(Act("Settings…") { Windows.open(.settings) })
        m.addItem(.separator())
        m.addItem(Act("Quit WaveDesk") { NSApp.terminate(nil) })
    }
}
