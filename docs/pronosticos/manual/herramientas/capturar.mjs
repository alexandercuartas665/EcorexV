// Congela las pantallas de la maqueta: capturas/*.html + capturas.js + css/ecorex-app.css.
// Uso: node capturar.mjs            todas
//      node capturar.mjs s01 h3     solo las que empiezan asi
import { abre } from './navegador.mjs';
import { CAP } from './definicion.mjs';
import { mkdirSync, readFileSync, writeFileSync, existsSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const MAN = join(dirname(fileURLToPath(import.meta.url)), '..'), MAQ = join(MAN, '..', 'maqueta'), DIR = join(MAN, 'capturas');
const URLM = pathToFileURL(join(MAQ, 'maqueta-pronosticos.html')).href, W = 1440, H = 900;
const ascii = t => t.replace(/[^\x00-\x7F]/gu, c => '&#' + c.codePointAt(0) + ';');
const asciiCss = t => t.replace(/[^\x00-\x7F]/gu, c => '\\' + c.codePointAt(0).toString(16) + ' ');
mkdirSync(DIR, { recursive: true }); mkdirSync(join(MAN, 'css'), { recursive: true });

// hoja de estilos: la de la maqueta, con las animaciones en su estado final
const css = ['base.css', 'pron.css'].map(f => readFileSync(join(MAQ, 'fuente', 'css', f), 'utf8').replace(/\r\n/g, '\n')).join('\n');
writeFileSync(join(MAN, 'css', 'ecorex-app.css'), asciiCss(css) + '\n/* capturas congeladas */\n*, *::before, *::after { animation-duration: .01ms !important; animation-delay: 0s !important; animation-iteration-count: 1 !important; animation-fill-mode: both !important; transition: none !important; }\nhtml, body { overflow: hidden !important; }\n');

const AYUDAS = `
const M=window.M,$=(s,r)=>(r||document).querySelector(s),$$=(s,r)=>[...(r||document).querySelectorAll(s)],w=ms=>new Promise(r=>setTimeout(r,ms));
const busca=(s)=>{let n=0,t=null,m;if(m=s.match(/::(\\d+)$/)){n=+m[1];s=s.slice(0,m.index);}if(m=s.match(/::(\\d+) (.+)$/)){const b=$$(s.slice(0,m.index))[+m[1]];return b&&b.querySelector(m[2]);}if(m=s.match(/\\|([^|]+)$/)){t=m[1];s=s.slice(0,m.index);}
 const l=$$(s).filter(e=>(!t||e.textContent.includes(t))&&e.getBoundingClientRect().width>0);return l[n];};
const e1=s=>{const e=busca(s);if(!e)throw new Error('No esta: '+s);return e;};
const c=async s=>{e1(s).click();await w(180);};
const v=async(s,x)=>{const e=e1(s);e.value=x;e.dispatchEvent(new Event(e.tagName==='SELECT'?'change':'input',{bubbles:true}));await w(90);};
const hasta=async(f,t=60000)=>{const a=Date.now();while(!f()){if(Date.now()-a>t)throw new Error('No llego a pasar');await w(40);}};
const sube=s=>window.scrollTo(0,Math.max(0,e1(s).getBoundingClientRect().top+scrollY-80));
const verCol=t=>{const th=$$('th').find(e=>e.textContent.includes(t));const g=th.closest('.grid-wrap');window.scrollTo(0,0);return th;};
`;
// sin animaciones de entrada: las marcas se miden con todo en su sitio
const QUIETO = `{const z=document.createElement('style');z.textContent='*,*::before,*::after{animation-duration:.01ms!important;animation-delay:0s!important;transition:none!important}';document.head.appendChild(z);}`;
const CONGELA = `
document.getAnimations().forEach(a=>{try{a.finish();}catch(e){a.cancel();}});await new Promise(r=>setTimeout(r,60));document.getAnimations().forEach(a=>{try{a.finish();}catch(e){a.cancel();}});
const marcas=__M__.map((m,i)=>{const es=m.split(' ++ ').map(e1),rs=es.map(e=>e.getBoundingClientRect());es.forEach(e=>e.setAttribute('data-mk',i+1));
 const x=Math.min(...rs.map(r=>r.left)),y=Math.min(...rs.map(r=>r.top)),x2=Math.max(...rs.map(r=>r.right)),y2=Math.max(...rs.map(r=>r.bottom));return {n:i+1,x:Math.round(x),y:Math.round(y),w:Math.round(x2-x),h:Math.round(y2-y)};});
$$('input').forEach(e=>{if(/checkbox|radio/.test(e.type)){e.toggleAttribute('checked',e.checked);}else{e.setAttribute('value',e.value);}});
$$('select').forEach(e=>[...e.options].forEach((o,i)=>o.toggleAttribute('selected',i===e.selectedIndex)));
$$('textarea').forEach(e=>{e.textContent=e.value;});
$$('canvas').forEach(e=>{const i=document.createElement('img');i.src=e.toDataURL();i.style.cssText=e.style.cssText;i.width=e.width;i.height=e.height;e.replaceWith(i);});
const Y=Math.round(scrollY),sc=$$('body *').filter(e=>e.scrollTop>0||e.scrollLeft>0).map(e=>[e,e.scrollTop,e.scrollLeft]);
sc.forEach(([e,y,x])=>{e.style.overflow='hidden';[...e.children].forEach(h=>{if(getComputedStyle(h).position==='static')h.style.position='relative';h.style.top=(-y)+'px';h.style.left=(-x)+'px';});});
if(Y)$('#vista').style.marginTop=(-Y)+'px';
const d=document.documentElement.cloneNode(true);
d.querySelectorAll('script,style,link,meta,title').forEach(e=>e.remove());
d.querySelectorAll('*').forEach(e=>{[...e.attributes].forEach(a=>{if(/^on/.test(a.name)||/^data-(act|on|id|i|k|v|x|t|a|c|s|sem|tab|col|spark|pq)$/.test(a.name)||a.name==='draggable'||a.name==='tabindex'||(a.name==='href'))e.removeAttribute(a.name);});});
localStorage.clear();
return {marcas,cls:d.className,body:d.querySelector('body').innerHTML,bcls:d.querySelector('body').className};
`;
const pide = process.argv.slice(2), lista = Object.keys(CAP).filter(n => !pide.length || pide.some(p => n.startsWith(p)));
const archivoJs = join(MAN, 'capturas.js');
let todo = {}; if (existsSync(archivoJs)) { todo = JSON.parse(readFileSync(archivoJs, 'utf8').replace(/^window\.CAPTURAS = /, '').replace(/;\s*$/, '')); }
Object.keys(todo).forEach(n => { if (!CAP[n]) { delete todo[n]; } });
const b = await abre({ w: W, h: H }); let mal = 0, kb = 0;
for (const n of lista) {
  const [hash, pasos, marcas] = CAP[n];
  try {
    await b.ve(URLM + hash);
    const r = await b.js(AYUDAS + QUIETO + 'await document.fonts.ready;await w(450);' + pasos + 'await w(60);' + CONGELA.replace('__M__', () => JSON.stringify(marcas)));
    const html = ascii('<!DOCTYPE html>\n<html lang="es"' + (r.cls ? ' class="' + r.cls + '"' : '') + '>\n<head>\n<meta charset="utf-8">\n<meta name="viewport" content="width=' + W + '">\n<title>Captura ' + n + '</title>\n<link rel="stylesheet" href="../css/ecorex-app.css">\n<style>html,body{overflow:hidden!important}a,button,input,select,textarea{cursor:default!important}</style>\n</head>\n<body' + (r.bcls ? ' class="' + r.bcls + '"' : '') + '>\n' + r.body.replace(/>\s*\n\s*</g, '>\n<') + '\n</body>\n</html>\n');
    const f = join(DIR, n + '.html'); writeFileSync(f, html);
    todo[n] = { w: W, h: H, marks: r.marcas }; kb += html.length / 1024;
    // la captura congelada tiene que verse igual: cada marca sigue sobre su control
    await b.ve(pathToFileURL(f).href);
    const q = await b.js(`await document.fonts.ready;await new Promise(r=>setTimeout(r,200));document.getAnimations().forEach(a=>{try{a.finish();}catch(e){a.cancel();}});await new Promise(r=>setTimeout(r,60));document.getAnimations().forEach(a=>{try{a.finish();}catch(e){a.cancel();}});const o={};document.querySelectorAll('[data-mk]').forEach(e=>{const r=e.getBoundingClientRect(),k=e.dataset.mk,a=o[k]||[1e9,1e9,-1e9,-1e9];o[k]=[Math.min(a[0],r.left),Math.min(a[1],r.top),Math.max(a[2],r.right),Math.max(a[3],r.bottom)];});return o;`);
    const av = [];
    r.marcas.forEach(m => {
      const a = q[m.n]; if (!a) { av.push(m.n + ' se perdio'); return; }
      const corr = Math.max(Math.abs(a[0] - m.x), Math.abs(a[1] - m.y), Math.abs(a[2] - m.x - m.w), Math.abs(a[3] - m.y - m.h));
      if (corr > 4) { av.push(m.n + ' se corrio ' + Math.round(corr) + 'px'); }
      if (m.y > H - 10 || m.x > W - 10 || m.y + m.h < 10 || m.w < 4) { av.push(m.n + ' quedo fuera de la pantalla'); }
    });
    if (process.env.FOTOS) {
      await b.js(`const ms=${JSON.stringify(r.marcas)};ms.forEach(m=>{const d=document.createElement('div');d.style.cssText='position:fixed;z-index:99999;border:3px solid #e11d48;border-radius:8px;left:'+(m.x-4)+'px;top:'+(m.y-4)+'px;width:'+(m.w+8)+'px;height:'+(m.h+8)+'px';d.innerHTML='<b style="position:absolute;left:-13px;top:-13px;background:#e11d48;color:#fff;width:26px;height:26px;border-radius:50%;display:grid;place-items:center;font:800 13px sans-serif">'+m.n+'</b>';document.body.appendChild(d);});`);
      writeFileSync(join(process.env.FOTOS, n + '.png'), await b.foto());
    }
    if (av.length) { mal++; }
    console.log(n + (av.length ? '  OJO: ' + av.join(', ') : '  ok'));
  } catch (e) { mal++; console.log(n + '  MAL: ' + String(e.message).slice(0, 200)); }
}
await b.cierra();
const orden = {}; Object.keys(CAP).forEach(n => { if (todo[n]) { orden[n] = todo[n]; } });
writeFileSync(archivoJs, 'window.CAPTURAS = ' + JSON.stringify(orden, null, 0).replace(/("[sh]\d)/g, '\n$1') + ';\n');
console.log(lista.length + ' capturas, ' + mal + ' con aviso, ' + Math.round(kb) + ' KB');
process.exit(0);
