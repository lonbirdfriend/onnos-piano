# Packt die Inhalte für die Webfassung: inhalt.gz (alles, was beim Start da sein muss) und fern/ (Klangschnipsel, die einzeln nachkommen)
#   python inhalt.py <ziel> [entpackt]      entpackt: legt stattdessen einen Ordner an, wie ihn der Prüfstand braucht
import gzip, os, re, shutil, struct, sys
W = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))); I = os.path.join(W, 'inhalt'); ziel = sys.argv[1]; offen = 'entpackt' in sys.argv[2:]
KLEIN = os.path.join(W, 'klaenge-klein'); fern, hier = [], []
def packe(b):
    import io
    s = io.BytesIO()
    with gzip.GzipFile(fileobj=s, mode="wb", compresslevel=9, mtime=0) as g: g.write(b)
    return s.getvalue()
def sekunden(b):
    if b[:4] == b'fLaC': r = b[18] << 12 | b[19] << 4 | b[20] >> 4; return ((b[21] & 15) << 32 | int.from_bytes(b[22:26], 'big')) / r
    if b[:4] == b'OggS': r = struct.unpack('<i', b[40:44])[0]; i = b.rfind(b'OggS'); return struct.unpack('<q', b[i + 6:i + 14])[0] / r
    if b[:4] == b'RIFF': return (len(b) - 44) / struct.unpack('<i', b[28:32])[0]
    return 0
for d, _, fs in os.walk(I):
    o = os.path.relpath(d, I).replace('\\', '/')
    for f in sorted(fs):
        p = f if o == '.' else o + '/' + f
        if o.startswith('motor') or o == '.' or f.endswith('.ico') or p in ('daten/update.txt',): continue
        (fern if o.startswith('daten/studio/klaenge') else hier).append((p, os.path.join(d, f)))
if not fern: fern = [('daten/studio/klaenge/' + os.path.relpath(os.path.join(d, f), os.path.join(KLEIN, 'studio')).replace('\\', '/'), os.path.join(d, f)) for d, _, fs in os.walk(os.path.join(KLEIN, 'studio')) for f in fs if f.endswith(('.ogg', '.flac'))]; fern.sort() # im Projekt liegen nur die kleinen
hier.append(('daten/netz.txt', os.path.join(W, 'netz', 'worte.txt'))) # Texte, die im Browser anders heißen
hier.append(('daten/app.txt', os.path.join(W, 'netz', 'worte-app.txt'))) # und in der App noch einmal anders
# Die Klangschnipsel gibt es für den Download verkleinert als Ogg oder FLAC (klaenge-klein/studio), sonst die Originale
zeilen, quelle = [], {}
for p, f in fern:
    k = os.path.join(KLEIN, 'studio', *p.split('/')[3:]); st = os.path.splitext(k)[0]; g = next((st + e for e in ('.ogg', '.flac') if os.path.exists(st + e)), f); n = os.path.splitext(p)[0] + os.path.splitext(g)[1]; b = open(g, 'rb').read(); quelle[n] = g; zeilen.append('%s|%d|%.7f' % (n, len(b), sekunden(b)))
zeilen += ['klaenge/%s|%d|0' % (f, os.path.getsize(os.path.join(KLEIN, f))) for f in sorted(os.listdir(KLEIN)) if f.endswith('.sf3')]
os.makedirs(ziel, exist_ok=True); text = '\n'.join(zeilen).encode()
if offen:
    for p, f in hier: z = os.path.join(ziel, *p.split('/')); os.makedirs(os.path.dirname(z), exist_ok=True); shutil.copyfile(f, z)
    open(os.path.join(ziel, 'fern.txt'), 'wb').write(text)
else:
    aus = [struct.pack('<i', len(hier) + 1)]; lies = lambda p, f: re.sub(rb'(?m)^projekt=.*$', b'projekt=', open(f, 'rb').read()) if p == 'daten/kauf.txt' and 'ohneprojekt' in sys.argv[2:] else open(f, 'rb').read() # siehe netz/bau.py
    for p, b in [('fern.txt', text)] + [(p, lies(p, f)) for p, f in hier]: n = p.encode(); aus += [struct.pack('<ii', len(n), len(b)), n, b]
    roh = b''.join(aus); open(os.path.join(ziel, 'inhalt.gz'), 'wb').write(packe(roh)); print('inhalt.gz %.1f MB, entpackt %.1f MB' % (os.path.getsize(os.path.join(ziel, 'inhalt.gz')) / 1e6, len(roh) / 1e6))
if not offen:
    for n, g in quelle.items(): z = os.path.join(ziel, 'fern', *n.split('/')); os.makedirs(os.path.dirname(z), exist_ok=True); shutil.copyfile(g, z)
print('%d Dateien gleich, %d später (%.0f MB)' % (len(hier), len(quelle), sum(os.path.getsize(g) for g in quelle.values()) / 1e6))
