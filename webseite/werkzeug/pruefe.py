# -*- coding: utf-8 -*-
# Prüft das gebaute Ergebnis: python werkzeug/pruefe.py [ordner]   Kurzadressen, Verweise, Anker, Bilder, fremde Quellen, Platzhalterreste
import html, io, json, os, re, sys
from urllib.parse import urlsplit, unquote, parse_qs
HIER = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); W = os.path.abspath(sys.argv[1] if len(sys.argv) > 1 else HIER); sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf8'); faul = []
def lies(p):
    with open(p, encoding='utf8') as f: return f.read()
seiten = [os.path.join(o, d) for o, x, l in os.walk(W) for d in l if d.endswith('.html') and d != '404.html' and not {'vorlage', 'werkzeug', 'spielen', 'entwurf'} & set(os.path.relpath(o, W).split(os.sep))]
def ziel(seite, v): u = urlsplit(html.unescape(v)); p = os.path.normpath(os.path.join(os.path.dirname(seite), unquote(u.path))) if u.path else seite; return (os.path.join(p, 'index.html') if os.path.isdir(p) else p), u
sperr = os.path.join(HIER, '..', 'arbeit', 'sperrliste.txt'); verboten = re.compile('|'.join(z.strip() for z in lies(sperr).splitlines() if z.strip() and z[0] != '#'), re.I) if os.path.exists(sperr) else None  # Namen, die hier nicht stehen sollen
werte = json.loads(lies(os.path.join(HIER, 'werte.json'))); eigen = [x for x in list(werte['impressum'].values()) + [werte['domain'], werte['repo']] if x]
n = spiel = 0
for s in seiten:
    t = lies(s); k = os.path.relpath(s, W)
    r = t
    for x in eigen: r = r.replace(html.escape(x), '')
    if verboten and verboten.search(r): faul.append(k + ': Wort aus der Sperrliste')
    for r in re.findall(r'\{\{|\{%|\{!|\{\w+\}', re.sub(r'<script.*?</script>|data-(?:maus|worte)="[^"]*"', '', t, flags=re.S)): faul.append(k + ': Platzhalterrest ' + r)
    if '<img alt' in t or re.search(r'<img(?![^>]*\bsrc="[^"]+")', t): faul.append(k + ': Bild ohne Quelle')
    if len(re.findall('<h1', t)) != (0 if k.startswith('w' + os.sep) else 1): faul.append(k + ': Zahl der h1')
    for a, v in re.findall(r'\b(href|src)="([^"]*)"', t):
        if re.match(r'(https?:|mailto:)', v):
            if a == 'src' or re.search(r'<link rel="(?:stylesheet|icon|preload)[^>]*' + re.escape(v), t): faul.append(k + ': lädt von fremd ' + v)
            continue
        n += 1; p, u = ziel(s, v)
        if os.path.relpath(p, W).split(os.sep)[0] in ('spielen', 'board', 'konto'): spiel += 1; continue  # das Programm im Browser wird anderswo gebaut
        if not os.path.isfile(p): faul.append('%s: toter Verweis %s' % (k, v)); continue
        if u.fragment and p.endswith('.html') and 'id="%s"' % u.fragment not in lies(p): faul.append('%s: Anker fehlt %s' % (k, v))
    for v in re.findall(r'(?:srcset|data-bild)="([^"]*)"', t):
        if not os.path.isfile(ziel(s, v)[0]): faul.append('%s: Bild fehlt %s' % (k, v))
    for x in re.findall(r'<script type="application/ld\+json">(.*?)</script>', t, flags=re.S): json.loads(x)
    if not k.startswith('w' + os.sep):
        for muster, was in ((r'<title>([^<]+)</title>', 'Titel'), (r'<meta name="description" content="([^"]+)"', 'Beschreibung'), (r'<link rel="canonical" href="(http[^"]+)"', 'canonical')):
            if len(re.findall(muster, t)) != 1: faul.append(k + ': ' + was + ' fehlt')
kurz = json.loads(lies(os.path.join(HIER, 'kurz.json'))); gut = 0
for z in kurz:
    p = os.path.join(W, 'w', z['kennung'], 'index.html'); vor = len(faul)
    if not os.path.isfile(p): faul.append('w/%s fehlt' % z['kennung']); continue
    m = re.search(r'content="0;url=([^"]+)"', lies(p)); q, u = ziel(p, m.group(1)); soll = os.path.normpath(os.path.join(W, z['ziel'].lstrip('/'), '' if z['ziel'].endswith('.html') else 'index.html'))
    if q != soll or not os.path.isfile(q): faul.append('w/%s landet auf %s' % (z['kennung'], q)); continue
    if not re.search(r'<html lang="%s"' % z['sprache'], lies(q)): faul.append('w/%s: falsche Sprache' % z['kennung'])
    if {x: v[0] for x, v in parse_qs(u.query).items()} != {x: z[x] for x in ('utm_source', 'utm_medium', 'utm_campaign', 'utm_content')}: faul.append('w/%s: utm unvollständig' % z['kennung'])
    gut += len(faul) == vor
print('%d Seiten, %d eigene Verweise geprüft (dazu %d auf spielen/), %d von %d Kurzadressen in Ordnung' % (len(seiten), n, spiel, gut, len(kurz))); print('\n'.join(faul) if faul else 'keine Fehler'); sys.exit(bool(faul))
