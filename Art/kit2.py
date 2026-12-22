"""Second modelling kit: everything the later chapters need on top of kit.py and gothic.py.

Rig is a Model whose parts belong to groups. Occlusion is worked out once over the whole object, then each
group is written to its own .bin so it can wear its own material or be shown and hidden:
  group 'a' -> <name>.bin, any other group g -> <name>_<g>.bin (plus the usual _Lite files).
After modelling, whole-object passes can run in this order:
  carve(field)  cuts every plate where field < 0 and gives the cut a real, thick edge
  paint(field)  hands the surface where field > 0 to another material id, with a crisp boundary
  stain(...)    heat, soot, tone or wear by position
Fields are functions of (points, normals) that behave roughly like a signed distance.
"""
import functools
from gothic import *
import kit
RIGHT, FORE = V(1, 0, 0), V(0, 0, 1)
SQ = np.array([(-.5, -.5), (.5, -.5), (.5, .5), (-.5, .5)])
RIB = np.array([(-.5, -.5), (.5, -.5), (.34, .5), (-.34, .5)])
CHAN = np.array([(-.5, -.5), (.5, -.5), (.5, .5), (.3, .5), (.3, -.2), (-.3, -.2), (-.3, .5), (-.5, .5)])


# -- noise ------------------------------------------------------------------
def _h(i, s):
    x = (i[..., 0] * 374761393 + i[..., 1] * 668265263 + i[..., 2] * 2147483647 + s * 1274126177) & 0xffffffff
    x = ((x ^ (x >> 13)) * 1274126177) & 0xffffffff; return ((x ^ (x >> 16)) & 0xffff) / 65535.


def noise3(p, seed=0):
    """Smooth value noise in -1..1, vectorised."""
    p = np.asarray(p, float); i = np.floor(p).astype(np.int64); f = p - i; f = f * f * f * (f * (f * 6 - 15) + 10); o = 0.
    for a in (0, 1):
        for b in (0, 1):
            for c in (0, 1): o = o + _h(i + np.array((a, b, c)), seed) * np.where(a, f[..., 0], 1 - f[..., 0]) * np.where(b, f[..., 1], 1 - f[..., 1]) * np.where(c, f[..., 2], 1 - f[..., 2])
    return o * 2 - 1


def fbm(p, k=1., octaves=4, seed=0, gain=.5):
    p = np.asarray(p, float) * k; o = 0.; a = 1.; t = 0.
    for q in range(octaves): o = o + a * noise3(p + q * 17.3, seed + q); t += a; a *= gain; p = p * 2.03
    return o / t


def rotm(axis, deg):
    a = unit(np.asarray(axis, float)); t = math.radians(deg); K = np.array([(0, -a[2], a[1]), (a[2], 0, -a[0]), (-a[1], a[0], 0)]); return np.eye(3) + math.sin(t) * K + (1 - math.cos(t)) * K @ K


def smooth_path(pts, n=24):
    """Catmull-Rom through pts, evenly enough spaced."""
    P = np.asarray(pts, float); Q = np.vstack((2 * P[0] - P[1], P, 2 * P[-1] - P[-2])); L = np.concatenate(([0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1)))); s = np.linspace(0, L[-1], n); out = []
    for x in s:
        i = min(int(np.searchsorted(L, x, 'right') - 1), len(P) - 2); t = (x - L[i]) / max(L[i + 1] - L[i], 1e-9); a, b, c, d = Q[i:i + 4]; out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.array(out)


def frame(d, up=UP):
    d = unit(np.asarray(d, float)); up = np.asarray(up, float)
    if abs(np.dot(d, up)) > .97: up = FORE if abs(d[2]) < .9 else RIGHT
    r = unit(np.cross(up, d)); return d, r, np.cross(d, r)


class Rig(Model):
    slim = .034; rows = 2; exclusive = None                         # exclusive: two groups that are never shown together

    def __init__(self, seed): super().__init__(seed); self.grp = 'a'; self.g = []; self.tag = 0; self.k = []; self.keep_uv = False; self.near = []; self.xf = None; self.who = []

    def raw(self, v, n, c, t, uv=None, mat=None, rnd=None):
        v, n, c, t = np.asarray(v, float), np.asarray(n, float), np.asarray(c, float), np.asarray(t, int).reshape(-1, 3)
        if uv is not None and not self.keep_uv and len(t):
            # Faces whose surface coordinates are squashed (plate skirts, the sides of cut shapes) get flat ones instead.
            uv = np.asarray(uv, float); q = v[t]; cr = np.cross(q[:, 1] - q[:, 0], q[:, 2] - q[:, 0]); A = np.linalg.norm(cr, axis=1); w = uv[t]; e, f = w[:, 1] - w[:, 0], w[:, 2] - w[:, 0]; B = np.abs(e[:, 0] * f[:, 1] - e[:, 1] * f[:, 0]); bad = (B < .22 * A) & (A > 2e-5)
            if bad.any():
                q = q[bad]; m = np.repeat(unit(cr[bad]), 3, 0); p = q.reshape(-1, 3); a = np.abs(m); k = (a[:, 2] > a[:, 0]) & (a[:, 2] > a[:, 1]); y = a[:, 1] > a[:, 0]; fl = np.where(k[:, None], p[:, [0, 1]], np.where(y[:, None], p[:, [2, 0]], p[:, [2, 1]])) + uv[0]
                j = t[bad].ravel(); b = len(v); v, n, c, uv = np.vstack((v, p)), np.vstack((n, n[j])), np.vstack((c, c[j])), np.vstack((uv, fl)); t = np.vstack((t[~bad], b + np.arange(len(p)).reshape(-1, 3)))
        if self.xf is not None: R, o = self.xf; v = v @ R.T + o; n = n @ R.T
        if 'census' in sys.argv:
            f = sys._getframe(1); w = []
            while f and len(w) < 14: w.append(f.f_code.co_name + ('' if f.f_code.co_name in ('g', 'raw', '<listcomp>') else f':{f.f_lineno}')); f = f.f_back
            w = [q for q in w if q.split(':')[0] not in ('g', 'raw', 'hexa', 'sweep', 'lathe', '<listcomp>', 'tubes', 'extrude', 'plate')][:2]; self.who += ['<'.join(w)] * len(t)
        super().raw(v, n, c, t, uv, mat, rnd); self.g.append(np.full(len(v), ord(self.grp), np.uint8)); self.k.append(np.full(len(v), self.tag, np.int16))

    def text(self, *a, **kw): self.keep_uv = True; super().text(*a, **kw); self.keep_uv = False

    def socket(self, kind, p, size=1.):
        if self.xf is not None: p = self.xf[0] @ np.asarray(p, float) + self.xf[1]
        super().socket(kind, p, size)

    def hexa(self, p, bevel=.01, tone=.5, glow=0., wear=.75, mat=None):
        if LITE and wear >= .9: wear /= .4                 # bare metal stays bare: kit.py turns wear down for light meshes
        # a bevel on something this thin is smaller than a pixel wherever it is seen from
        p = np.asarray(p, float); slim = sorted((np.linalg.norm(p[1] - p[0]), np.linalg.norm(p[3] - p[0]), np.linalg.norm(p[4] - p[0])))[1]
        if slim >= self.slim or LITE:
            tag = self.tag; self.tag = tag or (-1 if slim < .05 else 0); super().hexa(p, bevel, tone, glow, wear, mat); self.tag = tag; return
        global_e = Model.E if hasattr(Model, 'E') else None
        if global_e is None: super().hexa(p, bevel, tone, glow, wear, mat); return
        Model.E = []; tag = self.tag; self.tag = tag or -1                          # tag -1: too thin for paint() to bother with
        try: super().hexa(p, 0., tone, glow, wear * .7, mat)
        finally: Model.E = global_e; self.tag = tag

    def lathe(self, a, b, rows, n=24, *r, **k):
        q = max(x[1] for x in rows if x is not None); super().lathe(a, b, rows, min(n, 8 if q < .03 else 12 if q < .06 else 18 if q < .13 else n), *r, **k)

    def tubes(self, pts, r, n=8, **kw): n = min(n, 5 if r < .007 else 6 if r < .017 else n); tag = self.tag; self.tag = tag or (-1 if r < .05 else 0); super().tubes(pts, r, n, **kw); self.tag = tag

    def armour(self, surf, us, vs, h=(.014, .024), gap=.008, bevel=.007, grid=.09, split=.3, missing=None, tone=(.42, .58), mat=None, odd=.08, notch=.0, cut=.5, depth=1, wear=1., nick=.024):
        """As kit's, but a plate gets only the rows its curve needs, and corner cuts are a size, not a share."""
        R = self.rng
        for i in range(len(us) - 1):
            for j in range(len(vs) - 1):
                cells = [(us[i], us[i + 1], vs[j], vs[j + 1])]
                for _ in range(depth):
                    out = []
                    for a, b, c, d in cells:
                        if R.random() < split: k = R.choice((.33, .5, .5, .67)); out += [(a, a + (b - a) * k, c, d), (a + (b - a) * k, b, c, d)] if R.random() < .5 else [(a, b, c, c + (d - c) * k), (a, b, c + (d - c) * k, d)]
                        else: out.append((a, b, c, d))
                    cells = out
                for a, b, c, d in cells:
                    if missing and R.random() < missing((a + b) / 2, (c + d) / 2): continue
                    m = (a + b) / 2, (c + d) / 2; p, n = surf(np.array((a, b, m[0], m[0], a, b)), np.array((m[1], m[1], c + 1e-4, d - 1e-4, c + 1e-4, d - 1e-4))); la, lb = np.linalg.norm(p[0] - p[1]), np.linalg.norm(p[2] - p[3])
                    if min(la, lb) < max(gap * 3, .035): continue
                    turn = lambda q, r: math.acos(np.clip(np.dot(n[q], n[r]), -1, 1)); g = grid * (2 if LITE else 1); lo = 1 if LITE else self.rows
                    na = int(np.clip(max(round(la / g * .7), turn(0, 1) / .16), lo, 9)); nb = int(np.clip(max(round(lb / g * .7), turn(2, 3) / (.30 if LITE else .16)), lo, 9)); k = min(cut, nick / max(la / na, lb / nb)) if R.random() < .4 and not LITE else 0.
                    self.plate(surf, np.linspace(a, b, na + 1), np.linspace(c, d, nb + 1), R.uniform(*h), bevel, gap, R.uniform(*tone), None, k, mat=(PAINT if R.random() < odd else COAT) if mat is None else mat, wear=wear)

    def greeble(self, surf, count, u, v, size=(.02, .09), height=(.01, .07), cluster=5., thresh=.45, tone=(.25, .6), glow_chance=0., mat=STEEL):
        """As kit's, but the light mesh gets the first of the same pieces, not a different scatter."""
        R = self.rng; ph = [R.uniform(0, 9) for _ in range(3)]; made = tries = 0; keep = int(count * .4) if LITE else count
        while made < count and tries < count * 12:
            tries += 1; a, b = R.uniform(*u), R.uniform(*v)
            if .5 + .25 * (math.sin(a * cluster * 3.1 + ph[0]) + math.sin(b * cluster * 7.3 + ph[1]) * math.sin(a * cluster * 5.7 + ph[2])) < thresh: continue
            made += 1; hh, sx, sz, t, kind, tp = R.uniform(*height), R.uniform(*size), R.uniform(*size) * R.choice((1, 1, 2.2)), R.uniform(*tone), R.random(), R.choice((1, .9, .7))
            if made > keep: break
            p, n = surf(a, b); f = surf(a + 1e-3, b)[0] - p; r = unit(np.cross(n, f)); f = unit(f)
            if np.linalg.norm(f) < .5: continue
            if kind < .16 and not LITE: self.tube(p + n * sx * .3 - f * sz * .5, p + n * sx * .3 + f * sz * .5, sx * .32, sx * .32, 10, t, mat=mat)
            elif kind < .30 and not LITE: self.tubes(np.array([p, p + n * hh * .6, p + n * hh * .6 + f * sz * 1.6, p + f * sz * 1.6]), .004 + sx * .05, 6, ups=r, tone=t, mat=mat)
            else:
                self.box(p + n * hh * .5, (sx, hh, sz), .004, t, 0, fwd=f, up=n, taper=tp, mat=mat)
                if kind > .75 and not LITE: self.box(p + n * hh, (sx * .55, hh * .5, sz * .6), .003, t * .8, 0, fwd=f, up=n, mat=mat)

    # -- whole-object passes ------------------------------------------------
    def flat(self):
        if len(self.v) > 1:
            for k in ('v', 'n', 'c', 'uv', 'x'): setattr(self, k, [np.vstack(getattr(self, k))])
            self.t = [np.vstack(self.t)]; self.g = [np.concatenate(self.g)]; self.k = [np.concatenate(self.k)]
        return self.v[0], self.n[0], self.c[0], self.t[0], self.uv[0], self.x[0], self.g[0], self.k[0]

    def _store(self, arr, t):
        if 'census' in sys.argv: print('  pass', sys._getframe(1).f_code.co_name, len(self.t[0]), '->', len(t))
        self.v, self.n, self.c, self.uv, self.x, self.g, self.k = ([a] for a in arr); self.t = [t]; self.count = len(arr[0])

    def _pick(self, frm, grp, tags):
        v, n, c, t, uv, x, g, k = self.flat(); a = t[:, 0]; ok = np.ones(len(t), bool)
        if frm is not None: ok &= np.isin(np.round(x[a, 0] * 255 / 16).astype(int), frm)
        if grp is not None: ok &= np.isin(g[a], [ord(q) for q in grp])
        if tags is not None: ok &= np.isin(k[a], tags)
        return ok

    def split(self, field, ok, fine):
        """Cuts the triangles in ok along field = 0. Returns per-triangle sign and the cut segments."""
        v, n, c, t, uv, x, g, k = self.flat(); T = t[ok]; rest = t[~ok]; arr = [v, n, c, uv, x, g, k]
        def add(ia, ib, w):                                # new vertices part way along edges, shared between neighbours
            key = np.stack((np.minimum(ia, ib), np.maximum(ia, ib)), 1); u, idx, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); inv = inv.ravel(); a, b, w = ia[idx], ib[idx], w[idx]; base = len(arr[0])
            for q in range(7):
                A = arr[q]; W = w[:, None] if A.ndim > 1 else w; new = A[a] if q in (5, 6) else A[a] * (1 - W) + A[b] * W
                if q == 1: new = unit(new)
                arr[q] = np.concatenate((A, new))
            return base + inv
        f = field(v, n)
        for _ in range(5 if fine else 0):
            e = np.stack((T, np.roll(T, -1, 1)), 2).reshape(-1, 2); P = arr[0]; L = np.linalg.norm(P[e[:, 0]] - P[e[:, 1]], axis=1); fm = (f[e[:, 0]] + f[e[:, 1]]) / 2; mark = ((L > fine) & ((arr[6][e[:, 0]] != -1) | (L > fine * 6)) & (np.minimum(np.abs(fm), np.minimum(np.abs(f[e[:, 0]]), np.abs(f[e[:, 1]]))) < L * 1.1)); m3 = mark.reshape(-1, 3); hit = m3.any(1)
            if not hit.any(): break
            mid = np.full(len(e), -1); mid[mark] = add(e[mark, 0], e[mark, 1], np.full(mark.sum(), .5)); mid = mid.reshape(-1, 3); out = [T[~hit]]; Q, M3, C = T[hit], mid[hit], m3[hit]; cnt = C.sum(1)
            s = cnt == 3; a, b, d = Q[s].T; ab, bd, da = M3[s].T; out += [np.stack(z, 1) for z in ((a, ab, da), (ab, b, bd), (da, bd, d), (ab, bd, da))]
            s = cnt == 1; r = np.argmax(C[s], 1); i = np.arange(len(r)); q, m = Q[s], M3[s]; a, b, d = q[i, r], q[i, (r + 1) % 3], q[i, (r + 2) % 3]; o = m[i, r]; out += [np.stack((a, o, d), 1), np.stack((o, b, d), 1)]
            s = cnt == 2; r = np.argmin(C[s], 1); i = np.arange(len(r)); q, m = Q[s], M3[s]; a, b, d = q[i, r], q[i, (r + 1) % 3], q[i, (r + 2) % 3]; o1, o2 = m[i, (r + 1) % 3], m[i, (r + 2) % 3]; out += [np.stack((o1, d, o2), 1), np.stack((a, b, o1), 1), np.stack((a, o1, o2), 1)]
            T = np.vstack(out); f = np.concatenate((f, field(arr[0][len(f):], arr[1][len(f):])))
        s = f[T] > 0; cnt = s.sum(1); plus, minus = [T[cnt == 3]], [T[cnt == 0]]; seg = np.zeros((0, 2), int)
        mix = (cnt == 1) | (cnt == 2)
        if mix.any():
            Q = T[mix]; lone = np.where(cnt[mix] == 1, np.argmax(s[mix], 1), np.argmin(s[mix], 1)); i = np.arange(len(Q)); a, b, d = Q[i, lone], Q[i, (lone + 1) % 3], Q[i, (lone + 2) % 3]; F = lambda p, q: np.clip(f[np.minimum(p, q)] / (f[np.minimum(p, q)] - f[np.maximum(p, q)]), .001, .999)
            pa, pb = np.concatenate((a, a)), np.concatenate((b, d)); lo, hi = np.minimum(pa, pb), np.maximum(pa, pb); m = add(lo, hi, F(pa, pb)); ab, ad = m[:len(a)], m[len(a):]; one = cnt[mix] == 1; tip = np.stack((a, ab, ad), 1); q1, q2 = np.stack((ab, b, d), 1), np.stack((ab, d, ad), 1)
            plus += [tip[one], q1[~one], q2[~one]]; minus += [tip[~one], q1[one], q2[one]]; seg = np.where(one[:, None], np.stack((ab, ad), 1), np.stack((ad, ab), 1))
        return arr, rest, np.vstack(plus), np.vstack(minus), seg, f

    def paint(self, field, mat=PAINT, tone=None, frm=(COAT,), grp=None, tags=None, fine=.03, wear=None):
        """Repaints the part of the surface where field > 0. The line between coats is crisp at any distance."""
        if LITE: fine = fine and fine * 2.5
        arr, rest, pos, neg, _, _ = self.split(field, self._pick(frm, grp, tags) & (self.flat()[7][self.flat()[3][:, 0]] != -1), fine); u, inv = np.unique(pos, return_inverse=True); b = len(arr[0]); new = [a[u].copy() for a in arr]; new[4][:, 0] = mat * 16 / 255
        if tone is not None: new[2][:, 1] = tone
        if wear is not None: new[2][:, 2] *= wear
        self._store([np.concatenate((a, q)) for a, q in zip(arr, new)], np.vstack((rest, neg, inv.reshape(-1, 3) + b)))

    def carve(self, field, thick=.02, out=None, frm=None, grp=None, tags=None, fine=.03, mat=BURNT, tone=.5, glow=0., wear=1.):
        """Removes everything where field < 0. Faces that point along out(P) grow a cut edge of the given thickness."""
        if LITE: fine = fine and fine * 2.5
        arr, rest, pos, neg, seg, f = self.split(field, self._pick(frm, grp, tags), fine); self._store(arr, np.vstack((rest, pos)))
        if thick and len(seg):
            P, N = arr[0], arr[1]; a, b = seg.T
            if out is not None: ok = np.sum(N[a] * unit(out(P[a])), 1) > .25; a, b = a[ok], b[ok]
            if len(a):
                pa, pb, na, nb = P[a], P[b], N[a], N[b]; d = unit(pb - pa); side = np.cross(d, na); mid = (pa + pb) / 2; e = .004; g = field(mid + side * e, na) - field(mid - side * e, na); side = np.where((g > 0)[:, None], -side, side)       # points into the hole
                bev = min(.25 * thick, .006); q = [(pa, pb, unit(na + side * .3), unit(nb + side * .3), wear), (pa + side * bev - na * bev, pb + side * bev - nb * bev, unit(na + side), unit(nb + side), wear), (pa + side * bev - na * thick, pb + side * bev - nb * thick, side, side, .2)]
                gl = np.broadcast_to(glow(mid) if callable(glow) else glow, len(a)); grp0, tag0 = self.grp, self.tag
                for gg in np.unique(arr[5][a]):
                    s = arr[5][a] == gg; self.grp = chr(gg); m = s.sum()
                    if not m: continue
                    V_, N_, C_, UVs = [], [], [], []; L = np.concatenate(([0], np.cumsum(np.linalg.norm(pb - pa, axis=1)[s])))
                    for r, (x, y, n1, n2, w) in enumerate(q): V_ += [x[s], y[s]]; N_ += [n1[s], n2[s]]; C_ += [np.stack((np.ones(m), np.full(m, tone), np.full(m, w), gl[s] * (1 if r else .0)), 1)] * 2; h = (0, bev, thick)[r]; UVs += [np.stack((L[:-1], np.full(m, h)), 1), np.stack((L[1:], np.full(m, h)), 1)]
                    j = np.arange(m); T = []
                    for r in (0, 2): T += [np.stack((j + r * m, j + (r + 1) * m, j + (r + 3) * m), 1), np.stack((j + r * m, j + (r + 3) * m, j + (r + 2) * m), 1)]
                    self.keep_uv = True; self.raw(np.vstack(V_), np.vstack(N_), np.vstack(C_), np.vstack(T), np.vstack(UVs), mat); self.keep_uv = False
                self.grp, self.tag = grp0, tag0

    def stain(self, fn, channel='soot', mode='max', frm=None, grp=None, tags=None):
        """fn(points, normals) -> 0..1. channel: heat, soot, tone, wear or glow."""
        v, n, c, t, uv, x, g, k = self.flat(); A, i = (x, {'heat': 1, 'soot': 2}[channel]) if channel in ('heat', 'soot') else (c, {'tone': 1, 'wear': 2, 'glow': 3}[channel]); ok = np.ones(len(v), bool)
        if frm is not None: ok &= np.isin(np.round(x[:, 0] * 255 / 16).astype(int), frm)
        if grp is not None: ok &= np.isin(g, [ord(q) for q in grp])
        if tags is not None: ok &= np.isin(k, tags)
        w = np.clip(fn(v[ok], n[ok]), 0, 1) if mode != 'add' else fn(v[ok], n[ok]); o = A[ok, i]; A[ok, i] = np.maximum(o, w) if mode == 'max' else o * w if mode == 'mul' else np.clip(o + w, 0, 1) if mode == 'add' else w

    def move(self, fn, grp=None, tags=None):
        """Moves points after the fact: fn(points) -> points. Normals follow by finite difference."""
        v, n, c, t, uv, x, g, k = self.flat(); ok = np.ones(len(v), bool)
        if grp is not None: ok &= np.isin(g, [ord(q) for q in grp])
        if tags is not None: ok &= np.isin(k, tags)
        P, N = v[ok], n[ok]; s = np.where(np.abs(N[:, 1:2]) < .9, V(0, 1, 0), V(1, 0, 0)); a = unit(np.cross(N, s)); b = np.cross(N, a); e = 1e-3; Q = fn(P); m = np.cross(fn(P + a * e) - Q, fn(P + b * e) - Q); v[ok] = Q; n[ok] = unit(m)

    def census(self):
        import collections; print('CENSUS', *(f'{k}={v}' for k, v in collections.Counter(self.who).most_common(26)))

    def save(self, name, rays=40, reach=1.4):
        if 'census' in sys.argv: self.census()
        base = name; name += '_Lite' if LITE else ''; rays = 8 if DRAFT else 20 if LITE else rays
        v, n, c, t, uv, x, g, k = self.flat(); n = unit(n); q = v[t]; ok = np.linalg.norm(np.cross(q[:, 1] - q[:, 0], q[:, 2] - q[:, 0]), axis=1) > 1e-10; t = t[ok]
        used, inv = np.unique(t, return_inverse=True); t = inv.reshape(-1, 3); v, n, c, uv, x, g = (a[used] for a in (v, n, c, uv, x, g))
        bv, bt = [v], [t]
        for a, b in self.near: bt.append(b + sum(map(len, bv))); bv.append(a)
        NV, NT = np.vstack(bv), np.vstack(bt); gt = np.concatenate((g[t[:, 0]], np.zeros(len(NT) - len(t), np.uint8))); R = random.Random(1); tree = lambda keep: BVHTree.FromPolygons(NV.tolist(), NT[keep].tolist()).ray_cast
        if self.exclusive: p, q = map(ord, self.exclusive); trees = {0: tree(gt != p), 1: tree(gt != q)}; which = np.where(g == p, 1, 0)
        else: trees = {0: tree(slice(None))}; which = np.zeros(len(v), int)
        # points that share a place and a direction share an answer
        key = np.round(np.hstack((v / .003, n * 6, which[:, None] * 5))).astype(np.int64); _, first, back = np.unique(key, axis=0, return_index=True, return_inverse=True); back = back.ravel()
        dirs = np.array([(R.gauss(0, 1), R.gauss(0, 1), R.gauss(0, 1)) for _ in range(rays)]); dirs = unit(dirs); D = dirs @ n[first].T; ao = np.empty(len(first)); vl, nl = v[first].tolist(), n[first].tolist(); dv = [Vector(d) for d in dirs]; dn = [-d for d in dv]
        for i in range(len(first)):
            cast = trees[which[first[i]]]; m = Vector(nl[i]); o = Vector(vl[i]) + m * .004; op = tot = 0.
            for j in range(rays):
                kk = D[j, i]; d = dv[j]
                if kk < 0: d = dn[j]; kk = -kk
                dist = cast(o, d, reach)[3]; tot += kk; op += kk if dist is None else kk * (dist / reach) ** .8
            ao[i] = op / tot if tot > 0 else 1.
        c[:, 0] = ao[back]
        for kind, px, py, pz, s in self.sockets:
            if kind != 'engine': continue
            d = v - (px, py, pz); rad = np.hypot(d[:, 0], d[:, 1]); f = np.maximum(d[:, 2], 0)
            x[:, 1] = np.maximum(x[:, 1], np.exp(-(f / (s * 1.6)) ** 1.5) * smoothstep(s * 1.7, s * 1.05, rad)); x[:, 2] = np.maximum(x[:, 2], np.exp(-f / (s * 4.5)) * smoothstep(s * 3.4, s * 1.1, rad))
        for p, r in self.scorch: x[:, 2] = np.maximum(x[:, 2], np.exp(-(np.linalg.norm(v - p, axis=1) / r) ** 2))
        os.makedirs(OUT, exist_ok=True); total = 0
        for gg in np.unique(g):
            s = g[t[:, 0]] == gg; tt = t[s]; u, inv = np.unique(tt, return_inverse=True); tt = inv.reshape(-1, 3); ch = chr(gg); f_ = base + ('' if ch == 'a' else '_' + ch) + ('_Lite' if LITE else ''); so = self.sockets if ch == 'a' else []; total += len(tt)
            with open(f'{OUT}/{f_}.bin', 'wb') as f:
                f.write(struct.pack('<4sIII', b'AEMD', len(u), len(tt), len(so))); f.write(v[u].astype('<f4').tobytes()); f.write(n[u].astype('<f4').tobytes()); f.write((np.clip(c[u], 0, 1) * 255).round().astype('u1').tobytes()); f.write(tt.astype('<u4').tobytes())
                for kd, px, py, pz, sz in so: f.write(struct.pack('<16sffff', kd.encode(), px, py, pz, sz))
                f.write(b'AEX1'); f.write(uv[u].astype('<f4').tobytes()); f.write((np.clip(x[u], 0, 1) * 255).round().astype('u1').tobytes())
            print(f'  PART {f_}: {len(u)} verts {len(tt)} tris')
        print(f'MODEL {name}: {len(v)} verts {total} tris, bounds {v.min(0).round(2)} {v.max(0).round(2)}, AO {ao.mean():.2f}, nan {np.isnan(v).sum() + np.isnan(n).sum()}', flush=True)

    # -- parts --------------------------------------------------------------
    def pipe(self, pts, r, n=8, fix=0., **kw):
        """Round pipe or hose along a smooth path. fix: spacing of clamps."""
        P = np.asarray(pts, float); self.tubes(P, r, max(5, n * 2 // 3) if LITE else n, **{**dict(tone=.45, mat=STEEL), **kw})
        if fix and not LITE:
            L = np.concatenate(([0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))))
            for s in np.arange(fix * .5, L[-1], fix): i = min(np.searchsorted(L, s), len(P) - 1); d = unit(P[i] - P[i - 1]); c = P[i - 1] + d * (s - L[i - 1]); self.lathe(c - d * r * .7, c + d * r * .7, [(0, r * 1.02), (0, r * 1.35), (1, r * 1.35), (1, r * 1.02)], 8, .55, mat=TRIM)

    def rope(self, pts, r, n=None, tone=.5, mat=CLOTH, lay=5.):
        """Laid rope: three strands twisting along the path."""
        P = np.asarray(pts, float); L = np.concatenate(([0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1)))); m = n or max(8, int(L[-1] / (r * (9 if LITE else 3.6)))); s = np.linspace(0, L[-1], m); Q = np.stack([np.interp(s, L, P[:, k]) for k in range(3)], 1)
        d = unit(np.gradient(Q, axis=0)); up = np.where(np.abs(d[:, 1:2]) < .95, UP, FORE); e = unit(np.cross(up, d)); u = np.cross(d, e); a = s / r / lay * (0 if LITE else 1); U = u * np.cos(a)[:, None] + e * np.sin(a)[:, None]; b = np.linspace(0, TAU, 5 if LITE else 7, endpoint=False); k = r * (1 if LITE else 1) * (1 + (0 if LITE else .24) * np.cos(3 * b + .3)); self.sweep(Q, np.stack((np.cos(b) * k, np.sin(b) * k), 1), ups=U, smooth=True, tone=tone, mat=mat, wear=.1)

    def weld(self, pts, r=.012, ups=None, closed=False, heat=.75):
        """Lumpy bead of weld metal, with tempering colours round it."""
        P = np.asarray(pts, float)
        if closed: P = np.vstack((P, P[:1]))
        L = np.concatenate(([0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1)))); m = max(4, int(L[-1] / (r * (6 if LITE else 2.4)))); s = np.linspace(0, L[-1], m); Q = np.stack([np.interp(s, L, P[:, k]) for k in range(3)], 1); U = None if ups is None else unit(np.stack([np.interp(s, np.linspace(0, L[-1], len(ups)), np.asarray(ups)[:, k]) for k in range(3)], 1))
        ph = self.rng.uniform(0, 99); sc = 1 + .22 * np.sin(np.arange(m) * 2.1) + .35 * noise3(np.stack((s * 9 + ph, 0 * s, 0 * s), 1)); a = np.linspace(0, TAU, 4 if LITE else 5, endpoint=False); self.sweep(Q, np.stack((np.cos(a) * r, np.sin(a) * r * .7), 1), ups=U, scale=sc, smooth=True, tone=.45 + .2 * self.rng.random(), mat=BURNT, wear=.2); self.x[-1][:, 1] = heat

    def truss(self, a, b, w, h=None, bays=8, r=.012, up=UP, w2=None, h2=None, tri=False, mat=STEEL, tone=.5, bend=None, gusset=True, brace=.62):
        """Lattice girder with tube chords, posts, alternating diagonals and gusset plates. bend(t) offsets the axis."""
        a, b = np.asarray(a, float), np.asarray(b, float); d, x, y = frame(b - a, up); h = h or w; w2, h2 = w2 or w, h2 or h; cs = [(0, .58), (-.5, -.42), (.5, -.42)] if tri else [(-.5, -.5), (.5, -.5), (.5, .5), (-.5, .5)]; nc = len(cs); ts = np.linspace(0, 1, bays + 1)
        at = lambda t, k: a + (b - a) * t + x * cs[k][0] * (w + (w2 - w) * t) + y * cs[k][1] * (h + (h2 - h) * t) + (bend(t) if bend else 0)
        for k in range(nc): self.pipe(np.array([at(t, k) for t in (ts if bend else (0, 1))]), r, 8, tone=tone, mat=mat, wear=.7)
        for i, t in enumerate(ts):
            for k in range(nc):
                p, q = at(t, k), at(t, (k + 1) % nc); m = unit((p + q) / 2 - np.mean([at(t, j) for j in range(nc)], 0)); self.beam(p, q, r * 1.3, r * 1.3, r * .2, tone, up=d, mat=mat)
                if i < bays:
                    s, e = (at(t, k), at(ts[i + 1], (k + 1) % nc)) if (i + k) % 2 else (at(t, (k + 1) % nc), at(ts[i + 1], k)); self.beam(s, e, r * 1.5 * brace, r * 1.5 * brace, r * .15, tone * .9, up=m, mat=mat)
                    if gusset and not LITE and r > .0125 and k % 2 == 0:
                        for c, o in ((s, e), (e, s)): z = unit(o - c); self.box(c + z * r * 2.6 + m * r * .2, (r * .5, r * 3.6, r * 4.4), r * .1, tone * 1.1, fwd=z, up=np.cross(z, m), taper=.6, mat=mat)

    def tank(self, a, b, r, tone=.6, mat=PAINT, straps=3, ends=.35, n=26, valve=True, strap_mat=STEEL):
        """Pressure vessel: domed ends, girth welds, straps, a valve head at b."""
        tag = self.tag; self.tag = tag or -1; self._tank(a, b, r, tone, mat, straps, ends, n, valve, strap_mat); self.tag = tag

    def _tank(self, a, b, r, tone, mat, straps, ends, n, valve, strap_mat):
        a, b = np.asarray(a, float), np.asarray(b, float); L = np.linalg.norm(b - a); d, x, y = frame(b - a); e = min(ends * r * 1.6 / L, .45); th = np.linspace(0, math.pi / 2, 8); rows = [(e * (1 - math.cos(q)), max(r * math.sin(q), .001)) for q in th] + [(1 - e * (1 - math.cos(q)), max(r * math.sin(q), .001)) for q in th[::-1]]; self.lathe(a, b, rows, n, tone, mat=mat, wear=.35)
        for t in (e, .5, 1 - e): c = a + (b - a) * t; self.lathe(c - d * r * .02, c + d * r * .02, [(0, r * .99), (.3, r * 1.014), (.7, r * 1.014), (1, r * .99)], n, tone * .9, mat=mat, wear=1.)
        for t in np.linspace(e + .06, .94 - e, straps) if straps else []: c = a + (b - a) * t; self.lathe(c - d * r * .07, c + d * r * .07, [(0, r * .98), None, (0, r * 1.05), (1, r * 1.05), None, (1, r * .98)], n, .5, mat=strap_mat, wear=.9); self.box(c + y * r * 1.08, (r * .16, r * .14, r * .26), r * .02, .45, fwd=d, up=y, mat=strap_mat)
        if valve: self.lathe(b - d * r * .06, b + d * r * .34, [(0, r * .34), (.25, r * .34), None, (.25, r * .2), (.7, r * .2), None, (.7, r * .26), (1, r * .26), None, (1, r * .05)], 14, .5, mat=STEEL, wear=.9); self.lathe(b + d * r * .17 + x * r * .15, b + d * r * .17 + x * r * .5, [(0, r * .07), (.8, r * .07), None, (.8, r * .2), (1, r * .2), None, (1, 0)], 10, .5, mat=TRIM)

    def bolts(self, pts, n, r=.006, mat=STEEL, tone=.6):
        if LITE: return
        for p in np.atleast_2d(pts): self.lathe(p, p + n * r * 1.1, [(0, r), (.8, r * .96), (1, r * .1)], 6, tone, mat=mat, wear=1.)

    def chunk(self, p, s, mat=SHELL, tone=.5, n=16, flat=.8):
        """A broken lump: hard facets with small worn edges."""
        import bmesh; R = self.rng; bm = bmesh.new(); q = rotm(unit(V(R.gauss(0, 1), R.gauss(0, 1), R.gauss(0, 1))), R.uniform(0, 360)); sc = np.array((1, R.uniform(flat * .6, 1), R.uniform(flat * .4, flat)))
        for _ in range(n): bm.verts.new((q @ (unit(V(R.gauss(0, 1), R.gauss(0, 1), R.gauss(0, 1))) * sc * R.uniform(.88, 1.05)) * s).tolist())
        r = bmesh.ops.convex_hull(bm, input=bm.verts); bmesh.ops.delete(bm, geom=list({g for g in r['geom_interior'] + r['geom_unused'] if isinstance(g, bmesh.types.BMVert)}), context='VERTS')
        if not LITE and s > .06: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=s * .035, segments=1, affect='EDGES', clamp_overlap=True)
        bmesh.ops.triangulate(bm, faces=bm.faces[:]); rough = not LITE and s > .118
        if rough:                                          # a big one is seen close: broken stone, ledges and pits, not a cut gem
            bmesh.ops.subdivide_edges(bm, edges=[e for e in bm.edges if e.calc_length() > s * .22], cuts=2, use_grid_fill=True); bmesh.ops.triangulate(bm, faces=bm.faces[:]); bm.normal_update()
            P = np.array([x.co for x in bm.verts]); nn = np.array([x.normal for x in bm.verts]); o = np.array(p); f = fbm((P + o) / s, 1.7, 4, 51); g = noise3((P + o) / s * 1.3, 52); h = s * (.13 * f + .07 * (np.round(g * 5) / 5 - g))
            for x, q, k in zip(bm.verts, nn, h): x.co = x.co + type(x.co)((q * k).tolist())
        bm.normal_update(); v, m, c, t = [], [], [], []
        for f in bm.faces: w = 1. if f.calc_area() < s * s * .03 else .25; t.append([len(v) + k for k in range(3)]); v += [np.array(x.co) + p for x in f.verts]; m += [unit(np.array(f.normal) + .55 * np.array(x.normal)) for x in f.verts] if rough else [np.array(f.normal)] * 3; c += [(1, tone, w, 0)] * 3
        bm.free(); v, m = np.array(v), np.array(m); a = np.abs(m); uv = np.where((a[:, 1:2] > a[:, :1]) & (a[:, 1:2] > a[:, 2:]), v[:, [0, 2]], np.where(a[:, :1] > a[:, 2:], v[:, [2, 1]], v[:, [0, 1]])); self.raw(v, m, np.array(c), np.array(t), uv, mat)

    def ladder(self, a, b, out, w=.045, r=.0035, pitch=.03, mat=TRIM):
        a, b = np.asarray(a, float), np.asarray(b, float); d, x, y = frame(b - a, out); y = y * np.sign(np.dot(y, out) or 1); o = y * .022
        for s in (1, -1): self.pipe(np.stack([a + x * s * w / 2, a + x * s * w / 2 + o, b + x * s * w / 2 + o, b + x * s * w / 2]), r, 6, tone=.6, mat=mat)
        if not LITE:
            for q in np.arange(pitch, np.linalg.norm(b - a), pitch): self.beam(a + d * q + o - x * w / 2, a + d * q + o + x * w / 2, r * 1.5, r * 1.5, 0, .6, mat=mat)

    def rail(self, pts, up, h=.055, r=.0032, step=.07, mat=TRIM, mids=1):
        """Handrail: the smallest honest clue to how big a thing is."""
        P = np.asarray(pts, float); U = np.broadcast_to(np.asarray(up, float), P.shape); L = np.concatenate(([0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))))
        for k in range(mids + 1): self.pipe(P + U * h * (k + 1) / (mids + 1), r * (1 if k == mids else .75), 5, tone=.65, mat=mat, ups=None)
        if LITE: step *= 2
        for s in np.arange(0, L[-1] + 1e-6, L[-1] / max(1, round(L[-1] / step))): p = np.array([np.interp(s, L, P[:, k]) for k in range(3)]); u = unit(np.array([np.interp(s, L, U[:, k]) for k in range(3)])); self.beam(p, p + u * h, r * 1.6, r * 1.6, 0, .6, up=FORE if abs(u[2]) < .9 else UP, mat=mat)

    def hatch(self, p, n, r, fwd=FORE, mat=STEEL, tone=.55):
        """Round pressure door with dogs and a hand wheel."""
        n, x, y = frame(n, fwd); self.lathe(p - n * r * .1, p + n * r * .34, [(0, r * 1.25), (.45, r * 1.25), None, (.45, r * 1.02), (.75, r), (1, r * .85), None, (1, 0)], 24, tone, mat=mat, wear=.9)
        if LITE: return
        for k in range(8): a = TAU * k / 8; e = x * math.cos(a) + y * math.sin(a); self.box(p + e * r * 1.1 + n * r * .16, (r * .14, r * .2, r * .34), r * .02, .5, fwd=e, up=n, mat=TRIM)
        a = np.linspace(0, TAU, 17)[:-1]; self.sweep(np.array([p + n * r * .5 + (x * math.cos(q) + y * math.sin(q)) * r * .34 for q in a]), SQ * r * .07, ups=n, closed=True, mat=TRIM, tone=.6); self.beam(p + n * r * .5 - x * r * .34, p + n * r * .5 + x * r * .34, r * .06, r * .06, 0, .6, mat=TRIM); self.beam(p + n * r * .3, p + n * r * .52, r * .08, r * .08, 0, .6, mat=TRIM)

    def ram(self, a, b, r, k=.55):
        """Hydraulic ram: fat barrel, bright rod, clevis pins at both ends."""
        a, b = np.asarray(a, float), np.asarray(b, float); c = a + (b - a) * k; d, x, y = frame(b - a); self.lathe(a, c, [(0, r * .8), (.05, r), (.93, r), None, (.93, r * 1.18), (1, r * 1.18), None, (1, r * .5)], 14, .45, mat=PAINT, wear=.9); self.tube(c, b, r * .5, r * .5, 10, .9, mat=TRIM, wear=0.)
        for p in (a, b): self.lathe(p - x * r * 1.3, p + x * r * 1.3, [(0, 0), None, (0, r * .8), (1, r * .8), None, (1, 0)], 12, .5, mat=STEEL, wear=1.)

    def knuckle(self, p, axis, r, w):
        """Pinned joint: cheeks, boss and lock nut."""
        ax = unit(np.asarray(axis, float)); self.lathe(p - ax * w * .5, p + ax * w * .5, [(0, r * .1), None, (0, r * .45), (.08, r * .45), None, (.08, r), (.3, r), None, (.3, r * .8), (.7, r * .8), None, (.7, r), (.92, r), None, (.92, r * .45), (1, r * .45), None, (1, r * .1)], 10 if r < .03 else 16, .5, mat=STEEL, wear=1.)

    def section(self, S, z, m, inner=.86, decks=(), mat=STEEL, tone=.4, face=1, n=80):
        """What a cut across a hull shows: a deep ring frame, decks end-on with their beams, pipes and trunking."""
        n = n // 2 if LITE else n; v = np.linspace(0, m, n + 1)[:-1]; P, N = S(np.full(n, z), v); c = P.mean(0); Q = c + (P - c) * inner; U = unit(np.gradient(np.vstack((P[-1:], P, P[:1])), axis=0)[1:-1])
        self.sweep((P + Q) / 2 + (P - Q) * .46, np.array([(-.5, -.5), (.5, -.5), (.5, .5), (-.5, .5)]) * (.05, np.linalg.norm(P - Q, axis=1).mean() * .9), ups=unit(P - Q), closed=True, tone=tone, mat=mat, wear=.9)
        for y in decks:
            xs = []
            for i in range(n):
                a, b = Q[i], Q[(i + 1) % n]
                if (a[1] - y) * (b[1] - y) < 0: t = (y - a[1]) / (b[1] - a[1]); xs.append(a[0] + (b[0] - a[0]) * t)
            if len(xs) < 2: continue
            x0, x1 = min(xs), max(xs); w = x1 - x0; self.box(V((x0 + x1) / 2, y, z - face * .22), (w, .016, .5), .002, tone * 1.2, mat=mat, wear=1.); self.beam(V(x0, y - .03, z), V(x1, y - .03, z), .02, .05, .003, tone, mat=mat)
            for x in np.arange(x0 + .06, x1 - .03, .11 if not LITE else .3): self.beam(V(x, y - .02, z - face * .45), V(x, y - .02, z + face * self.rng.uniform(-.03, .05)), .010, .035, .001, tone * .9, mat=mat)


def _where(x):
    try: a = np.asarray(x, float).ravel()
    except (TypeError, ValueError): return 0
    return tuple(np.round(np.concatenate((a[:3], a[-3:])), 2) + 0.) if a.size else 0


def steady(f):
    """A part's own luck comes from where it is, and costs the rest of the ship nothing. The light build leaves parts out;
    without this everything after the first gap would land somewhere else than in the full build."""
    @functools.wraps(f)
    def g(M, *a, **k):
        st = M.rng.getstate(); M.rng.seed(repr((f.__name__, st[1][-1], st[1][0], [_where(x) for x in a[:3]])))
        try: return f(M, *a, **k)
        finally: M.rng.setstate(st)
    return g


PARTS = 'raw hexa box beam lathe tube tubes disc sweep extrude plate armour greeble windows engine pipe rope weld truss tank bolts chunk ladder rail hatch ram knuckle section'.split()
for _n in PARTS: setattr(Rig, _n, steady(getattr(Rig, _n)))


def outward(cx=0., cy=0.):
    """For carve: which way is out, for hulls that run along z."""
    return lambda P: np.stack((P[:, 0] - cx, P[:, 1] - cy, 0 * P[:, 0]), 1) + 1e-9


def prof_ellipse(n=16, sq=2.):
    """Rounded section, clockwise from the top, as kit.hull expects. sq > 2 squares it off."""
    a = np.arange(n) * TAU / n; f = lambda c: np.sign(c) * np.abs(c) ** (2 / sq); return [(float(f(math.sin(q))), float(f(math.cos(q)))) for q in a]
