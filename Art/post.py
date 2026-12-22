"""The listening post: a mast with three great ears, dropped by the Vesper and left behind. Older than radar, and as quiet."""
from kit import *
from gothic import prism


def post():
    M = Model(77); Y = V(0, 1, 0)
    ring = lambda c, r, w, h, **k: M.lathe(c - Y * h / 2, c + Y * h / 2, [(0, r - w), None, (0, r), (.5, r + w * .25), (1, r), None, (1, r - w)], 32, .5, **k)
    # spine: weight below, instrument drum in the middle, spirelet above
    prism(M, V(0, -.62, 0), [(0, .012), (.10, .05), (.22, .055), (.24, .040), (.52, .034)], 8, .45, STEEL)
    M.lathe(V(0, -.70, 0), V(0, -.55, 0), [(0, .002), (.2, .045), (.55, .07), (.85, .06), (1, .03)], 24, .4, mat=TRIM, wear=.8)
    M.lathe(V(0, -.13, 0), V(0, .13, 0), [(0, .05), (.05, .115), None, (.05, .13), (.95, .13), None, (.95, .115), (1, .05)], 40, .5, mat=COAT, wear=.9)
    for y in (-.115, -.04, .04, .115): ring(V(0, y, 0), .137, .012, .014, mat=TRIM, wear=.8)
    for k in range(16):
        a = TAU * k / 16; e = V(math.cos(a), 0, math.sin(a)); M.box(e * .137, (.012, .20, .016), .003, .5, fwd=e, mat=STEEL)
        if k % 2: M.box(e * .136 + Y * .078, (.022, .030, .008), .002, .5, .55 if k in (3, 9) else 0., fwd=e, mat=GLASS)
    prism(M, V(0, .12, 0), [(0, .055), (.07, .05), (.085, .062), (.10, .045), (.56, .004)], 8, .5, COAT); M.lathe(V(0, .665, 0), V(0, .72, 0), [(0, .003), (.5, .013), (1, .002)], 10, .6, mat=TRIM)
    for k in range(4): a = TAU * (k + .5) / 4; e = V(math.cos(a), 0, math.sin(a)); prism(M, e * .085 + Y * .12, [(0, .012), (.09, .010), (.10, .014), (.20, .001)], 6, .55, TRIM)
    # three ears: long horns with rolled lips, ribbed, each on a yoke
    for k in range(3):
        a = TAU * k / 3 + .4; e = V(math.cos(a), 0, math.sin(a)); d = unit(e + Y * (.42, .10, -.22)[k]); s = unit(np.cross(Y, e)); c = e * .20 + Y * (.02, .0, -.02)[k]; L = .52
        rad = lambda t: .020 + .030 * t + .185 * t ** 3.2; ts = np.linspace(0, 1, 18)
        M.lathe(c, c + d * L, [(t, rad(t)) for t in ts] + [(1.012, rad(1) + .010), (1.02, rad(1)), None] + [(t, rad(t) - .007) for t in ts[::-1]], 44, .62, mat=COAT, wear=1.)
        for t in (.30, .52, .70, .84): M.lathe(c + d * L * (t - .006), c + d * L * (t + .006), [(0, rad(t)), None, (0, rad(t) + .008), (1, rad(t) + .008), None, (1, rad(t))], 44, .5, mat=TRIM, wear=.8)
        u = unit(np.cross(d, s))
        for j in range(8):
            b = TAU * j / 8; f = s * math.cos(b) + u * math.sin(b); q = np.linspace(.25, 1., 12); M.tubes(np.stack([c + d * L * t + f * (rad(t) + .003) for t in q]), .0035, 5, tone=.55, mat=STEEL)
        M.disc(c + d * L * .12, d, rad(.12), 16, .3, .10, mat=GLASS)
        M.lathe(c - d * .10, c + d * .03, [(0, .015), (.15, .036), (.8, .036), (1, .022)], 20, .45, mat=STEEL, wear=.7)
        for z in (1, -1): M.beam(e * .12 + s * z * .035, c + d * .16 + s * z * .052, .014, .022, .003, .5, mat=STEEL)
        M.tubes(np.stack([c - d * .09, c - d * .15 - Y * .05, e * .10 - Y * .12, e * .04 - Y * .22]), .006, 6, tone=.4, mat=TRIM)
        # stays from the spire to the lip
        M.tubes(np.stack([Y * .46, c + d * L * .99 + u * rad(1) * (1 if u[1] > 0 else -1)]), .0025, 5, tone=.5, mat=STEEL)
    M.socket('nav', (0, .735, 0), .035)
    M.save('Post', rays=40, reach=.7)
