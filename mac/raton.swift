// Mueve el ratón y pulsa teclas de verdad, para que mac/probar.sh pruebe la vela como lo haría una persona.
//   raton ventana | mueve x y | pulsa x y | derecho x y | arrastra x y x2 y2 | tecla <código>
// Las coordenadas son de la pantalla, desde arriba a la izquierda.
import AppKit

let a = CommandLine.arguments, n = a.dropFirst(2).compactMap { Double($0) }
func espera(_ s: Double) { usleep(useconds_t(s * 1_000_000)) }
func raton(_ t: CGEventType, _ x: Double, _ y: Double, _ b: CGMouseButton = .left) {
    CGEvent(mouseEventSource: nil, mouseType: t, mouseCursorPosition: CGPoint(x: x, y: y), mouseButton: b)?.post(tap: .cghidEventTap)
    espera(0.03)
}
func ve(_ x: Double, _ y: Double) {             // llega poco a poco, como una mano
    let de = CGEvent(source: nil)?.location ?? .zero
    for i in 1...12 { let k = Double(i) / 12; raton(.mouseMoved, Double(de.x) + (x - Double(de.x)) * k, Double(de.y) + (y - Double(de.y)) * k) }
    espera(0.15)
}

switch a.count > 1 ? a[1] : "" {
case "permiso": print(CGPreflightPostEventAccess() ? "si" : "no")
case "ventana":
    for v in CGWindowListCopyWindowInfo([.optionOnScreenOnly], kCGNullWindowID) as? [[String: Any]] ?? [] {
        guard let r = v[kCGWindowBounds as String] as? [String: Double], let de = v[kCGWindowOwnerName as String] as? String, de == "En vela" || de == "en-vela", r["Height"] ?? 0 > 100 else { continue }
        print(Int(r["X"] ?? 0), Int(r["Y"] ?? 0), Int(r["Width"] ?? 0), Int(r["Height"] ?? 0))
    }
case "mueve": ve(n[0], n[1])
case "pulsa": ve(n[0], n[1]); raton(.leftMouseDown, n[0], n[1]); espera(0.06); raton(.leftMouseUp, n[0], n[1])
case "derecho": ve(n[0], n[1]); raton(.rightMouseDown, n[0], n[1], .right); espera(0.06); raton(.rightMouseUp, n[0], n[1], .right)
case "arrastra":
    ve(n[0], n[1]); raton(.leftMouseDown, n[0], n[1])
    for i in 1...20 { let k = Double(i) / 20; raton(.leftMouseDragged, n[0] + (n[2] - n[0]) * k, n[1] + (n[3] - n[1]) * k) }
    espera(0.3); if a.count > 6 { try? "".write(toFile: a[6], atomically: true, encoding: .utf8); espera(1.5) }
    raton(.leftMouseUp, n[2], n[3])
case "tecla":
    for baja in [true, false] { CGEvent(keyboardEventSource: nil, virtualKey: CGKeyCode(n[0]), keyDown: baja)?.post(tap: .cghidEventTap); espera(0.05) }
default: exit(2)
}
