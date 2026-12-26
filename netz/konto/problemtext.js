// Was von einer Meldung öffentlich wird. Browser und Server benutzen dieselbe Datei, darum zeigt die Oberfläche vorher genau das, was später im Issue steht.
// Dieselben Regeln stehen für Windows in quelltext/Melden.cs (Klasse Problemtext), geprüft mit denselben Texten
export const LAENGE = 2000;
const L = 'A-Za-z0-9ÄÖÜäöüß', ENDEN = 'de|com|net|org|io|gg|tv|me|info|eu|at|ch|co|app|xyz|link|ly|dev|shop|online|site|club|fr|nl|uk|us|ru';
const REGELN = [
  // Benutzername in Pfaden. Mit Leerzeichen im Namen, darum bis zum nächsten Trennzeichen
  ['pfad', new RegExp('([A-Za-z]:[\\\\/]{1,2}(?:Users|Benutzer|Dokumente und Einstellungen)[\\\\/]{1,2})[^\\\\/\\n"<>|:]{1,60}', 'gi'), '$1…'], ['pfad', /(\/(?:home|Users)\/)[^\/ \n]{1,60}/g, '$1…'],
  ['verweis', /(?:https?|ftp|file|javascript|data|mailto):[^ \n]{1,2000}/gi, '[Link entfernt]'],
  ['adresse', new RegExp('[^@ \\n<>()\\[\\],;:"]{1,64}(?:@| @ | {0,2}(?:\\(at\\)|\\[at\\]|\\{at\\}) {0,2})[^@ \\n<>()\\[\\],;:"]{2,100}', 'gi'), '[Adresse entfernt]'], ['adresse', new RegExp(`[${L}._%+-]{1,64} (?:at|ät) [${L}-]{1,63}(?:\\.[${L}-]{1,63}){0,3}\\.(?:${ENDEN})(?![${L}])`, 'gi'), '[Adresse entfernt]'], ['adresse', /@[^@ \n]{1,60}/g, '[Name entfernt]'],
  ['verweis', new RegExp(`(?:[${L}-]{1,63}\\.){1,5}(?:${ENDEN})(?![${L}])(?:[/?#][^ \\n]{0,2000})?`, 'gi'), '[Link entfernt]'], ['verweis', /www\.[^ \n]{1,2000}/gi, '[Link entfernt]'],
  ['nummer', /[A-Z]{2}[0-9]{2}(?: ?[0-9]{4}){3,7}(?: ?[0-9]{1,4})?/g, '[Nummer entfernt]'], ['nummer', /(?:\+|0)[0-9](?:[ \/()-]{0,3}[0-9]){7,14}/g, '[Nummer entfernt]'], ['nummer', /[0-9]{9,}/g, '[Nummer entfernt]']];

// -> { text, entfernt: ['adresse', …] }
export function sauber(t) {
  t = String(t ?? '').normalize('NFC').replace(/\r\n?|[\u2028\u2029\u0085]/g, '\n').replace(/[\t\u00a0\u1680\u2000-\u200a\u202f\u205f\u3000]/g, ' ')
    // Unsichtbares: Steuerzeichen, Schreibrichtung, Zeichen ohne Breite, verstecktes „Tag“-Alphabet, halbe Zeichen
    .replace(/[\u0000-\u0009\u000b-\u001f\u007f-\u009f\u00ad\u034f\u061c\u115f\u1160\u17b4\u17b5\u180b-\u180f\u200b-\u200f\u202a-\u202e\u2060-\u206f\u3164\ufe00-\ufe0f\ufeff\uffa0\ufff0-\uffff]/g, '').replace(/\udb40[\udc00-\udfff]/g, '').replace(/[\ud800-\udbff](?![\udc00-\udfff])/g, '').replace(/([^\ud800-\udbff]|^)[\udc00-\udfff]/g, '$1');
  t = t.replace(/ +\n/g, '\n').replace(/\n{3,}/g, '\n\n').replace(/^[ \n]+|[ \n]+$/g, ''); if (t.length > LAENGE) t = t.slice(0, LAENGE).replace(/[\ud800-\udbff]$/, '');
  const entfernt = []; for (const [was, re, neu] of REGELN) t = t.replace(re, (...m) => { if (!entfernt.includes(was)) entfernt.push(was); return neu.replace('$1', m[1] ?? ''); });
  return { text: t.replace(/@/g, 'at'), entfernt }; }
export const genug = t => (t.match(/\p{L}/gu) || []).length >= 3;

// ---------- Angaben zum Gerät: nur Bekanntes in fester Form, alles andere fällt weg ----------
export const SEITEN = { start: 'Start', lernen: 'Lernen', lieder: 'Lieder', studio: 'Studio', looper: 'Looper', instrumente: 'Instrumente', uebungen: 'Übungen', zimmer: 'Onnos Zimmer', laden: 'Laden', singen: 'Singen', board: 'Studio-Board', konto: 'Konto', einstellungen: 'Einstellungen', erwachsene: 'Für Erwachsene', webseite: 'Webseite', sonst: 'Sonstiges' };
export function angaben(a = {}) {
  const s = (v, re, sonst = '') => typeof v === 'string' && re.test(v) ? v : sonst;
  return { wo: a.wo === 'windows' ? 'windows' : 'web', seite: Object.hasOwn(SEITEN, a.seite) ? a.seite : 'sonst', fassung: s(a.fassung, /^[0-9]{1,3}(\.[0-9]{1,4}){0,3}$/), system: s(a.system, /^[A-Za-z][A-Za-z.]{0,14}( [A-Za-z0-9.]{1,14}){0,3}(, [A-Za-z][A-Za-z0-9. ]{0,24})?$/), groesse: s(a.groesse, /^[0-9]{2,5} × [0-9]{2,5}$/), sprache: a.sprache === 'en' ? 'en' : 'de' }; }
// „Chrome 141, Windows“. Mehr als Name, Hauptnummer und System wird nie gelesen
export function geraet(ua) {
  const b = [['Edge', /Edg(?:A|iOS)?\/(\d+)/], ['Opera', /OPR\/(\d+)/], ['Samsung Internet', /SamsungBrowser\/(\d+)/], ['Firefox', /(?:Firefox|FxiOS)\/(\d+)/], ['Chrome', /(?:Chrome|CriOS)\/(\d+)/], ['Safari', /Version\/(\d+)[^ ]* .*Safari/]].map(([n, r]) => [n, r.exec(ua)?.[1]]).find(x => x[1]);
  const o = /iPhone|iPad/.test(ua) ? 'iOS' : /Android/.test(ua) ? 'Android' : /Windows/.test(ua) ? 'Windows' : /CrOS/.test(ua) ? 'ChromeOS' : /Mac/.test(ua) ? 'macOS' : /Linux/.test(ua) ? 'Linux' : ''; return (b ? b.join(' ') : 'Browser') + (o ? ', ' + o : ''); }

// ---------- Nur für den Server ----------
export function titel(text, seite) {
  const z = text.replace(/\[(?:Link|Adresse|Name|Nummer) entfernt\]/g, ' … ').split('\n')[0].replace(/[^\p{L}\p{N} .,:;?!'"„“‚‘’()\/%&…–-]/gu, ' ').replace(/ {2,}/g, ' ').trim(); let k = /^.{12,}?[.!?](?= |$)/u.exec(z)?.[0] || z; if (k.length > 70) k = k.slice(0, 70).replace(/ [^ ]*$/, '') + ' …';
  return SEITEN[seite] + ': ' + (genug(k) ? k : 'Meldung'); }
const FUELL = new Set('aber auch auf aus bei beim bin bis das dass dem den der des die dies doch ein eine einem einen einer eines es für hab habe hat ich ihr immer ist kann man mein meine mir mit nach nicht noch nur oder schon sehr sich sie sind und uns vom von war was wenn wie wird wir zum zur the and for with that this when not but you are was have has can its it is'.split(' '));
export const worte = text => [...new Set(text.toLowerCase().replace(/\[[a-z]+ entfernt\]/g, ' ').match(/[\p{L}\p{N}]{2,}/gu) || [])].filter(w => !FUELL.has(w)).slice(0, 300);
// Der Text steht in einem Kasten aus mehr Strichen, als er selbst hat: Darin gelten kein Markdown, kein HTML, keine Bilder, keine Erwähnungen und keine Verweise auf andere Issues
export function kasten(text) { const n = Math.max(3, ...(text.match(/`+/g) || []).map(x => x.length + 1)), f = '`'.repeat(n); return f + 'text\n' + text.split('\n').map(umbruch).join('\n') + '\n' + f; }
const umbruch = z => { const l = []; let r = ''; for (const w of z.split(' ')) { if (r && r.length + w.length > 100) { l.push(r); r = w; } else r += (r ? ' ' : '') + w; } l.push(r); return l.join('\n'); };
export function tafel(a, bild) { const z = [['Wo', SEITEN[a.seite]], ['Fassung', [a.fassung, a.wo === 'web' ? 'Browser' : 'Windows-Programm'].filter(Boolean).join(', ')], ['Gerät', [a.system, a.groesse].filter(Boolean).join(', ')], ['Sprache', a.sprache], ['Bild', bild]].filter(x => x[1]); return '| | |\n|---|---|\n' + z.map(x => `| ${x[0]} | ${x[1]} |`).join('\n'); }
