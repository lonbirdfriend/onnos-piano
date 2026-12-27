import AppKit
import AuthenticationServices
import CoreAudioKit
import WebKit

// Beantwortet die Nachrichten der Seite, wie app/ios/App/Bruecke.swift. Der Vertrag steht in app/BRUECKE.md
@MainActor
final class Bruecke: NSObject, WKScriptMessageHandler, WKScriptMessageHandlerWithReply, ASWebAuthenticationPresentationContextProviding {
    weak var ansicht: Ansicht?
    private let midi = Midi(), dateien: Webdateien
    private var web: WKWebView? { ansicht?.web }
    private var anmeldung: ASWebAuthenticationSession?, bluetooth: CABTLEMIDIWindowController?, weitergabe: Weitergabe?, wach: (any NSObjectProtocol)?
    private var sammlung: (datei: URL, griff: FileHandle, name: String, erster: Int, letzter: Int)?
    private var takt = mach_timebase_info_data_t(), versatz: Double?

    init(_ dateien: Webdateien) {
        self.dateien = dateien
        super.init()
        mach_timebase_info(&takt)
        midi.beiPorts = { [weak self] l in self?.ereignis("midi.ports", l.map { ["id": $0.id, "name": $0.name, "art": $0.art] }) }
        midi.beiDaten = { [weak self] l in self?.gespielt(l) }
    }

    // ---------- Hülle an Seite ----------
    func ereignis(_ was: String, _ wert: Any? = nil) { web?.evaluateJavaScript("window.onnoEreignis&&window.onnoEreignis(\(json(was)),\(json(wert)))", completionHandler: nil) }
    private func antworte(_ nr: Int, _ gut: Bool, _ wert: Any? = nil) { web?.evaluateJavaScript("window.onnoAntwort&&window.onnoAntwort(\(nr),\(gut),\(json(wert)))", completionHandler: nil) }

    // Die Seite ist weg oder neu: Was sie angefangen hat, gilt nicht mehr
    func vonVorn() {
        halteWach(false)
        try? sammlung?.griff.close()
        sammlung = nil; versatz = nil; weitergabe = nil
        anmeldung?.cancel(); anmeldung = nil
    }

    // ---------- Seite an Hülle ----------
    private func darf(_ m: WKScriptMessage) -> Bool { m.webView === web && m.frameInfo.isMainFrame && Werte.eigen(m.frameInfo.securityOrigin) }

    func userContentController(_ c: WKUserContentController, didReceive m: WKScriptMessage) {
        guard darf(m), let t = m.body as? String, let a = try? JSONSerialization.jsonObject(with: Data(t.utf8)) as? [String: Any], let was = a["was"] as? String else { return }
        let nr = a["nr"] as? Int ?? 0, text = { (k: String) in a[k] as? String ?? "" }
        switch was {
        case "info": antworte(nr, true, ["system": "mac", "fassung": Werte.fassung, "geraet": Self.geraet, "midi": true] as [String: Any])
        case "speichern": speichere(nr, a)
        case "teilen":
            guard let u = URL(string: text("adresse")), u.scheme == "https" else { antworte(nr, false, ["gut": false]); return }
            teile(text("text").isEmpty ? [u] : [text("text"), u]) { [weak self] ja in self?.antworte(nr, true, ["gut": ja]) }
        case "oeffne":
            guard let u = URL(string: text("adresse")), ["https", "mailto"].contains(u.scheme?.lowercased() ?? "") else { antworte(nr, false, ["gut": false]); return }
            antworte(nr, true, ["gut": NSWorkspace.shared.open(u)])
        case "anmelden": melde(nr, text("adresse"))
        case "wach": halteWach(a["an"] as? Bool ?? false); antworte(nr, true)
        case "vollbild": ansicht?.vollbild(a["an"] as? Bool ?? false); antworte(nr, true)
        case "midi.auf": let ja = midi.auf(); stelleUhr(); antworte(nr, ja, ["gut": ja])
        case "midi.sende": let ja = midi.sende(text("port"), (a["daten"] as? [Int] ?? []).map { UInt8(truncatingIfNeeded: $0) }); if nr > 0 { antworte(nr, ja) }
        case "bluetooth": zeigeBluetooth(); antworte(nr, true)
        case "fertig":
            ansicht?.startbildWeg(); antworte(nr, true)
            FileHandle.standardError.write(Data("Klavier bereit\n".utf8)) // darauf wartet der Ablauf auf GitHub
        // Nicht gleich hier: Beenden wartet auf die Seite, und die steckt noch in dieser Nachricht
        case "beenden": NSApplication.shared.perform(#selector(NSApplication.terminate(_:)), with: nil, afterDelay: 0)
        default: antworte(nr, false)
        }
    }
    // Der zweite Weg gehört der Seitenhilfe (Seitenhilfe.swift)
    func userContentController(_ c: WKUserContentController, didReceive m: WKScriptMessage, replyHandler antwort: @escaping @MainActor @Sendable (Any?, String?) -> Void) {
        guard darf(m), let a = m.body as? [String: Any] else { antwort(nil, "nein"); return }
        switch a["was"] as? String ?? "" {
        case "dateien":
            guard let ansicht else { antwort([Any](), nil); return }
            ansicht.waehle(mehrere: a["mehrere"] as? Bool ?? false) { [weak self] l in
                guard let self else { antwort([Any](), nil); return }
                antwort(l.map { ["name": $0.lastPathComponent, "art": Lieferung.art($0.lastPathComponent), "adresse": self.dateien.gast($0)] }, nil)
            }
        #if PRUEFUNG
        case "stand": Pruefhilfe.stand(a["text"] as? String ?? ""); antwort(true, nil)
        case "bild": if let web { Pruefhilfe.bild(web, a["text"] as? String ?? "") { antwort(true, nil) } } else { antwort(nil, "keine Seite") }
        #endif
        default: antwort(nil, "unbekannt")
        }
    }

    static let geraet: String = {
        var n = 0
        sysctlbyname("hw.model", nil, &n, nil, 0)
        var b = [UInt8](repeating: 0, count: max(1, n))
        sysctlbyname("hw.model", &b, &n, nil, 0)
        let v = ProcessInfo.processInfo.operatingSystemVersion
        return String(decoding: b.prefix(while: { $0 != 0 }), as: UTF8.self) + ", macOS \(v.majorVersion).\(v.minorVersion).\(v.patchVersion)"
    }()

    // ---------- Dateien ----------
    // Kommt in Teilen, gezählt ab 0 oder ab 1. Geantwortet wird nach dem letzten
    private func speichere(_ nr: Int, _ a: [String: Any]) {
        let name = Ablage.sauber(a["name"] as? String ?? ""), teil = a["teil"] as? Int ?? 0, teile = max(1, a["teile"] as? Int ?? 1)
        do {
            guard let d = Data(base64Encoded: a["daten"] as? String ?? "") else { throw CocoaError(.fileReadCorruptFile) }
            if sammlung == nil || sammlung!.name != name || teil != sammlung!.letzter + 1 {
                try? sammlung?.griff.close(); sammlung = nil
                guard teil <= 1 else { throw CocoaError(.fileReadCorruptFile) }
                let f = try Ablage.platz(name); try Data().write(to: f)
                sammlung = (f, try FileHandle(forWritingTo: f), name, teil, teil)
            }
            try sammlung!.griff.write(contentsOf: d); sammlung!.letzter = teil
            guard teil - sammlung!.erster >= teile - 1 else { return }
            let f = sammlung!.datei; try sammlung!.griff.close(); sammlung = nil
            #if PRUEFUNG
            if Pruefhilfe.gesichert(f) { antworte(nr, true, ["gut": true]); return }
            #endif
            guard let ansicht else { return }
            ansicht.sichereAls(f, name) { [weak self] ja in self?.antworte(nr, true, ["gut": ja]); try? FileManager.default.removeItem(at: f.deletingLastPathComponent()) }
        } catch {
            try? sammlung?.griff.close(); sammlung = nil
            antworte(nr, false, ["gut": false])
        }
    }

    // ---------- Teilen, wach bleiben ----------
    private func teile(_ dinge: [Any], _ fertig: @escaping (Bool) -> Void) {
        guard let web else { fertig(false); return }
        weitergabe?.antworte(false)
        let w = Weitergabe(dinge, fertig)
        weitergabe = w
        w.zeige(in: web)
    }
    // Ein Klick daneben macht die Auswahl zu. Meldet sich das System dann nicht, war es ein Abbruch
    func geklickt() {
        guard let w = weitergabe else { return }
        DispatchQueue.main.asyncAfter(deadline: .now() + 1) { w.antworte(false) }
    }
    private func halteWach(_ an: Bool) {
        if an, wach == nil { wach = ProcessInfo.processInfo.beginActivity(options: [.userInitiated, .idleDisplaySleepDisabled], reason: "Es wird Klavier gespielt") }
        if !an, let w = wach { ProcessInfo.processInfo.endActivity(w); wach = nil }
    }

    // ---------- Anmelden ----------
    private func melde(_ nr: Int, _ adresse: String) {
        guard let u = URL(string: adresse), u.scheme == "https" else { antworte(nr, false); return }
        anmeldung?.cancel()
        let s = ASWebAuthenticationSession(url: u, callbackURLScheme: Werte.rueckkehr) { [weak self] z, _ in DispatchQueue.main.async { self?.antworte(nr, true, z?.absoluteString) } }
        s.presentationContextProvider = self
        anmeldung = s
        if !s.start() { anmeldung = nil; antworte(nr, false) }
    }
    func presentationAnchor(for s: ASWebAuthenticationSession) -> ASPresentationAnchor { ansicht?.fenster ?? ASPresentationAnchor() }

    // ---------- Keyboards ----------
    // Das Fenster des Systems. USB braucht keins, Netzwerk-MIDI stellt man auf dem Mac im Audio-MIDI-Setup ein
    func zeigeBluetooth() {
        _ = midi.auf()
        let f = bluetooth ?? CABTLEMIDIWindowController()
        bluetooth = f
        f.showWindow(nil)
        f.window?.makeKeyAndOrderFront(nil)
    }
    private func ms(_ t: UInt64) -> Double { Double(t) * Double(takt.numer) / Double(takt.denom) / 1e6 }
    // CoreMIDI zählt seit dem Einschalten, die Seite seit dem Laden. Fragt so lange, bis eine Antwort schnell genug kam
    func stelleUhr(_ noch: Int = 6) {
        let ab = mach_absolute_time()
        web?.evaluateJavaScript("performance.now()") { [weak self] w, _ in
            guard let self, let p = w as? Double else { return }
            let bis = mach_absolute_time(), dauer = self.ms(bis) - self.ms(ab)
            if dauer < 8 || self.versatz == nil || noch == 0 { self.versatz = p - self.ms(ab) - dauer / 2 }
            if dauer >= 8, noch > 0 { DispatchQueue.main.asyncAfter(deadline: .now() + 0.3) { self.stelleUhr(noch - 1) } }
        }
    }
    private func gespielt(_ l: [(port: String, zeit: UInt64, bytes: [UInt8])]) {
        let t = l.map { e -> String in
            let z = e.zeit == 0 || versatz == nil ? 0 : max(0, ms(e.zeit) + versatz!)
            return "f('midi.daten',[\(json(e.port)),\(String(format: "%.2f", z)),\(e.bytes)]);"
        }
        web?.evaluateJavaScript("(f=>{if(f){\(t.joined())}})(window.onnoEreignis)", completionHandler: nil)
    }
}

// Die Teilen-Auswahl des Systems. Die Antwort kommt immer, genau einmal
@MainActor
final class Weitergabe: NSObject, NSSharingServicePickerDelegate {
    private let wahl: NSSharingServicePicker
    private var fertig: ((Bool) -> Void)?

    init(_ dinge: [Any], _ fertig: @escaping (Bool) -> Void) {
        wahl = NSSharingServicePicker(items: dinge)
        self.fertig = fertig
        super.init()
        wahl.delegate = self
    }
    func zeige(in v: NSView) {
        let m = v.window.map { v.convert($0.mouseLocationOutsideOfEventStream, from: nil) } ?? .zero, p = v.bounds.contains(m) ? m : NSPoint(x: v.bounds.midX, y: v.bounds.midY)
        wahl.show(relativeTo: NSRect(x: p.x - 1, y: p.y - 1, width: 2, height: 2), of: v, preferredEdge: .minY)
    }
    func antworte(_ ja: Bool) { let f = fertig; fertig = nil; f?(ja) }
    func sharingServicePicker(_ p: NSSharingServicePicker, didChoose d: NSSharingService?) { antworte(d != nil) }
}
