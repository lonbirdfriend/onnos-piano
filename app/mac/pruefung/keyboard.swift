import CoreMIDI
import Foundation

// Ein erfundenes Keyboard für pruefe.py: eine virtuelle MIDI-Quelle. Jede Zeile auf der Eingabe ist ein Wort (Universal MIDI Packet, hexadezimal), das gespielt wird
var kunde = MIDIClientRef(), quelle = MIDIEndpointRef()
var fehler = MIDIClientCreateWithBlock("Probe" as CFString, &kunde, nil)
if fehler == noErr { fehler = MIDISourceCreateWithProtocol(kunde, "Probekeyboard" as CFString, ._1_0, &quelle) }
print(fehler == noErr ? "DA" : "FEHLER \(fehler)")
fflush(stdout)
if fehler != noErr { exit(3) }
while let zeile = readLine() {
    guard let wort = UInt32(zeile, radix: 16) else { continue }
    var liste = MIDIEventList()
    withUnsafeMutablePointer(to: &liste) { l in
        let p = MIDIEventListInit(l, ._1_0)
        _ = MIDIEventListAdd(l, MemoryLayout<MIDIEventList>.size, p, mach_absolute_time(), 1, [wort])
        _ = MIDIReceivedEventList(quelle, l)
    }
}
