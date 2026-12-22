"""The Long Quay: docks built for a million ships, by the people who built the derelict. Same poured stone, same bronze
rails, same dead lamps in fours. Every segment is ten degrees of a ring of radius 48 about its own origin, so an arc is
laid by turning copies; the joints line up. Windows, rails and steps are the size the Vesper's are, and her hull fits a berth.
  QuayBerths      four berths, whole
  QuayBroken      the same dock with its middle torn out
  QuayEnd         where an arc stops: torn on the +angle side
  QuayRecordHall  no berths: one carved wall and the harbour dial, four galleries high
Groups: a = stone and bronze, w = carved record walls."""
from kit2 import *
from lantern import MOTIF
R0, STEP, BAY = 48., math.radians(10), math.radians(2.5)
P3 = lambda a, w, y: np.stack((np.cos(a) * (R0 + w), y + 0 * a, np.sin(a) * (R0 + w)), -1)
local = lambda a: (np.stack((V(math.sin(a), 0, -math.cos(a)), UP, V(math.cos(a), 0, math.sin(a))), 1), V(math.cos(a), 0, math.sin(a)) * R0)      # x along the dock, y up, z outward
CORE = lambda P: np.stack((P[..., 0] - (P[..., 0] / np.hypot(P[..., 0], P[..., 2])) * (R0 - .25), P[..., 1] * .6, P[..., 2] - (P[..., 2] / np.hypot(P[..., 0], P[..., 2])) * (R0 - .25)), -1)
angle = lambda P: np.arctan2(P[:, 2], P[:, 0]); width = lambda P: np.hypot(P[:, 0], P[:, 2]) - R0
BACK = np.array([(.62, 2.12), (.30, 2.36), (-.25, 2.42), (-.80, 2.12), (-1.22, 1.45), (-1.44, .55), (-1.44, -.55), (-1.22, -1.45), (-.80, -2.12), (-.25, -2.42), (.30, -2.36), (.62, -2.12)])


def posts(M, p, step, n, up, s, h, tone=.6, mat=TRIM):
    """A run of tiny square posts, five faces each: balusters, the smallest thing on the dock."""
    d, x, y = frame(step, up); i = np.arange(n); c = p + step * i[:, None]; k = np.array([(-1, -1), (1, -1), (1, 1), (-1, 1)]) * s / 2; b = c[:, None] + x * k[None, :, :1] + d * k[None, :, 1:]; t = b + y * h; vs, ns, T = [], [], []; o = 0
    for q in range(4): r = (q + 1) % 4; m = [-d, x, d, -x][q]; vs.append(np.stack((b[:, q], b[:, r], t[:, r], t[:, q]), 1).reshape(-1, 3)); ns.append(np.tile(m, (4 * n, 1))); j = i * 4 + o; T += [np.stack((j, j + 1, j + 2), 1), np.stack((j, j + 2, j + 3), 1)]; o += 4 * n
    v = np.vstack(vs); M.raw(v, np.vstack(ns), np.tile((1., tone, .5, 0), (len(v), 1)), np.vstack(T), mat=mat)


@steady
def balustrade(M, a, b, up=UP, h=.042, pitch=.022, s=.007, rail=.012):
    a, b = np.asarray(a, float), np.asarray(b, float); L = np.linalg.norm(b - a); n = max(2, int(L / pitch)); M.beam(a + up * h, b + up * h, rail * 1.4, rail, .002, .6, up=up, mat=TRIM, wear=.7); M.beam(a + up * .004, b + up * .004, rail * 1.6, .008, 0, .5, up=up, mat=SHELL)
    if LITE: return
    posts(M, a, (b - a) / (n - 1), n, up, s, h)


def arch(w, y0, y1, n=20):
    """Basket arch: the Lamplighters never drew a point."""
    r = w / 2; t = np.linspace(0, math.pi, n if not LITE else 18); h = min(r * .92, y1 - y0 - .1); return np.vstack(([(-r, y0), (r, y0)], np.stack((np.cos(t) * r, y1 - h + np.sin(t) ** .86 * h), 1)))


@steady
def lamp(M, p, n, r, tone=.6):
    if LITE: return
    M.lathe(p - n * r * .3, p + n * r * .75, [(0, r * 1.15), (.8, r), None, (.8, r * .72), (.25, r * .55)], 8, tone, mat=TRIM)


@steady
def wallband(M, w0, y0, w1, y1, a0=-STEP / 2, a1=STEP / 2, h=.04, n=4, grp='a', tone=(.46, .60), grid=.22, mat=SHELL, bevel=.014, gap=.02, sink=.05):
    """A course of the outer wall between two heights, in n lengths."""
    S = Surf(lambda a, t: P3(a, w0 + (w1 - w0) * t, y0 + (y1 - y0) * t), lambda a, t: P3(a, w0 + (w1 - w0) * t - 9., (y0 + (y1 - y0) * t) * .9), .002, False); old = M.grp; M.grp = grp; e = np.linspace(a0, a1, n + 1); L = math.hypot(w1 - w0, y1 - y0)
    for p, q in zip(e, e[1:]): M.plate(S, np.linspace(p, q, max(2, int((q - p) * R0 / grid / (2 if LITE else 1))) + 1), np.linspace(0, 1, max(1, int(L / grid / (2 if LITE else 1))) + 1), h, bevel, gap, M.rng.uniform(*tone), mat=mat, sink=sink, wear=.7)
    M.grp = old; return S


def arcrail(M, w, y, sec, a0=-STEP / 2, a1=STEP / 2, mat=TRIM, tone=.6, n=26):
    a = np.linspace(a0, a1, n if not LITE else 12); M.sweep(P3(a, w, y), np.asarray(sec), tone=tone, mat=mat, wear=.6, cap=False)


def spine(M, inner=False):
    """The star side: long poured shells parted by bronze channels, exactly as on the derelict."""
    m = len(BACK); prof = lambda t: np.stack([np.interp(t, np.arange(m), BACK[:, k]) for k in (0, 1)], -1); tt = np.linspace(0, m - 1, 200); q = prof(tt); ker = np.exp(-.5 * (np.arange(-14, 15) / 6.) ** 2); ker /= ker.sum(); pad = np.pad(q, ((14, 14), (0, 0)), mode='edge'); sm = np.stack([np.convolve(pad[:, k], ker, 'valid') for k in (0, 1)], 1)
    prof = lambda t: np.stack([np.interp(t, tt, sm[:, k]) for k in (0, 1)], -1); S = Surf(lambda a, t: P3(a, prof(t)[..., 0], prof(t)[..., 1]), lambda a, t: P3(a, 0 * t + .1, prof(t)[..., 1] * .5), .002, False); M.tag = 1; R = M.rng
    for t0, t1, cuts in ((.35, 2.3, 3), (2.55, 4.15, 4), (4.55, 5.9, 3), (6.15, 6.85, 5), (7.1, 8.45, 4), (8.7, 10.65, 3)):
        o = R.uniform(-.2, .2) * STEP / cuts; e = np.concatenate(([-STEP / 2], np.linspace(-STEP / 2, STEP / 2, cuts + 1)[1:-1] + o, [STEP / 2]))
        for a, b in zip(e, e[1:]): g = .16 * (2.4 if LITE else 1); ln = np.linalg.norm(prof(t1) - prof(t0)); M.plate(S, np.linspace(a, b, max(3, int((b - a) * R0 / .40 / (2 if LITE else 1)) + 1)), np.linspace(t0, t1, max(3, int(ln / g) + 1)), .055, .018, .03, R.uniform(.44, .60), mat=SHELL, sink=.06, wear=.7)
    M.tag = 0
    for t0 in (2.42, 4.35, 6.02, 6.98, 8.58):
        wide = t0 == 4.35
        for s in (-1, 1): a = np.linspace(-STEP / 2, STEP / 2, 26 if not LITE else 12); p, n = S(a, np.full(len(a), t0 + s * (.155 if wide else .085))); M.sweep(p + n * .01, np.array([(-.5, -.6), (.5, -.6), (.5, .3), (0, .5), (-.5, .3)]) * (.035, .10), ups=n, tone=.62, mat=TRIM, wear=.6, cap=False)
        M.plate(S, np.linspace(-STEP / 2, STEP / 2, 14 if not LITE else 5), np.array((t0 - .14, t0 + .14)), -.03, .002, 0, .4, mat=GLASS, sink=.02)
        if wide:
            for k, a in enumerate(np.arange(-STEP / 2 + .0012, STEP / 2, .0018)):
                if k % 5 < 4: p, n = S(a, t0); lamp(M, p, n, .026)
    if inner:                                              # what the shells hang on, seen where they are gone
        T = Surf(lambda a, t: P3(a, prof(t)[..., 0] * .93 + .02, prof(t)[..., 1] * .95), S.inside, .002, False)
        for i, a in enumerate(np.linspace(-STEP / 2, STEP / 2, 31)):
            t = np.linspace(0, m - 1, 30 if not LITE else 14); p, n = T(np.full(len(t), a), t); M.sweep(p, RIB * ((.07, .16) if i % 5 == 0 else (.03, .10)), ups=n, tone=.5, mat=TRIM if i % 5 == 0 else STEEL, wear=.8)
        for t0 in np.arange(.5, 11, .75): a = np.linspace(-STEP / 2, STEP / 2, 20); p, n = T(a, np.full(20, t0)); M.tubes(p - n * .05, .020, 6, ups=n, tone=.45, mat=STEEL)
        M.plate(T, np.linspace(-STEP / 2, STEP / 2, 24), np.linspace(.2, m - 1.2, 30 if not LITE else 14), -.12, .002, 0, .25, mat=STEEL, sink=.02)
    return S


@steady
def pylon(M, x, z, y, h, w=.15):
    c = V(x, y, z); t = np.linspace(0, 1, 9); M.sweep(np.stack([c + UP * h * q for q in t]), np.array([(-.5, -.32), (-.18, -.5), (.18, -.5), (.5, -.32), (.5, .32), (.18, .5), (-.18, .5), (-.5, .32)]) * (w, w * 1.5), ups=FORE, scale=np.interp(t, [0, .08, .12, .7, 1], [1.5, 1.35, 1., .62, .10]), tone=.52, mat=SHELL, wear=.7)
    for q, r in ((.13, 1.02), (.42, .82), (.70, .64)): M.box(c + UP * h * q, (w * r * 1.25, h * .018, w * r * 1.75), .004, .62, mat=TRIM)
    if not LITE:
        for q in range(4): lamp(M, c + UP * h * (.20 + .045 * q) + V(0, 0, w * .72), FORE, .016)


@steady
def finger(M, x, L, y=-1.0, w=.34, z0=.55, ship=True):
    """A pier: a thin blade carried on a long arch, bronze-edged, with collars to hold a hull off the stone."""
    R = M.rng; t = np.linspace(0, 1, 15 if not LITE else 6); z = z0 + L * t; hw = w * np.interp(t, [0, .12, .9, 1], [.9, .55, .36, .16]); top = [V(x + s * a, y, b) for s in (1,) for a, b in zip(hw, z)]
    ol = np.vstack((np.stack((hw, z), 1), np.stack((-hw, z), 1)[::-1])); M.extrude([(a, b) for a, b in ol], V(x, y - .035, 0), RIGHT, FORE, .07, .010, .55, mat=SHELL, wear=.8)
    under = [(z0 - .1, 0)] + [(a, -.06 - .62 * (1 - q) ** 1.8 - .07 * (1 - q)) for a, q in zip(z, t)] + [(z0 + L, 0)]; M.extrude(np.array(under)[::-1], V(x, y - .06, 0), FORE, UP, .10, .012, .5, [] if LITE else [np.array([(z0 + L * (q + .022 + .045 * math.cos(b)), -.03 - (.62 * (1 - q) ** 1.8 + .06) * .5 + (.62 * (1 - q) ** 1.8) * .30 * math.sin(b)) for b in np.linspace(0, TAU, 14, endpoint=False)]) for q in np.arange(.08, .62, .125)], mat=SHELL, wear=.8)
    for s in (1, -1):
        M.sweep(np.stack([V(x + s * a, y + .008, b) for a, b in zip(hw, z)]), SQ * (.020, .045), tone=.62, mat=TRIM, wear=.8)
        if not LITE:
            for i in range(0, 14): a, b = V(x + s * (hw[i] - .02), y, z[i]), V(x + s * (hw[i + 1] - .02), y, z[i + 1]); n = max(2, int(np.linalg.norm(b - a) / .024)); posts(M, a, (b - a) / n, n, UP, .006, .040); M.beam(a + UP * .042, b + UP * .042, .012, .009, 0, .6, mat=TRIM)
            for i in range(28):
                if i % 5 < 4: q = .10 + i * .030; b = z0 + L * q; lamp(M, V(x + s * (np.interp(q, t, hw) + .012), y - .012, b), V(s, 0, 0), .014)
    for q in (.30, .55, .78):                              # collars: half-rings that would have closed on a ship
        c = V(x, y + .02, z0 + L * q); g = np.interp(q, t, hw)
        for s in (1, -1):
            r = .30; an = np.linspace(-.35, 1.75, 16 if not LITE else 11); p = np.stack([c + V(s * (g + .02 + r - r * math.cos(b) * 1.), r * math.sin(b) * .9 + .02, 0) for b in an - .0]); M.sweep(p, RIB * (.055, .075), ups=np.stack([V(s * -math.cos(b), math.sin(b), 0) for b in an]), scale=np.linspace(1.2, .5, len(an)), tone=.5, mat=TRIM, wear=.9); M.box(p[-1], (.07, .05, .11), .008, .6, mat=SHELL)
        if not LITE: M.box(c + V(0, .05, 0), (g * 1.2, .09, .09), .008, .55, mat=SHELL)
    e = V(x, y, z0 + L); M.lathe(e - UP * .10, e + UP * .34, [(0, .02), (.15, .055), (.35, .05), None, (.35, .032), (.8, .022), (1, .004)], 14, .6, mat=TRIM); 


@steady
def gallery(M, x0, x1, y, z, depth=.09, niches=True):
    """A ledge people walked on: slab, balusters, and doors in the wall behind it."""
    M.box(V((x0 + x1) / 2, y - .010, z - depth / 2), (x1 - x0, .020, depth), .003, .55, mat=SHELL); balustrade(M, V(x0, y, z - .008), V(x1, y, z - .008))
    if niches and not LITE:
        n = int((x1 - x0) / .085)
        for i in range(n):
            x = x0 + (i + .5) * (x1 - x0) / n; zz = z - depth + .001; q = arch(.036, 0, .062, 7); M.extrude(np.vstack((q * (1.35, 1.12), ))[::1], V(x, y, zz), RIGHT, UP, .012, .002, .6, [q + (0, .002)], mat=TRIM, back=False); M.raw(np.array([V(x + a, y + b, zz + .002) for a, b in q]), np.tile(FORE, (len(q), 1)), np.tile((1., .3, 0, 0), (len(q), 1)), [(0, i_, i_ + 1) for i_ in range(1, len(q) - 1)], mat=GLASS)


@steady
def bay(M, a, kind=0, L=3.2):
    """One berth, in flat local coordinates: an arch in three orders, a cradle, galleries, a great shutter behind."""
    M.xf = local(a); R = M.rng; hw = BAY * R0 / 2; y0, y1 = -.98, 1.16
    M.extrude([(-hw + .004, y0), (hw - .004, y0), (hw - .004, y1), (-hw + .004, y1)], V(0, 0, .56), RIGHT, UP, .20, .018, .54, [arch(1.62, -.80, .98)], mat=SHELL, wear=.8)
    for k, (w, z, d, t) in enumerate(((1.50, .36, .16, .10), (1.36, .12, .18, .10), (1.20, -.14, .18, .11))):
        o, i = arch(w + .26, -.84, .98 - k * .055), arch(w - t, -.80, .92 - k * .065); M.extrude(o, V(0, 0, z), RIGHT, UP, d, .012, .5 + .04 * k, [i], mat=SHELL, wear=.7, back=False); e = i[2:]; M.sweep(np.stack([V(x, y, z + d / 2 + .004) for x, y in e]), SQ * (.026, .022), ups=FORE, tone=.62, mat=TRIM, wear=.7)
        if not LITE:
            c = e * (1 + .042 / (w / 2)) + (0, .012); q = np.concatenate(([0], np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1)))); m = int(q[-1] / .050)
            for j in range(m):
                if j % 5 < 4: s = (j + .5) / m * q[-1]; lamp(M, V(np.interp(s, q, c[:, 0]), np.interp(s, q, c[:, 1]), z + d / 2), FORE, .0125)
    # the shutter: leaves of bronze that closed like an eye, most of them stuck part way
    [M.box(V(0, 0, -.44), (1.5, 2.0, .10), .004, .1, mat=GLASS) for _ in (0,) if not M.torn]; n = 9 if not LITE else 5; open_ = R.uniform(.0, .35)
    for s in (1, -1):
        for j in range(n): x0 = s * (.02 + open_ + j * .060); M.beam(V(x0 + s * .03, -.82, -.40 + j * .013), V(x0 + s * .03, .90 - .9 * (abs(x0) / .75) ** 3, -.40 + j * .013), .066, .012, .003, .5 + .05 * (j % 3), up=FORE, mat=TRIM, wear=.7)
    for y, z, w in ((-.42, .02, 1.20), (-.06, -.14, 1.06), (.30, -.14, 1.02)):      # galleries on both cheeks, and across the back
        for s in (1, -1): gallery(M, s * w / 2 - .20 if s > 0 else -w / 2 - .02, s * w / 2 + .02 if s > 0 else -w / 2 + .20, y, z + .10, .12, niches=True)
    gallery(M, -.56, .56, .12, -.30, .10)
    # floor, steps, keel trough and its rollers, two clamp arms
    M.box(V(0, -.86, .30), (1.66, .10, 1.2), .012, .56, mat=SHELL, wear=.8); M.box(V(0, -.80, .34), (.34, .05, 1.1), .006, .35, mat=STEEL)
    for z in np.linspace(-.1, .8, 7 if not LITE else 3): M.lathe(V(-.15, -.765, z), V(.15, -.765, z), [(0, .02), None, (0, .035), (.45, .026), (.55, .026), (1, .035), None, (1, .02)], 12, .55, mat=TRIM, wear=1.)
    if not LITE:
        for s in (1, -1):
            for j in range(9): M.box(V(s * .70, -.80 + j * .014, .70 - j * .020), (.12, .015, .021), .001, .55, mat=SHELL)
    for s in (1, -1):
        A = V(s * .60, -.80, .52); q = np.array([(0, 0), (.02, .16), (-.03, .34), (-.13, .47), (-.27, .53)]) * (s, 1); p = smooth_path([A + V(x, y, .02 * i) for i, (x, y) in enumerate(q)], 14 if not LITE else 9); u = unit(np.gradient(p, axis=0)); M.sweep(p, RIB * (.09, .10), ups=np.stack([np.cross(FORE, k) * -s for k in u]), scale=np.linspace(1.25, .6, len(p)), tone=.5, mat=TRIM, wear=.9); M.box(p[-1] + V(-s * .03, -.035, 0), (.10, .04, .17), .008, .5, up=V(s * .4, 1, 0), mat=STEEL, wear=1.); M.knuckle(A, FORE, .085, .2)
    # carved strips on the piers between berths
    M.grp = 'w'; M.plate(Surf(lambda x, y: np.stack((x, y, 0 * x + .665), -1), lambda x, y: np.stack((x, y, 0 * x - 9), -1), .01, False), np.linspace(-hw + .035, -.86, 3), np.linspace(-.72, .92, 8), .012, .005, 0, .54, mat=SHELL, sink=.02, wear=.5); M.plate(Surf(lambda x, y: np.stack((x, y, 0 * x + .665), -1), lambda x, y: np.stack((x, y, 0 * x - 9), -1), .01, False), np.linspace(.86, hw - .035, 3), np.linspace(-.72, .92, 8), .012, .005, 0, .54, mat=SHELL, sink=.02, wear=.5); M.grp = 'a'
    pylon(M, hw, .72, 1.30, 1.25 + .5 * (kind % 2)); finger(M, hw, L); M.xf = None


@steady
def terrace(M):
    """Deck above the berths and the promenade below them."""
    R = M.rng; wallband(M, .95, 1.17, .95, 1.33, h=.02, n=4, bevel=.01)
    D = Surf(lambda a, t: P3(a, -.10 + 1.08 * t, 1.33 + 0 * t), lambda a, t: P3(a, -.10 + 1.08 * t, -9. + 0 * t), .002, False); U = Surf(lambda a, t: P3(a, .5 + .47 * t, 1.17 + 0 * t), lambda a, t: P3(a, .5 + .47 * t, 9. + 0 * t), .002, False)
    for p, q in zip(np.linspace(-STEP / 2, STEP / 2, 9), np.linspace(-STEP / 2, STEP / 2, 9)[1:]):
        for t0, t1 in ((0, .36), (.36, .72), (.72, 1.)): M.plate(D, np.linspace(p, q, 4 if not LITE else 2), np.linspace(t0, t1, 3 if not LITE else 2), .010, .005, .012, R.uniform(.45, .62), mat=SHELL, sink=.03, wear=.8)
    M.plate(U, np.linspace(-STEP / 2, STEP / 2, 14 if not LITE else 5), np.linspace(0, 1, 3), .0, .004, 0, .45, mat=SHELL, sink=.02)
    wallband(M, -.10, 1.30, .02, 1.98, h=.03, n=8, tone=(.44, .6)); wallband(M, .02, 2.02, .30, 2.16, h=.03, n=4)      # upper wall behind the deck
    for y, w in ((1.60, -.03), (1.99, .05), (1.16, .99)): arcrail(M, w, y, SQ * (.035, .035))
    for i in range(8):
        a = -STEP / 2 + STEP * (i + .5) / 8; M.xf = local(a); L = STEP * R0 / 8
        balustrade(M, V(-L / 2, 1.345, .93), V(L / 2, 1.345, .93)); gallery(M, -L / 2, L / 2, 1.64, .10, .11); k = R.random()
        if k < .35: c = V(R.uniform(-.2, .2), 1.34, .45); r = R.uniform(.09, .16); M.lathe(c, c + UP * r * 1.3, [(0, r * 1.1), (.08, r * 1.1), None, (.08, r), (.55, r * .96), (.62, r * 1.06), None, (.62, r * .9), (.85, r * .55), (1, r * .02)], 22, .55, mat=SHELL); M.lathe(c + UP * r * 1.25, c + UP * r * 1.9, [(0, r * .08), (.4, r * .03), (1, .001)], 8, .6, mat=TRIM)
        elif k < .6: c = V(0, 1.34, .40); [M.box(c + V(x, .035, 0), (.05, .07, .22), .005, R.uniform(.45, .6), mat=SHELL) for x in (-.16, -.05, .06, .17)]
        elif k < .8 and not LITE: [M.box(V(-.2 + j * .02, 1.34 + j * .013, .20), (.021, .014, .14), .001, .55, mat=SHELL) for j in range(20)]
        if not LITE:
            for x in np.linspace(-L / 2 + .06, L / 2 - .06, 9): M.lathe(V(x, 1.335, .82), V(x, 1.385, .82), [(0, .013), (.5, .008), None, (.5, .015), (.9, .015), (1, .004)], 8, .6, mat=TRIM)      # mooring bollards
        M.xf = None


@steady
def records(M, dial=False):
    """The wall below the berths: one long register, with a walk in front of it."""
    M.tag = 2; wallband(M, .78, -1.05, .56, -1.86, h=.03, n=4, grp='w', grid=.2, tone=(.50, .58), gap=.03); M.tag = 0; wallband(M, .56, -1.92, .20, -2.24, h=.035, n=4)
    for w, y in ((.80, -1.02), (.57, -1.89)): arcrail(M, w + .02, y, SQ * (.05, .035)); arcrail(M, w + .035, y - .035, SQ * (.018, .018))
    for i in range(8):
        M.xf = local(-STEP / 2 + STEP * (i + .5) / 8); L = STEP * R0 / 8; M.box(V(0, -1.905, .70), (L * .998, .022, .24), .003, .55, mat=SHELL); balustrade(M, V(-L / 2, -1.892, .81), V(L / 2, -1.892, .81)); M.extrude([(0, 0), (.24, 0), (0, -.26)], V(L / 2 - .02, -1.915, .56), FORE, UP, .035, .004, .55, mat=TRIM)
        if not LITE:
            for x in (-L / 4, L / 4): M.lathe(V(x, -1.89, .79), V(x, -1.70, .79), [(0, .010), (.8, .005), None, (.8, .016), (1, .010), None, (1, 0)], 8, .6, mat=TRIM)      # reading lamps, out
        M.xf = None
    for i in range(5): M.xf = local(-STEP / 2 + STEP * i / 4); M.beam(V(0, -1.86, .60), V(0, -1.06, .82), .07, .05, .008, .55, up=FORE, mat=SHELL) if 0 < i < 4 else None; M.xf = None


@steady
def hall(M):
    """The record hall front: the whole height of the berth tier carved, with the harbour dial in the middle of it."""
    M.tag = 2; wallband(M, .50, -.98, .50, 1.16, h=.03, n=4, grp='w', grid=.2, tone=(.50, .58), gap=.02); M.tag = 0
    for i in range(9):
        if i in (3, 4, 5): continue
        a = -STEP / 2 + STEP * i / 8; M.xf = local(a); M.extrude([(-.10, 0), (.10, 0), (.075, .10), (.075, 1.96), (.10, 2.10), (-.10, 2.10), (-.075, 1.96), (-.075, .10)], V(0, -.98, .60), RIGHT, UP, .16, .014, .55, mat=SHELL, wear=.8)
        if not LITE: [lamp(M, V(0, -.55 + j * .06 + (j // 4) * .10, .68), FORE, .015) for j in range(16)]
        M.xf = None
    for i in range(8):
        if i in (3, 4): continue
        M.xf = local(-STEP / 2 + STEP * (i + .5) / 8); L = STEP * R0 / 8
        for y in (-.55, -.08, .39, .86): gallery(M, -L / 2 + .06, L / 2 - .06, y, .68, .13, niches=False)
        M.ladder(V(L / 2 - .12, -.55, .555), V(L / 2 - .12, .86, .555), FORE, .035, .003, .024); M.xf = None
    M.xf = local(0.); r = 1.0; c = V(0, .09, .56); M.lathe(c - FORE * .02, c + FORE * .22, [(0, r * 1.06), (.55, r * 1.05), (.8, r * 1.0), None, (.8, r * .965), (.3, r * .955), None, (.3, 0)], 90, .54, mat=SHELL, wear=.7); z = .56 + .055
    for f, lamps in zip(MOTIF['rings'], (72, 54, 36)):
        q = r * f * .90; a = np.linspace(0, TAU, 91)[:-1]
        for s in (-1, 1): M.sweep(np.stack((c[0] + np.cos(a) * (q + s * .030), c[1] + np.sin(a) * (q + s * .030), 0 * a + z + .02), 1), SQ * (.014, .05), ups=FORE, closed=True, tone=.62, mat=TRIM)
        for k in range(lamps if not LITE else 0): g, m = divmod(k, 4); b = TAU * (g + .14 + m * .24) / (lamps / 4); lamp(M, V(c[0] + math.cos(b) * q, c[1] + math.sin(b) * q, z), FORE, .017)
    for k in range(9): b = TAU * (k + .5) / 9; e = V(math.cos(b), math.sin(b), 0); t = np.linspace(.12, .93, 12); M.sweep(np.stack([V(c[0], c[1], z + .015 + .05 * math.sin(math.pi * q)) + e * r * q for q in t]), RIB * (.045, .05), ups=FORE, scale=np.linspace(1.3, .7, 12), tone=.55, mat=SHELL)
    M.lathe(V(c[0], c[1], z - .02), V(c[0], c[1], z + .20), [(0, .15), (.3, .14), None, (.3, .10), (.7, .085), (.9, .05), (1, .004)], 32, .6, mat=TRIM); gallery(M, -1.05, 1.05, -.98 + .02, .92, .30, niches=False); M.xf = None
    for i in (-2, 2): M.xf = local(BAY * i * .98); pylon(M, 0, .72, 1.30, 1.7); M.xf = None


def shards(M, S, n, spots, spread=.8):
    """Pieces of the shell that never went anywhere: torn sheets with their curve still in them, and rubble between."""
    R = M.rng; N0 = np.random.RandomState(n)
    for k in range(9):
        R.seed(f'{M.seed0}.sheet{k}'); a, w, y, dr = spots[k % len(spots)]; na, nb = (13, 10) if not LITE else (6, 4); a0, t0 = R.uniform(-.05, .02), R.choice((.4, 2.6, 4.7, 7.2, 8.9)); L = R.uniform(.35, 1.1); A, B = np.meshgrid(np.linspace(-1, 1, na), np.linspace(-1, 1, nb), indexing='ij'); an = [R.uniform(0, TAU) for _ in range(5)]; mk = np.max([A * math.cos(u) + B * math.sin(u) - R.uniform(.25, .95) for u in an], 0) < 0
        c = S(a0 + L / R0 / 2, t0 + L * .55)[0]; to = P3(np.array(a + R.gauss(0, .010)), w + dr * abs(R.gauss(.2, spread * .7)), y + R.gauss(0, spread * .6)); M.plate(S, np.linspace(a0, a0 + L / R0, na + 1), np.linspace(t0, t0 + L * 1.1, nb + 1), .055, .010, 0, R.uniform(.44, .6), mask=mk, sink=.03, mat=SHELL, wear=.9, xf=(rotm(unit(V(R.gauss(0, 1), R.gauss(0, 1), R.gauss(0, 1))), R.uniform(20, 160)), to - c), soften=1, back=True)
    for k in range(n):
        R.seed(f'{M.seed0}.{k}'); a, w, y, dr = R.choice(spots); s = .018 + .17 * R.random() ** 3.2
        if LITE and s < .06: continue
        M.chunk(P3(np.array(a + R.gauss(0, .013)), w + abs(R.gauss(0, spread)) * dr, y + R.gauss(0, spread * .7)), s, SHELL if R.random() < .88 else TRIM, R.uniform(.42, .6), 10 if s < .05 else 18)


def finish(M, name, rays=26):
    """Occlusion takes the neighbours in, so the joints do not show."""
    v, _, _, t, *_ = M.flat()
    if not LITE:
        for s in (1, -1):
            if name == 'QuayEnd' and s > 0: continue
            c, z = math.cos(STEP * s), math.sin(STEP * s); w = np.stack((v[:, 0] * c - v[:, 2] * z, v[:, 1], v[:, 0] * z + v[:, 2] * c), 1); a = np.arctan2(w[:, 2], w[:, 0]) * s; k = (a[t] < STEP / 2 + .03).all(1); M.near.append((w, t[k]))
    M.stain(lambda P, N: smoothstep(.05, .6, fbm(P * (1, .35, 1), 1.1, 5, 7)) * .55 * smoothstep(.4, -.3, N[:, 1]), 'soot'); M.stain(lambda P, N: fbm(P, .7, 4, 8) * .22, 'tone', 'add', frm=(SHELL,)); M.save(name, rays=rays, reach=1.3)


def segment(name, seed, kinds, wound=None, dial=False):
    M = Rig(seed); M.seed0 = seed; M.torn = wound is not None; S = spine(M, inner=wound is not None); terrace(M); records(M)
    if dial: hall(M)
    else:
        for i, (k, L) in enumerate(kinds): bay(M, -STEP / 2 + BAY * (i + .5), k, L)
    if wound:
        f, spots, n = wound; O = lambda P: CORE(P); M.carve(f, .05, O, frm=(SHELL,), fine=.20, mat=SHELL, tone=.40, wear=.9); M.carve(lambda P, N: f(P, N) + .16, 0, None, frm=(TRIM, GLASS), fine=.16); M.carve(lambda P, N: f(P, N) + .20 + .25 * fbm(P, 3.1, 3, 99), 0, None, frm=(STEEL,), fine=.14); shards(M, S, n, spots)
        for a, w, y, _ in spots: M.scorch.append((P3(np.array(a), w, y), .75))
    finish(M, name)


def quay():
    rough = lambda P, k, s: k * (.75 * fbm(P, .9, 4, s) + .35 * fbm(P, 3.3, 4, s + 9))
    segment('QuayBerths', 501, ((0, 3.1), (1, 4.3), (0, 2.7), (1, 3.8)))
    def torn(P, N): a = angle(P) * R0; d = np.sqrt(((a - .55) / 2.0) ** 2 + ((width(P) - 1.0) / 1.9) ** 2 + ((P[:, 1] - .55) / 1.75) ** 2) - 1; e = np.sqrt(((a + 2.7) / .8) ** 2 + ((width(P) + 1.1) / .6) ** 2 + ((P[:, 1] + 1.0) / .75) ** 2) - 1; g = np.sqrt(((a - 2.1) / .35) ** 2 + ((width(P) - 2.9) / .5) ** 2 + ((P[:, 1] + 1.1) / .5) ** 2) - 1; return np.minimum(np.minimum(d * 1.5, e * .7), g * .4) + rough(P, .8, 61)
    segment('QuayBroken', 502, ((1, 3.6), (0, 4.0), (1, 2.6), (0, 3.2)), (torn, [(.012, 1.0, .5, 1.), (.02, .6, 1.4, 1.), (-.01, 1.2, -.2, 1.), (-.056, -1.4, -1., -1.), (.044, 2.9, -1.1, 1.)], 120))
    def stop(P, N): return (-.7 - angle(P) * R0) * .9 + rough(P, 1.5, 71) + .5 * np.clip(P[:, 1], -2, 2) * .5
    segment('QuayEnd', 503, ((0, 3.4), (1, 2.9), (0, 3.6), (1, 3.)), (stop, [(.005, 0., 1.2, 1.), (.015, -.6, .3, -1.), (.005, .5, -1.1, 1.), (-.005, 0., -1.8, -1.)], 170))
    segment('QuayRecordHall', 504, (), dial=True)
