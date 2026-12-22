# Audio

The first score and effects were synthesised by the Python scripts here. The voices, the orchestral score and the effects of
chapters 2 to 4 are cut from takes made with ElevenLabs (a paid service). The raw takes are kept here, so rebuilding a file costs nothing.
Needs `python3` with `numpy`, and `ffmpeg` for everything that reads a take.

| Script | Makes |
|---|---|
| `synth.py` | The toolkit: string, brass and choir ensembles, drums, struck metal, halls, limiter |
| `prologue.py` | `Music/prologue.wav`, 112 s, cut to `Story/prologue-timing.csv` |
| `shallows.py [bed tension sweep]` | The in-game score: three aligned layers of one 80 s loop |
| `stings.py` | `Music/victory.wav`, `Music/loss.wav` |
| `sfx.py [id ...]` | Everything in `Sfx/`. Peak levels are in `LEVEL` |
| `score.py` | The orchestral `prologue`, `shallows_bed` and `victory`, from `score-takes/`. It replaces what `prologue.py`, `shallows.py bed` and `stings.py` write; those originals are in `synth/` |
| `score_chapters.py [cue ...]` | `drift_bed`, `rim_bed`, `harbour_bed`, from `score-takes/` |
| `endings.py score`, `sfx`, `timing`, `mix FOLDER`, `variants` | The four ending films: `ending_*`, the effects only they use, `Story/ending-timing.csv`, and preview mixes with the game's ducking. `TIMELINE` in it holds every start time |
| `sfx_chapters.py [id ...]` | The effects of chapters 2 to 4, from `sfx-takes/`. Peak levels are in `LEVEL` |
| `voice.py [line id ...]` | Everything in `Voice/`, from `voice-takes/` |
| `measure.py [file ...] [--png DIR]` | Loudness, peaks, spectral balance, loop seams, layer sums, spectrograms |

Run them from anywhere, for example `python3 Audio/prologue.py`. Random choices are seeded, so output repeats.
They write into `Assets/Aetherdrift/Resources/Audio`. `AudioImport.cs` sets the import settings; do not edit them by hand.

## Rules

- Everything is in D minor over the derelict's low D. The Lantern's call is D, A, D, F. Only `victory` and `ending_broker` answer it, with F sharp.
- The Hunters make no sound. A sweep is heard as sound being taken away: filtering, pressure, dust, the hull. No growls, no voices.
- Loops ship as WAV. MP3 adds padding and breaks the seam.
- `shallows_*` and the three chapter beds must stay the same length to the sample: 3,840,000 frames, 80 s.

## Prologue marks (seconds)

| Mark | Time |
|---|---|
| Lantern motif notes | 4.0, 5.75, 7.5, 9.25, then larger at 11.0, 12.75, 14.5, 16.25 |
| Triton, Titan, Ceres fall silent | 29.0, 33.0, 37.5 (`AudioDirector.PrologueStationsLost`) |
| Hits of the last evening | 64.0, 65.75, 67.5, 69.25, then quickening |
| Everything cuts | 71.0 (`PrologueCut`) |
| The slow pressure rises, peaks | 74.0, about 78 |
| Title | 106.0 (`PrologueTitle`) |

Drive the picture from `AudioDirector.MusicTime`, which reads the playing clip.

## Using it from code

- `AudioDirector.Music("shallows")` starts the layers. `Tension` and `Pressure` are driven by `AudioReactor`; leave them to it in the game scene.
- `AudioReactor` attaches itself to any scene with a `GameRoot`. It plays `sweep_*`, `noise_pulse`, `hull_groan`, `lights_off` (on a loss), `crossing`, the `derelict_hum` loop, and the win and loss music. Do not also play those from game code.
- Play `ui_*`, `scan_ping`, `harvest_*`, `drift`, `trade`, `turn_end`, `card_open`, `refit`, `post_deploy` from the action that causes them.
- `AudioDirector.Loop("radio_static", 0.4f)` fades a loop in; `0` fades it out.
- When the intro ends or is skipped, call `Music("shallows")`. If the prologue plays to its end the reactor does this itself.
- `station_silence` holds a carrier for 2.2 s and then stops dead. The cinematic plays it at 26.8, 30.8 and 35.3 (`PrologueStationsLost[i] - StationSilenceLead`), so it stops with the score. Keep it quiet, about 0.4.
- `radio_static` belongs to whoever shows a transmission; nothing plays it by itself.
- Voice: put `<line id>.wav` or `.mp3` in `Resources/Audio/Voice`. `Voice(id)` returns 0 while a line is missing.
- `AudioDirector.Muted` is saved in PlayerPrefs.

## Chapters 2 to 4

`Music("drift")`, `Music("rim")` and `Music("harbour")` find `<name>_bed`. There is no tension or sweep layer of their own: the
`shallows_tension` and `shallows_sweep` files fit in key, length and level, but `AudioDirector` only looks for `<name>_tension` and
`<name>_sweep`, so without a fallback in code those two layers are silent.

| File | What happens in it |
|---|---|
| `drift_bed` | Low woodwinds and strings, plucked cello, dulcimer glints |
| `rim_bed` | Bowed glass over a very low organ; turns to G minor for the last 20 s of the loop |
| `harbour_bed` | Solo cello. The theme comes in pieces at 4, 21.5, 44 and 73.5 s and whole at 59 s |
| `ending_ghost` | 80 s. Low D, one great swell at 32, a second cut off at 38.5. One D is left and stops at 40.0; digital zeros from 40.5 |
| `ending_apex` | 76 s. The opening's call, cut at 5.0. A drum every 3 s, doubled from 38. Gone at 45.0 under the Array, zeros from 46.4, a high chord at 49.8 that thins to one A |
| `ending_broker` | 80 s. Players enter at 10, 14 and 18 and leave from 22 until one A is held from 43.5. D major at 47.0; full orchestra and choir at 68.5 |
| `ending_judas` | 70 s. Warm strings that take 45 s to leave. Her call at 21.0 and, further off, at 37.0. Cut at 52.0, zeros after |

The endings play once: only a cue found as `<name>_bed` loops. Call them by full name, `Music("ending_ghost")`. The groan takes `G1` to `G4` were measured and not used. `score-takes/chapters-manifest.json` holds the prompt and generation id of every take, used or not. The 46 s versions made before the films are in `score-takes/endings-v1/`.

| Effect | Use |
|---|---|
| `kiln_torches` | 12 s loop, `Loop("kiln_torches", 0.4f)` near the Kiln |
| `choir_ropes` | One shot, 11 s with a long gap in it, in the Choir's hall |
| `record_needle` | Under each of Bao's records |
| `refinery_anchor`, `refinery_bank` | Refinery set down, and banked |
| `module_lock` | Slides, then locks at 3.2 s |
| `deck_lights_fail` | A deck lost to the Array |
| `lantern_wake` | Swells for about 4 s, rings for 10 |
| `array_fire` | One event, over by 4.4 s, then 2.5 s of real zeros. Duck the music to nothing under it |
| `mesh_join` | One ship joins; the tone comes at 1.45 s |
| `lamp_click` | A window lamp |

## Voices

- Recorded with ElevenLabs `eleven_v4` on 2026-12-22: two takes of each of the 30 lines of the prologue and chapter 1, one take of each of the 72 lines of chapters 2 to 4, the 23 lines of the ending films and the 12 lines of the story rewrite (two takes of `ch3_name_ship` and `ch2_dace_cover`).
- `voice-takes/` holds the raw takes. `voice-takes/manifest.json` lists each take's voice, generation id and word times.
- `voice.py` masters the chosen takes into `Assets/Aetherdrift/Resources/Audio/Voice/`. To use the other take of a line, set it in `PICK` and rerun. `ch3_name_ship` and `ch2_dace_cover` use take 2: the first Dace take says something close to "unlighting", which turns the line round.
- `CHAINS` in `voice.py` has one treatment per place: `cinder` (Dace, warm overdriven radio), `choir` (Oriel, close and dry), `guild` (Tallow), `intercom` (Ines aboard), `radio` (the Marguerite, also in the Broker film), `far` (the three `ch4_judas_call_*`), `deck` (everyone else).
- Oriel and the lines in `WHISPER` sit at -20 LUFS (but `film_broker_here_o` at -17, over the full orchestra), the Judas calls at -21, everything else at -17.
- `ch1_marg_silent` and the `ch4_judas_call_*` lines are cut in the middle of their last word on purpose (`CUT`).
- `PAUSE` lengthens the silence in `film_apex_1` so the cut at 5.0 falls inside it. Every line now ends in a 0.05 s fade, because several play in complete silence.
- `prologue-preview.m4a` is the prologue score with the narration on top, for listening only.
