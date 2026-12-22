"""Debris: four boulders, chipped by planes, layered, cratered and dusted."""
from kit import *
from mathutils import noise as mn


def rocks():
    for k in range(4):
        M = Model(40 + k); R = random.Random(70 + k); n = 12 if LITE else 31; o = Vector((k * 13.1, 5, 2)); sq = np.array([(1, .62, .78), (.9, .80, .72), (1, .70, .58), (.82, .74, 1.)][k]); g = np.tan(np.linspace(-1, 1, n + 1) * math.pi / 4); X, Y = np.meshgrid(g, g, indexing='ij')
        axis = unit(V(R.uniform(-.4, .4), 1, R.uniform(-.4, .4))); planes = [(unit(V(R.gauss(0, 1), R.gauss(0, 1), R.gauss(0, 1))), R.uniform(.55, .84)) for _ in range(17)]; pits = [(unit(V(R.gauss(0, 1), R.gauss(0, 1), R.gauss(0, 1))), R.uniform(.10, .34)) for _ in range(9)]
        def shape(p):                                      # p: unit directions
            f = np.array([mn.fractal(Vector(q) * .9 + o, 1, 2, 3) for q in p]); d = p * (1 + f * .30)[:, None]
            for m, h in planes: s = d @ m; d = d - m * (np.maximum(s - h, 0) * .9)[:, None]
            warp = np.array([mn.fractal(Vector(q) * 2.2 + o, 1, 2, 3) for q in p]); t = (d @ axis) * 7.5 + warp * 1.1; saw = (t % 1); d = d + p * ((smoothstep(0, .22, saw) - saw) * .040)[:, None]      # bedding planes weather back
            for m, r in pits: q = np.linalg.norm(p - m, axis=1) / r; d = d + p * (np.where(q < 1, (q * q - 1) * r * .42, 0) + np.exp(-((q - 1.06) / .20) ** 2) * r * .13)[:, None]
            rid = np.array([mn.ridged_multi_fractal(Vector(q) * 1.5 + o, 1., 2.1, 3, 1, 2) for q in p]); fine = np.array([mn.fractal(Vector(q) * 9 + o, .8, 2, 3) for q in p]); return (d + p * ((rid - 1.2) * .030 + fine * .010)[:, None]) * sq, t
        for f in range(6):
            q = np.stack((np.ones_like(X) * (1 if f % 2 else -1), X, Y), -1); q = np.roll(q, f // 2, -1).reshape(-1, 3); p = unit(q); v, t = shape(p); e = .03; a = unit(np.cross(p, V(.3, .9, .2))); b = np.cross(p, a); v1, v2 = shape(unit(p + a * e))[0], shape(unit(p + b * e))[0]; nn = unit(np.cross(v1 - v, v2 - v)); nn = np.where(np.sum(nn * p, 1, keepdims=True) < 0, -nn, nn)
            i = (np.arange(n)[:, None] * (n + 1) + np.arange(n)).ravel(); T = np.concatenate((np.stack((i, i + 1, i + n + 2), 1), np.stack((i, i + n + 2, i + n + 1), 1))); tone = .45 + .16 * np.sin(np.floor(t) * 2.3 + k) + .10 * np.clip(nn[:, 1], 0, 1); c = np.stack((np.ones(len(v)), tone, np.full(len(v), .3), np.zeros(len(v))), 1); M.raw(v, p * sq, c, T, np.stack((X, Y), -1).reshape(-1, 2) * .9 + f * 1.37, ROCK); M.n[-1] = nn
        M.save('Rock%d' % k, rays=40, reach=.7)
