#!/usr/bin/env python3
"""Baut den Ordner „8 Erste Schritte“: zwölf eigene Stücke, die aufeinander aufbauen, mit kleiner Begleitband.

Aufruf:  python -I werkzeug/schritte-bauen.py <inhalt/Lieder/8 Erste Schritte>

Noten: c4:2 = Ton, Oktave, Länge in Vierteln (ohne Zahl 1). c4+e4+g4 = Akkord, - = Pause, c4(1) = Finger, | = Taktstrich. h und b wie im Deutschen.
Die Hände liegen auf Kanal 4 und 3, das Schlagzeug auf 10, die Band ab 11: Daran erkennt das Programm die Begleitband.
"""
import os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from midi_kern import schreib, meta

TON = {'c': 0, 'cis': 1, 'des': 1, 'd': 2, 'dis': 3, 'es': 3, 'e': 4, 'f': 5, 'fis': 6, 'g': 7, 'gis': 8, 'as': 8, 'a': 9, 'b': 10, 'h': 11}
ART = {'': (0, 4, 7), 'm': (0, 3, 7), '7': (0, 4, 7, 10), 'm7': (0, 3, 7, 10), 'maj9': (0, 4, 11, 14), '6': (0, 4, 7, 9), 'sus': (0, 5, 7)}

STUECKE = [ # Titel, Schläge je Minute, Takt, Vorzeichen, Stil, Akkorde je Takt, rechts, links, Bandmelodie
 ('01 Das mittlere C', 84, 4, 0, 'sanft', 'C Am F C Am F D7 C C7 F Fm C',
  'c4(1) c4 c4:2 | c4 c4 c4:2 | c4:2 c4:2 | c4:4 | c4 c4 c4 c4 | c4:2 c4:2 | c4 c4 c4:2 | c4:4 | c4 c4 c4:2 | c4:2 c4 c4 | c4:2 c4:2 | c4:4', '', ''),
 ('02 Zwei Nachbarn', 92, 4, 0, 'folk', 'C Am Dm G C F G C F C Dm G C Am Dm,G C',
  'c4(1) d4(2) c4:2 | c4 d4 c4:2 | d4 c4 d4:2 | d4:4 | c4 d4 c4 d4 | c4:2 d4:2 | d4 c4 d4:2 | c4:4 | c4 c4 d4 d4 | c4:2 c4:2 | d4 d4 c4 c4 | d4:4 | c4 d4 c4:2 | c4 d4 c4:2 | d4:2 d4:2 | c4:4', '', ''),
 ('03 Drei Stufen zum Deich', 100, 4, 0, 'folk', 'C C F G Am F Dm,G C Am Em F G C F G C',
  'c4(1) d4(2) e4(3):2 | e4 d4 c4:2 | c4 d4 c4:2 | d4:4 | e4 e4 d4 c4 | c4:2 d4 c4 | d4:2 d4 e4 | c4:4 | e4:2 e4 d4 | e4:2 d4 e4 | c4 d4 e4 c4 | d4:4 | c4 d4 e4:2 | e4 d4 c4:2 | d4 e4 d4:2 | c4:4', '', ''),
 ('04 Fünf Finger gehen spazieren', 112, 4, 0, 'gang', 'C C Dm G C Am Dm,G C F C F C Am Em Dm G C C Dm G C Am Dm,G C',
  'c4(1) d4(2) e4(3) f4(4) | g4(5):2 e4:2 | f4 e4 d4:2 | d4:2 g4:2 | c4 d4 e4 f4 | e4:2 c4:2 | f4 e4 d4 g4 | c4:4 | f4 f4 g4 f4 | e4:2 g4:2 | f4 f4 e4 d4 | e4:4 | e4 e4 d4 c4 | e4:2 g4:2 | f4 e4 d4 f4 | g4:4 | '
  'c4 d4 e4 f4 | g4:2 e4:2 | f4 e4 d4:2 | d4:2 g4:2 | c4 d4 e4 f4 | e4:2 c4:2 | f4 e4 d4 g4 | c4:4', '', ''),
 ('05 Guten Morgen, linke Hand', 88, 4, 0, 'sanft', 'C Am F G C Am Dm,G C F C Dm G C Am Dm,G C', '',
  'c3(5) d3(4) e3(3):2 | e3 d3 c3:2 | f3(2) g3(1) f3:2 | g3:4 | g3 f3 e3:2 | e3 d3 c3:2 | d3:2 g3:2 | c3:4 | f3 f3 g3:2 | e3 e3 g3:2 | f3 f3 e3 d3 | g3:4 | c3 d3 e3:2 | e3 d3 c3:2 | f3 d3 g3:2 | c3:4', ''),
 ('06 Frage und Antwort', 104, 4, 0, 'pop', 'C G C G,C Am G Am G F C F G C C Dm,G C',
  'c4(1) e4(3) g4(5):2 | f4 e4 d4:2 | -:4 | -:4 | e4 e4 g4:2 | f4 e4 d4:2 | -:4 | -:4 | f4 e4 f4:2 | g4 e4 c4:2 | -:4 | -:4 | c4 e4 g4:2 | -:4 | f4 d4 -:2 | c4:4',
  '-:4 | -:4 | c3(5) e3(3) g3(1):2 | f3 d3 c3:2 | -:4 | -:4 | e3 e3 c3:2 | d3 f3 g3:2 | -:4 | -:4 | f3 e3 f3:2 | g3 f3 d3:2 | -:4 | g3 e3 c3:2 | -:2 g3 g3 | c3:4', ''),
 ('07 Der erste Dreiklang', 80, 4, 0, 'sanft', 'C C Am7 Am7 Fmaj9 Fmaj9 C C Am7 Fmaj9 C C Fmaj9 Am7 Fmaj9 C',
  'c4(1) e4(3) g4(5):2 | c4(1)+e4(3)+g4(5):4 | c4 e4 g4:2 | c4+e4+g4:4 | g4 e4 c4:2 | c4+e4+g4:2 c4+e4+g4:2 | c4 e4 g4 e4 | c4+e4+g4:4 | c4+e4+g4 c4+e4+g4 c4+e4+g4:2 | c4+e4+g4:2 c4+e4+g4:2 | c4 e4 g4 e4 | c4+e4+g4:4 | '
  'c4+e4+g4 c4+e4+g4 c4+e4+g4:2 | c4+e4+g4:2 c4+e4+g4:2 | g4 e4 c4:2 | c4+e4+g4:4', '', ''),
 ('08 Drei Akkorde reichen', 96, 4, 0, 'pop', 'C F C G7 C F G7 C F C F G7 C F G7 C', '',
  'c3(5)+e3(3)+g3(1):4 | c3(5)+f3(2)+a3(1):4 | c3+e3+g3:4 | h2(5)+f3(2)+g3(1):4 | c3(5)+e3(3)+g3(1):4 | c3(5)+f3(2)+a3(1):4 | h2(5)+f3(2)+g3(1):4 | c3(5)+e3(3)+g3(1):4 | c3(5)+f3(2)+a3(1):2 c3+f3+a3:2 | c3(5)+e3(3)+g3(1):2 c3+e3+g3:2 | '
  'c3(5)+f3(2)+a3(1):2 c3+f3+a3:2 | h2(5)+f3(2)+g3(1):2 h2+f3+g3:2 | c3(5)+e3(3)+g3(1):4 | c3(5)+f3(2)+a3(1):4 | h2(5)+f3(2)+g3(1):4 | c3(5)+e3(3)+g3(1):4',
  'e5 g5 e5:2 | f5 a5 f5:2 | g5:1.5 f5:.5 e5 c5 | d5:4 | e5 g5 e5:2 | a5:1.5 g5:.5 f5:2 | d5 f5 h4 d5 | c5:4 | a5:2 f5 a5 | g5:3 e5 | f5:2 a5 f5 | g5:2 f5:2 | e5 g5 e5:2 | a5 g5 f5:2 | d5 f5 h4:2 | c5:4'),
 ('09 Beide Hände, ganz langsam', 72, 4, 0, 'sanft', 'C G F C C G F,G C Am F Dm G C G F,G C',
  'e4(3):2 g4(5):2 | f4 e4 d4:2 | f4:2 e4 f4 | g4:4 | e4:2 g4:2 | f4 e4 d4:2 | f4:2 d4:2 | c4:4 | e4 e4 d4 c4 | c4:2 f4:2 | d4 d4 e4 f4 | g4:4 | e4:2 g4:2 | f4 e4 d4:2 | f4:2 d4:2 | c4:4',
  'c3(5):4 | g3(1):4 | f3(2):4 | e3(3):4 | c3:4 | g3:4 | f3:2 g3:2 | c3:4 | c3:4 | f3:4 | d3(4):4 | g3:4 | c3:4 | g3:4 | f3:2 g3:2 | c3:4', ''),
 ('10 Ein Walzer zu zweit', 126, 3, 0, 'walzer', 'C C G7 G7 G7 G7 C C C C F F G7 G7 C C C C G7 G7 G7 G7 C C C C F F G7 G7 C C',
  'e4(3):2 g4(5) | g4:2 e4 | f4:2 d4 | d4:3 | d4 e4 f4 | g4:2 f4 | e4:2 c4 | e4:3 | e4:2 g4 | g4:2 e4 | f4 e4 f4 | f4:3 | d4 e4 f4 | g4:2 d4 | c4:3 | c4:3 | '
  'e4:2 g4 | g4:2 e4 | f4:2 d4 | d4:3 | d4 e4 f4 | g4:2 f4 | e4:2 c4 | e4:3 | e4:2 g4 | g4:2 e4 | f4 e4 f4 | f4:3 | d4 e4 f4 | g4:2 d4 | c4:3 | c4:3',
  'c3(5):3 | e3(3):3 | d3(4):3 | g3(1):3 | d3:3 | g3:3 | c3:3 | g3:3 | c3:3 | e3:3 | f3(2):3 | c3:3 | g3:3 | d3:3 | c3:3 | -:3 | '
  'c3(5) e3(3)+g3(1) e3+g3 | c3 e3+g3 e3+g3 | d3(4) f3(2)+g3(1) f3+g3 | d3 f3+g3 f3+g3 | d3 f3+g3 f3+g3 | d3 f3+g3 f3+g3 | c3 e3(3)+g3(1) e3+g3 | c3 e3+g3 e3+g3 | c3 e3+g3 e3+g3 | c3 e3+g3 e3+g3 | c3 f3(2)+a3(1) f3+a3 | c3 f3+a3 f3+a3 | d3 f3+g3 f3+g3 | d3 f3+g3 f3+g3 | c3 e3(3)+g3(1) e3+g3 | c3:3', ''),
 ('11 Die erste schwarze Taste', 104, 4, 2, 'bossa', 'D D Em A7 D Hm Em,A7 D G D Em A7 D Hm Em,A7 D',
  'd4(1) e4(2) fis4(3):2 | fis4 g4(4) a4(5):2 | g4 fis4 e4:2 | a4:2 e4:2 | d4 e4 fis4:2 | fis4 e4 d4:2 | g4 fis4 e4:2 | d4:4 | g4:2 g4 a4 | fis4:2 d4:2 | g4 g4 fis4 e4 | a4:4 | d4 e4 fis4:2 | fis4 e4 d4:2 | g4 fis4 e4:2 | d4:4',
  'd3(5):4 | d3:4 | e3(4):4 | a3(1):4 | d3:4 | fis3(3):4 | e3:2 a3:2 | d3:4 | g3(2):2 g3:2 | fis3:2 d3:2 | e3:2 e3:2 | a3:4 | d3:4 | fis3:4 | e3:2 a3:2 | d3:4', ''),
 ('12 Das kleine Konzert', 112, 4, 0, 'pop', 'C F C G7 C F G7 C F C F G7 F C G7 G7 C F C G7 C F G7 C',
  'e4(3):.5 f4(4):.5 g4(5) g4:2 | f4(3):.5 g4(4):.5 a4(5) a4:2 | g4(5) e4(3) c4(1) e4 | d4(2):2 g4(5):2 | e4(3):.5 f4(4):.5 g4(5) g4:2 | f4(3):.5 g4(4):.5 a4(5) a4:2 | f4(4) e4(3) d4(2):2 | c4(1):4 | '
  'a4(5) a4 g4(4) f4(3) | g4(5) e4(3) c4(1):2 | f4(4) f4 e4(3) d4(2) | d4 e4 f4 g4(5) | a4(5) a4 g4(4) f4(3) | g4(5) e4(3) c4(1):2 | d4(2) e4(3) f4(4) d4 | g4(5):4 | '
  'e4(3):.5 f4(4):.5 g4(5) g4:2 | f4(3):.5 g4(4):.5 a4(5) a4:2 | g4(5) e4(3) c4(1) e4 | d4(2):2 g4(5):2 | e4(3):.5 f4(4):.5 g4(5) g4:2 | f4(3):.5 g4(4):.5 a4(5) a4:2 | f4(4) e4(3) d4(2):2 | c4(1)+e4(3)+g4(5):4',
  'c3(5)+e3(3)+g3(1):4 | c3(5)+f3(2)+a3(1):4 | c3+e3(3)+g3:4 | h2(5)+f3(2)+g3(1):4 | c3(5)+e3(3)+g3(1):4 | c3(5)+f3(2)+a3(1):4 | h2(5)+f3(2)+g3(1):4 | c3(5)+e3(3)+g3(1):4 | '
  'c3(5) f3(2) a3(1) f3 | c3 e3(3) g3(1) e3 | c3 f3(2) a3(1) f3 | h2(5) f3(2) g3(1) f3 | c3(5) f3(2) a3(1) f3 | c3 e3(3) g3(1) e3 | h2(5) f3(2) g3(1) f3 | h2+f3+g3:4 | '
  'c3(5)+e3(3)+g3(1):4 | c3(5)+f3(2)+a3(1):4 | c3+e3(3)+g3:4 | h2(5)+f3(2)+g3(1):4 | c3(5)+e3(3)+g3(1):4 | c3(5)+f3(2)+a3(1):4 | h2(5)+f3(2)+g3(1):4 | c3(5)+e3(3)+g3(1):4', ''),
]

BESETZUNG = { # Bass, Akkorde, Fläche oder None (General MIDI, ab 0)
    'sanft': (32, 4, 48), 'folk': (32, 25, 21), 'gang': (32, 26, None), 'pop': (33, 27, 48), 'walzer': (32, 21, None), 'bossa': (32, 24, 48)}
MELODIE = 73 # Flöte


def noten(text, takt, wer):
    r = []; b = 0.0
    for i, t in enumerate(text.split('|') if text.strip() else []):
        anfang = b
        for w in t.split():
            w, _, l = w.partition(':'); l = float(l or 1)
            if w != '-':
                for x in w.split('+'):
                    m = re.match(r'^([a-z]+)(\d)(?:\((\d)\))?$', x); r.append([b, l, 12 * (int(m.group(2)) + 1) + TON[m.group(1)], int(m.group(3) or 0), m.group(1)])
            b += l
        if abs(b - anfang - takt) > 1e-6: raise SystemExit('%s: Takt %d hat %g Viertel' % (wer, i + 1, b - anfang))
    return r, b


def akkord(name):
    m = re.match(r'^([A-H](?:is|es|s)?)(.*)$', name); g = TON[m.group(1).lower()]; return g, [g + x for x in ART[m.group(2)]]


def lage(toene, mitte):
    """Umkehrung, die um die Mitte liegt, höchstens vier Töne."""
    return sorted({min((t % 12 + 12 * o for o in range(2, 9)), key=lambda m: abs(m - mitte - (i - 1) * 2.5)) for i, t in enumerate(toene)})


def bass(g): return 36 + g if g < 9 else 24 + g   # E1 bis Gis2


def band(stil, akkorde, takt, vor):
    """Schlagzeug, Bass, Akkorde und Fläche. vor: Takte Vorspiel, danach folgen die Akkorde des Stücks."""
    tr, ba, ak, fl = [], [], [], []; folge = [akkorde[0], akkorde[-2] if ',' not in akkorde[-2] else akkorde[-2]][:vor] + akkorde; n = len(folge)
    if vor == 2 and stil != 'sanft': folge[1] = {'C': 'G', 'D': 'A7'}.get(akkorde[0], folge[1])
    if vor == 2 and stil == 'sanft': folge[1] = 'F' if akkorde[0] == 'C' else folge[1]
    schwank = lambda i: (i * 7 % 5) - 2
    for t, namen in enumerate(folge):
        a = t * takt; teile = namen.split(','); schluss = t == n - 1; halb = takt / len(teile)
        for k, name in enumerate(teile):
            g, toene = akkord(name); b = a + k * halb; w = bass(g); quint = w + 7 if w + 7 <= 45 else w - 5; v = lage(toene, 60); lang = halb
            if schluss:
                ba.append([b, 3.8 * takt / 4, w, 84]); [ak.append([b + i * .04, 3.8 * takt / 4, m, 70]) for i, m in enumerate(v)]
                if BESETZUNG[stil][2] is not None: [fl.append([b, 3.9 * takt / 4, m, 46]) for m in v]
                continue
            if BESETZUNG[stil][2] is not None: [fl.append([b, lang * .98, m, 44]) for m in lage(toene, 64 if stil != 'folk' else 58)]
            if stil == 'sanft':
                ba.append([b, lang * .6 if lang > 2 else lang * .9, w, 82])
                if lang > 2: ba.append([b + 2.5, 1.4, quint if t % 2 else w, 72])
                for i in range(int(lang * 2)): ak.append([b + i * .5, .9, (v + v[1:-1][::-1])[i % (2 * len(v) - 2)], 62 + schwank(i)])
            elif stil == 'folk':
                for i in range(int(lang)): ba.append([b + i, .85, w if i % 2 == 0 else quint, 82]) if i % 2 == 0 else [ak.append([b + i + .015 * j, .7, m, 66]) for j, m in enumerate(v)]
                for i in range(int(lang)): ak.append([b + i + .5, .4, v[-1 - i % 2], 54])
            elif stil == 'gang':
                gang = [w, toene[1] % 12 + 12 * (w // 12 + (toene[1] % 12 < w % 12)), w + 7, 0][:int(lang)]
                if lang > 3:   # vierter Ton: einen Halbton oder Ganzton vor dem nächsten Grundton
                    ziel = bass(akkord((folge[t + 1] if t + 1 < n else name).split(',')[0])[0]); gang[3] = ziel - 1 if ziel > gang[2] else ziel + 2
                for i, m in enumerate(gang): ba.append([b + i, .9, m, 84 if i % 2 == 0 else 76])
                for i in range(1, int(lang), 2): [ak.append([b + i, .3, m, 62]) for m in v]
            elif stil == 'pop':
                for x, l, m in ((0, 1.4, w), (1.5, .45, w), (2, 1.4, w), (3.5, .45, quint)):
                    if x < lang: ba.append([b + x, min(l, lang - x), m, 84 if x in (0, 2) else 72])
                for i in range(int(lang * 2)): ak.append([b + i * .5, .55, v[[0, 1, 2, 1, len(v) - 1, 1, 2, 1][i % 8] % len(v)], 64 + schwank(i)])
            elif stil == 'walzer':
                ba.append([b, .95, w if t % 2 == 0 else quint, 84]); [ak.append([b + i, .55, m, 56]) for i in (1, 2) for m in v]
            elif stil == 'bossa':
                for x, l, m in ((0, 1.4, w), (1.5, .45, quint), (2, 1.4, quint), (3.5, .45, w)):
                    if x < lang: ba.append([b + x, min(l, lang - x), m, 82 if x in (0, 2) else 70])
                for x in ((0, 1, 2.5) if t % 2 == 0 else (.5, 1.5, 3)):
                    if x < lang: [ak.append([b + x, .6, m, 60]) for m in v]
        s = lambda x, m, v: tr.append([a + x, .1, m, v])
        if schluss: s(0, 36, 80); s(0, 49 if stil in ('pop', 'folk') else 51, 58); continue
        if t == vor - 1 and stil != 'sanft': s(takt - .5, 38 if stil == 'pop' else 37, 58)
        if stil == 'sanft':
            for i in range(4): s(i, 42, 44 + 6 * (i % 2 == 0))
            s(0, 36, 70); s(2, 36, 58); s(1, 37, 48); s(3, 37, 52)
        elif stil == 'folk':
            for i in range(8): s(i / 2, 70, 40 + 14 * (i % 2 == 0))
            s(0, 36, 74); s(2, 36, 66); s(1, 54, 54); s(3, 54, 58)
        elif stil == 'gang':
            for x, v in ((0, 60), (1, 66), (1.667, 46), (2, 60), (3, 66), (3.667, 46)): s(x, 51, v)
            s(1, 44, 58); s(3, 44, 58); s(0, 36, 50); s(2, 36, 44)
        elif stil == 'pop':
            for i in range(8): s(i / 2, 42, 42 + 14 * (i % 2 == 0))
            s(0, 36, 80); s(2, 36, 74); s(2.5 if t % 2 else 1.5, 36, 56); s(1, 38, 70); s(3, 38, 72)
            if t % 8 == vor + 7 - 8 and t > vor: s(3.5, 38, 52); s(3.75, 38, 58)
        elif stil == 'walzer':
            s(0, 36, 68); s(1, 42, 46); s(2, 42, 50)
        elif stil == 'bossa':
            for i in range(8): s(i / 2, 70, 38 + 12 * (i % 2 == 0))
            s(0, 36, 70); s(1.5, 36, 50); s(2, 36, 64); s(3.5, 36, 50)
            for x in ((0, 1.5, 3) if t % 2 == 0 else (1, 2)): s(x, 37, 56)
    return tr, ba, ak, fl


def baue(st, ziel):
    titel, bpm, takt, vz, stil, akk, rechts, links, mel = st; akk = akk.split(); vor = 2; ab = vor * takt; T = lambda x: int(round(x * 480))
    r, lr = noten(rechts, takt, titel + ' rechts'); l, ll = noten(links, takt, titel + ' links'); m, lm = noten(mel, takt, titel + ' Melodie')
    for name, x in (('rechts', lr), ('links', ll), ('Melodie', lm)):
        if x and x != len(akk) * takt: raise SystemExit('%s: %s hat %g Takte, Akkorde %d' % (titel, name, x / takt, len(akk)))
    kopf = [(0, 0, meta(3, titel[3:].encode('utf8'))), (0, 0, meta(1, b'ONNO')), (0, 0, meta(2, 'Eigenes Stück für Onnos Klavier'.encode('utf8'))), (0, 0, meta(0x58, bytes([takt, 2, 24, 8]))), (0, 0, meta(0x59, bytes([vz, 0]))), (0, 0, meta(0x51, int(round(6e7 / bpm)).to_bytes(3, 'big')))]
    def spur(name, kanal, prog, n, finger=False, ab=0):
        e = [(0, 0, meta(3, name.encode('utf8')))] + ([(0, 2, bytes([0xC0 | kanal, prog]))] if prog is not None else [])
        for x in n: e += [(T(x[0] + ab), 3, bytes([0x90 | kanal, x[2], 90 if finger else x[3]])), (T(x[0] + ab + x[1]) - (8 if finger else 0), 1, bytes([0x80 | kanal, x[2], 4 * x[3] if finger else 64]))]
        return e
    spuren = [kopf]
    for n, aussen in ((r, max), (l, min)): # im Akkord trägt nur der äußere Ton eine Fingerzahl, sonst stehen die Ziffern im Notenbild aufeinander
        for x in n:
            if x[2] != aussen(y[2] for y in n if y[0] == x[0]): x[3] = 0
    if r: spuren.append(spur('Rechte Hand', 3, None, r, True, ab))
    if l: spuren.append(spur('Linke Hand', 2, None, l, True, ab))
    tr, ba, ak, fl = band(stil, akk, takt, vor); pb, pa, pf = BESETZUNG[stil]
    spuren += [spur('Schlagzeug', 9, None, tr), spur('Bass', 10, pb, ba), spur('Akkorde', 11, pa, ak)]
    if fl: spuren.append(spur('Fläche', 12, pf, fl))
    if m: spuren.append(spur('Melodie', 13, MELODIE, [[x[0], x[1] * .95, x[2], 92] for x in m], ab=ab))
    schreib(os.path.join(ziel, titel + '.mid'), spuren); hand = r + l
    print('%-32s %3d s  rechts %3d  links %3d  Umfang %d-%d  verschiedene Tasten %d' % (titel, (len(akk) + vor) * takt * 60 / bpm, len(r), len(l), min(x[2] for x in hand), max(x[2] for x in hand), len({x[2] for x in hand})))


if __name__ == '__main__':
    if len(sys.argv) != 2: raise SystemExit(__doc__)
    os.makedirs(sys.argv[1], exist_ok=True)
    for s in STUECKE: baue(s, sys.argv[1])
