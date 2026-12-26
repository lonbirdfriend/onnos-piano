# -*- coding: utf-8 -*-
# Zählt, was im Programm steckt, für Webseite, Store-Text und Anleitung.
# Aufruf: python werkzeug/zahlen.py [ziel.json]    ohne Ziel: arbeit/zahlen.json neben dem Hauptprojekt
# Gezählt wird nur, was man offen sehen und bekommen kann.
import io, json, os, re, subprocess, sys

W = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); D = os.path.join(W, 'inhalt', 'daten')
def zeilen(*p):
    with io.open(os.path.join(D, *p), encoding='utf-8-sig') as f: return [z.rstrip('\r\n') for z in f if z.strip() and not z.lstrip().startswith('#')]
def ordner(*p): return sorted(f for f in os.listdir(os.path.join(D, *p)) if f.endswith('.txt'))
def quelle(n):
    with io.open(os.path.join(W, 'quelltext', n), encoding='utf-8-sig') as f: return f.read()

# Lernen, Lieder, Instrumente, Looper
lektionen = {}
for z in zeilen('lernweg.txt'):
    s, k = z.split('|', 1); lektionen[s] = lektionen.get(s, 0) + len(k.split())
lieder = {}; wurzel = os.path.join(W, 'inhalt', 'Lieder')
for d in sorted(os.listdir(wurzel)):
    if d != 'Eigene Songs' and os.path.isdir(os.path.join(wurzel, d)): lieder[d] = sum(f.lower().endswith(('.mid', '.midi')) for _, _, l in os.walk(os.path.join(wurzel, d)) for f in l)
instrumente = [z.split('|') for z in zeilen('instrumente.txt')]
beats = len(re.findall(r'(?m)^\s+B\("', quelle('Looper.cs')))
wissen = [z.split('|', 1)[0].strip() for z in zeilen('wissen.txt') if '|' in z]

# Studio: Pakete aus daten/studio. Die alten kleinen Stile stehen im Quelltext
sorten = ('beat', 'perk', 'fill', 'bass', 'akkorde', 'melodie', 'effekt'); pakete = []
for f in ordner('studio'):
    if not f[0].isdigit() or f.count('.') > 1: continue
    z = [x for x in zeilen('studio', f) if x[0] not in ' \t']; pakete.append((f[3:-4], sum(x.split('|')[0].strip() in sorten for x in z)))

# Laden: Kleidung, Möbel, Raum, Aussicht
dinge = {}
for f in ordner('kram'):
    for z in zeilen('kram', f):
        if z.startswith('ding|'):
            t = z.split('|'); dinge[t[1]] = t[2]
kleid = ('hut', 'brille', 'bart', 'hals', 'koerper', 'ruecken', 'fuss', 'freund'); moebel = ('boden', 'wand', 'klein', 'teppich'); raum = ('tapete', 'diele'); ausblick = ('draussen',)
def zaehl(plaetze): return sum(d in plaetze for d in dinge.values())
rest = set(dinge.values()) - set(kleid + moebel + raum + ausblick)

spiele = re.findall(r'public Spiel\w+\(\) \{ Id = "(\w+)"', quelle('Automat.cs') + quelle('Rennen.cs') + quelle('Huhn.cs'))
stimmen = re.findall(r'(?m)^\s+S\((\d+), "', quelle('Stimmen.cs'))
zimmer = 1 + sum(z.startswith('ding|zimmer-') for z in zeilen('zimmer.txt')); witze = {n: len(zeilen(n + '.txt')) for n in ('witze', 'witze-schlecht', 'witze-okay', 'witze-gut', 'witze-gut2')}
if rest: sys.exit('Unbekannte Plätze in daten/kram: ' + ascii(sorted(rest)))

aus = {
    'hinweis': 'Erzeugt mit werkzeug/zahlen.py.',
    'fassung': zeilen('fassung.txt')[0].strip() if os.path.exists(os.path.join(D, 'fassung.txt')) else '',
    'lektionen': sum(lektionen.values()), 'lektionen_je_stufe': lektionen, 'lieder': sum(lieder.values()), 'lieder_je_ordner': lieder,
    'instrumente': len(instrumente), 'looper_beats': beats, 'liedtexte': len(ordner('texte')), 'wissen': len(wissen), 'wissen_zu_liedern': len(set(wissen)),
    'studio_pakete': len(pakete), 'studio_bausteine': sum(n for _, n in pakete), 'studio_hinweis': 'ohne die sechs kleinen alten Stile und die Extras',
    'studio_beispiele': len([f for f in os.listdir(os.path.join(D, 'studio', 'beispiele')) if f.endswith('.song')]),
    'kleidung': zaehl(kleid), 'moebel': zaehl(moebel), 'tapeten_boeden': zaehl(raum), 'ausblicke': zaehl(ausblick), 'laden_zusammen': zaehl(kleid + moebel + raum + ausblick),
    'zimmer': zimmer, 'spiele': len(spiele), 'stimmen': len(stimmen), 'witze': sum(witze.values())}
if len(sys.argv) > 1: ziel = sys.argv[1]
else:
    g = subprocess.check_output(['git', '-C', W, 'rev-parse', '--path-format=absolute', '--git-common-dir']).decode('utf-8').strip(); ziel = os.path.join(os.path.dirname(g), 'arbeit', 'zahlen.json')
with io.open(ziel, 'w', encoding='utf-8', newline='\n') as f: f.write(json.dumps(aus, ensure_ascii=False, indent=2) + '\n')
for k, v in aus.items():
    if isinstance(v, int): print('%-18s %5d' % (k, v))
