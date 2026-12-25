// Starts everything, decides when to draw, and answers the test switches.
import AppKit

final class App: NSObject, NSApplicationDelegate {
    static var me: App!
    var walls: [Wall] = [], link: CADisplayLink?, resting = false, asleep = false, low = false, bare = false; private var watch: Timer?, turn = 0, due = 0.0

    func applicationDidFinishLaunching(_ n: Notification) {
        App.me = self; Store.shared.load(); screens(); started()
        let c = NotificationCenter.default, w = NSWorkspace.shared.notificationCenter
        c.addObserver(self, selector: #selector(screens), name: NSApplication.didChangeScreenParametersNotification, object: nil)
        for n in [NSWorkspace.screensDidSleepNotification, NSWorkspace.sessionDidResignActiveNotification, NSWorkspace.willSleepNotification] { w.addObserver(self, selector: #selector(sleeps), name: n, object: nil) }
        for n in [NSWorkspace.screensDidWakeNotification, NSWorkspace.sessionDidBecomeActiveNotification, NSWorkspace.didWakeNotification] { w.addObserver(self, selector: #selector(wakes), name: n, object: nil) }
        w.addObserver(self, selector: #selector(look), name: NSWorkspace.activeSpaceDidChangeNotification, object: nil); w.addObserver(self, selector: #selector(look), name: NSWorkspace.didActivateApplicationNotification, object: nil)
        let t = Timer(timeInterval: 0.5, target: self, selector: #selector(look), userInfo: nil, repeats: true); t.tolerance = 0.2; RunLoop.main.add(t, forMode: .common); watch = t; look()
    }
    func applicationShouldHandleReopen(_ a: NSApplication, hasVisibleWindows f: Bool) -> Bool { Windows.open(.backgrounds); return false }
    func applicationWillTerminate(_ n: Notification) { Store.shared.save() }
    @objc func sleeps() { asleep = true; look(); Tune.shared.sync() }
    @objc func wakes() { asleep = false; look(); Tune.shared.sync() }
    private var known = ""
    @objc func screens() {      // macOS also reports every change of the Dock here, and that must not restart the background
        let now = NSScreen.screens.map { "\($0.frame) \($0.backingScaleFactor)" }.joined(separator: "|"); if now == known && !walls.isEmpty { placed(); return }; known = now
        walls.forEach { $0.close() }; walls = NSScreen.screens.map { Wall($0) }; bare = false; link?.invalidate(); link = nil
        guard let v = walls.first?.window.contentView else { return }; let l = v.displayLink(target: self, selector: #selector(step(_:))); l.add(to: .main, forMode: .common); link = l; rate(); placed()
    }
    func rate() { let f: Float = low ? 20 : 30; link?.preferredFrameRateRange = CAFrameRateRange(minimum: f, maximum: f, preferred: f) }
    @objc func look() {      // twice a second: can anyone see the desktop?
        turn += 1; if turn % 20 == 1 { let b = Cover.onBattery || ProcessInfo.processInfo.isLowPowerModeEnabled; if b != low { low = b; rate() }; Store.shared.newDay() }
        // "My Mac wallpaper": WaveDesk's own background steps aside, so the real one shows, moving wallpapers too. Nothing is drawn then, macOS makes the glass.
        let real = Store.shared.s.background == "wallpaper"; if real != bare { bare = real; for w in walls { if real { w.window.orderOut(nil) } else { w.window.orderFront(nil) } }; Engine.shared.prepare(Store.shared.s) }
        let hide = asleep || walls.allSatisfy { (!real && !$0.window.occlusionState.contains(.visible)) || Cover.hidden($0.screen) }
        if hide != resting { resting = hide; Engine.shared.film(running: !hide) }; if link?.isPaused != (hide || real) { link?.isPaused = hide || real }
    }
    // Screens that call more often than asked are skipped, small delays are not.
    @objc func step(_ l: CADisplayLink) {
        Checks.calls += 1; let now = CACurrentMediaTime(), gap = low ? 0.05 : 1.0 / 30; if now < due - gap * 0.4 { return }; due = max(due + gap, now + gap * 0.5)
        let s = Store.shared.s; if s.background == "video" { Engine.shared.film(running: true) }
        for w in walls { w.glass = Board.shared.glass(w.screen); w.draw(s, moving: true) }; Checks.drawing += CACurrentMediaTime() - now
    }
    private var bar: Bar?, second: Timer?
    func started() {
        bar = Bar(); Store.shared.changed.append { Board.shared.tidy(); Tune.shared.sync(); App.me.look() }; Tune.shared.sync()
        let t = Timer(timeInterval: 1, repeats: true) { [weak self] _ in if self?.resting == false { Live.shared.tick(Store.shared.s) } }; t.tolerance = 0.05; RunLoop.main.add(t, forMode: .common); second = t; Live.shared.tick(Store.shared.s)
        if !Store.shared.s.welcomed { Store.shared.s.welcomed = true; Windows.open(.backgrounds) }
        if !Store.demo && Store.shared.s.lookForUpdates && Date().timeIntervalSince1970 - Store.shared.s.looked > 86400 { Store.shared.s.looked = Date().timeIntervalSince1970; News.look(false) }
        Checks.start()
    }
    func placed() { Board.shared.tidy() }
    // the menu shortcuts people expect in text fields need a main menu, even though it isn't shown
    func applicationWillFinishLaunching(_ n: Notification) {
        let m = NSMenu(), e = NSMenuItem(), s = NSMenu(title: "Edit"), a = NSMenuItem(), q = NSMenu(); q.addItem(withTitle: "Close", action: #selector(NSWindow.performClose(_:)), keyEquivalent: "w"); a.submenu = q; m.addItem(a)
        for (t, f, k) in [("Undo", "undo:", "z"), ("Cut", "cut:", "x"), ("Copy", "copy:", "c"), ("Paste", "paste:", "v"), ("Select All", "selectAll:", "a")] { s.addItem(withTitle: t, action: Selector((f)), keyEquivalent: k) }; e.submenu = s; m.addItem(e); NSApp.mainMenu = m
    }
}
