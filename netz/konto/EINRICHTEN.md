# Konto, Studio-Board und „Problem melden“ einrichten

Ohne diese Schritte läuft die Seite trotzdem, nur ohne Anmeldung, Board und Meldungen. Du brauchst etwa zwei Stunden, mit Apple mehr, weil man dort auf Freigaben wartet.

**[ungeprüft]** heißt: aus der Anleitung des Anbieters oder aus Erfahrung, hier nicht ausprobiert. Knöpfe können anders heißen.

`DEINE-DOMAIN.de` steht überall für deine Adresse, `PROJEKT` für den Namen, den Supabase deinem Projekt gibt.

**Passwörter und Schlüssel:** in deinen Passwortspeicher, nie in eine Datei im Repo, nie in einen Chat.

## 1. Supabase (Datenbank und Anmeldung)

1. Auf supabase.com ein Konto anlegen und ein neues Projekt erstellen.
2. **Region: Frankfurt (eu-central-1).** Das lässt sich später nicht ändern.
3. Das Datenbank-Passwort erzeugen lassen und im Passwortspeicher ablegen.
4. Links **SQL Editor** öffnen. Jede Datei aus `netz/supabase/migrationen` der Reihe nach hineinkopieren und mit **Run** ausführen:
   `0001_grundlage`, `0002_spielstand`, `0003_board`, `0004_woerter`, `0005_beispiele`, `0006_probleme`, `0007_ausblenden`. Jede genau einmal. Ist die Datenbank schon eingerichtet, fehlt nur die letzte. Bis sie da ist, merkt sich „Künstler ausblenden“ nur das Gerät, und wer den Künstler statt des Songs meldet, landet unter „Etwas anderes“. Kommt eine Warnung zu „destructive“ oder „RLS“, ist das in Ordnung. **[ungeprüft auf Supabase selbst, geprüft mit PostgreSQL 15]**
5. Unter **Project Settings > Data API** nachsehen: Bei „Exposed schemas“ darf **`klavier` nicht** stehen, `public` muss stehen bleiben.
6. Unter **Project Settings > API Keys** den **Publishable key** kopieren (fängt mit `sb_publishable_` an). Der darf öffentlich sein. Den geheimen Schlüssel (`sb_secret_…`) brauchst du nirgends.
7. Auftragsverarbeitungsvertrag (DPA) von Supabase abschließen, zu finden bei den Rechtsdokumenten im Dashboard. **[ungeprüft]**

Gut zu wissen: Kostenlose Projekte schlafen ein, wenn eine Woche lang niemand kommt. Dann im Dashboard wieder wecken.

## 2. Wohin nach dem Anmelden

**Authentication > URL Configuration**

- Site URL: `https://DEINE-DOMAIN.de`
- Redirect URLs, jede einzeln:
  - `https://DEINE-DOMAIN.de/konto/zurueck**`
  - `http://127.0.0.1:*/**` (für das Windows-Programm, zeigt immer nur auf den eigenen Rechner)
  - `onnosklavier://konto/zurueck**` (für die Apps)

Klappt später das Anmelden nicht und du landest auf der Startseite, stimmt fast immer etwas in dieser Liste nicht. **[Das Muster mit `*` ist nach der Anleitung geschrieben, beim ersten Anmelden aus dem Windows-Programm prüfen]**

## 3. Anmelden per Mail

Der eingebaute Mailversand geht nur an dich selbst und nur zweimal in der Stunde. Du brauchst einen Maildienst (SMTP), zum Beispiel den deines Domain-Anbieters.

1. **Authentication > Emails > SMTP Settings**: Daten deines Maildienstes eintragen, Absender etwa `onno@DEINE-DOMAIN.de`.
2. Beim Domain-Anbieter SPF, DKIM und DMARC setzen, wie es der Maildienst beschreibt. Sonst landen die Mails im Spam.
3. **Authentication > Emails > Templates**, Vorlagen „Magic Link“ **und** „Confirm signup“ (wer neu ist, bekommt die zweite). Beide brauchen Link und Code:

   Betreff: `Anmelden bei Onnos Klavier`
   ```html
   <p>Moin! Hier geht es weiter:</p>
   <p><a href="{{ .ConfirmationURL }}">Anmelden</a></p>
   <p>Oder tippe diesen Code ein: <strong>{{ .Token }}</strong></p>
   <p>Du wolltest dich gar nicht anmelden? Dann lösch diese Mail einfach.</p>
   ```

## 4. Google

1. console.cloud.google.com, neues Projekt, dann **Google Auth Platform**.
2. **Branding**: Name „Onnos Klavier“, deine Mailadresse, Links zu Startseite und Datenschutz.
3. **Audience**: External, danach **Publish app**. Sonst können sich nur eingetragene Tester anmelden.
4. **Data Access**: nur `openid`, `email`, `profile`.
5. **Clients > Create client > Web application**
   - Authorized JavaScript origins: `https://DEINE-DOMAIN.de`
   - Authorized redirect URIs: `https://PROJEKT.supabase.co/auth/v1/callback`
6. Client-ID und Geheimnis in Supabase unter **Authentication > Sign In / Providers > Google** eintragen und einschalten.

**iPhone und iPad:** Google allein nimmt Apple nicht an (Regel 4.8, es muss eine gleichwertige Anmeldung daneben stehen). Die iOS-App zeigt Google darum erst, wenn in `KONTO_WEGE` auch `apple` steht. Ist nur Google eingerichtet, gibt es dort kein Konto, alles andere geht. Android zeigt Google auch allein.

Im Google-Fenster steht zunächst `PROJEKT.supabase.co` statt deines Namens. Das ändert sich nach der Prüfung des Brandings (dauert einige Tage) oder mit einer eigenen Domain bei Supabase (kostet).

## 5. Apple

Kostet 99 US-Dollar im Jahr (Apple Developer Program). Für die iOS-App brauchst du es später sowieso, vorher kannst du Apple weglassen: `KONTO_WEGE` auf `google,mail` setzen. In der iOS-App bleibt dann nur die Anmeldung per Mail (siehe oben).

1. developer.apple.com > **Certificates, Identifiers & Profiles**
2. **Identifiers**: eine **App ID** anlegen, „Sign in with Apple“ ankreuzen.
3. Eine **Services ID** anlegen, „Sign in with Apple“ konfigurieren: Domain `PROJEKT.supabase.co`, Return URL `https://PROJEKT.supabase.co/auth/v1/callback`.
4. **Keys**: Schlüssel mit „Sign in with Apple“ anlegen. Die `.p8`-Datei gibt es **nur einmal**, sofort in den Passwortspeicher.
5. In Supabase unter **Providers > Apple** eintragen. Das „Secret“ erzeugt ein Werkzeug auf der Hilfeseite von Supabase zu Apple (nicht mit Safari).
6. **Alle sechs Monate läuft dieses Secret ab.** Jetzt einen Termin im Kalender setzen, sonst geht das Anmelden über Apple eines Tages nicht mehr.
7. Unter **Services > Sign in with Apple for Email Communication** deinen Mail-Absender eintragen. Viele verbergen bei Apple ihre Adresse, sonst kommen Mails dort nicht an.

## 6. „Problem melden“ (GitHub)

Aus jeder Meldung wird ein Issue im Repo. Dafür bekommt der Server einen Schlüssel, der **nur Issues in diesem einen Repo** anlegen kann.

1. Das Repo muss es schon geben, und unter **Settings > General > Features** muss **Issues** an sein.
2. Auf GitHub: Profilbild > **Settings > Developer settings > Personal access tokens > Fine-grained tokens > Generate new token**
   - Token name: `Onnos Klavier Meldungen`
   - Expiration: ein Jahr, Termin in den Kalender
   - Resource owner: dem das Repo gehört
   - Repository access: **Only select repositories**, nur dieses Repo
   - Permissions > Repository permissions > **Issues: Read and write**. Sonst nichts.
   - **Generate token** und gleich in den Passwortspeicher (`github_pat_…`)
3. In Supabase im **SQL Editor** ausführen:
   ```sql
   select klavier.melde_schluessel_neu();
   ```
   Heraus kommt ein Wort, das mit `melde_` anfängt. Es wird **nur einmal gezeigt**. Damit weist sich dein Server bei der Datenbank aus. Noch einmal ausführen macht das alte ungültig.

Die Issues erscheinen unter deinem GitHub-Namen, denn das Token gehört dir. Wer das nicht möchte, legt ein eigenes GitHub-Konto dafür an.

Bilder stehen nicht im Issue, weil das Repo öffentlich ist. Dort steht ein Verweis, der nur mit deinem Admin-Konto (Schritt 8) aufgeht. Nach 30 Tagen sind sie gelöscht, spätestens beim nächsten Aufruf danach. Wer es auf den Tag genau will, führt `netz/supabase/wahlweise/aufraeumen.sql` aus. **[ungeprüft]**

## 7. Vercel

Projekt > **Settings > Environment Variables**, für Production:

| Name | Wert | geheim? |
|---|---|---|
| `KONTO_ADRESSE` | `https://PROJEKT.supabase.co` | nein |
| `KONTO_SCHLUESSEL` | `sb_publishable_…` | nein |
| `KONTO_WEGE` | `google,apple,mail`, nur was eingerichtet ist | nein |
| `SEITE` | `https://DEINE-DOMAIN.de` | nein |
| `GITHUB_MELDUNGEN_REPO` | `dein-name/repo-name` | nein |
| `GITHUB_MELDUNGEN_TOKEN` | `github_pat_…` | **ja**, als „Sensitive“ |
| `MELDE_SCHLUESSEL` | `melde_…` | **ja**, als „Sensitive“ |

Danach neu bereitstellen. Im Bauprotokoll steht eine Zeile „Konto: …“. Steht versehentlich der geheime Supabase-Schlüssel in `KONTO_SCHLUESSEL`, bricht der Bau mit einer Erklärung ab.

Für Preview die Variablen weglassen oder ein zweites Supabase-Projekt nehmen, sonst schreiben Testfassungen in die echte Datenbank.

Alles Übrige steht schon im Projekt und braucht nichts von dir:

- `vercel.json` sagt Vercel, was gebaut wird (`bash netz/vercel.sh`), welche Adressen es gibt und welche Sicherheitsregeln gelten. Die Content-Security-Policy darin ist wichtig: Der Ausweis liegt im Browser, und sie verhindert, dass fremder Code ihn liest. Die Seite darf deshalb keine eingebetteten Skripte haben. Wer Supabase mit eigener Domain benutzt, trägt sie dort bei `connect-src` ein.
- Die drei Funktionen liegen in `api/` und laufen in Frankfurt (`fra1`). **[auf Vercel ungeprüft: Zeigt das Dashboard bei den Funktionen eine andere Region, dort „fra1“ wählen]**
- „Root Directory“ in den Projekteinstellungen bleibt leer.

## 7b. Das Windows-Programm

Damit auch das Programm Konto, Board und „Problem melden“ zeigt, in `inhalt/daten/online.txt` dieselben drei Angaben eintragen: Adresse der Seite, Adresse von Supabase, Publishable key. Wie, steht in der Datei. Leer heißt: Das Programm bleibt ganz ohne Netz.

## 8. Dich zum Admin machen

1. Auf deiner Seite einmal anmelden.
2. Im SQL Editor:
   ```sql
   insert into klavier.admin select id from auth.users where email = 'DEINE-MAILADRESSE';
   ```
3. Seite neu laden. Unter „Dein Konto“ stehen jetzt „Moderation“ und, wenn welche da sind, „Bilder zu Problemen“.

Schau in der ersten Zeit täglich hinein. Drei Meldungen verschiedener Konten blenden einen Song von allein aus, den Rest entscheidest du.

## 9. Wahlweise: Namen von Google und Apple gar nicht erst speichern

Google schickt Name und Profilbild mit. Die Seite zeigt beides nie, Supabase speichert es aber. `netz/supabase/wahlweise/namen_verwerfen.sql` im SQL Editor ausführen, dann wird es verworfen. Danach sofort mit Google anmelden: Geht es nicht, steht oben in der Datei, wie man es zurücknimmt. **[ungeprüft auf Supabase]**

## 10. Einmal alles durchprobieren

- [ ] Anmelden mit Google, Apple und Mail (Link **und** Code), am Handy und am Rechner
- [ ] Anmelden aus dem Windows-Programm
- [ ] Am Handy etwas üben, am Rechner nachsehen
- [ ] Song zeigen, von einem zweiten Konto Stern geben, melden
- [ ] Problem mit Bild melden, Issue ansehen, Verweis zum Bild öffnen
- [ ] Zweites Konto löschen, danach in Supabase unter Authentication nachsehen, dass es weg ist. **[Dass ein Konto sich selbst löschen darf, ist verbreitet, von Supabase aber nicht ausdrücklich zugesagt. Diesen Punkt nicht überspringen]**

## Vor dem Start von jemandem mit Fachwissen klären

Das sind offene Fragen, keine Antworten:

- **Alter:** Ab wann darf ein Kind selbst ein Konto anlegen (Art. 8 DSGVO, in Deutschland 16, anderswo anders)? Reicht der Satz „Frag bitte erst deine Eltern“, oder braucht es eine echte Zustimmung?
- **Datenschutztext:** Supabase, Vercel, GitHub, Google, Apple und der Maildienst müssen hinein, auch die Übermittlung in die USA. Ebenso, dass Meldetexte öffentlich auf GitHub stehen und dort nur über dich gelöscht werden können.
- **Verträge zur Auftragsverarbeitung** mit Supabase, Vercel und dem Maildienst.
- **Vercel Hobby** ist nur für nicht gewerbliche Seiten. Zählt ein Spendenknopf dazu? **[In den Bedingungen nachlesen]**
- **Board:** Pflichten eines Anbieters fremder Inhalte (Digital Services Act: Meldeweg, Begründung beim Sperren, Kontaktadresse), Regeln für das Board, Impressum.
- **Rechte an geteilten Songs:** Unter welcher Lizenz stehen sie, wenn andere eine Kopie weiterbauen? Was, wenn jemand eine bekannte Melodie nachbaut?
- **Zeichen von Google und Apple:** In `ui.js` stecken nachgezeichnete Zeichen. Beide Zeichen vor dem Start durch die offiziellen Dateien ersetzen und die Knöpfe gegen die aktuellen Vorgaben prüfen.
