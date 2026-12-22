# Check of the endings

22 December 2026. Every word from the last order to the title screen, against what the player really did.

**How it was proved.** The test group "What an ending says" (`Tests/Core.Tests/StoryTests.cs`) plays Chapter 4 from all 1,458 roads through Chapters 1 to 3, for each ending that is open, with each fate of the list and of the Marguerite. It won 57,395 of 75,816 games. For each win it gathers the end card's lines and text and the film's lines, and holds each one to a written rule. It found 189 different things to hear and read: Ghost 18, Apex 63, Broker 18, Judas 90. For the Ghost and the Apex that is every one possible. A line without a rule fails the test, and so does a rule no ending uses. Three faults were put in on purpose, before the last widening of the test, and it caught all three.

A second test plays Chapters 1 to 3 and shows that nobody finishes without knowing about the Marguerite, the list and the brother.

**What the test does not cover.** It holds its own copy of how the film chooses its lines, compared by eye with `EndingPlayer.cs` and `ending-timing.csv`. The pictures were judged from the film code and the shot lists. No film was run or watched.

Verdicts: **true** on every road; **if** its condition holds, and the condition is in the code; **false** on some road as it was.

## Lines spoken

| Line | Claim about the past | What guarantees it | Verdict | Fix |
|---|---|---|---|---|
| `film_ghost_1` | The Lantern called for six years | Chapter 4's opening card, and Chapter 1 | true | none |
| `film_ghost_2` | Eleven thousand woke, and were asked to whisper | All five decks must wake; `ch4_ghost_wake` plays on the first; no text loses a sleeper earlier | true | none |
| `film_ghost_3` | Halloran built the Lantern, nine years | The line says it itself | true | none |
| `film_ghost_4`, `ch4_ghost_win` | The note stopped, and the ship is silent | Three turns at 0, then the order to stop it | true | none |
| `film_apex_1` | It has been lit twice | The light must be lit to win | true | none |
| `film_apex_2` | Several decks went dark, with people on them | Four or five decks are dark in every win, and only three of the six are empty | true | none |
| `ch4_apex_win` | It was on top of us, and stopped | Four waves of pressure | true | none |
| `film_broker_1` | No captain trusted another | Nothing | **false** | cut from the film |
| `film_broker_2` | We told each other where we were | At least three peoples joined | true | none |
| `film_broker_dark_*`, `here_*` | This fleet joined | `mesh_*` for that fleet | if | none |
| `ch4_broker_win` | It walked through and found nothing | See c | true after the fix | text of the gap log |
| `film_judas_1` | They made room for us | The heart is set down alongside, and the card with the table and the window has always been seen | true | none |
| `film_judas_2` | It wakes slowly | The Vesper is three lengths away | true | none |
| `ch4_judas_call_*` | This fleet was sold | `betrayed_*` | if | none |
| `film_judas_ines` | The Marguerite once called like this | `answered` | if | none |
| `ch4_judas_win` | They called for nine hours; no answer | Nothing else gives a time; the card says "a long time" | true | none |
| `end_read`, `end_kept`, `end_burned` | What was done with the list | One of three flags, always set in Chapter 3 | if | none |
| `end_found` | The brother is aboard, and she has now told him | `answered`, chapel lit, nobody betrayed | if | none |
| `end_chapel` | He was in the chapel, and she said hold | `answered` and chapel dark; the chapel is never the first deck to go, and she says hold at the first | if | none |
| `end_twice` | He called twice | `stayed_silent` | if | none |
| `end_open` | He may still call | `guild_warned` | if | none |

## Text on the end card

| Text | What guarantees it | Verdict | Fix |
|---|---|---|---|
| Ghost, main text | The rules of the win | true | none |
| "They still sing it" / "has not made a sound since" | `now_song` / `now_no_song`; a deck was awake when the card came | **clashed** with the card's own answer, "The child does not" | now "After a while, so does the child." |
| Apex, main text | The rules of the win | true | none |
| Fore ward, aft ward, "Every sleeper lived" | `dark_deck_*`; no sleeper is lost earlier | if | none |
| Forty, or sixty, in the chapel | chapel dark, with or without `answered` | if | none |
| Broker, "Each fleet went quiet for the others, in turn" | A joined fleet need not be sent: 50 wins had one that never was | **false** | "They went quiet for one another, and the sweep went through without finding any of them." |
| Broker, "the first town in six years" | No text shows another | true | none |
| Judas, main text | The rules of the win | true | none |
| "carried your words", "saved thirty", "stand beside you", "waved" | The sold fleet and the matching flag | if | none |
| "Roe has still not gone down" | Judas and `answered`; `end_found` is never heard with it | if | none |
| "The Marguerite called twice." | `stayed_silent` | true, but `end_twice` says it again on the same card | "Nobody answered the Marguerite." |
| "was warned", "still with you" | `guild_warned`; `answered` with chapel lit | if | none |
| Ghost, lost: "The Lantern is still humming" | Only the winning order stops it | true | none |
| Apex, lost: "There is no light over it now" | Lost when the Lantern goes out, or when time runs out. It is said after the end, when the ship is gone too | true | none |
| Broker, lost: "quiet again, all the way across" | Too few came, or there were two gaps | true | none |
| Judas, lost: "Nobody there will ever say your name" | They saw what it was, or it woke with the ship too near. Either way the Harbour is quiet | true | none |
| Any loss | One line, `ch4_lost`, and no summary | true | none |

## The questions, a to k

- **a. `film_broker_1`: false.** It fails if the player saved Dace's thirty, kept the Choir's vigil, had the Choir stand beside them, or answered the Marguerite. That is 1,107 of the 1,215 roads where the Broker is open. Cut it. The next line, "So we told each other where we were", follows from the picture of lamps turned away from each other.
- **b. Three fleets: always.** The Broker is lost on turn 5 with fewer than three, so the padding in `Places` never runs in a real win. When all four joined, the Choir is seen and does not speak. Nothing says it stayed away.
- **c. One gap: the old text was false.** 4,681 of the Broker wins had a gap, and the log said only "nobody there is quiet". It now adds "It stops to listen. Then it goes on.", so nobody was found. On the second gap, which loses, the log is as it was.
- **d. Decks: true.** Four or five are always dark, and at least one had people on it. She says "Hold" as the first deck goes. The first card can only offer the fore ward, the signal deck or the reactor gallery, so she has always said it before the chapel goes dark.
- **e. Halloran and the ring: no clash.** "Leave it be" is about that turn; stopping the note is a later order. "Nobody goes near it" was too strong beside a film that shows crews there, and is now "Nobody touches it." No sleepers are lost before this ending.
- **f. "Nine years": true for everyone.** The Wall can be missed, but the line tells you all of it.
- **g. The list and the brother: true.** The card The One Left Off cannot be missed. There she tells of the ship she left off, and says she has not been to see him because he will ask if she heard. `end_found` is the answer to that. The names on the paper were read; hers was never on it. She can say it too, so `end_burned` stands.
- **h. The Judas: true.** The Scavengers cannot be sold if they were abandoned. If the rival was put out, that was one cutter; its people still have a fleet to sell, and the Harbour lists them. No line or picture counts the boats Dace lost. "Made room" fits all three, because the table by the window is seen whoever is sold. The Choir's model holds eleven hulls, as the text says.
- **i. Others in the Apex and the Ghost: no clash.** They have not moved, so they are not in the shot.
- **j. The Marguerite: right.** Ghost and Apex show her only if answered; with the chapel dark her lamp is out. The Broker shows her only if she joined. On 14 wins she was answered but never asked into the mesh: the card says her forty are still with you and the film does not show her boat. That is no clash, since in the Harbour she lies at her own mooring, away from the *Vesper*. The Judas looks back from the stern and never shows her.
- **k. A skipped film: not finished.** The card already holds every line both can say, once. The part that reads aloud only what was not heard is not yet in the game's screens.

## Changes the films need

1. Broker: remove the row `broker,voice,film_broker_1` from `Story/ending-timing.csv`, and build the Broker scene again. Leave the recording; nothing else uses it. **Until this is done the film still says it.**
2. Apex: two decks stay lit after the shot (`EndingApex.cs`, line 58). With five decks dark only one should. The film also puts out the same decks whatever the player chose, apart from the chapel. Pass in which decks are dark (`dark_deck_*`), and use those.
3. Broker: drop the padding in `EndingFacts.Places`. It hides a mistake and never helps.
4. End card: speak only the lines not in `EndingFilm.Heard`, and show them all as text.
5. Take the new Core files with the films. The copy in the film project is older than the merged game.

**To record again:** nothing.
