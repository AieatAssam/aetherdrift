"""The Quiet Choir. Three hulls that want to be mistaken for nothing: narrow, wound in cloth, bound with cord.
No lamp, no window lit, no drive bell. Where engines were there is a sewn cap. One unit is about twenty metres.
  ChoirTaper  a spindle wound in one long bandage, edge over edge, from the hood to the tail
  ChoirVeil   a hull under a single great shroud, gathered at the shoulders and hanging loose behind
  ChoirReed   three thin hulls lashed together like reeds, wrapped where they touch
  ChoirRopes  the moorings of the Still; its sockets hold the place of all eleven hulls
Groups: a = hulls, spars and fittings, b = cloth and cord."""
from kit2 import *
from vesper import core, rib
SLIM = [(0, 1), (.42, .74), (.80, .30), (1, -.05), (.72, -.52), (.30, -.86), (0, -1), (-.30, -.86), (-.72, -.52), (-1, -.05), (-.80, .30), (-.42, .74)]


def cord(M, pts, r, **kw): M.rope(pts, r, **{**dict(tone=.42, mat=CLOTH), **kw})


@steady
def lashing(M, S, z, turns, r, m, lift=.0, tone=.42):
    """Cord wound round a hull a few times, with the hitch and its loose end."""
    ph = M.rng.uniform(0, m); n = int(26 * turns) if not LITE else int(12 * turns); t = np.linspace(0, turns, n); P, N = S(z + (t - turns / 2) * r * 2.05, (ph + t * m) % m); N = unit(N); cord(M, P + N * (r + lift), r, tone=tone, lay=4.)
    p, q = P[-1] + N[-1] * (r * 2.4 + lift), N[-1]; f = unit(np.gradient(P, axis=0)[-1])
    if not LITE: a = np.linspace(0, TAU * 1.1, 14); M.pipe(np.stack([p + (f * math.cos(x) + FORE * math.sin(x)) * r * 1.9 + q * r * .5 * math.sin(x * 2) for x in a]), r, 7, tone=tone, mat=CLOTH)
    L = r * M.rng.uniform(14, 26); s = np.linspace(0, 1, 10); w = unit(q * .7 - FORE * .9 + f * M.rng.uniform(-.5, .5)); M.pipe(np.stack([p + w * L * x + f * math.sin(x * 4) * r * 2.2 + q * r * 2 * math.sin(x * 3) for x in s]), r * .85, 7, tone=tone, mat=CLOTH)


@steady
def bell(M, p, s, up=UP):
    """A ship's bell with its clapper tied up in cloth."""
    up = unit(np.asarray(up, float)); q = p - up * s * 1.35; k0 = M.grp; M.grp = 'a'; M.lathe(q, q + up * s, [(0, s * .52), (.06, s * .50), (.25, s * .37), (.7, s * .28), (.92, s * .19), (1, s * .05)], 22, .6, mat=TRIM, wear=.8)
    if not LITE: k = len(M.n); M.lathe(q, q + up * s * .8, [(0, s * .48), (.3, s * .30), (1, s * .16)], 18, .3, mat=TRIM); M.n[k] = -M.n[k]; M.t[k] = M.t[k][:, [0, 2, 1]]
    M.pipe(np.stack([q + up * s * .95, p]), s * .05, 6, tone=.5, mat=TRIM); M.grp = 'b'; M.lathe(q - up * s * .22, q + up * s * .30, [(0, s * .02), (.12, s * .15), (.4, s * .20), (.7, s * .12), (.8, s * .08), (1, s * .14)], 12, .55, mat=CLOTH); M.grp = k0


@steady
def winding(M, S, z0, z1, m, width, over=.30, lift=.012, seed=0, nv=46, thick=.007, rough=0.):
    """One long strip of cloth wound round and round, each turn lying over the last. Puckers run with the pull."""
    pitch = width * (1 - over); turns = (z1 - z0) / pitch; nb = 3 if LITE else 1; rows = 7 if not LITE else 3
    def cloth(t, w):                                       # t: turns so far, w: 0 trailing edge .. 1 leading edge
        uneven = noise3(np.stack((t * .83, 0 * t, 0 * t + seed), -1), seed + 21) * rough; z = z0 + (t + .55 * uneven) * pitch + w * width * (1 + .55 * noise3(np.stack((t * .61, 0 * t + 3, 0 * t), -1), seed + 22) * rough) + np.sin(t * TAU + seed) * width * .16 * rough; v = (t * m + 3.) % m; P, _ = S(np.clip(z, z0 - .5, z1 + .5), v); a = t * TAU; q = np.stack((np.cos(a) * 1.3, np.sin(a) * 1.3, z * 2.2), -1)
        pull = np.sin(w * 13 + 5 * noise3(q * 1.3, seed) + t * 1.7) * .5 + noise3(np.stack((np.cos(a) * 2.2, np.sin(a) * 2.2, z * 19), -1), seed + 4) * .9; slack = noise3(q * 1.1, seed + 8); edge = np.maximum(0, .16 - np.minimum(w, 1 - w)) / .16
        h = lift + (1 - w) * thick * 2.6 + pull * width * .030 * (.6 + .6 * slack) + np.maximum(slack - .15, 0) * width * .16 * np.sin(math.pi * np.clip(w, 0, 1)) - edge ** 2 * thick * .8; O = unit(np.stack((P[..., 0] - S.cx, P[..., 1], 0 * z), -1)); return P + O * h[..., None]
    F = Surf(cloth, lambda t, w: np.stack((0 * t + S.cx, 0 * t, z0 + t * pitch + w * width), -1), .004, False); t = 0.
    while t < turns - .02: e = min(t + .5, turns); n = max(3, int(nv * (e - t)) // nb); M.plate(F, np.linspace(t, e + .004, n + 1), np.linspace(0, 1, rows + 1), thick, .003, 0, .5, sink=.006, mat=SHELL, wear=.0); t = e


def strip_tone(M, seed, stains=.5):
    """Undyed cloth is never one colour: washed panels, tide marks, smoke from years ago."""
    M.stain(lambda P, N: .5 + fbm(P * (1, 1, .7), 2.1, 4, seed) * .55, 'tone', 'set', frm=(SHELL,), grp='b'); M.stain(lambda P, N: smoothstep(.10, .60, fbm(P * (1, 1, .45), 1.5, 5, seed + 5)) * stains, 'soot'); M.stain(lambda P, N: smoothstep(.02, .0, np.abs(fbm(P, 1.7, 4, seed + 9) - .22)) * .35, 'soot', grp='b')


def slim(st, prof=SLIM, bulge=.05, dx=0.): S = hull(prof, st, bulge, dx); S.cx = dx; return S


@steady
def ringbolt(M, p, n, r):
    n, x, y = frame(n); a = np.linspace(0, TAU, 17)[:-1]; M.lathe(p - n * r * .3, p + n * r * .35, [(0, r * .7), (.4, r * .7), None, (.4, r * .3), (1, r * .3), None, (1, 0)], 12, .5, mat=TRIM, wear=1.); M.sweep(np.stack([p + n * r * 1.1 + (y * math.cos(q) + n * math.sin(q)) * r * .85 for q in a]), np.array([(math.cos(b), math.sin(b)) for b in np.linspace(0, TAU, 8, endpoint=False)]) * r * .20, ups=x, closed=True, smooth=True, tone=.55, mat=TRIM, wear=.8)


@steady
def furled(M, P, r, seed):
    """A sail rolled on its yard and tied down, bulging between the ties."""
    n = len(P); k = 7; nn = n * 4; s = np.linspace(0, n - 1, nn); Q = np.stack([np.interp(s, np.arange(n), P[:, i]) for i in range(3)], 1); t = np.linspace(0, 1, nn); d = unit(np.gradient(Q, axis=0)); e = unit(np.cross(d, UP)); u = np.cross(e, d); rad = r * (.50 + .62 * np.abs(np.sin(t * math.pi * k)) ** .45) * (1.15 - .55 * t); J = np.arange(nn)
    def F(a, b): i = np.clip(a, 0, 1) * (nn - 1); g = lambda A: np.stack([np.interp(i, J, A[:, j]) for j in range(3)], -1); w = np.interp(i, J, rad); f = 1 + .13 * np.sin(b * 5 + 6 * noise3(np.stack((a * 14, b * .5, 0 * a), -1), seed)) + .10 * noise3(np.stack((a * 30, np.cos(b), np.sin(b)), -1), seed); return g(Q) + (g(e) * np.cos(b)[..., None] + g(u) * (np.sin(b) * 1.15)[..., None]) * (w * f)[..., None]
    S = Surf(F, lambda a, b: np.stack([np.interp(np.clip(a, 0, 1) * (nn - 1), J, Q[:, j]) for j in range(3)], -1), .004, False); M.plate(S, np.linspace(0, 1, 64 if not LITE else 18), np.linspace(0, TAU, 15 if not LITE else 8), 0, 0, 0, .5, sink=0, mat=SHELL, wear=0)
    if LITE: return
    for i in range(k + 1): j = min(int(i / k * (nn - 1)), nn - 1); a = np.linspace(0, TAU * 2.05, 20); M.pipe(np.stack([Q[j] + d[j] * (x / TAU - 1) * .014 + (e[j] * math.cos(x) + u[j] * math.sin(x) * 1.15) * rad[j] * 1.10 for x in a]), .0055, 6, tone=.4, mat=CLOTH)


@steady
def tail(M, p, r, L, seed, d=-FORE, n=22, m=30):
    """Loose end of the wrapping, twisted and left to trail."""
    drift = lambda t: np.stack((.10 * np.sin(t * 4. + seed), .06 * np.sin(t * 5.5 + seed) - .02 * t, 0 * t), -1) * L - np.array((.10 * math.sin(seed), .06 * math.sin(seed), 0)) * L; d, X, Y = frame(d)
    def F(a, b): t = a; w = r * (1 - .1 * t) * (.45 + .75 * np.abs(t - .06) ** .6); f = .55 * np.sin(b * 3 + t * 6 + seed) + .30 * np.sin(b * 5 - t * 9 + 1); rr = w * (1 + f * np.minimum(t * 3, 1)); return p + d * (L * t + .05 * L * np.sin(b * 4) * t ** 3)[..., None] + drift(t) + X * (np.cos(b + t * 1.5) * rr)[..., None] + Y * (np.sin(b + t * 1.5) * rr * .8)[..., None]
    S = Surf(F, lambda a, b: p + d * (L * a)[..., None] + drift(a), .004, False); M.plate(S, np.linspace(.0, 1, n if not LITE else 9), np.linspace(0, TAU, m if not LITE else 13), 0, .002, 0, .5, sink=.004, mat=SHELL, wear=0, back=not LITE)


def taper():
    M = Rig(401); m = 12; st = [(-3.4, .05, .06, .06, .02), (-2.7, .17, .20, .20, 0), (-1.2, .31, .37, .36, 0), (.4, .33, .40, .37, 0), (1.9, .22, .27, .25, 0), (3.2, .085, .11, .10, 0), (4.3, .012, .014, .014, 0)]; S = slim(st)
    core(M, SLIM, st, -3.4, 4.3, .97, 40)
    # bare hull forward: long dark strakes, clinker-laid
    M.armour(S, [1.55, 2.15, 2.8, 3.4, 4.0], list(range(13)), h=(.007, .013), gap=.005, bevel=.004, grid=.08, split=.12, notch=.05, tone=(.40, .60), odd=.0)
    for z, k in ((1.62, 1.15), (2.62, 1.), (3.38, .8)): rib(M, S, z, .02, 11.98, .030 * k, .036 * k, 44, .008, TRIM, .5)
    M.lathe(V(0, 0, 4.26), V(0, 0, 5.05), [(0, .022), (.1, .026), (.18, .012), (1, .002)], 14, .5, mat=TRIM)
    for s in (1, -1):                                      # shuttered lights along the bow: every one closed
        for z in np.linspace(1.80, 2.52, 7): p, n = S(z, 3.0 if s > 0 else 9.0); f = S(z + .01, 3.0 if s > 0 else 9.)[0] - p; M.box(p + n * .010, (.030, .014, .062), .003, .45, fwd=f, up=n, mat=TRIM, wear=1.); M.box(p + n * .017, (.020, .008, .050), .002, .35, fwd=f, up=n, mat=STEEL)
    M.grp = 'b'; winding(M, S, -3.32, 1.50, m, .44, .34, .016, seed=11); winding(M, S, -.55, .55, m, .30, .15, .052, seed=23, nv=42)      # and a second, looser wrap at the waist
    for z, t, r in ((1.44, 4, .013), (.62, 3, .012), (-.62, 3, .012), (-1.75, 4, .012), (-2.75, 4, .011), (-3.18, 5, .010)): lashing(M, S, z, t, r, m, .032)
    tail(M, V(0, .02, -3.34), .075, .80, 5)
    z = np.linspace(-2.6, 1.5, 46); p, n = S(z, np.full(46, 6.0)); sag = .055 * np.abs(np.sin((z + 2.6) * math.pi / .82)) ** .8; cord(M, p + n * (.075 + sag)[:, None], .011)      # keel rope, and bells along it
    for q in np.arange(-2.19, 1.4, .82): p, n = S(q, 6.); bell(M, p - UP * .135, .095)
    M.grp = 'a'; ringbolt(M, S(2.62, 0.02)[0] + UP * .02, UP, .05); ringbolt(M, S(-2.75, .02)[0] + UP * .06, UP, .045)
    for s in (1, -1):                                      # swept yards, sails furled and tied: nothing is set
        a = V(s * .26, .10, -.95); b = V(s * 1.12, .52, -2.35); t = np.linspace(0, 1, 26)[:, None]; P = a + (b - a) * t + V(s * .10, -.10, 0) * np.sin(t * math.pi); M.grp = 'a'; M.pipe(P, .020, 10, tone=.5, mat=TRIM, scale=np.linspace(1.3, .5, 26)); M.grp = 'b'; furled(M, P[3:-2] + V(0, -.050, 0), .062, 31 + s)
        M.pipe(np.stack([S(-.2, .2)[0], P[13]]), .005, 6, tone=.4, mat=CLOTH); M.pipe(np.stack([S(-2.9, .2)[0], P[22]]), .005, 6, tone=.4, mat=CLOTH)
    M.stain(lambda P, N: fbm(P * (1, 1, .3), 2., 4, 44) * .2, 'tone', 'add', grp='a'); strip_tone(M, 17); M.save('ChoirTaper', rays=36, reach=.8)


def veil():
    M = Rig(402); m = 12; st = [(-2.6, .13, .15, .13, 0), (-1.9, .30, .32, .26, 0), (-.4, .34, .38, .30, 0), (1.0, .23, .27, .21, 0), (2.3, .085, .10, .085, -.02), (3.1, .02, .022, .022, -.03)]; S = slim(st); core(M, SLIM, st, -2.6, 3.1, .95, 30)
    M.armour(S, [-2.55, -2.0, -1.4, -.8, -.2, .4, 1.0, 1.6, 2.2, 2.8], list(range(13)), h=(.006, .012), gap=.005, bevel=.004, grid=.12, split=.08, notch=.05, tone=(.40, .60), odd=0, missing=lambda z, v: 1. if (z < .9 and (v < 3 or v > 9)) else 0.)      # nobody will ever see under the ridge
    for z in (-1.9, -.7, .5, 1.55, 2.3): rib(M, S, z, .02, 11.98, .026, .034, 44, .006, TRIM)
    for z in np.arange(-2.2, 1.2, .17): v = np.linspace(4.3, 7.7, 12 if not LITE else 6); p, n = S(np.full(len(v), z), v); M.sweep(p + n * .010, RIB * (.016, .024), ups=n, tone=.5, mat=TRIM, wear=.7)      # frames showing under the hem, like the ribs of a boat
    # shroud: hangs from a ridge spar and shoulder yards, gathered into the hood, open behind
    z0, z1 = -3.55, 1.72; ridge = curve([z0, -2.6, -1.2, .3, 1.1, z1], [.46, .60, .66, .52, .40, .22]); span = curve([z0, -2.6, -1.2, .3, 1.1, z1], [.66, .80, .74, .52, .36, .17]); drop = curve([z0, -2.6, -1.2, .3, 1.1, z1], [.98, .80, .60, .38, .24, .09])
    def shroud(z, b):                                      # b: -1 port hem, 0 ridge, 1 starboard hem
        a = np.abs(b); s = np.sign(b); u = np.clip((z1 - z) / (z1 - z0), 0, 1.02); k = np.clip(a / .42, 0, 1); x = np.where(a < .42, span(z) * .62 * np.sin(k * math.pi / 2) ** .9, span(z) * (.62 + .38 * (1 - np.exp(-(a - .42) * 4.5)))); y = np.where(a < .42, ridge(z) - .13 * (ridge(z) + .3) * k ** 2.2, ridge(z) * .87 - .039 - drop(z) * (np.maximum(a - .42, 0) / .58) ** .96)
        pl = np.clip((a - .30) / .5, 0, 1); q = z * 5.2 + 1.5 * noise3(np.stack((z * .9, s * 3, 0 * z), -1), 5) + (a - .42) * 1.1 * noise3(np.stack((z * 1.6, s * 7, a), -1), 6); fold = (np.sin(q * 2.0) * .60 + np.sin(q * 3.7 + 1.) * .34 + np.sin(q * 6.1 + a * 3) * .16) * pl ** 1.15 * .105 * (.5 + .8 * u)
        sag = -.075 * np.sin(np.clip(k, 0, 1) * math.pi) * np.abs(np.sin((z - z0) * math.pi / .88)) ** .7 * (a < .42); wr = .012 * noise3(np.stack((z * 7, b * 9, 0 * z), -1), 8) * (.3 + pl); x = x + fold + wr; hem = .16 * np.sin(z * 3.1 + s) * pl ** 3 + .06 * np.sin(z * 9.) * pl ** 5
        return np.stack((s * x, y + sag + hem + wr, z + .10 * pl * np.sin(q * 1.3) * u - .22 * u ** 4 * pl), -1)
    C = Surf(shroud, lambda z, b: np.stack((0 * z, 0 * z - .25, z), -1), .006, False); M.grp = 'b'; M.tag = 3; cuts = np.linspace(z0, z1, 7); nz, nb = (18, 58) if not LITE else (7, 24)
    for a, b in zip(cuts, cuts[1:]): M.plate(C, np.linspace(a, b + (.0 if b == z1 else .0005), nz + 1), np.linspace(-1, 1, nb + 1), .008, .003, 0, .5, sink=.004, mat=SHELL, wear=0, back=True)
    M.tag = 0
    for e in (-1, 1): z = np.linspace(z0 + .02, z1 - .02, 150 if not LITE else 50); p, n = C(z, np.full(len(z), e * .996)); M.pipe(p, .009, 6, tone=.35, mat=CLOTH)     # weighted hem
    for e in (-1, 1):
        for z in np.arange(z0 + .15, z1 - .5, .31): p, n = C(z, e * .996); M.lathe(p - UP * .005, p - UP * .10, [(0, .003), (.3, .012), (.8, .019), (1, .006)], 9, .5, mat=STEEL)
    M.pipe(C(np.full(120, z0 + .004), np.linspace(-1, 1, 120))[0], .009, 6, tone=.35, mat=CLOTH)
    M.grp = 'a'; z = np.linspace(z0 - .12, 1.1, 30); M.pipe(np.stack((0 * z, ridge(z) - .022, z), 1), .020, 10, tone=.5, mat=TRIM)
    for z in (-3.1, -2.2, -1.32, -.44, .44):               # masts and yards that carry it
        s = S(max(z, -2.55), 0.02)[0]; M.beam(V(0, s[1] - .02, max(z, -2.5)), V(0, ridge(z) - .02, z), .034, .034, .003, .5, mat=TRIM, wear=1.); y = C(z, .42)[0]; x = np.linspace(-1, 1, 13); M.pipe(np.stack((x * (y[0] - .012), (ridge(z) - .03) + (y[1] - ridge(z) + .012) * np.abs(x) ** 2.2, 0 * x + z), 1), .013, 8, tone=.5, mat=TRIM)
        for e in (1, -1): M.beam(V(0, (s[1] + ridge(z)) / 2 - .05, z), V(e * y[0] * .72, y[1] + .06, z), .014, .014, .001, .5, mat=TRIM)
    M.grp = 'b'
    for z in (-2.2, -.44, 1.05): b = np.linspace(-.985, .985, 90 if not LITE else 36); p, n = C(np.full(len(b), z), b); cord(M, p + n * .010, .008, tone=.35)      # bands that bind it to the hull
    lashing(M, S, 1.70, 6, .013, m, .012); lashing(M, S, 2.34, 3, .010, m, .02); lashing(M, S, -2.50, 5, .011, m, .012)
    for e in (1, -1):                                      # guys from the shoulders to the hull
        for z in (-2.2, -.44): p = C(z, e * .42)[0]; M.pipe(np.stack([p, S(z + .55, 3.3 if e > 0 else 8.7)[0]]), .0045, 6, tone=.4, mat=CLOTH)
    for z in (-1.32, .44): bell(M, S(z, 6.)[0] - UP * .01, .10)
    M.grp = 'a'; ringbolt(M, S(2.32, .02)[0] + UP * .03, UP, .04); ringbolt(M, V(0, ridge(-3.6), -3.62), UP, .035); M.lathe(V(0, -.03, 3.08), V(0, -.03, 3.62), [(0, .024), (.12, .028), (.2, .012), (1, .002)], 12, .5, mat=TRIM); M.lathe(V(0, 0, -2.58), V(0, 0, -2.74), [(0, .13), (.5, .12), (1, .05), None, (1, 0)], 24, .4, mat=TRIM)
    # worn through in places: long tears along the folds
    rn = lambda P: .5 * fbm(P * (3.2, 1.4, 1.5), 1.6, 5, 77); M.carve(lambda P, N: .30 - rn(P) - np.where(P[:, 2] < -2.4, .06, 0.), .006, None, tags=[3], fine=.03, mat=CLOTH, tone=.35)
    M.stain(lambda P, N: fbm(P * (1, 1, .3), 2., 4, 54) * .2, 'tone', 'add', grp='a'); strip_tone(M, 27); M.save('ChoirVeil', rays=36, reach=.8)


def reed():
    M = Rig(403); m = 12; hulls = []
    for x, y, z, L, w in ((0, .17, .35, 3.6, .185), (-.19, -.10, -.35, 3.0, .165), (.18, -.13, -.05, 3.3, .150)):
        P12 = prof_ellipse(12, 2.1); st = [(z - L, .02, .02, .02, y), (z - L * .82, w * .62, w * .66, w * .66, y), (z - L * .2, w, w * 1.05, w * 1.05, y), (z + L * .45, w * .74, w * .8, w * .8, y), (z + L * .85, w * .26, w * .28, w * .28, y), (z + L, .008, .008, .008, y)]; S = slim(st, P12, .03, x); hulls.append((S, x, y, z, L, w)); core(M, P12, st, z - L, z + L, .95, 16, x)
        M.armour(S, np.linspace(z - L * .97, z + L * .97, 13), list(range(13)), h=(.005, .010), gap=.004, bevel=.003, grid=.36, split=.11, notch=.0, tone=(.38, .62), odd=0)
        for q in np.linspace(z - L * .7, z + L * .75, 8): rib(M, S, q, .02, 11.98, .020, .026, 22, .006, TRIM)
        M.lathe(V(x, y, z + L * .985), V(x, y, z + L * 1.10), [(0, .014), (.15, .018), (.3, .008), (1, .002)], 10, .5, mat=TRIM); ringbolt(M, S(z + L * .80, .02)[0] + UP * .014, UP, .026)
    # a common skin over all three, for the wraps to follow
    M.grp = 'b'; A = slim([(-3.2, .20, .20, .20, 0), (-1.8, .36, .36, .29, 0), (0, .39, .40, .32, 0), (1.6, .33, .36, .27, 0), (3., .24, .30, .2, .02)], prof_ellipse(12, 2.), .03)
    for a, b, sd in ((-2.35, -1.25, 5), (-.55, .75, 15), (1.35, 2.0, 25)): winding(M, A, a, b, m, .27, .28, .004, seed=sd, nv=24, rough=1.); lashing(M, A, (a if sd != 15 else b) + (.10 if sd != 25 else .32), 3, .013, m, .03)
    lashing(M, A, .10, 5, .015, m, .05); lashing(M, A, -1.9, 3, .013, m, .045)
    for S, x, y, z, L, w in hulls: winding(M, S, z - L * .97, z - L * .60, m, .16, .3, .008, seed=int(L * 10), nv=14, rough=.8); tail(M, V(x, y, z - L * .95), .040, .45, 3, n=18, m=24); lashing(M, S, z + L * .62, 4, .008, m, .006)
    M.grp = 'a'
    for k in range(5):                                     # sounding boards: thin blades hung in the gaps, there to eat noise
        for s in (1, -1): M.extrude([(0, -.42), (.30, -.30), (.36, .16), (0, .34)], V(s * .30, .02, -2.1 + k * .95), unit(V(s, -.10, -.14)), FORE, .012, .003, .45, mat=COAT, wear=.8)
    M.grp = 'b'
    for s in (1, -1): cord(M, np.array([V(s * (.615 + .012 * math.sin(z * 9)), .015, z) for z in np.linspace(-2.45, 2.0, 60)]), .0085)
    for z in (-1.0, 1.05): bell(M, V(0, -.30, z), .085)
    M.stain(lambda P, N: fbm(P * (1, 1, .3), 2., 4, 64) * .2, 'tone', 'add', grp='a'); strip_tone(M, 37); M.save('ChoirReed', rays=36, reach=.7)


# variant, position, yaw, pitch, roll, scale. A loose bundle, all heads one way, as boats lie to a current.
STILL = [(0, (0, 0, 0), 4, -3, 0, 1.12), (1, (-2.35, .55, -1.3), -5, 2, 5, 1.), (2, (2.25, -.55, -.7), 8, -2, -7, 1.02), (0, (4.55, .75, -2.9), -3, 4, 3, .92), (1, (.85, 2.05, -3.5), 6, 3, -3, .96),
         (2, (-4.45, -.65, -3.3), -8, -3, 6, .95), (0, (-1.45, -2.05, -2.7), 3, -5, 2, .98), (1, (3.15, -2.45, -4.5), 9, 0, -4, .9), (2, (-3.05, 2.35, -5.1), -4, 5, 9, .9), (0, (1.15, .15, -6.9), -7, -2, 4, .94), (2, (5.9, -1.35, -6.3), 5, 3, -8, .88)]
BOW = {0: V(0, .15, 2.62), 1: V(0, .12, 2.32), 2: V(.18, .02, 2.65)}; STERN = {0: V(0, .28, -2.75), 1: V(0, .50, -3.62), 2: V(-.19, .06, -2.6)}; MID = {0: V(0, .44, .2), 1: V(0, .64, -.44), 2: V(0, .42, .1)}


def ropes():
    M = Rig(404); R = M.rng
    def at(i, which): k, p, yaw, pitch, roll, s = STILL[i]; return np.array(p, float) + rotm(UP, yaw) @ rotm(RIGHT, pitch) @ rotm(FORE, roll) @ (which[k] * s)      # Unity's order: roll, pitch, yaw
    def line(a, b, slack, r):
        st = R.getstate(); P = line_(a, b, slack, r); R.setstate(st); R.random(); return P
    def line_(a, b, slack, r):                              # weightless rope: a lazy bow in no particular direction, not a sag
        d = b - a; L = np.linalg.norm(d); z = unit(d); u = unit(np.cross(z, unit(V(R.gauss(0, 1), R.gauss(0, 1), R.gauss(0, 1))))); w = np.cross(z, u); t = np.linspace(0, 1, 60 if not LITE else 18); s = slack * L; p = R.uniform(0, 6)
        P = a + d * t[:, None] + u * (s * np.sin(math.pi * t) * (1 + .35 * np.sin(t * 5 + p)))[:, None] + w * (s * .45 * np.sin(TAU * t) * np.sin(math.pi * t))[:, None]; M.rope(P, r, tone=R.uniform(.34, .62), lay=5.)
        for c, dd in ((a, z), (b, -z)) if not LITE else (): x = unit(np.cross(dd, UP)); q = np.linspace(0, TAU * 3, 32); M.pipe(np.stack([c + dd * (.05 + k / TAU * r * 2.1) + (x * math.cos(k) + np.cross(dd, x) * math.sin(k)) * r * 1.7 for k in q]), r * .62, 6, tone=.45, mat=CLOTH)
        return P
    links = [(0, 'b', 1, 'b', .03), (0, 'b', 2, 'b', .05), (0, 'm', 4, 'b', .02), (0, 's', 6, 'b', .06), (1, 's', 4, 'm', .04), (1, 's', 5, 'b', .03), (2, 's', 3, 'b', .02), (2, 's', 7, 'b', .05), (3, 's', 10, 'b', .04), (4, 's', 8, 'b', .03), (4, 's', 9, 'b', .02), (5, 's', 8, 'm', .06), (6, 's', 9, 'b', .04), (7, 's', 10, 'm', .05), (7, 's', 9, 'm', .03), (3, 'm', 4, 's', .07), (6, 'm', 5, 's', .05), (0, 's', 9, 'b', .03), (1, 'm', 8, 'b', .04)]
    P = {'b': BOW, 'm': MID, 's': STERN}
    for i, a, j, b, s in links:
        q = line(at(i, P[a]), at(j, P[b]), s, R.choice((.017, .020, .024)))
        if R.random() < .7:                                # strips of cloth tied along it, so that nothing can hum
            for t in np.linspace(.2, .8, R.randint(2, 5)): c = q[int(t * (len(q) - 1))]; tail(M, c, .024, R.uniform(.16, .34), R.randint(0, 99), d=unit(V(R.gauss(0, .5), -.4 + R.gauss(0, .4), -1)), n=9, m=12)
    for k, p, yaw, pitch, roll, s in STILL: M.sockets.append((f'{k}:{yaw}:{pitch}:{roll}', *map(float, p), float(s)))
    M.stain(lambda P, N: .45 + fbm(P, 1.1, 3, 9) * .5, 'tone', 'set'); M.save('ChoirRopes', rays=16, reach=.3)


def choir(): taper(); veil(); reed(); ropes()
