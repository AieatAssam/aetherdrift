"""The Vesper: a matte black ark with a cathedral on its back. 11,000 asleep, 312 awake."""
from gothic import *

# Pointed nave roof, steep walls, sharp keel. Clockwise from the ridge.
NAVE = [(0, 1), (.26, .74), (.55, .46), (.92, .24), (1, .02), (.94, -.2), (.6, -.5), (.24, -.78),
        (0, -1), (-.24, -.78), (-.6, -.5), (-.94, -.2), (-1, .02), (-.92, .24), (-.55, .46), (-.26, .74)]
BAYS = [-4.4, -3.85, -3.2, -2.5, -1.85, -1.15, -.5, .05, .6, 1.2, 1.8, 2.45, 3.0, 3.55, 4.1, 4.6, 5.1, 5.55, 6.0]


def core(M, prof, st, z0, z1, k=.94, n=40, dx=0.):
    C = hull(prof, [(z, w * k, t * k, b * k, y) for z, w, t, b, y in st], .05, dx)
    for v in range(len(prof)): M.plate(C, np.linspace(z0, z1, n), np.array((v, v + .5, v + .999)), 0, 0, 0, .18, sink=.0, mat=STEEL, wear=.0)
    return C


def rib(M, S, z, v0, v1, w=.036, h=.05, n=14, lift=.012, mat=TRIM, tone=.5):
    v = np.linspace(v0, v1, n if not LITE else n // 2); p, m = S(np.full(len(v), z), v); d = unit(np.gradient(m, axis=0) * 0 + m); M.sweep(p + d * lift, np.array([(-.5, -.5), (.5, -.5), (.34, .5), (-.34, .5)]) * (w, h), ups=d, tone=tone, mat=mat, wear=.9)


def gallery(M, S, z0, z1, v0, v1, n, holes=4, lit=.55, glow=(.04, .24)):
    """Arcade of lancets along a hull facet, set back under the eaves."""
    for a, b in zip(np.linspace(z0, z1, n + 1), np.linspace(z0, z1, n + 1)[1:]):
        m = (a + b) / 2; lo, hi = (v0, v1) if S(m, v0)[0][1] < S(m, v1)[0][1] else (v1, v0); p, q = S(m, lo)[0], S(m, hi)[0]; Y = unit(q - p); N = S(m, (lo + hi) / 2)[1]; Z = unit(S(b, lo)[0] - S(a, lo)[0]); X = Z if np.dot(np.cross(Z, Y), N) > 0 else -Z
        wall(M, p - N * .012, X, Y, np.linalg.norm(S(b, lo)[0] - S(a, lo)[0]) * .985, np.linalg.norm(q - p), holes, .022, lit, glow, M.rng.uniform(.4, .6), 2, .62)


def flying(M, a, b, z, t=.05):
    """Flying buttress in the XY plane from a (hull) down to b (outrigger): arched below, pierced by roundels."""
    X = V(math.copysign(1, b[0] - a[0]), 0, 0); L = abs(b[0] - a[0]); H = a[1] - b[1]; u = np.linspace(0, 1, 13 if not LITE else 6)
    top = np.stack((u * L, H * (1 - u) ** .85 + .055), 1); bot = np.stack((u * L, -.17 * (1 - u) ** 2 + H * (1 - u) ** .85 - .035 + .11 * np.sin(np.pi * u) * (1 - u) - .05 * u ** 4), 1); holes = []
    if not LITE:
        for c in (.12, .29, .47): i = np.interp(c, u, (top[:, 1] + bot[:, 1]) / 2); r = np.interp(c, u, top[:, 1] - bot[:, 1]) * .27; holes.append([(c * L + math.cos(k) * r, i + math.sin(k) * r) for k in np.linspace(0, TAU, 10, endpoint=False)])
    o = V(a[0], b[1], z); M.extrude(np.vstack((bot, top[::-1])), o, X, UP, t, .005, .5, holes, mat=COAT, wear=1.)
    p = np.stack([o + X * x + UP * (y + .006) for x, y in top]); M.sweep(p, np.array([(-.5, -.5), (.5, -.5), (.3, .5), (-.3, .5)]) * (t * 1.5, .02), tone=.6, mat=TRIM, wear=1.)


def fin(M, z0, y0, h, l):
    """Keel blade: a closed, plain radiator with a pale leading edge. Seen small and against black, so nothing on it may let the sky through or break up its outline."""
    keep, M.rng = M.rng, random.Random(int(h * 1000))
    X, Y = V(0, 0, 1), V(0, -1, 0); o = V(0, y0, z0); le = lambda f: l * (.55 - .62 * f ** 1.35); te = lambda f: -l * (.52 + .16 * f ** 1.5); fs = np.linspace(0, 1, 16); D = .11
    out = [(te(f), h * f) for f in fs] + [(le(f), h * f) for f in fs[::-1]]; tp = lambda p: 1 - .62 * p[:, 1] / h; th = lambda f: D / 2 * (1 - .62 * f)
    # Two radiator panels a side, sunk between a middle spar and the frame: five broad louvres each, in the same coat, so far away they are only a tone.
    M.extrude(out, o, X, Y, D * .72, .006, .62, mat=COAT, wear=.15, taper=tp); mid = lambda f: te(f) + (le(f) - te(f)) * .40; holes = []
    for a, b in ((lambda f: te(f) + l * .06, lambda f: mid(f) - l * .035), (lambda f: mid(f) + l * .035, lambda f: te(f) + (le(f) - te(f)) * .80)):
        f0, f1 = .07, .90; fr = np.linspace(f0, f1, 9); holes.append([(a(f), h * f) for f in fr] + [(b(f), h * f) for f in fr[::-1]])
        for s in (1, -1):
            for j in range(5):
                f = f0 + (f1 - f0) * (j + .5) / 5; w = h * (f1 - f0) / 5 * .80; t = th(f) * .74; p, q = o + X * a(f) + Y * h * f + V(s * t, 0, 0), o + X * b(f) + Y * h * f + V(s * t, 0, 0)
                M.beam(p, q, w, .010, .003, .56, up=V(s, 0, .0) + Y * -.10, mat=COAT, wear=.10)
    M.extrude(out, o, X, Y, D, .008, .55, holes, mat=COAT, wear=.45, taper=tp)
    # One unbroken pale strip down the leading edge and round the tip.
    p = np.array([o + X * (le(f) - l * .012) + Y * h * f for f in np.linspace(0, 1, 28)]); M.sweep(p, np.array([(-.5, -.5), (.5, -.5), (.5, .1), (.2, .7), (-.2, .7), (-.5, .1)]) * (D * 1.16, .055), ups=X, scale=np.linspace(1, .46, 28), tone=.90, mat=PAINT, wear=1.)
    p = np.array([o + X * x + Y * (h * .995) for x in np.linspace(le(1), te(1) - l * .01, 8)]); M.sweep(p, np.array([(-.5, -.5), (.5, -.5), (.5, .5), (-.5, .5)]) * (D * .50, .026), ups=Y, tone=.50, mat=PAINT, wear=.2)
    M.socket('nav', o + Y * (h + .015) + X * (te(1) + le(1)) / 2, .026); M.rng = keep


def vesper():
    M = Model(7); R = M.rng; side = lambda v, s: v if s > 0 else 16 - v
    st = [(-4.4, .52, .50, .50, 0), (-3.6, .74, .66, .66, 0), (-2.0, .80, .80, .72, 0), (-.4, .66, .74, .62, 0), (1.6, .50, .60, .48, 0),
          (3.4, .33, .42, .33, -.02), (4.8, .17, .24, .2, -.05), (6.0, .05, .08, .08, -.08)]
    S = hull(NAVE, st); C = core(M, NAVE, st, -4.4, 6.0)
    def missing(z, v):
        w = v if v < 8 else 16 - v
        if 3 < w < 4 and -3.85 < z < 4.1: return 1.        # lancet galleries
        if 5 < w < 6 and -.5 < z < .6: return 1.           # hangar mouths
        if w < 2 and -3.3 < z < -1.3: return 1.            # under the cathedral
        return .015
    M.armour(S, BAYS, list(range(17)), h=(.016, .026), gap=.011, bevel=.008, grid=.085, split=.30, missing=missing, tone=(.36, .58), odd=.0, notch=.22)
    # secondary armour belts: broad overlapping strakes along the shoulder and the turn of the bilge
    for s in (1, -1):
        for v0, v1, z0, z1, n in ((4.08, 4.62, -4.2, 3.6, 13), (6.15, 6.85, -4.1, 2.9, 10)):
            zz = np.linspace(z0, z1, n + 1)
            for a, b in zip(zz, zz[1:]): a0, a1 = sorted((side(v0, s), side(v1, s))); M.plate(S, np.linspace(a, b, 8), np.linspace(a0, a1, 4), .046, .010, .02, R.uniform(.34, .52), cut=.7, sink=.03, mat=COAT if R.random() < .85 else STEEL)
        gallery(M, S, -3.84, 4.08, side(3.02, s), side(3.98, s), 13, 5)
        M.windows(S, -3.9, -.6, side(4.84, s), 84, chance=.5, depth=.026); M.windows(S, .7, 3.3, side(4.84, s), 66, chance=.45, depth=.026); M.windows(S, -3.0, 2.4, side(5.5, s), 120, (.009, .014), .22, .026)
        # eaves cornice and gutter pipes tie the bays together
        z = np.linspace(-4.3, 4.6, 60 if not LITE else 24)
        for v, w, h, l in ((2.97, .045, .035, .03), (4.03, .035, .028, .03)): p, n = S(z, np.full(len(z), side(v, s))); M.sweep(p + n * l, np.array([(-.5, -.5), (.5, -.5), (.4, .3), (0, .5), (-.4, .3)]) * (w, h), ups=n, tone=.55, mat=TRIM, wear=.9, scale=np.interp(z, [-4, 0, 4.6], [1, 1, .5]))
        for v in (2.72, 2.80): p, n = S(z, np.full(len(z), side(v, s))); M.tubes(p + n * .032, .0075, 6, ups=n, tone=.5, mat=STEEL)
        for z0 in np.arange(-3.6, 4.2, .52):               # pinnacles along the eaves, clear of her name
            if 2.2 < z0 < 3.2: continue
            p, _ = S(z0, side(2.98, s)); k = np.interp(z0, [-2, 4.2], [1, .55]); pinnacle(M, p + V(0, .01, 0), .085 * k, .34 * k)
        # hangar: lit deck behind a hazard-edged mouth
        a0, a1 = sorted((side(5.0, s), side(6.0, s)))
        M.plate(C, np.linspace(-.5, .6, 8), np.linspace(a0 + .02, a1 - .02, 4), -.03, 0, 0, .3, mat=STEEL)
        for v in (.12, .5, .88): p, n = S(np.linspace(-.44, .54, 6), np.full(6, a0 + v)); M.sweep(p - n * .02, np.array([(-.5, -.5), (.5, -.5), (.5, .5), (-.5, .5)]) * .012, ups=n, tone=.5, glow=.07, mat=GLASS)
        for z0 in np.arange(-.45, .6, .15): rib(M, S, z0, a0 + .02, a1 - .02, .02, .03, 5, .0, STEEL, .5)
        for v in (a0 + .015, a1 - .015):
            for k in range(26):
                z0 = -.48 + k * 1.06 / 26; q, n = S(np.array((z0, z0 + 1.06 / 26)), np.full(2, v)); M.box(q.mean(0) + n[0] * .024, (.034, .01, 1.05 / 26), .001, .95 if k % 2 else .08, fwd=q[1] - q[0], up=n[0], mat=PAINT)
        M.text('VESPER', S, 2.72, side(2.34, s), .15, s, .034, .85, PAINT); M.text('VESPER', S, -.95, side(4.36, s), .115, s, .049, .62, PAINT)
        M.text('ARK 11', S, -4.12, side(4.36, s), .07, s, .049, .6, PAINT)
    # transverse ribs carry the roof; plates between them stay calm
    for z in BAYS[1:16]:
        if -3.3 < z < -1.2:
            rib(M, S, z, 2.0, 2.96); rib(M, S, z, 13.04, 14.0)
        else: rib(M, S, z, .04, 2.96); rib(M, S, z, 13.04, 15.96)
        rib(M, S, z, 6.95, 9.05, .03, .04, 10, .012, STEEL)
    for a, b in zip(np.arange(-1.15, 4.5, .47), np.arange(-.68, 5., .47)): cresting(M, S(a, 0)[0] + UP * .012, S(b, 0)[0] + UP * .012, UP, np.interp(a, [-1, 4.5], [.075, .04]), 10, .016)
    for z in (-.5, .6, 1.8, 3.0, 4.1): pinnacle(M, S(z, 0)[0], np.interp(z, [0, 4.1], [.075, .045]), np.interp(z, [0, 4.1], [.26, .15]))
    for s in (1, -1): M.greeble(S, 60, (-1.0, 3.3), sorted((side(1.15, s), side(1.8, s))), (.02, .06), (.03, .06), thresh=.66)
    M.greeble(S, 330, (-4.2, 3.2), (6.9, 9.1), (.02, .09), (.035, .10), thresh=.52)
    # keel spine: pipes and hanging masts
    for v in (7.6, 8.4): z = np.linspace(-4.1, 3.2, 40); p, n = S(z, np.full(40, v)); M.tubes(p + n * .045, .015, 8, ups=n, tone=.45, mat=STEEL)

    # ---- the cathedral ----
    y0 = .62; M.box(V(0, y0 + .10, -2.28), (1.02, .42, 2.02), .014, .32, taper=.94); M.box(V(0, y0 + .33, -2.28), (.98, .05, 2.0), .008, .6, mat=TRIM)
    for s in (1, -1):
        X = V(0, 0, -s); wall(M, V(s * .432, y0 + .34, -2.28), X, UP, 1.84, .30, 23, .03, .7, tone=.5, rows=3); wall(M, V(s * .515, y0 - .08, -2.28), X, UP, 1.9, .24, 28, .03, .55, tone=.45, rows=2)
        M.sweep(np.array([V(s * .46, y0 + .655, -3.24), V(s * .46, y0 + .655, -1.32)]), MOULD * (.07, .05) * (-s, 1), tone=.6, mat=TRIM); cresting(M, V(s * .46, y0 + .68, -3.2), V(s * .46, y0 + .68, -1.36), UP, .075, 30, .012)
        for k, z in enumerate(np.linspace(-3.16, -1.40, 9)):     # flyers from the shoulder to the clerestory
            a = V(s * .45, y0 + .57, z); b = V(s * .76, y0 + .36, z); foot = S(z, side(2.5, s))[0][1]; flying(M, a, b, z, .03); M.box(V(s * .775, (foot + y0 + .40) / 2, z), (.085, y0 + .44 - foot, .075), .005, .5, taper=.8, wear=1.)
            M.box(V(s * .775, y0 + .20, z), (.10, .02, .09), .003, .6, mat=TRIM); pinnacle(M, V(s * .775, y0 + .41, z), .07, .25)
        q = [V(s * .42, y0 + .66, -3.24), V(s * .42, y0 + .66, -1.32), V(0, y0 + .92, -1.32), V(0, y0 + .92, -3.24)]     # steep roof, plated
        R0 = Surf(lambda z, v, s=s: np.stack((s * .43 * (1 - v), y0 + .665 + .27 * v, z), -1), lambda z, v: np.stack((0 * z, 0 * z + y0, z), -1)); M.armour(R0, np.linspace(-3.24, -1.32, 6), [0, .5, .999], h=(.008, .014), gap=.008, bevel=.005, grid=.07, split=.2, tone=(.35, .55), odd=0)
    M.box(V(0, y0 + .5, -2.28), (.80, .32, 1.88), .004, .15, mat=STEEL); cresting(M, V(0, y0 + .93, -3.2), V(0, y0 + .93, -1.36), UP, .09, 24, .014)
    # west front: gable, rose, three doors of light
    for z, f in ((-1.30, 1), (-3.26, -1)):
        o = V(0, y0 - .05, z); M.extrude([(-.47, 0), (.47, 0), (.47, .72), (0, 1.13), (-.47, .72)], o, V(f, 0, 0), UP, .07, .008, .45, [[(.215 * math.cos(a), .66 + .215 * math.sin(a)) for a in np.linspace(0, TAU, 32, endpoint=False)]] + [lancet(.17, .36, 6) + (x, .06) for x in (-.27, 0, .27)], mat=COAT, wear=1.)
        rose(M, o + V(0, .66, f * .02), .20, f)
        for x in (-.27, 0, .27): pane(M, o + V(x, .06, 0), V(f, 0, 0), UP, .18, .36, 6, .85, (.04, .18), 4)
        for s in (1, -1): M.sweep(np.array([o + V(s * .50, .71, f * .02), o + V(0, 1.16, f * .02)]), np.array([(-.5, -.5), (.5, -.5), (.5, .5), (-.5, .5)]) * (.09, .035), ups=V(-s, 1, 0), tone=.6, mat=TRIM, wear=1.); M.box(o + V(s * .47, .42, f * .02), (.13, .9, .14), .007, .5, taper=.82, wear=1.); pinnacle(M, o + V(s * .47, .86, f * .02), .12, .42)
        pinnacle(M, o + V(0, 1.10, f * .02), .09, .30)
    tower(M, V(0, y0 + .62, -2.42), .50, 1.42, 4, 4, .82, 2, .035)
    for s in (1, -1):
        tower(M, V(s * .33, y0 + .42, -1.52), .22, .74, 3, 2, .46, 1, .03); tower(M, V(s * .34, y0 + .42, -3.06), .25, .90, 3, 2, .54, 1, .03); tower(M, V(s * .70, y0 + .12, -2.35), .155, .52, 2, 2, .36, 1, .025)
        M.box(V(s * .58, y0 - .02, -2.35), (.42, .34, .19), .006, .4, wear=1.); M.box(V(s * .58, y0 + .155, -2.35), (.44, .02, .21), .003, .6, mat=TRIM)
        for f in (1, -1): wall(M, V(s * .56, y0 - .12, -2.35 + f * .10), V(f, 0, 0), UP, .22, .25, 3, .016, rows=2)

    # ---- outrigger cloisters ----
    for s in (1, -1):
        cx = s * 1.42; ost = [(-4.7, .14, .16, .16, -.12), (-4.2, .24, .24, .24, -.12), (-1.6, .22, .22, .24, -.12), (.6, .13, .14, .16, -.1), (2.3, .02, .03, .03, -.06)]
        O = hull(NAVE, ost, .06, cx); OC = core(M, NAVE, ost, -4.7, 2.3, .92, 26, cx)
        M.armour(O, [-4.7, -4.3, -3.8, -3.3, -2.8, -2.3, -1.8, -1.3, -.8, -.3, .2, .7, 1.2, 1.75, 2.3], [0, 1, 2, 3, 4, 5, 6, 8, 10, 11, 12, 13, 14, 15, 16], h=(.010, .018), gap=.009, bevel=.006, grid=.08, split=.25, missing=lambda z, v: 1. if 3 < side(v, s) < 4 and -4.3 < z < .7 else .01, tone=(.36, .58), odd=0, notch=.2)
        gallery(M, O, -4.28, .68, side(3.03, s), side(3.97, s), 9, 6, .5); M.windows(O, -3.8, .4, side(4.5, s), 90, chance=.45, depth=.021, size=(.009, .014))
        # inner face too: the flyers land on it
        for z in (-4.3, -3.3, -2.3, -1.3, -.3, .7): rib(M, O, z, .05, 7.95, .03, .035, 22, .010, TRIM); rib(M, O, z, 8.05, 15.95, .03, .035, 22, .010, TRIM)
        z = np.linspace(-4.2, 1.6, 40); p, n = O(z, np.full(40, side(3.0, s))); M.sweep(p + n * .018, np.array([(-.5, -.5), (.5, -.5), (.3, .5), (-.3, .5)]) * (.028, .022), ups=n, scale=np.linspace(1, .5, 40), tone=.55, mat=TRIM, wear=1.); M.greeble(O, 120, (-4.2, .6), (6.2, 9.8), (.012, .05), (.02, .05), thresh=.55)
        M.text('VESPER', O, -3.05, side(2.5, s), .10, s, .021, .85, PAINT)
        for k, z0 in enumerate(np.arange(-3.9, 1.5, .36)):
            a = S(z0, side(2.94, s))[0] + V(0, -.02, 0); b = V(cx - s * .10, .04 + .05 * (z0 < .3), z0); flying(M, a, b, z0); c = O(z0, 0)[0]
            pinnacle(M, c + V(0, -.01, 0), .085, np.interp(z0, [-3.9, 1.5], [.34, .2])); lo = S(z0, side(4.9, s))[0]; M.beam(lo, V(cx - s * .16, -.19, z0), .035, .05, .005, .4, mat=STEEL); M.beam(lo + V(0, -.02, .0), V(cx - s * .16, -.19, z0 + .34), .014, .014, .002, .4, mat=STEEL)
        for t in (.35, .68):                               # catwalk rails strung between the flyers
            pts = []
            for z0 in np.arange(-3.9, 1.5, .36): a = S(z0, side(2.94, s))[0]; b = V(cx - s * .10, .08, z0); pts.append(a * (1 - t) + b * t + V(0, .05, 0))
            M.tubes(np.array(pts), .008, 6, tone=.5, mat=TRIM)
        M.engine(V(cx, -.12, -4.74), .185, .24, 32, 14); M.socket('nav', (cx, -.08, 2.32), .028); M.socket('nav', O(-4.5, 0)[0] + V(0, .03, 0), .028)

    # ---- stern ----
    M.extrude([(-.5, -.30), (-.32, -.42), (.32, -.42), (.5, -.30), (.5, .22), (.3, .42), (-.3, .42), (-.5, .22)], V(0, 0, -4.45), V(1, 0, 0), UP, .30, .02, .35, mat=STEEL)
    M.greeble(Surf(lambda a, b: np.stack((a, b, 0 * a - 4.60), -1), lambda a, b: np.stack((a, b, 0 * a), -1), .002, False), 150, (-.45, .45), (-.36, .36), (.03, .08), (.02, .07), thresh=0)
    for x, y, r in ((0, .12, .27), (.33, -.16, .17), (-.33, -.16, .17)): M.engine(V(x, y, -4.71), r, r * 1.1, 44, 20)
    for s in (1, -1):
        for k in range(6): M.extrude([(0, 0), (.42, 0), (.30, .16), (.04, .16)], V(s * (.18 + k * .055), .36 - k * .035, -4.55), V(0, 0, 1), UP, .012, .002, .5, mat=BURNT)
    for z0, h, l in ((-3.0, .98, 1.35), (-1.4, .64, .92), (.3, .42, .62)): fin(M, z0, S(z0, 8)[0][1] + .07, h, l)
    # ---- prow ----
    M.sweep(np.array([V(0, -.08, z) for z in np.linspace(5.3, 7.4, 8)]), np.array([(math.cos(a), math.sin(a)) for a in np.linspace(0, TAU, 8, endpoint=False)]) * .045, scale=np.linspace(1, .1, 8), tone=.5, mat=TRIM, wear=.8)
    for s in (1, -1): M.extrude([(0, -.05), (1.9, -.012), (1.9, .012), (1.2, .05), (0, .10)], V(s * .095, -.05, 4.5), unit(V(s * .02, -.01, 1)), UP, .03, .005, .5, [[(.25, -.01), (.9, .005), (.9, .035), (.25, .045)]], mat=COAT, wear=1.)
    for z in np.arange(5.6, 6.9, .16): r = .06 * (7.6 - z) / 2; M.lathe(V(0, -.082, z), V(0, -.082, z + .04), [(0, r * .7), None, (0, r), (1, r * .9), None, (1, r * .6)], 14, .6, mat=STEEL, wear=.8)
    M.socket('nav', (0, -.085, 7.42), .03)
    for z in np.arange(-.9, 3.2, .3):
        for s in (1, -1):
            if R.random() < .5: p, n = S(z, side(1.4, s)); L = R.uniform(.12, .34); M.beam(p, p + n * .03 + V(0, L, 0), .008, .008, .001, .4, w2=.003, h2=.003, mat=STEEL)
    M.save('Vesper')
