package de.onnosklavier.app;

import android.Manifest;
import android.annotation.SuppressLint;
import android.app.Activity;
import android.bluetooth.BluetoothAdapter;
import android.bluetooth.BluetoothDevice;
import android.bluetooth.BluetoothManager;
import android.bluetooth.le.ScanFilter;
import android.bluetooth.le.ScanResult;
import android.companion.AssociationRequest;
import android.companion.BluetoothLeDeviceFilter;
import android.companion.CompanionDeviceManager;
import android.content.Intent;
import android.content.IntentSender;
import android.content.pm.PackageManager;
import android.media.midi.MidiDevice;
import android.media.midi.MidiDeviceInfo;
import android.media.midi.MidiInputPort;
import android.media.midi.MidiManager;
import android.media.midi.MidiOutputPort;
import android.media.midi.MidiReceiver;
import android.os.Build;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.os.ParcelUuid;
import android.util.Log;
import android.widget.Toast;
import java.io.IOException;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.Set;
import java.util.TreeMap;
import org.json.JSONArray;
import org.json.JSONException;
import org.json.JSONObject;

/** Keyboards über USB und Bluetooth. Was bei Android „Ausgang“ des Geräts heißt, ist für die Seite ein Eingang („input“), genau wie bei Web MIDI */
final class Midi {
    interface Seite { void ereignis(String was, String wert); void rechne(String js, Rueck r); boolean sichtbar(); }
    interface Rueck { void da(String wert); }
    static final int SUCHE = 41, EINSCHALTEN = 42;
    private static final ParcelUuid DIENST = ParcelUuid.fromString("03B80E5A-EDE8-4B33-A751-6CE34EC4C700"); // MIDI über Bluetooth
    private final Activity a; private final Seite seite; private final MidiManager m; private final Handler h;
    private final Map<Integer, Geraet> geraete = new TreeMap<>(); private final Map<String, MidiDevice> funk = new HashMap<>(); private final Set<String> versucht = new HashSet<>();
    private boolean an; private int seiten; private volatile double versatz = Double.NaN; // performance.now der Seite minus System.nanoTime in ms, beide zählen dieselbe Uhr
    private Rueck suche;

    Midi(Activity a, Seite seite) {
        this.a = a; this.seite = seite; h = Build.VERSION.SDK_INT >= 28 ? Handler.createAsync(Looper.getMainLooper()) : new Handler(Looper.getMainLooper()); // wartet nicht aufs nächste Bild
        m = a.getPackageManager().hasSystemFeature(PackageManager.FEATURE_MIDI) ? a.getSystemService(MidiManager.class) : null;
    }
    boolean geht() { return m != null; }

    // ---------- Geräte ----------
    private final MidiManager.DeviceCallback wechsel = new MidiManager.DeviceCallback() {
        @Override public void onDeviceAdded(MidiDeviceInfo i) { dazu(i); }
        @Override public void onDeviceRemoved(MidiDeviceInfo i) { Geraet g = geraete.remove(i.getId()); funk.values().removeIf(d -> { if (d.getInfo().getId() != i.getId()) return false; schliesse(d); return true; }); if (g != null) { g.zu(); melde(); } }
    };
    /** Die Seite will Keyboards. Darf mehrmals kommen, auch nach einem Neuladen */
    @SuppressWarnings("deprecation") // die neueren Aufrufe gibt es erst ab Android 13, diese hier tun dasselbe
    void auf() {
        if (m == null) { melde(); return; } stelleUhr(60, Double.NEGATIVE_INFINITY, Double.POSITIVE_INFINITY);
        if (!an) { an = true; m.registerDeviceCallback(wechsel, h); for (MidiDeviceInfo i : m.getDevices()) dazu(i); }
        melde(); verbindeBekannte();
    }
    private void dazu(MidiDeviceInfo i) {
        if (!an || geraete.containsKey(i.getId()) || i.getInputPortCount() + i.getOutputPortCount() == 0) return; Geraet g = new Geraet(i); geraete.put(i.getId(), g);
        m.openDevice(i, d -> { if (d == null) { if (geraete.remove(i.getId(), g)) melde(); return; } if (geraete.get(i.getId()) != g) { schliesse(d); return; } g.offen(d); melde(); }, h);
    }
    private void melde() {
        JSONArray l = new JSONArray(); for (Geraet g : geraete.values()) if (g.geraet != null) g.ports(l); seite.ereignis("midi.ports", l.toString());
    }
    void zu() { if (m == null) return; if (an) m.unregisterDeviceCallback(wechsel); an = false; for (Geraet g : geraete.values()) g.zu(); geraete.clear(); for (MidiDevice d : funk.values()) schliesse(d); funk.clear(); h.removeCallbacksAndMessages(null); }
    /** Beim Weggehen: Was noch gedrückt ist, loslassen. Danach kommt nichts mehr, bis die App wieder zu sehen ist */
    void ruhe() { for (Geraet g : geraete.values()) for (Eingang e : g.ein) e.loslassen(); leere(); }
    void weiter() { versucht.clear(); if (an) verbindeBekannte(); }
    void neueSeite() { versatz = Double.NaN; seiten++; }

    String sende(String port, JSONArray daten) throws JSONException {
        byte[] b = new byte[daten.length()]; for (int i = 0; i < b.length; i++) b[i] = (byte) daten.getInt(i);
        for (Geraet g : geraete.values()) for (int p = 0; p < g.info.getInputPortCount(); p++) if (g.ausName(p).equals(port)) try { MidiInputPort z = g.aus(p); if (z == null) return "belegt"; z.send(b, 0, b.length); return null; } catch (IOException e) { return "gestört"; }
        return "weg";
    }
    private static void schliesse(java.io.Closeable c) { try { if (c != null) c.close(); } catch (IOException e) { Log.w("Onno", "Schließen", e); } }

    private final class Geraet {
        final MidiDeviceInfo info; MidiDevice geraet; final List<Eingang> ein = new ArrayList<>(); private final Map<Integer, MidiInputPort> aus = new HashMap<>();
        Geraet(MidiDeviceInfo i) { info = i; }
        void offen(MidiDevice d) { geraet = d; for (int p = 0; p < info.getOutputPortCount(); p++) { MidiOutputPort o = d.openOutputPort(p); if (o != null) ein.add(new Eingang("d" + info.getId() + "-ein" + p, p, o)); } }
        String ausName(int p) { return "d" + info.getId() + "-aus" + p; }
        MidiInputPort aus(int p) { MidiInputPort z = aus.get(p); if (z == null && geraet != null) { z = geraet.openInputPort(p); if (z != null) aus.put(p, z); } return z; }
        void ports(JSONArray l) { try { for (Eingang e : ein) l.put(new JSONObject().put("id", e.id).put("name", name(MidiDeviceInfo.PortInfo.TYPE_OUTPUT, e.nr, info.getOutputPortCount())).put("art", "input")); for (int p = 0; p < info.getInputPortCount(); p++) l.put(new JSONObject().put("id", ausName(p)).put("name", name(MidiDeviceInfo.PortInfo.TYPE_INPUT, p, info.getInputPortCount())).put("art", "output")); } catch (JSONException e) { throw new IllegalStateException(e); } }
        private String name(int art, int nr, int zahl) {
            Bundle b = info.getProperties(); String n = b.getString(MidiDeviceInfo.PROPERTY_PRODUCT); if (n == null || n.trim().isEmpty()) n = b.getString(MidiDeviceInfo.PROPERTY_NAME); if (n == null || n.trim().isEmpty()) n = "Keyboard"; n = n.trim(); if (zahl < 2) return n;
            for (MidiDeviceInfo.PortInfo p : info.getPorts()) if (p.getType() == art && p.getPortNumber() == nr && p.getName() != null && !p.getName().trim().isEmpty()) return p.getName().contains(n) ? p.getName().trim() : n + " " + p.getName().trim(); return n + " " + (nr + 1);
        }
        void zu() { for (Eingang e : ein) { e.loslassen(); schliesse(e.port); } for (MidiInputPort p : aus.values()) schliesse(p); schliesse(geraet); }
    }

    /** Ein Anschluss, von dem Töne kommen. onSend läuft im Faden von Android und muss schnell fertig sein */
    private final class Eingang extends MidiReceiver {
        final String id; final int nr; final MidiOutputPort port; private final boolean[] tasten = new boolean[16 * 128]; private final MidiZerleger z = new MidiZerleger(this::ganz);
        Eingang(String id, int nr, MidiOutputPort port) { this.id = id; this.nr = nr; this.port = port; port.connect(this); }
        @Override public synchronized void onSend(byte[] b, int ab, int n, long zeit) { if (seite.sichtbar()) z.nimm(b, ab, n, zeit); }
        private void ganz(byte[] b, long zeit) { int s = b[0] & 0xF0; if ((s == 0x90 || s == 0x80) && b.length == 3) tasten[(b[0] & 15) << 7 | b[1]] = s == 0x90 && b[2] != 0; schick(id, b, zeit); }
        synchronized void loslassen() { for (int i = 0; i < tasten.length; i++) if (tasten[i]) { tasten[i] = false; schick(id, new byte[] { (byte) (0x80 | i >> 7), (byte) (i & 127), 0 }, 0); } }
    }

    // ---------- Zur Seite: was sich staut, geht in einem Zug ----------
    private final StringBuilder stau = new StringBuilder(); private boolean bestellt;
    private void schick(String port, byte[] b, long zeit) {
        double v = versatz, t = zeit <= 0 || Double.isNaN(v) ? 0 : Math.max(0, zeit / 1e6 + v); synchronized (stau) {
            stau.append("onnoEreignis('midi.daten',[\"").append(port).append("\",").append(String.format(Locale.ROOT, "%.3f", t)).append(",["); for (int i = 0; i < b.length; i++) { if (i > 0) stau.append(','); stau.append(b[i] & 0xFF); } stau.append("]]);");
            if (bestellt) return; bestellt = true; } h.post(this::leere);
    }
    private void leere() { String s; synchronized (stau) { s = stau.toString(); stau.setLength(0); bestellt = false; } if (s.isEmpty()) return; seite.rechne("if(window.onnoEreignis){" + s + "}", null); }
    /** Fragt mehrmals, wie spät es auf der Seite ist. Jede Antwort grenzt den Versatz ein: Gelesen wurde die Uhr nach der Frage und vor der Antwort. Auf 4 ms genau reicht */
    private void stelleUhr(int noch, double von, double bis) {
        long t0 = System.nanoTime(); int s = seiten; seite.rechne("performance.now()", w -> { long t1 = System.nanoTime(); if (s != seiten) return; double p, v, b; try { p = Double.parseDouble(w); } catch (RuntimeException e) { return; }
            v = Math.max(von, p - t1 / 1e6); b = Math.min(bis, p - t0 / 1e6); versatz = (v + b) / 2; if (noch > 1 && b - v > 4) h.postDelayed(() -> stelleUhr(noch - 1, v, b), 100); else if (BuildConfig.PROBE) Log.i("Onno", "Uhr auf " + (b - v) / 2 + " ms genau"); });
    }

    // ---------- Bluetooth ----------
    private boolean darf() { return Build.VERSION.SDK_INT < 31 || a.checkSelfPermission(Manifest.permission.BLUETOOTH_CONNECT) == PackageManager.PERMISSION_GRANTED; }
    private BluetoothAdapter funkgeraet() { BluetoothManager b = a.getSystemService(BluetoothManager.class); return b == null ? null : b.getAdapter(); }
    private CompanionDeviceManager begleiter() { return a.getPackageManager().hasSystemFeature(PackageManager.FEATURE_COMPANION_DEVICE_SETUP) ? a.getSystemService(CompanionDeviceManager.class) : null; }
    /** Schon einmal gewählte Keyboards wieder verbinden, ohne zu fragen */
    @SuppressWarnings("deprecation") @SuppressLint("MissingPermission")
    private void verbindeBekannte() {
        CompanionDeviceManager c = begleiter(); BluetoothAdapter b = funkgeraet(); if (m == null || c == null || b == null || !darf()) return;
        try { if (!b.isEnabled()) return; for (String x : c.getAssociations()) { String adr = x.toUpperCase(Locale.ROOT); if (!funk.containsKey(adr) && versucht.add(adr) && BluetoothAdapter.checkBluetoothAddress(adr)) verbinde(b.getRemoteDevice(adr), null); } } catch (RuntimeException e) { Log.w("Onno", "Bluetooth", e); }
    }
    /** Öffnet die Suche des Systems. Die Antwort ist true, wenn ein Keyboard verbunden ist */
    @SuppressWarnings("deprecation") @SuppressLint("MissingPermission")
    void suche(Rueck fertig) {
        CompanionDeviceManager c = begleiter(); BluetoothAdapter b = funkgeraet(); if (m == null || c == null || b == null) { sag(a.getString(R.string.kein_bluetooth)); fertig.da("false"); return; }
        if (suche != null) suche.da("false"); suche = fertig;
        try {
            if (!b.isEnabled()) { a.startActivityForResult(new Intent(BluetoothAdapter.ACTION_REQUEST_ENABLE), EINSCHALTEN); return; }
            AssociationRequest frage = new AssociationRequest.Builder().addDeviceFilter(new BluetoothLeDeviceFilter.Builder().setScanFilter(new ScanFilter.Builder().setServiceUuid(DIENST).build()).build()).build();
            c.associate(frage, new CompanionDeviceManager.Callback() {
                @Override public void onDeviceFound(IntentSender s) { try { a.startIntentSenderForResult(s, SUCHE, null, 0, 0, 0); } catch (IntentSender.SendIntentException e) { ende("false"); } }
                @Override public void onFailure(CharSequence w) { Log.w("Onno", "Suche: " + w); ende("false"); }
            }, h);
        } catch (RuntimeException e) { Log.w("Onno", "Suche", e); sag(a.getString(R.string.kein_bluetooth)); ende("false"); }
    }
    private void ende(String w) { Rueck r = suche; suche = null; if (r != null) r.da(w); }
    @SuppressWarnings("deprecation")
    void ergebnis(int was, int wie, Intent i) {
        if (was == EINSCHALTEN) { if (wie == Activity.RESULT_OK && suche != null) { Rueck r = suche; suche = null; suche(r); } else { sag(a.getString(R.string.bluetooth_aus)); ende("false"); } return; }
        if (wie != Activity.RESULT_OK || i == null) { ende("false"); return; } Object o = i.getParcelableExtra(CompanionDeviceManager.EXTRA_DEVICE);
        BluetoothDevice d = o instanceof ScanResult ? ((ScanResult) o).getDevice() : o instanceof BluetoothDevice ? (BluetoothDevice) o : null; if (d == null) ende("false"); else verbinde(d, this::ende);
    }
    private void verbinde(BluetoothDevice d, Rueck r) {
        try { m.openBluetoothDevice(d, g -> {
            if (g == null) { if (r != null) { sag(a.getString(R.string.bluetooth_nein)); r.da("false"); } return; }
            MidiDevice alt = funk.put(d.getAddress(), g); if (alt != null) schliesse(alt); dazu(g.getInfo()); // offen halten, sonst trennt Android die Verbindung
            if (r != null) { String n = g.getInfo().getProperties().getString(MidiDeviceInfo.PROPERTY_NAME); sag(a.getString(R.string.bluetooth_da, n == null ? "Keyboard" : n)); r.da("true"); }
        }, h); } catch (RuntimeException e) { Log.w("Onno", "Bluetooth", e); if (r != null) r.da("false"); }
    }
    private void sag(String t) { Toast.makeText(a, t, Toast.LENGTH_LONG).show(); }
}
