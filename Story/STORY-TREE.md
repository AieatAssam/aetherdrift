# The story as the game plays it

Brought up to date on 22 December 2026, after the rewrite in STORY-CRITIQUE.md went in.
Every link here was read in the code, not in the bible. File and line refer to `Assets/Aetherdrift/Core/` in the working copy that holds Chapters 2 to 4. The main copy of the repository gets them from there.

Short names: **C1** ChapterOneContent.cs, **C2** ChapterTwoContent.cs, **C3** ChapterThreeContent.cs, **C4** ChapterFourContent.cs, **GSM** GameStateManager.cs, **LC** LastChapter.cs. 
In the charts a square box is a card everybody meets, a diamond is a choice, and a rounded box is an end.

## Overview

```mermaid
flowchart TD
  F[Opening film: the Lantern, the last evening, the rule] --> A[1. The Emerald Shallows, 10 turns]
  A --> B[2. The Amber Drift, 12 turns]
  B --> C[3. The Indigo Rim, 12 turns]
  C --> S{The Spine: one great module}
  S -->|Phase Baffle Core| G[4. Ghost, 9 turns]
  S -->|Deterrence Array| X[4. Apex, 9 turns]
  S -->|Nebula Mesh Spire| R[4. Broker, 9 turns]
  S -->|Judas Relay| J[4. Judas, 9 turns]
  G --> GE([The Ghost])
  X --> XE([The Apex])
  R --> RE([The Broker])
  J --> JE([The Judas])
  A & B & C -.->|signature reaches 100 under a sweep| L([Extinguished: try the chapter again])
  G & X & R & J -.->|own rule broken, or turn 9 ends| L
  A & B & C -->|time runs out| P[Arrive poor: fewer stores] --> S
  M{{Marguerite not answered AND Scavengers left to die}} -.->|closes| R
  GE & XE & RE & JE -->|later campaign| O[The Other Ark, in Chapter 1]
```

- A lost chapter starts again from its checkpoint. No loss changes the story.
- Running out of time in Chapters 1 to 3 is not a loss. In Chapter 4 it is (C4:22).
- A great module can always be built: at full price from turn 8 (C3:154), or rough on turn 12 with all the alloy that is left (C3:149).
- Only one ending can ever be closed: the Broker's (C2:101, C3:34).

## Chapter 1, The Emerald Shallows

```mermaid
flowchart TD
  O[ch1_open: find fuel, quietly] --> SW[Something Is Listening: first sweep]
  O --> G{Whispering Guild, turn 3}
  G -->|Share your position| G1[shared_coordinates]
  G -->|Steal their map| G2[salvage_map]
  O --> H{The Hum, once the derelict is scanned}
  H -->|Go aboard in the dark| H1[boarded_derelict]
  H -->|Cut from outside| H2[cut_derelict]
  SW --> W{The Wall, after the sweep and the Hum}
  H1 & H2 --> W
  W -->|Keep the drawing| W1[kept_drawing]
  W -->|Destroy it| W2[burned_drawing]
  W -.->|derelict never scanned| W3[neither flag]
  O --> M{The Marguerite, turn 7. Roe knew the name before it was said}
  M -->|Answer| M1[answered: Forty Aboard. Roe keeps the passenger list]
  M -->|Stay silent| M2[stayed_silent: cut off mid-word. The name takes Roe too long to write]
  M -->|Pay the Guild to warn them| M3[guild_warned: No Word. Roe has the channel kept open]
  M1 & M2 & M3 --> X{The Crossing, holds full}
  X -->|Go| E([Crossed])
  X -->|Stay| T([Turn 10: Still Dark, arrive poor])
  O -.->|100 under a sweep| L([Lost: ch1_lost])
  OA[The Other Ark, only after a finished campaign] -.-> O
```

The Guild card always comes, so every road carries exactly one of `shared_coordinates` and `salvage_map`. Every road carries exactly one of the three Marguerite flags. The Hum and the Wall can both be missed.

## Chapter 2, The Amber Drift

```mermaid
flowchart TD
  O[ch2_open, or ch2_open_poor. Then ch2_ines, ch2_key or ch2_words, by what became of the Marguerite] --> K{The Kiln, turn 2}
  K -->|Pay the share| K1[cinder_paid]
  K -->|Cut beside them| K2[cinder_partners]
  K -->|Refuse| K3[cinder_refused]
  O --> D{The Debt, turn 3, only with salvage_map}
  D -->|Pay the debt| D1[debt_paid: the map goes back]
  D -->|Keep the map| D2[debt_open]
  O --> S{The Still, turn 4}
  S -->|Keep the night| S1[kept_vigil]
  S -->|Only shelter| S2[choir_sheltered]
  S -->|Decline| S3[choir_declined]
  S1 & S2 & S3 --> TV[The Other Voice: Oriel and the rope]
  O --> P[The Long Listening: the probe reaches the Kiln]
  P --> C{Dace Calls}
  C -->|Draw it off| C1[cinder_saved]
  C -->|Tell them how to go dark| C2[cinder_taught]
  C -->|Stay silent| C3[cinder_abandoned]
  C3 -->|and not answered| CL[Who Is Left: broker_closed]
  P --> DR[The Same Drawing, then The Choir's Copy: Tallow sold it nine times]
  O --> B{Halloran's Bench, turn 9}
  B -->|Baffles| B1[path_ghost]
  B -->|A weapon| B2[path_apex]
  B -->|Relays, unless broker_closed| B3[path_broker]
  B -->|False beacons| B4[path_judas]
  DR & B1 & B2 & B3 & B4 --> X([The Crossing, or Out of the Amber: poor. Dace lights every torch, unless abandoned])
  O -.->|100 under the probe| L([Lost: ch2_lost])
  O -.-> F[The Fold: anchor a refinery]
```

## Chapter 3, The Indigo Rim

```mermaid
flowchart TD
  O[ch3_open, The Shadow] --> R1[First Record: they were counting ships]
  R1 --> R2[Second Record: a harbour light. Halloran stopped asking]
  R2 --> R3[Third Record: the far docks go quiet] --> PR[The Key: proof kept, burned, or neither]
  O --> T{The Threat, from turn 5: the first that fits}
  T --- T0[debt_open: Tallow, 12 alloy]
  T --- T1[cinder_abandoned: Dace, 12]
  T --- T2[shared_coordinates: Tallow, 12]
  T --- T3[cinder_refused and not saved: a cutter, 9, no voice]
  T --- T4[anyone else: a young Guild captain, 9, no voice]
  T -->|Pay| P[tribute_paid] --> RT{They Come Back, turn 10: pay, or say no}
  T -->|Put them out| Q[rival_silenced]
  T -->|Call the Choir| F[rival_faced]
  O --> L{Roe's List, turn 7}
  L -->|Read the names| L1[names_read]
  L -->|Keep| L2[list_kept]
  L -->|Burn| L3[list_burned]
  L1 & L2 & L3 --> N[The One Left Off, a turn later: it was the Marguerite. ch3_name_found if answered, else ch3_name_lost]
  O --> S{The Spine: turn 8 if you can pay, turn 12 rough}
  S --> S1[core_ghost / core_apex / core_broker / core_judas]
  R3 & S1 --> H([Home, or Home Poor at turn 12])
  O -.->|100 in the light| X([Lost: ch3_lost])
```

Every road carries either `shared_coordinates` or `salvage_map`, so threats 3 and 4 need the map stolen **and** the debt paid. In 450 games by computer players threat 3 never came, and threat 4 came 9 times. Both can happen.

A player can reach home without the third record. The text for running out of time (C3:78) then says what it would have told them: the far docks went quiet first, and nobody turned the light off.

## Chapter 4, four last chapters

All four open with Behind the Moon (`ch4_open`, `ch4_hum`), which says whose order it was and why this ending is worth trying, and then a rules card. Each ends in its own film (ENDING-FILMS.md).

```mermaid
flowchart TD
  subgraph Ghost
    G0[Wake five decks: ch4_ghost_wake] --> G1{Somebody Sings, turn 4: let her finish, or stop her}
    G1 --> G2[Hold at 0 for three turns] --> G3{The Note Climbs: cut it, or leave it}
    G3 --> GE([ch4_ghost_win])
  end
  subgraph Apex
    A0[Light the Lantern: ch4_apex_light] --> A1[Four turns at 100] --> A2{Pressure: choose the deck that goes dark}
    A2 --> A3[ch4_apex_deck on the first one] --> AE([ch4_apex_win])
    A2 -.->|the Lantern goes out| AL([Lost])
  end
  subgraph Broker
    B0[Bring in three peoples by turn 5] --> B1{An Old Quarrel, turn 3}
    B1 --> B2[The sweep: a rested ship at every point] --> BE([ch4_broker_win])
    B2 -.->|two gaps| BL([Lost])
  end
  subgraph Judas
    J0[Take the heart: ch4_judas_heart] --> J1{Choose a fleet: Guild, Scavengers, Choir}
    J1 --> J2{Somebody Waves: wave, or close the shutters} --> J3[Set it down, get three lengths away] --> JE([They call. ch4_judas_win])
    J2 -.->|suspicion 100| JL([Lost])
  end
```

### What varies at an ending

| Ending | Varies by | Where |
|---|---|---|
| All | Roe's list line: `end_read`, `end_kept` or `end_burned` | C4:53 |
| All | Her brother: `end_found`, `end_twice` or `end_open` | C4:55-56 |
| All | One line on the *Marguerite* in the end text | C4:43-45 |
| Ghost | The song: "They still sing it", or the child who "has not made a sound since" | C4:91-92 |
| Apex | Fore ward, aft ward, chapel, or "Every sleeper lived". `end_chapel` replaces `end_found` if the brother was in there | C4:55, 119-123 |
| Broker | Which fleets are in the film. `ch4_broker_ines` when the *Marguerite* joins, `ch4_tallow_boy` before Tallow if you put out a Guild ship | C4:187, 224 |
| Judas | Whose voice calls. Ines, if answered. What that fleet had once done for you, the wave, and that Roe has not gone down to her brother. `end_found` is never used | C4:55, 172-179 |

In the Apex four of the six decks go dark at least, and only three of the six hold nobody. So every win loses the fore ward (two thousand), the aft ward (three thousand) or the chapel. The chapel holds the *Marguerite*'s forty if they were answered, otherwise sixty of the watch (C4:113). The end text always says which.

A loss in Chapter 4 has its own sentence for each ending, and does not add up the voyage.

## Her brother, on every branch

| Branch | Chapter 1 | Chapter 2 | Chapter 3 | End | Fate |
|---|---|---|---|---|---|
| Answered | Passenger list read twice | `ch2_ines` | List folded inside hers. `ch3_name_found` | `end_found` | Alive |
| Answered, chapel dark | the same | the same | the same | `end_chapel` | Dead |
| Answered, Judas | the same | the same | the same | "Roe has still not gone down to see her brother." | Alive |
| Silent | Cut off mid-word | `ch2_key` | On the list "in newer ink". `ch3_name_lost` | `end_twice` | Lost |
| Warned | Channel kept open | `ch2_words` | "There is a space left at the end." `ch3_name_lost` | `end_open` | Alive when the words came. Silent since |

## Choice, and what it changes later

"Rules" is a cost, a price or a yield. "Said" is something the player reads or hears.

| Choice | Flag | Rules later | Said later |
|---|---|---|---|
| Share your position | `shared_coordinates` | Sweeps ping harder GSM:233. Trades cheaper Shipyard:53. The probe starts sooner C2:25. Guild joins free C4:192 | `ch1_sold` GSM:757. "It is early" C2:90. Threat C3:120 |
| Steal their map | `salvage_map` | Wrecks yield more GSM:300 | The Debt C2:142 |
| Pay the debt | `debt_paid` | The map goes back GSM:300 | Nothing. It prevents threat 0 |
| Keep the map | `debt_open` | Guild joins for 11 C4:191 | Threat C3:118 |
| Go aboard the wreck | `boarded_derelict` | +2 per harvest GSM:301. Records read faster C3:61 | First Record C3:105 |
| Cut from outside | `cut_derelict` | None | The Wall C1:164. First Record C3:105 |
| Keep the drawing | `kept_drawing` | Module 6 cheaper C3:31. Lantern opens at half the noise LC:529, 567 | `ch3_proof` C3:111 |
| Destroy it | `burned_drawing` | Lantern opens 40% louder LC:529, 567 | `ch2_drawing_burn` C2:122, `ch3_noproof` C3:111, note C3:114 |
| Answer | `answered` | Louder every turn GSM:245. Broker stays open C2:101. A fourth people C4:224 | See the table above. `ch3_ines` C3:174, `ch3_ines_after` C3:179, `film_judas_ines` C4:172 |
| Stay silent | `stayed_silent` | Can close the Broker | See the table above |
| Pay the Guild to warn them | `guild_warned` | Can close the Broker | See the table above. "The Guild had carried your words, once" C4:175 |
| Pay the Kiln's share | `cinder_paid` | None | Chapter 2 summary C2:46. **Small on purpose** |
| Cut beside them | `cinder_partners` | Kiln yield C2:58 | Chapter 2 summary C2:46 |
| Refuse them | `cinder_refused` | Kiln yield C2:59. Joins for 6 C4:204 | Threat 3 C3:121. Dace covers you anyway |
| Draw the probe off | `cinder_saved` | Joins free C4:203 | "Thirty lives, he says." "You had saved thirty of them, once" C4:176 |
| Tell them how to go dark | `cinder_taught` | None. Same price as before | "They still do it your way" C4:205 |
| Leave them | `cinder_abandoned` | Gone from Chapter 4 C4:36, 200. Can close the Broker | Dace's own threat C3:119. No `ch2_dace_cover` C2:41. Empty channel C2:125 |
| Any but leave them | | None | Dace's torches C2:41. The boat he lost, on Roe's list C3:135 |
| Keep the night | `kept_vigil` | Quieter hull. The Still hides better C2:77. Choir helps cheaper C3:181. Joins free C4:215 | The price line |
| Only shelter | `choir_sheltered` | The Still hides better C2:77. Joins for 3 fuel C4:216 | The price line |
| Decline the Choir | `choir_declined` | Default price | "You turned them away once" |
| Bench: four paths | `path_*` | 12 off the matching module C3:31 | Chapter 3 cards |
| Pay the threat | `tribute_paid` | They come back C3:127 | `ch3_threat_paid` |
| Put them out | `rival_silenced` | Guild 11 or 12 C4:189-190, Scavengers 10 C4:202 | `ch3_ines_after`, `ch4_tallow_boy` C4:187, the price lines |
| Call the Choir | `rival_faced` | Choir joins free C4:215 | "They had come to stand beside you, once" C4:177 |
| Pay again, or say no | none | Alloy or noise at once | Nothing, on purpose |
| Read / keep / burn the list | `names_read` / `list_kept` / `list_burned` | One action more or fewer | End lines C4:53 |
| Great module | `core_*` | Decides the ending | Everything |
| Built rough | `core_rough` | None. The card no longer promises any | Nothing |
| Let her finish / ask her to stop | `now_song` / `now_no_song` | This turn only | Ghost end text C4:91-92 |
| Cut the note / leave it | none | The hum | Nothing, on purpose |
| Which deck goes dark | `dark_deck_*` | Lost tools | Apex end text, `end_chapel` |
| Pay for / hear out the quarrel | none | Alloy or an action | Nothing, on purpose |
| Whose lamps | `betrayed_*` | Suspicion | Whose voice calls C4:172. What they once did for you C4:175-177 |
| Wave back | `now_waved` | Suspicion | Judas end text C4:178 |
| Finished an ending | the voyage | None | The Other Ark's name, log and fate C1:177 |

`refinery_anchored` (Mechanics.cs:64) is set and never read. It is not a story choice.

## How often a player meets each optional card

From 150 games by computer players at each of three skill levels, counting only games that reached the next chapter.

| Card | Careful | Ordinary | Careless |
|---|---|---|---|
| The Crossing, Chapter 2 (`ch2_cross`) | 44% | 41% | 37% |
| The third record and The Key | 80% | 69% | 51% |
| Home (`ch3_home`) | 62% | 50% | 32% |
| The Other Voice. The One Left Off | 100% | 100% | 100% |

What the first three cards say is also in the text for running out of time (C2:43, C3:78), so nobody misses it.
