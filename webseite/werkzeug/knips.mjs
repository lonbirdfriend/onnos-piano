// Bilder und Messungen mit Edge ohne Fenster: node knips.mjs auftrag.mjs   (auftrag exportiert default async (seite) => …)
import { spawn, execFileSync } from 'child_process'; import fs from 'fs'; import os from 'os'; import path from 'path'; import { pathToFileURL } from 'url';
const EDGE = process.env.KNIPS_BROWSER || ['C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', '/usr/bin/google-chrome', '/usr/bin/chromium'].find(x => fs.existsSync(x)), AUS = process.env.KNIPS_AUS || path.join(os.tmpdir(), 'onno-webseite');
fs.mkdirSync(AUS, { recursive: true }); const port = 9300 + Math.floor(Math.random() * 500), profil = path.join(AUS, 'edge' + port); const extra = (process.env.EDGE_EXTRA || '').split(' ').filter(Boolean);
const kind = spawn(EDGE, ['--headless=new', '--remote-debugging-port=' + port, '--user-data-dir=' + profil, '--no-first-run', '--no-default-browser-check', '--disable-extensions', '--mute-audio', '--hide-scrollbars', '--force-color-profile=srgb', ...extra, 'about:blank'], { stdio: 'ignore' });
const warte = ms => new Promise(r => setTimeout(r, ms)); let ziel; for (let i = 0; i < 200 && !ziel; i++) { await warte(200); try { ziel = (await (await fetch(`http://127.0.0.1:${port}/json`)).json()).find(x => x.type === 'page'); } catch { } }
const ws = new WebSocket(ziel.webSocketDebuggerUrl); await new Promise(r => ws.onopen = r); let nr = 0; const offen = new Map(), meldungen = [], anfragen = [];
ws.onmessage = e => { const m = JSON.parse(e.data), p = m.params;
  if (m.id) { const o = offen.get(m.id); offen.delete(m.id); m.error ? o[1](new Error(JSON.stringify(m.error))) : o[0](m.result); }
  else if (m.method === 'Runtime.exceptionThrown') meldungen.push('FEHLER ' + (p.exceptionDetails.exception?.description || p.exceptionDetails.text) + ' ' + (p.exceptionDetails.url || ''));
  else if (m.method === 'Runtime.consoleAPICalled' && p.type !== 'debug') meldungen.push(p.type + ' ' + p.args.map(a => a.value ?? a.description).join(' '));
  // Ein Fenster des Browsers hielte die ganze Probe an. „Seite verlassen?“ ist gewollt, alles andere ist ein Fehler
  else if (m.method === 'Page.javascriptDialogOpening') { const weg = p.type === 'beforeunload'; if (!weg) meldungen.push('FEHLER Fenster: ' + p.message); ruf('Page.handleJavaScriptDialog', { accept: weg }).catch(() => { }); }
  else if (m.method === 'Log.entryAdded') meldungen.push('Log ' + p.entry.level + ' ' + p.entry.text + ' ' + (p.entry.url || ''));
  else if (m.method === 'Network.requestWillBeSent' && p.request) anfragen.push({ id: p.requestId, url: p.request.url, gr: 0 });
  else if (m.method === 'Network.loadingFinished') { const a = anfragen.find(x => x.id === p.requestId); if (a) a.gr = p.encodedDataLength; } };
const ruf = (method, params = {}) => new Promise((a, b) => { const id = ++nr; offen.set(id, [a, b]); ws.send(JSON.stringify({ id, method, params })); });
for (const d of ['Page', 'Runtime', 'Log', 'Network']) await ruf(d + '.enable');
const seite = { ruf, warte, meldungen, anfragen, AUS,
  groesse: async (b, h, mobil = false, dpr = 1) => { await ruf('Emulation.setDeviceMetricsOverride', { width: b, height: h, deviceScaleFactor: dpr, mobile: mobil }); await ruf('Emulation.setTouchEmulationEnabled', { enabled: mobil, maxTouchPoints: mobil ? 5 : 1 }); },
  geh: async (u, ms = 900) => { if (!/^\w+:\/\//.test(u)) u = pathToFileURL(u).href; await ruf('Page.navigate', { url: u }); await warte(ms); },
  js: async a => { const r = await ruf('Runtime.evaluate', { expression: a, awaitPromise: true, returnByValue: true, userGesture: true }); if (r.exceptionDetails) throw new Error(r.exceptionDetails.exception?.description || r.exceptionDetails.text); return r.result.value; },
  bild: async (name, art = 'jpeg') => { const r = await ruf('Page.captureScreenshot', { format: art, ...(art === 'jpeg' ? { quality: 82 } : {}) }); const f = path.join(AUS, name + (art === 'jpeg' ? '.jpg' : '.png')); fs.writeFileSync(f, Buffer.from(r.data, 'base64')); return f; },
  maus: (type, x, y) => ruf('Input.dispatchMouseEvent', { type, x, y, button: 'left', buttons: type === 'mouseReleased' ? 0 : 1, clickCount: 1 }),
  klick: async (x, y) => { await ruf('Input.dispatchMouseEvent', { type: 'mouseMoved', x, y }); await seite.maus('mousePressed', x, y); await warte(40); await seite.maus('mouseReleased', x, y); },
  finger: async (x, y) => { await ruf('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x, y }] }); await warte(50); await ruf('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] }); },
  taste: async (code, key) => { await ruf('Input.dispatchKeyEvent', { type: 'keyDown', code, key, windowsVirtualKeyCode: key.length === 1 ? key.toUpperCase().charCodeAt(0) : ({ Enter: 13, Tab: 9, Escape: 27 })[key] || 0, ...(key === 'Enter' ? { text: '\r' } : {}) }); await warte(40); await ruf('Input.dispatchKeyEvent', { type: 'keyUp', code, key }); } };
process.on('uncaughtException', e => { console.error(e); try { execFileSync('taskkill', ['/PID', String(kind.pid), '/T', '/F'], { stdio: 'ignore' }); } catch { } process.exit(1); });
let code = 0; try { await (await import(pathToFileURL(path.resolve(process.argv[2])).href)).default(seite, process.argv.slice(3)); } catch (e) { console.error(e); code = 1; }
try { offen.set(++nr, [() => {}, () => {}]); ws.send(JSON.stringify({ id: nr, method: 'Browser.close' })); } catch { } for (let i = 0; i < 25; i++) { await warte(300); try { fs.rmSync(profil, { recursive: true, force: true }); break; } catch { if (i === 12) try { execFileSync('powershell', ['-NoProfile', '-Command', `Get-CimInstance Win32_Process -Filter "Name='msedge.exe'" | ? { $_.CommandLine -match 'edge${port}' } | % { Stop-Process -Id $_.ProcessId -Force }`], { stdio: 'ignore' }); } catch { } } } process.exit(code);
