# Macht aus dem hellen App-Symbol (app/ios/icon.py) klavier.icns in der Form, die der Mac erwartet: runde Ecken, Rand, leichter Schatten. Braucht Pillow
import os
from PIL import Image, ImageDraw, ImageFilter
O = os.path.dirname(os.path.abspath(__file__)); N, K, V = 1024, 824, 4; r = (N - K) // 2
m = Image.new('L', (N * V, N * V)); ImageDraw.Draw(m).rounded_rectangle((r * V, r * V, (N - r) * V - 1, (N - r) * V - 1), 185 * V, fill=255); m = m.resize((N, N), Image.LANCZOS)
b = Image.new('RGBA', (N, N)); s = Image.new('L', (N, N)); s.paste(m, (0, 10)); b.putalpha(s.filter(ImageFilter.GaussianBlur(10)).point(lambda x: x * 3 // 10))
v = Image.new('RGBA', (N, N)); v.paste(Image.open(os.path.join(O, '..', 'ios', 'App', 'Assets.xcassets', 'AppIcon.appiconset', 'hell.png')).convert('RGBA').resize((K, K), Image.LANCZOS), (r, r)); v.putalpha(m)
Image.alpha_composite(b, v).save(os.path.join(O, 'klavier.icns'))
