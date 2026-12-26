# py -3.13 schrift.py : Schriftauszüge (woff2 über node) und Notenzeichen als Pfade
import io, json, os, subprocess, struct
from fontTools import subset, ttLib
from fontTools.pens.svgPathPen import SVGPathPen
from fontTools.pens.transformPen import TransformPen
H = os.path.dirname(os.path.abspath(__file__)); W = os.path.dirname(H); Q = os.path.join(os.path.dirname(W), 'inhalt', 'daten', 'schrift')
text = ''.join(chr(c) for c in list(range(32, 127)) + list(range(160, 256))) + 'ıŒœŠšŽž–—‘’‚“”„•…‹›€−×→←↑↓♯♭✓\u2009\u202f\u2011'
for g in ('Regular', 'SemiBold', 'ExtraBold'):
    f = ttLib.TTFont(os.path.join(Q, 'Outfit-%s.ttf' % g)); o = subset.Options(); o.layout_features = ['kern', 'liga', 'tnum', 'mark', 'mkmk', 'ccmp', 'locl']; o.hinting = False; o.name_IDs = [1, 2]; o.drop_tables += ['DSIG']; s = subset.Subsetter(o); s.populate(text=text); s.subset(f)
    b = io.BytesIO(); f.save(b); z = os.path.join(W, 'schrift', 'outfit-%s.ttf' % g.lower()); open(z, 'wb').write(b.getvalue()); print(g, len(b.getvalue()))
f = ttLib.TTFont(os.path.join(Q, 'Bravura.otf')); gs = f.getGlyphSet(); cm = f.getBestCmap(); aus = {}
for n, c in dict(violin=0xE050, voll=0xE0A4, halb=0xE0A3, ganz=0xE0A2, f8auf=0xE240, f8ab=0xE241, f16auf=0xE242, f16ab=0xE243, p4=0xE4E5, p8=0xE4E6, p2=0xE4E4, p16=0xE4E7, kreuz=0xE262, be=0xE260, null=0xE261, punkt=0xE1E7, z2=0xE082, z3=0xE083, z4=0xE084, z6=0xE086, z8=0xE088, bass=0xE062).items():
    p = SVGPathPen(gs, lambda v: ('%.2f' % v).rstrip('0').rstrip('.')); gs[cm[c]].draw(TransformPen(p, (.04, 0, 0, -.04, 0, 0))); aus[n] = [p.getCommands(), round(gs[cm[c]].width * .04, 2)]
json.dump(aus, open(os.path.join(H, 'bravura.json'), 'w')); print('Zeichen', len(json.dumps(aus)))
