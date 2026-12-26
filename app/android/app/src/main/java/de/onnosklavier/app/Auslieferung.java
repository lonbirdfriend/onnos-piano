package de.onnosklavier.app;

import android.content.res.AssetManager;
import android.net.Uri;
import android.webkit.WebResourceRequest;
import android.webkit.WebResourceResponse;
import java.io.ByteArrayInputStream;
import java.io.IOException;
import java.io.InputStream;
import java.util.HashMap;
import java.util.Locale;
import java.util.Map;

/** Beantwortet https://appassets.androidplatform.net aus den Dateien der App. Läuft in Fäden von WebView, nichts hier hält einen Zustand */
final class Auslieferung {
    static final String RECHNER = "appassets.androidplatform.net", HERKUNFT = "https://" + RECHNER;
    private final AssetManager dateien;
    private final String seite = Uri.parse(BuildConfig.SEITE).getHost();

    Auslieferung(AssetManager dateien) { this.dateien = dateien; }

    static boolean eigen(Uri u) { return u != null && "https".equals(u.getScheme()) && RECHNER.equals(u.getAuthority()); }
    static boolean eigen(String u) { return u != null && eigen(Uri.parse(u)); }

    /** null = ins Netz. Dorthin dürfen nur Konto und eigene Seite, und nie ein Dokument */
    WebResourceResponse antworte(WebResourceRequest frage) {
        Uri u = frage.getUrl(); String art = String.valueOf(u.getScheme());
        if (!eigen(u)) {
            if (art.equals("blob") || art.equals("data") || art.equals("about")) return null;
            String r = String.valueOf(u.getHost()); return art.equals("https") && !frage.isForMainFrame() && (r.equals(seite) || r.endsWith(".supabase.co")) ? null : nichts(403, "Forbidden");
        }
        if (!frage.getMethod().equals("GET") && !frage.getMethod().equals("HEAD")) return nichts(405, "Method Not Allowed");
        String weg = weg(u.getPath()); if (weg == null) return nichts(404, "Not Found");
        InputStream ein; long n;
        try { ein = dateien.open(weg.endsWith(".gz") ? weg + "_" : weg, AssetManager.ACCESS_STREAMING); n = ein.available(); } catch (IOException e) { return nichts(404, "Not Found"); } // available nennt bei Dateien aus der APK die ganze Länge, auch bei gepackten
        String mime = mime(weg), zeichen = mime.startsWith("text/") || mime.endsWith("json") || mime.endsWith("xml") ? "utf-8" : null; Map<String, String> kopf = kopf();
        kopf.put("Accept-Ranges", "bytes"); long[] teil = teil(frage.getRequestHeaders(), n);
        if (teil == null) { kopf.put("Content-Length", String.valueOf(n)); return new WebResourceResponse(mime, zeichen, 200, "OK", kopf, ein); }
        kopf.put("Content-Range", "bytes " + teil[0] + "-" + teil[1] + "/" + n); kopf.put("Content-Length", String.valueOf(teil[1] - teil[0] + 1));
        return new WebResourceResponse(mime, zeichen, 206, "Partial Content", kopf, new Ausschnitt(ein, teil[0], teil[1], n));
    }

    /** Adresse zu Datei. Die Umleitungen sind die aus vercel.json */
    static String weg(String p) {
        if (p == null || p.contains("..") || p.contains("\\") || p.contains("//")) return null;
        switch (p) {
            case "/": case "/spielen": case "/spielen/": return "spielen/index.html";
            case "/board": case "/konto": case "/konto/zurueck": return "spielen/konto-seite.html";
        }
        return p.endsWith("/") ? p.substring(1) + "index.html" : p.substring(1);
    }

    /** Anfang und Ende aus „Range: bytes=a-b“, null = alles */
    static long[] teil(Map<String, String> kopf, long n) {
        String r = null; if (kopf != null) for (Map.Entry<String, String> e : kopf.entrySet()) if (e.getKey().equalsIgnoreCase("Range")) r = e.getValue();
        if (r == null || !r.startsWith("bytes=") || r.indexOf(',') >= 0 || n <= 0) return null;
        try {
            String[] s = r.substring(6).trim().split("-", 2); long a, b;
            if (s[0].isEmpty()) { a = Math.max(0, n - Long.parseLong(s[1])); b = n - 1; } else { a = Long.parseLong(s[0]); b = s[1].isEmpty() ? n - 1 : Math.min(n - 1, Long.parseLong(s[1])); }
            return a > b ? null : new long[] { a, b };
        } catch (RuntimeException e) { return null; }
    }

    private static Map<String, String> kopf() {
        Map<String, String> k = new HashMap<>(); k.put("Content-Security-Policy", BuildConfig.REGELN); k.put("X-Content-Type-Options", "nosniff"); k.put("Referrer-Policy", "no-referrer");
        k.put("Permissions-Policy", "microphone=(self), midi=(self), fullscreen=(self), camera=(), geolocation=(), payment=()"); k.put("Cache-Control", "no-cache"); return k; // nach einem Update nie alte Teile
    }
    static WebResourceResponse nichts(int nr, String grund) { return new WebResourceResponse("text/plain", "utf-8", nr, grund, kopf(), new ByteArrayInputStream(new byte[0])); }

    static String mime(String f) {
        switch (f.substring(f.lastIndexOf('.') + 1).toLowerCase(Locale.ROOT)) {
            case "html": return "text/html"; case "js": case "mjs": return "text/javascript"; case "css": return "text/css"; case "txt": case "md": return "text/plain";
            case "json": return "application/json"; case "webmanifest": return "application/manifest+json"; case "wasm": return "application/wasm"; case "xml": return "application/xml";
            case "svg": return "image/svg+xml"; case "png": return "image/png"; case "jpg": case "jpeg": return "image/jpeg"; case "webp": return "image/webp"; case "ico": return "image/x-icon";
            case "woff2": return "font/woff2"; case "ttf": return "font/ttf"; case "otf": return "font/otf";
            case "ogg": return "audio/ogg"; case "flac": return "audio/flac"; case "wav": return "audio/wav"; case "mp3": return "audio/mpeg"; case "mid": return "audio/midi";
            case "gz": return "application/gzip"; default: return "application/octet-stream";
        }
    }

    /**
     * Ein Stück aus einer Datei. WebView überspringt den Anfang selbst, sobald in der Anfrage „Range“ steht, und fragt dafür erst available() nach der ganzen Länge.
     * Darum tut der Strom, als käme die ganze Datei. Liest eine Fassung von WebView gleich los, springt er von allein an die richtige Stelle.
     */
    static final class Ausschnitt extends InputStream {
        private final InputStream in; private final long von, bis, ganz; private long ort; private boolean los;
        Ausschnitt(InputStream in, long von, long bis, long ganz) { this.in = in; this.von = von; this.bis = bis; this.ganz = ganz; }
        @Override public int available() { return (int) Math.min(Integer.MAX_VALUE, los ? bis + 1 - ort : ganz - ort); }
        @Override public long skip(long n) throws IOException { if (los) n = Math.min(n, bis + 1 - ort); else n = Math.min(n, von - ort); long s = n <= 0 ? 0 : in.skip(n); ort += s; return s; }
        private void hin() throws IOException { while (ort < von) { long s = in.skip(von - ort); if (s <= 0) { if (in.read() < 0) break; s = 1; } ort += s; } los = true; }
        @Override public int read() throws IOException { if (!los) hin(); if (ort > bis) return -1; int b = in.read(); if (b >= 0) ort++; return b; }
        @Override public int read(byte[] b, int o, int n) throws IOException { if (!los) hin(); if (n == 0) return 0; if (ort > bis) return -1; int k = in.read(b, o, (int) Math.min(n, bis + 1 - ort)); if (k > 0) ort += k; return k; }
        @Override public void close() throws IOException { in.close(); }
    }
}
