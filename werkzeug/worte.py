#!/usr/bin/env python3
# worte.py <arbeitsbaum> [datei.cs ...]   prüft die Übersetzung im Quelltext:
# 1. jeder Text in Spr.T/F/N und jeder deutsch aussehende Text hat einen Eintrag in inhalt/daten/en/worte
# 2. Platzhalter stimmen überein, keine doppelten Schlüssel mit verschiedener Übersetzung, keine deutschen Reste im Englischen
import sys,os,re,glob,io
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding='utf-8')
b=sys.argv[1] if len(sys.argv)>1 else '.'; nur=set(sys.argv[2:])
def un(s): return s.replace('\\"','"').replace('\\n','\n').replace('\\t','\t').replace('\\\\','\\')
w={};fehler=0
def sag(*a):
    global fehler; fehler+=1; print(*a)
for f in sorted(glob.glob(b+'/inhalt/daten/en/worte/*.txt')):
    for nr,z in enumerate(io.open(f,encoding='utf-8-sig'),1):
        z=z.rstrip('\r\n')
        if not z or z[0]=='#': continue
        if '\t' not in z: sag('KEIN TAB',os.path.basename(f),nr,z[:80]); continue
        k,v=z.split('\t',1); k=k.replace('\\n','\n'); v=v.replace('\\n','\n').rstrip()
        if k in w and w[k][0]!=v: sag('DOPPELT',os.path.basename(f),nr,repr(k[:60]),'->',repr(v[:50]),'gegen',repr(w[k][0][:50]),w[k][1])
        w.setdefault(k,(v,os.path.basename(f)))
        if sorted(set(re.findall(r'\{\d+',k)))!=sorted(set(re.findall(r'\{\d+',v))): sag('PLATZHALTER',os.path.basename(f),nr,repr(k[:80]))
        if re.search(r'[äöüßÄÖÜ]',v) and os.path.basename(f)!='lieder.txt' and not re.search(r'§roh',k): sag('UMLAUT IM ENGLISCHEN',os.path.basename(f),nr,repr(v[:80]))
kram={} # Gemalte Aufschriften: Zahl der Zeilen t muss zu en/namen/kram.txt passen, sonst bliebe das Schild deutsch
for z in io.open(b+'/inhalt/daten/en/namen/kram.txt',encoding='utf-8-sig'):
    t=z.rstrip('\r\n').split('\t')
    if len(t)>4 and t[4].strip(): kram[t[0]]=len(t[4].split('¦'))
schild={}
for f in glob.glob(b+'/inhalt/daten/weg/*.txt')+glob.glob(b+'/inhalt/daten/kram/*.txt'):
    d=None
    for z in io.open(f,encoding='utf-8-sig'):
        t=z.rstrip('\r\n').split('|')
        if t[0]=='ding': d=t[1]
        elif t[0]=='t' and t[-1].strip(): schild[d]=schild.get(d,0)+1
for d in sorted(schild):
    if schild[d]!=kram.get(d): sag('SCHILD',d,schild[d],'Aufschriften, englisch',kram.get(d,0))
aus=set(l.rstrip('\r\n').split('\t')[0] for l in io.open(b+'/werkzeug/worte-ausnahmen.txt',encoding='utf-8')) if os.path.exists(b+'/werkzeug/worte-ausnahmen.txt') else set()
lit=re.compile(r'@"((?:[^"]|"")*)"|"((?:[^"\\\r\n]|\\.)*)"')
deu=re.compile(r'[äöüßÄÖÜ]|\b(der|die|das|und|oder|nicht|ein|eine|einen|einem|ist|sind|mit|von|für|auf|zu|im|dein|deine|du|dich|dir|noch|kein|keine|hier|alle|mehr|wie|was|jetzt|Taste|Tasten|Lied|Lieder)\b')
offen={}
# Was nur im Browser vorkommt (#if NETZ), steht in netz/worte.txt, was nur in der App vorkommt, in netz/worte-app.txt
for n in ('worte.txt','worte-app.txt'): aus=set(aus)|set(un(z.split('\t')[0]) for z in io.open(b+'/netz/'+n,encoding='utf-8-sig') if '\t' in z and z[0]!='#') if os.path.exists(b+'/netz/'+n) else aus
for f in sorted(glob.glob(b+'/quelltext/*.cs')):
    n=os.path.basename(f)
    if nur and n not in nur: continue
    if re.search(r'Probe\d*\.cs$|^(Proben|Messung|ProbeMoebel|Sprache|Werkstatt|Erststart|Gangbild|Platten)\.cs$',n): continue
    for nr,z in enumerate(io.open(f,encoding='utf-8-sig'),1):
        if z.lstrip().startswith('//'): continue
        for m in lit.finditer(z):
            t=m.group(1).replace('""','"') if m.group(1) is not None else un(m.group(2))
            vor=z[max(0,m.start()-14):m.start()]; fest=re.search(r'Spr\.(T|F)\($|Spr\.N\([^,()]*, ?$',vor) is not None
            zus=re.match(r', "([^"]+)"\)',z[m.end():]) if vor.endswith('Spr.T(') else None
            if zus: t+='§'+zus.group(1)  # Spr.T("Takt", "zusatz")
            if t in w or t in aus or any(k.startswith(t+'§') for k in ()) : continue
            if fest or (deu.search(t) and not re.match(r'^[\w./\\*#:-]*\.(txt|mid|sf2|wav|png|song|loop|ttf|otf)$',t)): offen.setdefault(n,[]).append((nr,t))
for nr,z in enumerate(io.open(b+'/inhalt/daten/studio/beispiele/beispiele.txt',encoding='utf-8-sig'),1): # Sätze zu den Beispielsongs
    t=z.rstrip('\r\n').split('|')
    if not nur and len(t)==3 and z[0]!='#' and t[2].strip() not in w: offen.setdefault('beispiele.txt',[]).append((nr,t[2].strip()))
z=0
for n in offen:
    print('==',n,len(offen[n]))
    for nr,t in offen[n][:400 if nur else 6]: print('  %d\t%s'%(nr,t[:160].replace('\n','\\n')))
    z+=len(offen[n])
print('Einträge:',len(w),' ohne Eintrag:',z,' Fehler in den Listen:',fehler)
sys.exit(1 if z or fehler else 0)
