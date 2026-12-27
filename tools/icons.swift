// Run from the repo root with swift tools/icons.swift on macOS.
import AppKit

let assets = URL(fileURLWithPath: "Desktop/Assets", isDirectory: true)
let temp = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString + ".iconset")
for dir in [assets,temp] { try FileManager.default.createDirectory(at: dir, withIntermediateDirectories: true) }
defer { try? FileManager.default.removeItem(at: temp) }

func render(_ pixels: Int, template: Bool = false) -> Data {
    let space = CGColorSpace(name: CGColorSpace.sRGB)!
    let c = CGContext(data:nil,width:pixels,height:pixels,bitsPerComponent:8,bytesPerRow:0,
                      space:space,bitmapInfo:CGImageAlphaInfo.premultipliedLast.rawValue)!
    c.translateBy(x:0,y:CGFloat(pixels))
    c.scaleBy(x:CGFloat(pixels)/1000,y:-CGFloat(pixels)/1000)
    func color(_ rgb:Int, _ a:CGFloat = 1) -> CGColor {
        CGColor(srgbRed:CGFloat(rgb>>16)/255,green:CGFloat((rgb>>8)&255)/255,blue:CGFloat(rgb&255)/255,alpha:a)
    }
    func gradient(_ colors:[Int], _ start:CGPoint, _ end:CGPoint) {
        let g = CGGradient(colorsSpace:space,colors:colors.map{color($0)} as CFArray,locations:nil)!
        c.drawLinearGradient(g,start:start,end:end,options:[.drawsBeforeStartLocation,.drawsAfterEndLocation])
    }
    if !template {
        let box = CGRect(x:98,y:98,width:804,height:804)
        let tile = CGPath(roundedRect:box,cornerWidth:185,cornerHeight:185,transform:nil)
        c.saveGState()
        c.setShadow(offset:CGSize(width:0,height:-10),blur:22,color:color(0x10092e,0.35))
        c.addPath(tile); c.fillPath()
        c.restoreGState()
        c.saveGState()
        c.addPath(tile); c.clip()
        gradient([0x524184,0x251d46,0x101328],CGPoint(x:260,y:75),CGPoint(x:690,y:906))
        c.addPath(tile); c.setStrokeColor(color(0xe1d9ff,0.28)); c.setLineWidth(13); c.strokePath()
        c.restoreGState()
    }
    // Three parallel strokes echo the widget mark, with open gaps at menu size.
    c.translateBy(x:500,y:500)
    let scale:CGFloat = template ? 1.46 : 1
    c.scaleBy(x:scale,y:scale)
    c.rotate(by:.pi/4)
    for i in -1...1 {
        let width:CGFloat = i == 0 ? 674 : 322
        let h:CGFloat = template ? 138 : 149
        let bar=CGPath(roundedRect:CGRect(x:-width/2,y:CGFloat(i)*220-h/2,width:width,height:h),
                       cornerWidth:template ? 35 : 42,cornerHeight:template ? 35 : 42,transform:nil)
        if template { c.addPath(bar); c.fillPath(); continue }
        c.saveGState()
        c.setShadow(offset:CGSize(width:0,height:-9),blur:14,color:color(0x080219,0.4))
        c.addPath(bar); c.fillPath()
        c.restoreGState()
        c.saveGState()
        c.addPath(bar); c.clip()
        let colors = i == -1 ? [0xb3ffed,0x46dabb] : i == 0 ? [0xf1e8ff,0xc0aaff,0x9373ff] : [0xc1afff,0x8462f2]
        gradient(colors,CGPoint(x:-width/2,y:0),CGPoint(x:width/2,y:0))
        c.addPath(bar); c.setStrokeColor(color(0xffffff,0.3)); c.setLineWidth(6); c.strokePath()
        c.restoreGState()
    }
    return NSBitmapImageRep(cgImage:c.makeImage()!).representation(using:.png,properties:[:])!
}
for n in [16,32,128,256,512] {
    for factor in 1...2 {
        let suffix = factor == 1 ? "" : "@2x"
        try render(n*factor).write(to:temp.appendingPathComponent("icon_\(n)x\(n)\(suffix).png"))
    }
}
try render(256).write(to:assets.appendingPathComponent("LimitLoom.png"))
try render(44,template:true).write(to:assets.appendingPathComponent("MenuTemplate.png"))
let task=Process()
task.executableURL=URL(fileURLWithPath:"/usr/bin/iconutil")
task.arguments=["-c","icns",temp.path,"-o",assets.appendingPathComponent("LimitLoom.icns").path]
try task.run(); task.waitUntilExit()
exit(task.terminationStatus)
