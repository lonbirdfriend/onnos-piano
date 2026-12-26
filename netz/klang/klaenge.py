# -*- coding: utf-8 -*-
"""Zerlegt die Klangdateien aus klaenge-klein (*.sf3) für den Browser. Kein Byte Klang wird neu verpackt, nur umsortiert.

Aufruf: python netz/klang/klaenge.py [<klaenge-klein>] [<ziel>]        Vorgabe: klaenge-klein und netz/klang/daten

Je Klangdatei entstehen
  <name>.kopf     gzip: 4 Byte Länge, JSON {proben:[[Samples, Bündel, ab, lang, Rest-Bündel, ab, lang]|0, ...], buendel:[Bytes, ...], presets:{"bank/programm":[Bündel, ...]}}, dann die Tafeln „pdta“ der SoundFont
  <name>-<n>.bin  Bündel mit Proben (FLAC oder Ogg Vorbis, unverändert) hintereinander, das Wichtigste zuerst
Große Klänge werden zeitlich geteilt: Der Anfang aller Töne kommt zuerst (höchstens ANFANG Bytes), der Rest danach, von der Mitte der Klaviatur aus.
So klingt sofort jede Taste in jeder Stärke richtig, und niemand hört einen Ersatzton. verzeichnis.json nennt alle Klangdateien und ihre Presets."""
import os, sys, re, json, gzip, struct, importlib.util
R = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))); sp = importlib.util.spec_from_file_location('klein', os.path.join(R, 'werkzeug', 'klaenge-klein.py')); klein = importlib.util.module_from_spec(sp); sp.loader.exec_module(klein)
ANFANG, TEIL, GANZ = 2800000, 2500000, 3000000; GESPERRT = {'westerngitarre'}      # GPL, gehört nicht auf die Webseite
def z(b, i, gr, k, o): return struct.unpack_from('<H', b, i + gr * k + o)[0]
class Sf:
    def __init__(s, f):
        s.b, t, s.o, s.kopf = klein.lies(f); s.c = {i: (a, n) for i, a, n in t[b'pdta']}; s.w = lambda i, gr, k, o: z(s.b, s.c[i][0], gr, k, o); a = min(x[0] for x in s.c.values()) - 8; e = max(x[0] + x[1] + (x[1] & 1) for x in s.c.values()); s.pdta = bytes(s.b[a:e])
        s.presets = []
        for p in range(s.c[b'phdr'][1] // 38 - 1): s.presets.append((s.w(b'phdr', 38, p, 22), s.w(b'phdr', 38, p, 20), bytes(s.b[s.c[b'phdr'][0] + 38 * p:][:20]).split(b'\0')[0].decode('latin-1'), s.zonen(p)))
    def bereiche(s, gen, a, e):
        k, v, x = (0, 127), (0, 127), None
        for i in range(a, e):
            o, w = s.w(gen, 4, i, 0), s.w(gen, 4, i, 2)
            if o == 43: k = (w & 255, w >> 8)
            elif o == 44: v = (w & 255, w >> 8)
            elif o in (41, 53): x = w
        return k, v, x
    def zonen(s, p):
        aus = []
        for i in range(s.w(b'phdr', 38, p, 24), s.w(b'phdr', 38, p + 1, 24)):
            k, v, ins = s.bereiche(b'pgen', s.w(b'pbag', 4, i, 0), s.w(b'pbag', 4, i + 1, 0))
            if ins is None: continue
            for j in range(s.w(b'inst', 22, ins, 20), s.w(b'inst', 22, ins + 1, 20)):
                l, u, pr = s.bereiche(b'igen', s.w(b'ibag', 4, j, 0), s.w(b'ibag', 4, j + 1, 0))
                if pr is not None: aus.append((max(k[0], l[0]), min(k[1], l[1]), max(v[0], u[0]), min(v[1], u[1]), pr))
        return [x for x in aus if x[0] <= x[1] and x[2] <= x[3]]
    def probe(s, i): h = s.kopf[i]; return bytes(s.b[s.o + h[1]:s.o + h[2]])
def rahmen(d):
    """Stellen, an denen man eine Probe teilen darf: [(Byte, Samples davor)], dazu die Länge in Samples"""
    aus = []
    if d[:4] == b'OggS':
        p = 0; n = 0
        while p + 27 <= len(d):
            if n: aus.append((p, n))
            g = struct.unpack_from('<q', d, p + 6)[0]; q = p + 27 + d[p + 26] + sum(d[p + 27:p + 27 + d[p + 26]]); n = max(n, g); p = q
        return aus, n
    p = 4
    while True:
        l, a = d[p] & 128, struct.unpack('>I', b'\0' + d[p + 1:p + 4])[0]
        if d[p] & 127 == 0: block = d[p + 6] << 8 | d[p + 7]; n = (d[p + 17] & 15) << 32 | struct.unpack_from('>I', d, p + 18)[0]
        p += 4 + a
        if l: break
    nr = 0; m = p
    while m < len(d):      # Rahmen suchen: Kennung, laufende Nummer und Prüfsumme müssen stimmen
        m = d.find(b'\xff\xf8', m)
        if m < 0: break
        k = nr; roh = bytes([k]) if k < 128 else bytes([0xC0 | k >> 6, 0x80 | k & 63]) if k < 2048 else bytes([0xE0 | k >> 12, 0x80 | k >> 6 & 63, 0x80 | k & 63]); bg = d[m + 2] >> 4; rg = d[m + 2] & 15 if m + 2 < len(d) else 0; q = m + 4 + len(roh)
        if d[m + 4:q] == roh:
            q += (1 if bg == 6 else 2 if bg == 7 else 0) + (1 if rg == 12 else 2 if rg > 12 else 0); c = 0
            for x in d[m:q]:
                c ^= x
                for _ in range(8): c = (c << 1 ^ 7) & 255 if c & 128 else c << 1
            if q < len(d) and c == d[q]:
                if nr: aus.append((m, nr * block))
                nr += 1; m = q; continue
        m += 1
    return aus, n
def schreibe(f, b):
    if os.path.exists(f) and os.path.getsize(f) == len(b) and open(f, 'rb').read() == b: return
    with open(f + '.neu', 'wb') as d: d.write(b)
    os.replace(f + '.neu', f)
def zerlege(f, ziel):
    name = os.path.splitext(os.path.basename(f))[0]; s = Sf(f); gu = name == 'GeneralUser-GS'
    pr = [p for p in s.presets if not gu or p[0] in (0, 128)]      # von GeneralUser spielt das Programm nur Bank 0 und die Schlagzeuge
    if not gu and len(pr) > 1: pr = [p for p in pr if (p[0], p[1]) == (0, 0)]
    wer = {}; naehe = {}
    for i, p in enumerate(pr):
        for kl, kh, vl, vh, w in p[3]: wer.setdefault(w, set()).add(i); naehe[w] = min(naehe.get(w, 999), abs(max(kl, min(kh, 60)) - 60) + (0 if vl <= 80 <= vh else 40 + min(abs(vl - 80), abs(vh - 80)) / 4.))
    daten = {w: s.probe(w) for w in wer}; teil = {w: rahmen(d) for w, d in daten.items()}; plan = [0] * len(s.kopf); buendel = []; gesamt = sum(map(len, daten.values()))
    def lege(liste, stelle):       # liste: (Probe, Bytes) in der Reihenfolge der Wichtigkeit
        offen = bytearray(); nr = len(buendel)
        for w, d in liste:
            if offen and len(offen) + len(d) > TEIL * 1.25: buendel.append(bytes(offen)); offen = bytearray(); nr += 1
            plan[w][stelle:stelle + 3] = [nr, len(offen), len(d)]; offen += d
        if offen: buendel.append(bytes(offen))
    for w in daten: plan[w] = [teil[w][1], 0, 0, 0, -1, 0, 0]
    if gu:       # Proben, die dieselben Presets brauchen, liegen zusammen
        gr = {}
        for w in daten: gr.setdefault(tuple(sorted(wer[w])), []).append(w)
        for k in sorted(gr): lege([(w, daten[w]) for w in sorted(gr[k], key=lambda w: naehe[w])], 1)
    elif gesamt <= GANZ: lege([(w, daten[w]) for w in sorted(daten, key=lambda w: naehe[w])], 1)
    else:
        def schnitt(sek):
            aus = {}
            for w, d in daten.items(): st = [b for b, n in teil[w][0] if n >= sek * s.kopf[w][5]]; aus[w] = st[0] if st and st[0] < .85 * len(d) else len(d)
            return aus
        sek = 2.
        while sum(schnitt(sek).values()) > ANFANG and sek > .28: sek -= .05
        sc = schnitt(sek); ordnung = sorted(daten, key=lambda w: naehe[w]); lege([(w, daten[w][:sc[w]]) for w in ordnung], 1); lege([(w, daten[w][sc[w]:]) for w in ordnung if sc[w] < len(daten[w])], 4)
        print('   %s: erste %.2f s jedes Tons sofort, %.2f MB' % (name, sek, sum(sc.values()) / 1e6))
    ps = {'%d/%d' % (p[0], p[1]): sorted({plan[w][i] for x in p[3] for w in [x[4]] for i in (1, 4) if plan[w][i] >= 0}) for p in pr}
    j = json.dumps(dict(proben=plan, buendel=[len(b) for b in buendel], presets=ps), separators=(',', ':')).encode(); k = gzip.compress(struct.pack('<I', len(j)) + j + s.pdta, 9)
    k = k[:4] + b'\0\0\0\0' + k[8:]; schreibe(os.path.join(ziel, name + '.kopf'), k); da = {name + '.kopf'}
    for i, b in enumerate(buendel): schreibe(os.path.join(ziel, '%s-%d.bin' % (name, i)), b); da.add('%s-%d.bin' % (name, i))
    return name, da, dict(presets=[[p[0], p[1], p[2]] for p in pr], kopf=len(k), bytes=sum(map(len, buendel)), teile=len(buendel), roh=sum(teil[w][1] * 2 for w in daten)), len(k) + sum(len(buendel[x]) for x in sorted({plan[w][1] for w in daten})) if not gu else 0
def main():
    q = sys.argv[1] if len(sys.argv) > 1 else os.path.join(R, 'klaenge-klein'); ziel = sys.argv[2] if len(sys.argv) > 2 else os.path.join(R, 'netz', 'klang', 'daten'); os.makedirs(ziel, exist_ok=True); v = {}; da = {'verzeichnis.json'}
    for f in sorted(os.listdir(q)):
        if not f.endswith('.sf3') or f[:-4] in GESPERRT: continue
        n, d, e, erst = zerlege(os.path.join(q, f), ziel); v[n] = e; da |= d; print('%-16s %6.2f MB in %3d Bündeln, erster Ton aus %.2f MB, Kopf %d kB' % (n, e['bytes'] / 1e6, e['teile'], erst / 1e6, e['kopf'] / 1000), flush=True)
    schreibe(os.path.join(ziel, 'verzeichnis.json'), json.dumps(v, separators=(',', ':')).encode())
    for f in os.listdir(ziel):
        if f not in da and re.match(r'^[A-Za-z-]+(-\d+\.bin|\.kopf)$', f): os.remove(os.path.join(ziel, f))
    print('zusammen %.1f MB in %d Dateien' % (sum(os.path.getsize(os.path.join(ziel, f)) for f in os.listdir(ziel)) / 1e6, len(os.listdir(ziel))))
if __name__ == '__main__': main()
