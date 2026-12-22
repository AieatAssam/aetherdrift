"""Hard-surface modelling kit used by make_models.py. Needs headless Blender (mathutils, bpy).

Model collects vertices. Each vertex carries
  colour  R ambient occlusion, G plate tone, B edge wear, A glow (emission)
  uv      surface coordinates in model units, U along the ship so streaks follow the hull
  extra   material id, heat stain, soot, per-part random (all 0..1, id stored as id*16/255)
Material ids: see Hull_float in AetherdriftNodes.hlsl.
The .bin layout is header, positions, normals, colours, triangles, sockets, then an optional
'AEX1' block with uv and extra. Readers that stop after the sockets still work.
"""
import sys, os, math, random, struct
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import tessellate_polygon

LITE = 'lite' in sys.argv
DRAFT = 'draft' in sys.argv          # few occlusion rays, for look development
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, 'Models')
COAT, STEEL, TRIM, BURNT, PAINT, SHELL, GLASS, ROCK, CLOTH = range(9)
FACES = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (2, 3, 7, 6), (1, 2, 6, 5), (3, 0, 4, 7)]
V = lambda x, y, z: np.array((x, y, z), float)
unit = lambda a: a / (np.linalg.norm(a, axis=-1, keepdims=True) + 1e-12)
TAU = 2 * math.pi


def smoothstep(a, b, x): x = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1); return x * x * (3 - 2 * x)


def curve(xs, ys):
    """Monotone cubic through (xs, ys): smooth hull lines with no overshoot."""
    xs, ys = np.asarray(xs, float), np.asarray(ys, float); h = np.diff(xs); d = np.diff(ys) / h; m = np.zeros(len(xs)); m[0], m[-1] = d[0], d[-1]
    for i in range(1, len(xs) - 1):
        if d[i - 1] * d[i] > 0: w1, w2 = 2 * h[i] + h[i - 1], h[i] + 2 * h[i - 1]; m[i] = (w1 + w2) / (w1 / d[i - 1] + w2 / d[i])
    def f(x):
        x = np.clip(np.asarray(x, float), xs[0], xs[-1]); i = np.clip(np.searchsorted(xs, x, 'right') - 1, 0, len(h) - 1); t = (x - xs[i]) / h[i]
        return (1 + 2 * t) * (1 - t) ** 2 * ys[i] + t * (1 - t) ** 2 * h[i] * m[i] + t * t * (3 - 2 * t) * ys[i + 1] + t * t * (t - 1) * h[i] * m[i + 1]
    return f


class Surf:
    """Parametric surface. point(a, b) takes arrays and returns (..., 3). Normals point away from inside(a, b).
    Integer values of b are creases: each side keeps its own normal."""
    def __init__(self, point, inside, da=.004, crease=True): self.p, self.inside, self.da, self.crease = point, inside, da, crease
    def __call__(self, a, b, cell=None):
        a, b = np.broadcast_arrays(np.asarray(a, float), np.asarray(b, float)); p = self.p(a, b)
        if self.crease: i = np.floor(b + 1e-7) if cell is None else np.full(b.shape, float(cell)); lo, hi = np.maximum(i, b - .03), np.minimum(i + 1, b + .03)
        else: lo, hi = b - .01, b + .01
        n = unit(np.cross(self.p(a + self.da, b) - self.p(a - self.da, b), self.p(a, hi) - self.p(a, lo)))
        s = np.sum(n * (p - self.inside(a, b)), -1, keepdims=True); return p, np.where(s < 0, -n, n)


def hull(profile, stations, bulge=.06, dx=0.):
    """profile: closed (x, y) list. stations: (z, half width, top, bottom, y offset). Facets bulge gently between chines."""
    prof = np.array(profile, float); m = len(prof); st = np.array(stations, float); W, T, B, Y = (curve(st[:, 0], st[:, k]) for k in range(1, 5))
    nxt = np.roll(prof, -1, 0); d = nxt - prof; L = np.hypot(d[:, 0], d[:, 1]); out = np.stack((-d[:, 1], d[:, 0]), 1) / L[:, None]
    out *= np.sign(np.sum(out * (prof + nxt), 1))[:, None]
    def point(z, v):
        v = np.mod(v, m); i = np.minimum(v.astype(int), m - 1); f = v - i; g = f[..., None]
        q = prof[i] * (1 - g) + nxt[i] * g + out[i] * (4 * f * (1 - f) * bulge * L[i])[..., None]
        return np.stack((q[..., 0] * W(z) + dx, q[..., 1] * np.where(q[..., 1] > 0, T(z), B(z)) + Y(z), z), -1)
    return Surf(point, lambda z, v: np.stack((np.full_like(z, dx), Y(z), z), -1))


def inset(poly, d):
    """Offsets a closed 2D polygon inward by d (mitred). Counter-clockwise outer, clockwise holes."""
    p = np.asarray(poly, float); a, b = np.roll(p, 1, 0), np.roll(p, -1, 0); e0, e1 = unit(p - a), unit(b - p)
    n0, n1 = np.stack((-e0[:, 1], e0[:, 0]), 1), np.stack((-e1[:, 1], e1[:, 0]), 1); m = unit(n0 + n1); c = np.maximum(np.sum(m * n0, 1), .45); return p + m * (d / c)[:, None]


def ccw(p): p = np.asarray(p, float); x, y = p[:, 0], p[:, 1]; return p if np.sum(x * np.roll(y, -1) - np.roll(x, -1) * y) > 0 else p[::-1]


def lancet(w, h, n=6, sharp=1.15):
    """Pointed-arch outline, width w, total height h, base centred on the origin."""
    r = w * sharp; cx = w / 2 - r; top = math.sqrt(max(r * r - cx * cx, 1e-9)); y0 = max(h - top, h * .2); k = (h - y0) / top; am = math.acos(-cx / r)
    right = [(cx + r * math.cos(am * i / n), y0 + r * math.sin(am * i / n) * k) for i in range(n + 1)]
    return np.array([(-w / 2, 0), (w / 2, 0)] + right + [(-x, y) for x, y in reversed(right[:-1])])


class Model:
    def __init__(self, seed):
        self.v, self.n, self.c, self.t, self.uv, self.x = [], [], [], [], [], []
        self.count = 0; self.rng = random.Random(seed); self.sockets = []; self.scorch = []; self.mat = COAT

    # -- vertices -----------------------------------------------------------
    def raw(self, v, n, c, t, uv=None, mat=None, rnd=None):
        v, n, c, t = np.asarray(v, float), np.asarray(n, float), np.asarray(c, float), np.asarray(t, int).reshape(-1, 3)
        cr = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); m = n[t].sum(1); flip = np.sum(cr * m, 1) < 0
        t = np.where(flip[:, None], t[:, [0, 2, 1]], t); t = t[np.sum(cr * cr, 1) > 1e-16]
        rnd = self.rng.random() if rnd is None else rnd
        if uv is None:                                    # planar, U following +Z where the face allows it
            a = np.abs(n); k = (a[:, 2] > a[:, 0]) & (a[:, 2] > a[:, 1]); y = a[:, 1] > a[:, 0]
            uv = np.where(k[:, None], v[:, [0, 1]], np.where(y[:, None], v[:, [2, 0]], v[:, [2, 1]])) + (rnd * 7.3, rnd * 3.1)
        self.v.append(v); self.n.append(n); self.c.append(c); self.t.append(t + self.count); self.count += len(v); self.uv.append(np.asarray(uv, float))
        self.x.append(np.tile(((self.mat if mat is None else mat) * 16 / 255, 0., 0., rnd), (len(v), 1)))

    def hexa(self, p, bevel=.01, tone=.5, glow=0., wear=.75, mat=None):
        """p: 8 corners, 0-3 one end, 4-7 the other, matching order. For small parts."""
        p = np.asarray(p, float); mid = p.mean(0)
        if LITE: bevel, wear = 0., wear * .4
        F = np.array(FACES); q = p[F]; n = unit(np.cross(q[:, 2] - q[:, 0], q[:, 3] - q[:, 1])); s = np.sum(n * (q.mean(1) - mid), 1); n = np.where(s[:, None] < 0, -n, n)
        if not hasattr(Model, 'E'):
            own = {(f, i): f * 4 + k for f, idx in enumerate(FACES) for k, i in enumerate(idx)}; E = {}
            for f, idx in enumerate(FACES):
                for k in range(4): E.setdefault(tuple(sorted((idx[k], idx[(k + 1) % 4]))), []).append(f)
            Model.CAP = [(f * 4, f * 4 + 1, f * 4 + 2) for f in range(6)] + [(f * 4, f * 4 + 2, f * 4 + 3) for f in range(6)]
            Model.E = [t for (a, b), (f, g) in E.items() for t in ((own[f, a], own[f, b], own[g, b]), (own[f, a], own[g, b], own[g, a]))] + [tuple(own[f, i] for f in range(6) if i in FACES[f]) for i in range(8)]
        eb, ed = np.roll(q, -1, 1) - q, np.roll(q, 1, 1) - q; lb, ld = np.linalg.norm(eb, axis=2, keepdims=True) + 1e-9, np.linalg.norm(ed, axis=2, keepdims=True) + 1e-9
        vs = (q + eb / lb * np.minimum(bevel, lb * .3) + ed / ld * np.minimum(bevel, ld * .3)).reshape(-1, 3)
        self.raw(vs, np.repeat(n, 4, 0), np.tile((1., tone, wear, glow), (24, 1)), Model.CAP + ([] if LITE else Model.E), mat=mat)

    def box(self, c, s, bevel=.008, tone=.5, glow=0., fwd=None, up=None, taper=1., wear=.75, mat=None):
        """Box centred at c, size s=(x,y,z). taper scales the +y end."""
        f = V(0, 0, 1) if fwd is None else unit(np.asarray(fwd, float)); u = V(0, 1, 0) if up is None else np.asarray(up, float)
        r = unit(np.cross(u, f)); u = np.cross(f, r); x, y, z = np.asarray(s, float) * .5
        P = [(-x, -y, -z), (x, -y, -z), (x, -y, z), (-x, -y, z)]; P += [(a * taper, y, b * taper) for a, _, b in P]
        self.hexa([c + r * a + u * b + f * d for a, b, d in P], bevel, tone, glow, wear, mat)

    def beam(self, a, b, w, h, bevel=.006, tone=.45, up=(0, 1., 0), w2=None, h2=None, glow=0., wear=.75, mat=None):
        a, b = np.asarray(a, float), np.asarray(b, float); d = unit(b - a); up = np.asarray(up, float)
        if abs(np.dot(d, up)) > .97: up = V(0, 0, 1) if abs(d[2]) < .9 else V(1, 0, 0)
        r = unit(np.cross(up, d)); u = np.cross(d, r); w2, h2 = w2 or w, h2 or h
        q = lambda c, w, h: [c - r * w / 2 - u * h / 2, c + r * w / 2 - u * h / 2, c + r * w / 2 + u * h / 2, c - r * w / 2 + u * h / 2]
        self.hexa(q(a, w, h) + q(b, w2, h2), bevel, tone, glow, wear, mat)

    def lathe(self, a, b, rows, n=24, tone=.45, glow=0., wear=.4, mat=None, flute=None, up=None):
        """Turned solid along a->b. rows: (t along the axis, radius); a None row starts a new, hard-edged run.
        flute=(count, depth) scallops the section."""
        a, b = np.asarray(a, float), np.asarray(b, float); d = b - a; L = np.linalg.norm(d); d = d / L
        s = (V(0, 1, 0) if abs(d[1]) < .9 else V(1, 0, 0)) if up is None else np.asarray(up, float); r = unit(np.cross(s, d)); u = np.cross(d, r)
        if LITE: n = max(8, n * 2 // 3)
        ang = np.linspace(0, TAU, n + 1); ring = np.outer(np.cos(ang), r) + np.outer(np.sin(ang), u)
        k = 1. if flute is None else (1 - flute[1] * (.5 - .5 * np.cos(ang * flute[0])))[:, None]
        runs, cur = [], []
        for q in list(rows) + [None]:
            if q is None: runs.append(cur); cur = [cur[-1]] if cur else []
            else: cur.append(q)
        for run in runs:
            if len(run) < 2: continue
            R = np.array(run, float); t, rad = R[:, 0] * L, R[:, 1]; dt, dr = np.gradient(t), np.gradient(rad); m = np.hypot(dt, dr) + 1e-12; nr, na = dt / m, -dr / m
            v = a + d * t[:, None, None] + (ring * k)[None] * rad[:, None, None]; nn = unit(ring[None] * nr[:, None, None] + d * na[:, None, None]); arc = np.concatenate(([0], np.cumsum(np.hypot(np.diff(t), np.diff(rad)))))
            uv = np.stack(np.broadcast_arrays(arc[:, None], ang[None] * max(rad.max(), 1e-3)), -1); h = len(run); i = np.arange((h - 1) * (n + 1)).reshape(h - 1, n + 1)[:, :-1].ravel()
            T = np.concatenate((np.stack((i, i + 1, i + n + 2), 1), np.stack((i, i + n + 2, i + n + 1), 1))); rnd = self.rng.random()
            self.raw(v.reshape(-1, 3), nn.reshape(-1, 3), np.tile((1., tone, wear, glow), (h * (n + 1), 1)), T, uv.reshape(-1, 2) + (rnd * 7, rnd * 3), mat, rnd)

    def tube(self, a, b, r0, r1, n=20, tone=.45, glow=0., cap=(True, True), wear=.3, inward=False, mat=None):
        a, b = np.asarray(a, float), np.asarray(b, float); d = unit(b - a); k = len(self.n); self.lathe(a, b, [(0, r0), (1, r1)], n, tone, glow, wear, mat)
        if inward: self.n[k] = -self.n[k]; self.t[k] = self.t[k][:, [0, 2, 1]]
        for on, c, r, s in ((cap[0], a, r0, -1), (cap[1], b, r1, 1)):
            if on and r > 1e-4: self.disc(c, d * s, r, n, tone, glow, mat)

    def disc(self, c, nrm, r, n=20, tone=.45, glow=0., mat=None, inner=0.):
        if LITE: n = max(8, n * 2 // 3)
        nrm = unit(np.asarray(nrm, float)); s = V(0, 1, 0) if abs(nrm[1]) < .9 else V(1, 0, 0); x = unit(np.cross(s, nrm)); y = np.cross(nrm, x)
        ang = np.linspace(0, TAU, n, endpoint=False); e = np.outer(np.cos(ang), x) + np.outer(np.sin(ang), y); i = np.arange(n); j = (i + 1) % n
        self.raw(np.vstack((c + e * r, c + e * inner)), np.tile(nrm, (2 * n, 1)), np.tile((1., tone, .2, glow), (2 * n, 1)), np.concatenate((np.stack((i, j, j + n), 1), np.stack((i, j + n, i + n), 1))), mat=mat)

    def sweep(self, pts, section, ups=None, scale=None, tone=.45, glow=0., wear=.4, mat=None, closed=False, cap=True, smooth=False):
        """Sweeps a closed 2D section (x across, y up) along pts. Hard edges unless smooth."""
        P = np.asarray(pts, float); m = len(P); S = ccw(section); k = len(S); d = unit(np.roll(P, -1, 0) - np.roll(P, 1, 0)) if closed else unit(np.gradient(P, axis=0))
        U = np.tile(V(0, 1, 0), (m, 1)) if ups is None else np.broadcast_to(np.asarray(ups, float), (m, 3)); r = unit(np.cross(U, d)); u = np.cross(d, r); sc = np.ones(m) if scale is None else np.asarray(scale, float)
        at = P[:, None] + (r[:, None] * S[None, :, :1] + u[:, None] * S[None, :, 1:]) * sc[:, None, None]
        e = unit(np.roll(S, -1, 0) - S); en = np.stack((e[:, 1], -e[:, 0]), 1); arc = np.concatenate(([0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1)))); M = m if closed else m - 1; per = 0.; rnd = self.rng.random()
        vn = unit(en + np.roll(en, 1, 0)); col, nor, uvs, tri, vv = [], [], [], [], []; base = 0
        for j in range(k):
            j2 = (j + 1) % k; L = np.linalg.norm(S[j2] - S[j]); q = np.stack((at[:, j], at[:, j2]), 1); n2 = np.stack((vn[j], vn[j2])) if smooth else np.stack((en[j], en[j]))
            nn = unit(r[:, None] * n2[None, :, :1] + u[:, None] * n2[None, :, 1:]); vv.append(q.reshape(-1, 3)); nor.append(nn.reshape(-1, 3)); uvs.append(np.stack(np.broadcast_arrays(arc[:, None], np.array((per, per + L))[None]), -1).reshape(-1, 2)); per += L
            i = np.arange(M) * 2; o = (i + 2) % (2 * m); tri.append(np.concatenate((np.stack((i, i + 1, o + 1), 1), np.stack((i, o + 1, o), 1))) + base); base += 2 * m
        vv = np.vstack(vv); self.raw(vv, np.vstack(nor), np.tile((1., tone, wear, glow), (len(vv), 1)), np.vstack(tri), np.vstack(uvs) + (rnd * 7, rnd * 3), mat, rnd)
        if cap and not closed:
            T = tessellate_polygon([[Vector((x, y, 0)) for x, y in S]])
            for i, s in ((0, -1), (m - 1, 1)): self.raw(at[i], np.tile(d[i] * s, (k, 1)), np.tile((1., tone, wear, glow), (k, 1)), T, mat=mat)

    def tubes(self, pts, r, n=8, **kw):
        a = np.linspace(0, TAU, n, endpoint=False); self.sweep(pts, np.stack((np.cos(a) * r, np.sin(a) * r), 1), smooth=True, **kw)

    def extrude(self, outline, o, X, Y, depth, bevel=.004, tone=.5, holes=(), glow=0., wear=.8, mat=None, back=True, taper=None):
        """Flat shape in the X/Y plane with real openings, bevelled on both faces. Thickness is centred on o.
        taper(xy) scales the thickness locally."""
        X, Y = unit(np.asarray(X, float)), unit(np.asarray(Y, float)); Z = np.cross(X, Y); loops = [ccw(outline)] + [ccw(h)[::-1] for h in holes]; rnd = self.rng.random(); off = np.array((rnd * 7, rnd * 3))
        if LITE: bevel = 0.
        inner = [inset(l, bevel) if bevel else l for l in loops]; T = tessellate_polygon([[Vector((x, y, 0)) for x, y in l] for l in inner]); flat = np.vstack(inner); dz = lambda p: (np.ones(len(p)) if taper is None else taper(p)) * depth / 2
        w3 = lambda p, z: o + p[:, :1] * X + p[:, 1:] * Y + np.asarray(z).reshape(-1, 1) * Z
        for s in ((1, -1) if back else (1,)): self.raw(w3(flat, dz(flat) * s), np.tile(Z * s, (len(flat), 1)), np.tile((1., tone, wear * .5, glow), (len(flat), 1)), T, flat[:, ::-1] + off, mat, rnd)
        for l, i in zip(loops, inner):
            k = len(l); e = unit(np.roll(l, -1, 0) - l); n2 = np.stack((e[:, 1], -e[:, 0]), 1); n3 = n2[:, :1] * X + n2[:, 1:] * Y; j = np.arange(k); jn = (j + 1) % k; per = np.cumsum(np.linalg.norm(np.roll(l, -1, 0) - l, axis=1))
            rows = [(l, dz(l) - bevel), (l, -(dz(l) - bevel) if back else -dz(l))]
            q = np.vstack((w3(l[j], rows[0][1][j]), w3(l[jn], rows[0][1][jn]), w3(l[jn], rows[1][1][jn]), w3(l[j], rows[1][1][j])))
            uv = np.vstack((np.stack((per, np.zeros(k)), 1), np.stack((per + .01, np.zeros(k)), 1), np.stack((per + .01, np.full(k, depth)), 1), np.stack((per, np.full(k, depth)), 1))) + off
            Q = np.concatenate((np.stack((j, j + k, j + 2 * k), 1), np.stack((j, j + 2 * k, j + 3 * k), 1))); self.raw(q, np.tile(n3, (4, 1)), np.tile((1., tone, wear, glow), (4 * k, 1)), Q, uv, mat, rnd)
            if bevel:
                for s in ((1, -1) if back else (1,)):
                    q = np.vstack((w3(l[j], (dz(l) - bevel)[j] * s), w3(l[jn], (dz(l) - bevel)[jn] * s), w3(i[jn], dz(i)[jn] * s), w3(i[j], dz(i)[j] * s))); self.raw(q, np.tile(unit(n3 + Z * s), (4, 1)), np.tile((1., tone, 1., glow), (4 * k, 1)), Q, uv, mat, rnd)

    # -- curved armour ------------------------------------------------------
    def plate(self, surf, a, b, h=.02, bevel=.007, gap=.006, tone=.5, mask=None, cut=.0, sink=.02, mat=None, wear=1., bend=None, cell=None, glow=0., warp=None, xf=None, soften=0, back=False):
        """Curved armour plate over surf. a, b: grid lines in surface parameters. mask: which grid cells exist.
        Every open edge gets a rounded, worn rim and a skirt. cut: corner chamfer as a share of the end cells.
        bend(P, N) moves points after shaping and warp(A, B) moves them on the surface, for torn metal.
        xf = (3x3 rotation, offset) then carries the finished plate away from where it was made."""
        a, b = np.asarray(a, float), np.asarray(b, float); na, nb = len(a) - 1, len(b) - 1; mk = np.ones((na, nb), bool) if mask is None else np.asarray(mask, bool)
        if soften:                                         # torn edges: drop crumbs left hanging by a corner
            q = np.pad(mk, 1, mode='edge').astype(int); mk = mk | (q[:-2, 1:-1] + q[2:, 1:-1] + q[1:-1, :-2] + q[1:-1, 2:] == 4)
            for _ in range(4): q = np.pad(mk, 1).astype(int); mk = mk & (((q[:-2, 1:-1] + q[2:, 1:-1]) > 0) & ((q[1:-1, :-2] + q[1:-1, 2:]) > 0) & (q[:-2, 1:-1] + q[2:, 1:-1] + q[1:-1, :-2] + q[1:-1, 2:] > 1) | (min(na, nb) < 3))
        if not mk.any(): return
        f = np.pad(mk, 1); ed = []
        for i, j in zip(*np.nonzero(mk)):
            if not f[i, j + 1]: ed.append((i, j, i, j + 1))
            if not f[i + 2, j + 1]: ed.append((i + 1, j, i + 1, j + 1))
            if not f[i + 1, j]: ed.append((i, j, i + 1, j))
            if not f[i + 1, j + 2]: ed.append((i, j + 1, i + 1, j + 1))
        ed = np.array(ed)
        if cell is None and surf.crease: cell = math.floor(.5 * (b[0] + b[-1]) + 1e-6)
        A, B = np.meshgrid(a, b, indexing='ij'); A, B = A.copy(), B.copy()
        if cut:
            for i, i1 in ((0, 1), (na, na - 1)):
                for j, j1 in ((0, 1), (nb, nb - 1)):
                    if self.rng.random() < .8: A[i, j] += (A[i1, j] - A[i, j]) * cut; B[i, j] += (B[i, j1] - B[i, j]) * cut
        for _ in range(soften):                            # and round the staircase the grid would leave
            for Q in (A, B):
                t, c = np.zeros_like(Q), np.zeros_like(Q); np.add.at(t, (ed[:, 0], ed[:, 1]), Q[ed[:, 2], ed[:, 3]]); np.add.at(t, (ed[:, 2], ed[:, 3]), Q[ed[:, 0], ed[:, 1]]); np.add.at(c, (ed[:, 0], ed[:, 1]), 1); np.add.at(c, (ed[:, 2], ed[:, 3]), 1)
                k = c == 2; k[[0, -1]] = False; k[:, [0, -1]] = False; Q[k] = .5 * Q[k] + .5 * t[k] / 2
        if warp is not None: A, B = warp(A, B)
        P, N = surf(A, B, cell); full = np.pad(mk, 1)
        # inward direction for vertices on an open edge
        cc = (P[:-1, :-1] + P[1:, :-1] + P[1:, 1:] + P[:-1, 1:]) / 4; ins = np.zeros_like(P); cnt = np.zeros(P.shape[:2])
        for di in (0, 1):
            for dj in (0, 1):
                m = full[1 - di:na + 2 - di, 1 - dj:nb + 2 - dj]; cnt += m; I, J = np.nonzero(m); d = cc[np.clip(I - di, 0, na - 1), np.clip(J - dj, 0, nb - 1)] - P[I, J]; ins[I, J] += unit(d)
        rim = (cnt > 0) & (cnt < 4); ins -= N * np.sum(ins * N, -1, keepdims=True); ins = unit(ins); size = min(np.linalg.norm(P[-1, nb // 2] - P[0, nb // 2]), np.linalg.norm(P[na // 2, -1] - P[na // 2, 0]))
        g, bv = min(gap * .5, size * .12), min(bevel, size * .12); k = 1.25; base = P + ins * (g * k) * rim[..., None]
        if bend is not None: base, N = bend(base, N)
        l1 = base + N * h + ins * (bv * k) * rim[..., None]; l2 = l1 + ins * (bv * 2.4) * rim[..., None]; loop = not LITE and size > bevel * 8; top = l2 if loop else l1
        du = np.linalg.norm(np.diff(P[:, nb // 2], axis=0), axis=1); dv = np.linalg.norm(np.diff(P[na // 2], axis=0), axis=1); cu, cv = np.concatenate(([0], np.cumsum(du))), np.concatenate(([0], np.cumsum(dv)))
        rnd = self.rng.random(); off = np.array((self.rng.random() * 9, self.rng.random() * 9)); uv0 = np.stack((np.interp(A, a, cu) if a[-1] > a[0] else A, np.interp(B, b, cv)), -1) + off
        idx = np.full(P.shape[:2], -1); used = cnt > 0; idx[used] = np.arange(used.sum()); vs, ns, uv = [top[used]], [N[used]], [uv0[used]]; w = np.zeros(used.sum()); w[rim[used]] = .12 if loop else .5; ws = [w * wear]; base_n = used.sum()
        I, J = np.nonzero(mk); q = np.stack((idx[I, J], idx[I + 1, J], idx[I + 1, J + 1], idx[I, J + 1]), 1); tri = [q[:, [0, 1, 2]], q[:, [0, 2, 3]]]
        ridx = np.full(P.shape[:2], -1); ridx[rim] = np.arange(rim.sum()); r = rim.sum(); rn, ri, ru = N[rim], ins[rim], uv0[rim]
        rings = ([(l1[rim], rn, .6)] if loop else []) + [(base[rim] + rn * max(h - bv, h * .4), unit(rn * .55 - ri), 1.), (base[rim] - rn * sink, unit(-ri + rn * .1), .1)]; start = base_n
        for p, n, wv in rings: vs.append(p); ns.append(n); uv.append(ru + (.7 * (h + sink) if wv == .1 else 0)); ws.append(np.full(r, wv * wear))
        x, y = ridx[ed[:, 0], ed[:, 1]], ridx[ed[:, 2], ed[:, 3]]; px, py = idx[ed[:, 0], ed[:, 1]], idx[ed[:, 2], ed[:, 3]]
        for s in range(len(rings)): cx, cy = x + start + s * r, y + start + s * r; tri += [np.stack((px, py, cy), 1), np.stack((px, cy, cx), 1)]; px, py = cx, cy
        if back: k = sum(len(q) for q in vs); vs.append((base - N * sink)[used]); ns.append(-N[used]); uv.append(uv0[used] + 3.1); ws.append(w * wear); tri += [q[:, [0, 2, 1]] + k, q[:, [0, 3, 2]] + k]
        ws = np.concatenate(ws); vs, ns = np.vstack(vs), np.vstack(ns)
        if xf is not None: o = P.reshape(-1, 3).mean(0); vs, ns = (vs - o) @ xf[0].T + o + xf[1], ns @ xf[0].T
        self.raw(vs, ns, np.stack((np.ones_like(ws), np.full_like(ws, tone), ws, np.full_like(ws, glow)), 1), np.vstack(tri), np.vstack(uv), mat, rnd)

    def armour(self, surf, us, vs, h=(.014, .024), gap=.008, bevel=.007, grid=.09, split=.3, missing=None, tone=(.42, .58), mat=None, odd=.08, notch=.18, cut=.5, depth=1, wear=1.):
        """Plates a surface in runs of large curved plates. odd: share of plates in the secondary coating."""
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
                    p, _ = surf(np.array((a, b, (a + b) / 2, (a + b) / 2)), np.array(((c + d) / 2, (c + d) / 2, c + 1e-4, d - 1e-4))); la, lb = np.linalg.norm(p[0] - p[1]), np.linalg.norm(p[2] - p[3])
                    if min(la, lb) < gap * 3: continue
                    g = grid * (2 if LITE else 1); na, nb = int(np.clip(round(la / g), 1 if LITE else 3, 10)), int(np.clip(round(lb / g), 1 if LITE else 3, 8)); mk = None
                    if not LITE and na >= 4 and R.random() < notch: mk = np.ones((na, nb), bool); s = R.choice((slice(0, 1), slice(-1, None))); mk[s, (slice(0, 1) if R.random() < .5 else slice(-1, None))] = False
                    ga, gb = np.linspace(a, b, na + 1), np.linspace(c, d, nb + 1); m = mat
                    if m is None: m = PAINT if R.random() < odd else COAT
                    self.plate(surf, ga, gb, R.uniform(*h), bevel, gap, R.uniform(*tone), mk, cut if mk is None and not LITE else 0, mat=m, wear=wear)

    def greeble(self, surf, count, u, v, size=(.02, .09), height=(.01, .07), cluster=5., thresh=.45, tone=(.25, .6), glow_chance=0., mat=STEEL):
        if LITE: count = int(count * .4)
        R = self.rng; ph = [R.uniform(0, 9) for _ in range(3)]; made = tries = 0
        while made < count and tries < count * 12:
            tries += 1; a, b = R.uniform(*u), R.uniform(*v)
            if .5 + .25 * (math.sin(a * cluster * 3.1 + ph[0]) + math.sin(b * cluster * 7.3 + ph[1]) * math.sin(a * cluster * 5.7 + ph[2])) < thresh: continue
            p, n = surf(a, b); f = surf(a + 1e-3, b)[0] - p; made += 1; hh = R.uniform(*height); sx, sz = R.uniform(*size), R.uniform(*size) * R.choice((1, 1, 2.2)); r = unit(np.cross(n, f)); f = unit(f); t = R.uniform(*tone); kind = R.random()
            if np.linalg.norm(f) < .5: continue
            if kind < .16 and not LITE:                    # tank or vent cylinder
                self.tube(p + n * sx * .3 - f * sz * .5, p + n * sx * .3 + f * sz * .5, sx * .32, sx * .32, 10, t, mat=mat)
            elif kind < .30 and not LITE:                  # pipe run
                q = [p, p + n * hh * .6, p + n * hh * .6 + f * sz * 1.6, p + f * sz * 1.6]; self.tubes(np.array(q), .004 + sx * .05, 6, ups=r, tone=t, mat=mat)
            else:
                self.box(p + n * hh * .5, (sx, hh, sz), .004, t, 0, fwd=f, up=n, taper=R.choice((1, .9, .7)), mat=mat)
                if kind > .75 and not LITE: self.box(p + n * hh, (sx * .55, hh * .5, sz * .6), .003, t * .8, 0, fwd=f, up=n, mat=mat)
            if R.random() < glow_chance: self.box(p + n * (hh + .003), (sx * .25, .006, .012), .001, .5, 1., fwd=f, up=n)

    def windows(self, surf, u0, u1, v, n, size=(.012, .022), chance=.6, depth=.02, strength=(.35, 1.), frame=True):
        """A run of small lit ports set in a dark sill."""
        R = self.rng; run = 0
        for i in range(n):
            run = (R.random() < chance) if R.random() < .35 else run
            if not run: continue
            a = u0 + (u1 - u0) * (i + .5) / n; p, m = surf(a, v); q, _ = surf(a + 1e-3, v)
            if frame and not LITE: self.box(p + m * depth, (size[1] * 1.7, .008, size[0] * 1.9), .001, .3, 0, fwd=q - p, up=m, mat=TRIM)
            self.box(p + m * (depth + .002), (size[1], .008, size[0]), .001, .5, R.uniform(*strength), fwd=q - p, up=m)

    def text(self, s, surf, u0, v0, size, flip=1, lift=.026, tone=.9, mat=PAINT, font='Barlow-Medium', across=None, grain=1.):
        """Lettering cut from a real font and laid over surf as thin geometry. Reads along +a (flip=1) or -a (flip=-1)."""
        import bpy
        path = os.path.join(HERE, '../Assets/Aetherdrift/Fonts', font + '.ttf'); c = bpy.data.curves.new('t', 'FONT'); c.body = s; c.font = bpy.data.fonts.load(path, check_existing=True); c.size = 1; c.align_x = 'CENTER'; c.align_y = 'CENTER'; c.resolution_u = 2 if LITE else 4
        o = bpy.data.objects.new('t', c); bpy.context.collection.objects.link(o); dg = bpy.context.evaluated_depsgraph_get(); me = o.evaluated_get(dg).to_mesh(); me.calc_loop_triangles()
        xy = np.array([v.co[:2] for v in me.vertices]) * size; tri = np.array([t.vertices[:] for t in me.loop_triangles]); o.evaluated_get(dg).to_mesh_clear(); bpy.data.objects.remove(o)
        p, _ = surf(u0, v0); q, _ = surf(u0 + .01, v0); w, _ = surf(u0, v0 + .02); ka, kb = .01 / np.linalg.norm(q - p), .02 / np.linalg.norm(w - p); s = (1 if (w - p)[1] > 0 else -1) if across is None else across
        P, N = surf(u0 + xy[:, 0] * ka * flip, v0 + xy[:, 1] * kb * s, math.floor(v0)); self.raw(P + N * lift, N, np.tile((1., tone, 0., 0.), (len(P), 1)), tri, xy * grain, mat)

    def engine(self, c, r, l, n=36, petals=20, glow=1.):
        """Drive bell firing along -Z: burnt inner throat, cooling tubes, clamp rings, petals."""
        c = np.asarray(c, float); z = lambda t: c - V(0, 0, 1) * t * l
        self.lathe(z(-.35), z(1), [(0, r * .86), (.2, r * .8), (.45, r * .86), (.75, r * 1.0), (1, r * 1.1), None, (1, r * 1.03)], n, .4, mat=BURNT)
        k = len(self.n); self.lathe(z(0), z(1), [(0, r * .5), (.12, r * .62), (.4, r * .84), (.75, r * .97), (1, r * 1.03)], n, .35, mat=BURNT, wear=.1); self.n[k] = -self.n[k]; self.t[k] = self.t[k][:, [0, 2, 1]]
        self.disc(z(.02), V(0, 0, -1), r * .5, n, .3, glow, mat=GLASS); self.disc(z(.04), V(0, 0, -1), r * .56, n, .3, mat=STEEL, inner=r * .4)
        for q in range(petals):
            e = V(math.cos(TAU * q / petals), math.sin(TAU * q / petals), 0); path = [(-.1, .86), (.2, .9), (.6, 1.02), (.93, 1.13)]
            self.sweep(np.array([z(t) + e * r * k for t, k in path]), np.array([(-1, -.5), (1, -.5), (.6, .6), (-.6, .6)]) * r * .075, ups=e, tone=.5, mat=BURNT if q % 4 else TRIM)
        for t, k in ((.0, .95), (.42, 1.02), (.8, 1.14)): self.lathe(z(t - .035), z(t + .035), [(0, r * k * .95), (.0, r * k), (1, r * k), (1, r * k * .95)], n, .5, mat=STEEL, wear=.7)
        self.socket('engine', z(1), r)

    def socket(self, kind, p, size=1.): self.sockets.append((kind, *map(float, p), float(size)))

    # -- output -------------------------------------------------------------
    def save(self, name, rays=40, reach=1.4, ground=.0):
        if LITE: name += '_Lite'; rays = 20
        if DRAFT: rays = 8
        v, n, c, t, uv, x = (np.vstack(q) for q in (self.v, self.n, self.c, self.t, self.uv, self.x)); n = unit(n)
        bvh = BVHTree.FromPolygons(v.tolist(), t.tolist()); R = random.Random(1)
        dirs = [Vector((R.gauss(0, 1), R.gauss(0, 1), R.gauss(0, 1))).normalized() for _ in range(rays)]; cast = bvh.ray_cast; vl, nl = v.tolist(), n.tolist(); ao = np.empty(len(v))
        for i in range(len(v)):
            m = Vector(nl[i]); o = Vector(vl[i]) + m * .004; open_ = tot = 0.
            for d in dirs:
                k = d.dot(m)
                if k < 0: d = -d; k = -k
                dist = cast(o, d, reach)[3]; tot += k; open_ += k if dist is None else k * (dist / reach) ** .8
            ao[i] = open_ / tot
        c[:, 0] = ao
        # exhaust scorches what it passes: tight blue-gold heat at the bell, wide soot trailing forward of it
        for kind, px, py, pz, s in self.sockets:
            if kind != 'engine': continue
            d = v - (px, py, pz); rad = np.hypot(d[:, 0], d[:, 1]); f = np.maximum(d[:, 2], 0)
            x[:, 1] = np.maximum(x[:, 1], np.exp(-(f / (s * 1.6)) ** 1.5) * smoothstep(s * 1.7, s * 1.05, rad)); x[:, 2] = np.maximum(x[:, 2], np.exp(-f / (s * 4.5)) * smoothstep(s * 3.4, s * 1.1, rad))
        for p, r in self.scorch: x[:, 2] = np.maximum(x[:, 2], np.exp(-(np.linalg.norm(v - p, axis=1) / r) ** 2))
        os.makedirs(OUT, exist_ok=True)
        with open(f'{OUT}/{name}.bin', 'wb') as f:
            f.write(struct.pack('<4sIII', b'AEMD', len(v), len(t), len(self.sockets))); f.write(v.astype('<f4').tobytes()); f.write(n.astype('<f4').tobytes())
            f.write((np.clip(c, 0, 1) * 255).round().astype('u1').tobytes()); f.write(t.astype('<u4').tobytes())
            for k, px, py, pz, s in self.sockets: f.write(struct.pack('<16sffff', k.encode(), px, py, pz, s))
            f.write(b'AEX1'); f.write(uv.astype('<f4').tobytes()); f.write((np.clip(x, 0, 1) * 255).round().astype('u1').tobytes())
        print(f'MODEL {name}: {len(v)} verts {len(t)} tris, bounds {v.min(0).round(2)} {v.max(0).round(2)}, AO {ao.mean():.2f}, nan {np.isnan(v).sum() + np.isnan(n).sum()}')
