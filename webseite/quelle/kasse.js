// Füllt die Teekasse auf der Seite „Was Onno kostet“. Gefragt wird nur der eigene Server, ohne Antwort bleiben die Ziele stehen
(function () {
  var k = document.querySelector('.kasse'); if (!k || !window.fetch) return;
  var z = k.dataset.ziele.split(',').map(Number), w = JSON.parse(k.dataset.worte), en = document.documentElement.lang === 'en';
  function geld(n) { return en ? '€' + n : n + '\u00a0€'; }
  fetch('/api/tasse').then(function (r) { return r.ok ? r.json() : null; }).then(function (d) {
    if (!d || typeof d.summe !== 'number' || d.summe < 0) return;
    var s = d.summe, n = z.filter(function (x) { return s >= x; }).length, wort = s < 1 ? w.leer : [w.seite, w.play, w.store, w.voll][n], tag = new Date(d.stand + 'T12:00:00').toLocaleDateString(en ? 'en-GB' : 'de-DE', { day: 'numeric', month: 'long', year: 'numeric' });
    k.querySelector('figcaption').textContent = wort.replace('{s}', geld(s)).replace('{f}', geld((z[n] || s) - s)) + ' ' + w.stand.replace('{tag}', tag);
    k.style.setProperty('--voll', Math.min(1, s / z[2])); k.classList.add('da');
  }).catch(function () {});
})();
