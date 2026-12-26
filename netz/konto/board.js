// Das Studio-Board: Liste, einzelner Song, Sterne, Melden
import { aufbau, dauer, dialog, frage, fuege, h, hinweis, knopf, leere, svg, zeichen } from './ui.js';
import { name } from './namen.js';
import { anmelden, teile, zeigeSong } from './dialog.js';

// ang: { song: Kennung für den Anfang, verlauf: Adressen /song/<id> in die Adresszeile schreiben }
export function board(k, ort, { song: erster = null, verlauf = true } = {}) {
  const { t } = k; const wurzel = h('section.wurzel.seite'); ort.append(wurzel); let art = 'beliebt', suche = '', lauf = 0, songs = [], ab = [], jetzt = null, warteUhr;
  const zahl = n => n === 0 ? t('b_mal0') : n === 1 ? t('b_mal1') : t('b_mal', n.toLocaleString(t.sprache));
  const schief = e => hinweis(t.fehler(e));

  // ---------- Anhören: Es klingt immer nur einer ----------
  const striche = new Map(); // Song -> alle Knöpfe und Bilder, die ihn gerade zeigen
  const male = (id, an, laedt) => { for (const x of wurzel.querySelectorAll(`[data-los="${id}"]`)) { x.setAttribute('aria-pressed', an); x.toggleAttribute('aria-busy', !!laedt); x.setAttribute('aria-label', t(an ? 'b_halt' : 'b_hoeren')); const w = x.querySelector('span'); x.querySelector('svg').replaceWith(zeichen(an ? 'halt' : 'spiel', w ? 20 : 24)); if (w) w.textContent = t(an ? 'b_halt' : 'b_hoeren'); } if (!an) for (const x of wurzel.querySelectorAll(`[data-bild="${id}"] .ok-strich`)) x.remove(); };
  const halt = () => { const j = jetzt; jetzt = null; if (!j) return; try { k.abspieler?.halt(); } catch (e) { console.error(e); } male(j.id, false); };
  const strich = (s, sek) => { for (const b of wurzel.querySelectorAll(`[data-bild="${s.id}"]`)) { let x = b.querySelector('.ok-strich'); if (!x) b.append(x = h('div.strich')); const rand = parseFloat(getComputedStyle(b).paddingLeft); x.style.transform = `translateX(${Math.min(1, sek / Math.max(1, s.sekunden)) * (b.clientWidth - 2 * rand)}px)`; } };
  const spiele = async s => {
    if (jetzt?.id === s.id) return halt(); halt(); if (!k.abspieler) { location.assign(k.programmAdresse(s.id)); return; } const ich = jetzt = { id: s.id }; male(s.id, true, true);
    try { const voll = s.datei ? s : await k.ruf('song_holen', { p_id: s.id }, false); s.datei = voll.datei; if (jetzt !== ich) return; await k.abspieler.spiele({ id: s.id, titel: s.titel, datei: s.datei }, { stand: sek => jetzt === ich && strich(s, sek), ende: () => jetzt === ich && halt() }); if (jetzt !== ich) return; male(s.id, true);
      if (!s.gezaehlt) setTimeout(() => { if (jetzt === ich) { s.gezaehlt = true; k.ruf('song_gehoert', { p_id: s.id }, false).catch(() => { }); } }, 8000); } // erst wer acht Sekunden zuhört, zählt
    catch (e) { if (jetzt === ich) { jetzt = null; male(s.id, false); } schief(e.wort ? e : { wort: 'klang' }); if (!e.wort) console.error(e); } };

  // ---------- Stern ----------
  const stern = (s, gross) => { const zahlB = h('b', {}, s.sterne), b = h('button.stern', { type: 'button', 'aria-pressed': String(!!s.gesternt), disabled: s.meiner || k.ohneWege, onclick: async () => {
      if (b.dataset.rechnet) return; if (!k.anmeldung?.an && !await anmelden(k, { warum: t.fehler({ wort: 'anmelden' }) })) return; b.dataset.rechnet = 1; const an = !s.gesternt; setze(an, s.sterne + (an ? 1 : -1));
      try { const r = await k.ruf('stern_setzen', { p_id: s.id, p_an: an }); setze(r.gesternt, r.sterne); } catch (e) { setze(!an, s.sterne + (an ? -1 : 1)); schief(e); } finally { delete b.dataset.rechnet; } } }, zeichen('stern', gross ? 26 : 23), zahlB);
    const setze = (an, n) => { s.gesternt = an; s.sterne = Math.max(0, n); for (const x of wurzel.querySelectorAll(`[data-stern="${s.id}"]`)) x.male(); };
    b.dataset.stern = s.id; b.male = () => { b.setAttribute('aria-pressed', !!s.gesternt); b.setAttribute('aria-label', `${t(s.gesternt ? 'b_stern_weg' : 'b_stern')}, ${s.sterne}`); zahlB.textContent = s.sterne; }; b.male(); return b; };
  const status = s => s.status ? h('p.warnung', {}, t('b_status' + s.status)) : null;
  const nach = s => s.von && !k.ausgeblendet.hat(s.von) && h('span.leise.klein', {}, t('b_nach', s.von.titel, name(s.von.name, t.sprache)));

  const karte = s => h('li.lied', {}, h('div.bild', { 'data-bild': s.id }, aufbau(s)), h('div.unten', {}, h('button.los', { type: 'button', 'data-los': s.id, 'aria-pressed': 'false', 'aria-label': t('b_hoeren'), onclick: () => spiele(s) }, zeichen('spiel', 24)),
    h('div', {}, h('h3', {}, h('a', { href: k.songAdresse(s.id), onclick: e => { if (e.metaKey || e.ctrlKey || e.shiftKey || e.button) return; e.preventDefault(); einer(s.id, s, true); } }, s.titel)), h('p.leise.klein', {}, name(s.name, t.sprache), ' · ', dauer(s.sekunden))), stern(s)), status(s));

  // ---------- Liste ----------
  let letzter = null; const liste = async (schieb) => {
    ab.forEach(f => f()); ab = []; if (schieb && verlauf) history.pushState({ ok: 'liste' }, '', k.boardAdresse); const gitter = h('ul.gitter'), fuss = h('div.mehr', { 'aria-live': 'polite' });
    const tabs = h('div.tabs', { role: 'tablist' }, ['beliebt', 'neu', ...(k.ohneWege ? [] : ['meine'])].map(a => h('button', { type: 'button', role: 'tab', 'aria-selected': String(a === art), onclick: e => { art = a; for (const x of tabs.children) x.setAttribute('aria-selected', x === e.currentTarget); hole(); } }, t('b_' + a))));
    const feld = h('input', { type: 'search', maxLength: 40, placeholder: t('b_suche'), 'aria-label': t('b_suche'), value: suche, oninput: () => { clearTimeout(warteUhr); warteUhr = setTimeout(() => { suche = feld.value.trim(); hole(); }, 300); } });
    leere(wurzel).append(h('div.boardkopf', {}, h('div', {}, h('h1', {}, t('b_titel')), h('p.leise', {}, t('b_text'))), k.waehleSong && !k.ohneWege ? knopf(t('b_zeigen'), zeigen, { art: 'haupt', bild: 'plus' }) : ''), h('div.leiste', {}, tabs, h('div.suche', {}, zeichen('suche', 20), feld)), gitter, fuss);
    const hole = async mehr => {
      const nr = ++lauf; if (!mehr) { halt(); songs = []; gitter.replaceChildren(); } fuss.replaceChildren(h('p.leise', {}, t('einen_moment')));
      if (art === 'meine' && !k.anmeldung?.an) { fuss.replaceChildren(h('div.leer', {}, h('p', {}, t('b_meine_an')), knopf(t('anmelden'), async () => { if (await anmelden(k)) hole(); }))); return; }
      try { await k.ausgeblendet.gleiche(); const l = await k.ruf('song_liste', { p_art: art, p_suche: suche, p_nach: mehr ? letzter : null }, art === 'meine'); if (nr !== lauf) return; letzter = l.at(-1)?.id ?? null; const neu = l.filter(x => !songs.some(y => y.id === x.id) && !k.verborgen.has(x.id) && (art === 'meine' || !k.ausgeblendet.hat(x))); songs.push(...neu); gitter.append(...neu.map(karte)); fuss.replaceChildren(); if (jetzt) male(jetzt.id, true);
        if (art !== 'meine' && l.length >= 24 && !neu.length) return hole(true); // alles davon ist ausgeblendet
        if (!songs.length) fuss.append(h('div.leer', {}, h('p', {}, t(suche ? 'b_leer_suche' : art === 'meine' ? 'b_leer_meine' : 'b_leer')))); else if (art !== 'meine' && l.length >= 24) fuss.append(knopf(t('b_mehr'), () => hole(true))); }
      catch (e) { if (nr === lauf) fuss.replaceChildren(h('div.leer', {}, h('p', {}, t.fehler(e)), knopf(t('nochmal_knopf'), () => hole(mehr)))); } };
    if (k.anmeldung) ab.push(k.anmeldung.horche(() => hole())); await hole(); };
  const zeigen = async () => { const x = await k.waehleSong(); if (x?.datei) { const s = await zeigeSong(k, x.datei, x); if (s && wurzel.isConnected && !wurzel.querySelector('.ok-gross')) liste(); } };

  // ---------- Ein Song ----------
  const einer = async (id, s, schieb) => {
    ab.forEach(f => f()); ab = []; const nr = ++lauf; if (jetzt && jetzt.id !== id) halt(); if (schieb && verlauf) history.pushState({ ok: id }, '', k.songAdresse(id));
    const zur = knopf(t('b_alle'), () => liste(true), { art: 'ruhig', bild: 'zurueck' }), platz = h('div', {}, h('p.leise', {}, t('einen_moment'))); if (!s || !s.bild) leere(wurzel).append(zur, platz); else mal(s);
    try { const voll = await k.ruf('song_holen', { p_id: id }, false); if (nr !== lauf) return; s = Object.assign(s || {}, voll); mal(s); if (jetzt) male(jetzt.id, true); } catch (e) { if (nr !== lauf) return; leere(wurzel).append(zur, h('div.leer', {}, h('p', {}, t.fehler(e)), e.wort === 'netz' && knopf(t('nochmal_knopf'), () => einer(id)))); }
    function mal(s) {
      const g = h('article.gross', {}, h('div.kopfzeile', {}, h('div', {}, h('h1', {}, s.titel), h('p', {}, t('b_wer', name(s.name, t.sprache))), s.von && !k.ausgeblendet.hat(s.von) && h('a.klein', { href: k.songAdresse(s.von.id), onclick: e => { e.preventDefault(); einer(s.von.id, null, true); } }, t('b_nach', s.von.titel, name(s.von.name, t.sprache))), h('p.leise.klein', {}, `${dauer(s.sekunden)} · Tempo ${s.bpm} · ${zahl(s.gehoert)}`)), stern(s, true)),
        h('div.bild', { 'data-bild': s.id }, aufbau(s)), status(s),
        h('div.reihe', {}, knopf(t('b_hoeren'), () => spiele(s), { art: 'haupt', bild: 'spiel', 'data-los': s.id, 'aria-pressed': 'false' }), k.imStudio && knopf(t('b_studio'), async () => { halt(); try { const v = s.datei ? s : await k.ruf('song_holen', { p_id: s.id }, false); await k.imStudio({ id: s.id, titel: s.titel, datei: mitHerkunft(v.datei, s.id) }); } catch (e) { schief(e); } }, { bild: 'studio', title: t('b_studio_text') }), knopf(t('b_teilen'), () => teile(k, s), { bild: 'teilen' })),
        h('div.reihe', {}, s.meiner ? knopf(t('b_weg'), async () => { if (await frage(t('b_weg_titel'), t('b_weg_text', s.titel), t('b_weg_ja'), t)) try { await k.ruf('song_zurueckziehen', { p_id: s.id }); k.vergissIch(); liste(true); } catch (e) { schief(e); } }, { art: 'ruhig', bild: 'weg' }) : [knopf(t('b_melden'), () => melde(s), { art: 'ruhig', bild: 'fahne' }), k.ausgeblendet.hat(s) ? knopf(t('k_weg_zeig'), async () => { try { await k.ausgeblendet.zeig(k.ausgeblendet.eintraege.find(x => String(x.name) === String(s.name))); mal(s); } catch (e) { schief(e); } }, { art: 'ruhig' }) : knopf(t('b_aus'), () => blende(s), { art: 'ruhig', bild: 'person' })]), k.ausgeblendet.hat(s) && h('p.warnung', {}, t('b_aus_da')));
      leere(wurzel).append(zur, g); } };
  const blende = async s => { if (!await frage(t('b_aus_titel'), t('b_aus_text', name(s.name, t.sprache)), t('b_aus_ja'), t)) return; await k.ausgeblendet.aus(s); hinweis(t('b_aus_fertig')); liste(true); };
  // Grund 6 ist der Mensch dahinter, nicht der Song. Ein Server ohne 0007 kennt ihn noch nicht, dann geht es als „etwas anderes“ hinein
  const melde = s => dialog(t('m_titel'), t, (b, zu) => { const mit = h('input', { type: 'checkbox' }), schick = async n => { try { await k.ruf('song_melden', { p_id: s.id, p_grund: n }, false); } catch (e) { if (n !== 6 || e.wort !== 'unlesbar') throw e; await k.ruf('song_melden', { p_id: s.id, p_grund: 5 }, false); } };
    b.append(h('div.spalte.gruende', {}, [1, 2, 3, 4, 5, 6].map(n => knopf(t('m_' + n), async () => { try { await schick(n); if (mit.checked) await k.ausgeblendet.aus(s); k.verbirg(s.id); zu(); hinweis(t('m_danke')); liste(true); } catch (e) { schief(e); } }))), h('label.haken', {}, mit, h('span', {}, t('m_mit', name(s.name, t.sprache))))); });

  const zurueck = () => { const m = k.songAus(location.pathname); if (m) einer(m); else liste(); }; if (verlauf) addEventListener('popstate', zurueck);
  const start = erster || verlauf && (k.songAus(location.pathname) || /^[a-z0-9]{10}$/.exec(new URLSearchParams(location.search).get('song') || '')?.[0]); if (start) einer(start); else liste();
  return { zeige: id => einer(id, null, true), liste: () => liste(true), halt, weg() { halt(); lauf++; ab.forEach(f => f()); removeEventListener('popstate', zurueck); wurzel.remove(); } };
}
// Das Studio überliest Zeilen, die es nicht kennt. Kann es „herkunft“ einmal behalten, weiß das Board auch nach dem Umbauen, worauf ein Song aufbaut
export const mitHerkunft = (datei, id) => datei.replace(/\n/, '\nherkunft|' + id + '\n');
