// Liest „bytes=0-99“, „bytes=100-“ und „bytes=-50“. nil heißt: gibt es in dieser Datei nicht. Mehrere Bereiche auf einmal fragt WebKit nicht
enum Bereich {
    static func lies(_ text: String, _ gross: Int) -> Range<Int>? {
        guard text.hasPrefix("bytes=") else { return nil }
        let t = text.dropFirst(6).split(separator: "-", maxSplits: 1, omittingEmptySubsequences: false)
        guard t.count == 2 else { return nil }
        if t[0].isEmpty { guard let n = Int(t[1]), n > 0, gross > 0 else { return nil }; return max(0, gross - n)..<gross }
        guard let a = Int(t[0]), a >= 0, a < gross else { return nil }
        if t[1].isEmpty { return a..<gross }
        guard let b = Int(t[1]), b >= a else { return nil }
        return a..<(min(b, gross - 1) + 1)
    }
}
