// A pretend hand for the tests: hand click x y | drag x y x2 y2 | right x y | cover (a big window, until stopped). Points from the top left.
import AppKit
let a = CommandLine.arguments, n = a.dropFirst(2).compactMap { Double($0) }
func send(_ t: CGEventType, _ x: Double, _ y: Double, _ b: CGMouseButton = .left) { CGEvent(mouseEventSource: nil, mouseType: t, mouseCursorPosition: CGPoint(x: x, y: y), mouseButton: b)?.post(tap: .cghidEventTap); usleep(25000) }
switch a[1] {
case "click": send(.mouseMoved, n[0], n[1]); send(.leftMouseDown, n[0], n[1]); send(.leftMouseUp, n[0], n[1])
case "right": send(.mouseMoved, n[0], n[1]); send(.rightMouseDown, n[0], n[1], .right); send(.rightMouseUp, n[0], n[1], .right)
case "drag": send(.mouseMoved, n[0], n[1]); send(.leftMouseDown, n[0], n[1]); for i in 1...20 { let k = Double(i) / 20; send(.leftMouseDragged, n[0] + (n[2] - n[0]) * k, n[1] + (n[3] - n[1]) * k) }; send(.leftMouseUp, n[2], n[3])
case "type": for c in a[2].utf16 { var u = c; for d in [true, false] { let e = CGEvent(keyboardEventSource: nil, virtualKey: 0, keyDown: d); e?.keyboardSetUnicodeString(stringLength: 1, unicodeString: &u); e?.post(tap: .cghidEventTap); usleep(12000) } }
case "return": for d in [true, false] { CGEvent(keyboardEventSource: nil, virtualKey: 36, keyDown: d)?.post(tap: .cghidEventTap); usleep(12000) }
case "cover": let p = NSApplication.shared; p.setActivationPolicy(.regular); let w = NSWindow(contentRect: NSScreen.main!.visibleFrame, styleMask: [.borderless], backing: .buffered, defer: false); w.backgroundColor = .darkGray; w.orderFrontRegardless(); p.run()
default: break
}
