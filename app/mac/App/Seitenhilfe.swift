import Foundation

extension Werte {
    static let name = Bundle.main.object(forInfoDictionaryKey: "CFBundleDisplayName") as? String ?? "Onnos Klavier"
}

// Läuft auf der Seite, bevor deren eigenes Programm anfängt. Gegenstück zu app/ios/App/Nachhilfe.swift
enum Seitenhilfe {
    static let skript = #"""
    (() => {
      if (location.protocol !== 'onno:' || window.onnoMac) return; const mac = x => webkit.messageHandlers.mac.postMessage(x), warte = ms => new Promise(r => setTimeout(r, ms));
      window.onnoArt = 'mac'; // daran erkennt huelle.js den Mac

      // ---------- Dateiauswahl: Die Seite fragt erst einen Augenblick nach dem Klick, dann lässt WebKit sie nicht mehr ----------
      const klick = HTMLInputElement.prototype.click; HTMLInputElement.prototype.click = function () { if (this.type !== 'file') return klick.call(this);
        mac({ was: 'dateien', mehrere: this.multiple }).then(async l => { const t = new DataTransfer(); for (const d of l) t.items.add(new File([await (await fetch(d.adresse)).blob()], d.name, { type: d.art })); if (!l.length) { this.dispatchEvent(new Event('cancel', { bubbles: true })); return; } this.files = t.files; this.dispatchEvent(new Event('change', { bubbles: true })); }).catch(e => console.warn('Dateien: ' + e)); };

      // ---------- Ctrl und Klick ist auf dem Mac die rechte Maustaste. Cmd bleibt das, was woanders Strg ist ----------
      let rechts = false; for (const n of ['pointerdown', 'pointerup']) addEventListener(n, e => { if (!e.isTrusted || e.pointerType !== 'mouse' || e.button !== 0) return; if (n === 'pointerdown') rechts = e.ctrlKey; if (!rechts) return; if (n === 'pointerup') rechts = false;
        e.stopImmediatePropagation(); e.preventDefault(); e.target.dispatchEvent(new PointerEvent(n, { bubbles: true, cancelable: true, composed: true, view: window, pointerId: e.pointerId, pointerType: 'mouse', isPrimary: true, button: 2, buttons: n === 'pointerdown' ? 2 : 0, clientX: e.clientX, clientY: e.clientY, screenX: e.screenX, screenY: e.screenY, altKey: e.altKey, shiftKey: e.shiftKey, metaKey: e.metaKey })); }, true);

      // ---------- Dateien aus dem Finder ----------
      const sag = (...a) => window.kern.Sag(a.join('\0')), da = async () => { while (!window.kern || !document.documentElement.classList.contains('da')) await warte(150); await warte(400); };
      window.onnoMac = {
        async datei(name, adresse) { await da(); const b = new Uint8Array(await (await fetch(adresse)).arrayBuffer()); if (/\.song$/i.test(name)) { sag('song', name.replace(/\.song$/i, ''), new TextDecoder().decode(b)); return; }
          sag('geh', 'Songs'); await warte(900); const c = document.getElementById('c'), S = window.S || {}, z = Math.max(.2, Math.min(1, c.clientWidth / (S.kleinsteBreite || 900), c.clientHeight / (S.kleinsteHoehe || 520))); await window.kern.Datei(name, b); sag('ziehe', 1, c.clientWidth / z / 2, c.clientHeight / z / 2, name); } };
    })();
    """#
}
