// Chrome sin ventana manejado desde Node (22 o mas), sin instalar nada: usa el Chrome o Edge del equipo.
import { spawn } from 'node:child_process';
import { existsSync, mkdtempSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

const RUTAS = [process.env.CHROME, 'C:/Program Files/Google/Chrome/Application/chrome.exe', 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', '/opt/pw-browsers/chromium', '/usr/bin/google-chrome'];
export const espera = ms => new Promise(r => setTimeout(r, ms));

export async function abre({ w = 1440, h = 900, quieto = true } = {}) {
  const exe = RUTAS.find(r => r && existsSync(r));
  if (!exe) throw new Error('No encontre Chrome ni Edge. Defina la variable CHROME con la ruta.');
  const perfil = mkdtempSync(join(tmpdir(), 'pron-cap-'));
  const p = spawn(exe, ['--headless=new', '--no-first-run', '--no-default-browser-check', '--disable-extensions', '--disable-background-networking', '--hide-scrollbars', '--allow-file-access-from-files', '--remote-debugging-port=0', `--user-data-dir=${perfil}`, `--window-size=${w},${h}`, 'about:blank']);
  const url = await new Promise((ok, mal) => { let t = ''; const r = setTimeout(() => mal(new Error('Chrome no abrio: ' + t)), 60000); p.stderr.on('data', d => { t += d; const m = t.match(/ws:\/\/[^\s]+/); if (m) { clearTimeout(r); ok(m[0]); } }); });
  const puerto = new URL(url).port;
  let dest; for (let i = 0; i < 40 && !dest; i++) { dest = (await (await fetch(`http://127.0.0.1:${puerto}/json`)).json()).find(x => x.type === 'page'); if (!dest) await espera(150); }
  const ws = new WebSocket(dest.webSocketDebuggerUrl); await new Promise(r => { ws.onopen = r; });
  let id = 0; const pend = new Map(), errores = []; const oyentes = {};
  ws.onmessage = e => {
    const m = JSON.parse(e.data);
    if (m.id) { const q = pend.get(m.id); pend.delete(m.id); m.error ? q[1](new Error(m.error.message)) : q[0](m.result); return; }
    if (m.method === 'Runtime.exceptionThrown') { const x = m.params.exceptionDetails; errores.push((x.exception && x.exception.description) || x.text); }
    if (oyentes[m.method]) { oyentes[m.method].splice(0).forEach(f => f(m.params)); }
  };
  const cdp = (method, params = {}) => new Promise((a, b) => { id++; pend.set(id, [a, b]); ws.send(JSON.stringify({ id, method, params })); });
  const evento = n => new Promise(r => { (oyentes[n] = oyentes[n] || []).push(r); });
  await cdp('Page.enable'); await cdp('Runtime.enable');
  const tam = (a, b, x = 1) => cdp('Emulation.setDeviceMetricsOverride', { width: a, height: b, deviceScaleFactor: x, mobile: false });
  await tam(w, h); if (quieto) { await cdp('Emulation.setEmulatedMedia', { features: [{ name: 'prefers-reduced-motion', value: 'reduce' }] }); }
  return {
    errores, cdp, tam,
    async ve(u) { if (u.includes('#')) { const v = evento('Page.loadEventFired'); await cdp('Page.navigate', { url: 'about:blank' }); await v; } const c = evento('Page.loadEventFired'); await cdp('Page.navigate', { url: u }); await c; await espera(250); },
    async js(expr) { const r = await cdp('Runtime.evaluate', { expression: `(async()=>{${expr}})()`, awaitPromise: true, returnByValue: true, userGesture: true }); if (r.exceptionDetails) { throw new Error((r.exceptionDetails.exception && r.exceptionDetails.exception.description) || r.exceptionDetails.text); } return r.result.value; },
    async foto() { return Buffer.from((await cdp('Page.captureScreenshot', { format: 'png' })).data, 'base64'); },
    async cierra() { await Promise.race([cdp('Browser.close').catch(() => {}), espera(1200)]); p.kill(); await espera(400); try { rmSync(perfil, { recursive: true, force: true }); } catch { /* lo limpia el sistema */ } }
  };
}
