// Besuche zählen mit Vercel Web Analytics, ohne Cookies. Nur auf den Webseiten und beim Öffnen des Klaviers im Browser, nie auf Konto, Board und verschickten Songs, nie in den Apps
(function () {
  var n = navigator; if (n.globalPrivacyControl || n.doNotTrack === '1' || window.doNotTrack === '1') return; // wer nicht gezählt werden will, wird es nicht
  window.va = window.va || function () { (window.vaq = window.vaq || []).push(arguments); };
  // Von der Adresse bleiben nur Seite und Kampagne übrig, alles andere (Anmeldung, Song, Einstellungen) geht nicht hinaus
  window.va('beforeSend', function (e) {
    var u = new URL(e.url, location.href), k = []; if (/^\/(konto|board|song|api)(\/|$)/.test(u.pathname)) return null;
    u.searchParams.forEach(function (w, f) { if (/^utm_(source|medium|campaign|content)$/.test(f) && /^[\w-]{1,60}$/.test(w)) k.push(f + '=' + w); });
    e.url = u.origin + u.pathname + (k.length ? '?' + k.join('&') : ''); return e; });
  var s = document.createElement('script'); s.src = '/_vercel/insights/script.js'; s.defer = true; document.head.appendChild(s);
})();
