# -*- coding: utf-8 -*-
"""Ein ganzes Studio-Beispiel: python netz/klang/pruefung/studio.py <song> [<WAV vom Programm: Klavier.exe --songwav song wav>]
Schreibt die Noten wie Studio.Toene und Ablauf.Vor auf, rechnet sie mit der FluidSynth-Bibliothek und mit dem Motor der Webfassung samt Begrenzer und vergleicht. Nur für Songs ohne Feinheiten und eigene Klänge."""
import sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from vergleich import *
ECHO, ERSTER = 96, 32; WEISS = [0, 2, 4, 5, 7, 9, 11]; STUFEN = [0, 1, 2, -4, -3, -2]; GRUND = [0, 2, 4, 5, 7, 9]; MOLL = [0, 1, 1, 0, 0, 1]
SETS = {'Pop-Schlagzeug': (0, 1.25), 'Rock-Schlagzeug': (16, 1.1), 'Hip-Hop-Maschine': (25, 1.2), 'Disco-Maschine': (26, 1.1), 'Roboter-Schlagzeug': (24, 1.2), 'Besen-Schlagzeug': (40, 1.4), 'Orchester-Schlagzeug': (48, 1.3)}
def stufe(m, um):
    if um == 0: return m
    o, r = divmod(m, 12); plus = 0
    if r not in WEISS: plus = 1; r -= 1
    s = max(0, o * 7 + WEISS.index(r) + um); return s // 7 * 12 + WEISS[s % 7] + plus
def drin(t, a): return (t - GRUND[a]) % 12 in (0, 7, 3 if MOLL[a] else 4)
def karte(i):
    kl = i['kl']; k = []
    for m in range(128):
        t = m + i['lage']; ok = not kl or t in kl
        if not ok:
            for o in range(12, 128, 12):
                for x in (t + o, t - o):
                    if not ok and x in kl: t = x; ok = True
        k.append(t if ok else kl[(m - 36) % len(kl)])
    return k
def lade(song):
    ins = {}
    for z in open(R + 'inhalt/daten/instrumente.txt', encoding='utf-8-sig'):
        t = z.strip().split('|')
        if len(t) > 7 and z[0] != '#': ins[t[1]] = dict(f=os.path.basename(t[3])[:-4], bank=int(t[4]), prog=int(t[5]), lage=int(t[6]), pegel=float(t[7]), kl=[x for b in (t[8].split(',') if len(t) > 8 and t[8] else []) for x in range(int(b.split('-')[0]), int(b.split('-')[-1]) + 1)])
    for n, (p, l) in SETS.items(): ins[n] = dict(f='GeneralUser-GS', bank=128, prog=p, lage=0, pegel=l, kl=[])
    kraft = dict(z.strip().rsplit('|', 1) for z in open(R + 'inhalt/daten/studio/pegel.txt', encoding='utf-8-sig') if '|' in z); mu, bl, sp, bpm, har = [], [], [], 0, []
    for z in open(song, encoding='utf-8-sig'):
        t = z.rstrip('\r\n').split('|')
        if t[0] == 'KlavierStudio': bpm = float(t[2])
        elif t[0] == 'harmonie': har = [int(c) for c in t[1]]
        elif t[0] == 'spur': sp.append(dict(laut=float(t[1]), hall=float(t[3]), echo=float(t[4]), schweben=float(t[5]), dumpf=float(t[6])))
        elif t[0] == 'muster':
            i = dict(ins[t[5]], name=t[5]); f = float(kraft.get(t[1], 1)); f = 1 if abs(f - 1) < .03 else round(f * 20) / 20.; i['pegel'] *= f; mu.append(dict(art=t[2], folgt=t[3] == '1', lang=float(t[4]), mit=i, n=[]))
        elif t[0] == 'n': mu[-1]['n'].append((float(t[1]), float(t[2]), int(t[3]), int(t[4])))
        elif t[0] == 'block': bl.append((int(t[1]), mu[int(t[2])], float(t[3]), float(t[4]), int(t[5])))
        elif t[0] != 'spurname': raise Exception('kann ich hier nicht: ' + z)
    return bpm, har, sp, bl
def plan(song):
    bpm, har, sp, bl = lade(song); nr = {}; toene = []; baenke = {}; e = []; key = lambda b: (b[0], b[1]['mit']['name'], b[1]['mit']['pegel'])
    for b in bl: nr.setdefault(key(b), ERSTER + len(nr)); baenke.setdefault(b[1]['mit']['f'], len(baenke) + 1)
    for spur, m, start, lang, um in bl:
        k = karte(m['mit']); r = 0.
        while r < lang - 1e-6:
            for T, D, M, V in m['n']:
                t = r + T
                if t >= lang - 1e-6: continue
                a = har[max(0, min(63, int((start + t + 1e-6) / 4)))]; x = M if um == 0 or m['art'] == 'beat' else stufe(M, um); ton = x
                if m['folgt']: ton = (x - 1 if D >= .5 and not drin(x, a) and drin(x - 1, a) else x) if m['art'] == 'melodie' else stufe(x, STUFEN[a])
                toene.append((start + t, max(.05, min(D - .02, lang - t)), nr[key((spur, m))], k[ton], V, spur))
            r += m['lang']
    toene.sort(key=lambda x: x[0]); bis = max(4, max(b[2] + b[3] for b in bl)); n = max(sum(1 for c in bl if c[2] <= b[2] and c[2] + c[3] > b[2]) for b in bl); enge = 1 if len(bl) < 7 or n <= 6 else math.sqrt(6. / n)
    for b in bl:
        kan, i, s = nr[key(b)], b[1]['mit'], sp[b[0]]
        if any(x[1] == 6 and x[2] == kan for x in e): continue
        for c in (kan, kan + ECHO): e.append((0, 6, c, baenke[i['f']], i['bank'], i['prog']))
        for c, ec in ((kan, 0), (kan + ECHO, 1)):
            hall = min(1, s['hall'] + .2) if ec else s['hall']; e.append((0, 3, c, 7, int(min(127, 100 * math.sqrt(np.float32(i['pegel']) * enge * s['laut'] * ((.15 + s['echo'] * .7) if ec else 1)))), 0)); e += [(0, 3, c, 91, int(127 * hall), 0), (0, 4, c, 16, hall * 520, 0), (0, 3, c, 93, int(127 * s['schweben']), 0), (0, 4, c, 15, s['schweben'] * 900, 0), (0, 4, c, 8, -6200 * s['dumpf'] - (900 if ec else 0), 0)]
    # Ablauf.Vor in Schritten von 80 Samples
    aus, echo, idx, t, pos, m = [], [], 0, 0, 0., 0.; d = 80 / 48000. * bpm / 60
    def an(k, ton, v, ende):
        for x in [x for x in aus if x[1:] == (k, ton)]: e.append((t, 2, k, ton, 0, 0)); aus.remove(x)
        e.append((t, 1, k, ton, max(1, min(127, v)), 0)); aus.append((ende, k, ton))
    while idx < len(toene) or aus or echo or pos < bis - 1e-9:
        mneu = m + d
        for x in [x for x in aus if x[0] <= mneu]: e.append((t, 2, x[1], x[2], 0, 0)); aus.remove(x)
        for x in [x for x in echo if x['T'] <= mneu]:
            echo.remove(x); an(x['K'], x['ton'], int(x['V'] * x['kraft']), mneu + x['D'])
            if x['nr'] < 4 and x['kraft'] * x['V'] > 14: echo.append(dict(x, T=x['T'] + .75, kraft=x['kraft'] * .68, nr=x['nr'] + 1))
        pn = pos + d
        while idx < len(toene) and toene[idx][0] < pn - 1e-9:
            T, D, k, ton, v, spur = toene[idx]; idx += 1; an(k, ton, v, m + T - pos + D)
            if sp[spur]['echo'] > .02: echo.append(dict(T=m + T - pos + .75, D=min(D, .7), kraft=.8, K=k + ECHO, ton=ton, V=v, nr=1))
        pos = pn; m = mneu; t += 80
    return dict(baenke=[[i, f] for f, i in baenke.items()], plan=[float(y) for x in e for y in x], bis=int(math.ceil(bis * 60 / bpm * 48000 / 4800.)) * 4800, einst=dict(laut=.5, hall=True, chor=True)), len(toene)
def begrenze(x):      # Begrenzer.Rechne
    sp = np.abs(x).max(); st = x.reshape(-1, 4800, 2); p = np.abs(st).max(axis=(1, 2)); p = np.sort(p[p > sp * .05]); g = min(3, .93 / p[min(len(p) - 1, len(p) * 8 // 10)], 1.7 * .93 / sp); m = np.abs(x.reshape(-1, 48, 2)).max(axis=(1, 2)) * g; b = np.where(m > .93, .93 / np.maximum(m, 1e-9), 1); n = len(b); q = np.pad(b, 6, 'constant', constant_values=1); mi = np.min([q[i:i + n] for i in range(13)], 0); a = 1.
    for i in range(n): a = mi[i] = min(mi[i], a + (1 - a) * .012 + .00005)
    q = np.pad(mi, 6, 'constant'); z = np.pad(np.ones(n), 6, 'constant'); gl = sum(q[i:i + n] for i in range(13)) / sum(z[i:i + n] for i in range(13)); nx = np.append(gl[1:], gl[-1]); f = (gl[:, None] + (nx - gl)[:, None] * np.arange(48) / 48.).reshape(-1) * g; return np.clip(x * f[:, None], -.955, .955)
def bericht(was, x, y):
    n = min(len(x), len(y)); w = werte(x[:n], y[:n]); zeige(was, w); k = 48000 * 4; print('   Pegel je 4 s (dB):', ' '.join('%+.2f' % (db(rms(y[i:i + k])) - db(rms(x[i:i + k]))) for i in range(0, n - k + 1, k)))
if __name__ == '__main__':
    a, n = plan(sys.argv[1]); print('%d Noten, %d Ereignisse, %.1f s' % (n, len(a['plan']) // 6, a['bis'] / 48000.)); y, z = web([dict(a, o=dict(ausklang=False))]); print('Webmotor: %.1f s gerechnet, Echtzeit x%.1f' % (z[0]['ms'] / 1000., a['bis'] / 48. / z[0]['ms'])); y = y[0]; x = dll(a, True)[:len(y)]
    bericht('roh, DLL zu Web', x, y); X, Y = begrenze(x), begrenze(y); bericht('mit Begrenzer', X, Y)
    if len(sys.argv) > 2 and os.path.exists(sys.argv[2]):
        from scipy.io import wavfile; o = wavfile.read(sys.argv[2])[1] / 32768.; n = min(len(o), len(Y)) - 5 * 4800; print('WAV vom Programm: %.1f s' % (len(o) / 48000.)); bericht('Programm zu Web', o[:n], Y[:n]); bericht('Programm zu DLL hier', o[:n], X[:n])
