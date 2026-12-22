"""Assembles the beds for chapters 2 to 4 from the ElevenLabs takes in score-takes/. Sister of score.py. The four ending films are in endings.py.

python3 Audio/score_chapters.py [cue ...]     drift_bed rim_bed harbour_bed

Beds are exactly 3,840,000 frames (80 s at 48 kHz), the same as shallows_bed, and are built as a ring: every join, including the
one from the last sample to the first, is an equal-power crossfade between playing music. The synth toolkit only adds what the
takes cannot promise: the unbroken low D, the plucked glints, the four-note theme (D A D F) and the notes that must stop on time.
"""
import subprocess, sys
from synth import *

HERE = os.path.dirname(os.path.abspath(__file__))
LENGTH = 80.0
N = int(LENGTH * SR)
NAVE = impulse(9.0, 12, 0.05, dark=1.4, bloom=0.12)
DEEP = impulse(13.0, 13, 0.09, dark=2.4, bloom=0.35)
MOTIF = ("D4", "A4", "D5", "F5")


def take(name, start=0.0, dur=None):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", os.path.join(HERE, "score-takes", name + ".mp3"), "-ac", "2", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    x = np.frombuffer(raw, np.float32).reshape(-1, 2).T
    a = int(start * SR)
    return x[:, a:a + int(dur * SR) if dur else None].copy()


def level(x, lufs):
    return x * db(lufs - loudness(x))


def shape(x, points):
    """Gain in dB along (seconds, dB) points, straight lines in dB."""
    t = np.arange(x.shape[1]) / SR
    return x * db(np.interp(t, [p[0] for p in points], [p[1] for p in points])).astype(np.float32)


def ride(x, amount, circular=True, window=7.0, most=9.0):
    """A slow hand on the fader: pulls the level towards its own average, so a bed never vanishes or shouts under play."""
    h = SR // 10
    e = (x[:, :x.shape[1] // h * h].reshape(2, -1, h) ** 2).mean((0, 2))
    k = np.hanning(int(window * 10) + 2)[1:-1]; k /= k.sum()
    e = np.convolve(np.pad(e, len(k), mode="wrap" if circular else "edge"), k, "same")[len(k):-len(k)]
    L = 10 * np.log10(e + 1e-9)
    g = np.clip((np.median(L) - L) * amount, -most, most)
    at = (np.arange(len(g)) + 0.5) * h
    if circular: at, g = np.concatenate([[at[0] - h], at, [at[-1] + h]]), np.concatenate([[g[-1]], g, [g[0]]])
    return x * db(np.interp(np.arange(x.shape[1]), at, g)).astype(np.float32)


def ring(parts, fade=6.0):
    """Lays (take, start, seconds, LUFS) end to end round the loop, each overlapping the next by `fade` seconds."""
    assert abs(sum(p[2] - fade for p in parts) - LENGTH) < 1e-6
    b, at, f = Bus(LENGTH, circular=True), 0.0, int(fade * SR)
    ramp = np.linspace(0, np.pi / 2, f, dtype=np.float32)
    for name, start, dur, lufs in parts:
        x = level(ride(take(name, start, dur), 0.6, circular=False), lufs)
        x[:, :f] *= np.sin(ramp); x[:, -f:] *= np.cos(ramp)
        b.add(x, at); at += dur - fade
    return b.x


def pedal(gain):
    """The low D that never leaves, on overlapping breaths."""
    b = Bus(LENGTH, circular=True)
    for k in range(5):
        b.add(drone("D1", 21, 4.5, 4.5, seed=700 + k, dyn=0.34), 16 * k, 0.095)
        b.add(drone("D2", 21, 5.0, 5.0, seed=710 + k, dyn=0.22), 16 * k + 5, 0.045)
    return b.x * db(gain)


def finish_bed(name, x):
    x = filt(x, 26, None, 3, circular=True)
    x = mono_low(ride(x, 0.35), circular=True)
    x = level(x, -19.2)
    x, cut = limiter(x, -6.0, circular=True)
    x = level(x, -19.3)
    assert x.shape == (2, N)
    write(f"Music/{name}.wav", x)


def drift_bed():
    """Amber light and other people's lamps. Warmer and busier than the Shallows, and not quite safe."""
    x = ring([("drift2", 4.0, 76.0, -20.5), ("drift1", 5.0, 16.0, -21.0)])     # drift1 moves to a real F sharp after 18 s
    pl, glint, st = (Bus(LENGTH, circular=True) for _ in range(3))
    r = rng("amber")
    for k, (at, notes) in enumerate(((3, ("D2", "A2", "F3")), (13.5, ("D2", "C3")), (22, ("A2", "F3", "E3")), (33, ("D2", "A2", "Bb2")), (43.5, ("D3", "F3")), (52, ("D2", "A2", "F3")), (64, ("A2", "E3")), (73, ("D2", "Bb2", "A2")))):
        for i, note in enumerate(notes):                              # a cello plucked, never on a beat
            pl.add(pluck(note, 720 + k * 4 + i, 0.35, 2.2), at + i * 1.1 + r.normal(0, 0.06), 0.13 * r.uniform(0.7, 1), -0.25)
    for k in range(17):                                               # a dulcimer in another room
        note = str(r.choice(["D5", "F5", "A5", "E5", "A4", "D6", "C5"]))
        for j in range(int(r.integers(1, 4))):
            glint.add(pluck(note, 760 + k, 0.8, 1.6), k * 80 / 17 + r.uniform(0, 3) + 0.17 * j, 0.040 * 0.7 ** j, r.uniform(-0.6, 0.6))
    for k, (at, a, b) in enumerate(((8, "F3", "A3"), (30, "F3", "Bb3"), (54, "F3", "C4"))):  # the minor third the takes leave open
        for i, note in enumerate((a, b)): st.add(strings(note, 16, 5.5, 6, dyn=0.36, seed=790 + k * 2 + i, voices=8), at + i, 0.040)
    finish_bed("drift_bed", x + pedal(-9) + pl.verb(NAVE, 0.45, 0.9) + glint.verb(NAVE, 0.8, 0.6) + st.verb(NAVE, 0.6, 0.7))


def rim_bed():
    """One dead star. Glass, a cold open sky, and an organ so low it is mostly floor."""
    x = ring([("rim2", 5.0, 67.0, -20.0), ("rim1", 29.5, 25.0, -23.0)])
    glass = Bus(LENGTH, circular=True)
    for i, (at, notes) in enumerate(((12, ("D4", "A4")), (39, ("D4",)), (60, ("D4", "A4", "D5")))):  # the Lantern again, too far off to finish
        for k, note in enumerate(notes): glass.add(bell(note, 7, 800 + i * 4 + k, 0.35, attack=0.05), at + 2.2 * k, 0.05)
    finish_bed("rim_bed", x + pedal(-5) + glass.verb(DEEP, 1.0, 0.3))


def harbour_bed():
    """Home, or the shadow of it. The theme comes back in pieces, and only once whole."""
    x = ring([("harbour1", 1.5, 86.0, -20.0)])
    cello, bells, ch = (Bus(LENGTH, circular=True) for _ in range(3))
    #        loop seconds, how much of the theme, seconds between notes. Laid where the take rests on D minor.
    for i, (at, count, gap) in enumerate(((4.0, 2, 2.0), (21.5, 3, 1.8), (44.0, 1, 2.0), (59.0, 4, 2.1), (73.5, 2, 2.0))):
        for k in range(count):
            f = hz(MOTIF[k]) / 2
            last = k == count - 1
            cello.add(strings(f, gap + (3.0 if last else 0.9), 0.35, 1.9 if last else 0.6, dyn=0.42, seed=820 + i * 5 + k, voices=2, vib=(5.0, 16), width=0.25, detune=3), at + gap * k, 0.105)
            bells.add(bell(MOTIF[k], 5, 850 + i * 5 + k, 0.3), at + gap * k + 0.05, 0.045)
    for k, at in enumerate((10, 34, 66)):
        for i, note in enumerate(("D3", "A3", "D4")): ch.add(choir(note, 15, 6, 7, dyn=0.3, seed=880 + k * 4 + i, vowels=("mm", "oo")), at + i, 0.034)
    finish_bed("harbour_bed", x + pedal(-9) + cello.verb(NAVE, 0.55, 0.8) + bells.verb(DEEP, 0.9, 0.4) + ch.verb(NAVE, 1.0, 0.35))


CUES = [drift_bed, rim_bed, harbour_bed]
if __name__ == "__main__":
    for cue in CUES:
        if len(sys.argv) == 1 or cue.__name__ in sys.argv[1:]: cue()
