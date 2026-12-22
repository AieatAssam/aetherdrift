"""The Outer Wrecks: old human hulls, picked over twice. Whoever came first took what was worth money and cut square;
whoever came second took the rest. Nothing on them is lit, warm or loose enough to be worth a third trip. Three parts to scatter.
  WreckLiner   a liner's midsection, down to her frames, her decks swept bare
  WreckBow     a warship's bow, the armour lifted off in squares
  WreckEngine  an engine block on its bearers, every pump and one bell gone
Group a only, except the liner's remaining plating (b)."""
from kit2 import *
from cinder import LINER, WAR, bulkhead, tears
from vesper import core, rib
fine = lambda full, lite: full if not LITE else lite


def cold(M, seed, frost=.30):
    """Years in the dark: bare steel dulled, dust on what faces up, old drips under every port."""
    M.paint(lambda P, N: fbm(P * (1, 1, .6), 1.5, 3, seed) - .30, STEEL, .42, frm=(COAT,), fine=.24)
    M.stain(lambda P, N: smoothstep(.0, .6, fbm(P * (1, 1, .28), 1.2, 4, seed + 3)) * .55, 'soot'); M.stain(lambda P, N: fbm(P * (1, 1, .5), 2.4, 4, seed + 5) * .24, 'tone', 'add', frm=(COAT, STEEL, BURNT)); M.stain(lambda P, N: smoothstep(.35, 1., N[:, 1]) * smoothstep(-.3, .4, fbm(P, 1.7, 4, seed + 7)) * frost, 'tone', 'add')


def tabs(M, S, z0, z1, v0, v1, step=.11, most=.07):
    """What a torch leaves round the edge of a square: stubs of the welds that held it."""
    e = [((z0, v0), (z1, v0)), ((z1, v0), (z1, v1)), ((z1, v1), (z0, v1)), ((z0, v1), (z0, v0))]; key = M.rng.random(); st = M.rng.getstate(); i = 0
    for a, b in e:
        L = np.linalg.norm(S(*b)[0] - S(*a)[0]); n = max(2, int(L / step))
        for t in (np.arange(n) + .5) / n:
            i += 1; M.rng.seed(f'{key}{i}'); keep = M.rng.random() < .62; h = M.rng.uniform(.3, 1.) * most; w = M.rng.uniform(.03, .08)
            if keep and not LITE: q = (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t); p, m = S(*q); d = S(q[0] + (b[0] - a[0]) * .02 + 1e-4, q[1] + (b[1] - a[1]) * .02 + 1e-4)[0] - p; M.box(p + m * h * .4, (w, h, .014), .002, .4, fwd=np.cross(unit(d), m), up=m, mat=BURNT, wear=1.2)
    M.rng.setstate(st)


def liner():
    M = Rig(901); M.slim = .06; R = M.rng; st = [(-2.6, 1.0, .98, .94, 0), (-1., 1.10, 1.08, 1.02, 0), (.6, 1.10, 1.08, 1.02, 0), (2.4, .98, .98, .92, 0)]; S = hull(LINER, st, .05); I = hull(LINER, [(z, w * .93, t * .93, b * .93, y) for z, w, t, b, y in st], .05); m = 14.
    # frames: a deep one every fourth, each with its lightening holes; the top of her has been unbolted and taken
    for i, z in enumerate(np.arange(-2.55, 2.40, .165)):
        heavy = i % 4 == 0; cut = 2.0 * smoothstep(-.9, 1.2, np.array(z)) * (.6 + .5 * math.sin(i * 1.7)); v = np.linspace(cut, m - cut * (.7 + .3 * math.sin(i * 2.3)), fine(58, 26)); p, n = S(np.full(len(v), z), v); q = p - n * (.075 if heavy else .045)
        M.sweep(q, np.array([(-.5, -.5), (.5, -.5), (.5, -.38), (.10, -.38), (.10, .5), (-.10, .5), (-.10, -.38), (-.5, -.38)]) * ((.07, .17) if heavy else (.045, .10)), ups=n, tone=.5, mat=STEEL, wear=1.)
    for v in np.arange(.5, 14, 1.): lo, hi = -2.6, 2.4 if 2.6 < v < 11.4 else R.uniform(-1.9, .7); z = np.linspace(lo, hi, fine(22, 9)); p, n = S(z, np.full(len(z), v)); M.sweep(p - n * .045, SQ * (.030, .065), ups=n, tone=.46, mat=STEEL, wear=1.)
    z = np.linspace(-2.75, 2.62, 16); p, n = S(z, np.full(16, 7.)); M.sweep(p - n * .02, np.array([(-.5, -.5), (.5, -.5), (.5, .2), (.15, .5), (-.15, .5), (-.5, .2)]) * (.24, .20), ups=n, tone=.45, mat=STEEL, wear=1.)
    # decks: four of them, swept bare, the plating lifted in rows, bulkheads with their doors gone
    for k, y in enumerate((-.62, -.26, .10, .46)):
        x = lambda z: 1.04 * (1 - (abs(y) / 1.10) ** 2.7) ** .5
        for i, z in enumerate(np.arange(-2.5, 2.3, .33)):
            W = 2 * x(z) * .93; M.beam(V(-W / 2, y - .045, z), V(W / 2, y - .045, z), .030, .070, .003, .45, mat=STEEL, wear=1.)
            for j in range(6):
                u = noise3(np.array([[i * .43 + k * 5, j * .47, k * 2.]]), 31)[0]; keep = u < (.10 if k > 1 else .30)
                tn = R.uniform(.35, .55); w = W / 6
                if keep and i < 14: M.box(V(-W / 2 + w * (j + .5), y, z + .165), (w * .985, .014, .322), .002, tn, mat=STEEL, wear=1.)
        for q in np.linspace(-.8, .8, 5): M.beam(V(q * x(0), y - .10, -2.6), V(q * x(0), y - .10, 2.35), .028, .055, .002, .4, mat=STEEL)
    for i, z in enumerate((-1.84, -.52, .80, 1.90)):
        for k, (y0, y1) in enumerate(((-.60, -.32), (-.24, .04), (.12, .40))):
            W = .98 * (1 - (max(abs(y0), abs(y1)) / 1.10) ** 2.7) ** .5 * .93; keep = R.random() < .72; d = R.uniform(-.3, .3); g = (y1 - y0)
            if keep: M.extrude([(-W, y0), (W, y0), (W, y1), (-W, y1)], V(0, 0, z), RIGHT, UP, .014, .002, R.uniform(.38, .52), [np.array([(q - .055, y0 + .03), (q + .055, y0 + .03), (q + .055, y0 + g * .72), (q - .055, y0 + g * .72)]) for q in (d - .42, d, d + .42)], mat=COAT if (i + k) % 3 else STEEL, wear=1.)
    for x in (-.60, -.15, .34):                            # long bulkheads between cabins, cut off where the cutter got bored
        for y0, y1 in ((-.60, -.32), (-.24, .04)): a = R.uniform(-2.4, -.6); b = a + R.uniform(1., 2.4); M.box(V(x, (y0 + y1) / 2, (a + b) / 2), (.012, y1 - y0, b - a), .002, .5, mat=COAT, wear=1.)
    # the plating nobody wanted: two strakes low on either side, one with its ports, edges cut with a straightedge
    M.grp = 'b'; M.tag = 1
    for v0, v1, a, b in ((5., 6., -2.6, 1.55), (6., 7., -2.6, 2.4), (7., 8., -2.6, 2.4), (8., 9., -2.6, .7), (4., 5., -2.6, -.35), (9., 10., -2.6, -1.35), (10., 11., -1.35, .30), (3., 4., -1.35, -.35)):
        e = [a] + [z for z in (-1.85, -1.35, -.85, -.35, .3, .7, 1.1, 1.55, 2.0) if a + .2 < z < b - .2] + [b]
        for p, q in zip(e, e[1:]): M.plate(S, np.linspace(p, q, fine(5, 3)), np.linspace(v0, v1, fine(5, 3)), R.uniform(.016, .022), .006, .008, R.uniform(.50, .64), mat=COAT, sink=.02, wear=1.1, back=True)
        tabs(M, S, a, b, v0 + .04, v1 - .04, .13)
    M.tag = 0
    for v0, a, b in ((3.5, -1.28, -.42), (4.5, -2.5, -.45), (9.5, -2.5, -1.45), (10.5, -1.28, .22)):
        for z in np.arange(a, b, .115): p, n = S(z, v0); M.lathe(p + n * .010, p + n * .032, [(0, .030), (.6, .029), (1, .024), None, (1, .019), (.2, .018)], 14, .5, mat=TRIM, wear=.9); M.disc(p + n * .018, n, .019, 12, .15, 0., mat=GLASS)
    M.text('ANNE OF', S, -2.45, 4.72, .15, 1, .028, .16, PAINT); M.grp = 'a'
    # pipe chases run the length of her, sawn through at the same frame
    for k in range(20): x, y = R.uniform(-.75, .75), R.choice((-.66, -.30, .06)) - .02; a, b = R.uniform(-2.75, -1.5), R.uniform(.4, 2.55); M.pipe(np.stack([V(x, y - .06, a), V(x + R.gauss(0, .01), y - .07, (a + b) / 2), V(x, y - .06, b)]), R.choice((.012, .018, .028)), 7, fix=.5, tone=R.uniform(.3, .6), mat=R.choice((STEEL, TRIM, BURNT)))
    for k in range(14): R.seed(f'liner{k}'); a = V(R.uniform(-.8, .8), R.uniform(-.7, .4), R.choice((-2.55, 2.35))); s = 1 if a[2] > 0 else -1; t = np.linspace(0, 1, 9)[:, None]; M.tubes(a + FORE * s * R.uniform(.15, .55) * t + V(R.gauss(0, .1), R.gauss(0, .1), 0) * t ** 2, R.choice((.007, .012)), 6, tone=.35, mat=CLOTH if k % 3 == 0 else STEEL)
    M.scorch.append((V(0, .9, 1.0), .5)); M.scorch.append((V(-.9, .2, 1.7), .3)); cold(M, 91); M.save('WreckLiner', rays=30, reach=1.1)


def bow():
    M = Rig(902); M.slim = .07; R = M.rng; st = [(-1.9, .86, .74, .72, 0), (-1., .88, .74, .74, 0), (.3, .76, .62, .66, .0), (1.5, .52, .42, .50, -.02), (2.3, .24, .20, .30, -.05), (2.72, .05, .06, .12, -.08)]; C = hull(WAR, st, .025); m = 12; core(M, WAR, st, -1.85, 2.6, .86, fine(14, 7))
    us = np.array([-1.9, -1.46, -1.02, -.58, -.14, .30, .74, 1.18, 1.62, 2.06, 2.66]); taken = set()
    # squares, in the order somebody cut them: whole rows first, then the easy ones either side
    for i in range(10):
        for j in range(12):
            u = noise3(np.array([[i * .52, j * .40, 3.]]), 17)[0]; k = R.random()
            if (j in (2, 3) and i < 7) or (j in (8, 9) and 1 < i < 6) or u > .16 or (j in (0, 11) and i < 2): taken.add((i, j))
            elif k < .06: taken.add((i, j))
    M.tag = 1
    for i in range(10):
        for j in range(12):
            a, b = us[i], us[i + 1]; h, tn = R.uniform(.050, .062), R.uniform(.42, .58)
            if (i, j) in taken: continue
            M.plate(C, np.linspace(a, b, fine(4, 2)), np.linspace(j, j + 1, fine(4, 2)), h, .013, .012, tn, mat=COAT, sink=.03, wear=1.1)
            if not LITE and i < 9: [M.bolts(p + n * (h + .002), n, .010) for z in (a + .07, b - .07) for v in (j + .16, j + .84) for p, n in (C(z, v),)]
    M.tag = 0; X = lambda k: hull(WAR, [(z, w * k, t * k, b * k, y) for z, w, t, b, y in st], .025); D = X(.95)
    st0 = R.getstate()
    for (i, j) in sorted(taken):                           # under each: backing timbers gone, ribs, studs that held it, torch marks at the corners
        a, b = us[i], us[i + 1]
        R.seed(f'square{i}.{j}'); deep = R.random() < .16   # under most of them the inner hull is whole: a clean tray with a cut lip
        if not deep: M.plate(D, np.linspace(a + .012, b - .012, fine(4, 2)), np.linspace(j + .03, j + .97, fine(5, 3)), .010, .003, 0, R.uniform(.30, .44), mat=STEEL, sink=.02, wear=.8)
        for z in ((a + b) / 2 - .115, (a + b) / 2 + .115): v = np.linspace(j + .03, j + .97, fine(5, 3)); p, n = D(np.full(len(v), z), v); M.sweep(p + n * .010, SQ * (.020, .034), ups=n, tone=.52, mat=STEEL, wear=1.)
        z = np.linspace(a + .01, b - .01, 3); p, n = D(z, np.full(3, j + .5)); M.sweep(p + n * .012, SQ * (.026, .044), ups=n, tone=.52, mat=STEEL, wear=1.)
        for v in (j + .03, j + .97): p, n = D(z, np.full(3, v)); M.sweep(p + n * .012, SQ * (.012, .050), ups=n, tone=.60, mat=BURNT, wear=1.3)
        for z in (a + .012, b - .012): v = np.linspace(j + .03, j + .97, fine(5, 3)); p, n = D(np.full(len(v), z), v); M.sweep(p + n * .012, SQ * (.012, .050), ups=n, tone=.60, mat=BURNT, wear=1.3)
        if R.random() < .4: tabs(M, D, a + .02, b - .02, j + .05, j + .95, .15, .055)
        if not LITE:
            for z in (a + .07, b - .07):
                for v in (j + .25, j + .75): p, n = D(z, v); M.lathe(p, p + n * .05, [(0, .011), (.7, .011), None, (.7, .007), (1, .006)], 6, .5, mat=TRIM)
    R.setstate(st0)
    for z in (-1.02, .30, 1.62): rib(M, C, z, .03, 11.97, .045, .04, fine(60, 30), .062, STEEL)
    M.beam(V(0, .02, 2.45), V(0, -.06, 3.05), .10, .26, .02, .5, mat=STEEL, w2=.03, h2=.10); M.section(C, -1.92, m, .84, (-.40, -.10, .20), face=-1); bulkhead(M, C, -1.55, m, .84, -1, .25)
    # her forward mount: the ring is there, the roller path is there, the gun is not
    p = V(0, .63, -.10); M.lathe(p - UP * .12, p + UP * .16, [(0, .50), (.5, .48), None, (.5, .44), (1, .43), None, (1, .36), (.1, .36), None, (.1, 0)], fine(56, 28), .48, mat=STEEL, wear=1.)
    for k in range(36): a = TAU * k / 36; e = V(math.cos(a), 0, math.sin(a)); M.box(p + e * .395 + UP * .165, (.030, .022, .045), .003, .55, fwd=e, mat=TRIM) if (k * 7) % 5 else None
    for k in range(6): a = TAU * k / 6 + .3; e = V(math.cos(a), 0, math.sin(a)); M.pipe(np.stack([p + e * .20 - UP * .1, p + e * .20 + UP * R.uniform(.02, .12)]), .022, 8, tone=.4, mat=BURNT)
    # tally: the first crew numbered the plates they meant to come back for
    for j, z, s in ((4, -1.70, '14'), (4, -.82, '16'), (4, .06, '18'), (7, -1.26, '31'), (7, .50, '35')):
        i = int(np.searchsorted(us, z) - 1)
        if (i, j) not in taken: M.text(s, C, us[i] + .10, j + .30, .17, 1, .068, .95, PAINT)
    for z, v in ((-1.2, .5), (.9, .5), (1.3, 11.5)): a, n = C(z, v); M.lathe(a - n * .02, a + n * .12, [(0, .09), (.3, .09), None, (.3, .055), (.8, .055), None, (.8, .08), (1, .075), None, (1, 0)], 18, .5, mat=STEEL, wear=1.)
    for s in (1, -1): a, n = C(1.35, 6 + s * 2.4); M.lathe(a - n * .02, a + n * .07, [(0, .13), (1, .11), None, (1, .075), (0, .07)], 22, .45, mat=BURNT)      # hawse pipes, chains long gone
    for k in range(16): R.seed(f'bow{k}'); a = V(R.uniform(-.55, .55), R.uniform(-.5, .5), -1.9); t = np.linspace(0, 1, 9)[:, None]; M.tubes(a - FORE * R.uniform(.12, .5) * t + V(R.gauss(0, .1), R.gauss(0, .1), 0) * t ** 2, R.choice((.008, .014, .02)), 6, tone=.35, mat=CLOTH if k % 3 == 0 else STEEL)
    cold(M, 92, .22); M.save('WreckBow', rays=30, reach=1.)


def engine():
    M = Rig(903); M.slim = .06; R = M.rng; M.socket = lambda *a: None
    # thrust frame: two rings and a lattice, sawn off her keel
    for z, r in ((.55, .80), (-.15, .88)): an = np.linspace(0, TAU, fine(48, 24), endpoint=False); M.sweep(np.stack((np.cos(an) * r, np.sin(an) * r, 0 * an + z), 1), np.array([(-.5, -.5), (.5, -.5), (.5, -.36), (.12, -.36), (.12, .5), (-.12, .5), (-.12, -.36), (-.5, -.36)]) * (.16, .15), ups=np.stack((np.cos(an), np.sin(an), 0 * an), 1), closed=True, tone=.5, mat=STEEL, wear=1.)
    for k in range(12): a, b = TAU * k / 12, TAU * (k + (1 if k % 2 else -1)) / 12; M.beam(V(math.cos(a) * .82, math.sin(a) * .82, .55), V(math.cos(b) * .88, math.sin(b) * .88, -.15), .05, .05, .005, .5, up=V(math.cos(a), math.sin(a), 0), mat=STEEL, wear=1.)
    for k in range(4):                                     # the bearers, each cut at the same height
        a = math.radians(45 + 90 * k); e = V(math.cos(a), math.sin(a), 0); M.beam(e * .74 + V(0, 0, .5), e * .92 + V(0, 0, 1.62 - .1 * k), .15, .19, .012, .5, up=e, mat=STEEL, wear=1.); M.beam(e * .55 + V(0, 0, .4), e * .90 + V(0, 0, 1.25), .06, .07, .006, .5, up=e, mat=PAINT, wear=1.2); M.box(e * .92 + V(0, 0, 1.625 - .1 * k), (.17, .21, .02), .004, .4, fwd=FORE, up=e, mat=BURNT, wear=1.3)
    # chamber block: the one casting too heavy to steal
    M.lathe(V(0, 0, .98), V(0, 0, -.55), [(0, .20), (.05, .34), (.20, .40), None, (.20, .46), (.27, .46), None, (.27, .42), (.55, .44), None, (.55, .50), (.62, .50), None, (.62, .46), (.9, .52), (1, .50), None, (1, 0)], fine(44, 24), .46, mat=BURNT, wear=.9)
    for k in range(16): a = TAU * k / 16; e = V(math.cos(a), math.sin(a), 0); M.beam(e * .43 + V(0, 0, .55), e * .47 + V(0, 0, -.30), .035, .055, .005, .5, up=e, mat=STEEL if k % 4 else TRIM, wear=1.); M.bolts(e * .465 + V(0, 0, .625), e, .013)
    # three seats for bells: two still filled
    P = [V(.46 * math.cos(a), .46 * math.sin(a), -.52) for a in (math.radians(90), math.radians(210), math.radians(330))]
    for i, p in enumerate(P):
        M.lathe(p + FORE * .10, p - FORE * .10, [(0, .24), None, (0, .33), (.5, .33), None, (.5, .30), (1, .30), None, (1, .20)], fine(34, 18), .5, mat=STEEL, wear=1.)
        if i == 2:                                         # taken: a clean bolt circle and a dark throat
            for k in range(18): a = TAU * k / 18; e = V(math.cos(a), math.sin(a), 0); M.lathe(p - FORE * .09 + e * .26, p - FORE * R.uniform(.12, .17) + e * .26, [(0, .013), (1, .012), None, (1, 0)], 7, .6, mat=TRIM)
            k0 = len(M.n); M.lathe(p - FORE * .10, p + FORE * .30, [(0, .20), (.5, .13), (1, .15)], 24, .16, mat=BURNT); M.n[k0] = -M.n[k0]; M.t[k0] = M.t[k0][:, [0, 2, 1]]; M.disc(p + FORE * .28, -FORE, .16, 20, .1, mat=STEEL); continue
        M.engine(p - FORE * .18, .36 if i else .37, .92, fine(44, 24), 22, glow=0.)
    # pipework: headers, down-comers, every pump flange open to space
    an = np.linspace(0, TAU, fine(48, 24), endpoint=False); M.tubes(np.stack((np.cos(an) * .62, np.sin(an) * .62, 0 * an + .20), 1), .055, fine(12, 8), closed=True, tone=.45, mat=TRIM)
    for k in range(9): a = TAU * (k + .3) / 9; e = V(math.cos(a), math.sin(a), 0); M.pipe(smooth_path([e * .62 + V(0, 0, .20), e * .66 + V(0, 0, .02), e * .56 + V(0, 0, -.22), e * .47 + V(0, 0, -.34)], 16), .030, 9, fix=.2, tone=.5, mat=TRIM if k % 3 else BURNT)
    for k, (a, z) in enumerate(((.5, .75), (2.1, .62), (3.5, .80), (5.1, .70))):
        e = V(math.cos(a), math.sin(a), 0); q = e * .42 + V(0, 0, z); M.box(q + e * .06, (.26, .12, .30), .012, .48, fwd=FORE, up=e, mat=STEEL, wear=1.); M.lathe(q + e * .10, q + e * .20, [(0, .10), (.5, .10), None, (.5, .125), (1, .125), None, (1, .07), (.2, .06), None, (.2, 0)], 22, .5, mat=TRIM, wear=1.); [M.lathe(q + e * .20 + (FORE * math.cos(b) + np.cross(FORE, e) * math.sin(b)) * .105, q + e * .235 + (FORE * math.cos(b) + np.cross(FORE, e) * math.sin(b)) * .105, [(0, .010), (1, .009), None, (1, 0)], 6, .6, mat=TRIM) for b in np.linspace(0, TAU, 9)[:-1]]
        for s in (1, -1): b = q + e * .1 + np.cross(FORE, e) * s * .12; M.pipe(smooth_path([b, b + e * .10, b + e * .13 + FORE * .18, b + e * .12 + FORE * R.uniform(.28, .5)], 14), .024, 8, fix=.25, tone=.45, mat=R.choice((BURNT, STEEL, TRIM)))
    for z, r in ((.55, .88), (-.15, .96)):                 # rivets and gussets round both rings
        for k in range(48): a = TAU * (k + .5) / 48; e = V(math.cos(a), math.sin(a), 0); M.bolts(e * (r - .007) + V(0, 0, z), e, .010)
        for k in range(12): a = TAU * (k + .5) / 12; e = V(math.cos(a), math.sin(a), 0); M.box(e * (r - .085) + V(0, 0, z), (.012, .12, .14), .002, .5, fwd=FORE, up=e, mat=STEEL, wear=1.)
    # the pump they could not shift: a volute, its inlet open, and the frost line of the feed main it tore from
    q = V(-.30, .34, .92); t = np.linspace(0, 5.6, fine(40, 20)); M.sweep(np.stack([q + V(math.cos(u) * .17, math.sin(u) * .17, 0) for u in t]), np.stack((np.cos(np.linspace(0, TAU, 13)[:-1]), np.sin(np.linspace(0, TAU, 13)[:-1])), 1) * .07, scale=np.linspace(.45, 1.1, len(t)), tone=.55, mat=TRIM, smooth=True, wear=.9); M.lathe(q - FORE * .10, q + FORE * .24, [(0, .15), None, (.1, .17), (.45, .15), None, (.45, .09), (.8, .085), None, (.8, .12), (1, .12), None, (1, .07), (.3, .06), None, (.3, 0)], fine(28, 14), .5, mat=STEEL, wear=1.)
    for k in range(10): a = TAU * k / 10; M.lathe(q + V(math.cos(a) * .10, math.sin(a) * .10, .23), q + V(math.cos(a) * .10, math.sin(a) * .10, .262), [(0, .010), (1, .009), None, (1, 0)], 6, .6, mat=TRIM)
    for k in range(10):                                    # small lines clipped along the block, all ending at one straight cut
        a = 1.9 + k * .085; e = V(math.cos(a), math.sin(a), 0); M.pipe(np.stack([e * .51 + V(0, 0, -.30), e * .50 + V(0, 0, .15), e * .50 + V(0, 0, .60 + .02 * (k % 3))]), .010, 7, fix=.16, tone=.35 + .04 * (k % 5), mat=(TRIM, STEEL, BURNT)[k % 3])
    # heat shield: three petals of it left out of eight
    H = Surf(lambda a, t: np.stack((np.cos(a) * (.90 + t * .10), np.sin(a) * (.90 + t * .10), -.14 - t * .42), -1), lambda a, t: np.stack((0 * a, 0 * a, 0 * a - .3), -1), .004, False)
    for k in (1, 2, 5): M.plate(H, np.linspace(TAU * k / 8 + .03, TAU * (k + 1) / 8 - .03, fine(9, 5)), np.linspace(0, 1, 4), .022, .008, 0, R.uniform(.42, .56), mat=COAT, sink=.02, wear=1.2, back=True); tabs(M, H, TAU * k / 8 + .03, TAU * (k + 1) / 8 - .03, .05, .95)
    M.greeble(H, 0, (0, 1), (0, 1))
    for k in range(30): R.seed(f'eng{k}'); a = R.uniform(0, TAU); e = V(math.cos(a), math.sin(a), 0); p = e * R.uniform(.40, .72) + V(0, 0, R.uniform(.5, .95)); t = np.linspace(0, 1, 10)[:, None]; M.tubes(p + (FORE * R.uniform(.15, .6) + e * R.uniform(0, .2)) * t + V(R.gauss(0, .16), R.gauss(0, .16), 0) * t ** 2, R.choice((.007, .010, .016)), 6, tone=.35, mat=CLOTH if k % 3 == 0 else BURNT)
    del M.socket; M.sockets = []; M.scorch.append((V(0, 0, -.6), .7)); cold(M, 93, .18); M.save('WreckEngine', rays=30, reach=.9)


def wrecks(): liner(); bow(); engine()
