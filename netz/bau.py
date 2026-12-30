# -*- coding: utf-8 -*-
# Baut die ganze Webseite nach fertig/: Startseite, Webfassung, Klänge, Konto. Python 3.6 oder neuer, node und das .NET-SDK 10, sonst nichts.
#   python netz/bau.py               alles
#   AOT=1 python netz/bau.py         Programm vorübersetzt: läuft viel schneller, braucht einmal „dotnet workload install wasm-tools“ und beim Bauen länger
#   python netz/bau.py --ohne-programm   ohne dotnet, zum Prüfen von allem drumherum
import argparse, hashlib, json, os, shutil, subprocess, sys, time, urllib.error, urllib.request
W = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); N = os.path.join(W, 'netz')
def tu(was, *a, **k):
    ab = time.time(); print('--', was, flush=True); r = subprocess.call([str(x) for x in a], **k)
    if r: raise SystemExit('%s ist gescheitert (%d)' % (was, r))
    print('   %.0f s' % (time.time() - ab), flush=True)
def leg(von, nach, nur=None):
    """Legt die Dateien eines Ordners zu denen, die schon da sind. Zwei gleiche Namen mit verschiedenem Inhalt sind ein Fehler"""
    os.makedirs(nach, exist_ok=True)
    for f in sorted(os.listdir(von)):
        a, b = os.path.join(von, f), os.path.join(nach, f)
        if not os.path.isfile(a) or nur and not f.endswith(nur): continue
        if os.path.exists(b) and open(a, 'rb').read() != open(b, 'rb').read(): raise SystemExit('Gibt es doppelt: ' + b)
        shutil.copyfile(a, b)
def da(adresse):
    """Führt die Adresse für jedermann irgendwohin? Nur bei einem klaren Nein (404) bleibt der Verweis weg, bei Netzärger bleibt er stehen"""
    for i in range(3):
        try: urllib.request.urlopen(urllib.request.Request(adresse, method='HEAD', headers={'User-Agent': 'bau'}), timeout=20).close(); return True
        except urllib.error.HTTPError as e:
            if e.code in (404, 410): return False
        except (OSError, ValueError): pass
        time.sleep(1 + i)
    return True
def groesse(p): return sum(os.path.getsize(os.path.join(o, f)) for o, _, l in os.walk(p) for f in l) / 1e6
def kern(Z):
    """Trägt in dienst.js ein, welche Dateien zum Programm gehören, jede mit Prüfsumme. Damit liegt es offline immer als eine ganze Fassung im Browser"""
    l = {}
    for o, ordner, dateien in os.walk(Z):
        r = os.path.relpath(o, Z).replace(os.sep, '/')
        if r.split('/')[0] not in ('.', 'spielen', 'konto', 'klang') or r.startswith(('spielen/fern', 'klang/daten')): ordner[:] = []; continue
        for f in dateien if r != '.' else []:
            # hoeren.js und konto-seite.html gehören zu den Seiten Board und Konto, die Sprachtabellen für Chinesisch und Co. lädt nur, wer sie braucht
            if r == 'spielen' and f in ('dienst.js', 'hoeren.js', 'konto-seite.html', 'kontoseite.js', 'kontoseite.css') or f.startswith(('icudt_CJK', 'icudt_no_CJK')): continue
            l['/' + r + '/' + ('' if r == 'spielen' and f == 'index.html' else f)] = hashlib.sha256(open(os.path.join(o, f), 'rb').read()).hexdigest()[:16]
    d = os.path.join(Z, 'spielen', 'dienst.js'); t = open(d, encoding='utf-8').read()
    if t.count('const LISTE = null,') != 1: raise SystemExit('dienst.js: LISTE fehlt')
    open(d, 'w', encoding='utf-8', newline='\n').write(t.replace('const LISTE = null,', 'const LISTE = ' + json.dumps(l, sort_keys=True, ensure_ascii=False) + ',')); print('Offline-Kern: %d Dateien' % len(l))
def main():
    p = argparse.ArgumentParser(); p.add_argument('--ziel', default=os.path.join(W, 'fertig')); p.add_argument('--ohne-programm', action='store_true'); a = p.parse_args(); Z = os.path.abspath(a.ziel); py = sys.executable
    if os.path.isdir(Z) and os.listdir(Z) and not os.path.exists(os.path.join(Z, 'spielen')): raise SystemExit('%s ist nicht leer und kein früherer Bau' % Z)
    shutil.rmtree(Z, ignore_errors=True); os.makedirs(Z)
    # Solange das Projekt nicht öffentlich ist oder noch keine Fassung hat, bleiben die Verweise darauf weg. Danach kommen sie beim nächsten Bau von selbst
    w = json.load(open(os.path.join(W, 'webseite', 'werte.json'), encoding='utf-8')); laden = w['download_adresse'] or (w['repo'].rstrip('/') + '/releases/latest/download/' + w['download_datei'] if w['repo'] else '')
    ohne = [k for k, x in (('repo', w['repo']), ('laden', laden), *((x, w['repo'] and w['repo'].rstrip('/') + '/releases/latest/download/' + w[x + '_datei']) for x in ('mac', 'linux', 'linux_deb'))) if x and not da(x)]; print('Noch nicht erreichbar, Verweis bleibt weg: ' + ', '.join(ohne) if ohne else 'Verweise auf Projekt und Windows-Fassung führen zum Ziel')
    if 'laden' in ohne: laden = ''
    tu('Startseite', py, os.path.join(W, 'webseite', 'bauen.py'), '--ziel', Z, '--ohne', ','.join(ohne))
    S = os.path.join(Z, 'spielen'); leg(os.path.join(N, 'spielen'), S); leg(os.path.join(N, 'seite'), S, ('.js',)); leg(os.path.join(N, 'konto'), os.path.join(Z, 'konto'), ('.js', '.css')); leg(os.path.join(N, 'klang'), os.path.join(Z, 'klang'), ('.js',))
    # Für Suchmaschinen und die Zählung, nur auf der Webseite: app/bau.py nimmt alles zwischen den beiden Marken wieder heraus
    f = os.path.join(S, 'index.html'); t = open(f, encoding='utf-8').read(); m = '<link rel="icon"'; dom = w['domain'].rstrip('/')
    if t.count('\n' + m) != 1: raise SystemExit('spielen/index.html: Stelle für den Kopf fehlt')
    netz = '<!-- netz --><link rel="canonical" href="%s/spielen/"><meta property="og:type" content="website"><meta property="og:title" content="Onnos Klavier"><meta property="og:url" content="%s/spielen/"><meta property="og:image" content="%s/bild/teilen-de.jpg"><meta name="twitter:card" content="summary_large_image">%s<!-- /netz -->\n' % (dom, dom, dom, '<script src="../skript/zaehlung.js" defer></script>' if w['zaehlung'] else '')
    open(f, 'w', encoding='utf-8', newline='\n').write(t.replace(m, netz + m, 1))
    # Die Adresse des Windows-Programms steht nur in webseite/werte.json
    f = os.path.join(S, 'saetze.js'); t = open(f, encoding='utf-8').read()
    if t.count("fassung: '1.0'") != 2: raise SystemExit('saetze.js: fassung fehlt')
    t = t.replace("fassung: '1.0'", time.strftime("fassung: '1.0.%m%d.%H%M'", time.gmtime())) # Tag und Uhrzeit (UTC) des Baus, damit in „Problem melden“ steht, welche Fassung es war
    if t.count("windows: ''") != 2: raise SystemExit('saetze.js: windows fehlt')
    open(f, 'w', encoding='utf-8', newline='\n').write(t.replace("windows: ''", 'windows: ' + json.dumps(laden)))
    daten = os.path.join(N, 'klang', 'daten')
    if not os.path.exists(os.path.join(daten, 'verzeichnis.json')): tu('Klänge zerlegen', py, os.path.join(N, 'klang', 'klaenge.py'))
    leg(daten, os.path.join(Z, 'klang', 'daten')); tu('Inhalte packen', py, os.path.join(N, 'web', 'inhalt.py'), S, *(['ohneprojekt'] if 'repo' in ohne else []))
    tu('Konto', 'node', os.path.join(N, 'konto', 'bauen.mjs'), os.path.join(Z, 'konto'))
    if not a.ohne_programm:
        aus = os.path.join(W, 'netz', 'web', 'bin', 'fertig'); shutil.rmtree(aus, ignore_errors=True); tu('Programm', 'dotnet', 'publish', os.path.join(N, 'web', 'Onno.csproj'), '-c', 'Release', '-o', aus, '-nologo', '-v', 'q', *(['-p:AOT=1'] if os.environ.get('AOT') == '1' else []))
        f = next((os.path.join(o, '_framework') for o, d, _ in os.walk(aus) if '_framework' in d), None)
        if not f: raise SystemExit('dotnet publish hat keinen Ordner _framework hinterlassen')
        shutil.copytree(f, os.path.join(S, '_framework'), ignore=shutil.ignore_patterns('*.br', '*.gz', '*.pdb', '*.map', '*.symbols')) # Vercel packt selbst
    kern(Z); print('fertig: %s, %.0f MB, davon Klänge %.0f MB' % (Z, groesse(Z), groesse(os.path.join(Z, 'klang'))))
main()
