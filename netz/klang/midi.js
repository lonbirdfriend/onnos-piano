// Web-MIDI mit denselben Ereignissen, wie das Programm sie von winmm bekommt. Flache Funktionen, siehe SCHNITTSTELLE.md
// Kurznachricht: 0x3C3 mit Status | d1 << 8 | d2 << 16. SysEx: 0x3C4 mit den Bytes. Der Rückruf läuft im Hauptfaden, sofort und in der Reihenfolge der Tasten
let zugang = null, stand = 0, kurzruf = null, langruf = null, aenderung = null, naechster = 1, mitSysex = false; const offen = new Map();
const ports = art => zugang ? [...zugang[art].values()].filter(p => p.state === 'connected') : [];
// 0 noch nicht gefragt, 1 bereit, 2 der Browser kann es nicht, 3 nicht erlaubt, 4 gestört
export function midi_stand() { return stand; }
export function midi_geht() { return typeof navigator !== 'undefined' && !!navigator.requestMIDIAccess && globalThis.isSecureContext !== false ? 1 : 0; }
// Fertiger Satz für die Oberfläche, leer = alles gut
export function midi_hinweis() {
  if (stand === 1 || stand === 0 && midi_geht()) return ''; const ios = /iPhone|iPad|iPod/.test(navigator.userAgent) || navigator.platform === 'MacIntel' && navigator.maxTouchPoints > 1;
  if (globalThis.OnnoNativ || globalThis.webkit?.messageHandlers?.onno) return 'Dein Keyboard kommt gerade nicht an. Zieh es kurz ab und steck es wieder an.'; // in der App reicht die Hülle MIDI herein
  if (stand === 3) return 'Der Browser darf dein Keyboard nicht benutzen. Klick links neben der Adresse auf das Symbol, erlaub dort MIDI-Geräte und lade die Seite neu.'; if (stand === 4) return 'Das MIDI-System antwortet nicht. Zieh das Keyboard kurz ab, steck es wieder an und lade die Seite neu.';
  return ios ? 'Auf iPhone und iPad können Browser keine Keyboards ansprechen. Bildschirmtasten und Computertastatur gehen trotzdem.' : 'Dieser Browser kann keine Keyboards ansprechen. Nimm dafür Chrome, Edge oder Firefox. Bildschirmtasten und Computertastatur gehen auch hier.';
}
// Fragt den Browser, am besten nach einem Klick. sysex: auch die Frage nach dem Modell erlauben (Chrome fragt dann strenger nach). Liefert midi_stand
export async function midi_start(sysex) {
  if (stand === 1 && (mitSysex || !sysex)) return 1; if (!midi_geht()) return stand = 2; let z = null; try { z = await navigator.requestMIDIAccess({ sysex: !!sysex }); mitSysex = !!sysex; } catch (e) {
    const verboten = e.name === 'NotAllowedError' || e.name === 'SecurityError'; if (sysex) { let ohne = 'prompt'; try { ohne = (await navigator.permissions.query({ name: 'midi', sysex: false })).state; } catch { } if (ohne === 'granted') try { z = await navigator.requestMIDIAccess({ sysex: false }); mitSysex = false; } catch { } } if (!z) return stand = verboten ? 3 : e.name === 'NotSupportedError' ? 2 : 4; }
  if (zugang) zugang.onstatechange = null; zugang = z; stand = 1; zugang.onstatechange = e => { const p = e.port; if (p && p.state === 'disconnected') for (const [h, o] of offen) if (o.p.id === p.id) { o.stand = 3; } if (aenderung) aenderung(); }; if (aenderung) aenderung(); return 1;
}
export function midi_sysex() { return mitSysex ? 1 : 0; }
// f() bei jedem An- und Abstecken. Danach wie gewohnt Pruefe aufrufen
export function midi_aenderung(f) { aenderung = f; }
export function midi_rueckruf(kurz, lang) { kurzruf = kurz; langruf = lang; } // kurz(griff, daten, zeit ms), lang(griff, Uint8Array)
export function midiInGetNumDevs() { return ports('inputs').length; }
export function midiInName(i) { const p = ports('inputs')[i]; return p ? name(p) : ''; }
export function midiOutGetNumDevs() { return ports('outputs').length; }
export function midiOutName(i) { const p = ports('outputs')[i]; return p ? name(p) : ''; }
function name(p) { return (p.name || p.manufacturer || 'Keyboard').replace(/\s*\[\d+\]$/, '').replace(/ \d+:\d+$/, '').trim(); } // Linux hängt Portnummern an, die sich beim Anstecken ändern
// Öffnet einen Eingang. Liefert sofort einen Griff, 0 = gibt es nicht. Ob er wirklich offen ist, sagt midiInStand: 0 geht gerade auf, 1 offen, 2 belegt, 3 abgesteckt
export function midiInOpen(i) {
  const p = ports('inputs')[i]; if (!p) return 0; const h = naechster++, o = { p, stand: 0, sx: [] }; offen.set(h, o);
  o.ruf = e => { const d = e.data; if (!d || !d.length) return; if (d[0] === 0xF0 || o.sx.length) { for (const x of d) { if (x >= 0xF8) { if (kurzruf) kurzruf(h, x, e.timeStamp); continue; } o.sx.push(x); if (x === 0xF7 || o.sx.length > 4096) { const b = Uint8Array.from(o.sx); o.sx = []; if (langruf) langruf(h, b); } } return; } if (kurzruf) kurzruf(h, d[0] | (d[1] || 0) << 8 | (d[2] || 0) << 16, e.timeStamp); };
  p.addEventListener('midimessage', o.ruf); p.open().then(() => { if (o.stand === 0) o.stand = 1; if (aenderung && offen.has(h)) aenderung(); }, () => { o.stand = 2; if (aenderung) aenderung(); }); return h;
}
export function midiInStand(h) { const o = offen.get(h); return o ? o.stand : 3; }
export function midiInClose(h) { const o = offen.get(h); if (!o) return 5; offen.delete(h); o.p.removeEventListener('midimessage', o.ruf); if (![...offen.values()].some(x => x.p.id === o.p.id)) o.p.close().catch(() => { }); return 0; }
// Schickt Bytes an einen Ausgang, etwa die Frage nach dem Modell F0 7E 7F 06 01 F7. 0 = unterwegs. SysEx nur, wenn midi_sysex() 1 ist
export function midiOutSend(i, bytes) { const p = ports('outputs')[i]; if (!p) return 2; const b = bytes.slice ? bytes.slice() : Uint8Array.from(bytes); if (b[0] === 0xF0 && !mitSysex) return 8; try { p.send(b); return 0; } catch { return 1; } }
