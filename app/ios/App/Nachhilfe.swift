// Läuft auf der Seite, bevor deren eigenes Programm anfängt. Nur Eigenheiten von WKWebView, alles andere macht netz/spielen/huelle.js
enum Nachhilfe {
    static let skript = #"""
    (() => {
      if (location.protocol !== 'onno:' || window.onnoIos) return; const ios = x => webkit.messageHandlers.ios.postMessage(x);

      // ---------- Ton trotz Stummschalter. Solange ein Mikrofon offen ist, muss WebKit auf Aufnehmen und Wiedergeben stehen, sonst lehnt es ab. Das Umstellen wirkt erst einen Augenblick später ----------
      const warte = ms => new Promise(r => setTimeout(r, ms)), art = x => { try { if (navigator.audioSession) navigator.audioSession.type = x; } catch { } }; art('playback'); let offen = 0;
      const MD = globalThis.MediaDevices && MediaDevices.prototype; /* am Prototyp: navigator.mediaDevices selbst baut WebKit zwischendurch neu */ if (MD && MD.getUserMedia) { const alt = MD.getUserMedia, zu = () => { if (!--offen) art('playback'); }; MD.getUserMedia = async function (w) { offen++; try { let s; for (const [x, ms] of [['play-and-record', 30], ['play-and-record', 250], ['auto', 250], ['auto', 1000]]) { art(x); await warte(ms); try { s = await alt.call(this, w); break; } catch (e) { if (e.name !== 'InvalidStateError' || ms === 1000) throw e; } }
        for (const t of s.getTracks()) { offen++; let da = true; const ende = () => { if (da) { da = false; zu(); } }, halt = t.stop.bind(t); t.stop = () => { halt(); ende(); }; t.addEventListener('ended', ende); } return s; } finally { zu(); } }; }

      // ---------- Dateiauswahl des Systems statt des Menüs mit Fotos und Kamera ----------
      const klick = HTMLInputElement.prototype.click; HTMLInputElement.prototype.click = function () { if (this.type !== 'file') return klick.call(this);
        ios({ was: 'dateien', mehrere: this.multiple }).then(async l => { const t = new DataTransfer(); for (const d of l) t.items.add(new File([await (await fetch(d.adresse)).blob()], d.name, { type: d.art })); if (!l.length) { this.dispatchEvent(new Event('cancel', { bubbles: true })); return; } this.files = t.files; this.dispatchEvent(new Event('change', { bubbles: true })); }).catch(e => console.warn('Dateien: ' + e)); };

      // ---------- Kurzbefehle vom Home-Bildschirm und Dateien aus anderen Apps ----------
      const sag = (...a) => window.kern.Sag(a.join('\0')), da = async () => { while (!window.kern || !document.documentElement.classList.contains('da')) await warte(150); await warte(400); };
      window.onnoIos = {
        async geh(o) { await da(); sag('geh', o); },
        async datei(name, adresse) { await da(); const b = new Uint8Array(await (await fetch(adresse)).arrayBuffer()); if (/\.song$/i.test(name)) { sag('song', name.replace(/\.song$/i, ''), new TextDecoder().decode(b)); return; }
          sag('geh', 'Songs'); await warte(900); const c = document.getElementById('c'), S = window.S || {}, z = Math.max(.2, Math.min(1, c.clientWidth / (S.kleinsteBreite || 900), c.clientHeight / (S.kleinsteHoehe || 520))); await window.kern.Datei(name, b); sag('ziehe', 1, c.clientWidth / z / 2, c.clientHeight / z / 2, name); } };
    })();
    """#
}
