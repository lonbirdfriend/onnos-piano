// Spielstände: zuerst immer auf dem Gerät, später in der Cloud. Ohne Konto und ohne Netz läuft alles genauso
//
//   const sitzung = await staende.lade('haupt');       // { fach, paket, fassung, speichere, beiNeuem, zu }
//   await sitzung.speichere(paket);                    // so oft wie nötig, geschrieben wird sofort aufs Gerät, in die Cloud gesammelt
//   await staende.liste();  await staende.gleicheAb();  await staende.neuAnfangen('haupt');
//
// Jede Sitzung merkt sich, was das Programm zuletzt gesehen hat. Kommt inzwischen etwas aus der Cloud oder aus einem zweiten Reiter dazu, wird beim Sichern nur die Änderung
// des Programms übernommen und nie der fremde Fortschritt überschrieben. Das Programm muss also nichts davon wissen; beiNeuem ist nur zum Auffrischen da.
import { LEER, fuehreZusammen, gleich, istSumme, nurGeraet, pruefePaket } from './zusammen.js';
import { KontoFehler } from './anbieter.js';
import { nacheinander } from './lager.js';
import { zufall } from './anmeldung.js';

export const HOECHSTENS = 1000000, FAECHER = 6; const GAST = 'gast', RUHE = 15000;
const nurStand = p => { const s = {}; for (const [k, v] of Object.entries(p.stand)) if (!nurGeraet(k)) s[k] = v; return { ...p, stand: s }; };
const geraetTeil = p => Object.fromEntries(Object.entries(p.stand).filter(([k]) => nurGeraet(k)));
// Ein voller Spielstand hat 1 MB, das dauert über schlechtes Netz
const lang = () => { const signal = AbortSignal.timeout?.(90000); return signal ? { signal } : {}; };
const bytes = t => new TextEncoder().encode(t).length;
// Zum ersten Mal beieinander, und drüben hat schon einmal jemand „von vorn“ angefangen: Das betrifft nicht, was hier unabhängig davon gespielt wurde
const hebe = (p, ziel, basis) => !basis && p.epoche < ziel.epoche ? { ...p, epoche: ziel.epoche } : p;
const leer = p => !p || !Object.keys(p.stand).length && !Object.keys(p.dateien).length;

// Ohne Konto gespielt, dann in ein vorhandenes Konto: Dort gilt dessen Stand, nur Songs und Loops kommen dazu. Übernommen wird ein Gaststand („gast“) nur von einem neuen Konto.
// Übrig bleibt, was seit „basis“ dazukam: bei Kluntjes und Übezeit der Unterschied, beim Rest nur, was nicht schon im Gaststand so war. -> [basis, hier] für fuehreZusammen
export function ohneGast(basis, p, gast) {
  const b = {}, h = {}, vor = basis.stand; for (const [k, v] of Object.entries(p.stand)) if (istSumme(k)) { const mehr = v - (vor[k] ?? 0); if (mehr) h[k] = mehr; } else if (v !== gast.stand[k]) { h[k] = v; if (k in vor && vor[k] !== gast.stand[k]) b[k] = vor[k]; }
  const selbe = JSON.stringify(p.profil ?? null) === JSON.stringify(gast.profil ?? null); return [{ ...basis, epoche: p.epoche, stand: b, profil: null }, { ...p, stand: h, profil: selbe ? null : p.profil }]; }
const nurSongs = (gast, ziel) => { const p = { ...gast, epoche: ziel.epoche }; return ohneGast({ ...p, dateien: {}, ausgelassen: [] }, p, gast); };

// Zu viel für die Cloud: Der Spielstand selbst geht immer mit, von den Dateien bleiben die größten auf dem Gerät. „ausgelassen“ sorgt dafür, dass sie nirgends als gelöscht gelten
export function passend(p) {
  if (bytes(JSON.stringify(p)) <= HOECHSTENS - 2000) return p; const r = { ...p, dateien: { ...p.dateien }, ausgelassen: [...p.ausgelassen] };
  for (const [k] of Object.entries(p.dateien).sort((a, b) => b[1].length - a[1].length)) { delete r.dateien[k]; r.ausgelassen.push(k); if (bytes(JSON.stringify(r)) <= HOECHSTENS - 2000) return r; }
  throw new KontoFehler('zu_gross'); }

export const uebersicht = p => { const w = Object.entries(p.stand), z = v => w.filter(([k, x]) => x > 0 && k.startsWith(v)).length; return { kluntjes: p.stand.muenzen ?? 0, lieder: z('song:'), lektionen: z('lektion:'), tage: z('tag:'), songs: Object.keys(p.dateien).filter(k => k.endsWith('.song') && !k.endsWith('/Zuletzt.song')).length }; };

export class Spielstaende {
  constructor({ anmeldung = null, lager, uhr = () => Date.now(), ruhe = RUHE }) {
    Object.assign(this, { anmeldung, lager, uhr, ruhe }); this.offen = new Set(); this.hoerer = new Set(); this.lage = { lage: anmeldung?.an ? 'offen' : 'aus' }; this.wer = this.#wer; this.wechsel = new Set(); this.geholt = new Set();
    if (this.wer !== GAST) this.angekommen = this.#gaeste(this.wer).catch(() => { }); // ohne Konto gestartet, weil es einmal nicht lud: Was da gespielt wurde, gehört trotzdem dazu
    anmeldung?.horche(() => { if (this.#wer === this.wer) return; const vorher = this.wer; this.wer = this.#wer; this.angekommen = this.#angekommen(vorher).catch(e => this.#sag({ lage: 'fehler', wort: e.wort || 'stoerung' })); });
    if (globalThis.addEventListener) { addEventListener('online', () => this.#bald(0)); addEventListener('pagehide', () => this.#bald(0, true)); globalThis.document?.addEventListener('visibilitychange', () => this.#bald(0, document.hidden)); }
  }
  get #wer() { return this.anmeldung?.wer?.konto || GAST; }
  #ort(fach, wer = this.wer) { return `stand|${wer}|${fach}`; }
  horche(h) { this.hoerer.add(h); h(this.lage); return () => this.hoerer.delete(h); }
  // Ein anderes Konto (oder keins) ist dran: Das Programm muss seinen Stand neu laden
  beiWechsel(h) { this.wechsel.add(h); return () => this.wechsel.delete(h); }
  // Eine frühere Fassung gilt wieder
  beiGeholt(h) { this.geholt.add(h); return () => this.geholt.delete(h); }
  #sag(l) { this.lage = { ...l, wann: l.lage === 'gleich' ? this.uhr() : this.lage.wann }; for (const h of this.hoerer) h(this.lage); }
  // Lesen, ändern, schreiben in einem Stück, auch über Reiter hinweg
  #aendere(ort, f) { return nacheinander(ort, async () => { const n = await f(await this.lager.hole(ort) || null); if (n) await this.lager.setze(ort, n); return n; }); }

  async lade(fach = 'haupt', { warte = 6000 } = {}) {
    if (!/^[a-z0-9-]{1,40}$/.test(fach)) throw new KontoFehler('unlesbar'); await this.angekommen; const wer = this.wer, ort = this.#ort(fach); let d = await this.lager.hole(ort);
    // Neues Gerät: erst fragen, ob in der Cloud schon etwas liegt, aber nicht ewig
    if (wer !== GAST && !d?.fassung) { await Promise.race([this.gleicheAb(), new Promise(g => setTimeout(g, warte))]); d = await this.lager.hole(ort); }
    const geraet = await this.lager.hole('geraet|' + fach) || {}, mit = p => ({ ...structuredClone(p), stand: { ...p.stand, ...geraet } });
    const s = { fach, paket: mit(d?.paket || LEER()), fassung: d?.fassung || 0, neu: null, gast: null, ort, get epoche() { return zuletzt.epoche; }, hebe(e) { zuletzt = { ...zuletzt, epoche: e }; } };
    let zuletzt = nurStand(s.paket); s.beiNeuem = h => { s.neu = h; };
    s.melde = async p => { if (s.neu && !gleich(p, zuletzt)) { zuletzt = structuredClone(p); s.gast = null; await s.neu(mit(p)); } }; // nur wer zuhört, übernimmt es auch
    s.speichere = async roh => {
      const voll = pruefePaket({ ...roh, epoche: zuletzt.epoche, kette: [] }), g = geraetTeil(voll), p = nurStand(voll); p.geaendert = this.uhr(); if (Object.keys(g).length) { Object.assign(geraet, g); await this.lager.setze('geraet|' + fach, geraet); }
      const n = await this.#aendere(ort, async d => { const da = d?.paket; if (da && gleich(p, zuletzt)) return null; p.kette = da?.kette || [];
        const neu = !da ? p : s.gast ? fuehreZusammen(...ohneGast(zuletzt, p, s.gast), da) : fuehreZusammen(zuletzt, p, da); return { ...(d || await this.#frisch(ort, fach)), paket: neu, schmutzig: true }; });
      zuletzt = p; if (n) this.#bald(); return n ? n.fassung : s.fassung; };
    s.zu = () => { this.offen.delete(s); }; this.offen.add(s); return s;
  }
  // Der erste Eintrag. Ist die Anmeldung abgelaufen und es geht ohne Konto weiter, gehört der Stand trotzdem noch dem Konto von eben (siehe #angekommen)
  async #frisch(ort, fach) { const n = { fassung: 0, basis: null, offen: null }; if (ort !== this.#ort(fach, GAST)) return n; const aus = !await this.lager.hole('leeren') && await this.lager.hole('besitzer'); /* abgemeldet ist abgemeldet */ return aus ? { ...n, aus, basis: (await this.lager.hole(this.#ort(fach, aus)))?.paket || null } : n; }
  // Für ein anderes Konto als das angemeldete: Dateien, die noch von ihm auf dem Gerät liegen
  async legeZu(wer, fach, paket, basis) { paket = nurStand(pruefePaket({ ...paket, kette: [] })); await this.#aendere(this.#ort(fach, wer), d => { if (basis) basis = nurStand(basis); if (basis && gleich(paket, basis)) return null; if (!d) return { paket, basis, fassung: 0, offen: null, schmutzig: true }; return { ...d, paket: fuehreZusammen(basis, hebe(paket, d.paket, basis), d.paket), schmutzig: true }; }); }
  // Kurzform ohne Sitzung in der Hand: nimmt die offene
  async speichere(fach, paket) { let s = [...this.offen].find(x => x.fach === fach && x.ort === this.#ort(fach)); s ||= await this.lade(fach); return s.speichere(paket); }

  async liste() {
    await this.angekommen; const vorn = this.#ort(''), l = new Map(); for (const k of await this.lager.alle(vorn)) { const d = await this.lager.hole(k); if (d?.paket) l.set(k.slice(vorn.length), { fach: k.slice(vorn.length), fassung: d.fassung, name: d.paket.profil?.name || '', geaendert: d.paket.geaendert, wo: d.fassung ? 'beide' : 'hier', offen: !!d.schmutzig, ...uebersicht(d.paket) }); }
    if (this.wer !== GAST) try { for (const x of await this.anmeldung.ruf('stand_liste', {})) if (!l.has(x.fach)) l.set(x.fach, { fach: x.fach, fassung: x.fassung, geaendert: Date.parse(x.geaendert), wo: 'cloud' }); } catch (e) { if (e.wort !== 'netz') throw e; }
    return [...l.values()].sort((a, b) => a.fach === 'haupt' ? -1 : b.fach === 'haupt' ? 1 : a.fach < b.fach ? -1 : 1);
  }
  // Der alte Stand bleibt auf dem Server noch eine Weile unter den früheren Fassungen
  async neuAnfangen(fach) { await this.#aendere(this.#ort(fach), d => ({ ...(d || { fassung: 0, basis: null, offen: null }), paket: { ...LEER(), epoche: (d?.paket.epoche || 0) + 1, geaendert: this.uhr(), profil: d?.paket.profil || null, kette: d?.paket.kette || [] }, schmutzig: true })); await this.#melde(fach); this.#bald(0); }
  async loesche(fach) { if (this.wer !== GAST) await this.anmeldung.ruf('stand_loeschen', { p_fach: fach }); await this.lager.weg(this.#ort(fach)); }
  async frueher(fach) { return (await this.anmeldung.ruf('stand_frueher', { p_fach: fach })).map(x => { const p = pruefePaket(JSON.parse(x.inhalt)); return { abgelegt: Date.parse(x.abgelegt), fassung: x.fassung, paket: p, ...uebersicht(p) }; }); }
  // Eine frühere Fassung wieder zur gültigen machen. Was jetzt gilt, liegt danach selbst unter den früheren
  async zurueckholen(fach, paket) { await this.#aendere(this.#ort(fach), d => ({ ...(d || { fassung: 0, basis: null, offen: null }), paket: { ...paket, epoche: Math.max(d?.paket.epoche || 0, paket.epoche) + 1, geaendert: this.uhr(), kette: d?.paket.kette || [] }, schmutzig: true })); await this.#melde(fach); this.#bald(0); for (const h of this.geholt) h(); }

  // ---------- Abgleich ----------
  #bald(ms = this.ruhe, abschied = false) { if (this.wer === GAST) return; if (abschied) { clearTimeout(this.uhrwerk); this.uhrwerk = null; this.gleicheAb({ abschied }).catch(() => { }); return; } if (this.uhrwerk && ms) return; clearTimeout(this.uhrwerk); this.uhrwerk = setTimeout(() => { this.uhrwerk = null; this.gleicheAb().catch(() => { }); }, ms); this.uhrwerk?.unref?.(); if (ms) this.#sag({ lage: 'offen' }); }
  async #melde(fach) { const ort = this.#ort(fach), d = await this.lager.hole(ort); if (d) for (const s of this.offen) if (s.ort === ort) await s.melde(d.paket); }
  // true: überall derselbe Stand. false: später noch einmal
  gleicheAb({ abschied = false } = {}) {
    const wer = this.wer; if (wer === GAST) return Promise.resolve(false);
    return nacheinander('abgleich', async () => {
      try {
        const fern = new Map((await this.anmeldung.ruf('stand_liste', {})).map(x => [x.fach, x.fassung])), vorn = this.#ort('', wer), hier = (await this.lager.alle(vorn)).map(k => k.slice(vorn.length));
        for (const fach of new Set([...hier, ...fern.keys()])) { if (this.wer !== wer) return false; await this.#eins(fach, fern.get(fach) || 0, wer, abschied); } this.#sag({ lage: 'gleich' }); return true;
      } catch (e) { this.#sag({ lage: e.wort === 'netz' ? 'netz' : e.wort === 'abgelaufen' || e.wort === 'anmelden' ? 'aus' : 'fehler', wort: e.wort || 'stoerung' }); if (!e.wort) console.error(e); return false; } });
  }
  async #eins(fach, fern, wer, abschied) {
    const ort = this.#ort(fach, wer); let dort = null;
    for (let n = 0; n < 5; n++) {
      let d = await this.lager.hole(ort);
      if (fern !== (d?.fassung || 0) || dort) {
        dort ||= fern ? await this.anmeldung.ruf('stand_laden', { p_fach: fach }, lang()) : null; const nr = dort?.fassung || 0, da = dort?.inhalt ? pruefePaket(JSON.parse(dort.inhalt)) : null; dort = null; fern = nr;
        // Woanders gelöscht: Ohne eigene Änderungen verschwindet er auch hier, sonst kommt er wieder in die Cloud
        if (!da) { if (!d) return; if (!d.schmutzig) { await this.lager.weg(ort); return; } await this.#aendere(ort, x => x && { ...x, fassung: 0, offen: null }); }
        else await this.#aendere(ort, async x => {
          if (!x || leer(x.paket) && !x.paket.epoche) return { paket: da, basis: da, fassung: nr, offen: null, schmutzig: false };
          // Vorher ohne Konto gespielt, und erst jetzt zeigt sich, dass das Konto schon einen Stand hat
          if (x.gast && !(x.offen && da.kette.includes(x.offen.marke)) && (!leer(da) || da.epoche)) { const [b, h] = ohneGast({ ...x.gast, dateien: {}, ausgelassen: [] }, { ...x.paket, epoche: da.epoche }, x.gast), neu = fuehreZusammen(b, h, da);
            for (const s of this.offen) if (s.ort === ort) { s.hebe(da.epoche); s.gast = x.gast; } await this.lager.setze('gaststand|' + fach, x.gast); return { paket: neu, basis: da, fassung: nr, offen: null, schmutzig: !gleich(passend(neu), da) }; }
          const basis = x.offen && da.kette.includes(x.offen.marke) ? x.offen.paket : x.basis, hier = x.fassung ? x.paket : hebe(x.paket, da, basis), neu = fuehreZusammen(basis, hier, da); if (hier !== x.paket) for (const s of this.offen) if (s.ort === ort) s.hebe(da.epoche);
          return { paket: neu, basis: da, fassung: nr, offen: null, schmutzig: !gleich(passend(neu), da) }; });
        await this.#melde(fach); d = await this.lager.hole(ort);
      }
      if (!d?.schmutzig) return; const marke = zufall(9), paket = passend({ ...d.paket, kette: [...d.paket.kette, marke].slice(-12) }), inhalt = JSON.stringify(paket);
      await this.#aendere(ort, x => ({ ...x, offen: { marke, paket } }));
      // Beim Schließen der Seite darf die Sendung sie überleben, aber nur bis 64 KB
      const r = await this.anmeldung.ruf('stand_speichern', { p_fach: fach, p_erwartet: d.fassung, p_inhalt: inhalt }, abschied && bytes(inhalt) < 60000 ? { keepalive: true } : lang());
      if (r.ok) { await this.#aendere(ort, x => { x.paket.kette = [...new Set([...x.paket.kette, marke])].slice(-12); delete x.gast; return { ...x, fassung: r.fassung, basis: paket, offen: null, schmutzig: !gleich(passend(x.paket), paket) }; }); return; }
      dort = r; fern = r.fassung;
    }
    throw new KontoFehler('nochmal');
  }

  // ---------- An- und Abmelden ----------
  // Was ohne Konto gespielt wurde, übernimmt beim Anmelden ein neues Konto. Hat es schon einen Stand, gilt der, und nur Songs und Loops kommen dazu (ohneGast). Stammt der Gaststand aus einem anderen Konto (Geschwister am selben Rechner),
  // wird er für dieses beiseitegelegt und geht beim nächsten Anmelden dort hinein
  async #angekommen(vorher) {
    const wer = this.wer; for (const s of [...this.offen]) if (s.ort !== this.#ort(s.fach)) s.zu(); if (wer !== GAST) await this.#gaeste(wer);
    this.#sag({ lage: wer === GAST ? 'aus' : 'offen' }); if (wer !== GAST) await this.gleicheAb(); for (const h of this.wechsel) h(wer === GAST ? null : wer);
  }
  async #gaeste(wer) {
    for (const k of await this.lager.alle('stand|' + GAST + '|')) {
      const g = await this.lager.hole(k), fach = k.split('|')[2]; if (!g?.paket) continue;
      if (!leer(g.paket) && !g.aus) await this.#aendere(this.#ort(fach, wer), async d => {
        if (!d?.paket || leer(d.paket) && !d.paket.epoche && !d.fassung) return { paket: g.paket, basis: null, fassung: 0, offen: null, schmutzig: true, gast: g.paket };
        if (d.gast) { const p = fuehreZusammen(null, hebe(g.paket, d.paket, null), d.paket); return { ...d, paket: p, schmutzig: true, gast: p }; }
        await this.lager.setze('gaststand|' + fach, g.paket); return { ...d, paket: fuehreZusammen(...nurSongs(g.paket, d.paket), d.paket), schmutzig: true }; });
      else if (!leer(g.paket)) await this.#aendere(this.#ort(fach, g.aus || wer), d => d ? { ...d, paket: fuehreZusammen(g.basis || null, hebe(g.paket, d.paket, g.basis), d.paket), schmutzig: true } : { paket: g.paket, basis: g.basis || null, fassung: 0, offen: null, schmutzig: true });
      await this.lager.weg(k); }
  }
  // ohneCloud: Das Konto gibt es nicht mehr, der Stand gehört danach niemandem und kann in ein neues Konto.
  // Ging das Sichern vorher nicht, bleibt der Stand des Kontos trotzdem liegen, bis er in der Cloud ist
  // Danach ist das Gerät leer, der Stand liegt im Konto. behalten: Er bleibt als Gaststand hier und kommt beim nächsten Anmelden mit demselben Konto wieder dazu (nur noch beim Löschen des Kontos)
  async abmelden({ ohneCloud = false, behalten = ohneCloud } = {}) {
    const wer = this.wer; if (wer === GAST) return; await this.angekommen; if (!ohneCloud) { if (!await this.lager.hole('besitzer')) await this.lager.setze('besitzer', wer); await this.gleicheAb(); }
    for (const k of await this.lager.alle(this.#ort('', wer))) { const d = await this.lager.hole(k), fach = k.split('|')[2]; if (behalten) await this.lager.setze(this.#ort(fach, GAST), { paket: d.paket, basis: ohneCloud ? null : d.paket, fassung: 0, offen: null, schmutzig: false, aus: ohneCloud ? null : wer }); if (ohneCloud || !d.schmutzig) await this.lager.weg(k); }
    // Das Programm findet beim nächsten Start diese Zettel: „besitzer“ sagt, wem seine Dateien gehören, „leeren“ räumt sie weg. Was nur hier liegt, hebt spielen/abgleich.js für ihn auf
    if (ohneCloud) { await this.lager.weg('besitzer'); const a = await this.lager.hole('ablage|' + wer); if (a) { await this.lager.setze('ablage|' + GAST, a); await this.lager.weg('ablage|' + wer); } } else if (!behalten) await this.lager.setze('leeren', { wer }); await this.anmeldung.abmelden(); await this.angekommen;
  }
  async vergiss() { for (const k of await this.lager.alle(this.#ort('', this.wer))) await this.lager.weg(k); }
}
