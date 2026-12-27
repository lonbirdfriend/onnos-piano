// Kleine Helfer zum Bauen der Oberfläche. Es gibt hier absichtlich kein innerHTML: Alles, was von anderen kommt, landet nur als Text auf der Seite
const NS = 'http://www.w3.org/2000/svg';
export function h(art, ang = {}, ...kinder) {
  const [name, ...kl] = art.split('.'), e = document.createElement(name || 'div'); if (kl.length) e.className = kl.map(k => 'ok-' + k).join(' ');
  for (const [k, v] of Object.entries(ang || {})) { if (v == null || v === false) continue; if (k.startsWith('on')) e.addEventListener(k.slice(2), v); else if (k in e && typeof v !== 'string' && k !== 'style') e[k] = v; else e.setAttribute(k, v === true ? '' : v); }
  fuege(e, kinder); return e; }
export function fuege(e, kinder) { for (const k of kinder.flat(9)) if (k != null && k !== false) e.append(k instanceof Node ? k : String(k)); return e; }
export const svg = (art, ang = {}, ...kinder) => { const e = document.createElementNS(NS, art); for (const [k, v] of Object.entries(ang)) e.setAttribute(k, v); e.append(...kinder); return e; };

// Eigene schlichte Zeichen, 24 x 24. g: gefüllt
const Z = {
  bild: ['', 'M4 5h16v14H4zM4 16l4.500-4.500 4 4L15.500 12.500 20 17M9 9.200v.010'],
  spiel: ['g', 'M7 4.6v14.8c0 1 1.1 1.6 2 1.1l11.6-7.4c.8-.5.8-1.7 0-2.2L9 3.5c-.9-.5-2 .1-2 1.1z'], halt: ['g', 'M7 4h3.4v16H7zM13.6 4H17v16h-3.4z'], stern: ['g', 'M12 2.6l2.9 5.9 6.5.95-4.7 4.6 1.1 6.45L12 17.45 6.2 20.5l1.1-6.45-4.7-4.6 6.5-.95z'],
  suche: ['', 'M10.5 17a6.5 6.5 0 100-13 6.5 6.5 0 000 13zM15.4 15.4L20 20'], zu: ['', 'M6 6l12 12M18 6L6 18'], teilen: ['', 'M9.5 14.5l5-5M8 11l-2.2 2.2a3.5 3.5 0 105 5L13 16M11 8l2.2-2.2a3.5 3.5 0 115 5L16 13'], note: ['', 'M9 18V6l10-2v12M9 18a2.500 2.500 0 11-5 0 2.500 2.500 0 015 0zM19 16a2.500 2.500 0 11-5 0 2.500 2.500 0 015 0z'], fahne: ['', 'M6 21V4M6 4.5c4-2 8 2 12 0v9c-4 2-8-2-12 0'], studio: ['', 'M4 7h7M14 7h6M4 12h4M11 12h9M4 17h9M16 17h4'], weg: ['', 'M5 7h14M10 7V4.5h4V7M7 7l.8 12.5h8.4L17 7'], zurueck: ['', 'M14.5 5.5L8 12l6.5 6.5'], person: ['', 'M12 12a4 4 0 100-8 4 4 0 000 8zM4.5 20c1-4 4-5.5 7.5-5.5s6.5 1.5 7.5 5.5'], plus: ['', 'M12 5v14M5 12h14'], haken: ['', 'M5 12.5l4.5 4.5L19 7.5'], wuerfeln: ['', 'M4 8h3c5 0 5 8 10 8h3M4 16h3c2 0 3.200-1.300 4.200-3M20 8h-3c-2 0-3.200 1.300-4.200 3M17.500 5.500L20 8l-2.500 2.500M17.500 13.500L20 16l-2.500 2.500'] };
export function zeichen(n, gr = 22) { const [g, d] = Z[n]; return svg('svg', { viewBox: '0 0 24 24', width: gr, height: gr, 'aria-hidden': 'true', ...(g ? { fill: 'currentColor' } : { fill: 'none', stroke: 'currentColor', 'stroke-width': 2, 'stroke-linecap': 'round', 'stroke-linejoin': 'round' }) }, svg('path', { d })); }

export function knopf(text, tu, { art = '', bild = null, ...ang } = {}) {
  const b = h('button.knopf' + (art ? '.' + art : ''), { type: 'button', ...ang }, bild && zeichen(bild), text && h('span', {}, text));
  b.addEventListener('click', async e => { if (b.dataset.rechnet) return; const r = tu(e); if (r instanceof Promise) { b.dataset.rechnet = 1; b.setAttribute('aria-busy', 'true'); try { await r; } finally { delete b.dataset.rechnet; b.removeAttribute('aria-busy'); } } }); return b; }
// Ein Formular mit richtigem Sendeknopf: Enter sendet aus jedem Feld, und der Passwortspeicher des Browsers erkennt es. Geprüft wird selbst, damit die Meldungen in der Sprache der Seite kommen
export function formular(kinder, text, tu) {
  const b = h('button.knopf.haupt', { type: 'submit' }, h('span', {}, text)), f = h('form.spalte', { method: 'post', noValidate: true, onsubmit: async e => { e.preventDefault(); if (b.dataset.rechnet) return; b.dataset.rechnet = 1; b.setAttribute('aria-busy', 'true'); try { await tu(); } finally { delete b.dataset.rechnet; b.removeAttribute('aria-busy'); } } }, kinder, b); return f; }
let feldNr = 0; const beschriftet = (text, e, drum = e, hilfe) => { const id = e.id = 'ok-f' + ++feldNr, hi = hilfe && h('p.leise.klein', { id: id + 'h' }, hilfe); if (hi) e.setAttribute('aria-describedby', id + 'h'); return h('div.feld', {}, h('label', { for: id }, text), drum, hi); };
// falsch(): rot umranden, vorlesen lassen, hinspringen
const mitFehler = f => Object.assign(f, { falsch() { f.e.setAttribute('aria-invalid', 'true'); f.e.focus(); f.e.addEventListener('input', () => f.e.removeAttribute('aria-invalid'), { once: true }); } });
export const mailfeld = (t, wert = '') => { const e = h('input', { type: 'email', autocomplete: 'email', inputmode: 'email', autocapitalize: 'none', spellcheck: 'false', maxLength: 200, required: true, name: 'mail', value: wert }); return mitFehler({ e, drin: beschriftet(t('mail'), e) }); };
// neu: Der Browser darf ein neues Passwort vorschlagen, sonst setzt er das gespeicherte ein
export function passwortfeld(t, { neu = false, text = t('pw'), hilfe = null } = {}) {
  const e = h('input', { type: 'password', autocomplete: neu ? 'new-password' : 'current-password', autocapitalize: 'none', autocorrect: 'off', spellcheck: 'false', maxLength: 200, required: true, name: neu ? 'neues-passwort' : 'passwort' }), auge = h('button.auge', { type: 'button', 'aria-label': t('pw_zeigen_lang'), onclick: () => zeig(e.type === 'password') }, t('pw_zeigen'));
  const zeig = ja => { e.type = ja ? 'text' : 'password'; auge.textContent = t(ja ? 'pw_verbergen' : 'pw_zeigen'); auge.setAttribute('aria-label', t(ja ? 'pw_verbergen_lang' : 'pw_zeigen_lang')); };
  return mitFehler({ e, drin: beschriftet(text, e, h('div.geheim', {}, e, auge), hilfe), zu: () => zeig(false) }); }
// Damit der Passwortspeicher weiß, zu welcher Adresse ein neues Passwort gehört. Für niemanden zu sehen
export const werIstDas = mail => h('input.falle', { type: 'email', autocomplete: 'username', name: 'mail', value: mail, readOnly: true, tabIndex: -1, 'aria-hidden': 'true' });
// Meldung unter einem Formular, wird vorgelesen
export function meldung() { const e = h('p.meldung', { role: 'status' }); e.sag = (t, gut) => { e.textContent = t || ''; e.classList.toggle('ok-gut', !!gut); }; return e; }

let hinweisUhr; export function hinweis(text) { document.querySelector('.ok-hinweis')?.remove(); const e = h('div.wurzel.hinweis', { role: 'status' }, text); (document.querySelector('dialog.ok-dialog[open]') || document.body).append(e); clearTimeout(hinweisUhr); hinweisUhr = setTimeout(() => e.remove(), 3600); }

// Ein Dialog. bau(kasten, zu) füllt ihn und darf ihn auch neu füllen
export function dialog(titel, t, bau, { schmal = true } = {}) {
  const alt = document.activeElement, d = h('dialog.wurzel.dialog' + (schmal ? '' : '.breit')), id = 'ok-t' + Math.random().toString(36).slice(2), u = h('h2', { id }, titel), kasten = h('div.kasten'); let fertig; const ende = new Promise(g => { fertig = g; }); let erg;
  const zu = r => { erg = r; d.close(); }; d.setAttribute('aria-labelledby', id); d.append(h('div.kopf', {}, u, h('button.rund', { type: 'button', 'aria-label': t('zu'), onclick: () => zu() }, zeichen('zu', 20))), kasten);
  d.addEventListener('close', () => { d.remove(); alt?.focus?.(); fertig(erg); }); let unten = false; d.addEventListener('pointerdown', e => { unten = e.target === d; }); d.addEventListener('click', e => { if (e.target === d && unten) zu(); });
  document.body.append(d); d.showModal(); bau(kasten, zu, neu => { u.textContent = neu; }); return { zu, ende }; }
export const leere = e => { e.replaceChildren(); return e; };

// Nachfrage vor etwas, das sich nicht zurücknehmen lässt
export const frage = (titel, text, ja, t) => dialog(titel, t, (k, zu) => { k.append(h('p', {}, text), h('div.reihe', {}, knopf(ja, () => zu(true), { art: 'haupt' }), knopf(t('abbrechen'), () => zu(false)))); }).ende.then(x => x === true);

// Das kleine Bild vom Aufbau eines Songs: je Spur eine Zeile, Farben wie im Studio. Zahlen kommen vom Server und werden trotzdem noch einmal begrenzt
const FARBEN = ['#FFCB47', '#8494FF', '#4FD1D9', '#7ADB7A', '#4FD1D9', '#FF6F91', '#FF6F91'];
export function aufbau(song, titel) {
  const b = (Array.isArray(song.bild) ? song.bild : []).filter(x => Array.isArray(x) && x.every(Number.isFinite)), n = Math.min(16, Math.max(4, song.spuren | 0)), bis = Math.max(4, ...b.map(x => Math.min(256, x[1] + x[2]))), H = 10;
  return svg('svg', { class: 'ok-aufbau', viewBox: `0 0 ${bis} ${n * H}`, preserveAspectRatio: 'none', ...(titel ? { role: 'img', 'aria-label': titel } : { 'aria-hidden': 'true' }) }, ...b.map(([s, a, l, art]) => svg('rect', { x: a, y: Math.min(15, s) * H + 1, width: Math.max(.2, Math.min(l, bis - a) - bis / 400), height: H - 2, rx: Math.min(.6, bis / 160), ry: 2, fill: FARBEN[art] || FARBEN[4] }))); }
export const dauer = s => Math.floor(s / 60) + ':' + String(Math.round(s % 60)).padStart(2, '0');

// Google und Apple nach deren Gestaltungsregeln. Farben und Abstände stehen in konto.css, die Zeichen dürfen nicht verändert werden
const G = [['#4285F4', 'M45.120 24.500c0-1.560-.140-3.060-.400-4.500H24v8.510h11.840c-.510 2.750-2.060 5.080-4.390 6.640v5.520h7.110c4.160-3.830 6.560-9.470 6.560-16.170z'], ['#34A853', 'M24 46c5.940 0 10.920-1.970 14.560-5.330l-7.110-5.520c-1.970 1.320-4.490 2.100-7.450 2.100-5.730 0-10.580-3.870-12.310-9.070H4.340v5.700C7.960 41.070 15.400 46 24 46z'], ['#FBBC05', 'M11.690 28.180C11.250 26.860 11 25.450 11 24s.250-2.860.690-4.180v-5.700H4.340C2.850 17.090 2 20.450 2 24c0 3.550.850 6.910 2.340 9.880l7.350-5.700z'], ['#EA4335', 'M24 10.750c3.230 0 6.130 1.110 8.410 3.290l6.310-6.310C34.910 4.180 29.930 2 24 2 15.400 2 7.960 6.930 4.340 14.120l7.350 5.700c1.730-5.200 6.580-9.070 12.310-9.070z']];
const A = 'M12.152 6.896c-.948 0-2.415-1.078-3.960-1.040-2.040.027-3.910 1.183-4.961 3.014-2.117 3.675-.546 9.103 1.519 12.090 1.013 1.454 2.208 3.090 3.792 3.039 1.520-.065 2.090-.987 3.935-.987 1.831 0 2.350.987 3.960.948 1.637-.026 2.676-1.480 3.676-2.948 1.156-1.688 1.636-3.325 1.662-3.415-.039-.013-3.182-1.221-3.220-4.857-.026-3.040 2.480-4.494 2.597-4.559-1.429-2.090-3.623-2.324-4.390-2.376-2-.156-3.675 1.090-4.610 1.090zM15.530 3.830c.843-1.012 1.400-2.427 1.245-3.830-1.207.052-2.662.805-3.532 1.818-.780.896-1.454 2.338-1.273 3.714 1.338.104 2.715-.688 3.559-1.701';
export function markenknopf(weg, text, tu) {
  const b = knopf('', tu, { art: weg }); b.replaceChildren(weg === 'google' ? svg('svg', { viewBox: '0 0 48 48', width: 20, height: 20, 'aria-hidden': 'true' }, ...G.map(([fill, d]) => svg('path', { fill, d }))) : svg('svg', { viewBox: '0 0 24 24', width: 18, height: 18, 'aria-hidden': 'true', fill: 'currentColor' }, svg('path', { d: A })), h('span', {}, text)); return b; }
