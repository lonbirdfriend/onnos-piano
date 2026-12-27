// Prüft ein neues Passwort, bevor es irgendwohin geht. Hier und überall sonst gilt: Ein Passwort liegt nur im Eingabefeld und im Speicher der offenen Seite, nie in localStorage, IndexedDB, Adressen oder Meldungen
export const MINDESTENS = 8; const HOECHSTENS = 72; // Bytes, mehr sieht sich das Verfahren beim Anbieter (bcrypt) nicht an
const REIHEN = ['abcdefghijklmnopqrstuvwxyz', '01234567890123456789', 'qwertzuiopü', 'qwertyuiop', 'asdfghjklöä', 'yxcvbnm', 'zxcvbnm', '1q2w3e4r5t6z7u8i9o0p', '1q2w3e4r5t6y7u8i9o0p', '1qaz2wsx3edc4rfv5tgb', '1qay2wsx3edc4rfv5tgb'];
// Was in jeder Liste geratener Passwörter vorn steht, dazu, was bei einem Klavierprogramm naheliegt
const WORTE = new Set('passwort password passwd kennwort geheim geheimnis secret hallo hello schatz liebe ichliebedich iloveyou love sommer summer winter herbst frühling spring admin administrator test testtest gast guest user login welcome willkommen letmein master dragon monkey sunshine princess prinzessin football fussball fußball baseball superman batman pokemon minecraft starwars computer internet samsung iphone google apple facebook deutschland berlin hamburg qwertz qwerty asdf asdfasdf abc abcabc abcd onno onnos onnosklavier onnospiano klavier piano kluntje kluntjes ostfriesland moin moinmoin musik music keyboard tastatur schule school mama papa baby hund katze'.split(' '));
const ersetzt = { 0: 'o', 1: 'i', 3: 'e', 4: 'a', 5: 's', 7: 't', '@': 'a', $: 's', '!': 'i' };

// -> null oder das Fehlerwort
export function pruefePasswort(passwort, mail = '') {
  const p = String(passwort ?? ''), z = [...p]; if (z.length < MINDESTENS) return 'passwort_kurz'; if (new TextEncoder().encode(p).length > HOECHSTENS) return 'passwort_lang';
  const k = p.toLowerCase(), rand = /^[\d\s\p{P}\p{S}]+|[\d\s\p{P}\p{S}]+$/gu, kern = k.replace(rand, ''), tausch = [...kern].map(x => ersetzt[x] || x).join(''), rueck = [...k].reverse().join(''), schwach = 'passwort_schwach';
  if (new Set([...k]).size < 4) return schwach; if (REIHEN.some(r => r.includes(k) || r.includes(rueck))) return schwach;
  for (let n = 1; n <= k.length / 2; n++) if (k.length % n === 0 && k.slice(0, n).repeat(k.length / n) === k && n < 6) return schwach; // abcabcabc
  if (z.length < 14 && [kern, tausch].some(w => WORTE.has(w) || REIHEN.some(r => w.length > 3 && r.includes(w)))) return schwach; // Hallo123!
  const [vorn, hinten = ''] = mail.toLowerCase().split('@'); if (k === mail.toLowerCase() || [vorn, hinten.split('.')[0]].some(w => w.length > 3 && k.includes(w) && z.length - w.length < 5)) return schwach;
  return null; }
