// Anmelden als Dialog, Passwort, Künstlernamen aussuchen, Song zeigen
import { aufbau, dialog, formular, fuege, h, hinweis, knopf, leere, mailfeld, markenknopf, meldung, passwortfeld, werIstDas } from './ui.js';
import { guteMail } from './anmeldung.js';
import { pruefePasswort } from './passwort.js';
import { farbe, name, vorschlaege } from './namen.js';
import { herkunftAus, pruefeSong } from './songdatei.js';
import { linkZu } from './verschicken.js';

// Welches Feld gemeint ist, wenn etwas nicht stimmt
const amFeld = (wort, mail, pw) => { if (/^mail_(falsch|nicht)/.test(wort)) mail?.falsch(); else if (/^(passwort_|zugang_falsch)/.test(wort)) pw?.falsch(); };

// Ein neues Passwort aussuchen. a: Ausweis aus dem Code oder Link, angemeldet ist man erst danach. art: „neu“ oder „vergessen“
export function passwortWahl(k, kasten, a, art, fertig, wort) {
  const { t } = k, pw = passwortfeld(t, { neu: true, hilfe: t('pw_hilfe') }), sag = meldung(); if (wort) sag.sag(t.fehler({ wort }));
  leere(kasten); fuege(kasten, [h('h3', {}, t(art === 'neu' ? 'np_neu' : 'np_titel')), h('p.leise', {}, t('np_text', a.mail)), formular([werIstDas(a.mail), pw.drin, sag], t('np_knopf'), async () => { sag.sag(''); pw.zu(); try { fertig(await k.anmeldung.setzePasswort(a, pw.e.value)); } catch (e) { sag.sag(t.fehler(e)); amFeld(e.wort, null, pw); } })]); pw.e.focus(); }

// „Schau in dein Postfach“: Code eintippen, noch einmal schicken. Beim Windows-Programm zählt der Link. Eine neue Adresse bekommt aber erst eine Mail nur mit Code (bestaetigung.html, ohne Link, damit niemand
// ein von Fremden vorbereitetes Konto mit einem Klick bestätigt). Der Code bestätigt sie, der Ausweis dazu wird gleich weggeworfen, und dann kommt die Mail mit dem Link
export function postSeite(k, kasten, { art, mail, passwort = null, seit = Date.now(), weiter, fertig, zurueck, programm = null }) {
  const { t } = k, A = k.anmeldung, sag = meldung(), WARTE = 60; let a = null, uhr;
  if (art === 'neu' && passwort) A.halte(mail, passwort); // öffnet jemand den Link in einem zweiten Reiter, geht es auch von hier aus weiter
  const zeit = () => { const n = Math.ceil(WARTE - (Date.now() - seit) / 1000); neu.disabled = n > 0; neu.lastChild.textContent = n > 0 ? t('mail_nochmal_in', n) : t('mail_nochmal'); if (n <= 0 || !neu.isConnected) clearInterval(uhr); }, los = () => { clearInterval(uhr); uhr = setInterval(zeit, 1000); zeit(); };
  const neu = knopf(t('mail_nochmal'), async () => { sag.sag(''); try { if (programm) await programm.senden(mail); else await A.schicke(art, mail, { weiter, nochmal: true }); a = null; seit = Date.now(); los(); sag.sag(t('mail_nochmal_da'), true); } catch (e) { sag.sag(t.fehler(e)); } }, { art: 'ruhig' });
  const unten = h('div.reihe.mitte', {}, neu, knopf(t('mail_neu'), zurueck, { art: 'ruhig' })), kopf = [h('h3', {}, t('mail_da')), h('p.leise', {}, t(programm ? 'w_mail' : art === 'vergessen' ? 'pv_da_text' : 'mail_da_text', mail))], spam = h('p.leise.klein', {}, t('mail_spam'));
  leere(kasten);
  const feld = h('input.code', { inputmode: 'numeric', autocomplete: 'one-time-code', maxLength: 12, 'aria-label': t('code'), placeholder: '······', name: 'code' });
  if (programm) { const erst = h('div.spalte', {}, h('p.leise', {}, t('w_erst')), formular([feld], t('weiter'), async () => { sag.sag(''); try { const x = await A.pruefe('mail', mail, feld.value); A.anbieter.abmelden(x).catch(() => { }); erst.remove(); await programm.senden(mail); seit = Date.now(); los(); sag.sag(t('w_bestaetigt'), true); } catch (e) { sag.sag(t.fehler(e)); } }));
    fuege(kasten, [kopf, erst, sag, spam, unten]); los(); return; }
  fuege(kasten, [kopf, formular([feld, sag], t(art === 'mail' ? 'code_knopf' : 'weiter'), async () => {
    sag.sag(''); try {
      a ||= await A.pruefe(art, mail, feld.value); if (art === 'mail') { await A.nimm(a); return fertig(); } if (art === 'vergessen' || !passwort) return passwortWahl(k, kasten, a, art, fertig);
      try { fertig(await A.setzePasswort(a, passwort)); } catch (e) { if (!/^passwort_/.test(e.wort)) throw e; passwortWahl(k, kasten, a, art, fertig, e.wort); } }
    catch (e) { sag.sag(t.fehler(e)); if (e.wort === 'code_falsch') { feld.select(); feld.focus(); } } }), spam, unten]); los(); feld.focus(); }

// Der gemeinsame Teil: alle Wege, die eingerichtet sind. los(weg) für Google und Apple. programm: { senden(mail) } für das Windows-Programm, dort gibt es nur den Link per Mail
// fertig(wie) kommt, wenn jemand angemeldet ist. wie = „bleibt“: Das neue Passwort wurde nicht gespeichert
export function wege(k, kasten, { los, weiter, fertig, vorweg = [], programm = null }) {
  const { t } = k, A = k.anmeldung, w = k.einstellungen.wege, mitPw = w.includes('passwort') && !programm, mitCode = w.includes('mail') || !!programm && w.includes('passwort'), marken = w.includes('google') || w.includes('apple'), sag = meldung(); let mail = programm && A.wer?.mail || '', feld, pw;
  const fange = f => async () => { sag.sag(''); pw?.zu(); try { await f(); } catch (e) { sag.sag(t.fehler(e)); amFeld(e.wort, feld, pw); } }, merk = () => { mail = feld.e.value; }, post = (art, mehr) => postSeite(k, kasten, { art, mail, weiter, fertig, programm, zurueck: () => anfang(art === 'neu' ? 'neu' : 'an'), ...mehr });
  const sende = async (art, passwort) => { mail = programm ? await programm.senden(feld.e.value) : await A.schicke(art, feld.e.value, { weiter }); post(art, { passwort }); };

  const anfang = (seite = 'an') => {
    A.verwirf(); sag.sag(''); feld = mailfeld(t, mail); pw = null; const neu = seite === 'neu', teile = [];
    if (mitPw) {
      const wechsle = s => { if (s === seite) return; merk(); anfang(s); kasten.querySelector('[role=tab][aria-selected=true]').focus(); }, tab = s => h('button', { type: 'button', role: 'tab', 'aria-selected': String(s === seite), tabIndex: s === seite ? 0 : -1, onclick: () => wechsle(s) }, t(s === 'neu' ? 'pw_neu_tab' : 'anmelden'));
      pw = passwortfeld(t, { neu, hilfe: neu ? t('pw_hilfe') : null }); teile.push(h('div.tabs.halb', { role: 'tablist', onkeydown: e => { if (e.key === 'ArrowLeft' || e.key === 'ArrowRight') { e.preventDefault(); wechsle(neu ? 'an' : 'neu'); } } }, tab('an'), tab('neu')));
      teile.push(neu ? formular([feld.drin, pw.drin, sag], t('pw_neu_knopf'), fange(async () => { const f = pruefePasswort(pw.e.value, guteMail(feld.e.value)); if (f) throw { wort: f }; await sende('neu', pw.e.value); }))
        : formular([feld.drin, pw.drin, sag], t('anmelden'), fange(async () => { const p = pw.e.value; try { await A.mitPasswort(feld.e.value, p); fertig(); } catch (e) { if (e.wort !== 'unbestaetigt') throw e; await sende('neu', p); } })));
      if (!neu) teile.push(h('div.reihe.mitte', {}, knopf(t('pw_vergessen'), () => { merk(); vergessen(); }, { art: 'ruhig' }), mitCode && knopf(t('pw_ohne'), fange(() => sende('mail')), { art: 'ruhig' }))); }
    else teile.push(mitCode ? formular([feld.drin, sag], t(programm ? 'w_knopf' : 'mail_knopf'), fange(() => sende('mail'))) : sag);
    leere(kasten); fuege(kasten, [vorweg, w.includes('google') && markenknopf('google', t('mit_google'), fange(() => los('google'))), w.includes('apple') && markenknopf('apple', t('mit_apple'), fange(() => los('apple'))), marken && (mitPw || mitCode) && h('div.oder', {}, t('oder')), teile,
      k.ohneGoogle && (mitPw || mitCode) && h('p.leise.klein', {}, t(mitPw ? 'an_selbe_pw' : 'an_selbe')), h('p.leise.klein', {}, t('an_alter'), k.seiten.datenschutz && [' ', h('a', { href: k.seiten.datenschutz }, t('datenschutz'))])]); };

  const vergessen = () => { sag.sag(''); pw = null; feld = mailfeld(t, mail); leere(kasten); fuege(kasten, [h('h3', {}, t('pw_vergessen')), h('p.leise', {}, t('pv_text')), formular([feld.drin, sag], t('pv_knopf'), fange(() => sende('vergessen'))), h('div.reihe.mitte', {}, knopf(t('zurueck'), () => { merk(); anfang(); }, { art: 'ruhig' }))]); feld.e.focus(); };
  // Wer zwischendurch im Postfach war und die Seite neu öffnen musste, macht beim Code weiter
  const o = !programm && A.offenePost; if (o && (o.art === 'mail' ? mitCode : mitPw)) { mail = o.mail; post(o.art, { seit: o.seit }); } else anfang(); }

const sagWie = (k, wie) => { if (wie === 'bleibt') dialog(k.t('np_bleibt_titel'), k.t, (b, zu) => fuege(b, [h('p', {}, k.t('np_bleibt')), h('div.reihe', {}, knopf(k.t('zu'), () => zu(), { art: 'haupt' }))])); };
// -> true, wenn jemand angemeldet ist. Google und Apple verlassen die Seite und kommen über den Rückweg wieder
export async function anmelden(k, { weiter, warum } = {}) {
  const { t } = k; if (k.anmeldung?.an) return true;
  if (!k.anmeldung || k.ohneWege) { await dialog(t('ohne_titel'), t, (b, zu) => b.append(h('p', {}, t('ohne_text')), h('div.reihe', {}, knopf(t('zu'), () => zu())))).ende; return false; }
  let ich; const d = dialog(t(warum ? 'anmelden' : 'an_titel'), t, (b, zu) => { ich = { zu }; wege(k, b, { vorweg: [h('p.leise', {}, warum || t('an_text'))], weiter, los: w => k.anmeldung.mit(w, weiter), fertig: wie => { zu(true); sagWie(k, wie); } }); });
  const ab = k.anmeldung.horche(a => a && ich.zu(true)); try { return await d.ende === true; } finally { ab(); k.anmeldung.lassLos(); } // der Link kann auch in einem anderen Reiter aufgegangen sein
}
// Nach dem Link aus der Mail, wenn kein offener Reiter das Passwort mehr weiß. Wer hier schließt, ist trotzdem angemeldet, die Adresse ist ja bestätigt
export const fragePasswort = (k, a, art) => dialog(k.t(art === 'neu' ? 'pw_neu_tab' : 'pw_vergessen'), k.t, (b, zu) => passwortWahl(k, b, a, art, wie => { zu(); sagWie(k, wie); })).ende;
// Auf der Kontoseite. Wer keins hat oder es nicht mehr weiß, bekommt einen Code an seine Adresse
export const aenderePasswort = k => dialog(k.t('k_pw_anders'), k.t, (b, zu) => {
  const { t } = k, A = k.anmeldung, mail = A.wer.mail, fertig = () => { zu(); hinweis(t('k_pw_fertig')); }, sag = meldung();
  const anfang = () => { A.verwirf(); const alt = passwortfeld(t, { text: t('k_pw_alt') }), neu = passwortfeld(t, { neu: true, text: t('k_pw_neu'), hilfe: t('pw_hilfe') }); leere(b); fuege(b, [formular([werIstDas(mail), alt.drin, neu.drin, sag], t('k_pw_knopf'), async () => { sag.sag(''); alt.zu(); neu.zu(); try { await A.aenderePasswort(alt.e.value, neu.e.value); fertig(); } catch (e) { sag.sag(t.fehler(e.wort === 'zugang_falsch' ? { wort: 'passwort_alt_falsch' } : e)); (/^(zugang_falsch|passwort_fehlt)$/.test(e.wort) ? alt : /^passwort_/.test(e.wort) ? neu : null)?.falsch(); } }),
    h('div.reihe.mitte', {}, knopf(t('k_pw_keins'), async () => { sag.sag(''); try { await A.schicke('vergessen', mail, { weiter: k.kontoAdresse }); postSeite(k, b, { art: 'vergessen', mail, weiter: k.kontoAdresse, fertig, zurueck: anfang }); } catch (e) { sag.sag(t.fehler(e)); } }, { art: 'ruhig' }))]); }; anfang(); }).ende;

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
  const url = linkZu(k, song.id); if (k.huelle) { await k.huelle.teile(song.titel, url).catch(() => 0); return; } if (navigator.share && matchMedia('(pointer: coarse)').matches) try { await navigator.share({ title: song.titel, url }); return; } catch (e) { if (e.name === 'AbortError') return; }
  try { await navigator.clipboard.writeText(url); hinweis(k.t('b_kopiert')); } catch { dialog(k.t('b_teilen'), k.t, b => { const f = h('input', { type: 'text', readOnly: true, value: url }); b.append(f); f.select(); }); } }
