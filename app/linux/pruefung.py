#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Prüft den Starter ohne echten Browser: Ausgabe der Seite, Angriffe darauf, und mit nachgemachten Browsern alle Wege vom Start bis zum Beenden. Nur Standardbibliothek
#   python3 app/linux/pruefung.py                      nur der Starter, mit einer winzigen Seite. Unter Windows nur die Ausgabe
#   python3 app/linux/pruefung.py ausgabe/linux        dazu die fertigen Pakete: auspacken, einrichten, starten, entfernen, .deb. Dafür nicht als root
import hashlib, http.client, importlib.util, json, os, re, shutil, signal, socket, subprocess, sys, tarfile, tempfile, threading, time
L = os.path.dirname(os.path.abspath(__file__)); LINUX = sys.platform.startswith('linux'); gut = schlecht = 0; sys.dont_write_bytecode = True
def ok(was, x, mehr=''):
    global gut, schlecht
    if x: gut += 1
    else: schlecht += 1
    print(('ok      ' if x else 'FEHLER  ') + was + ('' if x else '  ' + str(mehr)[:300]), flush=True)
def schreib(p, t, modus=0o644):
    os.makedirs(os.path.dirname(p), exist_ok=True)
    with open(p, 'wb') as f: f.write(t if isinstance(t, bytes) else t.encode())
    os.chmod(p, modus)
def frei(): s = socket.socket(); s.bind(('127.0.0.1', 0)); n = s.getsockname()[1]; s.close(); return n
def bis(f, sek=15):
    ab = time.time()
    while time.time() - ab < sek:
        x = f()
        if x: return x
        time.sleep(.1)
    return f()
def frage(port, weg, art='GET', kopf=None, host=None):
    v = http.client.HTTPConnection('127.0.0.1', port, timeout=8); v.putrequest(art, weg, skip_host=True, skip_accept_encoding=True); v.putheader('Host', host or '127.0.0.1:%d' % port)
    for k, w in (kopf or {}).items(): v.putheader(k, w)
    v.endheaders(); r = v.getresponse(); b = r.read(); v.close(); return r.status, dict((k.lower(), w) for k, w in r.getheaders()), b
def roh(port, t):
    s = socket.create_connection(('127.0.0.1', port), 8); s.sendall(t); b = b''
    try:
        while True:
            x = s.recv(65536)
            if not x: break
            b += x
    except OSError: pass
    s.close(); return b

def mini(web):
    kopf = [[k['key'], k['value']] for b in json.load(open(os.path.join(L, '..', '..', 'vercel.json'), encoding='utf-8'))['headers'] if b['source'] == '/(.*)' and 'has' not in b for k in b['headers']]
    for n, t in {'index.html': 'ende', 'spielen/index.html': '<title>Onno</title>', 'spielen/konto-seite.html': 'konto', 'spielen/onno.js': '1', 'spielen/_framework/a.wasm': b'\0asm', 'klang/daten/a.bin': b'123', 'schrift/a.woff2': b'w', 'bild/a.webp': b'b', 'a.mjs': '1', 'inhalt.gz': b'\x1f\x8b', 'klang/a.sf3': b'RIFF', 'linux.json': json.dumps({'fassung': '9.9', 'stand': 'abc', 'seite': 'https://beispiel.example', 'kopf': kopf})}.items(): schreib(os.path.join(web, *n.split('/')), t)
    return web

def ausgabe(port, m):
    s, k, b = frage(port, '/spielen/'); ok('Die Seite kommt', s == 200 and b'<title>' in b and k['content-type'].startswith('text/html'), (s, k))
    ok('mit den Köpfen der Webseite', "default-src 'self'" in k.get('content-security-policy', '') and k.get('x-content-type-options') == 'nosniff' and 'midi=(self)' in k.get('permissions-policy', '') and k.get('cross-origin-opener-policy') == 'same-origin', k)
    s2, k2, b2 = frage(port, '/spielen/', kopf={'If-None-Match': k['etag']}); ok('Beim zweiten Mal reicht ein Nicken (304)', s2 == 304 and not b2, s2); s2, k2, b2 = frage(port, '/spielen/', 'HEAD'); ok('HEAD ohne Inhalt', s2 == 200 and not b2 and int(k2['content-length']) > 0, s2)
    for w, t in {'/spielen/_framework/a.wasm': 'application/wasm', '/a.mjs': 'text/javascript', '/bild/a.webp': 'image/webp', '/schrift/a.woff2': 'font/woff2', '/klang/a.sf3': 'application/octet-stream', '/inhalt.gz': 'application/gzip'}.items():
        s, k, b = frage(port, w); ok('Sorte %s' % w, s == 200 and k['content-type'].startswith(t) and 'content-encoding' not in k, (s, k))
    ok('/spielen führt zu /spielen/', frage(port, '/spielen')[1].get('location') == '/spielen/'); ok('/konto/zurueck gibt die Kontoseite', frage(port, '/konto/zurueck?code=1&zustand=2')[2] == b'konto')
    for w in ('/../linux.json', '/spielen/../../geheim.txt', '/%2e%2e/geheim.txt', '/..%2fgeheim.txt', '/spielen/..%5c..%5cgeheim.txt', '//geheim.txt', '/%00', '/%ff', '/etc/passwd', '//etc/passwd', '/./linux.json', '/verweis.txt', '//beispiel.example/spielen', '/spielen/%2e%2e/linux.json'):
        s, k, b = frage(port, w); ok('Kein Weg hinaus: ' + w, s == 404 and b'GEHEIM' not in b and 'location' not in k, (s, k, b[:80]))
    for h in ('localhost:%d' % port, 'boese.example:%d' % port, '127.0.0.1', '127.0.0.1:%d.boese.example' % port): ok('Falscher Host %s' % h.replace(str(port), 'PORT'), frage(port, '/spielen/', host=h)[0] == 421)
    ok('Ganz ohne Host', b' 421 ' in roh(port, b'GET /spielen/ HTTP/1.0\r\n\r\n')); ok('Zwei Hosts', b' 421 ' in roh(port, ('GET /spielen/ HTTP/1.1\r\nHost: 127.0.0.1:%d\r\nHost: boese.example\r\n\r\n' % port).encode())); ok('Volle fremde Adresse', b' 404 ' in roh(port, ('GET http://boese.example/spielen/ HTTP/1.1\r\nHost: 127.0.0.1:%d\r\nConnection: close\r\n\r\n' % port).encode()))
    for a in ('POST', 'PUT', 'DELETE', 'OPTIONS', 'PATCH'): ok(a + ' geht nicht', frage(port, '/spielen/', a)[0] == 405)
    ok('Unsinn auch nicht', b' 200 ' not in roh(port, b'\x16\x03\x01 quatsch\r\n\r\n')); r = roh(port, ('GET /spielen/ HTTP/1.1\r\nHost: 127.0.0.1:%d\r\nContent-Length: 5\r\n\r\nabcdeGET /linux.json HTTP/1.1\r\n\r\n' % port).encode()); ok('Kein Schmuggel im Anhang', r.count(b'HTTP/1.1 ') == 1 and b' 400 ' in r, r[:200])
    ok('Fremde Seiten kommen nicht heran', frage(port, '/spielen/onno.js', kopf={'Sec-Fetch-Site': 'cross-site', 'Sec-Fetch-Mode': 'no-cors'})[0] == 403 and frage(port, '/lebt', kopf={'Sec-Fetch-Site': 'same-site', 'Sec-Fetch-Mode': 'cors'})[0] == 403); ok('Von Google zurück geht', frage(port, '/konto/zurueck?code=1', kopf={'Sec-Fetch-Site': 'cross-site', 'Sec-Fetch-Mode': 'navigate'})[0] == 200)
    ok('Beenden nur von der eigenen Seite aus', frage(port, '/lebt/ende')[0] == 403 and frage(port, '/lebt/ende', kopf={'Sec-Fetch-Site': 'cross-site', 'Sec-Fetch-Mode': 'navigate', 'X-Onno': '1'})[0] == 403)
    if LINUX: z = [z.split() for z in open('/proc/net/tcp')][1:] + [z.split() for z in open('/proc/net/tcp6')][1:]; l = {t[1].split(':')[0] for t in z if t[3] == '0A' and t[1].endswith(':%04X' % port)}; ok('Horcht nur auf 127.0.0.1', l == {'0100007F'}, l)

# Ein nachgemachter Browser: öffnet die Adresse, hält die Leitung wie ein Fenster und schreibt auf, wie er gerufen wurde. BENIMM: wie lange und wie
FALSCH = r'''#!%s
import http.client, json, os, signal, sys, time, urllib.parse
a = sys.argv[1:]; n = os.path.basename(sys.argv[0]); open(os.environ['MERK'], 'a').write(json.dumps([n] + a) + '\n'); b = os.environ.get('BENIMM', 'bleib:6').split(':')
if b[0] == 'kaputt' and n == b[1]: sys.exit(3)
u = urllib.parse.urlparse(next(x[6:] if x.startswith('--app=') else x for x in a if x.startswith(('http', '--app=')))); v = http.client.HTTPConnection('127.0.0.1', u.port); v.request('GET', u.path); r = v.getresponse(); r.read(); assert r.status == 200
if (b[0] == 'tuer' or n == 'xdg-open') and os.fork(): sys.exit(0) # macht nur auf und geht, wie xdg-open
v = http.client.HTTPConnection('127.0.0.1', u.port); v.request('GET', '/lebt'); r = v.getresponse(); signal.signal(signal.SIGTERM, lambda *_: (open(os.environ['MERK'], 'a').write('["zu"]\n'), os._exit(0)))
time.sleep(float(b[1]) if b[0] != 'kaputt' else 1)
if b[0] == 'google': w = http.client.HTTPConnection('127.0.0.1', u.port); w.request('GET', '/lebt/anmelden', headers={'X-Onno': '1'}); w.getresponse().read(); r.close(); v.close(); time.sleep(4); v = http.client.HTTPConnection('127.0.0.1', u.port); v.request('GET', '/konto/zurueck?code=1'); r = v.getresponse(); assert r.status == 200; open(os.environ['MERK'], 'a').write('["zurueck"]\n')
if b[0] == 'ende': w = http.client.HTTPConnection('127.0.0.1', u.port); w.request('GET', '/lebt/ende', headers={'X-Onno': '1'}); w.getresponse().read(); time.sleep(30)
'''
KURZ = '{"kontakt": 6, "zu": 1, "lose": 2, "anmelden": 9}'
def wege(T):
    ort = os.path.join(T, 'Ö nno\'s "$x" `y` 100%'); web = mini(os.path.join(ort, 'web')); shutil.copy(os.path.join(L, 'onnos-klavier.py'), ort); bin_ = os.path.join(T, 'bin'); os.makedirs(bin_); heim = os.path.join(T, 'heim ü'); os.makedirs(heim); port = frei(); merk = os.path.join(T, 'merk')
    huelle = os.path.join(T, 'los.py'); schreib(huelle, 'import importlib.util, sys\ns = importlib.util.spec_from_file_location("onno", sys.argv[1]); m = importlib.util.module_from_spec(s); s.loader.exec_module(m); m.ZEIT.update(%s); sys.exit(m.main(sys.argv[2:]))' % KURZ)
    def browser(*l):
        shutil.rmtree(bin_); os.makedirs(bin_)
        for n in l: schreib(os.path.join(bin_, n), FALSCH % sys.executable, 0o755)
    def los(benimm='bleib:6', *mehr, **k): return subprocess.Popen([sys.executable, '-B', huelle, os.path.join(ort, 'onnos-klavier.py'), '--port', str(port)] + list(mehr), env=dict({'PATH': bin_, 'HOME': heim, 'MERK': merk, 'BENIMM': benimm, 'LANG': 'de_DE.UTF-8', 'PYTHONUTF8': '1'}, **k), stdout=subprocess.PIPE, stderr=subprocess.PIPE)
    def rufe(): return [json.loads(z) for z in open(merk)] if os.path.exists(merk) else []
    def neu(): os.path.exists(merk) and os.remove(merk)
    def ende(p, sek=30):
        try: o, e = p.communicate(timeout=sek); return p.returncode, (o + e).decode()
        except subprocess.TimeoutExpired: p.kill(); p.communicate(); return None, 'hängt'
    def ruhig(): # nichts horcht mehr
        try: socket.create_connection(('127.0.0.1', port), 1).close(); return False
        except OSError: return True
    c, t = ende(los()); ok('Kein Browser: klare Meldung', c == 1 and 'braucht einen Browser' in t and 'Traceback' not in t, (c, t)); c, t = ende(los(LANG='en_GB.UTF-8')); ok('auf Englisch auch', c == 1 and 'needs a browser' in t, t)
    schreib(os.path.join(bin_, 'zenity'), '#!%s\nimport json, os, sys\nopen(os.environ["MERK"], "a").write(json.dumps(["zenity"] + sys.argv[1:]) + "\\n")' % sys.executable, 0o755); ende(los(DISPLAY=':9')); ok('mit Bildschirm als Fenster', rufe() and rufe()[0][0] == 'zenity' and 'braucht einen Browser' in rufe()[0][-1], rufe()); neu()
    browser('chromium', 'google-chrome', 'firefox', 'xdg-open'); p = los(); bis(rufe); r = rufe()[0]; ordner = next((x.split('=', 1)[1] for x in r if x.startswith('--user-data-dir=')), ''); ok('Erster Start: Chrome mit eigenem Fenster und eigenem Profil', r[0] == 'google-chrome' and '--app=http://127.0.0.1:%d/spielen/' % port in r and ordner == os.path.join(heim, '.local/share/onnos-klavier/chrome') and os.stat(ordner).st_mode & 0o777 == 0o700, r)
    bis(lambda: os.path.exists(os.path.join(heim, '.local/share/onnos-klavier/browser.txt'))); ausgabe(port, None); q = los('tuer:1'); c, t = ende(q); ok('Zweiter Start: nur ein neues Fenster, kein zweiter Server', c == 0 and len(rufe()) == 2 and rufe()[1][1:] == r[1:] and p.poll() is None, (c, t, rufe())); c, t = ende(p); ok('Letztes Fenster zu: Schluss von allein', c == 0 and ruhig() and 'Traceback' not in t, (c, t)); neu()
    browser('chromium', 'google-chrome', 'firefox'); schreib(os.path.join(heim, '.local/share/onnos-klavier/browser.txt'), 'firefox\n'); c, t = ende(los('bleib:1')); r = rufe()[0]; ok('Der Browser vom letzten Mal kommt wieder dran (Firefox)', c == 0 and r[0] == 'firefox' and '--profile' in r and os.path.exists(os.path.join(heim, '.local/share/onnos-klavier/firefox/user.js')), (c, t, r)); neu()
    os.remove(os.path.join(heim, '.local/share/onnos-klavier/browser.txt')); c, t = ende(los('kaputt:google-chrome')); ok('Einer geht nicht auf: der nächste', c == 0 and [x[0] for x in rufe()] == ['google-chrome', 'chromium'] and open(os.path.join(heim, '.local/share/onnos-klavier/browser.txt')).read() == 'chromium\n', (c, t, rufe())); neu()
    c, t = ende(los('bleib:1', '--browser', 'firefox')); ok('--browser gilt nur dieses Mal', rufe()[0][0] == 'firefox' and open(os.path.join(heim, '.local/share/onnos-klavier/browser.txt')).read() == 'chromium\n', rufe()); neu(); c, t = ende(los('bleib:1', '--browser', 'lynx')); ok('--browser mit Unbekanntem', c == 1 and 'lynx' in t and 'chromium' in t, t)
    browser('xdg-open'); ab = time.time(); c, t = ende(los('tuer:4')); ok('xdg-open: läuft, solange die Seite offen ist, und hört dann auf', c == 0 and 5 < time.time() - ab < 14 and ruhig(), (c, t, time.time() - ab)); neu()
    p = los('google:1'); ok('Anmelden bei Google: Der Starter wartet auf die Rückkehr', bis(lambda: ['zurueck'] in rufe(), 15), rufe()); p.kill(); p.communicate(); neu()
    browser('chromium'); c, t = ende(los('ende:1'), 12); ok('Beenden im Programm schließt den Browser', c == 0 and ['zu'] in rufe(), (c, t, rufe())); neu()
    p = los('bleib:20'); bis(rufe); time.sleep(.5); p.send_signal(signal.SIGTERM); c, t = ende(p, 5); ok('Abmelden vom Rechner (SIGTERM) räumt auf', c == 0 and bis(lambda: ['zu'] in rufe(), 3) and 'Traceback' not in t, (c, t, rufe())); neu()
    p = los('bleib:20'); bis(rufe); time.sleep(1); os.kill(p.pid, signal.SIGSTOP); time.sleep(5); os.kill(p.pid, signal.SIGCONT); time.sleep(1); ok('Angehalten wie im Ruhezustand: läuft danach weiter', p.poll() is None and frage(port, '/spielen/')[0] == 200); p.terminate(); ende(p, 5); neu()
    s = socket.socket(); s.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1); s.bind(('127.0.0.1', port)); s.listen(5); c, t = ende(los('bleib:1'), 60); ok('Port belegt: Meldung statt anderer Adresse', c == 1 and str(port) in t and 'Port' in t and not rufe(), (c, t)); s.close()
    browser('chromium-browser'); schreib(os.path.join(bin_, 'chromium-browser'), '#!/bin/sh\nexec /snap/bin/chromium "$@"\n', 0o755); c, t = ende(los('bleib:1', '--liste')); ok('Ein Snap wird erkannt', 'chromium-snap' in t, t)
    os.remove(os.path.join(web, 'spielen', 'index.html')); c, t = ende(los('bleib:1')); ok('Unvollständig: klare Meldung', c == 1 and 'nicht vollständig' in t, (c, t))

def pakete(T, wo):
    t, d = os.path.join(wo, 'Onnos-Klavier-Linux.tar.gz'), os.path.join(wo, 'onnos-klavier_all.deb')
    for z in open(os.path.join(wo, 'Onnos-Klavier-Linux.sha256')).read().splitlines():
        h, n = z.split('  ')
        if os.path.exists(os.path.join(wo, n)): ok('Prüfsumme ' + n, hashlib.sha256(open(os.path.join(wo, n), 'rb').read()).hexdigest() == h)
    aus = os.path.join(T, 'aus gepackt'); os.makedirs(aus); subprocess.check_call(['tar', '-xzf', t, '-C', aus]); P = os.path.join(aus, 'Onnos-Klavier-Linux'); ok('Rechte im Archiv', all(os.access(os.path.join(P, x), os.X_OK) for x in ('onnos-klavier', 'einrichten.sh', 'entfernen.sh')) and not os.access(os.path.join(P, 'web', 'linux.json'), os.X_OK))
    with tarfile.open(t) as x: ok('Alles gehört root, nichts zeigt hinaus', all(i.uid == 0 and i.gid == 0 and i.name.split('/')[0] == 'Onnos-Klavier-Linux' and '..' not in i.name and (i.isfile() or i.isdir()) for i in x))
    # Die Skripte brauchen /usr/bin, und dort kann ein echter Browser liegen. Der falsche trägt darum den Namen, nach dem der Starter zuerst sucht
    heim = os.path.join(T, 'heim "$a" 5%'); os.makedirs(heim); merk = os.path.join(T, 'merk2'); bin_ = os.path.join(T, 'bin2'); schreib(os.path.join(bin_, 'google-chrome-stable'), FALSCH % sys.executable, 0o755); um = {'PATH': bin_ + ':/usr/bin:/bin', 'HOME': heim, 'LANG': 'de_DE.UTF-8', 'MERK': merk, 'BENIMM': 'bleib:7', 'PYTHONUTF8': '1'}
    if os.getuid() == 0: ok('Einrichten lehnt root ab', subprocess.call(['sh', os.path.join(P, 'einrichten.sh')], env=um, stderr=subprocess.DEVNULL) == 1); print('        als root geht es hier nicht weiter, bitte mit einem gewöhnlichen Benutzer'); return
    for i in (1, 2): r = subprocess.run([os.path.join(P, 'einrichten.sh')], env=um, stdout=subprocess.PIPE, stderr=subprocess.STDOUT); ok('Einrichten, %d. Mal' % i, r.returncode == 0, r.stdout.decode())
    Z = os.path.join(heim, '.local/lib/onnos-klavier'); D = open(os.path.join(heim, '.local/share/applications/onnos-klavier.desktop'), encoding='utf-8').read(); e = re.search(r'(?m)^Exec="(.*)"$', D).group(1); e = e.replace('\\\\', '\\').replace('%%', '%'); e = re.sub(r'\\(.)', r'\1', e); ok('Der Eintrag im Startmenü führt zum Programm', e == os.path.join(Z, 'onnos-klavier') and os.access(e, os.X_OK), (e, D)); ok('Symbole liegen richtig', all(os.path.exists(os.path.join(heim, '.local/share/icons/hicolor', x)) for x in ('192x192/apps/onnos-klavier.png', '512x512/apps/onnos-klavier.png', 'scalable/apps/onnos-klavier.svg'))); ok('Nichts Halbes übrig', sorted(os.listdir(os.path.dirname(Z))) == ['onnos-klavier'])
    p = subprocess.Popen([os.path.join(heim, '.local/bin/onnos-klavier')], env=um, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, cwd='/'); ok('Eingerichtet startet es', bis(lambda: os.path.exists(merk), 20)); o = p.communicate(timeout=40)[0]; ok('und hört wieder auf', p.returncode == 0, o)
    schreib(os.path.join(heim, '.local/share/onnos-klavier/chrome/stand'), 'x'); r = subprocess.run([os.path.join(Z, 'entfernen.sh')], env=um, stdout=subprocess.PIPE, stderr=subprocess.STDOUT); rest = [os.path.relpath(os.path.join(o, f), heim) for o, _, l in os.walk(heim) for f in l]; ok('Entfernen lässt nur den Spielstand', r.returncode == 0 and sorted(rest) == ['.local/share/onnos-klavier/browser.txt', '.local/share/onnos-klavier/chrome/stand'], (r.stdout.decode(), rest)); r = subprocess.run([os.path.join(P, 'entfernen.sh'), '--alles'], env=um, stdout=subprocess.PIPE, stderr=subprocess.STDOUT); ok('--alles nimmt auch den', r.returncode == 0 and not [f for _, _, l in os.walk(heim) for f in l])
    if not shutil.which('dpkg-deb'): print('        kein dpkg-deb, das .deb bleibt ungeprüft'); return
    k = subprocess.check_output(['dpkg-deb', '-f', d]).decode(); ok('.deb: Angaben', all(x in k for x in ('Package: onnos-klavier', 'Architecture: all', 'Depends: python3', 'Recommends: chromium')), k); l = subprocess.check_output(['dpkg-deb', '-c', d]).decode().splitlines(); ok('.deb: alles gehört root, keine fremden Rechte', all(' root/root ' in z and re.match(r'-rw-r--r--|-rwxr-xr-x|drwxr-xr-x|lrwxrwxrwx', z) for z in l), [z for z in l if ' root/root ' not in z][:3])
    x = os.path.join(T, 'deb'); subprocess.check_call(['dpkg-deb', '-x', d, x]); subprocess.check_call(['dpkg-deb', '-e', d, os.path.join(T, 'steuer')]); ok('.deb: md5sums stimmen', subprocess.call(['md5sum', '-c', '--quiet', os.path.join(T, 'steuer', 'md5sums')], cwd=x) == 0); v = subprocess.run([os.path.join(x, 'usr/bin/onnos-klavier'), '--fassung'], env=um, stdout=subprocess.PIPE, stderr=subprocess.STDOUT); ok('.deb: startet', v.stdout.decode().strip() == re.search(r'Version: (\S+)', k).group(1), v.stdout); ok('.deb: Lizenzen dabei', all(os.path.exists(os.path.join(x, 'usr/share/doc/onnos-klavier', f)) for f in ('copyright', 'LICENSE', 'THIRD-PARTY-NOTICES.md', 'lizenzen/dotnet.txt')))

def main():
    T = tempfile.mkdtemp(prefix='onno-')
    try:
        if LINUX: wege(T)
        else:
            s = importlib.util.spec_from_file_location('onno', os.path.join(L, 'onnos-klavier.py')); m = importlib.util.module_from_spec(s); s.loader.exec_module(m); port = frei(); v = m.Server(port, mini(os.path.join(T, 'web'))); threading.Thread(target=v.serve_forever, daemon=True).start(); ausgabe(port, m); v.shutdown(); v.server_close()
        if len(sys.argv) > 1: pakete(T, os.path.abspath(sys.argv[1]))
    finally: shutil.rmtree(T, ignore_errors=True)
    print('%d gut, %d schlecht' % (gut, schlecht)); return 1 if schlecht else 0
if __name__ == '__main__':
    try: sys.stdout.reconfigure(encoding='utf-8')
    except AttributeError: pass
    sys.exit(main())
