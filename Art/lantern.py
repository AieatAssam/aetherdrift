"""The Lantern: humanity's beacon. The plan view (rings, nine spokes, lamps in fours) is the design that
Chapter 1 finds cut into the derelict's wall, so both are drawn from MOTIF."""
from kit import *

# Ring radii as a share of the outer ring, spoke count, lamps per ring. Shared with derelict.py.
MOTIF = dict(rings=(1., .715, .44), spokes=9, lamps=(144, 108, 72), core=.115)


def lantern():
    M = Model(91); R = M.rng; M.mat = COAT; RAD = 4.64
    P = lambda a, r, y=0.: V(math.cos(a) * r, y, math.sin(a) * r); ns = MOTIF['spokes']
    def ring(r, y, sec, n=216, **kw): a = np.linspace(0, TAU, n if not LITE else n // 2, endpoint=False); M.sweep(np.stack((np.cos(a) * r, np.full(len(a), y), np.sin(a) * r), 1), sec, closed=True, **kw)
    for k, (f, lamps) in enumerate(zip(MOTIF['rings'], MOTIF['lamps'])):
        r = RAD * f; s = (1.25, .9, .66)[k]
        # keel ring: a slim blade section, with a rail floating above and below it
        ring(r, 0, np.array([(-.10, -.05), (.0, -.075), (.13, -.03), (.15, 0), (.13, .03), (0, .075), (-.10, .05)]) * s, tone=.62, wear=.35)
        for y in (.2, -.2): ring(r - .02 * s, y * s, np.array([(-.022, -.014), (.022, -.014), (.022, .014), (-.022, .014)]) * s, tone=.5, mat=STEEL)
        ring(r - .13 * s, 0, np.array([(-.016, -.05), (.016, -.05), (.016, .05), (-.016, .05)]) * s, tone=.35, mat=TRIM)
        for q in range(lamps):
            g, m = divmod(q, 4); a = TAU * (g + .14 + m * .24) / (lamps / 4); e = P(a, 1.); t = V(-e[2], 0, e[0])
            # one lamp: hooded bell on the outer edge, cooling vanes above and below
            c = e * (r + .13 * s); M.lathe(c, c + e * .16 * s, [(0, .03 * s), (.25, .052 * s), (1, .072 * s), None, (1, .060 * s), (.55, .046 * s)], 14, .5, mat=TRIM)
            M.disc(c + e * .115 * s, e, .054 * s, 14, .5, 1., mat=GLASS)
            for y in (1, -1): M.extrude([(-.08 * s, .03 * s), (.12 * s, .02 * s), (.06 * s, .19 * s), (-.05 * s, .22 * s)] if y > 0 else [(-.08 * s, -.03 * s), (.12 * s, -.02 * s), (.06 * s, -.19 * s), (-.05 * s, -.22 * s)], e * r + t * .0, e, V(0, 1, 0), .012 * s, .002, .42, mat=STEEL, wear=.5)
            if m == 0:                                    # each group of four hangs on a frame, tall enough to read as a crown
                b = TAU * (g + .02) / (lamps / 4); d = P(b, 1.)
                for y in (1, -1): M.beam(d * (r - .02 * s) + V(0, y * .02, 0), d * (r + .05 * s) + V(0, y * (.46 if k == 0 else .3) * s, 0), .03 * s, .07 * s, .004, .55, up=d, w2=.008 * s, h2=.012 * s)
                M.box(d * (r - .04 * s), (.10 * s, .22 * s, .13 * s), .008 * s, R.uniform(.45, .62), fwd=d, mat=PAINT if g % 3 == 0 else COAT)
        # service walk on the inner side, with the small irregularities people leave
        for q in range(int(70 * f)):
            a = R.uniform(0, TAU); M.box(P(a, r - .16 * s, R.uniform(-.05, .05)), (R.uniform(.03, .07), R.uniform(.03, .08), R.uniform(.05, .16)), .004, R.uniform(.3, .6), fwd=P(a + math.pi / 2, 1.), mat=STEEL)
    # spokes: paired slender arches, laced, with stay cables to the ends of the core
    for q in range(ns):
        a = TAU * (q + .5) / ns; e = P(a, 1.); t = V(-e[2], 0, e[0]); rr = np.linspace(.42, RAD - .1, 26); arch = .34 * np.sin(np.linspace(0, math.pi, 26)) ** .8
        for y in (1, -1): M.sweep(np.stack([e * r + V(0, y * (h + .03), 0) for r, h in zip(rr, arch)]), np.array([(-.032, -.018), (.032, -.018), (.022, .022), (-.022, .022)]), scale=np.linspace(1.5, .8, 26), tone=.6)
        for i in range(1, 25):
            h = arch[i] + .03; M.beam(e * rr[i] + V(0, -h, 0), e * rr[i] + V(0, h, 0), .016, .03, .002, .45, mat=STEEL)
            if i < 24: h2 = arch[i + 1] + .03; z = 1 if i % 2 else -1; M.beam(e * rr[i] + V(0, -h * z, 0), e * rr[i + 1] + V(0, h2 * z, 0), .009, .009, .001, .4, mat=STEEL)
        M.beam(e * .4, e * (RAD - .1), .035, .02, .003, .4, mat=TRIM)
        for y in (1, -1):
            M.tubes(np.stack([e * .13 + V(0, y * 2.55, 0), e * (RAD * MOTIF['rings'][1]) + V(0, y * .2, 0)]), .0065, 6, tone=.5, mat=STEEL); M.tubes(np.stack([e * .10 + V(0, y * 3.05, 0), e * RAD + V(0, y * .3, 0)]), .0065, 6, tone=.5, mat=STEEL)
        M.box(e * (RAD * MOTIF['rings'][1]), (.24, .2, .3), .012, .6, fwd=e); M.box(e * (RAD - .06), (.3, .26, .2), .014, .62, fwd=e, mat=PAINT); M.box(e * (RAD * MOTIF['rings'][2]), (.2, .16, .22), .01, .55, fwd=e)
        if q % 3 == 0: M.socket('nav', e * (RAD + .02) + V(0, .5, 0), .045)
    # core: a fluted spindle, lit through long slots
    core = Surf(lambda y, v: np.stack((np.cos(TAU * v / 12) * CR(y), y, np.sin(TAU * v / 12) * CR(y)), -1), lambda y, v: np.stack((0 * y, y, 0 * y), -1), crease=False)
    CR = curve([-3.3, -2.7, -1.6, -.7, 0, .7, 1.6, 2.7, 3.3], [.05, .12, .2, .37, .42, .37, .2, .12, .05])
    M.lathe(V(0, -3.3, 0), V(0, 3.3, 0), [(t, float(CR(-3.3 + 6.6 * t)) * .93) for t in np.linspace(0, 1, 50)], 48, .25, mat=STEEL)
    ys = [-2.9, -2.3, -1.75, -1.25, -.8, -.4, .4, .8, 1.25, 1.75, 2.3, 2.9]
    M.armour(core, ys, list(range(13)), h=(.006, .014), gap=.012, bevel=.006, grid=.07, split=.25, notch=.1, tone=(.55, .72), odd=.14)
    for k in range(24):
        a = TAU * k / 24; M.beam(P(a, .405, -.30), P(a, .405, .30), .02, .012, .002, .5, glow=.9 if k % 2 else .55, up=P(a, 1.), mat=GLASS); M.beam(P(a + .13, .41, -.36), P(a + .13, .41, .36), .022, .05, .004, .55, up=P(a + .13, 1.))
    for y, r in ((.4, .5), (-.4, .5), (1.25, .33), (-1.25, .33), (2.3, .2), (-2.3, .2), (.0, .46)): M.lathe(V(0, y - .035, 0), V(0, y + .035, 0), [(0, r * .8), None, (0, r), (.25, r * 1.04), (.75, r * 1.04), (1, r), None, (1, r * .8)], 48, .6, mat=TRIM)
    for s in (1, -1):
        M.lathe(V(0, s * 3.25, 0), V(0, s * 4.3, 0), [(0, .06), (.1, .075), (.16, .03), (.5, .018), (1, .004)], 16, .55, mat=TRIM); M.disc(V(0, s * 3.36, 0), V(0, s, 0), .05, 16, .5, 1., mat=GLASS)
        for k in range(6): a = TAU * k / 6; M.beam(P(a, .1, s * 3.0), P(a, .035, s * 3.9), .02, .035, .003, .55, up=P(a, 1.), w2=.004, h2=.006)
        M.socket('nav', (0, s * 4.32, 0), .05)
    # docks: the only things here sized for people
    for k, a in enumerate((.35, 2.5, 4.4)):
        e = P(a, 1.); y = (.62, -.66, .95)[k]; M.tube(e * .3 + V(0, y, 0), e * .72 + V(0, y, 0), .045, .045, 14, .5, mat=STEEL); M.lathe(e * .7 + V(0, y, 0), e * .8 + V(0, y, 0), [(0, .05), (.2, .075), (1, .075), None, (1, .05)], 16, .65, mat=PAINT)
        c = e * .92 + V(0, y, 0); M.box(c, (.09, .08, .24), .014, .7, fwd=e, taper=.8); M.box(c + e * .1 + V(0, .045, 0), (.05, .02, .05), .004, .5, .6, fwd=e, mat=GLASS)
        for q in range(8): b = R.uniform(0, TAU); M.box(P(b, float(CR(y)) + .02, y + R.uniform(-.2, .2)), (.05, .06, .04), .006, R.uniform(.4, .6), fwd=P(b, 1.), mat=STEEL)
    M.save('Lantern', rays=32)
