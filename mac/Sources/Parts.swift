// What one System widget shows. The same choices, under the same names, as in the Windows app.
import SwiftUI

enum Parts {
    static let all = ["cpu", "gpu", "mem", "bat", "disk"],
        names = ["cpu": "Processor", "gpu": "Graphics", "mem": "Memory", "bat": "Battery", "disk": "Disk"]
    static func most(_ i: WidgetItem) -> Int { i.size == "S" ? 2 : 5 }
    static func of(_ i: WidgetItem) -> [String] {  // a Mac without a battery shows graphics in its place
        let b = Live.shared.hasBattery
        let s = i.opt("show", i.size == "S" ? "cpu,mem" : b ? "cpu,mem,bat,disk" : "cpu,gpu,mem,disk")
        let l = s.split(separator: ",").map(String.init).filter { all.contains($0) }
        return l.isEmpty ? ["cpu"] : Array(l.prefix(most(i)))
    }
    static func toggle(_ i: inout WidgetItem, _ p: String) {
        var l = of(i)
        if let k = l.firstIndex(of: p) {
            if l.count > 1 { l.remove(at: k) }
        } else {
            if l.count >= most(i) { l.removeFirst() }
            l.append(p)
        }
        if i.size != "S" { l.sort { all.firstIndex(of: $0)! < all.firstIndex(of: $1)! } }
        i.opts["show"] = l.joined(separator: ",")
    }
    static func symbol(_ p: String, _ plugged: Bool) -> String {
        switch p {
        case "cpu": return "cpu"
        case "gpu": return "display"
        case "mem": return "memorychip"
        case "bat": return plugged ? "bolt.fill" : "battery.75"
        default: return "internaldrive"
        }
    }
}

// macOS's own frosted glass, for when the real wallpaper shows
struct Frost: NSViewRepresentable {
    static let mask: NSImage = {
        let i = NSImage(size: NSSize(width: 60, height: 60), flipped: false) { r in
            NSColor.black.setFill()
            NSBezierPath(roundedRect: r, xRadius: 29, yRadius: 29).fill()
            return true
        }
        i.capInsets = NSEdgeInsets(top: 29, left: 29, bottom: 29, right: 29)
        i.resizingMode = .stretch
        return i
    }()
    func makeNSView(context: Context) -> NSVisualEffectView {
        let v = NSVisualEffectView()
        v.material = .hudWindow
        v.blendingMode = .behindWindow
        v.state = .active
        v.maskImage = Frost.mask
        return v
    }
    func updateNSView(_ v: NSVisualEffectView, context: Context) {}
}
