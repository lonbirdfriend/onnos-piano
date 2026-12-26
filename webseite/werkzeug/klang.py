# Rendert die Klänge der Webseite aus den Klangdateien des Programms (nur lesend) und legt sie als MP3 in .js-Dateien ab, damit sie auch ohne Server laufen.
# Aufruf: python klang.py toene | stimme | scheune | alles
import base64, ctypes, json, os, subprocess, sys, tempfile, wave
import numpy as np
HIER = os.path.dirname(os.path.abspath(__file__)); WEB = os.path.dirname(HIER); INHALT = os.path.join(os.path.dirname(WEB), 'inhalt'); MOTOR = os.path.join(INHALT, 'motor'); RATE = 44100
os.environ['PATH'] = MOTOR + os.pathsep + os.environ['PATH']; F = ctypes.CDLL(os.path.join(MOTOR, 'libfluidsynth-3.dll')); C = ctypes
for n, r, a in (('new_fluid_settings', C.c_void_p, []), ('new_fluid_synth', C.c_void_p, [C.c_void_p]), ('fluid_synth_sfload', C.c_int, [C.c_void_p, C.c_char_p, C.c_int]), ('fluid_settings_setnum', C.c_int, [C.c_void_p, C.c_char_p, C.c_double]), ('fluid_settings_setint', C.c_int, [C.c_void_p, C.c_char_p, C.c_int]), ('fluid_synth_program_select', C.c_int, [C.c_void_p] + [C.c_int] * 4), ('fluid_synth_noteon', C.c_int, [C.c_void_p] + [C.c_int] * 3), ('fluid_synth_noteoff', C.c_int, [C.c_void_p] + [C.c_int] * 2), ('fluid_synth_cc', C.c_int, [C.c_void_p] + [C.c_int] * 3), ('fluid_synth_pitch_bend', C.c_int, [C.c_void_p] + [C.c_int] * 2), ('fluid_synth_set_gen', C.c_int, [C.c_void_p, C.c_int, C.c_int, C.c_float]), ('fluid_synth_all_sounds_off', C.c_int, [C.c_void_p, C.c_int]), ('fluid_synth_write_float', C.c_int, [C.c_void_p, C.c_int] + [C.c_void_p, C.c_int, C.c_int] * 2), ('delete_fluid_synth', None, [C.c_void_p])): f = getattr(F, n); f.restype = r; f.argtypes = a
class Synth:
    def __init__(s, hall=True):
        e = F.new_fluid_settings(); F.fluid_settings_setnum(e, b'synth.sample-rate', float(RATE)); F.fluid_settings_setnum(e, b'synth.gain', .5); F.fluid_settings_setint(e, b'synth.reverb.active', 1 if hall else 0); F.fluid_settings_setint(e, b'synth.chorus.active', 0); s.s = F.new_fluid_synth(e); s.f = {}
    def wahl(s, kanal, datei, bank, prog):
        p = os.path.join(os.path.dirname(WEB), datei.replace('/', os.sep))
        if p not in s.f: s.f[p] = F.fluid_synth_sfload(s.s, p.encode('utf8'), 0); assert s.f[p] >= 0, p
        assert F.fluid_synth_program_select(s.s, kanal, s.f[p], bank, prog) == 0, (datei, bank, prog)
    def nimm(s, sek):
        n = int(sek * RATE); l = np.zeros(n, 'f4'); r = np.zeros(n, 'f4'); F.fluid_synth_write_float(s.s, n, l.ctypes.data, 0, 1, r.ctypes.data, 0, 1); return (l + r) / 2
    def aus(s):
        for k in range(16): F.fluid_synth_all_sounds_off(s.s, k)
        s.nimm(.05)
def mp3(x, kbit):
    with tempfile.TemporaryDirectory() as o:
        w = os.path.join(o, 'a.wav'); h = wave.open(w, 'wb'); h.setnchannels(1); h.setsampwidth(2); h.setframerate(RATE); h.writeframes((np.clip(x, -1, 1) * 32767).astype('<i2').tobytes()); h.close(); z = os.path.join(o, 'a.mp3')
        subprocess.check_call(['ffmpeg', '-v', 'error', '-i', w, '-c:a', 'libmp3lame', '-b:a', '%dk' % kbit, '-write_xing', '1', z], stdin=subprocess.DEVNULL); return base64.b64encode(open(z, 'rb').read()).decode()
def lege(name, daten):
    os.makedirs(os.path.join(WEB, 'klang'), exist_ok=True); p = os.path.join(WEB, 'klang', name + '.js'); open(p, 'w', encoding='utf8', newline='\n').write('ONNO.klangDa(' + json.dumps(name) + ',' + json.dumps(daten, separators=(',', ':')) + ');\n'); return os.path.getsize(p) // 1024
def bereich(t): return [n for a in t.split(',') for n in range(int(a.split('-')[0]), int(a.split('-')[-1]) + 1)]
def instrumente():
    l = []
    for z in open(os.path.join(INHALT, 'daten', 'instrumente.txt'), encoding='utf-8-sig'):
        t = z.rstrip('\n').split('|')
        if z[0] == '#' or len(t) < 9: continue
        d = dict(gruppe=t[0], name=t[1], symbol=t[2], datei=t[3], bank=int(t[4]), prog=int(t[5]), schieb=int(t[6]), pegel=float(t[7]), toene=bereich(t[8]), reihe=len(t) > 9 and t[9] == 'r')
        if d['name'] == 'Lagerfeuer-Gitarre': d.update(datei='klaenge/GeneralUser-GS.sf2', prog=25, toene=list(range(28, 100)), schieb=0)  # die Aufnahme im Programm darf nicht auf die Webseite
        l.append(d)
    return l
def rand(x, aus):  # Stille vorn weg, hinten ausblenden
    i = np.argmax(np.abs(x) > .002 * max(1e-6, np.abs(x).max())); x = x[max(0, i - 40):].copy(); n = int(aus * RATE); n = min(n, len(x)); x[-n:] *= np.linspace(1, 0, n) ** 1.5; return x
def toene(nur=None):
    summe = 0
    for nr, d in enumerate(instrumente()):
        if nur is not None and nr not in nur: continue
        s = Synth(nr > 0); s.wahl(0, d['datei'], d['bank'], d['prog']); klavier = d['name'] in ('Flügel', 'Klavier'); aus = {}; roh = {}
        # „toene“ sind Tasten: Der Klang wird um „schieb“ verschoben gespielt, wie im Programm
        if d['reihe']: wahl = d['toene'][:15]; lang = .75; halt = .3
        else:
            ziel = (36, 43, 48, 53, 57, 60, 64, 67, 71, 74, 79, 84) if nr == 0 else (43, 52, 60, 67, 74, 83); lo, hi = d['toene'][0], d['toene'][-1]
            wahl = sorted(set(min(d['toene'], key=lambda t: abs(t - min(max(z, lo), hi))) for z in ziel)); lang = 2.4 if nr == 0 else 1.9; halt = 1.7 if nr == 0 else 1.35
        for t in wahl:
            F.fluid_synth_noteon(s.s, 0, max(0, min(127, t + d['schieb'])), 96); a = s.nimm(halt); F.fluid_synth_noteoff(s.s, 0, max(0, min(127, t + d['schieb']))); b = s.nimm(lang - halt); s.aus(); roh[t] = rand(np.concatenate([a, b]), .12 if d['reihe'] else .45)
        spitze = np.mean([np.sqrt(np.mean(x[:int(.4 * RATE)] ** 2)) for x in roh.values()]); g = .16 / max(1e-5, spitze); g = min(g, .95 / max(np.abs(x).max() for x in roh.values()))
        for t, x in roh.items(): aus[t] = mp3(x * g, 64 if nr == 0 else 48)
        k = lege('i%02d' % nr, dict(reihe=1 if d['reihe'] else 0, t=aus)); summe += k; print(nr, d['name'], k, 'KB', len(aus), 'Töne', round(g, 2)); F.delete_fluid_synth(s.s)
    print('Summe', summe, 'KB')
def stimme():  # Onnos Stimme ist ein Instrument: Klarinette, tief, gedämpft, mit kleinem Schleifer von unten
    s = Synth(True); s.wahl(0, 'klaenge/GeneralUser-GS.sf2', 0, 71); F.fluid_synth_cc(s.s, 0, 7, 78); aus = {}
    for gen, wert in ((8, -2300), (34, 1500), (38, 900)): F.fluid_synth_set_gen(s.s, 0, gen, float(wert))
    for t in (47, 51, 55, 59, 63, 67):
        teile = []; F.fluid_synth_pitch_bend(s.s, 0, 8192 - 3686); F.fluid_synth_noteon(s.s, 0, t, 80)
        for i in range(11): F.fluid_synth_pitch_bend(s.s, 0, int(8192 - 3686 * (1 - (i + 1) / 11.))); teile.append(s.nimm(.005))
        teile.append(s.nimm(.085)); F.fluid_synth_noteoff(s.s, 0, t); teile.append(s.nimm(.16)); s.aus(); aus[t] = rand(np.concatenate(teile), .06)
    g = .5 / max(np.abs(x).max() for x in aus.values()); print('stimme', lege('stimme', dict(reihe=0, t={k: mp3(x * g, 64) for k, x in aus.items()})), 'KB')
NOTE = dict(C=0, D=2, E=4, F=5, G=7, A=9, B=11, H=11)

def midi(t):
    n = NOTE[t[0]]; i = 1
    while t[i] in '#b': n += 1 if t[i] == '#' else -1; i += 1
    return n + 12 * (int(t[i:]) + 1)
def scheune():  # Sechs Spuren aus dem Studio-Paket „Onno“, vier Takte, C G Am F
    BPM = 112; S = 60. / BPM / 4; TAKTE = 4; N = int(round(S * 16 * TAKTE * RATE)); STUFEN = [0, -3, -2, -4]; LEITER = [0, 2, 4, 5, 7, 9, 11]; GU = 'klaenge/GeneralUser-GS.sf2'
    muster = {}; art = None
    for z in open(os.path.join(INHALT, 'daten', 'studio', '13-onno.txt'), encoding='utf-8-sig'):
        if z[0] in '#\n': continue
        if z[0] == ' ': muster[art].append(z.strip())
        else: art = z.split('|')[1].strip(); muster[art] = []
    def leiter(t, st): o, r = divmod(t, 12); i = LEITER.index(r) + st; return (o + i // 7) * 12 + LEITER[i % 7]
    def rechne(ereignisse, wahl, hall=True):  # einmal vorlaufen lassen, dann eine Runde aufnehmen: So klingt der Nachhall über die Naht
        s = Synth(hall); wahl(s); alle = sorted([(t + r * N, a, k, v) for t, a, k, v in ereignisse for r in (0, 1)], key=lambda e: (e[0], e[1])); x = []; jetzt = 0
        for t, an, k, v in alle:
            if t > jetzt: x.append(s.nimm((t - jetzt) / float(RATE) + 1e-9)); jetzt = t
            (F.fluid_synth_noteon(s.s, 0, k, v) if an else F.fluid_synth_noteoff(s.s, 0, k))
        x.append(s.nimm((2 * N - jetzt) / float(RATE) + .01)); x = np.concatenate(x); return x[N:2 * N]
    def beat(*namen):
        e = []
        for zeile in sum((muster[n] for n in namen), []):
            k, m = zeile.split(':'); m = m.strip(); 
            for i in range(16 * TAKTE):
                c = m[i % len(m)]
                if c != '.': e += [(int(i * S * RATE), 1, int(k), dict(X=112, x=84, o=58)[c]), (int((i + .9) * S * RATE), 0, int(k), 0)]
        return e
    def linie(name, ziehen, hoch=0):
        e = []; l = muster[name][0].split(); i = 0; j = 0
        while i < 16 * TAKTE:
            t = l[j % len(l)]; j += 1; ts, _, d = t.rpartition('-'); v = 112 if d[-1] == '!' else 62 if d[-1] == '?' else 88; d = int(d.rstrip('!?'))
            if ts != '.':
                for n in ts.split('+'): k = midi(n) + hoch; k = leiter(k, STUFEN[i // 16 % 4]) if ziehen else k; e += [(int(i * S * RATE), 1, k, v), (int((i + d * .94) * S * RATE), 0, k, 0)]
            i += d
        return e
    def prog(datei, bank, p): return lambda s: s.wahl(0, datei, bank, p)
    def effekt(name, bei, laut):
        w = os.path.join(INHALT, 'daten', 'studio', 'klaenge', 'onno', name); o = tempfile.mkdtemp(); z = os.path.join(o, 'x.f32'); subprocess.check_call(['ffmpeg', '-v', 'error', '-i', w, '-ac', '1', '-ar', str(RATE), '-f', 'f32le', z], stdin=subprocess.DEVNULL); d = np.fromfile(z, 'f4'); os.remove(z); os.rmdir(o)
        x = np.zeros(N, 'f4'); a = int(bei * 16 * S * RATE); d = d / np.abs(d).max() * laut; np.add.at(x, (a + np.arange(len(d))) % N, d); return x
    spuren = [('beat', rechne(beat('Schunkelbrise', 'Muschelkiste'), prog(GU, 128, 0)), .85), ('bass', rechne(linie('Barfuß im Schlick', True), prog('klaenge/ebass.sf2', 0, 0) if False else prog(GU, 0, 33)), .75),
              ('ukulele', rechne(linie('Strandkorb-Ukulele', True, -12 + 12), prog('klaenge/ukulele.sf2', 0, 0)), .6), ('okarina', rechne(linie('Möwe auf Pfahl', False), prog('klaenge/okarina.sf2', 0, 0) if False else prog(GU, 0, 79)), .5), ('xylophon', rechne(linie('Krabbengang', False), prog('klaenge/xylophon.sf2', 0, 0)), .5),
              ('moewen', effekt('moewenschar.wav', 0, .5) + effekt('nebelhorn.wav', 3, .55) + effekt('schiffsglocke.wav', 2, .35), .55)]
    aus = dict(bpm=BPM, lang=N / float(RATE), s={}, w={})
    for name, x, ziel in spuren:
        x = x / max(1e-5, np.abs(x).max()) * ziel; v = int(.1 * RATE); aus['s'][name] = mp3(np.concatenate([x[-v:], x, x[:v]]), 64); h = np.array_split(np.abs(x), 192); w = np.array([np.sqrt(np.mean(a ** 2)) for a in h]); aus['w'][name] = [int(99 * a / w.max()) for a in w]
    aus['vor'] = .1; print('scheune', lege('scheune', aus), 'KB', aus['lang'])
if __name__ == '__main__':
    a = sys.argv[1] if len(sys.argv) > 1 else 'alles'
    if a in ('toene', 'alles'): toene([int(x) for x in sys.argv[2:]] or None)
    if a in ('stimme', 'alles'): stimme()
    if a in ('scheune', 'alles'): scheune()
