// Draws the background with Metal, in a window that sits behind the desktop icons. It rests whenever nobody can see it.
import AppKit
import AVFoundation
import IOKit.ps
import MetalKit

struct Glass {
    var rect: CGRect
    var tint: SIMD4<Float>
}  // where a widget's glass is, in points from the top left of the screen

final class Engine {
    static let shared = Engine()
    let device: MTLDevice, queue: MTLCommandQueue, library: MTLLibrary
    private var made: [String: MTLRenderPipelineState] = [:]
    let blank: MTLTexture
    private(set) var photo: MTLTexture?
    private var photoSize = CGSize(width: 1, height: 1), photoOf = ""
    private var player: AVQueuePlayer?, looper: AVPlayerLooper?, output: AVPlayerItemVideoOutput?,
        showing: AVPlayerItem?, cache: CVMetalTextureCache?, frameKeep: CVMetalTexture?

    init() {
        guard let d = MTLCreateSystemDefaultDevice(), let q = d.makeCommandQueue() else {
            fatalError("This Mac has no Metal graphics")
        }
        device = d
        queue = q
        if let ready = d.makeDefaultLibrary() {  // translated while building, so WaveDesk starts sooner
            library = ready
        } else {
            let text = try! String(
                contentsOf: Bundle.main.url(forResource: "Scenes", withExtension: "metal")!, encoding: .utf8)
            do { library = try d.makeLibrary(source: text, options: nil) } catch {
                fatalError("The scenes didn't compile: \(error)")
            }
        }
        let t = MTLTextureDescriptor.texture2DDescriptor(
            pixelFormat: .bgra8Unorm, width: 1, height: 1, mipmapped: false)
        blank = d.makeTexture(descriptor: t)!
        blank.replace(
            region: MTLRegionMake2D(0, 0, 1, 1), mipmapLevel: 0, withBytes: [40, 30, 28, 255] as [UInt8],
            bytesPerRow: 4)
        CVMetalTextureCacheCreate(nil, nil, d, nil, &cache)
    }
    func pipeline(_ scene: String) -> MTLRenderPipelineState {
        if let p = made[scene] { return p }
        let d = MTLRenderPipelineDescriptor()
        d.vertexFunction = library.makeFunction(name: "corner")
        d.fragmentFunction = library.makeFunction(name: "draw_" + scene)
        d.colorAttachments[0].pixelFormat = .bgra8Unorm
        let p = try! device.makeRenderPipelineState(descriptor: d)
        made[scene] = p
        return p
    }

    // ---- your own picture, wallpaper or video
    static func shader(_ background: String) -> String {
        ["wallpaper", "picture", "video"].contains(background) ? "picture" : background
    }
    func prepare(_ s: SavedState) {
        let want: String
        switch s.background {
        case "picture": want = s.picture
        case "video": want = "video:" + s.video
        default: want = ""
        }
        if want == photoOf { return }
        photoOf = want
        player?.pause()
        player = nil
        looper = nil
        if let o = output { showing?.remove(o) }
        output = nil
        showing = nil
        if want.isEmpty {
            photo = nil
            return
        }
        if want.hasPrefix("video:") {
            let item = AVPlayerItem(url: URL(fileURLWithPath: s.video))
            let out = AVPlayerItemVideoOutput(pixelBufferAttributes: [
                kCVPixelBufferPixelFormatTypeKey as String: kCVPixelFormatType_32BGRA,
                kCVPixelBufferMetalCompatibilityKey as String: true,
            ])
            let p = AVQueuePlayer()
            p.isMuted = true
            p.preventsDisplaySleepDuringVideoPlayback = false
            looper = AVPlayerLooper(player: p, templateItem: item)
            output = out
            player = p
            p.play()
            photoSize = CGSize(width: 1920, height: 1080)
            return
        }
        guard let src = CGImageSourceCreateWithURL(URL(fileURLWithPath: want) as CFURL, nil),
            let img = CGImageSourceCreateThumbnailAtIndex(
                src, 0,
                [
                    kCGImageSourceCreateThumbnailFromImageAlways: true,
                    kCGImageSourceThumbnailMaxPixelSize: 2880,
                    kCGImageSourceCreateThumbnailWithTransform: true,
                ] as CFDictionary)
        else {
            photo = nil
            return
        }
        photo = upload(img)
        photoSize = CGSize(width: img.width, height: img.height)
    }
    private func upload(_ i: CGImage) -> MTLTexture? {  // pictures come in many formats (grey, 16 bit, other orders of colours), so it is drawn into one that is always the same
        let w = i.width
        let h = i.height
        guard
            let c = CGContext(
                data: nil, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4,
                space: CGColorSpace(name: CGColorSpace.sRGB)!,
                bitmapInfo: CGImageAlphaInfo.noneSkipFirst.rawValue | CGBitmapInfo.byteOrder32Little.rawValue)
        else { return nil }
        c.setFillColor(CGColor(red: 0, green: 0, blue: 0, alpha: 1))
        c.fill(CGRect(x: 0, y: 0, width: w, height: h))
        c.interpolationQuality = .none
        c.draw(i, in: CGRect(x: 0, y: 0, width: w, height: h))
        guard let d = c.data else { return nil }
        let t = MTLTextureDescriptor.texture2DDescriptor(
            pixelFormat: .bgra8Unorm, width: w, height: h, mipmapped: false)
        t.usage = .shaderRead
        let x = device.makeTexture(descriptor: t)
        x?.replace(region: MTLRegionMake2D(0, 0, w, h), mipmapLevel: 0, withBytes: d, bytesPerRow: w * 4)
        return x
    }
    func film(running: Bool) {  // the newest picture of the video, if there is one
        guard let p = player, let out = output else { return }
        if running {
            if p.rate == 0 { p.play() }
        } else {
            if p.rate != 0 { p.pause() }
            return
        }
        if let item = p.currentItem, item !== showing {
            showing?.remove(out)
            item.add(out)
            showing = item
        }  // every round of the loop is a new item, and the output can only be on one
        let t = out.itemTime(forHostTime: CACurrentMediaTime())
        guard out.hasNewPixelBuffer(forItemTime: t),
            let b = out.copyPixelBuffer(forItemTime: t, itemTimeForDisplay: nil), let c = cache
        else { return }
        var m: CVMetalTexture?
        CVMetalTextureCacheCreateTextureFromImage(
            nil, c, b, nil, .bgra8Unorm, CVPixelBufferGetWidth(b), CVPixelBufferGetHeight(b), 0, &m)
        if let m {
            frameKeep = m
            photo = CVMetalTextureGetTexture(m)
            photoSize = CGSize(width: CVPixelBufferGetWidth(b), height: CVPixelBufferGetHeight(b))
        }
    }

    // ---- the numbers each scene needs, the same as on Windows
    static let P1 = [0.3, 1.5, 2.6, 3.9, 5.0, 6.1], V = [0.030, -0.037, 0.044, -0.040, 0.050, -0.043]
    static let hours = [0, 5.2, 6.8, 9, 15.5, 17.7, 19.5, 24],
        stars: [Double] = [1, 0.9, 0.15, 0, 0, 0.12, 1, 1]
    static func colours(_ s: String) -> [SIMD4<Float>] {
        s.split(separator: " ").map {
            let v = Int($0, radix: 16)!
            return SIMD4(Float(v >> 16 & 255) / 255, Float(v >> 8 & 255) / 255, Float(v & 255) / 255, 1)
        }
    }
    static let
        night = colours(
            "0b1030 1b1a52 3a2170 a23a86 2b2a86 5b2f9e b8408f 24379c 7a37b0 e0568f 1f49b4 6a3cc0 f0708a 1a3f9f 4a35ad c04a9c 15307f 35298c 84389a 0d1f58 221d66 4c2673"
        ),
        dawn = colours(
            "2a2c66 7a5a9c f0a49c ffb08a 6a5aa8 b878b0 ffb09a 5c5cb4 c07ab8 ffa08e 5468c0 b07acc ffb48a 4a58ac 8a68be f08ea0 3a4690 6656a4 c4749c 2c3672 4a4488 8e5a8c"
        ),
        day = colours(
            "1c56b4 3f86dc 86bdf2 5a96d8 3a78dc 5896f0 92c6ff 2c6cd6 4e86f0 94b4ff 285fca 5a7cf0 ac9cff 2454b6 4668dc 8e86f0 1e489c 3556bc 6e6cd6 183a80 28469c 4c52b4"
        ),
        dusk = colours(
            "221a54 6e2e6e e0704e ff7a4a 5a2a7a b03c74 ff7a50 4c2c8c c4407a ff8a4c 40309c b0428e ff9a5a 34288a 8a3688 ec6650 281f70 5e2a74 b84a5c 1c1752 3e1e58 7a3452"
        )
    static let keys = [night, night, dawn, day, day, dusk, night, night]
    static func hour(_ theme: String) -> Double {
        switch theme {
        case "dawn": return 6.8
        case "day": return 12
        case "dusk": return 17.7
        case "night": return 0
        default:
            let c = Calendar.current.dateComponents([.hour, .minute, .second], from: Date())
            return Double(c.hour!) + Double(c.minute!) / 60 + Double(c.second!) / 3600
        }
    }
    private var smoothBeat: Float = 0
    func currentBeat(_ scene: String) -> Float {
        if App.me?.resting == true {
            smoothBeat = 0
            return 0
        }
        let state = Store.shared.state
        var raw: Float = 0
        if state.source == .ytMusic && OtherPlayers.shared.ytPlaying {
            raw = OtherPlayers.shared.ytBeat
        } else if SongPlayer.shared.playing {
            raw = SongPlayer.shared.beatLevel
        } else if state.source == .otherPlayer && OtherPlayers.shared.track?.playing == true {
            raw = Float(0.35 + 0.30 * sin(CACurrentMediaTime() * 6.2))
        }
        let attack: Float = raw > smoothBeat ? 0.45 : 0.14
        smoothBeat += (raw - smoothBeat) * attack
        return smoothBeat
    }
    func numbers(
        scene: String, size: CGSize, scale: CGFloat, t: Double, clock: Double, hour: Double, glass: [Glass],
        blend: Float, mouse: CGPoint, star: Float, shoot: SIMD4<Float>, from corner: CGPoint = .zero
    ) -> [SIMD4<Float>] {
        var i = 0
        while i < Engine.hours.count - 2 && hour >= Engine.hours[i + 1] { i += 1 }
        var f = (hour - Engine.hours[i]) / (Engine.hours[i + 1] - Engine.hours[i])
        f = f * f * (3 - 2 * f)
        let g = Float(f)
        let star0 =
            scene == "waves" || scene == "plain"
            ? Float(Engine.stars[i] + (Engine.stars[i + 1] - Engine.stars[i]) * f) : 1
        let n = min(glass.count, 16)
        var u: [SIMD4<Float>] = [
            SIMD4(Float(size.width), Float(size.height), Float(scale), Float(clock)),
            SIMD4(0.74, 0.24, Float(0.55 + 0.08 * sin(t * 0.21)), star0), SIMD4(Float(n), blend, 0.34, 0),
            SIMD4(max(0, star0 - 0.12), Float(mouse.x), Float(mouse.y), star), shoot,
        ]
        let a = photoSize.width / max(1, photoSize.height)
        let b = size.width / max(1, size.height)
        u.append(
            a > b
                ? SIMD4(Float(b / a), 1, Float((1 - b / a) / 2), 0)
                : SIMD4(1, Float(a / b), 0, Float((1 - a / b) / 2)))
        for k in 0..<6 {
            u.append(
                SIMD4(
                    Float(
                        Engine.P1[k] + 0.55 * sin(t * abs(Engine.V[k]) * 1.9 + Double(k)) + t * Engine.V[k]),
                    Float(Engine.P1[k] * 1.7 - t * Engine.V[k] * 1.6), 0, 0))
        }
        u[6].z = Float(corner.x)  // when only a part of the screen is drawn: where that part starts, in pixels
        u[6].w = Float(corner.y)
        for k in 0..<16 {
            if k < n {
                let r = glass[k].rect
                u.append(SIMD4(Float(r.midX), Float(r.midY), Float(r.width / 2), Float(r.height / 2)))
            } else {
                u.append(.zero)
            }
        }
        for k in 0..<16 { u.append(k < n ? glass[k].tint : .zero) }
        for k in 0..<22 { u.append(Engine.keys[i][k] * (1 - g) + Engine.keys[i + 1][k] * g) }
        return u
    }
    func encode(_ b: MTLCommandBuffer, scene: String, to: MTLTexture, u: [SIMD4<Float>], before: MTLTexture?)
    {
        let d = MTLRenderPassDescriptor()
        d.colorAttachments[0].texture = to
        d.colorAttachments[0].loadAction = .dontCare
        d.colorAttachments[0].storeAction = .store
        guard let e = b.makeRenderCommandEncoder(descriptor: d) else { return }
        e.setRenderPipelineState(pipeline(scene))
        e.setFragmentBytes(u, length: u.count * 16, index: 0)
        e.setFragmentTexture(photo ?? blank, index: 0)
        e.setFragmentTexture(before ?? blank, index: 1)
        e.drawPrimitives(type: .triangle, vertexStart: 0, vertexCount: 3)
        e.endEncoding()
    }
    func texture(_ w: Int, _ h: Int, read: Bool = false) -> MTLTexture {
        let t = MTLTextureDescriptor.texture2DDescriptor(
            pixelFormat: .bgra8Unorm, width: w, height: h, mipmapped: false)
        t.usage = [.renderTarget, .shaderRead]
        t.storageMode = read ? .shared : .private
        return device.makeTexture(descriptor: t)!
    }
    func picture(
        scene: String, size: CGSize, scale: CGFloat, t: Double, hour: Double = 0, glass: [Glass] = []
    ) -> CGImage? {  // one frame as an image, for previews and tests
        let w = Int(size.width * scale)
        let h = Int(size.height * scale)
        let tex = texture(w, h, read: true)
        guard let b = queue.makeCommandBuffer() else { return nil }
        encode(
            b, scene: scene, to: tex,
            u: numbers(
                scene: scene, size: size, scale: scale, t: t, clock: t, hour: hour, glass: glass, blend: 0,
                mouse: .zero, star: -1, shoot: .zero), before: nil)
        b.commit()
        b.waitUntilCompleted()
        var px = [UInt8](repeating: 0, count: w * h * 4)
        tex.getBytes(&px, bytesPerRow: w * 4, from: MTLRegionMake2D(0, 0, w, h), mipmapLevel: 0)
        guard let p = CGDataProvider(data: Data(px) as CFData) else { return nil }
        return CGImage(
            width: w, height: h, bitsPerComponent: 8, bitsPerPixel: 32, bytesPerRow: w * 4,
            space: CGColorSpace(name: CGColorSpace.sRGB)!,
            bitmapInfo: CGBitmapInfo(
                rawValue: CGImageAlphaInfo.noneSkipFirst.rawValue | CGBitmapInfo.byteOrder32Little.rawValue),
            provider: p, decode: nil, shouldInterpolate: true, intent: .defaultIntent)
    }
}

// The background on one screen
final class WallWindow: NSObject {
    let window: NSWindow, layer = CAMetalLayer(), screen: NSScreen
    var glass: [Glass] = []
    private var old: MTLTexture?, from = 0.0, scene = "", t = 20.0, clock = 20.0, last = 0.0,
        mouse = CGPoint.zero, star = -1.0, shoot = SIMD4<Float>.zero, nextStar = 0.0
    var frames = 0
    var blending: Bool { old != nil }
    init(_ s: NSScreen) {
        screen = s
        window = NSWindow(contentRect: s.frame, styleMask: .borderless, backing: .buffered, defer: false)
        super.init()
        window.level = NSWindow.Level(rawValue: Int(CGWindowLevelForKey(.desktopWindow)))
        window.collectionBehavior = [.canJoinAllSpaces, .stationary, .ignoresCycle, .fullScreenNone]
        window.ignoresMouseEvents = true
        window.isReleasedWhenClosed = false
        window.hasShadow = false
        window.isOpaque = true
        window.backgroundColor = .black
        window.title = "WaveDesk background"
        layer.device = Engine.shared.device
        layer.pixelFormat = .bgra8Unorm
        layer.framebufferOnly = true
        layer.maximumDrawableCount = 2
        layer.isOpaque = true
        let v = NSView(frame: CGRect(origin: .zero, size: s.frame.size))
        v.wantsLayer = true
        v.layer = layer
        layer.frame = v.bounds
        layer.contentsGravity = .resize
        window.contentView = v
        fit()
        window.setFrame(s.frame, display: true)
        window.orderFront(nil)
    }
    // Retina screens have four times the pixels. The scenes are soft, so a little less than full sharpness looks the same and costs far less.
    var scale: CGFloat {
        let f = screen.frame.size
        let most = sqrt(2_400_000 / max(1, f.width * f.height))
        return min(screen.backingScaleFactor, max(1, most))
    }
    func fit() {
        layer.contentsScale = scale
        layer.drawableSize = CGSize(width: screen.frame.width * scale, height: screen.frame.height * scale)
    }
    func close() {
        window.orderOut(nil)
        window.close()
    }

    func draw(_ s: SavedState, moving: Bool) {
        let e = Engine.shared
        let now = CACurrentMediaTime()
        let dt = min(0.1, last == 0 ? 0 : now - last)
        last = now
        let want = Engine.shader(s.background)
        let size = screen.frame.size
        let hour = Engine.hour(s.theme)
        if moving {
            let beatSpeed =
                Double(e.currentBeat(want)) * (want == "gaming" ? 1.5 : want == "chill" ? 0.6 : 1.0)
            t += dt * (s.speed + beatSpeed)
            clock += dt
            let m = NSEvent.mouseLocation
            let f = screen.frame
            mouse.x += (max(-1, min(1, (m.x - f.minX) / f.width * 2 - 1)) - mouse.x) * 0.05
            mouse.y += (max(-1, min(1, 1 - (m.y - f.minY) / f.height * 2)) - mouse.y) * 0.05
            if star >= 0 {
                star += dt
                if star >= 1 {
                    star = -1
                    nextStar = now + 10 + .random(in: 0...26)
                }
            } else if nextStar == 0 {
                nextStar = now + 8
            } else if now > nextStar && want == "waves" {
                star = 0
                let l = Bool.random()
                shoot = SIMD4(
                    Float(
                        size.width * (l ? 0.08 + 0.5 * .random(in: 0...1) : 0.92 - 0.5 * .random(in: 0...1))),
                    Float(size.height * .random(in: 0.05...0.14)), (l ? 1 : -1) * .random(in: 230...400),
                    .random(in: 80...170))
            }
        }
        guard let b = e.queue.makeCommandBuffer() else { return }
        let id = s.background + s.picture + s.video
        if scene != id {
            if !scene.isEmpty, let p = lastU {
                let o = e.texture(Int(layer.drawableSize.width), Int(layer.drawableSize.height))
                e.encode(b, scene: p.0, to: o, u: p.1, before: nil)
                old = o
                from = now
            }
            scene = id
        }
        var blend: Float = 0
        if old != nil {
            let k = min(1, (now - from) / 0.9)
            if k >= 1 { old = nil } else { blend = Float(1 - k * k * (3 - 2 * k)) }
        }
        let asked = CACurrentMediaTime()
        e.prepare(s)
        guard let d = layer.nextDrawable() else {
            b.commit()
            return
        }
        Checks.waiting += CACurrentMediaTime() - asked
        if Store.demo {
            b.addCompletedHandler { c in
                let t = c.gpuEndTime - c.gpuStartTime
                DispatchQueue.main.async { Checks.gpu += t }
            }
        }
        fade = blend
        let u = e.numbers(
            scene: want, size: size, scale: scale, t: t, clock: clock, hour: hour, glass: glass, blend: blend,
            mouse: mouse, star: Float(star), shoot: shoot)
        e.encode(b, scene: want, to: d.texture, u: u, before: old)
        var keep = u
        keep[2].y = 0
        lastU = (want, keep)
        b.present(d)
        b.commit()
        frames += 1
    }
    private var lastU: (String, [SIMD4<Float>])?
    private var fade: Float = 0

    /// Draws the part of the background behind one widget into the widget's own window. The background arrives on the
    /// screen a moment later than a window that moves, so a widget that is being dragged has to carry its glass.
    func draw(into lens: Lens, at place: CGRect, _ s: SavedState) {
        let e = Engine.shared
        let all = screen.frame
        let corner = CGPoint(x: (place.minX - all.minX) * scale, y: (all.maxY - place.maxY) * scale)
        lens.fit(scale)
        guard let d = lens.metal.nextDrawable(), let b = e.queue.makeCommandBuffer() else { return }
        let want = Engine.shader(s.background)
        let own = Glass(
            rect: CGRect(
                x: place.minX - all.minX, y: all.maxY - place.maxY, width: place.width, height: place.height),
            tint: Look.tint(lens.tint))
        let u = e.numbers(
            scene: want, size: all.size, scale: scale, t: t, clock: clock, hour: Engine.hour(s.theme),
            glass: Array(glass.suffix(15)) + [own], blend: fade, mouse: mouse, star: Float(star),
            shoot: shoot,
            from: corner)
        e.encode(b, scene: want, to: d.texture, u: u, before: old)
        b.addCompletedHandler { _ in DispatchQueue.main.async { lens.pictures += 1 } }
        b.present(d)
        b.commit()
    }
}

/// The glass of a widget that is being dragged, inside the widget's own window.
final class Lens: NSView {
    let metal = CAMetalLayer()
    let tint: String
    var pictures = 0  // how many are finished
    init(size: CGSize, tint: String) {
        self.tint = tint
        super.init(frame: CGRect(origin: .zero, size: size))
        metal.device = Engine.shared.device
        metal.pixelFormat = .bgra8Unorm
        metal.framebufferOnly = true
        metal.isOpaque = false
        metal.contentsGravity = .resize
        metal.cornerRadius = 29
        metal.masksToBounds = true
        layer = metal
        wantsLayer = true
    }
    required init?(coder: NSCoder) { fatalError("not used") }
    override func hitTest(_ p: NSPoint) -> NSView? { nil }
    func fit(_ scale: CGFloat) {
        let size = CGSize(width: (bounds.width * scale).rounded(), height: (bounds.height * scale).rounded())
        if metal.drawableSize != size {
            metal.contentsScale = scale
            metal.drawableSize = size
        }
    }
}

// Is the desktop hidden? Asks for the size and place of the windows on screen, never for what is in them.
enum Cover {
    static func hidden(_ s: NSScreen) -> Bool {
        guard
            let l = CGWindowListCopyWindowInfo(
                [.optionOnScreenOnly, .excludeDesktopElements], kCGNullWindowID) as? [[String: Any]],
            let main = NSScreen.screens.first
        else { return false }
        let v = s.visibleFrame
        let area = CGRect(x: v.minX, y: main.frame.height - v.maxY, width: v.width, height: v.height)
        var seen = [Bool](repeating: false, count: 40 * 24)
        var left = 960
        let me = ProcessInfo.processInfo.processIdentifier
        for w in l {
            guard (w[kCGWindowLayer as String] as? Int) == 0,
                (w[kCGWindowAlpha as String] as? Double ?? 1) > 0.98,
                (w[kCGWindowOwnerPID as String] as? Int32) != me,
                let d = w[kCGWindowBounds as String] as? NSDictionary,
                let r = CGRect(dictionaryRepresentation: d)
            else { continue }
            if !r.intersects(area) { continue }
            for i in 0..<40 {
                let x = area.minX + (area.width - 1) * CGFloat(i) / 39
                if x < r.minX || x >= r.maxX { continue }
                for j in 0..<24 where !seen[i * 24 + j] {
                    let y = area.minY + (area.height - 1) * CGFloat(j) / 23
                    if y >= r.minY && y < r.maxY {
                        seen[i * 24 + j] = true
                        left -= 1
                    }
                }
            }
            if left == 0 { return true }
        }
        return false
    }
    static var onBattery: Bool {
        guard let i = IOPSCopyPowerSourcesInfo()?.takeRetainedValue(),
            let k = IOPSGetProvidingPowerSourceType(i)?.takeUnretainedValue()
        else { return false }
        return (k as String) == kIOPSBatteryPowerValue
    }
}
