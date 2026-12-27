// Gegenstück zu knips.mjs für Firefox ohne Fenster, gesteuert über WebDriver BiDi: node fuchs.mjs auftrag.mjs   (auftrag exportiert default async (seite) => …)
// Eigener, frisch angelegter Profilordner (FUCHS_AUS). Das Profil und die Fenster des Benutzers bleiben unberührt, beendet wird nur der eigene Prozess. FUCHS_WERTE: weitere Einstellungen als JSON
import { spawn, execFileSync } from 'child_process'; import fs from 'fs'; import os from 'os'; import path from 'path'; import { pathToFileURL } from 'url';
const FUCHS = process.env.FUCHS_BROWSER || ['C:/Program Files/Mozilla Firefox/firefox.exe', '/usr/bin/firefox'].find(x => fs.existsSync(x)), AUS = process.env.FUCHS_AUS || path.join(os.tmpdir(), 'onno-pruefstand', 'fuchs');
const port = 9850 + Math.floor(Math.random() * 100), profil = path.join(AUS, 'profil' + port); fs.mkdirSync(profil, { recursive: true });
const werte = { 'browser.shell.checkDefaultBrowser': false, 'browser.startup.page': 0, 'browser.aboutwelcome.enabled': false, 'datareporting.policy.dataSubmissionEnabled': false, 'toolkit.telemetry.enabled': false, 'app.update.enabled': false, 'app.update.auto': false, 'app.normandy.enabled': false, 'network.captive-portal-service.enabled': false, 'network.connectivity-service.enabled': false, 'browser.safebrowsing.malware.enabled': false, 'browser.safebrowsing.phishing.enabled': false, 'extensions.update.enabled': false, 'services.settings.server': 'data:,', 'media.volume_scale': '0.0', 'privacy.reduceTimerPrecision': false, 'ui.systemUsesDarkTheme': 0, ...JSON.parse(process.env.FUCHS_WERTE || '{}') };
fs.writeFileSync(path.join(profil, 'user.js'), Object.entries(werte).map(([k, v]) => `user_pref(${JSON.stringify(k)}, ${JSON.stringify(v)});`).join('\n') + '\n');
const kind = spawn(FUCHS, ['-headless', '-no-remote', '-profile', profil, '--remote-debugging-port=' + port, '--wait-for-browser', 'about:blank'], { stdio: 'ignore', env: { ...process.env, MOZ_CRASHREPORTER_DISABLE: '1' } }); let pid = kind.pid;
const warte = ms => new Promise(r => setTimeout(r, ms)); let ws, nr = 0; const offen = new Map(), meldungen = [], anfragen = [];
const toete = () => { for (const p of new Set([pid, kind.pid])) try { execFileSync('taskkill', ['/PID', String(p), '/T', '/F'], { stdio: 'ignore' }); } catch { } };
process.on('uncaughtException', e => { console.error(e); toete(); process.exit(1); });
for (let i = 0; i < 100 && !ws; i++) { await warte(200); ws = await new Promise(r => { const w = new WebSocket(`ws://127.0.0.1:${port}/session`); w.onopen = () => r(w); w.onerror = () => r(null); }); } if (!ws) { toete(); throw new Error('Firefox antwortet nicht'); }
ws.onmessage = e => { const m = JSON.parse(e.data), p = m.params;
  if (m.id) { const o = offen.get(m.id); offen.delete(m.id); if (o) m.type === 'error' ? o[1](new Error(m.error + ': ' + m.message)) : o[0](m.result); }
  else if (m.method === 'log.entryAdded') { if (p.type === 'javascript' || p.level !== 'debug') meldungen.push((p.type === 'javascript' ? 'FEHLER ' : 'console ') + p.level + ' ' + p.text); }
  else if (m.method === 'network.responseCompleted') anfragen.push({ url: p.request.url, gr: p.response.bytesReceived }); };
const ruf = (method, params = {}) => new Promise((a, b) => { const id = ++nr; offen.set(id, [a, b]); ws.send(JSON.stringify({ id, method, params })); });
const sitzung = await ruf('session.new', { capabilities: {} }); pid = sitzung.capabilities['moz:processID'] || pid;
const kontext = (await ruf('browsingContext.getTree')).contexts[0].context; await ruf('session.subscribe', { events: ['log.entryAdded', 'network.responseCompleted'] });
const zeiger = (type, actions) => ruf('input.performActions', { context: kontext, actions: [{ type, id: type, ...(type === 'pointer' ? { parameters: { pointerType: 'mouse' } } : {}), actions }] }), px = Math.round;
const seite = { ruf, warte, meldungen, anfragen, AUS, name: 'Firefox', fassung: sitzung.capabilities.browserVersion, kontext,
  groesse: (b, h, mobil = false, dpr = 1) => ruf('browsingContext.setViewport', { context: kontext, viewport: { width: b, height: h }, devicePixelRatio: dpr }),
  geh: async (u, ms = 900) => { if (!/^\w+:/.test(u)) u = pathToFileURL(u).href; await ruf('browsingContext.navigate', { context: kontext, url: u, wait: 'complete' }); await warte(ms); },
  js: async a => { const r = await ruf('script.evaluate', { expression: `(async()=>JSON.stringify(await (0,eval)(${JSON.stringify(a)})))()`, target: { context: kontext }, awaitPromise: true, userActivation: true }); if (r.type === 'exception') throw new Error(r.exceptionDetails.text); return r.result.value === undefined ? undefined : JSON.parse(r.result.value); },
  bild: async (name, art = 'jpeg') => { const r = await ruf('browsingContext.captureScreenshot', { context: kontext, format: { type: 'image/' + art, ...(art === 'jpeg' ? { quality: .82 } : {}) } }); const f = path.join(AUS, name + (art === 'jpeg' ? '.jpg' : '.png')); fs.writeFileSync(f, Buffer.from(r.data, 'base64')); return f; },
  klick: (x, y) => zeiger('pointer', [{ type: 'pointerMove', x: px(x), y: px(y) }, { type: 'pointerDown', button: 0 }, { type: 'pause', duration: 40 }, { type: 'pointerUp', button: 0 }]),
  rad: (x, y, dy) => zeiger('wheel', [{ type: 'scroll', x: px(x), y: px(y), deltaX: 0, deltaY: px(dy) }]),
  taste: (code, key) => zeiger('key', [{ type: 'keyDown', value: ({ Enter: '\uE007', Tab: '\uE004', Escape: '\uE00C' })[key] || key }, { type: 'pause', duration: 40 }, { type: 'keyUp', value: ({ Enter: '\uE007', Tab: '\uE004', Escape: '\uE00C' })[key] || key }]) };
let code = 0; try { await (await import(pathToFileURL(path.resolve(process.argv[2])).href)).default(seite, process.argv.slice(3)); } catch (e) { console.error(e); code = 1; }
try { ruf('browser.close').catch(() => {}); } catch { } for (let i = 0; i < 25; i++) { await warte(300); if (i === 8) toete(); try { fs.rmSync(profil, { recursive: true, force: true }); break; } catch { } } process.exit(code);
