// Das Blatt „Song teilen“ aus dem Studio: Link verschicken (ohne Konto), auf dem Board zeigen, als Musikdatei speichern. Hochgeladen wird erst auf „Link machen“. Unter Windows: quelltext/TeilenWindows.cs
import { dauer, dialog, h, hinweis, knopf, leere, meldung } from './ui.js';
import { herkunftAus, pruefeSong } from './songdatei.js';

// ---------- Was von diesem Gerät aus verschickt wurde ----------
// Der gewürfelte Schlüssel weist das Gerät aus: Damit lässt sich ein Link ohne Konto wieder abschalten. Er steht nur hier, der Server kennt bloß einen Abdruck davon
const MERK = 'onno-links', gut = id => /^[a-z0-9]{10}$/.test(id);
function lies() { try { const j = JSON.parse(localStorage.getItem(MERK) || '{}'), l = (Array.isArray(j.links) ? j.links : []).filter(x => x && gut(x.id)); return { schluessel: /^[\w-]{32,64}$/.test(j.schluessel) ? j.schluessel : null, links: l }; } catch { return { schluessel: null, links: [] }; } }
function schreib(m) { try { localStorage.setItem(MERK, JSON.stringify(m)); return true; } catch { return false; } }
export function schluessel() { const m = lies(); if (!m.schluessel) { m.schluessel = btoa(String.fromCharCode(...crypto.getRandomValues(new Uint8Array(24)))).replace(/\+/g, '-').replace(/\//g, '_'); if (!schreib(m) || lies().schluessel !== m.schluessel) throw { wort: 'platte' }; } return m.schluessel; } // erst merken, dann verschicken: Ein Link, den niemand mehr abschalten kann, darf nicht entstehen
const dazu = l => { const m = lies(); m.links = [l, ...m.links.filter(x => x.id !== l.id)].slice(0, 200); schreib(m); }, weg = id => { const m = lies(); m.links = m.links.filter(x => x.id !== id); schreib(m); };
export const deineLinks = () => lies().links;

// ---------- Text, Link und die Wege hinaus ----------
export const linkZu = (k, id) => { const u = new URL(k.songAdresse(id), location.href); if (k.t.sprache === 'en') u.searchParams.set('l', 'en'); return u.href; }; // dann ist auch die Vorschau in der Nachricht englisch
const zusammen = (text, url) => (text.trim() + '\n' + url).trim();
export const wege = (titel, text, url) => ({ whatsapp: 'https://wa.me/?text=' + encodeURIComponent(zusammen(text, url)), mail: 'mailto:?subject=' + encodeURIComponent(titel) + '&body=' + encodeURIComponent(zusammen(text, url).replace(/\n/g, '\r\n')) });
async function kopiere(k, was, gutText, feld) { try { await navigator.clipboard.writeText(was); hinweis(gutText); } catch { feld.focus(); feld.select(); } } // ohne Zwischenablage wenigstens markieren
// null: abgeschaltet. Sonst der Satz, warum nicht. „nicht_da“ sagt der Server auch, wenn der Link einem Konto gehört, das hier gerade nicht angemeldet ist. Darum danach nachsehen, ob es ihn noch gibt
export async function schalteAb(k, l) {
  if (l.konto && !k.angemeldet) return k.t('v_konto');
  try { await k.ruf('song_abschalten', { p_id: l.id, p_schluessel: lies().schluessel }, false); } catch (e) {
    if (e.wort !== 'nicht_da') return k.t.fehler(e); let da = true; try { await k.holeSong(l.id); } catch (x) { if (x.wort !== 'nicht_da') return k.t.fehler(x); da = false; } if (da) return k.t(k.angemeldet ? 'v_anderes' : 'v_konto'); }
  weg(l.id); return null; }

// ang: { titel, unberuehrt: am Song wurde nichts geändert, musikdatei(): speichern, board(): aufs Board. Fehlt eins, fehlt der Knopf }
export function verschicke(k, text, { titel, unberuehrt = false, musikdatei = null, board = null } = {}) {
  const { t } = k, herkunft = herkunftAus(text), s = pruefeSong(text, { herkunft }); titel = (titel || s.titel || '').slice(0, 40).trim();
  const wort = x => t(unberuehrt ? 'v_fremd' : herkunft ? 'v_weiter' : 'v_eigen', x);
  return dialog(t('v_titel'), t, (b, zu, um) => {
    const oben = () => { b.closest('dialog').querySelectorAll('*').forEach(x => { x.scrollTop = 0; }); b.closest('dialog').scrollTop = 0; b.tabIndex = -1; b.focus({ preventScroll: true }); }; // neuer Inhalt fängt oben an, und die Leiste mit dem Kreuz bekommt keinen Rahmen
    const anfang = () => {
      um(t('v_titel')); leere(b); const n = lies().links.length;
      const sonst = h('div.reihe.teilwege', {}, board && k.da && !k.ohneWege && s.gut && knopf(t('v_board'), () => { zu(); board(); }, { bild: 'person' }), musikdatei && knopf(t('v_musik'), () => { zu(); musikdatei(); }, { bild: 'note' })), rest = [h('div.oder', {}, t('v_oder')), sonst, n > 0 && k.da && knopf(t('v_liste_n', n), liste, { art: 'ruhig' })];
      const statt = x => { leere(b).append(h('p', {}, x), sonst); };
      if (!k.da) return statt(t('v_aus')); if (!s.gut) { const a = s.aufnahmen.filter(Boolean).slice(0, 3); return statt(a.length ? t('v_aufnahmen', a.join(', ')) : t.fehler(s)); }
      const feld = h('input', { type: 'text', maxLength: 40, value: titel, autocomplete: 'off', name: 'titel', enterkeyhint: 'done' }), bot = h('textarea.kurz', { maxLength: 300, rows: 3 }), sag = meldung(); let eigen = false; bot.value = wort(titel);
      bot.addEventListener('input', () => { eigen = true; }); feld.addEventListener('input', () => { if (!eigen) bot.value = wort(feld.value.trim()); });
      const ja = knopf(t('v_ja'), async () => { sag.sag(''); try {
          const r = await k.ruf('song_verschicken', { p_titel: feld.value, p_datei: s.datei, p_schluessel: schluessel() }, false); if (r?.fehler) throw { wort: r.fehler }; if (!gut(r?.id)) throw { wort: 'stoerung' }; const l = { id: r.id, titel: r.titel, sekunden: r.sekunden, wann: Date.now(), konto: !!r.meiner }; dazu(l); if (b.isConnected) fertig(l, bot.value);
        } catch (e) { sag.sag(e.mehr?.code === 'PGRST202' ? t('v_aus') : e.wort === 'netz' ? t('v_netz') : t.fehler(e)); } }, { art: 'haupt', bild: 'teilen' }); // PGRST202: der Server kennt 0008 noch nicht
      const satz = h('p.leise.klein', {}, t('v_sicher'), ' ', k.seiten.regeln ? h('a', { href: k.seiten.regeln, target: '_blank', rel: 'noopener' }, t('regeln')) : t('regeln'), '.');
      b.append(h('form.spalte.teilform', { onsubmit: e => { e.preventDefault(); ja.click(); } }, h('p.leise', {}, t('v_text')), h('label.feld', {}, h('span', {}, t('z_song')), feld), h('label.feld', {}, h('span', {}, t('v_wort')), bot), satz, sag, ja), ...rest.filter(Boolean)); oben(); };
    const fertig = (l, botschaft) => {
      um(t('v_da')); leere(b); const url = linkZu(k, l.id), bot = h('textarea.kurz', { maxLength: 300, rows: 3, 'aria-label': t('v_wort') }), feld = h('input', { type: 'text', readOnly: true, value: url, 'aria-label': t('v_adresse'), onfocus: () => feld.select() }), sag = meldung(); bot.value = botschaft; const aussen = { target: '_blank', rel: 'noopener noreferrer' };
      const wa = h('a.knopf', aussen, 'WhatsApp'), mail = h('a.knopf', aussen, t('v_mail')), stell = () => { const w = wege(l.titel, bot.value, url); wa.href = w.whatsapp; mail.href = w.mail; }; stell(); bot.addEventListener('input', stell);
      // Der Teilen-Dialog des Systems, wo es ihn gibt. Am Rechner ist Kopieren meist schneller, darum steht es dort vorn
      const system = k.huelle ? () => k.huelle.teile(l.titel, url, bot.value.trim()).catch(() => 0) : navigator.share && (async () => { try { await navigator.share({ title: l.titel, text: bot.value.trim(), url }); } catch (e) { if (e.name !== 'AbortError') kopiere(k, zusammen(bot.value, url), t('v_kopiert'), feld); } }), finger = !!k.huelle || matchMedia('(pointer: coarse)').matches;
      const teil = art => system && knopf(t('v_teilen'), system, { art, bild: 'teilen' }), alles = art => knopf(t('v_alles'), () => kopiere(k, zusammen(bot.value, url), t('v_kopiert'), feld), { art }), vorn = system && finger;
      b.append(h('h3', {}, l.titel), bot, feld, h('div.reihe.teilwege', {}, vorn ? teil('haupt') : alles('haupt'), vorn ? alles('') : '', knopf(t('v_nur'), () => kopiere(k, url, t('b_kopiert'), feld)), wa, mail, !vorn && teil('')), sag,
        h('div.reihe', {}, h('a.knopf.ruhig', { href: url, ...aussen }, t('v_ansehen')), knopf(t('v_ab'), async () => { const f = await schalteAb(k, l); if (f) return sag.sag(f); zu(); hinweis(t('v_ab_fertig')); }, { art: 'ruhig' }))); oben(); };
    const liste = () => {
      um(t('v_liste')); leere(b); const sag = meldung(), l = lies().links; if (!l.length) return anfang();
      b.append(h('p.leise.klein', {}, t('v_liste_text')), sag, h('div.spalte.links', {}, l.slice(0, 50).map(x => h('div.innen.zeile', {}, h('div', {}, h('b', {}, x.titel), h('p.leise.klein', {}, new Date(x.wann).toLocaleDateString(t.sprache === 'en' ? 'en-GB' : 'de-DE'), x.sekunden ? ' · ' + dauer(x.sekunden) : '')), h('div.reihe', {}, knopf(t('v_kopie'), e => kopiere(k, linkZu(k, x.id), t('b_kopiert'), e.currentTarget)), knopf(t('v_weg'), async () => { const f = await schalteAb(k, x); if (f) sag.sag(f); else liste(); }))))), knopf(t('zurueck'), anfang, { art: 'ruhig', bild: 'zurueck' })); oben(); };
    anfang(); }).ende; }

// Auf der Kontoseite: was angemeldet verschickt wurde, von jedem Gerät. Ein Server ohne 0008 kennt das nicht, dann bleibt die Karte weg
export async function linkKarte(k, ort, gilt) {
  const { t } = k; let l; try { l = await k.ruf('song_verschickte', {}); } catch { return; } if (!gilt()) return; leere(ort); ort.className = ''; ort.removeAttribute('style'); if (!l.length) return; ort.className = 'ok-karte ok-links'; ort.style.marginTop = '14px';
  ort.append(h('div', {}, h('h3', {}, t('v_liste')), h('p.leise.klein', {}, t('v_liste_text'))), ...l.map(s => h('div.innen.zeile', {}, h('div', {}, h('a', { href: k.songAdresse(s.id), target: '_blank', rel: 'noopener' }, s.titel), s.status ? h('p.warnung', {}, t('b_status' + s.status)) : h('p.leise.klein', {}, new Date(s.wann).toLocaleDateString(t.sprache === 'en' ? 'en-GB' : 'de-DE'), ' · ', dauer(s.sekunden))), knopf(t('v_weg'), async () => { const f = await schalteAb(k, { id: s.id, konto: true }); if (f) hinweis(f); else { hinweis(t('v_ab_fertig')); await linkKarte(k, ort, gilt); } })))); }
