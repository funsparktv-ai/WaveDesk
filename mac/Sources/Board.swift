// The widgets on the desktop: one small see-through window each, just above the desktop icons.
import AppKit
import SwiftUI

// macOS lets clicks fall through see-through pixels, unless a window says it wants the mouse (ignoresMouseEvents = false, set by hand). The first click counts too.
final class Touch: NSHostingView<AnyView> { override func acceptsFirstMouse(for e: NSEvent?) -> Bool { true } }

final class Tile: NSPanel {
    let item: UUID; weak var board: Board?
    init(_ i: Item, _ b: Board) {
        item = i.id; board = b; super.init(contentRect: CGRect(x: 0, y: 0, width: i.width, height: i.height), styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
        level = NSWindow.Level(rawValue: Int(CGWindowLevelForKey(.desktopIconWindow)) + 1); collectionBehavior = [.canJoinAllSpaces, .stationary, .ignoresCycle, .fullScreenNone]; isOpaque = false; backgroundColor = .clear; hasShadow = false; isReleasedWhenClosed = false; hidesOnDeactivate = false; becomesKeyOnlyIfNeeded = true; animationBehavior = .none; title = Kind.of(i.type).name; show(i)
    }
    override var canBecomeKey: Bool { true }
    func show(_ i: Item) { ignoresMouseEvents = false; appearance = NSAppearance(named: i.tint == "white" ? .aqua : .darkAqua); let h = Touch(rootView: AnyView(Face(item: i))); h.sizingOptions = []; contentView = h; setContentSize(CGSize(width: i.width, height: i.height)) }
    override func sendEvent(_ e: NSEvent) {      // press and move to drag, press and let go to click
        if e.type == .rightMouseDown || (e.type == .leftMouseDown && e.modifierFlags.contains(.control)) { board?.menu(item, e, self); return }
        guard e.type == .leftMouseDown else { super.sendEvent(e); return }
        let start = NSEvent.mouseLocation, from = frame.origin; var moved = false
        while let n = NSApp.nextEvent(matching: [.leftMouseDragged, .leftMouseUp], until: .distantFuture, inMode: .eventTracking, dequeue: true) {
            let p = NSEvent.mouseLocation; if !moved && hypot(p.x - start.x, p.y - start.y) > 5 { moved = true }
            if moved { setFrameOrigin(CGPoint(x: from.x + p.x - start.x, y: from.y + p.y - start.y)) }
            if n.type == .leftMouseUp { if moved { board?.drop(self) } else { NSApp.postEvent(n, atStart: true); super.sendEvent(e) }; return }
        }
    }
}

final class Board {
    static let shared = Board(); private var tiles: [UUID: Tile] = [:], shown: [UUID: Item] = [:]; var hidden = false
    var screen: NSScreen? { NSScreen.screens.first }
    var cols: Int { max(1, Int(((screen?.frame.width ?? 1440) - 40 + Item.gap) / Item.step)) }
    var rows: Int { max(1, Int(((screen?.visibleFrame.height ?? 800) - 28 + Item.gap) / Item.step)) }
    func place(_ i: Item) -> CGPoint {      // bottom left corner on the screen
        guard let s = screen else { return .zero }; let x = s.frame.minX + (s.frame.width - (CGFloat(cols) * Item.step - Item.gap)) / 2 + CGFloat(i.col) * Item.step; return CGPoint(x: x.rounded(), y: (s.visibleFrame.maxY - 14 - CGFloat(i.row) * Item.step - i.height).rounded())
    }
    static func hits(_ a: Item, _ b: Item) -> Bool { a.id != b.id && a.col < b.col + b.cols && b.col < a.col + a.cols && a.row < b.row + b.rows && b.row < a.row + a.rows }
    func fits(_ i: Item, _ all: [Item]) -> Bool { i.col >= 0 && i.row >= 0 && i.col + i.cols <= cols && i.row + i.rows <= rows && !all.contains { Board.hits(i, $0) } }
    func free(_ i: Item, _ all: [Item], near: CGPoint? = nil) -> Item? {      // the closest free place
        var best: Item?, d = CGFloat.infinity; let t = near ?? CGPoint(x: i.col, y: i.row)
        for c in 0..<cols { for r in 0..<rows { var n = i; n.col = c; n.row = r; let q = hypot(CGFloat(c) - t.x, CGFloat(r) - t.y); if q < d && fits(n, all) { d = q; best = n } } }; return best
    }
    func tidy() {      // widgets that do not fit this screen move to the closest free place. What is saved only changes when you move something.
        let all = Store.shared.s.items; var put: [Item] = []
        for i in all { if fits(i, put) { put.append(i) } else if let n = free(i, put) { put.append(n) } }
        for (id, t) in tiles where !put.contains(where: { $0.id == id }) { t.orderOut(nil); t.close(); tiles[id] = nil; shown[id] = nil }
        for i in put {
            let t = tiles[i.id] ?? Tile(i, self); if tiles[i.id] != nil, shown[i.id].map({ var a = $0; a.col = i.col; a.row = i.row; return a != i }) ?? true { t.show(i) }
            tiles[i.id] = t; shown[i.id] = i; t.setFrameOrigin(place(i)); if hidden { t.orderOut(nil) } else { t.orderFront(nil) }
        }
    }
    func drop(_ t: Tile) {
        guard let s = screen, var i = shown[t.item] else { return }; let x0 = s.frame.minX + (s.frame.width - (CGFloat(cols) * Item.step - Item.gap)) / 2, at = CGPoint(x: (t.frame.minX - x0) / Item.step, y: (s.visibleFrame.maxY - 14 - t.frame.maxY) / Item.step)
        let others = shown.values.filter { $0.id != t.item }; i.col = Int(at.x.rounded()); i.row = Int(at.y.rounded()); let n = free(i, Array(others), near: at) ?? shown[t.item]!; shown[t.item] = n
        NSAnimationContext.runAnimationGroup({ c in c.duration = 0.18; c.timingFunction = CAMediaTimingFunction(name: .easeOut); t.animator().setFrame(CGRect(origin: self.place(n), size: t.frame.size), display: true) }) { self.keep() }
    }
    private func keep() { let s = Store.shared; s.s.items = s.s.items.map { shown[$0.id] ?? $0 } }
    func add(_ type: String) { let k = Kind.of(type), all = Array(shown.values); if all.count >= 16 { Windows.say("That's the most widgets WaveDesk can show", "Remove one first."); return }; guard let n = free(Item(type: type, size: k.start), all) ?? free(Item(type: type, size: k.sizes[0]), all) else { Windows.say("No room for this widget", "Remove or move one first."); return }; Store.shared.s.items.append(n) }
    func change(_ id: UUID, _ f: (inout Item) -> Void) {
        guard let k = Store.shared.s.items.firstIndex(where: { $0.id == id }) else { return }; var n = Store.shared.s.items[k]; if let s = shown[id] { n.col = s.col; n.row = s.row }; let was = n; f(&n)      // what is saved is newest, where it sits on this screen is in shown
        if n.size != was.size { let others = shown.values.filter { $0.id != id }; guard let m = free(n, Array(others)) else { Windows.say("No room for that size", "Move or remove a widget first."); return }; n = m }; Store.shared.s.items[k] = n
    }
    func remove(_ id: UUID) { Store.shared.s.items.removeAll { $0.id == id } }
    func menu(_ id: UUID, _ e: NSEvent, _ t: Tile) {
        guard let i = shown[id] else { return }; let m = NSMenu(), k = Kind.of(i.type); m.addItem(Act("Edit \(k.name.lowercased())…") { Windows.edit(id) })
        if k.sizes.count > 1 { let z = NSMenuItem(title: "Size", action: nil, keyEquivalent: ""), sub = NSMenu(); for s in k.sizes { let a = Act(Board.sizeName(s)) { self.change(id) { $0.size = s } }; a.state = s == i.size ? .on : .off; sub.addItem(a) }; z.submenu = sub; m.addItem(z) }
        m.addItem(.separator()); m.addItem(Act("Remove") { self.remove(id) }); NSMenu.popUpContextMenu(m, with: e, for: t.contentView!)
    }
    func keyboard(_ id: UUID) { tiles[id]?.makeKeyAndOrderFront(nil) }      // so typing goes to this widget
    static func sizeName(_ s: String) -> String { s == "S" ? "Small" : s == "M" ? "Wide" : s == "V" ? "Tall" : "Large" }
    func glass(_ s: NSScreen) -> [Glass] {
        if hidden || s != screen { return [] }; let f = s.frame
        return tiles.values.compactMap { t in guard let i = shown[t.item], i.tint != "none", t.isVisible else { return nil }; let r = t.frame; return Glass(rect: CGRect(x: r.minX - f.minX, y: f.maxY - r.maxY, width: r.width, height: r.height), tint: Look.tint(i.tint)) }
    }
    var frames: [(String, CGRect)] { tiles.values.map { (shown[$0.item]?.type ?? "", $0.frame) } }
}

final class Act: NSMenuItem {      // a menu line that runs a piece of code
    let run: () -> Void
    init(_ t: String, _ r: @escaping () -> Void) { run = r; super.init(title: t, action: #selector(go), keyEquivalent: ""); target = self }
    required init(coder: NSCoder) { fatalError() }
    @objc func go() { run() }
}
