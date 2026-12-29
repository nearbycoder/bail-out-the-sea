#!/usr/bin/env node
// After tools/release.sh: writes the true download sizes into the site and the press kit.   node press/release.mjs [dist] [--strict]
//   site/assets/downloads.json  press/game.json  site/assets/media.json   and the same two files of the page in dist/pages, which release.sh has copied already.
// Checks every file against SHA256SUMS.txt first. --strict also fails when a download, the trailer, a press file or a real picture is still missing.
import fs from 'fs'; import path from 'path'; import crypto from 'crypto'; import { R, open, flags } from './put.mjs';
const strict = process.argv.includes('--strict'), D = path.resolve(process.argv.slice(2).find(a => !a.startsWith('--')) ?? R + '/dist'), K = JSON.parse(fs.readFileSync(R + '/game/kit.json', 'utf8')), v = K.version, slug = K.slug, base = `https://github.com/nearbycoder/${slug}/releases`;
const END = { windows: 'windows.zip', mac: 'mac.zip', linux: 'linux.zip', android: 'android.apk' }, wrong = [], missing = [], sums = new Map();
try { for (const l of fs.readFileSync(D + '/SHA256SUMS.txt', 'utf8').split('\n')) { const [h, f] = l.trim().split(/\s+\*?/); if (f) sums.set(f, h); } } catch { missing.push('SHA256SUMS.txt'); }
const sha = f => new Promise((ok, no) => { const h = crypto.createHash('sha256'); fs.createReadStream(f).on('data', b => h.update(b)).on('error', no).on('end', () => ok(h.digest('hex'))); });
const J = f => JSON.parse(fs.readFileSync(f, 'utf8')), W = (f, o) => fs.writeFileSync(f, JSON.stringify(o, null, 2) + '\n'), site = R + '/site/assets', dl = J(site + '/downloads.json'), game = J(R + '/press/game.json');
dl.version = game.version = v; dl.sums = `${base}/download/v${v}/SHA256SUMS.txt`; game.release = `${base}/tag/v${v}`;
for (const [id, end] of Object.entries(END)) {
  const n = `${slug}-${v}-${end}`, f = `${D}/${n}`, url = `${base}/download/v${v}/${n}`; let bytes = 0;
  if (!fs.existsSync(f)) missing.push(n); else { bytes = fs.statSync(f).size; if (sums.get(n) !== await sha(f)) { wrong.push(`${n} does not match SHA256SUMS.txt`); } }
  Object.assign(dl.files.find(x => x.id === id), { bytes, url }); game.downloads[id] = { url, bytes: bytes || null }; console.log(`${id.padEnd(8)} ${bytes ? (bytes / 1e6).toFixed(1).padStart(7) + ' MB' : ' missing'}  ${n}`);
}
if (wrong.length) { console.error(wrong.join('\n') + '\nnothing written'); process.exit(1); }
// The same links stand in the page itself, for readers without JavaScript and for robots.
{ const f = R + '/site/index.html', mb = b => Math.round(b / 1e6) + ' MB', between = (s, a, t) => s.replace(new RegExp(`<!--${a}-->[^]*?<!--/${a}-->`), () => `<!--${a}-->${t}<!--/${a}-->`), rows = dl.files.filter(x => x.bytes).map(x => `<li><a class="row" href="${x.url}"><b>${x.name}</b><span class="size">${mb(x.bytes)}</span><span class="get">Download</span><span class="need">${x.needs}</span></a></li>`).join('');
  fs.writeFileSync(f, between(between(fs.readFileSync(f, 'utf8'), 'dl', rows), 'sum', `Version ${v}. <a href="${dl.sums}">SHA-256 checksums</a> <a href="${base}">All versions</a>`)); if (fs.existsSync(D + '/pages/index.html')) fs.copyFileSync(f, D + '/pages/index.html'); }
W(site + '/downloads.json', dl); W(R + '/press/game.json', game); const m = flags(); const P = D + '/pages/assets';
if (fs.existsSync(P)) { for (const f of ['downloads.json', 'media.json']) fs.copyFileSync(`${site}/${f}`, `${P}/${f}`); console.log('dist/pages updated'); } else console.log('no dist/pages: tools/release.sh makes it when the browser build exists');
if (!m.trailer) missing.push('site/assets/trailer.mp4 (trailer/make.sh)'); for (const f of [game.media.logo, game.media.card, game.media.loop, ...game.media.shots]) if (!fs.existsSync(`${R}/press/${f}`)) missing.push('press/' + f);
const o = open(); if (o.length) missing.push(`real pictures for ${o.length} places: ${o.join(' ')}`); if (fs.existsSync(R + '/press/loop.mp4') && fs.statSync(R + '/press/loop.mp4').size > 4e6) missing.push('press/loop.mp4 under 4 MB');
if (missing.length) console.log('\nstill missing:\n  ' + missing.join('\n  ')); process.exit(strict && missing.length ? 1 : 0);
