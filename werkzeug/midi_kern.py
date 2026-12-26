# Lesen und Schreiben von Noten für stuecke-bauen.py: Standard-MIDI und Humdrum (**kern). Zeiten in Vierteln.
import re, struct
from fractions import Fraction as B


def lies_midi(datei):
    """Spuren als Liste von [Anfang, Länge, Ton, Anschlag]; dazu Pedalzeiten der ersten zwei Spuren."""
    d = open(datei, 'rb').read(); teil = struct.unpack('>H', d[12:14])[0]; p = 8 + struct.unpack('>I', d[4:8])[0]; spuren = []; pedal = []
    while p < len(d):
        typ, n = d[p:p + 4], struct.unpack('>I', d[p + 4:p + 8])[0]; ev = d[p + 8:p + 8 + n]; p += 8 + n
        if typ != b'MTrk': continue
        i = t = st = 0; offen = {}; noten = []
        def zahl(i):
            w = 0
            while True:
                x = ev[i]; i += 1; w = w << 7 | x & 127
                if x < 128: return w, i
        while i < len(ev):
            w, i = zahl(i); t += w
            if ev[i] & 128: st = ev[i]; i += 1
            if st == 255: w, i = zahl(i + 1); i += w
            elif st >= 240: w, i = zahl(i); i += w
            else:
                k = st >> 4; a = ev[i]; b = 0 if k in (12, 13) else ev[i + 1]; i += 1 if k in (12, 13) else 2
                if k in (8, 9):
                    if a in offen: x = offen.pop(a); x[1] = t - x[0]
                    if k == 9 and b: x = [t, 0, a, b]; offen[a] = x; noten.append(x)
                elif k == 11 and a == 64: pedal.append((t / teil, b >= 64))
        spuren.append([[x[0] / teil, x[1] / teil, x[2], x[3]] for x in noten])
    return spuren, pedal


STUFE = {'c': 0, 'd': 2, 'e': 4, 'f': 5, 'g': 7, 'a': 9, 'b': 11}


def schrift(tok):
    """Vorzeichen für das Notenbild: 1 b, 2 keins, 3 Kreuz, 0 überlässt es dem Programm."""
    m = re.search(r'([a-gA-G])\1*([#-]*)', tok).group(2); return {'': 2, '#': 3, '-': 1}.get(m, 0)


def ton(tok):
    m = re.search(r'([a-gA-G])\1*', tok); s = m.group(0); i = m.end(); vz = 0
    while i < len(tok) and tok[i] in '#-n': vz += {'#': 1, '-': -1, 'n': 0}[tok[i]]; i += 1
    okt = 3 + len(s) if s[0].islower() else 4 - len(s)
    return 12 * (okt + 1) + STUFE[s[0].lower()] + vz


def dauer(tok):
    m = re.search(r'(\d+)(?:%(\d+))?(\.*)', tok)
    if not m: return B(0)
    n = int(m.group(1)); w = B(8) if n == 0 else B(4 * int(m.group(2) or 1), n); z = w
    for _ in m.group(3): z /= 2; w += z
    return w


def lies_kern(datei):
    """{'l': [...], 'r': [...]}, Pedalwechsel, Lautstärken, Taktanfänge. Steht im Druck ein offensichtlicher Fehler, gilt der Vorschlag der Herausgeber (SIC)."""
    sp = []; hand = {'l': [], 'r': []}; pedal = []; dyn = []; takte = []; ende = {}; offen = {}; jetzt = B(0); sic = {}; vor = {}; laut = []
    for z in open(datei, encoding='utf8').read().split('\n'):
        if not z or z.startswith('!!'): continue
        f = z.split('\t')
        if z.startswith('**'): n = 0; sp = []; 
        if z.startswith('**'):
            for x in f: sp.append(('l' if n == 0 else 'r') if x == '**kern' else x); n += x == '**kern'
            continue
        if z.startswith('*'):
            neu = []; alt = ende; ende = {}; i = 0
            if any(x == '*ped' for x in f): pedal.append((max(jetzt, min(ende.values())) if ende else jetzt, True))
            if any(x == '*Xped' for x in f): pedal.append((max(jetzt, min(ende.values())) if ende else jetzt, False))
            while i < len(f):
                if i in alt and f[i] != '*-': ende[len(neu)] = alt[i]
                if f[i] == '*^': neu += [sp[i], sp[i]]; i += 1; ende.update({len(neu) - 1: alt[i - 1]} if i - 1 in alt else {})
                elif f[i] == '*v':
                    neu.append(sp[i]); i += 1
                    while i < len(f) and f[i] == '*v' and sp[i] == neu[-1]: i += 1
                elif f[i] == '*-': i += 1
                else: neu.append(sp[i]); i += 1
            sp = neu; continue
        if z.startswith('!'):
            for i, x in enumerate(f):
                m = re.match(r'!LO:SIC:s=([^:]+)', x)
                if m: sic[i] = m.group(1)
            continue
        if z.startswith('='): takte.append((max(ende.values()) if ende else jetzt, f[0])); continue
        # Eine Zeile Noten: Sie beginnt, wo die kürzeste noch klingende Stimme endet
        gruppe = all('q' in x or x == '.' or sp[i][0] == '*' for i, x in enumerate(f))
        if not gruppe:
            frei = [e for e in ende.values() if e > jetzt]; neu = [i for i, x in enumerate(f) if sp[i] in 'lr' and x != '.']
            if ende and frei: jetzt = min(frei)
            elif ende: jetzt = max(ende.values())
        for i, x in enumerate(f):
            if sp[i] not in ('l', 'r'):
                if x != '.' and sp[i] == '**dynam': dyn.append((jetzt, x))
                continue
            if x == '.': continue
            x = sic.pop(i, x); teile = x.split(' '); L = None
            for t in teile:
                if 'q' in t: vor.setdefault(sp[i], []).append((ton(t), schrift(t))); continue
                L0 = dauer(t); L = L0 if L0 else L
                if 'r' in t: continue
                m = ton(t); H = hand[sp[i]]
                if m in offen.get(sp[i], {}) and (']' in t or '_' in t):
                    n = offen[sp[i]][m]; n[1] = jetzt + L - n[0]
                    if ']' in t: del offen[sp[i]][m]
                else:
                    n = [jetzt, L, m, 0, schrift(t)]; H.append(n)
                    if '[' in t: offen.setdefault(sp[i], {})[m] = n
            if L is None: continue
            ende[i] = jetzt + L
            if vor.get(sp[i]) and 'r' not in x:   # Vorschläge kommen kurz vor die Hauptnote
                v = vor.pop(sp[i]); k = B(1, 8) if len(v) < 3 else B(1, 12)
                for j, m in enumerate(v): hand[sp[i]].append([jetzt - k * (len(v) - j), k, m[0], 0, m[1]])
    return hand, pedal, dyn, takte


def vlq(n):
    r = [n & 127]; n >>= 7
    while n: r.insert(0, n & 127 | 128); n >>= 7
    return bytes(r)


def spur(ereignisse):
    """Ereignisse: (Tick, Rang, Bytes). Rang ordnet gleichzeitige: Meta 0, Ende einer Note 1, Regler 2, Anfang 3."""
    b = b''; t = 0
    for x in sorted(ereignisse, key=lambda x: (x[0], x[1])): b += vlq(x[0] - t) + x[2]; t = x[0]
    return b'MTrk' + struct.pack('>I', len(b) + 4) + b + b'\x00\xff\x2f\x00'


def meta(art, inhalt): return bytes([255, art]) + vlq(len(inhalt)) + inhalt


def schreib(datei, spuren):
    d = b'MThd' + struct.pack('>IHHH', 6, 1, len(spuren), 480) + b''.join(spur(s) for s in spuren); open(datei, 'wb').write(d)
