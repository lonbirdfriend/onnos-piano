# Zeichnet das App-Symbol (Tasten auf Abendrot, wie webseite/bild/favicon.svg) hell, dunkel und getönt, 1024 mal 1024 ohne Alpha. Braucht Pillow
import json, os
from PIL import Image, ImageDraw
O = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'App', 'Assets.xcassets', 'AppIcon.appiconset'); N, V = 1024, 4
def kurve(p):
    a = []
    for i in range(0, len(p) - 1, 3):
        for k in range(121):
            t = k / 120; u = 1 - t; a.append(tuple(u**3 * p[i][j] + 3 * u * u * t * p[i + 1][j] + 3 * u * t * t * p[i + 2][j] + t**3 * p[i + 3][j] for j in (0, 1)))
    return a
def bild(name, grund, weiss, schwarz, bogen):
    g = N * V; b = Image.new('RGB', (g, g), grund); d = ImageDraw.Draw(b); m = g / 64 * .84; ort = lambda x, y: ((x - 32) * m + g / 2, (y - 31.2) * m + g / 2)
    kasten = lambda x, y, w, h, f: d.rectangle((*ort(x, y), *ort(x + w, y + h)), fill=f)
    for x in (12, 26, 40): kasten(x, 24, 12, 28, weiss)
    for x in (20.5, 35.5): kasten(x, 24, 7, 15, schwarz)
    r = 2.5 * m
    for x, y in kurve([(8, 18), (15, 8), (24, 8), (32, 17), (40, 8), (49, 8), (56, 18)]): x, y = ort(x, y); d.ellipse((x - r, y - r, x + r, y + r), fill=bogen)
    b.resize((N, N), Image.LANCZOS).save(os.path.join(O, name), optimize=True)
bild('hell.png', '#FF7A59', '#F6F8FA', '#142130', '#142130')
bild('dunkel.png', '#0B1420', '#F6F8FA', '#142130', '#FF7A59')
bild('getoent.png', '#000000', '#FFFFFF', '#1C1C1C', '#B4B4B4')
eintrag = lambda f, a=None: dict(filename=f, idiom='universal', platform='ios', size='1024x1024', **({'appearances': [{'appearance': 'luminosity', 'value': a}]} if a else {}))
json.dump({'images': [eintrag('hell.png'), eintrag('dunkel.png', 'dark'), eintrag('getoent.png', 'tinted')], 'info': {'author': 'xcode', 'version': 1}}, open(os.path.join(O, 'Contents.json'), 'w', newline='\n'), indent=1)
