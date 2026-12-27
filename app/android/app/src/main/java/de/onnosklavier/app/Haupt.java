package de.onnosklavier.app;

import android.Manifest;
import android.annotation.SuppressLint;
import android.app.Activity;
import android.app.AlertDialog;
import android.content.ActivityNotFoundException;
import android.content.ClipData;
import android.content.Intent;
import android.content.pm.ActivityInfo;
import android.content.pm.PackageInfo;
import android.content.pm.PackageManager;
import android.content.res.Configuration;
import android.graphics.Color;
import android.graphics.drawable.GradientDrawable;
import android.media.AudioAttributes;
import android.media.AudioFocusRequest;
import android.media.AudioManager;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.os.SystemClock;
import android.util.Log;
import android.view.Gravity;
import android.view.KeyEvent;
import android.view.View;
import android.view.ViewGroup;
import android.view.WindowInsets;
import android.view.WindowInsetsController;
import android.view.WindowManager;
import android.webkit.ConsoleMessage;
import android.webkit.JavascriptInterface;
import android.webkit.JsResult;
import android.webkit.MimeTypeMap;
import android.webkit.PermissionRequest;
import android.webkit.RenderProcessGoneDetail;
import android.webkit.ServiceWorkerClient;
import android.webkit.ServiceWorkerController;
import android.webkit.ValueCallback;
import android.webkit.WebChromeClient;
import android.webkit.WebResourceRequest;
import android.webkit.WebResourceResponse;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.Button;
import android.widget.FrameLayout;
import android.widget.LinearLayout;
import android.widget.ProgressBar;
import android.widget.TextView;
import android.window.OnBackInvokedDispatcher;
import java.util.ArrayList;
import java.util.LinkedHashSet;
import java.util.List;
import java.util.Set;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import org.json.JSONObject;

/** Die ganze App: ein Fenster mit der mitgelieferten Webfassung und die Brücke dazu, siehe app/BRUECKE.md */
public final class Haupt extends Activity {
    private static final int MINDESTENS = 108; // Fassung von WebView: 100dvh und interactive-widget gibt es ab 108, das Programm selbst bräuchte 95
    private static final int DATEIEN = 61, MIKRO = 71, FUNK = 72;
    private final Handler h = new Handler(Looper.getMainLooper()); private FrameLayout rahmen; private WebView web; private Auslieferung lager; private Midi midi; private Speicher speicher;
    private volatile boolean eigeneSeite, sichtbar; private boolean fertig, still = true, tonDa, imBrowser; private int anmeldung = -1, suche = -1; private long abgestuerzt; private String rueckkehr;
    private int tastatur; private ProgressBar balken; private FrameLayout vorhang; private ValueCallback<Uri[]> dateien; private PermissionRequest mikro; private AudioManager ton; private AudioFocusRequest fokus;

    @Override protected void onCreate(Bundle alt) {
        super.onCreate(alt); zeit("Fenster"); rahmen = new FrameLayout(this); setContentView(rahmen); rahmen.setOnApplyWindowInsetsListener(this::raender); vollbild(); ausrichtung(getResources().getConfiguration());
        setVolumeControlStream(AudioManager.STREAM_MUSIC); ton = getSystemService(AudioManager.class);
        fokus = new AudioFocusRequest.Builder(AudioManager.AUDIOFOCUS_GAIN).setAudioAttributes(new AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_MEDIA).setContentType(AudioAttributes.CONTENT_TYPE_MUSIC).build())
            .setOnAudioFocusChangeListener(w -> { if (w == AudioManager.AUDIOFOCUS_GAIN) { tonDa = true; pruefeRuhe(); } else if (w == AudioManager.AUDIOFOCUS_LOSS || w == AudioManager.AUDIOFOCUS_LOSS_TRANSIENT) { tonDa = false; pruefeRuhe(); } }, h).build();
        speicher = new Speicher(this, (nr, gut) -> antworte(nr, true, "{\"gut\":" + gut + "}"), alt); lager = new Auslieferung(getAssets());
        midi = new Midi(this, new Midi.Seite() {
            @Override public void ereignis(String was, String wert) { Haupt.this.ereignis(was, wert); }
            @Override public void rechne(String js, Midi.Rueck r) { if (web != null && eigeneSeite) web.evaluateJavascript(js, r == null ? null : r::da); }
            @Override public boolean sichtbar() { return sichtbar; } });
        if (Build.VERSION.SDK_INT >= 33) getOnBackInvokedDispatcher().registerOnBackInvokedCallback(OnBackInvokedDispatcher.PRIORITY_DEFAULT, this::zurueck);
        int f = webviewFassung(); if (f < MINDESTENS) { hinweis(getString(R.string.alt), getString(R.string.alt_tu), this::holeWebView); return; }
        if (alt == null && istRueckkehr(getIntent())) rueckkehr = String.valueOf(getIntent().getData()); baue(); zeit("WebView da"); // aus der Anmelde-Mail, oder Android hatte die App hinter dem Browser beendet
    }

    // ---------- Webseite ----------
    /** Nur in der Probefassung: wie lange die App schon läuft */
    private static void zeit(String was) { if (BuildConfig.PROBE) Log.i("Onno", "Zeit " + was + " " + (SystemClock.elapsedRealtime() - android.os.Process.getStartElapsedRealtime())); }
    private int webviewFassung() {
        try { if (WebView.getCurrentWebViewPackage() == null) return 0; Matcher m = Pattern.compile("Chrome/(\\d+)").matcher(WebSettings.getDefaultUserAgent(this)); return m.find() ? Integer.parseInt(m.group(1)) : 0; } catch (RuntimeException e) { Log.w("Onno", "WebView", e); return 0; }
    }
    private void holeWebView() {
        PackageInfo p = WebView.getCurrentWebViewPackage(); String n = p == null ? "com.google.android.webview" : p.packageName;
        if (!starte(new Intent(Intent.ACTION_VIEW, Uri.parse("market://details?id=" + n)))) starte(new Intent(Intent.ACTION_VIEW, Uri.parse("https://play.google.com/store/apps/details?id=" + n)));
    }

    @SuppressLint("SetJavaScriptEnabled")
    private void baue() {
        rahmen.removeAllViews(); fertig = false; midi.neueSeite();
        if (BuildConfig.PROBE) WebView.setWebContentsDebuggingEnabled(true);
        try { web = new WebView(this); } catch (RuntimeException e) { Log.w("Onno", "WebView", e); hinweis(getString(R.string.alt), getString(R.string.alt_tu), this::holeWebView); return; }
        WebSettings s = web.getSettings(); s.setJavaScriptEnabled(true); s.setDomStorageEnabled(true); s.setMediaPlaybackRequiresUserGesture(false); s.setUseWideViewPort(true); s.setSupportZoom(false); s.setTextZoom(100); // das Programm misst seine Schrift selbst
        s.setAllowFileAccess(false); s.setAllowContentAccess(false); s.setGeolocationEnabled(false); s.setMixedContentMode(WebSettings.MIXED_CONTENT_NEVER_ALLOW);
        ServiceWorkerController.getInstance().setServiceWorkerClient(new ServiceWorkerClient() { @Override public WebResourceResponse shouldInterceptRequest(WebResourceRequest r) { return Auslieferung.nichts(404, "Not Found"); } });
        web.setBackgroundColor(getColor(R.color.nacht)); web.setOverScrollMode(View.OVER_SCROLL_NEVER); web.setVerticalScrollBarEnabled(false); web.setHorizontalScrollBarEnabled(false); web.setFocusableInTouchMode(true);
        web.setWebViewClient(new Seite()); web.setWebChromeClient(new Drumherum()); web.addJavascriptInterface(new Bruecke(), "OnnoNativ");
        rahmen.addView(web, new FrameLayout.LayoutParams(-1, -1)); legeVorhang(); web.requestFocus(); eigeneSeite = true; web.loadUrl(Auslieferung.HERKUNFT + "/spielen/index.html");
    }
    /** Das Startbild noch einmal über der Seite, mit einem Balken unter der Kachel. Die Seite malt darunter schon: Wäre sie stattdessen durchsichtig, malte sie gar nicht, und nach dem Startbild bliebe es sekundenlang dunkel */
    private void legeVorhang() {
        float d = getResources().getDisplayMetrics().density; vorhang = new FrameLayout(this); vorhang.setBackgroundResource(R.drawable.start); vorhang.setClickable(true); vorhang.setFocusable(false); rahmen.addView(vorhang, new FrameLayout.LayoutParams(-1, -1));
        balken = new ProgressBar(this, null, android.R.attr.progressBarStyleHorizontal); balken.setMax(100); balken.setProgressTintList(getColorStateList(R.color.abendrot)); balken.setProgressBackgroundTintList(getColorStateList(R.color.hell).withAlpha(48)); balken.setContentDescription(getString(R.string.laedt));
        FrameLayout.LayoutParams p = new FrameLayout.LayoutParams((int) (160 * d), ViewGroup.LayoutParams.WRAP_CONTENT, Gravity.CENTER); p.topMargin = (int) (96 * d); vorhang.addView(balken, p); balken.setProgress(8);
    }
    /** Wartet, bis die Seite wirklich etwas gemalt hat (ihr eigenes Ladebild mit Fortschritt). Nach zwanzig Sekunden geht der Vorhang auf jeden Fall weg */
    private void wartAufBild(WebView w, long bis) {
        if (w != web || vorhang == null) return; if (SystemClock.elapsedRealtime() > bis) { zeige(w); return; }
        w.evaluateJavascript("performance.getEntriesByName('first-contentful-paint').length", a -> { if (w != web || vorhang == null) return; if ("1".equals(a)) w.postVisualStateCallback(1, new WebView.VisualStateCallback() { @Override public void onComplete(long n) { zeige(w); } }); else h.postDelayed(() -> wartAufBild(w, bis), 100); });
    }
    private void zeige(WebView w) {
        if (w != web || vorhang == null) return; View v = vorhang; vorhang = null; balken = null; zeit("Startbild geht"); getWindow().setBackgroundDrawableResource(R.color.nacht);
        v.animate().alpha(0).setDuration(200).withEndAction(() -> rahmen.removeView(v));
    }

    private final class Seite extends WebViewClient {
        @Override public WebResourceResponse shouldInterceptRequest(WebView w, WebResourceRequest r) { return lager.antworte(r); }
        @Override public boolean shouldOverrideUrlLoading(WebView w, WebResourceRequest r) { if (Auslieferung.eigen(r.getUrl())) return false; if (r.isForMainFrame() && r.hasGesture()) oeffne(r.getUrl().toString()); return true; }
        @Override public void onPageStarted(WebView w, String u, android.graphics.Bitmap b) { eigeneSeite = Auslieferung.eigen(u); fertig = false; midi.neueSeite(); zeit("Seite beginnt"); }
        @Override public void onPageCommitVisible(WebView w, String u) { zeit("Seite da"); wartAufBild(w, SystemClock.elapsedRealtime() + 20_000); h.postDelayed(() -> zeige(w), 20_000); }
        @Override public boolean onRenderProcessGone(WebView w, RenderProcessGoneDetail d) {
            Log.e("Onno", "Seite beendet, abgestürzt: " + d.didCrash()); if (w != web) { w.destroy(); return true; }
            rahmen.removeView(w); w.destroy(); web = null; fertig = eigeneSeite = false; anmeldung = suche = -1; speicher.vergiss(); if (dateien != null) { dateien = null; } mikro = null; getWindow().clearFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
            long t = SystemClock.elapsedRealtime(); boolean oft = abgestuerzt != 0 && t - abgestuerzt < 60_000; abgestuerzt = t; getWindow().setBackgroundDrawableResource(R.drawable.start);
            if (oft) hinweis(getString(R.string.kaputt), getString(R.string.nochmal), Haupt.this::baue); else if (sichtbar) baue(); return true; // im Hintergrund erst beim Zurückkommen, siehe onStart
        }
    }

    private final class Drumherum extends WebChromeClient {
        @Override public void onPermissionRequest(PermissionRequest r) { h.post(() -> {
            boolean ton = false; for (String x : r.getResources()) ton |= x.equals(PermissionRequest.RESOURCE_AUDIO_CAPTURE); if (!ton || !eigeneSeite || !Auslieferung.eigen(r.getOrigin())) { r.deny(); return; }
            if (darf(Manifest.permission.RECORD_AUDIO)) { r.grant(new String[] { PermissionRequest.RESOURCE_AUDIO_CAPTURE }); return; } if (mikro != null) mikro.deny(); mikro = r; requestPermissions(new String[] { Manifest.permission.RECORD_AUDIO }, MIKRO); }); }
        @Override public void onProgressChanged(WebView w, int p) { if (balken != null && w == web) balken.setProgress(Math.max(8, p), true); }
        @Override public void onPermissionRequestCanceled(PermissionRequest r) { if (mikro == r) mikro = null; }
        @Override public boolean onShowFileChooser(WebView w, ValueCallback<Uri[]> r, FileChooserParams p) { return waehle(r, p); }
        @Override public boolean onJsAlert(WebView w, String u, String t, JsResult r) { new AlertDialog.Builder(Haupt.this).setMessage(t).setPositiveButton(android.R.string.ok, null).setOnDismissListener(d -> { r.confirm(); vollbild(); }).show(); return true; }
        @Override public boolean onJsConfirm(WebView w, String u, String t, JsResult r) { boolean[] ja = { false }; new AlertDialog.Builder(Haupt.this).setMessage(t).setPositiveButton(android.R.string.ok, (d, i) -> ja[0] = true).setNegativeButton(android.R.string.cancel, null).setOnDismissListener(d -> { if (ja[0]) r.confirm(); else r.cancel(); vollbild(); }).show(); return true; }
        @Override public boolean onJsBeforeUnload(WebView w, String u, String t, JsResult r) { r.confirm(); return true; }
        @Override public boolean onConsoleMessage(ConsoleMessage m) { if (BuildConfig.PROBE) Log.i("OnnoSeite", m.messageLevel() + " " + m.message() + " " + m.sourceId() + ":" + m.lineNumber()); return true; }
    }
    private boolean darf(String was) { return checkSelfPermission(was) == PackageManager.PERMISSION_GRANTED; }

    // ---------- Brücke ----------
    private final class Bruecke {
        /** Läuft in einem eigenen Faden, die Aufrufe kommen der Reihe nach. Fremde Seiten lädt das Fenster nie, geprüft wird trotzdem */
        @JavascriptInterface public void postMessage(String text) {
            if (!eigeneSeite || text == null) return; int nr = -1;
            try { JSONObject o = new JSONObject(text); nr = o.optInt("nr", -1); String was = o.getString("was"); if (was.equals("speichern")) { speicher.teil(nr, o); return; } int n = nr; if (was.equals("info")) zeit("Frage info"); Runnable tu = () -> { try { tu(n, was, o); } catch (Exception e) { Log.w("Onno", was, e); antworte(n, false, JSONObject.quote(String.valueOf(e.getMessage()))); } }; if (was.equals("info")) h.postAtFrontOfQueue(tu); else h.post(tu); } // auf info wartet die Seite beim Start
            catch (Exception e) { Log.w("Onno", "Brücke", e); int n = nr; h.post(() -> antworte(n, false, JSONObject.quote(String.valueOf(e.getMessage())))); }
        }
    }
    private void tu(int nr, String was, JSONObject o) throws Exception {
        switch (was) {
            case "info": zeit("Antwort info"); antworte(nr, true, new JSONObject().put("system", "android").put("fassung", BuildConfig.VERSION_NAME).put("geraet", Build.MANUFACTURER + " " + Build.MODEL).put("midi", midi.geht()).toString()); break;
            case "teilen": { String t = o.optString("titel"); Intent i = new Intent(Intent.ACTION_SEND).setType("text/plain").putExtra(Intent.EXTRA_SUBJECT, t).putExtra(Intent.EXTRA_TEXT, (o.optString("text") + "\n" + o.getString("adresse")).trim()); antworte(nr, true, gut(starte(Intent.createChooser(i, t.isEmpty() ? null : t)))); break; }
            case "oeffne": antworte(nr, true, gut(oeffne(o.getString("adresse")))); break;
            case "anmelden": anmelden(nr, o.getString("adresse")); break;
            case "wach": if (o.optBoolean("an")) getWindow().addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON); else getWindow().clearFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON); antworte(nr, true, gut(true)); break;
            case "midi.auf": midi.auf(); antworte(nr, true, gut(midi.geht())); break;
            case "midi.sende": { String f = midi.sende(o.getString("port"), o.getJSONArray("daten")); antworte(nr, f == null, f == null ? gut(true) : JSONObject.quote(f)); break; }
            case "bluetooth": if (Build.VERSION.SDK_INT >= 31 && !darf(Manifest.permission.BLUETOOTH_CONNECT)) { suche = nr; requestPermissions(new String[] { Manifest.permission.BLUETOOTH_CONNECT }, FUNK); } else midi.suche(w -> antworte(nr, true, "{\"gut\":" + w + "}")); break;
            case "fertig": fertig = true; zeit("fertig"); if (web != null) zeige(web); ruheSagen(); antworte(nr, true, gut(true)); sagRueckkehr(); break;
            case "beenden": antworte(nr, true, gut(true)); moveTaskToBack(true); break;
            default: antworte(nr, false, JSONObject.quote("unbekannt: " + was));
        }
    }
    private static String gut(boolean g) { return "{\"gut\":" + g + "}"; }
    private void antworte(int nr, boolean gut, String wert) { if (nr >= 0) js("window.onnoAntwort&&onnoAntwort(" + nr + "," + gut + "," + sicher(wert) + ")", null); }
    private void ereignis(String was, String wert) { if (BuildConfig.PROBE && !was.startsWith("midi")) Log.i("Onno", "Ereignis " + was); js("window.onnoEreignis&&onnoEreignis('" + was + "'," + sicher(wert) + ")", null); }
    private static String sicher(String j) { return j.replace("\u2028", "\\u2028").replace("\u2029", "\\u2029"); }
    private void js(String t, ValueCallback<String> r) { if (web != null && eigeneSeite) web.evaluateJavascript(t, r); }
    private boolean starte(Intent i) { try { startActivity(i); return true; } catch (ActivityNotFoundException | SecurityException e) { Log.w("Onno", "Niemand dafür da: " + i.getAction()); return false; } }

    /** Nur Web- und Mailadressen, und immer außerhalb der App */
    private boolean oeffne(String adresse) {
        Uri u = Uri.parse(adresse); String s = String.valueOf(u.getScheme()); if (s.equals("mailto")) return starte(new Intent(Intent.ACTION_SENDTO, u)); if (!s.equals("https") || u.getHost() == null || Auslieferung.eigen(u)) return false;
        return starte(new Intent(Intent.ACTION_VIEW, u).addCategory(Intent.CATEGORY_BROWSABLE));
    }

    // ---------- Anmelden im Browser des Systems ----------
    private void anmelden(int nr, String adresse) {
        Uri u = Uri.parse(adresse); if (!"https".equals(u.getScheme()) || u.getHost() == null) { antworte(nr, false, "\"adresse\""); return; } if (anmeldung >= 0) antworte(anmeldung, true, "null"); anmeldung = nr; imBrowser = false;
        Intent i = new Intent(Intent.ACTION_VIEW, u).addCategory(Intent.CATEGORY_BROWSABLE); Bundle b = new Bundle(); b.putBinder("android.support.customtabs.extra.SESSION", null); i.putExtras(b); // damit wird der Browser zum Custom Tab, ganz ohne Bibliothek
        i.putExtra("android.support.customtabs.extra.TOOLBAR_COLOR", getColor(R.color.nacht)).putExtra("androidx.browser.customtabs.extra.COLOR_SCHEME", 2).putExtra("android.support.customtabs.extra.TITLE_VISIBILITY", 1).putExtra("androidx.browser.customtabs.extra.SHARE_STATE", 2);
        if (!starte(i)) { anmeldung = -1; antworte(nr, true, "null"); }
    }
    /** onnosklavier://konto/zurueck?… */
    private static boolean istRueckkehr(Intent i) { Uri u = i == null || !Intent.ACTION_VIEW.equals(i.getAction()) || (i.getFlags() & Intent.FLAG_ACTIVITY_LAUNCHED_FROM_HISTORY) != 0 ? null : i.getData(); return u != null && BuildConfig.SCHEMA.equals(u.getScheme()) && "konto".equals(u.getHost()) && "/zurueck".equals(u.getPath()); }
    private void sagRueckkehr() { if (rueckkehr != null && fertig) { ereignis("rueckkehr", JSONObject.quote(rueckkehr)); rueckkehr = null; } }
    @Override protected void onNewIntent(Intent i) {
        super.onNewIntent(i); if (BuildConfig.PROBE && i.hasExtra("ruettel") && web != null) { WebView w = web; for (int k = 0; k < i.getIntExtra("ruettel", 0); k++) { h.postDelayed(() -> breite(w, w.getWidth() - 1), 500L * k); h.postDelayed(() -> breite(w, ViewGroup.LayoutParams.MATCH_PARENT), 500L * k + 100); } return; } setIntent(i); if (!istRueckkehr(i)) return;
        if (anmeldung >= 0) { int n = anmeldung; anmeldung = -1; antworte(n, true, JSONObject.quote(String.valueOf(i.getData()))); }
        else { rueckkehr = String.valueOf(i.getData()); sagRueckkehr(); } // niemand wartet darauf. Die Seite nimmt sie nur mit dem Zustand an, den sie selbst vergeben hat
    }

    // ---------- Dateien ----------
    @SuppressWarnings("deprecation")
    private boolean waehle(ValueCallback<Uri[]> r, WebChromeClient.FileChooserParams p) {
        if (dateien != null) dateien.onReceiveValue(null); dateien = r; Set<String> arten = new LinkedHashSet<>(); boolean alles = false;
        for (String x : p.getAcceptTypes()) for (String t : x.split(",")) { t = t.trim().toLowerCase(java.util.Locale.ROOT); if (t.isEmpty()) continue; String m = t.startsWith(".") ? MimeTypeMap.getSingleton().getMimeTypeFromExtension(t.substring(1)) : t; if (m == null || !m.contains("/")) alles = true; else arten.add(m); } // eigene Endungen (.onno) kennt Android nicht, dann alles zeigen
        Intent i = new Intent(Intent.ACTION_OPEN_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE).setType(!alles && arten.size() == 1 ? arten.iterator().next() : "*/*").putExtra(Intent.EXTRA_ALLOW_MULTIPLE, p.getMode() == WebChromeClient.FileChooserParams.MODE_OPEN_MULTIPLE); if (!alles && arten.size() > 1) i.putExtra(Intent.EXTRA_MIME_TYPES, arten.toArray(new String[0]));
        try { startActivityForResult(i, DATEIEN); return true; } catch (ActivityNotFoundException e) { dateien = null; return false; }
    }
    @Override protected void onActivityResult(int was, int wie, Intent i) {
        super.onActivityResult(was, wie, i); if (was == Midi.SUCHE || was == Midi.EINSCHALTEN) { midi.ergebnis(was, wie, i); return; } if (was == Speicher.WOHIN) { speicher.ergebnis(wie == RESULT_OK && i != null ? i.getData() : null); return; } if (was != DATEIEN || dateien == null) return;
        List<Uri> l = new ArrayList<>(); if (wie == RESULT_OK && i != null) { ClipData c = i.getClipData(); if (c != null) for (int k = 0; k < c.getItemCount(); k++) l.add(c.getItemAt(k).getUri()); else if (i.getData() != null) l.add(i.getData()); }
        l.removeIf(u -> u == null || !"content".equals(u.getScheme())); dateien.onReceiveValue(l.isEmpty() ? null : l.toArray(new Uri[0])); dateien = null;
    }
    @Override public void onRequestPermissionsResult(int was, String[] namen, int[] wie) {
        super.onRequestPermissionsResult(was, namen, wie); boolean ja = wie.length > 0 && wie[0] == PackageManager.PERMISSION_GRANTED;
        if (was == MIKRO && mikro != null) { if (ja) mikro.grant(new String[] { PermissionRequest.RESOURCE_AUDIO_CAPTURE }); else mikro.deny(); mikro = null; }
        if (was == FUNK && suche >= 0) { int n = suche; suche = -1; if (ja) midi.suche(w -> antworte(n, true, "{\"gut\":" + w + "}")); else antworte(n, true, gut(false)); }
    }
    @Override protected void onSaveInstanceState(Bundle b) { super.onSaveInstanceState(b); speicher.merke(b); }

    // ---------- Weg und wieder da ----------
    /** Zurück: Die Seite schließt, was offen ist, oder antwortet mit „beenden“. Rührt sie sich nicht, geht die App von allein in den Hintergrund */
    private void zurueck() {
        if (web == null || !fertig) { moveTaskToBack(true); return; } Runnable weg = () -> moveTaskToBack(true); h.postDelayed(weg, 3000); js("window.onnoEreignis&&onnoEreignis('zurueck',null)", w -> h.removeCallbacks(weg));
    }
    @SuppressLint("GestureBackNavigation") @SuppressWarnings("deprecation") @Override public void onBackPressed() { zurueck(); } // bis Android 12

    private void pruefeRuhe() { boolean s = !sichtbar || !tonDa; if (s == still) return; still = s; if (s) midi.ruhe(); ruheSagen(); }
    private void ruheSagen() { if (fertig) ereignis(still ? "ruhe" : "weiter", "null"); }
    private void holeTon() { tonDa = ton.requestAudioFocus(fokus) == AudioManager.AUDIOFOCUS_REQUEST_GRANTED; }
    private final Runnable schlaf = () -> { if (web != null) { web.onPause(); web.pauseTimers(); } };
    @Override protected void onStart() {
        super.onStart(); sichtbar = true; h.removeCallbacks(schlaf); if (web == null && webviewFassung() >= MINDESTENS) baue(); if (web != null) { web.onResume(); web.resumeTimers(); } holeTon(); pruefeRuhe(); midi.weiter(); pruefeBreite(3, 0, 0);
    }
    @Override protected void onResume() {
        super.onResume(); vollbild(); if (anmeldung >= 0) { if (imBrowser) { int n = anmeldung; anmeldung = -1; antworte(n, true, "null"); } } // wieder da, ohne dass eine Antwort kam: abgebrochen
    }
    @Override protected void onPause() { super.onPause(); if (anmeldung >= 0) imBrowser = true; }
    @Override protected void onStop() {
        super.onStop(); sichtbar = false; pruefeRuhe(); ton.abandonAudioFocusRequest(fokus); tonDa = false; h.postDelayed(schlaf, 10_000); // so lange darf die Seite noch sichern
    }
    /** Hat eine andere App den Ton übernommen, holt ihn die nächste Berührung oder Taste zurück */
    @Override public void onUserInteraction() { super.onUserInteraction(); if (sichtbar && !tonDa) { holeTon(); pruefeRuhe(); } }
    @Override protected void onDestroy() { h.removeCallbacksAndMessages(null); midi.zu(); if (web != null) { WebView w = web; web = null; rahmen.removeView(w); w.destroy(); } super.onDestroy(); }
    @Override public boolean onKeyUp(int k, KeyEvent e) { return k == KeyEvent.KEYCODE_MENU || super.onKeyUp(k, e); }

    // ---------- Fenster ----------
    /** Telefone quer, alles Größere, wie man es hält */
    @SuppressLint("SourceLockedOrientationActivity") private void ausrichtung(Configuration c) { int o = c.smallestScreenWidthDp < 600 ? ActivityInfo.SCREEN_ORIENTATION_SENSOR_LANDSCAPE : ActivityInfo.SCREEN_ORIENTATION_FULL_USER; if (getRequestedOrientation() != o) setRequestedOrientation(o); }
    @Override public void onConfigurationChanged(Configuration c) { super.onConfigurationChanged(c); ausrichtung(c); vollbild(); pruefeBreite(6, 0, 0); }
    /** Ändert sich nur die Pixeldichte (Anzeigegröße in den Einstellungen, Falttelefone), behält WebView die alte Seitenbreite und schneidet rechts und unten ab. Ein Pixel weniger und wieder zurück, dann rechnet es neu. Nur, wenn es zweimal gleich falsch ist: Mitten im Drehen passt es auch kurz nicht, und jeder Eingriff leert die Leinwand */
    private void pruefeBreite(int noch, float zuletzt, int fenster) {
        h.postDelayed(() -> { WebView w = web; if (w == null || !sichtbar || !eigeneSeite) return; w.evaluateJavascript("innerWidth*devicePixelRatio", a -> { float b; try { b = Float.parseFloat(a); } catch (RuntimeException e) { return; }
            int f = w.getWidth(); boolean falsch = w == web && f > 0 && Math.abs(b - f) > .02f * f; if (falsch && BuildConfig.PROBE) Log.i("Onno", "Breite gesehen " + b + " bei " + f); if (falsch && Math.abs(b - zuletzt) < 1 && f == fenster) { if (BuildConfig.PROBE) Log.i("Onno", "Breite berichtigt " + b + " statt " + w.getWidth()); breite(w, w.getWidth() - 1); h.postDelayed(() -> breite(w, ViewGroup.LayoutParams.MATCH_PARENT), 100); falsch = false; }
            if (noch > 1) pruefeBreite(noch - 1, falsch ? b : 0, f); }); }, 500);
    }
    private static void breite(WebView w, int b) { ViewGroup.LayoutParams p = w.getLayoutParams(); if (p == null) return; p.width = b; w.setLayoutParams(p); }
    @Override public void onWindowFocusChanged(boolean da) { super.onWindowFocusChanged(da); if (da) vollbild(); }
    /** Randlos ohne Leisten. Um Kerben und Kameralöcher macht die Seite selbst einen Bogen (safe-area-inset in spielen.css) */
    @SuppressWarnings("deprecation")
    private void vollbild() {
        if (Build.VERSION.SDK_INT >= 28) { WindowManager.LayoutParams p = getWindow().getAttributes(); int c = Build.VERSION.SDK_INT >= 30 ? WindowManager.LayoutParams.LAYOUT_IN_DISPLAY_CUTOUT_MODE_ALWAYS : WindowManager.LayoutParams.LAYOUT_IN_DISPLAY_CUTOUT_MODE_SHORT_EDGES; if (p.layoutInDisplayCutoutMode != c) { p.layoutInDisplayCutoutMode = c; getWindow().setAttributes(p); } }
        if (Build.VERSION.SDK_INT >= 30) { getWindow().setDecorFitsSystemWindows(false); WindowInsetsController k = getWindow().getInsetsController(); if (k != null) { k.setSystemBarsBehavior(WindowInsetsController.BEHAVIOR_SHOW_TRANSIENT_BARS_BY_SWIPE); k.hide(WindowInsets.Type.systemBars()); } }
        else getWindow().getDecorView().setSystemUiVisibility(View.SYSTEM_UI_FLAG_LAYOUT_STABLE | View.SYSTEM_UI_FLAG_LAYOUT_FULLSCREEN | View.SYSTEM_UI_FLAG_LAYOUT_HIDE_NAVIGATION | View.SYSTEM_UI_FLAG_FULLSCREEN | View.SYSTEM_UI_FLAG_HIDE_NAVIGATION | View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY);
    }
    // Bildschirmtastatur: Sie liegt über der Seite (interactive-widget=overlays-content), das Bild wird also nicht kleiner. Quer auf dem Telefon verdeckt sie gut die Hälfte, darum rückt die Seite hoch, bis das Feld zu sehen ist
    private static final String FELD = "(()=>{const e=document.activeElement;if(!e||!/^(INPUT|TEXTAREA)$/.test(e.tagName))return '';const r=e.getBoundingClientRect(),d=devicePixelRatio;return r.top*d+' '+r.bottom*d})()";
    @SuppressWarnings("deprecation")
    private WindowInsets raender(View v, WindowInsets i) {
        int t; if (Build.VERSION.SDK_INT >= 30) { t = i.getInsets(WindowInsets.Type.ime()).bottom; i = new WindowInsets.Builder(i).setInsets(WindowInsets.Type.ime(), android.graphics.Insets.NONE).build(); } else { t = i.getSystemWindowInsetBottom(); if (t < 120 * getResources().getDisplayMetrics().density) t = 0; } // die Seite selbst soll nicht auch noch rücken
        if (t != tastatur) { tastatur = t; h.removeCallbacks(rutsch); rutsch.run(); } return v.onApplyWindowInsets(i);
    }
    private final Runnable rutsch = new Runnable() { @Override public void run() {
        WebView w = web; if (w == null) return; if (tastatur == 0) { rutsche(w, 0); return; } h.postDelayed(this, 400); // das Feld kann wechseln, solange die Tastatur offen ist
        w.evaluateJavascript(FELD, a -> { if (w != web || tastatur == 0) return; String[] z = a == null ? new String[0] : a.replace("\"", "").split(" "); if (z.length != 2) return; float d = getResources().getDisplayMetrics().density;
            try { float oben = Float.parseFloat(z[0]), unten = Float.parseFloat(z[1]); rutsche(w, -Math.max(0, Math.min(unten + 16 * d - (w.getHeight() - tastatur), oben - 8 * d))); } catch (NumberFormatException e) { Log.w("Onno", "Feld " + a); } });
    } };
    private void rutsche(WebView w, float y) { if (Math.abs(w.getTranslationY() - y) < 2) return; if (BuildConfig.PROBE) Log.i("Onno", "Tastatur " + tastatur + ", Seite rückt " + Math.round(y)); w.animate().translationY(y).setDuration(150); }
    /** Eine Meldung statt der Seite */
    private void hinweis(String text, String knopf, Runnable tu) {
        rahmen.removeAllViews(); getWindow().setBackgroundDrawableResource(R.color.nacht); float d = getResources().getDisplayMetrics().density; LinearLayout l = new LinearLayout(this); l.setOrientation(LinearLayout.VERTICAL); l.setGravity(Gravity.CENTER); l.setPadding((int) (32 * d), (int) (24 * d), (int) (32 * d), (int) (24 * d));
        TextView t = new TextView(this); t.setText(text); t.setTextSize(20); t.setTextColor(getColor(R.color.hell)); t.setGravity(Gravity.CENTER); t.setMaxWidth((int) (480 * d)); l.addView(t, new LinearLayout.LayoutParams(-2, -2));
        Button b = new Button(this); b.setText(knopf); b.setAllCaps(false); b.setTextSize(18); b.setTextColor(getColor(R.color.tinte)); GradientDrawable g = new GradientDrawable(); g.setColor(getColor(R.color.abendrot)); g.setCornerRadius(99 * d); b.setBackground(g); b.setStateListAnimator(null); b.setMinHeight((int) (52 * d)); b.setPadding((int) (28 * d), 0, (int) (28 * d), 0); b.setOnClickListener(v -> tu.run()); LinearLayout.LayoutParams p = new LinearLayout.LayoutParams(-2, ViewGroup.LayoutParams.WRAP_CONTENT); p.topMargin = (int) (24 * d); l.addView(b, p); rahmen.addView(l, new FrameLayout.LayoutParams(-1, -1));
    }
}
