// Startet eine eigene Wegwerf-Datenbank mit dem PostgreSQL, das auf dem Rechner schon da ist, und räumt sie danach weg. Rührt vorhandene Datenbanken nicht an
import { execFileSync, spawnSync } from 'child_process'; import fs from 'fs'; import path from 'path'; import os from 'os';
const BIN = process.env.PG_BIN || ['C:/Program Files/PostgreSQL/17/bin', 'C:/Program Files/PostgreSQL/16/bin', 'C:/Program Files/PostgreSQL/15/bin', '/usr/lib/postgresql/16/bin', '/usr/bin'].find(d => fs.existsSync(d + '/initdb.exe') || fs.existsSync(d + '/initdb'));
export const da = !!BIN, hier = import.meta.dirname, migrationen = () => fs.readdirSync(path.join(hier, '../migrationen')).sort().map(f => path.join(hier, '../migrationen', f));
export function starte({ mitMigrationen = true } = {}) {
  let port; const ort = fs.mkdtempSync(path.join(process.env.PRUEF_ORT || os.tmpdir(), 'klavier-pg-')), daten = path.join(ort, 'daten'), b = n => path.join(BIN, n), env = { ...process.env, PGCLIENTENCODING: 'UTF8' };
  execFileSync(b('initdb'), ['-D', daten, '-U', 'postgres', '-A', 'trust', '-E', 'UTF8', '--locale=C', '-N'], { stdio: 'ignore', env });
  // Manchmal ist ein Port vergeben oder von Windows gesperrt
  for (let n = 1; ; n++) try { port = 35000 + Math.floor(Math.random() * 14000); execFileSync(b('pg_ctl'), ['-D', daten, '-o', `-p ${port} -c listen_addresses=127.0.0.1 -c fsync=off -c max_connections=20${process.platform === 'win32' ? '' : ` -c unix_socket_directories='${ort}'`}`, '-l', path.join(ort, 'log.txt'), '-w', 'start'], { stdio: 'ignore', env }); break; } catch (e) { if (n === 5) throw e; }
  const lauf = (args, eingabe) => { const r = spawnSync(b('psql'), ['-h', '127.0.0.1', '-p', String(port), '-U', 'postgres', '-X', '-q', '-t', '-A', '-v', 'ON_ERROR_STOP=1', ...args], { input: eingabe, encoding: 'utf8', env, maxBuffer: 1 << 27 }); if (r.status !== 0) { const e = new Error((r.stderr || '').trim()); e.kurz = /(?:ERROR|FEHLER): {1,2}(.*)/.exec(r.stderr)?.[1]?.trim(); throw e; } return r.stdout.trim(); };
  const db = { port, sql: s => lauf(['-f', '-'], s), datei: f => lauf(['-f', f]),
    ende() { try { execFileSync(b('pg_ctl'), ['-D', daten, '-m', 'immediate', '-w', 'stop'], { stdio: 'ignore' }); } catch { } fs.rmSync(ort, { recursive: true, force: true, maxRetries: 10, retryDelay: 200 }); } };
  try { db.datei(path.join(hier, 'umgebung.sql')); if (mitMigrationen) for (const f of migrationen()) db.datei(f); } catch (e) { db.ende(); throw e; }
  // Eine Funktion so aufrufen, wie es PostgREST täte: Rolle und Ausweis setzen, benannte Angaben
  const q = v => { if (v === null || v === undefined) return 'null'; if (typeof v === 'number' || typeof v === 'boolean') return String(v); if (Array.isArray(v)) return `array[${v.map(q).join(',')}]::text[]`; const t = '$q' + Math.random().toString(36).slice(2) + '$'; return t + v + t; };
  db.ruf = (name, args = {}, wer = null, kopf = {}) => { if (!/^[a-z_]+$/.test(name)) throw new Error('Name'); const a = Object.entries(args).map(([k, v]) => { if (!/^[a-z_]+$/.test(k)) throw new Error('Angabe'); return `${k} => ${q(v)}`; }).join(', ');
    const r = db.sql(`begin; set local role ${wer ? 'authenticated' : 'anon'}; select set_config('request.jwt.claims', ${q(JSON.stringify(wer ? { sub: wer, role: 'authenticated' } : { role: 'anon' }))}, true) \\gset x_\nselect set_config('request.headers', ${q(JSON.stringify(kopf))}, true) \\gset y_\nselect to_json(public.${name}(${a})); commit;`); return r === '' ? null : JSON.parse(r); };
  db.als = (wer, s) => db.sql(`begin; set local role ${wer ? 'authenticated' : 'anon'}; select set_config('request.jwt.claims', ${q(JSON.stringify(wer ? { sub: wer } : {}))}, true) \\gset x_\n${s}; commit;`);
  db.konto = (mail, alterTage = 10) => db.sql(`insert into auth.users (email, created_at) values (${q(mail)}, now() - interval '${+alterTage} days') returning id;`);
  return db;
}
