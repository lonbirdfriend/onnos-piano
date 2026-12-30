# -*- coding: utf-8 -*-
# Stellt aus der fertigen Webfassung zusammen, was in die Apps kommt: app/web/. Python 3.6 oder neuer, nur Standardbibliothek.
#   python netz/bau.py; python app/bau.py              nimmt fertig/
#   python app/bau.py --von <Ordner> --nach <Ordner>   ein anderer Bau, ein anderes Ziel
# Beide Hüllen lesen app/werte.json beim Bauen selbst. Die Seite bekommt ihre Werte aus huelle.json.
# Am Ende wird geprüft: kein Spendenlink, nichts Nachgeladenes, kein Schlüssel, kein Wort über andere Systeme oder Läden. Findet sich etwas, gilt der Bau nicht
import argparse, base64, gzip, html, io, json, os, re, shutil, struct, sys
A = os.path.dirname(os.path.abspath(__file__)); W = os.path.dirname(A)
def lies(*p):
    with io.open(os.path.join(*p), encoding='utf-8-sig') as f: return f.read()
def daten(*p): return json.loads(lies(*p))
KOPF = '<!doctype html>\n<html lang="%s">\n<head>\n<meta charset="utf-8">\n<meta name="viewport" content="width=device-width, initial-scale=1, viewport-fit=cover">\n<title>%s</title>\n<link rel="stylesheet" href="%sspielen/spielen.css">\n</head>\n<body class="blatt">\n<main>\n<h1>%s</h1>\n%s</main>\n</body>\n</html>\n'
SEITEN = {'datenschutz': 'privacy', 'regeln': 'rules', 'impressum': 'legal', 'lizenzen': 'licences'}
VOLL = ['Outfit.txt', 'Bravura.txt', 'Phosphor.txt', 'dotnet.txt', 'GeneralUser-GS.txt'] # diese Lizenzen verlangen, dass ihr Text dabei ist
NICHT = ['Bedingungen.txt', 'Terms.txt', 'Datenschutz.txt', 'Privacy.txt', 'Sicherheit.txt', 'Security.txt', 'lgpl-2.1.txt', 'agpl-3.0.txt', 'SDL3.txt'] # gehören zum Programm für den Rechner
WEG = ('Das Programm selbst', 'Bibliotheken', 'The program itself', 'Libraries')

def rechtstexte(nach, w):
    """Datenschutz und Lizenzen stehen in rechtstexte.json, Regeln und Impressum sind dieselben wie auf der Webseite"""
    eigen = daten(A, 'rechtstexte.json')
    for s in ('de', 'en'):
        netz = daten(W, 'webseite', 'texte', 'seiten-%s.json' % s); en = s == 'en'
        def wert(k):
            z = w
            for t in k.split('.'): z = (z.get(t + '_en') if en else None) or z.get(t, '') if isinstance(z, dict) else ''
            return str(z)
        def satz(x):
            def luecke(m):
                v = wert(m.group(1))
                if not v: raise SystemExit('webseite/werte.json: %s fehlt, das gehört in die App' % m.group(1))
                return v
            x = re.sub(r'\{([\w.]+)\}', luecke, re.sub(r'\{\?([\w.]+)\|[^}]*\}', luecke, x)); x = html.escape(x, quote=False)
            x = re.sub(r'\[([^\]]+)\]\((https://[^)\s]+)\)', r'<a href="\2">\1</a>', x); return re.sub(r'(?<![\w/">])([\w.+-]+@[\w-]+(?:\.[\w-]+)+)', r'<a href="mailto:\1">\1</a>', x)
        for n, name in SEITEN.items():
            b = eigen[s].get(n) or netz[n]; z = ['<p class="lead">%s</p>\n' % satz(b['vor'])] if b.get('vor') else []
            for x in b['bloecke']:
                if x.get('wenn') and not wert(x['wenn']): continue
                z.append('<section%s>\n' % (' id="%s"' % x['id'] if x.get('id') else ''))
                if x.get('h'): z.append('<h2>%s</h2>\n' % satz(x['h']))
                if x.get('adresse'): z.append('<address>%s</address>\n' % '<br>'.join(satz(y) for y in x['adresse']))
                if x.get('l'): z.append('<ul>%s</ul>\n' % ''.join('<li>%s</li>' % satz(y) for y in x['l']))
                z += ['<p>%s</p>\n' % satz(y) for y in x.get('p', [])] + ['</section>\n']
            if n == 'lizenzen': z += ['<details><summary>%s</summary><pre>%s</pre></details>\n' % (f[:-4].replace('-', ' '), html.escape(lies(W, 'inhalt', 'lizenzen', f), quote=False)) for f in VOLL]
            p = os.path.join(nach, 'en', name + '.html') if en else os.path.join(nach, n + '.html'); os.makedirs(os.path.dirname(p), exist_ok=True)
            with io.open(p, 'w', encoding='utf-8', newline='\n') as f: f.write(KOPF % (s, html.escape(b['titel']), '../' if en else '', html.escape(b.get('h1') or b['titel']), ''.join(z)))

def pack_aus(b):
    roh = gzip.decompress(b); n, = struct.unpack_from('<i', roh); i = 4; l = []
    for _ in range(n): a, c = struct.unpack_from('<ii', roh, i); i += 8; l.append((roh[i:i + a].decode(), roh[i + a:i + a + c])); i += a + c
    return l
def pack_ein(l):
    aus = [struct.pack('<i', len(l))]
    for p, b in l: n = p.encode(); aus += [struct.pack('<ii', len(n), len(b)), n, b]
    s = io.BytesIO()
    with gzip.GzipFile(fileobj=s, mode='wb', compresslevel=9, mtime=0) as g: g.write(b''.join(aus))
    return s.getvalue()
def inhalt(l):
    """Aus dem gepackten Inhalt fliegt, was in der App nichts verloren hat"""
    aus = []
    for p, b in l:
        n = p.split('/')[-1]
        if p.startswith('lizenzen/') and n in NICHT: continue
        if p == 'daten/kauf.txt': b = b''.join(z + b'\n' for z in b.splitlines() if not re.match(rb'\xef\xbb\xbf|#|(kaffee|projekt|quellen|webseite)(_en)?=', z)) # nur Anbieter und Kontakt
        if p == 'daten/online.txt': continue # nur für das Programm auf dem Rechner
        if p.startswith('daten/en/worte/'): b = b''.join(z for z in b.splitlines(True) if b'Buy Me a Coffee' not in z)
        if p in ('lizenzen/Fremdteile.txt', 'lizenzen/Third-Party.txt'):
            t = b.decode('utf-8-sig').replace('\r', ''); t = '\n\n'.join(a for a in t.split('\n\n') if not a.startswith(WEG)); t, x = re.subn(r'(Webfassung im Browser\nSie|Web version in the browser\nIt)( [^.]*\.NET[^\n]*?Contributors\.)[^\n]*', lambda m: ('Grundlage\nOnnos Klavier' if m.group(1)[0:4] == 'Webf' and 'Sie' in m.group(1) else 'Underneath\nOnno’s Piano') + m.group(2), t)
            if x != 1: raise SystemExit(p + ': Absatz zur Webfassung sieht anders aus als erwartet')
            t = t.replace('liegen im Ordner „lizenzen“.', 'stehen unter „Mehr“, „Datenschutz und Kontakt“, „Lizenzen“.'); t = re.sub(r'are in the (folder “[^”]+”|“[^”]+” folder)\.', 'are under “More”, “Privacy and contact”, “Licences”.', t, count=1)
            b = t.encode()
        aus.append((p, b))
    return aus

def pruefe(nach, seite):
    schlecht = []; TEXT = ('.html', '.js', '.css', '.json', '.svg', '.txt', '.mjs', '.webmanifest', '.xml')
    spende = re.compile(r'buymeacoffee|ko-fi\.com|patreon\.com|paypal\.(me|com)', re.I); geheim = re.compile(r'sb_secret_|service_role|-----BEGIN|gh[pousr]_[A-Za-z0-9]{20}|github_pat_|AKIA[0-9A-Z]{16}|melde_[0-9a-f]{20}|AIza[0-9A-Za-z_-]{30}'); fremd = re.compile(r'''(?:\bsrc|\bsrcset|\bposter)\s*=\s*["']?(?:https?:)?//|\bimport\b[^;\n]{0,80}["'](?:https?:)?//|url\(\s*["']?(?:https?:)?//|<link[^>]+href=["']?(?:https?:)?//|importScripts\(\s*["']https?:''', re.I); anderes = re.compile(r'\b(Windows|Android|Google Play|Play Store|Microsoft|App Store|Linux|macOS)\b')
    def sieh(p, t):
        for w, r in (('Spendenlink', spende), ('Schlüssel', geheim), ('fremde Quelle', fremd)):
            for m in r.finditer(t): schlecht.append('%s: %s „%s“' % (p, w, t[max(0, m.start() - 20):m.end() + 40].replace('\n', ' ')))
        for m in re.finditer(r'eyJ[\w-]{10,}\.(eyJ[\w-]+)\.', t): # ein öffentlicher Schlüssel alter Art darf sein, jeder andere Ausweis nicht
            try: rolle = json.loads(base64.urlsafe_b64decode(m.group(1) + '=' * (-len(m.group(1)) % 4))).get('role')
            except ValueError: rolle = None
            if rolle != 'anon': schlecht.append(p + ': Ausweis im Klartext')
    def zeigt(p, t):
        for m in anderes.finditer(t): schlecht.append('%s: nennt „%s“: …%s…' % (p, m.group(0), t[max(0, m.start() - 40):m.end() + 40].replace('\n', ' ')))
    for o, _, l in os.walk(nach):
        for f in l:
            p = os.path.join(o, f); r = os.path.relpath(p, nach).replace('\\', '/')
            if f.endswith(TEXT): t = io.open(p, encoding='utf-8', errors='replace').read(); sieh(r, t); f.endswith('.html') and zeigt(r, re.sub(r'<pre>.*?</pre>|<script.*?</script>', '', t, flags=re.S))
            elif f.endswith(('.wasm', '.dll', '.dat')):
                b = open(p, 'rb').read()
                for k in (b'buymeacoffee', b'sb_secret_'):
                    if k in b or k.decode().encode('utf-16-le') in b: schlecht.append('%s: enthält %s' % (r, k.decode()))
    l = pack_aus(open(os.path.join(nach, 'spielen', 'inhalt.gz'), 'rb').read()); alles = dict(l); gilt = {}
    for d in ('daten/netz.txt', 'daten/app.txt'):
        for z in alles[d].decode('utf-8-sig').splitlines():
            t = z.split('\t')
            if len(t) > 2 and z[0] != '#': gilt[t[0]] = (d, t[1] + ' | ' + t[2])
    for k, (d, v) in gilt.items(): # was auf dem Bildschirm landet
        if re.search(r'\bBrowser\b|browser\b|neben der Adresse|address bar|[Ss]eite neu\b|reload the page', v): schlecht.append('worte-app.txt: fehlt für „%s“ (%s)' % (k, v))
        zeigt(d, v)
    for p, b in l:
        if p.endswith('.txt'):
            t = b.decode('utf-8', 'replace'); sieh('inhalt.gz/' + p, t)
            if p in ('lizenzen/Fremdteile.txt', 'lizenzen/Third-Party.txt') or p.startswith('daten/') and not p.startswith(('daten/en/worte/', 'daten/netz', 'daten/app')): zeigt('inhalt.gz/' + p, t)
            for m in re.finditer(r'github\.com/lonbirdfriend[^\s]*', t): schlecht.append('inhalt.gz/%s: %s' % (p, m.group(0)))
    e = os.path.join(nach, 'konto', 'einstellungen.json'); j = daten(e) if os.path.exists(e) else None
    if j and not re.match(r'sb_publishable_|eyJ', str(j.get('schluessel', ''))): schlecht.append('konto/einstellungen.json: kein öffentlicher Schlüssel')
    if not seite.startswith('https://') or seite.endswith('/'): schlecht.append('werte.json: seite muss mit https:// anfangen und ohne / enden')
    for n in ('spielen/index.html', 'spielen/onno.js', 'spielen/huelle.js', 'spielen/_framework/dotnet.js', 'konto/konto.js', 'klang/motor.js', 'huelle.json', 'schrift/outfit-regular.woff2', 'bild/onno-steht.svg'):
        if not os.path.exists(os.path.join(nach, *n.split('/'))): schlecht.append(n + ' fehlt')
    if re.search(r'zaehlung|canonical|_vercel', lies(os.path.join(nach, 'spielen', 'index.html'))): schlecht.append('spielen/index.html: Zählung oder Angaben für Suchmaschinen gehören nicht in die App')
    return schlecht, j

def groesse(p): return sum(os.path.getsize(os.path.join(o, f)) for o, _, l in os.walk(p) for f in l) / 1e6
def main():
    p = argparse.ArgumentParser(); p.add_argument('--von', default=os.path.join(W, 'fertig')); p.add_argument('--nach', default=os.path.join(A, 'web')); a = p.parse_args(); von, nach = os.path.abspath(a.von), os.path.abspath(a.nach)
    if not os.path.exists(os.path.join(von, 'spielen', '_framework')): raise SystemExit('%s ist kein fertiger Bau. Vorher: python netz/bau.py' % von)
    if os.path.isdir(nach) and os.listdir(nach) and not os.path.exists(os.path.join(nach, 'spielen')): raise SystemExit('%s ist nicht leer und kein früherer Bau' % nach)
    shutil.rmtree(nach, ignore_errors=True); os.makedirs(nach); w = daten(A, 'werte.json'); s = daten(W, 'webseite', 'werte.json')
    for o, nur in (('spielen', None), ('klang', None), ('konto', ('.js', '.css', '.json')), ('schrift', ('.woff2', '.txt'))):
        shutil.copytree(os.path.join(von, o), os.path.join(nach, o), ignore=lambda d, l, o=o, nur=nur: [f for f in l if os.path.isfile(os.path.join(d, f)) and (nur and not f.endswith(nur) or o == 'spielen' and f in ('konto-seite.html', 'hoeren.js', 'kontoseite.js', 'kontoseite.css', 'dienst.js', 'spielen.webmanifest'))])
    os.makedirs(os.path.join(nach, 'bild'))
    for f in ('onno-steht.svg', 'favicon.svg'): shutil.copyfile(os.path.join(von, 'bild', f), os.path.join(nach, 'bild', f))
    f = os.path.join(nach, 'spielen', 'index.html'); t = lies(f); t = re.sub(r'<title>[^<]*', '<title>Onnos Klavier', t); t = re.sub(r'<!-- netz -->.*?<!-- /netz -->\n?', '', t, flags=re.S); t = re.sub(r'<link rel="icon".*?rel="manifest"[^>]*>', '<link rel="icon" href="../bild/favicon.svg" type="image/svg+xml">', t); t = re.sub(r'<meta name="(description|mobile-web-app-capable|apple-mobile-web-app-[a-z-]+)"[^>]*>\n?', '', t); io.open(f, 'w', encoding='utf-8', newline='\n').write(t)
    f = os.path.join(nach, 'spielen', 'saetze.js'); t = re.sub(r'windows: "[^"\n]*"', "windows: ''", lies(f)); io.open(f, 'w', encoding='utf-8', newline='\n').write(t)
    f = os.path.join(nach, 'spielen', 'inhalt.gz'); l = inhalt(pack_aus(open(f, 'rb').read())); open(f, 'wb').write(pack_ein(l))
    rechtstexte(nach, s); io.open(os.path.join(nach, 'huelle.json'), 'w', encoding='utf-8', newline='\n').write(json.dumps(dict({k: w[k] for k in ('kennung', 'name', 'name_en', 'fassung', 'nummer', 'seite', 'schema')}, kontakt=s['impressum']['email']), ensure_ascii=False, indent=1) + '\n')
    schlecht, konto = pruefe(nach, w['seite'])
    for x in schlecht: print('NEIN   ' + x)
    print('%s: %.0f MB (Klänge %.0f, Programm %.0f, Inhalte %.0f), %d Dateien' % (nach, groesse(nach), groesse(os.path.join(nach, 'klang')), groesse(os.path.join(nach, 'spielen', '_framework')), groesse(os.path.join(nach, 'spielen')) - groesse(os.path.join(nach, 'spielen', '_framework')), sum(len(f) for _, _, f in os.walk(nach))))
    print('Konto: %s' % (', '.join(konto.get('wege', [])) if konto else 'nicht eingerichtet (KONTO_ADRESSE, KONTO_SCHLUESSEL, KONTO_WEGE beim Bau), die App läuft ohne Anmeldung'))
    if konto and 'google' in konto.get('wege', []) and 'apple' not in konto['wege']: print('Hinweis: „Mit Apple anmelden“ fehlt in KONTO_WEGE. Auf iPhone und iPad fällt Google darum weg')
    if not konto and os.environ.get('CI'): raise SystemExit('Ohne Kontoangaben hätte die App weder Anmeldung noch Board. KONTO_VON im Ablauf prüfen') # auf dem eigenen Rechner ist das zum Ausprobieren in Ordnung
    if schlecht: raise SystemExit('%d Einwände. So geht das nicht in die Läden' % len(schlecht))
if __name__ == '__main__':
    try: sys.stdout.reconfigure(encoding='utf-8')
    except AttributeError: pass
    main()
