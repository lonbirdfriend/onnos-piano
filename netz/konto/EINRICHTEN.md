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
   `0001_grundlage`, `0002_spielstand`, `0003_board`, `0004_woerter`, `0005_beispiele`, `0006_probleme`, `0007_ausblenden`, `0008_song_link`, `0009_grenzen`. Jede genau einmal, immer die ganze Datei auf einmal. `0007`, `0008` und `0009` laufen ganz oder gar nicht und brechen beim zweiten Mal ab, ohne etwas zu ändern. Ist die Datenbank schon eingerichtet, fehlen nur die letzten. Füllt jemand die Links mit Müll, hilft `netz/supabase/wahlweise/links_aufraeumen.sql`. Ohne `0008` sagt „Song teilen“ im Studio, dass Links hier noch nicht gehen, alles andere läuft. Ohne `0007` merkt sich „Künstler ausblenden“ nur das Gerät, und wer den Künstler statt des Songs meldet, landet unter „Etwas anderes“. `0009` begrenzt, wie viel Platz ein Konto belegen kann, und räumt jede Nacht auf. Der Datenschutztext verlässt sich darauf. Steht in der Ausgabe „pg_cron gibt es hier nicht“, unter **Database > Extensions** „pg_cron“ einschalten und `select cron.schedule('klavier-nachts', '7 0 * * *', 'select klavier.nachts()');` ausführen. Kommt eine Warnung zu „destructive“ oder „RLS“, ist das in Ordnung. **[ungeprüft auf Supabase selbst, geprüft mit PostgreSQL 15]**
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

## 3. E-Mail: Konto mit Passwort, Code per Mail

Zwei Wege hängen an der Post, beide einzeln einschaltbar in `KONTO_WEGE`:

- `passwort`: Konto anlegen mit E-Mail und Passwort, „Passwort vergessen“, Passwort ändern
- `mail`: anmelden nur mit Code, ohne Passwort

**Erst den Versand einrichten und ausprobieren, dann `passwort` in `KONTO_WEGE` eintragen.** Vorher ist davon auf der Seite nichts zu sehen. Der eingebaute Versand von Supabase schickt nur an Mitglieder deines Supabase-Teams, und nur zwei Mails in der Stunde. Alle anderen warteten vergeblich.

### 3.1 Versand

Einen der beiden Wege nehmen. Eingetragen wird er in Supabase unter **Authentication > Emails > SMTP Settings**, „Enable custom SMTP“ an. Das Passwort tippst du nur dort ein, es gehört in keine Datei und in keinen Chat.

**a) Sofort, ohne eigene Domain: über ein Gmail-Konto**

Reicht zum Ausprobieren und für eine Handvoll Leute. Empfänger sehen deine Gmail-Adresse als Absender, also lieber ein eigenes Konto dafür anlegen. Für eine private Gmail-Adresse schließt Google keinen Vertrag zur Auftragsverarbeitung ab, darum vor dem richtigen Start auf b) wechseln.

1. Im Google-Konto unter **Sicherheit** die **Bestätigung in zwei Schritten** einschalten. Ohne sie gibt es keine App-Passwörter.
2. https://myaccount.google.com/apppasswords öffnen, Name `Onnos Klavier`, **Erstellen**. Die 16 Buchstaben gleich in Supabase eintragen, sie werden nur einmal gezeigt.
3. In Supabase:

   | Feld | Wert |
   |---|---|
   | Sender email | die Gmail-Adresse, genau die, zu der das App-Passwort gehört |
   | Sender name | `Onnos Klavier` |
   | Host | `smtp.gmail.com` |
   | Port | `465` |
   | Username | noch einmal die ganze Gmail-Adresse |
   | Password | das App-Passwort, ohne Leerzeichen |

Gmail lässt höchstens 500 Mails am Tag hinaus. Änderst du dein Google-Passwort, verfällt das App-Passwort, dann ein neues erzeugen. Bei Firmen- und Schulkonten und mit dem „Erweiterten Sicherheitsprogramm“ gibt es keine App-Passwörter. (Quellen: support.google.com/accounts/answer/185833 und support.google.com/mail/answer/22839, gelesen am 27.12.2026)

**b) Später, mit eigener Domain: über einen Versanddienst**

| | Kostenlos | Gut | Weniger gut |
|---|---|---|---|
| **Resend** (Empfehlung) | 3.000 Mails im Monat, höchstens 100 am Tag | zählt von sich aus keine Klicks, Links bleiben unverändert | Firma in den USA, auch die Versandprotokolle liegen dort |
| **Brevo** | 300 Mails am Tag | Firma in Frankreich, Server nach eigener Angabe in der EU | setzt im kostenlosen Tarif seinen Hinweis unter die Mails, misst Öffnen und Klicks und schreibt dafür Links um. Abschalten lässt sich das nach Auskunft des Anbieters nur in großen Tarifen |

(resend.com/pricing, resend.com/docs, help.brevo.com, community.brevo.com, gelesen am 27.12.2026. Preise und Grenzen ändern sich, vor dem Anmelden noch einmal nachsehen)

So geht es mit Resend:

1. Konto auf resend.com anlegen, **Domains > Add Domain**, am besten eine Unterdomain wie `post.DEINE-DOMAIN.de`, Region **Ireland (eu-west-1)**.
2. Die angezeigten DNS-Einträge (SPF und DKIM) beim Domain-Anbieter eintragen, dazu DMARC: TXT-Eintrag `_dmarc.DEINE-DOMAIN.de` mit `v=DMARC1; p=none;`. Warten, bis Resend „Verified“ zeigt.
3. „Open Tracking“ und „Click Tracking“ aus lassen. Sonst schreibt der Dienst die Links um, und die Mail lädt ein Zählbild nach.
4. **API Keys > Create API Key**, Berechtigung **Sending access**, nur diese Domain.
5. In Supabase: Host `smtp.resend.com`, Port `465`, Username `resend`, Password der API-Key, Sender email `onno@` mit der Unterdomain dahinter, Sender name `Onnos Klavier`.

Bei Brevo stehen Host, Port und Zugang unter **SMTP & API > SMTP**. Genommen wird der SMTP-Schlüssel, nicht der API-Schlüssel.

**Datenschutz:** Der Versanddienst bekommt jede Adresse und jeden Code zu sehen, er ist dein Auftragsverarbeiter. Bei Resend gehört der Vertrag (DPA) zu den Nutzungsbedingungen, die unterschriebene Fassung liegt im Dashboard, für die USA gelten Standardvertragsklauseln und der Datenschutzrahmen. Bei Brevo ist er ein Anhang der Bedingungen. Vertrag abspeichern und den Dienst in `webseite/werte.json` bei `konto_anbieter` mit Namen und Anschrift dazuschreiben, dann steht er im Datenschutztext.

### 3.2 Einstellungen in Supabase

1. **Authentication > Sign In / Providers > Email**:
   - „Enable Email provider“ an
   - **„Confirm email“ an. Nie ausschalten.** Sonst legt jemand ein Konto auf eine fremde Adresse an, wartet, bis die richtige Person sich mit Google anmeldet, und sitzt im selben Konto. Steht `passwort` in `KONTO_WEGE`, sieht der Bau nach und bricht ab, wenn es aus ist.
   - „Secure email change“ an
   - Minimum password length: `8`. Bei „Password requirements“ nichts verlangen, die Seite prüft selbst auf leicht zu erratende.
   - **„Require current password“ aus.** Supabase legt jedes neue Konto zuerst mit einem Zufallspasswort an. Ist der Schalter an, will es genau das sehen, wenn jemand sein eigenes setzt, und kein neues Konto bekommt sein Passwort. Die Seite fragt beim Ändern selbst nach dem bisherigen.
   - **„Secure password change“ an.** Wer länger als 24 Stunden angemeldet ist, kann das Passwort dann nicht ohne neue Anmeldung ändern. Die Seite meldet dafür immer frisch an.
   - Email OTP Expiration: `1800` (halbe Stunde), Email OTP Length: `6`. Kürzer wird knapp, wenn eine Mail trödelt. Die Zeit steht auch in den Vorlagen.

   (Nachgelesen im Quelltext von Supabase Auth 2.200.0 am 27.12.2026, am echten Server noch nicht durchgespielt.)
2. „Allow manual linking“ aus lassen (steht bei **Sign In / Providers** weiter oben).
3. **Authentication > Rate Limits**: Mit eigenem SMTP sind es zuerst 30 Mails in der Stunde. Für einen Tag mit Werbung höher stellen, bei Gmail und Resend nicht über das, was der Dienst am Tag hergibt.
4. Nach dem Speichern der SMTP-Daten sind die Vorlagen bearbeitbar. Neue kostenlose Projekte (ab 3. Juni 2026) lassen sie vorher nicht ändern.
5. Der Anmeldeserver braucht mindestens Fassung **2.198.0**. Erst seitdem wird ein Passwort gelöscht, das jemand Fremdes vor der Bestätigung gesetzt hat. Der Bau prüft das und „Confirm email“, sobald `passwort` in `KONTO_WEGE` steht. „Require current password“ und die Vorlagen kann er nicht sehen, die musst du selbst prüfen.

### 3.3 Vorlagen

**Authentication > Emails > Templates**. Die Texte liegen fertig in `netz/supabase/mails`, deutsch und englisch in einer Mail. Datei öffnen, alles kopieren, im Quelltext-Feld der Vorlage alles ersetzen, Betreff eintragen, speichern.

| Vorlage in Supabase | Datei | Betreff |
|---|---|---|
| Confirm sign up | `bestaetigung.html` | `Onnos Klavier: {{ .Token }} ist dein Code / is your code` |
| Magic link or OTP | `anmeldecode.html` | `Onnos Klavier: {{ .Token }} ist dein Code / is your code` |
| Reset password | `passwort-neu.html` | `Onnos Klavier: Neues Passwort / New password` |
| Change email address | `adresse-aendern.html` | `Onnos Klavier: Neue Adresse bestätigen / Confirm new address` |

Alle vier ersetzen: Ohne `{{ .Token }}` in der Vorlage kommt kein Code an, und in den Apps geht es nur damit. **In „Confirm sign up“ steht mit Absicht kein Link, bitte keinen einbauen:** Sonst könnte jemand mit einer fremden Adresse ein Konto vorbereiten, und ein Klick der richtigen Person gäbe es frei. „Adresse ändern“ hat auf der Seite noch keinen Knopf, die Vorlage ist nur für den Fall, dass du es im Dashboard machst.

Der Code ist der sichere Weg. Der Link geht nur in dem Browser, in dem jemand angefangen hat, und manche Mailprogramme öffnen Links vorab zur Prüfung, dann ist er schon verbraucht. Fürs Windows-Programm braucht es den Link. Bei einer neuen Adresse kommen dort darum zwei Mails: erst der Code zum Eintippen, dann der Link.

### 3.4 Ausprobieren, dann freischalten

1. Vor dem Freischalten: In Supabase unter **Authentication > Users > Add user > Send invitation** eine Mail an eine Adresse schicken, die **nicht** zu deinem Supabase-Team gehört. Kommt sie an, und nicht im Spam? Danach den Eintrag dort wieder löschen.
2. Bei Vercel `KONTO_WEGE` auf `google,passwort` setzen (Schritt 7), neu bereitstellen.
3. Durchspielen: Konto anlegen, abmelden, **mit dem neuen Passwort anmelden**, Passwort vergessen, Passwort ändern. Meldet die Seite „Passwort nicht gespeichert“, ist „Require current password“ noch an.
4. Danach die Apps neu bauen. Sie übernehmen die Wege von der Seite.

Kommt keine Mail: In Supabase unter **Logs > Auth** steht der Grund, meist ein Tippfehler beim SMTP-Passwort.

**Wie die Wege zusammenpassen:** Ein Konto hängt an der E-Mail-Adresse. Wer mit Google angefangen hat, bekommt über „Passwort vergessen“ mit derselben Adresse ein Passwort dazu und bleibt im selben Konto. Umgekehrt landet auch Google im vorhandenen Konto. Bei einer verborgenen Apple-Adresse (`…@privaterelay.appleid.com`) muss man genau diese eintippen, sie steht unter „Dein Konto“.

## 4. Google

1. console.cloud.google.com, neues Projekt, dann **Google Auth Platform**.
2. **Branding**: Name „Onnos Klavier“, deine Mailadresse, Links zu Startseite und Datenschutz.
3. **Audience**: External, danach **Publish app**. Sonst können sich nur eingetragene Tester anmelden.
4. **Data Access**: nur `openid`, `email`, `profile`.
5. **Clients > Create client > Web application**
   - Authorized JavaScript origins: `https://DEINE-DOMAIN.de`
   - Authorized redirect URIs: `https://PROJEKT.supabase.co/auth/v1/callback`
6. Client-ID und Geheimnis in Supabase unter **Authentication > Sign In / Providers > Google** eintragen und einschalten.

**iPhone und iPad:** Google allein nimmt Apple nicht an (Regel 4.8, es muss eine gleichwertige Anmeldung daneben stehen). Die iOS-App zeigt Google darum erst, wenn in `KONTO_WEGE` auch `apple` steht. `passwort` und `mail` sind ein eigenes Kontosystem und dürfen dort allein stehen. Mit `google,passwort` sieht man auf dem iPhone also E-Mail und Passwort, dazu den Hinweis, dass man mit derselben Adresse über „Passwort vergessen“ in ein vorhandenes Konto kommt. Ist nur Google eingerichtet, gibt es dort kein Konto, alles andere geht. Android zeigt Google auch allein.

Im Google-Fenster steht zunächst `PROJEKT.supabase.co` statt deines Namens. Das ändert sich nach der Prüfung des Brandings (dauert einige Tage) oder mit einer eigenen Domain bei Supabase (kostet).

## 5. Apple

Kostet 99 US-Dollar im Jahr (Apple Developer Program). Für die iOS-App brauchst du es später sowieso, vorher kannst du Apple weglassen: `KONTO_WEGE` auf `google,passwort` setzen. In der iOS-App bleiben dann E-Mail und Passwort (siehe oben).

1. developer.apple.com > **Certificates, Identifiers & Profiles**
2. **Identifiers**: eine **App ID** anlegen, „Sign in with Apple“ ankreuzen.
3. Eine **Services ID** anlegen, „Sign in with Apple“ konfigurieren: Domain `PROJEKT.supabase.co`, Return URL `https://PROJEKT.supabase.co/auth/v1/callback`.
4. **Keys**: Schlüssel mit „Sign in with Apple“ anlegen. Die `.p8`-Datei gibt es **nur einmal**, sofort in den Passwortspeicher.
5. In Supabase unter **Providers > Apple** eintragen. Das „Secret“ erzeugt ein Werkzeug auf der Hilfeseite von Supabase zu Apple (nicht mit Safari).
6. **Alle sechs Monate läuft dieses Secret ab.** Jetzt einen Termin im Kalender setzen, sonst geht das Anmelden über Apple eines Tages nicht mehr.
7. Unter **Services > Sign in with Apple for Email Communication** deinen Mail-Absender eintragen. Viele verbergen bei Apple ihre Adresse, sonst kommen Mails dort nicht an.

## 6. „Problem melden“ (GitHub)

Solange die drei Werte bei Vercel fehlen, öffnet „Problem melden“ stattdessen das Mailprogramm, mit der Adresse aus dem Impressum (`impressum.email` in `webseite/werte.json`). Es geht also auch ohne diesen Schritt, nur sortiert dann niemand Doppelte aus.

Mit ihnen wird aus jeder Meldung ein Issue im Repo. Dafür bekommt der Server einen Schlüssel, der **nur Issues in diesem einen Repo** anlegen kann.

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

Bilder stehen nicht im Issue, weil das Repo öffentlich ist. Dort steht ein Verweis, der nur mit deinem Admin-Konto (Schritt 8) aufgeht. Nach 30 Tagen sind sie gelöscht, darum kümmert sich `0009_grenzen` jede Nacht.

## 7. Vercel

Projekt > **Settings > Environment Variables**, für Production:

| Name | Wert | geheim? |
|---|---|---|
| `KONTO_ADRESSE` | `https://PROJEKT.supabase.co` | nein |
| `KONTO_SCHLUESSEL` | `sb_publishable_…` | nein |
| `KONTO_WEGE` | aus `google,apple,mail,passwort`, nur was eingerichtet ist. `passwort` und `mail` erst nach Schritt 3.4 | nein |
| `SEITE` | `https://DEINE-DOMAIN.de` | nein |
| `RAEUME` | leer lassen. `aus` schaltet die gemeinsamen Räume ab, auch in den Programmen und Apps | nein |
| `GITHUB_MELDUNGEN_REPO` | `dein-name/repo-name` | nein |
| `GITHUB_MELDUNGEN_TOKEN` | `github_pat_…` | **ja**, als „Sensitive“ |
| `MELDE_SCHLUESSEL` | `melde_…` | **ja**, als „Sensitive“ |

Danach neu bereitstellen. Im Bauprotokoll steht eine Zeile „Konto: …“. Steht versehentlich der geheime Supabase-Schlüssel in `KONTO_SCHLUESSEL`, bricht der Bau mit einer Erklärung ab.

Für Preview die Variablen weglassen oder ein zweites Supabase-Projekt nehmen, sonst schreiben Testfassungen in die echte Datenbank.

**Apps bauen:** Dafür müssen die Werte nirgends ein zweites Mal stehen. Ist statt der `KONTO_…`-Angaben nur `KONTO_VON=https://DEINE-DOMAIN.de` gesetzt, holt `netz/konto/bauen.mjs` Adresse, öffentlichen Schlüssel, Wege und „Problem melden“ von `/konto/einstellungen.json` deiner Seite und prüft sie streng. Die Seite muss also zuerst stehen. Leitet die Adresse um (etwa auf `www.`), gleich die richtige eintragen.

Alles Übrige steht schon im Projekt und braucht nichts von dir:

- `vercel.json` sagt Vercel, was gebaut wird (`bash netz/vercel.sh`), welche Adressen es gibt und welche Sicherheitsregeln gelten. Die Content-Security-Policy darin ist wichtig: Der Ausweis liegt im Browser, und sie verhindert, dass fremder Code ihn liest. Die Seite darf deshalb keine eingebetteten Skripte haben. Wer Supabase mit eigener Domain benutzt, trägt sie dort bei `connect-src` ein, einmal mit `https://` und für die Räume einmal mit `wss://`.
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
- [ ] Konto mit Passwort anlegen, mit einer Adresse außerhalb deines Supabase-Teams. Abmelden, anmelden, Passwort vergessen, Passwort ändern: Ein zweites Gerät ist danach abgemeldet
- [ ] Mit der Adresse deines Google-Kontos „Passwort vergessen“: Es muss derselbe Spielstand sein
- [ ] Anmelden aus dem Windows-Programm, mit Google und über den Link aus der Mail
- [ ] Am Handy etwas üben, am Rechner nachsehen
- [ ] Song zeigen, von einem zweiten Konto Stern geben, melden
- [ ] Problem mit Bild melden, Issue ansehen, Verweis zum Bild öffnen
- [ ] Zweites Konto löschen, danach in Supabase unter Authentication nachsehen, dass es weg ist. **[Dass ein Konto sich selbst löschen darf, ist verbreitet, von Supabase aber nicht ausdrücklich zugesagt. Diesen Punkt nicht überspringen]**

## Vor dem Start von jemandem mit Fachwissen klären

Das sind offene Fragen, keine Antworten:

- **Alter:** Ab wann darf ein Kind selbst ein Konto anlegen (Art. 8 DSGVO, in Deutschland 16, anderswo anders)? Reicht der Satz „Frag bitte erst deine Eltern“, oder braucht es eine echte Zustimmung?
- **Datenschutztext:** Supabase, Vercel, GitHub, Google, Apple und der Maildienst müssen hinein, auch die Übermittlung in die USA. Ebenso, dass Meldetexte öffentlich auf GitHub stehen und dort nur über dich gelöscht werden können.
- **Verträge zur Auftragsverarbeitung** mit Supabase, Vercel und dem Maildienst (Schritt 3.1).
- **Vercel Hobby** ist nur für nicht gewerbliche Seiten. Zählt ein Spendenknopf dazu? **[In den Bedingungen nachlesen]**
- **Board:** Pflichten eines Anbieters fremder Inhalte (Digital Services Act: Meldeweg, Begründung beim Sperren, Kontaktadresse), Regeln für das Board, Impressum.
- **Rechte an geteilten Songs:** Unter welcher Lizenz stehen sie, wenn andere eine Kopie weiterbauen? Was, wenn jemand eine bekannte Melodie nachbaut?
- **Zeichen von Google und Apple:** In `ui.js` stecken nachgezeichnete Zeichen. Beide Zeichen vor dem Start durch die offiziellen Dateien ersetzen und die Knöpfe gegen die aktuellen Vorgaben prüfen.
