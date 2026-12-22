"""Effects for chapters 2 to 4, cut from the ElevenLabs takes in sfx-takes/ and levelled by the same rules as sfx.py.

python3 Audio/sfx_chapters.py [name ...]
"""
import subprocess, sys
from synth import *

HERE = os.path.dirname(os.path.abspath(__file__))
HALL = impulse(4.0, 11, 0.03)
LEVEL = dict(kiln_torches=-13, choir_ropes=-12, record_needle=-11, refinery_anchor=-6, refinery_bank=-12, module_lock=-3.5,
             deck_lights_fail=-6, lantern_wake=-5, array_fire=-2, mesh_join=-11, lamp_click=-15)
LOOPED = ("kiln_torches",)
DENSE = ("module_lock", "array_fire")
MONO = ("lamp_click",)
QUIET = dict(choir_ropes=-27.5, refinery_bank=-26)    # LUFS. One creak or valve sets the peak and buries the rest, so these go up into a limiter


def take(name, start=0.0, end=None, speed=1.0):
    rate = int(SR * speed)
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", os.path.join(HERE, "sfx-takes", name + ".mp3"), "-af", f"aresample={SR},asetrate={rate},aresample={SR}", "-ac", "2", "-f", "f32le", "-"], capture_output=True, check=True).stdout
    x = np.frombuffer(raw, np.float32).reshape(-1, 2).T
    return x[:, int(start * SR):int(end * SR) if end else None].copy()


def shape(x, points):
    t = np.arange(x.shape[1]) / SR
    return x * db(np.interp(t, [p[0] for p in points], [p[1] for p in points])).astype(np.float32)


def unit(x):
    return x / np.abs(x).max()


def kiln_torches():
    """Cutting, a long way off through other people's hulls. A 12 s ring."""
    x = take("kiln_torches_2", 0.2, 13.7); n, f = 12 * SR, int(1.5 * SR)
    r = np.linspace(0, np.pi / 2, f, dtype=np.float32)
    y = x[:, :n].copy(); y[:, :f] = y[:, :f] * np.sin(r) + x[:, n:n + f] * np.cos(r)
    return y


def choir_ropes():
    return take("choir_ropes_1", 0.9, 12.0)


def record_needle():
    """The tones from one take, the grit of the needle from the other."""
    a, b = take("record_needle_2", 0.3, 8.7), filt(take("record_needle_1", 0.3, 8.7), 450, None, 2)
    return unit(a) + unit(b) * 0.35


def refinery_anchor():
    return take("refinery_anchor_1", 0.0, 6.9)


def refinery_bank():
    return shape(take("refinery_bank_1", 0.15, 5.9), [(0, 0), (3.5, 0), (5.7, -10)])


def module_lock():
    """Slides, slides, and then the ship is a different ship."""
    x = unit(take("module_lock_1", 0.0, 7.8)); b = Bus(8.0)
    b.add(shape(x, [(0, -4), (3.0, 0), (7.8, 0)]), 0, 0.8)
    b.add(taikos(41, 6, 2.0, 1.0, 3.2, loose=0.006), 3.2, 0.55)
    b.add(subdrop(70, 32, 1.8, seed=42), 3.2, 0.35)
    b.add(filt(metal(43, 60, 1800, 50, 4.5, 1.8, 0.4), 55, 1800, 2), 3.21, 0.16)
    return b.x


def deck_lights_fail():
    return shape(take("deck_lights_fail_1", 0.0, 4.9), [(0, 0), (2.6, 0), (4.3, -16), (4.9, -40)])


def lantern_wake():
    """The take rings a little under A; it is tuned up to 440 so it sits over the score's D."""
    x = take("lantern_wake_2", 0.0, 9.6, 440 / 426); b = Bus(10.0)
    b.add(unit(x), 0, 0.75)
    n = 9 * SR
    for k, (note, g) in enumerate((("D1", 0.30), ("D2", 0.22))):
        b.add(drone(note, 9, seed=50 + k, dyn=0.35, amp=curve([(0, 0), (2.6, 1), (5.5, 0.7), (9, 0)], n)), 0.2, g)
    return b.x


def array_fire():
    """One event. Then two and a half seconds with nothing in them at all, not even a tail."""
    x = unit(take("array_fire_2", 0.2, 5.0)); x = np.tanh(x * 2.2) * 0.7       # harmonics, so small speakers get some of it
    b = Bus(4.4)
    b.add(x, 0, 0.8)
    b.add(taikos(61, 9, 2.2, 1.0, 3.2, loose=0.004), 0.0, 0.5)
    b.add(subdrop(95, 24, 3.4, seed=62, harmonics=0.6), 0.0, 0.5)
    b.add(filt(metal(63, 60, 900, 46, 4.0, 1.4, 0.2, attack=0.01), 55, 900, 2), 0.02, 0.45)
    return shape(b.x, [(0, 0), (2.4, 0), (4.0, -26), (4.4, -60)])


def mesh_join():
    x = shape(take("mesh_join_1", 0.0, 3.9), [(0, -13), (0.22, -13), (0.4, 8), (3.9, 8)])
    b = Bus(4.0); b.add(unit(x), 0, 0.8)
    b.add(partials([293.7, 440, 587.3], [1, 0.6, 0.25], [1.1, 0.9, 0.6], 2.4, rng("mesh"), 0.18, 0.4), 1.45, 0.45)
    return b.verb(HALL, 0.12)


def lamp_click():
    return take("window_lamp_1", 0.2, 0.75)


def render(name):
    loop = name in LOOPED
    x = filt(globals()[name](), 25, None, 2, circular=loop).astype(np.float32)
    x = mono_low(x, 120, circular=loop)
    n = x.shape[1]
    if not loop:
        m = int(min(0.35, n / SR * 0.2) * SR)
        x[:, -m:] *= smooth(np.arange(m)[::-1] / (m - 1)).astype(np.float32)
        x[:, :24] *= np.linspace(0, 1, 24, dtype=np.float32)
    if name in MONO: x = np.repeat(x.mean(0, keepdims=True), 2, 0)
    if name in DENSE: x = np.tanh(unit(x) * 1.7)
    x = x * db(LEVEL[name]) / upsampled_peak(x.astype(np.float32)).max()
    if name in QUIET:
        for _ in range(3): x, _g = limiter(x * db(QUIET[name] - loudness(x)), LEVEL[name])
    if name == "array_fire": x = np.pad(x, ((0, 0), (0, int(2.5 * SR))))
    write(f"Sfx/{name}.wav", x, stereo=name not in MONO)
    if name == "array_fire":                                          # real zeros, not dither
        with open(os.path.join(OUT, "Sfx/array_fire.wav"), "r+b") as f: f.seek(44 + n * 4); f.write(bytes(int(2.5 * SR) * 4))


if __name__ == "__main__":
    for name in sys.argv[1:] or LEVEL: render(name)
