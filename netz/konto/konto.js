// Der einzige Eingang für die Seite. Beispiel in pruefung/schau.html
//
//   import { starteKonto } from './konto/konto.js';
//   const konto = await starteKonto({ sprache: 'de', abspieler, imStudio, waehleSong });
//   if (location.pathname === '/konto/zurueck') await konto.rueckkehr();       // nach Google, Apple oder einem Link aus der Mail
//   konto.angemeldet; konto.zeigeBoard(element); konto.zeigeKonto(element); konto.zeigeWindows(element); konto.knopf(element);
//   konto.problemKnopf(element, { seite: () => 'studio' });  konto.meldeProblem({ seite: 'studio' });   Seiten siehe SEITEN in problemtext.js
//   const stand = await konto.staende.lade('haupt');                          // siehe spielstand.js
//
// Was die Seite mitbringen kann (alles wahlweise):
//   abspieler   { spiele({ id, titel, datei }, { stand(sekunden), ende() }): Promise, halt() }   Ohne: „Anhören“ führt zum Programm
//   imStudio    ({ id, titel, datei }) => …       öffnet eine Kopie im Studio
//   foto        async () => Leinwand | Blob       Bildschirmfoto vom Programm für „Problem melden“
//   fassung     '2.0'                             steht in Problemmeldungen
//   huelle      nur in der App (spielen/huelle.js): anmelden(adresse), teile(titel, adresse), speichere(name, inhalt)
//   waehleSong  () => { datei, titel, herkunft }  welcher Song vom Knopf „Song zeigen“ gemeint ist
import { KontoFehler, liesEinstellungen, waehleAnbieter } from './anbieter.js';
import { Anmeldung } from './anmeldung.js';
import { Lager } from './lager.js';
import { Spielstaende } from './spielstand.js';
import { texte } from './texte.js';
import { h, knopf } from './ui.js';
import { anmelden, fragePasswort, zeigeSong } from './dialog.js';
import { board, mitHerkunft } from './board.js';
import { verschicke } from './verschicken.js';
import { kontoseite, windowsseite } from './kontoseite.js';
import { meldeProblem, problemKnopf } from './melden.js';
import { Ausblenden } from './ausblenden.js';
export { liesStand, schreibStand, LEER } from './zusammen.js';

// Apple verlangt neben Google einen Weg, der keine Daten sammelt. Ist „Mit Apple anmelden“ nicht eingerichtet, fällt Google in der iOS-App weg. „passwort“ und „mail“ sind ein eigenes Kontosystem und dürfen allein stehen:
// Wer sein Konto über Google hat, kommt mit derselben Adresse per Code oder „Passwort vergessen“ hinein. Bleibt gar nichts, gibt es dort kein Konto, das Board geht trotzdem
export const wegeFuer = (wege, art) => art === 'ios' && !wege.includes('apple') ? wege.filter(w => w !== 'google') : wege;

export async function starteKonto(ang = {}) {
  const huelle = ang.huelle || null, roh = ang.einstellungen !== undefined ? ang.einstellungen : await liesEinstellungen(), e = roh && { ...roh, wege: wegeFuer(roh.wege || [], huelle?.art) }, lager = ang.lager || new Lager(), anmeldung = e ? new Anmeldung(waehleAnbieter(e), { rueckweg: ang.rueckweg || '/konto/zurueck', fenster: huelle && (a => huelle.anmelden(a)) }) : null;
  const staende = new Spielstaende({ anmeldung, lager }), t = texte(ang.sprache || (navigator.language || 'de').slice(0, 2), !!huelle), verborgen = new Set(JSON.parse(localeLies('onno-verborgen') || '[]')); let ich = null;
  const k = {
    t, einstellungen: e, anmeldung, staende, verborgen, huelle, ohneWege: !e?.wege.length, ohneGoogle: !!roh?.wege?.includes('google') && !e.wege.includes('google'), kontoAdresse: '/konto', abspieler: ang.abspieler || null, imStudio: ang.imStudio || null, waehleSong: ang.waehleSong || null, zeigeSongseite: ang.zeigeSongseite || null, seiten: { datenschutz: ang.datenschutz ?? null, regeln: ang.regeln ?? null },
    boardAdresse: ang.boardAdresse || '/board', songAdresse: ang.songAdresse || (id => '/song/' + encodeURIComponent(id)), songAus: ang.songAus || (p => /^\/song\/([a-z0-9]{10})\/?$/.exec(p)?.[1] || null), programmAdresse: ang.programmAdresse || (id => '/?song=' + encodeURIComponent(id)),
    ruf(name, angaben, pflicht = true) { return anmeldung ? anmeldung.ruf(name, angaben, { pflicht }) : Promise.reject(new KontoFehler('stoerung')); },
    async ich(neu) { if (!ich || neu) ich = await k.ruf('konto_ich', {}); return ich; }, vergissIch() { ich = null; },
    verbirg(id) { verborgen.add(id); localeSchreib('onno-verborgen', JSON.stringify([...verborgen].slice(-200))); },
    async loescheKonto() { await k.ruf('konto_loeschen', { p_sicher: 'loeschen' }); await k.abmelden({ behalten: true, ohneCloud: true }); },
    async abmelden({ ohneCloud = false, behalten = ohneCloud } = {}) { ich = null; await staende.abmelden({ behalten, ohneCloud }); } };
  k.ausgeblendet = new Ausblenden(k.ruf, { anmeldung, ablage: { getItem: localeLies, setItem: localeSchreib } });
  anmeldung?.horche(() => { ich = null; }); if (anmeldung) anmeldung.vorher = async () => { await ang.vorWeggang?.(); }; if (anmeldung) anmeldung.fragePasswort = (a, art) => fragePasswort(k, a, art); if (anmeldung?.an) staende.gleicheAb();
  k.kontakt = /^[\w.+-]+@[\w-]+(\.[\w-]+)+$/.test(e?.kontakt ?? '') ? e.kontakt : ''; k.meldePerMail = !e?.melden && !!k.kontakt; k.meldenDa = !!e?.melden || k.meldePerMail; // ohne den Dienst bei GitHub geht es per Mail
  const mitAllem = a => ({ foto: ang.foto, fassung: ang.fassung, system: huelle && `App, ${{ ios: 'iOS', mac: 'Mac' }[huelle.art] || 'Android'}`, adresse: ang.meldeAdresse, ...a });
  Object.defineProperty(k, 'angemeldet', { get: () => !!anmeldung?.an });
  return Object.assign(k, {
    da: !!anmeldung,
    zeigeAnmeldung: a => anmelden(k, a), zeigeBoard: (ort, a) => board(k, ort, a), zeigeKonto: ort => kontoseite(k, ort), zeigeWindows: ort => windowsseite(k, ort), veroeffentliche: (datei, a) => zeigeSong(k, datei, a), verschicke: (datei, a) => verschicke(k, datei, a), // „Song teilen“, geht auch ohne Konto
    meldeProblem: a => meldeProblem(k, mitAllem(a)), problemKnopf: (ort, a) => problemKnopf(k, ort, mitAllem(a)),
    // Öffentlicher Song für „/?song=…“: { titel, datei, … }
    async holeSong(id) { return k.ruf('song_holen', { p_id: id }, false); },
    // Dasselbe zum Weiterbauen: Darin steht, worauf er aufbaut
    async holeKopie(id) { const s = await k.holeSong(id); return { ...s, datei: mitHerkunft(s.datei, id) }; },
    // Auf /konto/zurueck. Geht danach selbst dorthin, wo man war. -> Fehlertext oder null
    async rueckkehr({ gehe = w => location.replace(w) } = {}) { if (!anmeldung) { gehe('/'); return null; } try { const w = await anmeldung.rueckkehr(); await staende.angekommen; gehe(w); return null; } catch (x) { return t.fehler(x); } },
    // Kleiner Knopf für die Kopfzeile: „Anmelden“ oder „Konto“
    knopf(ort, zeig = () => location.assign('/konto')) { const w = h('span.wurzel'), mal = () => w.replaceChildren(knopf(t(anmeldung?.an ? 'konto' : 'anmelden'), () => anmeldung?.an ? zeig() : anmelden(k), { bild: 'person' })); mal(); ort.append(w); const ab = anmeldung?.horche(mal); return { weg() { ab?.(); w.remove(); } }; } });
}
function localeLies(k) { try { return localStorage.getItem(k); } catch { return null; } } function localeSchreib(k, v) { try { localStorage.setItem(k, v); } catch { } }
