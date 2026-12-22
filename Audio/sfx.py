"""
Effects. python3 Audio/sfx.py [id ...]

The Hunters make no sound of their own. A sweep is heard as sound leaving: the air closing down,
pressure, dust, and the hull taking the load. No growls, no voices, no beams.
"""
from synth import *
import sys

ROOM = impulse(0.7, 31, 0.006, dark=1.5, bloom=0.004)          # inside the ship: small, padded, metal
DECK = impulse(2.2, 32, 0.015, dark=1.6, bloom=0.02)
HOLD = impulse(5.0, 33, 0.03, dark=1.9, bloom=0.06)
VOID = impulse(8.0, 34, 0.06, dark=2.4, bloom=0.2)


def sec(d):
    n = int(d * SR)
    return n, np.arange(n) / SR


def pad(x, d):
    n = int(d * SR)
    return np.pad(x, ((0, 0), (0, max(0, n - x.shape[1]))))[:, :n].astype(np.float32)


def wet(x, d, ir, amount, dry=1.0):
    x = pad(x, d)
    return x * dry + convolve(x, ir) * amount


def click(r, d=0.05, lo=500, hi=6000, decay=0.004, gain=1.0):
    n, t = sec(d)
    return (filt(noise(n, r), lo, hi, 2) * np.exp(-t / decay) * smooth(t / 0.0004) * smooth((d - t) / 0.01) * gain).astype(np.float32)


def thud(f, d, r, drop=0.5, decay=0.09, gain=1.0):
    n, t = sec(d)
    ph = TAU * np.cumsum(f * (1 + drop * np.exp(-t / 0.02))) / SR
    x = (np.sin(ph) + 0.6 * np.sin(2 * ph) + 0.42 * np.sin(3 * ph + 0.5) + 0.25 * np.sin(4 * ph) + 0.12 * np.sin(6 * ph)) * 0.8 * np.exp(-t / decay) * smooth(t / 0.0015) * smooth((d - t) / 0.03)
    return (np.stack([x, x]) * gain).astype(np.float32)


# ------------------------------------------------ the ship's own controls

def ui_tap():
    r = rng("tap")
    x = pad(click(r, 0.05, 900, 5000, 0.003, 0.5), 0.3) + pad(thud(190, 0.12, r, 0.6, 0.022, 0.55), 0.3)
    x += pad(partials([1180, 2310, 3950], [0.20, 0.10, 0.05], [0.022, 0.014, 0.008], 0.2, r, 0.0008, 0.1), 0.3)
    return wet(x, 0.3, ROOM, 0.10)


def ui_select():
    r = rng("select")
    b = Bus(0.75)
    b.add(click(r, 0.05, 700, 4200, 0.003, 0.35), 0).add(thud(147, 0.2, r, 0.4, 0.04, 0.5), 0)
    b.add(pluck("D5", 1, 0.5, 0.6), 0.004, 0.35).add(pluck("A5", 2, 0.5, 0.6), 0.055, 0.30)
    return b.verb(DECK, 0.22)


def ui_blocked():
    r = rng("blocked")
    b = Bus(0.55)
    for k, at in enumerate((0, 0.095)):
        b.add(thud(98 - 6 * k, 0.24, r, 0.25, 0.05, 0.8), at).add(click(r, 0.05, 300, 1600, 0.006, 0.4), at)
        b.add(partials([233, 247, 415], [0.3, 0.3, 0.12], [0.05, 0.05, 0.03], 0.25, r, 0.001, 0.2), at, 0.6)
    return b.verb(ROOM, 0.18)


def card_open():
    """A transmission arrives: a slide of air, a relay, two low notes left open."""
    r = rng("card")
    b = Bus(2.2)
    n, t = sec(0.55)
    b.add((moving_lp(noise(n, r, -0.8), 300 * 2 ** (4 * smooth(t / 0.4))) * smooth(t / 0.3) * smooth((0.55 - t) / 0.2) * 0.12).astype(np.float32), 0)
    b.add(click(r, 0.05, 600, 3800, 0.004, 0.35), 0.30).add(thud(73, 0.5, r, 0.3, 0.13, 0.55), 0.30)
    b.add(bell("D4", 2.0, 2, 0.45), 0.31, 0.45).add(bell("A4", 1.9, 3, 0.4), 0.43, 0.30)
    return b.verb(DECK, 0.35)


def turn_end():
    """A heavy breaker thrown somewhere below, and the ship settling round it."""
    r = rng("turn")
    b = Bus(2.8)
    b.add(click(r, 0.06, 400, 3000, 0.006, 0.6), 0).add(thud(62, 0.9, r, 0.8, 0.22, 1.0), 0.004)
    b.add(metal(5, 110, 2400, 34, 2.4, 0.55, 0.3), 0.004, 0.16).add(click(r, 0.05, 700, 2600, 0.004, 0.3), 0.13)
    b.add(drone("D2", 2.4, 0.25, 1.9, seed=6, dyn=0.4), 0.05, 0.12)
    return b.verb(DECK, 0.4)


def refit():
    """Tools: a ratchet, a plate seated, a seal pulled down."""
    r = rng("refit")
    b = Bus(2.4)
    for k in range(7):
        at = 0.02 + 0.062 * k + r.uniform(-0.005, 0.005)
        b.add(click(r, 0.04, 1200, 6500, 0.0025, 0.32 + 0.03 * k), at).add(partials([1650 + 30 * k, 2900], [0.14, 0.07], [0.012, 0.008], 0.08, r, 0.0006), at)
    b.add(metal(7, 150, 4200, 44, 1.6, 0.35, 0.5), 0.58, 0.28).add(thud(88, 0.5, r, 0.6, 0.10, 0.9), 0.58)
    n, t = sec(0.7)
    b.add((filt(noise(n, r), 1200, 6000, 2) * smooth(t / 0.04) * np.exp(-t / 0.16) * 0.10).astype(np.float32), 0.72)
    b.add(thud(110, 0.3, r, 0.2, 0.05, 0.4), 1.12).add(pluck("D4", 3, 0.4, 1.0), 1.12, 0.25)
    return b.verb(DECK, 0.35)


def post_deploy():
    """Clamps let go, a push of cold gas, and it is out there on its own, ticking once."""
    r = rng("post")
    b = Bus(4.0)
    for at in (0.0, 0.07):
        b.add(metal(9 + int(at * 100), 130, 3200, 30, 1.2, 0.25, 0.45), at, 0.24).add(thud(80, 0.4, r, 0.6, 0.08, 0.7), at)
    n, t = sec(1.7)
    gas = moving_lp(noise(n, r, -0.5), 4200 * 2 ** (-2.6 * t / 1.7)) * smooth(t / 0.05) * np.exp(-t / 0.45)
    b.add((gas * 0.16).astype(np.float32), 0.14)
    b.add(bell("A4", 2.4, 4, 0.4), 1.35, 0.28, 0.2).add(bell("D5", 2.0, 5, 0.3), 1.95, 0.12, 0.35)
    return b.verb(HOLD, 0.35)


def trade():
    """Two hulls agree a price: a keyed handshake, a weight set down, a courteous third."""
    r = rng("trade")
    b = Bus(3.0)
    for k, (at, f) in enumerate(((0.0, 587), (0.085, 698), (0.13, 587), (0.23, 880), (0.30, 784))):
        m, t = sec(0.055)
        x = np.sin(TAU * f * t + 1.1 * np.sin(TAU * f * 1.5 * t)) * smooth(t / 0.004) * smooth((0.055 - t) / 0.02)
        b.add(filt(np.stack([x, x]).astype(np.float32), 350, 2600, 2), at, 0.20, 0.5 if k % 2 else -0.5)
    b.add(thud(70, 0.6, r, 0.5, 0.15, 0.8), 0.52).add(metal(12, 180, 2600, 26, 1.5, 0.4, 0.25), 0.52, 0.14)
    for at, note, g in ((0.62, "D4", 0.30), (0.72, "F4", 0.26), (0.84, "A4", 0.22)):
        b.add(bell(note, 2.0, 7, 0.35), at, g)
    return b.verb(DECK, 0.4)


# ------------------------------------------------ the ship at work

def scan_ping():
    """A drone's pulse goes out, and comes back thinner."""
    r = rng("ping")
    b = Bus(4.2)
    n, t = sec(1.6)
    f = 1174.7 * (1 + 0.012 * np.exp(-t / 0.03))
    x = (np.sin(TAU * np.cumsum(f) / SR + 0.5 * np.sin(TAU * 2349 * t) * np.exp(-t / 0.1)) * np.exp(-t / 0.26) * smooth(t / 0.003)).astype(np.float32)
    b.add(np.stack([x, x]), 0.03, 0.42).add(bell("D5", 2.5, 8, 0.5), 0.03, 0.28)
    b.add(thud(73, 0.6, r, 0.9, 0.12, 0.6), 0.0)
    out = b.x.copy()
    for k, (at, g, hi, pan) in enumerate(((0.72, 0.26, 1900, 0.55), (1.38, 0.12, 1500, -0.5), (2.1, 0.06, 1300, 0.25))):
        b.add(filt(out, 500, hi, 2)[:, :int(1.8 * SR)], at, g, pan)
    return b.verb(VOID, 0.45)


def _harvest(hot):
    r = rng("harvest", int(hot))
    T = 4.2 if hot else 3.2
    b = Bus(T)
    n, t = sec(T - 0.3)
    env = smooth(t / (0.35 if hot else 0.6)) * smooth((T - 0.3 - t) / 1.5)
    rate = (6.5 + 9 * smooth(t / 1.6)) if hot else np.full(n, 4.5)
    turn = np.cumsum(rate) / SR
    pump = 0.55 + 0.45 * np.sin(TAU * turn) ** 2
    f = (55 + 18.4 * smooth(t / 1.4)) if hot else np.full(n, 73.4)
    ph = TAU * np.cumsum(f) / SR
    motor = np.tanh((np.sin(ph) + 0.6 * np.sin(2 * ph + 0.5) + 0.35 * np.sin(3 * ph) + 0.25 * np.sin(5 * ph + 1)) * (2.2 if hot else 0.8))
    b.add(np.stack([motor, motor]) * (env * pump).astype(np.float32), 0, 0.42 if hot else 0.22)
    flow = moving_lp(noise(n, r, -0.7), (500 * 2 ** (2.9 * smooth(t / 1.5))) if hot else np.full(n, 520.0))
    b.add((flow * env * (0.6 + 0.4 * pump)).astype(np.float32), 0, 0.20 if hot else 0.10)
    for k in range(26 if hot else 9):                       # grain rattling up the intake
        at = 0.25 + (T - 1.6) * r.random()
        g = r.uniform(300, 1900 if hot else 900)
        b.add(partials([g, g * 1.52, g * 2.37], [1, 0.5, 0.3], [0.035, 0.02, 0.012], 0.25, r, 0.001), at, (0.10 if hot else 0.05) * r.uniform(0.4, 1.2), r.uniform(-0.7, 0.7))
    if hot:
        b.add(crackle(n, r, 60 * env, 900, 7000), 0, 0.7)
        b.add(thud(48, 1.2, r, 1.0, 0.3, 0.9), 0.02).add(metal(14, 80, 3000, 40, 3.5, 1.1, 0.4), 0.02, 0.12)
        m = int(2.6 * SR)
        b.add(brass("D2", 2.6, amp=curve([(0, 0), (1.3, 1), (2.6, 0)], m), dyn=0.7, seed=15, voices=5), 0.6, 0.12)
    else:
        b.add(thud(65, 0.6, r, 0.4, 0.14, 0.4), 0.03).add(pluck("D3", 16, 0.3, 1.5), 0.05, 0.2)
    return b.verb(DECK, 0.35)


def harvest_quiet():
    return _harvest(False)


def harvest_hot():
    return _harvest(True)


def drift():
    """Eleven thousand sleepers and a cathedral of steel begin to move."""
    r = rng("drift")
    T = 6.0
    b = Bus(T)
    n, t = sec(5.7)
    env = smooth(t / 1.3) * smooth((5.7 - t) / 3.0)
    f = 36.7 * (1 + 0.5 * smooth(t / 2.4) - 0.5 * smooth((t - 3.0) / 2.6))
    ph = TAU * np.cumsum(f) / SR
    eng = sum(a * np.sin(k * ph + k) for k, a in ((1, 1), (2, 0.7), (3, 0.42), (4, 0.36), (5, 0.2), (7, 0.14), (9, 0.08)))
    b.add((np.tanh(np.stack([eng, eng]) * 0.9) * env).astype(np.float32), 0, 0.42)
    b.add((moving_lp(noise(n, r, -1.0), 140 * 2 ** (3.2 * env)) * env).astype(np.float32), 0, 0.26)
    b.add((filt(noise(n, r), 1500, 6000, 1) * env ** 3 * 0.02).astype(np.float32), 0)
    b.add(taiko(1.7, 2.8, 17, 0.6), 0.03, 0.45).add(metal(18, 70, 1500, 36, 5.0, 1.8, 0.15, attack=0.25), 0.4, 0.09)
    for at, pan in ((0.9, -0.5), (1.35, 0.4), (2.8, 0.1), (4.0, -0.3)):
        f0 = r.uniform(170, 380)
        b.add(partials([f0, f0 * 1.43, f0 * 2.2], [1, 0.6, 0.3], [0.12, 0.08, 0.05], 0.7, r, 0.002), at, 0.06, pan)
    return b.verb(HOLD, 0.35)


# ------------------------------------------------ being looked for

def sweep_warn():
    """The dust moves the wrong way: a rustle that crosses backwards, then the room tone shrinks."""
    r = rng("warn")
    T = 5.5
    b = Bus(T)
    n, t = sec(4.2)
    e = (t / 4.2) ** 2.2 * smooth((4.2 - t) / 0.06)                 # everything swells backwards and stops short
    pan = np.linspace(0.9, -0.9, n)
    g = filt(noise(n, r), 1300, 8000, 1) * 0.35 + crackle(n, r, 20 + 170 * e, 1000, 7500) * 0.5
    g = g * e * np.stack([np.cos((pan + 1) * np.pi / 4), np.sin((pan + 1) * np.pi / 4)])
    b.add(g.astype(np.float32), 0, 0.75)
    m = int(4.2 * SR)
    amp = (e * 1.0).astype(np.float32)
    for k, (note, a) in enumerate((("D3", 0.10), ("Eb3", 0.09), ("A5", 0.022), ("Bb5", 0.018))):
        b.add(strings(note, 4.2, amp=amp[:m], dyn=0.4, seed=20 + k, voices=7, vib=(5, 3)), 0, a)
    b.add(filt(metal(24, 90, 1800, 30, 4.2, 1.6, 0.2)[:, ::-1], 70, 1800, 2) * smooth((4.2 - t) / 0.03).astype(np.float32), 0, 0.10)
    x = b.x + convolve(b.x, DECK) * 0.18 * curve([(0, 1), (4.15, 1), (4.3, 0.10), (T + 1, 0.05)], b.n)
    d = Bus(T).add(taiko(1.9, 1.3, 25, 0.25), 4.2, 0.34)              # one beat of your own heart
    return x + d.verb(ROOM, 0.2)


def sweep_begin():
    """Sound is taken away. What is left is weight on the ears and a hull holding still."""
    r = rng("begin")
    T = 8.0
    b = Bus(T)
    n, t = sec(1.6)
    hum = filt(noise(n, r, -1), 60, 5000, 1) * 0.22 + drone("D2", 1.6, seed=26, amp=np.ones(n, np.float32), dyn=0.6) * 0.18
    shut = 9000 * 2 ** (-7.0 * smooth(t / 1.45))
    b.add((moving_lp(hum.astype(np.float32), shut) * smooth(t / 0.25) * smooth((1.6 - t) / 0.5)).astype(np.float32), 0, 0.9)   # the ship's own air closing down
    m, t = sec(6.6)
    press = smooth(t / 1.9) * smooth((6.6 - t) / 3.4)
    f1, f2 = 36.7, 38.9
    beat = sum(a * (np.sin(TAU * f1 * k * t + k) + 0.8 * np.sin(TAU * f2 * k * t)) for k, a in ((1, 1), (2, 0.55), (3, 0.30), (4, 0.26), (6, 0.12), (8, 0.06)))
    b.add((np.tanh(np.stack([beat, beat]) * 0.75) * press).astype(np.float32), 1.2, 0.40)
    b.add(taiko(2.0, 3.0, 27, 0.35), 1.45, 0.60)
    b.add(partials([hz("D7") * 0.99, hz("D7") * 0.9935], [1, 0.8], [2.2, 2.0], 5, r, attack=1.0), 1.7, 0.012)      # blood in the ears
    b.add(filt(metal(28, 58, 900, 30, 5.5, 2.4, 0.1, attack=0.7), 50, 900, 2), 2.4, 0.11)
    for at in (3.1, 3.9, 4.15, 5.6):
        f0 = r.uniform(150, 420)
        b.add(partials([f0, f0 * 1.47, f0 * 2.13], [1, 0.6, 0.3], [0.10, 0.07, 0.04], 0.6, r, 0.002), at, 0.07, r.uniform(-0.7, 0.7))
    return b.verb(DECK, 0.25)


def sweep_pass():
    """The pressure lets go. Air comes back, then the small sounds, one at a time."""
    r = rng("pass")
    T = 6.5
    b = Bus(T)
    n, t = sec(5.8)
    op = smooth(t / 2.6)
    air = moving_lp(noise(n, r, -1), 110 * 2 ** (5.2 * op)) * (0.25 + 0.75 * op) * smooth(t / 0.4) * smooth((5.8 - t) / 3.2)
    b.add(air.astype(np.float32), 0, 0.16)
    ph = TAU * np.cumsum(36.7 * (1 - 0.12 * smooth(t / 2))) / SR
    x = (np.sin(ph) + 0.5 * np.sin(2 * ph) + 0.25 * np.sin(3 * ph) + 0.2 * np.sin(4 * ph)) * np.exp(-t / 0.7) * smooth(t / 0.05)
    b.add(np.stack([x, x]).astype(np.float32), 0, 0.5)
    for k, (at, note, g) in enumerate(((1.0, "D3", 0.075), (1.5, "A3", 0.060), (2.0, "E4", 0.040))):
        b.add(strings(note, 4.3, 1.4, 2.6, dyn=0.32, seed=30 + k), at, g)
    b.add(choir("D4", 4.0, 1.5, 2.4, dyn=0.25, seed=34, vowels=("mm", "oo")), 1.4, 0.05)
    for k in range(9):
        f0 = r.uniform(500, 1700)
        b.add(partials([f0, f0 * 1.6], [1, 0.4], [0.03, 0.02], 0.2, r, 0.001), 1.6 + 3.2 * r.random(), 0.035 * r.uniform(0.4, 1), r.uniform(-0.8, 0.8))
    return b.verb(HOLD, 0.4)


def _groan(k):
    """Steel under load. Bowed plate tones that sag by less than a tone, with rivets ticking: a structure, not a throat."""
    r = rng("groan", k)
    T = (5.0, 6.0, 4.4)[k - 1]
    b = Bus(T)
    m, t = sec(T - 0.6)
    base = (92, 71, 118)[k - 1]
    ratios = np.array([1, 1.47, 2.09, 2.56, 3.39, 4.08, 5.31, 6.9]) * r.uniform(0.97, 1.03, 8)
    for i, q in enumerate(ratios):
        bend = 1 + 0.035 * smooth((t - 0.2 * i) / (T * 0.55)) * r.choice([-1, 1]) + 0.004 * upsample(wander(m, 2, r), m)
        ph = TAU * np.cumsum(base * q * bend) / SR + r.random() * 6
        c = r.uniform(0.25, 0.6) * T
        e = np.exp(-((t - c) / (0.20 * T)) ** 2) * smooth(t / 0.3) * smooth((T - 0.6 - t) / 0.5) * upsample(np.clip(0.7 + 0.5 * wander(m, 4, r), 0.1, 1.4), m)
        x = (np.sin(ph) * e / (i + 1.4) ** 0.75).astype(np.float32)
        b.add(np.stack([x, x]), 0, 0.36, r.uniform(-0.6, 0.6))
    scrape = filt(noise(m, r), 250, 1400, 2) * np.exp(-((t - 0.42 * T) / (0.16 * T)) ** 2) * upsample(np.clip(wander(m, 14, r), 0, 1.5), m)
    b.add(scrape.astype(np.float32), 0, 0.10)
    at = 0.25
    while at < T - 1.0:
        f0 = r.uniform(190, 760)
        b.add(partials([f0, f0 * 1.47, f0 * 2.13, f0 * 3.3], [1, 0.6, 0.35, 0.2], [0.09, 0.06, 0.04, 0.03], 0.5, r, 0.0015), at, 0.13 * r.uniform(0.2, 1), r.uniform(-0.8, 0.8))
        at += r.exponential(0.42) + 0.09
    b.add(filt(metal(40 + k, base * 0.8, 1400, 30, T - 0.5, 1.6, 0.15, attack=0.12), 50, 1400, 2), 0.35, 0.10)
    return b.verb(HOLD, 0.5, 0.85)


def hull_groan_1():
    return _groan(1)


def hull_groan_2():
    return _groan(2)


def hull_groan_3():
    return _groan(3)


def noise_pulse():
    """Your own noise leaving, a ring in dark water."""
    r = rng("pulse")
    b = Bus(3.0)
    b.add(thud(55, 1.4, r, 0.9, 0.30, 0.9), 0)
    n, t = sec(2.2)
    ring = moving_lp(noise(n, r, -0.6), 2600 * 2 ** (-3.6 * smooth(t / 1.6))) * smooth(t / 0.05) * np.exp(-t / 0.5)
    b.add(ring.astype(np.float32), 0.02, 0.18)
    b.add(partials([146.8, 293.7, 220, 441], [1, 0.5, 0.5, 0.2], [0.5, 0.35, 0.45, 0.2], 2.2, r, 0.03), 0.02, 0.17)
    return b.verb(VOID, 0.35)


def lights_off():
    """Breakers, one deck after another, and the hum under them going too."""
    r = rng("lights")
    T = 5.0
    b = Bus(T)
    n, t = sec(3.6)
    f = 98 * 2 ** (-1.5 * smooth((t - 0.6) / 2.8))
    ph = TAU * np.cumsum(f) / SR
    hum = np.tanh(sum(a * np.sin(k * ph + k) for k, a in ((1, 1), (2, 0.8), (3, 0.4), (4, 0.4), (6, 0.25), (8, 0.15))))
    steps = np.ones(n)
    for k, at in enumerate((0.0, 0.52, 0.98, 1.36, 1.68, 1.95)):
        b.add(thud(74 - 5 * k, 0.8, r, 0.7, 0.13, 0.85 - 0.06 * k), at, 1, (-0.4, 0.4, -0.2, 0.3, -0.1, 0)[k])
        b.add(click(r, 0.05, 500, 3600, 0.004, 0.45 - 0.05 * k), at, 1, (-0.4, 0.4, -0.2, 0.3, -0.1, 0)[k])
        b.add(metal(50 + k, 120, 2200, 22, 1.5, 0.35, 0.25), at, 0.13 - 0.012 * k)
        steps *= 1 - 0.30 * smooth((t - at) / 0.03)
    b.add((np.stack([hum, hum]) * steps * smooth(t / 0.02) * smooth((3.6 - t) / 1.2)).astype(np.float32), 0, 0.26)
    return b.verb(HOLD, 0.42)


def station_silence():
    """A far station's carrier: a hum and a little chatter. It does not fade. It is simply not there."""
    r = rng("station")
    T, stop = 3.4, 2.2
    b = Bus(T)
    n, t = sec(stop)
    hum = sum(a * np.sin(TAU * f * t + a * 9) for f, a in ((146.8, 1), (293.7, 0.6), (440, 0.35), (587.3, 0.25), (880, 0.10)))
    tele = np.sin(TAU * 1174.7 * t) * (np.sin(TAU * 7.3 * t) > 0.35) * (np.sin(TAU * 1.7 * t + 1) > -0.2)
    tele = filt(np.stack([tele, tele]).astype(np.float32), 700, 1900, 2)
    st = filt(noise(n, r), 600, 3400, 2) * 0.22 * upsample(1 + 0.4 * wander(n, 6, r), n)
    x = (np.stack([hum, hum]) * 0.34 + tele * 0.12 + st) * smooth(t / 0.7)
    b.add(x.astype(np.float32), 0, 0.6)
    y = b.verb(DECK, 0.30)
    e = int(stop * SR)
    y[:, e - 192:e] *= np.linspace(1, 0, 192, dtype=np.float32)
    y[:, e:] = 0
    left = Bus(T).add(thud(55, 1.0, r, 0.1, 0.25, 0.10), stop + 0.02)     # only the change in pressure
    return y + left.x


def crossing():
    """The drive lit at last. An open fifth that gets out of the way of the music's F sharp."""
    r = rng("crossing")
    T = 9.0
    b = Bus(T)
    n, t = sec(8.6)
    env = (t / 2.6) ** 2 * (t < 2.6) + (t >= 2.6) * np.exp(-(t - 2.6) / 2.0)
    env *= smooth((8.6 - t) / 2.5)
    f = 36.7 * 2 ** (1.0 * smooth(t / 2.6))
    ph = TAU * np.cumsum(f) / SR
    eng = np.tanh(sum(a * np.sin(k * ph + k) for k, a in ((1, 1), (2, 0.8), (3, 0.5), (4, 0.4), (6, 0.25), (8, 0.15))) * 1.4)
    b.add((np.stack([eng, eng]) * env).astype(np.float32), 0, 0.45)
    b.add((moving_lp(noise(n, r, -0.8), 200 * 2 ** (5.4 * np.clip(env, 0, 1))) * env).astype(np.float32), 0, 0.30)
    b.add(taikos(60, 7, 1.4, 1.1, 4.0, 0.012), 2.6, 0.85).add(subdrop(140, 36.7, 5, 0.3, harmonics=0.5), 2.6, 0.6)
    b.add(metal(61, 73.4, 5000, 60, 5.5, 2.4, 0.4), 2.6, 0.12)
    for k, (note, g) in enumerate((("D3", 0.08), ("A3", 0.07), ("D4", 0.06), ("A4", 0.05))):
        m = int(6 * SR)
        b.add(choir(note, 6, amp=curve([(0, 0), (0.15, 1), (6, 0)], m), dyn=0.7, seed=62 + k), 2.6, g)
    return b.verb(VOID, 0.45)


# ------------------------------------------------ loops

def derelict_hum():
    """One note, very low, from a ring with no power in it. Beats slowly; loops with whole cycles."""
    T = 24.0
    n, t = sec(T)
    r = rng("hum")
    q = lambda f: round(f * T) / T                                # whole cycles per loop
    x = np.zeros((2, n), np.float32)
    f0 = hz("D1")
    for k, a in ((1, 1), (2, 0.8), (3, 0.42), (4, 0.42), (5, 0.16), (6, 0.22), (8, 0.13), (10, 0.05), (12, 0.05), (16, 0.022)):
        for d in (-0.11, 0.0, 0.13):
            for c in range(2):
                breathe = 1 + 0.35 * np.sin(TAU * (r.integers(1, 5) / T * t + r.random()))
                x[c] += (a * 0.33 * breathe * np.sin(TAU * (q(f0 * k * (1 + 0.0006 * k) + d * (1 + 0.25 * k)) * t + r.random()))).astype(np.float32)
    breath = filt(noise(n, r, -1), 90, 900, 1, circular=True) * (0.06 + 0.05 * np.sin(TAU * (3 / T * t + 0.2))).astype(np.float32)
    x = np.tanh(x * 0.5) + breath
    return convolve(x.astype(np.float32), HOLD, circular=True) * 0.5 + x


def radio_static():
    """An open channel. Hiss that swims, a whistle that nearly tunes, scratches."""
    T = 16.0
    n, t = sec(T)
    r = rng("static")
    lf = lambda c, p: 0.5 + 0.5 * np.sin(TAU * (c * t / T + p))
    x = filt(noise(n, r), 450, 3400, 3, circular=True) * (0.45 + 0.35 * lf(5, 0.1) * lf(13, 0.4) + 0.2 * lf(37, 0.7))
    ph = TAU * (round(760 * T) / T * t) + 60 * np.sin(TAU * 2 * t / T) + 14 * np.sin(TAU * (5 * t / T + 0.3))
    x += np.sin(ph) * 0.09 * lf(3, 0.6) ** 2
    x += crackle(n, r, 14 + 40 * lf(4, 0.8) ** 4, 700, 3800, circular=True) * 1.6
    fade = filt(noise(n, r, -1), 200, 1200, 2, circular=True) * 0.25 * lf(7, 0.5)
    y = np.tanh((x + fade) * 0.8).astype(np.float32)
    return filt(y, 380, 3600, 3, circular=True)


# Peak level for each, dBTP. The mix is decided here, so code can mostly play at volume 1.
LEVEL = dict(ui_tap=-15, ui_select=-14, ui_blocked=-12, card_open=-9, turn_end=-7, refit=-9, post_deploy=-7, trade=-9,
             scan_ping=-8, harvest_quiet=-13, harvest_hot=-4, drift=-8, sweep_warn=-4, sweep_begin=-6, sweep_pass=-10,
             hull_groan_1=-8, hull_groan_2=-8, hull_groan_3=-8, noise_pulse=-8, lights_off=-4, station_silence=-12,
             crossing=-3, derelict_hum=-12, radio_static=-14)
LOOPED = ("derelict_hum", "radio_static")
DENSE = ("turn_end", "harvest_hot", "drift", "sweep_begin", "lights_off", "crossing", "post_deploy", "sweep_warn")
MONO = ("ui_tap", "ui_select", "ui_blocked", "station_silence")


def render(name):
    loop = name in LOOPED
    x = filt(globals()[name](), 25, None, 2, circular=loop).astype(np.float32)
    x = mono_low(x, 120, circular=loop)
    if not loop:
        x -= x.mean(1, keepdims=True)
        n = x.shape[1]
        m = int(min(0.35, n / SR * 0.2) * SR)
        x[:, -m:] *= smooth(np.arange(m)[::-1] / (m - 1))
        x[:, :24] *= np.linspace(0, 1, 24, dtype=np.float32)
    if name in MONO:
        x = np.repeat(x.mean(0, keepdims=True), 2, 0)
    if name in DENSE:                         # big ones get density, not just peaks
        x = np.tanh(x / np.abs(x).max() * 1.7)
        x -= x.mean(1, keepdims=True) * smooth(np.minimum(np.arange(x.shape[1]), np.arange(x.shape[1])[::-1]) / 4800)
    x *= db(LEVEL[name]) / upsampled_peak(x.astype(np.float32)).max()
    write(f"Sfx/{name}.wav", x, stereo=name not in MONO)


if __name__ == "__main__":
    for name in sys.argv[1:] or LEVEL:
        render(name)
