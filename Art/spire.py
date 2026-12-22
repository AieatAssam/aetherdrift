"""The Vesper's great spire, seen from a few metres: the carving her own model leaves out. It is laid over the tower
that vesper.py builds (same numbers), and only the film of the Broker uses it.

  blender -b -P Art/spire.py        writes Models/VesperSpire.bin"""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gothic import *

FOOT, W, H, TIERS, TALL = V(0, 1.24, -2.42), .50, 1.42, 4, .82
ROUND = np.array([(math.cos(a) * .5, math.sin(a) * .5) for a in np.linspace(0, TAU, 6, endpoint=False)])


def crocket(M, p, out, s):
    """One hooked leaf: a stalk that leaves the rib and curls up into a bud."""
    a = p + out * s * .55 + UP * s * .10; b = p + out * s * .95 + UP * s * .55; M.beam(p - out * s * .2, a, s * .34, s * .30, s * .04, .6, up=UP, w2=s * .30, h2=s * .26, mat=TRIM)
    M.beam(a - out * s * .1, b, s * .30, s * .26, s * .04, .6, up=out, w2=s * .36, h2=s * .34, mat=TRIM); M.lathe(b - UP * s * .10 - out * s * .06, b + UP * s * .42 - out * s * .22, [(0, s * .14), (.35, s * .27), (.7, s * .22), (1, s * .02)], 6, .65, mat=TRIM)


def finial(M, p, s):
    M.lathe(p - UP * s * .3, p + UP * s * 1.5, [(0, s * .12), (.2, s * .16), (.25, s * .34), (.32, s * .34), (.38, s * .12), (.62, s * .10), (.70, s * .30), (.80, s * .22), (1, s * .01)], 8, .62, mat=TRIM)
    for k in range(4): a = TAU * k / 4 + TAU / 8; crocket(M, p + UP * s * .5, V(math.cos(a), 0, math.sin(a)), s * .55)


def wire(M, pts, w, tone=.55, mat=STEEL, closed=False, ups=None): M.sweep(np.asarray(pts, float), ROUND * w, ups=ups, closed=closed, smooth=True, tone=tone, mat=mat, cap=False)


def gablet(M, o, X, N, w, h, s, depth):
    """A little gable with a trefoil cut in it, leaves along its slopes and a bud on its point."""
    hole = [(math.cos(a) * w * .13 * (1 + .28 * math.cos(3 * (a - math.pi / 2))), h * .36 + math.sin(a) * w * .13 * (1 + .28 * math.cos(3 * (a - math.pi / 2)))) for a in np.linspace(0, TAU, 15, endpoint=False)]
    M.extrude([(-w / 2, 0), (w / 2, 0), (0, h)], o, X, UP, depth, depth * .12, .6, [np.array(hole)], mat=TRIM)
    for sx in (1, -1):
        wire(M, [o + X * sx * w * .53 + N * depth * .3, o + UP * h * 1.03 + N * depth * .3], depth * .55, .65, TRIM, ups=N)
        for t in (.22, .45, .68): crocket(M, o + X * sx * w / 2 * (1 - t) + UP * h * t, unit(X * sx * h + UP * w / 2), s)
    finial(M, o + UP * h * 1.02, s * 1.1)


def pinnacle_rich(M, c, w, h):
    for q in range(4):
        a = TAU * q / 4; N = V(math.cos(a), 0, math.sin(a)); X = np.cross(UP, N)
        # a panelled shaft: tall plates with a blind light in each face
        y = np.linspace(0, h * .285, 4); fw = w * .70
        M.extrude([(-fw / 2, 0), (fw / 2, 0), (fw / 2, h * .285), (-fw / 2, h * .285)], c + N * w * .345, X, UP, w * .07, w * .012, .55, [lancet(fw * .52, h * .23, 4) + (0, h * .025)], mat=STEEL, back=False)
        M.box(c + N * w * .33 + UP * h * .012, (w * .80, h * .02, w * .16), w * .015, .6, fwd=N, mat=TRIM)
        gablet(M, c + N * w * .47 + UP * h * .30, X, N, w * .80, h * .15, w * .10, w * .07)
        e = unit(N + X); r = lambda t: w * np.interp(t, [.36, 1.], [.56, .05])
        for t in np.linspace(.47, .92, 6): crocket(M, c + UP * h * t + e * r(t) * .98, e, w * .20 * (1.15 - t * .6))
    finial(M, c + UP * h * 1.02, w * .20)


def tracery(M, o, X, N, lw, lh):
    """Two small lights under a ring, in the head of one opening; shafts with caps at its sides."""
    P = lambda x, y, z=0.: o + X * x + UP * y + N * z; t = lw * .085
    for s in (1, -1):
        arc = lancet(lw * .46, lh * .60, 5)[1:]; arc = np.vstack((arc, [(-lw * .23, 0)])); wire(M, [P(s * lw * .25 + x, y + lh * .02) for x, y in arc], t, .6, TRIM, ups=N)
        M.lathe(P(s * lw * .56, 0, .004), P(s * lw * .56, lh * .62, .004), [(0, lw * .13), (.03, lw * .13), (.05, lw * .075), (.93, lw * .070), (.95, lw * .10), (1, lw * .14)], 8, .55, mat=STEEL)
    c = lh * .735; wire(M, [P(math.cos(a) * lw * .17, c + math.sin(a) * lw * .17) for a in np.linspace(0, TAU, 14, endpoint=False)], t, .6, TRIM, True, N)
    for k in range(4): a = TAU * k / 4 + TAU / 8; wire(M, [P(0, c), P(math.cos(a) * lw * .16, c + math.sin(a) * lw * .16)], t * .7, .6, TRIM, ups=N)
    for y in (.17, .34): M.beam(P(-lw * .5, lh * y), P(lw * .5, lh * y), t * .7, t * .7, t * .1, .5, up=UP, mat=STEEL)
    hood = lancet(lw * 1.34, lh * 1.055, 7); hood = hood[2:-0 or None]; hood = np.array([q for q in hood if q[1] > lh * .60]); wire(M, [P(x, y, .006) for x, y in hood], lw * .13, .65, TRIM, ups=N)
    for s in (1, -1): M.box(P(s * lw * .66, lh * .60, .006), (lw * .22, lw * .18, lw * .22), lw * .02, .6, fwd=N, mat=TRIM)


def crown(M):
    R = M.rng; y = 0.; ww = W; share = np.array([1.25, 1., .78, .6]); share = share / share.sum() * H
    for k in range(TIERS):
        th = share[k]; o = FOOT + UP * y; nk = max(1, 4 - (k > 0) - (k > 2)); wide = ww * .80; lw = wide / nk * .56; lh = th * .955 * .84
        for q in range(4):
            a = TAU * q / 4; N = V(math.cos(a), 0, math.sin(a)); X = np.cross(UP, N); f = o + N * ww * .435
            for i in range(nk): tracery(M, f + X * ((i + .5) * wide / nk - wide / 2) + UP * th * .955 * .07 + N * ww * .012, X, N, lw, lh)
            # corbels under the string course, and the rail that keeps people on the gallery
            for x in np.linspace(-.45, .45, int(ww / .021)): M.box(o + N * ww * .515 + X * x * ww + UP * th * .945, (.009, .013, .018), .0015, R.uniform(.45, .65), fwd=N, taper=1.25, mat=TRIM)
            e = ww * .535; base = o + UP * (th * .985 + ww * .045) + N * e
            for x in np.linspace(-.92, .92, int(ww / .032)): M.beam(base + X * x * e, base + X * x * e + UP * .034, .0026, .0026, .0004, .5, up=N, mat=STEEL)
            for hh in (.018, .034): M.beam(base - X * e * .95 + UP * hh, base + X * e * .95 + UP * hh, .0026, .0022, .0004, .5, up=UP, mat=STEEL)
            # her gables get leaves
            g = o + N * ww * .478 + UP * th * .90; gh, gw = ww * .34, ww * .48
            for sx in (1, -1):
                wire(M, [g + X * sx * gw * .52 + N * ww * .012, g + UP * gh * 1.03 + N * ww * .012], ww * .022, .65, TRIM, ups=N)
                for t in (.18, .36, .54, .72): crocket(M, g + X * sx * gw / 2 * (1 - t) + UP * gh * t, unit(X * sx * gh + UP * gw / 2), ww * .034)
            finial(M, g + UP * gh * 1.02, ww * .036)
            wire(M, [g + UP * ww * .115 + X * math.cos(b) * ww * .066 + UP * math.sin(b) * ww * .066 + N * ww * .02 for b in np.linspace(0, TAU, 14, endpoint=False)], ww * .016, .65, TRIM, True, N)
        for sx, sz in ((1, 1), (-1, 1), (1, -1), (-1, -1)):
            p = o + V(sx, 0, sz) * ww * .44; d = unit(V(sx, 0, sz))
            for lo, s in ((.42, .235), (.80, .19)):
                for N in (V(sx, 0, 0), V(0, 0, sz)): X = np.cross(UP, N); gablet(M, p + UP * th * (lo - .012) + N * ww * s * .5, X, N, ww * s * .92, ww * s * .85, ww * .020, ww * .022)
            for N in (V(sx, 0, 0), V(0, 0, sz)):         # sunk panels down the face of each buttress
                X = np.cross(UP, N)
                for lo, hi, s in ((.02, .36, .235), (.47, .72, .19)): hh = th * (hi - lo); fw = ww * s * .86; M.extrude([(-fw / 2, 0), (fw / 2, 0), (fw / 2, hh), (-fw / 2, hh)], p + UP * th * lo + N * ww * s * .5, X, UP, ww * .016, .0008, .58, [lancet(fw * .58, hh * .86, 4) + (0, hh * .06)], mat=STEEL, back=False)
            pinnacle_rich(M, p + UP * th * 1.03, ww * .14, ww * (.62 if k < TIERS - 1 else .85))
            # a waterspout at each corner, for a ship that has not seen rain in a hundred years
            m = p + d * ww * .10 + UP * th * .975; M.beam(m, m + d * ww * .13 + UP * ww * .035, ww * .055, ww * .06, ww * .006, .5, w2=ww * .035, h2=ww * .04, mat=STEEL); j = m + d * ww * .13 + UP * ww * .035
            M.beam(j - d * ww * .01, j + d * ww * .055 - UP * ww * .005, ww * .044, ww * .046, ww * .006, .5, w2=ww * .026, h2=ww * .022, mat=STEEL)
            for s2 in (1, -1): x2 = V(-d[2], 0, d[0]) * s2; M.beam(j + x2 * ww * .018 + UP * ww * .015, j + x2 * ww * .036 - d * ww * .015 + UP * ww * .045, ww * .012, ww * .012, ww * .002, .5, w2=ww * .003, h2=ww * .003, mat=STEEL)
        y += th; ww *= .80
    return FOOT + UP * y, ww * 1.02


def spire(M, c, w):
    """Slates, bands and leaves on the eight faces. Its lit window stays clear."""
    R = M.rng; h = TALL; curve0 = lambda t: w * .5 * ((1 - t) ** 1.12 * .97 + .03) + w * .06 * max(0, .12 - t) / .12; at = [0, .06, .12, .3, .55, .8, 1.]; f = lambda t: float(np.interp(t, at, [curve0(q) for q in at])); ca = math.cos(TAU / 16)
    bands = (.045, .235, .345, .52, .68, .82)
    for t in bands:
        for g, s in ((0, 1.), (.012, .55)): a = TAU * (np.arange(8) + .5) / 8; r = f(t + g) + w * .018; M.sweep(np.stack((c[0] + np.cos(a) * r, np.full(8, c[1] + (t + g) * h), c[2] + np.sin(a) * r), 1), ROUND * w * .055 * s * (1 - t * .55), closed=True, tone=.6, mat=TRIM, smooth=True, wear=.9)
    for k in range(8):
        a = TAU * k / 8; N0 = V(math.cos(a), 0, math.sin(a)); X = np.cross(UP, N0); step = .0195; y = .008
        while y < h * .90:
            t = y / h; d = f(t) * ca; half = f(t) * math.sin(TAU / 16) - w * .030; slope = (f(min(1, t + .02)) - f(t)) * ca / (.02 * h); Y = unit(UP + N0 * slope); N = unit(np.cross(X, Y)); n = max(1, int(round(2 * half / .0170))); row = int(y / step) % 2; tw = 2 * half / n
            s = step * (1 if t < .5 else .85)
            if half > .004:
                for i in range(n + (row and n > 1)):
                    x = -half + tw * (i + .5 - (.5 if row and n > 1 else 0)); x0, x1 = max(-half, x - tw / 2), min(half, x + tw / 2)
                    if x1 - x0 < .003: continue
                    lt, ltw = (.10, .20) if k % 2 == 0 else (.36, .14); lww = w * ltw; lhh = lww * 2.3
                    if abs((x0 + x1) / 2) < lww * .62 + (x1 - x0) / 2 and lt * h - .012 < y + s * .7 and y < lt * h + lhh * 1.12: continue
                    if any(abs(t - b) < .004 for b in bands) or R.random() < .035: continue
                    x0 += .0006; x1 -= .0006; m = (x0 + x1) / 2; z = w * .012; tilt = unit(N * 1 + Y * -.0); hh = s * 1.28
                    M.extrude([(x0, hh), (x0, hh * .34), (m, 0), (x1, hh * .34), (x1, hh)][::-1], c + UP * (y - s * .15) + N0 * (d + z * .55) + tilt * R.uniform(0, .0006), X, unit(Y - N * .085), .0024, .0004, R.uniform(.34, .60), mat=COAT if R.random() < .9 else PAINT, back=False, wear=1.1)
            y += s
        e = TAU * (k + .5) / 8; out = V(math.cos(e), 0, math.sin(e))
        for t in np.linspace(.075, .93, 17): crocket(M, c + UP * h * t + out * (f(t) + w * .012), out, w * .085 * (1.1 - t * .6))
    finial(M, c + UP * h * 1.0, w * .13)
    # a ledge below the lit window and the others like it, and the rungs up to it: someone lives there
    for q in range(4):
        a = TAU * q / 4; N = V(math.cos(a), 0, math.sin(a)); X = np.cross(UP, N); o = c + UP * h * .083 + N * (f(.083) * ca + .016)
        M.box(o, (.066, .0045, .036), .0008, .6, fwd=N, mat=STEEL)
        for s in (1, -1): M.beam(o + X * s * .024 - UP * .002 + N * .012, o + X * s * .024 - UP * .026 - N * .012, .0035, .0045, .0005, .5, up=N, mat=TRIM)
        for x in np.linspace(-.0315, .0315, 8): M.beam(o + X * x + N * .0165, o + X * x + N * .0165 + UP * .0185, .0014, .0014, .0002, .55, up=N, mat=STEEL)
        for hh in (.0100, .0185):
            M.beam(o - X * .033 + N * .0165 + UP * hh, o + X * .033 + N * .0165 + UP * hh, .0016, .0014, .0002, .55, mat=STEEL)
            for s in (1, -1): M.beam(o + X * s * .0325 + N * .0165 + UP * hh, o + X * s * .0325 - N * .014 + UP * hh, .0016, .0014, .0002, .55, mat=STEEL)
        L = o + X * .021 + N * .008; foot = c + UP * .006 + X * .021 + N * (f(0) * ca + .030)
        for s in (1, -1): M.beam(foot + X * s * .0055, L + X * s * .0055, .0016, .0020, .0002, .55, up=N, mat=STEEL)
        for t in np.linspace(.08, .95, 11): p = foot + (L - foot) * t; M.beam(p - X * .0055, p + X * .0055, .0012, .0012, .0002, .55, up=N, mat=STEEL)


def seen_only(name):
    """The film sees her from one side. What faces away from every place the camera goes is left out: half the mesh."""
    import struct
    path = f'{OUT}/{name}.bin'; b = open(path, 'rb').read(); nv, nt, ns = struct.unpack('<iii', b[4:16]); at = 16; got = []
    for d, k in (('<f4', 3), ('<f4', 3), ('u1', 4), ('<u4', 3)): c = nt if d == '<u4' else nv; got.append(np.frombuffer(b, d, c * k, at).reshape(c, k)); at += got[-1].nbytes
    at += 32 * ns + 4; uv = np.frombuffer(b, '<f4', nv * 2, at).reshape(nv, 2); x = np.frombuffer(b, 'u1', nv * 4, at + uv.nbytes).reshape(nv, 4); v, n, c, t = got; p = v[t]; f = np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]); mid = p.mean(1); keep = np.zeros(nt, bool)
    for e in ((8.8, 1.8, 2.6), (5, 2.2, .6), (3, 2.6, -.6), (1.55, 2.86, -1.65), (1.55, 2.86, -1.55)): keep |= np.sum(f * (np.array(e) - mid), 1) > -.02 * np.linalg.norm(f, axis=1)
    t = t[keep]; used = np.unique(t); new = np.full(nv, -1); new[used] = np.arange(len(used)); t = new[t]
    with open(path, 'wb') as o:
        o.write(struct.pack('<4sIII', b'AEMD', len(used), len(t), 0)); [o.write(q[used].tobytes()) for q in (v, n, c)]; o.write(t.astype('<u4').tobytes()); o.write(b'AEX1'); o.write(uv[used].tobytes()); o.write(x[used].tobytes())
    print(f'SEEN {name}: {len(used)} verts {len(t)} tris')


if __name__ == '__main__':
    M = Model(2308); c, w = crown(M); spire(M, c, w); print('SPIRE', sum(len(t) for t in M.t), 'triangles'); M.save('VesperSpire', rays=24, reach=.5); seen_only('VesperSpire')
