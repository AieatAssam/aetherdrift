"""The Kiln: half a liner in a cradle of girders, being cut up for what she is worth. One unit is about twelve metres.
Groups: a = the Scavengers' cradle, booms and plant, b = their pale stock plate, c = the wreck."""
from cinder import *
HULK = [(0, 1), (.50, .98), (.86, .74), (1, .30), (1, -.25), (.84, -.72), (.46, -.96), (0, -1), (-.46, -.96), (-.84, -.72), (-1, -.25), (-1, .30), (-.86, .74), (-.50, .98)]


@steady
def hoop(M, c, r0, a0, a1, w, d, n=18, mat=PAINT, tone=.7, r=.026, squash=1.):
    """Curved girder in the XY plane: two flanges, laced web, on both faces."""
    a = np.linspace(a0, a1, n + 1); P = lambda rr, b, z: c + V(math.cos(b) * rr, math.sin(b) * rr * squash, z)
    for z in (-d / 2, d / 2):
        for rr in (r0, r0 + w): b = np.linspace(a0, a1, n * 3 if not LITE else n); M.sweep(np.stack([P(rr, q, z) for q in b]), SQ * r * 2, ups=FORE, tone=tone, mat=mat, wear=1.)
        for i in range(n): M.beam(P(r0, a[i], z), P(r0 + w, a[i], z), r * 1.3, r * 1.3, .002, tone, up=FORE, mat=mat); M.beam(P(r0 if i % 2 else r0 + w, a[i], z), P(r0 + w if i % 2 else r0, a[i + 1], z), r * 1.1, r * 1.1, .002, tone * .9, up=FORE, mat=mat)
    for i in range(0, n + 1, 1 if not LITE else 3):
        for rr in (r0, r0 + w): M.beam(P(rr, a[i], -d / 2), P(rr, a[i], d / 2), r * 1.2, r * 1.2, .002, tone, up=UP, mat=mat)


@steady
def gallery(M, S):
    """What tells you her size: cabin ports in short rows, no bigger than a face, and the walkway her people used to reach the bridge."""
    R = M.rng
    for v0, first, n in ((1.12, .15, 34), (2.78, -.1, 58), (4.55, .2, 48), (9.45, .2, 48), (11.22, -.1, 58), (12.88, .15, 34)):
        hole = [R.randrange(6, n) for _ in range(3)]
        for i in range(n):
            if any(h <= i < h + 3 for h in hole): continue                                    # stairwells and bulkheads
            p, q = S(first + i * .0625, v0); M.lathe(p + q * .012, p + q * .0255, [(0, .0135), (1, .0115), None, (1, .0085), (.4, .008)], 6, .72, mat=TRIM, wear=1.); M.disc(p + q * .019, q, .0082, 6, .3, 0., mat=GLASS)
    for side in (1, -1):
        v0 = 1.62 if side > 0 else 12.38; z = np.linspace(-.05, 3.35, 22); p, q = S(z, np.full(22, v0)); out = np.tile(V(side, 0, 0), (22, 1)); c = p + out * .062 + UP * .01
        M.sweep(c, np.array([(-.5, -.5), (.5, -.5), (.5, .5), (-.5, .5)]) * (.105, .010), ups=UP, tone=.62, mat=STEEL, wear=1.); M.rail(c + out * .046, UP, .085, .0036, .085, mat=PAINT)
        for k in range(0, 22, 1 if not LITE else 3): M.beam(p[k] - UP * .055, c[k] + out[k] * .04 - UP * .005, .009, .009, .001, .5, mat=STEEL)
        for a in (.62, 2.34):                                                                 # doors onto it, each with a lintel
            d, w = S(a, v0 - side * .24); f = unit(V(0, 0, 1)); M.box(d + w * .016, (.088, .014, .180), .003, .74, up=w, fwd=unit(np.cross(f, w)), mat=PAINT, wear=1.); M.box(d + w * .024, (.062, .012, .150), .002, .30, up=w, fwd=unit(np.cross(f, w)), mat=TRIM)
        a, w = S(1.55, v0); top, _ = S(1.55, v0 + side * 1.0); a = a + V(side * .118, 0, 0); b = V(top[0] + side * .030, top[1] + .04, 1.55)
        for e in (-.018, .018): M.beam(a + V(0, .085, e), b + V(0, 0, e), .005, .005, 0, .7, mat=PAINT)
        for h in np.linspace(.0, 1, 15 if not LITE else 6): r = a + (b - a) * h; M.beam(r - V(0, 0, .018), r + V(0, 0, .018), .004, .004, 0, .7, up=UP, mat=PAINT)


def kiln():
    M = Rig(601); M.slim = .075; R = M.rng; O = outward()
    # -- the wreck: bows whole, stern gone to ribs --
    M.grp = 'c'; st = [(-3.4, .72, .70, .72, 0), (-2., .98, .96, .96, 0), (0, 1.08, 1.06, 1.04, 0), (2.4, 1.02, 1.0, 1.0, 0), (3.9, .74, .72, .78, -.04), (4.8, .36, .30, .44, -.12), (5.15, .10, .08, .16, -.16)]; S = hull(HULK, st, .03); m = 14; core(M, HULK, st, .75, 5.12, .95, 20)
    M.tag = 1; M.armour(S, [-1.05, -.55, -.05, .45, .95, 1.45, 1.95, 2.45, 2.95, 3.45, 3.95, 4.4, 5.12], [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14], h=(.016, .024), gap=.008, bevel=.007, grid=.20, split=.14, notch=.05, tone=(.46, .60), odd=.0, cut=.1); M.tag = 0
    for v0 in (2.4, 3.45, 10.55, 11.6):                    # her ports, all dark
        for z in np.arange(.0, 3.9, .105): p, n = S(z, v0); M.lathe(p + n * .014, p + n * .030, [(0, .024), (1, .020), None, (1, .016), (.4, .014)], 8, .5, mat=TRIM, wear=.8); M.disc(p + n * .020, n, .0145, 8, .4, 0., mat=GLASS)
    M.text('HESPERIA', S, 3.15, 2.9, .24, 1, .027, .9, PAINT); M.text('HESPERIA', S, 3.15, 11.1, .24, -1, .027, .9, PAINT)
    gallery(M, S)
    bulkhead(M, S, .72, m, .95, -1, .25); M.tag = 4
    for i, z in enumerate(np.arange(-3.2, .7, .30)):       # frames: bare aft, with decks still hanging between them forward
        n = 64 if not LITE else 24; v = np.linspace(.2 * (i % 3), m - .3 * (i % 2), n); p, nn = S(np.full(n, z), v); k = max(0., (-z - .8) / 2.4); keep = v if k == 0 else v; lo = p[:, 1] < (1.2 - 2.6 * k * R.uniform(.7, 1.1)); run = np.flatnonzero(lo)
        for q in np.split(run, np.flatnonzero(np.diff(run) > 1) + 1):
            if len(q) > 3: M.sweep(p[q] - nn[q] * .05, np.array([(-.5, -.5), (.5, -.5), (.5, -.4), (.1, -.4), (.1, .5), (-.1, .5), (-.1, -.4), (-.5, -.4)]) * (.055, .11), ups=nn[q], tone=.45, mat=STEEL, wear=1.)
    M.tag = 5
    for y in (-.62, -.26, .10, .46): x = 1.02 * (1 - (abs(y) / 1.1) ** 2.6) ** .5; [M.box(V(0, y, z), (2 * x * .93, .018, .30), .002, R.uniform(.35, .55), mat=STEEL, wear=1.) for z in np.arange(-1.0, .7, .30)]; [M.beam(V(q, y - .03, -1.12), V(q, y - .03, .7), .020, .05, .002, .4, mat=STEEL) for q in np.linspace(-x * .8, x * .8, 6)]
    for x in (-.52, -.12, .33): M.box(V(x, -.05, -.18), (.020, 1.5, 1.6), .002, .4, mat=COAT, wear=1.)
    M.tag = 0
    for v in (6.2, 7., 7.8): z = np.linspace(-3.4, .7, 20); p, nn = S(z, np.full(20, v)); M.sweep(p - nn * .06, SQ * (.07, .11), ups=nn, tone=.45, mat=STEEL, wear=1.)      # keelsons run on alone
    for _ in range(26): a = V(R.uniform(-.8, .8), R.uniform(-.8, .7), R.uniform(-.7, -.3)); d = V(R.gauss(0, .16), R.gauss(-.1, .2), -R.uniform(.25, .8)); M.pipe(smooth_path([a + V(0, 0, .5), a, a + d * .6 + V(R.gauss(0, .05), 0, 0), a + d], 14), R.choice((.010, .016, .026)), 7, tone=R.uniform(.3, .6), mat=R.choice((STEEL, TRIM)))
    M.grp = 'a'
    # -- cradle --
    for z, a0, a1 in ((2.55, math.radians(158), math.radians(382)), (-1.55, math.radians(168), math.radians(372))):
        hoop(M, V(0, 0, z), 1.42, a0, a1, .26, .30, 20)
        for b in np.linspace(a0 + .25, a1 - .25, 5): e = V(math.cos(b), math.sin(b), 0); M.ram(e * 1.44 + V(0, 0, z), e * 1.13 + V(0, 0, z), .050); q = e * 1.10 + V(0, 0, z); M.box(q, (.24, .05, .26), .012, .45, up=e, mat=STEEL, wear=1.)
    for s in (1, -1):
        M.truss(V(s * 1.52, -.72, -2.6), V(s * 1.52, -.72, 3.4), .30, .34, 18, .022, mat=PAINT, tone=.7); M.truss(V(s * 1.60, .56, -2.1), V(s * 1.60, .56, 3.0), .18, .18, 20, .015, mat=STEEL)
        pts = np.stack([V(s * 1.52, -.53, z) for z in np.linspace(-2.5, 3.3, 24)]); M.box(V(s * 1.52, -.535, .4), (.22, .012, 5.8), .002, .45, mat=STEEL); [M.rail(pts + V(q * .10, 0, 0), UP) for q in (1, -1)]
    M.truss(V(-1.4, -1.62, .5), V(1.4, -1.62, .5), .30, .3, 9, .022, mat=PAINT, tone=.7); [M.beam(V(s * 1.45, -.9, z), V(s * .8, -1.58, .5), .06, .08, .006, .5, mat=STEEL) for s in (1, -1) for z in (-.4, 1.4)]
    # -- booms at the cut --
    boom(M, [V(1.62, -.45, .9), V(2.15, .55, .45), V(1.75, 1.30, -.95), V(.98, .92, -1.18)], .20, bays=7, tone=.72); boom(M, [V(-1.62, .62, .2), V(-1.95, 1.45, -.35), V(-1.1, 1.52, -1.35), V(-.62, 1.06, -1.42)], .18, bays=6, tone=.72)
    boom(M, [V(-1.62, -.45, -.9), V(-2.05, -.95, -1.8), V(-1.2, -1.0, -2.8), V(-.62, -.62, -2.75)], .20, bays=6, head='claw', tone=.72); boom(M, [V(1.60, .66, -1.7), V(1.9, 1.2, -2.45), V(1.05, .85, -3.25)], .15, bays=5, head='torch', tone=.72)
    for c in (V(1.62, -.55, .9), V(-1.62, .5, .2), V(-1.62, -.55, -.9), V(1.6, .56, -1.7)): M.lathe(c - UP * .1, c + UP * .16, [(0, .20), (.3, .20), None, (.3, .16), (1, .15), None, (1, 0)], 26, .5, mat=STEEL, wear=1.)
    # -- plant: furnace, tanks, a bridge, on a platform to starboard --
    M.box(V(2.28, -.72, 1.9), (1.2, .08, 1.7), .012, .5, mat=STEEL, wear=1.); [M.beam(V(1.66, -.80, z), V(2.8, -.78, z), .08, .12, .008, .5, mat=PAINT) for z in (1.2, 1.9, 2.6)]; M.beam(V(1.6, -1.2, 1.9), V(2.7, -.80, 1.9), .07, .07, .006, .5, mat=STEEL)
    furnace(M, V(2.44, -.24, 1.12), unit(V(.25, .10, -1)), .38, .85, size=2.6); M.pipe(smooth_path([V(2.3, -.3, 2.0), V(2.3, -.1, 2.25), V(2.32, .5, 2.3), V(2.36, 1.1, 2.3)], 20), .10, 16, fix=.25, tone=.45, mat=BURNT); M.scorch.append((V(2.36, 1.1, 2.3), .3)); M.tank(V(1.95, -.46, 2.2), V(1.95, .55, 2.2), .19, .7, PAINT, 2); M.tank(V(2.75, -.62, 2.0), V(2.75, .15, 2.0), .15, .55, STEEL, 2)
    M.rail(np.stack([V(2.86, -.68, z) for z in np.linspace(1.08, 2.72, 8)]), UP, .07); wheelhouse(M, V(-2.02, -.70, 2.5), .62, .56, .40, -28); M.beam(V(-1.6, -.75, 2.5), V(-2.35, -.72, 2.5), .16, .10, .01, .5, mat=PAINT)
    # -- plates cut free and tethered, floodlights, scrap net --
    for k in range(15):
        z, v = R.uniform(-3.0, -1.0), R.uniform(0, m); p, nn = S(z, v); q = p + nn * R.uniform(.35, 1.1) + V(R.gauss(0, .15), R.gauss(0, .15), R.gauss(-.2, .3)); g = R.uniform(.12, .34); ol = [(-g, -g * .6), (g * R.uniform(.7, 1), -g * .6), (g, g * R.uniform(.3, .7)), (-g * R.uniform(.2, .9), g * .62)]; f = frame(unit(nn + V(R.gauss(0, .35), R.gauss(0, .35), R.gauss(0, .35)))); M.grp = 'c'; M.extrude(ol, q, f[1], f[2], .022, .005, R.uniform(.45, .6), mat=COAT if k % 4 else BURNT, wear=1.2); M.grp = 'a'
        if k % 2: M.pipe(smooth_path([q, (q + p) / 2 + V(R.gauss(0, .1), R.gauss(0, .1), .1), V(math.copysign(1.5, p[0]), -.6, z + .3)], 14), .006, 5, tone=.4, mat=CLOTH)
    for p, d in ((V(1.60, .72, .9), V(-.5, .1, -1)), (V(-1.60, .72, 1.1), V(.5, 0, -1)), (V(1.52, -.4, -2.3), V(-.6, .4, .8))): d = unit(d); M.beam(p, p + UP * .3, .035, .035, .003, .5, mat=STEEL); q = p + UP * .34; M.box(q, (.26, .10, .07), .008, .5, fwd=d, mat=PAINT); r = frame(d)[1]; [M.disc(q + d * .037 + r * x, d, .032, 12, .5, .85, mat=GLASS) for x in (-.08, 0, .08)]
    scrap(M, V(-2.15, -.50, 1.2), (.7, .3, 1.0), 60); M.box(V(-2.15, -.72, 1.2), (.9, .04, 1.2), .006, .5, mat=STEEL); [M.beam(V(-2.15 + a * .44, -.7, 1.2 + b * .58), V(-2.15 + a * .44, -.30, 1.2 + b * .58), .03, .03, .003, .5, mat=PAINT) for a in (1, -1) for b in (1, -1)]; [M.beam(V(-1.70, -.75, 1.2 + b), V(-1.5, -.75, 1.2 + b), .06, .08, .005, .5, mat=PAINT) for b in (-.4, .4)]
    for q, r in ((V(1.52, -.50, 3.45), .035), (V(-1.52, -.50, 3.45), .035), (V(1.52, -.50, -2.65), .035), (V(0, 1.12, 2.2), .03)): M.socket('nav', q, r)
    M.socket('furnace', V(.70, .88, -1.25), .30)
    # -- the cut itself: torch-straight in places, torn in others, still hot where they stopped an hour ago --
    n1 = tears(1.7, 34, .22); step = lambda P: .34 * np.round(1.6 * np.sin(np.arctan2(P[:, 1], P[:, 0]) * 2.0 + .7)) / 1.6
    hot = lambda P: np.clip(1.15 - np.linalg.norm((P - V(.72, .84, -.95)) * (1, 1, 1.0), axis=1) / .62, 0, 1) ** 1.3 * .95
    M.carve(lambda P, N: P[:, 2] + .72 - step(P) - n1(P) * .55, .024, O, tags=[1], fine=.20, glow=hot); M.carve(lambda P, N: P[:, 2] + .95 - .5 * step(P) - n1(P), .014, None, tags=[5], fine=.20); M.scorch.append((V(.8, .8, -.7), .7)); M.scorch.append((V(-.7, .9, -.8), .5))
    for c, r in ((V(-1.0, .35, 1.9), .26), (V(.95, -.5, .9), .2)): M.carve(lambda P, N: np.linalg.norm(P - c, axis=1) - r - n1(P) * .5, .022, O, tags=[1], fine=.10); M.scorch.append((c, r * 1.6))
    M.paint(lambda P, N: .13 - np.abs(P[:, 1] - .62), PAINT, .75, frm=(COAT,), grp='c', fine=.34); M.paint(lambda P, N: -P[:, 1] - .55, BURNT, .30, frm=(COAT,), grp='c', fine=.34)
    M.paint(lambda P, N: fbm(P * (1, 1, .6), 1.6, 3, 81) - .36, STEEL, .5, frm=(COAT,), grp='c', fine=.34); M.paint(lambda P, N: fbm(P, 2.2, 3, 82) - .36, STEEL, .45, frm=(PAINT,), grp='a', fine=.34)
    def runs(P, N):                                        # dirt, straight down from every deck line and row of ports
        z = np.stack((P[:, 2] * 11, 0 * P[:, 2], np.sign(P[:, 0]) * 7.), -1); o = 0.
        for y in (.86, .45, -.12, -.52): o = np.maximum(o, smoothstep(.05, .7, noise3(z + y * 40, 3)) * np.where(P[:, 1] < y, np.exp(-(y - P[:, 1]) / (.12 + .22 * np.abs(noise3(z * .7 + y * 9, 4)))), 0))
        return o * .8
    M.stain(runs, 'soot', grp='c')
    M.stain(lambda P, N: smoothstep(.0, .55, fbm(P * (1, 1, .28), 1.0, 4, 83)) * .60, 'soot'); M.stain(lambda P, N: fbm(P * (1, 1, .5), 2.0, 4, 84) * .2, 'tone', 'add', frm=(COAT, STEEL)); M.save('Kiln', rays=26, reach=1.2)
