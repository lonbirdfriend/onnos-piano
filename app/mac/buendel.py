# Legt das Programmpaket für den Mac an: Info.plist aus app/werte.json, Texte, Symbol, Webfassung. bau.sh ruft das auf
#   python3 app/mac/buendel.py <Ziel.app> <übersetztes Programm> <Fassung> <Baunummer> [Anhang an die Kennung]
import json, os, plistlib, re, shutil, sys
O = os.path.dirname(os.path.abspath(__file__)); A = os.path.dirname(O); w = json.load(open(os.path.join(A, 'werte.json'), encoding='utf-8'))
ziel, programm, fassung, nummer = sys.argv[1:5]; kennung = w['kennung'] + (sys.argv[5] if len(sys.argv) > 5 else ''); web = os.path.join(A, 'web')
if not re.fullmatch(r'\d+(\.\d+){1,2}', fassung): raise SystemExit('Die Fassung sieht so aus: 1.1')
if not os.path.exists(os.path.join(web, 'spielen', 'index.html')): raise SystemExit('app/web fehlt. Vorher: python3 netz/bau.py; python3 app/bau.py')
I = os.path.join(ziel, 'Contents'); R = os.path.join(I, 'Resources'); shutil.rmtree(ziel, ignore_errors=True); os.makedirs(os.path.join(I, 'MacOS')); os.makedirs(R)

def setze(x):
    if isinstance(x, dict): return {k: setze(v) for k, v in x.items()}
    if isinstance(x, list): return [setze(v) for v in x]
    return x.replace('KENNUNG', w['kennung']).replace('SCHEMA', w['schema']) if isinstance(x, str) else x
info = setze(plistlib.load(open(os.path.join(O, 'Info.plist'), 'rb')))
info.update(CFBundleIdentifier=kennung, CFBundleName=w['name'], CFBundleDisplayName=w['name'], CFBundleShortVersionString=fassung, CFBundleVersion=nummer, OnnoSchema=w['schema'])
for k in ('DTSDKName', 'DTSDKBuild', 'DTPlatformName', 'DTPlatformVersion', 'DTXcode', 'DTXcodeBuild', 'BuildMachineOSBuild'): # verlangt der Mac App Store, bau.sh kennt die Werte
    if os.environ.get(k): info[k] = os.environ[k]
plistlib.dump(info, open(os.path.join(I, 'Info.plist'), 'wb')); open(os.path.join(I, 'PkgInfo'), 'wb').write(b'APPL????')

def texte(p): return {k.strip().strip('"'): v for k, v in re.findall(r'^("[^"]+"|\w+) = "(.*)";$', open(p, encoding='utf-8').read(), flags=re.M)}
gebraucht = {x for f in os.listdir(os.path.join(O, 'App')) for x in re.findall(r'wort\("([^"]+)"\)', open(os.path.join(O, 'App', f), encoding='utf-8').read())}
for s, name in ('de', w['name']), ('en', w['name_en']):
    d = os.path.join(R, s + '.lproj'); os.makedirs(d); t = texte(os.path.join(O, s + '.lproj', 'InfoPlist.strings')); t.update(CFBundleName=name, CFBundleDisplayName=name); plistlib.dump(t, open(os.path.join(d, 'InfoPlist.strings'), 'wb'), fmt=plistlib.FMT_BINARY)
    l = {x: x for x in gebraucht} if s == 'de' else texte(os.path.join(O, 'en.lproj', 'Localizable.strings')) # deutsch steht schon im Quelltext
    if gebraucht - set(l): raise SystemExit('en.lproj/Localizable.strings: Es fehlt ' + ', '.join(sorted(gebraucht - set(l))))
    plistlib.dump(l, open(os.path.join(d, 'Localizable.strings'), 'wb'), fmt=plistlib.FMT_BINARY)
z = os.path.join(I, 'MacOS', info['CFBundleExecutable']); shutil.copyfile(programm, z); os.chmod(z, 0o755)
shutil.copyfile(os.path.join(O, 'klavier.icns'), os.path.join(R, 'klavier.icns')); shutil.copyfile(os.path.join(A, 'werte.json'), os.path.join(R, 'werte.json')); shutil.copyfile(os.path.join(A, 'ios', 'App', 'PrivacyInfo.xcprivacy'), os.path.join(R, 'PrivacyInfo.xcprivacy'))
shutil.copytree(web, os.path.join(R, 'web'), copy_function=shutil.copyfile)
# Anders als am Handy bleibt der Ordner der App nach dem Löschen liegen
for datei, alt, neu in (('datenschutz.html', 'Löschst du die App, sind sie weg.', 'Dort bleiben sie auch, wenn du das Programm löschst, bis du sie selbst entfernst (Ordner Library/Containers in deinem Benutzerordner).'), ('en/privacy.html', 'Delete the app and they are gone.', 'They stay there even if you delete the program, until you remove them yourself (folder Library/Containers in your home folder).')):
    f = os.path.join(R, 'web', *datei.split('/')); t = open(f, encoding='utf-8').read()
    if t.count(alt) != 1: raise SystemExit(datei + ': Der Satz zum Löschen fehlt')
    open(f, 'w', encoding='utf-8', newline='\n').write(t.replace(alt, neu))
print('%s %s (%s), %.0f MB' % (kennung, fassung, nummer, sum(os.path.getsize(os.path.join(o, f)) for o, _, l in os.walk(ziel) for f in l) / 1e6))
