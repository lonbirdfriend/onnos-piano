import XCTest

// Läuft im Simulator, auf GitHub angestoßen von .github/workflows/app-ios.yml. Mit der Ersatzseite (ersatz.py) zählt testGrundlagen, mit dem echten Programm testKlavier
final class Pruefung: XCTestCase {
    private let app = XCUIApplication(), system = XCUIApplication(bundleIdentifier: "com.apple.springboard")
    private var schild: XCUIElement { app.descendants(matching: .any)["pruefung"] }

    override func setUp() { continueAfterFailure = true }

    private func starte(_ js: String, _ sprache: String = "de") {
        app.launchEnvironment["ONNO_PRUEF"] = js
        app.launchArguments = ["-AppleLanguages", "(\(sprache))", "-AppleLocale", sprache == "de" ? "de_DE" : "en_US"]
        app.launch()
    }
    private var stand: String { schild.exists ? schild.label : "" }
    // Wartet auf einen Zwischenstand und tut solange immer wieder etwas
    @discardableResult private func warte(_ frist: Double, _ gut: (String) -> Bool, _ tu: () -> Void = {}) -> String {
        let bis = Date() + frist
        while Date() < bis { let s = stand; if gut(s) || s.hasPrefix("ENDE") { return s }; tu(); usleep(400_000) }
        return stand
    }
    private func ende(_ frist: Double, _ tu: () -> Void = {}) throws -> [String: Any] {
        let s = warte(frist, { $0.hasPrefix("ENDE") }, tu)
        print("ERGEBNIS \(UIDevice.current.name): \(s)")
        let a = XCTAttachment(string: s); a.name = "ergebnis"; a.lifetime = .keepAlways; add(a)
        return try XCTUnwrap(JSONSerialization.jsonObject(with: Data(s.dropFirst(5).utf8)) as? [String: Any], s)
    }
    private func bild(_ name: String) { usleep(300_000); let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a) }
    private func erlaube() { let a = system.alerts.firstMatch; if a.exists { bild("erlaubnis"); a.buttons.element(boundBy: a.buttons.count - 1).tap() } }
    private func tippe(_ x: Double, _ y: Double) { app.coordinate(withNormalizedOffset: CGVector(dx: x, dy: y)).tap() }

    private static let kopf = """
    const r = {}, ios = x => webkit.messageHandlers.ios.postMessage(x), warte = ms => new Promise(j => setTimeout(j, ms)), stand = t => ios({ was: 'stand', text: t });
    const t = async (n, f, frist = 8000) => { try { r[n] = await Promise.race([f(), warte(frist).then(() => 'FEHLER keine Antwort')]); } catch (e) { r[n] = 'FEHLER ' + (e && e.name) + ': ' + (e && e.message || e); } if (r[n] === undefined) r[n] = null; };
    const db = () => new Promise((j, n) => { const a = indexedDB.open('pruefung', 1); a.onupgradeneeded = () => a.result.createObjectStore('x'); a.onsuccess = () => j(a.result); a.onerror = () => n(a.error); });
    const lies = async () => { const d = await db(); return new Promise((j, n) => { const a = d.transaction('x').objectStore('x').get('k'); a.onsuccess = () => j(a.result ? a.result.length : 0); a.onerror = () => n(a.error); }); };
    const schreib = async () => { const d = await db(); return new Promise((j, n) => { const v = d.transaction('x', 'readwrite'); v.objectStore('x').put(new Uint8Array(3e5), 'k'); v.oncomplete = () => j(true); v.onerror = () => n(v.error); }); };
    const grund = async () => { await t('herkunft', async () => location.origin); await t('sicher', async () => isSecureContext); await t('adresse', async () => new URL('/x?y=1', location.origin).origin); await t('gemerkt', async () => localStorage.getItem('pruefung')); await t('gelesen', lies); await t('geschrieben', schreib); localStorage.setItem('pruefung', 'da'); await t('dauerhaft', async () => [await navigator.storage.persisted(), await navigator.storage.persist()]); await t('platz', async () => Math.round((await navigator.storage.estimate()).quota / 1e6)); await t('sitzung', async () => navigator.audioSession ? navigator.audioSession.type : 'keine'); await t('subtle', async () => (await crypto.subtle.digest('SHA-256', new Uint8Array(3))).byteLength); await t('browser', async () => navigator.userAgent); };
    const keyboard = async () => { await t('midi', async () => { const an = await ios({ was: 'probekeyboard' }); await warte(600); const m = await navigator.requestMIDIAccess(); for (let i = 0; i < 20 && !m.inputs.size; i++) await warte(100); const e = [...m.inputs.values()].find(x => x.name.includes('Probe')); if (!e) return ['kein Port', an, m.inputs.size]; return new Promise(async j => { const l = [], hin = performance.now(); e.addEventListener('midimessage', x => { l.push([...x.data], Math.round(x.timeStamp - hin), Math.round(performance.now() - hin)); if (l.length > 5) j([an, ...l]); }); await ios({ was: 'probeton', worte: [0x20903C64] }); await warte(500); await ios({ was: 'probeton', worte: [0x20803C00] }); setTimeout(() => j([an, 'zu wenig', ...l]), 3000); }); }); };

    """

    func testGrundlagen() throws {
        starte(Self.kopf + """
        if ((await fetch('/spielen/klein.wasm')).status !== 200) return { ersatz: false };
        await grund(); await t('modul', async () => window.modul); await t('schloss', () => navigator.locks.request('x', async () => true));
        await t('strom', async () => (await WebAssembly.compileStreaming(fetch('/spielen/klein.wasm'))) instanceof WebAssembly.Module);
        await t('bereich', async () => { const a = await fetch('/spielen/gross.bin', { headers: { Range: 'bytes=300-309' } }), b = new Uint8Array(await a.arrayBuffer()); return [a.status, b.length, b[0], a.headers.get('content-range')]; });
        await t('gross', async () => { const ab = performance.now(), b = await (await fetch('/spielen/gross.bin')).arrayBuffer(); return [b.byteLength, Math.round(performance.now() - ab)]; });
        await t('abbruch', async () => { const l = []; for (let i = 0; i < 12; i++) { const c = new AbortController(); const p = fetch('/spielen/gross.bin?' + i, { signal: c.signal }).then(a => a.arrayBuffer()).then(() => 'ganz', e => e.name); setTimeout(() => c.abort(), i * 3); l.push(p); } return (await Promise.all(l)).filter(x => x === 'AbortError').length; });
        await t('fehlt', async () => (await fetch('/gibtsnicht.js')).status); await t('hinaus', async () => (await fetch('/../../Info.plist')).status); await t('umlaut', async () => (await fetch('/spielen/' + encodeURIComponent('Ü ♯.txt'))).text());
        await t('sofort', async () => { const x = new XMLHttpRequest(); x.open('GET', '/spielen/gross.bin', false); x.overrideMimeType('text/plain; charset=x-user-defined'); x.send(); return [x.status, x.responseText.length, x.responseText.charCodeAt(200) & 255]; });
        await t('arbeiter', () => new Promise((j, n) => { const w = new Worker('/spielen/dienst.js', { type: 'module' }); w.onmessage = e => j(e.data); w.onerror = e => n(new Error('Worker ' + e.message)); w.postMessage(0); }));
        await t('worklet', async () => { const c = new AudioContext(); await c.audioWorklet.addModule('/spielen/worklet.js'); const k = new AudioWorkletNode(c, 'probe', { numberOfInputs: 0 }), m = c.createAnalyser(); const da = new Promise(j => k.port.onmessage = e => j(e.data)); k.connect(m).connect(c.destination); await c.resume(); await da; await warte(400); const f = new Float32Array(512); m.getFloatTimeDomainData(f); window.C = c; return [c.state, c.sampleRate, Math.max(...f).toFixed(2), (c.baseLatency * 1000).toFixed(1), c.currentTime > .1]; });
        await t('mikro', async () => { const s = await navigator.mediaDevices.getUserMedia({ audio: { echoCancellation: false } }), a = [s.getAudioTracks()[0].label, navigator.audioSession && navigator.audioSession.type]; s.getTracks().forEach(x => x.stop()); await warte(300); a.push(navigator.audioSession && navigator.audioSession.type); return a; }, 25000);
        await t('info', () => new Promise(j => { window.onnoAntwort = (n, g, w) => j([n, g, w]); webkit.messageHandlers.onno.postMessage(JSON.stringify({ nr: 7, was: 'info' })); }));
        await t('ausgesperrt', async () => { try { await fetch('https://example.com/'); return 'offen'; } catch { return 'zu'; } });
        const vorbei = []; window.onnoEreignis = (w, x) => vorbei.push([w, x]);
        await t('midi', async () => { webkit.messageHandlers.onno.postMessage(JSON.stringify({ nr: 8, was: 'midi.auf' })); await warte(500); const an = await ios({ was: 'probekeyboard' }); await warte(700); const an2 = await ios({ was: 'probeton', worte: [0x20903C64] }); await warte(400); return [an, an2, Math.round(performance.now()), ...vorbei]; }); vorbei.length = 0;
        await stand('frage'); await t('frage', async () => confirm('Wirklich?'), 20000);
        await stand('hintergrund'); await t('ruhe', async () => { for (let i = 0; i < 300 && !vorbei.some(x => x[0] === 'weiter'); i++) await warte(100); await warte(1500); return [vorbei.map(x => x[0]), window.C && C.state, document.hidden]; }, 40000);
        return r;
        """)
        warte(60, { $0 == "frage" }, erlaube)
        bild("ersatz")
        if stand == "frage" { let k = app.alerts.firstMatch; if k.waitForExistence(timeout: 5) { bild("frage"); k.buttons["OK"].tap() } }
        if warte(15, { $0 == "hintergrund" }) == "hintergrund" { XCUIDevice.shared.press(.home); sleep(3); app.activate() }
        let r = try ende(60)
        try XCTSkipIf(r["ersatz"] as? Bool == false, "Echtes Programm")
        XCTAssertEqual(r["herkunft"] as? String, "onno://app"); XCTAssertEqual(r["sicher"] as? Bool, true); XCTAssertEqual(r["frage"] as? Bool, true); XCTAssertEqual(r["fehlt"] as? Int, 404)
        for (k, w) in r where "\(w)".contains("FEHLER") { XCTFail("\(k): \(w)") }
        // Von vorn: Ist noch alles da? Dazu ein Blatt mit einer zweiten Seite
        app.terminate()
        starte(Self.kopf + "await grund(); await stand('blatt'); await warte(6000); return r;", "en")
        warte(30, { $0 == "blatt" }); app.links["Datenschutz"].firstMatch.tap(); sleep(2); bild("blatt")
        let z = try ende(30)
        XCTAssertEqual(z["gemerkt"] as? String, "da"); XCTAssertEqual(z["gelesen"] as? Int, 300_000)
    }

    func testKlavier() throws {
        starte(Self.kopf + """
        if ((await fetch('/spielen/klein.wasm')).status === 200) return { ersatz: true };
        const ab = performance.now(); let laut = 0; const da = () => window.kern && document.documentElement.classList.contains('da'), /* der lauteste Augenblick der ganzen Zeit */ horch = async ms => { laut = 0; for (const bis = performance.now() + ms; performance.now() < bis;) { laut = Math.max(laut, K.M.klang_pegel(0)); await warte(20); } return +laut.toFixed(4); };
        await t('da', async () => { while (!da()) await warte(100); return Math.round(performance.now() - ab); }, 170000); if (!da()) { r.fehler = window.letzterFehler || document.getElementById('satz').textContent; return r; }
        await stand('da'); await warte(4000); await grund(); await t('ton', () => horch(6000), 20000); await t('laeuft', async () => [K.laeuft(), K.M.klang_verzug()]);
        await t('mikro', async () => { const s = await navigator.mediaDevices.getUserMedia({ audio: true }), a = [s.getAudioTracks().length, navigator.audioSession.type]; s.getTracks().forEach(x => x.stop()); await warte(600); a.push(navigator.audioSession.type, K.laeuft()); return a; }, 30000);
        await keyboard(); await t('tastenton', async () => { const p = horch(2000); await ios({ was: 'probeton', worte: [0x20904064] }); const l = await p; await ios({ was: 'probeton', worte: [0x20804000] }); return l; });
        await stand('hintergrund'); let weg = false; document.addEventListener('visibilitychange', () => { if (document.hidden) weg = true; }); await t('zurueck', async () => { for (let i = 0; i < 600 && !(weg && !document.hidden); i++) await warte(100); await warte(2500); const l = K.laeuft(), p = horch(2000); await ios({ was: 'probeton', worte: [0x20904364] }); const h = await p; await ios({ was: 'probeton', worte: [0x20804300] }); return [weg, l, h]; }, 90000);
        for (const o of ['Studio', 'Songs', 'Lernen', 'Looper', 'Instrumente']) { kern.Sag('geh\\0' + o); await warte(1500); await stand('bild-' + o); await warte(1600); }
        await t('takt', () => new Promise(j => { let n = 0; const a = performance.now(), f = () => { if (++n < 90) requestAnimationFrame(f); else j(Math.round(9e4 / (performance.now() - a))); }; requestAnimationFrame(f); })); r.fehler = window.letzterFehler || null; r.groesse = [innerWidth, innerHeight, devicePixelRatio]; return r;
        """)
        sleep(1); bild("start")
        let da = warte(180, { $0 == "da" }, erlaube)
        try XCTSkipIf(da.contains("\"ersatz\":true"), "Nur die Ersatzseite")
        sleep(1); bild("da")
        warte(60, { $0 == "hintergrund" }) { erlaube(); if !system.alerts.firstMatch.exists { tippe(0.5, 0.86) } }
        bild("gespielt")
        if stand == "hintergrund" { XCUIDevice.shared.press(.home); sleep(3); app.activate(); sleep(1); bild("zurueck") }
        for o in ["Studio", "Songs", "Lernen", "Looper", "Instrumente"] { warte(40, { $0 == "bild-" + o }); bild("seite-" + o) }
        let r = try ende(30)
        XCTAssertEqual(r["sicher"] as? Bool, true); XCTAssertTrue(r["da"] is Int, "\(r["fehler"] ?? "")")
        XCTAssertGreaterThan(max(r["ton"] as? Double ?? 0, r["tastenton"] as? Double ?? 0), 0, "Kein Ton")
        let zu = r["zurueck"] as? [Any] ?? []; XCTAssertEqual(zu.first as? Bool, true, "Die Seite hat vom Hintergrund nichts gemerkt"); XCTAssertGreaterThan(zu.last as? Double ?? 0, 0.005, "Kein Ton nach der Rückkehr")
        XCTAssertEqual((r["midi"] as? [Any])?.contains { ($0 as? [Int]) == [144, 60, 100] }, true, "Keyboard kommt nicht an")
        for (k, w) in r where "\(w)".contains("FEHLER") { XCTFail("\(k): \(w)") }
        // Neustart auf Englisch: Der Spielstand muss noch da sein
        app.terminate()
        starte(Self.kopf + """
        const l = await new Promise((j, n) => { const a = indexedDB.open('onno-dateien', 1); a.onsuccess = () => { const b = a.result.transaction('dateien').objectStore('dateien').getAllKeys(); b.onsuccess = () => { a.result.close(); j(b.result); }; b.onerror = () => n(b.error); }; a.onerror = () => n(a.error); }); r.dateien = l;
        await grund(); await t('da', async () => { while (!(window.kern && document.documentElement.classList.contains('da'))) await warte(100); return true; }, 170000); await warte(6000); await stand('da'); await warte(2500); r.fehler = window.letzterFehler || null; return r;
        """, "en")
        if UIDevice.current.userInterfaceIdiom == .pad { XCUIDevice.shared.orientation = .landscapeLeft }
        warte(180, { $0 == "da" }); bild("neustart-en")
        let z = try ende(20)
        XCTAssertEqual(z["gemerkt"] as? String, "da"); XCTAssertEqual(z["gelesen"] as? Int, 300_000); XCTAssertFalse((z["dateien"] as? [Any] ?? []).isEmpty, "Kein Spielstand")
        // Dateien aus anderen Apps, das Fenster für Keyboards, Teilen, und was passiert, wenn iOS den Prozess der Seite beendet
        app.terminate()
        starte(Self.kopf + """
        await t('da', async () => { while (!(window.kern && document.documentElement.classList.contains('da'))) await warte(100); return true; }, 170000);
        /* erst jetzt, huelle.js setzt onnoAntwort beim Laden */ let n = 90000; const alt = window.onnoAntwort, da = new Map(); window.onnoAntwort = (m, g, w) => da.has(m) ? da.get(m)([g, w]) : alt(m, g, w); const H = (was, a) => new Promise(j => { da.set(++n, j); webkit.messageHandlers.onno.postMessage(JSON.stringify({ nr: n, was, ...a })); }), b64 = b => btoa(String.fromCharCode(...b));
        const noten = [0, 0x90, 60, 80, 0x60, 0x80, 60, 0, 0, 0x90, 64, 80, 0x60, 0x80, 64, 0, 0, 0x90, 67, 80, 0x60, 0x80, 67, 0, 0, 0xFF, 0x2F, 0], mid = [77, 84, 104, 100, 0, 0, 0, 6, 0, 0, 0, 1, 0, 96, 77, 84, 114, 107, 0, 0, 0, noten.length, ...noten];
        await ios({ was: 'probedatei', name: 'Probe Lied.mid', daten: b64(mid) }); await warte(5000); await stand('bild-mid'); await warte(2500); void onnoIos.geh('Studio'); await warte(2500); await stand('bild-kurz'); await warte(2500);
        await t('fenster', () => H('bluetooth', {})); await stand('fenster'); await warte(5000);
        const gib = () => { H('speichern', { name: 'Probe Ü.txt', art: 'text/plain', teil: 1, teile: 2, daten: btoa('Moin ') }); return H('speichern', { name: 'Probe Ü.txt', art: 'text/plain', teil: 2, teile: 2, daten: btoa('Onno') }); };
        await ios({ was: 'probeblick', popover: true }); await stand('popover'); await t('popover', gib, 25000); r.blick1 = await ios({ was: 'probeblick', popover: false }); await warte(1500);
        await stand('teilen'); await t('teilen', gib, 40000); r.blick2 = await ios({ was: 'probeblick' }); await warte(1500);
        /* Das Fenster verschwindet, ohne dass sich das System meldet */ await t('weg', () => { const p = H('teilen', { adresse: 'https://example.com/', titel: 'x' }); warte(2500).then(() => ios({ was: 'probeweg' })); return p; }, 12000);
        await t('unfug', () => H('oeffne', { adresse: 'javascript:alert(1)' }).then(x => x[0])); await warte(500); await stand('absturz ' + JSON.stringify(r)); await warte(3000); await ios({ was: 'probeabsturz' }); return null;
        """)
        for o in ["bild-mid", "bild-kurz"] { warte(180, { $0 == o }); bild(o) }
        warte(20, { $0 == "fenster" }); sleep(1); bild("keyboards"); app.navigationBars.buttons.firstMatch.tap()
        for o in ["popover", "teilen"] {
            guard warte(40, { $0 == o || $0.hasPrefix("absturz") }) == o else { continue }
            let liste = app.otherElements["ActivityListView"].firstMatch; _ = liste.waitForExistence(timeout: 8); sleep(2); bild(o)
            // Ein Knopf, wo es einen gibt, sonst daneben tippen, zuletzt wischen
            let kreuz = app.buttons.matching(NSPredicate(format: "identifier == 'header.closeButton' OR label IN {'Close', 'Schließen'}")).firstMatch
            for w in 1...3 where stand == o {
                print("ERGEBNIS \(o) \(w): Liste \(liste.exists), Knopf \(kreuz.exists ? "\(kreuz.label) \(kreuz.frame)" : "keiner")")
                if w == 1, kreuz.exists { kreuz.coordinate(withNormalizedOffset: CGVector(dx: 0.5, dy: 0.5)).tap() } else if w == 1, o == "teilen", UIDevice.current.userInterfaceIdiom == .phone { tippe(0.954, 0.095) } else if w < 3 { tippe(0.02, 0.5) } else { app.coordinate(withNormalizedOffset: CGVector(dx: 0.5, dy: 0.1)).press(forDuration: 0.05, thenDragTo: app.coordinate(withNormalizedOffset: CGVector(dx: 0.5, dy: 0.98))) }
                sleep(2)
            }
            if stand == o { bild(o + "-offen") }
        }
        let s = warte(65, { $0.hasPrefix("absturz") }); print("ERGEBNIS Dateien: \(s)"); XCTAssertTrue(s.contains("\"teilen\":[true,{\"gut\":false}]"), s); XCTAssertTrue(s.contains("\"weg\":[true,{\"gut\":false}]"), s); XCTAssertTrue(s.contains("\"unfug\":false"), s)
        let bis = Date() + 60; while Date() < bis, stand != "NEU GELADEN" { usleep(300_000) }
        XCTAssertEqual(stand, "NEU GELADEN"); sleep(8); bild("nach-absturz")
    }
}
