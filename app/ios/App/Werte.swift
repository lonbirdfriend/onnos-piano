#if os(macOS)
import AppKit
#else
import UIKit
#endif
import WebKit

// Feste Angaben. Kennung, Fassung und Rückkehr-Schema kommen aus app/werte.json
enum Werte {
    // Die Herkunft der Seite. Nie ändern, sonst sind alle Spielstände weg
    static let schema = "onno", wirt = "app"
    static let start = URL(string: "onno://app/spielen/index.html")!
    static let fassung = Bundle.main.object(forInfoDictionaryKey: "CFBundleShortVersionString") as? String ?? "?"
    static let rueckkehr = Bundle.main.object(forInfoDictionaryKey: "OnnoSchema") as? String ?? "onnosklavier"
    // Der Server der Webseite, für das Board und Problemmeldungen
    static let seite: String = {
        guard let u = Bundle.main.url(forResource: "werte", withExtension: "json"), let d = try? Data(contentsOf: u),
              let w = try? JSONSerialization.jsonObject(with: d) as? [String: Any], let s = w["seite"] as? String, s.hasPrefix("https://") else { return "" }
        return s
    }()
    @MainActor static func eigen(_ h: WKSecurityOrigin) -> Bool { h.protocol == schema && h.host == wirt }
}

enum Farbe {
    #if os(macOS)
    static let nacht = NSColor(srgbRed: 11 / 255, green: 20 / 255, blue: 32 / 255, alpha: 1)
    #else
    static let nacht = UIColor(named: "Nacht") ?? .black
    static let akzent = UIColor(named: "AccentColor") ?? .orange
    #endif
}

func wort(_ s: String) -> String { NSLocalizedString(s, comment: "") }

// Ein Wert als JSON-Text, so wie ihn JavaScript direkt versteht
func json(_ w: Any?) -> String {
    guard let d = try? JSONSerialization.data(withJSONObject: w ?? NSNull(), options: [.fragmentsAllowed, .withoutEscapingSlashes]) else { return "null" }
    return String(decoding: d, as: UTF8.self)
}

// Dateien auf der Durchreise: zum Teilen, aus der Dateiauswahl, von anderen Apps
enum Ablage {
    static let ort = FileManager.default.temporaryDirectory.appendingPathComponent("Durchreise", isDirectory: true)
    static func raeumeAuf() { try? FileManager.default.removeItem(at: ort) }
    static func sauber(_ name: String) -> String {
        let n = name.components(separatedBy: CharacterSet(charactersIn: "/\\:*?\"<>|").union(.controlCharacters)).joined(separator: " ").trimmingCharacters(in: CharacterSet(charactersIn: ". ").union(.whitespacesAndNewlines))
        return n.isEmpty ? "Onno" : String(n.suffix(120))
    }
    // Ein leerer Platz in einem eigenen Ordner, damit der Name so bleibt, wie er ist
    static func platz(_ name: String) throws -> URL {
        let o = ort.appendingPathComponent(UUID().uuidString, isDirectory: true)
        try FileManager.default.createDirectory(at: o, withIntermediateDirectories: true)
        return o.appendingPathComponent(sauber(name))
    }
}
