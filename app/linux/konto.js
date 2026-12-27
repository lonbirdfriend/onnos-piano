// Nur in der Linux-Fassung: steht dort an der Stelle von konto.js, das eigentliche heißt dann konto-echt.js. Lieder teilen und Probleme melden gehören zur echten Seite, denn 127.0.0.1 kennt draußen niemand
import { starteKonto as echt } from './konto-echt.js';
import { h, knopf } from './ui.js';
export * from './konto-echt.js';
export async function starteKonto(ang = {}) {
  const { seite } = await fetch('/linux.json').then(r => r.json()), auf = w => { window.open(seite + w, '_blank', 'noopener'); };
  // Google schickt einen hierher zurück. Bis dahin ist das Fenster auf einer fremden Seite, und der Starter soll so lange warten
  const vorWeggang = async () => { await ang.vorWeggang?.(); await fetch('/lebt/anmelden', { headers: { 'X-Onno': '1' } }).catch(() => 0); };
  const k = await echt({ ...ang, vorWeggang, songAdresse: id => seite + '/song/' + encodeURIComponent(id) }), { zeigeBoard } = k;
  k.zeigeBoard = (ort, a) => zeigeBoard(ort, { ...a, verlauf: false });
  // Der Server nimmt Meldungen nur von der eigenen Seite an. Dort geht das Formular gleich auf. Eine Mail lässt sich auch von hier schreiben
  if (k.meldePerMail) return k;
  k.meldeProblem = () => auf('/board?sprache=' + k.t.sprache + '#melden');
  k.problemKnopf = ort => { if (!k.meldenDa) return { weg() { } }; const w = h('span.wurzel', {}, knopf(k.t('p_titel'), k.meldeProblem, { art: 'ruhig', bild: 'fahne' })); ort.append(w); return { weg() { w.remove(); } }; };
  return k; }
