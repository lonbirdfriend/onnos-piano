// swiftc App/UmpZerleger.swift App/Bereich.swift zerleger-probe.swift -o probe && ./probe   (geht auch unter Linux)
@main enum Probe {
    static func main() {
        var schlecht = 0, z = UmpZerleger()
        func ok(_ was: String, _ ja: Bool) { print((ja ? "ok      " : "FEHLER  ") + was); if !ja { schlecht += 1 } }
        ok("Taste an, Taste aus", z.nimm([0x2090_3C64, 0x2080_3C00]) == [[0x90, 60, 100], [0x80, 60, 0]])
        ok("Programmwechsel hat zwei Bytes", z.nimm([0x20C1_0500]) == [[0xC1, 5]])
        ok("Takt ja, Lebenszeichen nein", z.nimm([0x10F8_0000, 0x10FE_0000, 0x10F2_1020]) == [[0xF8], [0xF2, 16, 32]])
        ok("SysEx in einem Stück", z.nimm([0x3004_7E7F, 0x0601_0000]) == [[0xF0, 0x7E, 0x7F, 6, 1, 0xF7]])
        ok("SysEx Anfang", z.nimm([0x3016_0102, 0x0304_0506]) == [])
        ok("SysEx Mitte, dazwischen ein Ton", z.nimm([0x3026_0708, 0x090A_0B0C, 0x2090_4040]) == [[0x90, 64, 64]])
        ok("SysEx Ende", z.nimm([0x3031_0D00, 0]) == [[0xF0] + (1...13).map { UInt8($0) } + [0xF7]])
        ok("SysEx ohne Anfang", z.nimm([0x3031_0D00, 0]) == [])
        ok("MIDI 2.0: leise bleibt hörbar", z.nimm([0x4090_3C00, 0x0001_0000]) == [[0x90, 60, 1]])
        ok("MIDI 2.0: Rad in der Mitte", z.nimm([0x40E0_0000, 0x8000_0000]) == [[0xE0, 0, 64]])
        ok("MIDI 2.0: Programm mit Bank", z.nimm([0x40C0_0001, 0x0700_0203]) == [[0xB0, 0, 2], [0xB0, 32, 3], [0xC0, 7]])
        ok("Abgeschnitten", z.nimm([0x4090_3C00]) == [])
        ok("Bereiche", Bereich.lies("bytes=0-99", 50) == 0..<50 && Bereich.lies("bytes=10-", 50) == 10..<50 && Bereich.lies("bytes=-5", 50) == 45..<50 && Bereich.lies("bytes=2-3", 50) == 2..<4)
        ok("Falsche Bereiche", Bereich.lies("bytes=50-", 50) == nil && Bereich.lies("bytes=5-2", 50) == nil && Bereich.lies("x", 50) == nil && Bereich.lies("bytes=-5", 0) == nil)
        if schlecht > 0 { fatalError("\(schlecht) Fehler") }
    }
}
