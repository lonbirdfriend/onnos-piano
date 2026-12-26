#if DEBUG
import UIKit
import WebKit

// Nur in der Prüffassung: Führt ein Skript aus der Umgebung aus und legt Zwischenstand und Ergebnis dorthin, wo die Oberflächenprüfung (Ordner Pruefung) sie lesen kann
@MainActor
enum Pruefhilfe {
    private static let schild: UILabel = {
        let l = UILabel(frame: CGRect(x: 0, y: 0, width: 4, height: 4))
        l.font = .systemFont(ofSize: 1); l.textColor = .clear; l.isUserInteractionEnabled = false
        l.isAccessibilityElement = true; l.accessibilityIdentifier = "pruefung"
        return l
    }()
    static func stand(_ t: String) { schild.accessibilityLabel = t; print("PRUEFUNG " + t) }
    static func los(_ a: Ansicht) {
        guard let js = ProcessInfo.processInfo.environment["ONNO_PRUEF"] else { return }
        if schild.superview != nil { stand("NEU GELADEN"); return }
        stand("wartet")
        a.view.addSubview(schild)
        a.web.callAsyncJavaScript(js, arguments: [:], in: nil, in: .page) { r in
            switch r { case .success(let w): stand("ENDE " + json(w)); case .failure(let f): stand("ENDE {\"fehler\":" + json(String(describing: f)) + "}") }
        }
    }
}
#endif
