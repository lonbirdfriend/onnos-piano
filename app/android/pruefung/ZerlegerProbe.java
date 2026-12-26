// Prüft MidiZerleger ohne Android: javac -d <aus> …/MidiZerleger.java pruefung/ZerlegerProbe.java && java -cp <aus> de.onnosklavier.app.ZerlegerProbe
package de.onnosklavier.app;

import java.util.ArrayList;
import java.util.List;
import java.util.Random;

public final class ZerlegerProbe {
    static int schlecht;
    static byte[] b(int... x) { byte[] y = new byte[x.length]; for (int i = 0; i < x.length; i++) y[i] = (byte) x[i]; return y; }
    static String hex(byte[] b) { StringBuilder s = new StringBuilder(); for (byte x : b) s.append(String.format("%02X", x)); return s.toString(); }
    static void pruefe(String was, int[] strom, String soll) {
        Random r = new Random(7); for (int lauf = 0; lauf < 200; lauf++) { // dieselben Bytes, immer anders in Pakete geteilt
            List<String> l = new ArrayList<>(); MidiZerleger z = new MidiZerleger((g, t) -> l.add(hex(g))); byte[] a = b(strom); int i = 0; while (i < a.length) { int n = lauf == 0 ? a.length : 1 + r.nextInt(4); n = Math.min(n, a.length - i); byte[] p = new byte[n + 3]; System.arraycopy(a, i, p, 2, n); z.nimm(p, 2, n, 5); i += n; }
            String ist = String.join(" ", l); if (!ist.equals(soll)) { schlecht++; System.out.println("FEHLER  " + was + ": " + ist + " statt " + soll); return; } } System.out.println("ok      " + was);
    }
    public static void main(String[] x) {
        pruefe("Anschlag und Loslassen", new int[] { 0x90, 60, 100, 0x80, 60, 0 }, "903C64 803C00");
        pruefe("Wiederholter Status", new int[] { 0x90, 60, 100, 62, 101, 60, 0 }, "903C64 903E65 903C00");
        pruefe("Takt mittendrin", new int[] { 0x90, 60, 0xF8, 100, 0xF8, 62, 101 }, "F8 903C64 F8 903E65");
        pruefe("Lebenszeichen fällt weg", new int[] { 0xFE, 0x90, 0xFE, 60, 100 }, "903C64");
        pruefe("SysEx mit Takt darin", new int[] { 0xF0, 0x7E, 0xF8, 1, 0xF7, 0xB0, 64, 127 }, "F8 F07E01F7 B0407F");
        pruefe("SysEx abgebrochen", new int[] { 0xF0, 1, 2, 0x90, 60, 100 }, "903C64");
        pruefe("Nach SysEx kein alter Status", new int[] { 0x90, 60, 100, 0xF0, 1, 0xF7, 60, 0 }, "903C64 F001F7");
        pruefe("Programmwechsel und Druck", new int[] { 0xC1, 5, 6, 0xD0, 9, 0xE0, 0, 64 }, "C105 C106 D009 E00040");
        pruefe("Allgemeine Nachrichten", new int[] { 0xF2, 1, 2, 3, 0xF3, 4, 0xF6, 0xF1, 5 }, "F20102 F304 F6 F105");
        pruefe("Müll am Anfang", new int[] { 1, 2, 3, 0xF7, 0xF4, 5, 0x90, 60, 1 }, "903C01");
        int[] lang = new int[70002]; lang[0] = 0xF0; lang[70001] = 0xF7; List<byte[]> l = new ArrayList<>(); MidiZerleger z = new MidiZerleger((g, t) -> l.add(g)); z.nimm(b(lang), 0, lang.length, 0); z.nimm(b(0x90, 1, 2), 0, 3, 0); if (l.size() != 1 || !hex(l.get(0)).equals("900102")) { schlecht++; System.out.println("FEHLER  Riesige SysEx"); } else System.out.println("ok      Riesige SysEx wird übergangen");
        System.exit(schlecht == 0 ? 0 : 1);
    }
}
