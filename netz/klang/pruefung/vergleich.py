# -*- coding: utf-8 -*-
"""Vergleicht den Motor der Webfassung mit der FluidSynth-Bibliothek des Programms: python netz/klang/pruefung/vergleich.py [trocken|hall]
Gleiche Klangdateien (klaenge-klein), gleiche Noten. Ausgabe je Instrument:
  Pegel    Unterschied im Gesamtpegel (dB)
  Verlauf  Unterschied der Lautstärke je 50 ms, Median und 95 % (dB), wo es lauter ist als -50 dB unter der Spitze
  Spektrum Unterschied je Terz 50 Hz bis 16 kHz, Median und größter (dB), Terzen bis 50 dB unter der lautesten
  Seite    Unterschied links minus rechts (dB)
  Ton      Versatz der Tonhöhe (Cent), aus dem Vergleich der lautesten Teiltöne
  Rest     Pegel der Differenz beider Wellen (dB), nur trocken sinnvoll"""
import sys, os, json, subprocess, tempfile
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from fs import *
sys.path.insert(0, R + 'netz/klang'); import klaenge
K = R + 'klaenge-klein/'; HIER = os.path.dirname(os.path.abspath(__file__))
def dll(a, hall):
    s = Fs(224, a['einst'].get('laut', .6)); ids = {}
    if not hall: L.delete_fluid_synth(s.y); s = Fs(224, a['einst'].get('laut', .6), synth__reverb__active=0, synth__chorus__active=0)
    for n, f in a['baenke']: ids[n] = L.fluid_synth_sfload(s.y, (f if '/' in f else K + f + '.sf3').encode('utf-8'), 0)
    p = 0; o = []; e = a['plan']
    for i in range(0, len(e), 6):
        t, art, k, x, y, z = e[i:i + 6]; k, x = int(k), x if art == 4 else int(x)
        if t > p: o.append(s.rechne(int(t - p))); p = int(t)
        if art == 1: s.an(k, x, int(y))
        elif art == 2: s.aus(k, x)
        elif art == 3: s.cc(k, x, int(y))
        elif art == 4: s.gen(k, int(x), y)
        elif art == 5: L.fluid_synth_pitch_bend(s.y, k, x)
        elif art == 6: assert L.fluid_synth_program_select(s.y, k, ids[x], int(y), int(z)) == 0
        elif art == 8: L.fluid_synth_all_sounds_off(s.y, k)
        elif art == 10: L.fluid_synth_set_custom_filter(s.y, 2, 2)
    if a['bis'] > p: o.append(s.rechne(a['bis'] - p))
    L.delete_fluid_synth(s.y); return np.concatenate(o)
def web(l):
    d = tempfile.mkdtemp(prefix='onno-klang-')
    for i, a in enumerate(l): a['aus'] = os.path.join(d, '%d.f32' % i)
    f = os.path.join(d, 'a.json'); json.dump(l, open(f, 'w')); r = subprocess.run(['node', os.path.join(HIER, 'rechne.mjs'), f], stdout=subprocess.PIPE, stderr=subprocess.STDOUT); t = r.stdout.decode('utf-8', 'replace').strip().split('\n')
    if r.returncode: raise Exception('\n'.join(t))
    aus = [np.fromfile(a['aus'], np.float32).reshape(-1, 2) for a in l]
    for x in os.listdir(d): os.remove(os.path.join(d, x))
    os.rmdir(d); return aus, [json.loads(x) for x in t]
db = lambda x: 20 * np.log10(np.maximum(x, 1e-9)); rms = lambda x: np.sqrt((x.astype(float) ** 2).mean() + 1e-20)
def terzen(x):
    n = 16384; w = np.hanning(n); P = sum(np.abs(np.fft.rfft(x[i:i + n].astype(float).mean(1) * w)) ** 2 for i in range(0, len(x) - n, n // 2)); f = np.fft.rfftfreq(n, 1 / 48000.); m = 50 * 2 ** (np.arange(26) / 3.); return np.array([10 * np.log10(P[(f >= c / 2 ** (1 / 6.)) & (f < c * 2 ** (1 / 6.))].sum() + 1e-12) for c in m])
def ton(x, y):
    n = min(len(x), 48000 * 4); w = np.hanning(n); X, Y = (np.abs(np.fft.rfft(a[:n].astype(float).mean(1) * w, 2 ** 19)) for a in (x, y)); aus = []
    for _ in range(6):
        k = int(X[500:200000].argmax()) + 500
        def ort(A, k): k = int(A[k - 40:k + 41].argmax()) + k - 40; a, b, c = np.log(A[k - 1:k + 2] + 1e-9); return k + .5 * (a - c) / (a - 2 * b + c)
        aus.append(1200 * np.log2(ort(Y, k) / ort(X, k))); X[max(0, k - 400):k + 400] = 0
    return float(np.median(aus))
def werte(x, y):
    n = 2400; h = lambda a: np.array([rms(a[i:i + n]) for i in range(0, len(a) - n, n)]); a, b = h(x), h(y); g = a > a.max() * 10 ** (-50 / 20.); v = np.abs(db(b[g]) - db(a[g])); p, q = terzen(x), terzen(y); t = p > p.max() - 50; d = np.abs(p - q)[t]
    return dict(Pegel=db(rms(y)) - db(rms(x)), Verlauf=(np.median(v), np.percentile(v, 95)), Spektrum=(np.median(d), d.max()), Seite=(db(rms(y[:, 0])) - db(rms(y[:, 1]))) - (db(rms(x[:, 0])) - db(rms(x[:, 1]))), Ton=ton(x, y), Rest=db(rms(x - y)) - db(rms(x)))
def zeige(name, w): print('%-20s Pegel %+.2f  Verlauf %.2f / %.2f  Spektrum %.2f / %.2f  Seite %+.2f  Ton %+.2f ct  Rest %.1f' % (name, w['Pegel'], w['Verlauf'][0], w['Verlauf'][1], w['Spektrum'][0], w['Spektrum'][1], w['Seite'], w['Ton'], w['Rest']), flush=True)
INS = [('Flügel', 'fluegel', 0, 0, (36, 60, 79), (40, 80, 118)), ('Altes Klavier', 'altesklavier', 0, 0, (45, 60, 76), (50, 90, 120)), ('E-Piano', 'epiano', 0, 0, (48, 64, 80), (60, 90, 120)), ('Kirchenorgel', 'kirchenorgel', 0, 0, (48, 60, 72), (90, 90, 90)), ('Lagerfeuer-Gitarre', 'lagerfeuer', 0, 0, (43, 55, 67), (60, 90, 120)), ('E-Bass', 'ebass', 0, 0, (28, 33, 40), (70, 90, 120)), ('Saxophon', 'saxophon', 0, 0, (55, 62, 70), (60, 90, 110)), ('Synth-Bass', 'synthbass', 0, 0, (28, 36, 48), (70, 100, 120)), ('Klarinette', 'klarinette', 0, 0, (55, 64, 76), (60, 90, 110)), ('Schlagzeug', 'schlagzeug', 0, 0, (48, 50, 54, 57), (50, 80, 100, 120)), ('Pauken', 'pauken', 0, 0, (40, 45, 52), (60, 90, 120)), ('Himmelschor', 'chorflaeche', 0, 0, (48, 60, 72), (90, 90, 90)),
       ('GU Pop-Schlagzeug', 'GeneralUser-GS', 128, 0, (36, 38, 42, 46, 42, 49), (100, 110, 64, 90, 100, 110)), ('GU Streicher', 'GeneralUser-GS', 0, 48, (48, 60, 72), (60, 90, 120)), ('GU Trompete', 'GeneralUser-GS', 0, 56, (55, 62, 70), (60, 90, 120)), ('GU Akkordeon', 'GeneralUser-GS', 0, 21, (48, 60, 72), (60, 90, 120)), ('GU Rockgitarre', 'GeneralUser-GS', 0, 30, (40, 52, 60), (60, 90, 120)), ('GU Glockenspiel', 'GeneralUser-GS', 0, 9, (72, 79, 84), (60, 90, 120))]
def auftrag(f, b, p, toene, st, hall):
    e = [0, 6, 0, 1, b, p]
    if hall: e += [0, 3, 0, 91, 50, 0, 0, 4, 0, 16, 200, 0, 0, 3, 0, 93, 30, 0]
    je = 38400
    for i, (t, v) in enumerate(zip(toene, st)): e += [i * je, 1, 0, t, v, 0]
    z = [(i * je + 28800, t) for i, t in enumerate(toene)]
    for t, x in z: e += [t, 2, 0, x, 0, 0]
    l = sorted((e[i:i + 6] for i in range(0, len(e), 6)), key=lambda x: x[0]); return dict(baenke=[[1, f]], plan=[y for x in l for y in x], bis=len(toene) * je + 48000, einst=dict(laut=.6, hall=hall, chor=hall))
def alle(teil, von):      # jedes Preset, das das Programm wählen kann; nennt nur, was hörbar abweichen könnte
    v = json.load(open(R + 'netz/klang/daten/verzeichnis.json', encoding='utf-8')); I = []
    for n in sorted(v):
        sf = klaenge.Sf(K + n + '.sf3'); z = {(p[0], p[1]): p[3] for p in sf.presets}
        for p in v[n]['presets']:
            t = sorted({k for x in z[p[0], p[1]] for k in range(x[0], x[1] + 1) if x[2] <= 85 <= x[3] and 21 <= k <= 108}); m = 8 if p[0] == 128 or 'schlag' in n or 'percussion' in n or 'drums' in n else 3
            I.append((n + ' %d/%d %s' % tuple(p), n, p[0], p[1], tuple(t[int((i + .5) * len(t) / m)] for i in range(m)), (50, 85, 118, 100, 60, 90, 80, 110)[:m] if m == 8 else (50, 85, 118)))
    I = I[teil::von]; R_ = []
    for k in range(0, len(I), 16):
        l = [auftrag(*(i[1:] + (False,))) for i in I[k:k + 16]]; y, _ = web(l)
        for i, a, b in zip(I[k:], l, y):
            w = werte(dll(a, False), b); R_.append((w['Rest'], abs(w['Pegel'])))
            if w['Rest'] > -25 or abs(w['Pegel']) > .1: zeige(i[0][:34], w)
    r = np.array(R_); print('geprüft %d, Rest Median %.1f dB, 90 %% besser als %.1f, schlechtester %.1f, Pegel höchstens %.2f dB daneben' % (len(r), np.median(r[:, 0]), np.percentile(r[:, 0], 90), r[:, 0].max(), r[:, 1].max()))
if __name__ == '__main__':
    if 'alle' in sys.argv: t = [int(x) for x in sys.argv[2:4]] or [0, 1]; alle(*t); sys.exit()
    hall = 'hall' in sys.argv; l = [auftrag(*(i[1:] + (hall,))) for i in INS]; y, z = web(l); print('mit Hall und Chorus' if hall else 'trocken')
    for i, a, b in zip(INS, l, y): zeige(i[0], werte(dll(a, hall), b))
