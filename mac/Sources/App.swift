// Starts everything, decides when to draw, and answers the test switches.
import AppKit

final class App: NSObject, NSApplicationDelegate {
    static var me: App!
    var walls: [Wall] = [], link: CADisplayLink?, resting = false, asleep = false, low = false; private var watch: Timer?, turn = 0, due = 0.0

    func applicationDidFinishLaunching(_ n: Notification) {
        App.me = self; Store.shared.load(); screens(); started()
        let c = NotificationCenter.default, w = NSWorkspace.shared.notificationCenter
        c.addObserver(self, selector: #selector(screens), name: NSApplication.didChangeScreenParametersNotification, object: nil)
        for n in [NSWorkspace.screensDidSleepNotification, NSWorkspace.sessionDidResignActiveNotification, NSWorkspace.willSleepNotification] { w.addObserver(self, selector: #selector(sleeps), name: n, object: nil) }
        for n in [NSWorkspace.screensDidWakeNotification, NSWorkspace.sessionDidBecomeActiveNotification, NSWorkspace.didWakeNotification] { w.addObserver(self, selector: #selector(wakes), name: n, object: nil) }
        w.addObserver(self, selector: #selector(look), name: NSWorkspace.activeSpaceDidChangeNotification, object: nil); w.addObserver(self, selector: #selector(look), name: NSWorkspace.didActivateApplicationNotification, object: nil)
        let t = Timer(timeInterval: 0.5, target: self, selector: #selector(look), userInfo: nil, repeats: true); t.tolerance = 0.2; RunLoop.main.add(t, forMode: .common); watch = t; look()
    }
    func applicationWillTerminate(_ n: Notification) { Store.shared.save() }
    @objc func sleeps() { asleep = true; look() }
    @objc func wakes() { asleep = false; look() }
    @objc func screens() {
        walls.forEach { $0.close() }; walls = NSScreen.screens.map { Wall($0) }; link?.invalidate(); link = nil
        guard let v = walls.first?.window.contentView else { return }; let l = v.displayLink(target: self, selector: #selector(step(_:))); l.add(to: .main, forMode: .common); link = l; rate(); placed()
    }
    func rate() { let f: Float = low ? 20 : 30; link?.preferredFrameRateRange = CAFrameRateRange(minimum: f, maximum: f, preferred: f) }
    @objc func look() {      // twice a second: can anyone see the desktop?
        turn += 1; if turn % 20 == 1 { let b = Cover.onBattery || ProcessInfo.processInfo.isLowPowerModeEnabled; if b != low { low = b; rate() }; Store.shared.newDay() }
        let hide = asleep || walls.allSatisfy { !$0.window.occlusionState.contains(.visible) || Cover.hidden($0.screen) }
        if hide != resting { resting = hide; link?.isPaused = hide; Engine.shared.film(running: !hide) }
    }
    @objc func step(_ l: CADisplayLink) {
        let now = CACurrentMediaTime(), gap = low ? 0.05 : 1.0 / 30; if now < due - 0.004 { return }; due = max(due + gap, now + gap * 0.5)
        let s = Store.shared.s; if s.background == "video" { Engine.shared.film(running: true) }
        for w in walls { w.draw(s, moving: true) }
    }
    func started() {}
    func placed() {}
}
