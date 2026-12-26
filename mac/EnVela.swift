// En vela para Mac. Vive como un icono en la barra de menús; al pulsarlo sale la vela.
//
// La vela, la configuración y los retratos son páginas (mac/web) dentro de ventanas transparentes. Aquí está lo que
// una página no puede hacer: pedir a macOS que no se duerma, el icono, el menú, los avisos y las órdenes desde fuera.
//
// El mismo programa, llamado con una orden, habla con la app abierta y responde en JSON:  en-vela encender 3h

import AppKit
import IOKit.ps
import IOKit.pwr_mgt
import UserNotifications
import WebKit

let versionApp = "5.0"
let identidad = "io.github.spgallego.en-vela"
let siempre = 1_000_000                 // los minutos de "hasta que la apagues"
let maximo = 7 * 1440

let enEspanol = ["es", "ca", "gl", "eu"].contains(String((Locale.preferredLanguages.first ?? "en").prefix(2)))
func T(_ es: String, _ en: String) -> String { enEspanol ? es : en }

func json(_ d: [String: Any]) -> String {
    guard let b = try? JSONSerialization.data(withJSONObject: d, options: [.sortedKeys, .withoutEscapingSlashes]) else { return "{\"ok\":false}" }
    return String(decoding: b, as: UTF8.self)
}

func nulo(_ v: Any?) -> Any { v ?? NSNull() }

/// Al cabo de unos segundos, en el hilo de la interfaz.
func tras(_ s: Double, _ que: @escaping @MainActor () -> Void) {
    DispatchQueue.main.asyncAfter(deadline: .now() + s) { MainActor.assumeIsolated { que() } }
}

/// Donde van las velas hechas a medida, en JavaScript.
let carpetaMias: URL = FileManager.default.homeDirectoryForCurrentUser.appendingPathComponent("Library/Application Support/En vela/velas")

// MARK: - Mantener despierto

/// La petición a macOS. Muere con el proceso: si la app se cierra de golpe, no hay nada que restaurar.
@MainActor final class Vigilia: NSObject {
    enum Fin: String { case manual, tiempo, bateria }
    private(set) var activa = false
    private(set) var fin: Date?             // nil: hasta que se apague
    private(set) var inicio = Date()
    private(set) var ultimoFin = Fin.manual
    var pantalla = false { didSet { if activa { pedir() } } }
    var alCambiar: @MainActor () -> Void = {}
    private var peticion = IOPMAssertionID(0)
    private var alarma: Timer?

    var restante: Double { fin.map { max(0, $0.timeIntervalSinceNow) } ?? .infinity }
    var fraccion: Double { fin.map { max(0, min(1, $0.timeIntervalSinceNow / max(1, $0.timeIntervalSince(inicio)))) } ?? 1 }

    func encender(minutos: Int) -> Bool {
        fin = minutos >= siempre ? nil : Date().addingTimeInterval(Double(min(minutos, maximo)) * 60)
        inicio = Date()
        guard pedir() else { return false }
        activa = true
        alarma?.invalidate()
        if let f = fin {
            let t = Timer(fireAt: f, interval: 0, target: self, selector: #selector(revisar), userInfo: nil, repeats: false)
            RunLoop.main.add(t, forMode: .common)
            alarma = t
        }
        alCambiar()
        return true
    }

    func apagar(_ porque: Fin = .manual) {
        guard activa else { return }
        soltar()
        alarma?.invalidate()
        alarma = nil
        activa = false
        fin = nil
        ultimoFin = porque
        alCambiar()
    }

    /// Cada cierto tiempo y al despertar: si ya ha pasado la hora, o queda poca batería, se apaga.
    @objc func revisar() {
        guard activa else { return }
        if let f = fin, f.timeIntervalSinceNow <= 0.5 { apagar(.tiempo) } else if let b = Self.bateria(), b.sola, b.nivel <= 15 { apagar(.bateria) }
    }

    @discardableResult private func pedir() -> Bool {
        var nueva = IOPMAssertionID(0)
        let tipo = pantalla ? "PreventUserIdleDisplaySleep" : "PreventUserIdleSystemSleep"
        let r = IOPMAssertionCreateWithName(tipo as CFString, IOPMAssertionLevel(kIOPMAssertionLevelOn), "En vela" as CFString, &nueva)
        guard r == kIOReturnSuccess else { return false }
        soltar()                        // primero la nueva y luego se suelta la vieja: sin huecos
        peticion = nueva
        return true
    }

    private func soltar() {
        if peticion != 0 { IOPMAssertionRelease(peticion) }
        peticion = 0
    }

    /// nil si no tiene batería.
    static func bateria() -> (sola: Bool, nivel: Int)? {
        guard let info = IOPSCopyPowerSourcesInfo()?.takeRetainedValue(), let lista = IOPSCopyPowerSourcesList(info)?.takeRetainedValue() as? [AnyObject] else { return nil }
        for f in lista {
            guard let d = IOPSGetPowerSourceDescription(info, f as CFTypeRef)?.takeUnretainedValue() as? [String: Any], d["Type"] as? String == "InternalBattery" else { continue }
            let nivel = 100 * (d["Current Capacity"] as? Int ?? 100) / max(1, d["Max Capacity"] as? Int ?? 100)
            return (d["Power Source State"] as? String == "Battery Power", nivel)
        }
        return nil
    }
}

// MARK: - Una página en una ventana

final class Panel: NSPanel {
    override var canBecomeKey: Bool { true }
}

/// Una ventana sin marco ni fondo con una de las páginas de mac/web.
@MainActor final class Ventana: NSObject, WKScriptMessageHandler, WKNavigationDelegate {
    let panel: Panel
    let web: WKWebView
    var alRecibir: @MainActor (String, [String: Any]) -> Void = { _, _ in }

    /// extra: el .js de una vela que aún no está en la carpeta.
    init(pagina: String, extra: URL? = nil) {
        let conf = WKWebViewConfiguration()
        conf.userContentController.addUserScript(WKUserScript(source: "window.MIAS = " + Self.mias(extra), injectionTime: .atDocumentStart, forMainFrameOnly: true))
        web = WKWebView(frame: NSRect(x: 0, y: 0, width: 420, height: 400), configuration: conf)
        panel = Panel(contentRect: web.frame, styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
        super.init()
        conf.userContentController.add(self, name: "vela")
        web.navigationDelegate = self
        web.setValue(false, forKey: "drawsBackground")
        web.underPageBackgroundColor = .clear
        web.autoresizingMask = [.width, .height]
        panel.contentView = web
        panel.isOpaque = false
        panel.backgroundColor = .clear
        panel.hasShadow = false
        panel.level = .statusBar
        panel.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .stationary, .ignoresCycle]
        panel.isReleasedWhenClosed = false
        panel.hidesOnDeactivate = false
        // Dentro de la app se guarda la misma disposición de carpetas que en el repositorio
        let raiz = Bundle.main.resourceURL!.appendingPathComponent("en-vela")
        web.loadFileURL(raiz.appendingPathComponent("mac/web/" + pagina), allowingReadAccessTo: raiz)
    }

    static func mias(_ extra: URL?) -> String {
        var de = (try? FileManager.default.contentsOfDirectory(at: carpetaMias, includingPropertiesForKeys: nil)) ?? []
        de = de.filter { $0.pathExtension == "js" && $0.lastPathComponent != extra?.lastPathComponent }.sorted { $0.path < $1.path }
        if let e = extra { de.append(e) }
        let lista = de.compactMap { u in (try? String(contentsOf: u, encoding: .utf8)).map { ["nombre": u.lastPathComponent, "codigo": $0] } }
        guard let b = try? JSONSerialization.data(withJSONObject: lista) else { return "[]" }
        return String(decoding: b, as: UTF8.self)
    }

    func di(_ js: String) { web.evaluateJavaScript(js, completionHandler: nil) }

    func cerrar() {
        web.configuration.userContentController.removeScriptMessageHandler(forName: "vela")
        alRecibir = { _, _ in }
        web.stopLoading()
        panel.orderOut(nil)
        panel.contentView = nil
    }

    func userContentController(_ c: WKUserContentController, didReceive m: WKScriptMessage) {
        guard let d = m.body as? [String: Any], let que = d["que"] as? String else { return }
        alRecibir(que, d)
    }

    func webView(_ w: WKWebView, didFail n: WKNavigation!, withError e: Error) { alRecibir("fallo", ["texto": e.localizedDescription]) }
    func webView(_ w: WKWebView, didFailProvisionalNavigation n: WKNavigation!, withError e: Error) { alRecibir("fallo", ["texto": e.localizedDescription]) }

    /// Lo que se ve, en un PNG. No hace falta permiso para grabar la pantalla.
    func foto(_ a: URL, _ luego: @escaping @MainActor (String?) -> Void) {
        web.takeSnapshot(with: nil) { imagen, error in
            var fallo: String?
            if let t = imagen?.tiffRepresentation, let png = NSBitmapImageRep(data: t)?.representation(using: .png, properties: [:]) {
                do { try png.write(to: a) } catch { fallo = error.localizedDescription }
            } else { fallo = error?.localizedDescription ?? "sin imagen" }
            let f = fallo
            MainActor.assumeIsolated { luego(f) }
        }
    }
}

// MARK: - El icono

/// Una vela de un solo color y, encendida, con su llama ámbar. Mengua con el tiempo que queda.
func iconoVela(nivel: Double?) -> NSImage {
    let i = NSImage(size: NSSize(width: 18, height: 18), flipped: false) { _ in
        NSColor.labelColor.set()
        let alto = CGFloat(nivel.map { 3 + 6 * $0 } ?? 9)
        NSBezierPath(roundedRect: NSRect(x: 6, y: 1.5, width: 6, height: alto), xRadius: 1.2, yRadius: 1.2).fill()
        let y = 1.5 + alto
        guard nivel != nil else {
            let m = NSBezierPath()
            m.move(to: NSPoint(x: 9, y: y))
            m.curve(to: NSPoint(x: 10.2, y: y + 3.4), controlPoint1: NSPoint(x: 9, y: y + 1.6), controlPoint2: NSPoint(x: 9.3, y: y + 2.4))
            m.lineWidth = 1.2
            m.lineCapStyle = .round
            m.stroke()
            return true
        }
        NSColor(srgbRed: 1, green: 0.60, blue: 0.12, alpha: 1).set()
        let f = NSBezierPath(), b = y + 0.8
        f.move(to: NSPoint(x: 9, y: b + 6.4))
        f.curve(to: NSPoint(x: 11.5, y: b + 2.1), controlPoint1: NSPoint(x: 9.3, y: b + 4.6), controlPoint2: NSPoint(x: 11.5, y: b + 3.7))
        f.curve(to: NSPoint(x: 9, y: b), controlPoint1: NSPoint(x: 11.5, y: b + 0.8), controlPoint2: NSPoint(x: 10.4, y: b))
        f.curve(to: NSPoint(x: 6.5, y: b + 2.1), controlPoint1: NSPoint(x: 7.6, y: b), controlPoint2: NSPoint(x: 6.5, y: b + 0.8))
        f.curve(to: NSPoint(x: 9, y: b + 6.4), controlPoint1: NSPoint(x: 6.5, y: b + 3.7), controlPoint2: NSPoint(x: 8.7, y: b + 4.6))
        f.fill()
        return true
    }
    i.isTemplate = nivel == nil         // apagada, macOS la tiñe como a los demás iconos
    return i
}

// MARK: - Avisos

/// Pide permiso para avisar, una sola vez y al encenderla, no cuando ya se ha consumido. macOS no admite los avisos de
/// algunas apps sin firma de pago y contesta que no al momento, sin preguntar a nadie: en ese caso avisa la propia vela.
func pedirPermiso() {
    guard UserDefaults.standard.object(forKey: "AvisaLaVela") == nil else { return }
    let desde = Date()
    UNUserNotificationCenter.current().requestAuthorization(options: [.alert]) { puede, _ in
        UserDefaults.standard.set(!puede && Date().timeIntervalSince(desde) < 1, forKey: "AvisaLaVela")
    }
}

/// Una notificación sin sonido. Si la persona dijo que no las quería, nada.
func notificar(_ titulo: String, _ texto: String) {
    let centro = UNUserNotificationCenter.current(), c = UNMutableNotificationContent()
    c.title = titulo
    c.body = texto
    centro.getNotificationSettings { s in
        guard s.authorizationStatus == .authorized else { return tras(0) { App.una.avisos = "no" } }
        centro.add(UNNotificationRequest(identifier: UUID().uuidString, content: c, trigger: nil)) { _ in tras(0) { App.una.avisos = "si" } }
    }
}

// MARK: - Abrir al iniciar sesión

enum Arranque {
    static let ruta = FileManager.default.homeDirectoryForCurrentUser.appendingPathComponent("Library/LaunchAgents/\(identidad).plist")
    static var puesto: Bool { FileManager.default.fileExists(atPath: ruta.path) }
    static func poner(_ si: Bool) {
        guard si else { try? FileManager.default.removeItem(at: ruta); return }
        let d: [String: Any] = ["Label": identidad, "ProgramArguments": [Bundle.main.executablePath ?? "", "--oculta"], "RunAtLoad": true, "ProcessType": "Interactive", "LimitLoadToSessionType": "Aqua"]
        try? FileManager.default.createDirectory(at: ruta.deletingLastPathComponent(), withIntermediateDirectories: true)
        try? PropertyListSerialization.data(fromPropertyList: d, format: .xml, options: 0).write(to: ruta)
    }
}

// MARK: - La app

@MainActor final class App: NSObject, NSApplicationDelegate {
    static let una = App()
    let vigilia = Vigilia()
    let ajustes = UserDefaults.standard
    var icono: NSStatusItem!
    var vela: Ventana?, configuracion: Ventana?
    var avisos: String?                 // cómo salió el último aviso: si, no (la persona no los quiere) o vela
    var despedida: String?              // lo que dice la vela cuando avisa ella
    var pedida = Date(), tardo: Int?    // lo que tarda en salir, en milésimas
    var velaFuera = false, nota: String?, ultimoFallo: String?
    var ocultada = Date.distantPast
    var pulso: Timer?, soltar: Timer?, clics: Any?
    var puerto: CFMessagePort?
    var oculta = false

    func applicationDidFinishLaunching(_ n: Notification) {
        // El puerto hace también de cerrojo: si ya lo tiene otra copia, que salga su vela y esta se va
        puerto = CFMessagePortCreateLocal(nil, identidad as CFString, { _, _, datos, _ in
            let orden = datos.map { String(decoding: $0 as Data, as: UTF8.self) } ?? ""
            let r = MainActor.assumeIsolated { App.una.responder(orden) }
            return Unmanaged.passRetained(Data(r.utf8) as CFData)
        }, nil, nil)
        guard let p = puerto else {
            if !oculta { _ = preguntar("muestra") }
            exit(0)
        }
        CFRunLoopAddSource(CFRunLoopGetMain(), CFMessagePortCreateRunLoopSource(nil, p, 0), .commonModes)

        ajustes.register(defaults: ["Vela": "clasica", "Minutos": 120])
        icono = NSStatusBar.system.statusItem(withLength: NSStatusItem.squareLength)
        icono.button?.target = self
        icono.button?.action = #selector(pulsado)
        icono.button?.sendAction(on: [.leftMouseUp, .rightMouseUp])
        icono.button?.addTrackingArea(NSTrackingArea(rect: .zero, options: [.mouseEnteredAndExited, .activeAlways, .inVisibleRect], owner: self, userInfo: nil))
        vigilia.pantalla = ajustes.bool(forKey: "Pantalla")
        vigilia.alCambiar = { [weak self] in self?.cambio() }
        NSWorkspace.shared.notificationCenter.addObserver(self, selector: #selector(late), name: NSWorkspace.didWakeNotification, object: nil)
        refrescar()
        if !oculta { tras(0.4) { App.una.mostrar() } }
    }

    /// Al volver a abrirla desde el Finder o Spotlight.
    func applicationShouldHandleReopen(_ s: NSApplication, hasVisibleWindows v: Bool) -> Bool { mostrar(); return false }

    // ---- Icono y menú ----

    @objc func pulsado() {
        let e = NSApp.currentEvent
        if e?.type == .rightMouseUp || e?.modifierFlags.contains(.control) == true {
            ocultar()
            icono.menu = menu()
            icono.button?.performClick(nil)
            icono.menu = nil
        } else if velaFuera { ocultar() } else if Date().timeIntervalSince(ocultada) > 0.35 { mostrar() }      // el mismo clic que la esconde no la vuelve a sacar
    }

    func menu() -> NSMenu {
        let m = NSMenu()
        func pon(_ t: String, _ a: Selector, _ marcada: Bool = false) {
            let i = NSMenuItem(title: t, action: a, keyEquivalent: "")
            i.target = self
            i.state = marcada ? .on : .off
            m.addItem(i)
        }
        pon(T("Dejar la pantalla encendida", "Keep the screen on"), #selector(cambiaPantalla), vigilia.pantalla)
        pon(T("Abrir al iniciar sesión", "Open at sign-in"), #selector(cambiaInicio), Arranque.puesto)
        m.addItem(.separator())
        pon(T("Salir", "Quit"), #selector(salir))
        pon(T("Configuración…", "Settings…"), #selector(configurar))
        return m
    }

    @objc func cambiaPantalla() { vigilia.pantalla.toggle(); ajustes.set(vigilia.pantalla, forKey: "Pantalla") }
    @objc func cambiaInicio() { Arranque.poner(!Arranque.puesto) }
    @objc func salir() { NSApp.terminate(nil) }

    func refrescar() {
        let nivel = vigilia.activa ? (vigilia.fraccion * 12).rounded() / 12 : nil
        icono.button?.image = iconoVela(nivel: nivel)
        icono.button?.toolTip = vigilia.activa ? "En vela " + hasta() : "En vela"
        icono.button?.setAccessibilityLabel(icono.button?.toolTip)
        // Encendida, un latido de vez en cuando; apagada y escondida, ninguno
        let hace = vigilia.activa || velaFuera
        if hace && pulso == nil {
            pulso = Timer.scheduledTimer(timeInterval: 20, target: self, selector: #selector(late), userInfo: nil, repeats: true)
            pulso?.tolerance = 5
        } else if !hace { pulso?.invalidate(); pulso = nil }
    }

    @objc func late() {
        vigilia.revisar()
        refrescar()
        if velaFuera { vela?.di("Vela.pon(" + estadoVela() + ")") }
    }

    func hasta() -> String {
        guard let f = vigilia.fin else { return T("hasta que la apagues", "until you blow it out") }
        let d = DateFormatter()
        d.locale = Locale.current
        d.setLocalizedDateFormatFromTemplate("jmm")
        let hora = d.string(from: f)
        d.locale = Locale(identifier: enEspanol ? "es" : "en")
        d.dateFormat = "EEEE"
        let dia = f.timeIntervalSinceNow > 86000 ? d.string(from: f) : nil
        if !enEspanol { return "until " + (dia.map { $0 + " " } ?? "") + hora }
        return "hasta " + (dia.map { "el " + $0 + " a " } ?? "") + (hora.hasPrefix("1:") || hora.hasPrefix("01:") ? "la " : "las ") + hora
    }

    func cambio() {
        refrescar()
        if velaFuera { vela?.di("Vela.pon(" + estadoVela() + ")") }
        guard !vigilia.activa else {
            despedida = nil
            if vigilia.fin != nil { pedirPermiso() }
            return
        }
        let suya = nota, fin = T("La vela se ha consumido", "The candle has burned down")
        nota = nil
        despedida = nil
        if vigilia.ultimoFin == .bateria { avisar(T("La vela se ha apagado", "The candle went out"), T("Queda poca batería.", "Battery is low.")) }
        if vigilia.ultimoFin == .tiempo { avisar(suya ?? fin, suya == nil ? T("El Mac ya puede dormirse.", "Your Mac can sleep now.") : fin + ".") }
    }

    func avisar(_ titulo: String, _ texto: String) {
        guard ajustes.bool(forKey: "AvisaLaVela") else { return notificar(titulo, texto) }
        avisos = "vela"
        if velaFuera { vela?.di("Vela.pon(" + estadoVela(["aviso": titulo]) + ")"); return }
        despedida = titulo
        mostrar()
        tras(9) { if App.una.despedida != nil { App.una.ocultar() } }
    }

    // ---- La vela ----

    var oscuro: Bool { icono.button?.effectiveAppearance.bestMatch(from: [.aqua, .darkAqua]) == .darkAqua }

    func estadoVela(_ mas: [String: Any] = [:]) -> String {
        let cualquiera = CGEventType(rawValue: ~0)!
        var d: [String: Any] = [:]
        d["activa"] = vigilia.activa
        d["sinFin"] = vigilia.activa && vigilia.fin == nil
        d["porque"] = vigilia.ultimoFin.rawValue
        d["vela"] = ajustes.string(forKey: "Vela") ?? "clasica"
        d["quieta"] = ajustes.bool(forKey: "Quieta")
        d["minutos"] = ajustes.integer(forKey: "Minutos")
        d["estirada"] = ajustes.bool(forKey: "Estirada")
        d["oscuro"] = oscuro
        d["es"] = enEspanol
        d["h12"] = DateFormatter.dateFormat(fromTemplate: "j", options: 0, locale: Locale.current)?.contains("a") ?? false
        d["ausente"] = CGEventSource.secondsSinceLastEventType(.combinedSessionState, eventType: cualquiera) > 60
        d["fin"] = nulo(vigilia.fin.map { $0.timeIntervalSince1970 * 1000 })
        if let t = despedida { d["aviso"] = t; d["consumida"] = true }
        for (k, v) in mas { d[k] = v }
        return json(d)
    }

    func mostrar() {
        cerrarConfiguracion()
        soltar?.invalidate()
        velaFuera = true
        pedida = Date()
        refrescar()
        if let v = vela { v.di("Vela.pon(" + estadoVela(["abre": true]) + ")") } else { cargar() }
    }

    func cargar() {
        let v = Ventana(pagina: "vela.html")
        vela = v
        v.alRecibir = { [weak self] que, d in self?.deLaVela(que, d) }
    }

    /// Al acercar el ratón al icono la página se va cargando, y al pulsar ya está.
    @objc(mouseExited:) func seAleja(_ e: NSEvent) {}
    @objc(mouseEntered:) func seAcerca(_ e: NSEvent) {
        guard vela == nil else { return }
        cargar()
        soltarLuego()
    }

    /// Escondida, la página se suelta al rato para no gastar memoria.
    func soltarLuego() {
        soltar?.invalidate()
        soltar = Timer.scheduledTimer(timeInterval: 30, target: self, selector: #selector(soltarVela), userInfo: nil, repeats: false)
    }

    func ocultar() {
        guard velaFuera else { return }
        velaFuera = false
        despedida = nil
        ocultada = Date()
        vela?.di("Vela.esconde()")
        refrescar()
    }

    func deLaVela(_ que: String, _ d: [String: Any]) {
        guard let v = vela else { return }
        switch que {
        case "listo": if velaFuera { v.di("Vela.pon(" + estadoVela(["abre": true]) + ")") }
        case "mide": colocar(v, d)
        case "muestra": sacar(v)
        case "encender":
            let min = d["min"] as? Int ?? 120
            if d["guarda"] as? Bool == true { ajustes.set(min, forKey: "Minutos") }
            if d["guarda"] != nil { ajustes.set(true, forKey: "Estirada") }
            nota = nil
            if !vigilia.encender(minutos: min) { v.di("Vela.pon({ aviso: \"" + T("macOS no deja", "macOS said no") + "\" })") }
        case "apagar": vigilia.apagar()
        case "ocultar": ocultar()
        case "oculta":
            guard !velaFuera else { return }
            v.panel.orderOut(nil)
            quitarClics()
            soltarLuego()
        case "menu": menu().popUp(positioning: nil, at: NSEvent.mouseLocation, in: nil)
        case "fallo": apuntar(d["texto"] as? String ?? "?")
        default: break
        }
    }

    @objc func soltarVela() { if !velaFuera { vela?.cerrar(); vela = nil } }

    /// Justo bajo su icono, sin salirse de la pantalla.
    func colocar(_ v: Ventana, _ d: [String: Any]) {
        let ancho = d["ancho"] as? Double ?? 420, alto = d["alto"] as? Double ?? 400, centro = d["centro"] as? Double ?? 210
        let boton = icono.button?.window, pantalla = boton?.screen ?? NSScreen.main ?? NSScreen.screens[0], z = pantalla.visibleFrame
        var x = Double(boton?.frame.midX ?? z.maxX - 80)
        if x < Double(z.minX) + 1 || x > Double(pantalla.frame.maxX) { x = Double(z.maxX) - 80 }
        let borde = v === vela ? 64 : ancho - centro
        x = max(Double(z.minX) + centro - (v === vela ? 80 : 0), min(Double(z.maxX) - borde, x))
        v.panel.setFrame(NSRect(x: x - centro, y: Double(z.maxY) - alto, width: ancho, height: alto), display: true)
    }

    func sacar(_ v: Ventana) {
        if v === vela { tardo = Int(Date().timeIntervalSince(pedida) * 1000) }
        v.panel.orderFrontRegardless()
        if despedida == nil {           // si sale sola a avisar, no le quita el teclado a nadie
            v.panel.makeKey()
            v.panel.makeFirstResponder(v.web)
        }
        // Un clic en cualquier otra app la esconde
        if clics == nil {
            clics = NSEvent.addGlobalMonitorForEvents(matching: [.leftMouseDown, .rightMouseDown]) { _ in
                MainActor.assumeIsolated { App.una.ocultar(); App.una.cerrarConfiguracion() }
            }
        }
    }

    func quitarClics() {
        if let c = clics, vela?.panel.isVisible != true, configuracion == nil { NSEvent.removeMonitor(c); clics = nil }
    }

    // ---- La configuración ----

    @objc func configurar() {
        ocultar()
        if configuracion != nil { return }
        let c = Ventana(pagina: "ajustes.html")
        configuracion = c
        c.alRecibir = { [weak self, weak c] que, d in
            guard let s = self, let c = c else { return }
            switch que {
            case "listo":
                let alto = Double(NSScreen.main?.visibleFrame.height ?? 900), suya = s.ajustes.string(forKey: "Vela") ?? "clasica"
                c.di("Ajustes.pon(" + json(["vela": suya, "quieta": s.ajustes.bool(forKey: "Quieta"), "es": enEspanol, "alto": alto]) + ")")
            case "mide": s.colocar(c, d)
            case "muestra": s.sacar(c)
            case "vela": s.ajustes.set(d["id"] as? String, forKey: "Vela")
            case "llama": s.ajustes.set(d["si"] as? Bool == false, forKey: "Quieta")
            case "ocultar": s.cerrarConfiguracion()
            case "fallo": s.apuntar(d["texto"] as? String ?? "?")
            default: break
            }
        }
    }

    func cerrarConfiguracion() {
        guard let c = configuracion else { return }
        configuracion = nil
        quitarClics()
        tras(0) { c.cerrar() }
    }

    func apuntar(_ t: String) { ultimoFallo = t; NSLog("En vela: %@", t) }

    // ---- Órdenes desde fuera ----

    func responder(_ orden: String) -> String {
        let p = orden.split(separator: " ", maxSplits: 2).map(String.init), que = p.first ?? "estado", si = p.count > 1 && p[1] == "si"
        switch que {
        case "estado": break
        case "encender":
            guard p.count > 1, let min = Int(p[1]), min > 0 else { return json(["ok": false, "error": "faltan los minutos"]) }
            nota = p.count > 2 && min < siempre ? p[2] : nil
            guard vigilia.encender(minutos: min) else { return json(["ok": false, "error": "macOS no ha aceptado la petición"]) }
        case "apagar": nota = nil; vigilia.apagar()
        case "pantalla": vigilia.pantalla = si; ajustes.set(si, forKey: "Pantalla")
        case "inicio": Arranque.poner(si)
        case "llama": ajustes.set(!si, forKey: "Quieta"); late()
        case "vela": if p.count > 1 { ajustes.set(p[1], forKey: "Vela") }; late()
        case "muestra": mostrar()
        case "esconde": ocultar()
        case "configuracion": configurar()
        case "escena":              // para las pruebas: lo que se ve ahora mismo
            guard let v = configuracion ?? vela, p.count > 1 else { return json(["ok": false, "error": "no hay nada a la vista"]) }
            v.foto(URL(fileURLWithPath: String(orden.dropFirst(7)))) { f in if let f { App.una.apuntar(f) } }
        case "salir": tras(0.1) { NSApp.terminate(nil) }
        default: return json(["ok": false, "error": "orden desconocida: " + que])
        }
        return estado()
    }

    func estado() -> String {
        let f = DateFormatter()
        f.locale = Locale(identifier: "en_US_POSIX")
        f.dateFormat = "yyyy-MM-dd'T'HH:mm:ss"
        var d: [String: Any] = ["ok": true, "version": versionApp]
        d["proceso"] = Int(getpid())
        d["encendida"] = vigilia.activa
        d["sin_hora"] = vigilia.activa && vigilia.fin == nil
        d["minutos"] = nulo(vigilia.fin == nil ? nil : Int((vigilia.restante / 60).rounded(.up)))
        d["hasta"] = nulo(vigilia.fin.map { f.string(from: $0) })
        d["aviso"] = nulo(nota)
        d["vela"] = ajustes.string(forKey: "Vela") ?? "clasica"
        d["pantalla"] = vigilia.pantalla
        d["inicio"] = Arranque.puesto
        d["a_la_vista"] = vela?.panel.isVisible ?? false
        d["avisos"] = nulo(avisos)
        d["tardo_ms"] = nulo(tardo)
        d["ultimo_fallo"] = nulo(ultimoFallo)
        return json(d)
    }
}

// MARK: - Llamada con una orden

func preguntar(_ linea: String) -> String? {
    guard let p = CFMessagePortCreateRemote(nil, identidad as CFString) else { return nil }
    var r: Unmanaged<CFData>?
    guard CFMessagePortSendRequest(p, 0, Data(linea.utf8) as CFData, 2, 5, CFRunLoopMode.defaultMode.rawValue, &r) == Int32(kCFMessagePortSuccess), let d = r?.takeRetainedValue() else { return nil }
    return String(decoding: d as Data, as: UTF8.self)
}

func acabar(_ r: String) -> Never {
    print(r)
    exit(r.contains("\"ok\":true") ? 0 : 1)
}

func fallar(_ t: String) -> Never { acabar(json(["ok": false, "error": t])) }

/// 45m, 3h, 1h30, 2d... en minutos. Un número sin letra solo vale detrás de las horas.
func enMinutos(_ t: String) -> Int? {
    guard let e = try? NSRegularExpression(pattern: "^(?:(\\d{1,4})d[a-zí]*)?(?:(\\d{1,4})h[a-z]*)?(?:(\\d{1,5})(m[a-z]*)?)?$", options: .caseInsensitive),
        let m = e.firstMatch(in: t, range: NSRange(t.startIndex..., in: t)) else { return nil }
    func g(_ i: Int) -> String? { Range(m.range(at: i), in: t).map { String(t[$0]) } }
    if g(3) != nil && g(4) == nil && g(2) == nil { return nil }
    func n(_ i: Int) -> Int { Int(g(i) ?? "") ?? 0 }
    let total: Int = n(1) * 1440 + n(2) * 60 + n(3)
    return total > 0 ? total : nil
}

@MainActor enum Orden {
    static var ventana: Ventana?

    static func hacer(_ args: [String]) {
        let que = args[0], resto = Array(args.dropFirst())
        switch que {
        case "estado", "apagar", "salir":
            acabar(preguntar(que) ?? json(["ok": true, "abierta": false, "encendida": false]))
        case "encender":
            var trozos = resto, dura = ""
            if trozos.first == "siempre" { enviar("encender \(siempre)") }
            while let t = trozos.first, t.first?.isNumber == true, enMinutos(dura + t) != nil { dura += t; trozos.removeFirst() }
            guard let min = enMinutos(dura) else { fallar("duración: 45m, 3h, 1h30, 2d... o siempre") }
            enviar("encender \(min) " + trozos.joined(separator: " "))
        case "pantalla", "inicio", "llama":
            guard let v = resto.first, ["si", "no"].contains(v) else { fallar(que + " necesita si o no") }
            enviar(que + " " + v)
        case "muestra", "esconde", "configuracion", "escena": enviar(args.joined(separator: " "))
        case "velas":
            enPagina(nil) { v in
                v.web.evaluateJavaScript("ES = \(enEspanol); JSON.stringify({ ok: true, velas: VELAS.filter(v => v.casa || v.mia).map(v => T(v.n, v.en)), fuera_del_menu: VELAS.filter(v => !v.casa && !v.mia).map(v => T(v.n, v.en)), fallos: FALLOS })") { r, _ in acabar(r as? String ?? json(["ok": false])) }
            }
        case "vela":
            guard !resto.isEmpty else { fallar("vela necesita un nombre") }
            buscar(resto.joined(separator: " "), nil) { id in enviar("vela " + id) }
        case "anadir":
            let de = URL(fileURLWithPath: resto.joined(separator: " "))
            guard de.pathExtension == "js", let codigo = try? Data(contentsOf: de) else { fallar("no existe \(de.path), o no es un .js") }
            buscar(nil, de) { id in
                do {
                    try FileManager.default.createDirectory(at: carpetaMias, withIntermediateDirectories: true)
                    try codigo.write(to: carpetaMias.appendingPathComponent(de.lastPathComponent))
                } catch { fallar(error.localizedDescription) }
                enviar("vela " + id)
            }
        case "quitar":
            let n = resto.joined(separator: " "), u = carpetaMias.appendingPathComponent(n.hasSuffix(".js") ? n : n + ".js")
            guard (try? FileManager.default.removeItem(at: u)) != nil else { fallar("no hay ninguna vela a medida en " + u.path) }
            enviar("vela clasica")
        case "retrato":             // retrato <nombre | archivo.js | todas> <foto.png>
            guard resto.count > 1 else { fallar("retrato necesita una vela y dónde guardar la foto") }
            let q = resto.dropLast().joined(separator: " "), foto = URL(fileURLWithPath: resto.last!), js = q.hasSuffix(".js") ? URL(fileURLWithPath: q) : nil
            if let j = js, !FileManager.default.fileExists(atPath: j.path) { fallar("no existe " + j.path) }
            let hacer: @MainActor (String) -> Void = { id in
                guard let v = ventana else { return }
                v.alRecibir = { que, d in
                    if que == "fallo" { fallar(d["texto"] as? String ?? "?") }
                    if que == "mide" { v.panel.setContentSize(NSSize(width: d["ancho"] as? Double ?? 800, height: d["alto"] as? Double ?? 600)) }
                    if que == "muestra" {
                        tras(0.4) {
                            v.foto(foto) { f in
                                if let f { fallar(f) }
                                acabar(json(["ok": true, "foto": foto.path]))
                            }
                        }
                    }
                }
                v.di("Retrato.pon(\"" + id + "\")")
            }
            if q == "todas" { enPagina(nil) { _ in hacer("") } } else { buscar(js == nil ? q : nil, js) { id in hacer(id) } }
        default: fallar("orden desconocida: " + que)
        }
    }

    /// Abre la página de los retratos fuera de la pantalla, para usar las velas sin tocar la app.
    static func enPagina(_ extra: URL?, _ luego: @escaping @MainActor (Ventana) -> Void) {
        NSApplication.shared.setActivationPolicy(.accessory)
        let v = Ventana(pagina: "retrato.html", extra: extra)
        ventana = v
        v.panel.setFrameOrigin(NSPoint(x: -9000, y: -9000))
        v.panel.orderFrontRegardless()
        v.alRecibir = { que, d in if que == "listo" { luego(v) } else if que == "fallo" { fallar(d["texto"] as? String ?? "?") } }
        tras(25) { fallar("la página de las velas no responde") }
        NSApplication.shared.run()
    }

    /// El identificador de la vela que se llama así, o de la que trae ese archivo.
    static func buscar(_ nombre: String?, _ archivo: URL?, _ luego: @escaping @MainActor (String) -> Void) {
        enPagina(archivo) { v in
            let q = archivo == nil ? "cual(" + json(["n": nombre ?? ""]) + ".n)?.id" : "nuevas.length && !FALLOS.some(f => f.startsWith(" + json(["n": archivo!.lastPathComponent]) + ".n)) ? nuevas[nuevas.length - 1] : null"
            v.web.evaluateJavaScript("JSON.stringify({ id: (" + q + ") || null, fallos: FALLOS.join('; ') })") { r, _ in
                let d = (r as? String).flatMap { try? JSONSerialization.jsonObject(with: Data($0.utf8)) as? [String: Any] } ?? [:]
                guard let id = d["id"] as? String else { fallar(archivo == nil ? "no hay ninguna vela que se llame " + (nombre ?? "") : (d["fallos"] as? String ?? "") + " (la última vela debe llamar a nueva({...}))") }
                luego(id)
            }
        }
    }

    /// Le pasa la orden a la app. Si no está abierta, la abre.
    static func enviar(_ linea: String) -> Never {
        if let r = preguntar(linea) { acabar(r) }
        let p = Process()
        p.executableURL = URL(fileURLWithPath: "/usr/bin/open")
        p.arguments = ["-g", "-n", Bundle.main.bundlePath, "--args", "--oculta"]
        do { try p.run() } catch { fallar(error.localizedDescription) }
        for _ in 0..<60 {
            usleep(250_000)
            if let r = preguntar(linea) { acabar(r) }
        }
        fallar("En vela no responde")
    }
}

@main struct Principal {
    @MainActor static func main() {
        let args = CommandLine.arguments.dropFirst().filter { !$0.hasPrefix("-psn") && $0 != "--oculta" }
        if let a = args.first, !a.hasPrefix("-") { Orden.hacer(Array(args)); return }
        let app = NSApplication.shared
        App.una.oculta = CommandLine.arguments.contains("--oculta")
        app.delegate = App.una
        app.setActivationPolicy(.accessory)
        app.run()
    }
}
