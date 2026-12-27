import AppKit
import WebKit

// Kürzel, die auf dem Mac dem System gehören, kommen vor der Seite dran. Alles andere bekommt sie zuerst, sonst ginge im Studio kein Cmd+C
final class Web: WKWebView {
    private static let eigene: Set<String> = ["q", "h", "m", "w", "o"]
    override func performKeyEquivalent(with e: NSEvent) -> Bool {
        let m = e.modifierFlags.intersection([.command, .control, .option, .shift]), t = e.charactersIgnoringModifiers?.lowercased() ?? ""
        let gehoert = Self.eigene.contains(t) && (m == .command || m == [.command, .option]) || t == "f" && m == [.command, .control]
        if gehoert, NSApplication.shared.mainMenu?.performKeyEquivalent(with: e) == true { return true }
        return super.performKeyEquivalent(with: e)
    }
    // „Neu laden“ würfe das laufende Lied weg
    override func willOpenMenu(_ menu: NSMenu, with e: NSEvent) {
        super.willOpenMenu(menu, with: e)
        for p in menu.items where p.identifier?.rawValue == "WKMenuItemIdentifierReload" { menu.removeItem(p) }
    }
}

// Das Fenster mit der Seite, darüber beim Start kurz Onno
@MainActor
final class Ansicht: NSObject, NSWindowDelegate {
    let fenster: NSWindow
    private(set) var web: Web!
    private let dateien = Webdateien(), startbild = NSView()
    private lazy var bruecke = Bruecke(dateien)
    private var abstuerze: [Date] = [], geladenes: [WKDownload: URL] = [:], danach: [String] = [], seiteDa = false, gesichert: (() -> Void)?, waechter: Any?

    // ---------- Aufbau ----------
    init(_ titel: String) {
        let platz = NSScreen.main?.visibleFrame.size ?? NSSize(width: 1280, height: 800)
        fenster = NSWindow(contentRect: NSRect(x: 0, y: 0, width: min(1280, platz.width * 0.92), height: min(800, platz.height * 0.88)), styleMask: [.titled, .closable, .miniaturizable, .resizable], backing: .buffered, defer: false)
        super.init()
        fenster.isReleasedWhenClosed = false
        fenster.isRestorable = false
        fenster.title = titel
        fenster.appearance = NSAppearance(named: .darkAqua)
        fenster.backgroundColor = Farbe.nacht
        fenster.titlebarAppearsTransparent = true
        fenster.contentMinSize = NSSize(width: 720, height: 440)
        fenster.collectionBehavior.insert(.fullScreenPrimary)
        fenster.delegate = self
        bruecke.ansicht = self

        let c = WKWebViewConfiguration()
        c.setURLSchemeHandler(dateien, forURLScheme: Werte.schema)
        c.mediaTypesRequiringUserActionForPlayback = []
        if #available(macOS 14.0, *) { c.preferences.inactiveSchedulingPolicy = .none }
        c.userContentController.add(bruecke, name: "onno")
        c.userContentController.addScriptMessageHandler(bruecke, contentWorld: .page, name: "mac")
        c.userContentController.addUserScript(WKUserScript(source: Seitenhilfe.skript, injectionTime: .atDocumentStart, forMainFrameOnly: true))

        let grund = NSView(frame: NSRect(origin: .zero, size: fenster.contentLayoutRect.size))
        grund.wantsLayer = true
        web = Web(frame: grund.bounds, configuration: c)
        web.autoresizingMask = [.width, .height]
        web.underPageBackgroundColor = Farbe.nacht
        web.allowsLinkPreview = false
        web.navigationDelegate = self
        web.uiDelegate = self
        #if PRUEFUNG
        web.isInspectable = true
        #endif
        grund.addSubview(web)
        fenster.contentView = grund
        startbild.wantsLayer = true
        startbild.layer?.backgroundColor = Farbe.nacht.cgColor
        startbild.autoresizingMask = [.width, .height]
        if let onno = NSImage(contentsOf: (Bundle.main.resourceURL ?? Bundle.main.bundleURL).appendingPathComponent("web/bild/onno-steht.svg")) {
            let b = NSImageView(image: onno)
            b.imageScaling = .scaleProportionallyUpOrDown
            b.translatesAutoresizingMaskIntoConstraints = false
            startbild.addSubview(b)
            NSLayoutConstraint.activate([b.centerXAnchor.constraint(equalTo: startbild.centerXAnchor), b.centerYAnchor.constraint(equalTo: startbild.centerYAnchor), b.widthAnchor.constraint(equalToConstant: 180), b.heightAnchor.constraint(equalToConstant: 180)])
        }
        zeigeStartbild()
        laden()

        // Solange Cmd gedrückt ist, verschluckt AppKit das Loslassen der anderen Tasten. Die Seite hielte sie dann für immer noch gedrückt
        waechter = NSEvent.addLocalMonitorForEvents(matching: [.keyUp, .leftMouseDown]) { [weak self] e in
            guard let self, e.window === self.fenster else { return e }
            if e.type == .leftMouseDown { self.bruecke.geklickt(); return e }
            guard e.modifierFlags.contains(.command) else { return e }
            self.fenster.sendEvent(e)
            return nil
        }
    }
    func zeige() {
        if !fenster.setFrameUsingName("Klavier") { fenster.center() }
        fenster.setFrameAutosaveName("Klavier")
        fenster.makeKeyAndOrderFront(nil)
        fenster.makeFirstResponder(web)
    }
    private func laden() { bruecke.vonVorn(); web.load(URLRequest(url: Werte.start)) }

    private func zeigeStartbild() {
        guard let g = fenster.contentView else { return }
        startbild.frame = g.bounds
        startbild.alphaValue = 1
        g.addSubview(startbild, positioned: .above, relativeTo: web)
    }
    func startbildWeg() {
        guard startbild.superview != nil else { return }
        startbild.animator().alphaValue = 0
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.4) { [weak self] in if self?.seiteDa == true { self?.startbild.removeFromSuperview() } }
    }

    // ---------- Fenster ----------
    // Schließen heißt beenden. Das Fenster bleibt stehen, bis gesichert ist
    func windowShouldClose(_ f: NSWindow) -> Bool { NSApplication.shared.terminate(nil); return false }
    func windowDidEnterFullScreen(_ n: Notification) { bruecke.ereignis("vollbild", true) }
    func windowDidExitFullScreen(_ n: Notification) { bruecke.ereignis("vollbild", false) }
    // Nach einem Schlaf zählt CoreMIDI anders weiter als die Seite
    func windowDidBecomeKey(_ n: Notification) { bruecke.stelleUhr() }
    func vollbild(_ an: Bool) { if fenster.styleMask.contains(.fullScreen) != an { fenster.toggleFullScreen(nil) } }

    // Wartet, bis der Spielstand geschrieben ist, höchstens drei Sekunden. Kein DispatchQueue: Beim Beenden kann die Schlange gerade stehen
    func sichere(_ fertig: @escaping () -> Void) {
        gesichert = fertig
        RunLoop.main.add(Timer(timeInterval: seiteDa ? 3 : 0.1, target: self, selector: #selector(genug), userInfo: nil, repeats: false), forMode: .common)
        guard seiteDa else { return }
        web.callAsyncJavaScript("window.onnoEreignis&&onnoEreignis('ruhe'); try { if (window.kern) await kern.Sichern(); } catch { } await new Promise(r => setTimeout(r, 300)); return true;", arguments: [:], in: nil, in: .page) { [weak self] _ in self?.genug() }
    }
    @objc private func genug() { let f = gesichert; gesichert = nil; f?() }

    // ---------- Von draußen: Dateien, Verweis aus der Anmelde-Mail ----------
    // Die Seite wartet selbst, bis das Programm da ist. Nur beim allerersten Laden gibt es sie noch nicht
    private func tu(_ js: String) { if seiteDa { web.evaluateJavaScript(js, completionHandler: nil) } else { danach.append(js) } }
    func oeffne(_ l: [URL]) {
        for u in l {
            if u.scheme?.lowercased() == Werte.rueckkehr { tu("window.onnoEreignis&&window.onnoEreignis('rueckkehr',\(json(u.absoluteString)))"); continue }
            // Gelesen wird später, darum eine Abschrift
            guard u.isFileURL, let z = try? Ablage.platz(u.lastPathComponent), (try? FileManager.default.copyItem(at: u, to: z)) != nil else { continue }
            tu("void onnoMac.datei(\(json(u.lastPathComponent)),\(json(dateien.gast(z))))")
        }
    }
    func zeigeBluetooth() { bruecke.zeigeBluetooth() }

    // ---------- Fenster des Systems ----------
    func waehle(mehrere: Bool, ordner: Bool = false, _ fertig: @escaping ([URL]) -> Void) {
        let p = NSOpenPanel()
        p.allowsMultipleSelection = mehrere
        p.canChooseFiles = true
        p.canChooseDirectories = ordner
        p.beginSheetModal(for: fenster) { r in fertig(r == .OK ? p.urls : []) }
    }
    func sichereAls(_ f: URL, _ name: String, _ fertig: @escaping (Bool) -> Void) {
        let p = NSSavePanel()
        p.nameFieldStringValue = name
        p.canCreateDirectories = true
        p.isExtensionHidden = false
        p.beginSheetModal(for: fenster) { [weak self] r in
            guard r == .OK, let z = p.url else { fertig(false); return }
            do { try Data(contentsOf: f, options: .mappedIfSafe).write(to: z); fertig(true) } catch {
                fertig(false)
                if let self { NSAlert(error: error).beginSheetModal(for: self.fenster, completionHandler: nil) }
            }
        }
        #if PRUEFUNG
        Pruefhilfe.dialog(p)
        #endif
    }
    private func frage(_ text: String, _ knoepfe: [String], feld: String? = nil, _ fertig: @escaping (Int, String) -> Void) {
        let a = NSAlert(), t = NSTextField(string: feld ?? "")
        a.messageText = text
        for k in knoepfe { a.addButton(withTitle: k) }
        if a.buttons.count > 1 { a.buttons[1].keyEquivalent = "\u{1b}" }
        if feld != nil { t.frame = NSRect(x: 0, y: 0, width: 260, height: 24); a.accessoryView = t; a.window.initialFirstResponder = t }
        a.beginSheetModal(for: fenster) { r in fertig(r.rawValue - NSApplication.ModalResponse.alertFirstButtonReturn.rawValue, t.stringValue) }
    }
    private func nachDraussen(_ u: URL) { NSWorkspace.shared.open(u) }
}

// ---------- Wohin die Seite darf ----------
extension Ansicht: WKNavigationDelegate, WKDownloadDelegate {
    func webView(_ w: WKWebView, decidePolicyFor a: WKNavigationAction, decisionHandler darf: @escaping @MainActor @Sendable (WKNavigationActionPolicy) -> Void) {
        guard let u = a.request.url else { darf(.cancel); return }
        if a.shouldPerformDownload { darf(.download); return }
        let haupt = a.targetFrame?.isMainFrame ?? true
        switch u.scheme?.lowercased() ?? "" {
        case Werte.schema:
            if let o = dateien.ordner(u) { darf(.cancel); w.load(URLRequest(url: o)); return }
            darf(.allow)
        case "about": darf(.allow)
        case "blob", "data": darf(haupt ? .cancel : .allow)
        case "https", "mailto": darf(.cancel); if haupt { nachDraussen(u) }
        default: darf(.cancel)
        }
    }
    func webView(_ w: WKWebView, didFinish n: WKNavigation!) {
        seiteDa = true
        startbildWeg() // Die Seite hat ihr eigenes Ladebild mit Fortschritt
        fenster.makeFirstResponder(w)
        danach.forEach { w.evaluateJavaScript($0, completionHandler: nil) }
        danach = []
        #if PRUEFUNG
        Pruefhilfe.los(self)
        #endif
    }
    func webView(_ w: WKWebView, didFailProvisionalNavigation n: WKNavigation!, withError f: any Error) {
        guard (f as NSError).code != NSURLErrorCancelled, (f as NSError).domain == NSURLErrorDomain else { return }
        kaputt()
    }
    // Der Prozess der Seite ist weg. Der Spielstand ist gesichert, also neu laden
    func webViewWebContentProcessDidTerminate(_ w: WKWebView) {
        bruecke.vonVorn(); seiteDa = false; zeigeStartbild()
        let jetzt = Date()
        abstuerze = abstuerze.filter { jetzt.timeIntervalSince($0) < 60 } + [jetzt]
        if abstuerze.count > 3 { kaputt() } else { laden() }
    }
    private func kaputt() { frage(wort("Das Klavier ist stehen geblieben."), [wort("Nochmal")]) { [weak self] _, _ in self?.abstuerze = []; self?.laden() } }

    // Rückfall, falls die Seite eine Datei doch selbst herunterladen will
    func webView(_ w: WKWebView, navigationAction a: WKNavigationAction, didBecome d: WKDownload) { d.delegate = self }
    func download(_ d: WKDownload, decideDestinationUsing r: URLResponse, suggestedFilename name: String, completionHandler nach: @escaping @MainActor @Sendable (URL?) -> Void) {
        let z = try? Ablage.platz(name)
        geladenes[d] = z
        nach(z)
    }
    func downloadDidFinish(_ d: WKDownload) { if let z = geladenes.removeValue(forKey: d) { sichereAls(z, z.lastPathComponent) { _ in } } }
    func download(_ d: WKDownload, didFailWithError f: any Error, resumeData: Data?) { geladenes[d] = nil }
}

// ---------- Was die Seite vom Browser will ----------
extension Ansicht: WKUIDelegate {
    // Neue Fenster gibt es nicht: Fremde Adressen gehen nach draußen, eigene Texte zeigt die Seite als Tafel
    func webView(_ w: WKWebView, createWebViewWith c: WKWebViewConfiguration, for a: WKNavigationAction, windowFeatures: WKWindowFeatures) -> WKWebView? {
        if let u = a.request.url, ["https", "mailto"].contains(u.scheme?.lowercased() ?? "") { nachDraussen(u) }
        return nil
    }
    func webView(_ w: WKWebView, requestMediaCapturePermissionFor h: WKSecurityOrigin, initiatedByFrame r: WKFrameInfo, type: WKMediaCaptureType, decisionHandler darf: @escaping @MainActor @Sendable (WKPermissionDecision) -> Void) {
        darf(Werte.eigen(h) && type == .microphone ? .grant : .deny) // Das System fragt trotzdem einmal selbst
    }
    func webView(_ w: WKWebView, runOpenPanelWith p: WKOpenPanelParameters, initiatedByFrame r: WKFrameInfo, completionHandler fertig: @escaping @MainActor @Sendable ([URL]?) -> Void) {
        waehle(mehrere: p.allowsMultipleSelection, ordner: p.allowsDirectories) { l in fertig(l.isEmpty ? nil : l) }
    }
    // Die Seite steht still, bis geantwortet ist
    func webView(_ w: WKWebView, runJavaScriptAlertPanelWithMessage text: String, initiatedByFrame r: WKFrameInfo, completionHandler fertig: @escaping @MainActor @Sendable () -> Void) {
        frage(text, [wort("OK")]) { _, _ in fertig() }
    }
    func webView(_ w: WKWebView, runJavaScriptConfirmPanelWithMessage text: String, initiatedByFrame r: WKFrameInfo, completionHandler fertig: @escaping @MainActor @Sendable (Bool) -> Void) {
        frage(text, [wort("OK"), wort("Abbrechen")]) { nr, _ in fertig(nr == 0) }
    }
    func webView(_ w: WKWebView, runJavaScriptTextInputPanelWithPrompt text: String, defaultText vor: String?, initiatedByFrame r: WKFrameInfo, completionHandler fertig: @escaping @MainActor @Sendable (String?) -> Void) {
        frage(text, [wort("OK"), wort("Abbrechen")], feld: vor ?? "") { nr, t in fertig(nr == 0 ? t : nil) }
    }
}
