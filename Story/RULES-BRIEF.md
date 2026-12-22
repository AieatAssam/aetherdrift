# Brief: one rules engine, four chapters

Canon is [STORY.md](STORY.md): beats, choices, flags, turn counts, endings. Lines are in [voice-lines.csv](voice-lines.csv); every one is recorded, and every one must be reachable. Change neither.

Everything here is plain C# in `Core`, with no Unity types, and is finished when the automated playthroughs pass. Scenes and art come after.

## Engine

- `Campaign` holds an ordered list of chapters and the player's record: flags, trust per faction, refits, path, core. `ChapterDefinition` carries everything a chapter differs in: turn limit, places, beats, contacts, sweep behaviour, stores needed to leave, look name, bed name, order lines, summary lines.
- Trust, prices, debts and betrayal belong to a faction id: guild, cinder, choir, marguerite.
- `Outcome`: None, Crossed, CrossedPoor, Lost, Ending. An ending also names which: ghost, apex, broker, judas. `Lost` restarts the current chapter from its checkpoint.
- Beats are data with a condition and choices with effects. No chapter-specific `if` in the state manager. A mechanic a chapter adds is a small class of its own that the manager calls each turn: `WalkingSweep`, `ShadowRefinery`, `MovingShadow`, `Records`, `LastChapter` (one per ending).
- Every rule that can stop the player explains itself in one plain sentence the screen can show.
- Deterministic: the same seed and the same orders give the same game.
- Save version 3: campaign record, current chapter, and the checkpoint. A version 2 save loads as Chapter 1 in progress, or is refused cleanly.
- After an ending, write the record (ship name, path, year, fate, last three choices). A later campaign may show the Other Ark in Chapter 1.

## Feel, chapter by chapter

- 1 is already tuned. Its numbers must not move. Its existing tests must still pass.
- 2 is a game of position: the player always sees where the sweep is and where it may go next. The refinery pays well and is heard; banking it before the sweep arrives is the exciting decision.
- 3 is a game of timing: where the shadow is now and next is always shown. Acting in the light must be tempting.
- 4 is short, 6 to 9 turns, and each ending has its own rule, clearly stated in its first order. A first try should usually succeed after some losses, but never by pressing the same order every turn.

## Tests that must pass

- Every beat, choice, voice line and flag is reached by some playthrough.
- From every reachable combination of Chapter 1 to 3 flags that changes a rule, all four endings can still be reached, except where STORY.md closes one, and then the game says so.
- No state without a legal order. No order the screen offers that the rules then refuse.
- Three players per chapter: careful wins 85 to 100 %, ordinary 55 to 80 %, careless under 35 %. Print the table.
- Save and load at every turn gives the same rest of the game.
- Two thousand random games finish with no exception and no negative stores.

## For the screen

Expose, without the screen having to work anything out: sweep place and next places, shadow place and next place, refinery contents and risk, records read, which peoples would join the mesh and at what price, the ending's progress and its goal in one sentence, and an event for each new sound cue in PRODUCTION.md.
