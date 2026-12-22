using System;
using System.Collections.Generic;
using System.Linq;

namespace Aetherdrift.Core
{
    /// <summary>
    /// Every recorded line, word for word from Story/voice-lines.csv with the delivery tags removed.
    /// The tests fail if the two ever differ.
    /// </summary>
    public static class Script
    {
        public const string Roe = "Tamsin Roe", Halloran = "Josip Halloran", Bao = "Bao Lindqvist", Tallow = "Mother Tallow",
            Perrault = "Ines Perrault", Vukovic = "Dace Vukovic", Oriel = "Cantor Oriel";

        static readonly string[,] Table =
        {
            { "pro_01", Roe, "In 2291 we lit the Lantern. One voice, loud enough for every star to hear. It said: we are here." },
            { "pro_02", Roe, "For eleven years, nothing answered." },
            { "pro_03", Roe, "Then Triton stopped calling. Then Titan. Then Ceres. No wreckage. No distress. Only the quiet, moving inward." },
            { "pro_04", Roe, "On the last evening, the stars went out. Not all of them. Only the ones behind it." },
            { "pro_05", Roe, "The Vesper was behind the Moon, with her reactor cold. That is the only reason I can tell you this." },
            { "pro_06", Roe, "It made no sound." },
            { "pro_07", Roe, "They called for us. All night, they called. We did not answer." },
            { "pro_08", Roe, "There are eleven thousand of us, asleep below. And there is one rule. Stay quiet." },
            { "ch1_open", Roe, "Commander. Fuel for days, not weeks. There is a wreck ahead, and gas we can hide in. Fill the holds, and do it quietly." },
            { "ch1_hum", Bao, "Commander? The wreck is humming. One note, very low. There is no power in it. I checked twice." },
            { "ch1_hum_board", Halloran, "Lamps off, gloves on. If it hums, we do not hum back." },
            { "ch1_hum_cut", Halloran, "Good. I would sooner cut from outside than knock." },
            { "ch1_hot", Halloran, "She is running hot, Commander. You will feel that in the hull. So will anyone else." },
            { "ch1_guild", Tallow, "You are quiet, Vesper. We like quiet. Tell us where you sleep, and our prices become kind." },
            { "ch1_guild_share", Tallow, "Sleep well, Vesper." },
            { "ch1_guild_spoof", Tallow, "Ah. We will remember your voice." },
            { "ch1_sweep_warn", Bao, "The dust ahead is moving the wrong way. Something is listening." },
            { "ch1_sweep_active", Roe, "Nobody move. Nobody speak." },
            { "ch1_sweep_pass", Bao, "It is gone. I think it is gone." },
            { "ch1_sold", Roe, "It knew where to look. The Guild sold us." },
            { "ch1_wall", Halloran, "There is a drawing cut into the wall in here. It is the Lantern, Commander. Our Lantern. It is older than our cities." },
            { "ch1_marg_call", Perrault, "Any ship. Any ship. This is the Marguerite, out of Earth. Forty aboard. We have been calling for six days. Please. Somebody." },
            { "ch1_marg_roe", Roe, "They are in the open, and they are getting louder. Commander. We have been here before." },
            { "ch1_marg_answer", Perrault, "Oh. Oh, thank you. We see you. We are coming in." },
            { "ch1_marg_silent", Perrault, "Any ship. This is the Marguerite. We are still here. We are still" },
            { "ch1_marg_list", Roe, "I will add them to the list." },
            { "ch1_marg_guild", Tallow, "We will carry your words. We do not promise that anyone hears them." },
            { "ch1_cross", Roe, "The holds are full. Beyond the Shallows there is amber light. They will hear us leave. Let them find nothing." },
            { "ch1_lost", Roe, "We were loud. Only for a moment." },
            { "ch1_dark", Roe, "Ten turns, and nothing found us. It is not peace. But it will do." },
            { "ch2_open", Roe, "Amber light, and other people's lamps in it. I count nineteen ships, Commander. I would have preferred none." },
            { "ch2_open_poor", Roe, "We came through on fumes. There are nineteen ships in here, and any one of them can hear our stomachs." },
            { "ch2_kiln", Vukovic, "Look at you! Big black church, creeping in like you owe someone money. Every wreck in this cloud is mine. What do I get?" },
            { "ch2_kiln_paid", Vukovic, "See? Civilised. Mind the hot bits." },
            { "ch2_kiln_partner", Vukovic, "Now you're talking. Cut fast, cut loud, and be gone by supper." },
            { "ch2_kiln_refuse", Vukovic, "All right. All right. I'll remember that when you're hungry." },
            { "ch2_debt", Tallow, "Good evening, Vesper. You have a map of ours. We are not angry. We have a figure." },
            { "ch2_debt_paid", Tallow, "Then we are friends again. It is so much cheaper." },
            { "ch2_debt_open", Tallow, "As you like. A debt is patient. So are we." },
            { "ch2_still", Oriel, "We are the Quiet Choir. I am the one who is allowed to speak. Will you keep one night with us, and make no sound at all?" },
            { "ch2_still_kept", Oriel, "There. Did you hear it? Nothing. It is so rare." },
            { "ch2_still_shelter", Oriel, "Stay, then. Only step softly." },
            { "ch2_still_decline", Oriel, "We will be silent for you, all the same." },
            { "ch2_fold", Halloran, "I can hide a refinery in that fold. She will feed us every day. But a stove is a stove, Commander. Somebody can always smell it." },
            { "ch2_walk", Bao, "It is not passing this time. It is stopping. It goes to one place, and it listens, and then it goes to the next." },
            { "ch2_dace_call", Vukovic, "Any ship. Any ship. I've two crews out in the open and they can't get cold in time. I'm not joking now." },
            { "ch2_dace_saved", Vukovic, "You daft, beautiful church. You turned its head. I owe you thirty lives." },
            { "ch2_dace_taught", Vukovic, "Lights off. Pumps off. Hold your breath, the lot of you. It's going. It's going past." },
            { "ch2_dace_gone", Roe, "Two lights went out at the Kiln. I have asked Bao for their names." },
            { "ch2_drawing_dace", Vukovic, "Pulled this out of a wreck, years back. Thought it was pretty. Then I saw yours. Everyone who builds this thing is dead, aren't they?" },
            { "ch2_drawing_choir", Oriel, "We had that drawing once. We were going to build it. Then we heard what happened to the people who had finished." },
            { "ch2_drawing_keep", Halloran, "It is the same hand, Commander. Line for line. Somebody has been leaving this about." },
            { "ch2_drawing_burn", Halloran, "I burned ours, and I can still draw it with my eyes shut. It is the same." },
            { "ch2_bench", Halloran, "I have one bench and the alloy for one good idea. Quieter, stronger, friendlier, or crueller. You choose. I will build it." },
            { "ch2_ines", Perrault, "The Marguerite still flies, and I still owe you. Tell me where to look." },
            { "ch2_cross", Roe, "The drawing came from somewhere. Out past the amber there is a rim, and hardly any cloud on it. We could go and ask." },
            { "ch2_lost", Roe, "It stopped beside us, and it listened. That was all." },
            { "ch3_open", Roe, "There is almost nothing here to hide in. One dead star, and what they built around it. Nobody has spoken for an hour." },
            { "ch3_shadow", Halloran, "No gas. But those arcs throw a shadow you could lose a city in. Stay in the dark of them, and move when it moves." },
            { "ch3_record_one", Bao, "The walls are cut like a record. If I run a needle along them I can hear it. It is numbers. They were counting ships. Millions of ships." },
            { "ch3_record_two", Bao, "It was a harbour light. That is all the Lantern is. It says, come and trade, we are open. We got a shop sign, Commander. And we built it." },
            { "ch3_record_three", Bao, "This is the last one. The far docks go quiet. Then the nearer ones. They keep asking what is wrong with the far docks." },
            { "ch3_record_three_b", Roe, "Nobody turned the light off. Nobody thought it was the light." },
            { "ch3_proof", Halloran, "The drawing we kept fits this wall like a key. There is no doubt left in it, I am sorry to say." },
            { "ch3_noproof", Halloran, "I cannot prove it. I burned the proof. But I would swear to it on the reactor." },
            { "ch3_threat_guild", Tallow, "We know where you are, Vesper, and so could anyone. It is only a matter of price. It always was." },
            { "ch3_threat_cinder", Vukovic, "You left my people out there. So here's how it goes. You pay, or I open every channel I've got and I read out where you're sitting." },
            { "ch3_threat_paid", Roe, "They have taken it and gone. They will be back. People who are paid always are." },
            { "ch3_threat_silenced", Roe, "It took four minutes. They did not have time to call. I have added them to the list. I did not know which column." },
            { "ch3_threat_faced", Oriel, "We have come to stand beside you. We will not fight. We will only be here, and be seen to be here." },
            { "ch3_ines", Perrault, "Commander, those are people. I was people, on the other end of a radio. Please." },
            { "ch3_list", Roe, "Two hundred and fourteen ships called us that night. I wrote down two hundred and thirteen. The other one was my brother's." },
            { "ch3_list_read", Roe, "Then I will read them. Slowly. The Adelaide. The Anna Maria. The Bright Hour." },
            { "ch3_list_kept", Roe, "No. You are right. It is not finished yet." },
            { "ch3_list_burned", Roe, "It burns like any other paper." },
            { "ch3_core", Halloran, "I have opened her spine for you, Commander. Whatever goes in there, she will be that ship for the rest of her life." },
            { "ch3_home", Bao, "Every record ends on the same note. I know that note. It is still playing. It is playing at home." },
            { "ch3_lost", Roe, "We stood in the light too long." },
            { "ch4_open", Roe, "Behind the Moon. This is where we waited, that night. Same shadow. Same chair." },
            { "ch4_hum", Bao, "There it is. The Lantern. It is broken in half, and it is still saying hello." },
            { "ch4_ghost_wake", Roe, "Eleven thousand people are going to wake up. Tell them gently. And tell them to whisper." },
            { "ch4_ghost_win", Bao, "The note has stopped. I can't hear us. Commander, I can't hear us at all." },
            { "ch4_apex_light", Halloran, "Lighting it a second time. God forgive me. Array is charging. Keep her loud, and keep her whole." },
            { "ch4_apex_deck", Roe, "We have lost the lights on another deck. They are not coming back on. Hold." },
            { "ch4_apex_win", Bao, "It has stopped. It was right on top of us, and it just stopped. The stars are back." },
            { "ch4_broker_tallow", Tallow, "A mesh. Everyone keeping everyone's secret. It is terrible business. We will take it." },
            { "ch4_broker_dace", Vukovic, "You want me to be quiet? For other people? Go on, then. For you." },
            { "ch4_broker_oriel", Oriel, "We have waited so long for somebody else to be silent with." },
            { "ch4_broker_win", Roe, "It walked through the middle of us and found nothing there. Somebody has put a lamp in a window. I am going to allow it." },
            { "ch4_judas_heart", Halloran, "It is a small thing, the heart of it. You could carry it in both arms. Where do you want it?" },
            { "ch4_judas_tallow", Tallow, "You are close tonight, Vesper. Company is nice. We do not often have company." },
            { "ch4_judas_dace", Vukovic, "Come to share a drink, church? There's room. Budge up, we'll make room." },
            { "ch4_judas_oriel", Oriel, "You have come to sit with us. Thank you. We hoped you would." },
            { "ch4_judas_call_t", Tallow, "Vesper. Something here is making a noise. Vesper. We would pay. Any ship. Any ship." },
            { "ch4_judas_call_d", Vukovic, "Church? There's something switched on here and it isn't ours. Church, answer me. Any ship. Any ship." },
            { "ch4_judas_call_o", Oriel, "I am allowed to speak. Please. I am the one who is allowed to speak. Any ship." },
            { "ch4_judas_win", Roe, "They called for nine hours. We did not answer." },
            { "ch4_lost", Roe, "We came all the way home to be found." },
            { "end_read", Roe, "The names have been read. I do not need to carry the paper any more." },
            { "end_kept", Roe, "I still have the list. I expect I always will." },
            { "end_burned", Roe, "I burned the list. I can still say every name." },
            { "other_ark", Roe, "She is one of ours. Same yard, same keel. Somebody has cut away her name. They told us we were the only one." },
            { "end_found", Roe, "My brother asked if I heard him, that night. I told him yes. He moved over, and I sat down." },
            { "end_twice", Roe, "My brother called us twice. I heard him both times." },
            { "end_open", Roe, "There is one channel I will not let Bao close. My brother knows the number." },
            { "end_chapel", Roe, "My brother was in the chapel. I was the one who said hold." },
            { "film_ghost_1", Roe, "For six years it had gone on saying hello. Nobody had told it to stop." },
            { "film_ghost_2", Roe, "Eleven thousand people woke up in the dark, and were asked not to speak." },
            { "film_ghost_3", Halloran, "Nine years I was building it. Let me be the one who turns it off." },
            { "film_ghost_4", Roe, "It made no sound. Neither did we." },
            { "film_apex_1", Roe, "The first time we lit it, we were asking. The second time, we were not." },
            { "film_apex_2", Roe, "We put out deck after deck to keep it burning. I know who was on them." },
            { "film_broker_1", Roe, "There was not one captain in that harbour who trusted another." },
            { "film_broker_2", Roe, "So we told each other where we were. That is all it was." },
            { "film_broker_dark_t", Tallow, "We are dark." },
            { "film_broker_dark_d", Vukovic, "Right. We're dark." },
            { "film_broker_dark_o", Oriel, "We were always dark." },
            { "film_broker_dark_i", Perrault, "Lamp's out. We're dark." },
            { "film_broker_here_t", Tallow, "Still here, Vesper." },
            { "film_broker_here_d", Vukovic, "Still here, church." },
            { "film_broker_here_o", Oriel, "Still here." },
            { "film_broker_here_i", Perrault, "We are still here." },
            { "film_judas_1", Roe, "They had made room for us." },
            { "film_judas_2", Roe, "It wakes slowly. It gives you time to be somewhere else." },
            { "film_judas_ines", Perrault, "That is what we sounded like." },
            { "ch3_name_ship", Roe, "It was the Marguerite. The boats were told to hide in the Shallows. I set our course, Commander. I told you it was for the fuel." },
            { "ch3_name_found", Roe, "He is two decks down. He sends up notes. I have not been to see him. He will ask me if I heard." },
            { "ch3_name_lost", Roe, "Then he called again, and I told you we had been here before. I did not tell you it was him." },
            { "ch2_two_voices", Oriel, "There were two of us, once, who were allowed to speak. One night the other one called for help. We let go of the rope. It was very quietly done." },
            { "ch2_drawing_guild", Tallow, "You want to know who sold it to them. We did. Nine times, to nine peoples. After the third, we knew what it did. Nobody asked." },
            { "ch3_signal", Halloran, "It came out of the sky in 2274. I was building the thing, and I asked who drew it. They made me foreman. I stopped asking." },
            { "ch2_dace_cover", Vukovic, "Off you go, church. I'm lighting every torch I've got. Let it come and look at me for a change." },
            { "ch4_broker_ines", Perrault, "This is where you were, that night. Then you heard us. Tell me where you want the boat." },
            { "ch2_key", Bao, "I pressed the key, Commander. Once. So she would know there was somebody. That was when she stopped." },
            { "ch3_ines_after", Perrault, "Four minutes. We had six days." },
            { "ch4_tallow_boy", Tallow, "He was nineteen. It is in the price." },
            { "ch2_words", Tallow, "Your words were delivered, Vesper. We do not say to whom." },
        };

        static readonly Dictionary<string, int> Rows = Enumerable.Range(0, Table.GetLength(0)).ToDictionary(i => Table[i, 0]);

        /// <summary>A fresh copy of one line, so content can put a condition on it.</summary>
        public static LineDef Say(string voiceId)
        {
            if (!Rows.TryGetValue(voiceId, out int i)) throw new ArgumentException("No such line: " + voiceId);
            return new LineDef(Table[i, 0], Table[i, 1], Table[i, 2]);
        }

        public static IEnumerable<string> Ids => Rows.Keys;

        /// <summary>The spoken lines of the intro film, in order. The film owns their timing.</summary>
        public static LineDef[] Prologue => Rows.Keys.Where(id => id.StartsWith("pro_", StringComparison.Ordinal)).Select(Say).ToArray();

        public static LineDef Open => Say("ch1_open");
        public static LineDef Hum => Say("ch1_hum");
        public static LineDef HumBoard => Say("ch1_hum_board");
        public static LineDef HumCut => Say("ch1_hum_cut");
        public static LineDef Hot => Say("ch1_hot");
        public static LineDef Guild => Say("ch1_guild");
        public static LineDef GuildShare => Say("ch1_guild_share");
        public static LineDef GuildSpoof => Say("ch1_guild_spoof");
        public static LineDef SweepWarn => Say("ch1_sweep_warn");
        public static LineDef SweepActive => Say("ch1_sweep_active");
        public static LineDef SweepPass => Say("ch1_sweep_pass");
        public static LineDef Sold => Say("ch1_sold");
        public static LineDef Wall => Say("ch1_wall");
        public static LineDef MargueriteCall => Say("ch1_marg_call");
        public static LineDef MargueriteRoe => Say("ch1_marg_roe");
        public static LineDef MargueriteAnswer => Say("ch1_marg_answer");
        /// <summary>Stops in the middle of a word. The missing full stop is deliberate.</summary>
        public static LineDef MargueriteSilent => Say("ch1_marg_silent");
        public static LineDef MargueriteList => Say("ch1_marg_list");
        public static LineDef MargueriteGuild => Say("ch1_marg_guild");
        public static LineDef Cross => Say("ch1_cross");
        public static LineDef Lost => Say("ch1_lost");
        public static LineDef Dark => Say("ch1_dark");

        public static string Role(string speaker) => speaker switch
        {
            Roe => "First officer", Halloran => "Chief engineer", Bao => "Listener", Tallow => "The Whispering Guild", Perrault => "Pilot of the Marguerite",
            Vukovic => "The Cinder Scavengers", Oriel => "The Quiet Choir", _ => ""
        };
    }
}
