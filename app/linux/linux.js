// Nur in der Linux-Fassung, in jeder Seite. Solange diese Leitung offen ist, weiß der Starter, dass noch ein Fenster da ist
if (!document.documentElement.hasAttribute('data-ende')) { new EventSource('/lebt'); // Datenschutz und Co. in ein eigenes Fenster: Hier gibt es keinen Knopf zurück
  document.addEventListener('click', e => { const a = e.target.closest?.('a[href]'); if (a && !a.target && a.host === location.host && /\.html$/.test(a.pathname)) a.target = '_blank'; }, true);
} else fetch('/lebt/ende', { headers: { 'X-Onno': '1' } }).catch(() => 0); // Der Starter macht den Browser zu. Klappt das nicht, steht da, dass man das Fenster schließen kann
