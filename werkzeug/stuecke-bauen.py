#!/usr/bin/env python3
"""Baut die klassischen Stücke mit freier Quelle (PDMX: CC0, Chopin: Fryderyk-Chopin-Institut, CC BY 4.0) aus den Vorlagen.

Aufruf:  python -I werkzeug/stuecke-bauen.py <Ordner mit den Quellen> <inhalt/Lieder> [Teil des Titels]

Jedes Stück bekommt zwei Hände in zwei Spuren, Tonart, Takt mit Auftakt, ein passendes Tempo, Lautstärken und, wo es hingehört,
Pedal. Die Marke „VORTRAG“ sagt dem Programm, dass Anschlag und Pedal in der Datei ernst gemeint sind.
"""
import os, struct, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from midi_kern import lies_midi, lies_kern, schreib, meta

PDMX, ZEN = 'pdmx-midi/', 'pdmx-zenodo/'
RASTER = sorted({i / 4 for i in range(1, 17)} | {i / 2 for i in range(9, 60)} | {i / 8 for i in range(1, 8)} | {i / 12 for i in range(1, 9)} | {1 / 16, 3 / 16})
STAERKE = {'pp': 40, 'p': 54, 'mp': 66, 'mf': 78, 'f': 94, 'ff': 108}

# Titel: Quelle, Taktart, Vorzeichen und was sonst nötig ist
#   teile     Ausschnitte der Quelle in Vierteln (fehlt: alles)          auftakt  Länge des Auftakts
#   takte     weitere Taktwechsel [(Viertel, 'z/n')]                     tempo    [(Viertel, Schläge je Minute als Viertel)]
#   rit       (Viertel vor Schluss, Anteil des Tempos am Ende)           dyn      [(Viertel, Zeichen)], ersetzt den Anschlag der Quelle
#   pedal     'quelle', 'bass' (mit jedem neuen Bass) oder Zahl (alle n Viertel)
#   weg/dazu  Berichtigungen: (Zeit, Ton) und (Hand, Zeit, Länge, Ton)   vor      kurze Vorschläge vor die Zeit rücken
S6, S7 = '6 Erste Klavierstücke/', '7 Große Komponisten/'
def schumann(nr, name, datei, **k): return ('Schumann - Jugendalbum %02d, %s' % (nr, name), dict(quelle=PDMX + 'Schumann-op68-%02d-%s.mid' % (nr, datei), ordner=S6 if nr in (1, 2, 3, 5, 8) else S7, **k))

KINDER = [ # Kinderalbum op. 39: Name, von, bis, Takt, Vorzeichen, Ordner, mehr
    ('Wintermorgen', 74, 202, '2/4', 2, S7, {}), ('Steckenpferdreiten', 203.5, 311.5, '3/8', 2, S7, {}), ('Mama', 314.5, 422.5, '3/4', 1, S7, {}),
    ('Die kranke Puppe', 522.5, 638.5, '2/4', -2, S6, {}), ('Begräbnis der Puppe', 640.5, 736.5, '2/4', -3, S6, {}), ('Walzer', 739.5, 994.5, '3/4', -3, S7, {}),
    ('Die neue Puppe', 996, 1081.5, '3/8', -2, S7, {}), ('Mazurka', 1084.5, 1240.5, '3/4', -1, S7, {}), ('Russisches Lied', 1242.5, 1302.5, '2/4', -1, S7, {}),
    ('Der Bauer spielt Harmonika', 1303.5, 1348.5, '2/4', -2, S7, dict(auftakt=1)), ('Kamarinskaja', 1350.5, 1448.5, '2/4', 2, S7, {}), ('Polka', 1450.5, 1526.5, '2/4', -2, S7, dict(vor=.11)),
    ('Italienisches Liedchen', 1528, 1601.5, '3/8', 2, S6, dict(vor=.1)), ('Deutsches Liedchen', 1669.5, 1768.5, '3/4', -3, S6, {}), ('Neapolitanisches Liedchen', 1770.5, 1878.5, '2/4', -3, S7, {}),
    ('Märchen der Kinderfrau', 1880.5, 1976.5, '2/4', 0, S7, {}), ('Die Hexe', 1978, 2114.5, '6/8', 1, S7, dict(auftakt=1.5)), ('Süße Träumerei', 2117.5, 2261.5, '3/4', 0, S7, {}),
    ('Lied der Lerche', 2264.5, 2348.5, '3/4', 1, S7, dict(vor=.11)), ('Der Leierkastenmann singt', 2351.5, 2447.5, '3/4', 1, S6, {}), ('In der Kirche', 2449.5, 2554, '2/4', 1, S7, {})]

STUECKE = [
    schumann(1, 'Melodie', 'Melodie', takt='4/4', vz=0, tempo=[(0, 80)], rit=(4, .8)),
    schumann(2, 'Soldatenmarsch', 'Soldatenmarsch', takt='2/4', vz=1, tempo=[(0, 116)]),
    schumann(3, 'Trällerliedchen', 'Traellerliedchen', takt='4/4', vz=0, tempo=[(0, 96)], rit=(4, .8)),
    schumann(5, 'Stückchen', 'Stueckchen', takt='4/4', auftakt=2, vz=0, tempo=[(0, 92)], rit=(4, .8)),
    schumann(6, 'Armes Waisenkind', 'Armes-Waisenkind', takt='2/4', auftakt=.5, vz=0, tempo=[(0, 40)], rit=(2, .8)),
    schumann(8, 'Wilder Reiter', 'Wilder-Reiter', takt='6/8', auftakt=.5, vz=0, tempo=[(0, 150)]),
    schumann(10, 'Fröhlicher Landmann', 'Froehlicher-Landmann', takt='4/4', auftakt=.5, vz=-1, tempo=[(0, 112)], rit=(2, .85)),
    # Am Ende steht „Vom Anfang ohne Wiederholungen bis zum Schluss“: erster Teil und zweiter Durchgang des zweiten Teils
    schumann(11, 'Sizilianisch', 'Sizilianisch', takt='6/8', auftakt=.5, teile=[(0, 144.5), (0, 24), (72, 120.5)], takte=[(120.5, '2/4'), (144.5, '6/8'), (145, '6/8')], vz=0, tempo=[(0, 112), (120.5, 118), (144.5, 112)], rit=(2, .8), vor=.13),
    # In Takt 41 (F-Dur-Teil) steht die rechte Hand der Vorlage eine Terz zu hoch, der gleiche Takt 43 und die C-Dur-Stelle zeigen es richtig
    schumann(12, 'Knecht Ruprecht', 'Knecht-Ruprecht', takt='2/4', vz=0, tempo=[(0, 126)], portato=True, wie=[('r', 80, 84, 2), ('r', 96, 100, 2), ('r', 128, 132, 2), ('r', 160, 164, 2)]),
    schumann(16, 'Erster Verlust', 'Erster-Verlust', takt='2/4', auftakt=.5, vz=1, tempo=[(0, 70)], rit=(2, .85), portato=True),
    ('Beethoven - Mondscheinsonate, 1. Satz', dict(quelle=PDMX + 'Beethoven-op27-2-Satz1+2.mid', ordner=S7, teile=[(0, 276)], takt='2/2', vz=4, tempo=[(0, 54)], rit=(8, .75), pedal='bass', begleitung=.4, weg=[(154, 51), (154, 50)], dazu=[('r', 154, 1, 50)],
        dyn=[(0, 'pp'), (16, 'p'), (124, 'p'), (140, 'mf'), (156, 'p'), (188, 'mp'), (204, 'p'), (240, 'pp')])),
    ('Mozart - Sonata facile KV 545, 2. Satz', dict(quelle=PDMX + 'Mozart-KV545-ganz.mid', ordner=S7, teile=[(590, 638), (686, 734), (782, 908)], takt='3/4', vz=1, tempo=[(0, 68)], weg=[(122, 54)], dazu=[('l', 122, .25, 53)],   # G7 vor c-Moll: F, nicht Fis
        rit=(3, .8))),
    ('Grieg - Arietta op. 12 Nr. 1', dict(quelle=PDMX + 'Grieg-op12-01-Arietta.mid', ordner=S7, takt='2/4', vz=-3, tempo=[(0, 44)], rit=(4, .7), pedal=1, begleitung=.3)),
    ('Grieg - Volksweise op. 12 Nr. 5', dict(quelle=PDMX + 'Grieg-op12-05-Volksweise.mid', ordner=S7, takt='3/4', auftakt=1, vz=3, tempo=[(0, 120)], rit=(6, .7), pedal='quelle', vor=.11)),
    ('Satie - Gnossienne 1', dict(quelle=ZEN + 'Satie-Gnossienne-1.mid', ordner=S7, takt='4/4', vz=-4, tempo=[(0, 92)], rit=(8, .8), pedal='bass', vor=.14, wie=[('l', 320, 304, 8), ('r', 320, 304, 8)])),
    ('Satie - Gnossienne 3', dict(quelle=ZEN + 'Satie-Gnossienne-3.mid', ordner=S7, takt='4/4', vz=0, tempo=[(0, 76)], rit=(6, .8), pedal='bass', vor=.08, dyn=[(0, 'p')])),
    ('Streabbog - Karussell-Walzer', dict(quelle=ZEN + 'Streabbog-Karussell-Walzer.mid', ordner=S6, takt='3/4', vz=0, tempo=[(0, 132)], rit=(3, .85))),
    ('Beyer - Übung Nr. 8', dict(quelle=ZEN + 'Beyer-08.mid', ordner=S6, takt='4/4', vz=0, tempo=[(0, 112)])),
    ('Beyer - Übung Nr. 9', dict(quelle=ZEN + 'Beyer-09.mid', ordner=S6, takt='3/4', vz=0, tempo=[(0, 116)])),
    ('Beyer - Übung Nr. 10', dict(quelle=ZEN + 'Beyer-10.mid', ordner=S6, takt='3/4', vz=0, tempo=[(0, 116)])),
    ('Beyer - Übung Nr. 38', dict(quelle=ZEN + 'Beyer-38.mid', ordner=S6, takt='4/4', vz=1, tempo=[(0, 104)])),
    ('Gurlitt - Andante F-Dur op. 82', dict(quelle=ZEN + 'Gurlitt-op82-kurz.mid', ordner=S6, takt='3/4', vz=-1, tempo=[(0, 92)], rit=(3, .85), pedal='quelle')),
    ('Gurlitt - Allegretto a-Moll op. 82', dict(quelle=ZEN + 'Gurlitt-op82-zweites.mid', ordner=S6, takt='2/4', vz=0, tempo=[(0, 84)], rit=(2, .85))),
    ('Chopin - Nocturne Es-Dur op. 9 Nr. 2', dict(quelle='chopin-nifc/009-1-KI-002.krn', ordner=S7, takt='12/8', auftakt=.5, vz=-3, tempo=[(0, 62), (186.5, 74), (204.5, 58)], rit=(6, .75), pedal='quelle',
        recht='Fryderyk Chopin Institute, CC BY 4.0, https://chopinscores.org')),
] + [('Tschaikowski - ' + n, dict(quelle=PDMX + 'Tschaikowski-op39-Kinderalbum-komplett.mid', ordner=o, teile=[(a, b)], takt=t, vz=v, tempo='quelle', rit=(2, .8), **k)) for n, a, b, t, v, o, k in KINDER]


def tempi_der_quelle(datei, a, b):
    d = open(datei, 'rb').read(); teil = struct.unpack('>H', d[12:14])[0]; p = 22; t = 0; r = [(0, 120)]; ende = p + struct.unpack('>I', d[18:22])[0]; st = 0
    while p < ende:
        w = 0
        while True:
            x = d[p]; p += 1; w = w << 7 | x & 127
            if x < 128: break
        t += w
        if d[p] & 128: st = d[p]; p += 1
        if st == 255:
            art, n = d[p], d[p + 1]
            if n > 127: n = (n & 127) << 7 | d[p + 2]; p += 1
            if art == 0x51: r.append((t / teil, 6e7 / int.from_bytes(d[p + 2:p + 5], 'big')))
            p += 2 + n
        else: p += 1 if st >> 4 in (12, 13) else 2
    vor = [x for x in r if x[0] <= a + .01][-1]; return [(0, vor[1])] + [(x[0] - a, x[1]) for x in r if a + .01 < x[0] < b - .01]


def rund(d):
    """MuseScore hält normale Noten zu 95 Prozent. Für das Notenbild zählt der geschriebene Wert."""
    for f in (1, 1 / .95):
        w = min(RASTER, key=lambda r: abs(r - d * f))
        if abs(w - d * f) < .004 + .004 * w: return w
    w = round(d * 2 + .2) / 2   # knapp vor dem halben Schlag abgesetzt
    return w if d > .4 and 0 < w - d < (.062 if w < 2.6 else .21) else .25 if abs(d - .3) < .006 else d


def lade(q, s):
    datei = os.path.join(q, s['quelle'])
    if datei.endswith('.krn'):
        h, ped, dyn, _ = lies_kern(datei); v = 56; stufen = []; auf = None
        for t, z in dyn:
            for a, w in (('pp', 42), ('p', 54), ('ff', 104), ('fz', 92), ('f', 88)):
                if a in z: stufen.append((float(t), w)); break
        for H in h.values():
            for n in H:
                n[:] = [float(n[0]), float(n[1]), n[2], 0, n[4]]; n[3] = ([w for t, w in stufen if t <= n[0] + .01] or [56])[-1]
        return h, [(float(t), an) for t, an in ped]
    sp, ped = lies_midi(datei); assert len(sp) == 2, datei
    h = {'r': [], 'l': []}; pedal = []; ab = 0
    for a, b in s.get('teile', [(0, 1e9)]):
        for i, k in enumerate('rl'): h[k] += [[n[0] - a + ab, min(n[1], b - n[0]), n[2], n[3]] for n in sp[i] if a - .001 <= n[0] < b - .001 and n[1] > 0]
        pedal += [(t - a + ab, an) for t, an in ped if a <= t < b]; ab += b - a
    return h, pedal


def vorschlaege(H, kurz):
    """Kurze Vorschläge, die auf der Zeit beginnen, kommen davor. Die Hauptnote rückt auf den Schlag."""
    H.sort(key=lambda n: (n[0], n[2])); z = sorted({round(n[0], 4) for n in H}); fertig = set()
    for t in z:
        if t in fertig: continue
        kette = []; x = t
        while True:
            g = [n for n in H if abs(n[0] - x) < .004 and n[1] <= kurz]
            if len(g) != 1: break
            nach = [n for n in H if abs(n[0] - x - g[0][1]) < .012 and n[2] != g[0][2]]
            if not nach: break
            kette.append(g[0]); x = min(n[0] for n in nach); fertig.add(round(x, 4))
        if not kette: continue
        weit = x - t; k = min(kurz, .125) if len(kette) == 1 else .0833
        for n in H:
            if abs(n[0] - x) < .004: n[0] = t; n[1] += weit
        for i, n in enumerate(kette): n[0] = t - k * (len(kette) - i); n[1] = k


def baue(titel, s, q, ziel):
    h, ped = lade(q, s); zeilen = []
    for hand, a, b, breit in s.get('wie', []):   # Takt a klingt wie Takt b
        neu = [[n[0] - b + a, n[1], n[2], n[3]] for n in h[hand] if b - .001 <= n[0] < b + breit - .001]; h[hand] = [n for n in h[hand] if not a - .001 <= n[0] < a + breit - .001] + neu
    for t, m in s.get('weg', []):
        treffer = [(k, n) for k in 'rl' for n in h[k] if abs(n[0] - t) < .01 and n[2] == m]; assert len(treffer) == 1, (titel, t, m, len(treffer)); h[treffer[0][0]].remove(treffer[0][1])
    for hand, t, d, m in s.get('dazu', []): h[hand].append([t, d, m, 70])
    erst = min(n[0] for k in 'rl' for n in h[k])
    for k in 'rl':
        if s.get('vor'): vorschlaege(h[k], s['vor'])
        for n in h[k]: n[1] = rund(n[1])
        # Gestoßene Achtel und Sechzehntel stehen in der Vorlage halb so lang da, geschrieben sind sie mit vollem Wert
        z = sorted({n[0] for n in h[k]}) + [1e9]
        if s.get('portato'):   # hier stehen gestoßene Noten mit zwei Dritteln ihres Werts
            for n in h[k]:
                if any(abs(n[1] - x) < .01 for x in (1 / 6, 1 / 3, 2 / 3)) and next(x for x in z if x > n[0] + .003) - n[0] > 1.5 * n[1] - .01: n[1] *= 1.5
        for n in h[k]:
            for kurz in (.25, .125):
                if abs(n[1] - kurz) < .004 and abs(n[0] / kurz / 2 - round(n[0] / kurz / 2)) < .01 and next(x for x in z if x > n[0] + .003) - n[0] > 2 * kurz - .003: n[1] = 2 * kurz; break
    if min(n[0] for k in 'rl' for n in h[k]) < 0: raise SystemExit(titel + ': beginnt vor null')
    # Doppelte Töne: in einer Hand der längere, in beiden Händen bleibt er dort, wo sonst nichts läge
    doppelt = 0
    for k in 'rl':
        g = {}
        for n in h[k]:
            x = (round(n[0], 3), n[2])
            if x in g: g[x][1] = max(g[x][1], n[1]); doppelt += 1
            else: g[x] = n
        h[k] = sorted(g.values(), key=lambda n: (n[0], n[2]))
    links = {(round(n[0], 3), n[2]): n for n in h['l']}
    for n in list(h['r']):
        x = links.get((round(n[0], 3), n[2]))
        if x: allein = sum(abs(y[0] - x[0]) < .003 for y in h['l']) == 1 and sum(abs(y[0] - n[0]) < .003 for y in h['r']) > 1; h['r' if allein else 'l'].remove(n if allein else x); doppelt += 1; 
    # Überlappende gleiche Töne, auch zwischen den Händen: der ältere hört auf
    alle = sorted([n for k in 'rl' for n in h[k]], key=lambda n: n[0]); letzt = {}
    for n in alle:
        v = letzt.get(n[2])
        if v and v[0] + v[1] > n[0]: v[1] = n[0] - v[0]
        letzt[n[2]] = n
    # Lautstärke
    zaehler, nenner = map(int, s['takt'].split('/')); lang = zaehler * 4 / nenner; auf = s.get('auftakt', 0); ende = max(n[0] + n[1] for n in alle); dyn = s.get('dyn')
    def staerke(t, v):
        if not dyn: return v
        i = max(j for j, x in enumerate(dyn) if x[0] <= t + .01); a = STAERKE[dyn[i][1]]
        if i + 1 == len(dyn): return a
        w = STAERKE[dyn[i + 1][1]]; r = dyn[i + 1][0] - 8; return a if t < r else a + (w - a) * (t - r) / 8
    for k in 'rl':
        for n in h[k]:
            v = staerke(n[0], n[3]); v = 40 + (v - 33) * .82 if not dyn else v   # MuseScore: p 49, mf 80, f 96
            oben = not any(abs(y[0] - n[0]) < .003 and y[2] > n[2] for y in h['r']) if k == 'r' else False
            f = (1.12 if oben else .9) if k == 'r' else .8
            if s.get('begleitung') and n[1] < s['begleitung']: f = .74
            if titel.endswith('Fröhlicher Landmann'): f = {'r': .76, 'l': 1.1}[k]   # Hier singt die linke Hand
            schwer = abs((n[0] - auf) / lang - round((n[0] - auf) / lang)) < .003; n[3] = int(max(22, min(118, round(v * f + (4 if schwer else 0)))))
    # Tempo
    a0, b0 = s.get('teile', [(0, 0)])[0]; tempo = tempi_der_quelle(os.path.join(q, s['quelle']), a0, b0) if s['tempo'] == 'quelle' else s['tempo']
    if s.get('rit'):
        n, f = s['rit']; basis = tempo[-1][1]; schritte = int(n * 2)
        tempo = [x for x in tempo if x[0] < ende - n] + [(ende - n + i / 2, basis * (1 - (1 - f) * (i + 1) / schritte)) for i in range(schritte)]
    # Pedal
    art = s.get('pedal')
    if art == 'quelle': pedal = ped
    elif art:
        if art == 'bass':
            z = []
            for t in sorted({n[0] for n in h['l']}):
                tief = min(n[2] for n in h['l'] if abs(n[0] - t) < .003)
                if tief < 52 and (not z or t - z[-1] >= .9): z.append(t)
        else: z = [auf + i * art for i in range(int((ende - auf) / art))]
        pedal = [x for i, t in enumerate(z) for x in ((t, True), ((z[i + 1] if i + 1 < len(z) else ende) - .04, False))]
    else: pedal = []
    # Schreiben
    T = lambda x: int(round(x * 480)); kopf = [(0, 0, meta(3, titel.encode('utf8'))), (0, 0, meta(7, b'VORTRAG')), (0, 0, meta(2, s.get('recht', 'PDMX, CC0 1.0').encode('utf8')))]
    if s['quelle'].endswith('.krn'): kopf.append((0, 0, meta(1, b'ONNO')))   # die Schreibweise der Töne steht im Loslassen
    for t, x in [(0, s['takt'])] + ([(auf, s['takt'])] if auf else []) + s.get('takte', []):
        z, n = map(int, x.split('/')); kopf.append((T(t), 0, meta(0x58, bytes([z, {1: 0, 2: 1, 4: 2, 8: 3}[n], 24, 8]))))
    kopf.append((0, 0, meta(0x59, bytes([s['vz'] & 255, 0]))))
    for t, b in tempo: kopf.append((T(t), 0, meta(0x51, int(round(6e7 / b)).to_bytes(3, 'big'))))
    spuren = [kopf]
    for kanal, k in enumerate('rl'):
        e = [(0, 0, meta(3, ('Rechte Hand' if k == 'r' else 'Linke Hand').encode()))]
        for n in h[k]: e += [(T(n[0]), 3, bytes([0x90 | kanal, n[2], n[3]])), (max(T(n[0]) + 20, T(n[0] + n[1])), 1, bytes([0x80 | kanal, n[2], n[4] if len(n) > 4 else 64]))]
        for t, an in pedal: e.append((T(max(0, t)), 2, bytes([0xB0 | kanal, 64, 127 if an else 0])))
        spuren.append(e)
    d = os.path.join(ziel, s['ordner'], titel + '.mid'); schreib(d, spuren)
    # Bericht
    weit = {k: max((max(y[2] for y in h[k] if abs(y[0] - n[0]) < .003) - min(y[2] for y in h[k] if abs(y[0] - n[0]) < .003), n[0]) for n in h[k]) for k in 'rl'}
    sek = 0; tt = tempo + [(ende, 1)]
    for i in range(len(tempo)): sek += max(0, min(ende, tt[i + 1][0]) - tt[i][0]) * 60 / tt[i][1]
    print('%-46s r%4d l%4d  %6.1f Viertel %4d s  Griff r %2d l %2d  Umfang %d-%d  Anschlag %d-%d  doppelt %d  Pedal %d  Rest %g' % (titel[:46], len(h['r']), len(h['l']), ende, sek, weit['r'][0], weit['l'][0], min(n[2] for n in alle), max(n[2] for n in alle), min(n[3] for n in alle), max(n[3] for n in alle), doppelt, len(pedal), round((ende - auf) % lang, 3)))


if __name__ == '__main__':
    if len(sys.argv) < 3: raise SystemExit(__doc__)
    for t, s in STUECKE:
        if len(sys.argv) < 4 or sys.argv[3].lower() in t.lower(): baue(t, s, sys.argv[1], sys.argv[2])
