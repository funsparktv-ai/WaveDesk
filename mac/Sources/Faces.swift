// What is drawn on each piece of glass. The glass itself is part of the background picture, see Engine.swift.
import SwiftUI

struct Face: View {
    let item: WidgetItem
    var preview = false
    @ObservedObject var live = Live.shared
    @ObservedObject var store = Store.shared
    @State private var adding = false
    @State private var text = ""
    @FocusState private var typing: Bool

    var light: Bool { item.tint == "white" }
    var ink: Color { light ? Color(red: 0.16, green: 0.12, blue: 0.30) : .white }
    var soft: Color { ink.opacity(0.78) }
    var acc: Color { Look.highlight(item.accent, light: light) }
    var small: Bool { item.cols == 1 }
    func f(_ s: CGFloat, _ w: Font.Weight = .semibold) -> Font {
        .system(size: s, weight: w).monospacedDigit()
    }

    var body: some View {
        content.frame(width: item.width, height: item.height).foregroundStyle(ink)
            .shadow(
                color: light ? .clear : .black.opacity(item.type == "photo" ? 0 : 0.30), radius: 2.5, y: 1
            )
            .contentShape(RoundedRectangle(cornerRadius: 29))
            .background {
                if store.state.background == "wallpaper" && item.tint != "none" && !preview {
                    let c = Look.tint(item.tint)
                    ZStack {
                        Frost()
                        RoundedRectangle(cornerRadius: 29).fill(
                            Color(red: Double(c.x), green: Double(c.y), blue: Double(c.z)).opacity(
                                Double(c.w)))
                        RoundedRectangle(cornerRadius: 29).strokeBorder(.white.opacity(0.24), lineWidth: 1)
                    }
                }
            }
    }
    @ViewBuilder var content: some View {
        switch item.type {
        case "clock": clock
        case "calendar": calendar
        case "weather": weather
        case "system": system
        case "todo": todo
        case "countdown": countdown
        case "music":
            MusicFace(small: small, preview: preview, ink: ink, accent: acc, font: { f($0, $1) })
        case "photo": photo
        case "quote": quote
        case "youtube": youtube
        default: EmptyView()
        }
    }
    func edit() { if !preview { Windows.edit(item.id) } }
    func empty(_ symbol: String, _ words: String) -> some View {
        Button(action: edit) {
            VStack(spacing: 10) {
                Image(systemName: symbol).font(.system(size: 28)).foregroundStyle(soft)
                Text(words).font(f(12.5, .regular)).foregroundStyle(soft).multilineTextAlignment(.center)
            }.frame(maxWidth: .infinity, maxHeight: .infinity).contentShape(Rectangle())
        }.buttonStyle(.plain)
    }
    func line() -> some View { Rectangle().fill(ink.opacity(0.16)).frame(height: 1) }

    // ---- clock and calendar
    var time: String { live.now.formatted(date: .omitted, time: .shortened) }
    func dial(_ size: CGFloat) -> some View {
        Canvas { g, z in
            let r = z.width / 2
            let c = CGPoint(x: r, y: r)
            let dark = Color(red: 0.13, green: 0.10, blue: 0.29)
            let red = item.accent == "white" ? Color(red: 0.94, green: 0.28, blue: 0.51) : acc
            g.fill(
                Path(ellipseIn: CGRect(origin: .zero, size: z)),
                with: .color(Color(red: 0.98, green: 0.97, blue: 1).opacity(0.96)))
            func at(_ turn: Double, _ d: CGFloat) -> CGPoint {
                CGPoint(x: c.x + sin(turn * 2 * .pi) * d, y: c.y - cos(turn * 2 * .pi) * d)
            }
            for i in 0..<60 {
                let h = i % 5 == 0
                let t = Double(i) / 60
                var p = Path()
                p.move(to: at(t, r * (h ? 0.82 : 0.89)))
                p.addLine(to: at(t, r * 0.94))
                g.stroke(p, with: .color(dark.opacity(h ? 1 : 0.4)), lineWidth: h ? r * 0.033 : 1)
            }
            let d = Calendar.current.dateComponents([.hour, .minute, .second], from: live.now)
            let s = Double(d.second ?? 0)
            let m = Double(d.minute ?? 0) + s / 60
            let h = Double((d.hour ?? 0) % 12) + m / 60
            func hand(_ t: Double, _ l: CGFloat, _ back: CGFloat, _ w: CGFloat, _ k: Color) {
                var p = Path()
                p.move(to: at(t + 0.5, back))
                p.addLine(to: at(t, l))
                g.stroke(p, with: .color(k), style: StrokeStyle(lineWidth: w, lineCap: .round))
            }
            hand(h / 12, r * 0.53, 0, r * 0.09, dark)
            hand(m / 60, r * 0.78, 0, r * 0.063, dark)
            hand(s / 60, r * 0.84, r * 0.18, 1.8, red)
            g.fill(
                Path(
                    ellipseIn: CGRect(x: c.x - r * 0.06, y: c.y - r * 0.06, width: r * 0.12, height: r * 0.12)
                ), with: .color(red))
        }.frame(width: size, height: size)
    }
    @ViewBuilder var clock: some View {
        let long = time.count > 5
        if item.opt("style", "analog") == "digital" {
            if small {
                VStack(spacing: 4) {
                    Text(live.now.formatted(.dateTime.weekday(.wide))).font(f(15)).foregroundStyle(acc)
                    Text(time).font(f(long ? 32 : 46)).minimumScaleFactor(0.6).lineLimit(1)
                    Text(live.now.formatted(.dateTime.day().month(.wide))).font(f(14, .regular))
                        .foregroundStyle(soft)
                }.padding(8)
            } else {
                VStack(alignment: .leading, spacing: 2) {
                    Text(time).font(f(long ? 62 : 80)).lineLimit(1).minimumScaleFactor(0.6)
                    HStack {
                        Text(live.now.formatted(.dateTime.weekday(.wide))).font(f(17)).foregroundStyle(acc)
                        Spacer()
                        Text(live.now.formatted(.dateTime.day().month(.wide).year())).font(f(15, .regular))
                            .foregroundStyle(soft)
                    }
                }.padding(.horizontal, 20)
            }
        } else if small {
            dial(132)
        } else {
            HStack(spacing: 16) {
                dial(128)
                VStack(alignment: .leading, spacing: 3) {
                    Text(time).font(f(long ? 30 : 42)).lineLimit(1).minimumScaleFactor(0.6)
                    Text(live.now.formatted(.dateTime.weekday(.wide))).font(f(16)).foregroundStyle(acc)
                    Text(live.now.formatted(.dateTime.day().month(.wide))).font(f(14, .regular))
                        .foregroundStyle(soft)
                }
                Spacer(minLength: 0)
            }.padding(.horizontal, 16)
        }
    }
    func month(_ px: CGFloat) -> some View {
        let c = Calendar.current
        let one = c.date(from: c.dateComponents([.year, .month], from: live.now))!
        let off = (c.component(.weekday, from: one) - c.firstWeekday + 7) % 7
        let days = c.range(of: .day, in: .month, for: live.now)!.count
        let today = c.component(.day, from: live.now)
        let rows = (off + days + 6) / 7
        return Grid(horizontalSpacing: 0, verticalSpacing: 0) {
            GridRow {
                ForEach(0..<7, id: \.self) { i in
                    let w = (i + c.firstWeekday - 1) % 7
                    Text(c.veryShortWeekdaySymbols[w]).font(f(px * 0.9)).foregroundStyle(
                        ink.opacity(w == 0 || w == 6 ? 0.5 : 0.75)
                    ).frame(maxWidth: .infinity, maxHeight: .infinity)
                }
            }
            ForEach(0..<rows, id: \.self) { r in
                GridRow {
                    ForEach(0..<7, id: \.self) { i in
                        let n = r * 7 + i - off + 1
                        let w = (i + c.firstWeekday - 1) % 7
                        ZStack {
                            if n == today { Circle().fill(acc).frame(width: px * 1.85, height: px * 1.85) }
                            if n >= 1 && n <= days {
                                Text("\(n)").font(f(px)).foregroundStyle(
                                    n == today
                                        ? (item.accent == "white" && light
                                            ? .white : Color(red: 0.16, green: 0.11, blue: 0.33))
                                        : ink.opacity(w == 0 || w == 6 ? 0.6 : 1))
                            }
                        }.frame(maxWidth: .infinity, maxHeight: .infinity)
                    }
                }
            }
        }
    }
    @ViewBuilder var calendar: some View {
        if item.size == "V" {
            VStack(spacing: 2) {
                Text(live.now.formatted(.dateTime.weekday(.wide))).font(f(15)).foregroundStyle(acc)
                Text(live.now.formatted(.dateTime.day())).font(f(68))
                Text(live.now.formatted(.dateTime.month(.wide))).font(f(15))
                line().padding(.vertical, 8).padding(.horizontal, 6)
                month(11)
            }.padding(12).padding(.top, 6)
        } else {
            VStack(alignment: .leading, spacing: 3) {
                Text(live.now.formatted(.dateTime.month(.wide))).font(f(13)).foregroundStyle(acc).padding(
                    .leading, 5)
                month(10.5)
            }.padding(EdgeInsets(top: 11, leading: 11, bottom: 10, trailing: 11))
        }
    }

    // ---- weather
    func deg(_ c: Double) -> String { "\(Int((store.state.celsius ? c : c * 9 / 5 + 32).rounded()))°" }
    func sky(_ c: Int, _ day: Bool, _ s: CGFloat) -> some View {
        Image(systemName: Live.symbol(c, day)).symbolRenderingMode(.multicolor).font(.system(size: s))
    }
    func hour(_ d: Date) -> String { d.formatted(.dateTime.hour()) }
    @ViewBuilder var weather: some View {
        if let w = live.weather {
            if small {
                VStack(alignment: .leading, spacing: 0) {
                    Text(store.state.cityName).font(f(15)).foregroundStyle(acc).lineLimit(1)
                    HStack {
                        Text(deg(w.temp)).font(f(42))
                        Spacer()
                        sky(w.code, w.day, 28)
                    }
                    Spacer(minLength: 0)
                    Text(Live.words(w.code, w.day)).font(f(14))
                    Text("H \(deg(w.high))  L \(deg(w.low))").font(f(13, .regular)).foregroundStyle(soft)
                }.padding(14)
            } else {
                VStack(spacing: 0) {
                    HStack(alignment: .top) {
                        VStack(alignment: .leading, spacing: 0) {
                            Text(store.state.cityName).font(f(16)).foregroundStyle(acc).lineLimit(1)
                            Text(deg(w.temp)).font(f(38))
                        }
                        Spacer()
                        VStack(alignment: .trailing, spacing: 2) {
                            sky(w.code, w.day, 20).frame(height: 22)
                            Text(Live.words(w.code, w.day)).font(f(14))
                            Text("H \(deg(w.high))  L \(deg(w.low))").font(f(13, .regular)).foregroundStyle(
                                soft)
                        }
                    }
                    line().padding(.vertical, 6)
                    HStack(spacing: 0) {
                        ForEach(Array(w.hours.prefix(6).enumerated()), id: \.offset) { _, h in
                            VStack(spacing: 3) {
                                Text(hour(h.at)).font(f(11)).foregroundStyle(soft)
                                sky(h.code, h.day, 15).frame(height: 18)
                                Text(deg(h.temp)).font(f(13))
                            }.frame(maxWidth: .infinity)
                        }
                    }
                    if item.size == "L" {
                        line().padding(.vertical, 7)
                        VStack(spacing: 0) {
                            ForEach(Array(w.days.prefix(5).enumerated()), id: \.offset) { i, d in
                                HStack {
                                    Text(i == 0 ? "Today" : d.at.formatted(.dateTime.weekday(.wide))).frame(
                                        width: 110, alignment: .leading)
                                    sky(d.code, true, 15).frame(width: 60)
                                    Spacer()
                                    Text(deg(d.temp))
                                    Text(deg(d.low)).foregroundStyle(ink.opacity(0.62)).frame(
                                        width: 44, alignment: .trailing)
                                }.font(f(14)).frame(maxHeight: .infinity)
                            }
                        }
                    } else {
                        Spacer(minLength: 0)
                    }
                }.padding(EdgeInsets(top: 12, leading: 16, bottom: 10, trailing: 16))
            }
        } else {
            empty(
                "cloud.sun",
                store.state.city.isEmpty
                    ? "Click to set your city"
                    : live.weatherNote.isEmpty ? "Getting the weather" : live.weatherNote)
        }
    }

    // ---- this Mac
    func ring(_ v: Double?, _ c: Color, _ symbol: String, _ name: String, _ size: CGFloat) -> some View {
        VStack(spacing: 2) {
            ZStack {
                Circle().stroke(ink.opacity(0.18), lineWidth: size * 0.13)
                Circle().trim(from: 0, to: max(0.004, v ?? 0)).stroke(
                    c, style: StrokeStyle(lineWidth: size * 0.13, lineCap: .round)
                ).rotationEffect(.degrees(-90))
                Image(systemName: symbol).font(.system(size: size * 0.32, weight: .medium))
            }.frame(width: size, height: size).padding(.bottom, 7)
            Text(v.map { "\(Int(($0 * 100).rounded()))%" } ?? "–").font(f(15))
            Text(name).font(f(11.5, .regular)).foregroundStyle(soft).lineLimit(1).minimumScaleFactor(0.8)
        }.frame(maxWidth: .infinity)
    }
    func partColor(_ p: String) -> Color {
        if item.opt("style") == "one" { return acc }
        switch p {
        case "cpu": return Color(red: 0.47, green: 0.75, blue: 1)
        case "gpu": return Color(red: 0.73, green: 0.61, blue: 1)
        case "mem":
            return live.memory > 0.9
                ? Color(red: 1, green: 0.43, blue: 0.39) : Color(red: 1, green: 0.81, blue: 0.43)
        case "bat": return Color(red: 0.49, green: 0.94, blue: 0.69)
        default: return Color(red: 1, green: 0.56, blue: 0.75)
        }
    }
    var system: some View {
        let on = Parts.of(item)
        let graph = item.opt("graph", "cpu")
        let h = live.past[graph] ?? []
        let size: CGFloat = on.count > 4 ? 45 : 50
        return ZStack {
            if !small && h.count > 1 {
                Canvas { g, z in
                    var p = Path()
                    p.move(to: CGPoint(x: 0, y: z.height))
                    for (i, v) in h.enumerated() {
                        p.addLine(
                            to: CGPoint(x: z.width * CGFloat(i) / CGFloat(h.count - 1), y: z.height - v * 60))
                    }
                    p.addLine(to: CGPoint(x: z.width, y: z.height))
                    g.fill(p, with: .color(partColor(graph).opacity(0.18)))
                }.clipShape(RoundedRectangle(cornerRadius: 29))
            }
            HStack(spacing: 0) {
                ForEach(on, id: \.self) { p in
                    ring(
                        live.value(p, item.opt("gpu")), partColor(p), Parts.symbol(p, live.plugged),
                        Parts.names[p] ?? "", size)
                }
            }.padding(.horizontal, small ? 6 : 10)
        }
    }

    // ---- to do
    func begin() {
        if preview { return }
        Board.shared.keyboard(item.id)
        adding = true
        DispatchQueue.main.async { typing = true }
    }
    func stop() {
        adding = false
        text = ""
    }
    var todo: some View {
        VStack(alignment: .leading, spacing: 0) {
            HStack {
                Text("To do").font(f(17)).foregroundStyle(acc)
                Spacer()
                let left = store.state.tasks.filter { $0.done.isEmpty }.count
                Text(left > 0 ? "\(left) left" : store.state.tasks.isEmpty ? "" : "All done").font(
                    f(13, .regular)
                ).foregroundStyle(soft)
                Button {
                    adding ? stop() : begin()
                } label: {
                    Image(systemName: "plus").font(.system(size: 13, weight: .semibold)).frame(
                        width: 24, height: 24
                    ).background(Circle().fill(ink.opacity(0.16)))
                }.buttonStyle(.plain).help("Add a task").accessibilityLabel("Add a task")
            }.frame(height: 26).padding(.bottom, 5)
            if adding {
                TextField(
                    "", text: $text,
                    prompt: Text("Type a task and press Return").foregroundStyle(ink.opacity(0.7))
                ).textFieldStyle(.plain).font(f(14, .regular)).focused($typing).frame(height: 30).onAppear {
                    typing = true
                }.onSubmit {
                    let t = text.trimmingCharacters(in: .whitespaces)
                    if t.isEmpty {
                        adding = false
                    } else {
                        store.state.tasks.append(TodoTask(text: String(t.prefix(200))))
                        text = ""
                        typing = true
                    }
                }.onExitCommand {
                    adding = false
                    text = ""
                }.onChange(of: typing) { _, now in if !now && text.isEmpty { adding = false } }
            }
            if store.state.tasks.isEmpty && !adding {
                Button {
                    begin()
                } label: {
                    Text("Nothing to do. Click to add a task").font(f(13, .regular)).foregroundStyle(soft)
                        .frame(maxWidth: .infinity, maxHeight: .infinity).contentShape(Rectangle())
                }.buttonStyle(.plain)
            } else {
                ScrollView(showsIndicators: false) {
                    VStack(alignment: .leading, spacing: 0) {
                        ForEach(store.state.tasks) { t in
                            Button {
                                if let i = store.state.tasks.firstIndex(where: { $0.id == t.id }) {
                                    store.state.tasks[i].done = t.done.isEmpty ? Store.today : ""
                                }
                            } label: {
                                HStack(spacing: 9) {
                                    Image(systemName: t.done.isEmpty ? "circle" : "checkmark.circle.fill")
                                        .font(.system(size: 16)).foregroundStyle(
                                            t.done.isEmpty ? ink.opacity(0.8) : acc)
                                    Text(t.text).font(f(14, .regular)).strikethrough(!t.done.isEmpty)
                                        .foregroundStyle(ink.opacity(t.done.isEmpty ? 1 : 0.55)).lineLimit(1)
                                    Spacer(minLength: 0)
                                }.frame(height: 31).contentShape(Rectangle())
                            }.buttonStyle(.plain).contextMenu {
                                Button("Delete this task") { store.state.tasks.removeAll { $0.id == t.id } }
                            }
                        }
                    }
                }
            }
        }.padding(EdgeInsets(top: 11, leading: 16, bottom: 6, trailing: 13))
    }

    // ---- countdown
    static let day: DateFormatter = {
        let d = DateFormatter()
        d.locale = Locale(identifier: "en_US_POSIX")
        d.dateFormat = "yyyy-MM-dd"
        return d
    }()
    @ViewBuilder var countdown: some View {
        let c = Calendar.current
        let own = !item.opt("date").isEmpty || !item.opt("title").isEmpty
        let to =
            own
            ? Face.day.date(from: item.opt("date"))
            : c.date(from: DateComponents(year: c.component(.year, from: live.now) + 1, month: 1, day: 1))
        let title = item.opt("title", own ? "" : "New Year")
        if let to {
            let n = c.dateComponents([.day], from: c.startOfDay(for: live.now), to: to).day ?? 0
            let word = n == 0 ? "It's today" : (abs(n) == 1 ? "day" : "days") + (n > 0 ? " to go" : " ago")
            let number = VStack(spacing: 0) {
                Text(abs(n).formatted()).font(f(abs(n) > 999 ? 44 : 62)).foregroundStyle(acc).lineLimit(1)
                    .minimumScaleFactor(0.5)
                Text(word).font(f(13, .regular)).foregroundStyle(soft)
            }
            if small {
                VStack(spacing: 2) {
                    number
                    Text(title).font(f(15)).lineLimit(1)
                }.padding(8)
            } else {
                HStack(spacing: 14) {
                    number.frame(width: 136)
                    VStack(alignment: .leading, spacing: 4) {
                        Text(title).font(f(20)).lineLimit(2)
                        Text(to.formatted(.dateTime.day().month(.wide).year())).font(f(14, .regular))
                            .foregroundStyle(soft)
                    }
                    Spacer(minLength: 0)
                }.padding(.horizontal, 12)
            }
        } else {
            empty("hourglass", "\(title)\nClick to pick a day")
        }
    }

    // ---- photo and quote
    @ViewBuilder var photo: some View {
        if let i = Thumbs.photo(item.opt("path"), item.width * 2) {
            Button(action: edit) {
                Image(decorative: i, scale: 2).resizable().aspectRatio(contentMode: .fill).frame(
                    width: item.width, height: item.height
                ).clipShape(RoundedRectangle(cornerRadius: 29)).overlay(
                    RoundedRectangle(cornerRadius: 29).strokeBorder(.white.opacity(0.25), lineWidth: 1))
            }.buttonStyle(.plain)
        } else {
            empty("photo", "Click to choose a photo")
        }
    }
    var quote: some View {
        Button(action: edit) {
            VStack(spacing: 6) {
                Text(item.opt("text", "Click to write something")).font(
                    .system(
                        size: 34, weight: .semibold,
                        design: item.opt("style") == "serif"
                            ? .serif
                            : item.opt("style") == "round"
                                ? .rounded : item.opt("style") == "typed" ? .monospaced : .default)
                ).foregroundStyle(acc).multilineTextAlignment(.center).minimumScaleFactor(0.32)
                if !item.opt("by").isEmpty {
                    Text(item.opt("by")).font(f(13, .regular)).foregroundStyle(soft)
                }
            }.padding(16).frame(maxWidth: .infinity, maxHeight: .infinity).contentShape(Rectangle())
        }.buttonStyle(.plain)
    }

    // ---- YouTube
    @ViewBuilder var youtube: some View {
        if let c = live.channel {
            let left = VStack(alignment: .leading, spacing: 2) {
                HStack(spacing: 7) {
                    RoundedRectangle(cornerRadius: 5).fill(Color(red: 1, green: 0.19, blue: 0.25)).frame(
                        width: 24, height: 17
                    ).overlay(Image(systemName: "play.fill").font(.system(size: 8)).foregroundStyle(.white))
                    Text(c.name).font(f(14)).lineLimit(1).minimumScaleFactor(0.8)
                }
                Text(c.subs.isEmpty ? "–" : c.subs).font(f(c.subs.count > 5 ? 32 : 42)).foregroundStyle(acc)
                    .lineLimit(1)
                Text(c.subs == "1" ? "subscriber" : "subscribers").font(f(13, .regular)).foregroundStyle(soft)
                Spacer(minLength: 0)
            }.frame(width: 128, alignment: .leading)
            if small {
                left.padding(16)
            } else {
                HStack(alignment: .top, spacing: 14) {
                    left
                    VStack(alignment: .leading, spacing: 9) {
                        ForEach(c.videos.prefix(3), id: \.id) { v in
                            Button {
                                if !preview, let u = URL(string: "https://www.youtube.com/watch?v=\(v.id)") {
                                    NSWorkspace.shared.open(u)
                                }
                            } label: {
                                VStack(alignment: .leading, spacing: 1) {
                                    Text(v.title).font(f(12.5)).lineLimit(1)
                                    Text("\(Live.short(v.views)) views, \(Live.ago(v.at))").font(
                                        f(11, .regular)
                                    ).foregroundStyle(soft).lineLimit(1)
                                }.frame(maxWidth: .infinity, alignment: .leading).contentShape(Rectangle())
                            }.buttonStyle(.plain)
                        }
                    }
                }.padding(16)
            }
        } else {
            empty(
                "play.rectangle",
                store.state.channel.isEmpty
                    ? "Click to add your channel" : live.channelNote.isEmpty ? "Loading" : live.channelNote)
        }
    }
}

// Small pictures, made once and kept
enum Thumbs {
    private static var scenes: [String: CGImage] = [:], photos: [String: CGImage] = [:]
    static func of(_ id: String) -> CGImage? {
        if let i = scenes[id] { return i }
        if ["wallpaper", "picture", "video"].contains(id) { return nil }
        let i = Engine.shared.picture(
            scene: id, size: CGSize(width: 1440, height: 900), scale: 0.28, t: 20,
            hour: id == "plain" ? 17.7 : 0)
        scenes[id] = i
        return i
    }
    static func photo(_ path: String, _ size: CGFloat) -> CGImage? {
        if path.isEmpty { return nil }
        let k = path + "|\(Int(size))"
        if let i = photos[k] { return i }
        guard let s = CGImageSourceCreateWithURL(URL(fileURLWithPath: path) as CFURL, nil),
            let i = CGImageSourceCreateThumbnailAtIndex(
                s, 0,
                [
                    kCGImageSourceCreateThumbnailFromImageAlways: true,
                    kCGImageSourceThumbnailMaxPixelSize: Int(size * 1.4),
                    kCGImageSourceCreateThumbnailWithTransform: true,
                ] as CFDictionary)
        else { return nil }
        if photos.count > 24 { photos.removeAll() }
        photos[k] = i
        return i
    }
}
