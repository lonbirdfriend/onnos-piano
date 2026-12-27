import AppKit

// Einstieg, Lebenslauf und Menü. Fenster und Seite: Ansicht.swift
@main
@MainActor
enum Start {
    private static let programm = Programm() // NSApplication hält seinen Vertreter nicht fest
    static func main() {
        let a = NSApplication.shared
        a.delegate = programm
        a.setActivationPolicy(.regular)
        a.run()
    }
}

@MainActor
final class Programm: NSObject, NSApplicationDelegate {
    private lazy var ansicht = Ansicht(Werte.name)
    private var geht = false

    func applicationWillFinishLaunching(_ n: Notification) {
        // Gehaltene Tasten sind hier Klaviertasten, keine Auswahl von Akzenten
        UserDefaults.standard.register(defaults: ["ApplePressAndHoldEnabled": false])
        NSWindow.allowsAutomaticWindowTabbing = false
        Ablage.raeumeAuf()
        NSApplication.shared.mainMenu = Menue.bau()
    }
    func applicationDidFinishLaunching(_ n: Notification) {
        ansicht.zeige()
        NSApplication.shared.activate(ignoringOtherApps: true)
    }
    // Doppelklick auf eine Datei, Datei aufs Symbol gezogen, Verweis aus der Anmelde-Mail
    func application(_ a: NSApplication, open l: [URL]) { ansicht.oeffne(l) }
    func applicationSupportsSecureRestorableState(_ a: NSApplication) -> Bool { true }
    func applicationShouldTerminateAfterLastWindowClosed(_ a: NSApplication) -> Bool { true }
    // Erst sichern, dann gehen
    func applicationShouldTerminate(_ a: NSApplication) -> NSApplication.TerminateReply {
        if geht { return .terminateNow }
        geht = true
        ansicht.sichere { NSApplication.shared.reply(toApplicationShouldTerminate: true) }
        return .terminateLater
    }

    @objc func oeffnen(_ von: Any?) { ansicht.waehle(mehrere: true) { [weak self] l in self?.ansicht.oeffne(l) } }
    @objc func keyboard(_ von: Any?) { ansicht.zeigeBluetooth() }
    @objc func hilfe(_ von: Any?) {
        let deutsch = Bundle.main.preferredLocalizations.first?.hasPrefix("de") ?? true
        if let u = URL(string: Werte.seite + (deutsch ? "/fragen.html" : "/en/questions.html")) { NSWorkspace.shared.open(u) }
    }
}

// Ein Punkt ohne Ziel geht an das Fenster, die Seite oder an Programm, wer ihn eben kennt
@MainActor
enum Menue {
    private static func punkt(_ titel: String, _ tat: Selector?, _ taste: String = "", _ dazu: NSEvent.ModifierFlags = .command) -> NSMenuItem {
        let p = NSMenuItem(title: titel, action: tat, keyEquivalent: taste)
        if !taste.isEmpty { p.keyEquivalentModifierMask = dazu }
        return p
    }
    static func bau() -> NSMenu {
        let alle = NSMenu(), name = Werte.name
        func menue(_ titel: String, _ l: [NSMenuItem]) -> NSMenu {
            let m = NSMenu(title: titel), p = NSMenuItem(title: titel, action: nil, keyEquivalent: "")
            for x in l { m.addItem(x) }
            p.submenu = m
            alle.addItem(p)
            return m
        }
        func mit(_ text: String) -> String { String(format: text, name) }
        let dienste = NSMenu(title: wort("Dienste")), dienst = punkt(wort("Dienste"), nil)
        dienst.submenu = dienste
        NSApplication.shared.servicesMenu = dienste
        _ = menue(name, [
            punkt(mit(wort("Über %@")), #selector(NSApplication.orderFrontStandardAboutPanel(_:))), .separator(), dienst, .separator(),
            punkt(mit(wort("%@ ausblenden")), #selector(NSApplication.hide(_:)), "h"), punkt(wort("Andere ausblenden"), #selector(NSApplication.hideOtherApplications(_:)), "h", [.command, .option]),
            punkt(wort("Alle einblenden"), #selector(NSApplication.unhideAllApplications(_:))), .separator(),
            punkt(mit(wort("%@ beenden")), #selector(NSApplication.terminate(_:)), "q"),
        ])
        _ = menue(wort("Ablage"), [
            punkt(wort("Öffnen …"), #selector(Programm.oeffnen(_:)), "o"), punkt(wort("Bluetooth-Keyboard verbinden …"), #selector(Programm.keyboard(_:))), .separator(),
            punkt(wort("Fenster schließen"), #selector(NSWindow.performClose(_:)), "w"),
        ])
        // Im Studio nimmt die Seite diese Kürzel selbst. Hier kommen sie erst an, wenn sie nichts damit anfängt, also in Textfeldern
        _ = menue(wort("Bearbeiten"), [
            punkt(wort("Widerrufen"), Selector(("undo:")), "z"), punkt(wort("Wiederholen"), Selector(("redo:")), "z", [.command, .shift]), .separator(),
            punkt(wort("Ausschneiden"), #selector(NSText.cut(_:)), "x"), punkt(wort("Kopieren"), #selector(NSText.copy(_:)), "c"), punkt(wort("Einsetzen"), #selector(NSText.paste(_:)), "v"),
            punkt(wort("Alles auswählen"), #selector(NSText.selectAll(_:)), "a"),
        ])
        _ = menue(wort("Darstellung"), [punkt(wort("Vollbild"), #selector(NSWindow.toggleFullScreen(_:)), "f", [.command, .control])])
        NSApplication.shared.windowsMenu = menue(wort("Fenster"), [
            punkt(wort("Im Dock ablegen"), #selector(NSWindow.performMiniaturize(_:)), "m"), punkt(wort("Zoomen"), #selector(NSWindow.performZoom(_:))), .separator(),
            punkt(wort("Alle nach vorne bringen"), #selector(NSApplication.arrangeInFront(_:))),
        ])
        NSApplication.shared.helpMenu = menue(wort("Hilfe"), [punkt(wort("Fragen und Antworten"), #selector(Programm.hilfe(_:)))])
        return alle
    }
}
