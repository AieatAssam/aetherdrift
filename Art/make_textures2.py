"""Surfaces for the later chapters, in the same channel layout as make_textures.py.
Run: Blender -b --factory-startup -P Art/make_textures2.py [-- name ...]
  Quay*    the Lamplighters' stone at dock scale: pour lines, hairline cracks, salt pitting
  Record*  the same stone, carved: ships counted in strokes, four and four
  Cloth*   the Choir's shroud: coarse twill, creases, hand-sewn seams
"""
import os, math
HERE = os.path.dirname(os.path.abspath(__file__)); src = open(os.path.join(HERE, 'make_textures.py')).read(); __file__ = os.path.join(HERE, 'make_textures.py')
exec(src[:src.rindex('hull(); micro()')])


def cells(N, count, seed, wob=70, sx=1.):
    R = np.random.default_rng(seed); best = np.full((N, N), 1e9); sec = best.copy(); Y, X = np.mgrid[0:N, 0:N]; jx, jy = (noise(N, 1.9, seed + 1, 2) - .5) * wob, (noise(N, 1.9, seed + 2, 2) - .5) * wob
    for px, py in R.uniform(0, N, (count, 2)): dx, dy = np.abs(X + jx - px) % N, np.abs(Y + jy - py) % N; d = np.hypot(np.minimum(dx, N - dx) * sx, np.minimum(dy, N - dy)); sec = np.where(d < best, best, np.minimum(sec, d)); best = np.minimum(best, d)
    return sec - best


def stone(N, seed):
    """Shared base: height, cavity, tone, roughness, chips."""
    crack = np.exp(-(cells(N, 46, seed, 110) / 1.9) ** 2) * ss(.50, .72, noise(N, 1.8, seed + 4, 1)); pits = ss(.84, .95, noise(N, .8, seed + 5, 14)); big = ss(.90, .97, noise(N, 1.2, seed + 6, 20))
    y = np.arange(N)[:, None] / N; w = noise(N, 2., seed + 7, 0, 5.); pour = np.abs(np.sin(np.pi * (7 * y + w * .35))); lift = ss(0, .035, pour)      # where one day's pour met the next
    H = lift * .9 - crack * 1.5 - pits * .8 - big * 2.2 + noise(N, 1.9, seed + 8, 3) * 6 + noise(N, .8, seed + 9, 40) * .55; cav = np.clip(1 - (1 - lift) * .35 - crack * .75 - pits * .35 - big * .5, 0, 1)
    tone = np.clip(.5 + (np.floor(7 * y + w * .35) * 2.39 % 1 - .5) * .22 + (noise(N, 1.7, seed + 10, 1) - .5) * .75, 0, 1); return H, cav, tone, np.clip(noise(N, 1.2, seed + 11, 1) * .7 + pits * .3, 0, 1), np.clip(crack * .8 + big * .7, 0, 1)


def quay(N=1024): H, c, t, r, e = stone(N, 141); nx, ny, nz = normals(H, .5); save('QuayNormal', nx, ny, nz, c); save('QuayMask', t, r, e, np.clip(blur(c, 5) * 1.05, 0, 1))


def record(N=2048):
    H, c, t, r, e = stone(N, 171); R = random.Random(12); cut = np.zeros((N, N)); Y, X = np.mgrid[0:N, 0:N].astype(float)
    def stroke(x0, y0, x1, y1, w, d=1.):                   # V-cut groove with a chisel's taper
        a, b = int(min(x0, x1) - w - 3), int(max(x0, x1) + w + 4); g, h = int(min(y0, y1) - w - 3), int(max(y0, y1) + w + 4); a, g = max(a, 0), max(g, 0); s = np.s_[g:h, a:b]; px, py = X[s] - x0, Y[s] - y0; L = math.hypot(x1 - x0, y1 - y0) + 1e-6; k = np.clip((px * (x1 - x0) + py * (y1 - y0)) / L / L, 0, 1); q = np.hypot(px - k * (x1 - x0), py - k * (y1 - y0)) / (w * (.55 + .45 * k)); cut[s] = np.maximum(cut[s], np.clip(1 - q, 0, 1) * d)
    def ring(cx, cy, rad, w, d=1.):
        a = int(rad + w + 4); s = np.s_[max(int(cy) - a, 0):int(cy) + a, max(int(cx) - a, 0):int(cx) + a]; q = np.abs(np.hypot(X[s] - cx, Y[s] - cy) - rad) / w; cut[s] = np.maximum(cut[s], np.clip(1 - q, 0, 1) * d)
    def tally(x0, x1, y0, y1, p):                          # strokes in fours, some struck through, some never finished
        n = int((x1 - x0) / p); h = y1 - y0; gone = R.randrange(n * 2)
        for i in range(n):
            if i % 5 == 4 or i > gone + n // 2: continue
            x = x0 + (i + .5) * p + R.gauss(0, p * .05); f = R.uniform(.80, 1.); stroke(x, y0 + h * .08, x + R.gauss(0, p * .06), y0 + h * (.08 + .86 * f), p * .27, R.uniform(.7, 1.))
            if i % 5 == 3 and R.random() < .13: stroke(x - p * 3.3, y0 + h * .62, x + p * .4, y0 + h * .36, p * .22, .8)
    y = 26
    while y < N - 60:                                      # registers of different importance
        h = R.choice((26, 26, 30, 30, 38, 52, 96)); h = min(h, N - 26 - y); x = 20
        if h < 20: break
        while x < N - 80:
            w = min(R.choice((220, 330, 480, 640)), N - 20 - x)
            if h >= 90 and w > 200 and R.random() < .75:   # a harbour: rings, nine spokes, and its count beside it
                cx, cy, q = x + h * .55, y + h * .5, h * .46
                for f, z in ((1, 3.2), (.715, 2.6), (.44, 2.4), (.12, 3.4)): ring(cx, cy, q * f, z)
                for k in range(9): a = 2 * math.pi * (k + .5) / 9; stroke(cx + math.cos(a) * q * .16, cy + math.sin(a) * q * .16, cx + math.cos(a) * q * .97, cy + math.sin(a) * q * .97, 2.3, .8)
                tally(x + h * 1.2, x + w - 14, y + 4, y + h * .46, 11); tally(x + h * 1.2, x + w - 14, y + h * .54, y + h - 4, 11)
            elif w > 60 and R.random() < .95: tally(x, x + w - 16, y, y + h, h * (.34 if h < 60 else .22))
            x += w; stroke(x - 6, y + 2, x - 6, y + h - 2, 2.6, .8)
        y += h; stroke(8, y + 5, N - 8, y + 5, 2.4, .9); y += 11 if R.random() < .8 else 26
    lost = ss(.60, .74, noise(N, 2.0, 191, 1)); cut *= 1 - lost * .92; edge = np.clip(blur((cut > .05).astype(float), 2.2) - (cut > .05), 0, 1) * 1.6
    H = H - cut * 5.2 - lost * 1.5; c = np.clip(c - cut * .72, 0, 1); nx, ny, nz = normals(H, .5); save('RecordNormal', nx, ny, nz, c); save('RecordMask', t, r, np.clip(e + edge * .5, 0, 1), np.clip(blur(c, 4) * 1.03, 0, 1) * (1 - cut * .35))


def cloth(N=1024):
    Y, X = np.mgrid[0:N, 0:N].astype(float); jig = (noise(N, 1.6, 201, 2) - .5) * 14; tw = (X + Y * 1. + jig) / 8. * (N / 1024); warp = np.abs(np.sin(np.pi * (Y + jig * .5) / 8)); weft = np.abs(np.sin(np.pi * tw)); weave = warp * .55 + weft * .45
    slub = noise(N, .9, 202, 6, 14.); crease = np.exp(-(cells(N, 34, 211, 190, .35) / 6.) ** 2) * ss(.35, .7, noise(N, 1.7, 203, 1)); soft = noise(N, 2.1, 204, 1, 2.5); seam = np.zeros((N, N)); st = seam.copy()
    for y0 in (170, 512, 853):
        d = np.abs(Y - y0 - (noise(N, 2., 205, 0)[:, :1] * 0 + 4 * np.sin(X / 90.))); seam += np.exp(-(d / 5.) ** 2); st = np.maximum(st, np.clip(1 - np.abs(d - 13) / 2.4, 0, 1) * ss(.2, .35, np.abs((X / 18.) % 1 - .5) * 2) * 1.)
    H = weave * 1.1 + slub * 1.2 - crease * 2.6 + soft * 26 - seam * 5 - st * 1.6; c = np.clip(1 - (1 - weave) * .35 - crease * .3 - seam * .6 - st * .3, 0, 1); nx, ny, nz = normals(H, .42); save('ClothNormal', nx, ny, nz, c); save('ClothMask', np.clip(.25 + soft * .5 + slub * .2, 0, 1), np.clip(.4 + slub * .3, 0, 1), np.clip(slub * .4 - .1, 0, 1), np.clip(blur(c, 3) * 1.05, 0, 1))


for f in (quay, record, cloth):
    if not only or any(n.lower().startswith(f.__name__) for n in only): f()
