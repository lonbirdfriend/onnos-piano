#if !targetEnvironment(simulator)
import CoreAudioKit
#endif
import UIKit

// Das Fenster „Keyboard verbinden“: was angeschlossen ist, Suche über Bluetooth, MIDI übers WLAN
final class Keyboards: UITableViewController {
    private let midi: Midi
    private var da: [String] { midi.ports.filter { $0.art == "input" }.map(\.name) }

    init(_ midi: Midi) { self.midi = midi; super.init(style: .insetGrouped) }
    @available(*, unavailable) required init?(coder: NSCoder) { fatalError() }

    override func viewDidLoad() {
        super.viewDidLoad()
        title = wort("Keyboard verbinden")
        navigationItem.rightBarButtonItem = UIBarButtonItem(barButtonSystemItem: .done, target: self, action: #selector(fertig))
        tableView.register(UITableViewCell.self, forCellReuseIdentifier: "z")
    }
    @objc private func fertig() { dismiss(animated: true) }
    func neu() { if isViewLoaded { tableView.reloadData() } }

    override func numberOfSections(in t: UITableView) -> Int { 2 }
    override func tableView(_ t: UITableView, numberOfRowsInSection s: Int) -> Int { s == 0 ? max(1, da.count) : 2 }
    override func tableView(_ t: UITableView, titleForHeaderInSection s: Int) -> String? { s == 0 ? wort("Angeschlossen") : wort("Ohne Kabel") }
    override func tableView(_ t: UITableView, titleForFooterInSection s: Int) -> String? { s == 0 ? wort("Mit USB-Kabel: anstecken, fertig. Am Lightning-Anschluss braucht es den USB-Adapter für Kameras.") : wort("Übers WLAN kannst du dich zum Beispiel vom Mac aus verbinden, im Programm Audio-MIDI-Setup.") }
    override func tableView(_ t: UITableView, cellForRowAt i: IndexPath) -> UITableViewCell {
        let z = t.dequeueReusableCell(withIdentifier: "z", for: i); var c = z.defaultContentConfiguration()
        z.accessoryType = .none; z.accessoryView = nil; z.selectionStyle = .none
        switch (i.section, i.row) {
        case (0, let n):
            let l = da
            c.text = l.isEmpty ? wort("Noch kein Keyboard gefunden") : n < l.count ? l[n] : ""
            c.image = UIImage(systemName: l.isEmpty ? "cable.connector" : "pianokeys")
            if l.isEmpty { c.textProperties.color = .secondaryLabel }
        case (_, 0):
            c.text = wort("Bluetooth-Keyboard suchen"); c.image = UIImage(systemName: "dot.radiowaves.left.and.right")
            z.accessoryType = .disclosureIndicator; z.selectionStyle = .default
        default:
            c.text = wort("MIDI übers WLAN"); c.image = UIImage(systemName: "wifi")
            let s = UISwitch(); s.isOn = Midi.netz; s.addTarget(self, action: #selector(netz(_:)), for: .valueChanged); s.accessibilityLabel = c.text
            z.accessoryView = s
        }
        z.contentConfiguration = c
        return z
    }
    @objc private func netz(_ s: UISwitch) { Midi.netz = s.isOn }
    override func tableView(_ t: UITableView, didSelectRowAt i: IndexPath) {
        t.deselectRow(at: i, animated: true)
        guard i.section == 1, i.row == 0 else { return }
        #if targetEnvironment(simulator)
        let a = UIAlertController(title: nil, message: "Bluetooth gibt es im Simulator nicht.", preferredStyle: .alert); a.addAction(UIAlertAction(title: "OK", style: .default)); present(a, animated: true)
        #else
        navigationController?.pushViewController(CABTMIDICentralViewController(), animated: true)
        #endif
    }
}
