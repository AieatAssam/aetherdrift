# Critique and rewrite

> **Applied, 22 December 2026.** All 16 changes and all 12 lines are in the game. The holes below describe the game as it was. STORY.md and STORY-TREE.md describe it as it is. Three lines were changed after this file was written: "Whoever bought your position" (not "berth", which now means where people sleep), "You have not heard whether it arrived" (Chapter 1's summary), and "The Guild say Earth would have been a good customer". The Judas fault is mended. The suite now passes 80 of 80. Where part 4 says win rates are unchanged, that had not yet been compared with the old game; it has been since, on 960 games for each ending, and holds. A later check of the endings changed five more texts and cut one film line: see ENDINGS-CHECK.md.

The bones are good: one rule, one crime, and a light nobody turned off. The writing is dry and mostly exact. The trouble is that the best thing in the story, Roe's brother, is said once in Chapter 3 and dropped, and that most other people are a tone of voice and not a person who does something.

Evidence is by file and line in the working copy with Chapters 2 to 4 (short names as in STORY-TREE.md). "Card n" is a change in part 4.

## 1. Holes, worst first

| # | Problem | Evidence | Branch | Mended by |
|---|---|---|---|---|
| 1 | **Roe's brother is a dead end.** She left his ship off her list. No ship, no reason, no consequence, in any ending. | `ch3_list`, C3:132. No later reference | All | 1, 2 |
| 2 | **The central guilt has no owner.** The opening says "we did not answer". Only the bible says the order was the Commander's. So the player is never accused, and "Same chair" means nothing. | `ch4_open`, C4:40 | All | 1, 4 |
| 3 | **Apex says "Every sleeper lived" after forty people are shut in a dark chapel.** Every Apex win costs the fore ward, the aft ward or the chapel, and the third is never owned up to. It can also be followed by "Forty people off the Marguerite saw it with you." | C4:103, 112, 45 | Apex, only the chapel lost | 3 |
| 4 | **The Marguerite's story does not add up.** Earth died six years ago. She is "out of Earth" and has called "for six days". Nobody asks where she has been. | `ch1_marg_call` | All | 1. The card now says six years |
| 5 | **The point of the story sits on cards most people can miss.** Why the Vesper goes to the Rim (`ch2_cross`) is missed by 61 to 74% of computer players, that the note is still playing at home (`ch3_home`) by 33 to 64%, and that nobody turned the light off (third record) by 21 to 43%. Chapter 4 leans on all three. | C2:158, C3:106, C3:149 | Any chapter that runs out of time | 4 |
| 6 | **Nobody says why any ending is worth doing.** Why wake eleven thousand people under the thing's nose? Why a trial of nerve in the Harbour and not anywhere else? The cards give rules and no reason. | C4:40-41 | All four | 4 |
| 7 | **Warning the Marguerite through the Guild leads nowhere.** You pay 6 to 12 alloy and hear nothing for three chapters. The bible promises a reply. | `guild_warned` read only at C4:44 | Warned | 12 |
| 8 | **"We got a shop sign, and we built it" is never explained.** Built it from what? Halloran's "God forgive me" in Apex needs the answer. The bible has it. The game does not. | `ch3_record_two`, `ch4_apex_light` | All | 8 |
| 9 | **Ines has no line in Chapter 4,** though she can be one of the three who make the Broker possible. The person you saved joins in silence. | C4:201-205 | Answered, Broker | 7 |
| 10 | **A false promise.** The rough core card says "She will come home louder." She does not. `core_rough` is never read. | C3:142 | Core built on turn 12 | 5 |
| 11 | **The best small choices vanish.** The song, the wave, and "saved" or "stood beside" when you then sell that same fleet. | C4:69-75, 150-156 | Ghost, Judas | 13 |
| 12 | "Then I saw yours." Dace never saw your drawing, least of all if you destroyed it or never found it. He can only mean the Lantern. | `ch2_drawing_dace`, C2:121 | Never found, burned | 10 |
| 13 | "It is the same hand" is spoken when you never found the first drawing. In Chapter 3 the panel then "fits" a wall it was not cut from, and "I burned the proof" is said with Dace's copy aboard. | C2:121, C3:110-112 | Never found, burned | 10 |
| 14 | "It fits this wall" and "in here": nobody went in, if you cut from outside. | `ch1_wall`, C1:157 | Cut from outside | 14 |
| 15 | The probe comes sooner if the Guild knows where you sleep, and the player is never told. A rule that is not explained reads as bad luck. | C2:25 | Shared | 9 |
| 16 | Dace threatens to give you away in Chapter 3 because you left his people. His own card then shows a stranger's hull. | C3:117 | Abandoned | 11 |
| 17 | A Scavenger cutter threatens you although Dace has just been helped by you. | C3:119 | Refused, then taught | 11 |
| 18 | On losing, the end card still adds up the voyage: "Forty people off the Marguerite saw it with you", over a dead ship. The Lantern is "still humming" after it has gone out (Apex) or after you took its heart (Judas). | C4:25, GSM:354 | All Chapter 4 losses | 6 |
| 19 | "The Marguerite is on the list", after Roe burned the list. | C4:43 | Silent, burned | 6 |
| 20 | Numbers disagree. Roe counts 19 ships in the Drift, and the peoples there add up to 25. Five Guild hulls are still five after one is put out. | `ch2_open`, C4:32, 34 | Silenced | 6 |
| 21 | "Two captains in the mesh" quarrel on turn 3, when nobody may have joined yet. "For the ship you put out" is the price, though that ship "did not have time to call". | C4:130, 169 | Broker | 13 |
| 22 | "The first town in six years" is the first time the game says how long it has been. | C4:137 | All | 1. Also 16 |

**Impossible combinations.** None found. All 1,458 roads reach every ending that is open to them. The Broker is closed on 243 of them, and the game says so.

**Left alone on purpose.** "Ten turns" spoken aloud in Chapter 1, and Roe speaking after a loss. Both are recorded, short, and forgiven at once.

**A fault that is not in the story.** In the Judas chapter the game sometimes warns that ending the turn will lose the ship, and it does not. It is in the present game: the suite misses it at 1,000 random games, and finds it at 8,000 (seeds 175739 and 34008).

## 2. The people

| Who | Wants | Is wrong about | What it costs | The one act | Delivered now? |
|---|---|---|---|---|---|
| **Tamsin Roe** | To have done as she was told | That writing names down is the same as answering | Her brother | Leaves his ship off her list, then steers eleven thousand people towards him and says it is for the fuel | Half. The first act only, once |
| **The Commander** (you) | To keep the Vesper alive | Nothing, which is worse | Two hundred and fourteen ships | Gave the order not to answer | No. Bible only |
| **Bao Lindqvist** | For somebody to be there | That a sound can be kind | He will never know if he killed forty people | On the silent branch, presses the key once so that she is not alone. That is when she stops | No. He is the one who reports things |
| **Josip Halloran** | To build things well | That it was not his place to ask twice | Everyone on Earth | Asked who drew the Lantern, was made foreman, and stopped asking | No. He says "God forgive me" and the player cannot know what for |
| **Ines Perrault** | To pay you back | That she owes you anything | Her place at the radio | "Four minutes. We had six days." Then stops thanking you, and flies for you anyway | Nearly. Good in Chapter 3, silent in 4 |
| **Mother Tallow** | To be owed | That selling is not doing | Her own, when nobody pays | Sold the drawing nine times to nine peoples, and after the third knew what it did. **Hate** | No. She is a very good voice |
| **Dace Vukovic** | A quiet life lived loudly | That a joke gets you out of it | A boat | Lights every torch he has so that you can leave, though you may have refused him his share. **Love** | On one branch only |
| **Cantor Oriel** | Silence | That silence is innocent | Whoever is on the other end of the rope | There were twelve hulls. One called for help, and the Choir let go. **Hate, then fear of agreeing** | No |

Interchangeable today: Tallow and Oriel. Both whisper, both are courteous, both could speak the other's lines. After the rewrite one sells you out and the other lets you go, and you can no longer mix them up. Bao and Halloran both explain the plot. The key and the page separate them.

Oriel's act also does something for the end. In Judas she cries "I am the one who is allowed to speak. Please." The player who knows about the rope will know what kind of silence she is hearing.

## 3. The endings

| Ending | Earned? | Distinct? | Lands? | What a friend is told a week later |
|---|---|---|---|---|
| **Ghost** | Rules yes, motive no | Yes | After card 4 | "You wake everybody up, and the first thing you ever tell them is to whisper." |
| **Apex** | Yes | Yes | It lies about the price now | "You win, and then you find out who was in the chapel." |
| **Broker** | Yes, the most | Yes | Yes | "They all go dark for each other, and somebody puts a lamp in a window." |
| **Judas** | Yes | Yes | Best of the four | "They budge up to make room for you. Then you hear them calling." |

The line people will repeat about the whole game should be Roe's: "I told you it was for the fuel."

## 4. The rewrite

### Three facts, fixed on every branch

**The Marguerite.** On the last evening the boats off Earth were told to hide in the Shallows and sleep. Hers was the two hundred and fourteenth call that night, and Roe knew the voice. The boat slept there for six years. The Vesper's arrival woke it, and it called for six days, until your turn 7.

**The brother.** He is never named, never seen, and never speaks.

| Branch | Fate | What the player is told |
|---|---|---|
| Answered | Alive, two decks down | Card in Chapter 3. Then `end_found` |
| Answered, Apex, chapel dark | Dead, by your order and Roe's "Hold" | `end_chapel`, and the end text |
| Answered, Judas | Alive. She has still not gone to him | End text only |
| Silent | Dead, or as good as | The call cut off mid-word. Bao's key. `end_twice` |
| Guild warned | Alive when the words reached him. He has not called since | `ch2_words`. `end_open` |

**What the Commander knows.**

| When | You know |
|---|---|
| Chapter 1, turn 7 | That the order six years ago was yours. That Roe knew the ship's name before it was said |
| Straight after | One thing she does not explain: the passenger list read twice, a name that takes too long to write, or a channel left open |
| Chapter 3, turn 7 | That one ship is missing from her list, and it was her brother's |
| Chapter 3, turn 8 or later | Which ship, that she steered for it, and that she lied to you |

Roe's lie is fair. Both halves can be seen in Chapter 1: she says "fuel for days", and the gas pocket now says the fuel there is poor and Halloran would not have come for it.

### The changes, best first

Every line below is new. **Nothing already recorded is changed or recorded again.** Old and new text for each place, ready to paste, is in part 5.

| # | Change | Where | When it shows | New voice |
|---|---|---|---|---|
| **1** | **The Marguerite was his ship.** A new card, "The One Left Off", the turn after Roe's List. Written plants in Chapter 1 on all three branches | C3 after ListEvent. C1 pocket, Marguerite, Docked, Silent and Warned cards. C3 list note | Everyone, once | `ch3_name_ship` all. `ch3_name_found` answered. `ch3_name_lost` not answered |
| **2** | **It ends.** Roe's last line about him, in every film | C4 `Closing` | By branch | Already in ENDING-FILMS.md |
| **3** | **Apex tells the truth.** If you answered, the forty in the chapel are the Marguerite's. Otherwise they are sixty of the watch. The end text says who was lost | C4 decks and summary | Apex | none |
| **4** | **Your chair, your order, and a reason.** One note on the first card of Chapter 4, different for each ending | C4 OpenEvent. The berths on C2 Halloran's Bench, which nobody misses. The reason for each journey in the C2 and C3 texts for running out of time, so it is met with or without the crossing card. C3 Home | Everyone | none |
| **5** | The rough core stops promising what it does not do | C3 RoughCoreEvent | Built on turn 12 | none |
| **6** | Losses and end texts that cannot contradict the branch: own loss text for each ending, no voyage summary on a loss, no hull counts | C4, GSM | All | none |
| **7** | **Tallow, Dace, Oriel and Ines each do something.** Two Voices (new card), the nine sales, the torches, and Ines at the end | C2, C3, C4 | See below | `ch2_two_voices`, `ch2_drawing_guild`, `ch2_dace_cover`, `ch4_broker_ines`, `ch3_ines_after`, `ch4_tallow_boy` |
| **8** | **Halloran took the job.** After the second record, his answer to "we built it" | C3 RecordTwo | About 9 in 10 players | `ch3_signal` |
| **9** | The early probe is explained | C2 WalkEvent | Shared | none |
| **10** | The drawings agree on every branch | C2 DrawingEvent, C3 ProofEvent | By branch | none |
| **11** | Whose boat it is that threatens you | C3 threats 1 and 3 | Abandoned, refused | none |
| **12** | **Something comes back** from the two other Marguerite branches: Bao's key, the Guild's reply | C2 OpenLines | Silent, warned | `ch2_key`, `ch2_words` |
| **13** | Small choices remembered at the end, and in the Broker's prices. The quarrel no longer needs two joined captains | C4 summaries and prices | By flag. One new flag, `now_waved`, set by the existing choice | none |
| **14** | The Wall works from outside, and says Halloran built the Lantern. The Other Ark's fate is printed at last | C1 | | none |
| **15** | How you entered the wreck is remembered at the first record | C3 RecordOne | Boarded, cut | none |
| **16** | Optional: "Six years after" on the chapter card. In `Runtime/HudScreens.cs:42`, change `"The Emerald Shallows"` to `"The Emerald Shallows, six years after"`. Check that it fits the chapter list | | Everyone | none |

### New voice, in order of worth. Cut from the bottom

Characters count spoken text only. Tags are left out.

| id | Speaker | Text, with delivery | When | Chars | Running total |
|---|---|---|---|---|---|
| `ch3_name_ship` | Tamsin Roe | It was the Marguerite. The boats were told to hide in the Shallows. I set our course, Commander. [pause] I told you it was for the fuel. | all | 128 | 128 |
| `ch3_name_found` | Tamsin Roe | He is two decks down. He sends up notes. [pause] I have not been to see him. He will ask me if I heard. | `answered` | 95 | 223 |
| `ch3_name_lost` | Tamsin Roe | Then he called again, and I told you we had been here before. [pause] I did not tell you it was him. | not `answered` | 92 | 315 |
| `ch2_two_voices` | Cantor Oriel | [whispers] There were two of us, once, who were allowed to speak. One night the other one called for help. [pause] We let go of the rope. It was very quietly done. | all, turn after The Still | 144 | 459 |
| `ch2_drawing_guild` | Mother Tallow | You want to know who sold it to them. We did. Nine times, to nine peoples. [pause] After the third, we knew what it did. [short pause] Nobody asked. | all, The Choir's Copy, after Oriel | 126 | 585 |
| `ch3_signal` | Josip Halloran | It came out of the sky in 2274. I was building the thing, and I asked who drew it. They made me foreman. [pause] I stopped asking. | all, after `ch3_record_two` | 122 | 707 |
| `ch2_dace_cover` | Dace Vukovic | Off you go, church. I'm lighting every torch I've got. [laughs] Let it come and look at me for a change. | not `cinder_abandoned` | 95 | 802 |
| `ch4_broker_ines` | Ines Perrault | This is where you were, that night. Then you heard us. [pause] Tell me where you want the boat. | Broker, she joins | 87 | 889 |
| `ch2_key` | Bao Lindqvist | [quietly] I pressed the key, Commander. Once. So she would know there was somebody. [pause] That was when she stopped. | `stayed_silent` | 100 | 989 |
| `ch3_ines_after` | Ines Perrault | [quietly] Four minutes. [pause] We had six days. | `answered` and Put them out | 30 | 1,019 |
| `ch4_tallow_boy` | Mother Tallow | [softly] He was nineteen. [pause] It is in the price. | Broker, `rival_silenced` with `rival_guild` or `rival_alone` | 36 | 1,055 |
| `ch2_words` | Mother Tallow | Your words were delivered, Vesper. [pause] We do not say to whom. | `guild_warned` | 57 | 1,112 |

With the films' 1,025 that is **2,137 of 6,500**. I have not spent the rest. More lines would make these ones quieter.

Direction that matters:

- `ch3_name_ship` is a confession given as a report. No tremor. The pause is where she decides to say the last sentence.
- `ch2_two_voices` is not sorry. Oriel is proud of how quietly it was done.
- `ch2_drawing_guild` is said in the voice that sells you fuel.
- `ch2_dace_cover` is the happiest line in the game.

### Checked on every branch

- **Dace's torches.** Heard as you leave Chapter 2, whether you go or run out of time, unless you abandoned him. It is true if you refused him, and better: he said he would remember, and he helps you anyway. The boat he lost appears once, in Roe's list note.
- **The nine sales.** She sold the drawing to the Choir, among others. She did not sell it to Earth. Earth's came out of the sky (`ch3_signal`), and nobody says who sent it.
- **The nineteen-year-old.** Said when the ship you put out was the Guild's, whether Tallow sent it or it came alone. "It is in the price" is true in both: 12 or 11 alloy.
- **Two Voices** comes at the earliest a turn after The Still, on all three choices there.
- **The Hunters.** Nothing new names, shows or explains them. The player learns only what the records already say: it comes for the light.

### What the build needs

Four small pieces of code, all in part 5: `FirstLine` (said before a people's joining line), `LossInstead` (a deck's loss text by branch), two more text arguments for `Harbour(...)`, and no voyage summary on a Chapter 4 loss. No rule, number, price or win condition changes.

Tests: exempt `film_` ids like `pro_`, and raise the seed limit in "every beat, choice, voice line" from 160 to 1200, because more lines on rare branches need more games to be found.

I applied all of this to a scratch copy and ran the whole suite. 78 of 79 tests pass: Chapter 1 replays exactly as before, every new Chapter 1 to 3 line is reached, all roads still reach their endings, and win rates are unchanged. The one failure is the Judas warning fault described in part 1, which the shifted random games now happen to meet (seed 23592). It needs its own fix. In 405 finished runs of Chapter 2 and 375 of Chapter 3 by computer players, no player missed Two Voices or The One Left Off. After that full run I changed five written texts only, and ran the word rules, Chapter 1, every road, and "everything is reached" again: 54 of 54 pass.

## 5. Old text and new text

Each block is one replacement in `Assets/Aetherdrift/Core/`. The old text occurs exactly once in its file. Apply them in order. The number is the change it belongs to where that is not plain.

Add every new voice line to the table in Script.cs, without its tags, and to `Story/voice-lines.csv`, with them. The four `end_*` and all `film_*` lines are in the csv already and must go into Script.cs too.

### ChapterOneContent.cs

OLD
```csharp
Ionised gas, thick enough to swallow a reactor's heat. The best cover in the Shallows.
```
NEW
```csharp
Thick enough to swallow a reactor's heat. Poor fuel. Halloran would not have come here for it.
```

OLD
```csharp
Lines = Says(Script.MargueriteCall, Script.MargueriteRoe),
```
NEW
```csharp
Lines = Says(Script.MargueriteCall, Script.MargueriteRoe),
                    Note = "Six years ago the boats off Earth were told to hide here, and sleep. Something woke this one the day you came in. Roe knew the name before it was said. On the last evening, the order not to answer was yours.",
```

OLD
```csharp
Her transmitter is off."
```
NEW
```csharp
Her transmitter is off. Roe reads the passenger list twice, and keeps it."
```

OLD
```csharp
Lines = Says(Script.MargueriteSilent, Script.MargueriteList),
```
NEW
```csharp
Lines = Says(Script.MargueriteSilent, Script.MargueriteList),
                    Note = "It takes her longer to write than a name should.",
```

OLD
```csharp
Nobody can tell you whether it arrived."
```
NEW
```csharp
Nobody can tell you whether it arrived. Roe has the channel kept open. She does not say why."
```

OLD
```csharp
Lines = Says(Script.Wall),
```
NEW
```csharp
Lines = Says(Script.Wall),
                    Note = "Halloran built the Lantern. Nine years of it. The crews were told the design was human.",
                    Notes = new List<TextDef> { new TextDef("The cutters have opened a way in, and nobody can stop looking.", If(Flags.CutDerelict)) },
```

OLD
```csharp
Her log ends: {ark_log} There is alloy left in her holds.
```
NEW
```csharp
Her log ends: {ark_log} Under it somebody has scratched: {ark_fate}. There is alloy left in her holds.
```

### ChapterTwoContent.cs

OLD
```csharp
Say("ch2_ines", If(Flags.Answered))),
```
NEW
```csharp
Say("ch2_ines", If(Flags.Answered)), Say("ch2_key", If(Flags.StayedSilent)), Say("ch2_words", If(Flags.GuildWarned))),
```

OLD
```csharp
            LostLine = Say("ch2_lost"),
```
NEW
```csharp
            LostLine = Say("ch2_lost"), ClockLine = Say("ch2_dace_cover", Not(Flags.CinderAbandoned)), CrossedLines = Of(Say("ch2_dace_cover", Not(Flags.CinderAbandoned))),
```

OLD
```csharp
It goes to the loudest place it can reach.", Choices
```
NEW
```csharp
It goes to the loudest place it can reach.",
                    Notes = Of(new TextDef("It is early. Whoever bought your berth said it out loud.", If(Flags.SharedCoordinates))), Choices
```

OLD
```csharp
There are no longer three peoples who could ever stand together with you. One way for this to end is closed: the Broker's.
```
NEW
```csharp
There are no longer three peoples who would ever stand with you. One way for this to end is closed: the Broker's, who would have spoken for all of them.
```

OLD
```csharp
Notes = Of(new TextDef("Nobody speaks on the Kiln's channel.
```
NEW
```csharp
Notes = Of(new TextDef("The Lantern, that is. Everybody in the dark saw it lit.", Not(Flags.CinderAbandoned)),
                        new TextDef("Halloran built it from a sheet like this one.", Not(Flags.KeptDrawing, Flags.BurnedDrawing)),
                        new TextDef("Nobody speaks on the Kiln's channel.
```

OLD
```csharp
Lines = Of(Say("ch2_drawing_choir")), Choices
```
NEW
```csharp
Lines = Of(Say("ch2_drawing_choir"), Say("ch2_drawing_guild")), Choices
```

OLD
```csharp
                new ChapterEventDef
                {
                    Id = FoldEvent
```
NEW
```csharp
                new ChapterEventDef
                {
                    Id = VoicesEvent, Title = "The Other Voice", MinTurn = 5, AfterEventId = StillEvent, FocusNodeId = Still, Lines = Of(Say("ch2_two_voices")), Choices = Continue()
                },
                new ChapterEventDef
                {
                    Id = FoldEvent
```

OLD
```csharp
StillEvent = "still_vigil",
```
NEW
```csharp
StillEvent = "still_vigil", VoicesEvent = "two_voices",
```

OLD
```csharp
Note = "It also makes one great thing cheaper, later."
```
NEW
```csharp
Note = "It also makes one great thing cheaper, later. The sleeping berths have a year left in them."
```

OLD
```csharp
it is time to go. She will reach the Rim poor.
```
NEW
```csharp
it is time to go and ask where the drawing came from. She will reach the Rim poor.
```

### ChapterThreeContent.cs

OLD
```csharp
Twelve turns in the light is enough. The Vesper turns for home with what she has.
```
NEW
```csharp
Twelve turns in the light is enough. On every wall the far docks went quiet first, and nobody turned the light off. The same light is still on, at home. The Vesper turns towards it with what she has.
```

OLD
```csharp
Note = "Halloran takes notes. The great work will cost 3 alloy less.",
```
NEW
```csharp
Note = "Halloran copies it down. What he builds next will cost 3 alloy less.",
                    Notes = Of(new TextDef("The crews learned this in the green wreck.", If(Flags.BoardedDerelict)), new TextDef("Nobody aboard has walked inside one before.", If(Flags.CutDerelict))),
```

OLD
```csharp
Lines = Of(Say("ch3_record_two")),
```
NEW
```csharp
Lines = Of(Say("ch3_record_two"), Say("ch3_signal")),
```

OLD
```csharp
Halloran lays Dace's drawing against the wall. It fits.
```
NEW
```csharp
Halloran lays Dace's drawing against the wall. Line for line.
```

OLD
```csharp
Halloran lays the copy from the Kiln against the wall. It fits. He folds it up again and says nothing.", If(Flags.CinderAbandoned).But(Flags.KeptDrawing, Flags.BurnedDrawing))
```
NEW
```csharp
Halloran lays the copy from the Kiln against the wall. Line for line. He folds it up again and says nothing.", If(Flags.CinderAbandoned).But(Flags.KeptDrawing, Flags.BurnedDrawing)),
                        new TextDef("The copy from the Kiln has the lines, but no edges to fit. The panel you destroyed had them.", If(Flags.BurnedDrawing))
```

OLD
```csharp
Say("ch3_threat_cinder"), ""),
```
NEW
```csharp
Say("ch3_threat_cinder"), "It is Dace's own boat. There is nobody else left to send."),
```

OLD
```csharp
A Scavenger cutter, one you turned away at the Kiln. They want the share you refused, or they read out where you are sitting.
```
NEW
```csharp
A Scavenger cutter. Dace has not sent them. They want the share you refused, or they read out where you are sitting.
```

OLD
```csharp
Notes = Of(new TextDef("The Marguerite is on it too, in newer ink.", If(Flags.StayedSilent))),
```
NEW
```csharp
Notes = Of(new TextDef("The boat Dace lost, covering you, is on it now.", Not(Flags.CinderAbandoned)), new TextDef("The Marguerite is on it too, in newer ink.", If(Flags.StayedSilent)), new TextDef("The Marguerite's passenger list is folded inside it.", If(Flags.Answered)),
                        new TextDef("There is a space left at the end.", If(Flags.GuildWarned))),
```

OLD
```csharp
                new ChapterEventDef
                {
                    Id = RoughCoreEvent
```
NEW
```csharp
                new ChapterEventDef
                {
                    Id = NameEvent, Title = "The One Left Off", MinTurn = 8, AfterEventId = ListEvent,
                    Lines = Of(Say("ch3_name_ship"), Say("ch3_name_found", If(Flags.Answered)), Say("ch3_name_lost", Not(Flags.Answered))), Choices = Continue()
                },
                new ChapterEventDef
                {
                    Id = RoughCoreEvent
```

OLD
```csharp
ListEvent = "roes_list",
```
NEW
```csharp
ListEvent = "roes_list", NameEvent = "one_left_off",
```

OLD
```csharp
and it will be rough. She will come home louder.
```
NEW
```csharp
and it will be rough. It takes everything.
```

OLD
```csharp
Note = "Whatever you mean to do, it is done there.",
```
NEW
```csharp
Note = "Whatever you mean to do, it is done there. Here and at home, everyone was put out, and the note was left playing.",
```

OLD
```csharp
Lines = Of(Say("ch3_threat_silenced")),
```
NEW
```csharp
Lines = Of(Say("ch3_threat_silenced"), Say("ch3_ines_after", If(Flags.Answered))),
```

OLD
```csharp
Lines = Of(Say("ch3_threat_faced")) })
```
NEW
```csharp
Lines = Of(Say("ch3_threat_faced")), ResultText = "Eleven hulls say nothing. The dark hull counts its witnesses, and goes." })
```

### Definitions.cs

OLD
```csharp
        public LineDef JoinLine = new LineDef();
```
NEW
```csharp
        /// <summary>Said before JoinLine, when its condition holds.</summary>
        public LineDef FirstLine = new LineDef();
        public LineDef JoinLine = new LineDef();
```

OLD
```csharp
        public string Loss = "";
```
NEW
```csharp
        public string Loss = "";
        /// <summary>Said instead of Loss when its condition holds. Empty for never.</summary>
        public TextDef LossInstead = new TextDef();
```

### LastChapter.cs

OLD
```csharp
                    G.Say(p.JoinLine);
```
NEW
```csharp
                    G.Say(p.FirstLine);
                    G.Say(p.JoinLine);
```

OLD
```csharp
{d.Loss}"
```
NEW
```csharp
{(d.LossInstead.Text != "" && G.Holds(d.LossInstead.When) ? d.LossInstead.Text : d.Loss)}"
```

### GameStateManager.cs

OLD
```csharp
Summary = EndingSummary,
```
NEW
```csharp
Summary = lost && Finale != null ? "" : EndingSummary,
```

### ChapterFourContent.cs

OLD
```csharp
string rule, Balance balance, FinaleDef finale)
```
NEW
```csharp
string why, string rule, string lost, Balance balance, FinaleDef finale)
```

OLD
```csharp
LostText = "The Harbour is quiet again. The Lantern is still humming.",
```
NEW
```csharp
LostText = lost,
```

OLD
```csharp
"Five dark hulls, and none of them showing you a window."
```
NEW
```csharp
"The same dark hulls, and none of them showing you a window."
```

OLD
```csharp
"Nine boats, all of them too warm. They came to see Earth."
```
NEW
```csharp
"Small boats, all of them too warm. They came to see Earth."
```

OLD
```csharp
Say("ch4_hum")), Choices = Continue()
```
NEW
```csharp
Say("ch4_hum")), Note = "It was your chair, and it was your order. " + why, Choices = Continue()
```

OLD
```csharp
new TextDef("The Marguerite is on the list.",
```
NEW
```csharp
new TextDef("The Marguerite called twice.",
```

OLD
```csharp
new TextDef("Nobody ever learned whether the Marguerite was warned.",
```
NEW
```csharp
new TextDef("The Marguerite was warned. She has not called again.",
```

OLD
```csharp
new TextDef("Forty people off the Marguerite saw it with you.", If(Flags.Answered))
```
NEW
```csharp
new TextDef("The forty off the Marguerite are still with you.", If(Flags.Answered).But("dark_deck_chapel"))
```

OLD
```csharp
all.Add(Say("end_burned", If(Flags.ListBurned)));
```
NEW
```csharp
all.Add(Say("end_burned", If(Flags.ListBurned)));
            // Her brother's ship. After a betrayal there is nothing kind to say.
            all.Add(Say("end_found", If(Flags.Answered).But("dark_deck_chapel", "betrayed_guild", "betrayed_cinder", "betrayed_choir"))); all.Add(Say("end_chapel", If(Flags.Answered, "dark_deck_chapel")));
            all.Add(Say("end_twice", If(Flags.StayedSilent))); all.Add(Say("end_open", If(Flags.GuildWarned)));
```

OLD
```csharp
EndingId.Ghost, Flags.CoreGhost,
```
NEW
```csharp
EndingId.Ghost, Flags.CoreGhost,
                "The berths will not last the year. If eleven thousand people are to wake, it must be where nothing can hear them, and the Lantern is calling to everything.",
```

OLD
```csharp
The hum climbs each turn, and at 4 it brings a probe.",
```
NEW
```csharp
The hum climbs each turn, and at 4 it brings a probe. It is a harbour light, and a ship has come in.",
                "The Harbour is quiet again. The Lantern is still humming.",
```

OLD
```csharp
EndingId.Apex, Flags.CoreApex,
```
NEW
```csharp
EndingId.Apex, Flags.CoreApex,
                "It always comes for the light. You have told the others in the Harbour what you mean to do. None of them has moved.",
```

OLD
```csharp
If the Lantern goes out, it is over.",
```
NEW
```csharp
If the Lantern goes out, it is over.",
                "The Harbour is quiet again. There is no light over it now.",
```

OLD
```csharp
EndingId.Broker, Flags.CoreBroker,
```
NEW
```csharp
EndingId.Broker, Flags.CoreBroker,
                "It always comes to the note. If it can walk through here and find nobody, it can be done anywhere.",
```

OLD
```csharp
You can survive one gap, not two.",
```
NEW
```csharp
You can survive one gap, not two.",
                "The Harbour is quiet again, all the way across.",
```

OLD
```csharp
EndingId.Judas, Flags.CoreJudas,
```
NEW
```csharp
EndingId.Judas, Flags.CoreJudas,
                "It always comes for the light. The heart of the Lantern is small, and a light can be carried.",
```

OLD
```csharp
If their suspicion reaches 100, they will know.",
```
NEW
```csharp
If their suspicion reaches 100, they will know.",
                "The Harbour is quiet again. Nobody there will ever say your name.",
```

OLD
```csharp
d.CrossedText = "The last low note stops. Eleven thousand people are awake, and nobody can hear them. The Vesper leaves. The stars behind her do not change.";
```
NEW
```csharp
d.CrossedText = "The last low note stops. Eleven thousand people are awake, and nothing can hear them. It passes over the Vesper, and goes on. She leaves, and the stars behind her stay lit.";
            d.SummaryLines.Insert(0, new TextDef("You let her finish the song. They still sing it, very quietly.", If("now_song")));
            d.SummaryLines.Insert(1, new TextDef("The child on the third deck has not made a sound since.", If("now_no_song")));
```

OLD
```csharp
Loss = "Forty people went in there to wait." })
```
NEW
```csharp
Loss = "Sixty of the watch went in there to wait.", LossInstead = new TextDef("The forty off the Marguerite are in there.", If(Flags.Answered)) })
```

OLD
```csharp
"The fore ward did not wake."
```
NEW
```csharp
"The two thousand in the fore ward did not wake."
```

OLD
```csharp
"The aft ward did not wake."
```
NEW
```csharp
"The three thousand in the aft ward did not wake."
```

OLD
```csharp
new TextDef("Every sleeper lived.", Not("dark_deck_fore_ward", "dark_deck_aft_ward")));
```
NEW
```csharp
new TextDef("Every sleeper lived.", Not("dark_deck_fore_ward", "dark_deck_aft_ward")));
            d.SummaryLines.Insert(3, new TextDef("The forty off the Marguerite were in the chapel.", If(Flags.Answered, "dark_deck_chapel")));
            d.SummaryLines.Insert(4, new TextDef("Sixty of the watch were in the chapel.", If("dark_deck_chapel").But(Flags.Answered)));
```

OLD
```csharp
Forty people, one small boat, and a pilot who still owes you.
```
NEW
```csharp
Forty people, one small boat, and a pilot who has stopped thanking you.
```

OLD
```csharp
Two captains in the mesh have found out
```
NEW
```csharp
Two captains in the Harbour have found out
```

OLD
```csharp
The first town in six years puts a light in a window.
```
NEW
```csharp
Afterwards they tie up hull to hull. It is the first town in six years.
```

OLD
```csharp
Signal = "suspect:-10", ResultText
```
NEW
```csharp
Signal = "suspect:-10", SetFlag = "now_waved", ResultText
```

OLD
```csharp
Say("ch4_judas_call_o", If("betrayed_choir")), Say("ch4_judas_win"));
```
NEW
```csharp
Say("ch4_judas_call_o", If("betrayed_choir")), Say("film_judas_ines", If(Flags.Answered)), Say("ch4_judas_win"));
```

OLD
```csharp
The Vesper hears all of it.";
```
NEW
```csharp
The Vesper hears all of it.";
            d.SummaryLines.Insert(0, new TextDef("The Guild had carried your words, once.", If("betrayed_guild", Flags.GuildWarned)));
            d.SummaryLines.Insert(1, new TextDef("You had saved thirty of them, once.", If("betrayed_cinder", Flags.CinderSaved)));
            d.SummaryLines.Insert(2, new TextDef("They had come to stand beside you, once.", If("betrayed_choir", Flags.RivalFaced)));
            d.SummaryLines.Insert(3, new TextDef("Somebody at a window waved, and you waved back.", If("now_waved")));
            d.SummaryLines.Add(new TextDef("Roe has still not gone down to see her brother.", If(Flags.Answered)));
```

OLD
```csharp
"For the ship you put out."
```
NEW
```csharp
"For the ship you put out. First you tell her."
```

OLD
```csharp
"He was still one of theirs."
```
NEW
```csharp
"He was one of theirs. First you tell them."
```

OLD
```csharp
"For the boat you put out."
```
NEW
```csharp
"For the boat you put out. First you tell him."
```

OLD
```csharp
                Price(new Condition(), 4, 0, "A drink
```
NEW
```csharp
                Price(If(Flags.CinderTaught), 4, 0, "They still do it your way. Lights off, pumps off."),
                Price(new Condition(), 4, 0, "A drink
```

OLD
```csharp
JoinLine = Say("ch4_broker_tallow"),
```
NEW
```csharp
FirstLine = Say("ch4_tallow_boy", new Condition { All = new List<string> { Flags.RivalSilenced }, Any = new List<string> { Flags.RivalGuild, Flags.RivalAlone } }), JoinLine = Say("ch4_broker_tallow"),
```

OLD
```csharp
Here = If(Flags.Answered), Rest = 2,
```
NEW
```csharp
Here = If(Flags.Answered), JoinLine = Say("ch4_broker_ines"), Rest = 2,
```

