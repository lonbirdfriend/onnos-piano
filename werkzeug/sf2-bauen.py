# Baut klaenge/lagerfeuer.sf2 (Lagerfeuer-Gitarre) aus den Aufnahmen von „Meta Steel Guitar“ (CC0 1.0, Meta Platforms, Inc.).
#   python -I werkzeug/sf2-bauen.py meta-open-sound-meta-steel-guitar-wav.zip klaenge/lagerfeuer.sf2
# Braucht nur numpy. Schreibt immer eine frische Datei und nie in eine vorhandene hinein: Die übrigen .sf2 sind Verweise auf Originale.
import os, struct, sys, zipfile
import numpy as np

quelle, ziel = sys.argv[1:3]
if os.path.exists(ziel) and os.path.basename(ziel) != 'lagerfeuer.sf2': sys.exit('Hier wird nur lagerfeuer.sf2 geschrieben, alles andere sind Verweise auf Originale')

# Aufgenommener Ton, Saite, tiefste und höchste Taste, Länge in Sekunden. Gewählt nach gleichmäßigem Ausklingen: Um F3 bis G3 schluckt der Gitarrenkörper viele Töne, dort springen Nachbarn ein
PLAN = [(40, 'LowE', 38, 40, 8.2), (41, 'LowE', 41, 42, 7), (43, 'LowE', 43, 43, 7), (45, 'A', 44, 45, 8.2), (46, 'A', 46, 46, 7.5), (48, 'A', 47, 48, 7.5), (50, 'D', 49, 50, 7), (51, 'D', 51, 51, 6), (52, 'D', 52, 53, 5.5),
        (56, 'D', 54, 56, 5), (58, 'D', 57, 58, 5.5), (60, 'G', 59, 60, 5.5), (62, 'G', 61, 62, 5.2), (63, 'B', 63, 64, 5), (65, 'B', 65, 65, 4.2), (67, 'B', 66, 67, 4.5), (69, 'HighE', 68, 69, 4), (70, 'HighE', 70, 71, 3.6),
        (72, 'HighE', 72, 73, 3.4), (74, 'HighE', 74, 75, 3), (76, 'HighE', 76, 77, 2.8), (79, 'HighE', 78, 79, 2.6), (81, 'HighE', 80, 82, 2.2), (84, 'HighE', 83, 86, 1.8)]
ANSCHLAG = {1: (0, 46), 2: (47, 84), 3: (85, 127)}; LANG = {1: .8, 2: 1, 3: 1}
OBEN = 74                  # ab hier klingt der leise Anschlag dünn: der mittlere übernimmt, mit etwas weniger Höhen
AUSKLANG = 5000            # Filter für diese leisen Zonen in Hertz
LOS = .85                  # Sekunden Nachklang nach dem Loslassen
NAMEN = ['C', 'Cs', 'D', 'Ds', 'E', 'F', 'Fs', 'G', 'Gs', 'A', 'As', 'B']

archiv = zipfile.ZipFile(quelle)
def lies(saite, stufe, m):
    b = archiv.read('INSGuitarSteel_String%s_Vel0%d_%s%d_01.wav' % (saite, stufe, NAMEN[m % 12], m // 12 - 1)); o = 12
    while o + 8 <= len(b):
        art, lang = b[o:o + 4], struct.unpack('<I', b[o + 4:o + 8])[0]
        if art == b'fmt ': kanaele, rate = struct.unpack('<HI', b[o + 10:o + 16]); bit = struct.unpack('<H', b[o + 22:o + 24])[0]
        if art == b'data': roh = np.frombuffer(b[o + 8:o + 8 + lang // 6 * 6], np.uint8).reshape(-1, 3).astype(np.int32)
        o += 8 + lang + (lang & 1)
    assert (kanaele, rate, bit) == (2, 48000, 24)
    x = (roh[:, 0] << 8 | roh[:, 1] << 16 | roh[:, 2] << 24) >> 8
    return x.reshape(-1, 2).mean(1) / 2.0 ** 23
R = 48000

def verstimmt(x, m):       # Abweichung in Cent, aus Grundton und Obertönen gewichtet
    s = x[int(.12 * R):int(.12 * R) + 2 ** 16]; n = 2 ** 19; S = np.abs(np.fft.rfft(s * np.hanning(len(s)), n)); f = 440 * 2 ** ((m - 69) / 12.0); w = []
    for h in (1, 2, 3):
        a, b = int(f * h * .97 * n / R), int(f * h * 1.03 * n / R); k = a + int(np.argmax(S[a:b])); w.append((S[k], 1200 * np.log2(k * float(R) / n / h / f)))
    return max(-20, min(20, sum(a * c for a, c in w) / sum(a for a, c in w)))

def hochpass(x):           # Lautheit ohne Körperrumpeln: einfacher Hochpass um 200 Hz
    f = np.fft.rfftfreq(len(x), 1.0 / R); return np.fft.irfft(np.fft.rfft(x) * (f / np.sqrt(f ** 2 + 200.0 ** 2)), len(x))

def bereite(saite, stufe, m, dauer):
    x = lies(saite, stufe, m); x = x - np.mean(x[-4800:]); spitze = np.abs(x).max(); an = int(np.argmax(np.abs(x) > spitze * .08)); ab = max(0, an - int(.003 * R)); x = x[ab:]
    cent = verstimmt(x, m); n = min(len(x), int(dauer * LANG[stufe] * R)); x = x[:n].copy(); v = int(.0015 * R); x[:v] *= .5 - .5 * np.cos(np.pi * np.arange(v) / v)
    z = int(n * .45); x[-z:] *= np.cos(np.pi / 2 * np.arange(z) / z) ** 2   # die letzten 45 Prozent laufen weich auf null
    h = hochpass(x[:int(.6 * R)]); laut = np.sqrt(np.mean(h[:int(.45 * R)] ** 2)); return x, cent, laut

proben = []; zonen = []
for m, saite, von, bis, dauer in PLAN:
    for stufe in (1, 2, 3):
        if stufe == 1 and m >= OBEN: continue
        x, cent, laut = bereite(saite, stufe, m, dauer); soll = 10 ** (-(max(0, m - 60) * .12) / 20)   # oben von Natur aus etwas zarter
        proben.append(('%s%d-%d' % (NAMEN[m % 12], m // 12 - 1, stufe), m, cent, x * soll / laut)); nr = len(proben) - 1; a, b = ANSCHLAG[stufe]
        if stufe == 2 and m >= OBEN: zonen.append((von, bis) + ANSCHLAG[1] + (nr, AUSKLANG))
        zonen.append((von, bis, a, b, nr, 0))
# Einzelne harte Anschläge ragen heraus. Die obersten Dezibel werden weich gerundet, damit der Rest nicht leiser sein muss
grenze = np.percentile([np.abs(p[3]).max() for p in proben], 80); daten = []; kopf = []; platz = 0
for name, m, cent, x in proben:
    x = x / grenze; g = .8; ueber = np.abs(x) > g; x[ueber] = np.sign(x[ueber]) * (g + (1 - g) * np.tanh((np.abs(x[ueber]) - g) / (1 - g))); y = np.round(x * 31500 + np.random.RandomState(m).uniform(-.5, .5, len(x))).astype('<i2'); y[0] = y[-1] = 0
    daten.append(y); kopf.append((name, platz, platz + len(y), m, cent)); daten.append(np.zeros(46, '<i2')); platz += len(y) + 46

def stueck(art, d): return art + struct.pack('<I', len(d)) + d + (b'\0' if len(d) & 1 else b'')
def liste(art, *teile): return stueck(b'LIST', art + b''.join(teile))
def text(t): t = t.encode('latin-1') + b'\0'; return t + (b'\0' if len(t) & 1 else b'')
def zeit(s): return int(round(1200 * np.log2(s)))
gen = []; bag = []
def zone(*g): bag.append(len(gen)); gen.extend(g)
def paar(a, b): return a | b << 8
zone((38, zeit(LOS)), (34, zeit(.001)))                                                                       # gilt für alle: Nachklang, Einschwingen
for von, bis, va, vb, nr, filt in sorted(zonen):
    g = [(43, paar(von, bis)), (44, paar(va, vb))]
    if filt: g.append((8, int(round(1200 * np.log2(filt / 8.176)))))
    zone(*(g + [(54, 0), (53, nr)]))
def genliste(l): return b''.join(struct.pack('<Hh', a, w) if w < 32768 else struct.pack('<HH', a, w) for a, w in l) + struct.pack('<HH', 0, 0)
def n20(t): return t.encode('latin-1')[:19].ljust(20, b'\0')
info = liste(b'INFO', stueck(b'ifil', struct.pack('<HH', 2, 1)), stueck(b'isng', text('EMU8000')), stueck(b'INAM', text('Lagerfeuer-Gitarre')), stueck(b'ICOP', text('CC0 1.0 (gemeinfrei)')), stueck(b'ICMT', text('Aufnahmen: Meta Steel Guitar, Meta Platforms, Inc., CC0 1.0, https://github.com/facebookincubator/Meta-open-sound. Zusammengestellt mit werkzeug/sf2-bauen.py')))
shdr = b''.join(n20(n) + struct.pack('<IIIIIBbHH', a, b, a, b, R, m, -int(round(c)), 0, 1) for n, a, b, m, c in kopf) + n20('EOS') + b'\0' * 26
pdta = liste(b'pdta', stueck(b'phdr', n20('Lagerfeuer-Gitarre') + struct.pack('<HHHIII', 0, 0, 0, 0, 0, 0) + n20('EOP') + struct.pack('<HHHIII', 0, 0, 1, 0, 0, 0)), stueck(b'pbag', struct.pack('<HHHH', 0, 0, 1, 0)), stueck(b'pmod', b'\0' * 10), stueck(b'pgen', struct.pack('<HHHH', 41, 0, 0, 0)),
             stueck(b'inst', n20('Lagerfeuer-Gitarre') + struct.pack('<H', 0) + n20('EOI') + struct.pack('<H', len(bag))), stueck(b'ibag', b''.join(struct.pack('<HH', a, 0) for a in bag + [len(gen)])), stueck(b'imod', b'\0' * 10), stueck(b'igen', genliste(gen)), stueck(b'shdr', shdr))
inhalt = b'sfbk' + info + liste(b'sdta', stueck(b'smpl', np.concatenate(daten).tobytes())) + pdta
neu = ziel + '.neu'
with open(neu, 'wb') as f: f.write(b'RIFF' + struct.pack('<I', len(inhalt)) + inhalt)
os.replace(neu, ziel)      # immer eine frische Datei, nie in eine vorhandene hineinschreiben
print('%s: %.1f MB, %d Aufnahmen, %d Zonen, Tasten %d bis %d' % (ziel, len(inhalt) / 1e6, len(proben), len(zonen), PLAN[0][2], PLAN[-1][3]))
