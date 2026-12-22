"""Tileable surface textures. Run: Blender -b --factory-startup -P Art/make_textures.py [-- name ...]

Normal maps are stored as plain vectors, so their mips shorten where detail is lost; the hull shader turns
that shortfall into roughness. U runs along the ship.
  *Normal  RGB normal, A cavity (1 = flush, 0 = bottom of a groove)
  *Mask    R tone per panel, G roughness, B exposed panel edges (paint chips here first), A occlusion
  HullMicro R soot streaks (run along U), G scratches, B cloudy grime, A fine grain
"""
import os, sys, random, numpy as np, bpy
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../Assets/Aetherdrift/Textures')
only = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []

def save(name, *ch):
    if only and name not in only: return
    rgba = np.dstack([np.broadcast_to(c, ch[0].shape) for c in ch] + ([np.ones_like(ch[0])] if len(ch) == 3 else [])); h, w, _ = rgba.shape
    im = bpy.data.images.new(name, w, h, alpha=True, is_data=True); im.alpha_mode = 'CHANNEL_PACKED'
    im.pixels.foreach_set(np.clip(rgba, 0, 1).astype('f4').ravel()); im.filepath_raw = f'{OUT}/{name}.png'; im.file_format = 'PNG'; im.save(); print('TEX', name, rgba.shape)

def noise(n, beta, seed, lo=0, aniso=1.):
    """Fractal noise. aniso > 1 stretches it along x."""
    r = np.random.default_rng(seed); f = np.fft.fft2(r.standard_normal((n, n))); kx, ky = np.meshgrid(np.fft.fftfreq(n) * n, np.fft.fftfreq(n) * n); k = np.hypot(kx * aniso, ky)
    k[0, 0] = 1; f = f / k ** beta; f[k <= lo] = 0; f[0, 0] = 0; x = np.real(np.fft.ifft2(f)); lo, hi = np.percentile(x, (.2, 99.8)); return np.clip((x - lo) / (hi - lo), 0, 1)

def blur(x, r):
    n = x.shape[0]; k = np.exp(-.5 * (np.minimum(np.arange(n), n - np.arange(n)) / r) ** 2); k /= k.sum(); f = np.fft.fft(k); return np.real(np.fft.ifft2(np.fft.fft2(x) * f[:, None] * f[None]))

def normals(h, s):
    nx, ny = (np.roll(h, 1, 1) - np.roll(h, -1, 1)) * s, (np.roll(h, 1, 0) - np.roll(h, -1, 0)) * s; L = np.sqrt(nx * nx + ny * ny + 1); return nx / L * .5 + .5, ny / L * .5 + .5, .5 / L + .5

ss = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
def sdbox(X, Y, cx, cy, hx, hy, r): qx, qy = np.abs(X - cx) - hx + r, np.abs(Y - cy) - hy + r; return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r


def hull(N=2048, seed=5):
    R = random.Random(seed); H = np.ones((N, N)); tone = np.full((N, N), .5); rough = np.full((N, N), .5); edge = np.zeros((N, N)); cav = np.ones((N, N))
    def panel(x0, y0, x1, y1):
        w, h = x1 - x0, y1 - y0; Y, X = np.mgrid[y0:y1, x0:x1].astype(float); cx, cy = (x0 + x1 - 1) / 2, (y0 + y1 - 1) / 2; d = sdbox(X, Y, cx, cy, w / 2 - 1.5, h / 2 - 1.5, R.choice((3, 3, 9)))
        seam = ss(-3.2, .4, d); lev = R.choice((0, 0, 0, .35, -.3)); z = lev - seam * 2.2; c = 1 - seam; t = R.gauss(.5, .16); g = R.uniform(.3, .7); e = np.exp(-np.maximum(-d - 2, 0) / 9.) * (1 - seam)
        tt = np.full_like(z, t); rr = np.full_like(z, g)
        def recess(cx, cy, hx, hy, r, depth, bev=5.):
            nonlocal z, c; q = sdbox(X, Y, cx, cy, hx, hy, r); k = ss(bev, -bev, q); z = z + depth * k; c = np.minimum(c, 1 - .55 * np.exp(-np.abs(q) / 3) - .25 * k * (depth < 0)); return q, k
        kind = R.random(); m = min(w, h)
        if m > 60:
            if kind < .16:                                 # access hatch, with hinges and a latch
                hx, hy = min(w * .3, 90), min(h * .33, 60); q, k = recess(cx, cy, hx, hy, 12, .5); z -= 1.4 * np.exp(-(q / 2.) ** 2); tt = tt + .12 * k
                for s in (-1, 1): recess(cx + s * hx * .55, cy - hy, 9, 4, 2, 1.1, 2.)
                recess(cx, cy + hy * .6, 12, 3.5, 3, -1.2, 2.)
            elif kind < .28 and w > 110:                   # louvred vent
                hx, hy = min(w * .32, 110), min(h * .34, 52); q, k = recess(cx, cy, hx, hy, 6, -1.0, 4.); z += k * 1.6 * (np.abs(((Y - cy) / 13.) % 1 - .5) * 2 - .5); c = c * (1 - .5 * k * (((Y - cy) / 13.) % 1 < .4)); tt = tt - .15 * k
            elif kind < .36:                               # round port
                rr0 = m * .24; q = np.hypot(X - cx, Y - cy) - rr0; z = z + .9 * ss(4, -4, np.abs(q) - 7) - .7 * ss(3, -3, q + 12); c = np.minimum(c, 1 - .5 * np.exp(-np.abs(np.abs(q) - 8) / 3))
            elif kind < .46 and w > 150:                   # stiffening ribs along the panel
                for k in range(R.choice((2, 3, 4))): yy = y0 + h * (k + 1.) / 5.2 + 8; recess(cx, yy, w * .4, 4.5, 4, 1.0, 3.)
            elif kind < .54:                               # raised doubler plate
                recess(cx + w * R.uniform(-.12, .12), cy + h * R.uniform(-.12, .12), w * R.uniform(.2, .32), h * R.uniform(.2, .32), 8, .9, 2.5)
            # the rest stay calm
            if R.random() < .55:                           # flush fasteners round the edge
                p = R.choice((22, 28, 34)); k = np.zeros_like(z)
                fx, fy = (X - x0 - 11) % p, (Y - y0 - 11) % p; nx, ny = np.minimum(fx, p - fx), np.minimum(fy, p - fy); inx, iny = (X - x0 > 6) & (x1 - X > 9), (Y - y0 > 6) & (y1 - Y > 9)
                for dist in (np.hypot(nx, Y - y0 - 11), np.hypot(nx, y1 - 12 - Y), np.hypot(ny, X - x0 - 11), np.hypot(ny, x1 - 12 - X)): k = np.maximum(k, ss(4.2, 2.6, dist) * inx * iny)
                z = z + .7 * k; c = c * (1 - .15 * k)
        s = np.s_[y0:y1, x0:x1]; H[s] = z; cav[s] = c; tone[s] = tt; rough[s] = rr; edge[s] = e
    def split(x0, y0, x1, y1, d):
        w, h = x1 - x0, y1 - y0; big = max(w / 1.7, h)
        if big < 95 or (d <= 4 and big < 330 and R.random() < .34) or d == 0: panel(x0, y0, x1, y1); return
        k = R.choice((.33, .4, .5, .5, .6, .67))
        if w / 1.7 > h * R.uniform(.8, 1.25): m = int(x0 + w * k); split(x0, y0, m, y1, d - 1); split(m, y0, x1, y1, d - 1)
        else: m = int(y0 + h * k); split(x0, y0, x1, m, d - 1); split(x0, m, x1, y1, d - 1)
    split(0, 0, N, N, 9)
    dents = noise(N, 1.9, 21, 6); H = H + dents * 5.0; nx, ny, nz = normals(H, .52)
    save('HullDetailNormal', nx, ny, nz, cav); wide = blur(cav, 9); save('HullDetailMask', np.clip(tone, 0, 1), rough, edge, np.clip(1 - (1 - wide) * 2.0, 0, 1) * (.5 + .5 * cav))


def micro(N=1024):
    st = noise(N, .85, 31, 1, 34.); st = ss(.46, .92, st * .75 + noise(N, 1.2, 32, 1, 5.) * .32); R = np.random.default_rng(4); sc = np.zeros((N, N))
    for _ in range(520):                                   # hairline scratches, mostly along the hull
        x, y = R.uniform(0, N, 2); a = R.normal(0, .35) if R.random() < .7 else R.uniform(0, 3.14); l = int(R.uniform(12, 150)); t = np.arange(l); X, Y = ((x + np.cos(a) * t) % N).astype(int), ((y + np.sin(a) * t + 2 * np.sin(t / 60.)) % N).astype(int); sc[Y, X] = np.maximum(sc[Y, X], R.uniform(.25, 1.) * np.sin(np.pi * (t + 1) / (l + 1)))
    save('HullMicro', st, np.clip(blur(sc, .7) * 1.7, 0, 1), noise(N, 1.55, 33, 1), noise(N, .55, 34, 8))


def shell(N=1024):
    """Lamplighter ceramic: poured, not plated. Long shallow flutes, crackle glaze, pits."""
    y = np.arange(N)[:, None] / N; warp = noise(N, 2., 41, 0, 3.); fl = np.abs(np.sin(np.pi * (6 * y + warp * .7))); flute = ss(.0, .16, fl)
    R = np.random.default_rng(6); best = np.full((N, N), 1e9); sec = best.copy(); Y, X = np.mgrid[0:N, 0:N]; jx, jy = (noise(N, 1.9, 42, 2) - .5) * 70, (noise(N, 1.9, 43, 2) - .5) * 70
    for px, py in R.uniform(0, N, (150, 2)): dx, dy = np.abs(X + jx - px) % N, np.abs(Y + jy - py) % N; d = np.hypot(np.minimum(dx, N - dx) * .7, np.minimum(dy, N - dy)); sec = np.where(d < best, best, np.minimum(sec, d)); best = np.minimum(best, d)
    crack = np.exp(-((sec - best) / 2.6) ** 2) * ss(.35, .6, noise(N, 1.7, 44, 1)); pits = ss(.80, .93, noise(N, .9, 45, 12)); H = flute * 1.4 - crack * 1.3 - pits * 1.1 + noise(N, 1.9, 46, 2) * 5; cav = np.clip(1 - (1 - flute) * .5 - crack * .7 - pits * .5, 0, 1); nx, ny, nz = normals(H, .5)
    save('ShellNormal', nx, ny, nz, cav); save('ShellMask', noise(N, 1.8, 47, 1), np.clip(noise(N, 1.3, 48, 1) * .7 + pits * .4, 0, 1), np.clip(crack + pits * .5, 0, 1), np.clip(blur(cav, 5) * 1.05, 0, 1))


def rock(N=1024):
    y = np.arange(N)[:, None] / N; w = noise(N, 1.9, 51, 0); strata = noise(N, 1.5, 52, 1, 5.); band = np.abs(np.sin(np.pi * (9 * y + w * 2.2 + strata * .5))); H = noise(N, 1.75, 53, 1) * 40 + noise(N, 1.1, 55, 6) * 3.5 + strata * 14 + ss(.0, .5, band) * 3; R = np.random.default_rng(9); Y, X = np.mgrid[0:N, 0:N]
    for _ in range(230):
        px, py = R.uniform(0, N, 2); r = 5 * R.pareto(1.5) + 5; r = min(r, 80); dx, dy = np.abs(X - px), np.abs(Y - py); d = np.hypot(np.minimum(dx, N - dx), np.minimum(dy, N - dy)) / r; H += np.where(d < 1, (d * d - 1) * r * .30, 0) + np.exp(-((d - 1.05) / .2) ** 2) * r * .11
    cav = np.clip(.5 + (H - blur(H, 9)) * .10, 0, 1); nx, ny, nz = normals(H, .55)
    save('RockNormal', nx, ny, nz, cav); save('RockMask', np.clip(strata * .6 + w * .4, 0, 1), noise(N, 1.0, 54, 3), np.clip((cav - .6) * 2.5, 0, 1), np.clip(.35 + cav * .8, 0, 1))


def wisps():
    a, b, c = noise0(512, 1.75, 11, 1), noise0(512, 1.6, 12, 2), noise0(512, 1.35, 13, 4); save('Wisps', a, b, c, 1 - np.abs(noise0(512, 1.6, 14, 2) * 2 - 1))
def noise0(n, beta, seed, lo=0):                           # the sky depends on this exact pattern
    r = np.random.default_rng(seed); f = np.fft.fft2(r.standard_normal((n, n))); k = np.hypot(*np.meshgrid(np.fft.fftfreq(n) * n, np.fft.fftfreq(n) * n))
    k[0, 0] = 1; f = f / k ** beta; f[k <= lo] = 0; f[0, 0] = 0; x = np.real(np.fft.ifft2(f)); x -= x.min(); return x / x.max()
hull(); micro(); shell(); rock(); wisps()
