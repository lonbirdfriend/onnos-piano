# Trägt app/werte.json in Werte.xcconfig und in die Namen der App ein. app/bau.py oder der Ablauf ruft das vor dem Bauen auf
#   python3 app/ios/werte.py [Baunummer]
import json, os, re, sys
O = os.path.dirname(os.path.abspath(__file__)); w = json.load(open(os.path.join(O, '..', 'werte.json'), encoding='utf-8'))
def schreib(p, t): open(p, 'w', encoding='utf-8', newline='\n').write(t)
nummer = sys.argv[1] if len(sys.argv) > 1 else w['nummer']
schreib(os.path.join(O, 'Werte.xcconfig'), '// Aus app/werte.json, siehe werte.py\nPRODUCT_BUNDLE_IDENTIFIER = %s\nMARKETING_VERSION = %s\nCURRENT_PROJECT_VERSION = %s\nONNO_SCHEMA = %s\n' % (w['kennung'], w['fassung'], nummer, w['schema']))
for s, n in ('de', w['name']), ('en', w['name_en']):
    p = os.path.join(O, 'App', s + '.lproj', 'InfoPlist.strings'); t, k = re.subn(r'^(CFBundle(?:Display)?Name) = ".*";$', lambda m: '%s = "%s";' % (m[1], n), open(p, encoding='utf-8').read(), flags=re.M)
    if k != 2: raise SystemExit(p + ': Name fehlt')
    schreib(p, t)
