# Production plan

The goal: every chapter of the brief, playable start to finish, each to a professional standard. [STORY.md](STORY.md) is canon. [../Art/REFERENCES.md](../Art/REFERENCES.md) is the visual bar.

## Order of work

1. Merge the intro and Chapter 1. One build that runs from black to the crossing.
2. Rebuild the rules once so they hold any chapter (list below).
3. All four chapters and all four endings playable in the plain C# rules, with automated playthroughs, before expensive art.
4. Art, voices, music and polish, chapter by chapter. Each gets a look at real frames, a flicker check and a fresh critic.
5. Final iPhone and Mac builds from this project.

## What the rules must stop assuming

- One faction. Trust, prices and betrayal belong to each faction.
- One way to finish. An outcome is: chapter crossed, clock ran out, lost, or one of four endings.
- One sky. Sky, stars, reflections, light and props are keyed by chapter through a look profile. A second bake must never overwrite the first.
- Old saves. The save has a version and a checkpoint at the start of each chapter.

## New mechanics

| Chapter | Mechanic |
|---|---|
| 2 | Shadow-Refinery (anchor, run, bank). A sweep that walks from place to place. |
| 3 | A moving shadow that is the only cover. Records to read. The centrepiece module. |
| 4 | Four different last chapters, chosen by the centrepiece. |
| After | The Other Ark: a finished run returns as a wreck. |

## Credits (ElevenLabs)

24,151 left on 2026-12-22 after the first score. One take per line. Music: one bed for each of Chapters 2 to 4 and one cue per ending. Keep 3,000 in reserve for retakes.

## Audio, ready to wire in (nobody has listened to it yet)

- 12,892 credits left. Every file can be rebuilt from saved takes for free (`Audio/score_chapters.py`, `sfx_chapters.py`, `voice.py`).
- Beds `drift_bed`, `rim_bed`, `harbour_bed` use `shallows_tension` and `shallows_sweep` as their upper layers.
- Endings play once by full name: `ending_ghost`, `ending_apex`, `ending_broker`, `ending_judas`. Marks: Ghost's note stops at 36.1 s; Apex stops dead at 34.4 s and its high chord enters at 37 s; Broker turns major at about 23 s; Judas is cut off at 39.0 s.
- Duck all music to nothing under `array_fire`.
- New effects need callers: `kiln_torches` (loop), `choir_ropes`, `record_needle`, `refinery_anchor`, `refinery_bank`, `module_lock`, `deck_lights_fail`, `lantern_wake`, `array_fire`, `mesh_join`, `lamp_click`.
- Hear first: the join at 20 s in `ending_broker`, `ending_judas`, `drift_bed`, `choir_ropes`.

## Skies

`Art/Sky/bake.sh <look> <project dir>` renders a chapter's sky (looks in `Art/Sky/looks.json`), then the Unity menu Aetherdrift/Import Skies takes it in. Every asset carries the look's name.
