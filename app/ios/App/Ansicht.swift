import UIKit
import WebKit

// Das einzige Fenster der App: die Seite, darüber beim Start kurz Onno
final class Ansicht: UIViewController {
    private(set) var web: WKWebView!
    private let dateien = Webdateien(), startbild = UIView()
    private lazy var bruecke = Bruecke(dateien)
    private var hinten = false, neuLaden = false, abstuerze: [Date] = [], frist = UIBackgroundTaskIdentifier.invalid, geladenes: [WKDownload: URL] = [:]

    // ---------- Aufbau ----------
    override func viewDidLoad() {
        super.viewDidLoad()
        view.backgroundColor = Farbe.nacht
        bruecke.ansicht = self
        let c = WKWebViewConfiguration()
        c.setURLSchemeHandler(dateien, forURLScheme: Werte.schema)
        c.allowsInlineMediaPlayback = true
        c.mediaTypesRequiringUserActionForPlayback = []
        c.defaultWebpagePreferences.preferredContentMode = .mobile // sonst gibt sich das iPad als Mac aus
        c.userContentController.add(bruecke, name: "onno")
        c.userContentController.addScriptMessageHandler(bruecke, contentWorld: .page, name: "ios")
        c.userContentController.addUserScript(WKUserScript(source: Nachhilfe.skript, injectionTime: .atDocumentStart, forMainFrameOnly: true))
        web = neueWebansicht(c)
        web.scrollView.bounces = false
        web.scrollView.pinchGestureRecognizer?.isEnabled = false
        web.translatesAutoresizingMaskIntoConstraints = false
        view.addSubview(web)
        // In Fenstern auf dem iPad liegen oben links die Knöpfe des Systems. Dort fängt die Seite erst darunter an
        var oben = view.topAnchor
        if #available(iOS 26.0, *), UIDevice.current.userInterfaceIdiom == .pad { oben = view.layoutGuide(for: .safeArea(cornerAdaptation: .vertical)).topAnchor }
        NSLayoutConstraint.activate([web.topAnchor.constraint(equalTo: oben), web.bottomAnchor.constraint(equalTo: view.bottomAnchor), web.leadingAnchor.constraint(equalTo: view.leadingAnchor), web.trailingAnchor.constraint(equalTo: view.trailingAnchor)])
        zeigeStartbild()
        laden()
    }
    private func neueWebansicht(_ c: WKWebViewConfiguration) -> WKWebView {
        let w = WKWebView(frame: view.bounds, configuration: c)
        w.isOpaque = false; w.backgroundColor = Farbe.nacht; w.underPageBackgroundColor = Farbe.nacht
        w.scrollView.contentInsetAdjustmentBehavior = .never
        w.allowsLinkPreview = false
        w.navigationDelegate = self; w.uiDelegate = self
        #if DEBUG
        w.isInspectable = true
        #endif
        return w
    }
    private func laden() { bruecke.vonVorn(); web.load(URLRequest(url: Werte.start)) }

    override var prefersStatusBarHidden: Bool { true }
    // Unten liegen die Tasten: Der erste Wisch gehört dem Klavier, erst der zweite dem System
    override var preferredScreenEdgesDeferringSystemGestures: UIRectEdge { [.bottom, .left, .right] }

    // ---------- Startbild, dasselbe wie im Startbildschirm der Info.plist ----------
    private func zeigeStartbild() {
        startbild.frame = view.bounds; startbild.autoresizingMask = [.flexibleWidth, .flexibleHeight]
        startbild.backgroundColor = Farbe.nacht; startbild.alpha = 1
        if startbild.subviews.isEmpty {
            let b = UIImageView(image: UIImage(named: "Onno")); b.translatesAutoresizingMaskIntoConstraints = false; startbild.addSubview(b)
            NSLayoutConstraint.activate([b.centerXAnchor.constraint(equalTo: startbild.centerXAnchor), b.centerYAnchor.constraint(equalTo: startbild.centerYAnchor)])
        }
        view.addSubview(startbild)
    }
    func startbildWeg() {
        guard startbild.superview != nil else { return }
        UIView.animate(withDuration: 0.25, animations: { self.startbild.alpha = 0 }, completion: { _ in if self.startbild.alpha == 0 { self.startbild.removeFromSuperview() } })
    }

    // ---------- Hintergrund und zurück ----------
    func ruhe() {
        hinten = true
        bruecke.ereignis("ruhe")
        // Ein paar Sekunden, damit der Spielstand sicher geschrieben ist
        fristVorbei()
        frist = UIApplication.shared.beginBackgroundTask { [weak self] in self?.fristVorbei() }
        DispatchQueue.main.asyncAfter(deadline: .now() + 5) { [weak self] in self?.fristVorbei() }
    }
    private func fristVorbei() { if frist != .invalid { UIApplication.shared.endBackgroundTask(frist); frist = .invalid } }
    func weiter() {
        fristVorbei()
        if neuLaden { neuLaden = false; hinten = false; laden(); return }
        if hinten { bruecke.ereignis("weiter") }
        hinten = false
        bruecke.stelleUhr()
        // Nach Anruf, Siri oder Kopfhörerwechsel steht der Ton. Zweimal, weil das System ihn manchmal erst etwas später freigibt
        for t in [0.1, 1.2] { DispatchQueue.main.asyncAfter(deadline: .now() + t) { [weak self] in self?.web.evaluateJavaScript("window.K&&K.laeuft&&!K.laeuft()&&K.wecke()", completionHandler: nil) } }
    }

    // ---------- Von draußen: Kurzbefehle, Dateien ----------
    // Die Seite wartet selbst, bis das Programm da ist. Nur beim allerersten Laden gibt es sie noch nicht
    private var danach: [String] = [], seiteDa = false
    private func tu(_ js: String) { if seiteDa { web.evaluateJavaScript(js, completionHandler: nil) } else { danach.append(js) } }
    func geh(_ kurz: String) {
        loadViewIfNeeded()
        if kurz == "Keyboard" { DispatchQueue.main.asyncAfter(deadline: .now() + 0.5) { self.bruecke.zeigeKeyboards() } } else { tu("void onnoIos.geh(\(json(kurz)))") }
    }
    func oeffne(_ l: [URL]) {
        loadViewIfNeeded()
        for u in l {
            // Der Verweis aus der Anmelde-Mail, onnosklavier://konto/zurueck?…
            if u.scheme?.lowercased() == Werte.rueckkehr { tu("window.onnoEreignis&&window.onnoEreignis('rueckkehr',\(json(u.absoluteString)))"); continue }
            guard u.isFileURL else { continue }
            // Liegt im Eingang der App (Documents/Inbox). Umziehen, sonst sammelt sich dort alles an
            guard let z = try? Ablage.platz(u.lastPathComponent), (try? FileManager.default.moveItem(at: u, to: z)) != nil || (try? FileManager.default.copyItem(at: u, to: z)) != nil else { continue }
            tu("void onnoIos.datei(\(json(u.lastPathComponent)),\(json(dateien.gast(z))))")
        }
    }

    // ---------- Fenster des Systems ----------
    private var oberste: UIViewController {
        var o: UIViewController = self
        while let n = o.presentedViewController, !n.isBeingDismissed { o = n }
        return o
    }
    func zeige(_ v: UIViewController) { oberste.present(v, animated: true) }
    func teile(_ dinge: [Any], titel: String, _ fertig: @escaping (Bool) -> Void) {
        let v = UIActivityViewController(activityItems: dinge, applicationActivities: nil)
        v.title = titel
        v.excludedActivityTypes = [.saveToCameraRoll, .assignToContact, .addToReadingList] // „In Dateien sichern“ bleibt. Für die Fotosammlung bräuchte es eine Erlaubnis
        var einmal: ((Bool) -> Void)? = fertig
        v.completionWithItemsHandler = { [weak v] art, ja, _, _ in
            // Bricht jemand nur eine der Möglichkeiten ab, bleibt das Fenster offen und meldet sich später noch einmal
            if !ja, art != nil, let v, v.presentingViewController != nil, !v.isBeingDismissed { return }
            einmal?(ja); einmal = nil
        }
        if let p = v.popoverPresentationController { p.sourceView = view; p.sourceRect = CGRect(x: view.bounds.midX, y: view.bounds.midY, width: 1, height: 1); p.permittedArrowDirections = [] }
        // iOS 26 zeigt auf dem quer gehaltenen iPhone keinen Knopf zum Schließen, und Tippen daneben tut dort nichts. Darum schließt die App selbst
        oberste.present(v, animated: true) { [weak self, weak v] in
            guard let self, let v, UIDevice.current.userInterfaceIdiom == .phone, let flaeche = v.presentationController?.containerView else { return }
            let d = Daneben(v.view) { [weak v] in v?.presentingViewController?.dismiss(animated: true) { einmal?(false); einmal = nil } }
            let g = UITapGestureRecognizer(target: d, action: #selector(Daneben.getippt)); g.delegate = d; g.cancelsTouchesInView = false
            flaeche.addGestureRecognizer(g); self.daneben = d
        }
    }
    private var daneben: Daneben?
    fileprivate func frage(_ text: String, _ knoepfe: [(String, UIAlertAction.Style, (UIAlertController) -> Void)], feld: String? = nil) {
        let a = UIAlertController(title: nil, message: text, preferredStyle: .alert)
        if let feld { a.addTextField { $0.text = feld } }
        for (n, art, tu) in knoepfe { a.addAction(UIAlertAction(title: n, style: art) { [unowned a] _ in tu(a) }) }
        zeige(a)
    }
    private func nachDraussen(_ u: URL) { UIApplication.shared.open(u) }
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
            // Vom Impressum zurück ins Programm: Das läuft dahinter ja noch
            if w !== web, u.path.hasPrefix("/spielen") { darf(.cancel); dismiss(animated: true); return }
            darf(.allow)
        case "about": darf(.allow)
        case "blob", "data": darf(haupt ? .cancel : .allow)
        case "https", "mailto": darf(.cancel); if haupt { nachDraussen(u) }
        default: darf(.cancel)
        }
    }
    func webView(_ w: WKWebView, didFinish n: WKNavigation!) {
        guard w === web else { (w.next as? UIViewController)?.title = w.title; return }
        startbildWeg() // Die Seite hat ihr eigenes Ladebild mit Fortschritt
        w.becomeFirstResponder()
        seiteDa = true
        danach.forEach { w.evaluateJavaScript($0, completionHandler: nil) }; danach = []
        #if DEBUG
        Pruefhilfe.los(self)
        #endif
    }
    func webView(_ w: WKWebView, didFailProvisionalNavigation n: WKNavigation!, withError f: any Error) {
        guard w === web, (f as NSError).code != NSURLErrorCancelled, (f as NSError).domain == NSURLErrorDomain else { return }
        kaputt()
    }
    // iOS hat den Prozess der Seite beendet, meist weil der Speicher knapp war. Der Spielstand ist gesichert, also neu laden
    func webViewWebContentProcessDidTerminate(_ w: WKWebView) {
        guard w === web else { dismiss(animated: true); return }
        bruecke.vonVorn(); seiteDa = false; zeigeStartbild()
        let jetzt = Date()
        abstuerze = abstuerze.filter { jetzt.timeIntervalSince($0) < 60 } + [jetzt]
        if hinten || UIApplication.shared.applicationState == .background { neuLaden = true } else if abstuerze.count > 3 { kaputt() } else { laden() }
    }
    private func kaputt() { frage(wort("Das Klavier ist stehen geblieben."), [(wort("Nochmal"), .default, { [weak self] _ in self?.abstuerze = []; self?.laden() })]) }

    // Rückfall, falls die Seite eine Datei doch selbst herunterladen will
    func webView(_ w: WKWebView, navigationAction a: WKNavigationAction, didBecome d: WKDownload) { d.delegate = self }
    func download(_ d: WKDownload, decideDestinationUsing r: URLResponse, suggestedFilename name: String, completionHandler nach: @escaping @MainActor @Sendable (URL?) -> Void) {
        let z = try? Ablage.platz(name)
        geladenes[d] = z
        nach(z)
    }
    func downloadDidFinish(_ d: WKDownload) { if let z = geladenes.removeValue(forKey: d) { teile([z], titel: z.lastPathComponent) { _ in } } }
    func download(_ d: WKDownload, didFailWithError f: any Error, resumeData: Data?) { geladenes[d] = nil }
}

// ---------- Was die Seite vom Browser will ----------
extension Ansicht: WKUIDelegate {
    // Neue Fenster: eigene Seiten (Datenschutz, Impressum) auf einem Blatt, alles andere außerhalb der App
    func webView(_ w: WKWebView, createWebViewWith c: WKWebViewConfiguration, for a: WKNavigationAction, windowFeatures: WKWindowFeatures) -> WKWebView? {
        guard let u = a.request.url else { return nil }
        guard u.scheme == Werte.schema else { if ["https", "mailto"].contains(u.scheme?.lowercased()) { nachDraussen(u) }; return nil }
        let v = UIViewController(), neu = neueWebansicht(c)
        neu.scrollView.contentInsetAdjustmentBehavior = .automatic
        v.view = neu
        v.navigationItem.rightBarButtonItem = UIBarButtonItem(systemItem: .done, primaryAction: UIAction { [weak v] _ in v?.dismiss(animated: true) })
        zeige(UINavigationController(rootViewController: v))
        return neu
    }
    func webViewDidClose(_ w: WKWebView) { if w !== web { dismiss(animated: true) } }

    func webView(_ w: WKWebView, requestMediaCapturePermissionFor h: WKSecurityOrigin, initiatedByFrame r: WKFrameInfo, type: WKMediaCaptureType, decisionHandler darf: @escaping @MainActor @Sendable (WKPermissionDecision) -> Void) {
        darf(Werte.eigen(h) && type == .microphone ? .grant : .deny) // Das System fragt trotzdem einmal selbst
    }

    // Die Seite steht still, bis geantwortet ist. Ohne sichtbares Fenster darum gleich antworten
    func webView(_ w: WKWebView, runJavaScriptAlertPanelWithMessage text: String, initiatedByFrame r: WKFrameInfo, completionHandler fertig: @escaping @MainActor @Sendable () -> Void) {
        guard view.window != nil else { fertig(); return }
        frage(text, [(wort("OK"), .default, { _ in fertig() })])
    }
    func webView(_ w: WKWebView, runJavaScriptConfirmPanelWithMessage text: String, initiatedByFrame r: WKFrameInfo, completionHandler fertig: @escaping @MainActor @Sendable (Bool) -> Void) {
        guard view.window != nil else { fertig(false); return }
        frage(text, [(wort("Abbrechen"), .cancel, { _ in fertig(false) }), (wort("OK"), .default, { _ in fertig(true) })])
    }
    func webView(_ w: WKWebView, runJavaScriptTextInputPanelWithPrompt text: String, defaultText vor: String?, initiatedByFrame r: WKFrameInfo, completionHandler fertig: @escaping @MainActor @Sendable (String?) -> Void) {
        guard view.window != nil else { fertig(nil); return }
        frage(text, [(wort("Abbrechen"), .cancel, { _ in fertig(nil) }), (wort("OK"), .default, { a in fertig(a.textFields?.first?.text) })], feld: vor ?? "")
    }
}

// Hört nur auf Berührungen neben dem Fenster
private final class Daneben: NSObject, UIGestureRecognizerDelegate {
    private weak var fenster: UIView?
    private let tu: () -> Void
    init(_ fenster: UIView, _ tu: @escaping () -> Void) { self.fenster = fenster; self.tu = tu }
    @objc func getippt() { tu() }
    func gestureRecognizer(_ g: UIGestureRecognizer, shouldReceive t: UITouch) -> Bool { fenster.map { !$0.bounds.contains(t.location(in: $0)) } ?? false }
    func gestureRecognizer(_ g: UIGestureRecognizer, shouldRecognizeSimultaneouslyWith a: UIGestureRecognizer) -> Bool { true }
}
