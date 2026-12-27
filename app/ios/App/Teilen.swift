import UIKit

// Das Teilen-Fenster des Systems, mit zwei Sicherungen: Es lässt sich immer schließen, und die Antwort kommt immer, genau einmal
@MainActor
final class Teilen: NSObject, UIPopoverPresentationControllerDelegate {
    private let v: UIActivityViewController
    private var fertig: ((Bool) -> Void)?, uhr: Timer?, weg = 0, knopf: UIWindow?
    #if DEBUG
    static var alsPopover = false, blick = ""
    #endif

    init(_ dinge: [Any], titel: String, _ fertig: @escaping (Bool) -> Void) {
        v = UIActivityViewController(activityItems: dinge, applicationActivities: nil)
        self.fertig = fertig
        super.init()
        v.title = titel
        v.excludedActivityTypes = [.saveToCameraRoll, .assignToContact, .addToReadingList] // „In Dateien sichern“ bleibt. Für die Fotosammlung bräuchte es eine Erlaubnis
        v.completionWithItemsHandler = { [weak self] art, ja, _, _ in
            // Bricht jemand nur eine der Möglichkeiten ab, bleibt das Fenster offen und meldet sich später noch einmal
            if !ja, art != nil, let v = self?.v, v.presentingViewController != nil, !v.isBeingDismissed { return }
            self?.ende(ja)
        }
    }

    func zeige(auf o: UIViewController) {
        #if DEBUG
        if Self.alsPopover { v.modalPresentationStyle = .popover; v.popoverPresentationController?.delegate = self }
        #endif
        if let p = v.popoverPresentationController { p.sourceView = o.view; p.sourceRect = CGRect(x: o.view.bounds.midX, y: o.view.bounds.midY, width: 1, height: 1); p.permittedArrowDirections = [] }
        o.present(v, animated: true) { [self] in if fertig != nil { zeigeKnopf() } }
        // Die Uhr hält dieses Objekt am Leben, bis geantwortet ist
        uhr = Timer.scheduledTimer(withTimeInterval: 0.5, repeats: true) { [self] _ in MainActor.assumeIsolated { schau() } }
    }
    func adaptivePresentationStyle(for c: UIPresentationController, traitCollection: UITraitCollection) -> UIModalPresentationStyle { .none }

    // Ist das Fenster verschwunden, ohne dass sich das System meldet, war es ein Abbruch. Manche Möglichkeit schließt es kurz vor ihrer Meldung, darum erst nach zwei Sekunden
    private func schau() {
        weg = v.presentingViewController == nil && v.presentedViewController == nil ? weg + 1 : 0
        knopf?.isHidden = v.presentedViewController != nil // etwa „In Dateien sichern“, das hat eigene Knöpfe
        if weg >= 4 { ende(false) }
    }
    func schliesse() {
        guard fertig != nil else { return }
        guard let o = v.presentingViewController else { ende(false); return }
        o.dismiss(animated: true) { [self] in ende(false) }
    }
    private func ende(_ ja: Bool) {
        uhr?.invalidate(); uhr = nil; knopf?.isHidden = true; knopf = nil
        let f = fertig; fertig = nil; f?(ja)
    }

    // iOS 26 lässt auf dem quer gehaltenen iPhone den Knopf zum Schließen weg, und weder Tippen daneben noch Wischen hilft. Unserer liegt in einem eigenen kleinen Fenster rechts daneben
    private func zeigeKnopf() {
        #if DEBUG
        let c = v.presentationController
        Self.blick = "\(type(of: c)) Fenster \(v.view.convert(v.view.bounds, to: nil)) Fläche \(c?.containerView?.frame ?? .zero) darin \((c?.containerView?.subviews ?? []).map { "\(type(of: $0)) \($0.frame) \($0.isUserInteractionEnabled)" })"
        if Self.alsPopover { return }
        #endif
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
