// Starts everything, decides when to draw, and answers the test switches.
import AppKit

final class App: NSObject, NSApplicationDelegate {
    static var me: App!
    var walls: [WallWindow] = [], link: CADisplayLink?, resting = false, asleep = false, low = false,
        bare = false
    private var watch: Timer?, turn = 0, due = 0.0

    func applicationDidFinishLaunching(_ n: Notification) {
        App.me = self
        if !Store.demo { closeOtherCopies() }
        Store.shared.load()
        screens()
        started()
        let c = NotificationCenter.default
        let w = NSWorkspace.shared.notificationCenter
        c.addObserver(
            self, selector: #selector(screens), name: NSApplication.didChangeScreenParametersNotification,
            object: nil)
        for n in [
            NSWorkspace.screensDidSleepNotification, NSWorkspace.sessionDidResignActiveNotification,
            NSWorkspace.willSleepNotification,
        ] { w.addObserver(self, selector: #selector(sleeps), name: n, object: nil) }
        for n in [
            NSWorkspace.screensDidWakeNotification, NSWorkspace.sessionDidBecomeActiveNotification,
            NSWorkspace.didWakeNotification,
        ] { w.addObserver(self, selector: #selector(wakes), name: n, object: nil) }
        w.addObserver(
            self, selector: #selector(look), name: NSWorkspace.activeSpaceDidChangeNotification, object: nil)
        w.addObserver(
            self, selector: #selector(look), name: NSWorkspace.didActivateApplicationNotification, object: nil
        )
        let t = Timer(
            timeInterval: 0.5, target: self, selector: #selector(look), userInfo: nil, repeats: true)
        t.tolerance = 0.2
        RunLoop.main.add(t, forMode: .common)
        watch = t
        look()
    }
    /// Only one WaveDesk at a time. The one opened last stays, so a new version takes over from an old one. The other
    /// saves its settings while it closes, so this waits for that before reading them.
    private func closeOtherCopies() {
        guard let id = Bundle.main.bundleIdentifier else { return }
        let others = NSRunningApplication.runningApplications(withBundleIdentifier: id)
            .filter { $0 != NSRunningApplication.current }
        others.forEach { $0.terminate() }
        let limit = Date().addingTimeInterval(4)
        while Date() < limit && others.contains(where: { !$0.isTerminated }) {
            RunLoop.current.run(until: Date().addingTimeInterval(0.05))
        }
    }
    func applicationShouldHandleReopen(_ a: NSApplication, hasVisibleWindows f: Bool) -> Bool {
        Windows.open(.backgrounds)
        return false
    }
    func applicationWillTerminate(_ n: Notification) { Store.shared.save() }
    @objc func sleeps() {
        asleep = true
        look()
        SongPlayer.shared.sync()
    }
    @objc func wakes() {
        asleep = false
        look()
        SongPlayer.shared.sync()
    }
    private var known = ""
    @objc func screens() {  // macOS also reports every change of the Dock here, and that must not restart the background
        let now = NSScreen.screens.map { "\($0.frame) \($0.backingScaleFactor)" }.joined(separator: "|")
        if now == known && !walls.isEmpty {
            placed()
            return
        }
        known = now
        walls.forEach { $0.close() }
        walls = NSScreen.screens.map { WallWindow($0) }
        bare = false
        link?.invalidate()
        link = nil
        guard let v = walls.first?.window.contentView else { return }
        let l = v.displayLink(target: self, selector: #selector(step(_:)))
        l.add(to: .main, forMode: .common)
        link = l
        rate()
        placed()
    }
    private var busyUntil = 0.0
    /// A picture doesn't move, so it is only drawn while something changes: a new background fading in, or a widget
    /// being dragged. This keeps the drawing going for a moment longer.
    func stir() {
        busyUntil = CACurrentMediaTime() + 1.5
        if link?.isPaused == true && !resting && !bare { link?.isPaused = false }
    }
    func redrawOnce() {
        let s = Store.shared.state
        guard s.background != "wallpaper" else { return }
        for w in walls {
            w.glass = Board.shared.glass(w.screen)
            w.draw(s, moving: false)
        }
    }
    func rate() {
        if !Board.shared.carried.isEmpty {  // a dragged widget follows the mouse as smoothly as the screen can
            let most = Float(walls.first?.screen.maximumFramesPerSecond ?? 60)
            link?.preferredFrameRateRange = CAFrameRateRange(
                minimum: min(60, most), maximum: most, preferred: most)
            return
        }
        let f: Float = low ? 20 : 30
        link?.preferredFrameRateRange = CAFrameRateRange(minimum: f, maximum: f, preferred: f)
    }
    @objc func look() {  // twice a second: can anyone see the desktop?
        turn += 1
        if turn % 20 == 1 {
            let b = Cover.onBattery || ProcessInfo.processInfo.isLowPowerModeEnabled
            if b != low {
                low = b
                rate()
            }
            Store.shared.newDay()
        }
        // "My Mac wallpaper": WaveDesk's own background steps aside, so the real one shows, moving wallpapers too. Nothing is drawn then, macOS makes the glass.
        let real = Store.shared.state.background == "wallpaper"
        if real != bare {
            bare = real
            for w in walls { if real { w.window.orderOut(nil) } else { w.window.orderFront(nil) } }
            Engine.shared.prepare(Store.shared.state)
        }
        let hide =
            asleep
            || walls.allSatisfy {
                (!real && !$0.window.occlusionState.contains(.visible)) || Cover.hidden($0.screen)
            }
        if hide != resting {
            resting = hide
            Engine.shared.film(running: !hide)
        }
        let still = Store.shared.state.background == "picture" && CACurrentMediaTime() > busyUntil
        if link?.isPaused != (hide || real || still) { link?.isPaused = hide || real || still }
    }
    // Screens that call more often than asked are skipped, small delays are not.
    @objc func step(_ l: CADisplayLink) {
        Checks.calls += 1
        let now = CACurrentMediaTime()
        let gap = low ? 0.05 : 1.0 / 30
        for tile in Board.shared.carried {
            if let lens = tile.lens, let w = walls.first(where: { $0.screen == Board.shared.screen }) {
                w.draw(into: lens, at: tile.frame, Store.shared.state)
                if tile.carriesGlass && !tile.hasShadow { tile.hasShadow = true }
            }
        }
        if now < due - gap * 0.4 { return }
        due = max(due + gap, now + gap * 0.5)
        let s = Store.shared.state
        if s.background == "video" { Engine.shared.film(running: true) }
        for w in walls {
            w.glass = Board.shared.glass(w.screen)
            w.draw(s, moving: true)
        }
        Checks.drawing += CACurrentMediaTime() - now
    }
    private var bar: Bar?, second: Timer?
    func started() {
        bar = Bar()
        Store.shared.changed.append {
            Board.shared.tidy()
            SongPlayer.shared.sync()
            OtherPlayers.shared.sync()
            App.me.stir()
            App.me.look()
        }
        if !Store.shared.state.playOnLaunch { Store.shared.state.music = false }
        SongPlayer.shared.sync()
        OtherPlayers.shared.sync()
        let t = Timer(timeInterval: 1, repeats: true) { [weak self] _ in
            if self?.resting == false { Live.shared.tick(Store.shared.state) }
        }
        t.tolerance = 0.05
        RunLoop.main.add(t, forMode: .common)
        second = t
        Live.shared.tick(Store.shared.state)
        if !Store.shared.state.welcomed {
            Store.shared.state.welcomed = true
            Windows.open(.backgrounds)
        }
        if !Store.demo && Store.shared.state.lookForUpdates
            && Date().timeIntervalSince1970 - Store.shared.state.looked > 86400
        {
            Store.shared.state.looked = Date().timeIntervalSince1970
            News.look(false)
        }
        Checks.start()
    }
    func placed() {
        Board.shared.tidy()
        stir()
    }
    // the menu shortcuts people expect in text fields need a main menu, even though it isn't shown
    func applicationWillFinishLaunching(_ n: Notification) {
        let m = NSMenu()
        let e = NSMenuItem()
        let s = NSMenu(title: "Edit")
        let a = NSMenuItem()
        let q = NSMenu()
        q.addItem(withTitle: "Close", action: #selector(NSWindow.performClose(_:)), keyEquivalent: "w")
        a.submenu = q
        m.addItem(a)
        for (t, f, k) in [
            ("Undo", "undo:", "z"), ("Cut", "cut:", "x"), ("Copy", "copy:", "c"), ("Paste", "paste:", "v"),
            ("Select All", "selectAll:", "a"),
        ] { s.addItem(withTitle: t, action: Selector((f)), keyEquivalent: k) }
        e.submenu = s
        m.addItem(e)
        NSApp.mainMenu = m
    }
}
