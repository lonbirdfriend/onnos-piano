package de.onnosklavier.app;

import java.util.Arrays;

/** Macht aus dem Strom von Android ganze MIDI-Nachrichten: mit wiederholtem Status („running status“), Takt mitten in anderen Nachrichten und SysEx über mehrere Pakete */
final class MidiZerleger {
    interface Ziel { void nachricht(byte[] ganz, long zeit); }
    private static final int GRENZE = 1 << 16; // längere SysEx sind Klangdaten, damit fängt das Programm nichts an
    private final Ziel ziel; private final byte[] kurz = new byte[3]; private int status, da, braucht; private byte[] lang = new byte[64]; private int n; private boolean sysex, zuLang; private long seit;

    MidiZerleger(Ziel ziel) { this.ziel = ziel; }

    /** Datenbytes nach dem Status, -1 = gibt es nicht */
    static int laenge(int s) {
        if (s < 0x80) return -1; if (s < 0xF0) { int a = s & 0xF0; return a == 0xC0 || a == 0xD0 ? 1 : 2; }
        switch (s) { case 0xF1: case 0xF3: return 1; case 0xF2: return 2; case 0xF6: return 0; default: return -1; }
    }

    void nimm(byte[] b, int ab, int anzahl, long zeit) {
        for (int i = ab; i < ab + anzahl; i++) {
            int x = b[i] & 0xFF;
            if (x >= 0xF8) { if (x != 0xFE && x != 0xF9 && x != 0xFD) ziel.nachricht(new byte[] { (byte) x }, zeit); continue; } // Lebenszeichen (FE, dreimal je Sekunde) sagt niemandem etwas
            if (sysex) {
                if (x < 0x80 || x == 0xF7) { if (n == GRENZE) zuLang = true; else { if (n == lang.length) lang = Arrays.copyOf(lang, n * 2); lang[n++] = (byte) x; } if (x == 0xF7) { sysex = false; if (!zuLang) ziel.nachricht(Arrays.copyOf(lang, n), seit); lang = new byte[64]; } continue; }
                sysex = false; // abgebrochen, das neue Byte ist schon die nächste Nachricht
            }
            if (x == 0xF0) { sysex = true; zuLang = false; n = 0; lang[n++] = (byte) x; status = 0; seit = zeit; continue; }
            if (x >= 0x80) { braucht = laenge(x); status = braucht < 0 ? 0 : x; da = 0; seit = zeit; if (braucht == 0) { ziel.nachricht(new byte[] { (byte) x }, zeit); status = 0; } continue; }
            if (status == 0) continue; // Datenbyte ohne Anfang
            if (da == 0) seit = zeit; kurz[++da] = (byte) x; if (da < braucht) continue;
            kurz[0] = (byte) status; ziel.nachricht(Arrays.copyOf(kurz, da + 1), seit); da = 0; if (status >= 0xF0) status = 0; // nur Kanalnachrichten wiederholen ihren Status
        }
    }
}
