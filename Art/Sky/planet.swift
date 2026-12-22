// swiftc -O planet.swift -o x && x Planet.metal out.png [width]
import Metal; import Foundation; import ImageIO; import UniformTypeIdentifiers
let A = CommandLine.arguments, dev = MTLCreateSystemDefaultDevice()!, q = dev.makeCommandQueue()!, W = A.count > 3 ? Int(A[3])! : 4096, H = W / 2, T = 256
let pipe = try dev.makeComputePipelineState(function: dev.makeLibrary(source: String(contentsOfFile: A[1], encoding: .utf8), options: nil).makeFunction(name: "planet")!)
var px = [UInt8](repeating: 255, count: W * H * 4); let buf = dev.makeBuffer(length: T * T * 16, options: .storageModeShared)!
for y in stride(from: 0, to: H, by: T) { for x in stride(from: 0, to: W, by: T) {
    var p: [UInt32] = [UInt32(x), UInt32(y), UInt32(W), UInt32(H)]; let cb = q.makeCommandBuffer()!, e = cb.makeComputeCommandEncoder()!; e.setComputePipelineState(pipe); e.setBuffer(buf, offset: 0, index: 0); e.setBytes(&p, length: 16, index: 1)
    e.dispatchThreads(MTLSize(width: T, height: T, depth: 1), threadsPerThreadgroup: MTLSize(width: 8, height: 8, depth: 1)); e.endEncoding(); cb.commit(); cb.waitUntilCompleted(); guard cb.status == .completed else { print("GPU FAILED"); exit(1) }
    let b = buf.contents().assumingMemoryBound(to: SIMD4<Float>.self)
    for j in 0..<T { for i in 0..<T { let c = b[j * T + i], o = ((y + j) * W + x + i) * 4; for k in 0..<3 { px[o + k] = UInt8(pow(max(0, min(1, c[k])), 1 / 2.2) * 255) } } }
} }
let img = CGContext(data: &px, width: W, height: H, bitsPerComponent: 8, bytesPerRow: W * 4, space: CGColorSpace(name: CGColorSpace.sRGB)!, bitmapInfo: CGImageAlphaInfo.noneSkipLast.rawValue)!.makeImage()!
let d = CGImageDestinationCreateWithURL(URL(fileURLWithPath: A[2]) as CFURL, UTType.png.identifier as CFString, 1, nil)!; CGImageDestinationAddImage(d, img, nil); CGImageDestinationFinalize(d); print("PLANET OK")
