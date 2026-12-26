// Die .song-Datei aus dem Studio: vorab prüfen, damit niemand erst nach dem Hochladen erfährt, dass etwas nicht geht. Entschieden wird auf dem Server (klavier.song_pruefe)
export const SONG_HOECHSTENS = 262144;
// -> { gut, wort, aufnahmen: [Namen eigener Klänge], titel, datei }
export function pruefeSong(text, { herkunft = null } = {}) {
  const z = String(text || '').replace(/^\uFEFF/, '').split(/\r?\n/).filter(Boolean), kopf = (z[0] || '').split('|'), aufnahmen = new Set(); let bloecke = 0, noten = 0, ende = 0;
  if (kopf[0] !== 'KlavierStudio' || kopf.length < 4) return { gut: false, wort: 'unlesbar', aufnahmen: [], titel: '' };
  const klang = k => { if (k?.startsWith('~')) aufnahmen.add(k.slice(1).replace(/ \(Schnipsel\)$/, '')); };
  for (const x of z) { const t = x.split('|'); if (t[0] === 'muster') { klang(t[5]); if ((t[2] === 'klang' || t[2] === 'loop') && !/^[~§]/.test(t[5] || '')) aufnahmen.add(t[6] || ''); } else if (t[0] === 'spur') { klang(t[7]); klang(t[8]); } else if (t[0] === 'fein') { for (const y of t) if (y.startsWith('mit=')) klang(y.slice(4)); } else if (t[0] === 'n') noten++; else if (t[0] === 'block') { bloecke++; ende = Math.max(ende, +t[3] + +t[4]); } }
  const titel = kopf[3].replace(/\s+/g, ' ').trim(); let raus = z.filter(x => !/^(datei|herkunft)\|/.test(x)); if (/^[a-z0-9]{10}$/.test(herkunft || '')) raus.splice(1, 0, 'herkunft|' + herkunft); const datei = raus.join('\n') + '\n';
  const wort = aufnahmen.size ? 'eigene_aufnahme' : !bloecke || !noten || ende * 60 / (+kopf[2] || 104) < 4 ? 'zu_kurz' : new TextEncoder().encode(datei).length > SONG_HOECHSTENS ? 'zu_gross' : null;
  return { gut: !wort, wort, aufnahmen: [...aufnahmen], titel, datei };
}
// Aus welchem Song auf dem Board die Datei stammt
export const herkunftAus = text => /^herkunft\|([a-z0-9]{10})\s*$/m.exec(String(text || ''))?.[1] || null;
