// Die schmale Stelle zum Anbieter. Alles andere hier kennt nur diese Aufrufe, darum lässt er sich austauschen: neue Datei mit derselben Klasse schreiben, unten eintragen.
//
//   verweis(weg, zurueck, probe)      Adresse, zu der der Browser für „google“ oder „apple“ geht
//   mailSenden(mail, zurueck, probe)  schickt Link und Code
//   mailPruefen(mail, code)           -> Ausweis
//   mitPasswort(mail, passwort)       -> Ausweis
//   vergessen(mail, zurueck, probe)   schickt Link und Code für ein neues Passwort. Sagt nie, ob es die Adresse gibt
//   vergessenPruefen(mail, code)      -> Ausweis
//   passwort(ausweis, neu, bisher)    setzt das Passwort. Alle anderen Geräte sind danach abgemeldet
//   einloesen(code, beweis)           -> Ausweis (PKCE)
//   erneuern(ausweis)                 -> Ausweis
//   abmelden(ausweis)
//   ruf(name, angaben, ausweis)       Funktion in der Datenbank, siehe supabase/migrationen
//
// Ausweis: { zugang, erneuerung, bis (Sekunden seit 1970), konto, mail }
// Fehler: KontoFehler mit wort (Schlüssel aus texte.js). „netz“ heißt: nicht erreichbar, später noch einmal
import { Supabase } from './supabase.js';

export class KontoFehler extends Error { constructor(wort, mehr) { super(wort); this.name = 'KontoFehler'; this.wort = wort; this.mehr = mehr; } }
export const waehleAnbieter = (einstellungen, holer) => new Supabase(einstellungen, holer);

// Ohne Einstellungen läuft alles weiter, nur eben ohne Konto
export async function liesEinstellungen(adresse = new URL('einstellungen.json', import.meta.url)) {
  try { const r = await fetch(adresse, { cache: 'no-cache' }); if (!r.ok) return null; const e = await r.json(); return e && e.adresse && e.schluessel ? e : null; } catch { return null; }
}
