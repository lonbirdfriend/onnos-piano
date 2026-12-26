import Foundation
import WebKit

// Beantwortet onno://app/… aus dem Ordner „web“ der App. Gelesen wird stückweise neben dem Hauptfaden, geantwortet auf ihm: Nur dort ist sicher, dass WebKit den Auftrag nicht gerade zurückgezogen hat
final class Webdateien: NSObject, WKURLSchemeHandler {
    private let wurzel = (Bundle.main.resourceURL ?? Bundle.main.bundleURL).appendingPathComponent("web", isDirectory: true)
    private let lesen = DispatchQueue(label: "onno.web", qos: .userInitiated, attributes: .concurrent)
    private var offen = Set<ObjectIdentifier>()
    private var gaeste: [String: URL] = [:]

    // Dieselben Umleitungen wie in vercel.json
    private static let andere = ["/board", "/konto", "/konto/zurueck", "/konto/programm"]

    // Eine Datei von draußen für die Seite lesbar machen. Die Adresse kennt nur, wer sie bekommen hat
    func gast(_ datei: URL) -> String {
        let k = UUID().uuidString
        gaeste[k] = datei
        return "onno://app/.gast/" + k
    }

    private func weg(_ u: URL) -> String? {
        guard u.host == Werte.wirt, let w = URLComponents(url: u, resolvingAgainstBaseURL: false)?.percentEncodedPath.removingPercentEncoding else { return nil }
        return w.split(separator: "/").contains("..") ? nil : w
    }
    // „/spielen“ statt „/spielen/“: Die Adresse mit Schrägstrich, sonst stimmen die Verweise auf der Seite nicht
    func ordner(_ u: URL) -> URL? {
        guard let w = weg(u), !w.hasSuffix("/"), !Self.andere.contains(w), var t = URLComponents(url: u, resolvingAgainstBaseURL: false) else { return nil }
        var ja: ObjCBool = false
        guard FileManager.default.fileExists(atPath: wurzel.appendingPathComponent(w).path, isDirectory: &ja), ja.boolValue else { return nil }
        t.percentEncodedPath += "/"
        return t.url
    }
    private func datei(_ u: URL) -> URL? {
        guard var w = weg(u) else { return nil }
        if w.hasPrefix("/.gast/") { return gaeste[String(w.dropFirst(7))] }
        if Self.andere.contains(w) { w = "/spielen/konto-seite.html" }
        if w.isEmpty || w.hasSuffix("/") { w += "index.html" }
        return wurzel.appendingPathComponent(w)
    }

    func webView(_ web: WKWebView, start auftrag: any WKURLSchemeTask) {
        let k = ObjectIdentifier(auftrag), frage = auftrag.request
        guard let u = frage.url else { auftrag.didFailWithError(URLError(.badURL)); return }
        offen.insert(k)
        let f = datei(u), bereich = frage.value(forHTTPHeaderField: "Range"), nurKopf = frage.httpMethod == "HEAD"
        lesen.async {
            let a = Lieferung.antwort(u, f, bereich, nurKopf)
            DispatchQueue.main.async {
                guard self.offen.contains(k) else { try? a.griff?.close(); return }
                auftrag.didReceive(a.kopf)
                if !a.erstes.isEmpty { auftrag.didReceive(a.erstes) }
                self.naechstes(auftrag, k, a.griff, a.rest)
            }
        }
    }
    func webView(_ web: WKWebView, stop auftrag: any WKURLSchemeTask) { offen.remove(ObjectIdentifier(auftrag)) }

    // Immer erst das nächste Stück lesen, wenn das vorige übergeben ist. So bleibt auch bei großen Klängen wenig im Speicher
    private func naechstes(_ auftrag: any WKURLSchemeTask, _ k: ObjectIdentifier, _ griff: FileHandle?, _ rest: Int) {
        guard rest > 0, let griff else { try? griff?.close(); offen.remove(k); auftrag.didFinish(); return }
        lesen.async {
            let d = (try? griff.read(upToCount: min(rest, Lieferung.stueck))) ?? Data()
            DispatchQueue.main.async {
                guard self.offen.contains(k) else { try? griff.close(); return }
                if d.isEmpty { try? griff.close(); self.offen.remove(k); auftrag.didFailWithError(URLError(.cannotDecodeRawData)); return }
                auftrag.didReceive(d)
                self.naechstes(auftrag, k, griff, rest - d.count)
            }
        }
    }
}

// Was auf eine Anfrage hin herausgeht. Läuft neben dem Hauptfaden
enum Lieferung {
    struct Antwort { let kopf: HTTPURLResponse; let erstes: Data; let griff: FileHandle?; let rest: Int }
    static let stueck = 512 * 1024
    private static let arten = [
        "html": "text/html; charset=utf-8", "css": "text/css; charset=utf-8", "js": "text/javascript; charset=utf-8", "mjs": "text/javascript; charset=utf-8", "json": "application/json", "webmanifest": "application/manifest+json",
        "wasm": "application/wasm", "txt": "text/plain; charset=utf-8", "xml": "application/xml", "svg": "image/svg+xml", "png": "image/png", "jpg": "image/jpeg", "jpeg": "image/jpeg", "webp": "image/webp", "gif": "image/gif", "ico": "image/x-icon",
        "woff2": "font/woff2", "woff": "font/woff", "ttf": "font/ttf", "otf": "font/otf", "wav": "audio/wav", "mp3": "audio/mpeg", "m4a": "audio/mp4", "ogg": "audio/ogg", "flac": "audio/flac", "mid": "audio/midi", "midi": "audio/midi", "gz": "application/gzip", "pdf": "application/pdf",
    ]
    private static let regeln: String = {
        let ich = "'self' onno:"
        return "default-src \(ich); script-src \(ich) 'wasm-unsafe-eval'; style-src \(ich) 'unsafe-inline'; img-src \(ich) blob: data:; font-src \(ich); media-src \(ich) blob:; worker-src \(ich) blob:; connect-src \(ich) https://*.supabase.co \(Werte.seite); frame-src 'self' blob:; base-uri 'none'; form-action 'self'; object-src 'none'"
    }()

    static func art(_ name: String) -> String { arten[(name as NSString).pathExtension.lowercased()] ?? "application/octet-stream" }

    static func antwort(_ u: URL, _ f: URL?, _ bereich: String?, _ nurKopf: Bool) -> Antwort {
        func leer(_ nr: Int, _ mehr: [String: String] = [:]) -> Antwort {
            let t = nurKopf ? Data() : Data(String(nr).utf8)
            return Antwort(kopf: HTTPURLResponse(url: u, statusCode: nr, httpVersion: "HTTP/1.1", headerFields: ["Content-Type": "text/plain", "Content-Length": String(t.count)].merging(mehr) { $1 })!, erstes: t, griff: nil, rest: 0)
        }
        var ordner: ObjCBool = false
        guard let f, FileManager.default.fileExists(atPath: f.path, isDirectory: &ordner), !ordner.boolValue, let griff = try? FileHandle(forReadingFrom: f), let gross = try? Int(griff.seekToEnd()) else { return leer(404) }
        let art = Lieferung.art(f.lastPathComponent)
        var kopf = ["Content-Type": art, "Accept-Ranges": "bytes", "Cache-Control": "no-cache", "X-Content-Type-Options": "nosniff"], ab = 0, bis = gross, nr = 200
        if let bereich {
            guard let b = Bereich.lies(bereich, gross) else { try? griff.close(); return leer(416, ["Content-Range": "bytes */\(gross)"]) }
            ab = b.lowerBound; bis = b.upperBound; nr = 206
            kopf["Content-Range"] = "bytes \(ab)-\(bis - 1)/\(gross)"
        }
        kopf["Content-Length"] = String(bis - ab)
        if art.hasPrefix("text/html") { kopf["Content-Security-Policy"] = regeln; kopf["Referrer-Policy"] = "no-referrer" }
        var erstes = Data()
        if !nurKopf, bis > ab { try? griff.seek(toOffset: UInt64(ab)); erstes = (try? griff.read(upToCount: min(bis - ab, stueck))) ?? Data() }
        return Antwort(kopf: HTTPURLResponse(url: u, statusCode: nr, httpVersion: "HTTP/1.1", headerFields: kopf)!, erstes: erstes, griff: griff, rest: nurKopf ? 0 : bis - ab - erstes.count)
    }
}
