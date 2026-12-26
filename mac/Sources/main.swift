import AppKit
let args = CommandLine.arguments
func after(_ k: String) -> String? {
    args.firstIndex(of: k).flatMap { $0 + 1 < args.count ? args[$0 + 1] : nil }
}
func png(_ i: CGImage, _ to: String) {
    try! NSBitmapImageRep(cgImage: i).representation(using: .png, properties: [:])!.write(
        to: URL(fileURLWithPath: to))
}
if let to = after("--pictures") {  // test: every scene as a picture, without opening a window
    print("Graphics: \(Engine.shared.device.name)")
    for s in Backdrop.all where s.id == Engine.shader(s.id) {
        let a = CACurrentMediaTime()
        guard
            let i = Engine.shared.picture(
                scene: s.id, size: CGSize(width: 1440, height: 900), scale: 1, t: 20,
                hour: s.id == "plain" ? 17.7 : 0)
        else {
            print("No picture for \(s.id)")
            exit(1)
        }
        png(i, to + "/scene-\(s.id).png")
        print("\(s.id): \(Int((CACurrentMediaTime() - a) * 1000)) ms")
    }
    exit(0)
}
if args.contains("--demo") { Store.demo = true }
let app = NSApplication.shared
let me = App()
app.delegate = me
app.setActivationPolicy(.accessory)
app.run()
