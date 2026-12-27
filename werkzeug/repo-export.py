#!/usr/bin/env python3
# repo-export.py <ziel>          legt aus dem Arbeitsstand einen sauberen Ordner ohne Git-Geschichte an, fertig für ein öffentliches Projekt
# repo-export.py --pruefen       sieht nur nach, kopiert nichts
# Vorher wird jede Datei geprüft: Namen und Wörter aus arbeit/sperrliste.txt, Pfade von Rechnern, Schlüssel, fremde E-Mail-Adressen, Größe.
# Bei einem Fund bricht das Skript ab, bevor es etwas anlegt. Die Sperrliste selbst kommt nie mit. Was in daten/kauf.txt und webseite/werte.json
# als Name, Anschrift und Adresse eingetragen ist, gilt als freigegeben. Nur Standardbibliothek, Python 3.6 oder neuer.
import io, json, os, re, shutil, subprocess, sys, tempfile

W = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ORDNER = ['.github', 'api', 'app', 'inhalt', 'klaenge-klein', 'netz', 'quelltext', 'webseite', 'werkzeug']
DATEIEN = ['.gitattributes', '.gitignore', '.vercelignore', 'CONTRIBUTING.md', 'EINRICHTEN.md', 'LICENSE', 'README.md', 'SECURITY.md', 'THIRD-PARTY-NOTICES.md', 'global.json', 'package.json', 'package-lock.json', 'vercel.json']
PFLICHT = ['.gitattributes', '.gitignore', 'LICENSE', 'README.md', 'SECURITY.md', 'THIRD-PARTY-NOTICES.md']
BLEIBT = {'.git', 'arbeit', 'ausgabe', 'fertig', 'klaenge', 'medien', 'werbung', 'extras', '.claude', '.vercel', '.vs', '.vscode'} # bewusst nicht dabei
# Erzeugtes, Prüfreste, Privates. Muster auf den Pfad mit /
WEG = re.compile(r'''(^|/)(bin|obj|node_modules|__pycache__|ausgabe|ergebnis|\.vercel|\.git|\.claude|\.geheim)/
    |(^|/)(einstellungen\.json|\.env[^/]*|dateien\.txt|Thumbs\.db|desktop\.ini|\.DS_Store)$
    |^netz/klang/daten/|^app/web/|^inhalt/daten/studio/klaenge/|(^|/)(\.gradle|build|DerivedData|xcuserdata)/|(^|/)local\.properties$|\.(jks|keystore|p12|p8|mobileprovision|apk|aab|ipa)$|^klaenge-klein/(\.gitignore|studio/\.gitignore)$|^inhalt/Lieder/Eigene\ Songs/|^inhalt/Eigene\ |^inhalt/daten/(name|sprache|eigene-[^/]*)\.txt$
    |^werkzeug/zusammen\.py$|(^|/)geheim[^/]*$|\.(sf2|log|tmp|bak|neu|alt|orig|rej|pyc|user|suo|pfx|key|pem|snk)$''', re.I | re.X)
TEXT = {'.cs', '.txt', '.md', '.py', '.ps1', '.sh', '.js', '.mjs', '.cjs', '.html', '.css', '.json', '.yml', '.yaml', '.xml', '.svg', '.sql', '.iss', '.csproj', '.props', '.webmanifest', '.song', '.loop', '.toml', ''}
GRENZE = 95 * 1024 * 1024 # GitHub nimmt höchstens 100 MB je Datei
PFAD = re.compile(r'[a-z]:[\\/]+(users|benutzer)[\\/]+(?!<|%|\$|\*)\w|(?<![\w.])/[a-z]/users/\w|(?<![\w.])/(home|Users)/[a-z]\w+/', re.I)
GEHEIM = re.compile(r'<(P|Q|DP|DQ|InverseQ|D)>[A-Za-z0-9+/=]{40,}|BEGIN [A-Z ]*PRIVATE KEY-----\s*[A-Za-z0-9+/]{20}|\bgh[pousr]_[A-Za-z0-9]{20,}|github_pat_[A-Za-z0-9_]{20,}|\bAKIA[0-9A-Z]{16}|\bsk-[A-Za-z0-9_-]{20,}|xox[abp]-[A-Za-z0-9-]{10,}|glpat-[A-Za-z0-9_-]{10,}|sb_secret_[A-Za-z0-9_-]{8,}|\beyJ[A-Za-z0-9_-]{20,}\.eyJ[A-Za-z0-9_-]{20,}')
POST = re.compile(r'(?<![\w.+-])[\w.+-]+@[a-z0-9-]+(?:\.[a-z0-9-]+)*\.[a-z]{2,}\b', re.I)
PROBE = re.compile(r'/pruefung/|Probe\d*\.cs$') # Selbsttests arbeiten mit erfundenen Adressen und Pfaden. Die Sperrliste gilt auch dort
POST_FREI = re.compile(r'@(?:[\w-]+\.)*(?:example\.(?:org|com|net|invalid)|example|beispiel\.\w+|test|invalid|localhost|users\.noreply\.github\.com)$|@deine-domain\.\w+$|^noreply@|\.(?:png|webp|jpg|svg|js|css)$|^git@github\.com$', re.I)

def lies(p):
    with io.open(p, encoding='utf-8-sig') as f: return f.read()
def sperrliste():
    orte = [os.path.join(W, 'arbeit', 'sperrliste.txt')]
    try: g = subprocess.check_output(['git', '-C', W, 'rev-parse', '--path-format=absolute', '--git-common-dir'], stderr=subprocess.DEVNULL).decode('utf-8').strip(); orte.append(os.path.join(os.path.dirname(g), 'arbeit', 'sperrliste.txt'))
    except (OSError, subprocess.CalledProcessError): pass
    for o in orte:
        if os.path.exists(o):
            l = [z.strip() for z in lies(o).splitlines() if z.strip() and not z.startswith('#')]
            if l: return re.compile('|'.join('(?:%s)' % x for x in l), re.I)
    sys.exit('Die Sperrliste arbeit/sperrliste.txt fehlt oder ist leer. Ohne sie wird nichts exportiert.')
def freigegeben():
    aus = set()
    for z in lies(os.path.join(W, 'inhalt', 'daten', 'kauf.txt')).splitlines():
        if '=' in z and z[0] != '#': aus.add(z.split('=', 1)[1].strip())
    def geh(x):
        if isinstance(x, dict): [geh(v) for k, v in x.items() if not k.startswith('_')]
        elif isinstance(x, list): [geh(v) for v in x]
        elif isinstance(x, str): aus.add(x.strip())
    geh(json.loads(lies(os.path.join(W, 'webseite', 'werte.json')))); return sorted((x for x in aus if len(x) > 5), key=len, reverse=True)
def liste():
    alle = [f for f in DATEIEN if os.path.isfile(os.path.join(W, f))]
    for o in ORDNER:
        for d, ds, fs in os.walk(os.path.join(W, o)):
            r = os.path.relpath(d, W).replace(os.sep, '/'); ds[:] = sorted(x for x in ds if not WEG.search(r + '/' + x + '/')); alle += [r + '/' + f for f in sorted(fs) if not WEG.search(r + '/' + f)]
    return alle
def klangkopf(b): # in Klangdateien nur die Angaben: in den Tönen selbst ergeben ein paar Buchstaben leicht einmal ein Wort
    if b[:4] == b'RIFF' and b[8:12] == b'sfbk': i = 20 + int.from_bytes(b[16:20], 'little'); j = i + 8 + int.from_bytes(b[i + 4:i + 8], 'little'); return b[:i] + b' ' + b[j:]
    if b[:4] == b'OggS': return b[:max(0, b.find(b'\x05vorbis'))]
    if b[:4] == b'RIFF': return b[:4096] + b' ' + b[-4096:]
    return b[:8192]
def lesarten(p, b):
    e = os.path.splitext(p)[1].lower()
    if e in TEXT: yield b.decode('utf-8', 'replace'); return
    if e in ('.sf3', '.ogg', '.flac', '.wav', '.mp3'): yield klangkopf(b).decode('latin-1'); return
    if e == '.mid': yield b.decode('utf-8', 'replace'); return
    yield '\n'.join(x.decode('latin-1') for x in re.findall(rb'[\x20-\x7e]{16,}', b) + re.findall(rb'[\x20-\x7e]{6,}', b[:4096]))
    yield '\n'.join(x.decode('utf-16-le') for x in re.findall(rb'(?:[\x20-\x7e]\x00){8,}', b))
def pruefe(alle):
    namen, frei, klagen, summe = sperrliste(), freigegeben(), [], {}
    for n in PFLICHT:
        if n not in alle: klagen.append('Es fehlt ' + n)
    for n in alle:
        p = os.path.join(W, *n.split('/')); g = os.path.getsize(p); o = n.split('/')[0] if '/' in n else '(oben)'; s = summe.setdefault(o, [0, 0]); s[0] += 1; s[1] += g
        if g > GRENZE: klagen.append('Zu groß für GitHub: %s, %.0f MB' % (n, g / 1e6)); continue
        with open(p, 'rb') as f: b = f.read()
        fremd = n.startswith(('inhalt/motor/', 'inhalt/lizenzen/')) # dort stehen die Adressen der Urheber
        for t in [n] + list(lesarten(n, b)):
            for x in frei: t = t.replace(x, '')
            for was, m in (('Sperrliste', namen), ('Schlüssel', GEHEIM)) + (() if PROBE.search(n) else (('Pfad eines Rechners', PFAD),)):
                f = m.search(t)
                if f: klagen.append('%s: %s%s' % (was, n, '' if was == 'Sperrliste' else ', Zeile %d' % (t.count('\n', 0, f.start()) + 1)))
            if not fremd and not PROBE.search(n) and os.path.splitext(n)[1].lower() in TEXT:
                for a in sorted(set(POST.findall(t))):
                    if not POST_FREI.search(a): klagen.append('E-Mail-Adresse: %s in %s' % (a, n))
    return klagen, summe
def main():
    try: sys.stdout.reconfigure(encoding='utf-8'); sys.stderr.reconfigure(encoding='utf-8')
    except AttributeError: pass
    if len(sys.argv) != 2: sys.exit('Aufruf: repo-export.py <ziel> oder repo-export.py --pruefen')
    nur = sys.argv[1] == '--pruefen'; ziel = os.path.abspath(sys.argv[1])
    if not nur and (ziel == W or ziel.startswith(W + os.sep)): sys.exit('Das Ziel darf nicht in diesem Projekt liegen.')
    if not nur and os.path.exists(ziel) and os.listdir(ziel): sys.exit('Der Zielordner ist nicht leer: ' + ziel)
    alle = liste(); klagen, summe = pruefe(alle)
    for o in sorted(os.listdir(W)):
        if o not in BLEIBT and o not in ORDNER and o not in DATEIEN: print('Hinweis: %s kommt nicht mit. Soll es das, gehört es oben in die Liste.' % o)
    for o in sorted(summe): print('%-16s %5d Dateien %8.1f MB' % (o, summe[o][0], summe[o][1] / 1e6))
    gross = max(alle, key=lambda n: os.path.getsize(os.path.join(W, *n.split('/')))); print('%-16s %5d Dateien %8.1f MB, größte Datei %s mit %.1f MB' % ('zusammen', len(alle), sum(x[1] for x in summe.values()) / 1e6, gross, os.path.getsize(os.path.join(W, *gross.split('/'))) / 1e6))
    if klagen: print('\n'.join('BEANSTANDET  ' + k for k in klagen)); sys.exit('%d Beanstandungen, nichts exportiert.' % len(klagen))
    if nur: print('Alles sauber.'); return
    for n in alle: z = os.path.join(ziel, *n.split('/')); os.makedirs(os.path.dirname(z), exist_ok=True); shutil.copyfile(os.path.join(W, *n.split('/')), z)
    # Gegenprobe mit Git: Nichts davon darf an der .gitignore hängen bleiben
    t = tempfile.mkdtemp()
    try:
        subprocess.check_call(['git', 'init', '-q', '--bare', t]); l = subprocess.check_output(['git', '--git-dir', t, '--work-tree', ziel, '-c', 'core.bare=false', '-c', 'core.excludesFile=', '-c', 'core.quotepath=off', 'ls-files', '-o', '-i', '--exclude-standard'], cwd=ziel).decode('utf-8').split('\n'); l = [x for x in l if x]
        if l: sys.exit('Von .gitignore ausgeschlossen, obwohl es dazugehört: ' + ', '.join(l[:10]))
    except OSError: print('Hinweis: git fehlt, die Gegenprobe mit .gitignore entfällt.')
    finally: shutil.rmtree(t, True)
    print('Exportiert nach ' + ziel)
if __name__ == '__main__': main()
