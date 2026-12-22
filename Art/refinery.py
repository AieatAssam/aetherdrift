"""The Shadow-Refinery. Banked, it is a lump of the cloud: eight petals shut round a still, painted in two earths.
Running, the petals lie open as collectors and four drogue lines hold it in the gas. One unit is about fifteen metres.
Groups: a = the part that never moves, b = petals and arms banked, r = petals, scoops and anchor lines running."""
from kit2 import *
N8 = 8; RAD = curve([0, .22, .5, .78, 1], [1.02, 1.42, 1.52, 1.10, .30]); HGT = curve([0, .22, .5, .78, 1], [-.50, -.22, .22, .70, .93]); HINGE = (1.02, -.50)


def lump(t, a):
    """No two leaves the same size: from any distance the shut plant is a lump, not a machine."""
    e = np.stack((np.cos(a) * 1.1, np.sin(a) * 1.1, 0 * a + 3.3), -1); return 1 + np.sin(np.clip(t, 0, 1) * math.pi) ** .8 * (.17 * noise3(e, 12) + .07 * noise3(np.stack((np.cos(a) * 2.6, np.sin(a) * 2.6, t * 3), -1), 13)), .16 * np.clip(t, 0, 1) * noise3(e + 5, 14)


def shellsurf(k=1.):
    def P(t, a): w, h = lump(t, a); return np.stack((np.cos(a) * RAD(t) * k * w, HGT(t) * k + h, np.sin(a) * RAD(t) * k * w), -1)
    return Surf(P, lambda t, a: np.stack((0 * t, 0 * t, 0 * t), -1), .004, False)


def petal(M, k, tag):
    """One leaf: plated outside, ribbed and veined with pipe inside."""
    a0, a1 = TAU * k / N8 + .012, TAU * (k + 1) / N8 - .012; am = (a0 + a1) / 2; S, I = shellsurf(1.), shellsurf(.94); M.tag = tag; R = M.rng; ts = [0, .2, .4, .6, .8, .985]
    for i in range(5):
        cs = [a0, am, a1] if i < 3 else [a0, a1]
        for p, q in zip(cs, cs[1:]): g = 5 if not LITE else 2; M.plate(S, np.linspace(ts[i], ts[i + 1], g + 1), np.linspace(p, q, g + 2), R.uniform(.016, .030), .007, .010, R.uniform(.42, .60), cut=.25, sink=.03, mat=COAT, wear=.9)
    M.plate(I, np.linspace(.01, .97, 13 if not LITE else 5), np.linspace(a0 + .01, a1 - .01, 9 if not LITE else 4), .0, .004, 0, .35, mat=STEEL, sink=.012); M.plate(I, np.linspace(.01, .97, 13 if not LITE else 5), np.linspace(a0 + .01, a1 - .01, 9 if not LITE else 4), .0, .004, 0, .35, mat=STEEL, sink=.0, back=True)
    for a in np.linspace(a0 + .03, a1 - .03, 4): t = np.linspace(.0, .97, 18 if not LITE else 8); p, n = I(t, np.full(len(t), a)); M.sweep(p - n * .02, RIB * (.030, .070), ups=-n, tone=.5, mat=TRIM if a in (a0 + .03, a1 - .03) else STEEL, wear=.9)
    for t in np.linspace(.12, .88, 7): a = np.linspace(a0 + .04, a1 - .04, 10 if not LITE else 4); p, n = I(np.full(len(a), t), a); M.pipe(p - n * .035, .013, 7, tone=.55, mat=BURNT)
    e = V(math.cos(am), 0, math.sin(am)); x = V(-e[2], 0, e[0]); h = e * HINGE[0] + V(0, HINGE[1], 0)
    for s in (-.26, .26): M.knuckle(h + x * s, x, .055, .16)
    p, n = S(.995, am); M.box(p, (.10, .05, .16), .008, .5, fwd=x, up=n, mat=STEEL, wear=1.); M.tag = 0; return e, x, h


def camo(P, N): return .30 * (fbm(P * (1, 1.6, 1), 1.9, 3, 91)) - .010


def dress(M, grp):
    M.paint(camo, PAINT, .62, frm=(COAT,), grp=grp, fine=.14, wear=.7); M.paint(lambda P, N: .30 * fbm(P * (1, 1.6, 1) + 20, 2.3, 3, 92) - .055, BURNT, .34, frm=(COAT, PAINT), grp=grp, fine=.14); M.paint(lambda P, N: fbm(P + 7, 2.0, 3, 95) - .42, STEEL, .5, frm=(COAT, PAINT), grp=grp, fine=.14)


def body(M):
    R = M.rng; M.grp = 'a'; B = Surf(lambda t, a: np.stack((np.cos(a) * np.interp(t, [0, .5, 1], [.34, .78, 1.0]), -1.02 + .50 * np.clip(t, 0, 2) ** 1.4, np.sin(a) * np.interp(t, [0, .5, 1], [.34, .78, 1.0])), -1), lambda t, a: np.stack((0 * t, 0 * t, 0 * t), -1), .004, False)
    for i, (p, q) in enumerate(((0, .33), (.33, .66), (.66, 1.))):
        n = (8, 12, 16)[i]; o = i * .13
        for k in range(n): M.plate(B, np.linspace(p, q, 4 if not LITE else 2), np.linspace(TAU * k / n + o, TAU * (k + 1) / n + o, 5 if not LITE else 3), R.uniform(.018, .034), .008, .012, R.uniform(.42, .60), cut=.25, sink=.03, mat=COAT, wear=.9)
    M.lathe(V(0, -1.0, 0), V(0, -.50, 0), [(0, .30), (.5, .72), (1, .95), None, (1, .2)], 48, .3, mat=STEEL); M.lathe(V(0, -1.0, 0), V(0, -1.18, 0), [(0, .36), (.3, .36), None, (.3, .28), (1, .24), None, (1, .14), (.4, .12)], 36, .45, mat=STEEL, wear=1.)
    M.greeble(B, 90, (.05, .95), (0, TAU), (.02, .07), (.03, .08), thresh=.55)
    # the still: retort, condenser coils, manifold ring
    M.lathe(V(0, -.55, 0), V(0, .80, 0), [(0, .42), (.06, .46), (.42, .46), (.50, .34), (.62, .30), None, (.62, .36), (.68, .36), None, (.68, .24), (.92, .20), (1, .10)], 48, .5, mat=BURNT, wear=.7)
    for y in np.linspace(-.42, .0, 6): M.lathe(V(0, y - .014, 0), V(0, y + .014, 0), [(0, .45), None, (0, .485), (1, .485), None, (1, .45)], 48, .5, mat=STEEL, wear=.9)
    h = np.linspace(0, 1, 170 if not LITE else 60); M.pipe(np.stack((np.cos(h * TAU * 7) * (.62 + .05 * h), -.42 + .55 * h, np.sin(h * TAU * 7) * (.62 + .05 * h)), 1), .026, 8, tone=.6, mat=TRIM, ups=UP)
    for k in range(8): a = TAU * (k + .5) / 8; e = V(math.cos(a), 0, math.sin(a)); M.beam(e * .62 + V(0, -.5, 0), e * .69 + V(0, .18, 0), .03, .05, .004, .5, up=e, mat=STEEL); M.pipe(smooth_path([e * .86 + V(0, -.48, 0), e * .84 + V(0, -.2, 0), e * .6 + V(0, .27, 0), e * .32 + V(0, .30, 0)], 16), .022, 8, fix=.2, tone=.5, mat=STEEL)
    for k in range(4): a = TAU * k / 4 + .4; e = V(math.cos(a), 0, math.sin(a)); M.tank(e * .82 + V(0, -.46, 0), e * .82 + V(0, -.02, 0), .10, .6, STEEL, 1, n=20)
    a = np.linspace(0, TAU, 49)[:-1]; M.sweep(np.stack((np.cos(a) * 1.0, 0 * a - .49, np.sin(a) * 1.0), 1), np.array([(-.5, -.5), (.5, -.5), (.5, .5), (-.5, .5)]) * (.12, .07), closed=True, tone=.5, mat=STEEL, wear=1.)      # hinge ring
    M.lathe(V(0, .78, 0), V(0, 1.10, 0), [(0, .27), (.15, .30), (.4, .28), None, (.4, .20), (.7, .17), (1, .03)], 32, .5, mat=STEEL, wear=.9)
    for k in range(6): a = TAU * k / 6; e = V(math.cos(a), 0, math.sin(a)); M.beam(e * .19 + V(0, .95, 0), e * .05 + V(0, 1.42, 0), .012, .012, .001, .5, w2=.004, h2=.004, mat=STEEL)
    for k in range(6): a = TAU * k / 6 + .3; e = V(math.cos(a), 0, math.sin(a)); M.box(e * .47 + V(0, -.20 + .02 * k, 0), (.05, .09, .04), .004, .5, .14 if k % 2 else .0, fwd=e, mat=GLASS)      # sight glasses on the retort


def refinery():
    M = Rig(701); M.exclusive = 'br'; R = M.rng; body(M); T = {}
    for g, base in (('b', 100), ('r', 200)):
        M.grp = g; M.rng = random.Random(77)               # the same petals, twice
        for k in range(N8): T[base + k] = petal(M, k, base + k)
    M.rng = R; M.grp = 'b'
    for k in range(4):                                     # banked: scoops and drogues folded flat to the belly
        a = TAU * (k + .5) / 4; e = V(math.cos(a), 0, math.sin(a)); x = V(-e[2], 0, e[0]); M.beam(e * .42 + V(0, -1.05, 0) + x * .06, e * 1.02 + V(0, -.62, 0) + x * .06, .07, .07, .008, .5, up=e, mat=STEEL, wear=1.); M.box(e * .74 + V(0, -.90, 0) - x * .06, (.12, .10, .42), .014, .5, fwd=e + UP * .75, up=UP - e * .75, mat=COAT, wear=1.)
    M.grp = 'r'
    for k in range(4):                                     # running: anchor lines out to drogues, scoops up into the stream
        a = TAU * (k + .5) / 4; e = V(math.cos(a), 0, math.sin(a)); x = V(-e[2], 0, e[0]); p = e * .60 + V(0, -.98, 0); q = e * 1.30 + V(0, -1.36, 0); M.beam(p, q, .08, .10, .008, .5, up=UP, mat=STEEL, wear=1.); M.knuckle(q, x, .07, .12); d = e * 3.6 + V(0, -2.9, 0) + x * .5; L = smooth_path([q, q + (d - q) * .4 + V(0, -.16, 0), q + (d - q) * .75 + x * .1, d], 40); M.rope(L, .014, tone=.45, mat=TRIM)
        z = unit(L[-1] - L[-3]); f, X, Y = frame(z)
        for j in range(8): b = TAU * j / 8; r = X * math.cos(b) + Y * math.sin(b); M.pipe(np.stack([d, d + z * .34 + r * .26]), .005, 5, tone=.5, mat=STEEL)
        D = Surf(lambda t, b, d=d, z=z, X=X, Y=Y: d + z * (.34 + .34 * t - .10 * t * t)[..., None] + (X * np.cos(b)[..., None] + Y * np.sin(b)[..., None]) * (.26 * (1 - .58 * np.clip(t, 0, 2) ** 1.6) * (1 + .05 * np.cos(b * 8)))[..., None], lambda t, b, d=d, z=z: d + z * (.34 + .34 * t)[..., None], .004, False); M.plate(D, np.linspace(0, 1, 9), np.linspace(0, TAU, 41 if not LITE else 17), .004, .002, 0, .5, sink=.003, mat=CLOTH, wear=.2, back=True)
        s0 = e.copy(); c, s = math.cos(.39), math.sin(.39); e2 = V(e[0] * c - e[2] * s, 0, e[0] * s + e[2] * c); pts = [e2 * .30 + V(0, .92, 0), e2 * .62 + V(0, 1.30, 0), e2 * 1.02 + V(0, 1.62, 0)]; M.pipe(smooth_path(pts, 14), .036, 10, fix=.18, tone=.5, mat=STEEL); z = unit(pts[2] - pts[1] + V(0, -.1, 0)); M.lathe(pts[2], pts[2] + z * .34, [(0, .05), (.25, .07), (1, .19), None, (1, .175), (.3, .06)], 26, .5, mat=TRIM, wear=.9); [M.disc(pts[2] + z * (.12 + .06 * j), z, .075 + .035 * j, 20, .4, mat=STEEL, inner=.06 + .035 * j) for j in range(3)]
        M.box(e2 * .455 + V(0, .06, 0), (.045, .05, .05), .004, .5, .0, fwd=e2, mat=STEEL); [M.lathe(e2 * .455 + V(0, y, 0), e2 * .492 + V(0, y, 0), [(0, .030), (.7, .030), (1, .024), None, (1, .017), (.6, .016)], 12, .55, mat=TRIM) for y in (-.08, .06, .20)]; [M.disc(e2 * .484 + V(0, y, 0), e2, .0165, 10, .5, .34, mat=GLASS) for y in (-.08, .06, .20)]
    M.socket('nav', (0, 1.45, 0), .03); M.socket('furnace', (0, .35, 0), .55); dress(M, 'abr')
    for k in range(N8):                                    # open the running set about its hinges, not quite evenly
        e, x, h = T[200 + k]; Q = rotm(np.cross(UP, e), 74 + (6 if k % 2 else -7)); M.move(lambda P: (P - h) @ Q.T + h, tags=[200 + k])
    M.grp = 'r'
    for k in range(N8): e, x, h = T[200 + k]; Q = rotm(np.cross(UP, e), 74 + (6 if k % 2 else -7)); [M.ram(e * .92 + V(0, -.62, 0) + x * s, h + Q @ (shellsurf(.94)(.30, TAU * (k + .5) / N8)[0] - h) + x * s, .024) for s in (-.12, .12)]
    M.stain(lambda P, N: smoothstep(.05, .6, fbm(P, 1.4, 4, 97)) * .5, 'soot'); M.stain(lambda P, N: fbm(P, 2.4, 4, 98) * .2, 'tone', 'add', frm=(COAT, STEEL)); M.save('Refinery', rays=30, reach=.9)
