"""Whispering Guild courier: a narrow hull under a cowl and long hung sails. No light on the starboard side,
which is the side it shows you."""
from gothic import *
from vesper import NAVE, core, rib


def whisper():
    M = Model(33); R = M.rng; side = lambda v, s: v if s > 0 else 16 - v
    st = [(-1.5, .13, .15, .14, 0), (-1.1, .23, .24, .2, 0), (-.2, .22, .27, .2, 0), (.8, .12, .16, .12, 0), (1.9, .015, .03, .03, -.03)]
    S = hull(NAVE, st, .08); core(M, NAVE, st, -1.5, 1.9, .92, 22)
    M.armour(S, [-1.5, -1.15, -.75, -.35, .05, .45, .85, 1.3, 1.88], [0, 2, 3, 4, 5, 6, 8, 10, 11, 12, 13, 14, 16], h=(.005, .011), gap=.006, bevel=.004, grid=.05, split=.3, tone=(.36, .56), odd=.06, notch=.2)
    M.greeble(S, 120, (-1.4, .5), (6.2, 9.8), (.012, .045), (.015, .04), thresh=.5)
    M.windows(S, -1., .9, 11.6, 44, chance=.6, depth=.013, size=(.008, .012)); M.windows(S, -.8, .5, 11.2, 34, chance=.4, depth=.013, size=(.006, .010))
    for z in (-1.15, -.35, .45): rib(M, S, z, .05, 7.95, .018, .022, 18, .006); rib(M, S, z, 8.05, 15.95, .018, .022, 18, .006)
    nb = 2 if LITE else 1
    # cowl: three overlapping mantles from the hood back, folds deepening to a loose hem
    for t, (z0, z1, w, h, low, tail) in enumerate(((-1.95, -.55, .33, .33, .30, .22), (-1.05, .20, .315, .345, .24, .14), (-.35, 1.05, .27, .33, .16, .07))):
        def cloak(z, b, z0=z0, z1=z1, w=w, h=h, low=low, tail=tail, t=t):
            u = (z - z0) / (z1 - z0); a = np.abs(b); th = b * 1.72; hug = .55 + .45 * np.sin(np.clip(1.15 - u, 0, 1) * 1.9) if t < 2 else .30 + .70 * (1 - np.clip(u, 0, 1) ** 1.9); fold = (np.sin(b * 15 + t * 2 + 1.5 * z) * .5 + np.sin(b * 27 + z * 4) * .22) * a ** .8 * .068 * (1.25 - u)
            r = 1 + fold / w; return np.stack((np.sin(th) * w * hug * r, .03 + np.cos(th) * h * hug * r * np.where(np.cos(th) > 0, 1, low * 4) + .04 * (1 - u) ** 2, z - tail * (1 - u) * (np.cos(b * 9 + t) * .4 + a * .9)), -1)
        C = Surf(cloak, lambda z, b: np.stack((0 * z, 0 * z, z), -1), .01, False); M.plate(C, np.linspace(z0, z1, 20 // nb), np.linspace(-1, 1, 65 // nb), .012, .005, 0, .52 - .05 * t, sink=.006, mat=CLOTH, wear=.4, back=True)
        for e in (z0 + .012, z1 - .01):                    # weighted hem, and the cord that gathers it
            b = np.linspace(-1, 1, 60 // nb); p, n = C(np.full(len(b), e), b); M.tubes(p + n * .012, .0075 if e < z0 + .1 else .010, 6, ups=n, tone=.6, mat=TRIM)
        for b in (-.62, -.30, 0, .30, .62): z = np.linspace(z0 + .02, z1 - .02, 16); p, n = C(z, np.full(16, b)); M.tubes(p + n * .013, .0045, 5, ups=n, tone=.5, mat=TRIM)
    # hood: a peaked visor over a dark face
    M.lathe(V(0, .06, .98), V(0, .03, 1.24), [(0, .115), (.5, .12), (1, .10), None, (1, .085), (.3, .06), (.3, .001)], 28, .35, mat=TRIM, wear=.6); M.beam(V(0, .185, .80), V(0, .10, 1.46), .06, .03, .006, .5, w2=.008, h2=.008, mat=TRIM)
    # sails hung from swept spars, sagging between battens
    n = 7
    for s in (1, -1):
        for y0, L, back, drop, z0, ch in ((.12, 1.28, .85, .44, .10, .74), (-.06, .86, .80, -.22, -.42, .52)):
            spar = lambda f: np.stack((s * (.17 + L * f), y0 + .10 * np.sin(np.pi * f) - drop * f ** 2, z0 - back * np.maximum(f, 0) ** 1.25), -1)
            def sail(f, g, spar=spar, ch=ch): bay = np.abs(np.sin(np.pi * f * n)); q = spar(f); c = ch * (1 - .55 * f) * (1 - .17 * bay * g); q[..., 2] -= g * c; q[..., 1] -= bay * .045 * np.sin(np.pi * g * .85) + .13 * g * g * (1 - .3 * f); return q
            W = Surf(sail, lambda f, g: sail(f, g) - V(0, 1, 0), .003, False); M.plate(W, np.linspace(0, 1, (n * 7) // nb + 1), np.linspace(0, 1, 12 // nb + 1), .004, .003, 0, .46, sink=.004, mat=CLOTH, wear=.5, back=True)
            f = np.linspace(0, 1, 16); M.tubes(spar(f) + V(0, .004, .008), .021, 8, tone=.5, mat=TRIM, scale=np.linspace(1, .35, 16))
            for k in range(n + 1):
                g = np.linspace(0, 1.05, 9); p, nn = W(np.full(9, min(k / n, .999)), g); M.sweep(p + UP * .006, np.array([(-.5, -.5), (.5, -.5), (.3, .5), (-.3, .5)]) * (.013, .024), ups=nn, tone=.55, mat=TRIM, scale=np.linspace(1, .45, 9))
                if k: M.lathe(p[-1], p[-1] - UP * (.05 + .02 * (k % 2)), [(0, .002), (.3, .008), (.8, .010), (1, .001)], 6, .55, mat=TRIM)
            for k in (.33, .66): M.tubes(np.stack([V(s * .08, .30 if y0 > 0 else -.12, -.35), spar(np.array(k))]), .0035, 5, tone=.5, mat=STEEL)
        M.engine(V(s * .13, -.06, -1.50), .070, .13, 24, 10)
    M.engine(V(0, .06, -1.50), .05, .10, 20, 8)
    # censer mast above, listening mast below
    prism(M, V(0, .25, -.72), [(0, .05), (.20, .04), (.22, .055), (.25, .05), (.66, .003)], 8, .5, TRIM); M.lathe(V(0, .44, -.72), V(0, .52, -.72), [(0, .052), (.5, .062), (1, .052)], 16, .5, mat=STEEL); M.socket('nav', (-.0, .93, -.72), .028)
    M.sweep(np.array([V(0, -.14, -.3), V(0, -.36, -.42), V(0, -.58, -.66), V(0, -.72, -.98)]), np.array([(-.5, -.5), (.5, -.5), (.2, .6), (-.2, .6)]) * (.03, .12), ups=V(0, 0, 1), scale=np.linspace(1, .25, 4), tone=.5, mat=TRIM)
    M.save('Whisper')
