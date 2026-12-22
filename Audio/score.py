"""Assembles the orchestral score from the ElevenLabs takes in score-takes/. The synth score is kept in synth/ and sits quietly underneath.

python3 Audio/score.py        writes prologue, shallows_bed, victory
Every cue lands on the marks in Story/prologue-timing.csv: stations lost 29 / 33 / 37.5, crescendo peaks and is cut dead at 71, title at 106.
"""
import os, subprocess, wave, shutil, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); SR = 48000
OUT = os.path.join(HERE, '../Assets/Aetherdrift/Resources/Audio/Music'); SYNTH = os.path.join(HERE, 'synth')

def load(path):
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', path, '-ac', '2', '-ar', str(SR), '-f', 'f32le', '-'], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).reshape(-1, 2).astype(np.float64)
take = lambda n: load(os.path.join(HERE, 'score-takes', n + '.mp3'))
db = lambda x: 10 ** (x / 20)

def synth(name):
    keep = os.path.join(SYNTH, name + '.wav')
    if not os.path.exists(keep): os.makedirs(SYNTH, exist_ok=True); shutil.copy(os.path.join(OUT, name + '.wav'), keep)
    return load(keep)

def env(n, points):  # points: (seconds, dB), straight lines in dB
    t = np.arange(n) / SR; return db(np.interp(t, [p[0] for p in points], [p[1] for p in points]))[:, None]

def place(mix, x, at, points):
    x = x * env(len(x), points); i = int(at * SR); n = min(len(x), len(mix) - i); mix[i:i + n] += x[:n]

def save(name, x, peak=-1.5):
    x = x * min(1, db(peak) / np.abs(x).max()); d = np.random.default_rng(1).random(x.shape) - .5
    with wave.open(os.path.join(OUT, name + '.wav'), 'wb') as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(np.clip(np.round(x * 32767 + d), -32768, 32767).astype('<i2').tobytes())

def prologue():
    old = synth('prologue'); n = len(old); m = np.zeros((n, 2))
    # The synth keeps the drones, the station cut-outs and the pressure; the orchestra carries the music.
    m += old * env(n, [(0, -10), (28, -10), (29, -6), (40, -6), (44, -10), (63, -10), (64, -7), (71, -4), (80, -4), (84, -10), (105, -10), (106, -5), (112, -5)])
    place(m, take('A2'), 0, [(0, -60), (.8, 2), (24, 2), (28, -4), (31.5, -60)])
    place(m, take('B2'), 26.5, [(0, -60), (2, 0), (27, 0), (30, -8), (34, -60)])
    c = take('C1'); place(m, c, 55, [(0, 0), (9, 0), (16, 2), (20, 2)])
    hall = np.zeros_like(m)
    cut, black = int(71 * SR), int(74 * SR)
    m[cut:cut + 480] *= np.linspace(1, 0, 480)[:, None]; m[cut + 480:black] = 0
    m[cut:black] += (old[cut:black] * db(-6))                    # only the synth's near-silence is left
    place(m, take('D1'), 76, [(0, -60), (3, -14), (10, -8), (20, -4), (28, -1), (33, -1), (35.6, -60)])
    save('prologue', m)

def bed():
    old = synth('shallows_bed'); n = len(old); x = take('E1'); f = 5 * SR; a = int(4.5 * SR)
    y = x[a:a + n + f].copy(); t = np.linspace(0, np.pi / 2, f)[:, None]
    y[:f] = y[:f] * np.sin(t) + y[n:n + f] * np.cos(t); y = y[:n]
    save('shallows_bed', y * db(9) + old * db(-9))

def victory():
    old = synth('victory'); n = len(old); m = np.zeros((n, 2)); place(m, take('V2'), 0, [(0, -30), (.3, 0), (18.5, 0), (20, -40)]); save('victory', m + old * db(-14) * env(n, [(0, 0), (n / SR - 2, 0), (n / SR, -40)]))

if __name__ == '__main__': prologue(); bed(); victory()
