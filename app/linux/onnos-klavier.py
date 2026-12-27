#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Startet Onnos Klavier unter Linux: gibt den Ordner web/ auf 127.0.0.1 aus und öffnet dazu ein eigenes Fenster in einem Browser, der schon da ist. Nur Standardbibliothek.
# Der Spielstand hängt an der Adresse samt Port. Darum steht der Port fest, und ist er besetzt, gibt es eine Meldung statt eines anderen.
#   onnos-klavier [--browser firefox] [--liste] [--nur-server] [--port N] [--web ORDNER] [--fassung]
import argparse, json, os, re, select, shutil, signal, socket, socketserver, subprocess, sys, threading, time, urllib.parse, urllib.request
from http.server import BaseHTTPRequestHandler, HTTPServer

HIER = os.path.dirname(os.path.realpath(__file__)); DEUTSCH = next((os.environ[k] for k in ('LC_ALL', 'LC_MESSAGES', 'LANG') if os.environ.get(k)), '').lower().startswith('de')
WER = getattr(os, 'getuid', lambda: 0)(); PORT = 28437 + WER % 100 # jedes Benutzerkonto hat seinen eigenen, sonst stören sich zwei Angemeldete. Unter 32768 vergibt Linux von sich aus nichts
ZEIT = {'kontakt': 60, 'zu': 4, 'lose': 25, 'anmelden': 900} # Sekunden: bis sich die Seite meldet, nach dem letzten Fenster, dasselbe ohne eigenen Browserprozess, während jemand bei Google ist
SORTE = {'.html': 'text/html; charset=utf-8', '.js': 'text/javascript; charset=utf-8', '.mjs': 'text/javascript; charset=utf-8', '.css': 'text/css; charset=utf-8', '.json': 'application/json', '.txt': 'text/plain; charset=utf-8', '.svg': 'image/svg+xml', '.png': 'image/png', '.jpg': 'image/jpeg', '.webp': 'image/webp', '.ico': 'image/x-icon', '.wasm': 'application/wasm', '.woff2': 'font/woff2', '.ogg': 'audio/ogg', '.flac': 'audio/flac', '.gz': 'application/gzip'} # alles andere (sf3, bin …) sind Bytes
UMWEG = {'/konto': '/spielen/konto-seite.html', '/board': '/spielen/konto-seite.html', '/konto/zurueck': '/spielen/konto-seite.html'} # wie „rewrites“ in vercel.json
def satz(de, en): return de if DEUTSCH else en
def daten_heim(): return os.environ.get('XDG_DATA_HOME') or os.path.join(os.path.expanduser('~'), '.local', 'share')
def eigenes(): return os.path.join(daten_heim(), 'onnos-klavier')

def melde(text):
    """Als Fenster, wenn es geht, und immer in die Konsole"""
    print(text, file=sys.stderr, flush=True); name = satz('Onnos Klavier', 'Onno’s Piano')
    if not (os.environ.get('DISPLAY') or os.environ.get('WAYLAND_DISPLAY')): return
    for b in (['zenity', '--error', '--title', name, '--text', text], ['kdialog', '--title', name, '--error', text], ['notify-send', '-a', name, '-i', 'onnos-klavier', name, text], ['xmessage', '-center', text]):
        try:
            if shutil.which(b[0]) and subprocess.call(b, stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL) in ((0,) if b[0] == 'notify-send' else (0, 1)): return # 1: weggeklickt
        except OSError: pass

# ---------- Ausgabe der Seite ----------
class Server(socketserver.ThreadingMixIn, HTTPServer):
    daemon_threads = True; block_on_close = False; request_queue_size = 64; allow_reuse_address = os.name != 'nt' # unter Windows hieße das: zwei zugleich
    def __init__(s, port, web):
        s.web = os.path.realpath(web); s.dateien = {}
        with open(os.path.join(s.web, 'linux.json'), encoding='utf-8') as f: s.angaben = json.load(f)
        s.kopf = [tuple(k) for k in s.angaben['kopf']] + [('Cross-Origin-Resource-Policy', 'same-origin')]
        # Nur was beim Start im Ordner lag, wird ausgegeben. Mit einer Adresse kommt so niemand woandershin
        for o, _, l in os.walk(s.web):
            for f in l:
                p = os.path.join(o, f)
                if not os.path.islink(p): s.dateien['/' + os.path.relpath(p, s.web).replace(os.sep, '/')] = p
        if '/spielen/index.html' not in s.dateien: raise ValueError('spielen/index.html')
        s.offen = 0; s.schloss = threading.Lock(); s.letzter = time.monotonic(); s.frist = 0; s.gemeldet = threading.Event(); s.ende = threading.Event(); s.browser = ''; s.host = '127.0.0.1:%d' % port
        HTTPServer.__init__(s, ('127.0.0.1', port), Antwort)
    def server_bind(s): socketserver.TCPServer.server_bind(s); s.server_name, s.server_port = s.server_address[:2] # ohne Namensauflösung, die dauert ohne Netz manchmal lange
    def handle_error(s, anfrage, wer): # Ein zugeklapptes Fenster ist kein Fehler
        if not isinstance(sys.exc_info()[1], (ConnectionError, socket.timeout)): HTTPServer.handle_error(s, anfrage, wer)

class Antwort(BaseHTTPRequestHandler):
    protocol_version = 'HTTP/1.1'; timeout = 90
    def version_string(s): return 'Onno'
    def log_message(s, *a): pass
    def gib(s, art, kopf=(), inhalt=b'', lang=None):
        s.send_response(art); da = {k.lower() for k, _ in kopf}
        for k, v in [x for x in s.server.kopf if x[0].lower() not in da] + list(kopf): s.send_header(k, v)
        if art not in (204, 304): s.send_header('Content-Length', str(len(inhalt) if lang is None else lang))
        if s.close_connection: s.send_header('Connection', 'close')
        s.end_headers()
        if inhalt and s.command != 'HEAD': s.wfile.write(inhalt)
    def nein(s, art, wort, *kopf): s.close_connection = True; s.gib(art, [('Content-Type', 'text/plain; charset=utf-8'), ('Cache-Control', 'no-store')] + list(kopf), wort.encode())
    def send_error(s, code, message=None, explain=None): s.request_version = 'HTTP/1.1'; s.nein(int(code), 'geht nicht') # was http.server von sich aus ablehnt
    def nur_lesen(s): s.nein(405, 'nur lesen', ('Allow', 'GET, HEAD'))
    do_POST = do_PUT = do_DELETE = do_PATCH = do_OPTIONS = do_TRACE = do_CONNECT = nur_lesen
    def do_HEAD(s): s.do_GET()
    def do_GET(s):
        # Fremder Name, der auf 127.0.0.1 zeigt (DNS-Rebinding), und Zugriffe von anderen Seiten aus. Hierher verlinken darf jeder, sonst käme niemand von Google zurück
        if s.headers.get_all('Host') != [s.server.host]: return s.nein(421, 'falscher Name')
        if s.headers.get('Sec-Fetch-Site') in ('cross-site', 'same-site') and (s.headers.get('Sec-Fetch-Mode') != 'navigate' or s.path.startswith('/lebt')): return s.nein(403, 'nicht von hier')
        if s.headers.get('Content-Length', '0') != '0' or s.headers.get('Transfer-Encoding'): return s.nein(400, 'ohne Inhalt bitte')
        s.server.letzter = time.monotonic(); weg, _, frage = s.path.partition('?')
        try: weg = urllib.parse.unquote(weg, errors='strict')
        except UnicodeDecodeError: return s.nein(404, 'gibt es nicht')
        if weg == '/lebt' or weg.startswith('/lebt/'): return s.leben(weg)
        d = s.server.dateien; weg = UMWEG.get(weg, weg); weg += 'index.html' if weg.endswith('/') else ''; p = d.get(weg)
        if not p:
            if weg + '/index.html' in d: return s.gib(302, [('Location', weg + '/')]) # nur Ordner, die es gibt, also nie eine fremde Adresse
            return s.nein(404, 'gibt es nicht')
        try: f = open(p, 'rb')
        except OSError: return s.nein(404, 'gibt es nicht')
        with f:
            st = os.fstat(f.fileno()); marke = '"%s-%x-%x"' % (s.server.angaben['stand'], st.st_size, int(st.st_mtime)); kopf = [('ETag', marke), ('Cache-Control', 'no-cache')] # jedes Mal nachfragen kostet hier nichts, und nach einer neuen Fassung passt alles zusammen
            if weg.startswith('/konto/') or weg == '/spielen/konto-seite.html': kopf.append(('Referrer-Policy', 'no-referrer'))
            if s.headers.get('If-None-Match') == marke: return s.gib(304, kopf)
            s.gib(200, kopf + [('Content-Type', SORTE.get(os.path.splitext(p)[1].lower(), 'application/octet-stream'))], lang=st.st_size)
            if s.command != 'HEAD': shutil.copyfileobj(f, s.wfile, 262144)
    def leben(s, weg):
        """/lebt bleibt offen, solange ein Fenster da ist. So merkt der Starter, wann Schluss ist, auch nach dem Ruhezustand: Gezählt wird nichts, die Leitung ist da oder nicht"""
        v = s.server; kopf = [('Cache-Control', 'no-store')]
        if weg == '/lebt/wer': return s.gib(200, kopf + [('Content-Type', 'application/json')], json.dumps({'onno': v.angaben['fassung'], 'browser': v.browser, 'offen': v.offen}).encode())
        if weg in ('/lebt/anmelden', '/lebt/ende'): # Den eigenen Kopf kann eine fremde Seite nicht mitschicken
            if s.headers.get('X-Onno') != '1': return s.nein(403, 'nicht von hier')
            if weg == '/lebt/ende': v.ende.set()
            else: v.frist = time.monotonic() + ZEIT['anmelden']
            return s.gib(204, kopf)
        if weg != '/lebt' or s.command == 'HEAD' or v.offen > 40: return s.nein(404, 'gibt es nicht')
        s.close_connection = True; s.send_response(200)
        for k, w in v.kopf + kopf + [('Content-Type', 'text/event-stream'), ('Connection', 'close')]: s.send_header(k, w)
        s.end_headers()
        with v.schloss: v.offen += 1
        v.frist = 0; v.gemeldet.set()
        try:
            while True:
                s.wfile.write(b': da\n\n'); s.wfile.flush()
                if select.select([s.connection], [], [], 20)[0] and not s.connection.recv(4096): break
        except OSError: pass
        finally:
            v.letzter = time.monotonic()
            with v.schloss: v.offen -= 1

# ---------- Browser ----------
CHROM = [('chrome', ('google-chrome-stable', 'google-chrome')), ('chromium', ('chromium', 'chromium-browser')), ('edge', ('microsoft-edge-stable', 'microsoft-edge')), ('brave', ('brave-browser', 'brave-browser-stable', 'brave')), ('vivaldi', ('vivaldi-stable', 'vivaldi'))]
FLATPAK = [('chrome', 'com.google.Chrome'), ('chromium', 'org.chromium.Chromium'), ('edge', 'com.microsoft.Edge'), ('brave', 'com.brave.Browser'), ('vivaldi', 'com.vivaldi.Vivaldi')]
FUCHS = '''// Von Onnos Klavier: keine Begrüßung, kein „Standardbrowser?“, Ton ohne Nachfrage. Gilt nur für dieses eine Profil
user_pref("browser.aboutwelcome.enabled", false);
user_pref("browser.startup.homepage_override.mstone", "ignore");
user_pref("browser.shell.checkDefaultBrowser", false);
user_pref("datareporting.policy.dataSubmissionEnabled", false);
user_pref("datareporting.policy.firstRunURL", "");
user_pref("media.autoplay.default", 0);
'''
def snap_name(p):
    """Ist es ein Snap? Unter Ubuntu ist /usr/bin/chromium-browser oder firefox nur ein kleines Skript, das eins aufruft"""
    if p.startswith('/snap/bin/'): return os.path.basename(p).split('.')[0]
    try:
        if os.path.getsize(p) > 20000: return None
        with open(p, 'rb') as f: m = re.search(rb'/snap/bin/([\w-]+)', f.read())
        return m.group(1).decode() if m else None
    except OSError: return None
def finde():
    """Alle Wege zu einem Fenster, der beste zuerst: [(Name, Befehl, Ordner für den Spielstand oder None, Art)]. Jeder Browser bekommt ein eigenes Profil: Wer im normalen Browser den Verlauf leert, verliert hier nichts.
    Flatpak und Snap dürfen nicht nach ~/.local/share, ihr Profil liegt in ihrem eigenen Bereich. Sie sind stärker eingesperrt und kommen darum später dran"""
    heim = os.path.expanduser('~'); fp = shutil.which('flatpak'); lager = [os.path.join(daten_heim(), 'flatpak', 'app'), '/var/lib/flatpak/app']; alle = []
    for art, namen, kennungen in (('chrom', CHROM, FLATPAK), ('fuchs', [('firefox', ('firefox', 'firefox-esr'))], [('firefox', 'org.mozilla.firefox')])):
        fest, snaps = [], []
        for name, l in namen:
            for p in filter(None, [shutil.which(n) for n in l] + ['/snap/bin/' + n for n in l if os.path.exists('/snap/bin/' + n)]): # /snap/bin steht nicht immer im PATH
                s = snap_name(p)
                if s: snaps.append((name + '-snap', [p], os.path.join(heim, 'snap', s, 'common', 'onnos-klavier'), art))
                else: fest.append((name, [p], os.path.join(eigenes(), name), art))
        alle += fest + [(n + '-flatpak', [fp, 'run', k], os.path.join(heim, '.var', 'app', k, 'data', 'onnos-klavier'), art) for n, k in kennungen if fp and any(os.path.isdir(os.path.join(o, k)) for o in lager)] + snaps
    alle += [(n, [shutil.which(n)], None, 'lose') for n in ('xdg-open', 'x-www-browser', 'sensible-browser') if shutil.which(n)]
    da = set(); return [w for w in alle if not (w[0] in da or da.add(w[0]))]
def merk(): return os.path.join(eigenes(), 'browser.txt')
def gemerkt():
    try:
        with open(merk(), encoding='utf-8') as f: return f.read().strip()
    except (OSError, ValueError): return ''
def merke(name):
    try:
        os.makedirs(eigenes(), mode=0o700, exist_ok=True)
        with open(merk() + '.neu', 'w', encoding='utf-8') as f: f.write(name + '\n')
        os.replace(merk() + '.neu', merk())
    except OSError as e: print(e, file=sys.stderr)
def oeffne(weg, adresse):
    """-> Prozess oder None"""
    name, befehl, ordner, art = weg
    try:
        if ordner: os.makedirs(ordner, mode=0o700, exist_ok=True)
        # Ohne „autoplay-policy“ bliebe es stumm, wenn jemand nur am Keyboard spielt und nie klickt. „disable-background-mode“: Nach dem letzten Fenster ist der Browser wirklich aus
        if art == 'chrom': befehl = befehl + ['--app=' + adresse, '--user-data-dir=' + ordner, '--class=onnos-klavier', '--no-first-run', '--no-default-browser-check', '--disable-background-mode', '--autoplay-policy=no-user-gesture-required', '--window-size=1280,800']
        elif art == 'fuchs':
            with open(os.path.join(ordner, 'user.js'), 'w', encoding='utf-8') as f: f.write(FUCHS)
            befehl = befehl + ['--profile', ordner, '--new-window', adresse]
        else: befehl = befehl + [adresse]
        return subprocess.Popen(befehl, stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, cwd=os.path.expanduser('~'), start_new_session=True)
    except OSError as e: print('%s: %s' % (name, e), file=sys.stderr); return None

# ---------- Ablauf ----------
def besitzer(port):
    """Benutzernummer dessen, der auf dem Port horcht. None: nicht zu erfahren"""
    try:
        with open('/proc/net/tcp') as f:
            for t in (z.split() for z in f.readlines()[1:]):
                if t[1] == '0100007F:%04X' % port and t[3] == '0A': return int(t[7])
    except (OSError, IndexError, ValueError): pass
    return None
def laeuft(port):
    """Antwortet dort schon ein Onno, und zwar deiner? -> seine Angaben oder None"""
    if besitzer(port) not in (None, WER): return None
    try:
        with urllib.request.build_opener(urllib.request.ProxyHandler({})).open('http://127.0.0.1:%d/lebt/wer' % port, timeout=3) as r: j = json.loads(r.read(2000).decode())
        return j if isinstance(j, dict) and 'onno' in j else None
    except Exception: return None # was da antwortet, kann alles Mögliche sein
def haenge(port, web):
    """(Server, None): frei. (None, Angaben): Onno läuft schon. (None, None): Etwas anderes hat den Port"""
    for _ in range(10):
        try: return Server(port, web), None
        except OSError as e:
            if e.filename: raise # eine Datei fehlt, am Port liegt es nicht
            j = laeuft(port)
            if j: return None, j
        time.sleep(.3) # vielleicht macht der von eben gerade zu
    return None, None

def warte(v, kind, ab):
    """Bis zum letzten Fenster. kind: der Browserprozess. Hat er nur kurz gelebt, war er ein Türöffner (xdg-open), dann zählt allein die offene Leitung"""
    dauer = 0
    while True:
        time.sleep(.25); jetzt = time.monotonic(); lebt = kind.poll() is None
        if lebt: dauer = jetzt - ab
        if v.ende.is_set():
            if not lebt: return
            v.ende.clear(); kind.terminate() # Chrome und Firefox räumen dabei auf wie beim Schließen
        if lebt or v.offen: continue
        if jetzt - v.letzter > ZEIT['zu'] and dauer > 5 or jetzt - v.letzter > ZEIT['lose'] and jetzt > v.frist: return

def keiner(): return satz('Onnos Klavier braucht einen Browser für sein Fenster, und hier geht keiner auf.\n\nAm besten klappt es mit Chromium oder Google Chrome, denn die erkennen auch ein angestecktes Keyboard. Installier einen davon und starte Onno noch einmal.', 'Onno’s Piano needs a browser for its window, and none here would open.\n\nChromium or Google Chrome work best, because they also recognise a connected keyboard. Install one of them and start Onno again.')
def fertig(*_): raise KeyboardInterrupt

def main(arg=None):
    p = argparse.ArgumentParser(prog='onnos-klavier', description=satz('Onnos Klavier: Klavier lernen, kostenlos.', 'Onno’s Piano: learn the piano, free of charge.'))
    p.add_argument('--browser', help=satz('ein Name aus --liste, zum Beispiel firefox', 'a name from --liste, for example firefox')); p.add_argument('--liste', action='store_true', help=satz('zeigt die gefundenen Browser', 'shows the browsers found')); p.add_argument('--nur-server', action='store_true', help=satz('öffnet kein Fenster, läuft bis Strg+C', 'opens no window, runs until Ctrl+C'))
    p.add_argument('--port', type=int, default=PORT, help=satz('nur zum Ausprobieren: Unter einem anderen Port liegt ein anderer Spielstand', 'for testing only: a different port has its own saved progress')); p.add_argument('--web', default=os.path.join(HIER, 'web'), help=argparse.SUPPRESS); p.add_argument('--fassung', '--version', action='store_true', help=satz('zeigt die Fassung', 'shows the version')); a = p.parse_args(arg)
    wege = finde()
    if a.liste: print('\n'.join('%-18s %s' % (w[0], ' '.join(w[1])) for w in wege)); return 0
    try:
        if a.fassung:
            with open(os.path.join(a.web, 'linux.json'), encoding='utf-8') as f: print(json.load(f)['fassung']); return 0
        v, da = haenge(a.port, a.web)
    except (OSError, ValueError, KeyError) as e: melde(satz('Onnos Klavier ist nicht vollständig (%s). Bitte noch einmal installieren.', 'Onno’s Piano is incomplete (%s). Please install it again.') % e); return 1
    if not v and not da: melde(satz('Onnos Klavier kann nicht starten: Ein anderes Programm benutzt gerade den Port %d.\n\nDein Spielstand gehört zu diesem Port, darum weicht Onno nicht aus. Beende das andere Programm oder starte den Computer neu.', 'Onno’s Piano can’t start: another program is using port %d.\n\nYour progress belongs to that port, so Onno won’t move to a different one. Close the other program or restart the computer.') % a.port); return 1
    if a.nur_server and da: print(satz('Onno läuft schon.', 'Onno is already running.')); return 0
    for s in ('SIGTERM', 'SIGHUP'):
        if hasattr(signal, s): signal.signal(getattr(signal, s), fertig)
    adresse = 'http://127.0.0.1:%d/spielen/' % a.port; wunsch = a.browser or (da or {}).get('browser') or gemerkt(); erste = [w for w in wege if w[0] == wunsch]; kind = None
    if a.browser and not erste: melde(satz('Den Browser „%s“ finde ich nicht. Da sind: %s', 'I can’t find the browser “%s”. Available: %s') % (a.browser, ', '.join(w[0] for w in wege) or '-')); return 1
    wege = erste + ([] if a.browser else [w for w in wege if w not in erste]) # immer derselbe, denn in jedem liegt ein eigener Spielstand
    try:
        if da: # läuft schon: nur ein neues Fenster
            for w in erste or wege: # nie ausweichen, der andere Browser hätte einen anderen Spielstand
                ab = time.monotonic(); kind = oeffne(w, adresse)
                while kind and time.monotonic() - ab < 10 and (laeuft(a.port) or da).get('offen', 0) <= da.get('offen', 0):
                    if kind.poll() and time.monotonic() - ab > 3: kind = None
                    time.sleep(.2)
                if kind: return 0
            melde(satz('Onnos Klavier läuft schon, nur ein weiteres Fenster geht gerade nicht auf.', 'Onno’s Piano is already running, but another window won’t open at the moment.')); return 1
        threading.Thread(target=v.serve_forever, kwargs={'poll_interval': .5}, daemon=True).start()
        if a.nur_server:
            print(adresse, flush=True)
            while True: time.sleep(3600)
        for w in wege:
            v.browser = w[0]; ab = time.monotonic(); kind = oeffne(w, adresse)
            if not kind: continue
            while not v.gemeldet.wait(.2) and time.monotonic() - ab < ZEIT['kontakt']:
                if kind.poll() and not v.gemeldet.wait(2): break # mit Fehler ausgestiegen: der nächste bitte
            if v.gemeldet.is_set() and not a.browser and w[0] != gemerkt(): merke(w[0])
            if v.gemeldet.is_set() or kind.poll() is None: warte(v, kind, ab); return 0 # Fenster da, nur die Seite meldet sich nicht: Zumachen wäre unhöflich
        melde(keiner()); return 1
    except KeyboardInterrupt:
        if v and kind and kind.poll() is None: kind.terminate()
        return 0
    finally:
        if v: v.server_close()
if __name__ == '__main__': sys.exit(main())
