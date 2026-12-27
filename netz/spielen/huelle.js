// Die Seite der Brücke zur App für Android, iOS und Mac (Vertrag: app/BRUECKE.md). onno.js lädt diese Datei als Erstes. Im Browser gibt es keine Hülle, dann ist „huelle“ null und hier passiert nichts
const nativ = globalThis.OnnoNativ, apfel = globalThis.webkit?.messageHandlers?.onno, art = nativ ? 'android' : apfel ? globalThis.onnoArt || 'ios' : null; // onnoArt setzt die Hülle auf dem Mac
export const huelle = art ? baue() : null;

function baue() {
  let nr = 0; const offen = new Map(), hoerer = new Map(), H = { art, werte: {}, info: { system: art, fassung: '', geraet: '', midi: false } }, warte = ms => new Promise(r => setTimeout(r, ms));
  const schick = o => { const t = JSON.stringify(o); nativ ? nativ.postMessage(t) : apfel.postMessage(t); }, liesJson = w => { if (typeof w !== 'string' || !/^\s*[\[{]/.test(w)) return w; try { return JSON.parse(w); } catch { return w; } }; // eine Hülle darf den Wert auch als Text schicken
  // sag: ohne Antwort. ruf: wartet auf onnoAntwort, mit frist (ms) höchstens so lange
  H.sag = (was, ang = {}) => { try { schick({ nr: ++nr, was, ...ang }); return true; } catch (e) { console.warn('Hülle, ' + was + ': ' + e); return false; } };
  H.ruf = (was, ang = {}, frist = 0) => new Promise((ja, nein) => { const n = ++nr, uhr = frist && setTimeout(() => { offen.delete(n); nein(new Error('Hülle antwortet nicht: ' + was)); }, frist); offen.set(n, [ja, nein, uhr]); try { schick({ nr: n, was, ...ang }); } catch (e) { offen.delete(n); clearTimeout(uhr); nein(e); } });
  globalThis.onnoAntwort = (n, gut, wert) => { const o = offen.get(n); if (!o) return; offen.delete(n); clearTimeout(o[2]); gut ? o[0](liesJson(wert)) : o[1](Object.assign(new Error('Hülle: ' + wert), { wert })); };
  // Ereignisse, die ankommen, bevor jemand zuhört, warten
  const liegt = []; H.auf = (was, f) => { hoerer.set(was, f); for (let i = 0; i < liegt.length;) if (liegt[i][0] === was) f(liegt.splice(i, 1)[0][1]); else i++; };
  globalThis.onnoEreignis = (was, wert) => { wert = liesJson(wert); const f = hoerer.get(was); if (f) try { f(wert); } catch (e) { console.error(e); } else if (was !== 'midi.daten' && liegt.length < 20) liegt.push([was, wert]); };

  // ---------- Dateien: in Teilen zu höchstens 512 KB Base64, eine nach der anderen ----------
  const TEIL = 384 * 1024, b64 = b => { let t = ''; for (let i = 0; i < b.length; i += 8190) t += String.fromCharCode.apply(null, b.subarray(i, i + 8190)); return btoa(t); }, sorte = { wav: 'audio/wav', mp3: 'audio/mpeg', ogg: 'audio/ogg', mid: 'audio/midi', midi: 'audio/midi', png: 'image/png', jpg: 'image/jpeg', pdf: 'application/pdf', txt: 'text/plain', json: 'application/json', zip: 'application/zip' };
  let reihe = Promise.resolve(); H.speichere = (name, inhalt, typ) => reihe = reihe.catch(() => 0).then(async () => {
    const b = inhalt instanceof Blob ? new Uint8Array(await inhalt.arrayBuffer()) : inhalt instanceof Uint8Array ? inhalt : new Uint8Array(inhalt), teile = Math.max(1, Math.ceil(b.length / TEIL)); name = String(name).replace(/[\u0000-\u001f\\/:*?"<>|]/g, '_').slice(-120) || 'Datei'; typ = typ || sorte[/\.(\w+)$/.exec(name)?.[1].toLowerCase()] || 'application/octet-stream';
    for (let i = 0; i < teile; i++) { const a = { name, art: typ, teil: i + 1, teile, daten: b64(b.subarray(i * TEIL, (i + 1) * TEIL)) }; if (i === teile - 1) return !!(await H.ruf('speichern', a))?.gut; H.sag('speichern', a); if (i % 4 === 3) await warte(0); } });
  H.teile = async (titel, adresse, text) => !!(await H.ruf('teilen', { titel, adresse, ...(text ? { text } : {}) }))?.gut; // text darf eine Hülle übergehen
  H.anmelden = adresse => H.ruf('anmelden', { adresse }).then(a => typeof a === 'string' && a.startsWith('onnosklavier://konto/zurueck') ? a : null);
  H.wach = an => H.sag('wach', { an: !!an }); if (art === 'mac') H.vollbild = an => H.sag('vollbild', { an: !!an });
  // Fremde Adressen gehen nach außen, die mitgelieferten Texte öffnen sich hier als Tafel: In der App gibt es keinen Weg zurück von einer anderen Seite
  H.oeffne = async adresse => { const u = new URL(adresse, location.href); if (u.protocol === location.protocol && u.host === location.host) { if (/\.html$/.test(u.pathname) && !u.pathname.startsWith('/spielen/')) return zeigeText(u); return; } if (u.protocol === 'https:' || u.protocol === 'mailto:') H.sag('oeffne', { adresse: u.href }); };
  document.addEventListener('click', e => { const a = e.target.closest?.('a[href]'); if (!a || e.defaultPrevented) return; if (a.getAttribute('href').startsWith('#')) return; e.preventDefault(); H.oeffne(a.href); });
  async function zeigeText(u) {
    const { dialog } = await import('../konto/ui.js'); let d; try { const r = await fetch(u.pathname); if (!r.ok) throw r.status; d = new DOMParser().parseFromString(await r.text(), 'text/html'); } catch (e) { console.warn(u.pathname + ': ' + e); return; }
    const m = d.querySelector('main'), kopf = m.querySelector('h1'); kopf?.remove(); for (const a of m.querySelectorAll('a[href]')) a.setAttribute('href', new URL(a.getAttribute('href'), u).href);
    dialog(kopf?.textContent || d.title, k => k === 'zu' ? document.getElementById('zu')?.getAttribute('aria-label') || '×' : k, b => { const x = document.createElement('div'); x.className = 'text'; x.append(...document.importNode(m, true).childNodes); b.append(x); if (u.hash) x.querySelector('#' + CSS.escape(u.hash.slice(1)))?.scrollIntoView(); }, { schmal: false }); }

  // ---------- MIDI: dieselbe Schnittstelle wie im Browser. Auf iPhone und iPad gibt es sonst gar keine ----------
  const zugang = new EventTarget(), ruf = (ziel, name, e) => { const f = ziel['on' + name]; if (typeof f === 'function') try { f.call(ziel, e); } catch (x) { console.error(x); } ziel.dispatchEvent(e); }, mitEr = (name, mehr) => Object.assign(new Event(name), mehr);
  class Port extends EventTarget {
    constructor(p) { super(); Object.assign(this, { id: p.id, name: p.name, type: p.art, manufacturer: '', version: '', state: 'connected', connection: 'closed', onstatechange: null }); if (p.art === 'input') this.onmidimessage = null; else this.send = (d, wann) => { if (this.state !== 'connected') throw new DOMException('abgesteckt', 'InvalidStateError'); H.sag('midi.sende', { port: this.id, daten: Array.from(d) }); }; }
    async open() { if (this.state === 'connected') this.connection = 'open'; return this; } async close() { this.connection = 'closed'; return this; } }
  Object.assign(zugang, { inputs: new Map(), outputs: new Map(), sysexEnabled: true, onstatechange: null }); let da = null, erst; const erstes = new Promise(r => erst = r);
  H.auf('midi.ports', l => { const jetzt = new Set(), neu = []; for (const p of Array.isArray(l) ? l : []) { const m = p.art === 'output' ? zugang.outputs : zugang.inputs; p.id = String(p.id); jetzt.add(p.art + p.id); const alt = m.get(p.id); if (alt) { alt.name = p.name; if (alt.state !== 'connected') { alt.state = 'connected'; neu.push(alt); } } else { const x = new Port(p); m.set(p.id, x); neu.push(x); } }
    for (const m of [zugang.inputs, zugang.outputs]) for (const [id, x] of m) if (!jetzt.has(x.type + id)) { x.state = 'disconnected'; x.connection = 'closed'; m.delete(id); neu.push(x); } erst(); for (const x of neu) { const e = () => mitEr('statechange', { port: x }); ruf(x, 'statechange', e()); ruf(zugang, 'statechange', e()); } });
  let wach = -1e9; H.auf('midi.daten', d => { const [id, zeit, bytes] = d, p = zugang.inputs.get(String(id)); if (!p) return; const e = new Event('midimessage'); Object.defineProperty(e, 'timeStamp', { value: zeit || performance.now() }); e.data = Uint8Array.from(bytes); if (H.gespielt && (bytes[0] & 0xf0) === 0x90 && performance.now() - wach > 1500) { wach = performance.now(); H.gespielt(); } ruf(p, 'midimessage', e); });
  Object.defineProperty(navigator, 'requestMIDIAccess', { configurable: true, value: () => da = da || (H.sag('midi.auf'), Promise.race([erstes, warte(1500)]).then(() => zugang)) });

  // ---------- Drucken geht in der App nicht. Die Seiten kommen als PDF heraus, drucken kann das dann jede andere App ----------
  H.alsPdf = bilder => {
    const T = new TextEncoder(), l = [], ort = []; let n = 0; const dazu = x => { const b = typeof x === 'string' ? T.encode(x) : x; l.push(b); n += b.length; }, ding = (i, kopf, strom) => { ort[i] = n; dazu(`${i} 0 obj\n${kopf}\n`); if (strom) { dazu('stream\n'); dazu(strom); dazu('\nendstream\n'); } dazu('endobj\n'); };
    dazu('%PDF-1.4\n%\u00e4\u00f6\n'); ding(1, '<</Type/Catalog/Pages 2 0 R>>'); ding(2, `<</Type/Pages/Count ${bilder.length}/Kids[${bilder.map((_, i) => 3 + i * 3 + ' 0 R').join(' ')}]>>`);
    bilder.forEach((c, i) => { const o = 3 + i * 3, quer = c.width > c.height, [b, h] = quer ? [842, 595] : [595, 842], f = Math.min(b / c.width, h / c.height), bb = c.width * f, hh = c.height * f, w = document.createElement('canvas'); w.width = c.width; w.height = c.height; const x = w.getContext('2d'); x.fillStyle = '#fff'; x.fillRect(0, 0, w.width, w.height); x.drawImage(c, 0, 0);
      const j = Uint8Array.from(atob(w.toDataURL('image/jpeg', .92).split(',')[1]), z => z.charCodeAt(0)), t = T.encode(`q ${bb.toFixed(2)} 0 0 ${hh.toFixed(2)} ${((b - bb) / 2).toFixed(2)} ${((h - hh) / 2).toFixed(2)} cm /B Do Q`);
      ding(o, `<</Type/Page/Parent 2 0 R/MediaBox[0 0 ${b} ${h}]/Resources<</XObject<</B ${o + 2} 0 R>>>>/Contents ${o + 1} 0 R>>`); ding(o + 1, `<</Length ${t.length}>>`, t); ding(o + 2, `<</Type/XObject/Subtype/Image/Width ${c.width}/Height ${c.height}/ColorSpace/DeviceRGB/BitsPerComponent 8/Filter/DCTDecode/Length ${j.length}>>`, j); });
    const ab = n; dazu(`xref\n0 ${ort.length}\n0000000000 65535 f \n${ort.slice(1).map(x => String(x).padStart(10, '0') + ' 00000 n \n').join('')}trailer\n<</Size ${ort.length}/Root 1 0 R>>\nstartxref\n${ab}\n%%EOF\n`); return new Blob(l, { type: 'application/pdf' }); };

  document.documentElement.classList.add('app', 'app-' + art);
  H.bereit = Promise.all([fetch('/huelle.json').then(r => r.json()).then(w => H.werte = w), H.ruf('info', {}, 4000).then(i => { if (i && typeof i === 'object') H.info = i; }).catch(e => console.warn(e))]).then(() => H, e => { console.warn('huelle.json: ' + e); return H; }); return H; }
