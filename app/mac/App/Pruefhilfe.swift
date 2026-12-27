#if PRUEFUNG
import AppKit
import WebKit

// Nur in der Prüffassung (bau.sh pruefung): führt das Skript aus der Umgebung aus und schreibt, was herauskommt, auf die Standardausgabe. Dort liest pruefung/pruefe.py mit
@MainActor
enum Pruefhilfe {
    private static var lief = false
    static func stand(_ t: String) { print(t.replacingOccurrences(of: "\n", with: " ")); fflush(stdout) }
    static func los(_ a: Ansicht) {
        guard let js = ProcessInfo.processInfo.environment["ONNO_PRUEF"] else { return }
        if lief { stand("NEU GELADEN"); return }
        lief = true
        stand("STAND gestartet")
        a.web.callAsyncJavaScript(js, arguments: [:], in: nil, in: .page) { r in
            switch r { case .success(let w): stand("ENDE " + json(w)); case .failure(let f): stand("ENDE {\"fehler\":" + json(String(describing: f)) + "}") }
            // Der gewöhnliche Weg hinaus, samt Sichern
            NSApplication.shared.perform(#selector(NSApplication.terminate(_:)), with: nil, afterDelay: 0.5)
        }
    }
    static func bild(_ w: WKWebView, _ name: String, _ fertig: @escaping () -> Void) {
        w.takeSnapshot(with: nil) { b, _ in
            if let t = b?.tiffRepresentation, let r = NSBitmapImageRep(data: t), let j = r.representation(using: .jpeg, properties: [.compressionFactor: 0.7]) { stand("BILD " + name + " " + j.base64EncodedString()) }
            fertig()
        }
    }
    // Ohne Dialog, damit niemand klicken muss. Nur was „Dialog“ heißt, macht wirklich einen auf, und der geht von allein wieder zu
    static func gesichert(_ f: URL) -> Bool {
        if f.lastPathComponent.contains("Dialog") { return false }
        let d = (try? Data(contentsOf: f)) ?? Data()
        stand("GESICHERT " + json(["name": f.lastPathComponent, "inhalt": String(decoding: d.prefix(200), as: UTF8.self), "laenge": d.count] as [String: Any]))
        return true
    }
    static func dialog(_ p: NSSavePanel) {
        DispatchQueue.main.asyncAfter(deadline: .now() + 2) { stand("STAND dialog") }
        DispatchQueue.main.asyncAfter(deadline: .now() + 5) { p.cancel(nil) }
    }
}
#endif
