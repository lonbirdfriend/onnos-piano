// „Was stimmt nicht?“ für einen Song vom Board oder hinter einem verschickten Link
import { dialog, h, hinweis, knopf } from './ui.js';
import { name } from './namen.js';
// Grund 6 ist der Mensch dahinter, nicht der Song. Ein Server ohne 0007 kennt ihn noch nicht, dann geht es als „etwas anderes“ hinein. Verschickte Songs zeigen niemanden, da fällt er weg
export const meldeSong = (k, s, danach) => dialog(k.t('m_titel'), k.t, (b, zu) => { const { t } = k, mit = h('input', { type: 'checkbox' }), schick = async n => { try { await k.ruf('song_melden', { p_id: s.id, p_grund: n }, false); } catch (e) { if (n !== 6 || e.wort !== 'unlesbar') throw e; await k.ruf('song_melden', { p_id: s.id, p_grund: 5 }, false); } };
  b.append(h('div.spalte.gruende', {}, [1, 2, 3, 4, 5, ...(s.name ? [6] : [])].map(n => knopf(t('m_' + n), async () => { try { await schick(n); if (mit.checked) await k.ausgeblendet.aus(s); k.verbirg(s.id); zu(); hinweis(t('m_danke')); danach?.(); } catch (e) { hinweis(t.fehler(e)); } }))), s.name ? h('label.haken', {}, mit, h('span', {}, t('m_mit', name(s.name, t.sprache)))) : ''); });
