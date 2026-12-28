# Startet das Programm auf dem Mac und sieht nach, ob es geht. Ohne Klicken: Die Prüffassung führt ein Skript auf der Seite aus und schreibt mit (App/Pruefhilfe.swift)
#   python3 app/mac/pruefung/pruefe.py klavier <Prüffassung.app> <keyboard> <Bilder>   lädt, klingt, hört ein MIDI-Keyboard, sichert, behält den Spielstand
#   python3 app/mac/pruefung/pruefe.py dmg <Datei.dmg> <Bilder>                        packt aus, startet die fertige Fassung, knipst den Bildschirm
import base64, ctypes, json, os, plistlib, queue, subprocess, sys, tempfile, threading, time
O = os.path.dirname(os.path.abspath(__file__)); klagen, hinweise = [], []
def soll(gut, text):
    if not gut: klagen.append(text)

KOPF = r'''
const r = {}, mac = x => webkit.messageHandlers.mac.postMessage(x), warte = ms => new Promise(j => setTimeout(j, ms)), stand = t => mac({ was: 'stand', text: 'STAND ' + t }), bild = n => mac({ was: 'bild', text: n });
let bilder = 0; const zaehl = () => { bilder++; requestAnimationFrame(zaehl); }; requestAnimationFrame(zaehl); setInterval(() => mac({ was: 'stand', text: `TAKT ${(performance.now() / 1000).toFixed(1)} s, ${bilder} Bilder, ${document.hidden ? 'verdeckt' : 'sichtbar'}, ${document.hasFocus() ? 'vorn' : 'nicht vorn'}` }), 5000);
const t = async (n, f, frist = 8000) => { try { r[n] = await Promise.race([f(), warte(frist).then(() => 'FEHLER keine Antwort')]); } catch (e) { r[n] = 'FEHLER ' + (e && e.name) + ': ' + (e && e.message || e); } if (r[n] === undefined) r[n] = null; };
const da = () => !!window.kern && document.documentElement.classList.contains('da'), ab = performance.now();
await t('da', async () => { while (!da()) await warte(100); return Math.round(performance.now() - ab); }, 170000); if (!da()) { r.fehler = window.letzterFehler || document.getElementById('satz')?.textContent || document.title; return JSON.parse(JSON.stringify(r)); }
await warte(3000); r.gemerkt = localStorage.getItem('pruefung'); r.herkunft = location.origin; r.sicher = isSecureContext; r.art = window.S?.huelle?.art; r.info = window.S?.huelle?.info;
'''
ERST = KOPF + r'''
await bild('start'); localStorage.setItem('pruefung', 'da');
const horch = async ms => { let laut = 0; for (const bis = performance.now() + ms; performance.now() < bis;) { laut = Math.max(laut, K.M.klang_pegel(0)); await warte(20); } return +laut.toFixed(4); }, druck = k => { for (const n of ['keydown', 'keyup']) dispatchEvent(new KeyboardEvent(n, { key: k, code: 'Key' + k.toUpperCase(), bubbles: true, cancelable: true })); };
druck('a'); await warte(2500);
await t('midi', async () => { const m = await navigator.requestMIDIAccess(); const finde = () => [...m.inputs.values()].find(x => x.name.includes('Probe')); for (let i = 0; i < 50 && !finde(); i++) await warte(100); const e = finde(); if (!e) return ['kein Keyboard', m.inputs.size];
  const l = []; e.addEventListener('midimessage', x => l.push([...x.data])); await stand('spiel 20903C64'); for (let i = 0; i < 30 && !l.length; i++) await warte(100); await stand('spiel 20803C00'); await warte(500); return l; }, 15000);
await t('tastenton', async () => { const p = horch(2500); await stand('spiel 20904064'); const h = await p; await stand('spiel 20804000'); return h; }); await t('taste', async () => { const p = horch(1500); druck('d'); return p; });
await t('laeuft', async () => [K.laeuft(), K.M.klang_verzug()]); await bild('gespielt');
await t('sichern', () => S.huelle.speichere('Probe Ü.txt', new TextEncoder().encode('Moin Onno')));
for (const o of ['Studio', 'Songs', 'Lernen']) { kern.Sag('geh\0' + o); await warte(1500); await bild('seite-' + o); }
await t('takt', () => new Promise(j => { let n = 0; const a = performance.now(), f = () => { if (++n < 90) requestAnimationFrame(f); else j(Math.round(9e4 / (performance.now() - a))); }; requestAnimationFrame(f); })); r.bilder = bilder;
// Was das System zeigt, kommt zuletzt und nacheinander. Im ersten Lauf auf GitHub stand das Programm beim Dialog eine Minute, und alles danach lief hinein
await t('dialog', () => S.huelle.speichere('Dialog.txt', new Uint8Array(3)), 100000);
await t('vollbild', async () => { const h = innerHeight, bis = async f => { for (let i = 0; i < 80 && !f(); i++) await warte(100); await warte(1500); return innerHeight; }; S.huelle.vollbild(true); const v = await bis(() => innerHeight > h); S.huelle.vollbild(false); return [h, v, await bis(() => innerHeight === h)]; }, 25000);
r.fehler = window.letzterFehler || null; r.groesse = [innerWidth, innerHeight, devicePixelRatio]; return JSON.parse(JSON.stringify(r));
'''
DANN = KOPF + r'''
await t('dateien', () => new Promise((j, n) => { const a = indexedDB.open('onno-dateien', 1); a.onsuccess = () => { const b = a.result.transaction('dateien').objectStore('dateien').getAllKeys(); b.onsuccess = () => { a.result.close(); j(b.result.map(String)); }; b.onerror = () => n(b.error); }; a.onerror = () => n(a.error); }));
await bild('neustart-en'); const vorher = bilder; await warte(3000); r.bilder = bilder - vorher; r.fehler = window.letzterFehler || null; return JSON.parse(JSON.stringify(r));
'''

class Lauf:
    def __init__(s, programm, bilder, js=None, sprache='de'):
        info = plistlib.load(open(os.path.join(programm, 'Contents', 'Info.plist'), 'rb')); um = dict(os.environ); s.bilder = bilder; s.zeilen = queue.Queue(); s.gesichert = None; s.zuletzt = time.time()
        if js: um['ONNO_PRUEF'] = js
        s.p = subprocess.Popen([os.path.join(programm, 'Contents', 'MacOS', info['CFBundleExecutable']), '-AppleLanguages', '(%s)' % sprache], env=um, stdin=subprocess.DEVNULL, stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
        threading.Thread(target=s.lies, daemon=True).start()
        if js: threading.Thread(target=s.wache, daemon=True).start()
    def lies(s):
        for z in s.p.stdout: s.zuletzt = time.time(); s.zeilen.put(z.decode('utf-8', 'replace').rstrip('\n'))
        s.zeilen.put(None)
    def wache(s):
        """Alle 5 Sekunden kommt eine Zeile TAKT. Bleibt sie aus, steht etwas: Dann schreibt „sample“ auf, wo"""
        n = 0
        while n < 4 and s.p.poll() is None:
            time.sleep(1)
            if time.time() - s.zuletzt < 15: continue
            n += 1; print('  Seit 15 Sekunden still, siehe steht-%d-*.txt' % n, flush=True); s.stich(n); s.zuletzt = time.time()
    def stich(s, n):
        wer = [('Programm', str(s.p.pid))] + [(w, x) for w in ('WebContent', 'GPU') for x in subprocess.run(['pgrep', '-f', 'com.apple.WebKit.' + w], stdout=subprocess.PIPE).stdout.decode().split()]
        for w, x in wer:
            f = os.path.join(s.bilder, 'steht-%s-%s-%s.txt' % (n, w, x))
            try: subprocess.call(['sudo', '-n', 'sample', x, '2', '-file', f], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, timeout=60); subprocess.call(['sudo', '-n', 'chmod', 'a+r', f], stderr=subprocess.DEVNULL)
            except (OSError, subprocess.TimeoutExpired) as e: print('  sample: %s' % e, flush=True)
    def warte(s, anfang, frist, tu=lambda z: None):
        """Liest mit, bis eine Zeile so anfängt. None: Zeit um oder Programm zu"""
        bis = time.time() + frist
        while time.time() < bis:
            try: z = s.zeilen.get(timeout=max(.1, bis - time.time()))
            except queue.Empty: break
            if z is None: return None
            if z.startswith('BILD '): _, n, b = z.split(' ', 2); open(os.path.join(s.bilder, n + '.jpg'), 'wb').write(base64.b64decode(b)); continue
            print('  ' + z[:4000], flush=True)
            if z.startswith('GESICHERT '): s.gesichert = json.loads(z[10:])
            if z.startswith(anfang): return z
            tu(z)
        return None
    def zu(s):
        if s.p.poll() is None: s.p.terminate()
        try: s.p.wait(10)
        except subprocess.TimeoutExpired: s.p.kill()

def bildschirm():
    """Ist er dunkel oder gesperrt oder läuft der Schoner, malt WebKit nicht, und das Klavier wird nie fertig. Auf GitHub war nach drei Minuten Übersetzen einmal alles schwarz"""
    try:
        cg = ctypes.CDLL('/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics'); dunkel = bool(cg.CGDisplayIsAsleep(cg.CGMainDisplayID())); wer = plistlib.loads(subprocess.run(['ioreg', '-n', 'Root', '-d1', '-a'], stdout=subprocess.PIPE).stdout).get('IOConsoleUsers', [])
        print('Bildschirm: dunkel %s, gesperrt %s, Schoner %s' % (dunkel, any(w.get('CGSSessionScreenIsLocked') for w in wer), subprocess.run(['pgrep', '-l', 'ScreenSaver'], stdout=subprocess.PIPE).stdout.decode().split('\n')[:-1]), flush=True)
    except Exception as e: print('Bildschirm: %s' % e, flush=True) # nur eine Auskunft
def knips(bilder, name):
    try: subprocess.call(['screencapture', '-x', '-t', 'jpg', os.path.join(bilder, name + '.jpg')], timeout=15)
    except subprocess.TimeoutExpired: print('Kein Bild: ' + name)
def klavier(programm, keyboard, bilder):
    k = subprocess.Popen([keyboard], stdin=subprocess.PIPE, stdout=subprocess.PIPE); midi = k.stdout.readline().decode().strip(); print('Keyboard: ' + midi)
    ton = 'coreaudio_device_output' in subprocess.run(['system_profiler', 'SPAudioDataType', '-json'], stdout=subprocess.PIPE).stdout.decode('utf-8', 'replace'); print('Tonausgang: %s' % ton)
    def tu(z):
        if z.startswith('STAND spiel ') and midi == 'DA': k.stdin.write((z.split()[-1] + '\n').encode()); k.stdin.flush()
        if z == 'STAND dialog': knips(bilder, 'dialog')
    l = Lauf(programm, bilder, ERST); time.sleep(2); knips(bilder, 'startbild'); z = l.warte('ENDE ', 420, tu)
    if not z: knips(bilder, 'haengt'); l.zu(); klagen.append('Das Programm hat nicht geantwortet, Rückgabe %s' % l.p.poll()); k.kill(); return
    r = json.loads(z[5:]); soll(isinstance(r.get('da'), int), 'Das Programm lädt nicht: %s' % (r.get('fehler') or r.get('da')))
    if isinstance(r.get('da'), int):
        soll(r['herkunft'] == 'onno://app' and r['sicher'] is True, 'Herkunft: %s' % r['herkunft']); soll(r['art'] == 'mac', 'huelle.js hält den Mac für „%s“' % r['art'])
        for n, w in r.items():
            if 'FEHLER' in str(w): (hinweise if n in ('vollbild', 'takt', 'dialog') else klagen).append('%s: %s' % (n, w))
        steht = (r.get('bilder') or 0) <= 30 # Der allererste Start auf einem frischen Rechner darf stocken, der zweite nicht mehr
        if steht: hinweise.append('Beim ersten Start stand das Bild: %s Bilder' % r.get('bilder'))
        v = r.get('vollbild')
        if isinstance(v, list) and not v[0] == v[2] < v[1]: hinweise.append('Vollbild und zurück: Höhe %s' % v)
        if len({open(os.path.join(bilder, n + '.jpg'), 'rb').read() for n in ('start', 'gespielt')}) == 1: hinweise.append('start.jpg und gespielt.jpg sind gleich, dazwischen hat sich nichts bewegt')
        laut = max([x for x in (r.get('tastenton'), r.get('taste')) if isinstance(x, (int, float))] or [0])
        if laut <= 0: (klagen if ton else hinweise).append('Kein Ton%s' % ('' if ton else ', der Rechner hat aber auch keinen Tonausgang'))
        if midi == 'DA': soll([144, 60, 100] in (r.get('midi') or []), 'Das Keyboard kommt nicht an: %s' % r.get('midi'))
        else: hinweise.append('CoreMIDI gibt hier kein erfundenes Keyboard her (%s), MIDI ist nicht geprüft' % midi)
        soll(r.get('sichern') is True and (l.gesichert or {}).get('inhalt') == 'Moin Onno', 'Sichern: %s, %s' % (r.get('sichern'), l.gesichert))
        if r.get('dialog') is not False: hinweise.append('Dialog zum Sichern: %s' % r.get('dialog'))
        if r.get('fehler'): klagen.append('Fehler auf der Seite: %s' % r['fehler'])
    try: soll(l.p.wait(15) == 0, 'Beendet mit %s' % l.p.returncode)
    except subprocess.TimeoutExpired: klagen.append('Das Programm geht nicht zu'); l.zu()
    k.kill()
    if klagen: return
    # Eine neue Fassung ist für macOS anderer Code. Kommt sie trotzdem an den Spielstand, ohne dass das System fragt?
    p = os.path.join(programm, 'Contents', 'Info.plist'); i = plistlib.load(open(p, 'rb')); i['CFBundleVersion'] += '.1'; plistlib.dump(i, open(p, 'wb')); subprocess.check_call(['bash', os.path.join(O, '..', 'bau.sh'), 'signiere', programm])
    l = Lauf(programm, bilder, DANN, 'en'); z = l.warte('ENDE ', 200)
    if not z: knips(bilder, 'neue-fassung'); l.zu(); hinweise.append('Nach einer neuen Fassung startet das Programm nicht von allein. Fragt macOS nach dem Spielstand? Siehe neue-fassung.jpg'); return
    r = json.loads(z[5:]); soll(r.get('gemerkt') == 'da' and r.get('dateien') and 'FEHLER' not in str(r['dateien']), 'Der Spielstand ist weg: %s, %s' % (r.get('gemerkt'), r.get('dateien')))
    if steht: soll((r.get('bilder') or 0) > 5, 'Das Bild steht auch beim zweiten Start: %s Bilder' % r.get('bilder'))
    try: l.p.wait(15)
    except subprocess.TimeoutExpired: l.zu()
def dmg(datei, bilder):
    t = tempfile.mkdtemp(); ort = os.path.join(t, 'bild'); os.mkdir(ort); subprocess.check_call(['hdiutil', 'attach', '-nobrowse', '-readonly', '-mountpoint', ort, datei], stdout=subprocess.DEVNULL)
    try: print('Im Bild: ' + ', '.join(sorted(os.listdir(ort)))); soll(os.path.islink(os.path.join(ort, 'Applications')), 'Der Verweis auf „Programme“ fehlt'); n = next(x for x in os.listdir(ort) if x.endswith('.app')); programm = os.path.join(t, n); subprocess.check_call(['ditto', os.path.join(ort, n), programm])
    finally: subprocess.call(['hdiutil', 'detach', '-quiet', ort])
    subprocess.check_call(['codesign', '--verify', '--deep', '--strict', programm]); l = Lauf(programm, bilder); z = l.warte('Klavier bereit', 200); soll(z, 'Die fertige Fassung kommt nicht bis zum Klavier'); z or (bildschirm(), l.stich('fertig')); time.sleep(4); knips(bilder, 'fertig'); soll(l.p.poll() is None, 'Die fertige Fassung ist abgestürzt'); l.zu()
if __name__ == '__main__':
    os.makedirs(sys.argv[-1], exist_ok=True); subprocess.Popen(['caffeinate', '-dimsu', '-w', str(os.getpid())]); bildschirm(); {'klavier': klavier, 'dmg': dmg}[sys.argv[1]](*sys.argv[2:])
    for x in hinweise: print('::warning::' + x)
    for x in klagen: print('::error::' + x)
    print('Alles in Ordnung.' if not klagen else '%d Einwände' % len(klagen)); sys.exit(1 if klagen else 0)
