"""Two more places in the Harbour, by the builders of the Long Quay. Same stone, same bronze, same nines and fours.
  Gantry   the Fuel Gantry: three ribbed tanks in a cradle, feed arms out over the void, one tank split
  Slips    the Dry Slips: three of the Lamplighters' own ships on the blocks, none of them finished
Their ships are a Lantern's spindle inside a derelict's ring, so this is where both shapes come from.
x runs along the dock, y is up, +z faces the harbour. Both fit the gap between two arcs of the Quay.
Groups: a = stone and bronze, w = carved record walls."""
from kit2 import *
from quay import posts, balustrade, arch, lamp, gallery, pylon
from lantern import MOTIF
NINE = MOTIF['spokes']; EDGE = np.array([(-.5, -.6), (.5, -.6), (.5, .3), (0, .5), (-.5, .3)]); ARM = np.array([(-.5, -.35), (.5, -.35), (.36, .35), (0, .5), (-.36, .35)]); I3 = np.eye(3)
fine = lambda full, lite: full if not LITE else lite


def rail_on(M, S, a, t, w=.022, h=.06, lift=.010):
    """Bronze edge laid on a shell, along a and t."""
    p, n = S(*np.broadcast_arrays(np.asarray(a, float), np.asarray(t, float))); M.sweep(p + n * lift, EDGE * (w, h), ups=n, tone=.62, mat=TRIM, wear=.6, cap=False)


# ---------------------------------------------------------------------------
@steady
def tank(M, c, r, tag, inside=False):
    """Nine poured gores in three courses, a bronze rib on every joint, a walk round the waist."""
    c = np.asarray(c, float); R = M.rng
    ball = lambda k: Surf(lambda a, t: np.stack((np.cos(a) * np.cos(t), np.sin(t) * .96, np.sin(a) * np.cos(t)), -1) * r * k + c, lambda a, t: np.broadcast_to(c, np.shape(a) + (3,)) + 0., .004, False); S = ball(1.); M.tag = tag; w = TAU / NINE
    for k in range(NINE):
        a0 = w * k + .030; a1 = w * (k + 1) - .030
        for t0, t1 in ((-1.36, -.70), (-.66, -.13), (.13, .66), (.70, 1.36)): na, nb = fine((6, 4), (4, 3)); M.plate(S, np.linspace(a0, a1, na + 1), np.linspace(t0, t1, nb + 1), .045, .014, .012, R.uniform(.46, .60), mat=SHELL, sink=.05, wear=.8)
        t = np.linspace(-1.40, 1.40, fine(26, 16)); p, n = S(np.full(len(t), w * k), t); d = unit(np.gradient(p, axis=0)); M.sweep(p + n * .035, np.array([(-.5, -.5), (.5, -.5), (.30, .5), (-.30, .5)]) * (.085, .13), ups=n, tone=.56, mat=TRIM, wear=.8, scale=np.interp(np.abs(t), [0, .9, 1.4], [1., .85, .45]))
        for u in (-.68, .68): rail_on(M, S, np.linspace(a0, a1, fine(12, 7)), u, .02, .05)
    # the waist: a channel of dead lamps, and a walk outside it with people-sized rails
    M.plate(S, np.linspace(0, TAU, fine(73, 37)), np.array((-.12, 0, .12)), -.02, .002, 0, .4, mat=GLASS, sink=.02)
    for u in (-.115, .115): rail_on(M, S, np.linspace(0, TAU, fine(55, 37)), u, .035, .09)
    for q in range(NINE * 4):
        g, j = divmod(q, 4); a = TAU * (g + .26 + j * .16) / NINE; p, n = S(a, 0.); lamp(M, p, n, .034)
    M.lathe(c + UP * -.30 * r, c + UP * -.27 * r, [(0, r * .955), None, (0, r * 1.115), (1, r * 1.115), None, (1, r * .955)], fine(72, 45), .54, mat=SHELL, wear=.7); an = np.linspace(0, TAU, 25); q = [c + V(math.cos(a) * r * 1.10, -.27 * r, math.sin(a) * r * 1.10) for a in an]
    for i, (a, b) in enumerate(zip(q, q[1:])): balustrade(M, a, b, h=.045, pitch=.055)
    # poles: collar, cap, vent
    for s in (1, -1):
        o = c + UP * s * r * .955; M.lathe(o - UP * s * .06, o + UP * s * .20, [(0, r * .27), (.25, r * .27), None, (.25, r * .22), (.55, r * .20), None, (.55, r * .235), (.75, r * .225), None, (.75, r * .13), (1, r * .10), None, (1, 0)], 36, .56, mat=TRIM if s > 0 else SHELL, wear=.7)
        for k in range(NINE): a = w * k; e = V(math.cos(a), 0, math.sin(a)); M.box(o + e * r * .235 + UP * s * .02, (.05, .09, .05), .006, .55, fwd=e, mat=TRIM)
    # a stair up the gore that faces the dock, thirty stories of it
    t = np.linspace(-.25, 1.25, fine(36, 12)); p, n = S(np.full(len(t), w * 2.5), t); side = V(-math.sin(w * 2.5), 0, math.cos(w * 2.5))
    if not LITE: [M.box(a + m * .055, (.075, .010, .020), 0, .55, fwd=side, up=m + UP, mat=SHELL) for a, m in zip(p, n)]
    for s in (1, -1): M.sweep(p + n * .085 + side * s * .045, SQ * .009, ups=n, tone=.6, mat=TRIM)
    if inside:                                             # what the split shows: lining, hoops, wash baffles, and what is left
        C = ball(.93); M.plate(C, np.linspace(0, TAU, fine(55, 28)), np.linspace(-1.45, 1.45, fine(25, 13)), 0, .002, 0, .55, mat=STEEL, sink=.02, back=True)
        for t in np.linspace(-1.2, 1.2, fine(13, 7)): p, n = C(np.linspace(0, TAU, fine(55, 37))[:-1], np.full(fine(54, 36), t)); M.sweep(p - n * .06, np.array([(-.5, -.5), (.5, -.5), (.2, .5), (-.2, .5)]) * (.03, .10), ups=n, closed=True, tone=.5, mat=TRIM)
        for k in range(NINE * 2): t = np.linspace(-1.4, 1.4, fine(26, 12)); p, n = C(np.full(len(t), w * k / 2 + .1), t); M.sweep(p - n * .05, SQ * (.022, .07), ups=n, tone=.45, mat=STEEL)
        for y in (-.42, .02, .44):
            q = math.sqrt(1 - y * y) * r * .90; M.lathe(c + UP * (y * r - .012), c + UP * (y * r + .012), [(0, q * .62), (0, q), None, (1, q), (1, q * .62), None, (1, q * .62), (0, q * .62)], fine(54, 28), .42, mat=STEEL)
            for k in range(NINE): a = w * (k + .5); e = V(math.cos(a), 0, math.sin(a)); M.beam(c + UP * y * r + e * q * .62, c + UP * y * r + e * q * .99, .05, .07, .006, .5, mat=TRIM)
        M.tag = 0; y = -.66; q = math.sqrt(1 - y * y) * r * .925; k, m = fine((16, 60), (6, 24)); rr, an = np.meshgrid(np.linspace(0, 1, k), np.linspace(0, TAU, m + 1), indexing='ij'); g = np.stack((np.cos(an) * rr * q, 0 * an, np.sin(an) * rr * q), -1).reshape(-1, 3); h = .07 * fbm(g, 2.2, 4, 71) + .05 * np.abs(noise3(g * 3.1, 72)) + .10 * (rr.ravel() ** 6)
        g[:, 1] = y * r + h; i = (np.arange(k - 1)[:, None] * (m + 1) + np.arange(m)).ravel(); T = np.concatenate((np.stack((i, i + 1, i + m + 2), 1), np.stack((i, i + m + 2, i + m + 1), 1))); G = g.reshape(k, m + 1, 3); du, dv = np.gradient(G, axis=0), np.gradient(G, axis=1); n = unit(np.cross(dv, du).reshape(-1, 3) + 1e-9); n *= np.where(n[:, 1:2] < 0, -1, 1); M.raw(g + c, n, np.tile((1., .74, .1, 0), (len(g), 1)), T, g[:, [0, 2]], mat=GLASS)
    M.tag = 0


def feed(M, x, yaw, L, broken=False):
    """A feed arm: two bows closing on a coupling, as the Lantern's spokes do, with the main slung between them."""
    f = rotm(UP, yaw) @ FORE; s = rotm(UP, yaw) @ RIGHT; o = V(x, -1.72, .85); n = fine(30, 14); t = np.linspace(0, .62 if broken else 1, n); h = .10 + .46 * np.sin(np.clip(t * .93 + .07, 0, 1) * math.pi) ** .8
    for y in (1, -1): M.sweep(np.stack([o + f * L * q + UP * y * k for q, k in zip(t, h)]), ARM * (.20, .11), scale=np.linspace(1.25, .8, n), tone=.54, mat=SHELL, wear=.8)
    for i in range(2, n - 2, fine(4, 2)):
        for w in (-.06, .06): M.beam(o + f * L * t[i] + s * w - UP * h[i], o + f * L * t[i] + s * w + UP * h[i], .030, .055, .004, .55, up=f, mat=TRIM)
        if i + 4 < n - 1 and not LITE and abs(h[i + 4]) > .2:
            for y in (1, -1): M.beam(o + f * L * t[i] + UP * y * .10, o + f * L * t[i + 4] + UP * y * h[i + 4], .016, .016, .002, .5, up=s, mat=TRIM)
    p = np.stack([o + f * L * q for q in np.linspace(-.05, t[-1] + .015, 40)]); M.tubes(p, .075, fine(14, 8), tone=.5, mat=TRIM)
    for q in np.linspace(.06, t[-1] - .03, 9): e = o + f * L * q; M.lathe(e - f * .03, e + f * .03, [(0, .075), None, (0, .105), (1, .105), None, (1, .075)], 16, .6, mat=TRIM, wear=.9)
    a, b = o + UP * (h[0] + .06), o + f * L * t[-1] + UP * (h[-1] + .06); pt = np.stack([o + f * L * q + UP * (k + .055) for q, k in zip(t, h)])
    for w in (-.085, .085):
        for u, v in list(zip(pt, pt[1:]))[::1]: balustrade(M, u + s * w, v + s * w, h=.042, pitch=.06)
    if broken:
        e = o + f * L * t[-1]; M.scorch.append((e, .3)); R = M.rng; key = R.random()
        for i in range(8): R.seed(f'{key}.{i}'); u = V(R.gauss(0, 1), R.gauss(0, 1), R.gauss(0, 1)); q = np.linspace(0, 1, 8)[:, None]; b = e + UP * R.uniform(-.3, .3) + s * R.uniform(-.06, .06); M.tubes(b + f * R.uniform(.15, .6) * q + u * .10 * q ** 2, R.choice((.010, .016)), 6, tone=.4, mat=STEEL)
        R.seed(str(key)); return
    e = o + f * L; M.lathe(e - f * .16, e + f * .42, [(0, .10), (.1, .20), (.28, .22), None, (.28, .17), (.42, .17), None, (.42, .25), (.62, .25), None, (.62, .19), (.74, .19), None, (.74, .29), (.94, .29), None, (.94, .25), (1, .23), None, (1, 0)], fine(36, 18), .56, mat=TRIM, wear=.8)
    for k in range(NINE * 2): a = TAU * k / NINE / 2; r_ = s * math.cos(a) + UP * math.sin(a); M.lathe(e + f * .24 + r_ * .262, e + f * .34 + r_ * .262, [(0, .022), (1, .022), None, (1, 0)], 8, .6, mat=TRIM)
    for q in (.10, .155): an = np.linspace(0, TAU, fine(36, 18), endpoint=False); M.sweep(np.stack([e + f * .425 + (s * math.cos(a) + UP * math.sin(a)) * q for a in an]), SQ * .014, ups=f, closed=True, tone=.6, mat=TRIM)
    for y in (1, -1): M.box(e + f * .10 + UP * y * .27, (.10, .16, .40), .012, .55, fwd=f, up=UP * y, mat=SHELL, wear=.8)


def backbone(M, x0, x1, y, w, h, records=(), z=0.):
    """The poured keel everything here stands on: long shells, bronze channels, a walk along the harbour side."""
    P = np.array([(.5, .46), (.34, .5), (-.34, .5), (-.5, .40), (-.56, 0), (-.46, -.34), (-.2, -.5), (.2, -.5), (.44, -.36), (.5, -.10)]); m = len(P); Q = np.vstack((P, P[:1]))
    S = Surf(lambda a, t: np.stack((a, y + np.interp(t, np.arange(m + 1), Q[:, 1]) * h, z + np.interp(t, np.arange(m + 1), Q[:, 0]) * w), -1), lambda a, t: np.stack((a, 0 * a + y, 0 * a + z), -1), .002, False); R = M.rng
    for t0, t1, n in ((1.02, 1.98, 8), (3.05, 3.95, 5), (4.05, 5.0, 4), (5.1, 5.95, 5), (6.05, 6.95, 4), (7.05, 7.95, 5), (8.05, 8.95, 6)):
        e = np.linspace(x0, x1, n + 1); e[1:-1] += R.uniform(-.2, .2)
        for a, b in zip(e, e[1:]): M.plate(S, np.linspace(a, b, fine(5, 3)), np.linspace(t0, t1, 3), .05, .016, .02, R.uniform(.44, .60), mat=SHELL, sink=.06, wear=.7)
    M.plate(S, np.linspace(x0, x1, 9), np.linspace(2.02, 3.0, 2), .04, .012, .02, .5, mat=SHELL, sink=.05); M.grp = 'w'; e = np.linspace(x0, x1, 7); [M.plate(S, np.linspace(a, b, 3), np.linspace(9.06, 9.94, 2), .03, .012, .03, R.uniform(.50, .58), mat=SHELL, sink=.05, wear=.7) for a, b in zip(e, e[1:])]; M.grp = 'a'
    for t in (.98, 2.0, 3.0, 4.0, 5.05, 6.0, 7.0, 8.0, 9.0): rail_on(M, S, np.linspace(x0, x1, fine(24, 8)), t, .035, .09)
    for s, x in ((-1, x0), (1, x1)): q = np.stack([S(x, t)[0] for t in np.arange(0, m, .5)]); T = tessellate_polygon([[Vector((p[2], p[1], 0)) for p in q]]); M.raw(q + RIGHT * s * .01, np.tile(RIGHT * s, (len(q), 1)), np.tile((1., .4, .3, 0), (len(q), 1)), T, q[:, [2, 1]], mat=SHELL); M.sweep(np.vstack((q, q[:1])) + RIGHT * s * .02, SQ * (.05, .07), ups=RIGHT, tone=.6, mat=TRIM)
    top = y + h * .5 + .05; n = int((x1 - x0) / .5); xs = np.linspace(x0, x1, n + 1)
    for a, b in zip(xs, xs[1:]): balustrade(M, V(a, top, z + w * .40), V(b, top, z + w * .40), pitch=.05); balustrade(M, V(a, top, z - w * .40), V(b, top, z - w * .40), pitch=.05)
    for k, x in enumerate(np.arange(x0 + .1, x1, .12)):
        if k % 5 < 4: lamp(M, V(x, y + h * .02, z + w * .53), FORE, .024)
    return top


def scatter(M, S, spots, n, ua, ut, spread, seed):
    """Pieces of the shell that never went anywhere: curved sheets and rubble."""
    R = M.rng; st = R.getstate()
    for k in range(n[0]):
        R.seed(f'{seed}s{k}'); c, dr = spots[k % len(spots)]; na, nb = fine((12, 10), (6, 5)); a0, t0 = R.uniform(0, 6), R.uniform(-.9, .5); la, lt = R.uniform(.12, .34), R.uniform(.12, .32); A, B = np.meshgrid(np.linspace(-1, 1, na), np.linspace(-1, 1, nb), indexing='ij'); an = [R.uniform(0, TAU) for _ in range(5)]; mk = np.max([A * math.cos(u) + B * math.sin(u) - R.uniform(.3, .95) for u in an], 0) < 0
        if not mk.any(): continue
        to = np.asarray(c, float) + np.asarray(dr, float) * abs(R.gauss(.3, .7)) + V(R.gauss(0, 1), R.gauss(0, 1), R.gauss(0, 1)) * spread * .4; q = S(a0 + la, t0 + lt)[0]; M.plate(S, np.linspace(a0, a0 + la * 2, na + 1), np.linspace(t0, t0 + lt * 2, nb + 1), .05, .010, 0, R.uniform(.44, .6), mask=mk, sink=.03, mat=SHELL, wear=.9, xf=(rotm(unit(V(R.gauss(0, 1), R.gauss(0, 1), R.gauss(0, 1))), R.uniform(20, 160)), to - q), soften=1, back=True)
    for k in range(n[1]):
        R.seed(f'{seed}c{k}'); c, dr = R.choice(spots); s = .014 + .11 * R.random() ** 3.; p = np.asarray(c, float) + np.asarray(dr, float) * abs(R.gauss(0, 1.)) + V(R.gauss(0, 1), R.gauss(0, 1), R.gauss(0, 1)) * spread * .5
        if not (LITE and s < .045): M.chunk(p, s, SHELL if R.random() < .85 else TRIM, R.uniform(.42, .6), 10 if s < .05 else 16)
    R.setstate(st)


def done(M, name):
    M.stain(lambda P, N: smoothstep(.05, .6, fbm(P * (1, .35, 1), 1.1, 5, 7)) * .55 * smoothstep(.4, -.3, N[:, 1]), 'soot'); M.stain(lambda P, N: fbm(P, .7, 4, 8) * .22, 'tone', 'add', frm=(SHELL,)); M.save(name, rays=26, reach=1.3)


def gantry():
    M = Rig(511); R = M.rng; r = 1.82; X = (-3.95, 0., 3.95); yc = .35
    top = backbone(M, -5.9, 5.9, -2.15, 1.7, .78)
    for i, x in enumerate(X): tank(M, V(x, yc, 0), r, 10 + i, inside=i == 2)
    # the cradle: bowed arms up either side of every tank, a pad under each rib, a sump going down
    for i, x in enumerate(X):
        c = V(x, yc, 0)
        for b in (35, 75, 105, 145, 215, 255, 285, 325):
            a = math.radians(b); e = V(math.cos(a), 0, math.sin(a)); t = np.linspace(-1.12, -.20, fine(16, 9)); q = np.stack([c + e * math.cos(u) * (r + .20 + .16 * (1 - (u + .66) ** 2 / .3)) + UP * math.sin(u) * (r + .20) for u in t]); foot = V(c[0] + e[0] * .62, top - .06, e[2] * .52); q = np.vstack((foot, q)); n = np.vstack((e, [unit(p - c) for p in q[1:]])); M.sweep(q, np.array([(-.5, -.5), (.5, -.5), (.5, -.2), (.28, .5), (-.28, .5), (-.5, -.2)]) * (.17, .24), ups=n, scale=np.linspace(1.35, .75, len(q)), tone=.54, mat=SHELL, wear=.8)
            for u in (-.95, -.55, -.24): d = e * math.cos(u) + UP * math.sin(u); M.box(c + d * (r + .10), (.26, .10, .16), .014, .55, fwd=np.cross(d, V(-e[2], 0, e[0])), up=d, mat=TRIM, wear=.9)
            for u in (-.85, -.40): d = e * math.cos(u) + UP * math.sin(u); s = V(-e[2], 0, e[0]); M.lathe(c + d * (r + .27) - s * .13, c + d * (r + .27) + s * .13, [(0, 0), None, (0, .055), (.2, .055), None, (.2, .035), (.8, .035), None, (.8, .055), (1, .055), None, (1, 0)], fine(9, 7), .6, mat=TRIM)
        M.lathe(V(x, top - .1, 0), V(x, yc - r * .93, 0), [(0, .46), (.15, .46), None, (.15, .36), (.5, .30), (.85, .34), None, (.85, .42), (1, .42)], fine(36, 20), .5, mat=TRIM, wear=.8)
        for k in range(NINE): a = TAU * k / NINE; e = V(math.cos(a), 0, math.sin(a)); M.tubes(np.stack([V(x, yc - r * .96, 0) + e * .42, V(x, yc - r * 1.0 - .1, 0) + e * .56, V(x, top + .04, 0) + e * .60, V(x, top - .1, 0) + e * .60]), .030, fine(8, 6), tone=.5, mat=TRIM)
    # mains between the tanks, crossing at a valve house under each gap
    for x in (-1.975, 1.975):
        for z, y in ((.30, -.98), (-.30, -.98)): p = smooth_path([V(x - .85, y - .22, z), V(x - .4, y, z), V(x + .4, y, z), V(x + .85, y - .22, z)], 24); M.tubes(p, .085, fine(14, 8), tone=.5, mat=TRIM); [M.lathe(V(x + q - .03, y, z), V(x + q + .03, y, z), [(0, .085), None, (0, .125), (1, .125), None, (1, .085)], 16, .6, mat=TRIM) for q in (-.3, 0., .3)]
        M.box(V(x, top + .30, 0), (.62, .60, .84), .03, .54, mat=SHELL, wear=.8); M.box(V(x, top + .63, 0), (.72, .07, .94), .015, .56, mat=SHELL); M.lathe(V(x, top + .66, 0), V(x, top + .84, 0), [(0, .24), (.4, .22), (.8, .12), (1, .02)], 24, .55, mat=TRIM); gallery(M, x - .29, x + .29, top + .18, .425, .05, niches=True)
        for s in (1, -1): M.xf = (np.diag((1., 1., s)) if s > 0 else np.diag((-1., 1., -1.)), V(0, 0, 0) if s > 0 else V(2 * x, 0, 0)); M.extrude(arch(.24, top + .02, top + .34, 12), V(x, 0, .43), RIGHT, UP, .02, .004, .4, mat=GLASS); M.sweep(np.stack([V(x + a, b, .435) for a, b in arch(.27, top + .02, top + .36, 12)[2:]]), SQ * .025, ups=FORE, tone=.6, mat=TRIM); M.xf = None
        pylon(M, x, -.62, top, 1.9); pylon(M, x, .62, top, 1.9)
    feed(M, -4.35, -9, 4.3); feed(M, -.45, 3, 3.6); feed(M, 3.6, 10, 4.0, broken=True)
    for x in (-4.35, -.45, 3.6): M.box(V(x, -1.76, .82), (.62, .74, .34), .03, .55, mat=SHELL, wear=.8); M.lathe(V(x, -1.72, .90), V(x, -1.72, 1.06), [(0, .26), (.6, .25), None, (.6, .19), (1, .17), None, (1, .06)], 28, .6, mat=TRIM)
    # the split: it went from the crown down, and the pressure that did it is still written in the plates
    c = V(X[2], yc, 0); an = lambda P: np.arctan2(P[:, 2] - c[2], P[:, 0] - c[0]); up = lambda P: (P[:, 1] - yc) / r
    path = lambda P: 1.05 + .30 * np.sin(up(P) * 3.1 + .6) + .10 * noise3(np.stack((up(P) * 5, 0 * P[:, 0], 0 * P[:, 0] + 7), 1), 5); wide = lambda P: np.interp(up(P), [-1, -.72, -.45, .2, .8, 1.05], [-.3, -.1, .16, .62, .88, .95])
    def split(P, N): d = np.abs((an(P) - path(P) + math.pi) % TAU - math.pi) * np.hypot(P[:, 0] - c[0], P[:, 2]); return d - wide(P) - .14 * fbm(P, 2.6, 4, 61) - .05 * noise3(P * 8, 62)
    O = lambda P: P - c; M.carve(split, .05, O, frm=(SHELL,), tags=[12], fine=.17, tone=.42, mat=SHELL); M.carve(lambda P, N: split(P, N) + .12, 0, None, frm=(TRIM, GLASS), tags=[12], fine=.17); M.carve(lambda P, N: split(P, N) + .20 + .2 * fbm(P, 3.1, 3, 99), 0, None, frm=(STEEL,), tags=[12], fine=.20)
    B = Surf(lambda a, t: np.stack((np.cos(a) * np.cos(t), np.sin(t), np.sin(a) * np.cos(t)), -1) * r + c, lambda a, t: np.broadcast_to(c, np.shape(a) + (3,)) + 0., .004, False); e = V(math.cos(1.15), .45, math.sin(1.15)); scatter(M, B, [(c + e * r * .9, e), (c + e * r * 1.3 + UP * .4, e + UP * .4), (c + e * r * .6, e)], (9, 56), None, None, .75, 'gantry')
    for y in (1.9,): M.scorch.append((c + e * r, .5))
    done(M, 'Gantry')


# ---------------------------------------------------------------------------
ZZ = np.array([-3.7, -3.45, -2.6, -1.2, .3, 1.9, 3.1, 3.75, 3.95]); RR = np.array([.03, .17, .44, .66, .72, .56, .30, .10, .02])


def ship(M, x, y, stage):
    """One hull at one of three stages. 0 keel and hoops, 1 half poured, 2 all but the last of it."""
    M.xf = (I3, V(x, y, 0)); R = M.rng; rad = curve(ZZ, RR); w = TAU / NINE; th = lambda v: math.pi / 2 + w * (v + .5)
    def body(k): return Surf(lambda z, v: np.stack((np.cos(th(v)) * rad(z) * k * (1 + .045 * np.abs(np.sin(math.pi * v))), np.sin(th(v)) * rad(z) * k * (1 + .045 * np.abs(np.sin(math.pi * v))), z), -1), lambda z, v: np.stack((0 * z, 0 * z, z), -1), .004, False)
    S, D = body(1.), body(.90); RG, wr = 1.62, .20
    def tube(k): return Surf(lambda a, v: np.stack((np.cos(a) * (RG + (np.cos(TAU * v / 12) - .16 * np.cos(TAU * v / 6)) * wr * k), np.sin(a) * (RG + (np.cos(TAU * v / 12) - .16 * np.cos(TAU * v / 6)) * wr * k), np.sin(TAU * v / 12) * (.95 + .12 * np.cos(TAU * v / 12)) * wr * k * 1.5 + .2), -1), lambda a, v: np.stack((np.cos(a) * RG, np.sin(a) * RG, 0 * a + .2), -1), .004, False)
    G, H = tube(1.), tube(.86); low = lambda v: abs(((v + .5) % 9) - 4.5) < .1
    # how far each strake has got, bow to stern; the keel strakes go on first
    reach = [{0: -9., 1: (-.4, -1.3, .5, 1.6, 3.5, 3.5, 2.2, .6, -1.0)[v], 2: 3.6 if v not in (0, 8) else 2.3}[stage] for v in range(NINE)]
    if stage == 0: reach[4] = 1.4; reach[3] = -1.5
    # bones: hoops, stringers, a heavy keel
    top = 2.9 if stage == 0 else 3.55
    for i, z in enumerate(np.arange(-3.3, top, .215 if stage < 2 else .43)):
        if stage == 2 and z < 1.7: continue
        v = np.linspace(0, 9, fine(28, 19)); v = v if stage or z < 1.2 else np.linspace(1.2 + (z - 1.2) * 1.2, 7.8 - (z - 1.2) * 1.2, fine(34, 18)); p, n = D(np.full(len(v), z), v); heavy = i % 4 == 0; M.sweep(p, np.array([(-.5, -.5), (.5, -.5), (.22, .5), (-.22, .5)]) * ((.045, .12) if heavy else (.022, .075)), ups=n, tone=.55, mat=TRIM if heavy else STEEL, wear=.7)
    for v in np.arange(0, 9, .5): z = np.linspace(-3.45, (top if stage else 1.2 + 1.7 * abs(math.cos(math.pi * v / 9)) * 0 + (1.7 if 2.5 < v < 6.5 else 0.)) , fine(18, 12)); p, n = D(z, np.full(len(z), v)); M.sweep(p - n * .02, SQ * (.022, .05), ups=n, tone=.45, mat=STEEL)
    z = np.linspace(-3.6, 3.7, fine(40, 20)); p, n = S(z, np.full(len(z), 4.)); M.sweep(p + n * .01, np.array([(-.5, -.8), (.5, -.8), (.5, .1), (.2, .5), (-.2, .5), (-.5, .1)]) * (.11, .15), ups=n, tone=.55, mat=TRIM, wear=.8)
    M.sweep(np.stack([V(0, 0, q) for q in np.linspace(-3.5, top, 12)]), np.stack((np.cos(np.linspace(0, TAU, 10)[:-1]), np.sin(np.linspace(0, TAU, 10)[:-1])), 1) * .085, tone=.5, mat=TRIM, smooth=True)
    if stage < 2:
        for y_ in (-.26, .06): zz = np.arange(-2.4, 2.0 if stage else .6, .40); [M.box(V(0, y_, q + .2), (2 * math.sqrt(max(rad(q) ** 2 * .74 - y_ ** 2, .01)), .014, .385), .002, .45, mat=STEEL, wear=.9) for q in zz]
    # shells, from the tail forward
    cuts = np.array([-3.55, -2.75, -1.75, -.75, .30, 1.35, 2.35, 3.05, 3.62])
    for v in range(NINE):
        o = R.uniform(-.14, .14); e = cuts + o * np.array([0, 1, 1, 1, 1, 1, 1, .5, 0])
        for a, b in zip(e, e[1:]):
            tn = R.uniform(.46, .60)
            if b > reach[v] + .2: continue
            M.plate(S, np.linspace(a, b, fine(5, 3)), np.linspace(v + .075, v + .925, fine(5, 3)), .032, .011, .010, tn, mat=SHELL, sink=.035, wear=.75)
        if reach[v] > -3:
            end = min(reach[v], 3.62); z = np.linspace(-3.5, end, fine(18, 10))
            for s in (.045, .955): rail_on(M, S, z, v + s, .018, .045)
            if stage == 2:
                M.plate(S, np.linspace(-3.4, end, fine(16, 10)), np.array((v - .05, v + .05)), -.010, .002, 0, .4, mat=GLASS, sink=.02)
                for k, q in enumerate(np.arange(-2.6, min(end, 2.8), .20)):
                    if k % 5 < 4: a, m = S(q, v + 0.); lamp(M, a, m, .025)
    # the tail: nine-leafed, closed. The nose: a bronze point, only on the one that nearly left
    M.lathe(V(0, 0, -3.42), V(0, 0, -3.92), [(0, .19), (.2, .22), None, (.2, .16), (.6, .12), (1, .02)], fine(27, 14), .56, mat=TRIM)
    for k in range(NINE):
        a = th(k); e = V(math.cos(a), math.sin(a), 0)
        if stage or k in (2, 3, 4, 5): M.sweep(np.stack([V(0, 0, q) + e * u for q, u in ((-2.6, .42), (-3.1, .44), (-3.6, .40), (-4.0, .28), (-4.25, .12))]), ARM * (.16, .06), ups=e, scale=[.5, .9, 1, .75, .3], tone=.54, mat=SHELL, wear=.8)
    if stage == 2: M.lathe(V(0, 0, 3.55), V(0, 0, 4.35), [(0, .17), (.12, .17), None, (.12, .12), (.6, .05), (1, .004)], fine(27, 14), .6, mat=TRIM)
    # the ring, and the nine bows that will carry it
    arc = {0: (math.radians(200), math.radians(340)), 1: (math.radians(150), math.radians(420)), 2: (math.radians(112), math.radians(428))}[stage]; full = {0: (9., 9.), 1: (math.radians(196), math.radians(338)), 2: arc}[stage]; a0, a1 = arc
    for i, a in enumerate(np.arange(a0, a1 + .001, .085)):
        if stage == 2 and a0 + .15 < a < a1 - .15: continue
        v = np.linspace(0, 12, fine(14, 10)); p, n = H(np.full(len(v), a), v); heavy = i % 4 == 0; M.sweep(p, np.array([(-.5, -.5), (.5, -.5), (.22, .5), (-.22, .5)]) * ((.032, .07) if heavy else (.016, .045)), ups=n, tone=.55, mat=TRIM if heavy else STEEL, wear=.7)
    for v in np.arange(0, 12, 1.5): a = np.linspace(a0 - .04, a1 + .04, fine(26, 18)); p, n = H(a, np.full(len(a), v)); M.sweep(p, SQ * (.016, .03), ups=n, tone=.45, mat=STEEL)
    if full[0] < 8:
        e = np.linspace(full[0], full[1], int((full[1] - full[0]) / .42) + 1)
        for v0, v1 in ((.45, 2.5), (2.8, 5.75), (6.25, 9.2), (9.5, 11.55)):
            for a, b in zip(e, e[1:]): M.plate(G, np.linspace(a, b, fine(5, 4)), np.linspace(v0, v1, fine(4, 3)), .024, .009, .012, R.uniform(.46, .60), mat=SHELL, sink=.03, wear=.75)
        for v in (.36, 2.60, 2.72, 5.82, 6.18, 9.28, 9.42, 11.64): rail_on(M, G, np.linspace(e[0], e[-1], fine(40, 24)), v, .014, .04, .008)
        for v0, v1 in ((-.36, .36), (5.84, 6.16)): M.plate(G, np.linspace(e[0], e[-1], fine(50, 24)), np.array((v0, v1)), -.010, .002, 0, .4, mat=GLASS, sink=.02)
        if stage == 2:
            for k, a in enumerate(np.arange(e[0] + .02, e[-1] - .02, .085)):
                if k % 5 < 4: p, n = G(a, 0.); lamp(M, p, n, .024)
    for k in range(NINE):
        a = th(k) + w / 2; e = V(math.cos(a), math.sin(a), 0); inside = any(a0 <= a + TAU * q <= a1 for q in (-1, 0, 1)); have = {0: k in (3, 4), 1: inside and k != 7, 2: inside}[stage]
        if not have: continue
        r = np.linspace(.62, RG - .16, fine(12, 7)); h = .05 + .20 * np.sin(np.clip((r - .5) / 1.05, 0, 1) * math.pi) ** .8
        for s in (1, -1): M.sweep(np.stack([e * q + V(0, 0, .2 + s * u) for q, u in zip(r, h)]), ARM * (.07, .045), ups=FORE, scale=np.linspace(1.2, .85, len(r)), tone=.52, mat=SHELL, wear=.7)
        for i in range(1, len(r) - 1): M.beam(e * r[i] + V(0, 0, .2 - h[i]), e * r[i] + V(0, 0, .2 + h[i]), .012, .024, .002, .55, up=e, mat=TRIM)
        M.box(e * (RG - .15) + V(0, 0, .2), (.12, .10, .20), .010, .56, fwd=FORE, up=e, mat=TRIM)
    M.xf = None


def slips():
    M = Rig(512); R = M.rng; X = (-4.35, 0., 4.35); fl = -2.42
    # the floor: poured slabs, a sunk lane under every keel, and a carved wall below the harbour edge
    for i, x in enumerate(X):
        for s in (1, -1):
            for a, b in zip(np.linspace(-3.9, 3.9, 6), np.linspace(-3.9, 3.9, 6)[1:]): M.box(V(x + s * 1.36, fl - .10, (a + b) / 2), (1.50, .20, b - a - .025), .018, R.uniform(.44, .60), mat=SHELL, wear=.8)
            M.box(V(x + s * .585, fl - .05, 0), (.06, .16, 7.8), .010, .58, mat=TRIM, wear=.9)
            for z in np.linspace(-3.6, 3.6, 9): lamp(M, V(x + s * .72, fl + .005, z), UP, .022)
        M.box(V(x, fl - .24, 0), (1.12, .10, 7.8), .01, .40, mat=STEEL)
        for z in np.arange(-3.7, 3.75, fine(.25, .75)): M.box(V(x, fl - .17, z), (1.08, .05, .07), .006, .5, mat=TRIM, wear=.9)
    M.box(V(0, fl - .46, 0), (13.1, .36, 7.6), .03, .42, mat=SHELL)
    F = lambda s: Surf(lambda x, t: np.stack((x, fl - .20 - t * .84, s * (3.95 - t * .35)), -1), lambda x, t: np.stack((x, 0 * x + fl - .6, 0 * x), -1), .002, False)
    for s in (1, -1):
        M.grp = 'w' if s > 0 else 'a'; e = np.linspace(-6.5, 6.5, 8); [M.plate(F(s), np.linspace(a, b, 3), np.linspace(.04, .96, 3), .03, .012, .03, R.uniform(.50, .58), mat=SHELL, sink=.05, wear=.7) for a, b in zip(e, e[1:])]; M.grp = 'a'
        for t in (0., 1.): M.sweep(F(s)(np.linspace(-6.55, 6.55, 8), np.full(8, t))[0], SQ * (.07, .07), ups=UP, tone=.6, mat=TRIM)
        for a, b in zip(np.linspace(-6.5, 6.5, 27), np.linspace(-6.5, 6.5, 27)[1:]):
            if min(abs((a + b) / 2 - x) for x in X) > .62: balustrade(M, V(a, fl + .01, s * 3.86), V(b, fl + .01, s * 3.86), pitch=.07)
    U = Surf(lambda x, t: np.stack((x, fl - 1.02 - .34 * np.sin(t * math.pi) ** .7, 3.6 - 7.2 * t), -1), lambda x, t: np.stack((x, 0 * x + fl - .4, 3.6 - 7.2 * t), -1), .002, False); e = np.linspace(-6.5, 6.5, 6)
    for a, b in zip(e, e[1:]): [M.plate(U, np.linspace(a, b, 3), np.linspace(p, q, 5), .04, .016, .03, R.uniform(.44, .58), mat=SHELL, sink=.05) for p, q in ((.01, .32), (.34, .66), (.68, .99))]
    # piers and basket arches over the slips. One arch has come down
    piers = (-6.42, -2.175, 2.175, 6.42); top = 2.15
    for zi, z in enumerate((-2.55, 2.55)):
        for j, x in enumerate(piers):
            gone = zi == 1 and j == 3; hh = (1.7 if gone else top - fl); M.sweep(np.stack([V(x, fl + hh * q, z) for q in (0, .04, .06, .5, .93, .95, 1)]), np.array([(-.5, -.32), (-.32, -.5), (.32, -.5), (.5, -.32), (.5, .32), (.32, .5), (-.32, .5), (-.5, .32)]) * (.40, .56), ups=FORE, scale=[1.35, 1.3, 1., .92, .88, 1.15, 1.15], tone=.54, mat=SHELL, wear=.8)
            for q in (.30, .62): 
                if not gone: M.sweep(np.stack([V(x + a * .235, fl + hh * q, z + b * .32) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]), SQ * (.05, .06), closed=True, tone=.6, mat=TRIM)
            M.grp = 'w'; [M.box(V(x, fl + .95, z + s * .272), (.22, 1.15, .02), .003, .54, mat=SHELL) for s in (1, -1)]; M.grp = 'a'
            if not LITE: [lamp(M, V(x, fl + 1.72 + k * .05 + (k // 4) * .08, z + .27), FORE, .013) for k in range(8)]
            if not gone and zi == 0: pylon(M, x, z, top + .30, .9, .11)
        for j, (a, b) in enumerate(zip(piers, piers[1:])):
            W = b - a; c = (a + b) / 2; t = np.linspace(0, math.pi, fine(40, 22)); broken = zi == 1 and j == 2; t = t[t > math.pi * .60] if broken else t; hgt = .95
            q = np.stack([V(c + math.cos(u) * (W / 2 - .03), top - .05 + math.sin(u) ** .86 * hgt * .55, z) for u in t]); n = np.stack([unit(V(math.cos(u) * .55, math.sin(u) + .02, 0)) for u in t]); M.sweep(q, np.array([(-.5, -.5), (.5, -.5), (.5, .1), (.34, .5), (-.34, .5), (-.5, .1)]) * (.40, .30), ups=n, tone=.54, mat=SHELL, wear=.8, scale=np.interp(np.abs(t - math.pi / 2), [0, 1.2, 1.57], [.85, 1., 1.25]))
            for s in (1, -1): M.sweep(q - n * .16 + V(0, 0, s * .16), EDGE * (.03, .06), ups=-n, tone=.62, mat=TRIM, cap=False)
            if broken: M.scorch.append((q[0], .4)); continue
            # the hoist: a trolley under the crown with four falls, still holding on
            k = c + W * .5 * (.12 if j == 1 else -.05); yk = top + .30; M.box(V(k, yk, z), (.50, .16, .46), .015, .5, mat=TRIM, wear=.9); [M.lathe(V(k + u, yk - .02, z - .25), V(k + u, yk - .02, z + .25), [(0, 0), None, (0, .07), (.1, .07), None, (.1, .045), (.9, .045), None, (.9, .07), (1, .07), None, (1, 0)], 14, .6, mat=TRIM) for u in (-.15, .15)]
    for s in (-1, 1):                                      # a walk along the tops, pier to pier
        x0, x1 = (piers[0], piers[3]) if s < 0 else (piers[0], piers[2]); z = s * 2.55; M.box(V((x0 + x1) / 2, top + .60, z), (x1 - x0, .06, .34), .010, .55, mat=SHELL, wear=.8); xs = np.linspace(x0, x1, int((x1 - x0) / .5) + 1); [balustrade(M, V(a, top + .63, z + u * .15), V(b, top + .63, z + u * .15), pitch=.07) for a, b in zip(xs, xs[1:]) for u in (1, -1)]
    # cradles: bowed clamps as on the Quay's fingers, under spindle and ring
    for i, x in enumerate(X):
        for z, r in ((-2.4, .50), (-1.2, .70), (1.3, .67), (2.35, .50)):
            for s in (1, -1): t = np.linspace(0, 1, fine(12, 7)); p = np.stack([V(x + s * (.34 + (r + .02) * math.sin(q * 1.5) * .9 - .10 * (1 - q)), fl + (2.42 - r * 1.05) * min(1, q * 1.25) * .93 + max(0, q - .5) * r * 1.2, z) for q in t]); M.sweep(p, ARM * (.13, .11), ups=np.tile(V(s, .15, 0), (len(t), 1)), scale=np.linspace(1.4, .7, len(t)), tone=.56, mat=TRIM, wear=.9)
            M.box(V(x, fl + .08, z), (1.0, .18, .26), .015, .54, mat=SHELL, wear=.8); M.beam(V(x, fl + .1, z), V(x, -r * 1.02, z), .16, .16, .012, .5, up=FORE, mat=SHELL); M.box(V(x, -r * 1.05 - .02, z), (.40, .09, .24), .012, .6, mat=TRIM)
        for b in (238, 302): a = math.radians(b); e = V(math.cos(a), math.sin(a), 0); M.beam(V(x + e[0] * 1.72, fl, .2), V(x, 0, .2) + e * 1.86, .14, .2, .012, .54, up=FORE, mat=SHELL); M.box(V(x, 0, .2) + e * 1.86, (.24, .08, .34), .012, .58, fwd=FORE, up=e, mat=TRIM)
        M.near = getattr(M, 'near', []); ship(M, x, 0., i); R.random()
    # shells that were poured for the second hull and never carried across: racked on edge, tallied on the end
    for k in range(9):
        z = -1.75 + k * .17; r = .72; P = Surf(lambda u, t, z=z: np.stack((2.18 + (t - .5) * .02 + np.sin((u - .5) * 1.1) * .62 - 0., fl + .12 + .62 * t + 0 * u, z + .10 * np.cos((u - .5) * 2.2)), -1), lambda u, t, z=z: np.stack((0 * u + 2.18, 0 * u + fl + .4, 0 * u + z - 2.), -1), .002, False)
        if k in (4, 7): continue
        M.plate(P, np.linspace(0, 1, fine(8, 5)), np.linspace(0, 1, 4), .032, .010, 0, R.uniform(.48, .60), mat=SHELL, sink=.02, wear=.8, back=True)
    for x in (1.72, 2.64): M.beam(V(x, fl + .06, -1.95), V(x, fl + .06, -.15), .07, .10, .008, .55, mat=TRIM); [M.beam(V(x, fl + .06, z), V(x, fl + .52, z), .035, .035, .003, .5, up=RIGHT, mat=TRIM) for z in np.arange(-1.84, -.15, .17)]
    # mould forms and spare hoops lying where they were put down, and the fallen arch
    for k, (x, z) in enumerate(((-2.15, -.9), (-2.05, -.82), (-2.22, -.75))): an = np.linspace(0, TAU, fine(48, 24), endpoint=False); M.sweep(np.stack((x + np.cos(an) * .58, 0 * an + fl + .05 + k * .075, z + np.sin(an) * .58), 1), np.array([(-.5, -.5), (.5, -.5), (.22, .5), (-.22, .5)]) * (.045, .10), closed=True, tone=.55, mat=TRIM)
    q0 = V(6.9, fl + 1.5, 4.0)
    for k in range(3): R.seed(f'arch{k}'); t = np.linspace(0, .55, 9); f = rotm(unit(V(R.gauss(0, 1), R.gauss(0, 1), R.gauss(0, 1))), R.uniform(20, 90)); M.sweep((np.stack((np.sin(t - .27) * 1.9, np.cos(t - .27) * 1.9 - 1.9, 0 * t), 1)) @ f.T + q0 + V(.35 * k, .45 * R.gauss(0, 1), (k - 1) * 1.05), np.array([(-.5, -.5), (.5, -.5), (.5, .1), (.34, .5), (-.34, .5), (-.5, .1)]) * (.40, .30), ups=np.tile(f @ UP, (9, 1)), tone=.52, mat=SHELL, wear=1.); 
    B = Surf(lambda a, t: np.stack((np.cos(a) * np.cos(t), np.sin(t), np.sin(a) * np.cos(t)), -1) * 1.6, lambda a, t: np.zeros(np.shape(a) + (3,)), .004, False); scatter(M, B, [(q0, V(.1, .2, .3)), (V(6.5, -.6, 2.7), V(.4, .3, .3))], (3, 46), None, None, .6, 'slips'); R.seed('end')
    for k in range(9): a = V((-5.9, -3.0, -2.5, -1.4, 1.5, 3.0, 5.8, 1.4, -1.5)[k], fl, (3.2, -3.3, 2.9, 3.4, 3.2, .9, -3.1, -3.3, -3.0)[k]); s = R.uniform(.05, .13); M.box(a + UP * s, (s * 2.4, s * 2, s * 1.8), .008, R.uniform(.4, .6), fwd=V(R.gauss(0, 1), 0, 1), mat=R.choice((SHELL, TRIM)))
    done(M, 'Slips')


def yard(): gantry(); slips()
