"""The Cinder Scavengers. Nobody built these ships; people kept them going. Each is parts of three dead ones,
cut with a torch and joined with whatever was hot. One unit is about twelve metres.
  CinderMaul      the cutter: ore-barge bow, liner midships, a warship's engines
  CinderCrow      the grabber: one engine far too big for it, and two arms that do not match
  CinderCrucible  the smelter: a furnace drum slung between two hulls of different lengths
Groups: a = the scavengers' own steel and red lead, b = pale liner plating, c = grey-green warship armour."""
from kit2 import *
from vesper import core, rib
BOX = [(0, 1), (.62, 1), (.94, .72), (1, .2), (1, -.45), (.72, -.92), (0, -1), (-.72, -.92), (-1, -.45), (-1, .2), (-.94, .72), (-.62, 1)]
LINER = prof_ellipse(14, 2.35)
WAR = [(0, .86), (.45, 1), (.92, .52), (1, .1), (.90, -.38), (.5, -1), (0, -.86), (-.5, -1), (-.90, -.38), (-1, .1), (-.92, .52), (-.45, 1)]


@steady
def bulkhead(M, S, z, m, k=.93, face=1, tone=.3, mat=STEEL):
    v = np.linspace(0, m, m * 4 + 1)[:-1]; P, _ = S(np.full(len(v), z), v); c = P.mean(0); P = c + (P - c) * k; T = tessellate_polygon([[Vector((p[0], p[1], 0)) for p in P]]); M.raw(P, np.tile(V(0, 0, face), (len(P), 1)), np.tile((1., tone, .3, 0), (len(P), 1)), T, mat=mat)


@steady
def seam(M, S, z, m, r=.014, lift=.02, v0=0, v1=None, wob=.02):
    """Weld bead all round a hull joint, never quite straight."""
    v = np.linspace(v0, v1 or m, 90 if not LITE else 34); zz = z + wob * noise3(np.stack((v * 1.7, 0 * v + z, 0 * v), 1)); P, N = S(zz, v); M.weld(P + N * lift, r, N, closed=False)


@steady
def patchplate(M, S, z, v, dz, dv, mat=STEEL, tone=.5, lift=.03, bolts=True):
    """A repair: thick plate laid over the hull, welded round, bolted where somebody ran out of rod."""
    M.plate(S, np.linspace(z - dz, z + dz, 6), np.linspace(v - dv, v + dv, 6), lift, .005, 0, tone, cut=M.rng.uniform(.3, .8), sink=.03, mat=mat, wear=1.)
    e = [(z - dz, v - dv), (z + dz, v - dv), (z + dz, v + dv), (z - dz, v + dv), (z - dz, v - dv)]; pts = []
    for (a, b), (c, d) in zip(e, e[1:]): pts += [(a + (c - a) * t, b + (d - b) * t) for t in np.linspace(.08, .92, 7)]
    q = np.array(pts); P, N = S(q[:, 0], q[:, 1]); M.weld(P + N * lift * .45, .009, N)
    if bolts:
        for t in np.linspace(-.8, .8, 6):
            for s in (-.8, .8): p, n = S(z + dz * t, v + dv * s); M.bolts(p + n * (lift + .002), n, .0065)


def still(p): return p[:, :2] * .03 + p[:, 2:] * .01


@steady
def furnace(M, c, d, r, L, up=UP, door=True, glow=.9, bricks=26, size=2.2):
    """Open-hearth furnace: ribbed shell, brick-lined mouth, crusted melt inside."""
    d, x, y = frame(d, up); c = np.asarray(c, float); a = c - d * L; n = 40
    M.lathe(a, c, [(0, r * .55), (.05, r * .8), (.12, r * .98), (.9, r * 1.0), (1, r * 1.06)], n, .5, mat=BURNT, wear=.6); M.disc(a, -d, r * .55, 24, .4, mat=STEEL)
    for t in np.linspace(.14, .88, 5): q = a + d * L * t; M.lathe(q - d * r * .035, q + d * r * .035, [(0, r), None, (0, r * 1.09), (1, r * 1.09), None, (1, r)], n, .45, mat=STEEL, wear=.9)
    for k in range(14):                                    # buckstays along the shell
        e = x * math.cos(TAU * k / 14) + y * math.sin(TAU * k / 14); M.beam(a + d * L * .13 + e * r * 1.09, a + d * L * .9 + e * r * 1.09, r * .09, r * .10, r * .012, .5, up=e, mat=STEEL if k % 3 else TRIM)
    ph = M.rng.uniform(0, 50)
    for k in range(bricks if not LITE else bricks // 2):     # the lining: tapered blocks, some fallen out
        if M.rng.random() < .06: continue
        w = TAU / (bricks if not LITE else bricks // 2); q = w * k; e = x * math.cos(q) + y * math.sin(q); g = .03 + .05 * M.rng.random(); M.box(c + e * r * .955 + d * r * M.rng.uniform(.0, .05), (r * .20, w * r * .90, r * .30), r * .02, M.rng.uniform(.25, .5), g * .3 if M.rng.random() < .3 else 0, fwd=d, up=np.cross(d, e), mat=BURNT)
    m, h = (40, 16) if not LITE else (20, 7); an = np.linspace(0, TAU, m + 1); ts = np.linspace(0, 1, h); E = np.outer(np.cos(an), x) + np.outer(np.sin(an), y)      # glowing wall, hotter with depth
    M.keep_uv = True; P = c - d * (ts[:, None, None] * L * .72) + E[None] * (r * (.87 - .10 * ts ** 2))[:, None, None]; N = np.tile(-E, (h, 1)); f = fbm(P.reshape(-1, 3) * 1. + ph, 3.2 / r, 4); g = np.clip(np.repeat(ts, m + 1) ** .7 * .20 + f * .10 + .02, .021, 1) * glow * .24; g = np.maximum(g, .0225)
    i = (np.arange(h - 1)[:, None] * (m + 1) + np.arange(m)).ravel(); T = np.concatenate((np.stack((i, i + 1, i + m + 2), 1), np.stack((i, i + m + 2, i + m + 1), 1))); M.raw(P.reshape(-1, 3), N, np.stack((np.ones(len(g)), np.full(len(g), .3), 0 * g, g), 1), T, still(P.reshape(-1, 3)), mat=ROCK)
    # the melt: slabs of dark crust jostling, with the light coming up between them
    k, mm = (34, 84) if not LITE else (20, 50); an = np.linspace(0, TAU, mm + 1); rr = np.linspace(0, .80, k); A, B = np.meshgrid(rr, an, indexing='ij'); u = np.stack((np.cos(B) * A, np.sin(B) * A), -1).reshape(-1, 2); w = u + .05 * np.stack((noise3(np.column_stack((u * 5, 0 * u[:, 0])), 3), noise3(np.column_stack((u * 5, 0 * u[:, 0] + 9)), 4)), 1)
    sp = .235; seeds = np.array([((i + .5 * (j % 2)) * sp + M.rng.gauss(0, .055), j * sp * .87 + M.rng.gauss(0, .055)) for i in range(-4, 5) for j in range(-5, 6)]); D = np.sort(np.linalg.norm(w[:, None] - seeds[None], axis=2), axis=1); gap = D[:, 1] - D[:, 0]; hot = .45 + .55 * smoothstep(-.3, .4, noise3(np.column_stack((u * 2.2, 0 * u[:, 0] + ph)), 6)); g = (np.exp(-(gap / (.034 if not LITE else .045)) ** 2) * hot + .030 * hot + .010) * glow * 1.05
    q = c - d * L * .70 + x * (u[:, :1] * r) + y * (u[:, 1:] * r) + d * (np.minimum(gap, .12) * r * .30)[:, None]
    i = (np.arange(k - 1)[:, None] * (mm + 1) + np.arange(mm)).ravel(); T = np.concatenate((np.stack((i, i + 1, i + mm + 2), 1), np.stack((i, i + mm + 2, i + mm + 1), 1))); M.raw(q, np.tile(d, (len(q), 1)), np.stack((np.ones(len(g)), np.full(len(g), .3), 0 * g, g), 1), T, still(q), mat=ROCK)
    M.keep_uv = False
    for k in range(7):                                     # slag that ran over the lip and froze
        b = -math.pi / 2 + M.rng.gauss(0, .5); e = x * math.cos(b) + y * math.sin(b); p = c + e * r * .98 + d * .02; s = np.linspace(0, 1, 7); l = M.rng.uniform(.1, .42) * r; M.tubes(np.stack([p + d * r * .10 * math.sin(t * 2.6) + e * t * l - UP * t * t * .0 for t in s]), r * .05, 7, scale=1.3 - s * .85, tone=.35, mat=ROCK, wear=.1)
    if door:                                               # the charging door hangs open on its arm
        h = c + x * r * 1.20; M.knuckle(h, y, r * .13, r * .7); w = unit(d * .97 + x * .24); z = unit(np.cross(w, y)); q = h + w * r * 1.02; m = 10; ol = [(math.cos(TAU * (k + .5) / m) * r * .94, math.sin(TAU * (k + .5) / m) * r * .94) for k in range(m)]; M.extrude(ol, q, w, y, r * .16, r * .02, .4, mat=BURNT, wear=1.)
        for s in (1, -1):
            for k in (-.5, 0, .5): M.beam(q + z * s * r * .10 + y * k * r - w * r * .76, q + z * s * r * .10 + y * k * r + w * r * .76, r * .10, r * .07, r * .01, .45, up=z, mat=STEEL, wear=1.)
            M.beam(q + z * s * r * .13 - y * r * .72 + w * r * .2, q + z * s * r * .13 + y * r * .72 + w * r * .2, r * .10, r * .07, r * .01, .5, up=z, mat=TRIM, wear=1.); M.beam(h + y * s * r * .25, q - w * r * .5 + y * s * r * .3, r * .10, r * .22, r * .01, .5, up=z, mat=STEEL, wear=1.)
    M.scorch.append((c, r * 1.7)); M.socket('furnace', c + d * r * .5, r * size)


@steady
def torch(M, p, d, s, hot=.0):
    """Cutting head: collar, three nozzles in a shroud, gas block, feed lines."""
    d, x, y = frame(d); p = np.asarray(p, float); M.lathe(p, p + d * s * 1.1, [(0, s * .3), (.1, s * .42), (.42, s * .42), None, (.42, s * .34), (.7, s * .34), None, (.7, s * .5), (.78, s * .52), (1, s * .44), None, (1, s * .38), (.8, s * .36)], 20, .5, mat=STEEL, wear=1.)
    for k in range(3): e = x * math.cos(TAU * k / 3 + .5) + y * math.sin(TAU * k / 3 + .5); M.lathe(p + e * s * .19 + d * s * .8, p + e * s * .10 + d * s * 1.55, [(0, s * .13), (.5, s * .12), None, (.5, s * .085), (.92, s * .05), (1, s * .03)], 12, .4, mat=BURNT); M.box(p + e * s * .48 + d * s * .28, (s * .22, s * .2, s * .36), s * .02, .5, fwd=d, up=e, mat=TRIM)
    M.scorch.append((p + d * s * 1.4, s * .7))
    if hot: M.disc(p + d * s * 1.56, d, s * .035, 8, .5, hot, mat=GLASS)


@steady
def boom(M, pts, w, up=UP, bays=7, head='torch', r=None, hoses=2, tone=.5, mat=PAINT):
    """Articulated girder arm: tapered lattice between pinned knuckles, rams across the elbows, hoses slack at the joints."""
    P = [np.asarray(p, float) for p in pts]; m = len(P) - 1; r = r or w * .085
    for i in range(m):
        a, b = P[i], P[i + 1]; d, x, y = frame(b - a, up); k0, k1 = w * (1 - .22 * i), w * (1 - .22 * (i + 1)); e = w * .45; M.truss(a + d * e, b - d * e, k0, k0, bays, r * (1 - .12 * i), up, k1, k1, mat=mat, tone=tone)
        for q, s, k in ((a + d * e, -1, k0), (b - d * e, 1, k1)):     # end plates reach round the pin
            for z in (1, -1): M.extrude([(-k * .5, 0), (k * .5, 0), (k * .22, e * 1.25), (-k * .22, e * 1.25)], q + x * z * k * .46, y, d * s, w * .07, w * .008, .5, mat=mat, wear=1.)
        M.knuckle(a, x, w * (.40 - .05 * i), w * (1.25 - .15 * i))
        if i:
            c, _, y0 = frame(P[i] - P[i - 1], up); s = 1 if np.dot(y0 + y, np.cross(x, c - d) * 0 + (d - c)) < 0 else -1; q = P[i - 1] + (P[i] - P[i - 1]) * .55 - unit(d - c) * w * .72; z = P[i] + (P[i + 1] - P[i]) * .38 - unit(d - c) * w * .62; M.ram(q, z, w * .13)
    for h in range(hoses):
        q = []
        for i in range(m): d, x, y = frame(P[i + 1] - P[i], up); o = x * (h - .5) * w * .5 + y * w * (.66 - .1 * i); q += [P[i] + d * w * .9 + o, (P[i] + P[i + 1]) / 2 + o, P[i + 1] - d * w * .9 + o]; q += [P[i + 1] + (o + unit(y + (frame(P[i + 2] - P[i + 1], up)[2] if i < m - 1 else y)) * w * .5)] if i < m - 1 else []
        M.pipe(smooth_path(q, 60 if not LITE else 24), r * .62, 7, fix=w * 1.6, tone=.3 + .3 * h, mat=CLOTH if h else TRIM)
    d = unit(P[-1] - P[-2]); M.knuckle(P[-1], frame(d, up)[1], w * .3, w * .8)
    if head == 'torch': torch(M, P[-1] + d * w * .25, d, w * .75)
    elif head == 'claw': claw(M, P[-1] + d * w * .2, d, w * 2.1, up)
    return d


@steady
def claw(M, p, d, s, up=UP, n=3, spread=.55):
    d, x, y = frame(d, up); M.lathe(p, p + d * s * .22, [(0, s * .16), (.3, s * .26), (1, s * .26), None, (1, s * .1)], 24, .5, mat=STEEL, wear=1.)
    for k in range(n):
        e = x * math.cos(TAU * k / n + .52) + y * math.sin(TAU * k / n + .52); o = p + d * s * .14; t = np.linspace(0, 1, 16); ou = np.sin(t * math.pi * .92) * spread * s + s * .16; al = t * s * 1.02; wd = s * (.15 - .11 * t ** 1.5); tx, ty = np.gradient(ou), np.gradient(al); l = np.hypot(tx, ty); nx, ny = ty / l, -tx / l
        ol = np.vstack((np.stack((ou + nx * wd * .55, al + ny * wd * .55), 1), np.stack((ou - nx * wd * .55, al - ny * wd * .55), 1)[::-1])); M.extrude(ol, o, e, d, s * .10, s * .012, .5, mat=PAINT, wear=1.)
        for j in range(3, 14, 3): c = o + e * (ou[j] - nx[j] * wd[j] * .6) + d * (al[j] - ny[j] * wd[j] * .6); M.box(c, (s * .12, s * .035, s * .05), s * .008, .6, fwd=unit(e * tx[j] + d * ty[j]), up=e * nx[j] + d * ny[j], mat=STEEL)
        M.knuckle(o + e * s * .17, np.cross(d, e), s * .07, s * .17); M.ram(o + e * s * .10 + d * s * .10, o + e * (ou[6] - s * .05) + d * al[6], s * .028)


@steady
def wheelhouse(M, c, w, d, h, yaw=0., lit=(.10, .30), mat=PAINT):
    """A bolted-on bridge: raked panes all round, a visor, lamps and too many aerials."""
    R0 = rotm(UP, yaw); c = np.asarray(c, float); old = M.xf; M.xf = (R0, c - R0 @ np.zeros(3)); R = M.rng
    base = np.array([(-.5, -.5), (.5, -.5), (.5, .18), (.28, .5), (-.28, .5), (-.5, .18)]) * (w, d); k = len(base); y0, y1, y2 = h * .42, h * .80, h; out = 1.13; ring = lambda s, y: [V(a * s, y, b * s) for a, b in base]
    lo, mi, hi = ring(1, 0), ring(1, y0), ring(out, y1); F = lambda a, b: unit(np.cross(b - a, UP))
    M.extrude([(a, b) for a, b in base], V(0, y0 / 2, 0), RIGHT, FORE, y0, .008, .55, mat=mat, wear=1.); M.extrude([(a * 1.24, b * 1.2 + d * .03) for a, b in base], V(0, y1 + h * .05, 0), RIGHT, FORE, h * .07, .006, .5, mat=mat, wear=1.); M.extrude([(a * .92, b * .86) for a, b in base], V(0, y1 + h * .13, -d * .03), RIGHT, FORE, h * .10, .008, .45, mat=STEEL, wear=1.)
    M.box(V(0, (y0 + y1) / 2, 0), (w * .62, y1 - y0, d * .5), .004, .15, mat=STEEL)
    for i in range(k):
        a, b, p, q = mi[i], mi[(i + 1) % k], hi[(i + 1) % k], hi[i]; L = np.linalg.norm(b - a); n = max(1, round(L / (w * .30))); m = unit(np.cross(b - a, q - a)); m = m if np.dot(m, (a + b) / 2 - V(0, y0, 0)) > 0 else -m
        for j in range(n):
            s, t = j / n, (j + 1) / n; Q = np.array([a + (b - a) * s, a + (b - a) * t, q + (p - q) * t, q + (p - q) * s]) - m * .008; g = R.uniform(*lit) if R.random() < .8 else 0.; M.raw(Q, np.tile(m, (4, 1)), np.array([(1, .4, 0, g * 1.25), (1, .4, 0, g * 1.25), (1, .4, 0, g * .5), (1, .4, 0, g * .5)]), [(0, 1, 2), (0, 2, 3)], mat=GLASS); M.beam(a + (b - a) * s, q + (p - q) * s, w * .035, w * .035, .003, .5, up=m, mat=STEEL, wear=1.)
        M.beam(a, b, w * .04, w * .04, .003, .5, up=m, mat=STEEL, wear=1.); M.beam(q, p, w * .03, w * .03, .003, .5, up=m, mat=STEEL, wear=1.)
    for x in (-.42, -.2, .42): q = V(x * w, y1 + h * .16, d * .5); M.lathe(q, q + V(0, 0, w * .10), [(0, w * .035), (.5, w * .05), (1, w * .055), None, (1, w * .046), (.7, w * .04)], 14, .5, mat=TRIM); M.disc(q + V(0, 0, w * .075), FORE, w * .042, 14, .5, .5 if x < 0 else .0, mat=GLASS)
    for x, z, l in ((-.35, -.3, 1.3), (-.27, -.36, .8), (.32, -.34, 1.), (.1, -.4, .55)): M.beam(V(x * w, y2, z * d), V(x * w * 1.05, y2 + l * h, z * d - .02), w * .022, w * .022, .001, .5, w2=.004, h2=.004, mat=STEEL)
    q = V(.12 * w, y2 + h * .02, -.1 * d); M.lathe(q, q + UP * h * .16, [(0, w * .05), (.6, w * .05), None, (.6, w * .10), (1, w * .10), None, (1, 0)], 14, .5, mat=STEEL); M.box(q + UP * h * .24, (w * .42, h * .07, w * .05), .003, .6, fwd=V(.4, 0, 1), mat=PAINT); M.xf = old


@steady
def scrap(M, c, size, n, mats=(STEEL, BURNT, PAINT, COAT)):
    """Cut plate and frame ends, thrown in anyhow."""
    R = M.rng; size = np.asarray(size, float)
    key = R.random()
    for i in range(n):
        R.seed(f'{key}.{i}')
        if LITE and i % 2: continue
        p = c + np.array([R.uniform(-.5, .5) for _ in range(3)]) * size; f = unit(V(R.gauss(0, 1), R.gauss(0, .6), R.gauss(0, 1))); d, x, y = frame(f, V(R.gauss(0, 1), R.gauss(0, 1), R.gauss(0, 1))); s = R.uniform(.05, .17); k = R.random(); mt = R.choice(mats)
        if k < .6:
            m = R.randint(5, 8); ol = [(math.cos(a) * s * q, math.sin(a) * s * q * .7) for a, q in zip(np.linspace(0, TAU, m, endpoint=False), [R.uniform(.55, 1.2) for _ in range(m)])]; M.extrude(ol, p, x, y, R.uniform(.008, .022), .003, R.uniform(.3, .7), mat=mt, wear=1.)
        elif k < .85: M.sweep(np.stack([p - d * s, p, p + d * s + x * s * .3]), CHAN * s * .28, ups=y, tone=R.uniform(.3, .6), mat=mt, wear=1.)
        else: M.tubes(np.stack([p - d * s, p + x * s * .2, p + d * s]), s * .10, 7, tone=.5, mat=mt)


def tears(k=2.2, seed=0, a=.10): return lambda P: a * fbm(P, k, 5, seed) + .05 * noise3(P * 13, seed + 9)


def weather(M, seed, red=.10):
    """What years of cutting do: paint burnt off to steel, rust runs, soot blown aft from the hot work."""
    M.paint(lambda P, N: fbm(P * (1, 1, .6), 1.7, 3, seed) - .33, BURNT, .42, frm=(COAT,), grp='a', fine=.21)
    M.paint(lambda P, N: fbm(P * (1, 1, .6), 2.0, 3, seed + 20) - .40, STEEL, .5, frm=(COAT, SHELL), grp='bc', fine=.21); M.paint(lambda P, N: fbm(P, 2.6, 3, seed + 40) - .36, BURNT, .30, frm=(PAINT,), fine=.17)
    M.stain(lambda P, N: smoothstep(.0, .55, fbm(P * (1, 1, .28), 1.3, 4, seed + 3)) * .60, 'soot'); M.stain(lambda P, N: fbm(P * (1, 1, .5), 2.6, 4, seed + 5) * .22, 'tone', 'add', frm=(COAT, STEEL))


def hazard(M, axis, pitch, inside, grp='a', dark=.06, frm=(PAINT,)):
    """Black bars across yellow. inside(P) limits where."""
    ax = np.asarray(axis, float); M.paint(lambda P, N: np.minimum(pitch * .25 - np.abs((P @ ax) % pitch - pitch * .5), inside(P)), CLOTH, .25, frm=frm, grp=grp, fine=.21)


# ---------------------------------------------------------------------------
def maul():
    M = Rig(301); M.slim = .075; R = M.rng; O = outward()
    # -- engine block out of a warship: slab armour, three bells, one of them dead --
    M.grp = 'c'; cs = [(-3.0, .56, .50, .46, 0), (-2.6, .70, .60, .56, 0), (-1.8, .74, .62, .58, 0), (-1.22, .66, .56, .54, 0)]; C = hull(WAR, cs, .03); core(M, WAR, cs, -3.0, -1.30, .90, 7)
    M.armour(C, [-3.0, -2.55, -2.05, -1.62, -1.24], list(range(13)), h=(.022, .032), gap=.010, bevel=.011, grid=.10, split=.12, tone=(.42, .60), odd=.05, missing=lambda z, v: .06)
    for z in (-2.8, -2.05, -1.35): rib(M, C, z, .03, 11.97, .05, .075, 60, .03, STEEL)
    for v in (2.5, 9.5):                                   # louvred heat vents let into the flank
        for z in np.arange(-2.5, -2.1, .055): p, n = C(z, v); f = C(z, v + .3)[0] - C(z, v - .3)[0]; M.box(p + n * .05, (.022, .05, .30), .004, .4, fwd=f, up=n + FORE * .8, mat=BURNT)
    M.greeble(C, 130, (-2.9, -1.3), (5.1, 6.9), (.03, .10), (.04, .12), thresh=.4); M.greeble(C, 60, (-2.8, -1.4), (0, 1.9), (.03, .09), (.03, .10), thresh=.62)
    M.grp = 'a'; bulkhead(M, C, -3.02, 12, .97, -1); M.engine(V(-.24, .10, -3.06), .33, .42, 48, 24); M.engine(V(.36, .22, -3.05), .17, .26, 34, 16); q = V(.33, -.20, -3.05)
    M.lathe(q + V(0, 0, .1), q - V(0, 0, .30), [(0, .22), (.4, .20), (1, .25), None, (1, .235), (.3, .15)], 36, .4, mat=BURNT); M.disc(q - V(0, 0, .12), V(0, 0, -1), .19, 30, .4, mat=STEEL)
    for k in range(5): a = .4 + k * .5; M.beam(q + V(math.cos(a) * .2, math.sin(a) * .2, -.13), q - V(math.cos(a) * .2, math.sin(a) * .2, .13), .04, .02, .003, .5, up=FORE, mat=STEEL)      # blanked off with bar stock
    # -- open spine: where the rest of the warship used to be --
    M.truss(V(0, -.02, -1.35), V(-.10, .0, .28), .56, .50, 5, .030, mat=STEEL, tone=.45); M.truss(V(.0, -.44, -1.30), V(-.05, -.40, .30), .22, .2, 7, .014, mat=PAINT)
    for k in range(9):
        x, y = R.uniform(-.2, .2), R.uniform(-.2, .2); a, b = V(x, y, -1.4), V(x * .8 - .1, y * .9, .3); m = (a + b) / 2 + V(R.gauss(0, .07), R.gauss(0, .07), 0); M.pipe(smooth_path([a, a + V(0, 0, .35), m, b - V(0, 0, .3), b], 26), R.choice((.014, .022, .034)), 9, fix=.24, tone=R.uniform(.3, .6), mat=R.choice((STEEL, TRIM, BURNT)))
    # tanks to port: three makers, three colours of band
    M.tank(V(-.66, .16, -1.18), V(-.70, .16, .06), .27, .75, PAINT, 3); M.tank(V(-.52, -.38, -1.08), V(-.52, -.40, -.18), .19, .55, STEEL, 2); M.tank(V(-.90, -.27, -.86), V(-.91, -.27, -.08), .15, .5, COAT, 2)
    for z in (-.92, -.24): M.beam(V(-.26, .1, z), V(-.62, .1, z), .06, .09, .008, .5, mat=STEEL); M.beam(V(-.26, -.2, z), V(-.74, -.28, z), .05, .06, .008, .5, mat=STEEL); M.beam(V(-.3, -.22, z), V(-.66, .02, z), .035, .035, .004, .5, mat=STEEL)
    for a, b in ((V(-.70, .16, .14), V(-.30, .22, .34)), (V(-.52, -.40, -.12), V(-.2, -.3, .3)), (V(-.91, -.27, -.03), V(-.45, -.42, .12))): M.pipe(smooth_path([a, a + V(0, .02, .13), (a + b) / 2 + V(0, .10, .05), b], 22), .020, 8, fix=.2, tone=.5, mat=TRIM)
    # the furnace sits in the gap, mouth outboard and forward, held in a cradle of joists
    fd = unit(V(.80, .28, .42)); fc = V(.86, .34, -.36); furnace(M, fc, fd, .34, .80, size=2.4)
    for z in (-.95, -.55): M.beam(V(.22, -.2, z), V(.60, .02, z + .15), .07, .09, .008, .5, mat=STEEL); M.beam(V(.22, .22, z), V(.44, .30, z + .1), .06, .08, .008, .5, mat=STEEL)
    M.pipe(smooth_path([fc - fd * .82, fc - fd * 1.0 + UP * .12, V(.12, .72, -.95), V(.10, 1.06, -1.02), V(.10, 1.36, -1.04)], 30), .095, 16, fix=.30, tone=.45, mat=BURNT); q = V(.10, 1.36, -1.04); M.lathe(q, q + UP * .10, [(0, .10), (.4, .12), (1, .13), None, (1, .10), (.2, .08)], 20, .4, mat=BURNT); M.scorch.append((q, .22))
    for s in (1, -1): M.beam(V(.10 + s * .1, 1.1, -1.03), V(.10 + s * .34, .52, -1.4), .018, .018, .002, .5, mat=STEEL)
    # -- midships out of a liner: ports in rows, her stern end cut open --
    M.grp = 'b'; M.tag = 1; bs = [(.12, .66, .64, .60, 0), (.7, .70, .68, .62, 0), (1.3, .66, .64, .60, 0), (1.72, .60, .58, .56, 0)]; L = hull(LINER, bs, .05, -.12); m = 14
    M.armour(L, [.10, .52, .92, 1.32, 1.72], [0, 1, 2, 3, 3.95, 5, 6, 7, 8, 9, 10.05, 11, 12, 13, 14], h=(.012, .020), gap=.007, bevel=.006, grid=.09, split=.12, tone=(.50, .66), odd=.05); M.tag = 0
    core(M, LINER, bs, .46, 1.72, .93, 5, -.12); M.grp = 'a'; bulkhead(M, L, .47, m, .93, -1); M.section(L, .20, m, .88, (-.36, -.10, .16, .42), face=-1); M.section(L, .42, m, .84, (), n=60)
    for v0, z0, z1, n in ((2.55, .5, 1.66, 15), (3.45, .42, 1.66, 16), (4.4, .55, 1.66, 13), (10.55, .42, 1.66, 16), (11.45, .5, 1.66, 15)):
        for z in np.linspace(z0, z1, n):
            p, n_ = L(z, v0); g = R.uniform(.05, .20) if R.random() < .16 else 0.; M.lathe(p + n_ * .012, p + n_ * .030, [(0, .026), (.6, .025), (1, .021), None, (1, .017), (.4, .016)], 14, .5, mat=TRIM, wear=.8); M.disc(p + n_ * .020, n_, .0165, 12, .5, g, mat=GLASS)
    M.grp = 'b'; M.text('MERIDIAN LINE', L, .58, 2.98 - .45, .15, 1, .026, .30, PAINT, across=1); M.text('MERIDIAN LINE', L, .62, 11.5, .15, -1, .026, .30, PAINT); M.grp = 'a'
    # -- bow out of an ore barge: square, ribbed, blunt --
    bz = [(1.62, .62, .56, .58, 0), (2.0, .74, .60, .66, -.02), (2.7, .72, .56, .64, -.04), (3.10, .58, .40, .50, -.10), (3.26, .46, .28, .38, -.14)]; B = hull(BOX, bz, .015); core(M, BOX, bz, 1.66, 3.22, .92, 6); bulkhead(M, B, 3.22, 12, .95, 1, .4)
    M.armour(B, [1.64, 2.02, 2.38, 2.72, 3.05, 3.26], list(range(13)), h=(.014, .022), gap=.008, bevel=.009, grid=.09, split=.12, tone=(.40, .62), odd=.12, missing=lambda z, v: .03)
    for z in (1.82, 2.10, 2.38, 2.66, 2.92): rib(M, B, z, .02, 11.98, .040, .080, 60, .028, COAT if z != 2.38 else PAINT, .5)
    for s in (1, -1): M.beam(V(s * .30, -.30, 3.2), V(s * .22, .10, 3.34), .12, .16, .012, .5, mat=STEEL)
    M.box(V(0, -.12, 3.30), (.86, .30, .10), .02, .5, mat=PAINT, wear=1.2); M.box(V(0, -.12, 3.37), (.66, .12, .06), .012, .4, mat=STEEL, wear=1.2)
    M.greeble(B, 90, (1.75, 3.0), (5, 7), (.03, .10), (.04, .10), thresh=.45); M.greeble(B, 46, (1.75, 2.9), (0, 12), (.03, .08), (.05, .10), thresh=.66)
    # deck hoppers, chain locker, hold hatches on the barge's back
    for z in (1.98, 2.32): M.box(V(.28, .62, z), (.42, .07, .26), .012, .55, mat=COAT, wear=1.); M.box(V(.28, .665, z), (.36, .03, .20), .008, .45, mat=PAINT if z > 2.1 else STEEL, wear=1.)
    # -- joints: bead, fishplates, strongbacks --
    for S_, z, mm in ((L, 1.70, 14), (B, 1.66, 12), (L, 1.08, 14)): seam(M, S_, z, mm, .017, .03)
    for v in (.6, 1.9, 3.1, 4.6, 6.2, 7.7, 9.0, 10.4, 11.4): p, n = B(1.70, v); q, _ = B(1.92, v); a = L(1.50, v * 14 / 12)[0]; M.beam(a + n * .045, q + n * .06, .09, .045, .008, R.uniform(.35, .6), up=n, mat=R.choice((STEEL, PAINT, BURNT)), wear=1.); 
    for z, v, a, b, mt in ((.62, 1.3, .16, .5, STEEL), (1.05, 12.3, .20, .55, COAT), (1.3, 5.3, .14, .45, STEEL), (.75, 8.6, .16, .5, PAINT)): patchplate(M, L, z, v, a, b, mt, R.uniform(.4, .65))
    patchplate(M, C, -1.6, 2.5, .15, .3, COAT, .55, .055); patchplate(M, C, -2.3, 10.5, .18, .3, PAINT, .5, .055); patchplate(M, B, 2.5, 3.5, .16, .32, STEEL, .5, .045); patchplate(M, B, 2.2, 9.5, .17, .32, STEEL, .55, .045)
    # -- cutting boom, starboard bow; stowed claw to port --
    t = V(.72, .30, 2.02); M.lathe(t - UP * .20, t + UP * .16, [(0, .30), (.25, .30), None, (.25, .25), (.7, .24), None, (.7, .28), (1, .27), None, (1, .1)], 32, .5, mat=STEEL, wear=1.); M.box(t + V(-.02, .22, 0), (.30, .16, .34), .015, .55, mat=PAINT, wear=1.)
    boom(M, [t + UP * .30, V(1.16, 1.02, 2.72), V(1.02, .66, 3.92), V(.82, .22, 4.42)], .20, bays=7, tone=.7); M.beam(V(.5, .2, 1.9), t + V(0, -.1, 0), .16, .16, .012, .5, mat=STEEL)
    t = V(-.74, -.22, 2.30); M.knuckle(t, RIGHT, .16, .22); boom(M, [t, V(-.98, -.42, 3.0), V(-.80, -.30, 3.55)], .14, bays=5, head='claw', tone=.7)
    # -- bridge, on a stalk well clear of the smoke --
    M.beam(V(-.30, .50, 1.92), V(-.40, .98, 2.02), .18, .22, .015, .5, mat=STEEL, w2=.15, h2=.18); M.beam(V(-.52, .46, 2.3), V(-.42, .96, 2.12), .06, .06, .006, .5, mat=PAINT); M.ladder(V(-.30, .54, 2.10), V(-.36, .98, 2.14), FORE, .05); wheelhouse(M, V(-.40, .97, 2.04), .44, .42, .30, -6)
    # gantry of floodlights and a walkway along the spine, for the people who do the work
    pts = np.stack([V(.02, .33, z) for z in np.linspace(-1.2, .06, 8)]); M.box(V(.02, .315, -.57), (.17, .012, 1.28), .002, .45, mat=STEEL)
    for s in (1, -1): M.rail(pts + V(s * .08, 0, 0), UP)
    for z in (1.76, 2.66): p, n = B(z, .02); M.beam(p, p + UP * .30, .03, .03, .003, .5, mat=STEEL); M.box(p + UP * .32, (.24, .05, .05), .005, .5, mat=PAINT); [M.disc(p + UP * .32 + V(x, 0, .028), FORE, .018, 12, .5, .8, mat=GLASS) for x in (-.08, 0, .08)]
    M.rail(np.stack([B(z, .95)[0] + UP * .03 for z in np.linspace(1.75, 2.85, 9)]), UP); M.rail(np.stack([C(z, 11.1)[0] + UP * .05 for z in np.linspace(-2.7, -1.35, 9)]), UP)
    M.hatch(B(2.18, 10.9)[0] + UP * .03, UP, .075); p, n = L(.92, 3.0); M.hatch(p + n * .02, n, .06); M.ladder(*(B(z, 2.6)[0] + B(z, 2.6)[1] * .03 for z in (2.45, 2.60)), B(2.5, 2.6)[1])
    for q, r in ((V(1.09, .86, 2.6), .02), (V(-.42, 1.44, 1.94), .024), (V(-.86, .02, -2.8), .03)): M.socket('nav', q, r)
    # -- passes: the liner's stern torn, paint, smoke --
    n1 = tears(2.4, 4, .20); M.carve(lambda P, N: P[:, 2] - .26 - n1(P), .016, outward(-.12), tags=[1], fine=.045)
    M.carve(lambda P, N: np.linalg.norm((P - V(-.76, .10, .98)) * (1, 1, .8), axis=1) - .20 - .4 * n1(P), .016, outward(-.12), tags=[1], fine=.025); M.scorch.append((V(-.8, .10, .98), .26))
    M.paint(lambda P, N: .085 - np.abs(P[:, 1] - .02 + .16 * np.where(P[:, 2] > 1., 1, 1) * 0), PAINT, .22, frm=(COAT,), grp='b', fine=.15)       # the liner's old blue band
    M.paint(lambda P, N: np.minimum(.17 - np.abs(P[:, 2] - 2.20), .9) , PAINT, .72, frm=(COAT,), grp='a', fine=.10); hazard(M, unit(V(1, 1, 1)), .16, lambda P: np.minimum(P[:, 2] - 2.02, 2.38 - P[:, 2])); hazard(M, FORE, .30, lambda P: np.minimum(P[:, 2] - 3.0, .5 + 0 * P[:, 0]))
    weather(M, 5); M.save('CinderMaul', rays=36, reach=1.1)


def crow():
    M = Rig(302); M.slim = .075; R = M.rng
    # -- the engine: a frigate's, longer than the ship it pushes --
    cx = .30; M.grp = 'c'; M.tag = 2; es = [(-2.3, .44, .44, .44, 0), (-1.9, .56, .56, .56, 0), (-.9, .60, .60, .60, 0), (-.1, .54, .54, .54, 0), (.22, .40, .40, .40, 0)]; E = hull(prof_ellipse(12, 2.2), es, .04, cx)
    M.armour(E, [-2.3, -1.85, -1.4, -.95, -.5, -.08, .2], list(range(13)), h=(.018, .028), gap=.009, bevel=.010, grid=.09, split=.12, tone=(.42, .60), odd=.04); M.tag = 0
    M.grp = 'a'; M.lathe(V(cx, 0, -2.3), V(cx, 0, .2), [(0, .36), (.2, .42), (.3, .42), None, (.3, .34), (.45, .30), (.6, .34), None, (.6, .46), (.75, .46), None, (.75, .32), (1, .30)], 40, .4, mat=BURNT, wear=.6)
    for z in np.arange(-2.2, .15, .115): h = .0 if R.random() < .5 else .02; M.lathe(V(cx, 0, z), V(cx, 0, z + .035), [(0, .40), None, (0, .485 + h), (1, .485 + h), None, (1, .40)], 44, R.uniform(.3, .6), mat=STEEL if R.random() < .7 else TRIM, wear=.9)
    for k in range(20): a = TAU * k / 20; r0 = .47; e = V(math.cos(a), math.sin(a), 0); z = np.linspace(-2.15, .05, 18); M.pipe(np.stack([V(cx, 0, 0) + e * (r0 + .025 * math.sin(q * 5 + k)) + V(0, 0, q) for q in z]), R.choice((.012, .018, .026)), 8, fix=.36, tone=R.uniform(.35, .65), mat=R.choice((STEEL, BURNT, TRIM)))
    M.engine(V(cx, 0, -2.34), .44, .62, 60, 30); M.lathe(V(cx, 0, .20), V(cx, 0, .46), [(0, .42), (.3, .40), None, (.3, .30), (1, .12), None, (1, 0)], 36, .5, mat=STEEL)
    for v in (.4, 3.6, 6.4, 9.2): 
        for z in (-1.9, -.5): p, n = E(z, v); M.box(p + n * .06, (.10, .06, .22), .010, .5, up=n, mat=PAINT, wear=1.)
    # -- crew hull: a tug's, slung to port --
    M.grp = 'b'; bx = -.52; hs = [(-1.25, .20, .22, .24, 0), (-.95, .30, .33, .33, 0), (0, .33, .36, .34, 0), (.8, .31, .33, .31, 0), (1.25, .22, .20, .24, -.03), (1.5, .12, .10, .13, -.06)]; H = hull(prof_ellipse(12, 2.7), hs, .05, bx); core(M, prof_ellipse(12, 2.7), hs, -1.25, 1.5, .92, 16, bx)
    M.armour(H, [-1.25, -.85, -.42, .02, .45, .85, 1.18, 1.48], list(range(13)), h=(.010, .017), gap=.006, bevel=.007, grid=.09, split=.12, tone=(.48, .66), odd=.10); M.grp = 'a'; bulkhead(M, H, -1.24, 12, .95, -1); bulkhead(M, H, 1.49, 12, .95, 1)
    for z in (-.85, .02, .85): rib(M, H, z, .02, 11.98, .035, .045, 50, .018, STEEL)
    wheelhouse(M, V(bx - .02, .30, .72), .40, .46, .28, 4); M.windows(H, -.8, .5, 9.5, 16, (.016, .026), .5, .022, (.05, .2)); M.greeble(H, 70, (-1.1, .9), (4.8, 7.2), (.02, .07), (.03, .08), thresh=.45)
    for z in (-1.0, -.35, .15): M.beam(V(bx + .25, .06, z), V(cx - .42, .06, z), .11, .14, .012, .5, mat=STEEL, wear=1.); M.beam(V(bx + .22, -.20, z), V(cx - .36, -.24, z + .12), .07, .08, .008, .5, mat=PAINT, wear=1.); M.weld([V(cx - .44, .14 * math.sin(a) + .06, z + .08 * math.cos(a)) for a in np.linspace(0, TAU, 14)], .014)
    # -- yoke and arms --
    M.truss(V(-1.02, -.12, .62), V(1.06, -.12, .62), .28, .28, 8, .022, mat=PAINT, tone=.7); M.box(V(cx, -.05, .50), (.36, .34, .30), .02, .45, mat=STEEL, wear=1.)
    for x, r in ((-1.02, .15), (1.06, .20)): M.lathe(V(x, -.36, .62), V(x, .14, .62), [(0, r * .7), (.1, r), (.9, r), None, (.9, r * 1.15), (1, r * 1.15), None, (1, r * .4)], 28, .5, mat=STEEL, wear=1.)
    boom(M, [V(1.06, .20, .62), V(1.52, .48, 1.35), V(1.20, .10, 2.34), V(.92, -.08, 2.66)], .22, bays=6, head='claw', tone=.72); boom(M, [V(-1.02, .18, .62), V(-1.26, .30, 1.18), V(-1.02, .04, 1.86)], .15, bays=5, head='torch', tone=.72)
    # -- burnt ram shield: other ships' plates, overlapped like scales, on the side that meets the wreck --
    for i in range(5):
        for j in range(4):
            q = V(cx - .34 + j * .235 + (i % 2) * .10, -.52 + i * .20, .78 - .07 * abs(i - 2) - .05 * abs(j - 1.5)); w, h = R.uniform(.24, .32), R.uniform(.22, .30); n = unit(V((j - 1.5) * .25, (i - 2) * .22 + .35, 1)); d, x, y = frame(n); z = R.uniform(-.09, .09); x, y = x * math.cos(z) + y * math.sin(z), y * math.cos(z) - x * math.sin(z)
            ol = np.array([(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)]) + np.array([(R.uniform(-.02, .02), R.uniform(-.02, .02)) for _ in range(4)]); c = .03; ol = [p for k in range(4) for p in (ol[k] + (ol[k - 1] - ol[k]) * c / w, ol[k] + (ol[(k + 1) % 4] - ol[k]) * c / w)]; M.grp = R.choice('aabc'); M.extrude(ol, q, x, y, .024, .005, R.uniform(.35, .65), mat=R.choice((COAT, COAT, BURNT, STEEL)), wear=1.2); M.grp = 'a'; M.scorch.append((q + V(0, 0, .1), .10))
            for a, b in ((-.4, -.4), (.4, -.4), (.4, .4), (-.4, .4)): M.bolts(q + x * w * a + y * h * b - d * .013 * np.sign(np.dot(np.cross(x, y), -FORE)), d, .010)
    for x in (-.2, .1, .4): M.beam(V(cx + x - .1, -.1, .5), V(cx + x - .1, -.05, .74), .06, .10, .006, .4, mat=STEEL)
    # small furnace under the belly, for heat and spite
    fd = unit(V(.12, -.42, .9)); furnace(M, V(-.12, -.62, .18), fd, .22, .55, door=False, size=2.6); M.beam(V(-.12, -.2, -.1), V(-.14, -.5, -.06), .14, .18, .01, .5, mat=STEEL)
    M.pipe(smooth_path([V(-.2, -.42, -.38), V(-.12, -.40, -.62), V(-.10, .1, -.80), V(-.09, .58, -.86), V(-.09, .80, -.98)], 26), .055, 12, fix=.2, tone=.45, mat=BURNT); M.scorch.append((V(-.09, .8, -.98), .16))
    # odd wing: one radiator, off something elegant
    M.grp = 'b'; W = [(-1.7, 0), (-.5, 0), (-.78, .92), (-1.55, 1.02)]; o = V(cx + .12, .50, 0); d = unit(V(.35, 1, 0)); M.extrude(W, o, FORE, d, .035, .006, .55, [[(-1.6 + i * .27, .12), (-1.40 + i * .27, .12), (-1.40 + i * .24, .80), (-1.56 + i * .24, .80)] for i in range(4)], mat=COAT, wear=1.); M.grp = 'a'
    for i in range(4):
        for j in range(5): M.tubes(np.stack([o + FORE * (-1.58 + i * .27 + j * .040) + d * .10, o + FORE * (-1.54 + i * .24 + j * .038) + d * .82]), .010, 7, tone=.55, mat=BURNT, cap=False)
    M.beam(o + FORE * -1.6 + d * 1.02, o + FORE * -.78 + d * .92, .045, .03, .005, .55, mat=STEEL); M.weld([o + FORE * z + d * .012 + V(.02, 0, 0) for z in np.linspace(-1.68, -.52, 12)], .016)
    M.tank(V(cx + .74, -.20, -1.55), V(cx + .74, -.20, -.45), .20, .75, PAINT, 3); M.tank(V(cx + .52, -.56, -1.3), V(cx + .52, -.56, -.62), .14, .5, STEEL, 2)
    for z in (-1.25, -.72): M.beam(V(cx + .45, -.1, z), V(cx + .62, -.16, z), .06, .08, .006, .5, mat=STEEL); M.beam(V(cx + .3, -.40, z), V(cx + .48, -.46, z), .05, .07, .006, .5, mat=STEEL)
    M.pipe(smooth_path([V(cx + .74, -.2, -.38), V(cx + .72, -.1, -.26), V(cx + .55, .1, -.1), V(cx + .38, .18, .02)], 20), .018, 8, fix=.16, tone=.55, mat=TRIM)
    for z, v, a, b, mt in ((-.6, 10.4, .15, .5, STEEL), (.3, 1.4, .16, .5, COAT), (.55, 8.5, .14, .5, PAINT)): patchplate(M, H, z, v, a, b, mt, .5)
    patchplate(M, E, -1.2, 1.5, .18, .35, COAT, .5, .05); patchplate(M, E, -.4, 10.5, .14, .35, STEEL, .5, .05)
    M.rail(np.stack([H(z, 11.6)[0] + UP * .015 for z in np.linspace(-1.0, .3, 9)]), UP); M.hatch(H(-.15, .1)[0] + UP * .02, UP, .07); M.ladder(*(H(-.55, v)[0] + H(-.55, v)[1] * .02 for v in (9.2, 10.6)), H(-.55, 9.9)[1])
    M.grp = 'b'; M.text('TUG 6', H, -.32, 9.45, .20, -1, .028, .28, PAINT); M.grp = 'a'
    for q, r in ((V(1.52, .64, 1.35), .022), (V(bx + .15, 1.0, .55), .022), (V(cx + .36, 1.55, -1.5), .024)): M.socket('nav', q, r)
    n1 = tears(2.6, 14, .22); f = lambda P: np.arctan2(P[:, 1], P[:, 0] - cx)      # cowling gone from the outboard flank
    M.carve(lambda P, N: np.maximum(np.abs((f(P) + .30 + math.pi) % TAU - math.pi) * .55 - .42, np.abs(P[:, 2] + .95) - .82) - n1(P), .020, outward(cx), tags=[2], fine=.045)
    M.paint(lambda P, N: .06 - np.abs(np.abs(P[:, 2] - .02) - .30) , PAINT, .30, frm=(COAT,), grp='b', fine=.15); hazard(M, unit(V(1, .5, 1)), .15, lambda P: .20 - np.abs(P[:, 2] - .62)); weather(M, 15); M.save('CinderCrow', rays=36, reach=1.)


def crucible():
    M = Rig(303); M.slim = .075; R = M.rng
    # -- the drum --
    M.grp = 'a'; r = .72; z0, z1 = -1.55, .95; c = V(0, .10, 0); M.lathe(c + V(0, 0, z0), c + V(0, 0, z1), [(0, .30), (.04, .44), (.12, r * .97), (.16, r), (.95, r), (1, r * 1.05)], 60, .5, mat=BURNT, wear=.5); M.disc(c + V(0, 0, z0), V(0, 0, -1), .30, 30, .4, mat=STEEL)
    for z in (-1.1, .42): M.lathe(c + V(0, 0, z - .07), c + V(0, 0, z + .07), [(0, r), None, (0, r * 1.13), (.1, r * 1.16), (.9, r * 1.16), (1, r * 1.13), None, (1, r)], 64, .55, mat=STEEL, wear=1.1)
    M.lathe(c + V(0, 0, -.42), c + V(0, 0, -.30), [(0, r), None, (0, r * 1.10), (1, r * 1.10), None, (1, r)], 64, .5, mat=TRIM)      # girth gear
    for k in range(72 if not LITE else 30): a = TAU * k / (72 if not LITE else 30); e = V(math.cos(a), math.sin(a), 0); M.box(c + e * r * 1.125 + V(0, 0, -.36), (.032, .05, .11), .004, .55, fwd=FORE, up=e, taper=.6, mat=TRIM)
    for z in (-.85, -.62, .02, .20, .70):
        M.lathe(c + V(0, 0, z - .02), c + V(0, 0, z + .02), [(0, r), None, (0, r * 1.045), (1, r * 1.045), None, (1, r)], 60, .4, mat=STEEL, wear=.9)
        for k in range(30): a = TAU * k / 30; e = V(math.cos(a), math.sin(a), 0); M.bolts(c + e * r * 1.045 + V(0, 0, z), e, .013)
    keep = M.grp; furnace(M, c + V(0, 0, z1 + .02), FORE, r * .97, 1.7, door=False, bricks=40, size=2.0)
    for z in (-1.1, .42):                                  # riding rollers in their pillow blocks
        for s in (1, -1):
            q = c + V(s * .52, -.76, z); M.lathe(q - V(0, 0, .10), q + V(0, 0, .10), [(0, 0), None, (0, .13), (1, .13), None, (1, 0)], 24, .6, mat=STEEL, wear=1.2); M.box(q + V(0, -.09, .16), (.20, .24, .07), .012, .5, mat=PAINT); M.box(q + V(0, -.09, -.16), (.20, .24, .07), .012, .5, mat=PAINT)
    M.box(c + V(.66, -.62, -.36), (.26, .26, .36), .02, .5, mat=PAINT, wear=1.); M.lathe(c + V(.80, -.62, -.36), c + V(1.02, -.62, -.36), [(0, .12), (1, .12), None, (1, .05)], 20, .5, mat=STEEL)
    # hinged lid thrown back over the top of the mouth
    q = c + V(0, .88, .98); z = unit(V(0, -.36, 1)); d, x, y = frame(z); M.lathe(q + y * .56 - z * .05, q + y * .56 + z * .07, [(0, 0), (0, .60), None, (0, .60), (.4, .66), (1, .66), None, (1, .58), (.6, .54), (.6, 0)], 48, .42, mat=BURNT, wear=.9); M.knuckle(q, RIGHT, .10, .5)
    for s in (1, -1): M.beam(q + x * s * .18, q + y * 1.0 + x * s * .18 - z * .07, .06, .09, .008, .5, up=z, mat=STEEL, wear=1.); M.ram(c + V(s * .30, .70, .20), q + y * .55 + x * s * .28 - z * .08, .040)
    # -- port hull: a long barge. starboard: the front of something shorter --
    px = -1.28; ps = [(-3.0, .40, .40, .44, 0), (-2.5, .46, .46, .50, 0), (.8, .46, .46, .50, 0), (2.2, .42, .40, .46, 0), (2.72, .28, .22, .30, -.04)]; P_ = hull(BOX, ps, .012, px); core(M, BOX, ps, -3.0, 2.70, .92, 10, px); bulkhead(M, P_, -3.01, 12, .96, -1); bulkhead(M, P_, 2.70, 12, .96, 1)
    M.armour(P_, [-3.0, -2.55, -2.1, -1.65, -1.2, -.75, -.3, .15, .6, 1.05, 1.5, 1.95, 2.35, 2.72], [0, 1, 2, 3, 4, 5, 7, 8, 9, 10, 11, 12], h=(.014, .022), gap=.008, bevel=.008, grid=.13, split=.14, tone=(.40, .62), odd=.10, missing=lambda z, v: .02)
    for z in np.arange(-2.7, 2.4, .45): rib(M, P_, z, .02, 11.98, .034, .060, 44, .02, COAT)
    M.grp = 'b'; sx = 1.24; ss_ = [(-2.5, .32, .36, .34, .10), (-2.1, .44, .48, .42, .10), (-.6, .48, .52, .44, .10), (.55, .46, .50, .43, .10), (1.35, .30, .32, .28, .04), (1.62, .16, .16, .15, .01)]; B = hull(LINER, ss_, .05, sx); M.tag = 1
    M.armour(B, [-2.5, -2.06, -1.62, -1.18, -.74, -.30, .14, .58, 1.0, 1.36, 1.60], [0, 1, 2, 3, 4, 5, 6, 8, 9, 10, 11, 12, 13, 14], h=(.012, .020), gap=.008, bevel=.006, grid=.13, split=.16, tone=(.48, .66), odd=.06); M.tag = 0; core(M, LINER, ss_, -2.45, 1.2, .92, 16, sx); bulkhead(M, B, -2.46, 14, .95, -1); M.section(B, 1.16, 14, .86, (.06, .22), face=1); 
    for v0 in (2.6, 3.5, 4.4):
        for z in np.linspace(-1.9, .9, 26): p, n_ = B(z, v0); g = R.uniform(.05, .2) if R.random() < .2 else 0.; M.lathe(p + n_ * .012, p + n_ * .028, [(0, .022), (.6, .021), (1, .018), None, (1, .014), (.4, .013)], 12, .5, mat=TRIM, wear=.8); M.disc(p + n_ * .018, n_, .0135, 10, .5, g, mat=GLASS)
    M.grp = 'a'; M.engine(V(px, .0, -3.06), .33, .44, 48, 24); M.engine(V(sx - .17, .12, -2.52), .18, .30, 34, 16); M.engine(V(sx + .18, .08, -2.52), .15, .26, 30, 14)
    # -- everything that holds the three together --
    for z, y, w in ((-1.95, -.12, .36), (-.75, -.82, .30), (.78, -.80, .30), (-1.0, 1.12, .22)): M.truss(V(px + .30, y, z), V(sx - .30, y, z), w, w, 7, w * .075, mat=STEEL if y < .5 else PAINT, tone=.55)
    for z in (-1.0,):
        for s, x in ((1, sx), (-1, px)): M.truss(V(x - s * .1, .44, z), V(x - s * .28, 1.14, z), .20, .20, 3, .015, up=FORE, mat=PAINT, tone=.7)
    for z in (-.75, .78):
        for s, x in ((1, sx), (-1, px)): M.beam(V(x - s * .28, -.80, z), V(x - s * .05, -.38, z), .10, .12, .01, .5, up=FORE, mat=STEEL, wear=1.); M.box(V(x - s * .06, -.40, z), (.30, .07, .34), .012, .5, mat=PAINT, wear=1.)
    # -- stacks: three, none the same --
    for x, z, y, rr, l in ((-.20, -1.42, .75, .13, 1.15), (.12, -1.62, .60, .10, .92), (.34, -1.36, .72, .075, .62)):
        q = V(x, y - .25, z); t = V(x * 1.2, y + l, z - .16); M.pipe(np.stack([q, q + (t - q) * .5, t]), rr, 18, tone=.45, mat=BURNT); d = unit(t - q); M.lathe(t - d * .02, t + d * .16, [(0, rr * 1.05), (.3, rr * 1.25), (1, rr * 1.35), None, (1, rr * 1.12), (.0, rr * .8)], 24, .4, mat=BURNT); M.scorch.append((t, rr * 3.2))
        for k in np.linspace(.25, .9, 4): e = q + (t - q) * k; M.lathe(e - d * .02, e + d * .02, [(0, rr), None, (0, rr * 1.14), (1, rr * 1.14), None, (1, rr)], 20, .5, mat=STEEL, wear=.9)
        for s in (1, -1): M.beam(q + (t - q) * .75, V(x + s * .34, .72, z + .1), .014, .014, .002, .5, mat=STEEL)
    M.pipe(smooth_path([c + V(0, 0, z0 - .02), c + V(0, .1, z0 - .22), V(-.05, .55, -1.80), V(0, .55, -1.45)], 24), .16, 18, fix=.2, tone=.42, mat=BURNT)
    # -- charging gantry: rails on the two hulls, a trolley, a grab full of somebody --
    gy = 1.62
    for s, x, y0 in ((-1, px, .46), (1, sx, .60)): M.truss(V(x, y0, 1.12 if s < 0 else .66), V(x, gy, 1.36), .18, .18, 5, .015, up=FORE, mat=PAINT, tone=.72); M.beam(V(x, y0 + .02, .4 if s < 0 else -.4), V(x, y0 + .02, 2.2 if s < 0 else 1.0), .10, .05, .006, .5, mat=STEEL)
    M.truss(V(px - .1, gy + .08, 1.36), V(sx + .1, gy + .08, 1.36), .20, .24, 11, .017, mat=PAINT, tone=.72); M.box(V(-.32, gy - .10, 1.36), (.36, .14, .30), .015, .5, mat=STEEL, wear=1.)
    for x in (-.42, -.22): M.pipe(np.stack([V(x, gy - .1, 1.36), V(x + .03, .98, 1.50)]), .008, 6, tone=.5, mat=STEEL)
    claw(M, V(-.30, 1.02, 1.50), V(0, -1, .08), .46, up=FORE, n=4, spread=.62); scrap(M, V(-.30, .68, 1.53), (.26, .26, .26), 16)
    # cage of scrap along the port hull, bridge above it
    for z in np.linspace(-2.3, -.2, 8): [M.beam(V(px + s * .36, .44, z), V(px + s * .36, .86, z), .03, .03, .003, .5, mat=STEEL) for s in (1, -1)]
    for y in (.58, .72, .86): [M.beam(V(px + s * .36, y, -2.3), V(px + s * .36, y, -.2), .018, .018, .002, .5, mat=STEEL) for s in (1, -1)]
    scrap(M, V(px, .60, -1.25), (.56, .26, 1.9), 50); M.beam(V(px, .40, .10), V(px, .84, .12), .26, .28, .015, .5, up=FORE, mat=STEEL); wheelhouse(M, V(px - .02, .82, .14), .46, .44, .30, -10)
    M.tank(V(px - .60, -.02, -2.4), V(px - .60, -.02, -1.1), .20, .75, PAINT, 3); M.tank(V(px - .62, -.02, -.9), V(px - .62, -.02, .2), .20, .5, STEEL, 3); M.tank(V(sx + .62, .02, -1.6), V(sx + .62, .02, -.5), .23, .45, COAT, 3)
    for z in (-2.1, -1.4, -.65, -.1): M.beam(V(px - .36, -.02, z), V(px - .5, -.02, z), .07, .10, .008, .5, mat=STEEL)
    for z in (-1.35, -.75): M.beam(V(sx + .36, .05, z), V(sx + .5, .03, z), .07, .10, .008, .5, mat=STEEL)
    boom(M, [V(px - .30, .46, 1.72), V(px - .52, .92, 2.42), V(px - .10, .52, 3.24), V(px + .20, .24, 3.52)], .17, bays=6, tone=.72); M.lathe(V(px - .30, .38, 1.72), V(px - .30, .48, 1.72), [(0, .2), (1, .19), None, (1, .05)], 26, .5, mat=STEEL, wear=1.)
    M.greeble(P_, 120, (-2.9, 2.2), (5, 7), (.03, .10), (.04, .10), thresh=.5); M.greeble(B, 70, (-2.2, .9), (6, 8.5), (.02, .08), (.03, .09), thresh=.5); M.greeble(P_, 40, (.4, 2.2), (0, 12), (.03, .08), (.04, .08), thresh=.7)
    for z, v, a, b, mt in ((-1.0, 3.4, .18, .4, STEEL), (.4, 2.6, .15, .5, COAT), (-1.7, 5.2, .15, .5, PAINT)): patchplate(M, B, z, v, a, b, mt, .5)
    for z, v, a, b, mt in ((-.4, 9.5, .18, .3, STEEL), (1.2, 9.4, .20, .32, PAINT), (1.7, 2.6, .16, .3, STEEL)): patchplate(M, P_, z, v, a, b, mt, .5, .04)
    M.rail(np.stack([P_(z, 11.2)[0] + UP * .03 for z in np.linspace(.45, 2.2, 11)]), UP); M.rail(np.stack([B(z, .6)[0] + UP * .02 for z in np.linspace(-1.9, .2, 13)]), UP); M.hatch(P_(1.35, .5)[0] + UP * .03, UP, .08)
    M.grp = 'a'; M.text('ORE 9', P_, 1.52, 9.5, .26, -1, .036, .9, PAINT); M.grp = 'b'; M.text('EUROPA TENDER', B, -.55, 3.95, .11, 1, .022, .3, PAINT); M.grp = 'a'
    for q, r_ in ((V(px, 1.78, 1.36), .024), (V(sx + .1, 1.86, 1.36), .024), (V(sx + .47, .1, -2.3), .026), (V(px - .52, 1.06, 2.42), .02)): M.socket('nav', q, r_)
    n1 = tears(2.4, 24, .20); M.carve(lambda P, N: 1.16 - P[:, 2] + n1(P), .016, outward(sx, .1), tags=[1], fine=.045)
    M.paint(lambda P, N: .07 - np.abs(P[:, 1] - .30), PAINT, .22, frm=(COAT,), grp='b', fine=.15); M.paint(lambda P, N: np.where(P[:, 0] < -.7, .16 - np.abs(P[:, 2] - 1.95), -1), PAINT, .72, frm=(COAT,), grp='a', fine=.10)
    hazard(M, unit(V(0, 1, 1)), .16, lambda P: np.where(P[:, 0] < -.7, .16 - np.abs(P[:, 2] - 1.95), -1)); hazard(M, RIGHT, .34, lambda P: np.minimum(P[:, 1] - gy + .1, .5 + 0 * P[:, 0])); weather(M, 25); M.save('CinderCrucible', rays=36, reach=1.2)


def cinder(): maul(); crow(); crucible()
