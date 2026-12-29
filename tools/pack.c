// Turns build/models/<name>.bsm (from models/build.sh) into game/Assets/Resources/Models/<name>.bytes, the file World/Kit.cs loads.
// Bakes ambient occlusion corner by corner (rays against the model itself and the ground), cuts up big faces where the shade
// changes inside them, welds, orders for the vertex cache and quantises.   pack <materials.txt> <in dir> <out dir> <name...>
//
// Out, little endian:  "BPK1" u32 nodes, f32[6] min max of the whole model, u32 triangles
//   node: u32 length + name, f32[3] pivot, f32[3] min, f32[3] size (both from the pivot), u32 vertices, u32 indices, u32 bytes per index (2 or 4)
//     vertices, 18 bytes each: u16[3] place in min..size, i16[2] octahedral normal, u8[4] sRGB tint + AO, u8[4] layer roughness metal emission(0-127)/sss(128-255)
//     indices, then padding to a multiple of 4
#define _GNU_SOURCE
#include <fcntl.h>
#include <math.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <sys/stat.h>
#include <time.h>
#include <unistd.h>
#ifdef _OPENMP
#include <omp.h>
#endif
#define RAYS 96
#define MAXN 128
typedef struct { float x, y, z; } V;
static inline V vv(float x, float y, float z) { return (V){x, y, z}; }
static inline V add(V a, V b) { return vv(a.x + b.x, a.y + b.y, a.z + b.z); }
static inline V sub(V a, V b) { return vv(a.x - b.x, a.y - b.y, a.z - b.z); }
static inline V mul(V a, float k) { return vv(a.x * k, a.y * k, a.z * k); }
static inline float dot(V a, V b) { return a.x * b.x + a.y * b.y + a.z * b.z; }
static inline V cross(V a, V b) { return vv(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x); }
static inline float len(V a) { return sqrtf(dot(a, a)); }
static inline V unit(V a) { float l = len(a); return l > 1e-12f ? mul(a, 1 / l) : vv(0, 1, 0); }
static inline float mn(float a, float b) { return a < b ? a : b; }
static inline float mx(float a, float b) { return a > b ? a : b; }
static inline float at(V a, int k) { return k == 0 ? a.x : k == 1 ? a.y : a.z; }

typedef struct { char name[40]; int rgb, layer; float rough, metal, emit, sss; } Mat;
static Mat mats[256]; static int nmats;
typedef struct { V p, n; uint32_t tint, mat; float ao; } Vert;
typedef struct { char name[64]; V pivot; Vert *v; int nv, cv; uint32_t *i; int ni, ci; } Node;

static float lin(int b) { float c = b / 255.f; return c <= .04045f ? c / 12.92f : powf((c + .055f) / 1.055f, 2.4f); }
static int srgb(float c) { c = c <= .0031308f ? c * 12.92f : 1.055f * powf(c, 1 / 2.4f) - .055f; int k = (int)(c * 255 + .5f); return k < 0 ? 0 : k > 255 ? 255 : k; }
static float L[256];

static void read_mats(const char *path) {
  FILE *f = fopen(path, "r"); if (!f) { fprintf(stderr, "no %s\n", path); exit(2); }
  char line[400]; while (fgets(line, sizeof line, f)) { Mat m; memset(&m, 0, sizeof m); if (line[0] == '#') continue; if (sscanf(line, "%39s %x %d %f %f %f %f", m.name, (unsigned *)&m.rgb, &m.layer, &m.rough, &m.metal, &m.emit, &m.sss) == 7 && nmats < 256) mats[nmats++] = m; }
  fclose(f);
}

// ------------------------------------------------------------------ rays
typedef struct { V a, e1, e2; } Tri;
typedef struct { V lo, hi; int left, n; } Box;   // n > 0: leaf, `left` is the first triangle
typedef struct { Tri *t; int nt; Box *b; int nb; } Bvh;
static void bvh_split(Bvh *h, V *cen, int node, int depth) {
  Box *b = &h->b[node]; int s = b->left, n = b->n; V lo = vv(1e9, 1e9, 1e9), hi = vv(-1e9, -1e9, -1e9), cl = lo, ch = hi;
  for (int i = s; i < s + n; i++) {
    V p[3] = {h->t[i].a, add(h->t[i].a, h->t[i].e1), add(h->t[i].a, h->t[i].e2)};
    for (int k = 0; k < 3; k++) { lo = vv(mn(lo.x, p[k].x), mn(lo.y, p[k].y), mn(lo.z, p[k].z)); hi = vv(mx(hi.x, p[k].x), mx(hi.y, p[k].y), mx(hi.z, p[k].z)); }
    cl = vv(mn(cl.x, cen[i].x), mn(cl.y, cen[i].y), mn(cl.z, cen[i].z)); ch = vv(mx(ch.x, cen[i].x), mx(ch.y, cen[i].y), mx(ch.z, cen[i].z));
  }
  b->lo = lo; b->hi = hi; if (n <= 4 || depth > 40) return;
  // Binned surface area heuristic.
  int ba = -1, bs = 0; float best = 1e30f;
  for (int a = 0; a < 3; a++) {
    float l = at(cl, a), w = at(ch, a) - l; if (w < 1e-7f) continue; enum { BN = 12 }; int c[BN] = {0}; V blo[BN], bhi[BN]; for (int k = 0; k < BN; k++) { blo[k] = vv(1e9, 1e9, 1e9); bhi[k] = vv(-1e9, -1e9, -1e9); }
    for (int i = s; i < s + n; i++) { int k = (int)((at(cen[i], a) - l) / w * BN); if (k > BN - 1) k = BN - 1; c[k]++; V p[3] = {h->t[i].a, add(h->t[i].a, h->t[i].e1), add(h->t[i].a, h->t[i].e2)}; for (int q = 0; q < 3; q++) { blo[k] = vv(mn(blo[k].x, p[q].x), mn(blo[k].y, p[q].y), mn(blo[k].z, p[q].z)); bhi[k] = vv(mx(bhi[k].x, p[q].x), mx(bhi[k].y, p[q].y), mx(bhi[k].z, p[q].z)); } }
    for (int k = 1; k < BN; k++) { V l1 = vv(1e9, 1e9, 1e9), h1 = vv(-1e9, -1e9, -1e9), l2 = l1, h2 = h1; int n1 = 0, n2 = 0;
      for (int q = 0; q < BN; q++) { if (!c[q]) continue; V *ll = q < k ? &l1 : &l2, *hh = q < k ? &h1 : &h2; if (q < k) n1 += c[q]; else n2 += c[q]; *ll = vv(mn(ll->x, blo[q].x), mn(ll->y, blo[q].y), mn(ll->z, blo[q].z)); *hh = vv(mx(hh->x, bhi[q].x), mx(hh->y, bhi[q].y), mx(hh->z, bhi[q].z)); }
      if (!n1 || !n2) continue; V d1 = sub(h1, l1), d2 = sub(h2, l2); float cost = n1 * (d1.x * d1.y + d1.y * d1.z + d1.z * d1.x) + n2 * (d2.x * d2.y + d2.y * d2.z + d2.z * d2.x); if (cost < best) { best = cost; ba = a; bs = k; } }
  }
  if (ba < 0) return;
  float l = at(cl, ba), w = at(ch, ba) - l; int i = s, j = s + n - 1;
  while (i <= j) { int k = (int)((at(cen[i], ba) - l) / w * 12); if (k > 11) k = 11; if (k < bs) i++; else { Tri t = h->t[i]; h->t[i] = h->t[j]; h->t[j] = t; V c = cen[i]; cen[i] = cen[j]; cen[j] = c; j--; } }
  int m = i - s; if (m == 0 || m == n) return; int c = h->nb; h->nb += 2; h->b[c].left = s; h->b[c].n = m; h->b[c + 1].left = s + m; h->b[c + 1].n = n - m; b->left = c; b->n = 0;
  bvh_split(h, cen, c, depth + 1); bvh_split(h, cen, c + 1, depth + 1);
}
static Bvh bvh_make(Node *nd, int nn) {
  Bvh h = {0}; int n = 0; for (int k = 0; k < nn; k++) n += nd[k].ni / 3; h.t = malloc(sizeof(Tri) * (n + 1)); V *c = malloc(sizeof(V) * (n + 1));
  for (int k = 0; k < nn; k++) for (int i = 0; i + 2 < nd[k].ni; i += 3) { V a = nd[k].v[nd[k].i[i]].p, b = nd[k].v[nd[k].i[i + 1]].p, d = nd[k].v[nd[k].i[i + 2]].p; h.t[h.nt] = (Tri){a, sub(b, a), sub(d, a)}; c[h.nt++] = mul(add(a, add(b, d)), 1 / 3.f); }
  h.b = malloc(sizeof(Box) * (2 * n + 4)); h.nb = 1; h.b[0].left = 0; h.b[0].n = h.nt; if (h.nt) bvh_split(&h, c, 0, 0); free(c); return h;
}
// Nearest hit within `far` (or far). *back: was it the inside of a face.
static float hit(const Bvh *h, V o, V d, float far, int *back) {
  V inv = vv(1 / (fabsf(d.x) < 1e-9f ? 1e-9f : d.x), 1 / (fabsf(d.y) < 1e-9f ? 1e-9f : d.y), 1 / (fabsf(d.z) < 1e-9f ? 1e-9f : d.z)); int st[96], sp = 0; st[sp++] = 0; float best = far; *back = 0;
  while (sp) {
    const Box *b = &h->b[st[--sp]]; float x0 = (b->lo.x - o.x) * inv.x, x1 = (b->hi.x - o.x) * inv.x, y0 = (b->lo.y - o.y) * inv.y, y1 = (b->hi.y - o.y) * inv.y, z0 = (b->lo.z - o.z) * inv.z, z1 = (b->hi.z - o.z) * inv.z;
    float t0 = mx(mx(mn(x0, x1), mn(y0, y1)), mx(mn(z0, z1), 0)), t1 = mn(mn(mx(x0, x1), mx(y0, y1)), mn(mx(z0, z1), best)); if (t0 > t1) continue;
    if (!b->n) { if (sp < 94) { st[sp++] = b->left; st[sp++] = b->left + 1; } continue; }
    for (int i = b->left; i < b->left + b->n; i++) { const Tri *t = &h->t[i]; V p = cross(d, t->e2); float det = dot(t->e1, p); if (fabsf(det) < 1e-14f) continue; float id = 1 / det; V s = sub(o, t->a); float u = dot(s, p) * id; if (u < 0 || u > 1) continue; V q = cross(s, t->e1); float v = dot(d, q) * id; if (v < 0 || u + v > 1) continue; float r = dot(t->e2, q) * id; if (r > 1e-5f && r < best) { best = r; *back = det < 0; } }
  }
  return best;
}
static V rays[RAYS], few[32];   // the short list only decides where to cut
static void make_rays(V *o, int n) { for (int i = 0; i < n; i++) { float u = (i + .5f) / n, a = i * 2.39996323f, r = sqrtf(u); o[i] = vv(r * cosf(a), r * sinf(a), sqrtf(1 - u)); } }
// How open the sky is over a point: 1 open, 0 shut in; -1 when the point sits inside something.
static float shade(const Bvh *h, V p, V n, float far, float eps, float ground, float gw, int nr) {
  const V *rs = nr == RAYS ? rays : few; V t = fabsf(n.y) < .9f ? unit(cross(n, vv(0, 1, 0))) : unit(cross(n, vv(1, 0, 0))), b = cross(n, t); uint32_t s = (uint32_t)(int)(p.x * 7919.f) * 73856093u ^ (uint32_t)(int)(p.y * 7919.f) * 19349663u ^ (uint32_t)(int)(p.z * 7919.f) * 83492791u; float a = (s % 1024) / 1024.f * 6.2831853f, ca = cosf(a), sa = sinf(a);
  V o = add(p, mul(n, eps)); float sum = 0; int in = 0;
  for (int i = 0; i < nr; i++) {
    V q = rs[i]; float x = q.x * ca - q.y * sa, y = q.x * sa + q.y * ca; V d = add(add(mul(t, x), mul(b, y)), mul(n, q.z)); int back; float r = hit(h, o, d, far, &back); if (back && r < far) { in++; }
    float occ = r < far ? 1 - (r / far) * (r / far) : 0;
    if (gw > 0 && d.y < -1e-4f && p.y > ground - eps) { float g = (ground - o.y) / d.y; if (g < 0) g = 0; if (g < far) occ = mx(occ, gw * (1 - (g / far) * (g / far))); }
    sum += occ;
  }
  if (in > nr * 6 / 10) return -1; return 1 - sum / nr;
}

// ------------------------------------------------------------------ meshes
static int push_v(Node *n, Vert v) { if (n->nv == n->cv) { n->cv = n->cv ? n->cv * 2 : 1024; n->v = realloc(n->v, sizeof(Vert) * n->cv); } n->v[n->nv] = v; return n->nv++; }
static void push_i(Node *n, uint32_t i) { if (n->ni == n->ci) { n->ci = n->ci ? n->ci * 2 : 4096; n->i = realloc(n->i, 4 * n->ci); } n->i[n->ni++] = i; }
static uint64_t mix(uint64_t h, uint64_t k) { h ^= k + 0x9E3779B97F4A7C15ull + (h << 6) + (h >> 2); return h * 0xFF51AFD7ED558CCDull; }
static int ri(float x, float k) { return (int)lrintf(x * k); }
static void weld(Node *n, float q) {
  int cap = 16; while (cap < n->nv * 2) cap *= 2; int *tab = malloc(4 * cap), *map = malloc(4 * (n->nv + 1)); memset(tab, 255, 4 * cap); int out = 0;
  for (int i = 0; i < n->nv; i++) {
    Vert v = n->v[i]; uint64_t h = 1; int px = ri(v.p.x, q), py = ri(v.p.y, q), pz = ri(v.p.z, q), nx = ri(v.n.x, 200), ny = ri(v.n.y, 200), nz = ri(v.n.z, 200);
    h = mix(h, (uint32_t)px); h = mix(h, (uint32_t)py); h = mix(h, (uint32_t)pz); h = mix(h, (uint32_t)(nx * 1000003 + ny * 1009 + nz)); h = mix(h, v.tint); h = mix(h, v.mat); int k = (int)(h >> 20) & (cap - 1);
    for (;;) { int j = tab[k]; if (j < 0) { tab[k] = out; n->v[out] = v; map[i] = out++; break; } Vert *w = &n->v[j]; if (ri(w->p.x, q) == px && ri(w->p.y, q) == py && ri(w->p.z, q) == pz && ri(w->n.x, 200) == nx && ri(w->n.y, 200) == ny && ri(w->n.z, 200) == nz && w->tint == v.tint && w->mat == v.mat) { map[i] = j; break; } k = (k + 1) & (cap - 1); }
  }
  n->nv = out; int o = 0; for (int i = 0; i + 2 < n->ni; i += 3) { uint32_t a = map[n->i[i]], b = map[n->i[i + 1]], c = map[n->i[i + 2]]; if (a == b || b == c || c == a) continue; n->i[o++] = a; n->i[o++] = b; n->i[o++] = c; } n->ni = o; free(tab); free(map);
}
typedef struct { uint64_t k; int n; float s; } Cell;
static uint64_t place_key(V p, float q) { uint64_t h = 7; h = mix(h, (uint32_t)ri(p.x, q)); h = mix(h, (uint32_t)ri(p.y, q)); return mix(h, (uint32_t)ri(p.z, q)); }
// Points inside other parts take their neighbours' shade; then everything is evened out a little along the edges.
static void smooth(Node *n) {
  float *s = malloc(4 * (n->nv + 1)), *w = malloc(4 * (n->nv + 1));
  for (int pass = 0; pass < 8; pass++) {
    int bad = 0; memset(s, 0, 4 * n->nv); memset(w, 0, 4 * n->nv);
    for (int i = 0; i + 2 < n->ni; i += 3) for (int k = 0; k < 3; k++) { int a = n->i[i + k], b = n->i[i + (k + 1) % 3]; for (int r = 0; r < 2; r++) { if (n->v[b].ao >= 0) { float d = mx(.05f, dot(n->v[a].n, n->v[b].n)); s[a] += n->v[b].ao * d; w[a] += d; } int t = a; a = b; b = t; } }
    for (int i = 0; i < n->nv; i++) { if (n->v[i].ao < 0) { if (w[i] > 0) n->v[i].ao = s[i] / w[i] * .8f; else bad++; } else if (pass < 1 && w[i] > 0) n->v[i].ao = n->v[i].ao * .7f + s[i] / w[i] * .3f; }
    if (!bad && pass) break;
  }
  for (int i = 0; i < n->nv; i++) if (n->v[i].ao < 0) n->v[i].ao = .35f; free(s); free(w);
}
// Cuts faces along long edges whose middle is shaded differently from what their ends suggest. An edge is cut on both of its sides or not at all.
static int refine(Node *n, const Bvh *h, float far, float eps, float ground, float gw, float longest, float q, int room) {
  int ne = n->ni; float *mid = malloc(4 * (ne + 1));
#pragma omp parallel for schedule(dynamic, 64)
  for (int e = 0; e < ne; e++) { int t = e / 3 * 3, a = n->i[e], b = n->i[t + (e - t + 1) % 3]; Vert *A = &n->v[a], *B = &n->v[b]; mid[e] = -2; if (len(sub(A->p, B->p)) < longest) continue; float m = shade(h, mul(add(A->p, B->p), .5f), unit(add(A->n, B->n)), far, eps, ground, gw, 32); float g = (mx(A->ao, 0) + mx(B->ao, 0)) * .5f; if (m >= 0 && fabsf(m - g) > .11f) mid[e] = m; }
  int cap = 16; while (cap < ne * 2) cap *= 2; uint64_t *cut = calloc(cap, 8); int cuts = 0;
  for (int e = 0; e < ne; e++) if (mid[e] >= 0) { int t = e / 3 * 3; uint64_t k = place_key(mul(add(n->v[n->i[e]].p, n->v[n->i[t + (e - t + 1) % 3]].p), .5f), q) | 1; int j = (int)(k >> 20) & (cap - 1); while (cut[j] && cut[j] != k) j = (j + 1) & (cap - 1); if (!cut[j]) { cut[j] = k; cuts++; } }
  int done = 0; if (cuts && cuts < room) {
    uint32_t *old = n->i; n->i = 0; n->ni = n->ci = 0;
    for (int t = 0; t + 2 < ne; t += 3) {
      uint32_t c[3] = {old[t], old[t + 1], old[t + 2]}; int m[3], k = 0;
      for (int e = 0; e < 3; e++) { Vert A = n->v[c[e]], B = n->v[c[(e + 1) % 3]]; m[e] = -1; V p = mul(add(A.p, B.p), .5f); uint64_t key = place_key(p, q) | 1; int j = (int)(key >> 20) & (cap - 1); while (cut[j] && cut[j] != key) j = (j + 1) & (cap - 1); if (!cut[j] || len(sub(A.p, B.p)) < longest) continue;
        Vert v = A; v.p = p; v.n = unit(add(A.n, B.n)); v.ao = -3; uint32_t x = 0; for (int s = 0; s < 32; s += 8) x |= ((((A.tint >> s) & 255) + ((B.tint >> s) & 255)) / 2) << s; v.tint = x; m[e] = push_v(n, v); k++; }
#define T(a, b, c) (push_i(n, a), push_i(n, b), push_i(n, c))
      if (k == 0) T(c[0], c[1], c[2]); else if (k == 3) { T(c[0], m[0], m[2]); T(m[0], c[1], m[1]); T(m[2], m[1], c[2]); T(m[0], m[1], m[2]); }
      else if (k == 1) { int e = m[0] >= 0 ? 0 : m[1] >= 0 ? 1 : 2; T(c[e], m[e], c[(e + 2) % 3]); T(m[e], c[(e + 1) % 3], c[(e + 2) % 3]); }
      else { int e = m[0] < 0 ? 0 : m[1] < 0 ? 1 : 2, f = (e + 1) % 3, g = (e + 2) % 3; T(c[e], c[f], m[f]); T(c[e], m[f], m[g]); T(m[g], m[f], c[g]); }
#undef T
      done += k;
    }
    free(old);
#pragma omp parallel for schedule(dynamic, 64)
    for (int i = 0; i < n->nv; i++) if (n->v[i].ao == -3) n->v[i].ao = shade(h, n->v[i].p, n->v[i].n, far, eps, ground, gw, RAYS);
  }
  free(mid); free(cut); return done;
}
// Tom Forsyth's order: triangles whose corners were just used come first.
static float score(int pos, int left) { if (!left) return -1; float s = 0; if (pos >= 0) s = pos < 3 ? .75f : powf(1 - (pos - 3) / 29.f, 1.5f); return s + 2 / sqrtf(left); }
static void order(Node *n) {
  int nt = n->ni / 3; if (!nt) return; int *cnt = calloc(n->nv + 1, 4), *off = malloc(4 * (n->nv + 2)), *left, *adj = malloc(4 * (n->ni + 1)); for (int i = 0; i < n->ni; i++) cnt[n->i[i]]++; off[0] = 0; for (int i = 0; i < n->nv; i++) off[i + 1] = off[i] + cnt[i]; left = malloc(4 * (n->nv + 1)); memset(left, 0, 4 * n->nv); for (int i = 0; i < n->ni; i++) { int v = n->i[i]; adj[off[v] + left[v]++] = i / 3; }
  int *pos = malloc(4 * (n->nv + 1)); memset(pos, 255, 4 * n->nv); float *vs = malloc(4 * (n->nv + 1)); for (int i = 0; i < n->nv; i++) vs[i] = score(-1, left[i]); char *used = calloc(nt, 1); uint32_t *out = malloc(4 * n->ni); int o = 0, scan = 0, cache[35], nc = 0, best = 0;
  while (o < n->ni) {
    if (best < 0) { while (scan < nt && used[scan]) scan++; best = scan; }
    used[best] = 1; int nw[35], k = 0; for (int c = 0; c < 3; c++) { int v = n->i[best * 3 + c]; out[o++] = v; nw[k++] = v; int *a = adj + off[v]; for (int j = 0; j < left[v]; j++) if (a[j] == best) { a[j] = a[left[v] - 1]; break; } left[v]--; }
    for (int j = 0; j < nc && k < 35; j++) if (cache[j] != nw[0] && cache[j] != nw[1] && cache[j] != nw[2]) nw[k++] = cache[j];
    for (int j = 0; j < k; j++) { pos[nw[j]] = j < 32 ? j : -1; vs[nw[j]] = score(pos[nw[j]], left[nw[j]]); } nc = k < 32 ? k : 32; memcpy(cache, nw, 4 * nc);
    best = -1; float bs = -1; for (int j = 0; j < nc; j++) { int v = cache[j]; for (int q = 0; q < left[v]; q++) { int t = adj[off[v] + q]; float s = vs[n->i[t * 3]] + vs[n->i[t * 3 + 1]] + vs[n->i[t * 3 + 2]]; if (s > bs) { bs = s; best = t; } } }
  }
  free(n->i); n->i = out; n->ci = n->ni; int *map = malloc(4 * (n->nv + 1)); memset(map, 255, 4 * n->nv); Vert *nv = malloc(sizeof(Vert) * (n->nv + 1)); int c = 0; for (int i = 0; i < n->ni; i++) { int v = out[i]; if (map[v] < 0) { map[v] = c; nv[c++] = n->v[v]; } out[i] = map[v]; } free(n->v); n->v = nv; n->nv = n->cv = c;
  free(map); free(cnt); free(off); free(left); free(adj); free(pos); free(vs); free(used);
}

typedef struct { uint8_t *b; size_t n, c; } Buf;
static void put(Buf *b, const void *p, size_t n) { if (b->n + n > b->c) { b->c = (b->c + n) * 2; b->b = realloc(b->b, b->c); } memcpy(b->b + b->n, p, n); b->n += n; }
static void put_u(Buf *b, uint32_t u) { put(b, &u, 4); }
static void put_v(Buf *b, V v) { put(b, &v, 12); }
static void oct(V n, int16_t o[2]) { float s = fabsf(n.x) + fabsf(n.y) + fabsf(n.z); float x = n.x / s, y = n.y / s; if (n.z < 0) { float a = (1 - fabsf(y)) * (x < 0 ? -1 : 1), b = (1 - fabsf(x)) * (y < 0 ? -1 : 1); x = a; y = b; } o[0] = (int16_t)lrintf(x * 32767); o[1] = (int16_t)lrintf(y * 32767); }

static _Thread_local const uint8_t *R, *E; static _Thread_local int torn;
static uint32_t gu(void) { uint32_t u = 0; if (R + 4 > E) { torn = 1; return 0; } memcpy(&u, R, 4); R += 4; return u; }
static float gf(void) { uint32_t u = gu(); float f; memcpy(&f, &u, 4); return f; }
static void gs(char *o, int cap) { uint32_t n = gu(); if (R + n > E) { torn = 1; o[0] = 0; return; } int k = n < (uint32_t)cap - 1 ? (int)n : cap - 1; memcpy(o, R, k); o[k] = 0; R += n; }

static int pack(const char *name, const char *in, const char *outdir) {
  struct timespec when[2]; clock_gettime(CLOCK_REALTIME, &when[0]); when[1] = when[0];   // the packed file is dated by when the model was read, so a model written meanwhile is packed again
  char path[1024]; snprintf(path, sizeof path, "%s/%s.bsm", in, name); FILE *f = fopen(path, "rb"); if (!f) { printf("%-22s no such file %s\n", name, path); return 1; }
  fseek(f, 0, SEEK_END); long sz = ftell(f); rewind(f); uint8_t *raw = malloc(sz + 1); if (fread(raw, 1, sz, f) != (size_t)sz) { fclose(f); return 1; } fclose(f); R = raw; E = raw + sz; torn = 0;
  char s[64], m[64]; gs(s, 64); if (strcmp(s, "BSM3")) { printf("%-22s not BSM3\n", name); free(raw); return 1; }
  Node nd[MAXN]; memset(nd, 0, sizeof nd); int nn = 0; char pn[MAXN][64]; V pp[MAXN]; int np = gu(); if (np > MAXN) np = MAXN; for (int i = 0; i < np; i++) { gs(pn[i], 64); pp[i].x = gf(); pp[i].y = gf(); pp[i].z = gf(); }
  int parts = gu(), flipped = 0, broken = 0; char note[400] = ""; V lo = vv(1e9, 1e9, 1e9), hi = vv(-1e9, -1e9, -1e9);
  for (int p = 0; p < parts && !torn; p++) {
    gs(s, 64); gs(m, 64); int k = 0; while (k < nn && strcmp(nd[k].name, s)) k++; if (k == nn) { if (nn == MAXN) break; strcpy(nd[nn++].name, s); for (int i = 0; i < np; i++) if (!strcmp(pn[i], s)) nd[k].pivot = pp[i]; }
    Mat mt = {"?", 0xFF00FF, 0, .6f, 0, 0, 0}; int ok = 0; for (int i = 0; i < nmats; i++) if (!strcmp(mats[i].name, m)) { mt = mats[i]; ok = 1; } if (!ok && strlen(note) < 300) { strcat(note, "  UNKNOWN MATERIAL "); strcat(note, m); }
    uint32_t mat = (uint32_t)mt.layer | (uint32_t)(mt.rough * 255 + .5f) << 8 | (uint32_t)(mt.metal * 255 + .5f) << 16 | (uint32_t)(mt.emit > 0 ? (int)(mt.emit * 127 + .5f) : mt.sss > 0 ? 128 + (int)(mt.sss * 127 + .5f) : 0) << 24;
    Node *n = &nd[k]; int base = n->nv; uint32_t nv = gu(); if ((size_t)(E - R) < (size_t)nv * 28) { torn = 1; break; }
    for (uint32_t i = 0; i < nv; i++) {
      Vert v; v.p.x = gf(); v.p.y = gf(); v.p.z = gf(); v.n.x = gf(); v.n.y = gf(); v.n.z = gf(); uint32_t d = gu(); float t = (d >> 24) / 255.f; if (!isfinite(v.p.x + v.p.y + v.p.z)) { v.p = vv(0, 0, 0); broken++; } if (!isfinite(v.n.x + v.n.y + v.n.z)) v.n = vv(0, 1, 0); v.n = unit(v.n);
      int c[3]; for (int q = 0; q < 3; q++) { int sh = 16 - 8 * q; c[q] = srgb(L[(mt.rgb >> sh) & 255] * (1 - t) + L[(d >> sh) & 255] * t); } v.tint = c[0] | c[1] << 8 | c[2] << 16; v.mat = mat; v.ao = 1; push_v(n, v);
      lo = vv(mn(lo.x, v.p.x), mn(lo.y, v.p.y), mn(lo.z, v.p.z)); hi = vv(mx(hi.x, v.p.x), mx(hi.y, v.p.y), mx(hi.z, v.p.z));
    }
    uint32_t ni = gu(); for (uint32_t i = 0; i + 2 < ni && !torn; i += 3) { uint32_t a = gu(), b = gu(), c = gu(); if (a >= nv || b >= nv || c >= nv) { broken++; continue; } Vert *A = &n->v[base + a], *B = &n->v[base + b], *C = &n->v[base + c]; V g = cross(sub(B->p, A->p), sub(C->p, A->p)); if (dot(g, g) < 1e-18f) continue; if (dot(g, add(A->n, add(B->n, C->n))) < 0) { uint32_t t = b; b = c; c = t; flipped++; } push_i(n, base + a); push_i(n, base + b); push_i(n, base + c); }
  }
  free(raw); if (torn) { printf("%-22s file is cut short, left alone\n", name); return 1; }
  int full = 0; for (int k = 0; k < nn; k++) full += nd[k].ni; snprintf(path, sizeof path, "%s/%s.bytes", outdir, name); if (!full) { unlink(path); printf("%-22s is empty: the game takes it for missing\n", name); return 0; }
  V size = sub(hi, lo); float big = len(size), far = mn(big * .25f, 6), eps = mx(big * 2e-4f, 5e-4f), q = 1 / mx(big * 2e-6f, 1e-6f); if (q > 2e9f / mx(big, 1e-3f)) q = 2e9f / mx(big, 1e-3f); int before = 0, after = 0;
  // The ground shades whatever stands on it: not fish, birds and things that hang.
  float ground = 0, gw = 0; if (fabsf(lo.y) < big * .03f) { ground = lo.y; gw = .75f; } else if (lo.y < -2 && hi.y > 2) gw = .5f;
  for (int k = 0; k < nn; k++) { weld(&nd[k], q); before += nd[k].ni / 3; }
  Bvh h = bvh_make(nd, nn);
  for (int k = 0; k < nn; k++) {
    Node *n = &nd[k];
#pragma omp parallel for schedule(dynamic, 64)
    for (int i = 0; i < n->nv; i++) n->v[i].ao = shade(&h, n->v[i].p, n->v[i].n, far, eps, ground, gw, RAYS);
    if (before < 60000 && !strstr(name, "_far")) { float lg = mx(big * .045f, .06f); int room = before / 4; for (int pass = 0; pass < 3; pass++) { int d = refine(n, &h, far, eps, ground, gw, lg, q, room); room -= d; if (!d || room <= 0) break; } }
    smooth(n); weld(n, q); order(n); after += n->ni / 3;
  }
  Buf b = {0}; put(&b, "BPK2", 4); put_u(&b, nn); put_v(&b, lo); put_v(&b, hi); put_u(&b, after); int verts = 0; float aosum = 0;
  for (int k = 0; k < nn; k++) {
    Node *n = &nd[k]; V l = vv(1e9, 1e9, 1e9), g = vv(-1e9, -1e9, -1e9); for (int i = 0; i < n->nv; i++) { V p = n->v[i].p = sub(n->v[i].p, n->pivot); l = vv(mn(l.x, p.x), mn(l.y, p.y), mn(l.z, p.z)); g = vv(mx(g.x, p.x), mx(g.y, p.y), mx(g.z, p.z)); } if (!n->nv) l = g = vv(0, 0, 0); V z = sub(g, l); verts += n->nv;
    int nl = (int)strlen(n->name); put_u(&b, nl); put(&b, n->name, nl); put_v(&b, n->pivot); put_v(&b, l); put_v(&b, z); put_u(&b, n->nv); put_u(&b, n->ni);
    // BPK2: corners in the order the triangles first use them, every number as the difference to the one before, low and high bytes apart. Compresses to half of plain numbers.
    float side = mx(z.x, mx(z.y, z.z)), cell = mx(side / 8192, .0004f); int grid[3]; for (int a = 0; a < 3; a++) { float l3 = a == 0 ? z.x : a == 1 ? z.y : z.z; grid[a] = (int)(l3 / cell + .5f); if (grid[a] < 1) grid[a] = 1; if (grid[a] > 65535) grid[a] = 65535; put_u(&b, grid[a]); }
    { int *to = malloc(sizeof(int) * (n->nv + 1)), *from = malloc(sizeof(int) * (n->nv + 1)), c = 0; for (int i = 0; i < n->nv; i++) to[i] = -1; for (int i = 0; i < n->ni; i++) if (to[n->i[i]] < 0) { from[c] = n->i[i]; to[n->i[i]] = c++; } for (int i = 0; i < n->nv; i++) if (to[i] < 0) { from[c] = i; to[i] = c++; }
      int nv = n->nv, ni = n->ni; uint8_t *o = calloc(1, (size_t)nv * 18 + (size_t)ni * 3 + 1); uint16_t was[5] = {0}; uint32_t t0 = 0, m0 = 0;
      for (int i = 0; i < nv; i++) { Vert *v = &n->v[from[i]]; int16_t oc[2]; oct(v->n, oc); uint16_t w[5] = {(uint16_t)lrintf(z.x > 0 ? (v->p.x - l.x) / z.x * grid[0] : 0), (uint16_t)lrintf(z.y > 0 ? (v->p.y - l.y) / z.y * grid[1] : 0), (uint16_t)lrintf(z.z > 0 ? (v->p.z - l.z) / z.z * grid[2] : 0), (uint16_t)(int16_t)lrintf(oc[0] / 32767.f * 255), (uint16_t)(int16_t)lrintf(oc[1] / 32767.f * 255)};
        for (int a = 0; a < 5; a++) { int16_t d = (int16_t)(uint16_t)(w[a] - was[a]); uint16_t zz = (uint16_t)(((uint16_t)d << 1) ^ (uint16_t)(d >> 15)); was[a] = w[a]; o[(size_t)nv * 2 * a + i] = zz & 255; o[(size_t)nv * (2 * a + 1) + i] = zz >> 8; }
        float ao = v->ao < 0 ? 0 : v->ao > 1 ? 1 : v->ao; aosum += ao; uint32_t t = v->tint | (uint32_t)(ao * 255 + .5f) << 24, m = v->mat;
        for (int a = 0; a < 8; a++) { uint32_t x = a < 4 ? t : m, y = a < 4 ? t0 : m0; int sh = 8 * (a & 3); int8_t d = (int8_t)(uint8_t)(((x >> sh) & 255) - ((y >> sh) & 255)); o[(size_t)nv * (10 + a) + i] = (uint8_t)(((uint8_t)d << 1) ^ (uint8_t)(d >> 7)); } t0 = t; m0 = m; }
      int top = 0; uint8_t *x = o + (size_t)nv * 18; for (int i = 0; i < ni; i++) { int k2 = to[n->i[i]], d = top - k2; if (k2 == top) top++; x[i] = d & 255; x[(size_t)ni + i] = (d >> 8) & 255; x[(size_t)ni * 2 + i] = (d >> 16) & 255; }
      put(&b, o, (size_t)nv * 18 + (size_t)ni * 3); free(o); free(to); free(from); } while (b.n & 3) put(&b, "", 1); free(n->v); free(n->i);
  }
  free(h.t); free(h.b); if (broken) sprintf(note + strlen(note), "  %d BROKEN corners", broken); if (flipped > before / 20) sprintf(note + strlen(note), "  %d faces were inside out (turned)", flipped);
  // An unchanged file is left alone, so Unity does not import it again.
  snprintf(path, sizeof path, "%s/%s.bytes", outdir, name); int same = 0; f = fopen(path, "rb"); if (f) { fseek(f, 0, SEEK_END); if ((size_t)ftell(f) == b.n) { rewind(f); uint8_t *o = malloc(b.n); same = fread(o, 1, b.n, f) == b.n && !memcmp(o, b.b, b.n); free(o); } fclose(f); }
  if (!same) { char tmp[1100]; snprintf(tmp, sizeof tmp, "%s/.%s.new", outdir, name); f = fopen(tmp, "wb"); if (!f || fwrite(b.b, 1, b.n, f) != b.n) { printf("%-22s could not be written\n", name); return 1; } fclose(f); rename(tmp, path); }
  utimensat(AT_FDCWD, path, when, 0);
  printf("%-22s %6d triangles (%d drawn) %6d corners %2d nodes  %6.1f x %6.1f x %6.1f m  shade %.2f  %5zu KB%s%s\n", name, after, before, verts, nn, size.x, size.y, size.z, verts ? aosum / verts : 0, b.n / 1024, same ? "  (same)" : "", note); fflush(stdout); free(b.b); return 0;
}
int main(int c, char **a) { if (c < 5) { fprintf(stderr, "pack <materials.txt> <in dir> <out dir> <name...>\n"); return 2; } for (int i = 0; i < 256; i++) L[i] = lin(i); make_rays(rays, RAYS); make_rays(few, 32); read_mats(a[1]); int bad = 0;
  // Many models: one per thread. A few: all threads on each.
#pragma omp parallel for schedule(dynamic, 1) reduction(| : bad) if (c > 12)
  for (int i = 4; i < c; i++) bad |= pack(a[i], a[2], a[3]);
  return bad; }
