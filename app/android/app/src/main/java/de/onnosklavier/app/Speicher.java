package de.onnosklavier.app;

import android.app.Activity;
import android.content.ActivityNotFoundException;
import android.content.ContentValues;
import android.content.Intent;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.provider.MediaStore;
import android.util.Base64;
import android.util.Log;
import java.io.File;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import org.json.JSONException;
import org.json.JSONObject;

/** Sammelt eine Datei aus Teilen und fragt am Ende, wohin sie soll. Bis dahin liegt sie im Zwischenspeicher der App, darum geht auch nichts verloren, wenn Android die App unter dem Dialog beendet */
final class Speicher {
    interface Fertig { void da(int nr, boolean gut); }
    static final int WOHIN = 51;
    private final Activity a; private final Fertig fertig; private final File ordner;
    private String name, art; private int da, zuletzt, nr = -1; private File datei; // Zustand der wartenden Datei

    Speicher(Activity a, Fertig fertig, Bundle alt) {
        this.a = a; this.fertig = fertig; ordner = new File(a.getCacheDir(), "speichern");
        if (alt != null && alt.getString("datei") != null) { datei = new File(alt.getString("datei")); name = alt.getString("name"); art = alt.getString("art"); } else raeume(null);
    }
    synchronized void merke(Bundle b) { if (datei != null) { b.putString("datei", datei.getPath()); b.putString("name", name); b.putString("art", art); } }
    private void raeume(File ausser) { File[] l = ordner.listFiles(); if (l != null) for (File f : l) if (!f.equals(ausser) && !f.delete()) Log.w("Onno", "Bleibt liegen: " + f); }

    /** Ein Teil. Läuft im Faden der Brücke, die Teile kommen der Reihe nach */
    synchronized void teil(int nr, JSONObject o) throws JSONException, IOException {
        String n = sauber(o.getString("name")); int t = o.optInt("teil"), alle = Math.max(1, o.optInt("teile", 1));
        if (datei == null || da == 0 || t <= zuletzt || !n.equals(name)) { if (!ordner.isDirectory() && !ordner.mkdirs()) throw new IOException("Zwischenspeicher"); datei = File.createTempFile("teil", null, ordner); raeume(datei); name = n; art = o.optString("art", ""); if (!art.matches("[\\w.+-]+/[\\w.+-]+")) art = "application/octet-stream"; da = 0; }
        try (OutputStream aus = new FileOutputStream(datei, true)) { aus.write(Base64.decode(o.getString("daten"), Base64.DEFAULT)); }
        zuletzt = t; if (++da < alle) { if (t < alle - 1) return; da = 0; datei = null; throw new IOException("Ein Teil fehlt"); } da = 0; this.nr = nr; a.runOnUiThread(this::frage);
    }
    /** Nur ein Name, kein Weg */
    static String sauber(String n) { n = n.replaceAll("[\\\\/:*?\"<>|\\p{Cntrl}]+", " ").trim(); while (n.startsWith(".")) n = n.substring(1); if (n.length() > 120) { int p = n.lastIndexOf('.'); String e = p > n.length() - 12 ? n.substring(p) : ""; n = n.substring(0, 120 - e.length()) + e; } return n.isEmpty() ? "Onno" : n; }

    @SuppressWarnings("deprecation")
    private void frage() {
        try { a.startActivityForResult(new Intent(Intent.ACTION_CREATE_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE).setType(art).putExtra(Intent.EXTRA_TITLE, name), WOHIN); }
        catch (ActivityNotFoundException e) { // ohne Dateien-App: gleich in den Ordner Downloads
            Uri u = null; if (Build.VERSION.SDK_INT >= 29) { ContentValues w = new ContentValues(); w.put(MediaStore.MediaColumns.DISPLAY_NAME, name); w.put(MediaStore.MediaColumns.MIME_TYPE, art); u = a.getContentResolver().insert(MediaStore.Downloads.EXTERNAL_CONTENT_URI, w); } ergebnis(u);
        }
    }
    /** Die Seite fängt von vorn an und zählt ihre Fragen neu: Eine späte Antwort vom Dialog träfe die falsche */
    synchronized void vergiss() { nr = -1; da = 0; }
    /** ziel null = abgebrochen */
    void ergebnis(Uri ziel) {
        File f; int n; synchronized (this) { f = datei; n = nr; datei = null; nr = -1; } if (f == null) return; if (ziel == null) { if (!f.delete()) Log.w("Onno", "Bleibt liegen: " + f); fertig.da(n, false); return; }
        new Thread(() -> { boolean gut = false; try (InputStream ein = new FileInputStream(f); OutputStream aus = a.getContentResolver().openOutputStream(ziel, "wt")) { if (aus != null) { byte[] b = new byte[1 << 16]; for (int k; (k = ein.read(b)) > 0; ) aus.write(b, 0, k); gut = true; } } catch (IOException | RuntimeException e) { Log.w("Onno", "Speichern", e); }
            if (!f.delete()) Log.w("Onno", "Bleibt liegen: " + f); boolean g = gut; a.runOnUiThread(() -> fertig.da(n, g)); }, "Speichern").start();
    }
}
