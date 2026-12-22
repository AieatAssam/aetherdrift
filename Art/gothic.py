"""Gothic parts shared by the human ships: traceried walls, towers, spires, arches."""
from kit import *

UP = V(0, 1, 0)
MOULD = np.array([(-.5, -.5), (.35, -.5), (.5, -.1), (.35, .2), (.15, .5), (-.5, .5)])


def prism(M, c, rows, n, tone=.5, mat=None, turn=0., wear=.5):
    """Flat-sided tower: rows of (y, radius) on an n-gon."""
    a = TAU * (np.arange(n + 1) + .5) / n + turn; e = np.stack((np.cos(a), 0 * a, np.sin(a)), 1)
    for (y0, r0), (y1, r1) in zip(rows, rows[1:]):
        for k in range(n):
            q = np.array([c + e[k] * r0 + UP * y0, c + e[k + 1] * r0 + UP * y0, c + e[k + 1] * r1 + UP * y1, c + e[k] * r1 + UP * y1]); m = (e[k] + e[k + 1]) / 2; nn = unit(m * (y1 - y0) + UP * (r0 - r1) * np.linalg.norm(m))
            w = np.linalg.norm(q[1] - q[0]); uv = np.array([(y0, 0), (y0, w), (y1, w), (y1, 0)]) + (k * 1.7, k * .9); M.raw(q, np.tile(nn, (4, 1)), np.tile((1., tone, wear * .3, 0), (4, 1)), [(0, 1, 2), (0, 2, 3)], uv, mat)


def pane(M, o, X, Y, w, h, rows=4, lit=.8, glow=(.03, .16), cols=1):
    """Lit glass, floor by floor: some rooms are dark."""
    n = unit(np.cross(X, Y)); R = M.rng
    for r in range(rows):
        for c in range(cols):
            g = R.uniform(*glow) if R.random() < lit else 0.; x0, x1 = -w / 2 + w * c / cols, -w / 2 + w * (c + 1) / cols; q = [o + X * x + Y * y for x, y in ((x0, h * r / rows), (x1, h * r / rows), (x1, h * (r + .86) / rows), (x0, h * (r + .86) / rows))]
            M.raw(q, np.tile(n, (4, 1)), np.tile((1., .4, 0, g), (4, 1)), [(0, 1, 2), (0, 2, 3)], mat=GLASS)


def wall(M, o, X, Y, w, h, n, depth=.02, lit=.72, glow=(.03, .16), tone=.5, rows=5, fill=.56, mat=STEEL, bevel=.0025, top=.92, arch=5):
    """Wall panel with n lancet openings, glass set behind it. o is the middle of the foot; faces cross(X, Y)."""
    N = unit(np.cross(X, Y)); p = w / n; lw = p * fill; lh = h * (top - .08)
    if LITE: arch = 2
    holes = [lancet(lw, lh, arch) + ((i + .5) * p - w / 2, h * .07) for i in range(n)]
    M.extrude([(-w / 2, 0), (w / 2, 0), (w / 2, h), (-w / 2, h)], o, X, Y, depth, bevel, tone, holes, mat=mat, back=False, wear=.8)
    for i in range(n):
        c = o + X * ((i + .5) * p - w / 2) + Y * h * .07 - N * depth * .42; pane(M, c, X, Y, lw * 1.06, lh * .99, rows, lit, glow, 2 if lw > .035 else 1)
        if lw > .024 and not LITE: M.beam(c + N * depth * .3, c + N * depth * .3 + Y * lh * .96, lw * .09, depth * .5, .001, .5, up=N, mat=TRIM)


def pinnacle(M, c, w, h, trim=True):
    prism(M, c, [(0, w * .5), (h * .30, w * .46), (h * .30, w * .62), (h * .36, w * .56), (h, w * .05)], 4, .5, STEEL, wear=1.5)
    if trim and not LITE: M.lathe(c + UP * h * .93, c + UP * h * 1.08, [(0, w * .02), (.35, w * .16), (.55, w * .16), (1, .0005)], 6, .6, mat=TRIM)


def cresting(M, a, b, up, h, n, depth=.012, mat=TRIM):
    """Pierced parapet between two points."""
    a, b = np.asarray(a, float), np.asarray(b, float); X = b - a; w = np.linalg.norm(X); X = X / w; p = w / n; top = []
    for i in range(n): top += [((i + .0) * p, h * .72), ((i + .5) * p, h)]
    top += [(w, h * .72)]
    holes = [] if LITE else [lancet(p * .5, h * .62, 3) + ((i + .5) * p, h * .10) for i in range(n)]
    M.extrude([(0, 0), (w, 0)] + top[::-1], a, X, up, depth, .0015, .55, holes, mat=mat, wear=.9)


def octaspire(M, c, w, h, detail=2):
    """Broach spire: eight ribbed faces with a slight flare, crockets on the ribs, gabled lucarnes, finial."""
    R = M.rng; f = lambda t: w * .5 * ((1 - t) ** 1.12 * .97 + .03) + w * .06 * max(0, .12 - t) / .12; ts = [0, .06, .12, .3, .55, .8, 1.] if not LITE else [0, .12, .5, 1.]
    prism(M, c, [(t * h, f(t)) for t in ts], 8, .42, COAT, wear=1.)
    for k in range(8):
        a = TAU * (k + .5) / 8; e = V(math.cos(a), 0, math.sin(a)); pts = np.array([c + UP * h * t + e * f(t) for t in ts]); M.sweep(pts, np.array([(-.5, -.4), (.5, -.4), (.3, .5), (-.3, .5)]) * w * .045, ups=e, scale=np.linspace(1, .4, len(ts)), tone=.6, mat=TRIM, wear=.9)
        if detail and not LITE:
            for t in np.linspace(.08, .93, 9 * detail): r = f(t); s = w * .05 * (1 - t * .6); M.box(c + UP * (h * t + s * .3) + e * (r + s * .5), (s * .6, s * .8, s * 1.1), .001, .6, fwd=e, taper=.5, mat=TRIM)
    if detail:
        for tier, t in enumerate((.10, .36) if detail > 1 else (.12,)):
            for k in range(4):
                a = TAU * k / 4 + (TAU / 8 if tier else 0); n = V(math.cos(a), 0, math.sin(a)); X = np.cross(UP, n); r = f(t) * .93; ww = w * (.20 - .06 * tier); hh = ww * 2.3; o = c + UP * h * t + n * (r + ww * .06)
                M.extrude([(-ww / 2, 0), (ww / 2, 0), (ww / 2, hh * .55), (0, hh), (-ww / 2, hh * .55)], o, X, UP, ww * .5, .001, .55, [lancet(ww * .52, hh * .62, 3) + (0, hh * .06)], mat=STEEL); pane(M, o + UP * hh * .06, X, UP, ww * .55, hh * .6, 2, .9, (.08, .25))
    M.lathe(c + UP * h * .985, c + UP * h * 1.16, [(0, w * .025), (.12, w * .065), (.2, w * .065), (.3, w * .02), (.5, w * .02), (.58, w * .045), (.66, w * .012), (1, .001)], 8, .65, mat=TRIM); return c + UP * h * 1.17


def tower(M, c, w, h, tiers=3, n=3, spire=1., detail=2, nav=.035, shrink=.80, lit=.72):
    """Square gothic tower in set-back stages, clasped by stepped buttresses. n: lancets per face."""
    R = M.rng; c = np.asarray(c, float); y = 0.; ww = w; share = np.array([1.25, 1., .78, .6][:tiers]); share = share / share.sum() * h
    for k in range(tiers):
        th = share[k]; o = c + UP * y; M.box(o + UP * th / 2, (ww * .80, th, ww * .80), .003, .15, mat=STEEL)
        nk = max(1, n - (k > 0) - (k > 2))
        for q in range(4):
            a = TAU * q / 4; N = V(math.cos(a), 0, math.sin(a)); X = np.cross(UP, N); wall(M, o + N * ww * .435, X, UP, ww * .80, th * .955, nk, ww * .055, lit, tone=R.uniform(.4, .6), rows=max(3, int(th / .055)), arch=4 if detail else 2)
            if detail > 1:                                 # hood mould over the lights, and a gable breaking the string course
                M.extrude([(-ww * .24, 0), (ww * .24, 0), (0, ww * .34)], o + N * ww * .475 + UP * th * .90, X, UP, ww * .035, .0015, .6, [] if LITE else [np.array([(math.cos(b) * ww * .055, ww * .115 + math.sin(b) * ww * .055) for b in np.linspace(0, TAU, 8, endpoint=False)])], mat=TRIM)
        for sx, sz in ((1, 1), (-1, 1), (1, -1), (-1, -1)):   # clasping buttresses step in twice on the way up
            p = o + V(sx, 0, sz) * ww * .44
            for lo, hi, s in ((-.02, .42, .235), (.42, .80, .19), (.80, 1.04, .145)): M.box(p + UP * th * (lo + hi) / 2, (ww * s, th * (hi - lo), ww * s), .003, .5 + .1 * s, taper=.93, wear=1.); M.box(p + UP * th * hi, (ww * s * 1.12, ww * .035, ww * s * 1.12), .002, .6, taper=.75, mat=TRIM)
            pinnacle(M, p + UP * th * 1.03, ww * .14, ww * (.62 if k < tiers - 1 else .85), detail > 0)
        e = ww * .5; M.sweep(np.array([o + UP * th * .985 + V(x, 0, z) * e for x, z in ((1, 1), (1, -1), (-1, -1), (-1, 1))]), MOULD * (ww * .11, ww * .085) * (-1, 1), closed=True, tone=.6, mat=TRIM, wear=.9)
        if detail > 1:
            for a, b in (((1, 1), (1, -1)), ((1, -1), (-1, -1)), ((-1, -1), (-1, 1)), ((-1, 1), (1, 1))): cresting(M, o + UP * th * 1.0 + V(a[0], 0, a[1]) * e * .86, o + UP * th * 1.0 + V(b[0], 0, b[1]) * e * .86, UP, ww * .15, 7 if ww > .3 else 5, ww * .025)
        y += th; ww *= shrink
    tip = octaspire(M, c + UP * y, ww * 1.02, spire, detail)
    if nav: M.socket('nav', tip, nav)
    return tip


def rose(M, c, r, face=1, lit=(.06, .22)):
    """Rose window: twelve petals of tracery cut from one plate, over lit glass."""
    X, Z = V(face, 0, 0), V(0, 0, face); n = 12; circ = lambda k, rad, a0=0., cx=0., cy=0.: np.array([(cx + math.cos(a0 + TAU * i / k) * rad, cy + math.sin(a0 + TAU * i / k) * rad) for i in range(k)]); holes = []
    for k in range(n):
        a = TAU * k / n; w = TAU / n; p = lambda b, q: (math.cos(b) * q * r, math.sin(b) * q * r)
        holes.append(np.array([p(a, .24), p(a + w * .30, .52), p(a + w * .24, .60), p(a, .66), p(a - w * .24, .60), p(a - w * .30, .52)])); holes.append(circ(8, r * .085, 0, math.cos(a + w / 2) * r * .74, math.sin(a + w / 2) * r * .74))
        holes.append(np.array([p(a - w * .20, .76), p(a, .71), p(a + w * .20, .76), p(a + w * .15, .87), p(a - w * .15, .87)]))
    holes.append(circ(12, r * .15)); M.extrude(circ(48, r), c, X, UP, r * .16, .002, .6, holes, mat=TRIM, back=False)
    for k in range(n):
        for lo, hi in ((0, .2), (.2, .68), (.68, .95)):
            a, b = TAU * (k - .5) / n, TAU * (k + .5) / n; g = M.rng.uniform(*lit); q = [c - Z * r * .06 + X * math.cos(t) * r * s + UP * math.sin(t) * r * s for t, s in ((a, lo), (b, lo), (b, hi), (a, hi))]; M.raw(q, np.tile(Z, (4, 1)), np.tile((1., .4, 0, g), (4, 1)), [(0, 1, 2), (0, 2, 3)], mat=GLASS)
    ang = np.linspace(0, TAU, 48, endpoint=False)
    for s, w in ((1.03, .10), (1.14, .06)): M.sweep(np.stack((c[0] + np.cos(ang) * r * s, c[1] + np.sin(ang) * r * s, np.full(48, c[2] + face * r * .06)), 1), np.array([(-.5, -.5), (.5, -.5), (.3, .5), (-.3, .5)]) * (r * w, r * .26), ups=Z, closed=True, tone=.6, mat=TRIM, wear=1.)
