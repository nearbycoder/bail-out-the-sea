// The page's own sea: one waterline for the whole page that drops as you scroll, a pail you can really throw it with, and the tide gauge down the side.
// Small on purpose: springs along the surface, a few dozen drops, one fragment shader. Without WebGL it is drawn flat; under reduced motion it only moves when you do.
(() => {
  'use strict';
  const $ = id => document.getElementById(id), D = document.documentElement, clamp = (v, a, b) => v < a ? a : v > b ? b : v, mix = (a, b, t) => a + (b - a) * t, ease = t => (t = clamp(t, 0, 1), t * t * (3 - 2 * t)), rnd = (a, b) => a + Math.random() * (b - a);
  const cv = $('sea'), haze = $('haze'), pail = $('pail'), fillG = $('fill'), arc = $('arc'), arcP = arc.firstElementChild, nudge = $('nudge'), tally = $('tally'), pic = $('hero-pic'), rul = $('ruler'), rc = rul.getContext('2d'), hero = document.querySelector('.hero');
  const calmQ = matchMedia('(prefers-reduced-motion: reduce)'); let calm = calmQ.matches; calmQ.addEventListener('change', e => { calm = e.matches; wake(); });
  const STATIONS = [[0, 'The Weathervane'], [18, 'Chimney Row'], [28, 'Cathedral Square'], [38, 'Tram Street'], [48, 'The Quay'], [60, 'The Harbour Floor'], [90, 'The Kelp Forest'], [140, 'The Shelf'], [200, 'The Fleet'], [280, 'The Admiral'], [400, 'The Lip'], [550, 'The Smokers'], [700, 'The Lamp Garden'], [850, 'The Plug']];

  // --- size of things ---
  let W = 1, H = 1, dpr = 1, docH = 1, heroH = 1, gauge = 56, gutter = 132, pw = 108, u = .9, marks = [], picR = [0, 0, 1, 1];
  const N = 256, h = new Float32Array(N + 2), v = new Float32Array(N + 2), MAX = 44, drops = [];
  let L = 0, drained = 0, drainTo = 0, pails = 0, out = 0, scrollV = 0, lastS = scrollY, T = 0, lastGauge = '';
  const heroLine = () => H * (H < 560 ? .76 : W < 720 ? .75 : .70) + drained;
  function measure() {
    lastGauge = ''; W = D.clientWidth; H = cv.clientHeight || innerHeight; docH = D.scrollHeight; heroH = hero.offsetHeight; const cs = getComputedStyle(D); gauge = parseFloat(cs.getPropertyValue('--gauge')); gutter = parseFloat(cs.getPropertyValue('--gutter'));
    dpr = Math.min(devicePixelRatio || 1, W > 1900 ? 1 : 1.5); cv.width = Math.round(W * dpr); cv.height = Math.round(H * dpr); const rd = Math.min(devicePixelRatio || 1, 2); rul.width = gauge * rd; rul.height = H * rd; rul.rd = rd;
    pw = W < 720 ? 64 : H < 560 ? 70 : W > 1900 ? 140 : 112; u = pw / 120; pail.style.setProperty('--pail', pw + 'px');
    const top = e => { let y = 0; for (; e; e = e.offsetParent) y += e.offsetTop; return y; };
    marks = [...document.querySelectorAll('[data-depth]:not([hidden])')].map(e => [top(e), +e.dataset.depth]); marks[0][0] = heroLine() - drained; marks.push([docH, 1000]);
    // Lay the picture so that its chain hangs where the page's chain hangs and its horizon sits just above our waterline.
    const iw = pic.naturalWidth || 2560, ih = pic.naturalHeight || 1440, cu = +pic.dataset.chain, hz = +pic.dataset.horizon, cx = W < 720 ? W - 8 : W - gutter / 2;
    const w = Math.max(W, heroH * iw / ih, Math.min(Math.max((W - cx) / (1 - cu), cx / cu), Math.max(W, heroH * iw / ih) * 1.25)), hh = w * ih / iw, x = clamp(cx - cu * w, W - w, 0), y = clamp(heroLine() - drained - heroH * (W < 720 ? .13 : .09) - hz * hh, heroH - hh, 0);
    picR = [x, y, w, hh]; Object.assign(pic.style, { width: w + 'px', height: hh + 'px', left: x + 'px', top: y + 'px', right: 'auto', bottom: 'auto', objectFit: 'fill' });
  }
  const metres = y => { for (let i = 1; i < marks.length; i++) if (y < marks[i][0] || i === marks.length - 1) { const [a, p] = marks[i - 1], [b, q] = marks[i]; return Math.max(0, mix(p, q, clamp((y - a) / Math.max(1, b - a), -1, 1))); } return 0; };
  const surf = x => { const f = clamp(x / W, 0, .9999) * (N - 1) + 1, i = f | 0; return L + mix(h[i], h[i + 1], f - i) + swell(x); };
  const swell = x => calm ? 0 : Math.sin(x * .011 + T * 1.05) * 2.6 + Math.sin(x * .023 - T * 1.6) * 1.6 + Math.sin(x * .0047 + T * .6) * 3;
  const push = (x, f, r = 26) => { const c = x / W * (N - 1) + 1, k = Math.max(1.5, r / W * N); for (let i = Math.max(1, c - k * 3 | 0); i < Math.min(N, c + k * 3); i++) { const d = (i - c) / k; v[i] += f * Math.exp(-d * d); } };

  // --- the pail ---
  const P = { x: 0, y: 0, vx: 0, vy: 0, a: 0, va: 0, fill: 0, held: false, wet: false, tx: 0, ty: 0, px: 0, py: 0, fx: 0, fy: 0, moved: 0, since: 0, act: -1, hold: false, out: 0, side: 1 };
  const home = () => { const x = W < 720 ? W - 36 : W - gutter - pw * .1; return [x, surf(x) - 88 * u]; };
  const aim = () => { let sx = P.fx, sy = P.fy; const sp = Math.hypot(sx, sy); if (sp < 380) { const d = P.x > W * .5 ? 1 : -1, far = d > 0 ? W - P.x : P.x, up = 640; return [d * clamp((far + 90) / .84, 260, 1500), -up]; } const k = Math.min(1, 2100 / sp) * .92; return [sx * k, sy * k - 220]; };
  function fling() {
    if (P.fill < .12) return; const [ax, ay] = aim(), n = Math.round(8 + P.fill * 20), len = Math.hypot(ax, ay);
    for (let i = 0; i < n; i++) { const t = i / n, lag = 1.1 - t * .42 + rnd(-.03, .03), r = (15 - t * 9 + rnd(-2, 3)) * (.55 + u * .5), k = (1 - t) * 46; add(P.x + ax / len * k + rnd(-12, 12) * u, P.y + 44 * u + ay / len * k + rnd(-9, 9) * u, ax * lag + rnd(-.035, .035) * len, ay * lag + rnd(-.035, .035) * len, r); }
    P.fill = 0; P.va += clamp(ax * .006, -9, 9); P.vx += ax * .12; P.vy += ay * .1; pails++; out = 0; wake();
  }
  function add(x, y, vx, vy, r) { if (drops.length >= MAX) drops.shift(); drops.push({ x, y, vx, vy, r }); }
  pail.addEventListener('pointerdown', e => { if (e.button) return; pail.setPointerCapture(e.pointerId); P.held = true; P.act = -1; P.moved = 0; P.since = performance.now(); P.px = e.clientX - P.x; P.py = e.clientY - P.y; P.tx = P.x; P.ty = P.y; P.fx = P.fy = 0; P.lx = e.clientX; P.ly = e.clientY; P.lt = e.timeStamp; wake(); });
  pail.addEventListener('pointermove', e => {
    if (!P.held) return; const dt = Math.max(1, e.timeStamp - P.lt) / 1000; const dx = e.clientX - P.lx, dy = e.clientY - P.ly; P.moved += Math.hypot(dx, dy); const k = 1 - Math.exp(-dt / .045); P.fx = mix(P.fx, dx / dt, k); P.fy = mix(P.fy, dy / dt, k); P.lx = e.clientX; P.ly = e.clientY; P.lt = e.timeStamp; P.tx = e.clientX - P.px; P.ty = e.clientY - P.py; if (P.moved > 8) { P.hold = false; if (P.act >= 0) P.act = -1; }
  });
  const drop = e => { if (!P.held) return; P.held = false; if (P.hold || P.moved < 8) { P.hold = false; if (P.moved < 8 && P.act < 0) P.act = 0; return; } if (e.timeStamp - P.lt > 90) P.fx = P.fy = 0; if (P.y + 42 * u < surf(P.x)) fling(); };
  pail.addEventListener('pointerup', drop); pail.addEventListener('pointercancel', drop);
  pail.addEventListener('click', e => { if (e.detail === 0 && P.act < 0) { P.act = 0; wake(); } }); // Enter and Space
  function movePail(dt) {
    const s = surf(P.x), rim = P.y + 42 * u, under = rim > s - 2; let k = 90, c = 13;
    if (P.held && P.moved < 8 && performance.now() - P.since > 420) { P.hold = true; if (P.act < 0) P.act = 0; }
    if (P.act >= 0) { // one throw on its own: dip, lift, let go
      P.act += dt; const [hx, hy] = home(), t = P.act; if (t < .34) { P.tx = hx - 10 * u; P.ty = L - 8 * u; } else if (t < .74) { P.tx = hx - 60 * u; P.ty = L - 210 * u; } else if (P.fill > .1) { P.fx = P.fy = 0; fling(); P.tx = hx + 30 * u; P.ty = hy - 110 * u; } if (t > 1.15) P.act = P.hold ? 0 : -1; k = 150; c = 17;
    } else if (P.held) { k = mix(420, 190, P.fill); c = mix(30, 21, P.fill); } else { const q = home(); P.tx = q[0]; P.ty = q[1]; if (P.fill > 0 && !under) P.fill = Math.max(0, P.fill - dt * .3); }
    P.vx += ((P.tx - P.x) * k - P.vx * c) * dt; P.vy += ((P.ty - P.y) * k - P.vy * c) * dt; P.x += P.vx * dt; P.y += P.vy * dt;
    const want = clamp(-P.vx * .00085, -.95, .95) + (P.held || P.act >= 0 ? 0 : clamp((surf(P.x + 20) - surf(P.x - 20)) * .02, -.3, .3)); P.va += ((want - P.a) * 95 - P.va * 7) * dt; P.a += P.va * dt;
    const body = P.y + 100 * u > s, sp = Math.hypot(P.vx, P.vy);
    if (body && (P.held || P.act >= 0)) push(P.x, clamp(P.vy * .35, -260, 320) * dt * 6, 34 * u);
    if (body !== P.wet) { P.wet = body; if (sp > 260) { push(P.x, clamp(P.vy * .5, -300, 300), 30 * u); for (let i = 0; i < 6; i++) add(P.x + rnd(-40, 40) * u, s - 6, rnd(-190, 190) + P.vx * .15, -rnd(180, 420), rnd(2.5, 6)); } }
    if (under && (P.held || P.act >= 0) && P.fill < 1) { P.fill = Math.min(1, P.fill + dt * 3.4); push(P.x, 60 * dt * 6, 20 * u); if (Math.random() < dt * 14) add(P.x + rnd(-20, 20) * u, s - 4, rnd(-60, 60), -rnd(60, 190), rnd(2, 4)); }
    if (!body && P.fill > .3 && Math.random() < dt * (3 + sp * .012)) add(P.x + rnd(-34, 34) * u, P.y + 112 * u, P.vx * .4, rnd(0, 40), rnd(2, 3.6));
    pail.style.transform = `translate3d(${(P.x - pw / 2).toFixed(1)}px,${(P.y - 18 * u).toFixed(1)}px,0) rotate(${P.a.toFixed(3)}rad)`;
    fillG.setAttribute('transform', `rotate(${(-P.a * 40).toFixed(1)} 0 30) translate(${(Math.sin(T * 7) * 6 * Math.min(1, sp / 200)).toFixed(1)} ${(46 - P.fill * 23).toFixed(1)})`);
    const showArc = P.held && !P.hold && P.fill > .15 && rim < s; arc.classList.toggle('show', showArc);
    if (showArc) { const [ax, ay] = aim(); let d = ''; for (let i = 0; i < 26; i++) { const t = .05 + i * .045, x = P.x + ax * t, y = P.y + 40 * u + ay * t + .5 * G * t * t; if (y > surf(x) || x < -20 || x > W + 20) break; d += (d ? 'L' : 'M') + x.toFixed(0) + ' ' + y.toFixed(0); } arcP.setAttribute('d', d || 'M0 0'); }
  }
  const G = 1500, SAY = { 1: 'That is one.', 3: 'Three. The page is three centimetres lower.', 6: 'You are getting the hang of it.', 10: 'The real sea comes with better buckets.' };
  function moveDrops(dt) {
    for (let i = drops.length - 1; i >= 0; i--) {
      const d = drops[i]; d.vy += G * dt; d.x += d.vx * dt; d.y += d.vy * dt;
      if (d.x < -30 || d.x > W + 30) { drops.splice(i, 1); if (d.r > 4) { drainTo = Math.min(H * .19, drainTo + d.r * d.r * .0052); out += d.r; if (out > 40 && !P.counted) { P.counted = true; P.out++; const t = SAY[P.out]; if (t) nudge.innerHTML = `<span>${t}</span>`; tally.textContent = `${P.out} ${P.out === 1 ? 'pail' : 'pails'} over the side. The page is ${P.out} cm lower.`; } } continue; }
      if (d.vy > 0 && d.y > surf(d.x)) { push(d.x, Math.min(150, d.r * d.vy * .013), Math.max(9, d.r * 1.6)); if (d.r > 8 && drops.length < MAX - 4) for (let k = 0; k < 2; k++) add(d.x + rnd(-8, 8), surf(d.x) - 4, rnd(-130, 130) + d.vx * .2, -rnd(120, 330), rnd(2, 4.5)); drops.splice(drops.indexOf(d), 1); }
    }
    if (!drops.length) { P.counted = false; }
  }
  function moveSea(dt) {
    const s = scrollY, sv = (s - lastS) / Math.max(dt, .004); lastS = s; scrollV = mix(scrollV, clamp(sv, -5000, 5000), .25); drained = mix(drained, drainTo, 1 - Math.exp(-dt * 2.5));
    const run = H * (W < 720 ? .885 : .845), left = docH - H - s, to = mix(mix(heroLine(), run, ease(s / (heroH * .62))), H + 230, ease(1 - left / (H * .75)));
    L = calm || L === 0 ? to : mix(L, to, 1 - Math.exp(-dt * 14)); if (!calm && Math.abs(scrollV) > 60) { const f = clamp(scrollV * .012, -26, 26); push(rnd(0, W), f * rnd(.4, 1.3), 70); push(rnd(0, W), -f * rnd(.2, .9), 50); }
    const n = Math.ceil(dt / .007), q = dt / n; for (let j = 0; j < n; j++) { let pv = v[1]; for (let i = 1; i <= N; i++) { const o = v[i], a = (h[i - 1] + h[i + 1] - 2 * h[i]) * 5200 - h[i] * 22 - o * 1.7; v[i] = o + a * q + (pv + v[Math.min(N, i + 1)] - 2 * o) * .10; pv = o; } h[0] = h[1]; h[N + 1] = h[N]; for (let i = 1; i <= N; i++) h[i] = clamp(h[i] + v[i] * q, -90, 90); h[0] = h[1]; h[N + 1] = h[N]; }
    haze.style.setProperty('--lvl', (L + 6).toFixed(0) + 'px');
  }

  // --- drawing the water ---
  let gl, prog, U = {}, sTex, pTex, two; const buf = new Uint8Array(N * 4), dArr = new Float32Array(MAX * 3);
  const FS = `precision highp float;uniform vec2 R;uniform float dpr,T,L,A,K,nd;uniform vec3 D[${MAX}];uniform sampler2D S,P;uniform vec4 PR;
float ht(float x){vec4 a=texture2D(S,vec2(x/R.x,.5));return a.r;}
float hh(float x){float f=clamp(x/R.x,0.,1.)*${N - 1}.;float i=floor(f);vec4 a=texture2D(S,vec2((i+.5)/${N}.,.5)),b=texture2D(S,vec2((i+1.5)/${N}.,.5));vec2 w=vec2(255.*256.,255.)/65535.;return (mix(dot(a.rg,w),dot(b.rg,w),f-i)-.5)*256.;}
vec2 hash(vec2 p){p=vec2(dot(p,vec2(127.1,311.7)),dot(p,vec2(269.5,183.3)));return fract(sin(p)*43758.5453)*2.-1.;}
float no(vec2 p){vec2 i=floor(p),f=fract(p),u=f*f*(3.-2.*f);return mix(mix(dot(hash(i),f),dot(hash(i+vec2(1,0)),f-vec2(1,0)),u.x),mix(dot(hash(i+vec2(0,1)),f-vec2(0,1)),dot(hash(i+vec2(1,1)),f-vec2(1,1)),u.x),u.y);}
vec3 pict(vec2 q){return texture2D(P,clamp((q-PR.xy)/PR.zw,.002,.998)).rgb;}
float net(vec2 p){p=mod(p,6.2832)-250.;vec2 i=p;float c=1.;for(int n=0;n<4;n++){float t=T*.7*(1.-(3./float(n+1)));i=p+vec2(cos(t-i.x)+sin(t+i.y),sin(t-i.y)+cos(t+i.x));c+=1./length(vec2(p.x/(sin(i.x+t)/.006),p.y/(cos(i.y+t)/.006)));}c/=4.;c=1.17-pow(c,1.4);return min(1.,pow(abs(c),8.));}
void main(){vec2 p=vec2(gl_FragCoord.x,R.y*dpr-gl_FragCoord.y)/dpr;float s=L+hh(p.x),d=p.y-s;vec4 o=vec4(0);
vec3 sh=mix(vec3(.13,.52,.50),vec3(.03,.21,.31),K),dp=mix(vec3(.012,.19,.23),vec3(.0,.025,.06),K);
if(d>-1.){float dd=max(d,0.);vec3 c=mix(sh,dp,1.-exp(-dd/150.));float a=mix(mix(.55,.8,smoothstep(0.,150.,dd)),mix(.72,.985,smoothstep(0.,46.,dd)),A);
float pz=1./(dd+60.);vec2 q=vec2((p.x-R.x*.5)*pz*4.6,4300.*pz);float w=no(q*vec2(1.,1.)+vec2(T*.25,T*.9))+.55*no(q*vec2(2.3,1.9)+vec2(-T*.4,T*1.3));float amp=smoothstep(8.,150.,dd);
if(A>.01){vec2 r=vec2(p.x+w*(5.+dd*.20)*(.3+amp),s-dd*1.15-6.-w*(7.+dd*.32)*(.25+amp));vec3 f=pict(r);float fr=mix(.80,.16,smoothstep(0.,1.,dd/(R.y*.42)));fr=clamp(fr+w*.28*amp,0.,.95);c=mix(c,f,fr*A);float g=smoothstep(.34,.62,w)*amp;c+=f*f*g*.42*A;c*=1.-.22*smoothstep(.1,-.5,w)*amp;}
if(A<.99){float n=net(vec2(p.x,p.y*1.6-L*.0)*.022);c+=vec3(.55,.9,.75)*n*(1.-A)*exp(-dd/95.)*mix(.5,.22,K);}
c+=mix(vec3(.30,.36,.28),vec3(.05,.25,.28),K)*exp(-dd/9.)*.55;float e=smoothstep(-1.,.6,d);float ln=exp(-dd*dd/3.2);c=mix(c,mix(vec3(.93,.98,.93),vec3(.45,.9,.9),K),ln*.85);a=max(a,ln*.9);o=vec4(c*a,a)*e;}
if(nd>0.5){float f=0.;vec2 g=vec2(0);for(int i=0;i<${MAX};i++){if(float(i)>=nd)break;vec2 v=p-D[i].xy;float r=D[i].z,m=dot(v,v)+.5,t=r*r/m;f+=t*t;g+=v*t*t/m;}
if(f>.35&&d<4.){float b=smoothstep(.62,1.05,f);vec2 n=normalize(g+1e-5);float in1=clamp((f-.9)*.22,0.,1.),rim=1.-in1;vec3 bg=A>.01?pict(p-n*rim*46.-vec2(0,20)):mix(sh,vec3(.8,1.,.95),.5);vec3 c=bg*vec3(.60,.90,.88)+sh*.16;c=mix(c,dp*1.6,.34*pow(rim,3.)*max(n.y*.6+.5,0.));float sp=max(dot(n,normalize(vec2(-.45,-.89))),0.);c+=vec3(1.,.98,.9)*(pow(sp,6.)*rim*.75+smoothstep(.93,.99,sp)*smoothstep(.35,.7,rim)*.8);float a=mix(.92,A>.01?.86:.62,in1)*b;o=vec4(c*a,a)+o*(1.-a);}}
gl_FragColor=o;}`;
  function setup() {
    gl = cv.getContext('webgl', { alpha: true, premultipliedAlpha: true, antialias: false, depth: false, powerPreference: 'low-power' }); if (!gl) { two = cv.getContext('2d'); return; }
    const sh = (t, s) => { const o = gl.createShader(t); gl.shaderSource(o, s); gl.compileShader(o); if (!gl.getShaderParameter(o, gl.COMPILE_STATUS) && !gl.isContextLost()) throw new Error(gl.getShaderInfoLog(o)); return o; };
    prog = gl.createProgram(); gl.attachShader(prog, sh(gl.VERTEX_SHADER, 'attribute vec2 a;void main(){gl_Position=vec4(a,0,1);}')); gl.attachShader(prog, sh(gl.FRAGMENT_SHADER, FS)); gl.linkProgram(prog); gl.useProgram(prog);
    gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW); const a = gl.getAttribLocation(prog, 'a'); gl.enableVertexAttribArray(a); gl.vertexAttribPointer(a, 2, gl.FLOAT, false, 0, 0);
    for (const n of ['R', 'dpr', 'T', 'L', 'A', 'K', 'nd', 'D', 'S', 'P', 'PR']) U[n] = gl.getUniformLocation(prog, n);
    const tex = (i, f) => { const t = gl.createTexture(); gl.activeTexture(gl.TEXTURE0 + i); gl.bindTexture(gl.TEXTURE_2D, t); for (const [k, x] of [[gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE], [gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE], [gl.TEXTURE_MIN_FILTER, f], [gl.TEXTURE_MAG_FILTER, f]]) gl.texParameteri(gl.TEXTURE_2D, k, x); return t; };
    sTex = tex(0, gl.NEAREST); pTex = tex(1, gl.LINEAR); gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGB, 1, 1, 0, gl.RGB, gl.UNSIGNED_BYTE, new Uint8Array([240, 201, 154])); gl.uniform1i(U.S, 0); gl.uniform1i(U.P, 1); picture();
  }
  function picture() { if (!gl || !pic.complete || !pic.naturalWidth) return; const c = document.createElement('canvas'); c.width = 1280; c.height = Math.round(1280 * pic.naturalHeight / pic.naturalWidth); c.getContext('2d').drawImage(pic, 0, 0, c.width, c.height); gl.activeTexture(gl.TEXTURE1); gl.bindTexture(gl.TEXTURE_2D, pTex); try { gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGB, gl.RGB, gl.UNSIGNED_BYTE, c); } catch { } }
  function draw() {
    const s = scrollY, A = 1 - ease((s / heroH - .12) / .5), lv = metres(s + L), K = ease((lv - 150) / 330); D.style.setProperty('--k', K.toFixed(2));
    if (two) { two.setTransform(dpr, 0, 0, dpr, 0, 0); two.clearRect(0, 0, W, H); two.fillStyle = K > .5 ? 'rgba(6,40,66,.72)' : `rgba(14,104,108,${mix(.66, .93, A)})`; two.beginPath(); two.moveTo(0, H); for (let x = 0; x <= W; x += 8) two.lineTo(x, surf(x)); two.lineTo(W, H); two.fill(); for (const d of drops) { two.beginPath(); two.arc(d.x, d.y, d.r, 0, 7); two.fill(); } return; }
    for (let i = 0; i < N; i++) { const q = clamp((h[i + 1] + swell(i / (N - 1) * W)) / 256 + .5, 0, 1) * 65535 | 0; buf[i * 4] = q >> 8; buf[i * 4 + 1] = q & 255; buf[i * 4 + 3] = 255; } gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, sTex); gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, N, 1, 0, gl.RGBA, gl.UNSIGNED_BYTE, buf);
    let hi = L - 100; for (let i = 0; i < drops.length; i++) { const d = drops[i]; dArr[i * 3] = d.x; dArr[i * 3 + 1] = d.y; dArr[i * 3 + 2] = d.r; hi = Math.min(hi, d.y - 60); }
    gl.viewport(0, 0, cv.width, cv.height); gl.disable(gl.SCISSOR_TEST); gl.clearColor(0, 0, 0, 0); gl.clear(gl.COLOR_BUFFER_BIT); const hp = clamp(H - hi, 0, H); if (hp <= 0) return; gl.enable(gl.SCISSOR_TEST); gl.scissor(0, 0, cv.width, Math.ceil(hp * dpr));
    gl.uniform2f(U.R, W, H); gl.uniform1f(U.dpr, dpr); gl.uniform1f(U.T, T % 1000); gl.uniform1f(U.L, L); gl.uniform1f(U.A, A); gl.uniform1f(U.K, K); gl.uniform1f(U.nd, drops.length); gl.uniform3fv(U.D, dArr); gl.uniform4f(U.PR, picR[0], picR[1] - s, picR[2], picR[3]); gl.drawArrays(gl.TRIANGLES, 0, 3);
  }

  // --- the tide gauge ---
  const STEPS = [.1, .2, .5, 1, 2, 5, 10, 20, 50], at = $('bar-at');
  function drawGauge() {
    const s = scrollY, key = s.toFixed(1) + L.toFixed(1) + W + H; if (key === lastGauge) return; lastGauge = key; const g = rc, w = gauge, lv = metres(s + L) + P.out * .01, K = ease((lv - 200) / 350); g.setTransform(rul.rd, 0, 0, rul.rd, 0, 0);
    g.fillStyle = '#f1e6cd'; g.fillRect(0, 0, w, H); g.fillStyle = '#0e3b40'; g.fillRect(w - 2, 0, 2, H); g.textAlign = 'right'; g.textBaseline = 'middle'; const big = w > 60 ? 20 : w > 40 ? 16 : 10.5, bw = w * .26; g.font = `800 ${big}px Besley, Georgia, serif`;
    for (let i = 1; i < marks.length; i++) {
      const [a, p] = marks[i - 1], [b, q] = marks[i]; if (b < s || a > s + H || q <= p) continue; const ppm = (b - a) / (q - p), st = STEPS.find(x => x * ppm >= (w > 40 ? 13 : 10)) ?? 50, lab = STEPS.concat([100, 250]).find(x => (q < 10 || x >= 1) && x * ppm >= big * 3.4 && Math.abs(x / st - Math.round(x / st)) < 1e-6) ?? 100;
      for (let k = Math.ceil(p / st - 1e-6); k * st < q - 1e-6; k++) { const m = k * st, y = a + (m - p) * ppm - s; if (y < -40 || y > H + 40) continue; g.fillStyle = '#0e3b40'; if (k % 2 === 0) g.fillRect(w - 2 - bw, y, bw, Math.min(st * ppm, b - s - y)); else g.fillRect(w - 2 - bw * .3, y, bw * .3, Math.min(st * ppm, b - s - y)); const r = m / lab; if (Math.abs(r - Math.round(r)) < 1e-6) { g.fillStyle = '#c8371f'; g.fillText(+m.toFixed(1), w - bw - 7, y, w - bw - 9); g.fillRect(0, y - 1, w - bw - 7 - g.measureText(+m.toFixed(1)).width - 4, 2); } }
    }
    const y0 = marks[0][0] - s; if (y0 > 0) { g.fillStyle = '#0e3b40'; for (let y = y0 - 13, k = 1; y > -13; y -= 13, k++) g.fillRect(w - 2 - (k % 2 ? bw : bw * .3), y, k % 2 ? bw : bw * .3, 13); }
    if (K > 0) { g.fillStyle = `rgba(4,9,18,${K * .62})`; g.fillRect(0, 0, w, H); }
    if (L < H + 20) { g.fillStyle = '#c8371f'; const t = lv < 1 ? lv.toFixed(2) : lv < 100 ? lv.toFixed(1) : Math.round(lv) + ''; g.beginPath(); g.moveTo(0, L - big); g.lineTo(w - 7, L - big); g.lineTo(w, L); g.lineTo(w - 7, L + big); g.lineTo(0, L + big); g.fill(); g.fillStyle = '#fff8ea'; g.textAlign = 'center'; g.font = `800 ${big * (t.length > 4 ? .86 : 1)}px Besley, Georgia, serif`; g.fillText(t, w / 2 - 2, L + 1); }
    let n = STATIONS[0][1]; for (const [d, t] of STATIONS) if (lv >= d) n = t; const line = `${n}, ${lv < 10 ? lv.toFixed(1) : Math.round(lv)} m`; if (at.textContent !== line) at.textContent = line;
  }

  // --- the clock ---
  let raf = 0, last = 0, busy = 0, skip = 0; const wake = () => { busy = performance.now() + 1600; if (!raf && !document.hidden) { last = performance.now(); raf = requestAnimationFrame(tick); } };
  function tick(now) {
    raf = 0; if (document.hidden) return; const idle = now > busy && !P.held && P.act < 0 && !drops.length; if (idle && calm) { return; } if (idle && (skip ^= 1)) { raf = requestAnimationFrame(tick); return; }
    const dt = clamp((now - last) / 1000, .001, .05); last = now; if (!calm) T += dt; else if (P.held || drops.length) T += dt * .5; moveSea(dt); movePail(dt); moveDrops(dt); draw(); drawGauge();
    nudge.classList.toggle('gone', scrollY > heroH * .12); raf = requestAnimationFrame(tick);
  }
  function start() {
    try { setup(); } catch (e) { gl = null; const n = cv.cloneNode(); cv.replaceWith(n); two = null; } measure(); L = heroLine(); const q = home(); P.x = q[0]; P.y = q[1]; wake();
    addEventListener('scroll', wake, { passive: true }); let tm; const re = () => { clearTimeout(tm); tm = setTimeout(() => { measure(); wake(); }, 60); }; addEventListener('resize', re); new ResizeObserver(re).observe(document.body);
    pic.addEventListener('load', () => { measure(); picture(); wake(); }); document.fonts?.ready.then(() => { lastGauge = ''; wake(); }); document.addEventListener('visibilitychange', wake);
    cv.addEventListener('webglcontextlost', e => { e.preventDefault(); gl = null; two = { setTransform() { }, clearRect() { }, beginPath() { }, moveTo() { }, lineTo() { }, fill() { }, arc() { } }; }); cv.addEventListener('webglcontextrestored', () => { two = null; setup(); wake(); });
  }
  start();

  // The button on the plug: high tide. Back to the top, and the water comes with you.
  $('heave').addEventListener('click', () => { scrollTo({ top: 0, behavior: calm ? 'auto' : 'smooth' }); drainTo = 0; pail.focus({ preventScroll: true }); });
})();
