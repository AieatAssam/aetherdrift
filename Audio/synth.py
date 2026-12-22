"""Offline synthesis toolkit for Aetherdrift's score and effects. numpy only.

Everything is stereo float32 shaped (2, n) at 48 kHz unless noted. Every random choice is seeded,
so a script renders the same file each time.
"""
import os
for _v in ("VECLIB_MAXIMUM_THREADS", "OPENBLAS_NUM_THREADS", "OMP_NUM_THREADS"):
    os.environ.setdefault(_v, "1")
import wave
import numpy as np

SR = 48000
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets/Aetherdrift/Resources/Audio")
CTRL = 64          # samples per control point
TABLE = 8192
TAU = 2 * np.pi

NAMES = {"C": 0, "Db": 1, "C#": 1, "D": 2, "Eb": 3, "E": 4, "F": 5, "F#": 6, "Gb": 6, "G": 7, "Ab": 8, "G#": 8, "A": 9, "Bb": 10, "B": 11}


def hz(note):
    """'D4' -> 293.66"""
    if not isinstance(note, str):
        return float(note)
    return 440.0 * 2 ** ((NAMES[note[:-1]] + 12 * (int(note[-1]) + 1) - 69) / 12)


def db(x):
    return 10 ** (x / 20)


def rng(*seed):
    return np.random.default_rng([abs(hash_int(s)) for s in seed])


def hash_int(s):
    if isinstance(s, (int, np.integer)):
        return int(s)
    h = 2166136261
    for ch in str(s):
        h = ((h ^ ord(ch)) * 16777619) & 0xFFFFFFFF
    return h


def smooth(x):
    x = np.clip(x, 0, 1)
    return x * x * (3 - 2 * x)


# ---------------------------------------------------------------- envelopes

def curve(points, n, shape="smooth"):
    """Breakpoints [(seconds, value), ...] -> n samples, with eased segments."""
    t = np.arange(0, n + CTRL, CTRL) / SR
    xs = np.array([p[0] for p in points], float)
    ys = np.array([p[1] for p in points], float)
    if shape == "linear":
        c = np.interp(t, xs, ys)
    else:
        i = np.clip(np.searchsorted(xs, t, side="right") - 1, 0, max(len(xs) - 2, 0))
        if len(xs) == 1:
            c = np.full_like(t, ys[0])
        else:
            u = smooth((t - xs[i]) / np.maximum(xs[i + 1] - xs[i], 1e-9))
            c = ys[i] + (ys[i + 1] - ys[i]) * u
    return upsample(c, n)


def upsample(c, n):
    return np.interp(np.arange(n), np.arange(len(c)) * CTRL, c).astype(np.float32)


def wander(n, rate, r):
    """Smooth random control signal, about unit range, `rate` new targets a second."""
    m = n // CTRL + 2
    k = int(m * CTRL / SR * rate) + 3
    pts = r.normal(0, 0.6, k)
    x = np.arange(m) * CTRL / SR * rate + r.random()
    x = np.minimum(x, k - 1.001)
    i = x.astype(int)
    u = smooth(x - i)
    return pts[i] * (1 - u) + pts[i + 1] * u      # control rate


def swell(n, attack, release, r=None, sustain=1.0, peak=None):
    """Bowed or sung note shape; `peak` puts the loudest point part-way through."""
    dur = n / SR
    a, rel = min(attack, dur * 0.6), min(release, dur * 0.7)
    if peak is None:
        return curve([(0, 0), (a, 1), (max(dur - rel, a + 1e-3), sustain), (dur, 0)], n)
    return curve([(0, 0), (dur * peak, 1), (dur, 0)], n)


# ---------------------------------------------------------------- filters (linear phase, FFT)

def fastlen(n):
    best = 1 << int(np.ceil(np.log2(max(n, 2))))
    for a in (1, 3, 5, 9, 15, 25, 27, 45):
        k = int(np.ceil(np.log2(max(n / a, 1))))
        if a * (1 << k) >= n:
            best = min(best, a * (1 << k))
    return best


def filt(x, lo=None, hi=None, order=4, gain=None, circular=False):
    """Butterworth-shaped magnitude filter, or any gain(f). Zero phase."""
    n = x.shape[-1]
    m = n if circular else fastlen(n + 9600)
    X = np.fft.rfft(x, m)
    f = np.fft.rfftfreq(m, 1 / SR)
    g = np.ones_like(f)
    if lo:
        g /= np.sqrt(1 + (lo / np.maximum(f, 1e-3)) ** (2 * order))
    if hi:
        g /= np.sqrt(1 + (f / hi) ** (2 * order))
    if gain is not None:
        g = g * gain(f)
    return np.fft.irfft(X * g.astype(np.float32), m)[..., :n].astype(np.float32)


def moving_lp(x, cutoff, circular=False, bands=(90, 180, 360, 720, 1440, 2900, 5800, 11600, 21000), order=2):
    """Low-pass whose cutoff follows a per-sample curve, by cross-fading a bank of fixed ones."""
    pos = np.interp(np.log(np.maximum(cutoff, 20)), np.log(bands), np.arange(len(bands)))
    out = np.zeros_like(x)
    for i, b in enumerate(bands):
        w = np.clip(1 - np.abs(pos - i), 0, 1).astype(np.float32)
        if w.max() <= 0:
            continue
        out += filt(x, hi=b, order=order, circular=circular) * w
    return out


def noise(n, r, colour=0.0, ch=2):
    """Gaussian noise; colour -1 pink-ish, -2 brown. Periodic over n, so it loops."""
    X = np.fft.rfft(r.standard_normal((ch, n), dtype=np.float32))
    f = np.maximum(np.fft.rfftfreq(n, 1 / SR), 15)
    X *= ((f / 1000) ** (colour / 2)).astype(np.float32)
    x = np.fft.irfft(X, n).astype(np.float32)
    return x / (x.std() + 1e-9)


# ---------------------------------------------------------------- spectra: amplitude of a harmonic at f

def _res(f, c, bw):
    return 1 / (1 + ((f - c) / bw) ** 2)


def sp_strings(f, f0, b):
    n = f / f0
    body = 0.55 + 0.9 * _res(f, 290, 70) + 0.7 * _res(f, 470, 90) + 0.5 * _res(f, 780, 160) + 0.8 * _res(f, 1250, 300) + 0.7 * _res(f, 2600, 700)
    fc = max(520 * 2 ** (b * 3.7), f0 * 1.6)
    return n ** -0.90 * body / (1 + (f / fc) ** 2.2)


def sp_brass(f, f0, b):
    n = f / f0
    fc = max(240 * 2 ** (b * 3.9), f0 * 1.4)
    return n ** -0.25 * np.exp(-(f / fc) ** 0.9) * (0.6 + 0.8 * _res(f, 620, 300) + 0.5 * _res(f, 1250, 450))


def sp_organ(f, f0, b):
    n = np.round(f / f0)
    keep = np.isin(n, [1, 2, 3, 4, 6, 8, 12, 16]).astype(float)
    return keep * n ** (-1.5 + 0.7 * b)


def sp_drone(f, f0, b):
    n = f / f0
    fc = 160 * 2 ** (b * 4)
    return n ** -0.75 / (1 + (f / fc) ** 2) * (0.7 + 0.5 * np.sin(n * 2.1) ** 2)


VOWELS = {
    "ah": [(720, 1.0, 110), (1130, 0.65, 120), (2600, 0.16, 190), (3300, 0.10, 240)],
    "oh": [(480, 1.0, 95), (840, 0.55, 110), (2500, 0.06, 190), (3200, 0.05, 240)],
    "oo": [(330, 1.0, 85), (740, 0.22, 110), (2350, 0.025, 180), (3100, 0.02, 240)],
    "mm": [(260, 1.0, 90), (900, 0.05, 160), (2200, 0.012, 220)],
    "eh": [(560, 1.0, 100), (1720, 0.45, 140), (2550, 0.22, 200), (3400, 0.1, 240)],
}


def sp_choir(vowel, size=1.0):
    forms = VOWELS[vowel]

    def fn(f, f0, b):
        n = f / f0
        src = n ** (-1.25 + 0.55 * b)
        env = sum(a * (0.7 + 0.6 * b if c > 1500 else 1) * _res(f, c * size, bw * (1 + 0.4 * (c > 1500))) for c, a, bw in forms)
        return src * (env + 0.012)
    return fn


def table(spec, f0, b, r_phase, top=15000):
    k = min(int(top / f0), TABLE // 2 - 2)
    n = np.arange(1, k + 1)
    a = spec(n * f0, f0, b)
    X = np.zeros(TABLE // 2 + 1, complex)
    X[1:k + 1] = a * np.exp(1j * r_phase[:k])
    x = np.fft.irfft(X)
    x = x / np.sqrt(np.mean(x ** 2))
    return np.append(x, x[0]).astype(np.float32)


# ---------------------------------------------------------------- ensembles

def ensemble(f0, dur, dark, bright, amp, colour, voices=10, detune=7, vib=(5.1, 13), drift=5,
             width=0.9, late=0.04, seed=0, air=0.0, air_band=(1800, 7000), glide=None, sizes=0.05, shimmer=0.12):
    """
    Many players on one pitch. Each has its own tuning, vibrato, slow drift, entry time, place and
    instrument body. `amp` and `colour` are per-sample curves: loudness, and dark(0)..bright(1).
    `dark`/`bright` are (spectrum, brightness) pairs.
    """
    f0 = hz(f0)
    n = len(amp)
    r = rng(seed, int(f0 * 100), n, 17)
    out = np.zeros((2, n), np.float32)
    m = n // CTRL + 2
    tc = np.arange(m) * CTRL / SR
    pans = np.linspace(-1, 1, voices) if voices > 1 else np.zeros(1)
    r.shuffle(pans)
    for v in range(voices):
        cents = r.normal(0, detune) + drift * wander(n, 0.7, r)
        rate = vib[0] * r.uniform(0.9, 1.1)
        vph = TAU * np.cumsum(rate * (1 + 0.06 * wander(n, 1.5, r))) * CTRL / SR + r.random() * TAU
        fade = smooth((tc - 0.25) / 0.9)
        cents = cents + vib[1] * r.uniform(0.6, 1.25) * fade * np.sin(vph)
        if glide is not None:
            cents = cents + glide[::CTRL][:m] if len(glide[::CTRL]) >= m else cents + np.pad(glide[::CTRL], (0, m - len(glide[::CTRL])), mode="edge")
        inc = upsample(f0 / SR * 2 ** (cents / 1200), n)
        ph = np.cumsum(inc, dtype=np.float64) + r.random()
        ph -= np.floor(ph)
        idx = (ph * TABLE).astype(np.float32)
        i = idx.astype(np.int32)
        np.minimum(i, TABLE - 1, out=i)
        fr = idx - i
        phases = r.random(TABLE // 2) * TAU
        s = r.normal(1, sizes)                        # each body resonates a little differently
        ta = table(lambda f, g, b: dark[0](f * s, g * s, b), f0, dark[1], phases)
        tb = table(lambda f, g, b: bright[0](f * s, g * s, b), f0, bright[1], phases)
        xa = ta[i] + fr * (ta[i + 1] - ta[i])
        xb = tb[i] + fr * (tb[i + 1] - tb[i])
        x = xa + (xb - xa) * colour
        x *= upsample(1 + shimmer * wander(n, 2.5, r), n)
        d = int(r.random() * late * SR)
        a = amp if d == 0 else np.concatenate([np.zeros(d, np.float32), amp[:n - d]])
        x *= a
        p = pans[v] * width
        out[0] += x * np.cos((p + 1) * np.pi / 4)
        out[1] += x * np.sin((p + 1) * np.pi / 4)
    out *= 0.9 / np.sqrt(voices)
    if air > 0:
        h = noise(max(n, 4096), r)[:, :n]
        out += filt(h, air_band[0], air_band[1], 2) * amp * (0.4 + 0.6 * colour) * air
    return out


def strings(note, dur, attack=0.5, release=1.0, dyn=0.5, seed=0, voices=11, amp=None, colour=None, swellto=None, **kw):
    n = int(dur * SR)
    amp = swell(n, attack, release) if amp is None else amp
    colour = (dyn * (0.35 + 0.65 * amp)).astype(np.float32) if colour is None else colour
    kw.setdefault("air", 0.035)
    return ensemble(note, dur, (sp_strings, 0.12), (sp_strings, 0.95), amp, colour, voices=voices, seed=seed, **kw)


def tremolo(note, dur, attack=0.5, release=1.0, dyn=0.5, seed=0, rate=11.0, amp=None, **kw):
    """Fast unmeasured bowing: every desk at its own speed, so it shivers instead of pulsing."""
    n = int(dur * SR)
    amp = swell(n, attack, release) if amp is None else amp
    out = np.zeros((2, n), np.float32)
    t = np.arange(n) / SR
    for k in range(4):
        r = rng(seed, k, "trem", n)
        ph = np.cumsum(upsample(rate * (1 + 0.1 * k - 0.15) * (1 + 0.08 * wander(n, 3, r)), n), dtype=np.float64) / SR
        bow = (0.30 + 0.70 * np.abs(np.sin(np.pi * ph + k)) ** 0.7).astype(np.float32)
        out += strings(note, dur, dyn=dyn, seed=seed * 7 + k, voices=3, amp=amp * bow, air=0.07, width=0.95, vib=(5, 4), **kw)
    return out * 0.62


def brass(note, dur, attack=0.12, release=0.6, dyn=0.6, seed=0, voices=7, amp=None, colour=None, bite=1.0, **kw):
    n = int(dur * SR)
    amp = swell(n, attack, release, sustain=0.8) if amp is None else amp
    if colour is None:
        colour = np.clip(dyn * amp ** 1.5 * bite, 0, 1).astype(np.float32)
    kw.setdefault("vib", (4.6, 5))
    kw.setdefault("air", 0.012)
    x = ensemble(note, dur, (sp_brass, 0.08), (sp_brass, 1.0), amp, colour, voices=voices, seed=seed, detune=6, width=0.75, **kw)
    return np.tanh(x * (0.8 + 1.4 * dyn)) / (0.8 + 1.0 * dyn)


def choir(note, dur, attack=0.9, release=1.6, dyn=0.5, seed=0, voices=14, vowels=("oo", "ah"), amp=None, colour=None, **kw):
    """Sections of singers. `colour` moves from the first vowel to the second as they open up."""
    n = int(dur * SR)
    f = hz(note)
    size = float(np.interp(f, [90, 180, 330, 700], [0.93, 1.0, 1.13, 1.2]))
    amp = swell(n, attack, release) if amp is None else amp
    colour = np.clip(dyn * 1.25 * amp, 0, 1).astype(np.float32) if colour is None else colour
    kw.setdefault("vib", (5.3, 20))
    kw.setdefault("air", 0.05)
    kw.setdefault("late", 0.11)
    return ensemble(note, dur, (sp_choir(vowels[0], size), 0.15), (sp_choir(vowels[1], size), 0.35 + 0.5 * dyn), amp, colour,
                    voices=voices, detune=9, drift=8, seed=seed, sizes=0.06, air_band=(900, 6000), **kw)


def drone(note, dur, attack=2, release=3, dyn=0.4, seed=0, voices=5, amp=None, colour=None, **kw):
    n = int(dur * SR)
    amp = swell(n, attack, release) if amp is None else amp
    colour = np.full(n, dyn, np.float32) if colour is None else colour
    return ensemble(note, dur, (sp_drone, 0.05), (sp_drone, 0.9), amp, colour, voices=voices, seed=seed, detune=5, drift=4,
                    vib=(0.23, 4), width=0.6, late=0.0, shimmer=0.25, **kw)


def spiccato(note, seed=0, dyn=0.6, voices=6, length=0.42):
    n = int(length * SR)
    t = np.arange(n) / SR
    amp = (smooth(t / 0.008) * np.exp(-t / 0.095)).astype(np.float32)
    amp *= smooth((length - t) / 0.05)
    col = np.clip(dyn * (0.35 + 0.65 * np.exp(-t / 0.05)), 0, 1).astype(np.float32)
    x = strings(note, length, seed=seed, voices=voices, amp=amp, colour=col, vib=(5, 0), late=0.012, air=0)
    r = rng(seed, "spic", int(hz(note)))
    scratch = filt(noise(n, r), 900, 6500, 2) * np.exp(-t / 0.018) * smooth(t / 0.002) * 0.16 * dyn
    return x + scratch.astype(np.float32)


# ---------------------------------------------------------------- struck things

def partials(freqs, amps, decays, dur, r, attack=0.002, spread=0.6, beat=0.0):
    """Modal synthesis: a sum of decaying modes, each with its own place in the stereo field."""
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float32) / SR
    out = np.zeros((2, n), np.float32)
    for f, a, d in zip(freqs, amps, decays):
        if f > 18000 or f < 15:
            continue
        m = min(n, int(d * 7.5 * SR) + 1)
        tt = t[:m]
        w = np.float64(TAU * f)
        x = np.sin((w * np.arange(m) / SR + r.random() * TAU) % TAU).astype(np.float32)
        if beat:
            x += np.sin((TAU * (f + r.uniform(-beat, beat)) * np.arange(m) / SR + r.random() * TAU) % TAU).astype(np.float32)
        x *= a * np.exp(-tt / d)
        p = r.uniform(-spread, spread)
        out[0, :m] += x * np.cos((p + 1) * np.pi / 4)
        out[1, :m] += x * np.sin((p + 1) * np.pi / 4)
    out *= smooth(t / attack)
    out *= smooth((dur - t) / min(0.05, dur * 0.2))
    return out


def bell(note, dur=5.0, seed=0, bright=0.5, attack=0.006):
    """The Lantern: glass and light. Near-harmonic partials that beat slowly."""
    r = rng(seed, "bell", int(hz(note)))
    f = hz(note)
    ratio = np.array([0.5, 1, 2.0, 3.003, 4.02, 5.43, 6.79, 8.2, 10.9])
    amps = np.array([0.22, 1, 0.42, 0.26, 0.14, 0.12, 0.07, 0.05, 0.03]) * (0.35 + bright) ** (np.arange(9) * 0.45)
    dec = dur * 0.30 / ratio ** 0.55
    return partials(f * ratio, amps * 0.34, dec, dur, r, attack=attack, spread=0.5, beat=0.45)


def pluck(note, seed=0, bright=0.5, dur=1.4):
    """Soft mallet and felt: the beacon's running figure."""
    r = rng(seed, "pluck", int(hz(note)))
    f = hz(note) * 2 ** (r.normal(0, 3) / 1200)
    k = np.arange(1, 9)
    amps = k ** (-1.9 + 0.8 * bright) * (0.8 + 0.4 * r.random(8))
    return partials(f * k * (1 + 0.0004 * k ** 2), amps * 0.5, 0.42 * dur / k ** 0.8, dur, r, attack=0.005, spread=0.25)


def taiko(size=1.0, dur=2.6, seed=0, force=1.0):
    """One large drum: a falling body note, skin modes, stick and room air."""
    r = rng(seed, "taiko")
    n = int(dur * SR)
    t = np.arange(n) / SR
    f = 58 / size * r.uniform(0.96, 1.04)
    fall = f * (1 + (0.9 + 0.5 * force) * np.exp(-t / 0.028) + 0.10 * np.exp(-t / 0.25))
    body = np.sin(TAU * np.cumsum(fall) / SR) * np.exp(-t / (0.42 * size))
    x = np.stack([body, body]).astype(np.float32)
    ratios = np.array([1.59, 2.14, 2.30, 2.65, 2.92, 3.5, 4.06, 4.9, 6.1])
    x += partials(f * ratios * r.uniform(0.98, 1.02, 9), 0.34 * r.uniform(0.5, 1, 9) * force, 0.20 * size / ratios ** 0.5, dur, r, 0.001, 0.4)
    stick = filt(noise(n, r), 180, 3200 * (0.4 + 0.6 * force), 2) * np.exp(-t / 0.022) * 0.35 * force
    air = filt(noise(n, r, -1), 40, 320, 2) * np.exp(-t / 0.16) * 0.22
    x += (stick + air).astype(np.float32)
    x *= smooth(t / 0.0008) * smooth((dur - t) / 0.2)
    return np.tanh(x * (1 + 0.9 * force)).astype(np.float32)


def taikos(seed=0, players=6, size=1.0, force=1.0, dur=3.2, loose=0.022):
    """A row of drummers, never quite together."""
    n = int(dur * SR)
    out = np.zeros((2, n), np.float32)
    r = rng(seed, "row")
    for p in range(players):
        x = taiko(size * r.uniform(0.86, 1.16), dur - 0.1, seed * 31 + p, force * r.uniform(0.85, 1.05))
        d = int(abs(r.normal(0, loose)) * SR)
        pan = r.uniform(-0.7, 0.7)
        m = min(n - d, x.shape[1])
        out[0, d:d + m] += x[0, :m] * np.cos((pan + 1) * np.pi / 4)
        out[1, d:d + m] += x[1, :m] * np.sin((pan + 1) * np.pi / 4)
    return out / np.sqrt(players) * 1.1


def metal(seed=0, low=70, high=5200, modes=70, dur=6.0, decay=2.2, hardness=0.5, attack=0.0015):
    """A struck hull plate or a dropped girder: dense, inharmonic, long."""
    r = rng(seed, "metal")
    f = np.sort(low * (high / low) ** (np.linspace(0, 1, modes) ** 0.8) * r.uniform(0.94, 1.06, modes))
    a = r.uniform(0.2, 1, modes) * (f / low) ** (-0.9 + 0.7 * hardness)
    d = decay * (f / low) ** -0.48 * r.uniform(0.6, 1.3, modes)
    x = partials(f, a * 0.4, d, dur, r, attack=attack, spread=0.85, beat=0.7)
    n = x.shape[1]
    t = np.arange(n) / SR
    x += (filt(noise(n, r), 500, 7000, 2) * np.exp(-t / 0.03) * 0.25 * hardness).astype(np.float32)
    return x


def subdrop(f1, f2, dur, fall=0.35, seed=0, harmonics=0.35, attack=0.004):
    """Sine falling to rest, with enough overtones that a phone still says something."""
    n = int(dur * SR)
    t = np.arange(n) / SR
    f = f2 + (f1 - f2) * np.exp(-t / fall)
    ph = TAU * np.cumsum(f) / SR
    x = np.sin(ph) + harmonics * (0.6 * np.sin(2 * ph + 0.4) + 0.4 * np.sin(3 * ph + 1.0) + 0.28 * np.sin(4 * ph) + 0.18 * np.sin(6 * ph))
    x *= smooth(t / attack) * np.exp(-t / (dur * 0.34)) * smooth((dur - t) / (dur * 0.2))
    return np.stack([x, x]).astype(np.float32)


def riser(dur, r, lo=300, hi=9000, power=2.4):
    n = int(dur * SR)
    t = np.arange(n) / n
    x = noise(n, r, -0.6)
    x = moving_lp(x, lo * (hi / lo) ** t)
    return (x * (t ** power)).astype(np.float32)


def crackle(n, r, density=9, lo=700, hi=6500, circular=False):
    """Embers: sparse, tiny, uneven. Density may be a curve."""
    dens = np.broadcast_to(np.asarray(density, np.float32), (n,))
    x = np.zeros((2, n), np.float32)
    hits = np.nonzero(r.random(n) < dens / SR)[0]
    for h in hits:
        g = r.exponential(0.5) + 0.05
        p = r.uniform(-0.9, 0.9)
        x[0, h] += g * np.cos((p + 1) * np.pi / 4) * 30
        x[1, h] += g * np.sin((p + 1) * np.pi / 4) * 30
    k = int(0.012 * SR)
    kern = r.standard_normal(k) * np.exp(-np.arange(k) / (0.0016 * SR))
    K = np.zeros(n)
    K[:k] = kern
    x = np.fft.irfft(np.fft.rfft(x) * np.fft.rfft(K), n).astype(np.float32)
    return filt(x, lo, hi, 2, circular=circular) * 0.12


# ---------------------------------------------------------------- space

def impulse(t60, seed=0, predelay=0.02, dark=1.0, bloom=0.03, length=None):
    """
    Synthetic hall. Seconds to fall 60 dB for lows, mids and highs come from t60, falling with
    frequency as air absorbs it. `bloom` is how slowly the tail builds.
    """
    r = rng(seed, "ir")
    length = length or t60 * 1.15 + predelay
    n = int(length * SR)
    t = np.arange(n) / SR
    out = np.zeros((2, n), np.float32)
    edges = [(0, 220, 1.12), (220, 700, 1.0), (700, 1800, 0.82), (1800, 4200, 0.55 / dark ** 0.3), (4200, 9000, 0.32 / dark ** 0.6), (9000, 24000, 0.16 / dark)]
    w = noise(n, r)
    W = np.fft.rfft(w)
    f = np.fft.rfftfreq(n, 1 / SR)
    for lo, hi, k in edges:
        g = 1 / np.sqrt(1 + (f / hi) ** 8) * (1 / np.sqrt(1 + (lo / np.maximum(f, 1e-3)) ** 8) if lo else 1)
        band = np.fft.irfft(W * g, n)
        out += (band * np.exp(-6.91 * t / (t60 * k))).astype(np.float32)
    out *= smooth(t / bloom)
    for _ in range(14):                                   # early reflections off far walls
        d = int(r.uniform(0.008, 0.09) * SR)
        c = r.integers(0, 2)
        if d < n:
            out[c, d] += r.choice([-1, 1]) * r.uniform(1.5, 5) * np.exp(-d / SR / 0.06)
    out *= smooth((length - t) / (length * 0.15))
    out = filt(out, 45, None, 2)
    out = np.pad(out, ((0, 0), (int(predelay * SR), 0)))[:, :n]
    return out / np.sqrt((out ** 2).sum(1, keepdims=True))


def convolve(x, ir, circular=False):
    n = x.shape[1]
    m = n if circular else fastlen(n + ir.shape[1])
    if circular and ir.shape[1] > n:
        raise ValueError("impulse longer than loop")
    return np.fft.irfft(np.fft.rfft(x, m) * np.fft.rfft(ir, m), m)[:, :n].astype(np.float32)


class Bus:
    """A stem. Circular ones wrap whatever runs past the end, so loops have no seam."""

    def __init__(self, seconds, circular=False):
        self.n = int(round(seconds * SR))
        self.circular = circular
        self.x = np.zeros((2, self.n), np.float32)

    def add(self, s, at, gain=1.0, pan=0.0):
        i = int(round(at * SR))
        if s.ndim == 1:
            s = np.stack([s, s])
        if pan:
            s = s * np.array([[min(1, 1 - pan)], [min(1, 1 + pan)]], np.float32)
        s = s * np.float32(gain)
        if self.circular:
            i %= self.n
            while s.shape[1]:
                m = min(s.shape[1], self.n - i)
                self.x[:, i:i + m] += s[:, :m]
                s = s[:, m:]
                i = 0
        else:
            if i < 0:
                s, i = s[:, -i:], 0
            m = min(s.shape[1], self.n - i)
            if m > 0:
                self.x[:, i:i + m] += s[:, :m]
        return self

    def verb(self, ir, wet, dry=1.0):
        return self.x * dry + convolve(self.x, ir, self.circular) * wet

    def echo(self, delay, feedback=0.5, hi=2400, repeats=5, mix=0.5):
        """Ping-pong repeats, each darker than the last."""
        src = self.x.copy()
        tap = src
        for k in range(1, repeats + 1):
            tap = filt(tap[::-1] * feedback, 200, hi, 1, circular=self.circular)
            self.add(tap, delay * k, mix)
        return self


# ---------------------------------------------------------------- mastering

def mono_low(x, f=110, circular=False):
    lo = filt(x, hi=f, order=4, circular=circular)
    m = lo.mean(0, keepdims=True)
    return x - lo + m


def upsampled_peak(x, block=48):
    """Largest 4x-oversampled value in each block, per block, both channels."""
    n = x.shape[1]
    nb = -(-n // block)
    out = np.zeros(nb, np.float32)
    seg, pad = SR * 8, 512
    for a in range(0, n, seg):
        lo, hi = max(0, a - pad), min(n, a + seg + pad)
        c = x[:, lo:hi]
        m = c.shape[1]
        X = np.fft.rfft(c)
        up = np.abs(np.fft.irfft(X, m * 4) * 4).max(0)[(a - lo) * 4:(a - lo + min(seg, n - a)) * 4]
        k = -(-len(up) // (block * 4))
        up = np.pad(up, (0, k * block * 4 - len(up))).reshape(k, -1).max(1)
        out[a // block:a // block + k] = up
    return out


def limiter(x, ceiling=-2.0, hold=0.012, release=0.16, circular=False):
    """Look-ahead limiter: gain is the smoothed local minimum, so it never overshoots."""
    block = 48
    pk = upsampled_peak(x)
    g = np.minimum(1, db(ceiling - 0.1) / np.maximum(pk, 1e-9))
    w = int((hold + release) * SR / block) | 1
    mode = "wrap" if circular else "edge"
    padded = np.pad(g, w, mode=mode)
    low = np.lib.stride_tricks.sliding_window_view(padded, w).min(1)
    kern = np.hanning(w + 2)[1:-1]
    kern /= kern.sum()
    sm = np.convolve(low, kern, "valid")
    c0 = (len(sm) - len(g)) // 2
    sm = np.minimum(sm[c0:c0 + len(g)], 1)
    pts = np.arange(len(g)) * block + block / 2
    if circular:
        pts = np.concatenate([[pts[0] - block], pts, [pts[-1] + block]])
        sm = np.concatenate([[sm[-1]], sm, [sm[0]]])
    return x * np.interp(np.arange(x.shape[1]), pts, sm).astype(np.float32), 20 * np.log10(sm.min())


def glue(x, drive=1.0, mix=0.6):
    """Soft saturation. Adds density and low harmonics without flattening the quiet parts."""
    return x * (1 - mix) + np.tanh(x * drive) / drive * mix


def loudness(x):
    """Integrated LUFS (BS.1770 gating); K-weighting applied in the frequency domain."""
    def K(f):
        w = np.maximum(f, 1e-3)
        shelf = np.sqrt((1 + (w / 1500) ** 4 * 1.585 ** 2) / (1 + (w / 1500) ** 4))
        hp = 1 / (1 + (38 / w) ** 2)
        return shelf * hp
    y = filt(x, gain=K)
    h, wlen = int(0.1 * SR), 4
    k = y.shape[1] // h
    e = (y[:, :k * h].reshape(2, k, h) ** 2).mean(2).sum(0)
    if k < wlen:
        return -0.691 + 10 * np.log10(e.mean() + 1e-12)
    p = np.convolve(e, np.ones(wlen) / wlen, "valid")
    L = -0.691 + 10 * np.log10(p + 1e-12)
    p1 = p[L > -70]
    if not len(p1):
        return -70.0
    gate = -0.691 + 10 * np.log10(p1.mean()) - 10
    return -0.691 + 10 * np.log10(p[(L > -70) & (L > gate)].mean())


def write(path, x, stereo=True):
    """16-bit WAV with triangular dither."""
    full = os.path.join(OUT, path)
    os.makedirs(os.path.dirname(full), exist_ok=True)
    x = np.asarray(x, np.float32)
    if not stereo:
        x = x.mean(0, keepdims=True)
    r = np.random.default_rng(1)
    d = (r.random(x.shape, np.float32) - r.random(x.shape, np.float32)) * 0.9
    q = np.clip(np.round(x * 32767 + d), -32768, 32767).astype("<i2")
    if not np.any(x[:, :8]):
        q[:, :1] = 0
    with wave.open(full, "wb") as f:
        f.setnchannels(x.shape[0])
        f.setsampwidth(2)
        f.setframerate(SR)
        f.writeframes(q.T.tobytes())
    pk = 20 * np.log10(upsampled_peak(np.vstack([x, x])[:2]).max() + 1e-9)
    print(f"{path}: {x.shape[1] / SR:.3f}s peak {pk:.1f} dBTP, about {loudness(np.vstack([x, x])[:2]):.1f} LUFS", flush=True)
