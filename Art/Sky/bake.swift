// swiftc -O bake.swift -o <tmp>/skybake
// skybake <Sky.metal> <looks.json> <look> view <out folder> [width]    quick looks in every direction, tone-mapped PNG
// skybake <Sky.metal> <looks.json> <look> face <front|back|left|right|up|down> <out.gbr> <width> <samples>    one side of the box, linear float planes G, B, R
// skybake <Sky.metal> <looks.json> <look> pano <out.f32> <width> <samples>    linear RGBA float panorama, top row first
import Metal; import Foundation; import simd; import ImageIO; import UniformTypeIdentifiers
let A = CommandLine.arguments; let dev = MTLCreateSystemDefaultDevice()!, q = dev.makeCommandQueue()!
let lib = try dev.makeLibrary(source: String(contentsOfFile: A[1], encoding: .utf8), options: nil); let pipe = try dev.makeComputePipelineState(function: lib.makeFunction(name: "sky")!)
let all = try JSONSerialization.jsonObject(with: Data(contentsOf: URL(fileURLWithPath: A[2]))) as! [String: [String: [Double]]]; let j = all[A[3]]!
var look = [SIMD4<Float>](); for k in ["rim", "body", "deep", "veilA", "veilB", "seed", "shape", "sun"] { let v = j[k]!.map(Float.init); look.append(SIMD4(v[0], v[1], v[2], v.count > 3 ? v[3] : 0)) }
let mute = (j["mute"] ?? []).map(Float.init); for i in 0..<4 { look.append(i * 4 + 3 < mute.count ? SIMD4(simd_normalize(SIMD3(mute[i * 4], mute[i * 4 + 1], mute[i * 4 + 2])), mute[i * 4 + 3]) : SIMD4(0, 0, 0, 0)) }      // optional: x, y, z, radius of each place to leave dark
struct View { var x = SIMD4<Float>(), y = SIMD4<Float>(), z = SIMD4<Float>(), tile = SIMD4<Float>(); var size = SIMD4<UInt32>() }
func render(_ w: Int, _ h: Int, _ v0: View, _ emit: (Int, Int, Int, Int, UnsafePointer<SIMD4<Float>>) -> Void) {
    let T = 128, buf = dev.makeBuffer(length: T * T * 16, options: .storageModeShared)!
    for y in stride(from: 0, to: h, by: T) { for x in stride(from: 0, to: w, by: T) {
        let tw = min(T, w - x), th = min(T, h - y); var v = v0; v.tile = SIMD4(Float(x), Float(y), 0, 0)
        let cb = q.makeCommandBuffer()!, e = cb.makeComputeCommandEncoder()!; e.setComputePipelineState(pipe); e.setBuffer(buf, offset: 0, index: 0)
        e.setBytes(look, length: 16 * look.count, index: 1); e.setBytes(&v, length: MemoryLayout<View>.stride, index: 2)
        e.dispatchThreads(MTLSize(width: tw, height: th, depth: 1), threadsPerThreadgroup: MTLSize(width: 8, height: 8, depth: 1)); e.endEncoding(); cb.commit(); cb.waitUntilCompleted()
        guard cb.status == .completed else { print("GPU FAILED tile \(x),\(y): \(String(describing: cb.error))"); exit(1) }
        emit(x, y, tw, th, buf.contents().assumingMemoryBound(to: SIMD4<Float>.self))
    } }
}
func aces(_ x: Float) -> UInt8 { let c = max(0, x) * 1.0, t = (c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14); return UInt8(max(0, min(255, pow(min(1, t), 1 / 2.2) * 255))) }
if A[4] == "view" {
    let W = A.count > 6 ? Int(A[6])! : 1000
    for (name, yaw, pitch, fov, s) in [("front", 8.0, 6.0, 40.0, 1.0), ("down", 0.0, 24.0, 46.0, 1.0), ("back", 190.0, 8.0, 50.0, 0.5), ("left", -80.0, 8.0, 50.0, 0.5), ("right", 95.0, 8.0, 50.0, 0.5), ("up", 10.0, -40.0, 50.0, 0.5)] {
        let w = Int(Double(W) * s), h = w * 5 / 8, y = Float(yaw * .pi / 180), p = Float(pitch * .pi / 180), t = Float(tan(fov * .pi / 360))
        let f = SIMD3<Float>(sin(y) * cos(p), -sin(p), cos(y) * cos(p)), r = SIMD3<Float>(cos(y), 0, -sin(y)), u = simd_cross(f, r)
        var v = View(); v.x = SIMD4(r * t * Float(w) / Float(h), 0); v.y = SIMD4(u * t, 0); v.z = SIMD4(f, 0); v.size = SIMD4(UInt32(w), UInt32(h), 3, 0)
        var px = [UInt8](repeating: 255, count: w * h * 4)
        render(w, h, v) { x, y, tw, th, b in for j in 0..<th { for i in 0..<tw { let c = b[j * tw + i], o = ((y + j) * w + x + i) * 4; px[o] = aces(c.x); px[o + 1] = aces(c.y); px[o + 2] = aces(c.z) } } }
        let img = CGContext(data: &px, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4, space: CGColorSpace(name: CGColorSpace.sRGB)!, bitmapInfo: CGImageAlphaInfo.noneSkipLast.rawValue)!.makeImage()!
        let d = CGImageDestinationCreateWithURL(URL(fileURLWithPath: "\(A[5])/\(name).png") as CFURL, UTType.png.identifier as CFString, 1, nil)!; CGImageDestinationAddImage(d, img, nil); CGImageDestinationFinalize(d)
    }
} else if A[4] == "face" {
    // The way each side is seen from inside, in the names and order of Unity's Skybox/6 Sided.
    let sides: [String: (SIMD3<Float>, SIMD3<Float>, SIMD3<Float>)] = [
        "front": ([1, 0, 0], [0, 1, 0], [0, 0, 1]), "back": ([-1, 0, 0], [0, 1, 0], [0, 0, -1]), "left": ([0, 0, -1], [0, 1, 0], [1, 0, 0]),
        "right": ([0, 0, 1], [0, 1, 0], [-1, 0, 0]), "up": ([1, 0, 0], [0, 0, -1], [0, 1, 0]), "down": ([1, 0, 0], [0, 0, 1], [0, -1, 0])]
    let f = sides[A[5]]!, w = Int(A[7])!; var v = View(); v.x = SIMD4(f.0, 0); v.y = SIMD4(f.1, 0); v.z = SIMD4(f.2, 0); v.size = SIMD4(UInt32(w), UInt32(w), UInt32(A[8])!, 0)
    var out = [Float](repeating: 0, count: w * w * 3)
    render(w, w, v) { x, y, tw, th, b in for j in 0..<th { for i in 0..<tw { let c = b[j * tw + i], o = (y + j) * w + x + i; out[o] = c.y; out[o + w * w] = c.z; out[o + 2 * w * w] = c.x } } }
    try out.withUnsafeBytes { Data($0) }.write(to: URL(fileURLWithPath: A[6]))
} else {
    let w = Int(A[6])!, h = w / 2; var v = View(); v.size = SIMD4(UInt32(w), UInt32(h), UInt32(A[7])!, 1)
    var out = [SIMD4<Float>](repeating: .zero, count: w * h)
    render(w, h, v) { x, y, tw, th, b in for j in 0..<th { for i in 0..<tw { out[(y + j) * w + x + i] = b[j * tw + i] } } }
    try out.withUnsafeBytes { Data($0) }.write(to: URL(fileURLWithPath: A[5]))
}
print("SKY OK")
