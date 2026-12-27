// Die Seite hinter /song/<id>: Jemand hat einen Link bekommen, meist aufs Handy. Erst hören, dann weiterbauen. Gilt für verschickte Songs und für die vom Board
import { aufbau, dauer, h, knopf, leere, zeichen } from './ui.js';
import { name } from './namen.js';
import { teile } from './dialog.js';
import { meldeSong } from './songmelden.js';

// ang: { hoeren: Modul mit wecke(), spiele(datei, …), halt() und geht (spielen/hoeren.js), studio: Adresse zum Selberbauen }
export async function empfang(k, ort, id, { hoeren, studio = '/spielen/#studio' }) {
  const { t } = k, wurzel = h('section.wurzel.seite.empfang'); ort.append(wurzel); wurzel.append(h('p.leise', {}, t('einen_moment'))); let s;
  const selbst = art => h('a.knopf' + (art ? '.' + art : ''), { href: studio }, zeichen('plus'), t('e_selbst'));
  try { s = await k.holeSong(id); } catch (e) { leere(wurzel).append(h('div.leer', {}, h('p', {}, e.wort === 'nicht_da' ? t('e_weg') : t.fehler(e)), e.wort === 'nicht_da' ? selbst('haupt') : knopf(t('nochmal_knopf'), () => location.reload(), { art: 'haupt' }), h('p.klein', {}, t('e_frei')))); return; }
  document.title = s.titel; const lage = h('p.leise.lage', { role: 'status' }), zeit = h('span.zeit', {}, dauer(s.sekunden)), strich = h('div.strich', { hidden: true }), rund = h('span.gross-los', {}, zeichen('spiel', 38)), bild = h('div.bild', {}, aufbau(s), strich);
  const buehne = h('button.buehne', { type: 'button', 'aria-label': t('e_hoeren'), onclick: () => laeuft ? aus() : an() }, bild, rund, zeit); let laeuft = 0, lauf = 0, gezaehlt = false;
  const male = wie => { buehne.dataset.wie = wie; buehne.setAttribute('aria-label', t(wie === 'aus' ? 'e_hoeren' : 'e_halt')); rund.replaceChildren(zeichen(wie === 'aus' ? 'spiel' : 'halt', 38)); };
  const aus = () => { lauf++; laeuft = 0; hoeren.halt(); male('aus'); lage.textContent = ''; strich.hidden = true; zeit.textContent = dauer(s.sekunden); buehne.style.removeProperty('--weit'); };
  const an = async () => {
    if (!hoeren.geht()) { lage.textContent = t('e_alt'); return; } hoeren.wecke(); /* noch in der Berührung, sonst bleibt der Ton auf dem iPhone aus */ laeuft = 1; const nr = ++lauf; male('laedt'); lage.textContent = t('e_laedt'); buehne.style.setProperty('--weit', '4%');
    try { await hoeren.spiele(s.datei, { sprache: t.sprache, fort: x => { if (nr === lauf) buehne.style.setProperty('--weit', Math.round(4 + 96 * x) + '%'); }, gilt: () => nr === lauf,
        stand: sek => { if (nr !== lauf) return; if (buehne.dataset.wie !== 'an') { male('an'); buehne.style.removeProperty('--weit'); } lage.textContent = hoeren.klingt() ? '' : t('e_tippe'); strich.hidden = false; strich.style.left = Math.min(1, sek / Math.max(1, s.sekunden)) * 100 + '%'; zeit.textContent = `${dauer(Math.floor(sek))} / ${dauer(s.sekunden)}`; if (sek > 8 && !gezaehlt) { gezaehlt = true; k.ruf('song_gehoert', { p_id: s.id }, false).catch(() => { }); } },
        ende: () => { if (nr === lauf) aus(); } }); }
    catch (e) { console.error(e); if (nr === lauf) { aus(); lage.textContent = navigator.onLine === false ? t.fehler({ wort: 'netz' }) : t('e_kein_ton'); } } };
  const nach = s.von ? h('a.klein', { href: k.songAdresse(s.von.id) }, t('b_nach', s.von.titel, name(s.von.name, t.sprache))) : s.nach ? h('p.leise.klein', {}, t('e_nach', s.nach)) : null; male('aus');
  leere(wurzel).append(h('div.oben', {}, h('p.leise', {}, s.verschickt || !s.name ? t('e_wer') : t('b_wer', name(s.name, t.sprache))), h('h1', {}, s.titel), nach), buehne, lage,
    h('div.wege', {}, h('a.knopf.haupt', { href: k.programmAdresse(s.id) }, zeichen('studio'), t('e_studio')), selbst()), h('p.leise.frei', {}, t('e_frei')),
    h('div.reihe.mitte', {}, !s.verschickt && h('a.knopf.ruhig', { href: '/board?song=' + s.id }, zeichen('stern'), t('e_board')), knopf(t('b_teilen'), () => teile(k, s), { art: 'ruhig', bild: 'teilen' }), !s.meiner && knopf(t('b_melden'), () => meldeSong(k, s, () => location.assign('/board')), { art: 'ruhig', bild: 'fahne' })));
  if (s.status) lage.textContent = t('b_status' + s.status); }
