"""The Marguerite: a lifeboat for forty, six years past its service date."""
from kit import *


def marguerite():
    M = Model(58); R = M.rng
    BODY = [(0, 1), (.42, .98), (.78, .72), (.98, .25), (1, -.2), (.86, -.68), (.5, -.95), (0, -1), (-.5, -.95), (-.86, -.68), (-1, -.2), (-.98, .25), (-.78, .72), (-.42, .98)]; m = len(BODY)
    st = [(-1.12, .36, .33, .33, 0), (-.95, .46, .42, .40, 0), (-.4, .5, .47, .42, 0), (.45, .5, .47, .42, 0), (.95, .43, .38, .38, -.02), (1.3, .28, .24, .27, -.05), (1.45, .15, .12, .14, -.07)]
    S = hull(BODY, st, .10); C = hull(BODY, [(z, w * .95, t * .95, b * .95, y) for z, w, t, b, y in st], .10)
    M.plate(C, np.linspace(-1.12, 1.45, 30), np.linspace(0, .999, 3), 0, 0, 0, .2, mat=STEEL)
    for v in range(1, m): M.plate(C, np.linspace(-1.12, 1.45, 30), np.linspace(v, v + .999, 3), 0, 0, 0, .2, mat=STEEL)
    M.disc(V(0, 0, -1.12), V(0, 0, -1), .34, 28, .3, mat=STEEL); M.disc(V(0, -.07, 1.45), V(0, 0, 1), .135, 20, .3, mat=STEEL)
    zs = [-1.1, -.82, -.42, .0, .42, .78, 1.08, 1.42]; vs = [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14]
    cockpit = lambda z, v: 1. if (.78 < z < 1.08 and (v < 3 or v > 11)) else .02
    M.armour(S, zs, vs, h=(.012, .020), gap=.010, bevel=.008, grid=.055, split=.38, notch=.25, tone=(.5, .72), odd=.16, missing=cockpit)
    # flight deck: six panes in heavy frames
    for v in (0, 1, 2, 11, 12, 13):
        a, b = np.linspace(.80, 1.06, 5), np.linspace(v + .10, v + .90, 5); M.plate(S, a, b, -.004, .004, 0, .5, mat=GLASS, cell=v, glow=.18 if v in (0, 12) else .05)
    for v in (0, 1, 2, 3, 11, 12, 13):
        q = np.linspace(.76, 1.10, 6); p, n = S(q, np.full(6, v + 1e-3)); M.sweep(p + n * .012, np.array([(-.016, -.02), (.016, -.02), (.012, .016), (-.012, .016)]), ups=n, tone=.45, mat=TRIM, wear=.8)
    for z in (.785, 1.075):
        for lo, hi in ((0, 3), (11, 14)): v = np.linspace(lo + .001, hi - .001, 25); p, n = S(np.full(25, z), v); M.sweep(p + n * .012, np.array([(-.016, -.02), (.016, -.02), (.012, .016), (-.012, .016)]), ups=n, tone=.45, mat=TRIM, wear=.8)
    # frames round the cabin, and the strapped-on patches that keep it shut
    for z in (-.82, -.42, .42):
        v = np.linspace(0, m, 71)[:-1]; p, n = S(np.full(70, z), v, None); M.sweep(p + n * .018, np.array([(-.022, -.02), (.022, -.02), (.016, .012), (-.016, .012)]), ups=n, tone=.55, closed=True, wear=.9, mat=STEEL)
    for z, v, a, b, k in ((-.66, 2.4, .13, .5, PAINT), (-.64, 11.6, .14, .45, STEEL), (.6, 3.4, .12, .4, STEEL), (-.62, 10.3, .14, .5, PAINT), (-.05, 5.4, .2, .4, STEEL)):
        M.plate(S, np.linspace(z - a, z + a * .8, 6), np.linspace(v - b * .5, v + b * .5, 5), .032, .006, 0, R.uniform(.35, .8), mat=k, cut=.6)
        for i in np.linspace(z - a * .85, z + a * .65, 7):
            for j in (v - b * .42, v + b * .42): p, n = S(i, j); M.lathe(p + n * .03, p + n * .040, [(0, .007), (1, .006), None, (1, .0)], 6, .6, mat=STEEL)
    # cabin ports: forty people behind them
    for s, v in ((1, 3.5), (-1, 10.5)):
        for k, z in enumerate((-.66, -.54, -.30, -.18, .10, .22, .54, .66)):
            p, n = S(z, v); M.lathe(p, p + n * .034, [(0, .04), None, (0, .038), (.7, .038), (1, .032), None, (1, .026), (.6, .025)], 18, .5, mat=TRIM, wear=.8); M.disc(p + n * .022, n, .026, 18, .5, (.7, .5, .9, .0, .8, .6, .0, .75)[k], mat=GLASS)
        c = 2.5 if s > 0 else 11.5; M.plate(S, np.linspace(-.375, .375, 16), np.linspace(c - .34, c + .34, 7), .036, .006, 0, .66, cut=.4, mat=COAT, wear=.8); M.text('MARGUERITE', S, .0, c, .118, s, .046, .02, PAINT, grain=.08)
        M.text('LB 40', S, .93, 3.45 if s > 0 else 10.55, .085, s, .0245, .02, PAINT)
    # side tanks slung on brackets
    for s in (1, -1):
        c = V(s * .60, -.27, 0); M.lathe(c + V(0, 0, -.72), c + V(0, 0, .52), [(0, .002), (.005, .05), (.03, .09), (.09, .125), (.2, .135), (.8, .135), (.91, .125), (.97, .09), (.995, .05), (1, .002)], 28, .62, mat=PAINT, wear=.5)
        for z in (-.45, -.1, .28): M.lathe(c + V(0, 0, z), c + V(0, 0, z + .04), [(0, .13), None, (0, .146), (1, .146), None, (1, .13)], 28, .4, mat=STEEL, wear=.9); M.beam(c + V(-s * .1, .05, z + .02), V(s * .42, -.16, z + .02), .035, .05, .005, .5, mat=STEEL)
        M.tubes(np.stack([c + V(0, .13, -.6), c + V(-s * .02, .2, -.7), V(s * .36, -.05, -.98), V(s * .3, -.02, -1.1)]), .014, 8, tone=.5, mat=TRIM)
        # stub wing with manoeuvring jets
        M.extrude([(-.95, 0), (-.45, 0), (-.62, .27), (-.92, .30)], V(s * .42, .1, 0), V(0, 0, 1), V(s, .18, 0), .05, .008, .6, mat=COAT, wear=1.); M.box(V(s * .74, .155, -.77), (.06, .09, .34), .012, .55, mat=PAINT)
        for y in (1, -1): M.lathe(V(s * .74, .155 + y * .04, -.68), V(s * .74, .155 + y * .085, -.68), [(0, .016), (1, .028), None, (1, .022), (.3, .012)], 12, .3, mat=BURNT)
        M.socket('nav', (s * .775, .16, -.6), .028)
        # landing skid, folded
        M.tubes(np.stack([V(s * .28, -.42, .6), V(s * .30, -.50, .5), V(s * .30, -.52, -.5), V(s * .28, -.44, -.65)]), .02, 8, tone=.45, mat=STEEL)
        for z in (-.4, 0, .4): M.beam(V(s * .29, -.38, z), V(s * .30, -.52, z), .025, .04, .004, .5, mat=STEEL)
        for z in np.arange(-.36, .4, .12):                 # grab rail
            p, n = S(z, 2.05 if s > 0 else 11.95); M.beam(p, p + n * .05, .008, .008, .001, .6, mat=TRIM)
        p, n = S(np.linspace(-.36, .36, 8), np.full(8, 2.05 if s > 0 else 11.95)); M.tubes(p + n * .05, .006, 6, ups=n, tone=.7, mat=TRIM)
    # roof: docking collar, dish that is still transmitting, whip aerials, radiator
    c = V(0, .44, .12); M.lathe(c, c + V(0, .13, 0), [(0, .25), (.3, .235), (.6, .2), None, (.6, .19), (1, .185), None, (1, .15), (.4, .14)], 36, .6, mat=TRIM, wear=.8); M.disc(c + V(0, .055, 0), V(0, 1, 0), .15, 30, .35, mat=STEEL)
    for k in range(12): a = TAU * k / 12; M.box(c + V(math.cos(a) * .215, .07, math.sin(a) * .215), (.03, .05, .03), .004, .5, fwd=V(math.cos(a), 0, math.sin(a)), mat=STEEL)
    M.beam(V(.06, .44, -.55), V(.10, .68, -.6), .035, .035, .004, .5, mat=STEEL); d = unit(V(.35, .75, .55)); q = V(.10, .69, -.6)
    M.lathe(q, q + d * .12, [(0, .02), (.1, .09), (.45, .19), (1, .27), None, (1, .262), (.45, .18), (.12, .06), (.1, 0)], 36, .75, mat=COAT, wear=.9); M.beam(q + d * .02, q + d * .24, .012, .012, .001, .5, mat=STEEL); M.box(q + d * .25, (.035, .035, .05), .004, .5, fwd=d, mat=TRIM); M.socket('nav', q + d * .29, .022)
    for x, z, h in ((-.12, -.62, .55), (-.2, -.7, .38), (-.06, -.75, .3)): M.beam(V(x, .42, z), V(x * 1.1, .42 + h, z - .05), .012, .012, .001, .5, w2=.003, h2=.003, mat=STEEL)
    for k in range(9): M.box(V(-.0, .475, -.88 + k * .022), (.44, .06, .006), .001, .4, mat=STEEL)
    M.greeble(S, 170, (-1.05, .7), (5, 9), (.02, .07), (.02, .05), thresh=.35); M.greeble(S, 60, (-1.05, .6), (0, 14), (.015, .045), (.022, .04), thresh=.6)
    # nose: berthing lamp and buffer
    M.lathe(V(0, -.07, 1.42), V(0, -.07, 1.54), [(0, .16), (.4, .165), (1, .12), None, (1, .1), (.6, .09)], 28, .4, mat=STEEL, wear=1.); M.disc(V(0, -.07, 1.49), V(0, 0, 1), .09, 20, .5, .8, mat=GLASS)
    # hazard band round the tail
    for k in range(40):
        a = k / 40 * m; b = (k + .5) / 40 * m; q = [S(z, x)[0] + S(z, x)[1] * .030 for z, x in ((-1.0, a), (-1.0, b), (-.9, b + .12), (-.9, a + .12))]; n = S(-.95, (a + b) / 2)[1]; M.raw(q, np.tile(n, (4, 1)), np.tile((1., .95 if k % 2 else .1, .6, 0), (4, 1)), [(0, 1, 2), (0, 2, 3)], mat=PAINT)
    M.box(V(0, 0, -1.14), (.5, .44, .1), .02, .4, mat=STEEL); M.engine(V(.17, .02, -1.2), .13, .25, 28, 12); M.engine(V(-.17, .02, -1.2), .13, .25, 28, 12); M.engine(V(0, -.2, -1.18), .07, .15, 20, 8); M.engine(V(0, .2, -1.18), .07, .15, 20, 8, 0.)
    for p, r in ((V(.5, .1, -.3), .28), (V(-.42, .25, .1), .3), (V(.2, .45, .5), .22), (V(.35, -.3, .7), .3), (V(-.4, -.2, .5), .25), (V(0, .4, -.8), .35)): M.scorch.append((p, r))      # old burns
    M.save('Marguerite', rays=40, reach=.7)
