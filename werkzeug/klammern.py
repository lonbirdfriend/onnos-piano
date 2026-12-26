#!/usr/bin/env python3
"""Bereinigt mitgelieferte Stücke vom Mutopia Project, deren MIDI-Datei nicht so läuft, wie die Noten gemeint sind.

LilyPond schreibt Wiederholungen ohne \\unfoldRepeats nur einmal in die MIDI-Datei, dafür erste und zweite Klammer direkt
hintereinander, und ein Da capo gar nicht. Hier läuft jedes Stück einmal schlüssig durch: ohne Wiederholung, die erste Klammer
fehlt, es geht gleich in die zweite. Das gilt, wo die erste Klammer nur zurückführt. Gehören beide Schlüsse zur Form, ist die
Wiederholung ausgeschrieben. Ein Da capo ist ausgeschrieben, wenn das Stück sonst mittendrin aufhören würde.

Aufruf:  python -I werkzeug/klammern.py <inhalt/Lieder> [--aus <Ordner mit den Originalen>] [--zeig]

Jede Datei wird an ihrer Prüfsumme erkannt. Ist sie schon bereinigt, bleibt sie liegen. Ist sie weder das Original noch bereinigt,
bricht das Werkzeug ab. --zeig nennt nur die Liste. Die Originale liegen beim Mutopia Project (Mutopia-Quellen.txt) und im Verlauf.
"""
import hashlib, os, struct, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from midi_kern import meta, vlq

S6, S7 = '6 Erste Klavierstücke/', '7 Große Komponisten/'
# Stück: was bleibt und warum. Zeiten in Vierteln der Originaldatei, Takte so gezählt wie in der Originaldatei (Auftakt = Takt 1).
#   teile      Ausschnitte, die hintereinander erklingen        takte   was wegfällt oder dazukommt, für Menschen
#   auftakt    Ende des Auftakts und Taktart, wenn die Datei ihn verschweigt (dann säßen alle Taktstriche falsch)
#   vorschlag  so lang sind Vorschläge, die vor der Schnittstelle stehen und zum Takt danach gehören
#   weg        (Zeit, Ton), die niemand spielen soll             alt, neu  Prüfsummen (MD5) der Dateien
LISTE = [
    ('Bach (Notenbüchlein) - Menuett B-Dur (BWV Anh. 118)', dict(ordner=S6, teile=[(0, 21), (24, 72), (75, 78)], takte='Takt 8 und 25 weg', grund='erste Klammern beider Teile',
        alt='24283d76c9cd786b6de7fc3ae969a10f', neu='4c69f6182ea34f7db827934567ac2903')),
    ('Bach (Notenbüchlein) - Menuett a-Moll (BWV Anh. 120)', dict(ordner=S6, teile=[(0, 36), (37, 85)], auftakt=(1, 3, 4), takte='stummes Viertel zwischen den Teilen (Takt 13) weg', grund='in den Noten nur ein Platzhalter vor dem Auftakt des zweiten Teils; Auftakt eingetragen',
        alt='11fb5f83bfab8247ce5387621280b3a9', neu='b09c79ec43abdb6e98a9b57192c9b067')),
    ('Beethoven - Für Elise', dict(ordner=S7, teile=[(0, 11), (12, 33), (34.5, 157)], auftakt=(.5, 3, 8), takte='Takt 9 und 24 weg', grund='erste Klammern beider Teile',
        alt='e6d43b908a236137aa7fa74be2e55ba5', neu='81d74106a6dc5d1ba1918d7bbfdbd253')),
    ('Beethoven - Menuett Es-Dur (WoO 82)', dict(ordner=S7, teile=[(0, 48), (96, 150), (204, 240), (276, 321), (0, 48), (96, 150)], auftakt=(1, 3, 4), takte='Menuett, Trio, Menuett, jeder Teil einmal', grund='„Menuetto da capo“ fehlte, das Stück hörte nach dem Trio in As-Dur auf',
        alt='08332779a5de68bdd620f68b69126568', neu='eb21f02675da0451e3c7c9e49ae51b0c')),
    ('Burgmüller - Etüde 01 - Aufrichtigkeit', dict(ordner=S7, teile=[(0, 60), (64, 92)], takte='Takt 16 weg', grund='erste Klammer des zweiten Teils',
        alt='1649a0b3954acf65760d3c1b410c806b', neu='d78495849ed70ff690e415a75391a61e')),
    ('Burgmüller - Etüde 02 - Arabeske', dict(ordner=S7, teile=[(0, 18), (20, 52), (54, 66)], takte='Takt 10 und 27 weg', grund='erste Klammern beider Teile',
        alt='f59ac32183eca9180a489984ca4a1780', neu='10acef59cbcc02508980f00aa8678ae1')),
    ('Burgmüller - Etüde 05 - Unschuld', dict(ordner=S7, teile=[(0, 21), (24, 51)], takte='Takt 8 weg', grund='erste Klammer des ersten Teils',
        alt='aa425df184d81e534fa57f97be3d0b5e', neu='76577bb6db45685b91bbe9692673abad')),
    ('Burgmüller - Etüde 06 - Fortschritt', dict(ordner=S7, teile=[(0, 64), (0, 32)], takte='Takt 1 bis 8 am Ende noch einmal', grund='„D.C. al Fine“ fehlte, das Stück hörte auf E-Dur auf',
        alt='781ec3c9b5b77684d52b69bd0e4b5c8e', neu='efd7d9d1242131ff01e0e7fceecfd94e')),
    ('Burgmüller - Etüde 07 - Der klare Bach', dict(ordner=S7, teile=[(0, 64), (0, 32)], takte='Takt 1 bis 8 am Ende noch einmal', grund='„D.C. al Fine“ fehlte, das Stück hörte auf D7 auf',
        alt='db264c8b4195ee5fdafd91cb8bfe0b16', neu='8be330d034bab182faff49a69309bdb6')),
    ('Burgmüller - Etüde 08 - Die Anmutige', dict(ordner=S7, teile=[(0, 48), (0, 24)], takte='Takt 1 bis 8 am Ende noch einmal', grund='„D.C. al Fine“ fehlte, das Stück hörte auf C7 auf',
        alt='402044ec84a805e3f87f537176594295', neu='eddb2bf72b0f90c163080ba4b0e0ea85')),
    ('Burgmüller - Etüde 11 - Die Bachstelze', dict(ordner=S7, teile=[(0, 42), (44, 60)], takte='Takt 22 weg', grund='erste Klammer des zweiten Teils',
        alt='15559da85f8470697116f23e69c0d153', neu='f784def1c4ff432a331300ac4ae514a3')),
    ('Burgmüller - Etüde 13 - Trost', dict(ordner=S7, teile=[(0, 88), (92, 108)], takte='Takt 23 weg', grund='erste Klammer des zweiten Teils',
        alt='310d2bb844bbc4d183b342ad809688d0', neu='93928d8a0db0114b60db61e62b3ef81c')),
    # Der Vorschlag am Anfang (43 Ticks) schob in der Datei jeden Ton hinter seinen Taktstrich
    ('Burgmüller - Etüde 14 - Steirischer Tanz', dict(ordner=S7, teile=[(43 / 384, 105 + 43 / 384), (106.5 + 43 / 384, 109.5 + 43 / 384), (43 / 384, 82.5 + 43 / 384)], vorschlag=43 / 384, takte='erste Klammer in Takt 36 weg, Takt 1 bis 28 am Ende noch einmal', grund='erste Klammer; „D.C. al Fine“ fehlte, das Stück hörte in C-Dur auf; alles um den Vorschlag am Anfang verschoben',
        alt='13b19d22a0ae39f8c126bbcc8141cf78', neu='48ef7df37f7c89abf08516f7baca2082')),
    ('Chopin - Walzer h-Moll op. 69 Nr. 2', dict(ordner=S7, teile=[(0, 190), (193, 436)], auftakt=(1, 3, 4), takte='Takt 65 weg (vom zweiten Viertel in Takt 64 bis zum ersten in Takt 65)', grund='erste Klammer; Auftakt eingetragen, alle Taktstriche saßen ein Viertel zu früh',
        alt='ef79cc7710d2e59e201a6c739d3de8b5', neu='c8e750471c53f14f8732457de306098d')),
    ('Mozart - Türkischer Marsch', dict(ordner=S7, teile=[(0, 191), (192, 256)], auftakt=(1, 2, 4), vorschlag=36 / 384, weg=[(192 - 33 / 384, 69)], takte='Takt 97 (ein Viertel) weg', grund='erste Klammer vor der Coda; dazu ein Ton gestrichen, den Mutopia nur zum Zeichnen eines Bogens braucht und im Druck versteckt (\\hideNotes), in der MIDI-Datei klang er',
        alt='92bf27bac4fd8ebd2507565c975669b7', neu='d15f939503f20a5d276d5b7de0a364b1')),
    ('Satie - Gymnopédie 1', dict(ordner=S7, teile=[(0, 117), (0, 93), (117, 141)], takte='Takt 1 bis 31 nach dem ersten Schluss noch einmal, dann der zweite', grund='zwei Hälften mit verschiedenem Schluss, die erste endet in D-Dur, die zweite in d-Moll',
        alt='f39d29cd0ebb3b6fd81a9d749b466d27', neu='a7aac8fc661e71ef6991d84f1503f43b')),
]


def lies(d):
    """Kopf, Ticks je Viertel und je Spur: Noten [an, aus, Kanal, Ton, Anschlag, Status und Loslassen des Endes] und übrige Ereignisse (Zeit, Bytes)."""
    teil = struct.unpack('>H', d[12:14])[0]; p = 8 + struct.unpack('>I', d[4:8])[0]; spuren = []
    while p + 8 <= len(d):
        n = struct.unpack('>I', d[p + 4:p + 8])[0]; ev = d[p + 8:p + 8 + n]; assert d[p:p + 4] == b'MTrk'; p += 8 + n; i = t = st = 0; noten = []; rest = []; offen = {}
        def zahl(i):
            w = 0
            while True:
                x = ev[i]; i += 1; w = w << 7 | x & 127
                if x < 128: return w, i
        while i < len(ev):
            w, i = zahl(i); t += w
            if ev[i] & 128: st = ev[i]; i += 1
            if st == 255:
                a = ev[i]; w, i = zahl(i + 1)
                if a != 0x2f: rest.append((t, meta(a, ev[i:i + w])))
                i += w; continue
            assert st < 240; k = st >> 4; n = 1 if k in (12, 13) else 2; x = ev[i:i + n]; i += n
            if k not in (8, 9): rest.append((t, bytes([st]) + x)); continue
            a = (st & 15, x[0])
            if a in offen: q = offen.pop(a); q[1] = t; q[5] = (k, x[1])
            if k == 9 and x[1]: q = [t, None, st & 15, x[0], x[1], None]; offen[a] = q; noten.append(q)
        assert not offen, 'hängender Ton im Original'; spuren.append((noten, rest))
    return d[:14], teil, spuren


def art(b): return bytes(b[:2]) if b[0] == 255 or b[0] >> 4 == 11 else bytes(b[:1])   # was sich gegenseitig ablöst: Tempo, Tonart, Regler, Klang


def baue(d, s, melde):
    kopf, teil, spuren = lies(d); tick = lambda x: int(round(x * teil)); g = tick(s.get('vorschlag', 0)); teile = [(tick(a), tick(b)) for a, b in s['teile']]; aus = []
    weg = [(tick(t), m) for t, m in s.get('weg', [])]; getroffen = set()
    for nr, (noten, rest) in enumerate(spuren):
        neu = []; dazu = []; stand = {}; ab = 0
        for j, (a, b) in enumerate(teile):
            um = ab - a; stueck = []
            for n in noten:
                t = n[0]
                if any(abs(t - x) < 3 and n[3] == m for x, m in weg): getroffen.add(n[3]); continue
                vorn = g > 0 and (j > 0 or ab < a) and a - g <= t < a and a > 0
                if vorn or a <= t < b: stueck.append([t + um, min(n[1], b) + um if n[1] > b else n[1] + um] + n[2:])
                if a <= t < b < n[1]: melde('Ton %d in Spur %d endet jetzt an der Schnittstelle, %g Viertel gekürzt' % (n[3], nr, (n[1] - b) / teil))
            vorher = [n for n in stueck if n[0] < ab]
            if vorher:
                anf = min(n[0] for n in vorher)
                if anf < 0:   # Vorschlag ganz am Anfang: er bekommt die Zeit der Hauptnote
                    for n in stueck:
                        if n[0] < 0: n[1] -= n[0]; n[0] = 0
                        elif n[0] == 0: n[0] = -anf
                else:
                    for n in neu:
                        if anf < n[1] <= ab and n[0] < anf: n[1] = anf
            neu += stueck
            # Tempo, Tonart, Klang und Regler gelten so, wie sie an dieser Stelle des Originals gerade stehen. Den Takt setzt nur der Anfang
            steht = {}
            for t, x in rest:
                if t > a and not (g and t <= a + 1): break
                if x[0] == 255 and x[1] not in (0x51, 0x58, 0x59) and j: continue
                steht[(art(x), x if x[0] == 255 and x[1] < 0x20 else b'')] = x
            for k, x in steht.items():
                if stand.get(k) != x: stand[k] = x; dazu.append((ab, x))
            for t, x in rest:
                if a < t < b and not (g and t <= a + 1):
                    k = (art(x), b'')
                    if stand.get(k) != x: stand[k] = x; dazu.append((t + um, x))
            ab += b - a
        if nr == 0 and 'auftakt' in s: l, z, ne = s['auftakt']; dazu.append((tick(l), meta(0x58, bytes([z, {2: 1, 4: 2, 8: 3}[ne], 24, 8]))))
        aus.append((neu, dazu))
    assert len(getroffen) == len(weg), 'Hilfston nicht gefunden'; ende = sum(b - a for a, b in teile); r = bytearray(kopf)
    for neu, dazu in aus:
        for n in neu: assert 0 <= n[0] < n[1] <= ende, n
        folge = {}
        for n in sorted(neu, key=lambda n: n[0]):
            v = folge.get((n[2], n[3])); assert v is None or v[1] <= n[0], ('Ton klingt noch', v, n); folge[(n[2], n[3])] = n
        # gleichzeitig: erst Angaben, dann Enden, dann Anfänge
        ev = [(t, 0, x) for t, x in dazu] + [(n[1], 1, bytes([n[5][0] << 4 | n[2], n[3], n[5][1]])) for n in neu] + [(n[0], 2, bytes([0x90 | n[2], n[3], n[4]])) for n in neu]; b = b''; t = 0
        for x in sorted(ev, key=lambda x: x[:2]): b += vlq(x[0] - t) + x[2]; t = x[0]
        b += vlq(max(0, ende - t)) + b'\xff\x2f\x00'; r += b'MTrk' + struct.pack('>I', len(b)) + b
    return bytes(r)


if __name__ == '__main__':
    a = sys.argv[1:]; summe = lambda d: hashlib.md5(d).hexdigest(); sys.stdout = open(1, 'w', encoding='utf-8', closefd=False)
    if '--zeig' in a:
        for n, s in LISTE: print('%s: %s (%s)' % (n, s['takte'], s['grund']))
        sys.exit()
    ziel = a[0]; quelle = a[a.index('--aus') + 1] if '--aus' in a else ziel; schief = 0
    for n, s in LISTE:
        f = os.path.join(ziel, s['ordner'], n + '.mid'); d = open(f, 'rb').read()
        if quelle == ziel and summe(d) == s['neu']: print('schon bereinigt: ' + n); continue
        d = open(os.path.join(quelle, s['ordner'], n + '.mid'), 'rb').read()
        if summe(d) != s['alt']: print('UNBEKANNTE DATEI: %s (%s)' % (n, summe(d))); schief = 1; continue
        r = baue(d, s, lambda x: print('   ' + n + ': ' + x))
        if summe(r) != s['neu']: print('ANDERES ERGEBNIS ALS SONST: %s (%s)' % (n, summe(r))); schief = 1
        open(f + '.neu', 'wb').write(r); os.replace(f + '.neu', f); print('bereinigt: %s, %s' % (n, s['takte']))
    sys.exit(schief)
