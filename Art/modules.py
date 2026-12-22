"""The four centrepieces. All are modelled in the Vesper's own coordinates: parent one to her model transform at identity.
They share a seat: her roof is opened between the cathedral and her name, the hatch leaves stand up on either side, and a
dock of heavy frames holds whatever was chosen. Seat: z -0.40 to 1.70, deck at y 0.86, centre line x 0.
  ModuleGhost   Phase Baffle Core    folded black vanes that drink sound
  ModuleApex    Deterrence Array     one long brutal emitter
  ModuleBroker  Nebula Mesh Spire    a tall lattice with fine rings
  ModuleJudas   Judas Relay          a cradle, and one small bright thing in it
Groups: a = her metal, b = baffle cloth (Ghost only)."""
from kit2 import *
from vesper import NAVE
VST = [(-4.4, .52, .50, .50, 0), (-3.6, .74, .66, .66, 0), (-2.0, .80, .80, .72, 0), (-.4, .66, .74, .62, 0), (1.6, .50, .60, .48, 0), (3.4, .33, .42, .33, -.02), (4.8, .17, .24, .2, -.05), (6.0, .05, .08, .08, -.08)]
ROOF = hull(NAVE, VST); Z0, Z1, DECK = -.40, 1.70, .86


def seat(M, leaves=True):
    R = M.rng; side = lambda v, s: v if s > 0 else 16 - v
    for s in (1, -1):                                      # coaming down both slopes of the roof, clamped to her ribs
        P = lambda z, y, x: V(s * x, y, z); zs = np.linspace(Z0, Z1, 8)
        for a, b in zip(zs, zs[1:]):
            q = [ROOF(z, side(1.62, s))[0] for z in (a, b)]; w = .27; t = [V(s * w, DECK - .10, a), V(s * w, DECK - .10, b)]; g = .010; n = unit(np.cross(q[1] - q[0], t[0] - q[0])); n = n if n[0] * s > 0 else -n
            M.hexa([q[0] - n * .02 + V(0, 0, g), q[1] - n * .02 - V(0, 0, g), t[1] - n * .02 - V(0, 0, g), t[0] - n * .02 + V(0, 0, g), q[0] + n * .035 + V(0, 0, g), q[1] + n * .035 - V(0, 0, g), t[1] + n * .035 - V(0, 0, g), t[0] + n * .035 + V(0, 0, g)], .008, R.uniform(.42, .58), mat=COAT, wear=1.)
        for z in zs: q = ROOF(z, side(1.70, s))[0]; f = ROOF(z, side(2.35, s))[0]; M.beam(f + V(s * .015, .02, 0), V(s * .285, DECK - .06, z), .055, .075, .007, .55, up=FORE, mat=TRIM, wear=1.); M.box(f + V(s * .02, .02, 0), (.10, .07, .12), .008, .5, up=unit(V(s * .6, 1, 0)), mat=STEEL, wear=1.); p, n = ROOF(z, side(2.35, s)); M.bolts(f + n * .055, n, .010)
        M.beam(V(s * .285, DECK - .05, Z0 - .03), V(s * .285, DECK - .05, Z1 + .03), .07, .08, .008, .55, mat=TRIM, wear=1.)
        if leaves:                                         # the hatch leaves: her own roof plates, swung up and pinned back
            for a, b in ((Z0 + .02, (Z0 + Z1) / 2 - .02), ((Z0 + Z1) / 2 + .02, Z1 - .02)):
                o = V(s * .37, DECK - .20, (a + b) / 2); Y = unit(V(s * .86, .55, 0)); w = b - a; M.extrude([(-w / 2, 0), (w / 2, 0), (w / 2, .27), (w / 2 - .06, .34), (-w / 2 + .06, .34), (-w / 2, .27)], o, FORE, Y, .030, .007, .5, mat=COAT, wear=1.); inn = unit(np.cross(Y, FORE)) * s; inn = inn if inn[1] > 0 else -inn
                for q in np.linspace(-w * .4, w * .4, 5): M.beam(o + FORE * q + Y * .02 + inn * .022, o + FORE * q + Y * .31 + inn * .022, .022, .03, .003, .5, up=inn, mat=STEEL)
                for q in (.09, .22): M.beam(o - FORE * w * .44 + Y * q + inn * .02, o + FORE * w * .44 + Y * q + inn * .02, .018, .02, .002, .5, up=inn, mat=TRIM)
                for q in (-w * .3, w * .3): M.ram(V(s * .30, DECK - .12, (a + b) / 2 + q), o + FORE * q + Y * .24 + inn * .03, .016); M.knuckle(o + FORE * q, FORE, .026, .09)
    M.box(V(0, DECK - .055, (Z0 + Z1) / 2), (.56, .08, Z1 - Z0 + .04), .010, .4, mat=STEEL); M.box(V(0, DECK - .30, (Z0 + Z1) / 2), (.42, .44, Z1 - Z0 - .02), .005, .2, mat=STEEL)
    for z in (Z0 - .02, Z1 + .02): M.box(V(0, DECK - .14, z), (.60, .22, .07), .012, .5, mat=COAT, wear=1.); 
    for z in np.linspace(Z0 + .12, Z1 - .12, 9): M.box(V(0, DECK - .008, z), (.50, .02, .05), .003, .55, mat=TRIM)
    for s in (1, -1): M.rail(np.stack([V(s * .285, DECK - .01, z) for z in np.linspace(Z0, Z1, 12)]), UP, .045, .0032, .06); M.pipe(np.stack([V(s * .235, DECK + .005, z) for z in (Z0, Z1)]), .014, 8, fix=.3, tone=.5, mat=TRIM)
    for z in (Z0 - .03, Z1 + .03):                         # umbilicals: from the dock into her spine
        for x in (-.16, -.06, .08, .17): d = -1 if z < 0 else 1; r = ROOF(z + d * .26, .02)[0][1]; M.pipe(smooth_path([V(x, DECK - .06, z), V(x, DECK - .05, z + d * .10), V(x * 1.05, r + .05, z + d * .20), V(x * 1.1, r - .02, z + d * .30)], 14), R.choice((.014, .02, .026)), 8, tone=.5, mat=R.choice((STEEL, TRIM, BURNT)))


def ghost():
    M = Rig(801); R = M.rng; seat(M); zc = .62
    M.lathe(V(0, DECK + .10, Z0 + .10), V(0, DECK + .10, Z1 - .10), [(0, .05), (.02, .12), (.10, .15), (.90, .15), (.98, .12), (1, .05)], 28, .45, mat=STEEL, wear=.8)
    for z in np.linspace(Z0 + .28, Z1 - .28, 7): M.lathe(V(0, DECK + .10, z - .022), V(0, DECK + .10, z + .022), [(0, .14), None, (0, .178), (1, .178), None, (1, .14)], 28, .55, mat=TRIM, wear=.9)
    # vanes: nested like a folded wing, each a thin blade bowed along her length; no two the same height
    n = 9
    for s in (1, -1):
        for k in range(n):
            f = k / (n - 1); a = math.radians(3 + 66 * f ** 1.12); H = 1.36 * (1 - .50 * f ** 1.3); d = V(s * math.sin(a), math.cos(a), 0); e = V(s * math.cos(a), -math.sin(a), 0); o = V(s * (.015 + .125 * math.sin(a)), DECK + .10 + .125 * math.cos(a), zc); L0, L1 = -.88 + .05 * f, .84 - .16 * f
            def blade(z, t, d=d, e=e, o=o, H=H, L0=L0, L1=L1, f=f):      # z: -1 aft .. 1 forward, t: root .. tip
                lead = L1 * (1 - .80 * t ** 2.1); aft = L0 * (1 - .12 * t) - .16 * t ** 2; w = (z + 1) / 2; zz = aft + (lead - aft) * w; top = H * t * (1 - .30 * (np.abs(w - .36) / .64) ** 2.4); bow = .055 * np.sin(math.pi * np.clip(t, 0, 1) ** .8) * (1 + .4 * np.sin(w * 3)) + .10 * f * t * t; return o + d * top[..., None] + e * bow[..., None] + FORE * zz[..., None]
            S = Surf(blade, lambda z, t, blade=blade, e=e: blade(z, t) - e, .004, False); M.grp = 'b'; nz, nt = (22, 15) if not LITE else (7, 5); M.plate(S, np.linspace(-1, 1, nz + 1), np.linspace(.0, 1, nt + 1), .009, .004, 0, .5 - .1 * (k % 2), sink=.009, mat=SHELL, wear=.25, back=True); M.grp = 'a'
            z = np.linspace(-1, 1, 30 if not LITE else 10); p, nn = S(z, np.ones(len(z)) * .998); M.sweep(p, np.array([(-.5, -.5), (.5, -.5), (.25, .5), (-.25, .5)]) * (.028, .020), ups=np.tile(d, (len(p), 1)), tone=.5, mat=TRIM, wear=.6)      # bound edge
            for q in (-.7, -.25, .2, .62) if not LITE else (-.5, .4): t = np.linspace(0, .97, 12); p, nn = S(np.full(12, q), t); M.sweep(p + nn * .010, RIB * (.012, .014), ups=nn, scale=np.linspace(1.3, .5, 12), tone=.45, mat=STEEL, wear=.7)      # battens
            for q in (-.62, -.05, .5): p = o + FORE * q * .9; M.box(p + d * .02, (.045, .07, .10), .006, .55, fwd=FORE, up=d, mat=TRIM, wear=1.)
    for z in (-.30, .22, .74, 1.2):                        # gathering bows that keep them folded
        a = np.linspace(-1.15, 1.15, 26 if not LITE else 10); rr = .47; M.sweep(np.stack([V(math.sin(b) * rr, DECK + .10 + math.cos(b) * rr, z) for b in a]), RIB * (.030, .024), ups=np.stack([V(math.sin(b), math.cos(b), 0) for b in a]), tone=.55, mat=TRIM, wear=.9)
        for s in (1, -1): M.ram(V(s * .25, DECK, z), V(s * math.sin(1.12) * rr, DECK + .10 + math.cos(1.12) * rr, z), .018)
    M.stain(lambda P, N: .5 + .45 * fbm(P * (1, 1, .5), 2.2, 4, 5), 'tone', 'set', frm=(SHELL,)); M.save('ModuleGhost', rays=30, reach=.7)


def apex():
    M = Rig(802); R = M.rng; seat(M); y = DECK + .42; OCT = np.array([(math.cos(TAU * (k + .5) / 8), math.sin(TAU * (k + .5) / 8)) for k in range(8)])
    def slab(z0, z1, r0, r1, tone, mat=COAT, sq=(1., 1.), wear=1.): M.sweep(np.stack([V(0, y, z0), V(0, y, z0 + .018), V(0, y, z1 - .018), V(0, y, z1)]), OCT * sq, ups=UP, scale=[r0 - .018, r0, r1, r1 - .018], tone=tone, mat=mat, wear=wear)
    # breech: a block the size of a house, with its counter-mass behind the seat
    slab(-.98, -.40, .33, .36, .45); slab(-.36, .22, .37, .37, .52); slab(-1.10, -.99, .22, .24, .4, STEEL); 
    for z in (-.90, -.70, -.50): slab(z - .035, z + .035, .385, .385, .55, STEEL)
    for k in range(8): b = TAU * k / 8; e = V(math.cos(b), math.sin(b), 0); M.box(V(0, y, -.07) + e * .345, (.17, .035, .42), .008, R.uniform(.45, .6), fwd=FORE, up=e, mat=COAT if k % 2 else STEEL, wear=1.); [M.bolts(V(0, y, z) + e * .365 + np.cross(FORE, e) * q, e, .011) for z in (-.24, .10) for q in (-.06, .06)]
    # barrel: four rails in a jacket, clamped by coils that get closer together toward the muzzle
    slab(.22, 4.25, .165, .135, .40)
    for k in range(4): b = TAU * (k + .5) / 4; e = V(math.cos(b), math.sin(b), 0); M.beam(V(0, y, .2) + e * .185, V(0, y, 4.62) + e * .150, .13, .10, .012, .5, up=e, mat=STEEL, wear=1., w2=.10, h2=.085)
    zs = 4.05 - 3.6 * (1 - np.linspace(0, 1, 11)) ** 1.35
    for i, z in enumerate(zs):
        r = np.interp(z, [.3, 4.2], [.300, .235]); w = .075; slab(z - w, z + w, r, r, R.uniform(.42, .58)); slab(z - w - .022, z - w + .006, r * .90, r * .90, .5, TRIM); slab(z + w - .006, z + w + .022, r * .90, r * .90, .5, TRIM)
        for k in range(4): b = TAU * k / 4; e = V(math.cos(b), math.sin(b), 0); M.box(V(0, y, z) + e * r * .93, (.09, .05, .10), .006, .5, fwd=FORE, up=e, mat=STEEL if k % 2 else TRIM, wear=1.)
        M.box(V(0, y, z) + V(0, r * .95, 0), (.022, .008, .05), .001, .5, .10 if i < 3 else 0, mat=GLASS)
    # muzzle: open jaws, blunt, scorched
    for k in range(4):
        b = TAU * (k + .5) / 4; e = V(math.cos(b), math.sin(b), 0); M.extrude([(4.12, .10), (4.95, .115), (4.86, .20), (4.30, .27), (4.12, .27)], V(0, y, 0), FORE, e, .13, .012, .45, mat=BURNT, wear=1.); M.box(V(0, y, 4.42) + e * .262, (.15, .05, .16), .008, .5, fwd=FORE, up=e, mat=STEEL, wear=1.)
    M.lathe(V(0, y, 4.02), V(0, y, 4.30), [(0, .16), (.9, .15), None, (.9, .085), (.2, .07), (.2, .001)], 28, .3, mat=BURNT); M.disc(V(0, y, 4.13), FORE, .045, 16, .4, .05, mat=GLASS); M.scorch.append((V(0, y, 4.9), .30))
    # recoil bed: twin slides, buffers, a trestle standing on her ridge further forward
    for s in (1, -1):
        M.beam(V(s * .20, DECK + .06, Z0), V(s * .20, DECK + .06, Z1 + .1), .10, .12, .010, .5, mat=STEEL, wear=1.); [M.lathe(V(s * .30, y - .20, a), V(s * .30, y - .20, b), [(0, .03), (.03, .055), (.97, .055), None, (.97, .03), (1, .02)], 16, .55, mat=PAINT, wear=.9) for a, b in ((-.9, -.25), (.25, .95))]; M.tube(V(s * .30, y - .20, -.3), V(s * .30, y - .20, .3), .028, .028, 12, .9, mat=TRIM)
        for z in (-.28, .55, 1.35): M.extrude([(0, 0), (.20, 0), (.17, .20), (.05, .30), (0, .30)] if s > 0 else [(0, 0), (-.20, 0), (-.17, .20), (-.05, .30), (0, .30)], V(s * .07, DECK + .02, z), RIGHT, UP, .09, .008, .5, mat=COAT, wear=1.)
        for k in range(6): z = -.20 + k * .30; M.lathe(V(s * .36, DECK + .02, z), V(s * .36, DECK + .27, z), [(0, .055), (.8, .055), None, (.8, .03), (.9, .03), None, (.9, .045), (1, .04), None, (1, 0)], 14, .5, mat=STEEL if k % 3 else PAINT); M.pipe(smooth_path([V(s * .36, DECK + .26, z), V(s * .37, DECK + .36, z + .02), V(s * .33, y + .02, z + .08)], 10), .012, 7, tone=.5, mat=TRIM)      # capacitor row
    q = ROOF(2.32, .02)[0]; 
    for s in (1, -1): f = ROOF(2.32, 1.5 if s > 0 else 14.5)[0]; [M.beam(f + V(0, -.02, d), V(s * .10, y - .19, 2.32 + d * .3), .07, .09, .008, .5, up=FORE, mat=TRIM if d else COAT, wear=1.) for d in (-.22, .22)]; M.box(f + V(0, .0, 0), (.14, .06, .62), .010, .5, up=unit(V(s * .7, 1, 0)), mat=STEEL, wear=1.)
    M.box(V(0, y - .21, 2.32), (.34, .10, .24), .012, .5, mat=STEEL, wear=1.)
    for k in range(5): z = np.linspace(.3, 4.0, 40); b = 1.0 + k * .28; M.pipe(np.stack([V(math.cos(b) * .21 * (1 - .05 * q), y + math.sin(b) * .21 * (1 - .05 * q) + .006 * math.sin(q * 9 + k), q) for q in z]), .010, 6, tone=.4 + .05 * k, mat=(TRIM, STEEL, BURNT)[k % 3])
    M.paint(lambda P, N: np.minimum(.045 - np.abs(P[:, 2] - 1.02), P[:, 1] - DECK - .1), PAINT, .75, frm=(COAT,), fine=.03); M.stain(lambda P, N: smoothstep(.05, .6, fbm(P * (1, 1, .4), 1.8, 4, 12)) * .4, 'soot'); M.save('ModuleApex', rays=30, reach=.8)


def broker():
    M = Rig(803); R = M.rng; seat(M); H = 3.35; zc = .62; o = V(0, DECK, zc); rad = curve([0, .10, .35, .7, 1], [.44, .30, .185, .10, .035]); P = lambda t, b: o + V(math.cos(b) * rad(t), H * t, math.sin(b) * rad(t) * 1.12)
    M.box(o + V(0, .05, 0), (.52, .10, 1.1), .014, .5, mat=COAT, wear=1.); M.lathe(o, o + UP * .34, [(0, .26), (.3, .25), None, (.3, .20), (.8, .15), None, (.8, .18), (1, .17), None, (1, .05)], 32, .5, mat=STEEL, wear=.9); M.lathe(o + UP * .3, o + UP * H * 1.02, [(0, .045), (.3, .032), (1, .010)], 14, .5, mat=STEEL)
    # hyperboloid lattice: straight bars crossing, which is why it can be this light
    for tw in (1, -1):
        for k in range(8):
            t = np.linspace(.02, 1, 26 if not LITE else 9); M.pipe(np.stack([P(q, TAU * k / 8 + tw * 1.9 * q) for q in t]), .0105, 6, tone=.58, mat=TRIM, scale=np.linspace(1.35, .75, len(t)), ups=FORE)
    for k in range(4): b = TAU * (k + .5) / 4; M.beam(P(.0, b), P(.0, b) * .0 + o + V(math.cos(b) * .235, .0, math.sin(b) * .42), .07, .07, .008, .5, mat=STEEL); M.box(P(.012, b), (.11, .07, .11), .010, .5, mat=TRIM, wear=1.)
    # rings: nine, fine, floating on spokes, each carrying beads in fours
    for i, t in enumerate((.17, .27, .37, .46, .55, .64, .73, .82, .91)):
        r = float(rad(t)) + (.34, .20, .28, .16, .23, .13, .17, .09, .10)[i]; c = o + UP * H * t; a = np.linspace(0, TAU, 73 if not LITE else 33)[:-1]; ring = np.stack((c[0] + np.cos(a) * r, 0 * a + c[1], c[2] + np.sin(a) * r), 1); M.sweep(ring, np.array([(-.5, -.35), (.5, -.35), (.5, .35), (-.5, .35)]) * (.020, .020), closed=True, tone=.62, mat=TRIM, wear=.7); M.sweep(ring + UP * .035, SQ * .009, closed=True, tone=.5, mat=STEEL)
        for k in range(8): b = TAU * k / 8 + i * .2; e = V(math.cos(b), 0, math.sin(b)); M.beam(c + e * float(rad(t)) * .96, c + e * r, .010, .014, .001, .5, mat=STEEL); M.beam(c + e * float(rad(t + .025)) * .96 + UP * H * .025, c + e * r + UP * .03, .007, .007, 0, .5, mat=STEEL)
        if not LITE:
            for q in range(20 if i % 2 else 28): g, m = divmod(q, 4); b = TAU * (g + .14 + m * .2) / (5 if i % 2 else 7); e = V(math.cos(b), 0, math.sin(b)); M.lathe(c + e * (r + .004), c + e * (r + .040), [(0, .008), (.4, .013), (1, .011), None, (1, .006)], 7, .6, mat=TRIM)
        if i in (2, 5): M.box(c + V(0, 0, r), (.05, .05, .03), .004, .5, mat=PAINT)
    top = o + UP * H; M.lathe(top - UP * .04, top + UP * .52, [(0, .04), (.10, .055), (.18, .03), (.22, .012), (.55, .008), (.58, .018), (.64, .018), (.67, .006), (1, .001)], 14, .6, mat=TRIM); M.socket('nav', top + UP * .54, .034)
    # guys to her shoulders, with tensioners
    for s in (1, -1):
        for z, t in ((-.9, .55), (2.4, .55), (-.55, .82), (1.95, .82)):
            v = 2.55 if s > 0 else 13.45; f = ROOF(z, v)[0]; a = P(t, 0 if s > 0 else math.pi); M.pipe(np.stack([f, a]), .0068, 5, tone=.5, mat=STEEL); d = unit(a - f); M.lathe(f + d * .10, f + d * .24, [(0, .006), (.1, .015), (.9, .015), (1, .006)], 8, .6, mat=TRIM); M.box(f, (.05, .04, .07), .005, .5, mat=STEEL)
    for s in (1, -1):
        for z in (-.18, 1.42): M.box(V(s * .10, DECK + .10, z), (.26, .20, .26), .012, .5, mat=COAT if s > 0 else STEEL, wear=1.); M.pipe(smooth_path([V(s * .10, DECK + .20, z), V(s * .10, DECK + .30, z + (.1 if z < 0 else -.1)), V(s * .06, DECK + .30, zc - (.3 if z < 0 else -.3))], 10), .016, 7, tone=.5, mat=TRIM)
    M.ladder(o + V(.0, .34, -.16), o + V(0, H * .56, -.055), -FORE, .05); M.save('ModuleBroker', rays=30, reach=.8)


def judas():
    M = Rig(804); R = M.rng; seat(M); c = V(0, DECK + .60, .62)
    M.lathe(V(0, DECK - .01, .62), V(0, DECK + .20, .62), [(0, .27), (.35, .26), None, (.35, .22), (.75, .16), (1, .13), None, (1, .02)], 40, .5, mat=STEEL, wear=1.); M.lathe(V(0, DECK + .18, .62), V(0, DECK + .36, .62), [(0, .07), (.7, .05), None, (.7, .085), (.9, .08), (1, .05), None, (1, 0)], 24, .55, mat=TRIM)
    # four hands holding it: curved arms with soft pads, wrists that could open in a second
    for k in range(4):
        b = TAU * (k + .5) / 4; e = V(math.cos(b), 0, math.sin(b)); an = np.linspace(-1.42, .98, 20 if not LITE else 9); p = np.stack([c + e * math.cos(q) * .36 + UP * math.sin(q) * .40 for q in an]); u = np.stack([e * math.cos(q) + UP * math.sin(q) for q in an]); M.sweep(p, np.array([(-.5, -.4), (.5, -.4), (.36, .5), (-.36, .5)]) * (.085, .070), ups=u, scale=np.linspace(1.35, .42, len(an)), tone=.5, mat=COAT, wear=1.); M.sweep(p + u * .036, SQ * (.022, .02), ups=u, scale=np.linspace(1.4, .5, len(an)), tone=.6, mat=TRIM, wear=.9)
        for q in (-.55, .22): i = int(np.argmin(np.abs(an - q))); M.knuckle(p[i], np.cross(e, UP), .050 - .010 * (q > 0), .13)
        t = p[-1]; M.beam(t, c + unit(t - c) * .135, .030, .030, .003, .55, mat=STEEL); M.lathe(c + unit(t - c) * .150, c + unit(t - c) * .112, [(0, .012), (.4, .040), (1, .044), None, (1, 0)], 14, .5, mat=CLOTH)
        M.ram(c + e * .30 - UP * .39, p[7 if not LITE else 3] - u[7 if not LITE else 3] * .05, .018)
    # shades: petals half shut on the side that faces her own crew
    for k in range(7):
        b0 = math.pi * 1.5 + (k - 3) * .42; S = Surf(lambda t, a, b0=b0: c + np.stack((np.cos(b0 + a) * np.cos(t) * .54, np.sin(t) * .58 - .02, np.sin(b0 + a) * np.cos(t) * .54), -1), lambda t, a: c + np.stack((0 * t, 0 * t, 0 * t), -1), .004, False); M.plate(S, np.linspace(-.72, .86 - .10 * abs(k - 3), 11 if not LITE else 5), np.linspace(-.195, .195, 6 if not LITE else 3), .010 + .008 * (k % 2), .005, .006, R.uniform(.42, .55), sink=.012, mat=COAT, wear=1., back=True); p = V(math.cos(b0) * .40, 0, math.sin(b0) * .42) + V(0, DECK + .04, .62); M.beam(p, S(-.70, 0.)[0], .035, .045, .004, .5, mat=STEEL)
        q = np.linspace(-.70, .82 - .10 * abs(k - 3), 14 if not LITE else 6); p, n = S(q, 0 * q); M.sweep(p - n * .022, RIB * (.018, .026), ups=-n, tone=.5, mat=TRIM)
    # the thing itself: a bead of light in a cage of three rings, sealed with wire and a tag
    m = 14; th, ph = np.meshgrid(np.linspace(0, math.pi, m), np.linspace(0, TAU, 2 * m + 1), indexing='ij'); n = np.stack((np.sin(th) * np.cos(ph), np.cos(th), np.sin(th) * np.sin(ph)), -1).reshape(-1, 3); i = (np.arange(m - 1)[:, None] * (2 * m + 1) + np.arange(2 * m)).ravel(); M.raw(c + n * .062, n, np.tile((1., .5, 0, 1.), (len(n), 1)), np.concatenate((np.stack((i, i + 1, i + 2 * m + 2), 1), np.stack((i, i + 2 * m + 2, i + 2 * m + 1), 1))), mat=GLASS)
    for ax in (UP, unit(V(1, .3, 0)), unit(V(0, .3, 1))): d, x, y = frame(ax); a = np.linspace(0, TAU, 41 if not LITE else 17)[:-1]; M.sweep(np.stack([c + (x * math.cos(q) + y * math.sin(q)) * .105 for q in a]), SQ * (.018, .012), ups=d, closed=True, tone=.6, mat=TRIM, wear=.7)
    for k in range(6): b = TAU * k / 6; e = V(math.cos(b), 0, math.sin(b)); M.beam(c + e * .066, c + e * .105, .006, .006, 0, .5, mat=STEEL)
    # cradle rail forward, so that it can be put down quietly; instrument boxes, a coil of slack line
    for s in (1, -1): M.beam(V(s * .10, DECK + .03, .95), V(s * .10, DECK + .06, 2.02), .035, .05, .004, .55, mat=TRIM, wear=1.); M.beam(V(s * .10, DECK - .02, 1.92), ROOF(2.0, 1. if s > 0 else 15.)[0], .03, .04, .004, .5, mat=STEEL)
    for z in np.linspace(1.0, 1.98, 9): M.lathe(V(-.10, DECK + .05, z), V(.10, DECK + .05, z), [(0, .010), (.5, .014), (1, .010)], 8, .6, mat=STEEL)
    for x, z, s, mt in ((-.17, -.18, (.20, .16, .24), COAT), (.14, -.20, (.22, .24, .20), STEEL), (.18, .06, (.12, .10, .16), PAINT)): M.box(V(x, DECK + s[1] / 2, z), s, .010, .5, mat=mt, wear=1.); M.pipe(smooth_path([V(x, DECK + s[1], z), V(x, DECK + s[1] + .08, z + .08), V(x * .6, DECK + .22, .44)], 12), .012, 7, tone=.5, mat=TRIM)
    a = np.linspace(0, TAU * 6, 120 if not LITE else 40); M.pipe(np.stack((-.17 + np.cos(a) * .075, DECK + .012 + a * .0012, .13 + np.sin(a) * .075), 1), .008, 6, tone=.5, mat=CLOTH, ups=UP)
    M.socket('heart', c, .30); M.save('ModuleJudas', rays=34, reach=.7)


def modules(): ghost(); apex(); broker(); judas()
