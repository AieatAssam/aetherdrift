#!/usr/bin/env python3
"""Generates the prologue's textures: Earth, clouds, city lights, the Moon and a tiling rock noise.
Everything is original procedural data. Needs numpy only.  python3 Art/make_cinematic_textures.py [name ...]"""
import os, struct, sys, zlib
from concurrent.futures import ThreadPoolExecutor
import numpy as np
from make_cinematic_geo import LAND, WATER, CITIES, BIG

OUT = os.path.join(os.path.dirname(__file__), '..', 'Assets', 'Aetherdrift', 'Textures')
pool = ThreadPoolExecutor(8)

def png(name, a):
    a = np.clip(np.asarray(a, np.float32) * 255 + .5, 0, 255).astype(np.uint8)
    if a.ndim == 2: a = a[..., None]
    h, w, c = a.shape; raw = a.reshape(h, w * c)
    up = np.zeros((h, w * c + 1), np.uint8); up[:, 0] = 2; up[0, 1:] = raw[0]; up[1:, 1:] = raw[1:] - raw[:-1]
    chunk = lambda t, d: struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d))
    with open(os.path.join(OUT, name + '.png'), 'wb') as f:
        f.write(b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, {1: 0, 3: 2, 4: 6}[c], 0, 0, 0)) + chunk(b'IDAT', zlib.compress(up.tobytes(), 7)) + chunk(b'IEND', b''))
    print(name, a.shape, os.path.getsize(os.path.join(OUT, name + '.png')) >> 10, 'KB', flush=True)

# ---- Noise ------------------------------------------------------------------
_r = np.random.default_rng(7)
PERM = np.concatenate([_r.permutation(256)] * 3).astype(np.int32)
GRAD = _r.normal(size=(256, 3)).astype(np.float32); GRAD /= np.linalg.norm(GRAD, axis=1, keepdims=True)

def _noise(x, y, z):
    ix, iy, iz = np.floor(x).astype(np.int32), np.floor(y).astype(np.int32), np.floor(z).astype(np.int32)
    fx, fy, fz = x - ix, y - iy, z - iz
    u, v, w = (t * t * t * (t * (t * 6 - 15) + 10) for t in (fx, fy, fz))
    ix &= 255; iy &= 255; iz &= 255
    out = 0
    for a in (0, 1):
        for b in (0, 1):
            for c in (0, 1):
                g = GRAD[PERM[PERM[PERM[(ix + a) & 255] + ((iy + b) & 255)] + ((iz + c) & 255)]]
                d = g[..., 0] * (fx - a) + g[..., 1] * (fy - b) + g[..., 2] * (fz - c)
                out = out + d * (u if a else 1 - u) * (v if b else 1 - v) * (w if c else 1 - w)
    return out * 1.6

def noise(p):
    n = p.shape[0]; k = max(1, n // 16)
    return np.concatenate(list(pool.map(lambda i: _noise(*(p[i:i + k, ..., j] for j in range(3))), range(0, n, k)))).astype(np.float32)

def fbm(p, octaves, gain=.5, ridged=False, freq=1.):
    v = 0; a = .5; q = p * freq
    for o in range(octaves):
        n = noise(q + o * 13.7)
        v = v + a * (1 - 2 * np.abs(n) if ridged else n); q = q * 2.03; a *= gain
    return v

def sphere(h):
    w = h * 2
    lon = (np.arange(w, dtype=np.float32) + .5) / w * 2 * np.pi - np.pi
    lat = np.pi / 2 - (np.arange(h, dtype=np.float32) + .5) / h * np.pi      # row 0 is north
    lon, lat = np.meshgrid(lon, lat)
    return lon, lat, np.stack([np.cos(lat) * np.cos(lon), np.sin(lat), np.cos(lat) * np.sin(lon)], -1).astype(np.float32)

def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

def blur(a, r):
    """Three wrapped box blurs, wide in longitude near the poles only as far as the box allows."""
    for _ in range(3):
        for ax in (0, 1):
            p = np.pad(a, [(r + 1, r) if i == ax else (0, 0) for i in (0, 1)], mode='wrap' if ax else 'edge')
            c = np.cumsum(p, axis=ax, dtype=np.float64)
            a = ((c[2 * r + 1:] - c[:-2 * r - 1]) if ax == 0 else (c[:, 2 * r + 1:] - c[:, :-2 * r - 1])).astype(np.float32) / (2 * r + 1)
    return a

def sample(a, u, v):
    """Bilinear, u wraps."""
    h, w = a.shape; x = u * w - .5; y = np.clip(v * h - .5, 0, h - 1.001)
    x0 = np.floor(x).astype(np.int32); y0 = np.floor(y).astype(np.int32); fx = (x - x0).astype(np.float32); fy = (y - y0).astype(np.float32)
    x1 = (x0 + 1) % w; x0 %= w; y1 = np.minimum(y0 + 1, h - 1)
    return (a[y0, x0] * (1 - fx) + a[y0, x1] * fx) * (1 - fy) + (a[y1, x0] * (1 - fx) + a[y1, x1] * fx) * fy

# ---- Earth ------------------------------------------------------------------
def fill(poly, w, h):
    t = np.zeros((h, w + 1), np.int32)
    x = (np.array([p[0] for p in poly]) + 180) / 360 * w; y = (90 - np.array([p[1] for p in poly])) / 180 * h
    for i in range(len(poly)):
        x0, y0, x1, y1 = x[i - 1], y[i - 1], x[i], y[i]
        if y0 == y1: continue
        if y0 > y1: x0, y0, x1, y1 = x1, y1, x0, y0
        r = np.arange(max(0, int(np.ceil(y0 - .5))), min(h, int(np.ceil(y1 - .5))))
        c = np.clip(np.ceil(x0 + (r + .5 - y0) * (x1 - x0) / (y1 - y0) - .5), 0, w).astype(int)
        np.add.at(t, (r, c), 1)
    return np.cumsum(t, 1)[:, :w] % 2 == 1

def distance(mask, cosine=None):
    """Signed distance in degrees of arc, by jump flooding with a latitude-aware metric."""
    h, w = mask.shape; Y, X = np.mgrid[0:h, 0:w].astype(np.int32); cos = np.maximum(.08, np.cos((.5 - (np.arange(h) + .5) / h) * np.pi) if cosine is None else cosine).astype(np.float32)[:, None]
    def far(seed):
        sx = np.where(seed, X, -99999); sy = np.where(seed, Y, -99999); best = np.where(seed, 0, 1e12).astype(np.float32)
        step = 256
        while step:
            for dy in (-step, 0, step):
                for dx in (-step, 0, step):
                    if not dx and not dy: continue
                    yy = np.clip(Y + dy, 0, h - 1); nx = sx[yy, (X + dx) % w]; ny = sy[yy, (X + dx) % w]
                    ddx = np.abs(X - nx); ddx = np.minimum(ddx, w - ddx)
                    d = ((ddx * cos) ** 2 + (Y - ny).astype(np.float32) ** 2); d = np.where(ny < 0, 1e12, d)
                    b = d < best; best = np.where(b, d, best); sx = np.where(b, nx, sx); sy = np.where(b, ny, sy)
            step //= 2
        return np.sqrt(best)
    return (far(~mask) - far(mask)) * 180. / h

# The near window: Europe and the Mediterranean, 1/128 of a degree. Used by the opening and by the close view.
LON0, LAT0, DLON, DLAT = -14., 28., 64., 32.
def inside(L, A, soft): return smooth(0, soft, L - LON0) * smooth(0, soft, LON0 + DLON - L) * smooth(0, soft, A - LAT0) * smooth(0, soft, LAT0 + DLAT - A)

def window(h, rows=slice(None)):
    w = h * 2; lon = LON0 + (np.arange(w, dtype=np.float32) + .5) / w * DLON; lat = LAT0 + DLAT - (np.arange(h, dtype=np.float32) + .5) / h * DLAT; lat = lat[rows]
    L, A = np.meshgrid(lon, lat); a, b = np.radians(L), np.radians(A); return L, A, np.stack([np.cos(b) * np.cos(a), np.sin(b), np.cos(b) * np.sin(a)], -1).astype(np.float32)

_near = {}
def near_field(h=2048):
    """Signed distance to the coast, in degrees, over the window. The outline is drawn four degrees wider so nothing leaks in from the border."""
    if h in _near: return _near[h]
    M = 4.; k = 64; W, H = int((DLON + 2 * M) * k), int((DLAT + 2 * M) * k); m = np.zeros((H, W), bool); X0, Y1 = LON0 - M, LAT0 + DLAT + M
    def cut(poly):
        q = [((x - X0) / (DLON + 2 * M) * 360 - 180, 90 - (Y1 - y) / (DLAT + 2 * M) * 180) for x, y in poly]; pad = [(np.clip(a, -540, 540), b) for a, b in q]; return fill(pad, W, H)
    for q in LAND.values(): m |= cut(q)
    for q in WATER.values(): m &= ~cut(q)
    d = distance(m, np.cos(np.radians(Y1 - (np.arange(H) + .5) / k))) / 180. * H / k
    out = []
    for y in range(0, h, 256):
        L, A, p = window(h, slice(y, y + 256)); amp = .20
        bx = fbm(p, 7, .58, freq=40.) * .55 * amp * 2.2; by = fbm(p + 9.1, 7, .58, freq=40.) * .55 * amp * 2.2
        t = sample(d, (L + bx / np.cos(np.radians(A)) - X0) / (DLON + 2 * M), (Y1 - A - by) / (DLAT + 2 * M)); rough = fbm(p + 4., 8, .62, freq=60.); out.append((t + rough * .16 * smooth(1.2, 0, np.abs(t))).astype(np.float32))
    _near[h] = np.concatenate(out); return _near[h]

def land_field(h=2048):
    m = np.zeros((1024, 2048), bool)
    for p in LAND.values(): m |= fill(p, 2048, 1024)
    for p in WATER.values(): m &= ~fill(p, 2048, 1024)
    d = distance(m)
    lon, lat, p = sphere(h)
    # Roughen the drawn coast: bend it, then add bays and headlands down to the pixel.
    c = np.maximum(.2, np.cos(lat)); amp = 1 - .84 * inside(np.degrees(lon), np.degrees(lat), 5.)
    bx = fbm(p, 5, .55, freq=14.) * 1.7 * amp; by = fbm(p + 9.1, 5, .55, freq=14.) * 1.7 * amp
    u = (lon + np.pi) / (2 * np.pi) + bx / 360 / c; v = (np.pi / 2 - lat) / np.pi + by / 180
    s = sample(d, u, v)
    rough = fbm(p + 4., 7, .62, freq=30.)
    return lon, lat, p, s + rough * .55 * amp * smooth(3.5, 0, np.abs(s))

def places(sdf):
    """City list with weights; every point is on land."""
    r = np.random.default_rng(3)
    big = {k: v for k, v in BIG.items()}
    c = np.array([(x, y, big.get((x, y), 1.25)) for x, y in CITIES], np.float32)
    return c, r

def surface():
    lon, lat, p, s = land_field()
    ridge = fbm(p + 2.2, 7, .5, True, 5.) ; low = fbm(p + 6.6, 4, .5, freq=2.2)
    L, A = np.degrees(lon), np.degrees(lat)
    def range_(x0, y0, x1, y1, width):       # a mountain chain
        ax, ay = (x1 - x0), (y1 - y0); t = np.clip(((L - x0) * ax + (A - y0) * ay) / (ax * ax + ay * ay), 0, 1)
        return np.exp(-(((L - x0 - t * ax) * np.cos(lat)) ** 2 + (A - y0 - t * ay) ** 2) / width ** 2)
    m = sum(range_(*k) for k in [(6, 44.5, 14, 47, 1.6), (-1, 42.7, 3, 42.5, .8), (20, 49, 26, 45.5, 1.6), (15, 44.5, 22, 40, 1.4), (39, 43.4, 48, 41, 1.4), (31, 37.2, 43, 38.5, 2.4), (45, 36, 53, 29, 2.4), (52, 36, 58, 37, 1), (72, 36, 80, 31, 2.8), (80, 30, 96, 28.5, 2.6), (68, 37, 80, 42, 3), (84, 34, 100, 33, 5), (100, 32, 102, 24, 3), (86, 48, 98, 51, 2.5), (-9, 30.5, 3, 35.5, 1.8), (36, 14, 39, 7, 2.6), (35, 0, 30, -5, 2), (28, -30, 30, -27, 1.2),
        (-125, 58, -114, 48, 3.2), (-114, 48, -105, 36, 3.6), (-121, 46, -118, 36, 1.4), (-108, 28, -98, 18, 2.6), (-83, 35, -75, 42, 1.6), (-77, 6, -79, -5, 1.6), (-79, -5, -68, -18, 2.6), (-69, -18, -71, -36, 2), (-71, -36, -74, -50, 1.4), (7, 61, 15, 67, 1.8), (59, 52, 62, 66, 1.4), (137, 35.5, 140, 38, 1.2), (134, -3.6, 146, -6.5, 1.4), (148, -36, 151, -25, 1.4)])
    height = smooth(0, 6, s) * (.18 + .25 * low) + np.clip(m, 0, 1) * np.clip(ridge * .9 + .35, 0, 1) * .75 + ridge * .09
    height = np.clip(np.where(s > 0, height, 0), 0, 1)
    # Aridity: subtropical belts, continental interiors, with the wet tropics cut out.
    belt = np.exp(-((np.abs(A) - 24) / 9.5) ** 2)
    dry = belt * smooth(-.5, 3, s) * 1.15
    dry += 1.05 * np.exp(-(((L - 95) / 26) ** 2 + ((A - 41) / 6) ** 2)) + .8 * np.exp(-(((L - 62) / 14) ** 2 + ((A - 40) / 7) ** 2)) + .7 * np.exp(-(((L + 110) / 8) ** 2 + ((A - 36) / 7) ** 2))
    dry -= 1.2 * np.exp(-(((L - 100) / 22) ** 2 + ((A - 22) / 9) ** 2)) + .45 * np.exp(-(((L - 82) / 8) ** 2 + ((A - 20) / 8) ** 2)) + .8 * np.exp(-(((L + 88) / 10) ** 2 + ((A - 30) / 8) ** 2)) + .7 * np.exp(-(((L + 50) / 10) ** 2 + ((A + 22) / 8) ** 2))
    dry = np.clip(dry + low * .5 + noise(p * 40) * .12, 0, 1)
    ice = np.clip(smooth(66, 74, np.abs(A) + low * 8 + height * 14) * (s > 0) + ((A > 60) & (L > -75) & (L < -15) & (s > .8)) * 1. + (A < -65) * (s > 0) + smooth(.62, .85, height) * smooth(20, 40, np.abs(A)), 0, 1)
    png('CinematicEarthSurface', np.stack([np.clip(s / 4 * .5 + .5, 0, 1), height, dry, ice], -1))

def lights():
    H, W = 4096, 8192
    _, _, _, s = land_field()
    s = np.pad(s, 0)
    c, r = places(s)
    sd = lambda lo, la: sample(s, ((lo + 180) / 360) % 1, (90 - la) / 180)
    acc = np.zeros(H * W, np.float64)
    def splat(lo, la, w, land=.0):
        ok = sd(lo, la) > land; lo, la, w = lo[ok], la[ok], np.broadcast_to(w, ok.shape)[ok]
        x = ((lo + 180) / 360 * W) % W - .5; y = np.clip((90 - la) / 180 * H - .5, 0, H - 2)
        xi = np.floor(x).astype(np.int64); yi = np.floor(y).astype(np.int64); fx = x - xi; fy = y - yi
        for dx, wx in ((0, 1 - fx), (1, fx)):
            for dy, wy in ((0, 1 - fy), (1, fy)):
                np.add.at(acc, (yi + dy) * W + (xi + dx) % W, w * wx * wy / np.maximum(.2, np.cos(np.radians(la))))
    lon0, lat0, wt = c[:, 0].astype(float), c[:, 1].astype(float), c[:, 2].astype(float)
    # Cities: a hot core, ragged suburbs along spokes, and a scatter of satellite towns.
    for x, y, w in zip(lon0, lat0, wt):
        k = 1 / np.cos(np.radians(y)); size = .055 * w ** 1.05
        n = int(650 * w ** 1.7); a = r.uniform(0, 2 * np.pi, n); q = np.abs(r.normal(size=n)) * size
        splat(x + np.cos(a) * q * k, y + np.sin(a) * q, .55)
        spokes = r.uniform(0, 2 * np.pi, r.integers(5, 9)); n = int(1000 * w ** 1.6)
        a = r.choice(spokes, n) + r.normal(size=n) * .07; q = r.exponential(size * 2.4, n)
        splat(x + (np.cos(a) * q + r.normal(size=n) * .012) * k, y + np.sin(a) * q + r.normal(size=n) * .012, r.exponential(.5, n))
        n = int(200 * w ** 1.5); a = r.uniform(0, 2 * np.pi, n); q = r.exponential(size * 7, n)
        for j in range(5): splat(x + np.cos(a) * q * k + r.normal(size=n) * .01, y + np.sin(a) * q + r.normal(size=n) * .01, r.exponential(.55, n))
    # Smaller towns, so the network has a grain between the great cities.
    n = 26000; i = r.choice(len(c), n, p=wt ** 1.2 / (wt ** 1.2).sum()); q = r.exponential(3.4, n) + .25; a = r.uniform(0, 2 * np.pi, n)
    tx = lon0[i] + np.cos(a) * q / np.cos(np.radians(lat0[i])); ty = np.clip(lat0[i] + np.sin(a) * q, -58, 70)
    wet = _noise(tx * .8, ty * .8, tx * 0 + 3.) + .5 * _noise(tx * 2.7, ty * 2.7, tx * 0 + 8.); arid = np.exp(-((ty - 24) / 6.5) ** 2) * ((tx > -17) & (tx < 57))
    ok = (sd(tx, ty) > .02) & (r.uniform(size=n) < np.clip(.42 + wet * .9 + .5 * (sd(tx, ty) < .4), 0, 1) * (1 - .96 * arid)); tx, ty = tx[ok], ty[ok]
    tw = np.clip(r.pareto(1.3, len(tx)) * .035 + .02, 0, .9); m = 60; k = 1 / np.cos(np.radians(ty))
    for j in range(m):
        q = np.abs(r.normal(size=len(tx))) * .05 * tw ** .6; a = r.uniform(0, 2 * np.pi, len(tx)); splat(tx + np.cos(a) * q * k, ty + np.sin(a) * q, tw * .55)
    # Roads: every place to its nearest neighbours. They wander, and their light comes and goes.
    ax = np.concatenate([lon0, tx]); ay = np.concatenate([lat0, ty]); aw = np.concatenate([wt, tw * .8]); nb = len(lon0)
    def road(i, j, gain, bend):
        dx = (ax[j] - ax[i]) * np.cos(np.radians(ay[i])); dy = ay[j] - ay[i]; L = float(np.hypot(dx, dy))
        if L < .02: return
        k = 1 / np.cos(np.radians(ay[i])); e = np.linspace(0, 1, 24)
        if (sd(ax[i] + dx * e * k, ay[i] + dy * e) < 0).mean() > .10: return
        n = int(L * 300); t = r.uniform(0, 1, n).astype(np.float32); f = np.abs(np.sin(np.pi * t)) ** .6; o = t * 0 + float(r.uniform(0, 200))
        w = (_noise(t * L * .5, o, o) * .16 + _noise(t * L * 1.7, o + 9, o) * .07 + _noise(t * L * 6, o + 5, o) * .022) * min(1, L) * bend * f
        nx, ny = -dy / L, dx / L; b = np.clip(.45 + 1.5 * _noise(t * L * 2.2, o + 3, o), .06, 1.4) * r.exponential(1., n)
        splat(ax[i] + (dx * t + nx * w + r.normal(size=n) * .006) * k, ay[i] + dy * t + ny * w + r.normal(size=n) * .006, b * gain)
    done = set()
    for i in range(nb):
        q = np.hypot((lon0 - lon0[i]) * np.cos(np.radians(lat0[i])), lat0 - lat0[i])
        for j in np.argsort(q)[1:6]:
            key = (min(i, j), max(i, j))
            if q[j] < 9 and key not in done: done.add(key); road(i, j, .17 * (wt[i] * wt[j]) ** .35, 1.4)
    for i in range(nb, len(ax)):
        q = np.hypot((ax - ax[i]) * np.cos(np.radians(ay[i])), ay - ay[i])
        for j in np.argpartition(q, 4)[:4]:
            key = (min(i, j), max(i, j))
            if j != i and q[j] < 1.6 and key not in done: done.add(key); road(i, j, .13, 1.)
    # The Nile, drawn because everyone knows it.
    nile = np.array([(32.9, 24.1), (32.9, 25.1), (32.6, 25.7), (32.75, 26.15), (31.8, 26.4), (31.2, 27.2), (30.75, 28.1), (31.1, 29.1), (31.25, 30.05)]); n = 26000
    t = r.uniform(0, len(nile) - 1.001, n); q = t.astype(int); f = (t - q)[:, None]; pt = nile[q] * (1 - f) + nile[q + 1] * f + r.normal(size=(n, 2)) * .06
    splat(pt[:, 0], pt[:, 1], r.exponential(.42, n))
    n = 30000; a = r.uniform(0, 1, n) ** .6; b = r.uniform(-1, 1, n); splat(31.2 + b * a * 1.05, 30.1 + a * 1.35, r.exponential(.42, n))
    # Country towns: denser near cities and coasts, absent in deserts.
    n = 3600000; i = r.choice(len(c), n, p=wt / wt.sum()); q = r.exponential(3.1, n); a = r.uniform(0, 2 * np.pi, n)
    lo = lon0[i] + np.cos(a) * q / np.cos(np.radians(lat0[i])); la = lat0[i] + np.sin(a) * q; la = np.clip(la, -60, 72)
    pt = np.stack([lo, la, 0 * lo], -1)
    clump = _noise(lo * .9, la * .9, lo * 0 + 3.) + .6 * _noise(lo * 3.1, la * 3.1, lo * 0 + 8.) + .5 * _noise(lo * 9., la * 9., lo * 0 + 1.)
    coast = np.exp(-np.maximum(0, sd(lo, la)) / .35)
    desert = np.exp(-((la - 24) / 6.5) ** 2) * ((lo > -17) & (lo < 57)); keep = r.uniform(size=n) < np.clip(.10 + clump * 1.0 + coast * .55, 0, 1) * (1 - .93 * desert * (coast < .75))
    lo, la = lo[keep], la[keep]
    # Snap most of them into villages.
    g = 15.; vil = r.uniform(size=len(lo)) < .7; jx = _noise(np.floor(lo * g) * .7 + .3, np.floor(la * g) * .7 + .3, lo * 0) * .5
    lo = np.where(vil, (np.floor(lo * g) + .5 + jx) / g + r.normal(size=len(lo)) * .010, lo); la = np.where(vil, (np.floor(la * g) + .5 - jx) / g + r.normal(size=len(lo)) * .009, la)
    splat(lo, la, r.exponential(.34, len(lo)))
    a = acc.reshape(H, W).astype(np.float32)
    small = a.reshape(H // 4, 4, W // 4, 4).mean((1, 3))
    glow = blur(small, 2) * .5 + blur(small, 7) * .9 + blur(small, 22) * .8
    png('CinematicEarthLights', np.sqrt(a / (a + 56)))
    # Blackout order, one district at a time: R when (0..1 across 64-71 s), G soft city glow on the air.
    h = 1024; lon, lat, p = sphere(h); Lo, La = np.degrees(lon), np.degrees(lat)
    rng = np.random.default_rng(21); seeds = rng.normal(size=(5200, 3)); seeds /= np.linalg.norm(seeds, axis=1, keepdims=True)
    q = p + np.stack([fbm(p + k * 3.3, 4, .6, freq=16.) for k in range(3)], -1) * .055; q /= np.linalg.norm(q, axis=-1, keepdims=True)
    near = np.concatenate(list(pool.map(lambda y: np.argmax(q[y:y + 2].reshape(-1, 3) @ seeds.T, 1), range(0, h, 2)))).reshape(h, 2 * h)
    slon = np.degrees(np.arctan2(seeds[:, 2], seeds[:, 0])); slat = np.degrees(np.arcsin(seeds[:, 1]))
    # East to west in ragged steps: Asia, the Gulf, the Nile and Africa, then Europe, the Atlantic coast last.
    def region(lo, la):
        if lo > 92 or lo < -170: return .02
        if lo > 60: return .12 if la < 37 else .2
        if lo > 34 and la < 42: return .29
        if la < 36 and lo > -20: return .44 if lo > 22 else .53
        if lo > 24: return .64
        if lo > 9: return .74
        if lo > -12: return .84
        return .93
    base = np.array([region(a, b) for a, b in zip(slon, slat)]); when = np.clip(base + rng.normal(size=len(base)) * .035 + rng.uniform(-.045, .045, len(base)), .01, .985)
    late = rng.uniform(size=len(base)) < .035; when = np.where(late, np.clip(when + rng.uniform(.08, .2, len(base)), 0, .99), when)
    g2 = glow.reshape(h, 1, 2 * h, 1).mean((1, 3)) if glow.shape[0] == h else glow
    tint = np.clip(rng.choice([.06, .22, .52, .92], len(base), p=[.40, .27, .23, .10]) + rng.normal(size=len(base)) * .06, 0, 1)      # old sodium, warm, neutral white, new blue-white
    png('CinematicEarthGrid', np.stack([when[near].astype(np.float32), np.sqrt(np.clip(1 - np.exp(-g2 * 1.1), 0, 1)), (rng.uniform(size=len(base))[near]).astype(np.float32), blur(tint[near].astype(np.float32), 1)], -1))

def clouds():
    lon, lat, p = sphere(2048); A = np.degrees(lat)
    q = p.copy(); r = np.random.default_rng(12)
    # Weather systems: twist the domain around storm centres.
    storms = [(-34, 50, .20, 1.25), (-14, 63, .13, 1.0), (150, 42, .18, 1.2), (-150, 47, .20, 1.3), (64, 13, .065, 2.5), (131, 19, .075, 2.7), (-60, 21, .07, 2.6), (48, 61, .13, .8), (82, 60, .17, 1.),
        (70, -44, .2, -1.3), (18, -50, .2, -1.2), (-33, -47, .2, -1.3), (112, -50, .2, -1.2), (-110, -52, .2, -1.2), (165, -47, .18, -1.2), (62, -16, .06, -2.4)]
    eye = np.ones(A.shape, np.float32); body = np.zeros(A.shape, np.float32)
    for lo, la, size, turn in storms:
        lo, la = np.radians(lo), np.radians(la); c = np.array([np.cos(la) * np.cos(lo), np.sin(la), np.cos(la) * np.sin(lo)], np.float32)
        d = np.arccos(np.clip(p @ c, -1, 1)); f = np.exp(-(d / size) ** 2); a = turn * f * 1.5
        ca, sa = np.cos(a)[..., None], np.sin(a)[..., None]
        q = q * ca + np.cross(c, q) * sa + c * (q @ c)[..., None] * (1 - ca)
        body += f * (.30 if size > .12 else .55); eye *= 1 - .95 * np.exp(-(d / (size * .06)) ** 2)
    q = q + np.stack([fbm(p + k * 5.1, 4, .55, freq=9.) for k in range(3)], -1) * .050      # fronts fray as they turn
    w = np.stack([fbm(q + k * 7.1, 4, freq=2.6) for k in range(3)], -1)
    s = q * np.array([1, 1.4, 1], np.float32) + w * .40
    big = fbm(s, 9, .57, freq=3.4); wisps = fbm(s + w * .25, 7, .6, True, 6.); cells = fbm(p + w * .1, 5, .62, freq=30.); veil = fbm(p * np.array([1, 2.4, 1], np.float32) + w * .5, 7, .6, freq=5.)
    lane = .24 * np.exp(-((A - 5) / 7) ** 2) + .20 * np.exp(-((np.abs(A) - 57) / 12) ** 2) - .30 * np.exp(-((np.abs(A) - 25) / 9) ** 2)
    cover = big * 1.3 + (wisps - .3) * .34 + lane + body * .55 + cells * .10 - .13
    dense = smooth(.0, .85, cover) ** 1.1; puffs = smooth(.12, .6, cells + big * .8 + lane * .7 - .02) * .5; high = smooth(.10, .75, veil + lane * .4) * .28
    a = np.clip((np.maximum(dense * (.60 + .55 * np.clip(wisps, 0, 1)), puffs * (1 - dense * .5)) + high * (1 - dense)) * eye, 0, 1)
    png('CinematicEarthClouds', a)

def near_surface():
    """R coast, one unit of the byte range = 1.2 degrees; G, B slope of the ground to the east and north; A height."""
    s = near_field(2048); L, A, p = window(2048)
    def range_(x0, y0, x1, y1, width):
        ax, ay = (x1 - x0), (y1 - y0); t = np.clip(((L - x0) * ax + (A - y0) * ay) / (ax * ax + ay * ay), 0, 1)
        return np.exp(-(((L - x0 - t * ax) * np.cos(np.radians(A))) ** 2 + (A - y0 - t * ay) ** 2) / width ** 2)
    m = sum(k[5] * range_(*k[:5]) for k in [(6.5, 44.2, 7.3, 45.9, .75, 1.), (7.3, 45.9, 13.5, 47.1, .85, 1.), (-1.6, 42.9, 2.6, 42.5, .45, .9), (8.6, 44.4, 12.5, 43.5, .35, .5), (12.5, 43.5, 14.2, 41.8, .45, .65), (14.2, 41.8, 16.2, 39., .35, .5),
        (13.8, 45.6, 19.5, 42.4, .7, .6), (19.5, 42.4, 22., 38.8, .7, .65), (22.5, 43., 25.5, 42.7, .5, .6), (23.5, 47.8, 26., 45.6, .7, .6), (19.5, 49.2, 23., 48.4, .5, .6), (22.5, 45.5, 26., 45.5, .5, .65), (-9, 30.3, -4, 33., .8, 1.), (-4, 33., 8., 35.6, .7, .55), (-5.5, 40.4, -2.5, 41.1, .4, .45), (-3.9, 37., -2.5, 37.2, .3, .7), (-6.5, 43., -3., 43., .4, .5), (9., 42.3, 9.15, 41.9, .22, .6), (9.3, 40.2, 9.3, 39.9, .3, .35), (14.9, 37.8, 15.05, 37.75, .12, .9), (13.3, 37.9, 14.6, 37.95, .2, .35), (30.5, 37., 34.5, 37.3, .8, .7), (36., 37.8, 43.5, 38.5, 1.4, .7), (38., 43.8, 47.5, 42.2, .7, 1.), (2.8, 45.8, 3., 44.6, .6, .35), (5.5, 47., 7., 48., .4, .3)])
    r1 = fbm(p + 2.2, 9, .55, True, 34.); low = fbm(p + 6.6, 6, .5, freq=14.)
    h = smooth(0, .5, s) * (.05 + .06 * np.clip(low + .3, 0, 1)) + np.clip(m, 0, 1.1) * np.clip(r1 * .75 + .38, 0, 1.2) * smooth(0, .25, s) + (r1 * .05 + .02) * smooth(0, .3, s); h = np.clip(h, 0, 1.2)
    d = 1 / 64. ; gx = np.gradient(h, axis=1) / d / np.cos(np.radians(A)); gy = -np.gradient(h, axis=0) / d
    f = lambda a: a
    png('CinematicNearSurface', np.stack([np.clip(f(s) / 1.2 + .5, 0, 1), np.clip(f(gx) * .09 + .5, 0, 1), np.clip(f(gy) * .09 + .5, 0, 1), np.clip(f(h), 0, 1)], -1))

def near_clouds():
    """Three families, all crisp: a frontal band with fibres, broken fields of cells, and streets of small cumulus."""
    png('CinematicNearClouds', np.concatenate([_cloud_strip(*window(4096, slice(y, y + 256))) for y in range(0, 4096, 256)]))

def _cloud_strip(L, A, p):
    w = np.stack([fbm(p + k * 7.1, 4, .5, freq=9.) for k in range(3)], -1); q = p + w * .035
    big = fbm(q, 6, .5, freq=6.5); w2 = np.stack([fbm(q + k * 3.7, 4, .55, freq=60.) for k in range(3)], -1)
    # Billows: ridged noise turned inside out gives round tops with sharp creases between them.
    def billow(x, f, o, g=.55): return 1 - (fbm(x, o, g, True, f) * .9 + .1)
    b1 = billow(q + w2 * .0040, 60., 8, .60); b2 = billow(q + w2 * .0022, 170., 6, .62)
    front = np.exp(-((A - (48.6 + 2.6 * np.sin((L - 2) * .16) + 9 * w[..., 0]) ) / 2.1) ** 2) * smooth(-14, -2, L) * smooth(34, 18, L)
    front += .8 * np.exp(-((A - (29.8 + (L - 12) * .22 + 8 * w[..., 1])) / 1.2) ** 2) * smooth(6, 14, L) * smooth(38, 28, L)
    # Clear air over the western and central Mediterranean, with a frayed edge, so the coast can be read.
    fray = 1.6 * w[..., 2] + big * .9; clear = smooth(1.12, .62, np.sqrt(((L - 10.5) / 11.) ** 2 + ((A - 40.8) / 6.2) ** 2) + fray * .55)
    cover = big * 1.25 + front * .75 - .16 - .55 * clear
    thick = smooth(-.03, .30, cover + (b1 - .55) * -.55 + (b2 - .55) * -.22)
    # Fair-weather cumulus: small, separate, in streets.
    st = fbm(np.stack([p[..., 0] * 30 + p[..., 2] * 90, p[..., 1] * 140, p[..., 2] * 25 - p[..., 0] * 60], -1) + w2 * 1.2, 4, .6); cu = smooth(.24, .42, billow(p + w2 * .003, 230., 5, .6) * -.5 + .36 + st * .42 + big * .30 - .06 * front) * smooth(-.30, .12, big) * (1 - .94 * clear) * (.55 + .45 * smooth(.7, .3, b2))
    fib = fbm(np.stack([p[..., 0] * 26, p[..., 1] * 210 + w[..., 0] * 22, p[..., 2] * 30], -1), 7, .62); cirrus = smooth(.02, .55, fib + big * .5 + front * .55 - .05) * .26 * (1 - .75 * clear)
    a = np.maximum(thick * (.66 + .34 * smooth(.75, .30, b1)), cu * .72); a = np.clip(a + cirrus * (1 - a), 0, 1)
    return a.astype(np.float32)

def near_lights():
    """Burnt-out cores, grainy halos, thin threads along roads and coasts, and black between them."""
    H, W = 4096, 8192; s = near_field(2048); r = np.random.default_rng(17); acc = np.zeros(H * W, np.float64)
    sd = lambda lo, la: sample(s, np.clip((lo - LON0) / DLON, .0002, .9997), (LAT0 + DLAT - la) / DLAT)
    def splat(lo, la, w, land=.0):
        ok = (lo > LON0 + .02) & (lo < LON0 + DLON - .02) & (la > LAT0 + .02) & (la < LAT0 + DLAT - .02); lo, la, w = lo[ok], la[ok], np.broadcast_to(w, ok.shape)[ok]; ok = sd(lo, la) > land; lo, la, w = lo[ok], la[ok], w[ok]
        x = (lo - LON0) / DLON * W - .5; y = (LAT0 + DLAT - la) / DLAT * H - .5; xi = np.floor(x).astype(np.int64); yi = np.floor(y).astype(np.int64); fx = x - xi; fy = y - yi
        for dx, wx in ((0, 1 - fx), (1, fx)):
            for dy, wy in ((0, 1 - fy), (1, fy)): acc[:] += np.bincount((yi + dy) * W + xi + dx, w * wx * wy, H * W)
    N = lambda f, lo, la, o=0.: _noise((lo * f).astype(np.float32), (la * f).astype(np.float32), (lo * 0 + 3.3 + o).astype(np.float32))
    big = dict(BIG); C = np.array([(x, y, big.get((x, y), 1.25)) for x, y in CITIES if LON0 - 1 < x < LON0 + DLON + 1 and LAT0 - 1 < y < LAT0 + DLAT + 1], float)
    # Towns: rank-size, thick where people live, scarce in desert and mountain.
    n = 60000; i = r.choice(len(C), n, p=C[:, 2] ** .8 / (C[:, 2] ** .8).sum()); q = r.gamma(1.6, 1.7, n); a = r.uniform(0, 2 * np.pi, n); tx = C[i, 0] + np.cos(a) * q / np.cos(np.radians(C[i, 1])); ty = C[i, 1] + np.sin(a) * q
    ok = (tx > LON0) & (tx < LON0 + DLON) & (ty > LAT0) & (ty < LAT0 + DLAT); tx, ty = tx[ok], ty[ok]; d = sd(tx, ty)
    desert = smooth(35.6, 33.8, ty) * (tx < 36) * (1 - np.exp(-np.maximum(0, d) / .25)); wealth = .30 + .9 * N(.45, tx, ty) + .5 * N(1.7, tx, ty, 5.) + .55 * np.exp(-np.maximum(0, d) / .10)
    ok = (d > .01) & (r.uniform(size=len(tx)) < np.clip(wealth, 0.02, 1) * (1 - .985 * desert)); tx, ty = tx[ok], ty[ok]; tw = np.clip((1 - r.uniform(size=len(tx))) ** (-1 / 1.25) * .011, 0, .8)      # most are villages; few are towns
    print('towns', len(tx), flush=True)
    X = np.concatenate([C[:, 0], tx]); Y = np.concatenate([C[:, 1], ty]); Z = np.concatenate([C[:, 2] * 1.0, tw])
    # Blocks of light. A city's edge is decided by noise, not by a radius: districts, parks, dark hills.
    tot = np.clip((Z ** 1.45 * 26000).astype(int), 5, 300000); idx = np.repeat(np.arange(len(X)), tot); m = len(idx); z = Z[idx]; k = 1 / np.cos(np.radians(Y[idx])); print('blocks', m, flush=True)
    step = 6000000
    for j in range(0, m, step):
        I = idx[j:j + step]; zz = z[j:j + step]; kk = k[j:j + step]; c = len(I); R0 = .030 * zz ** .55
        rad = R0 * (1 / np.maximum(r.uniform(size=c), 2e-3) ** .72 - 1) * .55; a = r.uniform(0, 2 * np.pi, c); lo = X[I] + np.cos(a) * rad * kk; la = Y[I] + np.sin(a) * rad; far = rad / R0
        grow = N(9., lo, la) + .7 * N(27., lo, la, 2.) + .5 * N(80., lo, la, 7.); keep = r.uniform(size=c) < np.clip(1.15 - far * .10 + grow * (.35 + far * .55), 0, 1) * np.exp(-np.maximum(0, far - 7) / 5)
        splat(lo[keep], la[keep], (r.lognormal(-.6, .95, c) * .16)[keep] * (1 + (2.0 + 5.0 * smooth(1.5, 2.6, zz[keep])) * np.exp(-(far[keep] / .6) ** 2)))
    # Farms, lanes and ribbon villages: grain too fine to be dots, thick in the plains and along the coasts, gone in the hills.
    n = 9000000; i = r.choice(len(X), n, p=(Z ** .55) / (Z ** .55).sum()); q = r.exponential(.42, n); a = r.uniform(0, 2 * np.pi, n); lo = X[i] + np.cos(a) * q / np.cos(np.radians(Y[i])); la = Y[i] + np.sin(a) * q
    where = np.clip(.02 + 1.1 * N(1.3, lo, la, 4.) + .9 * N(5., lo, la, 6.) + .8 * N(19., lo, la, 9.) + .7 * N(60., lo, la, 12.), 0, 1.4); keep = r.uniform(size=n) < where; splat(lo[keep], la[keep], r.lognormal(-1.2, 1.1, int(keep.sum())) * .062)
    # The shore road: a thin sharp thread of light that draws the coast.
    n = 5000000; lo = r.uniform(LON0, LON0 + DLON, n); la = r.uniform(LAT0, LAT0 + DLAT, n); d = sd(lo, la); live = np.clip(.15 + 1.6 * N(.7, lo, la, 15.) + .9 * N(4., lo, la, 17.) + .6 * N(24., lo, la, 18.), 0, 1.3) * smooth(30.2, 33., la + 2.6 * (lo > 19)) ; keep = (d > .004) & (d < .045) & (r.uniform(size=n) < live); splat(lo[keep], la[keep], r.lognormal(-.8, 1., int(keep.sum())) * .30)
    # Threads: each place to a few neighbours, bending, with light that thins away from the ends.
    nb = len(C); done = set(); pts = []
    def road(i, j, gain, bend):
        c = np.cos(np.radians(Y[i])); dx = (X[j] - X[i]) * c; dy = Y[j] - Y[i]; Ln = float(np.hypot(dx, dy))
        if Ln < .02: return
        e = np.linspace(0, 1, 24)
        if (sd(np.clip(X[i] + dx * e / c, LON0, LON0 + DLON), np.clip(Y[i] + dy * e, LAT0, LAT0 + DLAT)) < 0).mean() > .08: return
        n = int(Ln * 1500); t = r.uniform(0, 1, n).astype(np.float32); f = np.abs(np.sin(np.pi * t)) ** .6; o = t * 0 + float(r.uniform(0, 200))
        w = (_noise(t * Ln * .8, o, o) * .13 + _noise(t * Ln * 2.7, o + 9, o) * .05 + _noise(t * Ln * 9, o + 5, o) * .014) * min(1, Ln) * bend * f; nx, ny = -dy / Ln, dx / Ln
        lum = np.clip(.42 + 1.3 * _noise(t * Ln * 3.2, o + 3, o), .03, 1.4) * r.lognormal(-.5, .9, n) * (.45 + .55 * np.abs(2 * t - 1))
        pts.append(np.stack([X[i] + (dx * t + nx * w + r.normal(size=n) * .0022) / c, Y[i] + dy * t + ny * w + r.normal(size=n) * .0022, lum * gain]))
    cy = np.cos(np.radians(Y))
    for i in range(nb):
        q = np.hypot((C[:, 0] - C[i, 0]) * cy[i], C[:, 1] - C[i, 1])
        for j in np.argsort(q)[1:6]:
            key = (min(i, j), max(i, j))
            if q[j] < 7 and key not in done: done.add(key); road(i, j, .050 * (Z[i] * Z[j]) ** .3, 1.3)
    cell = {}
    for i in range(len(X)): cell.setdefault((int(X[i]), int(Y[i])), []).append(i)
    order = [i for i in range(nb, len(X)) if Z[i] > .026]
    for i in order:
        near = [j for a in (-1, 0, 1) for b in (-1, 0, 1) for j in cell.get((int(X[i]) + a, int(Y[i]) + b), ()) if j != i and Z[j] > .026]
        if not near: continue
        near = np.array(near); q = np.hypot((X[near] - X[i]) * cy[i], Y[near] - Y[i])
        for j in near[np.argsort(q)[:3]]:
            key = (min(i, j), max(i, j))
            if key not in done: done.add(key); road(i, j, .030, 1.)
    P = np.concatenate(pts, 1); print('threads', P.shape, flush=True)
    for j in range(0, P.shape[1], step): splat(*P[:, j:j + step])
    # The Nile valley and delta.
    nile = np.array([(31.2, 28.0), (30.75, 28.3), (31.1, 29.1), (31.25, 30.05)]); n = 120000; t = r.uniform(0, len(nile) - 1.001, n); q = t.astype(int); f = (t - q)[:, None]; v = nile[q] * (1 - f) + nile[q + 1] * f + r.normal(size=(n, 2)) * .05; splat(v[:, 0], v[:, 1], r.lognormal(-.8, .9, n) * .05)
    n = 420000; a = r.uniform(0, 1, n) ** .75; b = r.uniform(-1, 1, n); v = np.stack([31.2 + b * a * 1.05, 30.1 + a * 1.35]); g = N(30., *v) + .6 * N(90., *v); keep = r.uniform(size=n) < np.clip(-.02 + g * 1.5 + .8 * N(12., *v), 0, 1); splat(v[0][keep], v[1][keep], (r.lognormal(-1., 1.2, n) * .20)[keep])
    a = acc.reshape(H, W).astype(np.float32); a = a + blur(a, 1) * .16 + blur(a, 3) * .06
    print('light', np.percentile(a, [50, 80, 90, 97, 99, 99.7]), flush=True); png('CinematicNearLights', np.sqrt(a / (a + 14)))

# ---- Airless bodies ---------------------------------------------------------
def moon():
    H = 2048; W = H * 2; lon, lat, p = sphere(H); r = np.random.default_rng(5)
    h = fbm(p, 9, .55, freq=5.) * .012 + fbm(p + 3, 5, .5, True, 9.) * .004; ray = np.zeros((H, W), np.float32); rough = fbm(p + 8, 6, .6, freq=22.)
    n = 26000; size = .0016 * (1 - r.uniform(size=n)) ** (-1 / 1.75); size = np.clip(size, 0, .11); size = np.sort(size)[::-1]
    c = r.normal(size=(n, 3)); c /= np.linalg.norm(c, axis=1, keepdims=True); fresh = r.uniform(size=n) ** 2.2
    for i in range(n):
        R = size[i]; la = np.arcsin(c[i, 1]); lo = np.arctan2(c[i, 2], c[i, 0]); reach = R * 2.4
        bright = fresh[i] > .82 and R > .008; ext = R * 9 if bright else reach
        y0 = max(0, int((np.pi / 2 - la - ext) / np.pi * H)); y1 = min(H, int((np.pi / 2 - la + ext) / np.pi * H) + 2)
        hw = min(W // 2, int(ext / max(.03, np.cos(min(np.pi / 2, abs(la) + ext))) / (2 * np.pi) * W) + 2); xc = int((lo + np.pi) / (2 * np.pi) * W)
        xs = np.arange(xc - hw, xc + hw) % W; q = p[y0:y1][:, xs]
        d = np.sqrt(np.maximum(0, 2 - 2 * (q @ c[i].astype(np.float32)))) / R; d = d * (1 + rough[y0:y1][:, xs] * min(.42, 1.0 * R ** .25) + .10 * rough[y0:y1][:, xs])
        deep = .20 * R / (1 + R * 16); soft = .35 + .65 * fresh[i]
        bowl = np.where(d < 1, (np.maximum(d, .38 if R > .02 else 0) ** 2 - 1) * deep * 1.0, 0)
        rim = deep * (.42 + rough[y0:y1][:, xs] * .5) * np.exp(-((d - 1) / (.16 if R < .04 else .22)) ** 2) + deep * .30 * np.exp(-np.maximum(0, d - 1) * 3.2) * (d > 1)
        peak = deep * .5 * np.exp(-(d / .13) ** 2) if R > .03 else 0
        h[np.ix_(range(y0, y1), xs)] = np.where(d < 1, h[y0:y1][:, xs] * (1 - .6 * soft), h[y0:y1][:, xs]) + (bowl + rim + peak) * soft
        if bright:
            u = q - c[i]; t1 = np.cross(c[i], [0, 1, .1]); t1 /= np.linalg.norm(t1); t2 = np.cross(c[i], t1); an = np.arctan2(u @ t2, u @ t1)
            k = _noise((np.cos(an) * 5 + 20).astype(np.float32), (np.sin(an) * 5 + 20).astype(np.float32), an * 0 + i * .37)
            ray[np.ix_(range(y0, y1), xs)] += (np.clip(k * 2.2 + .1, 0, 1) * np.exp(-d * .42) * smooth(9, 5, d) + .8 * np.exp(-(d / 1.3) ** 2)) * (fresh[i] - .7) * 2
    mare = smooth(.10, .34, fbm(p + 1.3, 5, .5, freq=1.5) + .10 * p[..., 0]); h *= 1 - .35 * mare
    dlat = np.pi / H; gy = (np.roll(h, 1, 0) - np.roll(h, -1, 0)) / (2 * dlat); gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / (2 * dlat * np.maximum(.05, np.cos(lat)))
    al = np.clip(.56 - mare * .27 + np.clip(ray, 0, .4) * .8 + fbm(p + 5, 6, .6, freq=12.) * .16, 0, 1)
    png('CinematicMoon', np.stack([np.clip(gx * .6 + .5, 0, 1), np.clip(gy * .6 + .5, 0, 1), al], -1))

def rock():
    """Tiling noise: R fbm, G ridged, B cell edges, A fine grain."""
    n = 1024; y, x = np.mgrid[0:n, 0:n].astype(np.float32) / n
    def tile(f, oct, gain, ridged, seed):
        v = np.zeros((n, n), np.float32); a = .5
        for o in range(oct):
            k = f << o; g = np.random.default_rng(seed + o).uniform(0, 2 * np.pi, (k, k)); X, Y = x * k, y * k; xi, yi = X.astype(int), Y.astype(int); fx, fy = X - xi, Y - yi
            u, w = (t * t * t * (t * (t * 6 - 15) + 10) for t in (fx, fy)); s = 0
            for i in (0, 1):
                for j in (0, 1):
                    th = g[(yi + j) % k, (xi + i) % k]; s = s + (np.cos(th) * (fx - i) + np.sin(th) * (fy - j)) * (u if i else 1 - u) * (w if j else 1 - w)
            s = s * 1.4; v += a * ((1 - 2 * np.abs(s)) if ridged else s); a *= gain
        return v
    def cells(k, seed):
        g = np.random.default_rng(seed).uniform(0, 1, (k, k, 2)); wx = x + tile(6, 4, .5, False, 90) * .035; wy = y + tile(6, 4, .5, False, 95) * .035
        X, Y = wx * k, wy * k; xi, yi = np.floor(X).astype(int), np.floor(Y).astype(int); d1 = np.full((n, n), 9.); d2 = d1.copy()
        for i in range(-2, 3):
            for j in range(-2, 3):
                q = g[(yi + j) % k, (xi + i) % k]; d = np.hypot(xi + i + q[..., 0] - X, yi + j + q[..., 1] - Y); d2 = np.where(d < d1, d1, np.minimum(d2, d)); d1 = np.minimum(d1, d)
        return d2 - d1
    norm = lambda a: (a - np.percentile(a, .5)) / (np.percentile(a, 99.5) - np.percentile(a, .5))
    png('CinematicRock', np.stack([norm(tile(4, 8, .55, False, 1)), norm(tile(4, 8, .55, True, 30)), np.clip(cells(9, 4) * 1.3, 0, 1), norm(tile(24, 5, .7, False, 60))], -1))

def galaxy():
    """The unresolved Milky Way. Row 0 is +Y; the band lies on the equator and the shader tilts it."""
    lon, lat, p = sphere(1024); A = np.degrees(lat); w = fbm(p + 2, 6, .55, freq=2.5)
    core = np.exp(-(np.degrees(lon) / 38) ** 2); band = np.exp(-((A + w * 9) / (6.5 + 9 * core)) ** 2) * (.42 + 1.1 * core) + .16 * np.exp(-(A / 24) ** 2)
    dust = smooth(.10, .62, fbm(p + 7, 8, .58, True, 3.2) * 1.0 + .35 * np.exp(-((A - 1.5 + w * 13) / 4.5) ** 2) - .05) * np.exp(-((A + w * 7) / 13) ** 2)
    cloud = np.clip(.72 + fbm(p + 11, 7, .6, freq=7.) * 1.3, 0, 2); v = band * cloud * (1 - .88 * dust)
    warm = np.clip(core * 1.2 + dust * .5, 0, 1)[..., None]; col = np.array([.62, .74, 1.]) * (1 - warm) + np.array([1., .78, .55]) * warm
    neb = np.clip(fbm(p + 21, 6, .55, freq=6.) - .22, 0, 1) * np.exp(-(A / 6) ** 2)
    c = v[..., None] * col + neb[..., None] * np.array([.9, .16, .22]) * 1.2
    png('CinematicGalaxy', np.sqrt(np.clip(c * .62, 0, 1)))

if __name__ == '__main__':
    for name in sys.argv[1:] or ['surface', 'lights', 'clouds', 'near_surface', 'near_clouds', 'near_lights', 'moon', 'rock', 'galaxy']: globals()[name]()
