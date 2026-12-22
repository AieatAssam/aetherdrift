"""Turns the raw ElevenLabs takes in voice-takes/ into the game's voice files.

To use the other take of a line, change its number in PICK and run: python3 Audio/voice.py [line id ...]
"""
import json, os, re, subprocess, sys
from concurrent.futures import ThreadPoolExecutor

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '../Assets/Aetherdrift/Resources/Audio/Voice')
PICK = {'ch3_name_ship': 2, 'ch2_dace_cover': 2}  # line id -> take number; 1 when not listed
WHISPER = {'pro_06', 'ch1_sweep_warn', 'ch1_sweep_active', 'ch1_lost', 'ch3_list_burned', 'film_ghost_4', 'film_judas_ines'}
RADIO = {'ch1_marg_call', 'ch1_marg_answer', 'ch1_marg_silent', 'film_broker_dark_i', 'film_broker_here_i'}  # the Marguerite, always the same thin radio
GUILD = {'ch1_guild', 'ch1_guild_share', 'ch1_guild_spoof', 'ch1_marg_guild'}
CALLS = {'ch4_judas_call_t', 'ch4_judas_call_d', 'ch4_judas_call_o'}  # calling after us from far away
CUT = {'ch1_marg_silent': 0.32, 'ch4_judas_call_t': 0.30, 'ch4_judas_call_d': None, 'ch4_judas_call_o': 0.27}  # seconds of the last word heard before the line goes dead; None = half of it

PAUSE = {'film_apex_1': ('asking.', 1.05)}  # after this word, seconds of silence added: the film cuts from the whole Earth to the broken one inside it

# One chain per place a voice comes from.
CHAINS = {
    'radio': 'highpass=f=380:p=2,lowpass=f=3100:p=2,acompressor=threshold=-24dB:ratio=5:attack=4:release=90,asoftclip=type=tanh',
    'guild': 'highpass=f=140,lowpass=f=6500,acompressor=threshold=-24dB:ratio=2.5:attack=10:release=160',
    # Dace: an open ship radio, warm and a little overdriven, never as thin as the Marguerite's
    'cinder': 'highpass=f=170:p=2,lowpass=f=4800:p=2,equalizer=f=320:t=q:w=0.9:g=2.5,acompressor=threshold=-26dB:ratio=3:attack=6:release=120,volume=12dB,asoftclip=type=tanh,lowpass=f=5600',
    # Oriel: close and dry, no room and little compression, so the breath stays
    'choir': 'highpass=f=65,equalizer=f=220:t=q:w=0.8:g=1.5,lowpass=f=12500,acompressor=threshold=-28dB:ratio=1.8:attack=15:release=220',
    # Ines: a wall speaker on our own ship
    'intercom': 'highpass=f=190,lowpass=f=7200,equalizer=f=1700:t=q:w=1.0:g=1.5,acompressor=threshold=-23dB:ratio=2.5:attack=10:release=160',
    # The calls in the Judas ending: the Marguerite's radio, narrower, with a smear of echo behind it
    'far': 'highpass=f=480:p=2,lowpass=f=2300:p=2,acompressor=threshold=-28dB:ratio=5:attack=4:release=110,asoftclip=type=tanh,aecho=0.85:0.6:67|113|181:0.22|0.15|0.09,lowpass=f=2100',
    'deck': 'highpass=f=75,acompressor=threshold=-22dB:ratio=2.2:attack=12:release=180',
}

def place(take):
    line, who = take['id'], take['speaker']
    if line in CALLS: return 'far'
    if line in RADIO: return 'radio'
    if line in GUILD or who == 'Mother Tallow': return 'guild'
    return {'Dace Vukovic': 'cinder', 'Cantor Oriel': 'choir', 'Ines Perrault': 'intercom' if not line.startswith('ch1') else 'deck'}.get(who, 'deck')

def target(take):
    if take['id'] in CALLS: return -21.0
    if take['id'] == 'film_broker_here_o': return -17.0  # one breath over the full orchestra
    return -20.0 if take['id'] in WHISPER or take['speaker'] == 'Cantor Oriel' else -17.0

def run(args):
    r = subprocess.run(['ffmpeg', '-hide_banner', '-y', *args], capture_output=True, text=True)
    if r.returncode: raise SystemExit(r.stderr[-800:])
    return r.stderr

def loudness(path):
    return float(re.search(r'I:\s+(-?[\d.]+)', run(['-i', path, '-af', 'ebur128', '-f', 'null', '-']).split('Summary')[-1])[1])

def hold(path, after, extra):
    """Opens up a pause at its quietest point near `after` seconds. The voice itself is not touched."""
    import wave
    import numpy as np
    with wave.open(path) as f: p, x = f.getparams(), np.frombuffer(f.readframes(f.getnframes()), np.int16).astype(np.float64)
    r, h = p.framerate, p.framerate // 100
    a = int((after + 0.08) * r)
    e = [np.square(x[a + k * h:a + (k + 4) * h]).mean() for k in range(int(0.5 * r) // h)]
    c, f = a + (int(np.argmin(e)) + 2) * h, int(0.05 * r)
    left, right = x[:c].copy(), x[c:].copy()
    left[-f:] *= np.linspace(1, 0, f); right[:f] *= np.linspace(0, 1, f)
    y = np.concatenate([left, np.zeros(int(extra * r)), right])
    with wave.open(path, 'wb') as g: g.setparams(p); g.writeframes(np.round(y).astype('<i2').tobytes())

def master(take):
    line = take['id']
    raw, out = os.path.join(HERE, 'voice-takes', f"{line}_t{take['take']}.mp3"), os.path.join(OUT, line + '.wav')
    tmp = out + '.tmp.wav'
    lift = f"volume={-20 - loudness(raw):.2f}dB," if place(take) == 'cinder' else ''  # Dace's takes differ by 10 dB; the overdrive must not
    trim = 'silenceremove=start_periods=1:start_threshold=-50dB:start_silence=0.03'
    chain = []
    if line in CUT:  # the voice stops in the middle of the last word
        w = take['words'][-1]
        chain.append(f"atrim=end={w['start'] + (CUT[line] or (w['end'] - w['start']) / 2):.3f}")
    chain.append(trim)
    if line not in CUT: chain.append(f'areverse,{trim},areverse')
    if line in CALLS: chain.insert(0, CHAINS['far'])  # before the cut, so the echo goes dead with the voice
    else: chain.append(lift + CHAINS[place(take)])
    run(['-i', raw, '-af', ','.join(chain), '-ar', '48000', '-ac', '1', '-c:a', 'pcm_s24le', tmp])
    gain = target(take) - loudness(tmp)
    run(['-i', tmp, '-af', f'volume={gain:.2f}dB,alimiter=limit=0.75:level=false:attack=3:release=60' + ('' if line in CUT else ',areverse,afade=t=in:d=0.05,areverse'), '-ar', '48000', '-c:a', 'pcm_s16le', out])
    os.remove(tmp)
    if line in PAUSE:
        word, extra = PAUSE[line]
        hold(out, next(w['end'] for w in take['words'] if w['text'] == word) - 0.05, extra)
    length = float(subprocess.run(['ffprobe', '-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', out], capture_output=True, text=True).stdout)
    return line, take['take'], length, loudness(out)

if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    takes = [t for t in json.load(open(os.path.join(HERE, 'voice-takes/manifest.json'))) if t['take'] == PICK.get(t['id'], 1) and (len(sys.argv) == 1 or t['id'] in sys.argv[1:])]
    with ThreadPoolExecutor(4) as pool:
        for line, take, length, lufs in pool.map(master, takes): print(f'{line:18} take {take}  {length:6.2f} s  {lufs:6.1f} LUFS')
