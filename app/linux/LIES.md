# Onnos Klavier für Linux

Ein kleiner Starter in Python (ab 3.8, nur Standardbibliothek) gibt die mitgelieferte Browserfassung auf `127.0.0.1` aus und öffnet dafür ein eigenes Fenster in einem Browser, der schon da ist. Eine eigene Web-Ansicht wie bei den Apps geht hier nicht: WebKitGTK kennt kein Web MIDI. Es läuft auf x86 und ARM.

| Datei | Inhalt |
|---|---|
| `onnos-klavier.py` | Server, Browsersuche, Beenden |
| `linux.js`, `konto.js` | was die Seite unter Linux anders macht. `konto.js` legt sich vor die aus `netz/konto` |
| `packen.py` | macht aus `fertig/` das `.tar.gz` und das `.deb` |
| `einrichten.sh`, `entfernen.sh` | liegen im `.tar.gz`, ohne Administratorrechte |
| `pruefung.py` | prüft Server, alle Startwege mit nachgemachten Browsern und die fertigen Pakete |

```
python netz/bau.py                                # fertig/, mit KONTO_VON=https://… samt Konto
python app/linux/packen.py                        # ausgabe/linux
python3 app/linux/pruefung.py ausgabe/linux       # unter Linux, nicht als root
```

Die Pakete heißen immer gleich (`Onnos-Klavier-Linux.tar.gz`, `onnos-klavier_all.deb`), darauf zeigt die Seite „Herunterladen“. Die Fassung steht im `.deb` selbst.

## Verabredet

* **Port:** 28437 plus die letzten zwei Stellen der Benutzernummer, bei den meisten also 28437. Er darf sich nie ändern, sonst sind alle Spielstände weg. Ist er belegt, gibt es eine Meldung.
* **Browser:** Chrome, Chromium, Edge, Brave, Vivaldi, erst als normales Paket, dann Flatpak, dann Snap. Danach Firefox, zuletzt `xdg-open`. Was einmal geklappt hat, steht in `~/.local/share/onnos-klavier/browser.txt` und kommt wieder dran, denn in jedem Browser liegt ein eigener Spielstand.
* **Profil:** ein eigenes je Browser unter `~/.local/share/onnos-klavier`, bei Snap `~/snap/<name>/common/onnos-klavier`, bei Flatpak `~/.var/app/<kennung>/data/onnos-klavier`. Nur bei `xdg-open` ist es das normale.
* **Beenden:** Jede Seite hält eine Leitung zu `/lebt` offen. Ist der Browser zu und keine Leitung mehr da, hört der Starter auf.
* **Sicherheit:** nur `127.0.0.1`, nur GET und HEAD, der Host muss stimmen, andere Seiten kommen nicht heran, ausgegeben wird nur, was beim Start in `web/` lag. Die Köpfe kommen aus `vercel.json`.
* **Konto:** Anmelden geht im Fenster selbst. Google schickt zu `http://127.0.0.1:<port>/konto/zurueck` zurück, das deckt der Eintrag `http://127.0.0.1:*/**` aus `netz/konto/EINRICHTEN.md`. Fehlt er in Supabase, landet man auf der Webseite.
* **Problem melden** öffnet die echte Webseite, weil `/api/melden` keine fremde Herkunft annimmt. Links zu Songs zeigen auch dorthin.
