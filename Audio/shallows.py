"""
The in-game score: three layers of one 80 s loop, sample-aligned. Notes, reverb tails, noise and
slow movement all wrap round the end, so there is no seam to hide.
"""
from synth import *

LENGTH = 80.0            # 20 bars of 4/4 at 60
N = int(LENGTH * SR)
HALL = impulse(4.0, 11, 0.03)
NAVE = impulse(9.0, 12, 0.05, dark=1.4, bloom=0.12)
DEEP = impulse(13.0, 13, 0.09, dark=2.4, bloom=0.35)


def lfo(cycles, phase=0.0, lo=0.0, hi=1.0):
    t = np.arange(N) / N
    return (lo + (hi - lo) * (0.5 + 0.5 * np.sin(TAU * (cycles * t + phase)))).astype(np.float32)


def bus():
    return Bus(LENGTH, circular=True)


def bed():
    """Emerald light, a long way from anywhere. The wreck's low D under all of it."""
    low, st, ch, glass, air = (bus() for _ in range(5))
    for k in range(5):
        low.add(drone("D1", 21, 4.5, 4.5, seed=1 + k, dyn=0.34 + 0.05 * (k % 2)), 16 * k, 0.095)
        low.add(drone("D2", 21, 5.0, 5.0, seed=11 + k, dyn=0.24), 16 * k + 5, 0.045)
    harmony = [(0, ("D2", "A2", "E3", "F3", "A3")), (16, ("Bb1", "F2", "D3", "A3", "C4")), (32, ("G1", "D2", "Bb2", "F3", "A3")),
               (48, ("D2", "A2", "D3", "E3", "A3")), (64, ("A1", "E2", "D3", "G3", "A3"))]
    for k, (at, notes) in enumerate(harmony):
        for i, note in enumerate(notes):
            d = 19.0 + rng(k, i).uniform(-1, 1.5)
            m = int(d * SR)
            breath = upsample(0.72 + 0.28 * np.sin(TAU * np.arange(m // CTRL + 2) * CTRL / SR / rng(k, i, 2).uniform(6, 9) + i), m)
            st.add(strings(note, d, amp=swell(m, 5.5, 6.0) * breath, dyn=0.42 + 0.07 * (k == 2), seed=30 + k * 7 + i, voices=10), at - 1.5 + 0.7 * i, 0.034)
            if i in (1, 2, 3):
                ch.add(choir(hz(note) * (2 if hz(note) < 120 else 1), 12.5, 5, 6, dyn=0.42, seed=90 + k * 7 + i, vowels=("mm", "oh")), at + 1.5 + 1.4 * i, 0.046)
    for at, note, d in ((9.5, "E5", 7), (26, "F5", 6), (41, "D5", 8), (58, "A5", 6), (72, "E5", 6)):   # one high desk, almost not there
        st.add(strings(note, d, 2.6, 3.2, dyn=0.34, seed=int(at), voices=6, vib=(5.2, 12)), at, 0.020)
    # The Lantern's call, remembered in pieces. It never finishes here.
    for i, (at, notes) in enumerate(((6, ("D4", "A4")), (21, ("D4", "A4", "D5")), (37.5, ("A4", "D5")), (52, ("D4", "A4", "D5")), (69, ("D4",)))):
        for k, note in enumerate(notes):
            glass.add(bell(note, 6, 150 + i * 5 + k, 0.5), at + 1.5 * k, 0.140 - 0.018 * k, rng(i, k).uniform(-0.3, 0.3))
    glass.echo(1.5, 0.6, 2200, 5, 0.45)
    r = rng("motes")
    for _ in range(70):
        f = hz(str(r.choice(["D6", "A6", "E6", "F6", "A5", "D7", "C6"]))) * 2 ** (r.normal(0, 5) / 1200)
        glass.add(partials([f, f * 2.01, f * 2.9], [1, 0.2, 0.08], [0.9, 0.5, 0.3], 2.8, r, attack=0.07, spread=0.95), r.uniform(0, 80), 0.017 * r.uniform(0.3, 1.3))
    gas = noise(N, rng("gas"), -1.1)
    air.add(moving_lp(gas, 350 * 2 ** (2.3 * lfo(3)), circular=True) * lfo(5, 0.3, 0.45, 1), 0, 0.024)
    hiss = filt(noise(N, rng("far gas")), 2500, 9000, 1, circular=True)
    air.add(hiss * lfo(4, 0.6, 0.1, 1) * lfo(7, 0.1, 0.4, 1), 0, 0.0085)
    return low.verb(HALL, 0.1) + st.verb(NAVE, 0.7, 0.6) + ch.verb(NAVE, 1.0, 0.4) + glass.verb(DEEP, 0.9, 0.55) + air.verb(NAVE, 0.3, 0.8)


def tension():
    """Something is counting. Low bows, a skin drum, seconds that rub."""
    ost, dr, st, tick = (bus() for _ in range(4))
    r = rng("ostinato")
    cells = [("D2", "D2", "A2", "D2", "Eb2", "D2", "A2", "D2"), ("D2", "D2", "F2", "D2", "Eb2", "D2", "C2", "D2"),
             ("Bb1", "D2", "A2", "D2", "Bb1", "D2", "Eb2", "D2"), ("D2", "D2", "Ab2", "D2", "A2", "D2", "Eb2", "D2")]
    for bar in range(20):
        lift = 0.62 + 0.38 * np.sin(np.pi * ((bar % 10) + 0.5) / 10)      # two long arcs over the loop
        for e in range(8):
            if bar % 5 == 4 and e in (5, 7):
                continue                                                    # a missing step every so often
            at = bar * 4 + e * 0.5 + r.normal(0, 0.007)
            g = (1.0 if e == 0 else 0.72 if e in (3, 6) else 0.5) * lift * r.uniform(0.88, 1.08)
            note = cells[(bar // 2) % 4][e]
            ost.add(spiccato(note, 200 + (bar * 8 + e) % 7, 0.55 + 0.35 * g, 7), at, 0.26 * g, -0.25)
            if e in (0, 3, 6):
                ost.add(spiccato(hz(note) * 2, 220 + (bar + e) % 5, 0.6 * g, 5), at + 0.004, 0.13 * g, 0.35)
        for at, g in ((0, 1.0), (0.42, 0.55), (2.5, 0.35)):
            if at == 2.5 and bar % 2 == 0:
                continue
            dr.add(taiko(1.45 * r.uniform(0.97, 1.03), 2.6, 260 + bar % 6, 0.42 * g + 0.1), bar * 4 + at + r.normal(0, 0.006), 0.24 * g * lift)
        for e in range(16):
            if r.random() < 0.55:
                f = r.uniform(1900, 3400)
                tick.add(partials([f, f * 1.61, f * 2.4], [1, 0.6, 0.3], [0.02, 0.013, 0.009], 0.16, r, 0.0006), bar * 4 + e * 0.25 + r.normal(0, 0.004), 0.034 * lift * r.uniform(0.3, 1) * (1.4 if e % 4 == 0 else 1), r.uniform(-0.6, 0.6))
    for k, (at, d, a, b) in enumerate(((2, 13, "D4", "Eb4"), (17, 14, "F4", "E4"), (34, 14, "Bb3", "A3"), (50, 13, "D4", "Eb4"), (64, 15, "Ab3", "A3"))):
        m = int(d * SR)
        for i, note in enumerate((a, b)):
            amp = curve([(0, 0), (d * (0.55 + 0.1 * i), 1), (d, 0)], m)
            st.add(tremolo(note, d, amp=amp, dyn=0.55, seed=280 + k * 2 + i), at + i, 0.036)
        st.add(strings(hz(a) / 4, d, 5, 5, dyn=0.42, seed=300 + k, voices=8), at, 0.055)
    tick.echo(0.75, 0.45, 3500, 3, 0.4)
    return ost.verb(HALL, 0.38, 0.9) + dr.verb(HALL, 0.45, 0.9) + st.verb(NAVE, 0.55, 0.75) + tick.verb(NAVE, 0.5, 0.8)


def sweep():
    """
    Weight, not a monster: the air gets heavy, the hull takes the load, and everything else is told to hush.
    The director dulls the other two layers while this one plays.
    """
    press, hull, st, ch, dust = (bus() for _ in range(5))
    for k in range(10):
        m = int(9.5 * SR)
        amp = curve([(0, 0), (4.6, 1), (9.5, 0)], m)
        press.add(drone("D1", 9.5, seed=400 + k, amp=amp, colour=amp * 0.5 + 0.12, voices=6), 8 * k, 0.24)
        press.add(drone(hz("D1") * 2 ** (0.6 / 12), 9.5, seed=420 + k, amp=amp, colour=amp * 0.35, voices=3), 8 * k, 0.10)
        press.add(taiko(1.9, 2.8, 440 + k, 0.35), 8 * k + 4.0, 0.42)
        press.add(taiko(2.0, 2.8, 460 + k, 0.2), 8 * k + 4.55, 0.26)
    r = rng("plates")
    for k in range(7):                                      # plates settling, far down the hull
        at = 80 / 7 * k + r.uniform(-2, 2)
        x = metal(480 + k, 62, 1500, 34, 7.0, 2.6, 0.12, attack=0.18)
        hull.add(filt(x, 55, 1300, 2), at, 0.10 * r.uniform(0.7, 1.1), r.uniform(-0.5, 0.5))
        for j in range(r.integers(3, 7)):
            f = r.uniform(140, 620)
            hull.add(partials([f, f * 1.47, f * 2.13], [1, 0.6, 0.3], [0.12, 0.08, 0.05], 0.7, r, 0.002), at + 1.5 + r.exponential(0.8) * (j + 1) * 0.6, 0.050 * r.uniform(0.3, 1), r.uniform(-0.7, 0.7))
    for k, (at, notes) in enumerate(((0, ("D5", "Eb5", "A5")), (20, ("D5", "E5", "Bb5")), (40, ("C#5", "D5", "Ab5")), (60, ("D5", "Eb5", "Bb5")))):
        for i, note in enumerate(notes):
            m = int(22 * SR)
            st.add(strings(note, 22, amp=curve([(0, 0), (11 + i, 1), (22, 0)], m), dyn=0.22, seed=500 + k * 3 + i, voices=7, vib=(5, 2), drift=11), at, 0.016)
    for k in range(5):
        for i, note in enumerate(("D3", "Eb3", "A2")):
            m = int(17 * SR)
            ch.add(choir(note, 17, amp=curve([(0, 0), (8 + i, 1), (17, 0)], m), dyn=0.24, seed=540 + k * 3 + i, vowels=("mm", "oo"), vib=(5, 8)), 16 * k + i, 0.055)
    fine = filt(noise(N, rng("dust")), 1800, 8000, 1, circular=True)     # dust along the plating
    dust.add(fine * lfo(10, 0.75) ** 3 * lfo(3, 0.2, 0.4, 1), 0, 0.010)
    dust.add(crackle(N, rng("grains"), 7 * lfo(10, 0.75) ** 2, 1200, 7000, circular=True), 0, 0.09)
    return press.verb(HALL, 0.12) + hull.verb(DEEP, 0.7, 0.7) + st.verb(NAVE, 0.8, 0.5) + ch.verb(DEEP, 0.9, 0.4) + dust.verb(NAVE, 0.25, 0.8)


def master(x, target):
    x = filt(x, 26, None, 3, circular=True)
    x = filt(x, gain=lambda f: 1 - 0.18 * np.exp(-(np.log2(np.maximum(f, 1) / 300) / 0.8) ** 2) + 1.1 * smooth((np.log2(np.maximum(f, 1)) - 9.7) / 2.6), circular=True)
    x = mono_low(x, circular=True)
    for _ in range(3):
        x = x * db(target - loudness(x))
        x = glue(x, 1.0, 0.5)
    return limiter(x, -4.0, circular=True)


TARGET = {"bed": -19.0, "tension": -20.5, "sweep": -19.5}      # leaves room for all three at once

if __name__ == "__main__":
    import sys
    for name in sys.argv[1:] or TARGET:
        x, red = master(globals()[name](), TARGET[name])
        print(f"limiter {red:.1f} dB")
        write(f"Music/shallows_{name}.wav", x)
