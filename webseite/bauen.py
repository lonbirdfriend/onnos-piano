# -*- coding: utf-8 -*-
# Baut die Webseite aus vorlage/, texte/, werte.json und kurz.json. Python 3.6 oder neuer, nur Standardbibliothek.
#   python bauen.py                    baut in den Ordner dieser Datei
#   python bauen.py --ziel ../irgendwo   baut woandershin (zum Ansehen)
# Links zeigen auf Ordner (en/ statt en/index.html), zum Ansehen also einen kleinen Webserver nehmen: python -m http.server
import argparse, hashlib, html, json, os, re, secrets, shutil, sys
HIER = os.path.dirname(os.path.abspath(__file__))
def lies(*p):
    with open(os.path.join(HIER, *p), encoding='utf-8-sig') as f: return f.read()
def daten(*p): return json.loads(lies(*p))
class Knapp(dict):  # Werte als t.eins.zwei, fehlende sind ein Fehler
    def __getattr__(s, k):
        if k not in s: raise KeyError('Text oder Wert fehlt: ' + k)
        return pack(s[k])
def pack(x): return Knapp(x) if isinstance(x, dict) else [pack(y) for y in x] if isinstance(x, list) else x
class Roh(str): pass
def baue(vorlage, name, umgebung):
    """Kleine Vorlagensprache: {{ausdruck}} (maskiert), {!ausdruck!} (roh), {% if … %} {% elif … %} {% else %} {% for x in y %} {% end %} {% nimm datei %}"""
    while '{% nimm ' in vorlage: vorlage = re.sub(r'\{% nimm (\S+) %\}', lambda m: lies('vorlage', m.group(1)), vorlage)
    zeilen, tief = ['def _f(_a):'], 1
    for teil in re.split(r'(\{\{.*?\}\}|\{!.*?!\}|\{%.*?%\})', vorlage, flags=re.S):
        ein = '    ' * tief
        if teil.startswith('{{'): zeilen.append(ein + '_a(_esc(%s))' % teil[2:-2].strip())
        elif teil.startswith('{!'): zeilen.append(ein + '_a(str(%s))' % teil[2:-2].strip())
        elif teil.startswith('{%'):
            b = teil[2:-2].strip()
            if b == 'end': tief -= 1
            elif b == 'else' or b.startswith('elif '): zeilen.append('    ' * (tief - 1) + b + ':')
            elif re.match(r'(if|for) ', b): zeilen.append(ein + b + ':'); tief += 1; zeilen.append('    ' * tief + 'pass')
            else: zeilen.append(ein + b)
        elif teil: zeilen.append(ein + '_a(%r)' % teil)
    u = dict(umgebung); u['_esc'] = lambda x: x if isinstance(x, Roh) else html.escape(str(x), quote=True)
    try: exec(compile('\n'.join(zeilen), name, 'exec'), u); aus = []; u['_f'](aus.append)
    except Exception as e: raise SystemExit('%s: %s: %s' % (name, type(e).__name__, e))
    return re.sub(r'\n\s*\n+', '\n', ''.join(aus)).strip() + '\n'
SEITEN = {'': '', 'fragen.html': 'questions.html', 'keyboard.html': 'keyboard.html', 'impressum.html': 'legal.html', 'datenschutz.html': 'privacy.html', 'lizenzen.html': 'licences.html', 'regeln.html': 'rules.html', 'kosten.html': 'costs.html', 'laden.html': 'download.html', 'lieder.html': 'songs.html'}
QUELLEN = {'start': ('klang', 'start'), 'buehne': ('vogel', 'zeichner', 'planet', 'buehne')}  # werden in dieser Reihenfolge zu skript/start.js und skript/buehne.js
PFAD = {'start': "window.ONNO=JSON.parse((document.getElementById('onno-daten')||{}).textContent||'{}');\n", 'buehne': "self.ONNO=self.ONNO||{};ONNO.pfad=(function(){var m={};return function(s){return m[s]||(m[s]=new Path2D(s.replace(/^\\s*[Ff]\\s*[01]/,'')));};})();\n"}
LIEDER = ('8', '1', '6', '2', '9', '12', '10', '11', '3', '4', '5', '7')  # Reihenfolge der Ordner in inhalt/Lieder auf der Seite, leicht nach schwer
def liederliste(s, stufen):
    """Alle Lieder des Programms, nach Ordnern: Titel und Schwierigkeit in der Sprache der Seite"""
    d = os.path.join(HIER, '..', 'inhalt'); wort = {}
    def zeilen(*p):
        with open(os.path.join(d, 'daten', *p), encoding='utf8') as f: return f.read().split('\n')
    if s == 'en':
        for z in zeilen('en', 'worte', 'lieder.txt'):
            if '\t' in z and z[0] != '#': a, b = z.split('\t')[:2]; wort[a] = b
    def sag(x):
        if s == 'en' and x not in wort: raise SystemExit('en/worte/lieder.txt: „%s“ fehlt' % x)
        return wort.get(x, x)
    stufe = {z.split('|')[0]: z.split('|')[2] for z in zeilen('lieder.txt') if z.count('|') == 2}; aus = []; ordner = {o.split(' ', 1)[0]: o for o in os.listdir(os.path.join(d, 'Lieder'))}
    if set(ordner) != set(LIEDER): raise SystemExit('bauen.py: LIEDER passt nicht zu den Ordnern in inhalt/lieder')
    for k in LIEDER:
        l = [(sag(re.sub(r'^\d\d ', '', f[:-4])).replace(' - ', ': ', 1), stufen[stufe[f]]) for f in sorted(os.listdir(os.path.join(d, 'Lieder', ordner[k]))) if f.endswith('.mid')]
        aus.append((ordner[k].split(' ', 1)[1], sag(ordner[k].split(' ', 1)[1]), l if k == '8' else sorted(l, key=lambda x: x[0].lower())))
    return aus
def main():
    a = argparse.ArgumentParser(); a.add_argument('--ziel', default=HIER); a.add_argument('--probe', help='werte.json mit dieser JSON-Datei ergänzen'); a.add_argument('--ohne', default='', help='repo oder laden: dieser Verweis führt noch ins Leere und bleibt weg'); arg = a.parse_args(); ziel = os.path.abspath(arg.ziel)
    w = daten('werte.json')
    if arg.probe:
        with open(arg.probe, encoding='utf8') as f: w.update(json.load(f))
    ohne = arg.ohne.split(','); dom = w['domain'].rstrip('/') + '/'; geschrieben = []
    k = w['teekasse']; ziel_ab = lambda s: int(-(-s * (100 + k['puffer']) // ((100 - k['abzug']) * 10)) * 10)  # Ziel so hoch, dass nach Gebühren und mit Puffer genug ankommt
    k['seite'] = ziel_ab(k['adressen']); k['play'] = ziel_ab(k['adressen'] + k['google']); k['summe'] = k['adressen'] + k['google'] + k['apple']; k['store'] = ziel_ab(k['summe']); k['tasten'] = k['store'] // 10; w.update({'kasse_' + x: y for x, y in k.items()})
    laden = '' if 'laden' in ohne else w['download_adresse'] or (w['repo'].rstrip('/') + '/releases/latest/download/' + w['download_datei'] if w['repo'] else '')
    for x, d in (('mac', 'mac_datei'), ('linux', 'linux_datei'), ('linux_deb', 'linux_deb_datei')): w[x] = w['repo'].rstrip('/') + '/releases/latest/download/' + w[d] if w['repo'] and x not in ohne else ''
    w['laden'] = laden; w['zumladen'] = laden or w['mac'] or w['linux']; w['mac_fremd'] = w['mac'] and not w['mac_beglaubigt']
    if 'repo' in ohne: w['repo'] = ''
    def schreibe(pfad, text):
        p = os.path.join(ziel, *pfad.split('/')); os.makedirs(os.path.dirname(p), exist_ok=True)
        with open(p, 'w', encoding='utf-8', newline='\n') as f: f.write(text)
        geschrieben.append(pfad)
    if ziel != HIER:
        for o in ('stil', 'klang', 'bild', 'schrift'): shutil.rmtree(os.path.join(ziel, o), ignore_errors=True); shutil.copytree(os.path.join(HIER, o), os.path.join(ziel, o))
    # ---- Skript aus quelle/ zusammensetzen, ganze Kommentarzeilen fallen weg ----
    skript = {n: PFAD[n] + '\n'.join('\n'.join(z for z in lies('quelle', q + '.js').split('\n') if z.strip() and not z.strip().startswith('//')) for q in l) + '\n' for n, l in QUELLEN.items()}
    for n in skript: schreibe('skript/%s.js' % n, skript[n])
    welt = lies('quelle', 'welt.js').split('\n', 1)[1]; schreibe('skript/welt.js', welt)
    kasse = lies('quelle', 'kasse.js').split('\n', 1)[1]; schreibe('skript/kasse.js', kasse); zaehl = lies('quelle', 'zaehlung.js'); schreibe('skript/zaehlung.js', zaehl)
    marke = {'skript/zaehlung.js': hashlib.md5(zaehl.encode('utf8')).hexdigest()[:8], 'skript/kasse.js': hashlib.md5(kasse.encode('utf8')).hexdigest()[:8], 'skript/welt.js': hashlib.md5(welt.encode('utf8')).hexdigest()[:8], 'skript/start.js': hashlib.md5(skript['start'].encode('utf8')).hexdigest()[:8], 'skript/buehne.js': hashlib.md5(skript['buehne'].encode('utf8')).hexdigest()[:8], 'stil/seite.css': hashlib.md5(lies('stil', 'seite.css').encode('utf8')).hexdigest()[:8]}
    texte = {s: daten('texte', s + '.json') for s in ('de', 'en')}; nur = {s: daten('texte', 'seiten-%s.json' % s) for s in ('de', 'en')}
    adresse = {'de': {k: k for k in SEITEN}, 'en': {k: 'en/' + v for k, v in SEITEN.items()}}
    def umgebung(s, seite):
        t = pack(texte[s]); en = s == 'en'; wurzel = '../' * adresse[s][seite].count('/')
        def adr(k, sprache=s): return (wurzel + adresse[sprache][k]) or './'
        def fuell(x):
            r = {k: w[k + '_en'] if en and w.get(k + '_en') else v for k, v in w.items()}; r['geraete'] = ', '.join(w['getestete_keyboards']); return re.sub(r'(?<=[\d}]) (?=[€%])', '\u00a0', re.sub(r'\{(\w+)\}', lambda m: str(r[m.group(1)]), x))
        def wert(k):  # „impressum.name“
            if en and w.get(k + '_en'): return w[k + '_en']
            z = w
            for teil in k.split('.'): z = z.get(teil, '') if isinstance(z, dict) else ''
            return z
        def satz(x):  # Verweise als [Wort](ziel), Lücken als {?schluessel|was hier fehlt}
            x = html.escape(x, quote=False); x = re.sub(r'\{\?([\w.]+)\|([^}]*)\}', lambda m: html.escape(str(wert(m.group(1)))) if wert(m.group(1)) else '<mark>[' + m.group(2) + ']</mark>', x)
            x = re.sub(r'\{impressum\.(\w+)\}', lambda m: html.escape(w['impressum'].get(m.group(1) + '_en') if en and w['impressum'].get(m.group(1) + '_en') else w['impressum'][m.group(1)]), x)
            return re.sub(r'\[([^\]<>]+)\]\(([^)]+)\)', lambda m: '<a href="%s">%s</a>' % (m.group(2) if m.group(2).startswith(('http', 'mailto:')) else adr(m.group(2)), m.group(1)), fuell(x))
        def szene(nr, alt):  # fertiges Bild für alle ohne WebGL, quer und hochkant
            q = '%sbild/planet-%d' % (wurzel, nr); return '<picture class="rueckfall"><source media="(max-aspect-ratio: 23/20)" srcset="%s-hoch.webp"><img src="%s-quer.webp" alt="%s" width="1600" height="1000" loading="lazy"></picture>' % (q, q, html.escape(alt, quote=True))
        spielen = wurzel + (w['spielen_en'] if en else w['spielen']); bild = dom + 'bild/teilen-%s.jpg' % s
        def ld(x): return json.dumps(x, ensure_ascii=False).replace('</', '<\\/')
        haupt = {'@type': ['WebApplication', 'SoftwareApplication'], '@id': dom + '#programm', 'name': t.marke, 'description': fuell(t.beschreibung), 'url': dom + adresse[s][''], 'image': bild, 'screenshot': dom + 'bild/kino-lied-%s.webp' % s, 'applicationCategory': 'EducationalApplication', 'applicationSubCategory': 'Music', 'operatingSystem': ', '.join(['Web'] + [y for x, y in (('laden', 'Windows'), ('mac', 'macOS'), ('linux', 'Linux')) if w[x]]), 'browserRequirements': 'JavaScript, WebAssembly', 'softwareVersion': w['fassung'], 'inLanguage': ['de', 'en'], 'isAccessibleForFree': True, 'offers': {'@type': 'Offer', 'price': '0', 'priceCurrency': 'EUR'}}
        if laden: haupt['downloadUrl'] = laden
        if w['repo']: haupt['sameAs'] = [w['repo']]
        schema = ld({'@context': 'https://schema.org', '@graph': [{'@type': 'WebSite', '@id': dom + '#seite', 'name': t.marke, 'url': dom, 'inLanguage': ['de', 'en']}, haupt]})
        def frageschema(l): return ld({'@context': 'https://schema.org', '@type': 'FAQPage', 'inLanguage': s, 'mainEntity': [{'@type': 'Question', 'name': x['f'], 'acceptedAnswer': {'@type': 'Answer', 'text': re.sub(r'<[^>]+>', '', html.unescape(satz(x['a'])))}} for x in l]})
        return dict(t=t, w=pack(w), n=pack(nur[s]), s=s, andere='de' if en else 'en', wurzel=wurzel, seite=seite, adr=adr, fuell=fuell, satz=satz, hat=wert, szene=szene, spielen=spielen, laden=laden, schema=schema, frageschema=frageschema, dom=dom, adresse=adresse, marke=marke, json=json, enumerate=enumerate, kasse=pack(w['teekasse']))
    start, blatt = lies('vorlage', 'start.html'), lies('vorlage', 'blatt.html'); entwuerfe = set()
    for s in ('de', 'en'):
        schreibe(adresse[s][''] + 'index.html', baue(start, 'start.html', umgebung(s, '')))
        for k in SEITEN:
            if not k: continue
            n = k[:-5]; b = dict(nur[s][n]); u = umgebung(s, k); u['blattname'] = n
            if n == 'lieder': u['lieder'] = liederliste(s, b['stufen']); zahl = str(sum(len(x[2]) for x in u['lieder'])); b = {x: y.replace('{zahl}', zahl) if isinstance(y, str) else y for x, y in b.items()}
            if b.pop('entwurf', False):  # Rechtstexte bleiben als Entwurf markiert, solange darin noch eine Lücke ist
                u['b'] = pack(b)
                if '<mark>[' in baue(blatt, 'blatt.html', u): b['entwurf'] = True; entwuerfe.add(k)
            u['b'] = pack(b); schreibe(adresse[s][k], baue(blatt, 'blatt.html', u))
        t = texte[s]; schreibe('site.webmanifest' if s == 'de' else 'site-en.webmanifest', json.dumps({'name': t['marke'], 'short_name': 'Onno', 'lang': s, 'start_url': (w['spielen_en'] if s == 'en' else w['spielen']), 'scope': './', 'display': 'browser', 'background_color': '#0B1420', 'theme_color': '#0B1420', 'icons': [{'src': 'bild/icon-180.png', 'sizes': '180x180', 'type': 'image/png'}, {'src': 'bild/favicon.svg', 'sizes': 'any', 'type': 'image/svg+xml'}]}, ensure_ascii=False, indent=1) + '\n')
    # ---- Kurzadressen für Beiträge ----
    erlaubt = dict(utm_source='facebook instagram gruppe presse lehrer qr'.split(), utm_medium='anzeige beitrag reel story empfehlung'.split()); alle_ziele = set(list(adresse['de'].values()) + list(adresse['en'].values())); gesehen = set()
    def faul(k, was): raise SystemExit('kurz.json, Kennung „%s“: %s' % (k, was))
    if os.path.isdir(os.path.join(ziel, 'w')): shutil.rmtree(os.path.join(ziel, 'w'))  # wird unten ganz neu geschrieben, damit gelöschte Kennungen verschwinden
    for z in daten('kurz.json'):
        k = z.get('kennung', ''); wohin = z.get('ziel', '').lstrip('/')
        if not re.match(r'^[a-z0-9-]+$', k): faul(k, 'nur Kleinbuchstaben, Ziffern, Bindestrich')
        if k in gesehen: faul(k, 'gibt es doppelt')
        gesehen.add(k)
        if wohin not in alle_ziele or not z.get('ziel', '').startswith('/'): faul(k, 'Ziel %r gibt es nicht' % z.get('ziel'))
        if z.get('sprache') != ('en' if wohin.startswith('en/') else 'de'): faul(k, 'Sprache passt nicht zum Ziel')
        for f, l in erlaubt.items():
            if z.get(f) not in l: faul(k, '%s=%s ist nicht vorgesehen' % (f, z.get(f)))
        if not re.match(r'^20\d\d-\d\d-[a-z0-9-]+$', z.get('utm_campaign', '')) or not re.match(r'^[a-z0-9-]+$', z.get('utm_content', '')): faul(k, 'utm_campaign oder utm_content fehlt oder ist falsch geschrieben')
        x = z['sprache']; url = '../../' + wohin + '?' + '&'.join('%s=%s' % (f, z[f]) for f in ('utm_source', 'utm_medium', 'utm_campaign', 'utm_content')); t = texte[x]
        werte = dict(s=x, marke=t['marke'], kanon=dom + wohin, titel=html.escape(t['titel']), text=html.escape(re.sub(r'\{(\w+)\}', lambda m: str(w[m.group(1)]), t['beschreibung'])), bild=dom + 'bild/teilen-%s.jpg' % x, url=html.escape(url), weiter='On to Onno’s Piano' if x == 'en' else 'Weiter zu Onnos Klavier')
        schreibe('w/%s/index.html' % k, lies('vorlage', 'kurz.html') % werte)
    schreibe('404.html', lies('vorlage', '404.html'))
    # ---- Suchmaschinen ----
    schreibe('robots.txt', 'User-agent: *\nDisallow: /w/\n\nSitemap: %ssitemap.xml\n' % dom)
    orte = [(adresse['de'][x], adresse['en'][x]) for x in SEITEN if x not in entwuerfe]
    schreibe('sitemap.xml', '<?xml version="1.0" encoding="UTF-8"?>\n<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9" xmlns:xhtml="http://www.w3.org/1999/xhtml">\n' + ''.join('<url><loc>%s</loc><xhtml:link rel="alternate" hreflang="de" href="%s"/><xhtml:link rel="alternate" hreflang="en" href="%s"/><xhtml:link rel="alternate" hreflang="x-default" href="%s"/></url>\n' % (dom + h, dom + d, dom + e, dom + e) for d, e in orte for h in (d, e)) + '<url><loc>%s</loc></url>\n' % (dom + w['spielen'].split('?')[0]) + '</urlset>\n')
    # Schlüssel für IndexNow: nicht geheim, er liegt absichtlich öffentlich. Einmal erzeugt, bleibt er
    alt = [f for f in os.listdir(HIER) if re.match(r'^[0-9a-f]{32}\.txt$', f)]; s_ = alt[0][:-4] if alt else secrets.token_hex(16); schreibe(s_ + '.txt', s_)
    luecken = [x for x in ('repo', 'hoster', 'konto_anbieter', 'aufsicht', 'kaffee_adresse') if not w[x]] + ['impressum.' + x for x in ('name', 'strasse', 'ort', 'email') if not w['impressum'][x]] + (['domain'] if 'example.org' in w['domain'] else []) + ([] if laden else ['download_adresse (oder repo, bis dahin fehlt der Windows-Knopf)'])
    print('%d Dateien gebaut nach %s' % (len(geschrieben), ziel)); print('Noch leer in werte.json: ' + ', '.join(luecken) if luecken else 'Alle Werte gefüllt')
if __name__ == '__main__':
    try: sys.stdout.reconfigure(encoding='utf-8')
    except AttributeError: pass
    main()
