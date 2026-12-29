#!/usr/bin/env node
// Puts a picture or a clip where the site, the press kit and docs/graphics want it, at the right size:
//   node press/put.mjs                              what is still a drawing or missing (exit 1 if anything is)
//   node press/put.mjs <slot> <picture or clip>     node press/put.mjs act-2 build/play/tram.png      [--at 60,40]  middle of the cut in per cent when the shape differs
// Slots: node press/put.mjs --list. Sizes and what to show: site/ASSETS.md. Needs ffmpeg.
import fs from 'fs'; import path from 'path'; import crypto from 'crypto'; import { execFileSync as run } from 'child_process';
export const R = path.resolve(path.dirname(new URL(import.meta.url).pathname), '..');
export const LAB = ['noise', 'normals', 'roughness', 'occlusion', 'shadows', 'subsurface', 'reflection', 'caustics', 'rim', 'fog', 'bloom', 'aces'];
const S = 'site/assets/', slots = { hero: [2560, 1440, S + 'hero.jpg'], share: [1200, 630, S + 'share.jpg'], 'trailer-poster': [1920, 1080, S + 'trailer-poster.jpg'], card: [1600, 900, 'press/card.jpg'] };
for (let i = 1; i <= 5; i++) slots['act-' + i] = [1920, 1080, `${S}act-${i}.jpg`]; for (let i = 1; i <= 4; i++) slots['shot-' + i] = [1920, 1080, `press/shot-${i}.jpg`];
for (let i = 1; i <= 8; i++) slots['pail-' + i] = [600, 600, `${S}pails/pail-${i}.png`]; for (let i = 1; i <= 3; i++) slots['verb-' + i] = [960, 720, `${S}verb-${i}.mp4`, `${S}verb-${i}.jpg`];
LAB.forEach((n, i) => { const k = String(i + 1).padStart(2, '0'); for (const s of ['on', 'off']) slots[`graphics/${k}-${s}`] = [1600, 900, `docs/graphics/${k}-${n}-${s}.jpg`, `${S}lab/${k}-${s}.jpg`]; });
const hash = f => crypto.createHash('sha1').update(fs.readFileSync(f)).digest('hex').slice(0, 12), drawn = new Set(JSON.parse(fs.readFileSync(R + '/press/drawn.json', 'utf8')));
/** Slots that are missing or still hold one of the drawings of press/placeholder.mjs. */
export const open = () => Object.entries(slots).filter(([, [, , ...f]]) => f.some(x => !fs.existsSync(`${R}/${x}`) || drawn.has(hash(`${R}/${x}`)))).map(([k]) => k);
/** Tells the page what it may say: whether the lab pictures come from the game. */
export function flags(dir = R + '/site/assets') { const f = dir + '/media.json'; let m = {}; try { m = JSON.parse(fs.readFileSync(f, 'utf8')); } catch { } m.trailer = fs.existsSync(dir + '/trailer.mp4'); m.lab = !open().some(k => k.startsWith('graphics/')); fs.writeFileSync(f, JSON.stringify(m) + '\n'); return m; }
if (process.argv[1] && fs.realpathSync(process.argv[1]) === fs.realpathSync(new URL(import.meta.url).pathname)) {
  const a = process.argv.slice(2), at = a.indexOf('--at') >= 0 ? a.splice(a.indexOf('--at'), 2)[1].split(',').map(n => +n / 100) : [.5, .5], [k, src] = a;
  if (k === '--list') { for (const [n, [w, h, ...f]] of Object.entries(slots)) console.log(`${n.padEnd(18)} ${w}x${h}  ${f.join('  ')}`); process.exit(0); }
  if (!k) { const o = open(); console.log(o.length ? `${o.length} still drawings or missing: ${o.join(' ')}` : 'every picture comes from the game'); console.log(JSON.stringify(flags())); process.exit(o.length ? 1 : 0); }
  if (!slots[k] || !src || !fs.existsSync(src)) { console.error(slots[k] ? `no such file: ${src ?? ''}` : `no such slot: ${k} (node press/put.mjs --list)`); process.exit(2); }
  const [w, h, ...f] = slots[k], fit = k.startsWith('pail') ? `scale=${w}:${h}:force_original_aspect_ratio=decrease,format=rgba,pad=${w}:${h}:-1:-1:color=#00000000` : `scale=${w}:${h}:force_original_aspect_ratio=increase,crop=${w}:${h}:(iw-ow)*${at[0]}:(ih-oh)*${at[1]}`, ff = (...q) => run('ffmpeg', ['-v', 'error', '-y', ...q], { stdio: 'inherit' });
  for (const x of f) {
    const o = `${R}/${x}`; fs.mkdirSync(path.dirname(o), { recursive: true });
    if (x.endsWith('.mp4')) ff('-i', src, '-t', '4', '-an', '-vf', fit + ',fps=30', '-c:v', 'libx264', '-crf', '25', '-preset', 'slow', '-pix_fmt', 'yuv420p', '-movflags', '+faststart', o);
    else if (x.includes('verb-')) ff('-ss', '1', '-i', src, '-frames:v', '1', '-vf', fit, '-q:v', '4', o);
    else ff('-i', src, '-frames:v', '1', '-vf', fit, ...(x.endsWith('.jpg') ? ['-q:v', w > 2000 ? '4' : '3'] : []), o);
    console.log(`${x}  ${w}x${h}  ${Math.round(fs.statSync(o).size / 1024)} KB`);
  }
  if (k.startsWith('graphics/')) flags();
}
