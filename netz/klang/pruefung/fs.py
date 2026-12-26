# Vergleichsmotor: die echte FluidSynth-Bibliothek des Programms, nur zum Messen
import os, ctypes as C, numpy as np
R=os.path.dirname(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))).replace("\\","/")+"/"
M=(R+'inhalt/motor').replace('/','\\'); os.environ['PATH']=M+';'+os.environ['PATH']
L=C.CDLL(M+'\\libfluidsynth-3.dll'); V=C.c_void_p
for n in ('new_fluid_settings','new_fluid_synth','fluid_version_str'): getattr(L,n).restype=V
L.fluid_version_str.restype=C.c_char_p
class Fs:
    def __init__(s,kanaele=224,gain=.6,**e):
        s.s=V(L.new_fluid_settings()); s.i('synth.dynamic-sample-loading',1); s.i('synth.polyphony',256); s.i('synth.midi-channels',kanaele); s.n('synth.sample-rate',48000); s.n('synth.gain',gain)
        for k,v in e.items(): (s.i if isinstance(v,int) else s.n)(k.replace('__','.').replace('_','-'),v)
        s.y=V(L.new_fluid_synth(s.s)); s.b={}
    def i(s,k,v): assert L.fluid_settings_setint(s.s,k.encode(),v)==0,k
    def n(s,k,v): assert L.fluid_settings_setnum(s.s,k.encode(),C.c_double(v))==0,k
    def lies(s,k):
        d=C.c_double(); i=C.c_int()
        if L.fluid_settings_getnum(s.s,k.encode(),C.byref(d))==0: return d.value
        if L.fluid_settings_getint(s.s,k.encode(),C.byref(i))==0: return i.value
    def prog(s,k,f,b,p):
        if f not in s.b: s.b[f]=L.fluid_synth_sfload(s.y,f.encode('utf-8'),0)
        assert L.fluid_synth_program_select(s.y,k,s.b[f],b,p)==0
    def an(s,k,t,v): return L.fluid_synth_noteon(s.y,k,t,v)
    def aus(s,k,t): L.fluid_synth_noteoff(s.y,k,t)
    def cc(s,k,c,v): L.fluid_synth_cc(s.y,k,c,v)
    def gen(s,k,g,v): L.fluid_synth_set_gen(s.y,k,g,C.c_float(v))
    def rechne(s,n):
        a=np.zeros((n,2),np.float32); p=a.ctypes.data; L.fluid_synth_write_float(s.y,n,V(p),0,2,V(p),1,2); return a
