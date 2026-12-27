// Die Webfassung: holt Programm und Inhalte, legt zurück, was du beim letzten Mal gemacht hast, und verbindet Bild, Klang, Eingaben und Konto. Gegenstück im Programm: netz/web/Seite.cs
import { huelle } from './huelle.js'; // zuerst: in der App ersetzt es, was die Web-Ansicht nicht kann
import { Seite } from './seite.js';
import { Klangbruecke } from './klangbruecke.js';
import { Gedaechtnis } from './gedaechtnis.js';
import { Abgleich } from './abgleich.js';
import { satz } from './saetze.js';
const $ = id => document.getElementById(id), frage = new URLSearchParams(location.search), U = new TextDecoder(), cv = $('c');
const gemerkteSprache = () => { try { return localStorage.getItem('onno-sprache'); } catch { return null; } }, wunsch = frage.get('sprache') || gemerkteSprache() || navigator.language || 'de', sprache = /^de\b/i.test(wunsch) ? 'de' : 'en', t = satz(sprache, !!huelle);
document.documentElement.lang = sprache; document.title = t.name; $('satz').textContent = t.laden; $('zu').setAttribute('aria-label', t.zu); if (frage.get('sprache')) try { localStorage.setItem('onno-sprache', sprache); } catch { }

// ---------- Ladebild ----------
const tasten = document.querySelectorAll('.tasten i'), anteile = { inhalt: [0, 6], programm: [0, 9], schluss: [0, 1] }; let weg = 0;
function fort(was, x) { anteile[was][0] = Math.max(anteile[was][0], Math.min(1, x)); let a = 0, b = 0; for (const [n, g] of Object.values(anteile)) { a += n * g; b += g; } weg = Math.max(weg, a / b); tasten.forEach((e, i) => e.classList.toggle('an', weg * tasten.length >= i + .6)); }
function halt(text, ...knoepfe) { huelle?.sag('fertig'); /* sonst liegt das Startbild der App darüber */ document.documentElement.classList.remove('da'); $('satz').textContent = text; $('tat').replaceChildren(...knoepfe.map(([n, tu, leise]) => { const b = document.createElement('button'); b.type = 'button'; b.textContent = n; if (leise) b.className = 'leise'; b.onclick = tu; return b; })); }
async function hole(adresse, was) { const r = await fetch(adresse); if (!r.ok) throw new Error(adresse + ' ' + r.status); const n = +r.headers.get('content-length') || 0; if (!n || !r.body) return new Uint8Array(await r.arrayBuffer()); const l = []; let da = 0; const q = r.body.getReader(); for (;;) { const { done, value } = await q.read(); if (done) break; l.push(value); da += value.length; fort(was, da / n); } const b = new Uint8Array(da); let i = 0; for (const x of l) { b.set(x, i); i += x.length; } return b; }

// ---------- Nur ein Reiter zugleich, sonst überschreiben sich zwei Fenster gegenseitig den Spielstand ----------
async function alsEinziger() {
  if (!navigator.locks || huelle) return; const nimm = art => new Promise((ja, nein) => navigator.locks.request('onno-klavier', art, s => { if (!s) { ja(false); return; } ja(true); return new Promise(() => { }); }).catch(e => { nein(e); if (e.name === 'AbortError') { verlassen = true; halt(t.woanders, [t.hier, () => location.reload()]); } }));
  if (await nimm({ ifAvailable: true })) return; await new Promise(ja => halt(t.offen, [t.hier, ja])); halt(t.laden); await nimm({ steal: true }); }
let verlassen = false;

// ---------- Inhalte ----------
async function inhalt() { const roh = await hole('inhalt.gz', 'inhalt'); if (roh[0] !== 31) return roh; return new Uint8Array(await new Response(new Blob([roh]).stream().pipeThrough(new DecompressionStream('gzip'))).arrayBuffer()); } // manche Server packen von allein aus
function suche(alles, wunsch) { const d = new DataView(alles.buffer), l = {}; let n = d.getInt32(0, true), i = 4; for (; n > 0; n--) { const a = d.getInt32(i, true), b = d.getInt32(i + 4, true); i += 8; const f = U.decode(alles.subarray(i, i + a)); i += a; if (wunsch.test(f)) l[f] = alles.subarray(i, i + b); i += b; } return l; }
const SCHRIFT = { 'Outfit-Regular.ttf': 400, 'Outfit-Medium.ttf': 500, 'Outfit-SemiBold.ttf': 600, 'Outfit-Bold.ttf': 700, 'Outfit-ExtraBold.ttf': 800 };
// Dieselben Schriftdateien, mit denen das Programm rechnet. Sonst stünde der Text daneben
async function schriften(alles) { const l = suche(alles, /^daten\/schrift\/.*\.(ttf|otf)$/); await Promise.all(Object.entries(l).map(async ([f, b]) => { const n = f.split('/').pop(), fam = n === 'Bravura.otf' ? 'Bravura' : SCHRIFT[n] ? 'OnnoSchrift' : null; if (!fam) return; const s = new FontFace(fam, b.slice(), { weight: String(SCHRIFT[n] || 400) }); await s.load(); document.fonts.add(s); })); }
const fern = w => 'fern/' + w.split('/').map(encodeURIComponent).join('/'), vorrat = new Map(); let bestellt = 0; const liste = [];
function bestelle(l) { for (const w of l) if (!vorrat.has(w)) { vorrat.set(w, null); liste.push(w); } while (bestellt < 6 && liste.length) { const w = liste.shift(); bestellt++; fetch(fern(w)).then(r => r.ok ? r.arrayBuffer() : null).then(b => { if (b) vorrat.set(w, new Uint8Array(b)); else vorrat.delete(w); }, () => vorrat.delete(w)).finally(() => { bestellt--; bestelle([]); }); } }
function sofort(w) { const da = vorrat.get(w); if (da) { vorrat.delete(w); return da; } try { const r = new XMLHttpRequest(); r.open('GET', fern(w), false); r.overrideMimeType('text/plain; charset=x-user-defined'); r.send(); if (r.status === 200) return Uint8Array.from(r.responseText, c => c.charCodeAt(0) & 255); } catch { } return null; }

// ---------- Start ----------
const S = window.S = Seite(cv, $('f')); S.huelle = huelle; let K, kern, konto = null, abgleich = null, liegt = null, fehlerZahl = 0; const gedaechtnis = new Gedaechtnis();
const zahlen = v => new Float32Array(v.slice().buffer); let bild = new Uint8Array(0);
function lege(b) { liegt = b; return b ? b.byteLength : 0; } const bytes = f => new Uint8Array(f.buffer, f.byteOffset, f.byteLength);
const ein = { // alles, was das Programm von der Seite will
  bild(v) { if (bild.length < v.byteLength) bild = new Uint8Array(v.byteLength * 2 & ~3); v.copyTo(bild); S.lw.bild(new Float32Array(bild.buffer, 0, v.byteLength >> 2), v.byteLength >> 2); }, form: (nr, f, s, strich, regel) => S.lw.form(nr, zahlen(f), strich ? zahlen(s) : null, regel), rezept: (nr, z) => S.lw.rezept(nr, zahlen(z)), weg: v => S.lw.weg(Array.from(v.slice())),
  bildDaten: (nr, b, h, p) => S.lw.bildDaten(nr, b, h, p.slice()), malAuf(nr, b, h, z) { const f = zahlen(z); S.lw.malAuf(nr, b, h, f, f.length); }, lies: (nr, x, y, b, h, aus) => aus.set(bytes(S.lw.lies(nr, x, y, b, h))), sag: (w, v) => S.sag(w, v), frag: (w, v) => S.frag(w, v) || '',
  klangTu: (...a) => K.tu(...a), klang: (...a) => +K.frag(...a) || 0, hole: w => lege(sofort(w)), entpacke: v => { const o = K.entpacke(v.slice()); return lege(o && bytes(o)); }, nimm(v) { v.set(liegt); liegt = null; },
  schreib(y, n) { const f = new Float32Array(2 * n); K.M.fluid_synth_write_float(y, n, f, 0, 1, f, n, 1); return lege(bytes(f)); },
  gib(was, name, v) { const b = v.slice(); if (was === 'klang') K.datei(name, b); else if (was === 'lade') S.lade(name, b); else if (was === 'merke') { const [f, zeit] = name.split('\u0001'); gedaechtnis.merke(f, b, +zeit); } else if (was === 'zeigen') zeigeSong(name, U.decode(b)); else if (was === 'teilen') teileSong(name, U.decode(b)); else if (was === 'studiotext' && wartet) { wartet({ titel: name, datei: U.decode(b) }); wartet = null; } } };
let wartet = null, gehoert = null, gehe = null;
S.mehr = (w, v) => { switch (w) {
  case 'fehler': console.error(v); if (++fehlerZahl === 1) window.letzterFehler = v; break; case 'mikro': K.mikro(+v); break; case 'mikrozu': K.mikrozu(); break; case 'tasten': K.tasten().catch(() => 0); break; case 'musikdatei': { const [y, n] = v.split('\u0001'); S.lade(n, K.wavs.get(+y)); break; } case 'vergiss': gedaechtnis.vergiss(v); break; case 'bestelle': bestelle(v.split('\n')); break;
  case 'bluetooth': huelle?.sag('bluetooth'); break; case 'rechtliches': rechtliches(); break; case 'neu': neu(); break; case 'ende': if (huelle) { sichern().then(() => { huelle.sag('beenden'); neu(); }); break; } neu('../' + (sprache === 'en' ? 'en/' : '')); break; case 'sprache': try { localStorage.setItem('onno-sprache', v); } catch { } frage.set('sprache', v); history.replaceState(null, '', '?' + frage + location.hash); break; case 'tafel': { const [art, x] = v.split('\u0001'); if (art === 'melden') konto.meldeProblem({ seite: x }); else tafel(art); break; }
  case 'gehoert': { const s = +v, h = gehoert; if (!h) break; if (s < 0) { gehoert = null; h.ende(); } else h.stand(s); break; } } };
S.berührt = () => { K && K.wecke(); }; S.fremd = e => $('tafel').open || !!document.querySelector('dialog[open]') || document.activeElement && /^(INPUT|TEXTAREA|SELECT|BUTTON)$/.test(document.activeElement.tagName) && document.activeElement !== $('f'); S.hinweis = w => { if (w === 'vollbild') kern.Sag('warnung\0' + (/iPhone|iPod/.test(navigator.userAgent) ? t.iphone : t.keinVoll)); };
// Neu laden oder weggehen, aber erst, wenn alles gesichert ist
async function sichern(schnell) { try { kern && await kern.Sichern(); await gedaechtnis.fertig(); if (abgleich && !schnell) await Promise.race([abgleich.jetzt(), new Promise(r => setTimeout(r, 2500))]); } catch (e) { console.warn(e); } } async function neu(wohin) { await sichern(); verlassen = true; wohin ? location.assign(wohin) : location.reload(); }

async function starte() {
  if (huelle) await huelle.bereit; await alsEinziger(); fort('schluss', .1); if (typeof WebAssembly !== 'object' || typeof DecompressionStream !== 'function' || !window.AudioWorkletNode) { halt(t.alt); return; }
  const dotnetDa = import('./_framework/dotnet.js'), inhaltDa = inhalt(), klangDa = Klangbruecke('../klang/', (...a) => kern && kern.Sag(a.join('\0')), (art, f) => kern && kern.Mikro(bytes(f))), kontoDa = starteKonto(), offen = gedaechtnis.auf(); for (const p of [inhaltDa, klangDa, kontoDa]) p.catch(() => 0);
  const { dotnet } = await dotnetDa, laufzeit = await dotnet.withModuleConfig({ onDownloadResourceProgress: (a, b) => fort('programm', b ? a / b : 0) }).create(); laufzeit.setModuleImports('onno', ein); fort('programm', 1);
  const alles = await inhaltDa; fort('inhalt', 1); await schriften(alles); K = window.K = await klangDa; konto = await kontoDa; await offen; const da = await gedaechtnis.alle();
  if (konto) { abgleich = new Abgleich({ gedaechtnis, staende: konto.staende, wurzel: 'Eigenes/OnnosKlavier' }); try { await abgleich.vorher(da); } catch (e) { console.warn('Spielstand: ' + (e.stack || e)); } }
  const ex = (await laufzeit.getAssemblyExports(laufzeit.getConfig().mainAssemblyName)).Klavier.Seite; await laufzeit.runMain(); await ex.Inhalt(alles, '/onno'); for (const [f, x] of da) await ex.Zurueck(f, x.zeit || 0, x.b); await ex.Umgebung('KLAVIER_SPRACHE', sprache); if (matchMedia('(hover: none) and (pointer: coarse)').matches) await ex.Umgebung('KLAVIER_FINGER', '1'); if (huelle) await ex.Umgebung('KLAVIER_HUELLE', huelle.art); kern = window.kern = ex;
  S.verbinde({ groesse: ex.Groesse, maus: ex.Maus, knopf: ex.Knopf, raus: ex.Raus, rad: ex.Rad, finger: ex.Finger, taste: ex.Taste, feld: ex.Feld, aktiv: ex.Aktiv, schaut: ja => { ex.Schaut(ja); ex.Sag('verdeckt\0' + (ja ? 0 : 1)); }, sag: (...a) => ex.Sag(a.join('\0')), datei: ex.Datei, schritt: ex.Schritt });
  await ex.Los(); online(); fort('schluss', 1); S.los(); zwischen(); requestAnimationFrame(() => requestAnimationFrame(() => { document.documentElement.classList.add('da'); cv.focus({ preventScroll: true }); huelle?.sag('fertig'); K.tasten(!huelle).catch(() => 0); })); /* die App muss niemanden fragen */ if (huelle) app();
  window.konto = konto; gedaechtnis.voll = e => kern.Sag('warnung\0' + t.voll); if (abgleich) { gedaechtnis.beiAenderung(f => abgleich.anstoss(f)); konto.staende.beiWechsel(() => { if (!verlassen) neu(); }); konto.anmeldung?.horche(online); abgleich.jetzt(); } let gefragt = false; gedaechtnis.beiAenderung(() => { if (gefragt) return; gefragt = true; navigator.storage?.persist?.().catch(() => 0); });
  // Ohne Internet weiterspielen (dienst.js). Beim Entwickeln stört das, darum nur auf der echten Seite
  if (!huelle && (location.protocol === 'https:' || frage.has('dienst'))) navigator.serviceWorker?.register('./dienst.js').then(async () => { await navigator.serviceWorker.ready; for (const x of new Set(performance.getEntriesByType('resource').map(x => x.name).concat(location.origin + location.pathname, await K.M.klang_gesehen()))) if (x.startsWith(location.origin) && !(await caches.match(x))) await fetch(x).catch(() => 0); }).catch(() => 0);
  document.addEventListener('visibilitychange', () => { if (document.hidden) sichern(true); }); addEventListener('pagehide', () => sichern(true)); hoch(); const h = location.hash.slice(1), song = frage.get('song'); if (song && konto) { ex.Sag('geh\0Studio'); ladeSong(song); } else if (h === 'studio') ex.Sag('geh\0Studio'); else if (h === 'lieder') ex.Sag('geh\0Songs'); else if (h === 'mehr') ex.Sag('mehr'); if (location.search || h) history.replaceState(null, '', location.pathname); }
// Läuft ein Lied oder das Studio, fragt der Takt alle paar Millisekunden nach, auch zwischen zwei Bildern
async function zwischen() { let an = false; try { an = await kern.Zwischen(); } catch { } setTimeout(zwischen, an ? 4 : 60); }

// ---------- Konto, Board, Problem melden ----------
async function starteKonto() {
  try { const m = await import('../konto/konto.js'); return await m.starteKonto({ sprache, fassung: huelle?.info.fassung || t.fassung, ...(huelle ? { huelle, rueckweg: 'onnosklavier://konto/zurueck', meldeAdresse: huelle.werte.seite + '/api/melden', songAdresse: id => huelle.werte.seite + '/song/' + encodeURIComponent(id) } : {}), datenschutz: '../' + t.datenschutz, regeln: '../' + t.regeln, programmAdresse: id => '/spielen/?song=' + encodeURIComponent(id), foto: async () => cv, vorWeggang: () => sichern(), imStudio: s => { tafelZu(); kern.Sag('song\0' + s.titel + '\0' + s.datei); },
    waehleSong: () => new Promise(ja => { wartet = x => { if (x.datei) ja(x); else { ja(null); tafelZu(); kern.Sag('warnung\0' + t.keinSong); } }; kern.Sag('studiotext'); }), abspieler: { async spiele(s, h) { K.wecke(); gehoert = h; kern.Sag('hoeren\0' + s.datei); }, halt() { gehoert = null; kern.Sag('stille'); } } }); } catch (e) { console.warn('Konto: ' + e); return null; } }
function online() { const e = konto && konto.da; kern.Sag(['online', e ? 1 : 0, konto && konto.meldenDa ? 1 : 0, konto && konto.angemeldet ? 1 : 0, huelle ? '' : t.windows, konto && konto.ohneWege ? 0 : 1].join('\0')); }
let tafelBoard = null; function tafel(art) { const d = $('tafel'), ort = $('ort'); ort.replaceChildren(); tafelBoard = null; if (art === 'konto' && !konto.angemeldet) { konto.zeigeAnmeldung(); return; } if (!d.open) d.showModal(); if (art === 'board') tafelBoard = konto.zeigeBoard(ort, huelle ? { verlauf: false } : undefined); else if (art === 'konto') konto.zeigeKonto(ort); }
function tafelZu() { const d = $('tafel'); if (d.open) d.close(); } $('zu').onclick = tafelZu; $('tafel').addEventListener('close', () => { tafelBoard = null; $('ort').replaceChildren(); if (gehoert) { gehoert = null; kern.Sag('stille'); } online(); cv.focus({ preventScroll: true }); S.los(); }); $('tafel').addEventListener('pointerdown', e => { if (e.target === $('tafel')) tafelZu(); });
const zeigeSong = (titel, datei) => { tafel(); konto.veroeffentliche(datei, { titel }).finally(() => tafelZu()); };
// Der Knopf „Teilen“ im Studio. Lässt sich das Konto gar nicht erst laden, bleibt die Musikdatei
function teileSong(name, datei) { const [titel, unberuehrt] = name.split('\u0001'), musikdatei = () => { S.los(); kern.Sag('musikdatei'); }; if (!konto) return musikdatei(); konto.verschicke(datei, { titel, unberuehrt: unberuehrt !== undefined, musikdatei, board: () => zeigeSong(titel, datei) }).then(() => { if (!document.querySelector('dialog[open]')) cv.focus({ preventScroll: true }); S.los(); }); }
async function ladeSong(id) { try { const s = await konto.holeKopie(id); kern.Sag('song\0' + s.titel + '\0' + s.datei); } catch (e) { kern.Sag('warnung\0' + (konto.t.fehler ? konto.t.fehler(e) : t.keinNetz)); } }

// ---------- In der App: Zurück-Geste, Ruhe, Rückkehr von einer Anmeldung, Datenschutz und Kontakt ----------
function app() {
  // Erst zu, was obenauf liegt, dann ein Schritt im Programm, sonst geht die App in den Hintergrund
  huelle.auf('zurueck', async () => { const l = [...document.querySelectorAll('dialog[open]')], d = l.at(-1); if (d && d !== $('tafel')) return d.close(); if (d) { if (tafelBoard && $('ort').querySelector('.ok-gross')) tafelBoard.liste(); else tafelZu(); return; } if (await kern.Geste()) { S.los(); return; } await sichern(true); huelle.sag('beenden'); });
  huelle.auf('ruhe', () => sichern(true)); huelle.auf('weiter', () => { K.wecke(); S.los(); abgleich?.jetzt(); }); huelle.gespielt = () => K.wecke(); // wer nur am Keyboard spielt, tippt nie auf den Bildschirm
  huelle.auf('vollbild', an => kern.Sag('vollbild\0' + (an ? 1 : 0))); huelle.auf('rueckkehr', a => { if (konto?.anmeldung && typeof a === 'string') konto.anmeldung.rueckkehr(a).catch(e => kern.Sag('warnung\0' + konto.t.fehler(e))); }); }
async function rechtliches() { const { dialog, h, knopf } = await import('../konto/ui.js'), a = t.app, mail = huelle?.werte.kontakt; dialog(a.recht, () => t.zu, (b, zu) => b.append(h('p.leise', {}, a.recht_text), h('div.spalte', {}, a.seiten.map(([n, w]) => knopf(n, () => { huelle.oeffne('/' + w); }))), mail && h('p', {}, a.schreib, ' ', h('a', { href: 'mailto:' + mail }, mail)))); }

// ---------- Telefon hochkant: quer passt mehr Klavier hin ----------
function hoch() { const d = $('drehen'); d.querySelector('p').textContent = t.drehen; const b = d.querySelector('button'); b.textContent = t.trotzdem; let egal = false; b.onclick = () => { egal = true; d.hidden = true; }; const sieh = () => { d.hidden = egal || !(innerHeight > innerWidth * 1.15 && innerWidth < 620); }; addEventListener('resize', sieh); sieh(); }

// Wer genau beim Hochladen einer neuen Fassung lädt, findet manche Datei nicht mehr. Einmal neu laden holt alles aus einem Guss, erst danach steht eine Meldung da
function vonSelbst() { try { const n = Date.now(), v = +sessionStorage.getItem('onno-nochmal') || 0; if (n - v < 120000) return false; sessionStorage.setItem('onno-nochmal', n); return sessionStorage.getItem('onno-nochmal') === String(n); } catch { return false; } }
starte().catch(e => { console.error(e); window.letzterFehler = String(e.stack || e); if (verlassen) return; if (navigator.onLine !== false && vonSelbst()) return location.reload(); halt(navigator.onLine === false && !huelle ? t.keinNetz : t.fehler, [t.nochmal, () => location.reload()], ...(huelle ? [] : [[t.zurueck, () => location.assign('../'), true]])); });
