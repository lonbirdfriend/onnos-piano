#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Packt die Linux-Fassung aus dem fertigen Browserbau. Läuft unter Windows und Linux, Python 3.6 oder neuer, nur Standardbibliothek
#   python netz/bau.py; python app/linux/packen.py                   nimmt fertig/, legt nach ausgabe/linux
#   python app/linux/packen.py --von <Ordner> --nach <Ordner> [--fassung 1.2] [--nur-ordner]
# Heraus kommen Onnos-Klavier-Linux.tar.gz, onnos-klavier_all.deb und Onnos-Klavier-Linux.sha256. Gleicher Inhalt gibt gleiche Dateien, die Zeit darin kommt aus SOURCE_DATE_EPOCH
import argparse, gzip, hashlib, html, importlib.util, io, json, os, re, shutil, sys, tarfile
L = os.path.dirname(os.path.abspath(__file__)); W = os.path.dirname(os.path.dirname(L)); ZEIT = int(os.environ.get('SOURCE_DATE_EPOCH') or 1798070400) # ohne Angabe: Heiligabend 2026
s = importlib.util.spec_from_file_location('appbau', os.path.join(W, 'app', 'bau.py')); app = importlib.util.module_from_spec(s); s.loader.exec_module(app); lies, daten = app.lies, app.daten # dieselben Rechtstexte wie in den Apps
def schreib(p, t):
    os.makedirs(os.path.dirname(p), exist_ok=True)
    with io.open(p, 'w', encoding='utf-8', newline='\n') as f: f.write(t)
def tausche(t, alt, neu, wo, mal=1):
    if t.count(alt) != mal: raise SystemExit('%s: „%s“ steht dort %d-mal statt %d-mal. app/linux/packen.py anpassen' % (wo, alt[:70], t.count(alt), mal))
    return t.replace(alt, neu)
# Was in den Texten der App unter Linux nicht stimmt
ANDERS = {'datenschutz.html': [('Lernstand, Einstellungen, Aufnahmen und eigene Songs liegen im Speicher der App. Löschst du die App, sind sie weg.', 'Lernstand, Einstellungen, Aufnahmen und eigene Songs liegen in deinem Benutzerordner, in einem eigenen Browserprofil nur für Onno. Sie bleiben dort, bis du sie löschst, auch wenn du das Programm entfernst. Das Programm und das Browserfenster reden nur über deinen eigenen Rechner miteinander. Für den Browser selbst gelten die Regeln seines Herstellers.'), ('Mikrofon und Bluetooth fragt die App erst ab, wenn du sie benutzen willst.', 'Nach Keyboard und Mikrofon fragt der Browser erst, wenn sie gebraucht werden.')],
 'en/privacy.html': [('Progress, settings, recordings and your own songs live in the app’s storage. Delete the app and they are gone.', 'Progress, settings, recordings and your own songs live in your home folder, in a separate browser profile just for Onno. They stay there until you delete them, even if you remove the program. The program and the browser window only talk to each other on your own computer. For the browser itself, its maker’s own terms apply.'), ('The app asks for the microphone and Bluetooth only once you want to use them.', 'The browser asks for the keyboard and the microphone only once they are needed.')]}
ENDE = '<!doctype html>\n<html lang="%s" data-ende>\n<head>\n<meta charset="utf-8">\n<meta name="viewport" content="width=device-width, initial-scale=1">\n<title>%s</title>\n<link rel="icon" href="/bild/favicon.svg" type="image/svg+xml">\n<link rel="stylesheet" href="/spielen/spielen.css">\n</head>\n<body class="blatt">\n<main>\n<h1>%s</h1>\n<p class="lead">%s</p>\n</main>\n</body>\n</html>\n'

def seite(von, web, fassung):
    """web/: das Programm aus dem Browserbau, ohne die Webseite drumherum"""
    if not os.path.exists(os.path.join(von, 'spielen', 'konto-seite.html')): raise SystemExit('%s ist kein fertiger Browserbau. Vorher: python netz/bau.py (die Fassung aus app/bau.py passt nicht, sie erwartet eine App um sich herum)' % von)
    werte, w = daten(W, 'app', 'werte.json'), daten(W, 'webseite', 'werte.json'); os.makedirs(web)
    for o, nur in (('spielen', None), ('klang', None), ('konto', ('.js', '.css', '.json')), ('schrift', ('.woff2', '.txt'))):
        shutil.copytree(os.path.join(von, o), os.path.join(web, o), ignore=lambda d, l, o=o, nur=nur: [f for f in l if os.path.isfile(os.path.join(d, f)) and (nur and not f.endswith(nur) or o == 'spielen' and f in ('dienst.js', 'hoeren.js', 'spielen.webmanifest'))])
    os.makedirs(os.path.join(web, 'bild'))
    for f in ('onno-steht.svg', 'favicon.svg'): shutil.copyfile(os.path.join(von, 'bild', f), os.path.join(web, 'bild', f))
    # Besucherzählung und Angaben für Suchmaschinen (netz/bau.py setzt sie zwischen zwei Marken) gehören nur auf die Webseite
    f = os.path.join(web, 'spielen', 'index.html'); t = re.sub(r'<title>[^<]*', '<title>Onnos Klavier', re.sub(r'<!-- netz -->.*?<!-- /netz -->\n?', '', lies(f), flags=re.S)); t, n = re.subn(r'<link rel="icon".*?rel="manifest"[^>]*>', '<link rel="icon" href="../bild/favicon.svg" type="image/svg+xml">', t)
    if n != 1: raise SystemExit('spielen/index.html: die Zeile mit den Symbolen sieht anders aus. app/linux/packen.py anpassen')
    schreib(f, t)
    f = os.path.join(web, 'spielen', 'saetze.js'); schreib(f, re.sub(r'windows: "[^"\n]*"', "windows: ''", lies(f))) # das Windows-Programm hilft hier niemandem
    f = os.path.join(web, 'spielen', 'kontoseite.js'); t = lies(f) # „/“ ist hier die Seite zum Schluss und macht das Fenster zu
    for alt, neu in (("start: '/' ", "start: '/spielen/' "), ("start: '/en/' ", "start: '/spielen/' "), ("'Im Browser spielen'", "'Zurück zum Klavier'"), ("'Play in the browser'", "'Back to the piano'")): t = tausche(t, alt, neu, f)
    schreib(f, t)
    if not os.path.exists(os.path.join(web, 'konto', 'konto.js')): raise SystemExit('konto/konto.js fehlt')
    os.rename(os.path.join(web, 'konto', 'konto.js'), os.path.join(web, 'konto', 'konto-echt.js')); schreib(os.path.join(web, 'konto', 'konto.js'), lies(L, 'konto.js')); schreib(os.path.join(web, 'linux.js'), lies(L, 'linux.js'))
    if not w['repo']: raise SystemExit('webseite/werte.json: repo fehlt. Die AGPL verlangt, dass man den Quelltext findet')
    app.rechtstexte(web, w)
    for n, l in ANDERS.items():
        f = os.path.join(web, *n.split('/')); t = lies(f)
        for alt, neu in l: t = tausche(t, alt, neu, n)
        schreib(f, t)
    agpl = '<details><summary>GNU AGPL 3.0</summary><pre>%s</pre></details>\n' % html.escape(lies(W, 'LICENSE'), quote=False)
    for n, h, p in (('lizenzen.html', 'Das Programm selbst', 'Onnos Klavier ist freie Software unter der GNU Affero General Public License, Version 3. Der Quelltext liegt hier: '), ('en/licences.html', 'The program itself', 'Onno’s Piano is free software under the GNU Affero General Public License, version 3. The source code is here: ')):
        f = os.path.join(web, *n.split('/')); t = lies(f); schreib(f, t.replace('<section>', '<section>\n<h2>%s</h2>\n<p>%s<a href="%s">%s</a></p>\n%s</section>\n<section>' % (h, p, w['repo'], w['repo'], agpl), 1))
    schreib(os.path.join(web, 'index.html'), ENDE % ('de', 'Onnos Klavier', 'Bis zum nächsten Mal', 'Alles ist gesichert. Du kannst dieses Fenster schließen.')); schreib(os.path.join(web, 'en', 'index.html'), ENDE % ('en', 'Onno’s Piano', 'See you next time', 'Everything is saved. You can close this window.'))
    for o, _, l in os.walk(web):
        for f in l:
            if f.endswith('.html'): p = os.path.join(o, f); schreib(p, tausche(lies(p), '</head>', '<script src="/linux.js"></script>\n</head>', p))
    # Dieselben Köpfe wie auf der Webseite. Darf das Konto nur zu einem Server, steht auch nur der drin
    kopf = [[k['key'], k['value']] for b in daten(W, 'vercel.json')['headers'] if b['source'] == '/(.*)' and 'has' not in b for k in b['headers']]; e = os.path.join(web, 'konto', 'einstellungen.json'); konto = daten(e) if os.path.exists(e) else None
    for k in kopf:
        if k[0] == 'Content-Security-Policy' and konto: k[1] = tausche(k[1], 'https://*.supabase.co', konto['adresse'], 'vercel.json')
    if not any(k[0] == 'Content-Security-Policy' for k in kopf): raise SystemExit('vercel.json: Content-Security-Policy fehlt')
    h = hashlib.sha256()
    for o, d, l in os.walk(web):
        d.sort()
        for f in sorted(l): p = os.path.join(o, f); h.update(os.path.relpath(p, web).replace(os.sep, '/').encode() + b'\0' + hashlib.sha256(open(p, 'rb').read()).digest())
    schreib(os.path.join(web, 'linux.json'), json.dumps({'fassung': fassung, 'stand': h.hexdigest()[:12], 'seite': werte['seite'], 'kopf': kopf}, ensure_ascii=False, indent=1) + '\n'); return konto

def pruefe(web):
    """Kein geheimer Schlüssel, nichts Nachgeladenes, alles Nötige da"""
    schlecht = []; geheim = re.compile(r'sb_secret_|service_role|-----BEGIN|gh[pousr]_[A-Za-z0-9]{20}|github_pat_'); fremd = re.compile(r'''(?:\bsrc|\bsrcset|\bposter)\s*=\s*["']?(?:https?:)?//|\bimport\b[^;\n]{0,80}["'](?:https?:)?//|url\(\s*["']?(?:https?:)?//|<link[^>]+href=["']?(?:https?:)?//''', re.I)
    for o, _, l in os.walk(web):
        for f in l:
            if f.endswith(('.html', '.js', '.css', '.json', '.svg')):
                p = os.path.join(o, f); t = lies(p); schlecht += ['%s: %s' % (os.path.relpath(p, web), m.group(0)) for r in (geheim, fremd) for m in r.finditer(t)]
    laufzeit = os.listdir(os.path.join(web, 'spielen', '_framework')) if os.path.isdir(os.path.join(web, 'spielen', '_framework')) else []
    for n in ('dotnet.js', 'dotnet.native.', 'dotnet.runtime.', 'Onno.'): # Teile, ohne die gar nichts geht
        if not any(f.startswith(n) for f in laufzeit): schlecht.append('spielen/_framework/%s* fehlt' % n)
    for n in ('spielen/index.html', 'spielen/onno.js', 'spielen/inhalt.gz', 'spielen/konto-seite.html', 'klang/motor.js', 'datenschutz.html', 'lizenzen.html', 'en/privacy.html', 'en/licences.html', 'schrift/outfit-regular.woff2'):
        if not os.path.exists(os.path.join(web, *n.split('/'))): schlecht.append(n + ' fehlt')
    if re.search(r'zaehlung|canonical|_vercel', lies(os.path.join(web, 'spielen', 'index.html'))): schlecht.append('spielen/index.html: Zählung oder Angaben für Suchmaschinen')
    if schlecht: raise SystemExit('So geht das nicht hinaus:\n' + '\n'.join(schlecht[:20]))

AUSFUEHRBAR = ('onnos-klavier', 'onnos-klavier.py', 'einrichten.sh', 'entfernen.sh')
class Tar:
    """Archiv, das überall gleich herauskommt: sortiert, gehört root, feste Zeit, feste Rechte"""
    def __init__(s, ziel, stufe=6): s.g = gzip.GzipFile(filename='', fileobj=ziel, mode='wb', compresslevel=stufe, mtime=ZEIT); s.t = tarfile.open(fileobj=s.g, mode='w', format=tarfile.GNU_FORMAT); s.ordner = set()
    def info(s, name, art, modus): i = tarfile.TarInfo(name); i.type = art; i.mode = modus; i.mtime = ZEIT; i.uname = i.gname = 'root'; return i
    def eltern(s, name):
        t = name.split('/')[:-1]
        for k in range(1, len(t) + 1):
            o = '/'.join(t[:k])
            if o not in s.ordner: s.ordner.add(o); s.t.addfile(s.info(o, tarfile.DIRTYPE, 0o755))
    def datei(s, name, von): # von: Pfad oder bytes
        s.eltern(name); i = s.info(name, tarfile.REGTYPE, 0o755 if name.split('/')[-1] in AUSFUEHRBAR and '/web/' not in name else 0o644)
        if isinstance(von, bytes): i.size = len(von); s.t.addfile(i, io.BytesIO(von)); return
        i.size = os.path.getsize(von)
        with open(von, 'rb') as f: s.t.addfile(i, f)
    def verweis(s, name, ziel): s.eltern(name); i = s.info(name, tarfile.SYMTYPE, 0o777); i.linkname = ziel; s.t.addfile(i)
    def zu(s): s.t.close(); s.g.close()
def dateien(ordner): return sorted((os.path.relpath(os.path.join(o, f), ordner).replace(os.sep, '/'), os.path.join(o, f)) for o, _, l in os.walk(ordner) for f in l)

def deb(ziel, baum, fassung, w, tmp):
    X = './usr/share/onnos-klavier/'; D = './usr/share/doc/onnos-klavier/'; l = {}
    for n, p in dateien(baum):
        if n == 'onnos-klavier' or n == 'onnos-klavier.py' or n.startswith('web/'): l[X + n] = p
        elif n in ('LICENSE', 'THIRD-PARTY-NOTICES.md') or n.startswith('lizenzen/'): l[D + n] = p
    l['./usr/share/applications/onnos-klavier.desktop'] = os.path.join(baum, 'onnos-klavier.desktop')
    for g in ('192x192', '512x512'): l['./usr/share/icons/hicolor/%s/apps/onnos-klavier.png' % g] = os.path.join(baum, 'symbole', g + '.png')
    l['./usr/share/icons/hicolor/scalable/apps/onnos-klavier.svg'] = os.path.join(baum, 'symbole', 'onnos-klavier.svg')
    l[D + 'copyright'] = ('Format: https://www.debian.org/doc/packaging-manuals/copyright-format/1.0/\nUpstream-Name: Onnos Klavier\nSource: %s\n\nFiles: *\nCopyright: 2026 %s\nLicense: AGPL-3\n Full text: /usr/share/doc/onnos-klavier/LICENSE\n .\n Sounds, songs, fonts, icons and the .NET runtime were made by others and keep their own\n licences: see THIRD-PARTY-NOTICES.md and the folder lizenzen next to this file.\n' % (w['repo'], w['impressum']['name'])).encode()
    groesse = lambda p: len(p) if isinstance(p, bytes) else os.path.getsize(p); inhalt = lambda p: p if isinstance(p, bytes) else open(p, 'rb').read(); summen = ''.join('%s  %s\n' % (hashlib.md5(inhalt(p)).hexdigest(), n[2:]) for n, p in sorted(l.items()))
    kontrolle = '''Package: onnos-klavier
Version: %s
Architecture: all
Maintainer: %s <%s>
Installed-Size: %d
Depends: python3 (>= 3.8)
Recommends: chromium | google-chrome-stable | microsoft-edge-stable | brave-browser | vivaldi-stable | firefox | firefox-esr
Section: education
Priority: optional
Homepage: %s
Description: learn the piano with Onno, free of charge
 Onno's Piano teaches you to play with a USB MIDI keyboard, or with mouse and
 computer keyboard. It has songs, lessons, 55 instruments, a looper, a studio
 and Onno, a seagull with opinions. No adverts, nothing to buy, works offline.
 .
 It opens a window of its own in a browser that is already installed. Chromium
 and Google Chrome work best, because they recognise a connected keyboard.
''' % (fassung, w['impressum']['name'], w['impressum']['email'], sum((groesse(p) + 1023) // 1024 for p in l.values()), w['domain'])
    def teil(name, was):
        p = os.path.join(tmp, name)
        with open(p, 'wb') as f: t = Tar(f); t.ordner.add('.'); t.t.addfile(t.info('./', tarfile.DIRTYPE, 0o755)); was(t); t.zu()
        return p
    def innen(t):
        for n in sorted(list(l) + ['./usr/bin/onnos-klavier']): t.verweis(n, '../share/onnos-klavier/onnos-klavier') if n == './usr/bin/onnos-klavier' else t.datei(n, l[n])
    teile = [teil('control.tar.gz', lambda t: (t.datei('./control', kontrolle.encode()), t.datei('./md5sums', summen.encode()))), teil('data.tar.gz', innen)]
    with open(ziel, 'wb') as f:
        kopf = lambda n, g: f.write(('%-16s%-12d%-6d%-6d%-8s%-10d`\n' % (n, ZEIT, 0, 0, '100644', g)).encode()); f.write(b'!<arch>\n'); kopf('debian-binary', 4); f.write(b'2.0\n')
        for p in teile:
            g = os.path.getsize(p); kopf(os.path.basename(p), g)
            with open(p, 'rb') as q: shutil.copyfileobj(q, f, 1 << 20)
            if g % 2: f.write(b'\n')
            os.remove(p)

def main():
    p = argparse.ArgumentParser(); p.add_argument('--von', default=os.path.join(W, 'fertig')); p.add_argument('--nach', default=os.path.join(W, 'ausgabe', 'linux')); p.add_argument('--fassung'); p.add_argument('--nur-ordner', action='store_true'); a = p.parse_args(); nach = os.path.abspath(a.nach); fassung = a.fassung or daten(W, 'app', 'werte.json')['fassung']; w = daten(W, 'webseite', 'werte.json')
    if not re.match(r'\d+(\.\d+){1,2}$', fassung): raise SystemExit('Die Fassung sieht so aus: 1.1')
    baum = os.path.join(nach, 'Onnos-Klavier-Linux'); shutil.rmtree(baum, ignore_errors=True)
    if os.path.exists(baum): raise SystemExit(baum + ' lässt sich nicht leeren')
    konto = seite(os.path.abspath(a.von), os.path.join(baum, 'web'), fassung); pruefe(os.path.join(baum, 'web'))
    for f in ('onnos-klavier.py', 'einrichten.sh', 'entfernen.sh', 'onnos-klavier.desktop', 'LIESMICH.txt', 'README.txt'): schreib(os.path.join(baum, f), lies(L, f))
    schreib(os.path.join(baum, 'onnos-klavier'), lies(L, 'onnos-klavier.sh'))
    for f in ('LICENSE', 'THIRD-PARTY-NOTICES.md'): schreib(os.path.join(baum, f), lies(W, f).replace('`inhalt/lizenzen', '`lizenzen'))
    shutil.copytree(os.path.join(W, 'inhalt', 'lizenzen'), os.path.join(baum, 'lizenzen'), ignore=lambda d, l: [f for f in l if f in app.NICHT[:6]]) # Bedingungen, Datenschutz und Sicherheit sind Vorlagen für das Windows-Programm
    for f in ('Fremdteile.txt', 'Third-Party.txt'): # FluidSynth und libsndfile sind nur im Windows-Programm
        f = os.path.join(baum, 'lizenzen', f); schreib(f, tausche('\n\n'.join(b for b in lies(f).replace('\r', '').split('\n\n') if '{quellen}' not in b), '{projekt}', w['repo'], f))
    os.makedirs(os.path.join(baum, 'symbole'))
    for f, z in (('icon-192.png', '192x192.png'), ('icon-512.png', '512x512.png'), ('favicon.svg', 'onnos-klavier.svg')): shutil.copyfile(os.path.join(W, 'webseite', 'bild', f), os.path.join(baum, 'symbole', z))
    print('%s: %.0f MB, %d Dateien' % (baum, app.groesse(baum), len(dateien(baum)))); print('Konto: %s' % (', '.join(konto['wege']) if konto else 'nicht eingerichtet (KONTO_VON beim Bau), läuft ohne Anmeldung'))
    if not konto and os.environ.get('CI'): raise SystemExit('Ohne Kontoangaben gäbe es weder Anmeldung noch Board. KONTO_VON im Ablauf prüfen')
    if a.nur_ordner: return
    t, d = os.path.join(nach, 'Onnos-Klavier-Linux.tar.gz'), os.path.join(nach, 'onnos-klavier_all.deb') # fester Name, darauf zeigt die Webseite. Die Fassung steht im Paket
    with open(t, 'wb') as f:
        x = Tar(f)
        for n, q in dateien(baum): x.datei('Onnos-Klavier-Linux/' + n, q)
        x.zu()
    deb(d, baum, fassung, w, nach); summe = ''
    for q in (t, d):
        h = hashlib.sha256()
        with open(q, 'rb') as f:
            for b in iter(lambda: f.read(1 << 20), b''): h.update(b)
        summe += '%s  %s\n' % (h.hexdigest(), os.path.basename(q)); print('%s: %.1f MB' % (q, os.path.getsize(q) / 1e6))
    schreib(os.path.join(nach, 'Onnos-Klavier-Linux.sha256'), summe)
if __name__ == '__main__':
    try: sys.stdout.reconfigure(encoding='utf-8')
    except AttributeError: pass
    main()
