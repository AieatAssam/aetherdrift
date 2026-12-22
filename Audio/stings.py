"""Endings. victory resolves the Lantern's call to D major; loss lets it fall apart."""
from synth import *

HALL = impulse(3.8, 21, 0.03)
NAVE = impulse(6.5, 22, 0.05, dark=1.2, bloom=0.08)


def finish(name, x, target, fade):
    n = x.shape[1]
    x = mono_low(filt(x, 25, None, 3))
    x = filt(x, gain=lambda f: 1 - 0.2 * np.exp(-(np.log2(np.maximum(f, 1) / 300) / 0.8) ** 2) + 0.35 * smooth((np.log2(np.maximum(f, 1)) - 11) / 2.3))
    for _ in range(2):
        x = glue(x * db(target - loudness(x)), 1.0, 0.5)
    x, red = limiter(x, -2.0)
    m = int(fade * SR)
    x[:, -m:] *= smooth(np.arange(m)[::-1] / (m - 1))
    x[:, :96] *= np.linspace(0, 1, 96, dtype=np.float32)
    print(f"limiter {red:.1f} dB")
    write(f"Music/{name}.wav", x)


def victory():
    T = 21.0
    low, st, ch, br, pc, gl, air = (Bus(T) for _ in range(7))
    # D A D F, as it was sent. Then the answer: F sharp.
    times = (0.3, 1.8, 3.3, 4.8)
    bass = (("Bb1", "F2", "D3", "F3"), ("G1", "D2", "Bb2", "G3"), ("C2", "G2", "E3", "G3"), ("A1", "E2", "D3", "A3"))
    for k, (at, note, notes) in enumerate(zip(times, ("D4", "A4", "D5", "F5"), bass)):
        g = 0.45 + 0.16 * k
        d = 2.0 if k < 3 else 2.7
        ch.add(choir(note, d + 0.7, 0.3, 0.9, dyn=0.5 + 0.13 * k, seed=10 + k, voices=18), at, 0.16 * g)
        ch.add(choir(hz(note) / 2, d + 0.7, 0.3, 0.9, dyn=0.5, seed=20 + k), at, 0.10 * g)
        st.add(strings(hz(note) * 2, d + 0.6, 0.3, 0.8, dyn=0.7, seed=30 + k, voices=14), at, 0.055 * g)
        br.add(brass(hz(note) / 2, d + 0.4, 0.18, 0.6, dyn=0.4 + 0.12 * k, seed=40 + k), at, 0.17 * g)
        gl.add(bell(note, 5, 50 + k, 0.8), at, 0.12)
        for i, b in enumerate(notes):
            st.add(strings(b, d + 0.8, 0.35, 0.9, dyn=0.5 + 0.1 * k, seed=60 + k * 5 + i), at - 0.1, 0.075 * g)
        low.add(brass(notes[0], d + 0.4, 0.2, 0.7, dyn=0.55, seed=80 + k, voices=6), at, 0.20 * g)
        pc.add(taikos(90 + k, 6, 1.2, 0.6 + 0.12 * k, 3.0), at, 0.42 * g)
    for j in range(20):                                        # run-up
        at = 5.1 + 2.35 * (j / 20) ** 0.85
        pc.add(taiko(1.1 - 0.012 * j, 1.8, 110 + j, 0.4 + 0.03 * j), at, 0.10 + 0.012 * j, 0.4 if j % 2 else -0.4)
    air.add(riser(2.4, rng("up"), 300, 9000, 2.4), 5.1, 0.10)

    h = 7.5
    m = int(9.5 * SR)
    big = curve([(0, 0), (0.09, 1), (1.6, 0.82), (4.5, 0.62), (9.5, 0)], m)
    for i, (note, g) in enumerate((("D2", 0.13), ("A2", 0.10), ("D3", 0.10), ("F#3", 0.10), ("A3", 0.09), ("D4", 0.08))):
        br.add(brass(note, 9.5, amp=big, dyn=0.85, seed=130 + i, voices=8), h, g)
        st.add(strings(note, 9.5, amp=big, dyn=0.8, seed=140 + i, voices=13), h, 0.075)
    for i, (note, g) in enumerate((("D3", 0.08), ("A3", 0.08), ("D4", 0.10), ("F#4", 0.11), ("A4", 0.10), ("D5", 0.10), ("F#5", 0.12), ("A5", 0.05))):
        ch.add(choir(note, 9.5, amp=big, dyn=0.95, seed=150 + i, voices=20, vowels=("oh", "ah")), h, g)
        if i > 2:
            st.add(strings(hz(note) * 2, 9.5, amp=big, dyn=0.7, seed=160 + i, voices=12), h, 0.022)
    low.add(brass("D1", 9.5, amp=big, dyn=0.95, seed=170, voices=7), h, 0.22)
    low.add(subdrop(120, hz("D1"), 5, 0.2, harmonics=0.4), h, 0.55)
    pc.add(taikos(180, 9, 1.3, 1.2, 4.0, 0.012), h, 0.85)
    pc.add(metal(181, 73.4, 6000, 70, 6, 2.4, 0.5), h, 0.09)
    pc.add(taikos(182, 6, 1.3, 0.8, 3.0), h + 3.0, 0.35)
    # One last call, on glass, with its answer.
    for k, (at, note) in enumerate(((11.6, "D5"), (12.4, "A5"), (13.2, "D6"), (14.2, "F#6"))):
        gl.add(bell(note, 6, 190 + k, 0.6), at, 0.075)
    st.add(strings("D3", 7, 2, 4.5, dyn=0.3, seed=200), 13, 0.05)
    st.add(strings("F#4", 7, 2, 4.5, dyn=0.3, seed=201), 13, 0.035)
    st.add(strings("A3", 7, 2, 4.5, dyn=0.3, seed=202), 13, 0.035)
    low.add(drone("D2", 8, 2, 5, seed=203, dyn=0.3), 12.5, 0.08)
    x = (low.verb(HALL, 0.15) + st.verb(HALL, 0.6, 0.8) + ch.verb(NAVE, 0.75, 0.55) + br.verb(HALL, 0.5, 0.8) + pc.verb(NAVE, 0.4, 0.9)
         + gl.verb(NAVE, 0.8, 0.6) + air.verb(NAVE, 0.3))
    finish("victory", x, -15.5, 3.0)


def loss():
    T = 15.5
    low, st, ch, gl, pc = (Bus(T) for _ in range(5))
    pc.add(taiko(1.9, 3, 1, 0.8), 0.02, 0.75)
    low.add(subdrop(75, 30, 5.0, 0.7, harmonics=0.5), 0.02, 0.45)
    # The call falls apart: each note later, darker, and shorter of breath than the last.
    for k, (at, note, d) in enumerate(((1.2, "F5", 2.6), (3.0, "D5", 2.8), (5.2, "A4", 3.0), (8.0, "D4", 4.5))):
        ch.add(choir(note, d, 0.35, d * 0.65, dyn=0.42 - 0.08 * k, seed=10 + k, vowels=("mm", "ah" if k < 2 else "oo"), voices=12 - 2 * k), at, 0.13 - 0.008 * k)
        gl.add(bell(note, 5, 20 + k, 0.4 - 0.08 * k), at + 0.05, 0.095)
        st.add(strings(note, d + 0.4, 0.5, d * 0.6, dyn=0.32, seed=30 + k, voices=4), at, 0.055)
    for k, (at, notes) in enumerate(((0.8, ("D2", "Bb2", "F3")), (4.6, ("G1", "D3", "Bb3")), (7.8, ("D2", "A2", "D3")))):
        for i, note in enumerate(notes):
            st.add(strings(note, 5.2 if k < 2 else 6.8, 1.3, 2.6 if k < 2 else 5.0, dyn=0.34 - 0.05 * k, seed=40 + k * 4 + i), at, 0.06)
    st.add(tremolo("Eb4", 3.0, 1.8, 0.8, dyn=0.3, seed=60), 4.0, 0.02)
    low.add(drone("D1", 14.5, 1.0, 8, seed=61, dyn=0.45), 0.5, 0.17)
    for i, at in enumerate((6.6, 7.05, 9.2, 9.7, 12.2)):       # it stops before the second beat
        pc.add(taiko(1.7, 2.6, 70 + i, 0.3 - 0.03 * i), at, 0.36 - 0.05 * i)
    x = low.verb(HALL, 0.12) + st.verb(NAVE, 0.7, 0.65) + ch.verb(NAVE, 1.0, 0.4) + gl.verb(NAVE, 0.9, 0.5) + pc.verb(HALL, 0.35)
    finish("loss", x, -18.0, 4.0)


if __name__ == "__main__":
    victory()
    loss()
