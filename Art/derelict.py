"""The derelict: a Lamplighter ring, long dead. Nothing here is plated or bolted. Smooth poured shells follow
concentric arcs, parted by channels where light once ran. The hub's dial carries the drawing that Earth
built as the Lantern (MOTIF in lantern.py): three rings, nine spokes, lamps in fours."""
from kit import *
from lantern import MOTIF
from mathutils import noise as mn, Matrix


def derelict():
    M = Model(21); R = M.rng; RAD = 4.2; m = 12.
    wob = lambda x, y, s=1.: np.vectorize(lambda a, b: mn.noise(Vector((a * s, b * s, 3.7))))(x, y)
    pieces = [(.35, 3.55, V(0, 0, 0), 0.), (3.80, 4.55, V(-.38, .28, -.32), .16), (4.96, 5.36, V(.55, -.55, -.75), -.3)]
    def ring(off, tilt, a0, k):                            # smooth lens-shaped tube, sharper toward the hub
        def point(a, v):
            t = TAU * v / m; w = .60 + .07 * np.sin(a * 3.); c, s = np.cos(t), np.sin(t); r = RAD + (c - .16 * np.cos(2 * t)) * w * k; return np.stack((np.cos(a) * r + off[0], s * (.74 + .10 * c) * k + np.sin(a - a0) * tilt * 2 + off[1], np.sin(a) * r + off[2]), -1)
        return Surf(point, lambda a, v: np.stack((np.cos(a) * RAD + off[0], np.sin(a - a0) * tilt * 2 + off[1], np.sin(a) * RAD + off[2]), -1), crease=False)
    # shells: long bands around the section, parted by channels
    bands = [(.45, 2.35), (2.72, 4.35), (4.65, 5.75), (6.25, 7.35), (7.65, 9.28), (9.65, 11.55)]; rails = [.18, .32, 2.45, 2.62, 4.45, 4.56, 5.86, 6.14, 7.44, 7.56, 9.38, 9.55, 11.68, 11.82]
    for pi, (a0, a1, off, tilt) in enumerate(pieces):
        S, C, D = (ring(off, tilt, a0, k) for k in (1., .90, .80)); tear = lambda a: np.minimum(a - a0, a1 - a) * RAD
        reach = lambda a, v: .18 + .55 * (1 + np.sin(v * 1.1 + a0 * 3)) + .55 * wob(a * 9, v * 1.4)
        wound = [(1.72, 9.9, .30), (2.95, 1.2, .24), (1.05, 3.6, .17), (2.38, 6.9, .16)] if pi == 0 else [(4.15, 1.4, .12)] if pi == 1 else []
        def broken(a, v):                                  # negative where the shell is gone
            d = tear(a) - reach(a, v)
            for wa, wv, wr in wound: dv = (v - wv + m / 2) % m - m / 2; d = np.minimum(d, (np.hypot((a - wa) * RAD, dv * .32) - wr * 2.3) + .5 * wob(a * 11, v * 2.3))
            return d
        for a in (a0, a1): M.scorch.append((S(a, 3.)[0], .55)); M.scorch.append((S(a, 9.)[0], .55)); M.scorch.append((S(a, 0.)[0], .5))
        for wa, wv, wr in wound: M.scorch.append((S(wa, wv)[0], wr * 2.6))
        for bi, (v0, v1) in enumerate(bands):
            cuts = [a0 - .02]
            while cuts[-1] < a1 - .25: cuts.append(cuts[-1] + R.uniform(.34, .62))
            cuts[-1] = a1 + .02
            for p, q in zip(cuts, cuts[1:]):
                mid = np.linspace(p, q, 24)[:, None]; vv = np.linspace(v0, v1, 10)[None]; hurt = broken(*np.broadcast_arrays(mid, vv)).min() < .1; g = (.055 if hurt else .11) * (2 if LITE else 1); na = max(4, int((q - p) * RAD / g)); nb = max(4, int((v1 - v0) * .32 / g)); ga, gb = np.linspace(p, q, na + 1), np.linspace(v0, v1, nb + 1); mk = None; wp = bd = None
                if hurt:
                    ca, cv = np.meshgrid((ga[1:] + ga[:-1]) / 2, (gb[1:] + gb[:-1]) / 2, indexing='ij'); mk = broken(ca, cv) > 0; da, db = (q - p) / na, (v1 - v0) / nb; seed = R.uniform(0, 50)
                    def wp(A, B, da=da, db=db, seed=seed):
                        i = np.zeros(A.shape); i[1:-1, 1:-1] = 1; return A + i * wob(A * 31 + seed, B * 7) * da * .5, B + i * wob(A * 27, B * 9 + seed) * db * .5
                    curl = R.uniform(.02, .10) * R.choice((1, 1, -.6)); A0, B0 = np.meshgrid(ga, gb, indexing='ij'); lift = np.exp(-np.maximum(broken(A0, B0), 0) / .16) * curl * (1 + wob(A0 * 13, B0 * 3)); bd = lambda P, N, lift=lift: (P + N * lift[..., None], N)
                M.plate(S, ga, gb, .035, .014, .022, R.uniform(.44, .60), mk, mat=SHELL, sink=.045, wear=.8, bend=bd, warp=wp, soften=3 if hurt else 0, back=hurt)
        # what lies under the shell: a dark lining, hoops, stringers, decks
        for v0 in range(12):
            ga = np.linspace(a0, a1, int((a1 - a0) * RAD / .09)); ca = (ga[1:] + ga[:-1]) / 2; gb = np.linspace(v0, v0 + 1, 4); cb = (gb[1:] + gb[:-1]) / 2; A, B = np.meshgrid(ca, cb, indexing='ij'); mk = (broken(A, B) > -.20 + .5 * wob(A * 14, B * 2)) & (wob(A * 6 + 9, B * 1.3) < .42); M.plate(C, ga, gb, .0, .004, 0, .30, mk, sink=.012, mat=STEEL, wear=.5)
        for v in rails:                                    # inlaid channel edges, still true after everything
            a = np.arange(a0, a1, .035 if not LITE else .08); ok = broken(a, np.full(len(a), v)) > -.12; run = []
            for x, k in list(zip(a, ok)) + [(0, False)]:
                if k: run.append(x)
                else:
                    if len(run) > 3: p, n = S(np.array(run), np.full(len(run), v)); M.sweep(p + n * .010, np.array([(-.5, -.6), (.5, -.6), (.5, .3), (0, .5), (-.5, .3)]) * (.022, .06), ups=n, tone=.62, mat=TRIM, wear=.6)
                    run = []
        for (x, y) in ((11.82, 12.18), (2.45, 2.62), (5.86, 6.14), (9.38, 9.55), (4.45, 4.56), (7.44, 7.56)):     # dead light: dark glass in the channel
            ga = np.linspace(a0, a1, int((a1 - a0) * RAD / .10)); ca = (ga[1:] + ga[:-1]) / 2; mk = (broken(ca, np.full(len(ca), x)) > -.05)[:, None] & np.array([[True, True]]); M.plate(S, ga, np.linspace(x, y, 3), -.012, .002, 0, .5, mk, sink=.02, mat=GLASS)
            if y - x > .2:                                 # lamps in fours along the broad channels
                for k, a in enumerate(np.arange(a0 + .06, a1 - .06, .021)):
                    if k % 5 == 4 or broken(np.array(a), np.array(x)) < .05: continue
                    p, n = S(a, (x + y) / 2); M.lathe(p - n * .012, p + n * .012, [(0, .024), (1, .022), None, (1, .016), (.3, .012)], 10, .6, mat=TRIM)
        inner = ring(off, tilt, a0, .86)
        for i, a in enumerate(np.arange(a0 - .06, a1 + .07, .062)):        # hoops, bent where the ring parted
            t = float(tear(np.array(a))); near = t < .45; v = np.linspace(0, m, 33 if not LITE else 17)
            if near and R.random() < .75: s = R.uniform(0, m); v = np.linspace(s, s + m * R.uniform(.3, .8), 22)
            da = np.full(len(v), a) + (np.linspace(0, 1, len(v)) ** 2 * R.uniform(-.09, .09) if near else 0); p, n = inner(da, v); heavy = i % 4 == 0; M.sweep(p, np.array([(-.5, -.5), (.5, -.5), (.22, .5), (-.22, .5)]) * ((.05, .13) if heavy else (.022, .075)), ups=n, tone=.55, mat=TRIM if heavy else STEEL, wear=.7, scale=np.linspace(1, .5, len(v)) if near else None)
        for v in np.arange(.5, 12, 1.0):                   # stringers run past the tear and droop
            e0, e1 = R.uniform(.02, .14), R.uniform(.02, .14); a = np.arange(a0 - e0, a1 + e1, .05); p, n = D(a, np.full(len(a), v)); d = np.maximum(-tear(a), 0); p = p + n * (d ** 1.6 * R.uniform(-.7, .7))[:, None] + UPV * (d ** 1.5 * R.uniform(-.8, .3))[:, None]; M.tubes(p, .018, 7, ups=n, tone=.45, mat=STEEL)
        for lvl, wd in ((-.36, .40), (-.12, .50), (.12, .50), (.36, .40)):          # decks: thin sheets on the same arcs
            for r0, r1 in ((-wd, -.06), (.06, wd)):
                F = Surf(lambda a, r, lvl=lvl: np.stack((np.cos(a) * (RAD + r) + off[0], lvl * .9 + np.sin(a - a0) * tilt * 2 + off[1], np.sin(a) * (RAD + r) + off[2]), -1), lambda a, r, lvl=lvl: np.stack((np.cos(a) * (RAD + r) + off[0], 0 * a - 9., np.sin(a) * (RAD + r) + off[2]), -1), crease=False)
                ga = np.linspace(a0 - .05, a1 + .05, int((a1 - a0) * RAD / .10)); gb = np.linspace(r0, r1, 5); A, B = np.meshgrid((ga[1:] + ga[:-1]) / 2, (gb[1:] + gb[:-1]) / 2, indexing='ij'); mk = (tear(A) > .05 + .45 * wob(A * 14, B * 6 + lvl * 9)) & (wob(A * 5, B * 2 + lvl * 5) < .38); M.plate(F, ga, gb, .008, .003, 0, .4, mk, sink=.008, mat=STEEL, wear=.9, soften=2, back=True)
        for _ in range(int(9 * (a1 - a0) ** .5)):          # conduits torn out and frozen as they fell
            e, s = ((a0, -1) if R.random() < .5 else (a1, 1)); p = D(e, R.uniform(0, m))[0]; d = unit(V(-math.sin(e) * s, R.uniform(-.8, .5), math.cos(e) * s) + V(R.gauss(0, .3), 0, R.gauss(0, .3))); L = R.uniform(.25, .8); b = V(R.gauss(0, .3), R.gauss(0, .3), R.gauss(0, .3)); t = np.linspace(0, 1, 10)[:, None]; M.tubes(p + d * L * t + b * L * t * t + np.sin(t * 5) * .03, R.choice((.007, .012, .018)), 6, tone=.4, mat=STEEL)
        # shards: pieces of the same shells, turning slowly where they came off
        for _ in range({0: 30, 1: 9, 2: 6}[pi]):
            e, s = ((a0, -1) if R.random() < .5 else (a1, 1)); a = e + s * abs(R.gauss(.0, .16)); v0 = R.uniform(0, m); da, dv = R.uniform(.02, .10), R.uniform(.25, 1.1); na, nb = max(3, int(da * RAD * 2 / .035)), max(3, int(dv * .64 / .035)); ca, cb = np.meshgrid(np.linspace(-1, 1, na), np.linspace(-1, 1, nb), indexing='ij'); mk = np.hypot(ca, cb) < .95 + .5 * wob(ca * 1.6 + R.uniform(0, 90), cb * 1.6); out = S(a, v0)[1]
            sd = R.uniform(0, 90); wp = lambda A, B: (A + wob(A * 40 + sd, B * 9) * da / na, B + wob(A * 33, B * 9 + sd) * dv / nb); rot = np.array(Matrix.Rotation(R.uniform(-1.4, 1.4), 3, Vector((R.gauss(0, 1), R.gauss(0, 1), R.gauss(0, 1))).normalized()))
            k0 = len(M.v); M.plate(S, np.linspace(a - da, a + da, na + 1), np.linspace(v0 - dv, v0 + dv, nb + 1), .03, .010, .0, R.uniform(.4, .6), mk, mat=SHELL if R.random() < .8 else TRIM, sink=.03, wear=1., warp=wp, soften=3, back=True, xf=(rot, out * min(R.expovariate(3.2), .8) + V(-math.sin(a) * s, R.uniform(-.2, .3), math.cos(a) * s) * R.uniform(0, .55)))
            if np.linalg.norm(np.vstack(M.v[k0:]).mean(0) - V(.95, -.95, -6.2)) < .4: print("moved shard", _, pi); M.v[k0:] = [q + V(2.45, -0.36, 0.56) for q in M.v[k0:]]      # this one sat across the Vesper's bow in the opening view

    # ---- hub: a spindle, and the dial ----
    M.lathe(V(0, -2.6, 0), V(0, 2.75, 0), [(t, r) for t, r in zip(np.linspace(0, 1, 60), curve([0, .1, .28, .42, .5, .6, .75, .92, 1], [.02, .10, .20, .34, .40, .32, .17, .07, .015])(np.linspace(0, 1, 60)))], 56, .52, mat=SHELL, flute=(9, .22), wear=.3)
    for y, r in ((-1.5, .24), (-1.15, .29), (-.8, .36), (1.02, .32), (1.4, .25), (1.8, .19)): M.lathe(V(0, y - .03, 0), V(0, y + .03, 0), [(0, r * .9), (.3, r * 1.03), (.7, r * 1.03), (1, r * .9)], 48, .6, mat=TRIM)
    DR = 1.72; rings = MOTIF['rings']; lost = lambda a, r: r > 1.62 + .5 * wob(np.asarray(np.cos(a)) * 2.1 + 5, np.asarray(np.sin(a)) * 2.1) - 1.15 * np.exp(-((np.mod(a - 5.35 + math.pi, TAU) - math.pi) / .52) ** 2)
    for f in (1, -1):
        y0 = .16 * f; dome = Surf(lambda a, r, f=f: np.stack((np.cos(a) * r, y0 + f * (.20 * (1 - (r / DR) ** 2)), np.sin(a) * r), -1), lambda a, r, f=f: np.stack((np.cos(a) * r, 0 * r - f * 9., np.sin(a) * r), -1), crease=False)
        edges = [.34, *(DR * k * .93 for k in rings[::-1])]; ch = .035
        for k in range(MOTIF['spokes']):
            b0, b1 = TAU * (k + .5) / 9, TAU * (k + 1.5) / 9
            for i in range(3):
                r0, r1 = edges[i] + ch, edges[i + 1] - ch; pad = .034 / ((r0 + r1) / 2); na, nb = max(6, int((b1 - b0) * r1 / .06)), max(4, int((r1 - r0) / .06)); ga, gb = np.linspace(b0 + pad, b1 - pad, na + 1), np.linspace(r0, r1, nb + 1); A, B = np.meshgrid((ga[1:] + ga[:-1]) / 2, (gb[1:] + gb[:-1]) / 2, indexing='ij'); mk = ~lost(A, B)
                M.plate(dome, ga, gb, .030, .010, .004, R.uniform(.5, .62), mk, mat=SHELL, sink=.03, wear=.7, soften=3)
        ga = np.linspace(0, TAU, 100); gb = np.linspace(.30, DR * .96, 24); A, B = np.meshgrid((ga[1:] + ga[:-1]) / 2, (gb[1:] + gb[:-1]) / 2, indexing='ij'); M.plate(dome, ga, gb, 0, .002, 0, .4, ~lost(A, B - .06), sink=.02, mat=GLASS, soften=3, back=True)
        for i, rr in enumerate(rings):                     # the three rings, and the lamps in fours
            r = DR * rr * .93; a = np.linspace(0, TAU, 145)[:-1]
            for s in (-1, 1):
                run = []
                for x in list(np.linspace(0, TAU, 145)) + [None]:
                    if x is not None and not lost(x, r - .04): run.append(x)
                    else:
                        if len(run) > 7: p, n = dome(np.array(run), np.full(len(run), r + s * ch * .8)); M.sweep(p + n * .016, np.array([(-.5, -.5), (.5, -.5), (.3, .5), (-.3, .5)]) * (.012, .036), ups=n, tone=.65, mat=TRIM)
                        run = []
            lamps = MOTIF['lamps'][i] // (2 if i else 2)
            for q in range(lamps):
                g, j = divmod(q, 4); x = TAU * (g + .14 + j * .24) / (lamps / 4)
                if lost(x, r + .03): continue
                p, n = dome(x, r); M.lathe(p - n * .005, p + n * .036, [(0, .022), (1, .019), None, (1, .013), (.4, .010)], 10, .65, mat=TRIM)
    M.scorch.append((V(math.cos(5.35) * 1.2, 0, math.sin(5.35) * 1.2), .55))
    # spokes: arched like the Lantern's. Three still reach the ring.
    for k in range(9):
        a = TAU * (k + .5) / 9; e = V(math.cos(a), 0, math.sin(a)); full = k in (1, 2, 4); L = RAD - .5 if full else 1.55 + R.uniform(.15, .9) if k not in (7, 8) else 0
        if not L: continue
        r = np.linspace(1.35, L, 26); arch = .30 * np.sin(np.clip((r - .9) / (RAD - 1.3), 0, 1) * math.pi) ** .8 + .05; d = np.zeros(26) if full else np.linspace(0, 1, 26) ** 3 * R.uniform(-.25, .25)
        for y in (1, -1): M.sweep(np.stack([e * x + V(0, y * h + dd, 0) for x, h, dd in zip(r, arch, d)]), np.array([(-.5, -.35), (.5, -.35), (.36, .35), (0, .5), (-.36, .35)]) * (.13, .07), scale=np.linspace(1.15, .85, 26), tone=.52, mat=SHELL, wear=.6)
        for i in range(1, 25, 2 if LITE else 1): M.sweep(np.stack([e * (r[i] + .05 * math.sin(math.pi * t)) + V(0, arch[i] * (2 * t - 1) + d[i], 0) for t in np.linspace(0, 1, 6)]), np.array([(-.5, -.5), (.5, -.5), (.5, .5), (-.5, .5)]) * (.018, .035), ups=e, tone=.5, mat=TRIM)
        if not full: M.scorch.append((e * L + V(0, d[-1], 0), .28))
    M.socket('nav', (0, 2.8, 0), .06)
    M.save('Derelict', rays=32)


UPV = V(0, 1, 0)
