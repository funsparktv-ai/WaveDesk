// A pretend hand for the tests: hand click x y | drag x y x2 y2 | right x y | cover (a big window, until stopped). Points from the top left.
import AppKit
import AVFoundation
let a = CommandLine.arguments
let n = a.dropFirst(2).compactMap { Double($0) }
func send(_ t: CGEventType, _ x: Double, _ y: Double, _ b: CGMouseButton = .left) {
    CGEvent(mouseEventSource: nil, mouseType: t, mouseCursorPosition: CGPoint(x: x, y: y), mouseButton: b)?
        .post(tap: .cghidEventTap)
    usleep(25000)
}
switch a[1] {
case "click":
    send(.mouseMoved, n[0], n[1])
    send(.leftMouseDown, n[0], n[1])
    send(.leftMouseUp, n[0], n[1])
case "right":
    send(.mouseMoved, n[0], n[1])
    send(.rightMouseDown, n[0], n[1], .right)
    send(.rightMouseUp, n[0], n[1], .right)
case "drag":
    send(.mouseMoved, n[0], n[1])
    send(.leftMouseDown, n[0], n[1])
    for i in 1...20 {
        let k = Double(i) / 20
        send(.leftMouseDragged, n[0] + (n[2] - n[0]) * k, n[1] + (n[3] - n[1]) * k)
    }
    send(.leftMouseUp, n[2], n[3])
case "shake":  // press a widget and move it from side to side for some seconds: shake x y how-far seconds
    send(.mouseMoved, n[0], n[1])
    send(.leftMouseDown, n[0], n[1])
    let start = Date()
    while Date().timeIntervalSince(start) < n[3] {
        let k = Date().timeIntervalSince(start)
        CGEvent(
            mouseEventSource: nil, mouseType: .leftMouseDragged,
            mouseCursorPosition: CGPoint(x: n[0] + n[2] * (1 - cos(k * 4)) / 2, y: n[1] + n[2] * 0.3 * sin(k * 4)),
            mouseButton: .left)?.post(tap: .cghidEventTap)
        usleep(8000)
    }
    send(.leftMouseUp, n[0], n[1])
case "type":
    for c in a[2].utf16 {
        var u = c
        for d in [true, false] {
            let e = CGEvent(keyboardEventSource: nil, virtualKey: 0, keyDown: d)
            e?.keyboardSetUnicodeString(stringLength: 1, unicodeString: &u)
            e?.post(tap: .cghidEventTap)
            usleep(12000)
        }
    }
case "announce":  // what a music player tells the Mac: announce <name of the announcement> <title> <artist> <state>
    DistributedNotificationCenter.default().postNotificationName(
        Notification.Name(a[2]), object: nil, userInfo: ["Name": a[3], "Artist": a[4], "Player State": a[5]],
        deliverImmediately: true)
    RunLoop.main.run(until: Date().addingTimeInterval(0.3))
case "return":
    for d in [true, false] {
        CGEvent(keyboardEventSource: nil, virtualKey: 36, keyDown: d)?.post(tap: .cghidEventTap)
        usleep(12000)
    }
case "cover":
    let p = NSApplication.shared
    p.setActivationPolicy(.regular)
    let w = NSWindow(
        contentRect: NSScreen.main!.visibleFrame, styleMask: [.borderless], backing: .buffered, defer: false)
    w.backgroundColor = .darkGray
    w.orderFrontRegardless()
    withExtendedLifetime(w) { p.run() }
case "movie":  // two seconds of a red picture turning green
    let u = URL(fileURLWithPath: a[2])
    try? FileManager.default.removeItem(at: u)
    let w = try! AVAssetWriter(outputURL: u, fileType: .mp4)
    let i = AVAssetWriterInput(
        mediaType: .video,
        outputSettings: [AVVideoCodecKey: AVVideoCodecType.h264, AVVideoWidthKey: 640, AVVideoHeightKey: 360])
    let d = AVAssetWriterInputPixelBufferAdaptor(assetWriterInput: i, sourcePixelBufferAttributes: nil)
    w.add(i)
    w.startWriting()
    w.startSession(atSourceTime: .zero)
    for n in 0..<60 {
        var b: CVPixelBuffer?
        CVPixelBufferCreate(nil, 640, 360, kCVPixelFormatType_32BGRA, nil, &b)
        CVPixelBufferLockBaseAddress(b!, [])
        let p = CVPixelBufferGetBaseAddress(b!)!.assumingMemoryBound(to: UInt8.self)
        let r = CVPixelBufferGetBytesPerRow(b!)
        for y in 0..<360 {
            for x in 0..<640 {
                let q = p + y * r + x * 4
                q[0] = 10
                q[1] = UInt8(n * 4)
                q[2] = UInt8(240 - n * 4)
                q[3] = 255
            }
        }
        CVPixelBufferUnlockBaseAddress(b!, [])
        while !i.isReadyForMoreMediaData { usleep(5000) }
        d.append(b!, withPresentationTime: CMTime(value: CMTimeValue(n), timescale: 30))
    }
    i.markAsFinished()
    let g = DispatchSemaphore(value: 0)
    w.finishWriting { g.signal() }
    g.wait()
    print("movie \(w.status == .completed)")
case "colour":  // the average colour of a small square in a picture: hand colour file x y
    let i = NSBitmapImageRep(data: try! Data(contentsOf: URL(fileURLWithPath: a[2])))!
    let c = i.colorAt(x: Int(a[3])!, y: Int(a[4])!)!.usingColorSpace(.sRGB)!
    print(Int(c.redComponent * 255), Int(c.greenComponent * 255), Int(c.blueComponent * 255))
default: break
}
