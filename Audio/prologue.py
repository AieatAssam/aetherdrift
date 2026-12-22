"""The prologue score. Exactly 112 s, cut to Story/prologue-timing.csv."""
from synth import *

LENGTH = 112.0
CUT = 71.0
STATIONS = (29.0, 33.0, 37.5)      # Triton, Titan, Ceres. Mirrored in AudioDirector.PrologueStationsLost.
BAR = 3.5
MOTIF = ("D4", "A4", "D5", "F5")

HALL = impulse(3.6, 1, 0.025, bloom=0.03)
NAVE = impulse(7.5, 2, 0.045, dark=1.3, bloom=0.09)
DEEP = impulse(12.0, 3, 0.08, dark=2.2, bloom=0.30)


def chord(bus, notes, at, dur, gain, fn=strings, seed=0, **kw):
    for i, note in enumerate(notes):
        late = abs(rng(seed, i, "h").normal(0, 0.025))
        bus.add(fn(note, dur, seed=seed * 13 + i, **kw), at + late, gain * (1 if i else 1.15))


def babble(dur, seed, pitch, gone):
    """A human voice on a bad channel, no words in it. Stops at `gone` seconds."""
    n = int(dur * SR)
    r = rng(seed, "babble")
    syl = wander(n, 5.5, r)
    phrase = wander(n, 0.7, r)
    amp = upsample(smooth(syl * 1.3 + 0.35) * smooth(phrase * 2 + 0.9), n) * curve([(0, 0), (0.7, 1), (gone - 0.05, 0.8), (gone, 0), (dur + 1, 0)], n, "linear")
    col = upsample(np.clip(0.5 + 0.7 * wander(n, 6, r), 0, 1), n)
    gl = upsample(260 * wander(n, 1.6, r), n)
    x = ensemble(pitch, dur, (sp_choir("oh"), 0.6), (sp_choir("eh"), 0.9), amp, col, voices=1, vib=(5, 0), seed=seed, glide=gl, air=0.05)
    x = np.tanh(filt(x, 480, 2500, 3) * 3) * 0.4
    hiss = filt(noise(n, r), 700, 3000, 2) * 0.05 * upsample(0.6 + 0.4 * wander(n, 9, r), n) * curve([(0, 0), (0.4, 1), (gone, 1), (gone + 0.04, 0), (dur + 1, 0)], n, "linear")
    return filt(x + hiss, 480, 2600, 3)


def before_the_cut():
    n = int(CUT * SR)
    B = lambda: Bus(CUT)
    low, st, ch, br, pc, beacon, call, air, solo = (B() for _ in range(9))

    # 0-4. Black: a held low D, embers.
    low.add(drone("D1", 31, 1.6, 9, seed=1, dyn=0.42), 0.15, 0.20)
    low.add(drone("D2", 30, 2.6, 9, seed=2, dyn=0.30), 0.4, 0.085)
    low.add(drone("A1", 14, 5, 6, seed=3, dyn=0.3), 4, 0.05)
    dens = curve([(0, 16), (3.5, 11), (7, 3), (20, 1), (71, 0)], n)
    air.add(crackle(n, rng("ember"), dens), 0, 0.12)
    wind = moving_lp(noise(n, rng("wind"), -1.2), curve([(0, 700), (5, 1600), (18, 2600), (30, 900), (42, 420), (54, 300), (63, 500), (71, 5000)], n))
    air.add(wind * curve([(0, 0.0), (1.2, 0.020), (18, 0.026), (30, 0.018), (54, 0.012), (64, 0.03), (71, 0.09)], n), 0)

    # 4-18. The Lantern. Hope, and it is genuinely beautiful.
    harmony = [(4.0, ("D3", "A3", "E4", "F4")), (7.5, ("Bb2", "F3", "D4", "F4")), (11.0, ("A2", "F3", "C4", "A4")), (14.5, ("G2", "D3", "Bb3", "D4", "G4"))]
    for k, (at, notes) in enumerate(harmony):
        chord(st, notes, at - 0.25, 5.0, 0.040 + 0.011 * k, dyn=0.30 + 0.12 * k, attack=1.2, release=1.7, seed=20 + k)
        low.add(strings(notes[0].replace("3", "2") if k == 0 else notes[0], 4.8, 0.8, 1.6, dyn=0.35, seed=40 + k, voices=7), at - 0.1, 0.07)
    for k, note in enumerate(MOTIF):
        ch.add(choir(note, 3.6, 0.55, 1.7, dyn=0.38, seed=50 + k), 4.0 + 1.75 * k, 0.075)
        call.add(bell(note, 5, 60 + k, 0.5), 4.0 + 1.75 * k, 0.12)
        ch.add(choir(note, 3.9, 0.4, 1.6, dyn=0.75, seed=70 + k, voices=18), 11.0 + 1.75 * k, 0.095 + 0.012 * k)
        st.add(strings(hz(note) * 2, 3.7, 0.5, 1.6, dyn=0.55, seed=80 + k, voices=12), 11.0 + 1.75 * k, 0.030 + 0.004 * k)
        br.add(brass(hz(note) / 2, 2.9, 0.35, 1.2, dyn=0.42, seed=90 + k), 11.0 + 1.75 * k, 0.085)
        call.add(bell(note, 5, 95 + k, 0.7), 11.0 + 1.75 * k, 0.13)
    ch.add(choir("A4", 3.6, 1.2, 2.2, dyn=0.6, seed=99), 14.6, 0.055)
    ch.add(choir("D3", 7.6, 1.5, 2.5, dyn=0.45, seed=98), 10.8, 0.065)
    ch.add(choir("G3", 3.8, 0.7, 2.0, dyn=0.5, seed=97), 14.5, 0.05)

    # The beacon's running figure. It loses one note for every station that stops.
    figure = ("D4", "A4", "D5", "F5", "D5", "A4", "E5", "A4")
    step = BAR / 8
    r = rng("beacon")
    t, k = 4.0, 0
    while t < 41.5:
        note = figure[k % 8]
        gone = sum(t > s - 0.05 for s in STATIONS)
        silent = {"F5", "E5"} if gone >= 1 else set()
        silent |= {"D5"} if gone >= 2 else set()
        silent |= {"A4"} if gone >= 3 else set()
        since = min([t - s for s in STATIONS if t >= s - 0.05] or [9])
        if note not in silent and since > 0.9:
            level = np.interp(t, [4, 10, 17, 21, 28, 34, 41], [0.4, 0.75, 1.0, 0.8, 0.6, 0.45, 0.25])
            accent = 1.25 if k % 8 == 0 else r.uniform(0.6, 0.95)
            beacon.add(pluck(note, k % 24, np.interp(t, [4, 17, 28, 41], [0.35, 0.8, 0.45, 0.1])), t + r.normal(0, 0.006), 0.115 * level * accent, r.uniform(-0.35, 0.35))
        t += step
        k += 1
    # Its slow pulse, once a bar, felt more than heard; it falters once the stars start going.
    for i, at in enumerate(list(np.arange(4.0, 43, BAR)) + [45.1, 47.9, 49.2, 52.8]):
        g = np.interp(at, [4, 14, 25, 42, 53], [0.5, 0.95, 0.6, 0.5, 0.3])
        pc.add(taiko(1.35, 2.6, 300 + i, 0.25), at, 0.20 * g)
        call.add(bell("D6", 4, 320 + i, 0.3, attack=0.05), at + 0.03, 0.028 * g)

    # 18-25. The message goes out. Nothing comes back.
    for k, note in enumerate(MOTIF):
        call.add(bell(note, 5, 110 + k, 0.65), 18.2 + 0.62 * k, 0.12 - 0.012 * k)
    for note, g in (("D5", 0.020), ("A5", 0.014), ("E6", 0.006)):
        st.add(strings(note, 9.5, 2.0, 4.5, dyn=0.22, seed=int(hz(note)), voices=8), 17.2, g)
    st.add(strings("D3", 9.0, 1.5, 4, dyn=0.2, seed=120), 17.6, 0.045)
    st.add(strings("A3", 7.0, 1.5, 4, dyn=0.2, seed=121), 17.6, 0.030)

    # 25-42. The quiet moves inward.
    low.add(strings("D2", 9.0, 2.5, 2, dyn=0.32, seed=130, voices=8), 25.0, 0.085)
    low.add(strings("D2", 9.5, 1.5, 3, dyn=0.36, seed=131, voices=8), 33.4, 0.095)
    st.add(strings("A2", 4.2, 1.5, 0.4, dyn=0.3, seed=132), 25.0, 0.045)
    st.add(strings("Bb2", 3.6, 1.0, 0.4, dyn=0.36, seed=133), 29.5, 0.050)
    st.add(strings("Ab2", 4.0, 1.0, 0.4, dyn=0.42, seed=134), 33.7, 0.055)
    st.add(strings("Eb3", 5.0, 1.8, 2.0, dyn=0.42, seed=135), 38.2, 0.042)
    st.add(tremolo("D4", 4.0, 2.2, 0.3, dyn=0.25, seed=136), 25.2, 0.022)
    st.add(tremolo("Eb4", 3.4, 1.6, 0.25, dyn=0.32, seed=137), 29.8, 0.028)
    st.add(tremolo("Eb4", 3.7, 1.6, 0.25, dyn=0.36, seed=138), 34.0, 0.028)
    st.add(tremolo("A3", 3.7, 1.6, 0.25, dyn=0.36, seed=139), 34.0, 0.026)
    first = 25.35
    for stated, at in ((4, first), (3, STATIONS[0] + 1.25), (2, STATIONS[1] + 1.35), (1, STATIONS[2] + 1.6)):
        for k in range(stated):
            call.add(bell(MOTIF[k], 4.5, 140 + stated * 10 + k, 0.2 + 0.1 * stated), at + 0.78 * k, 0.10)
            ch.add(choir(MOTIF[k], 1.9, 0.35, 1.0, dyn=0.12 + 0.06 * stated, seed=180 + stated * 10 + k, vowels=("mm", "oo")), at + 0.78 * k, 0.030 + 0.006 * stated)
    for i, s in enumerate(STATIONS):                                 # a breath drawn in, then nothing
        m = int(1.5 * SR)
        inhale = filt(riser(1.5, rng("inhale", i), 250, 2600, 3.2), 120) * 0.05
        air.add(inhale, s - 1.5)
        rev = bell("D4", 3, 400 + i, 0.6)[:, ::-1][:, -m:] * curve([(0, 0), (1.5, 1)], m)
        air.add(rev, s - 1.5, 0.20)

    # 42-54. The stars go out behind something.
    r = rng("stars")
    for i in range(150):                                             # points of light, fewer and fewer
        at = 18 + 34 * r.random() ** 1.15
        if r.random() < np.interp(at, [18, 38, 44, 51, 52], [0.55, 1.0, 0.8, 0.12, 0]):
            f = r.choice([hz("D7"), hz("A6"), hz("F7"), hz("E7"), hz("A7")]) * 2 ** (r.normal(0, 8) / 1200)
            air.add(partials([f, f * 2.76], [1, 0.3], [0.5, 0.2], 2.0, r, attack=0.02, spread=0.95), at, 0.010 * r.uniform(0.4, 1.2))
    low.add(drone("D1", 22, 5, 1.0, seed=5, dyn=0.55), 41.5, 0.20)
    low.add(drone("Eb1", 10.5, 6, 3.5, seed=6, dyn=0.5), 44.0, 0.10)
    for note, at, d, g in (("D3", 42.0, 12.2, 0.036), ("Eb3", 43.5, 10.6, 0.036), ("A3", 45.5, 8.6, 0.032), ("Ab3", 47.5, 6.6, 0.034), ("Eb4", 49.0, 5.1, 0.026), ("D4", 50.0, 4.1, 0.026)):
        n2 = int(d * SR)
        amp = curve([(0, 0), (d * 0.45, 0.45), (d - 0.45, 1), (d, 0)], n2)
        st.add(tremolo(note, d, amp=amp, dyn=0.55, seed=int(at * 10)), at, g)
    for note, g in (("D3", 0.05), ("Eb3", 0.045), ("A2", 0.05)):
        ch.add(choir(note, 10.5, 5.5, 2.0, dyn=0.45, seed=int(hz(note)), vowels=("mm", "oh"), amp=curve([(0, 0), (8.6, 1), (10.5, 0)], int(10.5 * SR))), 43.8, g)
    for i, at in enumerate((42.6, 45.4, 48.0, 50.2, 51.9, 53.1)):   # a heart, getting quicker
        pc.add(taiko(1.5, 2.6, 350 + i, 0.45), at, 0.26 + 0.03 * i)
        pc.add(taiko(1.6, 2.6, 370 + i, 0.3), at + 0.42 - 0.02 * i, 0.17 + 0.02 * i)
    for k, note in enumerate(("A5", "Bb5", "E6")):
        n2 = int(7.6 * SR)
        st.add(strings(note, 7.6, amp=curve([(0, 0), (7.1, 1), (7.6, 0)], n2), dyn=0.4, seed=440 + k, voices=7, vib=(5, 3)), 46.5, 0.012)
    for i, at in enumerate((44.2, 46.3, 46.9, 49.6, 51.4)):
        call.add(bell("D4" if i % 2 == 0 else "A4", 3, 460 + i, 0.15), at, 0.055 - 0.008 * i)

    # 54-64. Behind the Moon, cold. One cello.
    for note, at, d, g in (("D3", 54.4, 3.4, 0.11), ("F3", 57.4, 2.7, 0.11), ("E3", 59.8, 1.6, 0.10), ("A2", 61.2, 3.0, 0.12)):
        solo.add(strings(note, d, 0.55, 0.9, dyn=0.42, seed=int(at * 7), voices=2, detune=3, vib=(5.2, 17), width=0.15, air=0.06), at, g)
    st.add(strings("D6", 9.0, 3.5, 3.0, dyn=0.12, seed=501, voices=6, vib=(5, 5)), 54.6, 0.009)
    st.add(strings("A5", 7.0, 3.0, 3.0, dyn=0.12, seed=502, voices=6, vib=(5, 5)), 56.6, 0.008)
    for note, g in (("D2", 0.10), ("A2", 0.05)):
        n2 = int(4.4 * SR)
        st.add(tremolo(note, 4.4, amp=curve([(0, 0), (4.0, 1), (4.4, 0)], n2), dyn=0.5, seed=int(hz(note)) + 7), 60.0, g)

    # 64-71. The last evening. Everything at once, and it does not get to finish.
    grow = lambda at: np.interp(at, [62, 64, 66, 69, 71], [0.22, 0.52, 0.66, 0.90, 1.0])
    steps = [(64.0, 1.95, ("D2", "A2", "D3", "F3", "A3"), "D4"), (65.75, 1.95, ("Bb1", "F2", "D3", "F3", "Bb3"), "A4"),
             (67.5, 1.95, ("G1", "D2", "Bb2", "G3", "Bb3"), "D5"), (69.25, 1.9, ("A1", "E2", "C#3", "G3", "Bb3"), "F5")]
    for k, (at, d, notes, top) in enumerate(steps):
        g = grow(at)
        n2 = int((d + 0.5) * SR)
        amp = curve([(0, 0), (0.10, 0.8), (d, 1.0), (d + 0.5, 0)], n2)
        for i, note in enumerate(notes):
            st.add(strings(note, d + 0.5, amp=amp, dyn=0.6 + 0.35 * g, seed=600 + k * 10 + i, voices=12), at, 0.075 * g)
            if i < 4:
                br.add(brass(note, d + 0.5, amp=amp, dyn=0.45 + 0.5 * g, seed=640 + k * 10 + i, voices=8), at, 0.17 * g)
            ch.add(choir(hz(note) * (2 if i < 3 else 1), d + 0.5, amp=amp, dyn=0.5 + 0.5 * g, seed=680 + k * 10 + i, voices=16, vowels=("oh", "ah")), at, 0.060 * g)
        for o, gg in ((1, 0.13), (2, 0.05)):
            ch.add(choir(hz(top) * o, d + 0.6, 0.12, 0.6, dyn=0.95, seed=720 + k * 3 + o, voices=20, vowels=("oh", "ah")), at, gg * g)
            st.add(strings(hz(top) * o * 2, d + 0.6, 0.12, 0.5, dyn=0.8, seed=740 + k * 3 + o, voices=14), at, 0.045 * g)
        br.add(brass(top, d + 0.5, 0.08, 0.5, dyn=0.8, seed=760 + k, voices=6), at, 0.12 * g)
        low.add(brass(hz(notes[0]) / (2 if hz(notes[0]) > 60 else 1), d + 0.4, 0.05, 0.4, dyn=0.95 * g, seed=770 + k, voices=6), at, 0.30 * g)
    ch.add(choir("Bb5", 1.5, 0.7, 0.2, dyn=1.0, seed=790, voices=18, vowels=("oh", "ah")), 69.6, 0.07)
    st.add(tremolo("C#6", 1.9, 0.6, 0.2, dyn=0.9, seed=791), 69.2, 0.05)
    for i, at in enumerate((64.0, 65.75, 67.5, 68.38, 69.25, 69.69, 70.12, 70.40, 70.62, 70.80, 70.93)):
        pc.add(taikos(800 + i, 6, 1.15, 0.7 + 0.5 * grow(at), 2.4), at, 0.62 * grow(at))
        if i in (0, 1, 2, 4):
            pc.add(metal(820 + i, 60, 4200, 50, 4.0, 1.4, 0.4), at, 0.11 * grow(at))
            low.add(subdrop(95, 36.7, 2.4, 0.2), at, 0.42 * grow(at))
    k = 0
    t = 62.25
    pattern = ("D2", "D3", "D2", "F2", "D2", "A2", "D2", "Eb3")
    while t < 70.9:
        pc.add(spiccato(pattern[k % 8], k % 5 + 850, 0.45 + 0.5 * grow(t), 7), t + r.normal(0, 0.005), (0.24 if k % 4 == 0 else 0.15) * grow(t), 0.2 if k % 2 else -0.2)
        t += BAR / 16
        k += 1
    air.add(riser(5.2, rng("rise"), 250, 8000, 2.6), 65.8, 0.16)

    # Space, then the holes where the stations were.
    call.echo(BAR / 4, 0.62, 2600, 5, 0.42)
    beacon.echo(BAR * 3 / 16, 0.55, 3000, 4, 0.35)
    mix = (low.verb(HALL, 0.12) + st.verb(HALL, 0.55, 0.8) + ch.verb(NAVE, 0.75, 0.55) + br.verb(HALL, 0.50, 0.8)
           + pc.verb(HALL, 0.40, 0.9) + beacon.verb(NAVE, 0.55, 0.75) + call.verb(DEEP, 0.75, 0.6) + air.verb(NAVE, 0.4, 0.8) + solo.verb(NAVE, 0.6, 0.8))
    hole = np.ones(n, np.float32)
    for s in STATIONS:
        hole *= curve([(0, 1), (s - 0.03, 1), (s + 0.03, 0.05), (s + 0.55, 0.07), (s + 2.0, 1), (CUT + 1, 1)], n)
    hole *= curve([(0, 1), (53.85, 1), (54.15, 0.35), (56, 1), (CUT + 1, 1)], n)
    # The long line of it: the last evening has to be the loudest thing by a distance.
    shape = curve([(0, 0.9), (4, 0.62), (11, 0.72), (16, 0.95), (18.5, 0.85), (25, 0.62), (42, 0.55), (53, 0.9), (54.2, 0.42), (60, 0.42), (63.7, 0.7), (64.05, 1.1), (71, 1.4)], n)
    return mix * hole * shape


def after_the_cut():
    """Timed from the cut, so 74 s is 3 here."""
    T = LENGTH - CUT
    n = int(T * SR)
    B = lambda: Bus(T)
    at_ = lambda s: s - CUT
    sub, far, st, solo, ch, air, bell_, radio, hit = (B() for _ in range(9))

    # 71-74. Not digital silence: an empty room, and the ringing left in the ears.
    room = filt(noise(n, rng("room"), -1.3), 60, 2200, 1)
    air.add(room * curve([(0, 0.0012), (3, 0.0014), (6, 0.004), (13, 0.009), (24, 0.012), (34.6, 0.006), (35, 0.002), (41, 0)], n), 0)
    air.add(partials([hz("D7"), hz("D7") * 1.004], [1, 0.7], [1.3, 1.1], 4, rng("ring"), attack=0.4), 0.03, 0.0035)

    # 74-84. It made no sound. One slow pressure, and a choir a very long way off.
    m = int(11.0 * SR)
    t = np.arange(m) / SR
    slow = curve([(0, 0), (3.6, 1), (5.6, 0.92), (11.0, 0)], m)
    ph = TAU * np.cumsum(hz("D1") * (1 - 0.055 * smooth(t / 11))) / SR
    deep = np.sin(ph) + 0.50 * np.sin(2 * ph + 0.3) + 0.26 * np.sin(3 * ph + 1.1) + 0.20 * np.sin(4 * ph + 2) + 0.13 * np.sin(6 * ph) + 0.08 * np.sin(8 * ph + 0.7)
    sub.add((np.tanh(deep * 1.1) * slow).astype(np.float32), at_(74), 0.34)
    sub.add(drone("D1", 10.5, seed=901, amp=curve([(0, 0), (4, 1), (10.5, 0)], int(10.5 * SR)), colour=curve([(0, 0.1), (4, 0.6), (10.5, 0.1)], int(10.5 * SR)), voices=6), at_(74.3), 0.13)
    crust = moving_lp(noise(m, rng("crust"), -1.6), curve([(0, 90), (4, 420), (11, 100)], m)) * slow
    sub.add(crust, at_(74), 0.045)
    for note, s, d, g in (("D4", 75.6, 6.5, 0.10), ("A3", 75.9, 6.2, 0.09), ("F4", 77.4, 5.0, 0.08), ("A4", 78.6, 4.4, 0.08), ("Bb4", 80.4, 3.8, 0.075), ("Eb4", 80.5, 3.6, 0.045), ("D3", 76.5, 7.5, 0.08)):
        far.add(choir(note, d, d * 0.45, d * 0.5, dyn=0.45, seed=int(s * 10), voices=16), at_(s), g)

    # 84-95. For the people who called. The motif, coming down: F, D, A, D.
    for k, (s, notes) in enumerate(((83.8, ("Bb2", "F3", "D4")), (86.7, ("A2", "F3", "C4")), (89.5, ("G2", "D3", "Bb3")), (92.2, ("D2", "A2", "F3")))):
        chord(st, notes, at_(s), 4.6, 0.050, dyn=0.34, attack=1.2, release=1.9, seed=910 + k)
    for note, s, d, g in (("F5", 84.6, 2.3, 0.050), ("D5", 86.7, 1.5, 0.050), ("C5", 88.0, 1.7, 0.050), ("A4", 89.5, 2.9, 0.062), ("Bb4", 92.0, 0.9, 0.055), ("A4", 92.8, 1.0, 0.055), ("D4", 93.7, 2.6, 0.060)):
        solo.add(strings(note, d, 0.40, 0.8, dyn=0.48, seed=int(s * 9), voices=3, detune=4, vib=(5.4, 20), width=0.25, air=0.06), at_(s), g * 1.5)
    ch.add(choir("D4", 8.5, 3, 4, dyn=0.25, seed=930, vowels=("mm", "oo")), at_(86), 0.040)
    ch.add(choir("A3", 8.5, 3, 4, dyn=0.25, seed=931, vowels=("mm", "oo")), at_(86.5), 0.040)
    for i, (pitch, start, gone, pan) in enumerate(((118, 0.0, 3.4, -0.6), (205, 0.5, 4.9, 0.5), (142, 0.9, 6.1, 0.15), (230, 1.6, 7.0, -0.35), (172, 0.3, 9.3, 0.05))):
        radio.add(babble(gone + 0.3, 940 + i, pitch, gone), at_(84.2 + start), 0.085 if i < 4 else 0.075, pan)

    # 95-106. Emerald. Warm, slow, and holding its breath.
    for k, (s, notes, d) in enumerate(((95.0, ("D2", "A2", "E3", "F3", "A3"), 6.0), (99.2, ("Bb1", "F2", "D3", "A3", "C4"), 5.0), (102.6, ("D2", "A2", "D3", "A3", "E4"), 3.9))):
        chord(st, notes, at_(s), d, 0.036, dyn=0.26, attack=1.9, release=1.9, seed=950 + k)
        for i, note in enumerate(notes[1:4]):
            ch.add(choir(note, d, 1.9, 1.9, dyn=0.28, seed=960 + k * 5 + i, vowels=("mm", "oo")), at_(s), 0.030)
    sub.add(drone("D1", 11, 2.5, 2.2, seed=970, dyn=0.38), at_(94.6), 0.13)
    r = rng("emerald")
    for k, (s, note) in enumerate(((96.0, "D4"), (97.75, "A4"), (99.5, "D5"), (101.25, "D4"), (103.0, "A4"))):   # no fourth note: it has not been answered yet
        bell_.add(bell(note, 5, 980 + k, 0.35), at_(s), 0.085)
    for i in range(26):
        s = r.uniform(95.5, 104.6)
        f = hz(str(r.choice(["D6", "A6", "E6", "F6", "A5", "C7"])))
        bell_.add(partials([f, f * 2.01, f * 3.0], [1, 0.25, 0.08], [0.9, 0.5, 0.3], 2.6, r, attack=0.05, spread=0.95), at_(s), 0.010 * r.uniform(0.4, 1.2))
    gas = moving_lp(noise(int(11 * SR), rng("gas"), -1), curve([(0, 300), (5, 1500), (11, 300)], int(11 * SR))) * curve([(0, 0), (4, 1), (9, 0.8), (11, 0)], int(11 * SR))
    air.add(gas, at_(94.8), 0.016)

    # 106. The title. Once.
    h = at_(106.0)
    air.add(riser(1.1, rng("title in"), 150, 2500, 3), h - 1.1, 0.03)
    hit.add(taikos(990, 9, 1.35, 1.25, 4.0, 0.010), h, 1.05)
    hit.add(subdrop(150, hz("D1"), 5.6, 0.22, harmonics=0.55), h, 0.75)
    hit.add(metal(991, 48, 5200, 90, 5.8, 2.6, 0.55), h, 0.17)
    hit.add(metal(992, 73.4, 2600, 40, 5.8, 3.2, 0.2), h + 0.012, 0.12)
    N = int(5.7 * SR)
    fall = curve([(0, 0), (0.05, 1), (0.8, 0.72), (5.7, 0)], N)
    for i, (note, g) in enumerate((("D1", 0.34), ("D2", 0.26), ("A2", 0.18), ("D3", 0.18), ("A3", 0.10))):
        hit.add(brass(note, 5.7, amp=fall, dyn=1.0, seed=1000 + i, voices=9), h + 0.008 * i, g)
    for i, (note, g) in enumerate((("D3", 0.10), ("A3", 0.10), ("D4", 0.12), ("A4", 0.11), ("D5", 0.09))):
        hit.add(choir(note, 5.7, amp=fall, dyn=0.95, seed=1010 + i, voices=18, vowels=("oh", "ah")), h + 0.01, g)
        hit.add(strings(hz(note), 5.7, amp=fall, dyn=0.9, seed=1020 + i, voices=12), h, 0.06)

    mix = (sub.verb(HALL, 0.10) + far.verb(DEEP, 0.50, 0.0) + st.verb(NAVE, 0.65, 0.7) + solo.verb(NAVE, 0.7, 0.75) + ch.verb(NAVE, 0.9, 0.5)
           + air.verb(NAVE, 0.3, 0.8) + bell_.verb(DEEP, 0.9, 0.6) + radio.verb(HALL, 0.25, 0.9))
    duck = curve([(0, 1), (h - 0.9, 1), (h - 0.12, 0.12), (h, 0.12), (h + 1, 0), (T + 1, 0)], n)
    return mix * duck + hit.verb(DEEP, 0.55, 0.95)


def master(x, loud, target):
    """Tone, density, level. `loud` is the passage (seconds) that sets the level; the rest falls where it falls."""
    x = filt(x, 24, None, 3)
    x = filt(x, gain=lambda f: (1 - 0.22 * np.exp(-(np.log2(np.maximum(f, 1) / 300) / 0.8) ** 2)) * (1 + 1.0 * smooth((np.log2(np.maximum(f, 1)) - 10.6) / 2.4)))
    x = mono_low(x)
    a, b = (int(s * SR) for s in loud)
    for _ in range(3):
        x = glue(x * db(target - loudness(x[:, a:b])), 1.0, 0.5)
    return limiter(x, -2.0)


if __name__ == "__main__":
    a, ra = master(before_the_cut(), (64, 71), -10.5)
    b, rb = master(after_the_cut(), (35, 38.5), -10.0)
    k = int(0.018 * SR)
    a[:, :480] *= smooth(np.arange(480) / 480)
    a[:, -k:] *= smooth(np.arange(k)[::-1] / k)                       # the cut, made after the reverb and the limiter
    m = int(1.6 * SR)
    b[:, -m:] *= smooth(np.arange(m)[::-1] / (m - 1)) ** 1.3
    print(f"limiter: before {ra:.1f} dB, after {rb:.1f} dB")
    write("Music/prologue.wav", np.concatenate([a, b], 1).astype(np.float32))
