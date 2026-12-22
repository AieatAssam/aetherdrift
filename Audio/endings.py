"""The sound of the four ending films (Story/ENDING-FILMS.md).

python3 Audio/endings.py score [ghost apex broker judas]    writes Music/ending_*.wav, one shot each, exactly the length of the film
python3 Audio/endings.py sfx                                writes the effects that exist only for the films
python3 Audio/endings.py timing                             checks every variant and writes Story/ending-timing.csv
python3 Audio/endings.py mix FOLDER [film ...]              one preview mix of each film, with the game's own ducking, and its checks

TIMELINE below is the one place where a start time is written down. The old 46 s scores are kept in score-takes/endings-v1/.
"""
import csv, json, re, subprocess, sys, wave
from score_chapters import *

LENGTHS = dict(ghost=80.0, apex=76.0, broker=80.0, judas=70.0)
# Digital zeros in the score, from second to second.
SILENT = dict(ghost=[(40.5, 80.0)], apex=[(46.4, 49.8)], broker=[], judas=[(52.0, 70.0)])
# Nothing at all may sound here except a voice.
DEAD = dict(ghost=[(40.5, 80.0)], apex=[(46.4, 49.8)], broker=[], judas=[(52.0, 70.0)])


# ---------------------------------------------------------------- score

def part(name, start, dur, fade_in=0.3, fade_out=0.6, gain=0.0):
    x = take(name, start, dur)
    a, b = int(fade_in * SR), int(fade_out * SR)
    x[:, :a] *= np.sin(np.linspace(0, np.pi / 2, a, dtype=np.float32)); x[:, -b:] *= np.cos(np.linspace(0, np.pi / 2, b, dtype=np.float32))
    return x * db(gain)


def stop(x, at, tau):
    """Everything ends at `at`; the hall lets go of it over `tau`."""
    c = int(at * SR)
    x[:, c:] *= np.exp(-np.arange(x.shape[1] - c) / SR / tau).astype(np.float32)
    return x


def save(film, x, trim, ceiling=-1.5):
    """No loudness target: the levels are written into the cue, because it has to sit under voices at known seconds."""
    x = mono_low(filt(x * db(trim), 24, None, 3))
    x, cut = limiter(x, ceiling)
    f = int(0.4 * SR); x[:, -f:] *= np.linspace(1, 0, f, dtype=np.float32)
    for a, b in SILENT[film]:
        i = int(a * SR); x[:, i - 240:i] *= np.linspace(1, 0, 240, dtype=np.float32)
    path = f"Music/ending_{film}.wav"
    write(path, x)
    with open(os.path.join(OUT, path), "r+b") as f:                    # real zeros, not dither
        for a, b in SILENT[film]:
            f.seek(44 + int(a * SR) * 4); f.write(bytes((int(b * SR) - int(a * SR)) * 4))
    print(f"   limiter took {-cut:.1f} dB at most")


def ghost():
    """One note, and a sky's worth of orchestra gathering under it. It is cut away, the note is left, and at 40.0 the note stops."""
    n = LENGTHS["ghost"]
    low, orch, swell_, note = (Bus(n) for _ in range(4))
    low.add(drone("D1", 26, 1.6, 9, seed=1, dyn=0.42), 0.15, 0.075)     # the opening's own low D
    low.add(drone("D2", 26, 2.6, 9, seed=2, dyn=0.30), 0.4, 0.034)
    orch.add(shape(take("ghost1", 15.0, 27.0), [(0, -60), (1.0, 8), (3.5, 10), (4.5, 2), (12, 1), (15, 3), (18, 0), (22, -8), (26, -20), (27, -60)]), 3.9)
    swell_.add(part("ghost_swell1", 0.0, 15.2, 0.5, 0.7, 2.5), 17.6)  # over the outward push: towers at 32
    swell_.add(shape(part("ghost_swell1", 7.2, 7.5, 0.8, 0.02, 0), [(0, 5), (3.5, 0), (6.4, 0), (6.9, 6), (7.5, 8)]), 31.0)
    for k, (a, at, g0) in enumerate(((22.5, 9.8, 0.55), (32.0, 6.5, 1.0))):   # the same thing twice, and the second time it does not stop
        m = int(at * SR)
        rise = curve([(0, 0), (at * 0.55, 0.15), (at * 0.87, 0.36), (at, 1)], m)
        for i, v in enumerate(("D3", "A3", "D4", "F4")): swell_.add(choir(v, at, amp=rise, dyn=0.7, seed=1000 + 10 * k + i, voices=16, vowels=("oo", "ah")), a, 0.080 * g0)
        for i, v in enumerate(("D4", "F4", "A4", "D5", "F5")): swell_.add(tremolo(v, at, amp=rise, dyn=0.7, seed=1020 + 10 * k + i), a, 0.034 * g0, (i - 2) * 0.2)
        for i, v in enumerate(("D2", "A2", "D3", "F3")): swell_.add(brass(v, at, amp=rise * rise, dyn=0.75, seed=1040 + 10 * k + i), a, 0.085 * g0)
        swell_.add(drone("D1", at, amp=rise, dyn=0.6, seed=1060 + k), a, 0.22 * g0)
    big = low.verb(NAVE, 0.15) + orch.x + swell_.verb(NAVE, 0.30, 0.9)
    big = big * 10 ** (curve([(0, 0), (25, 0), (30.5, -3.5), (32.6, -3.5), (34.5, 0), (n, 0)], big.shape[1]) / 20)    # the first tower stays under the last one, which the game plays 3 to 4 dB down behind Halloran
    big = stop(big, 38.5, 0.16)
    m = int(21 * SR)
    amp = curve([(0, 0), (6, 0.62), (14, 0.6), (18.8, 0.7), (20.8, 0.6), (20.803, 0), (21, 0)], m)
    note.add(strings("D4", 21, amp=amp, dyn=0.3, seed=900, voices=2, vib=(4.8, 5), width=0.2, detune=2, air=0.02), 19.2, 0.062)
    held = stop(note.verb(NAVE, 0.10, 1.0), 40.0, 0.07)
    save("ghost", big + held, 0.5)


def apex():
    """The opening's call, broken off. Then forty seconds of climbing with no way down, the shot, and a silence."""
    n = LENGTHS["apex"]
    call, low, orch, dr, hi = (Bus(n) for _ in range(5))
    low.add(drone("D1", 9, 0.6, 3, seed=1, dyn=0.42), 0.0, 0.20); low.add(drone("D2", 9, 0.8, 3, seed=2, dyn=0.30), 0.0, 0.085)
    for k, v in enumerate(MOTIF):
        d = 5.0 - (0.35 + 1.1 * k)
        call.add(bell(v, 5, 60 + k, 0.5), 0.35 + 1.1 * k, 0.12)
        call.add(choir(v, d, 0.35, 0.05, dyn=0.45, seed=50 + k), 0.35 + 1.1 * k, 0.070)
        call.add(strings(hz(v) * 2, d, 0.35, 0.05, dyn=0.45, seed=80 + k, voices=12), 0.35 + 1.1 * k, 0.024)
    for i, v in enumerate(("D3", "A3", "F4")): call.add(strings(v, 4.9, 1.2, 0.05, dyn=0.4, seed=20 + i), 0.1, 0.040)
    opening = stop(low.x + call.verb(NAVE, 0.35), 5.0, 0.5) * db(-5)            # the picture is cut away from it
    # Take seconds are laid so that each take's own accents fall on the film's drums: 5, 8, 11 ... then every 1.5 s from 38.
    orch.add(shape(part("apex2", 3.0, 24.3, 0.3, 2.0), [(0, 9), (5, 9), (6.5, 3), (15, 2), (19, 1), (20.5, -3), (24.3, -3)]), 5.0)
    orch.add(shape(part("apex_climb2", 11.3, 13.4, 1.8, 1.0), [(0, 0), (3, 0), (4.4, -2.5), (10.2, -2.5), (12, 0), (13.4, 0)]), 25.2)
    orch.add(shape(part("apex_climb1", 21.6, 7.95, 1.0, 0.02), [(0, -7), (1, -5), (4, -2), (6, 1.5), (7.95, 4)]), 37.1)
    rise = curve([(0, 0), (4, 0.18), (7, 0.45), (9.5, 1.1)], int(9.5 * SR))
    for i, v in enumerate(("D3", "A3", "Bb3", "D4", "F4", "A4")): orch.add(choir(v, 9.5, amp=rise, dyn=0.85, seed=1100 + i, voices=18, vowels=("oh", "ah")), 35.5, 0.075)
    for i, v in enumerate(("D2", "A2", "D3", "F3", "Bb3", "D4")): orch.add(brass(v, 9.5, amp=rise, dyn=0.85, seed=1120 + i), 35.5, 0.090)
    for i, v in enumerate(("D5", "F5", "A5", "D6")): orch.add(tremolo(v, 9.5, amp=rise, dyn=0.8, seed=1140 + i), 35.5, 0.030)
    beats = [(5 + 3 * k, 0.10 + 0.022 * k) for k in range(8)] + [(29, 0.13), (32, 0.12), (35, 0.16)] + [(38 + 1.5 * k, 0.17 + 0.04 * k) for k in range(5)] + [(43.25, 0.27), (44.375, 0.32), (44.75, 0.34)]
    for k, (at, g) in enumerate(beats): dr.add(taikos(930 + k, 6, 1.8, min(1, 0.45 + g), 3.2), at, g)
    x = orch.verb(NAVE, 0.10) + dr.verb(NAVE, 0.22, 0.9)
    x = opening + stop(x, 44.99, 0.05)                                  # the Array takes the room
    x[:, int(46.4 * SR):] = 0
    g = filt(take("rim2", 73.0, 8.4), 420, 9000, 3)                    # bowed glass from the Rim
    hi.add(shape(level(g, -30.0), [(0, -40), (0.5, 0), (4, 0), (8.4, -34)]), 49.8)
    for i, (v, d, r) in enumerate((("D5", 15, 7), ("F6", 9, 5), ("D6", 12, 6), ("A5", 25.6, 9))): hi.add(strings(v, d, 0.5, r, dyn=0.2, seed=960 + i, voices=5, vib=(5, 6)), 49.8, 0.0100)
    h = shape(hi.verb(NAVE, 0.5, 0.8), [(0, 0), (54, 0), (59, 6), (68, 7), (76, 5)]); h[:, :int(49.8 * SR)] = 0
    save("apex", x + h, -1.0)


def broker():
    """One player, then another, then another; they leave the way they came, until there is one A. Then the lamp, and all of it at once."""
    n = LENGTHS["broker"]
    solo, hold_, low, maj, sun = (Bus(n) for _ in range(5))
    solo.add(part("broker1", 0.0, 6.1, 0.02, 0.9, -4), 0)
    solo.add(part("broker2", 5.6, 6.5, 0.9, 0.9, -7), 5.0)             # the same cello, waiting on D and A
    solo.add(part("broker1", 5.9, 4.4, 0.08, 0.7, -5), 9.93)           # 10: the Guild's lamp
    solo.add(part("broker1", 13.9, 7.2, 0.25, 1.6, -4), 13.9)          # 14: the second player
    solo.add(strings("F4", 4.2, 0.25, 1.4, dyn=0.5, seed=1200, voices=2, vib=(5.2, 14), width=0.2, detune=3), 14.0, 0.045, 0.3)
    for i, (v, g) in enumerate((("D4", 0.045), ("A4", 0.050), ("F3", 0.040))): solo.add(strings(v, 6.5, 0.2, 2.5, dyn=0.5, seed=1204 + i, voices=2, vib=(5.2, 14), width=0.2, detune=3), 18.0, g, (-0.3, 0.3, 0)[i])
    # 22 to 43.5: the parts leave, highest first, one with each fleet's lamps
    for i, (v, end, g) in enumerate((("F4", 28, 0.042), ("D4", 35, 0.042), ("A2", 38.5, 0.050), ("D3", 42.0, 0.050))):
        hold_.add(strings(v, end - 20.5, 2.0, 2.2, dyn=0.36, seed=1210 + i, voices=4, vib=(5, 9), width=0.4), 20.5, g)
    m = int(29 * SR)                                                   # and one A, to the last second before the lamp
    hold_.add(strings("A3", 29, amp=curve([(0, 0), (2, 0.9), (16, 0.8), (23, 0.62), (26.2, 0.40), (27.6, 0.34), (28.5, 0)], m), dyn=0.33, seed=1220, voices=2, vib=(4.9, 7), width=0.15, detune=2), 19.0, 0.085)
    low.add(drone("D1", 23, 6, 7, seed=1230, dyn=0.36), 19.0, 0.055)
    first = Bus(n)
    first.add(part("broker_major2", 1.45, 20.2, 0.12, 2.6), 47.0)
    maj.add(shape(first.x, [(47.0, -8), (55.9, -8), (57.0, -4), (58.1, -4), (59.2, -9), (66, -9), (67.2, -14)]), 0)
    for i, (v, at) in enumerate((("D3", 47.0), ("A3", 47.0), ("F#4", 47.0), ("D4", 47.0), ("D2", 48.6), ("A4", 51.5), ("D5", 54.8))):  # major on the first lamp, a voice more with each answer
        maj.add(strings(v, 67.0 - at, 0.12 if at == 47.0 else 0.8, 4, dyn=0.36, seed=1240 + i, voices=8), at, 0.036)
        if at == 47.0: maj.add(choir(v, 10, 0.25, 5, dyn=0.32, seed=1250 + i, vowels=("mm", "oo")), at, 0.030)
    # 68.5: the Sun clears the Moon, and the string of ships is lit from end to end
    sun.add(shape(part("broker_dawn2", 19.9, 12.1, 0.9, 1.0), [(0, 2), (1.1, 9), (3.8, 10), (5, 5), (8, 7), (12, 12)]), 67.35)
    m = int(16.4 * SR)
    big = curve([(0, 0), (3.0, 0.22), (4.3, 1), (6.6, 0.9), (8.3, 0.24), (12.6, 0.20), (14.4, 0.24), (16.4, 0)], m)
    for i, v in enumerate(("D2", "A2", "D3", "F#3", "A3", "D4", "F#4", "A4")): sun.add(strings(v, 16.4, amp=big, dyn=0.65, seed=1260 + i), 63.6, 0.044)
    for i, v in enumerate(("D3", "A3", "D4", "F#4", "A4", "D5", "F#5")): sun.add(choir(v, 16.4, amp=big, dyn=0.7, seed=1280 + i, voices=18, vowels=("oo", "ah")), 63.6, 0.052)
    for i, v in enumerate(("D2", "A2", "D3", "A3", "D4", "F#4")): sun.add(brass(v, 16.4, amp=big ** 2, dyn=0.6, seed=1300 + i, bite=0.6), 63.6, 0.060)
    sun.add(drone("D1", 16.4, amp=big, dyn=0.5, seed=1310), 63.6, 0.20)
    for k, v in enumerate(("D5", "A5", "D6", "F#6")): sun.add(bell(v, 6, 1320 + k, 0.5), 68.5 + 0.5 * k, 0.06)
    before = stop(solo.verb(NAVE, 0.18) + hold_.verb(NAVE, 0.35, 0.9) + low.x, 47.0, 0.5)
    save("broker", before + maj.verb(NAVE, 0.35, 0.85) + sun.verb(NAVE, 0.35, 0.8), -0.5)


def judas():
    """She calls twice. The strings start in the same room as us and take the whole film to leave it, or we do."""
    n = LENGTHS["judas"]
    s, w = Bus(n), Bus(n)
    t0 = lambda x, at: at + np.arange(x.shape[1]) / SR
    warm = Bus(n)
    for i, (v, g) in enumerate((("D2", 0.075), ("A2", 0.060), ("F3", 0.050), ("A3", 0.045), ("D4", 0.040))): warm.add(strings(v, 25, 0.6 + 0.5 * i, 12, dyn=0.42, seed=1400 + i, voices=9), 0, g)
    pieces = [(part("judas2", 8.6, 28.4, 0.6, 3.0), 0.0), (part("judas2", 9.2, 23.4, 3.0, 0.02), 25.4 + 3.2), (warm.x, 0.0)]
    for x, at in pieces:
        t = t0(x, at)
        away = smooth(t / 45).astype(np.float32)
        far = filt(filt(x, 200, 1300, 1), 200, 1500, 1)
        s.add(x * (1 - away) ** 1.5 + far * away * 0.5, at); w.add((x * 0.35 + far * 0.65) * away, at)
    st = s.x + convolve(w.x, NAVE) * 0.45
    #            near    voice           leaves          the call        thin under words   her second     nearly gone
    st = shape(st, [(0, -3), (2, -5), (5, -3), (8, 0), (12, -3), (18, -3), (20.0, 0), (22, -5), (25.8, -10), (29.5, -9), (31.5, -15), (35, -14), (36.5, -9), (38, -7), (44, -12), (52, -16)])
    v = Bus(n)
    call = level(shape(take("soprano1", 16.9, 5.9), [(0, -40), (0.15, 0), (3.8, 0), (4.9, -18), (5.9, -60)]), -17.5)   # D, G, A, D
    v.add(call, 21.0)
    v2 = Bus(n); v2.add(filt(call, 250, 2600, 1) * db(-4), 37.0)
    voice = v.x * 0.9 + convolve(v.x, NAVE) * 0.22 + v2.x * 0.45 + convolve(v2.x, NAVE) * 0.45
    voice = shape(voice, [(0, 0), (25.4, 0), (26.4, -16), (36.8, -16), (37.0, 0), (70, 0)])   # her hall is out of the way before they speak
    save("judas", stop(st + voice, 51.99, 0.004), 0.0)


# ---------------------------------------------------------------- effects

def raw_effect(name, x, peak, tail=0.0):
    x = mono_low(filt(x, 25, None, 2), 120)
    if tail: m = int(tail * SR); x[:, -m:] *= smooth(np.arange(m)[::-1] / (m - 1)).astype(np.float32)
    x[:, :24] *= np.linspace(0, 1, 24, dtype=np.float32)
    x[:, -2:] = 0
    write(f"Sfx/{name}.wav", x * db(peak) / upsampled_peak(x.astype(np.float32)).max())


def read_wav(path):
    with wave.open(path) as f: c, x = f.getnchannels(), np.frombuffer(f.readframes(f.getnframes()), "<i2").astype(np.float32) / 32768
    x = x.reshape(-1, c).T
    return np.repeat(x, 2, 0) if c == 1 else x.copy()


def effects():
    n = 14 * SR
    ember = crackle(n, rng("ember"), curve([(0, 16), (6, 10), (14, 3)], n)) * 0.12
    bed = moving_lp(noise(n, rng("hiss"), -1.0), curve([(0, 900), (7, 1500), (14, 700)], n)) * curve([(0, 0), (1.5, 0.016), (10, 0.012), (14, 0)], n)
    raw_effect("ember_hiss", ember + bed, -10, 2.0)
    x = read_wav(os.path.join(OUT, "Sfx/array_fire.wav"))[:, :int(1.4 * SR)]     # the shot, cut dead with the film
    x[:, -480:] *= np.linspace(1, 0, 480, dtype=np.float32); raw_effect("array_fire_cut", x, -2)
    x = read_wav(os.path.join(OUT, "Sfx/lights_off.wav"))[:, :int(1.4 * SR)]     # the last fleet's, gone before the held A
    raw_effect("lights_off_short", x, -4, 0.5)
    calls = {t["id"]: t for t in json.load(open(os.path.join(HERE, "voice-takes/manifest.json"))) if "judas_call" in t["id"] and t["take"] == 1}
    import voice
    for k in "tdo":                                                   # the end of the same call, twice more, each from further away
        t = calls[f"ch4_judas_call_{k}"]; words = t["words"]
        anys = [i for i, w in enumerate(words) if w["text"].lower().startswith("any")]
        last, first = anys[-1], anys[0]
        cutword = words[-1]["start"] + min(0.30, (words[-1]["end"] - words[-1]["start"]) * 0.5)
        for name, a, b, lp, wet, lufs in ((f"judas_call_far_{k}", words[last]["start"] - 0.05, words[-1]["end"] + 0.1, 1900, 0.5, -25.0), (f"judas_call_last_{k}", words[first]["start"] - 0.05, cutword, 1300, 0.9, -28.0)):
            raw = subprocess.run(["ffmpeg", "-v", "error", "-nostdin", "-i", os.path.join(HERE, "voice-takes", f"{t['id']}_t1.mp3"), "-af", voice.CHAINS["far"], "-ac", "2", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True, check=True).stdout
            y = np.frombuffer(raw, np.float32).reshape(-1, 2).T[:, int(max(0, a) * SR):int(b * SR)].copy()
            y = filt(y, 480, lp, 3)
            cut_ = "last" in name
            if not cut_: y = np.pad(y, ((0, 0), (0, int(1.2 * SR))))
            y = y * (1 - wet * 0.5) + convolve(y, NAVE) * wet
            y[:, :240] *= np.linspace(0, 1, 240, dtype=np.float32)
            f = int((0.004 if cut_ else 0.8) * SR); y[:, -f:] *= np.linspace(1, 0, f, dtype=np.float32)
            y = level(y, lufs); y, _ = limiter(y, -6)
            y[:, -2:] = 0
            write(f"Sfx/{name}.wav", y)


# ---------------------------------------------------------------- timeline

LAST = ("end_found", "end_twice", "end_open")
READ = ("end_read", "end_kept", "end_burned")
V, S = "voice", "sfx"
# film: (kind, start, ids that may fill this place, note, volume, pitch). A start given as ("end", t) finishes at t.
TIMELINE = dict(
    ghost=[
        (S, 0.0, ("ember_hiss",), "embers under the first shot", 1.0, 1),
        (V, 3.0, ("film_ghost_1",), "", 1, 1),
        *[(S, 10.8 + 0.7 * k, ("lamp_click",), f"deck band {k + 1} of 5 wakes; all five go out together after the fifth", 1.0, 1 - 0.02 * k) for k in range(5)],
        (V, 14.5, ("film_ghost_2",), "", 1, 1),
        (S, 19.9, ("hull_groan_1",), "gone under the swell", 0.35, 0.95),
        (V, 32.8, ("film_ghost_3",), "0.4 s earlier than the script so the last surge (37.7 to 38.5) is free of him and of the duck", 1, 1),
        (V, 47.0, ("film_ghost_4",), "0.4 s later than the script: Neither falls at 50 with the first stars", 1, 1),
        (V, 54.5, ("ch4_ghost_win",), "", 1, 1),
        (V, 62.4, READ, "exactly one is true", 1, 1),
        (V, 67.2, LAST, "only if the Marguerite card is built", 1, 1)],
    apex=[
        (V, 1.3, ("film_apex_1",), "0.5 s later than the script; its pause was lengthened by 1.05 s so the cut at 5.0 falls inside it", 1, 1),
        (S, 8.0, ("lantern_wake",), "", 0.8, 1),
        *[(S, 17.0 + 3 * k, ("deck_lights_fail",), "", 0.7, p) for k, p in enumerate((1.0, 0.94, 0.89, 0.84))],
        (V, 30.0, ("film_apex_2",), "", 1, 1),
        (S, 45.0, ("array_fire_cut",), "use this one in the film: array_fire itself rings on to 49.4 and would fill the silence.", 0.8, 1),
        (V, 51.0, ("ch4_apex_win",), "", 1, 1),
        (V, 59.5, READ, "exactly one is true", 1, 1),
        (V, 64.4, LAST + ("end_chapel",), "only if the Marguerite card is built; end_chapel replaces end_found when the chapel deck is dark", 1, 1)],
    broker=[
        (V, 2.5, ("film_broker_1",), "", 1, 1),
        *[(S, 10.0 + 4 * k, ("mesh_join",), f"fleet {'ABC'[k]}'s lamp; a player joins the score on the same second", 0.9, 1) for k in range(3)],
        (V, 12.5, ("film_broker_2",), "", 1, 1),
        (V, 26.5, ("film_broker_dark_t", "film_broker_dark_d"), "place A", 1, 1),
        (S, 28.4, ("lights_off",), "after A's line", 0.35, 1),
        (V, 33.5, ("film_broker_dark_d", "film_broker_dark_o"), "place B", 1, 1),
        (S, 35.4, ("lights_off",), "after B's line", 0.35, 0.96),
        (V, 40.2, ("film_broker_dark_o", "film_broker_dark_i"), "place C; 0.3 s earlier than the script so its lights are out before 43.5", 1, 1),
        (S, 42.1, ("lights_off_short",), "after C's line, and gone by 43.5", 0.3, 0.92),
        (V, 48.5, ("film_broker_here_t", "film_broker_here_d"), "place A", 1, 1),
        (V, 51.5, ("film_broker_here_d", "film_broker_here_o"), "place B", 1, 1),
        (V, 54.8, ("film_broker_here_o", "film_broker_here_i"), "place C", 1, 1),
        (S, 58.5, ("lamp_click",), "the light in the spire", 1.0, 1),
        (V, 59.2, ("ch4_broker_win",), "", 1, 1),
        (V, 71.4, LAST, "2.1 s later than the script, after the sunrise swell; only if the Marguerite card is built", 1, 1)],
    judas=[
        (S, 0.0, ("choir_ropes", "kiln_torches"), "their quiet: ropes for the Choir, torches (fade out by 11) for the Scavengers, nothing for the Guild", 0.6, 1),
        (V, 2.5, ("film_judas_1",), "", 1, 1),
        (S, 9.0, ("drift",), "", 0.5, 1),
        (V, 13.0, ("film_judas_2",), "", 1, 1),
        (S, 20.5, ("lantern_wake",), "far away", 0.18, 1),
        (V, 26.5, ("ch4_judas_call_t", "ch4_judas_call_d", "ch4_judas_call_o"), "the fleet that was sold", 1, 1),
        (S, 44.5, ("judas_call_far_t", "judas_call_far_d", "judas_call_far_o"), "same fleet; the end of the same recording, further off", 1, 1),
        (S, ("end", 52.0), ("judas_call_last_t", "judas_call_last_d", "judas_call_last_o"), "same fleet; ends in the middle of the word, exactly on the cut at 52.0", 1, 1),
        (V, 55.5, ("film_judas_ines",), "only on answered", 1, 1),
        (V, 60.0, ("ch4_judas_win",), "the last sound of the game", 1, 1)])
MARKS = dict(
    ghost=[(21.0, "swell begins"), (32.2, "first tower"), (38.5, "everything cut but one note"), (40.0, "stop; nothing after")],
    apex=[(5.0, "hard cut, first drum; drums every 3 s"), (38.0, "drums double"), (45.0, "score ducks to nothing under the Array"), (46.4, "zeros"), (49.8, "high chord"), (75.5, "last note gone")],
    broker=[(10.0, "second player"), (14.0, "third"), (18.0, "all, on one A"), (22.0, "parts start to leave"), (43.5, "one A alone"), (47.0, "D major on the first lamp"), (68.5, "sunrise: the full orchestra and choir, free of voices to 71.4"), (80.0, "faded")],
    judas=[(21.0, "her call"), (37.0, "her call, further off"), (52.0, "cut; nothing after")])


def path_of(kind, i):
    return os.path.join(OUT, "Voice" if kind == V else "Sfx", i + ".wav")


def seconds(kind, i, pitch=1):
    with wave.open(path_of(kind, i)) as f: return f.getnframes() / f.getframerate() / pitch


def begin(row, i):
    return row[1] if not isinstance(row[1], tuple) else round(row[1][1] - seconds(row[0], i, row[5]), 3)


def volume(row, i):
    return 0.4 if i == "kiln_torches" else row[4]


def check():
    """Every variant, not only the ones in the previews."""
    bad = []
    for film, rows in TIMELINE.items():
        lines = [r for r in rows if r[0] == V]
        for a, b in zip(lines, lines[1:]):
            gap = begin(b, b[2][0]) - max(begin(a, i) + seconds(V, i) for i in a[2])
            if gap < 0.5: bad.append(f"{film}: {a[2]} to {b[2]} leaves {gap:.2f} s")
        for r in rows:
            for i in r[2]:
                a, b = begin(r, i), begin(r, i) + seconds(r[0], i, r[5])
                if r[0] == V and b > LENGTHS[film] - 1: bad.append(f"{film}: {i} ends at {b:.2f}")
                if r[0] == S:
                    for p, q in DEAD[film]:
                        if a < q - 1e-3 and b > p + 1e-3: bad.append(f"{film}: {i} sounds in the silence {p} to {q}")
    return bad


def timing():
    with open(os.path.join(HERE, "../Story/ending-timing.csv"), "w", newline="") as f:
        w = csv.writer(f, lineterminator="\n"); w.writerow(["film", "kind", "id", "start", "length", "note"])
        for film, rows in TIMELINE.items():
            w.writerow([film, "music", f"ending_{film}", "0.00", f"{LENGTHS[film]:.2f}", "; ".join(f"{t:g} {m}" for t, m in MARKS[film])])
            out = []
            for r in rows:
                for i in r[2]:
                    note = "; ".join(x for x in (f"volume {volume(r, i):g}, pitch {r[5]:g}" if r[0] == S else "", f"one of {len(r[2])}" if len(r[2]) > 1 else "", r[3]) if x)
                    out.append((begin(r, i), r[0], i, seconds(r[0], i, r[5]), note))
            for a, k, i, d, note in sorted(out, key=lambda z: z[0]): w.writerow([film, k, i, f"{a:.2f}", f"{d:.2f}", note])
    print("problems:", check() or "none")


# ---------------------------------------------------------------- preview

PREVIEW = dict(ghost=("end_kept", "end_found"), apex=("end_read", "end_found"), broker=("film_broker_dark_t", "film_broker_dark_d", "film_broker_dark_i", "film_broker_here_t", "film_broker_here_d", "film_broker_here_i", "end_found"), judas=("choir_ropes", "ch4_judas_call_o", "judas_call_far_o", "judas_call_last_o"))


def mix(film, folder=None, option=None):
    """The film as the game plays it. With `option`, measures that choice in every place that has several and writes nothing."""
    n = int(LENGTHS[film] * SR)
    voices, sfx, target, spans = Bus(LENGTHS[film]), Bus(LENGTHS[film]), np.ones(n // 480), []
    for r in TIMELINE[film]:
        i = r[2][option % len(r[2])] if option is not None else r[2][0] if len(r[2]) == 1 else next(k for k in PREVIEW[film] if k in r[2])
        x, at = read_wav(path_of(r[0], i)), begin(r, i)
        if r[5] != 1: t = np.arange(0, x.shape[1] - 1, r[5]); x = np.stack([np.interp(t, np.arange(x.shape[1]), c) for c in x]).astype(np.float32)
        (voices if r[0] == V else sfx).add(x, at, volume(r, i))
        if r[0] == V: target[int(at * 100):int((at + x.shape[1] / SR) * 100)] = 0.42; spans.append((i, at, at + x.shape[1] / SR))
    duck, d = np.ones(len(target)), 1.0
    for k, g in enumerate(target): d += (g - d) * (1 - np.exp(-0.01 / (0.12 if g < 1 else 0.7))); duck[k] = d       # AudioDirector.Update
    music = read_wav(os.path.join(OUT, f"Music/ending_{film}.wav"))[:, :n]
    music = music * np.interp(np.arange(n), np.arange(len(duck)) * 480, duck).astype(np.float32)
    x = voices.x + sfx.x + music
    rms = lambda y, a, b: 10 * np.log10((y[:, int(a * SR):int(b * SR)] ** 2).mean() + 1e-12)
    print(f"== {film}{'' if option is None else f' option {option}'}: plain sum {loudness(x):.1f} LUFS, true peak {20 * np.log10(upsampled_peak(x).max()):.1f} dBTP at {upsampled_peak(x).argmax() / 1000:.2f} s")
    for i, a, b in spans:
        v, m, s = level_k(voices.x, a, b), level_k(music, a, b), level_k(sfx.x, a, b)
        print(f"   {i:20} {a:6.2f} to {b:6.2f}  voice {v:6.1f}  music {m:6.1f}  effects {s:6.1f}  margin {v - 10 * np.log10(10 ** (m / 10) + 10 ** (s / 10)):5.1f}")
    for a, b in DEAD[film]:
        q = np.abs((music + sfx.x)[:, int(a * SR):int(b * SR)]).max()
        print(f"   silence {a} to {b}: largest sample of music and effects {q}")
    if film == "ghost": print("   climax against the first tower, quarter seconds, ducked:", " ".join(f"{t:g}:{rms(music, t, t + 0.25):.1f}" for t in (31, 31.25, 31.5, 31.75, 32, 32.25, 37.5, 37.75, 38, 38.25)))
    if folder is None: return
    tmp = os.path.join(folder, film + ".wav"); peak = np.abs(x).max()
    y = np.clip(x, -1, 1)
    with wave.open(tmp, "wb") as f: f.setnchannels(2); f.setsampwidth(2); f.setframerate(SR); f.writeframes(np.round(y * 32767).astype("<i2").T.tobytes())
    subprocess.run(["ffmpeg", "-v", "error", "-nostdin", "-y", "-i", tmp, "-c:a", "aac", "-b:a", "256k", os.path.join(folder, film + ".m4a")], check=True)
    os.remove(tmp)


def level_k(x, a, b):
    y = x[:, int(a * SR):int(b * SR)]
    return loudness(y) if y.shape[1] > SR // 2 and np.abs(y).max() > 1e-5 else -70.0


if __name__ == "__main__":
    what, rest = sys.argv[1], sys.argv[2:]
    if what == "score":
        for f in rest or LENGTHS: globals()[f]()
    elif what == "sfx": effects()
    elif what == "timing": timing()
    elif what == "variants":
        for f in rest or LENGTHS:
            for k in range(max(len(r[2]) for r in TIMELINE[f])): mix(f, option=k)
    elif what == "mix":
        for f in rest[1:] or LENGTHS: mix(f, rest[0])
