"""
Measures the rendered audio: python3 Audio/measure.py [file ...]
Prints peaks, DC, loudness (ffmpeg ebur128), spectral balance and loop seams. Pass --png DIR for spectrograms.
"""
from synth import *
import glob, re, subprocess, sys

LOOPS = ("shallows_bed", "shallows_tension", "shallows_sweep", "drift_bed", "rim_bed", "harbour_bed", "kiln_torches", "derelict_hum", "radio_static")
BANDS = ((20, 60), (60, 150), (150, 600), (600, 2000), (2000, 8000), (8000, 22000))


def read(path):
    with wave.open(path) as f:
        x = np.frombuffer(f.readframes(f.getnframes()), "<i2").reshape(-1, f.getnchannels()).T
    return x.astype(np.float32) / 32768


def ebur(path):
    s = subprocess.run(["ffmpeg", "-nostats", "-hide_banner", "-i", path, "-af", "ebur128=peak=true", "-f", "null", "-"], capture_output=True, text=True).stderr
    s = s[s.rfind("Summary"):]
    g = lambda k: re.search(k + r":\s+(-?[\d.]+|-inf|nan)", s).group(1)
    return g("I"), g("LRA"), g("Peak")


def report(path, png=None):
    x = read(path)
    name = os.path.basename(path)[:-4]
    i, lra, tp = ebur(path)
    X = (np.abs(np.fft.rfft(x)) ** 2).sum(0)
    f = np.fft.rfftfreq(x.shape[1], 1 / SR)
    tot = X.sum()
    bands = " ".join(f"{10 * np.log10(X[(f >= a) & (f < b)].sum() / tot + 1e-12):6.1f}" for a, b in BANDS)
    line = f"{name:18s} {x.shape[1] / SR:8.3f}s I={i:>6} LRA={lra:>5} TP={tp:>6} DC={np.abs(x.mean(1)).max():.5f} clip={(np.abs(x) > 0.999).sum()} | {bands}"
    if len(x) == 2:
        line += f" | corr {np.corrcoef(x)[0, 1]:.2f}"
    if name in LOOPS:
        d = np.abs(np.diff(x, axis=1))
        seam = np.abs(x[:, 0] - x[:, -1]).max()
        second = np.abs((x[:, 1] - x[:, 0]) - (x[:, 0] - x[:, -1])).max()
        e = lambda y: 20 * np.log10(np.sqrt((y ** 2).mean()) + 1e-9)
        line += f" | seam step {seam:.5f} (99.9% of steps {np.quantile(d, 0.999):.5f}), bend {second:.5f}, level {e(x[:, -4800:]):.1f}->{e(x[:, :4800]):.1f} dB"
    print(line, flush=True)
    if png:
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", path, "-lavfi", "aformat=channel_layouts=mono,showspectrumpic=s=1600x620:legend=1:scale=log:fscale=log:drange=100:gain=2:start=20:stop=20000", os.path.join(png, name + ".png")])


def layer_gain(i, t):
    """Same curves as AudioDirector.LayerGain."""
    s = lambda a, b: smooth((t - a) / (b - a))
    return (0.95 - 0.27 * t) * (1 - 0.2 * t, s(0.08, 0.5), s(0.55, 0.95))[i]


def sums():
    layers = [read(os.path.join(OUT, f"Music/shallows_{k}.wav")) for k in ("bed", "tension", "sweep")]
    assert len({x.shape for x in layers}) == 1, "layers differ in length"
    for t in (0, 0.15, 0.35, 0.5, 0.65, 1):
        x = sum(l * float(layer_gain(i, t)) for i, l in enumerate(layers))
        line = f"tension {t:4.2f}: {loudness(x):6.1f} LUFS, peak {20 * np.log10(upsampled_peak(x).max()):5.1f} dBTP"
        if t == 1:                                      # as heard in a sweep: Pressure dulls and halves the first two
            y = sum(filt(l, hi=420, order=2, circular=True) * 0.5 * float(layer_gain(i, t)) for i, l in enumerate(layers[:2])) + layers[2]
            loud = read(os.path.join(OUT, "Sfx/sweep_begin.wav"))
            z = y.copy()
            z[:, :loud.shape[1]] += loud
            stack = {"loss": ("lights_off", 0.5), "victory": ("crossing", 0.75)}
            for cue, (hit, vol) in stack.items():
                c, h = read(os.path.join(OUT, f"Music/{cue}.wav")), read(os.path.join(OUT, f"Sfx/{hit}.wav"))
                c[:, :h.shape[1]] += h * vol
                print(f"{cue} with {hit}: {20 * np.log10(upsampled_peak(c).max()):.1f} dBTP")
            line += f"; under pressure {loudness(y):.1f} LUFS, with sweep_begin on top {20 * np.log10(upsampled_peak(z).max()):.1f} dBTP"
        print(line, flush=True)


if __name__ == "__main__":
    args = sys.argv[1:]
    png = args[args.index("--png") + 1] if "--png" in args else None
    files = [a for a in args if a.endswith(".wav")] or sorted(glob.glob(OUT + "/*/*.wav"))
    print("bands dB: " + " ".join(f"{a}-{b}" for a, b in BANDS))
    for p in files:
        report(p, png)
    if len(files) > 25:
        sums()
