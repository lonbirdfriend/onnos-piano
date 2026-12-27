// Macht aus den 32-Bit-Worten von CoreMIDI (Universal MIDI Packet) wieder gewöhnliche MIDI-Bytes. Läuft ohne iOS, siehe zerleger-probe.swift
struct UmpZerleger {
    // So viele Worte hat eine Nachricht, je nach Art in den obersten vier Bit
    private static let worte = [1, 1, 1, 2, 2, 4, 1, 1, 2, 2, 2, 3, 3, 4, 4, 4]
    private static let grenze = 65536
    private var sysex = [[UInt8]?](repeating: nil, count: 16)

    mutating func nimm(_ w: [UInt32]) -> [[UInt8]] {
        var aus: [[UInt8]] = [], i = 0
        while i < w.count {
            let a = w[i], art = Int(a >> 28), n = Self.worte[art], b = n > 1 && i + 1 < w.count ? w[i + 1] : 0
            guard i + n <= w.count else { break }
            i += n
            let s = UInt8(a >> 16 & 0xFF), d1 = UInt8(a >> 8 & 0x7F), d2 = UInt8(a & 0x7F)
            switch art {
            case 1: // Takt, Start, Stopp und Ähnliches. Das ständige „Ich bin noch da“ (FE) braucht niemand
                switch s { case 0xF1, 0xF3: aus.append([s, d1]); case 0xF2: aus.append([s, d1, d2]); case 0xF6, 0xF8, 0xFA, 0xFB, 0xFC, 0xFF: aus.append([s]); default: break }
            case 2: if s >= 0x80, s < 0xF0 { aus.append(s >> 4 == 0xC || s >> 4 == 0xD ? [s, d1] : [s, d1, d2]) }
            case 3: if let x = lang(a, b) { aus.append(x) }
            case 4: aus += zwei(a, b)
            default: break
            }
        }
        return aus
    }
    // SysEx kommt in Häppchen zu höchstens sechs Bytes: 0 ganz, 1 Anfang, 2 Mitte, 3 Ende
    private mutating func lang(_ a: UInt32, _ b: UInt32) -> [UInt8]? {
        let g = Int(a >> 24 & 15), teil = a >> 20 & 15, n = min(6, Int(a >> 16 & 15))
        let x = [a >> 8, a, b >> 24, b >> 16, b >> 8, b].prefix(n).map { UInt8($0 & 0x7F) }
        if teil == 0 { sysex[g] = nil; return [0xF0] + x + [0xF7] }
        if teil == 1 { sysex[g] = [0xF0] + x; return nil }
        guard teil <= 3, sysex[g] != nil else { return nil }
        sysex[g]! += x
        if sysex[g]!.count > Self.grenze { sysex[g] = nil; return nil }
        guard teil == 3 else { return nil }
        defer { sysex[g] = nil }
        return sysex[g]! + [0xF7]
    }
    // MIDI 2.0. Verlangt ist MIDI 1.0, CoreMIDI rechnet selbst um. Falls doch einmal etwas durchkommt, geht kein Ton verloren
    private func zwei(_ a: UInt32, _ b: UInt32) -> [[UInt8]] {
        let s = UInt8(a >> 16 & 0xFF), k = s & 15, d = UInt8(a >> 8 & 0x7F), oben = UInt8(b >> 25)
        switch s >> 4 {
        case 0x8: return [[s, d, oben]]
        case 0x9: return [[s, d, max(1, oben)]]
        case 0xA, 0xB: return [[s, d, oben]]
        case 0xC: let p = UInt8(b >> 24 & 0x7F); return a & 1 == 1 ? [[0xB0 | k, 0, UInt8(b >> 8 & 0x7F)], [0xB0 | k, 32, UInt8(b & 0x7F)], [s, p]] : [[s, p]]
        case 0xD: return [[s, oben]]
        case 0xE: return [[s, UInt8(b >> 18 & 0x7F), oben]]
        default: return []
        }
    }
}
