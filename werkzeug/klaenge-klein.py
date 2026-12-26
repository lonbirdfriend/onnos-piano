# -*- coding: utf-8 -*-
"""Macht aus den großen Klangdateien kleine fürs Paket. Die Originale werden nur gelesen, nie verändert.

Aufruf: python werkzeug/klaenge-klein.py <klaenge> <ziel> [--studio <ordner mit WAV>] [--nur name,name] [--kerne 4]
  <klaenge>  Ordner mit den SF2-Dateien, auf die inhalt/daten/instrumente.txt verweist
  <ziel>     z. B. klaenge-klein: dort entstehen *.sf3, studio/<paket>/*.ogg oder *.flac und liste.txt
  --nur      nur diese Klänge (ohne Endung), auch wenn instrumente.txt sie nicht nennt

Eine SF3 ist eine SoundFont, in der jede Probe einzeln verpackt ist: als FLAC (bitgenau gleich) oder als Ogg Vorbis.
Flügel und Klavier sind ganz FLAC. Sonst entscheidet das Ohr: Der Fehler wird gegen die Mithörschwelle gemessen
(Konstanten aus ISO 11172-3, Modell 2) und die Güte so lange erhöht, bis er darunter bleibt; im Zweifel FLAC.
Zwei Fallen: Vorbis schwingt über Vollausschlag hinaus, und beim Lesen als 16 Bit springt der Wert dann ans andere Ende
(lautes Knacken). Solche Proben werden um höchstens 0,2 dB leiser verpackt, sonst als FLAC. Und jede Probe muss nach dem
Auspacken auf das Sample genau so lang sein wie vorher, sonst stimmen Schleifen und Takte nicht mehr. Nur bei Dauertönen
mit Schleife kommt hinter dem Schleifenende noch ein Stück vom Schleifenanfang dazu: Vorbis ist am Dateiende ungenau, und
genau dort springt die Schleife zurück. Gespielt wird das Stück nie.
Was schon fertig ist und zum Original passt, bleibt liegen."""
import os, sys
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1'); os.environ.setdefault('OMP_NUM_THREADS', '1')
import ctypes as C, glob, hashlib, struct, time
try: import numpy as np
except ImportError: np = None                # zum Umrechnen nötig. Der Webbau liest hier nur Dateien (netz/klang/klaenge.py) und kommt ohne aus
from multiprocessing import Pool

HIER = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
REGELN = 'r5'                                # hochzählen, wenn sich an den Regeln unten etwas ändert: Dann entsteht alles neu
GANZ = ('fluegel', 'klavier', 'klarinette', 'GeneralUser-GS')     # immer verlustfrei. GeneralUser und Klarinette stimmen ihre Proben weit um, da rückt der Fehler aus der Deckung
MEHR = {'altesklavier': (.7, 6, 1.2), 'epiano': (.6, 6, 1.2)}      # Güte am Anfang, erlaubte Schwelle, FLAC darf so viel größer sein
SONST = (.5, 6, 1.2)
STUFEN = (.5, .6, .7, .8, .9, 1.)
VORBIS, FLAC = 0x200060, 0x170002

# ---------- libsndfile aus dem Programmordner ----------
class Info(C.Structure): _fields_ = [('n', C.c_int64), ('rate', C.c_int), ('kan', C.c_int), ('art', C.c_int), ('a', C.c_int), ('b', C.c_int)]
_g = C.CFUNCTYPE(C.c_int64, C.c_void_p); _s = C.CFUNCTYPE(C.c_int64, C.c_int64, C.c_int, C.c_void_p); _r = C.CFUNCTYPE(C.c_int64, C.c_void_p, C.c_int64, C.c_void_p)
class Vio(C.Structure): _fields_ = [('laenge', _g), ('spring', _s), ('lies', _r), ('schreib', _r), ('stelle', _g)]
_lib = None
def lib():
    global _lib
    if _lib is None:
        _lib = C.CDLL(os.path.join(HIER, 'inhalt', 'motor', 'sndfile.dll')); _lib.sf_open_virtual.restype = C.c_void_p; _lib.sf_open_virtual.argtypes = [C.POINTER(Vio), C.c_int, C.POINTER(Info), C.c_void_p]
        _lib.sf_command.argtypes = [C.c_void_p, C.c_int, C.c_void_p, C.c_int]; _lib.sf_close.argtypes = [C.c_void_p]
        for n in ('sf_writef_short', 'sf_readf_short', 'sf_readf_float'): f = getattr(_lib, n); f.restype = C.c_int64; f.argtypes = [C.c_void_p, C.c_void_p, C.c_int64]
    return _lib
class Speicher:
    def __init__(self, b=b''):
        self.b = bytearray(b); self.p = 0
        def spring(o, w, u): self.p = o if w == 0 else self.p + o if w == 1 else len(self.b) + o; return self.p
        def lies(z, n, u): d = bytes(self.b[self.p:self.p + n]); C.memmove(z, d, len(d)); self.p += len(d); return len(d)
        def schreib(z, n, u): self.b[self.p:self.p + n] = C.string_at(z, n); self.p += n; return n
        self.v = Vio(_g(lambda u: len(self.b)), _s(spring), _r(lies), _r(schreib), _g(lambda u: self.p))
def packe(x, rate, art, guete=None):
    m = Speicher(); i = Info(0, rate, x.shape[1], art, 0, 0); h = lib().sf_open_virtual(C.byref(m.v), 0x20, C.byref(i), None)
    if not h: raise Exception('libsndfile kann das nicht schreiben')
    if guete is not None:
        d = C.c_double(guete)
        if lib().sf_command(h, 0x1300, C.byref(d), 8) != 1: raise Exception('Güte nicht angenommen')
    elif art == FLAC: d = C.c_double(1); lib().sf_command(h, 0x1301, C.byref(d), 8)      # am kleinsten, bleibt bitgenau
    x = np.ascontiguousarray(x, np.int16)
    for a in range(0, len(x), 4096):
        t = x[a:a + 4096]
        if lib().sf_writef_short(h, t.ctypes.data, len(t)) != len(t): raise Exception('Schreiben abgebrochen')
    lib().sf_close(h); return bytes(m.b)
def entpacke(b, komma=False):
    m = Speicher(b); i = Info(); h = lib().sf_open_virtual(C.byref(m.v), 0x10, C.byref(i), None)
    if not h: raise Exception('libsndfile kann das nicht lesen')
    y = np.zeros((i.n, i.kan), np.float32 if komma else np.int16); n = (lib().sf_readf_float if komma else lib().sf_readf_short)(h, y.ctypes.data, i.n); lib().sf_close(h); return y[:n]

# ---------- Mithörschwelle ----------
N = 2048; _tafel = {}
def bark(f): return 13 * np.arctan(.00076 * f) + 3.5 * np.arctan((f / 7500.) ** 2)
def tafel(rate):
    if rate not in _tafel:
        f = np.fft.rfftfreq(N, 1. / rate); z = np.floor(bark(f) * 2).astype(int); W = np.zeros((len(f), z.max() + 1)); W[np.arange(len(f)), z] = 1; W = W[:, W.sum(0) > 0]; m = (W * bark(f)[:, None]).sum(0) / W.sum(0)
        d = m[None, :] - m[:, None]; S = 10 ** ((15.81 + 7.5 * (d + .474) - 17.5 * np.sqrt(1 + (d + .474) ** 2)) / 10); k = np.maximum(20, (W * f[:, None]).sum(0) / W.sum(0)) / 1000
        ruhe = 3.64 * k ** -.8 - 6.5 * np.exp(-.6 * (k - 3.3) ** 2) + 1e-3 * k ** 4; voll = 32768. ** 2 * (np.hanning(N).sum() / 2) ** 2 / 2   # Vollausschlag = 100 dB: lauter Kopfhörer
        _tafel[rate] = W, S, voll * 10 ** ((np.minimum(ruhe, 90) - 100) / 10)
    return _tafel[rate]
def schwelle(x, y, rate):
    """Fehler gegen Mithörschwelle in dB: (Wert, den nur 1 % der Zeitfenster übersteigt, Mittel, schlimmstes Fenster)"""
    e = y - x; n = max(1, -(-(len(x) - N) // (N // 2)) + 1); L = (n - 1) * (N // 2) + N; x = np.pad(x, (0, max(0, L - len(x))), 'constant'); e = np.pad(e, (0, max(0, L - len(e))), 'constant'); W, S, ruhe = tafel(rate); w = np.hanning(N); aus = []
    for a in range(0, n, 256):
        i = np.arange(a, min(n, a + 256))[:, None] * (N // 2) + np.arange(N)[None]; X = np.abs(np.fft.rfft(x[i] * w, axis=1)) ** 2; E = np.abs(np.fft.rfft(e[i] * w, axis=1)) ** 2
        flach = np.exp(np.log(X + 1).mean(1)) / (X + 1).mean(1); ton = np.clip(10 * np.log10(flach) / -60, 0, 1)[:, None]; aus.append((E @ W) / np.maximum((X @ W) @ S * 10 ** (-(ton * 18 + (1 - ton) * 6) / 10), ruhe))
    r = np.concatenate(aus) + 1e-9; b = 10 * np.log10(r.max(1)); return float(np.percentile(b, 99)), float(10 * np.log10(r.mean())), float(b.max())

# ---------- Eine Aufnahme verpacken ----------
def naht(x, von, bis):
    """Die Stelle, an der eine Schleife zurückspringt, mit einem Stück davor und danach"""
    s = x[von:bis]; s = np.tile(s, -(-4 * N // len(s))) if len(s) < 4 * N else s; return np.concatenate((s[-2 * N:], s[:2 * N]))
def verpacke(x, rate, regel=SONST, ganz=False, schleife=None):
    """x: Samples x Kanäle, 16 Bit. Liefert (Daten, Art, Schwelle 99 %, Mittel, leiser in dB, Schwelle an der Schleifennaht)"""
    ab, erlaubt, mal = regel
    f = packe(x, rate, FLAC); y = entpacke(f)
    if y.shape != x.shape or (y != x).any(): raise Exception('FLAC ist nicht bitgenau')
    flac = f, 'flac', -90., -90., 0., -90.
    if ganz or len(x) < rate * .4: return flac      # Kurzes (Anschläge, einzelne Schwingungen) lohnt nicht
    n = len(x)
    if schleife and schleife[2]: t = x[schleife[0]:schleife[1]]; x = np.concatenate((x[:schleife[1]], np.tile(t, (-(-4096 // len(t)), 1))[:4096])); n = schleife[1]
    if schleife: schleife = schleife[:2]
    for q in STUFEN:
        if q < ab - 1e-6: continue
        g = 1.; v = None
        for _ in range(3):
            v = packe(np.round(x * g).astype(np.int16) if g < 1 else x, rate, VORBIS, q); k = entpacke(v, True)
            if len(k) != len(x): v = None; break
            spitze = float(np.abs(k).max())
            if spitze <= .9995: break
            g *= .998 / spitze; v = None
        if v is None or g < .977: continue
        if len(f) <= mal * len(v): return flac      # besser wird es nur noch größer
        y = entpacke(v)
        if np.abs(y - k * 32767.).max() > 2: continue
        w = [schwelle(x[:n, c].astype(float), y[:n, c] / g, rate) for c in range(x.shape[1])]; p, m, h = (max(a[i] for a in w) for i in range(3)); s = -90.
        if schleife: s = schwelle(naht(x[:, 0].astype(float), *schleife), naht(y[:, 0] / g, *schleife), rate)[2]        # springt der Fehler an der Naht, tickt es bei jedem Durchlauf
        if p <= erlaubt and m <= erlaubt - 9 and h <= erlaubt + 6 and s <= erlaubt + 2: return v, 'vorbis %.1f' % q, p, m, 20 * np.log10(g), s
    return flac

# ---------- SoundFont ----------
KOPF = struct.Struct('<20s5IBbHH')
def teile(b, a, e):
    while a + 8 <= e: n = struct.unpack_from('<I', b, a + 4)[0]; yield bytes(b[a:a + 4]), a + 8, n; a += 8 + n + (n & 1)
def riff(i, b): return i + struct.pack('<I', len(b)) + b + (b'\0' if len(b) & 1 else b'')
def lies(f):
    with open(f, 'rb') as d: b = d.read()
    if b[:4] != b'RIFF' or b[8:12] != b'sfbk': raise Exception(f + ' ist keine SoundFont')
    l = {}
    for i, a, n in teile(b, 12, len(b)):
        if i == b'LIST': l[b[a:a + 4]] = list(teile(b, a + 4, a + n))
    c = {i: (a, n) for t in l.values() for i, a, n in t}; a, n = c[b'shdr']
    if b'sm24' in c: raise Exception(f + ' hat 24 Bit, das kann dieses Werkzeug nicht')
    return b, l, c[b'smpl'][0], [KOPF.unpack_from(b, a + 46 * i) for i in range(n // 46 - 1)]
def schleifen(l):
    """Je Probe die Schleifenarten, mit denen sie gespielt wird (Generator 54, auch aus der allgemeinen Zone): 0 keine, 1 dauernd, 3 bis zum Loslassen"""
    b, t, _, _ = l; c = {i: (a, n) for i, a, n in t[b'pdta']}; z = lambda i, gr, k, o: struct.unpack_from('<H', b, c[i][0] + gr * k + o)[0]; aus = {}
    for i in range(c[b'inst'][1] // 22 - 1):
        a, e = z(b'inst', 22, i, 20), z(b'inst', 22, i + 1, 20); allg = 0
        for j in range(a, e):
            g = {z(b'igen', 4, k, 0): z(b'igen', 4, k, 2) for k in range(z(b'ibag', 4, j, 0), z(b'ibag', 4, j + 1, 0))}
            if 53 in g:
                m = g.get(54, allg) & 3; aus.setdefault(g[53], set()).add(0 if m == 2 else m)
            elif j == a: allg = g.get(54, 0)
    return aus
_akt = [None, None, None]
def probe(a):
    f, k, regel, ganz = a
    if _akt[0] != f: l = lies(f); _akt[:] = [f, l, schleifen(l)]
    b, _, o, s = _akt[1]; h = s[k]; x = np.frombuffer(b, '<i2', h[2] - h[1], o + 2 * h[1]).reshape(-1, 1); l = h[3] - h[1], h[4] - h[1], _akt[2].get(k) == {1}; return k, verpacke(x, h[5], regel, ganz, l if _akt[2].get(k, {0}) != {0} and 0 <= l[0] < l[1] <= len(x) else None)
def soundfont(f, ziel, pool):
    name = os.path.splitext(os.path.basename(f))[0]; b, l, _, s = lies(f); r = dict(pool.imap_unordered(probe, [(f, k, MEHR.get(name, SONST), name in GANZ) for k in range(len(s))], 4)); p = bytearray(); sh = b''
    for k, h in enumerate(s):
        d = r[k][0]; a = len(p); p += d + (b'\0' if len(d) & 1 else b'')
        sh += KOPF.pack(h[0], a, a + len(d), max(0, h[3] - h[1]), max(0, h[4] - h[1]), h[5], h[6], h[7], h[8], h[9] | 0x10)      # in SF3 zählen Anfang und Ende in Bytes, die Schleife ab Probenanfang
    sh += KOPF.pack(b'EOS', 0, 0, 0, 0, 0, 0, 0, 0, 0); alt = b''.join(bytes(b[a:a + n]).rstrip(b'\0') + b'\n' for i, a, n in l[b'INFO'] if i == b'ICMT')
    k = alt + u'Für Onnos Klavier verkleinert: Proben als FLAC und Ogg Vorbis verpackt, einzelne höchstens 0,2 dB leiser. Reduced for Onno\'s Piano: samples packed as FLAC and Ogg Vorbis, a few up to 0.2 dB quieter.\0'.encode('utf-8')
    info = b''.join(riff(i, struct.pack('<HH', 3, 1) if i == b'ifil' else b[a:a + n]) for i, a, n in l[b'INFO'] if i != b'ICMT') + riff(b'ICMT', k + (b'\0' if len(k) & 1 else b''))
    pd = b''.join(riff(i, sh if i == b'shdr' else b[a:a + n]) for i, a, n in l[b'pdta']); schreibe(ziel, riff(b'RIFF', b'sfbk' + riff(b'LIST', b'INFO' + info) + riff(b'LIST', b'sdta' + riff(b'smpl', bytes(p))) + riff(b'LIST', b'pdta' + pd))); return list(r.values())
def schreibe(ziel, b):
    d = os.path.dirname(ziel)
    if not os.path.isdir(d): os.makedirs(d)
    if os.path.splitext(ziel)[1] not in ('.sf3', '.ogg', '.flac', '.txt'): raise Exception('Das wäre keine kleine Klangdatei: ' + ziel)
    with open(ziel + '.neu', 'wb') as f: f.write(b)
    os.replace(ziel + '.neu', ziel)

# ---------- Studio ----------
def lieswav(f):
    with open(f, 'rb') as d: b = d.read()
    c = {i: (a, n) for i, a, n in teile(b, 12, len(b))}; art, kan, rate, _, _, bit = struct.unpack_from('<HHIIHH', b, c[b'fmt '][0]); a, n = c[b'data']; n = min(n, len(b) - a)
    if art != 1 or bit != 16: raise Exception(f + ': nur WAV mit 16 Bit')
    return np.frombuffer(b, '<i2', n // 2 // kan * kan, a).reshape(-1, kan), rate
def wav(a):
    f, ziel = a; x, rate = lieswav(f); r = verpacke(x, rate); e = '.flac' if r[1] == 'flac' else '.ogg'; schreibe(ziel + e, r[0])
    for w in ('.flac', '.ogg'):
        if w != e and os.path.exists(ziel + w): os.remove(ziel + w)
    return os.path.getsize(f), r, ziel + e

def summe(f):
    h = hashlib.sha256()
    with open(f, 'rb') as d:
        for t in iter(lambda: d.read(1 << 20), b''): h.update(t)
    return h.hexdigest()
def zeile(name, vor, nach, r):
    a = {}
    for x in r: a[x[1]] = a.get(x[1], 0) + 1
    v = [x for x in r if x[1] != 'flac']; return '%-16s %7.1f MB -> %6.1f MB  %s%s' % (name, vor / 1e6, nach / 1e6, ', '.join('%d %s' % (a[k], k) for k in sorted(a)), '' if not v else '  Fehler gegen Mithörschwelle: höchstens %.1f dB (99 %% der Zeit), im Mittel höchstens %.1f dB, an der Schleifennaht höchstens %.1f dB, leiser höchstens %.2f dB' % (max(x[2] for x in v), max(x[3] for x in v), max(x[5] for x in v), -min(x[4] for x in v)))
def main():
    a = sys.argv[1:]; wert = lambda s, sonst=None: a[a.index(s) + 1] if s in a else sonst
    if len(a) < 2: print(__doc__); return 2
    quelle, ziel, nur, studio = a[0], a[1], wert('--nur'), wert('--studio')
    if os.path.abspath(quelle).lower() == os.path.abspath(ziel).lower(): raise SystemExit('Quelle und Ziel sind derselbe Ordner')
    if nur is not None: namen = [x for x in nur.split(',') if x]
    else:
        with open(os.path.join(HIER, 'inhalt', 'daten', 'instrumente.txt'), encoding='utf-8-sig') as d: namen = sorted({os.path.splitext(os.path.basename(z.split('|')[3]))[0] for z in d if z.strip() and z[0] != '#'})
    lf = os.path.join(ziel, 'liste.txt'); alt = {}
    if os.path.exists(lf):
        with open(lf, encoding='utf-8') as d: alt = {z.split('|')[0]: z.rstrip('\n').split('|') for z in d if z.count('|') >= 3}
    def merke(k, v): alt[k] = [k] + v; schreibe(lf, ''.join('|'.join(alt[x]) + '\n' for x in sorted(alt)).encode('utf-8'))
    aus = []; t0 = time.time()
    if not os.path.isdir(ziel): os.makedirs(ziel)
    with open(os.path.join(ziel, '.gitignore'), 'w') as d: d.write('*\n')      # Erzeugtes gehört nicht in Git
    with Pool(int(wert('--kerne', '4'))) as pool:
        for n in sorted(namen, key=lambda n: n):
            f, z = os.path.join(quelle, n + '.sf2'), os.path.join(ziel, n + '.sf3')
            if not os.path.exists(f): print('%-16s FEHLT in %s' % (n, quelle)); aus.append(n); continue
            s = summe(f); regel = REGELN + (' ganz' if n in GANZ else ' %.1f %g %g' % MEHR.get(n, SONST))
            if os.path.exists(z) and alt.get(n, [''] * 4)[1:3] == [s, regel]: print(alt[n][3] + '  (war schon fertig)'); continue
            r = soundfont(f, z, pool)
            if summe(f) != s: raise SystemExit('ALARM: %s hat sich geändert' % f)
            t = zeile(n, os.path.getsize(f), os.path.getsize(z), r); merke(n, [s, regel, t]); print(t, flush=True)
        if studio:
            alle = sorted(glob.glob(os.path.join(studio, '*', '*.wav'))); h = hashlib.sha256()
            for f in alle: h.update((os.path.relpath(f, studio).replace('\\', '/') + summe(f)).encode('utf-8'))
            zi = os.path.join(ziel, 'studio'); soll = [(f, os.path.join(zi, os.path.splitext(os.path.relpath(f, studio))[0])) for f in alle]; da = [f for f in glob.glob(os.path.join(zi, '*', '*')) if f.endswith(('.ogg', '.flac'))]
            if alt.get('studio', [''] * 4)[1:3] == [h.hexdigest(), REGELN + ' %.1f %g %g' % SONST] and len(da) == len(soll): print(alt['studio'][3] + '  (war schon fertig)')
            else:
                r = pool.map(wav, soll, 4); fertig = {os.path.abspath(x[2]).lower() for x in r}
                for f in da:
                    if os.path.exists(f) and os.path.abspath(f).lower() not in fertig: os.remove(f)
                t = zeile('studio', sum(x[0] for x in r), sum(len(x[1][0]) for x in r), [x[1] for x in r]); merke('studio', [h.hexdigest(), REGELN + ' %.1f %g %g' % SONST, t]); print(t)
    ges = sum(os.path.getsize(os.path.join(o, f)) for o, _, fs in os.walk(ziel) for f in fs); print('Zusammen %.1f MB in %.0f s' % (ges / 1e6, time.time() - t0)); return 1 if aus else 0
if __name__ == '__main__': sys.exit(main())
