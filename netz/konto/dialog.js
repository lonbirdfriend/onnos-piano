// Anmelden als Dialog, Künstlernamen aussuchen, Song zeigen
import { aufbau, dialog, fuege, h, hinweis, knopf, leere, markenknopf, meldung, zeichen } from './ui.js';
import { farbe, name, vorschlaege } from './namen.js';
import { herkunftAus, pruefeSong } from './songdatei.js';

// Der gemeinsame Teil: die drei Wege. los(weg) für Google und Apple, senden(mail) und pruefen(mail, code) für die Post (pruefen fehlt beim Windows-Programm)
export function wege(k, kasten, { los, senden, pruefen, mailText, fertig, vorweg = [] }) {
  const { t } = k, w = k.einstellungen.wege, sag = meldung(), fange = f => async () => { sag.sag(''); try { await f(); } catch (e) { sag.sag(t.fehler(e)); } };
  const anfang = () => {
    const feld = h('input', { type: 'email', autocomplete: 'email', inputMode: 'email', maxLength: 200, required: true, name: 'mail' });
    const post = h('form.spalte', { onsubmit: e => { e.preventDefault(); schick.click(); } }, h('label.feld', {}, h('span', {}, t('mail')), feld)); const schick = knopf(t('mail_knopf'), fange(async () => { const mail = await senden(feld.value); code(mail); })); post.append(schick);
    leere(kasten); fuege(kasten, [vorweg, w.includes('google') && markenknopf('google', t('mit_google'), fange(() => los('google'))), w.includes('apple') && markenknopf('apple', t('mit_apple'), fange(() => los('apple'))), w.includes('mail') && [w.length > 1 && h('div.oder', {}, t('oder')), post], sag, h('p.leise.klein', {}, t('an_alter'), k.seiten.datenschutz && [' ', h('a', { href: k.seiten.datenschutz }, t('datenschutz'))])]); };
  const code = mail => {
    const kopf = [h('h3', {}, t('mail_da')), h('p.leise', {}, mailText || t('mail_da_text', mail))], neu = knopf(t('mail_neu'), anfang, { art: 'ruhig' }); if (!pruefen) { leere(kasten); fuege(kasten, [kopf, sag, neu]); return; }
    const feld = h('input.code', { inputMode: 'numeric', autocomplete: 'one-time-code', maxLength: 12, 'aria-label': t('code'), placeholder: '······' }), ab = knopf(t('code_knopf'), fange(async () => { await pruefen(mail, feld.value); fertig(); }), { art: 'haupt' });
    leere(kasten); fuege(kasten, [kopf, h('form.spalte', { onsubmit: e => { e.preventDefault(); ab.click(); } }, feld, ab), sag, neu]); feld.focus(); };
  anfang(); }

// -> true, wenn jemand angemeldet ist. Google und Apple verlassen die Seite und kommen über den Rückweg wieder
export async function anmelden(k, { weiter, warum } = {}) {
  const { t } = k; if (k.anmeldung?.an) return true;
  if (!k.anmeldung || k.ohneWege) { await dialog(t('ohne_titel'), t, (b, zu) => b.append(h('p', {}, t('ohne_text')), h('div.reihe', {}, knopf(t('zu'), () => zu())))).ende; return false; }
  const d = dialog(t(warum ? 'anmelden' : 'an_titel'), t, (b, zu) => wege(k, b, { vorweg: [h('p.leise', {}, warum || t('an_text'))], los: w => k.anmeldung.mit(w, weiter), senden: m => k.anmeldung.mailSenden(m, weiter), pruefen: (m, c) => k.anmeldung.mailPruefen(m, c), fertig: () => zu(true) }));
  const ab = k.anmeldung.horche(a => a && d.zu(true)); try { return await d.ende === true; } finally { ab(); } // der Link kann auch in einem anderen Reiter aufgegangen sein
}

// Aus Vorschlägen aussuchen, nie tippen. -> der neue Name oder null
export function namenWahl(k, titel) {
  const { t } = k; return dialog(titel || t('k_name'), t, (b, zu) => {
    let wahl = null; const liste = h('div.namen'), sag = meldung(), ja = knopf(t('k_name_nimm'), async () => { try { zu(await k.ruf('konto_name', { p_a: wahl[0], p_b: wahl[1] })); } catch (e) { sag.sag(t.fehler(e)); } }, { art: 'haupt', disabled: true });
    const neu = () => { wahl = null; ja.disabled = true; liste.replaceChildren(...vorschlaege(8).map(n => { const x = knopf(name(n, t.sprache), () => { wahl = n; ja.disabled = false; for (const y of liste.children) y.setAttribute('aria-pressed', y === x); }, { 'aria-pressed': 'false' }); x.prepend(h('span.punkt', { style: 'background:' + farbe(n) })); return x; })); }; neu();
    b.append(h('p.leise', {}, t('k_name_text')), liste, sag, h('div.reihe', {}, ja, knopf(t('k_name_mehr'), neu, { bild: 'wuerfeln' }))); }, { schmal: false }).ende.then(x => x || null); }

// Einen Song aus dem Studio aufs Board bringen. -> der veröffentlichte Song oder null
export async function zeigeSong(k, text, { titel, herkunft } = {}) {
  const { t } = k; if (!await anmelden(k, { warum: t.fehler({ wort: 'anmelden' }) })) return null; const s = pruefeSong(text, { herkunft: herkunft || herkunftAus(text) }); let ich;
  if (!s.gut) { await dialog(t('z_titel'), t, (b, zu) => b.append(h('p', {}, s.aufnahmen.filter(Boolean).length ? t('z_aufnahmen', s.aufnahmen.filter(Boolean).slice(0, 3).join(', ')) : t.fehler(s)), h('div.reihe', {}, knopf(t('zu'), () => zu())))).ende; return null; }
  try { ich = await k.ich(true); if (ich.gesperrt) throw { wort: 'gesperrt' }; if (!ich.name) { if (!await namenWahl(k, t('z_erst_name'))) return null; ich = await k.ich(true); } } catch (e) { hinweis(t.fehler(e)); return null; }
  return dialog(t('z_titel'), t, (b, zu, um) => {
    const feld = h('input', { type: 'text', maxLength: 40, value: (titel || s.titel || '').slice(0, 40), autocomplete: 'off', name: 'titel' }), sag = meldung(), ok = h('input', { type: 'checkbox', checked: ich.regeln >= 1 });
    const ja = knopf(t('z_ja'), async () => { sag.sag(''); if (!ok.checked) return sag.sag(t.fehler({ wort: 'regeln' })); try { const neu = await k.ruf('song_veroeffentlichen', { p_titel: feld.value, p_datei: s.datei, p_regeln: 1 }); k.vergissIch(); fertig(neu); } catch (e) { sag.sag(t.fehler(e)); } }, { art: 'haupt' });
    const fertig = neu => { um(t('z_fertig')); leere(b).append(h('h3', {}, neu.titel), h('div.lied', {}, h('div.bild', {}, aufbau(neu))), h('div.reihe', {}, knopf(t('b_teilen'), () => teile(k, neu), { bild: 'teilen', art: 'haupt' }), k.zeigeSongseite && knopf(t('z_ansehen'), () => { zu(neu); k.zeigeSongseite(neu.id); }), !k.zeigeSongseite && knopf(t('zu'), () => zu(neu)))); };
    b.append(h('form.spalte', { onsubmit: e => { e.preventDefault(); ja.click(); } }, h('label.feld', {}, h('span', {}, t('z_song')), feld), h('p.leise.klein', {}, t('z_name', name(ich.name, t.sprache)), '. ', t('z_hilfe')), /^herkunft\|/m.test(s.datei) && h('p.leise.klein', {}, t('z_nach')), h('label.haken', {}, ok, h('span', {}, t('z_regeln'))), k.seiten.regeln && h('a.klein', { href: k.seiten.regeln, target: '_blank', rel: 'noopener' }, t('regeln')), sag, h('div.reihe', {}, ja, knopf(t('abbrechen'), () => zu(null))))); }).ende.then(x => x || null);
}
export async function teile(k, song) {
  const url = new URL(k.songAdresse(song.id), location.href).href; if (k.huelle) { await k.huelle.teile(song.titel, url).catch(() => 0); return; } if (navigator.share && matchMedia('(pointer: coarse)').matches) try { await navigator.share({ title: song.titel, url }); return; } catch (e) { if (e.name === 'AbortError') return; }
  try { await navigator.clipboard.writeText(url); hinweis(k.t('b_kopiert')); } catch { dialog(k.t('b_teilen'), k.t, b => { const f = h('input', { type: 'text', readOnly: true, value: url }); b.append(f); f.select(); }); } }
