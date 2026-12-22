"""What is left in the Harbour.
  LanternBroken    the Lantern snapped down her length. Group a still has some light in it; group d is dead
  LanternHeart     the thing at her core: the Lamplighters' drawing made solid, small enough to carry
  OtherArk         a second Silent Ark from the same yard: no lights, spires broken, her name cut off the hull"""
from kit2 import *
import lantern as L, gothic, vesper as VS
CUT = -.86


def snap(P): return P[:, 0] - CUT - .55 * fbm(P * (.4, 1, 1), .55, 3, 5) - .10 * fbm(P, 2.4, 3, 6)


class Snapped(Rig):
    """Builds the whole Lantern, then breaks it."""
    def disc(self, c, nrm, r, n=20, tone=.45, glow=0., mat=None, inner=0.):
        if glow:
            c = np.asarray(c, float); live = snap(c[None])[0] > .5; ring = abs(np.asarray(nrm, float)[1]) < .5; k = self.rng.random(); glow = (0 if not live else (.55 if k < .10 else .10 if k < .20 else 0.)) if ring else 0.
        super().disc(c, nrm, r, n, tone, glow, mat, inner)
    def beam(self, a, b, w, h, bevel=.006, tone=.45, up=(0, 1., 0), w2=None, h2=None, glow=0., wear=.75, mat=None): super().beam(a, b, w, h, bevel, tone, up, w2, h2, 0. if glow and (a[0] < .05 or self.rng.random() < .5) else glow * .7, wear, mat)
    def tubes(self, pts, r, n=8, **kw):
        if r == .0065:                                     # stay cables: most have parted
            a, b = np.asarray(pts[0]), np.asarray(pts[-1]); live = snap(b[None])[0] > .3 and a[1] < 0; R = self.rng
            if not live:
                for p, q in ((a, b), (b, a)):
                    if p is a and a[1] > 0: continue
                    d = unit(q - p); l = R.uniform(.35, 1.5); s = np.linspace(0, 1, 14)[:, None]; u = unit(V(R.gauss(0, 1), R.gauss(0, 1), R.gauss(0, 1))); super().tubes(p + d * l * s * (1 - .45 * s) + u * l * .55 * s ** 2 + np.cross(d, u) * .12 * l * np.sin(s * 7) * s, r * 1.1, 6, **kw)
                return
            r *= 1.1
        super().tubes(pts, r, n, **kw)
    def lathe(self, a, b, rows, n=24, *r, **k): super().lathe(a, b, rows, max(8, int(n * .55)), *r, **k)
    def save(self, *a, **k): pass


@steady
def stump(M, p, d, s, grp, seed):
    """The end of a snapped member: dark frame ends, bent rods, a rag of plating."""
    M.grp = grp; d, x, y = frame(d); R = M.rng; M.box(p - d * s * .25, (s * 1.0, s * 1.0, s * .5), s * .04, .3, fwd=d, up=y, mat=BURNT)
    key = R.random()
    for i in range(9 if not LITE else 4): R.seed(f'{key}.{i}'); q = p + x * R.uniform(-.5, .5) * s + y * R.uniform(-.5, .5) * s; l = R.uniform(.5, 2.4) * s; u = x * R.gauss(0, 1) + y * R.gauss(0, 1); t = np.linspace(0, 1, 8)[:, None]; Rig.tubes(M, q + d * l * t + u * l * .28 * t ** 2, s * R.uniform(.035, .08), 6, tone=.4, mat=R.choice((STEEL, BURNT, TRIM)))
    for i in range(4): R.seed(f'{key}+{i}'); q = p + (x * R.gauss(0, .4) + y * R.gauss(0, .4)) * s + d * s * R.uniform(-.1, .5); w = s * R.uniform(.25, .6); f = frame(d + V(R.gauss(0, .5), R.gauss(0, .5), R.gauss(0, .5))); M.extrude([(-w, -w * .4), (-w * .3, -w * .46), (-w * .22, -w * .30), (w * .4, -w * .5), (w * R.uniform(.5, .8), -w * .12), (w * R.uniform(.7, 1.1), w * .1), (w * .35, w * .22), (w * .2, w * .5), (-w * .2, w * .34), (-w * .7, w * .3)], q, f[0], f[1], s * .06, s * .012, .5, mat=COAT, wear=1.2)
    M.scorch.append((p, s * 2.2))


for _n in ('disc', 'beam', 'tubes', 'lathe'): setattr(Snapped, _n, steady(getattr(Snapped, _n)))


def broken():
    old = L.Model; L.Model = Snapped; made = []; init = Snapped.__init__
    def keep(self, seed): init(self, seed); made.append(self)
    Snapped.__init__ = keep; L.lantern(); L.Model = old; Snapped.__init__ = init; M = made[0]; M.socket = lambda *a: None; M.sockets = []; R = M.rng; M.flat()
    # her upper spire broke at the second collar and went with the dead half
    top = lambda P: 1.72 + .30 * P[:, 0] + .16 * fbm(P, 3.5, 4, 8) - P[:, 1]; col = lambda P: np.hypot(P[:, 0], P[:, 2]); spire = lambda P: np.minimum(.62 - col(P), -top(P))
    # the wound in her side, where the heart shows: plates and lining peeled away toward the break
    wound = lambda P: np.maximum(np.maximum(np.abs(P[:, 1] + .02) / 1.05 - .72, (P[:, 0] + .16) * 1.4) + .10 * fbm(P, 4., 4, 9), (.62 - col(P)) * -1.)
    M.carve(lambda P, N: np.where(col(P) < .62, wound(P), 1.), .016, lambda P: P * (1, 0, 1) + 1e-6, fine=.13, tone=.42)
    v, n, c, t, uv, x, g, k = M.flat(); arr, rest, pos, neg, _, _ = M.split(lambda P, N: np.where(col(P) < .62, top(P), np.minimum(snap(P), 9.)), np.ones(len(t), bool), .25); b = len(arr[0]); u, inv = np.unique(neg, return_inverse=True); new = [a[u].copy() for a in arr]; new[5][:] = ord('d'); new[2][:, 3] = 0; M._store([np.concatenate((p, q)) for p, q in zip(arr, new)], np.vstack((pos, inv.reshape(-1, 3) + b)))
    # inside the wound: ribs, an empty lining behind, and three arms that held the heart
    M.grp = 'a'; k0 = len(M.n); M.lathe(V(0, -1.2, 0), V(0, 1.2, 0), [(0, .24), (.3, .36), (.5, .385), (.7, .36), (1, .24)], 40, .22, mat=BURNT); M.n[k0] = -M.n[k0]; M.t[k0] = M.t[k0][:, [0, 2, 1]]; M.flat(); M.carve(lambda P, N: np.where((col(P) < .39) & (np.abs(P[:, 1]) < 1.21) & (np.sum(N * P * (1, 0, 1), 1) < 0), P[:, 0] + .10 + .06 * fbm(P, 5, 3, 3), 1.), 0, None, frm=(BURNT,), fine=.08)
    for y in np.linspace(-.78, .78, 9): a = np.linspace(math.pi * .5 + .25, math.pi * 1.5 - .25, 16) + R.gauss(0, .05); s = R.uniform(.0, .25); a = a[a < math.pi * 1.5 - .25 - s * 2]; r = float(np.interp(abs(y), [0, .8], [.40, .33])); M.sweep(np.stack([V(math.cos(q) * r, y, math.sin(q) * r) for q in a]), RIB * (.022, .040), ups=np.stack([V(math.cos(q), 0, math.sin(q)) for q in a]), tone=.5, mat=TRIM, wear=.9)
    for y, s in ((.30, 1), (-.30, -1)):
        for b_ in (.3, 2.4, 4.4): e = V(math.cos(b_), 0, math.sin(b_)); M.beam(V(0, y + s * .14, 0) + e * .30, V(0, y * .72, 0) + e * .10, .022, .030, .003, .55, mat=TRIM, wear=1.)
        M.lathe(V(0, y * .75, 0), V(0, y * 2.4, 0), [(0, .10), (.12, .11), (.3, .05), (1, .045)], 22, .55, mat=TRIM)
    for _ in range(12): p = V(-.30, R.uniform(-.7, .7), R.uniform(-.25, .25)); s = np.linspace(0, 1, 9)[:, None]; u = V(R.gauss(0, .3), R.gauss(0, .5), R.gauss(0, .4)); Model.tubes(M, p + V(-1, 0, 0) * R.uniform(.15, .55) * s + u * .35 * s ** 2, R.choice((.007, .011, .016)), 6, tone=.4, mat=R.choice((STEEL, TRIM, BURNT)))
    M.scorch.append((V(-.4, .1, 0), .55)); M.flat()
    # stumps where each ring and spoke parted
    P = lambda a, r: V(math.cos(a) * r, 0, math.sin(a) * r)
    for f, s in zip(L.MOTIF['rings'], (1.25, .9, .66)):
        r = L_RAD * f; a = np.linspace(0, TAU, 2000); q = snap(np.stack((np.cos(a) * r, 0 * a, np.sin(a) * r), 1)); i = np.flatnonzero(np.sign(q[1:]) != np.sign(q[:-1]))
        for j in i: up = 1 if q[j + 1] > q[j] else -1; e = V(-math.sin(a[j]), 0, math.cos(a[j])) * up; stump(M, P(a[j], r) - e * .0, -e, .15 * s, 'a', j); stump(M, P(a[j], r), e, .15 * s, 'd', j)
    stump(M, V(-.02, 1.75, 0), UP, .22, 'a', 1); stump(M, V(-.02, 1.72, 0), -UP, .20, 'd', 2)
    M.flat(); gs = lambda P: np.abs(snap(P)); bend = lambda P, s: P + V(0, s, .25 * s) * (np.exp(-gs(P) / .75) * smoothstep(.6, 1.6, col(P)))[:, None]; M.move(lambda P: bend(P, .30), grp='a')
    Q = rotm(V(.25, .1, 1), -15) @ rotm(UP, 5); far = lambda P: np.where((col(P) < .75)[:, None], ((P - V(0, 1.75, 0)) @ rotm(V(.5, 0, 1), 58).T + V(-1.35, 2.35, .55)), bend(P, -.34) @ Q.T + V(-1.05, -.62, .42)); M.move(far, grp='d'); M.scorch = [(s, r) for s, r in M.scorch]
    # small wreckage in the gap
    for i in range(46):
        R.seed(f'gap{i}'); s = R.uniform(.02, .11) * R.uniform(.4, 1)
        if LITE and s < .045: continue
        p = V(CUT - .5 + R.gauss(0, .55), R.gauss(0, .5), R.uniform(-4.2, 4.2)); m = R.randint(8, 13); f = frame(V(R.gauss(0, 1), R.gauss(0, 1), R.gauss(0, 1))); M.grp = 'd'; M.extrude([(math.cos(q) * s * R.uniform(.45, 1.15) * 1.25, math.sin(q) * s * R.uniform(.45, 1.) * .8) for q in np.linspace(0, TAU, m, endpoint=False)], p, f[1], f[2], s * .16, s * .03, .5, mat=R.choice((COAT, STEEL, TRIM)), wear=1.2)
    M.stain(lambda P, N: smoothstep(1.4, .0, gs(P)) * (.5 + .5 * fbm(P, 2.2, 3, 4)) * .75, 'soot', grp='a'); M.stain(lambda P, N: smoothstep(-.1, .6, fbm(P, 1.1, 4, 14)) * .6, 'soot', grp='d'); del M.socket; M.socket('heart', (0, 0, 0), .42); M.socket('nav', (3.6, .55, 2.9), .045); Rig.save(M, 'LanternBroken', rays=26, reach=1.4)


L_RAD = 4.64


def heart():
    """Unit size: about one across. The derelict's stone and bronze, not ours: Earth only built the box round it."""
    M = Rig(812); R = M.rng; ns = 9; m, w = (40, 80) if not LITE else (16, 32)
    th, ph = np.meshgrid(np.linspace(0, math.pi, m), np.linspace(0, TAU, w + 1), indexing='ij'); n = np.stack((np.sin(th) * np.cos(ph), np.cos(th), np.sin(th) * np.sin(ph)), -1).reshape(-1, 3); f = fbm(n, 3.4, 5, 3); vein = np.exp(-(np.abs(fbm(n, 2.2, 4, 6)) / .055) ** 2); rad = .150 + .006 * f; g = np.clip(.05 + .55 * vein + .07 * f, .03, 1); i = (np.arange(m - 1)[:, None] * (w + 1) + np.arange(w)).ravel()
    M.raw(n * rad[:, None], n, np.stack((np.ones(len(n)), np.full(len(n), .5), 0 * g, g), 1), np.concatenate((np.stack((i, i + 1, i + w + 2), 1), np.stack((i, i + w + 2, i + w + 1), 1))), mat=GLASS)
    # nine ribs, bowed like the derelict's spokes, closing over it
    for k in range(ns):
        b = TAU * (k + .5) / ns; e = V(math.cos(b), 0, math.sin(b)); a = np.linspace(-1.30, 1.30, 34 if not LITE else 14); p = np.stack([e * (.26 * math.cos(q) ** .85 + .012) + UP * math.sin(q) * .43 for q in a]); d = unit(np.gradient(p, axis=0)); u = np.stack([np.cross(q, np.cross(e, UP)) for q in d]); u = u * np.sign(np.sum(u * p, 1))[:, None]; M.sweep(p, np.array([(-.5, -.5), (.5, -.5), (.5, .1), (.2, .5), (-.2, .5), (-.5, .1)]) * (.040, .050), ups=u, scale=.55 + .5 * np.cos(a), tone=.54, mat=SHELL, wear=.8)
        q = p + u * .026; M.sweep(q, SQ * (.008, .010), ups=u, scale=.6 + .5 * np.cos(a), tone=.65, mat=TRIM)
    # three rings, lamps in fours
    for r, y, lamps, s in ((.47, 0, 72, 1.), (.336, .13, 48, .78), (.336, -.13, 48, .78)):
        a = np.linspace(0, TAU, 109 if not LITE else 45)[:-1]; M.sweep(np.stack((np.cos(a) * r, 0 * a + y, np.sin(a) * r), 1), np.array([(-.5, -.35), (-.1, -.5), (.4, -.3), (.5, 0), (.4, .3), (-.1, .5), (-.5, .35)]) * (.055 * s, .060 * s), closed=True, tone=.55, mat=SHELL, wear=.8)
        for z in (-1, 1): M.sweep(np.stack((np.cos(a) * (r + .010 * s), 0 * a + y + z * .031 * s, np.sin(a) * (r + .010 * s)), 1), SQ * (.012, .009), closed=True, tone=.65, mat=TRIM)
        for q in range(lamps):
            g_, k = divmod(q, 4); b = TAU * (g_ + .14 + k * .24) / (lamps / 4); e = V(math.cos(b), 0, math.sin(b)); c = e * (r + .027 * s) + UP * y
            if not LITE: M.lathe(c - e * .004, c + e * .018, [(0, .0095 * s), (.7, .0088 * s), None, (.7, .0060 * s), (.2, .0050 * s)], 9, .62, mat=TRIM)
            if (q * 7) % 11 < 2: M.disc(c + e * .004, e, .0052 * s, 8, .5, .45, mat=GLASS)
        for k in range(ns): b = TAU * (k + .5) / ns; e = V(math.cos(b), 0, math.sin(b)); M.beam(e * (.245 if y == 0 else .232) + UP * y, e * (r - .02 * s) + UP * y, .014, .024, .002, .55, mat=TRIM, wear=.8)
    for s in (1, -1): M.lathe(UP * s * .30, UP * s * .60, [(0, .035), (.10, .085), (.24, .095), None, (.24, .070), (.45, .052), None, (.45, .062), (.52, .062), None, (.52, .032), (.8, .016), (1, .002)], 36, .58, mat=TRIM, wear=.8); M.lathe(UP * s * .405, UP * s * .44, [(0, .055), None, (0, .092), (1, .088), None, (1, .05)], 36, .55, mat=SHELL)
    # what Earth added: one clamp band, terminals, a cut cable each side
    a = np.linspace(-.5, .5, 12); M.sweep(np.stack((np.cos(a) * .505, 0 * a, np.sin(a) * .505), 1), SQ * (.018, .10), tone=.6, mat=PAINT, wear=1.)
    for b in (-.42, .42): e = V(math.cos(b), 0, math.sin(b)); M.box(e * .52, (.05, .12, .05), .005, .5, fwd=e, mat=STEEL, wear=1.); d = V(e[0], -.5 * np.sign(b), e[2]); M.pipe(smooth_path([e * .54, e * .60 + UP * .02, e * .66 + d * .05, e * .68 + d * .16], 14), .014, 8, tone=.4, mat=STEEL); M.disc(e * .68 + d * .16, d, .010, 8, .7, mat=TRIM)
    M.stain(lambda P, N: smoothstep(.1, .6, fbm(P, 5, 4, 4)) * .35, 'soot', frm=(SHELL, TRIM)); M.save('LanternHeart', rays=44, reach=.35)


# ---------------------------------------------------------------------------
SHIP = [(-4.4, .52, .50, .50, 0), (-3.6, .74, .66, .66, 0), (-2.0, .80, .80, .72, 0), (-.4, .66, .74, .62, 0), (1.6, .50, .60, .48, 0), (3.4, .33, .42, .33, -.02), (4.8, .17, .24, .2, -.05), (6.0, .05, .08, .08, -.08)]


class Wreck(Rig):
    """The Vesper's own drawings, built once more and left out in the cold."""
    slim, rows = .07, 1
    def text(self, s, surf, u0, v0, size, *a, **k): self.names = getattr(self, 'names', []) + [(surf(u0, v0)[0], size * len(s) * .36 + .05, size * .78)]
    def socket(self, *a): return
    def windows(self, surf, u0, u1, v, n, *a, **k): super().windows(surf, u0, u1, v, n // 3, *a, **{**k, 'frame': False})
    def greeble(self, surf, count, *a, **k): super().greeble(surf, int(count * .2), *a, **k)
    def armour(self, surf, us, vs, **k): super().armour(surf, us, vs, **{**k, 'grid': k.get('grid', .09) * 3.4, 'cut': .3, 'missing': (lambda z, v, q=k.get('missing'): max(q(z, v) if q else 0, .05))})
    def engine(self, c, r, l, n=36, petals=20, glow=1.): super().engine(c, r, l, 20, 8, 0.)
    def save(self, *a, **k): pass


def ark():
    made = []; old = VS.Model, gothic.octaspire, VS.LITE, gothic.LITE
    def make(seed): made.append(Wreck(seed)); return made[-1]
    lite = [True]; spires = []; octa = gothic.octaspire
    def spire(M, c, w, h, detail=2): spires.append((np.array(c, float), w, h)); return octa(M, c, w, h, 0 if w < .2 else 1)
    keel = VS.core; VS.core = lambda M, prof, st, z0, z1, k=.94, n=40, dx=0.: keel(M, prof, st, z0, z1, k, 7, dx); VS.Model = make; gothic.octaspire = spire; VS.LITE = gothic.LITE = True; R = random.Random(5); np_c = lambda P, c: np.hypot(P[:, 0] - c[0], P[:, 2] - c[2])
    try: VS.vesper()
    finally: VS.Model, gothic.octaspire, VS.LITE, gothic.LITE = old; VS.core = keel
    M = made[0]; M.c = [np.column_stack((c[:, :3], 0 * c[:, 3])) for c in M.c]; M.flat(); M.sockets = []; M.scorch = []; O = outward()
    # spires: snapped at different heights, one gone from the belfry up
    cuts = [(c, w, c[1] + h * f) for (c, w, h), f in zip(spires, (.16, .55, -.6, .30, .85, .1, .62, .4, .3, .5)) if True]
    def standing(P, N):
        d = np.full(len(P), 1.)
        for c, w, y in cuts: near = np_c(P, c) < w * .95 + .03; d = np.where(near, np.minimum(d, y - P[:, 1] + w * .5 * fbm(P, 1.5 / max(w, .12), 3, 3)), d)
        return d
    M.carve(standing, .012, lambda P: np.stack((P[:, 0], 0 * P[:, 0], P[:, 2] + 2.4), 1) + 1e-6, fine=.30, tone=.4)
    # name plates: a torch took them, port and starboard, roof and quarter
    S = hull(VS.NAVE, SHIP); plates = M.names
    def named(P, N):
        d = np.full(len(P), 9.)
        for c, hz, hy in plates: q = P - c; e = np.maximum(np.maximum(np.abs(q[:, 2]) - hz, np.hypot(q[:, 0], q[:, 1]) - hy * 1.25), 0) - .0; d = np.minimum(d, np.maximum(np.abs(q[:, 2]) - hz, np.hypot(q[:, 0], q[:, 1]) - hy * 1.25))
        return d + .02 * fbm(P, 4, 2, 21)
    M.carve(named, .022, O, frm=(COAT, STEEL, TRIM), fine=.45, tone=.45); [M.scorch.append((c, hz * .8)) for c, hz, hy in plates]
    for c, hz, hy in plates:                               # what the plates were bolted to
        s_ = 1 if c[0] > 0 else -1; big = min(plates, key=lambda q: np.linalg.norm(q[0] - c)); near = lambda a, b: V(c[0], c[1], a) + (V(s_ * .30, 1, 0) if abs(c[0]) < .5 else V(0, 1, 0)) * b - V(s_ * .06, .05 if abs(c[0]) < .5 else 0, 0)
        for a in np.linspace(c[2] - hz * .8, c[2] + hz * .8, 5): M.beam(near(a, -hy * 1.2), near(a, hy * 1.2), .018, .03, 0, .45, up=V(s_, 0, 0), mat=STEEL)
    # one long opening along the starboard flank, port outrigger broken off short
    n1 = lambda P: fbm(P, 1.6, 4, 31); M.carve(lambda P, N: np.sqrt(((P[:, 2] + .5) / .85) ** 2 + ((P[:, 1] + .22) / .30) ** 2 + (np.minimum(P[:, 0] - .7, 0) / .5) ** 2) * .5 - .5 + .35 * n1(P) + np.where(P[:, 0] < 0, 9, 0), .03, O, frm=(COAT, STEEL, TRIM, GLASS), fine=.34, tone=.4)
    M.carve(lambda P, N: np.where(P[:, 0] < -1.12, .15 - P[:, 2] + .5 * n1(P), 1.), .02, outward(-1.42), fine=.34, tone=.4)
    for z in np.arange(-1.3, .4, .13): p, n = S(z, 5.); v = np.linspace(3.6, 6.4, 12); q, nn = S(np.full(12, z), v); M.sweep(q - nn * .05, RIB * (.022, .05), ups=nn, tone=.5, mat=STEEL, wear=1.)
    for v in (4.3, 5.1, 5.8): z = np.linspace(-1.5, .6, 14); q, nn = S(z, np.full(14, v)); M.pipe(q - nn * .07, .012, 6, tone=.45, mat=STEEL)
    for y in (-.05, -.24, -.42): M.box(V(.30, y, -.5), (.62, .010, 1.7), .001, .4, mat=STEEL)
    for c, w, y in cuts: 
        for _ in range(4): a = R.uniform(0, TAU); b = c * (1, 0, 1) + V(math.cos(a) * w * .3, y - .02, math.sin(a) * w * .3); s = np.linspace(0, 1, 7)[:, None]; Model.tubes(M, b + UP * w * R.uniform(.2, .8) * s + V(R.gauss(0, .5), -.2, R.gauss(0, .5)) * w * s ** 2, .006, 5, tone=.4, mat=STEEL)
    # frost and dust: paint is the frost, its tone how thick it lies. It keeps to upper faces, sheltered corners and the cold side.
    v, n, c, t, uv, x, *_ = M.flat(); f = fbm(v * (1, 1, .55), 1.5, 5, 41); g = fbm(v, 7., 4, 42); lie = smoothstep(.10, 1.05, n[:, 1] * .72 + f * 2.3 + .30 * g - .02) * .62 + smoothstep(.25, .6, f + .3 * g) * .16; ids = np.round(x[:, 0] * 255 / 16).astype(int); skin = np.isin(ids, (COAT, STEEL, PAINT)); T0 = lie[t].mean(1) > .10; take = np.zeros(len(v), bool); take[t[T0].ravel()] = True
    u = take & skin; x[u, 0] = PAINT * 16 / 255; c[u, 1] = np.clip(lie[u], 0, 1); c[u, 2] *= .5; tr = ids == TRIM; c[tr, 1] = .25 + .4 * lie[tr]; M.stain(lambda P, N: smoothstep(.1, .6, fbm(P * (1, 1, .3), 1.1, 4, 43)) * .5 * smoothstep(.3, -.4, N[:, 1]), 'soot'); Rig.save(M, 'OtherArk', rays=26)


def harbour(): broken(); heart(); ark()
