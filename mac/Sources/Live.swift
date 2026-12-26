// What the widgets show: this Mac's numbers, the weather and a YouTube channel. The Mac's own numbers never leave it.
import AppKit
import IOKit
import IOKit.ps
import Metal

final class Live: ObservableObject {
    static let shared = Live()
    @Published var now = Date()
    @Published var cpu = 0.0
    @Published var memory = 0.0
    @Published var battery = 1.0
    @Published var plugged = true
    @Published var disk = 0.0
    @Published var hasBattery = true
    @Published var past = [
        "cpu": [Double](repeating: 0, count: 60), "gpu": [Double](repeating: 0, count: 60),
        "mem": [Double](repeating: 0, count: 60),
    ]
    struct Card {
        var name: String
        var id: UInt64
        var load: Double
    }  // load is -1 when this Mac doesn't say
    @Published var cards: [Card] = []
    private var listed = false
    func remember(_ k: String, _ v: Double) {
        past[k]?.removeFirst()
        past[k]?.append(max(0, v))
    }
    // One number of the System widget. "" as the card means whichever is busiest.
    func value(_ part: String, _ card: String = "") -> Double? {
        switch part {
        case "cpu": return cpu
        case "mem": return memory
        case "disk": return disk
        case "bat": return hasBattery ? battery : nil
        default:
            let l = cards.first { $0.name == card }?.load ?? cards.map(\.load).max() ?? -1
            return l < 0 ? nil : l
        }
    }
    // How busy each graphics chip is, from the same place Activity Monitor reads it
    private func graphics() {
        if !listed {
            listed = true
            cards = MTLCopyAllDevices().map { Card(name: $0.name, id: $0.registryID, load: -1) }
        }
        for i in cards.indices {
            let s = IOServiceGetMatchingService(kIOMainPortDefault, IORegistryEntryIDMatching(cards[i].id))
            if s == 0 { continue }
            defer { IOObjectRelease(s) }
            let k = "PerformanceStatistics" as CFString
            func look(_ o: UInt32) -> [String: Any]? {
                IORegistryEntrySearchCFProperty(s, kIOServicePlane, k, kCFAllocatorDefault, IOOptionBits(o))
                    as? [String: Any]
            }
            let d =
                look(0) ?? look(UInt32(kIORegistryIterateRecursively))
                ?? look(UInt32(kIORegistryIterateRecursively | kIORegistryIterateParents))
            let n = (d?["Device Utilization %"] ?? d?["GPU Activity(%)"]) as? NSNumber
            cards[i].load = n.map { min(1, max(0, $0.doubleValue / 100)) } ?? -1
        }
        remember("gpu", value("gpu") ?? 0)
    }
    struct Slot {
        var at: Date
        var temp: Double
        var low = 0.0
        var code: Int
        var day = true
    }
    struct Weather {
        var temp: Double
        var high: Double
        var low: Double
        var code: Int
        var day: Bool
        var hours: [Slot]
        var days: [Slot]
    }
    @Published var weather: Weather?
    @Published var weatherNote = ""
    struct Video {
        var id: String
        var title: String
        var views: Int
        var at: Date
    }
    struct Channel {
        var name: String
        var subs: String
        var videos: [Video]
    }
    @Published var channel: Channel?
    @Published var channelNote = ""
    private var ticks: [UInt32] = [], weatherDue = Date.distantPast, channelDue = Date.distantPast,
        weatherBusy = false, channelBusy = false, slow = 0

    func tick(_ s: SavedState) {  // once a second, only while the desktop can be seen
        now = Date()
        if Store.demo && !Checks.online {
            demo()
            return
        }
        let types = Set(s.items.map { $0.type })
        if types.contains("system") {
            sample()
            if s.items.contains(where: {
                $0.type == "system" && Parts.of($0).contains("gpu") || $0.opt("graph") == "gpu"
            }) || !listed {
                graphics()
            }
            slow += 1
            if slow % 30 == 1 { rest() }
        }
        if types.contains("weather") && s.lat != 0 && now > weatherDue && !weatherBusy { getWeather(s) }
        if types.contains("youtube") && !s.channel.isEmpty && now > channelDue && !channelBusy {
            getChannel(s.channel)
        }
    }

    // ---- this Mac
    private func sample() {
        var i = host_cpu_load_info()
        var n = mach_msg_type_number_t(MemoryLayout<host_cpu_load_info>.size / MemoryLayout<integer_t>.size)
        let ok = withUnsafeMutablePointer(to: &i) {
            $0.withMemoryRebound(to: integer_t.self, capacity: Int(n)) {
                host_statistics(mach_host_self(), HOST_CPU_LOAD_INFO, $0, &n)
            }
        }
        if ok == KERN_SUCCESS {
            let t = [i.cpu_ticks.0, i.cpu_ticks.1, i.cpu_ticks.2, i.cpu_ticks.3]
            if ticks.count == 4 {
                let d = zip(t, ticks).map { Double($0 &- $1) }
                let all = d.reduce(0, +)
                if all > 0 {
                    cpu = 1 - d[2] / all
                    remember("cpu", cpu)
                }
            }
            ticks = t
        }
        var v = vm_statistics64()
        var m = mach_msg_type_number_t(MemoryLayout<vm_statistics64>.size / MemoryLayout<integer_t>.size)
        let fine = withUnsafeMutablePointer(to: &v) {
            $0.withMemoryRebound(to: integer_t.self, capacity: Int(m)) {
                host_statistics64(mach_host_self(), HOST_VM_INFO64, $0, &m)
            }
        }
        if fine == KERN_SUCCESS {  // the same sum as "Memory Used" in Activity Monitor: apps, wired and compressed
            let used =
                (Double(v.internal_page_count) - Double(v.purgeable_count) + Double(v.wire_count)
                    + Double(v.compressor_page_count)) * Double(vm_kernel_page_size)
            memory = min(1, max(0, used / Double(ProcessInfo.processInfo.physicalMemory)))
            remember("mem", memory)
        }
    }
    private func rest() {
        if let r = try? URL(fileURLWithPath: "/System/Volumes/Data").resourceValues(forKeys: [
            .volumeTotalCapacityKey, .volumeAvailableCapacityForImportantUsageKey,
        ]), let all = r.volumeTotalCapacity, let free = r.volumeAvailableCapacityForImportantUsage, all > 0 {
            disk = 1 - Double(free) / Double(all)
        }
        plugged = !Cover.onBattery
        battery = 1
        var found = false
        if let i = IOPSCopyPowerSourcesInfo()?.takeRetainedValue(),
            let l = IOPSCopyPowerSourcesList(i)?.takeRetainedValue() as? [CFTypeRef]
        {
            for p in l {
                if let d = IOPSGetPowerSourceDescription(i, p)?.takeUnretainedValue() as? [String: Any],
                    d[kIOPSTypeKey] as? String == kIOPSInternalBatteryType,
                    let c = d[kIOPSCurrentCapacityKey] as? Int, let m = d[kIOPSMaxCapacityKey] as? Int, m > 0
                {
                    battery = Double(c) / Double(m)
                    found = true
                }
            }
        }
        hasBattery = found
    }

    // ---- weather from Open-Meteo, which needs no account
    static func json(_ u: String) async throws -> [String: Any] {
        var r = URLRequest(url: URL(string: u)!, timeoutInterval: 12)
        r.setValue("WaveDesk", forHTTPHeaderField: "User-Agent")
        let (d, _) = try await URLSession.shared.data(for: r)
        return try JSONSerialization.jsonObject(with: d) as? [String: Any] ?? [:]
    }
    func setCity(_ c: String) {
        let c = c.trimmingCharacters(in: .whitespaces)
        Store.shared.state.city = c
        weather = nil
        if c.isEmpty {
            Store.shared.state.lat = 0
            Store.shared.state.lon = 0
            weatherNote = ""
            return
        }
        weatherNote = "Looking up \(c)…"
        Task { @MainActor in
            do {
                var q = URLComponents(string: "https://geocoding-api.open-meteo.com/v1/search")!
                q.queryItems = [
                    URLQueryItem(name: "count", value: "1"), URLQueryItem(name: "language", value: "en"),
                    URLQueryItem(name: "format", value: "json"), URLQueryItem(name: "name", value: c),
                ]
                let j = try await Live.json(q.string!)
                guard let f = (j["results"] as? [[String: Any]])?.first, let a = f["latitude"] as? Double,
                    let o = f["longitude"] as? Double
                else {
                    weatherNote = "City not found"
                    return
                }
                Store.shared.state.lat = (a * 100).rounded() / 100
                Store.shared.state.lon = (o * 100).rounded() / 100
                Store.shared.state.cityName = f["name"] as? String ?? c
                weatherNote = [f["name"], f["admin1"], f["country"]].compactMap { $0 as? String }.joined(
                    separator: ", ")
                weatherDue = .distantPast
                getWeather(Store.shared.state)
            } catch { weatherNote = "No answer, check your internet" }
        }
    }
    private func getWeather(_ s: SavedState) {
        weatherBusy = true
        let lat = s.lat
        let lon = s.lon
        Task { @MainActor in
            do {
                let j = try await Live.json(
                    "https://api.open-meteo.com/v1/forecast?latitude=\(lat)&longitude=\(lon)&current=temperature_2m,weather_code,is_day&hourly=temperature_2m,weather_code,is_day&forecast_hours=7&daily=temperature_2m_max,temperature_2m_min,weather_code&forecast_days=6&timezone=auto"
                )
                func n(_ a: Any?, _ k: String, _ i: Int) -> Double {
                    ((a as? [String: Any])?[k] as? [Any]).flatMap {
                        i < $0.count ? ($0[i] as? NSNumber)?.doubleValue : nil
                    } ?? 0
                }
                func times(_ a: Any?, _ f: String) -> [Date] {
                    let d = DateFormatter()
                    d.locale = Locale(identifier: "en_US_POSIX")
                    d.dateFormat = f
                    return ((a as? [String: Any])?["time"] as? [String] ?? []).compactMap { d.date(from: $0) }
                }
                let c = j["current"] as? [String: Any] ?? [:]
                let h = j["hourly"]
                let y = j["daily"]
                func q(_ k: String) -> Double { (c[k] as? NSNumber)?.doubleValue ?? 0 }
                guard c["temperature_2m"] != nil else { throw URLError(.cannotParseResponse) }
                var hours: [Slot] = []
                var days: [Slot] = []
                for (i, t) in times(h, "yyyy-MM-dd'T'HH:mm").enumerated() {
                    hours.append(
                        Slot(
                            at: t, temp: n(h, "temperature_2m", i), code: Int(n(h, "weather_code", i)),
                            day: n(h, "is_day", i) > 0))
                }
                for (i, t) in times(y, "yyyy-MM-dd").enumerated() {
                    days.append(
                        Slot(
                            at: t, temp: n(y, "temperature_2m_max", i), low: n(y, "temperature_2m_min", i),
                            code: Int(n(y, "weather_code", i))))
                }
                if Store.shared.state.lat == lat && Store.shared.state.lon == lon {
                    weather = Weather(
                        temp: q("temperature_2m"), high: days.first?.temp ?? 0, low: days.first?.low ?? 0,
                        code: Int(q("weather_code")), day: q("is_day") > 0, hours: hours, days: days)
                }
                weatherDue = Date().addingTimeInterval(1200)
            } catch {
                if weather == nil { weatherNote = "No weather right now, trying again soon" }
                weatherDue = Date().addingTimeInterval(180)
            }
            weatherBusy = false
        }
    }
    static func words(_ c: Int, _ day: Bool) -> String {
        switch c {
        case 0: return day ? "Sunny" : "Clear"
        case 1: return "Mostly clear"
        case 2: return "Partly cloudy"
        case 3: return "Cloudy"
        case ...48: return "Fog"
        case ...57: return "Drizzle"
        case ...67: return "Rain"
        case ...77: return "Snow"
        case ...82: return "Showers"
        case ...86: return "Snow showers"
        default: return "Storm"
        }
    }
    static func symbol(_ c: Int, _ day: Bool) -> String {
        switch c {
        case 0: return day ? "sun.max.fill" : "moon.stars.fill"
        case 1, 2: return day ? "cloud.sun.fill" : "cloud.moon.fill"
        case 3: return "cloud.fill"
        case ...48: return "cloud.fog.fill"
        case ...57: return "cloud.drizzle.fill"
        case ...67: return "cloud.rain.fill"
        case ...77: return "cloud.snow.fill"
        case ...82: return "cloud.heavyrain.fill"
        case ...86: return "cloud.snow.fill"
        default: return "cloud.bolt.rain.fill"
        }
    }

    // ---- the channel's public page and video feed, what anyone sees without signing in
    static func first(_ t: String, _ p: String, _ o: NSRegularExpression.Options = []) -> String {
        guard let r = try? NSRegularExpression(pattern: p, options: o),
            let m = r.firstMatch(in: t, range: NSRange(t.startIndex..., in: t)), m.numberOfRanges > 1,
            let g = Range(m.range(at: 1), in: t)
        else { return "" }
        return String(t[g])
    }
    static func plain(_ t: String) -> String {
        t.replacingOccurrences(of: "&lt;", with: "<").replacingOccurrences(of: "&gt;", with: ">")
            .replacingOccurrences(of: "&quot;", with: "\"").replacingOccurrences(of: "&#39;", with: "'")
            .replacingOccurrences(of: "&amp;", with: "&")
    }
    static func text(_ u: String) async throws -> String {
        guard let u = URL(string: u) else { throw URLError(.badURL) }
        var r = URLRequest(url: u, timeoutInterval: 15)
        r.setValue("Mozilla/5.0", forHTTPHeaderField: "User-Agent")
        r.setValue("en", forHTTPHeaderField: "Accept-Language")
        return String(decoding: try await URLSession.shared.data(for: r).0, as: UTF8.self)
    }
    func setChannel(_ h: String) {
        var h = h.trimmingCharacters(in: .whitespaces)
        if let i = h.lastIndex(of: "/") { h = String(h[h.index(after: i)...]) }
        if !h.isEmpty && !h.hasPrefix("@") { h = "@" + h }
        Store.shared.state.channel = h
        channel = nil
        channelNote = h.isEmpty ? "" : "Looking up \(h)…"
        channelDue = .distantPast
        if !h.isEmpty { getChannel(h) }
    }
    private func getChannel(_ h: String) {
        channelBusy = true
        Task { @MainActor in
            do {
                let page = try await Live.text(
                    "https://www.youtube.com/"
                        + (h.addingPercentEncoding(withAllowedCharacters: .urlPathAllowed) ?? h))
                let id = Live.first(page, "\"externalId\":\"(UC[\\w-]+)\"")
                if id.isEmpty {
                    channelNote = "Couldn't find that channel"
                    channelDue = Date().addingTimeInterval(3600)
                    channelBusy = false
                    return
                }
                var subs = Live.first(
                    page,
                    NSRegularExpression.escapedPattern(for: h) + "\\W{1,14}([\\d.,]+[KMB]?) subscribers?",
                    .caseInsensitive)
                if subs.isEmpty {
                    subs = Live.first(
                        page,
                        "\"accessibilityLabel\":\"([\\d.,]+(?:[KMB]| thousand| million| billion)?) subscribers?, "
                    ).replacingOccurrences(of: " thousand", with: "K").replacingOccurrences(
                        of: " million", with: "M"
                    ).replacingOccurrences(of: " billion", with: "B")
                }
                let feed = try await Live.text("https://www.youtube.com/feeds/videos.xml?channel_id=" + id)
                let iso = ISO8601DateFormatter()
                var v: [Video] = []
                for e in feed.components(separatedBy: "<entry>").dropFirst() {
                    let id = Live.first(e, "<yt:videoId>(.*?)</yt:videoId>")
                    let title = Live.plain(Live.first(e, "<title>(.*?)</title>"))
                    let views = Int(Live.first(e, "statistics views=\"(\\d+)\"")) ?? 0
                    let at = iso.date(from: Live.first(e, "<published>(.*?)</published>")) ?? Date.distantPast
                    v.append(Video(id: id, title: title, views: views, at: at))
                }
                v.sort { $0.at > $1.at }
                if Store.shared.state.channel == h {
                    channel = Channel(
                        name: Live.plain(Live.first(feed, "<title>(.*?)</title>")), subs: subs, videos: v)
                    channelNote = channel!.name
                }
                channelDue = Date().addingTimeInterval(900)
            } catch {
                if channel == nil { channelNote = "No answer from YouTube, trying again soon" }
                channelDue = Date().addingTimeInterval(240)
            }
            channelBusy = false
        }
    }
    static func short(_ n: Int) -> String {
        n >= 1_000_000
            ? String(format: "%.1fM", Double(n) / 1e6)
            : n >= 10_000 ? "\(n / 1000)K" : n >= 1000 ? String(format: "%.1fK", Double(n) / 1e3) : "\(n)"
    }
    static func ago(_ d: Date) -> String {
        let m = Int(-d.timeIntervalSinceNow / 60)
        return m < 60
            ? "\(max(0, m)) min ago"
            : m < 1440 ? "\(m / 60) h ago" : m < 2880 ? "yesterday" : "\(m / 1440) days ago"
    }

    private func demo() {
        cpu = 0.18
        memory = 0.46
        battery = 0.86
        plugged = false
        disk = 0.39
        for i in 0..<60 {
            let x = Double(i)
            let a: Double = 0.10 * sin(x * 0.35)
            let b: Double = 0.07 * sin(x * 0.9)
            past["cpu"]![i] = 0.16 + a + b
            past["gpu"]![i] = 0.30 + a * 1.4
        }
        if cards.isEmpty { cards = [Card(name: "Apple M2", id: 1, load: 0.34)] }
        let c = Calendar.current
        let h = c.date(bySetting: .minute, value: 0, of: now) ?? now
        let t = [14.0, 14, 13, 12, 12, 11, 11]
        let k = [2, 2, 3, 61, 61, 3, 0]
        var hs: [Slot] = []
        var ds: [Slot] = []
        for i in 0..<7 {
            hs.append(Slot(at: h.addingTimeInterval(Double(i) * 3600), temp: t[i], code: k[i], day: i < 4))
        }
        for i in 0..<6 {
            ds.append(
                Slot(
                    at: now.addingTimeInterval(Double(i) * 86400), temp: 17 - Double(i % 3),
                    low: 9 - Double(i % 2), code: k[i]))
        }
        weather = Weather(temp: 14, high: 17, low: 9, code: 2, day: true, hours: hs, days: ds)
    }
}
