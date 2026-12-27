import AuthenticationServices
import UIKit
import WebKit

// Beantwortet die Nachrichten der Seite. Der Vertrag steht in app/BRUECKE.md
@MainActor
final class Bruecke: NSObject, WKScriptMessageHandler, WKScriptMessageHandlerWithReply, ASWebAuthenticationPresentationContextProviding, UIDocumentPickerDelegate {
    typealias Antwort = @MainActor @Sendable (Any?, String?) -> Void
    weak var ansicht: Ansicht?
    let midi = Midi(), dateien: Webdateien
    private var web: WKWebView? { ansicht?.web }
    private var anmeldung: ASWebAuthenticationSession?, auswahl: Antwort?
    private weak var keyboards: Keyboards?
    private var sammlung: (datei: URL, griff: FileHandle, name: String, erster: Int, letzter: Int)?
    private var takt = mach_timebase_info_data_t(), versatz: Double?

    init(_ dateien: Webdateien) {
        self.dateien = dateien
        super.init()
        mach_timebase_info(&takt)
        midi.beiPorts = { [weak self] l in
            self?.ereignis("midi.ports", l.map { ["id": $0.id, "name": $0.name, "art": $0.art] })
            self?.keyboards?.neu()
        }
        midi.beiDaten = { [weak self] l in self?.gespielt(l) }
    }

    // ---------- Hülle an Seite ----------
    func ereignis(_ was: String, _ wert: Any? = nil) { web?.evaluateJavaScript("window.onnoEreignis&&window.onnoEreignis(\(json(was)),\(json(wert)))", completionHandler: nil) }
    private func antworte(_ nr: Int, _ gut: Bool, _ wert: Any? = nil) { web?.evaluateJavaScript("window.onnoAntwort&&window.onnoAntwort(\(nr),\(gut),\(json(wert)))", completionHandler: nil) }

    // Die Seite ist weg oder neu: Was sie angefangen hat, gilt nicht mehr
    func vonVorn() {
        UIApplication.shared.isIdleTimerDisabled = false
        try? sammlung?.griff.close(); sammlung = nil; versatz = nil
        auswahl?([], nil); auswahl = nil
        anmeldung?.cancel(); anmeldung = nil
    }

    // ---------- Seite an Hülle ----------
    private func darf(_ m: WKScriptMessage) -> Bool { m.webView === web && m.frameInfo.isMainFrame && Werte.eigen(m.frameInfo.securityOrigin) }

    func userContentController(_ c: WKUserContentController, didReceive m: WKScriptMessage) {
        guard darf(m), let t = m.body as? String, let a = try? JSONSerialization.jsonObject(with: Data(t.utf8)) as? [String: Any], let was = a["was"] as? String else { return }
        let nr = a["nr"] as? Int ?? 0, text = { (k: String) in a[k] as? String ?? "" }
        switch was {
        case "info": antworte(nr, true, ["system": "ios", "fassung": Werte.fassung, "geraet": Self.geraet, "midi": true])
        case "speichern": speichere(nr, a)
        case "teilen":
            guard let u = URL(string: text("adresse")), u.scheme == "https" else { antworte(nr, false, ["gut": false]); return }
            ansicht?.teile(text("text").isEmpty ? [u] : [text("text"), u], titel: text("titel")) { [weak self] ja in self?.antworte(nr, true, ["gut": ja]) }
        case "oeffne":
            guard let u = URL(string: text("adresse")), ["https", "mailto"].contains(u.scheme?.lowercased()) else { antworte(nr, false, ["gut": false]); return }
            UIApplication.shared.open(u) { [weak self] ja in self?.antworte(nr, true, ["gut": ja]) }
        case "anmelden": melde(nr, text("adresse"))
        case "wach": UIApplication.shared.isIdleTimerDisabled = a["an"] as? Bool ?? false; antworte(nr, true)
        case "midi.auf": let ja = midi.auf(); stelleUhr(); antworte(nr, ja, ["gut": ja])
        case "midi.sende": let ja = midi.sende(text("port"), (a["daten"] as? [Int] ?? []).map { UInt8(truncatingIfNeeded: $0) }); if nr > 0 { antworte(nr, ja) }
        case "bluetooth": zeigeKeyboards(); antworte(nr, true)
        case "fertig": ansicht?.startbildWeg(); antworte(nr, true)
        default: antworte(nr, false)
        }
    }
    // Der zweite Weg gehört der Nachhilfe (Nachhilfe.swift)
    func userContentController(_ c: WKUserContentController, didReceive m: WKScriptMessage, replyHandler antwort: @escaping @MainActor @Sendable (Any?, String?) -> Void) {
        guard darf(m), let a = m.body as? [String: Any] else { antwort(nil, "nein"); return }
        switch a["was"] as? String {
        case "dateien": waehle(a["mehrere"] as? Bool ?? false, antwort)
        #if DEBUG
        case "stand": Pruefhilfe.stand(a["text"] as? String ?? ""); antwort(true, nil)
        case "probedatei":
            if let z = try? Ablage.platz(a["name"] as? String ?? ""), let d = Data(base64Encoded: a["daten"] as? String ?? ""), (try? d.write(to: z)) != nil { ansicht?.oeffne([z]) }
            antwort(true, nil)
        case "probeblick": antwort(Teilen.verlauf, nil); Teilen.verlauf = []
        case "probeweg": ansicht?.dismiss(animated: true); antwort(true, nil)
        case "probeabsturz": antwort(true, nil); web?.perform(NSSelectorFromString("_killWebContentProcessAndResetState"))
        case "probekeyboard": antwort(Int(midi.probekeyboard()), nil)
        case "probeton": antwort(Int(midi.probeton((a["worte"] as? [Int] ?? []).map { UInt32(truncatingIfNeeded: $0) })), nil)
        #endif
        default: antwort(nil, "unbekannt")
        }
    }

    static let geraet: String = {
        var u = utsname(); uname(&u)
        let m = withUnsafeBytes(of: &u.machine) { String(decoding: $0.prefix { $0 != 0 }, as: UTF8.self) }
        return m + ", " + UIDevice.current.systemName + " " + UIDevice.current.systemVersion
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
            ansicht?.teile([f], titel: name) { [weak self] ja in self?.antworte(nr, true, ["gut": ja]); try? FileManager.default.removeItem(at: f.deletingLastPathComponent()) }
        } catch {
            try? sammlung?.griff.close(); sammlung = nil
            antworte(nr, false, ["gut": false])
        }
    }
    private func waehle(_ mehrere: Bool, _ antwort: @escaping Antwort) {
        guard auswahl == nil, let ansicht else { antwort([], nil); return }
        let p = UIDocumentPickerViewController(forOpeningContentTypes: [.item], asCopy: true)
        p.allowsMultipleSelection = mehrere; p.delegate = self
        auswahl = antwort
        ansicht.zeige(p)
    }
    func documentPicker(_ p: UIDocumentPickerViewController, didPickDocumentsAt l: [URL]) {
        auswahl?(l.map { ["name": $0.lastPathComponent, "art": Lieferung.art($0.lastPathComponent), "adresse": dateien.gast($0)] }, nil); auswahl = nil
    }
    func documentPickerWasCancelled(_ p: UIDocumentPickerViewController) { auswahl?([], nil); auswahl = nil }

    // ---------- Anmelden ----------
    private func melde(_ nr: Int, _ adresse: String) {
        guard let u = URL(string: adresse), u.scheme == "https" else { antworte(nr, false); return }
        anmeldung?.cancel()
        let s = ASWebAuthenticationSession(url: u, callbackURLScheme: Werte.rueckkehr) { [weak self] z, _ in DispatchQueue.main.async { self?.antworte(nr, true, z?.absoluteString) } }
        s.presentationContextProvider = self
        anmeldung = s
        if !s.start() { anmeldung = nil; antworte(nr, false) }
    }
    func presentationAnchor(for s: ASWebAuthenticationSession) -> ASPresentationAnchor { ansicht?.view.window ?? ASPresentationAnchor() }

    // ---------- Keyboards ----------
    func zeigeKeyboards() {
        guard keyboards == nil, let ansicht else { return }
        _ = midi.auf()
        let k = Keyboards(midi), n = UINavigationController(rootViewController: k)
        keyboards = k
        n.modalPresentationStyle = .formSheet
        ansicht.zeige(n)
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
