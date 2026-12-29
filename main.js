// The page around the sea: bar, trailer, loops, graphics lab and downloads. The water, the pail and the tide gauge are in sea.js.
(() => {
  'use strict';
  const $ = id => document.getElementById(id), calm = matchMedia('(prefers-reduced-motion: reduce)');

  // The bar comes down when the big Play button has gone up.
  new IntersectionObserver(([e]) => $('bar').classList.toggle('show', !e.isIntersecting), { rootMargin: '-60px 0px 0px' }).observe(document.querySelector('.hero .play'));

  // Loops load when they come near and only run while they can be seen.
  const loops = new IntersectionObserver(es => es.forEach(({ target: v, isIntersecting: on }) => { if (on && !calm.matches) v.play().catch(() => { }); else v.pause(); }), { rootMargin: '120px' });
  document.querySelectorAll('video[data-loop]').forEach(v => { loops.observe(v); v.addEventListener('click', () => v.paused ? v.play() : v.pause()); });

  // assets/media.json says what has been filmed and photographed yet, so the page never offers a film that is not there or calls a drawing a picture from the game.
  fetch('assets/media.json').then(r => r.json()).then(m => {
    if (m.lab) $('lab-from').textContent = 'These are pictures from it: same place, same moment, one thing on or off.';
    if (!m.trailer) return; document.querySelectorAll('[data-needs=trailer]').forEach(e => { e.hidden = false; }); const v = $('film'), b = $('film-play'); b.hidden = false; dispatchEvent(new Event('resize'));
    b.addEventListener('click', () => { v.src = 'assets/trailer.mp4'; v.controls = true; v.play(); b.hidden = true; v.focus(); });
  }).catch(() => { });

  // --- the graphics lab ---
  const LAB = [
    ['Noise', 'Nothing in the sea is one flat colour. Off, everything is.'],
    ['Normals', 'Cracks, grain and barnacles that the light can catch, without modelling each one.'],
    ['Roughness', 'Wet where it is wet, dull where it is dull, on the same stone.'],
    ['Occlusion', 'The dark in corners, under sills and between cobbles.'],
    ['Soft shadows', 'The sun leaves a shadow with a soft edge, on the street, the hulls and the water.'],
    ['Subsurface', 'Light coming through things: kelp, sails, a yellow raincoat, the top of a wave.'],
    ['Reflection', 'The sea shows you the sky, the houses and the boat, the right way down.'],
    ['Caustics', 'The moving net of light that water throws on whatever is under it, and beside it.'],
    ['Rim light', 'A thin bright edge that lifts people and creatures off the background.'],
    ['Fog', 'Air you can see: shafts between the houses, and a lamp with a beam in the trench.'],
    ['Bloom', 'A soft glow round real lights, and nowhere else.'],
    ['Film tone', 'Bright skies keep their colour and dark water keeps its shape.']];
  const tabs = $('lab-tabs'), box = $('compare'), range = $('lab-range'), two = n => String(n).padStart(2, '0');
  const show = (i, focus) => {
    [...tabs.children].forEach((b, k) => { b.setAttribute('aria-selected', k === i); b.tabIndex = k === i ? 0 : -1; if (k === i && focus) { b.focus(); b.scrollIntoView({ block: 'nearest', inline: 'nearest' }); } });
    const n = two(i + 1); $('lab-on').src = `assets/lab/${n}-on.jpg`; $('lab-off').src = `assets/lab/${n}-off.jpg`; $('lab-on').alt = `${LAB[i][0]} switched on`; $('lab-off').alt = `The same view with ${LAB[i][0].toLowerCase()} switched off`;
    $('lab-say').textContent = LAB[i][1]; box.setAttribute('aria-labelledby', 'lab-' + i);
  };
  LAB.forEach(([name], i) => { const b = document.createElement('button'); b.type = 'button'; b.id = 'lab-' + i; b.setAttribute('role', 'tab'); b.setAttribute('aria-controls', 'compare'); b.textContent = name; b.addEventListener('click', () => show(i)); tabs.append(b); });
  tabs.addEventListener('keydown', e => { const n = LAB.length, i = [...tabs.children].indexOf(document.activeElement), k = { ArrowRight: i + 1, ArrowDown: i + 1, ArrowLeft: i - 1, ArrowUp: i - 1, Home: 0, End: n - 1 }[e.key]; if (k === undefined) return; e.preventDefault(); show((k + n) % n, true); });
  range.addEventListener('input', () => box.style.setProperty('--x', range.value + '%')); show(6);

  // --- downloads: names, links and sizes come from assets/downloads.json, written when the release is made ---
  const ua = navigator.userAgent, plat = (navigator.userAgentData?.platform || '').toLowerCase();
  const mine = /android/i.test(ua) ? 'android' : /iphone|ipad/i.test(ua) || (/mac/i.test(ua) && navigator.maxTouchPoints > 1) ? 'ios' : /win/.test(plat) || /windows/i.test(ua) ? 'windows' : /mac/.test(plat) || /mac os/i.test(ua) ? 'mac' : /linux/i.test(ua) ? 'linux' : '';
  const size = b => b > 0 ? (b / 1e6 >= 10 ? Math.round(b / 1e6) : (b / 1e6).toFixed(1)) + ' MB' : '';
  const el = (t, c, s) => { const e = document.createElement(t); if (c) e.className = c; if (s) e.textContent = s; return e; };
  fetch('assets/downloads.json').then(r => r.json()).then(d => {
    const list = (d.files || []).filter(f => f.url && f.bytes > 0); if (!list.length) return; const ul = $('dl-list'); ul.textContent = '';
    list.sort((a, b) => (b.id === mine) - (a.id === mine)).forEach(f => {
      const li = el('li', f.id === mine ? 'yours' : ''), a = el('a', 'row'); a.href = f.url;
      a.append(el('b', '', f.name), el('span', 'size', size(f.bytes)), el('span', 'get', 'Download'), el('span', 'need', (f.id === mine ? 'Looks like yours. ' : '') + f.needs)); li.append(a); ul.append(li);
    });
    const hit = list.find(f => f.id === mine); if (hit) { const h = $('hero-dl'); h.textContent = `or download it for ${hit.name}`; }
    if (mine === 'ios') $('dl-line').textContent = 'On an iPhone or iPad, play it in the browser: that is the whole game. The rest are for other machines.';
    const s = $('dl-sum'); s.textContent = `Version ${d.version}. `; if (d.sums) { const a = el('a', '', 'SHA-256 checksums'); a.href = d.sums; const all = el('a', '', 'All versions'); all.href = 'https://github.com/nearbycoder/bail-out-the-sea/releases'; s.append(a, ' ', all); }
  }).catch(() => { });
})();
