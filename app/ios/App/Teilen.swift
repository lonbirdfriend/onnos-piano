import UIKit

// Das Teilen-Fenster des Systems, mit zwei Sicherungen: Es lässt sich immer schließen, und die Antwort kommt immer, genau einmal
@MainActor
final class Teilen {
    private let v: UIActivityViewController
    private var fertig: ((Bool) -> Void)?, uhr: Timer?, weg = 0, knopf: UIWindow?
    #if DEBUG
    // Zum Prüfen: was wann geschah, in Sekunden seit dem Öffnen
    static var verlauf: [String] = []; private let seit = Date()
    private func merke(_ s: String) { Self.verlauf.append(s + String(format: " %.1f", Date().timeIntervalSince(seit))) }
    #else
    private func merke(_ s: String) { }
    #endif

    init(_ dinge: [Any], titel: String, _ fertig: @escaping (Bool) -> Void) {
        v = UIActivityViewController(activityItems: dinge, applicationActivities: nil)
        self.fertig = fertig
        v.title = titel
        v.excludedActivityTypes = [.saveToCameraRoll, .assignToContact, .addToReadingList] // „In Dateien sichern“ bleibt. Für die Fotosammlung bräuchte es eine Erlaubnis
        v.completionWithItemsHandler = { [weak self] art, ja, _, _ in
            // Bricht jemand nur eine der Möglichkeiten ab, bleibt das Fenster offen und meldet sich später noch einmal
            if !ja, art != nil, let v = self?.v, v.presentingViewController != nil, !v.isBeingDismissed { return }
            self?.ende(ja)
        }
    }

    func zeige(auf o: UIViewController) {
        if let p = v.popoverPresentationController { p.sourceView = o.view; p.sourceRect = CGRect(x: o.view.bounds.midX, y: o.view.bounds.midY, width: 1, height: 1); p.permittedArrowDirections = [] }
        o.present(v, animated: true) { [self] in merke("offen"); if fertig != nil { zeigeKnopf() } }
        // Die Uhr hält dieses Objekt am Leben, bis geantwortet ist
        uhr = Timer.scheduledTimer(withTimeInterval: 0.5, repeats: true) { [self] _ in MainActor.assumeIsolated { schau() } }
    }

    // Ist das Fenster verschwunden, ohne dass sich das System meldet, war es ein Abbruch. Manche Möglichkeit schließt es kurz vor ihrer Meldung, darum erst nach zwei Sekunden
    private func schau() {
        weg = v.presentingViewController == nil && v.presentedViewController == nil ? weg + 1 : 0
        knopf?.isHidden = v.presentedViewController != nil // etwa „In Dateien sichern“, das hat eigene Knöpfe
        if weg >= 4 { ende(false) }
    }
    // Die Seite bekommt ihre Antwort sofort. Bleibt das Fenster trotzdem stehen, geht es eine Sekunde später ohne Bewegung zu
    func schliesse(bewegt: Bool = true) {
        merke("schliesse")
        v.presentingViewController?.dismiss(animated: bewegt) { [self] in merke("zu") }
        ende(false)
        DispatchQueue.main.asyncAfter(deadline: .now() + 1) { [self] in
            guard let o = v.presentingViewController, !v.isBeingDismissed else { return }
            merke("nochmal"); o.dismiss(animated: false)
        }
    }
    private func ende(_ ja: Bool) {
        uhr?.invalidate(); uhr = nil; knopf?.isHidden = true; knopf = nil
        guard let f = fertig else { return }
        merke(ja ? "geteilt" : "abgebrochen"); fertig = nil; f(ja)
    }

    // iOS 26 lässt auf dem quer gehaltenen iPhone den Knopf zum Schließen weg, und Tippen daneben und Wischen helfen auch nicht. Unserer liegt in einem eigenen kleinen Fenster rechts daneben
    private func zeigeKnopf() {
        guard #available(iOS 26, *), UIDevice.current.userInterfaceIdiom == .phone, let s = v.view.window?.windowScene else { return }
        if #available(iOS 27, *) { return }
        let b = UIButton(type: .system, primaryAction: UIAction { [weak self] _ in self?.schliesse() }), h = UIViewController(), seite = s.effectiveGeometry.coordinateSpace.bounds
        var k = UIButton.Configuration.filled()
        k.image = UIImage(systemName: "xmark"); k.cornerStyle = .capsule; k.baseBackgroundColor = Farbe.akzent; k.baseForegroundColor = .white
        b.configuration = k; b.accessibilityLabel = wort("Schließen")
        b.frame = CGRect(x: 0, y: 0, width: 44, height: 44); b.autoresizingMask = [.flexibleWidth, .flexibleHeight]
        h.view.backgroundColor = .clear; h.view.addSubview(b)
        let w = UIWindow(windowScene: s)
        w.frame = CGRect(x: seite.maxX - 62, y: 16, width: 44, height: 44); w.windowLevel = .normal + 1; w.backgroundColor = .clear
        w.rootViewController = h; b.frame = h.view.bounds
        w.isHidden = false; knopf = w
    }
}
