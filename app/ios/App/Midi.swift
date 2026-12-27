import CoreMIDI
import Foundation

// Keyboards über CoreMIDI: USB, Bluetooth und Netzwerk kommen hier alle auf demselben Weg an
final class Midi {
    struct Port: Equatable { let id: String, name: String, art: String }

    var beiPorts: (([Port]) -> Void)?
    var beiDaten: (([(port: String, zeit: UInt64, bytes: [UInt8])]) -> Void)?
    private(set) var ports: [Port] = []

    private var kunde = MIDIClientRef(), ein = MIDIPortRef(), aus = MIDIPortRef(), an = false, bestellt = false
    private var quellen: [Int32: MIDIEndpointRef] = [:], ziele: [String: MIDIEndpointRef] = [:]
    // Ab hier geteilt mit dem Faden von CoreMIDI, nur mit Schloss anfassen
    private let schloss = NSLock()
    private var zerleger: [Int32: UmpZerleger] = [:], wartet: [(port: String, zeit: UInt64, bytes: [UInt8])] = []

    // Verbindet alles, was da ist. Ab jetzt meldet sich beiPorts bei jeder Änderung
    func auf() -> Bool {
        if !an {
            if kunde == 0, MIDIClientCreateWithBlock("Onnos Klavier" as CFString, &kunde, { [weak self] _ in DispatchQueue.main.async { self?.schauBald() } }) != noErr { kunde = 0; return false }
            if ein == 0, MIDIInputPortCreateWithProtocol(kunde, "Eingang" as CFString, ._1_0, &ein, { [weak self] liste, quelle in self?.angekommen(liste, quelle) }) != noErr { ein = 0; return false }
            if aus == 0, MIDIOutputPortCreate(kunde, "Ausgang" as CFString, &aus) != noErr { aus = 0 }
            #if !os(macOS) // dort stellt man das Netzwerk im Audio-MIDI-Setup ein
            NotificationCenter.default.addObserver(forName: Notification.Name(MIDINetworkNotificationSessionDidChange), object: nil, queue: .main) { [weak self] _ in self?.schauBald() }
            #endif
            an = true
        }
        schau()
        return true
    }
    // Beim Anstecken kommen etliche Meldungen hintereinander
    private func schauBald() {
        guard !bestellt else { return }
        bestellt = true
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.1) { [weak self] in self?.bestellt = false; self?.schau() }
    }
    private func schau() {
        var l: [Port] = [], neu: [Int32: MIDIEndpointRef] = [:], hin: [String: MIDIEndpointRef] = [:]
        for i in 0..<MIDIGetNumberOfSources() {
            let e = MIDIGetSource(i); guard let nr = brauchbar(e) else { continue }
            neu[nr] = e; l.append(Port(id: "e\(nr)", name: Self.name(e), art: "input"))
        }
        for i in 0..<MIDIGetNumberOfDestinations() {
            let e = MIDIGetDestination(i); guard let nr = brauchbar(e) else { continue }
            hin["a\(nr)"] = e; l.append(Port(id: "a\(nr)", name: Self.name(e), art: "output"))
        }
        for (nr, e) in quellen where neu[nr] != e {
            MIDIPortDisconnectSource(ein, e); quellen[nr] = nil
            schloss.lock(); zerleger[nr] = nil; schloss.unlock()
        }
        for (nr, e) in neu where quellen[nr] == nil {
            // Die Nummer reist als Zeiger mit. Das Bit oben verhindert den leeren Zeiger
            if MIDIPortConnectSource(ein, e, UnsafeMutableRawPointer(bitPattern: UInt(UInt32(bitPattern: nr)) | 1 << 40)) == noErr { quellen[nr] = e }
        }
        #if DEBUG
        if probe { l.append(Port(id: "e1", name: "Probekeyboard", art: "input")) }
        #endif
        ziele = hin; ports = l
        beiPorts?(l)
    }
    private func brauchbar(_ e: MIDIEndpointRef) -> Int32? {
        var weg: Int32 = 0, nr: Int32 = 0
        guard e != 0, MIDIObjectGetIntegerProperty(e, kMIDIPropertyUniqueID, &nr) == noErr else { return nil }
        if MIDIObjectGetIntegerProperty(e, kMIDIPropertyOffline, &weg) == noErr, weg != 0 { return nil }
        #if !os(macOS)
        // Der Netzwerkanschluss ist immer da. Als Keyboard zählt er erst, wenn am anderen Ende jemand ist
        if Self.text(e, kMIDIPropertyDriverOwner).contains("RTP"), MIDINetworkSession.default().connections().isEmpty { return nil }
        #endif
        return nr
    }
    private static func text(_ e: MIDIEndpointRef, _ was: CFString) -> String {
        var s: Unmanaged<CFString>?
        return MIDIObjectGetStringProperty(e, was, &s) == noErr ? (s?.takeRetainedValue() as String?) ?? "" : ""
    }
    private static func name(_ e: MIDIEndpointRef) -> String {
        for w in [kMIDIPropertyDisplayName, kMIDIPropertyName, kMIDIPropertyModel] { let n = text(e, w).trimmingCharacters(in: .whitespaces); if !n.isEmpty { return n } }
        return "MIDI"
    }

    // Läuft in dem eiligen Faden von CoreMIDI. MIDIEventList: Protokoll und Anzahl, dann je Paket Zeit (8), Zahl der Worte (4) und die Worte, ohne Lücken
    private func angekommen(_ liste: UnsafePointer<MIDIEventList>, _ quelle: UnsafeMutableRawPointer?) {
        let nr = Int32(bitPattern: UInt32(truncatingIfNeeded: UInt(bitPattern: quelle))), roh = UnsafeRawPointer(liste), port = "e\(nr)"
        var o = 8
        schloss.lock()
        let leer = wartet.isEmpty
        for _ in 0..<roh.load(fromByteOffset: 4, as: UInt32.self) {
            let zeit = roh.loadUnaligned(fromByteOffset: o, as: UInt64.self), n = Int(roh.loadUnaligned(fromByteOffset: o + 8, as: UInt32.self))
            guard n <= 64 else { break }
            let w = (0..<n).map { roh.loadUnaligned(fromByteOffset: o + 12 + 4 * $0, as: UInt32.self) }
            for b in zerleger[nr, default: UmpZerleger()].nimm(w) { wartet.append((port, zeit, b)) }
            o += 12 + 4 * n
        }
        let los = leer && !wartet.isEmpty
        schloss.unlock()
        // Ein Akkord wird so eine Nachricht an die Seite statt vieler
        if los { DispatchQueue.main.async { [weak self] in self?.gibWeiter() } }
    }
    private func gibWeiter() {
        schloss.lock(); let l = wartet; wartet.removeAll(keepingCapacity: true); schloss.unlock()
        if !l.isEmpty { beiDaten?(l) }
    }

    func sende(_ port: String, _ b: [UInt8]) -> Bool {
        guard an, aus != 0, let z = ziele[port], !b.isEmpty, b.count <= 60000 else { return false }
        let platz = max(1024, b.count + 256), roh = UnsafeMutableRawPointer.allocate(byteCount: platz, alignment: 8)
        defer { roh.deallocate() }
        let l = roh.bindMemory(to: MIDIPacketList.self, capacity: 1)
        _ = MIDIPacketListAdd(l, platz, MIDIPacketListInit(l), 0, b.count, b)
        return MIDISend(aus, z, l) == noErr
    }

    #if !os(macOS)
    // Aus, bis jemand es im Fenster „Keyboards“ einschaltet. Vorher fragt das System auch nicht nach dem lokalen Netz
    static var netz: Bool {
        get { MIDINetworkSession.default().isEnabled }
        set { let n = MIDINetworkSession.default(); n.connectionPolicy = newValue ? .anyone : .noOne; n.isEnabled = newValue }
    }
    #endif

    #if DEBUG
    // Ein erfundenes Keyboard zum Prüfen. Eine echte virtuelle Quelle erlaubt iOS nur Apps, die auch im Hintergrund klingen (sonst -10844), darum geht es gleich in den Empfang
    private var probe = false
    func probekeyboard() -> Int32 { probe = true; schau(); return 0 }
    func probeton(_ worte: [UInt32]) -> Int32 {
        var l = MIDIEventList(); let p = MIDIEventListInit(&l, ._1_0)
        _ = MIDIEventListAdd(&l, MemoryLayout<MIDIEventList>.size, p, mach_absolute_time(), worte.count, worte)
        angekommen(&l, UnsafeMutableRawPointer(bitPattern: 1 | 1 << 40)); return 0
    }
    #endif
}
