using System.Collections.Generic;
using static Aetherdrift.Core.Write;

namespace Aetherdrift.Core
{
    /// <summary>
    /// Chapter 4, "The Quiet or the Fire": four last chapters in one place. The centrepiece decides which is played.
    /// </summary>
    public static class ChapterFourContent
    {
        public const string Moon = "moons_shadow", Lantern = "lantern_wreck", GuildLamps = "harbour_guild", CinderLamps = "harbour_cinder", ChoirLamps = "harbour_choir", Sisters = "harbour_marguerite";
        public const string OpenEvent = "behind_the_moon", GoalEvent = "last_goal", SongEvent = "somebody_sings", NoteEvent = "note_climbs", QuarrelEvent = "old_quarrel", WaveEvent = "somebody_waves";

        public static List<ChapterDefinition> All() => Of(Ghost(), Apex(), Broker(), Judas());

        static ChapterDefinition Harbour(EndingId ending, string core, string why, string rule, string lost, Balance balance, FinaleDef finale)
        {
            finale.Ending = ending;
            return new ChapterDefinition
            {
                Id = "chapter_4_" + ending.ToString().ToLowerInvariant(), Number = 4, Title = "The Quiet or the Fire", When = If(core), Look = "harbour", Bed = "harbour_bed",
                StartNodeId = Moon, OwnOrdersOnly = true, ClockOut = Outcome.Lost, Balance = balance, Finale = finale,
                Voice = new SweepVoice { Active = Script.SweepActive, Pass = Script.SweepPass },
                LostLine = Say("ch4_lost"),
                LostTitle = "Extinguished", LostText = lost,
                Factions = Of(Peoples.Guild(), Peoples.Cinder(), Peoples.Choir(), Peoples.Marguerite()),
                Modules = Shipyard.All(),
                Nodes = Of(
                    new SectorNodeDef { Id = Moon, DisplayName = "The Moon's Shadow", ShortName = "Moon", Type = SectorType.Shelter, Position = new SimVector(-9f, 0.5f, 13f), StartsScanned = true,
                        Description = "Where the Vesper waited, that night. There is a piece missing from the Moon.", CamouflageBonus = 0.4f },
                    new SectorNodeDef { Id = Lantern, DisplayName = "The Lantern", ShortName = "Lantern", Type = SectorType.Derelict, Position = new SimVector(6f, 1.5f, 20f), StartsScanned = true,
                        Description = "Half a ring, broken, over what is left of Earth. It is still humming." },
                    new SectorNodeDef { Id = GuildLamps, DisplayName = "The Whispering Guild", ShortName = "Guild", Type = SectorType.Enclave, Position = new SimVector(-2f, 3.4f, 28f), StartsScanned = true,
                        Description = "The same dark hulls, and none of them showing you a window.", NoAnchor = "The Vesper stays behind the Moon." },
                    new SectorNodeDef { Id = CinderLamps, DisplayName = "The Cinder Scavengers", ShortName = "Scavengers", Type = SectorType.Enclave, Position = new SimVector(14f, -1f, 17f), StartsScanned = true,
                        Description = "Small boats, all of them too warm. They came to see Earth.", NoAnchor = "The Vesper stays behind the Moon.", LeavesWithFlag = Flags.CinderAbandoned },
                    new SectorNodeDef { Id = ChoirLamps, DisplayName = "The Quiet Choir", ShortName = "Choir", Type = SectorType.Enclave, Position = new SimVector(-14f, 2f, 22f), StartsScanned = true,
                        Description = "Eleven hulls on one rope. They have come to be near the dead.", NoAnchor = "The Vesper stays behind the Moon." }),
                Events = Of(
                    new ChapterEventDef { Id = OpenEvent, Title = "Behind the Moon", MinTurn = 1, FocusNodeId = Lantern, Lines = Of(Say("ch4_open"), Say("ch4_hum")), Note = "It was your chair, and it was your order. " + why, Choices = Continue() },
                    new ChapterEventDef { Id = GoalEvent, Title = finale.Goal.Length > 0 ? "What You Came to Do" : "", MinTurn = 1, When = new Condition(), Note = rule, Choices = Continue("Begin") }),
                SummaryLines = Of(
                    new TextDef("Nobody answered the Marguerite.", If(Flags.StayedSilent)),
                    new TextDef("The Marguerite was warned. She has not called again.", If(Flags.GuildWarned)),
                    new TextDef("The forty off the Marguerite are still with you.", If(Flags.Answered).But("dark_deck_chapel")))
            };
        }

        /// <summary>Roe's last word, which depends on what became of the list.</summary>
        static List<LineDef> Closing(params LineDef[] lines)
        {
            var all = Of(lines);
            all.Add(Say("end_read", If(Flags.NamesRead))); all.Add(Say("end_kept", If(Flags.ListKept))); all.Add(Say("end_burned", If(Flags.ListBurned)));
            // Her brother's ship. After a betrayal there is nothing kind to say.
            all.Add(Say("end_found", If(Flags.Answered).But("dark_deck_chapel", "betrayed_guild", "betrayed_cinder", "betrayed_choir"))); all.Add(Say("end_chapel", If(Flags.Answered, "dark_deck_chapel")));
            all.Add(Say("end_twice", If(Flags.StayedSilent))); all.Add(Say("end_open", If(Flags.GuildWarned)));
            return all;
        }

        static Balance Stores(int turns, int isotopes, int alloy, float signature = 20f) => new Balance
        {
            TurnsToSurvive = turns, SweepTurns = new List<int>(), StartingSignature = signature, SweepPing = 34f, LaterSweepPing = 0f, CrossingIsotopes = 0, CrossingAlloy = 0,
            StartingIsotopes = isotopes, IsotopeCap = isotopes + 6, PoorIsotopes = isotopes - 2, StartingAlloy = alloy, AlloyCap = alloy + 6, PoorAlloy = alloy - 2
        };

        static ChapterDefinition Ghost()
        {
            var d = Harbour(EndingId.Ghost, Flags.CoreGhost,
                "The berths will not last the year. If eleven thousand people are to wake, it must be where nothing can hear them, and the Lantern is calling to everything.",
                "Wake all five decks. Then end three turns running with the signature at 0, and stop the note. Every deck awake adds heat. The hum climbs each turn, and at 4 it brings a probe. It is a harbour light, and a ship has come in.",
                "The Harbour is quiet again. The Lantern is still humming.",
                Stores(9, 20, 10), new FinaleDef { Goal = "Wake everyone, hold the signature at 0 for three turns, then stop the Lantern's note.", MusicCue = "ending_ghost" });
            d.Balance.SweepPing = 90f;
            d.Events.Add(new ChapterEventDef
            {
                Id = SongEvent, Title = "Somebody Sings", MinTurn = 4, Note = "A woman on the third deck is singing to a child who has never been awake before. It carries through the hull.",
                Choices = Of(
                    new EventChoiceDef { Label = "Let her finish", Detail = "Signature {noise}.", NoiseDelta = 16, SetFlag = "now_song", ResultText = "It is a short song. Nobody on the deck moves until it is done." },
                    new EventChoiceDef { Label = "Ask her to stop", Detail = "One fewer action next turn. Somebody must go down.", NextTurnActionDelta = -1, SetFlag = "now_no_song", ResultText = "She stops at once. After a while, so does the child." })
            });
            d.Events.Add(new ChapterEventDef
            {
                Id = NoteEvent, Title = "The Note Climbs", When = If("now_held"), FocusNodeId = Lantern, Note = "The Lantern's note is rising, as if it has noticed nobody is answering. Halloran could cut the ring where it hums. It will ring once when he does.",
                Choices = Of(
                    new EventChoiceDef { Label = "Cut it", Detail = "Signature {noise}. The hum falls to nothing.", NoiseDelta = 36, Signal = "hum:-9", ResultText = "One long sound, and then less than there was." },
                    new EventChoiceDef { Label = "Leave it be", Detail = "The hum climbs by 2.", Signal = "hum:2", ResultText = "Nobody touches it." })
            });
            d.CrossedLines = Closing(Say("ch4_ghost_win"));
            d.CrossedTitle = "The Ghost";
            d.CrossedText = "The last low note stops. Eleven thousand people are awake, and nothing can hear them. It passes over the Vesper, and goes on. She leaves, and the stars behind her stay lit.";
            d.SummaryLines.Insert(0, new TextDef("You let her finish the song. They still sing it, very quietly.", If("now_song")));
            d.SummaryLines.Insert(1, new TextDef("The child on the third deck has not made a sound since.", If("now_no_song")));
            return d;
        }

        static ChapterDefinition Apex()
        {
            var b = Stores(9, 22, 20);
            b.BaseDecay = b.CamouflageDecay = b.RestDecay = 0f; b.StarvedNoise = -20f;
            var d = Harbour(EndingId.Apex, Flags.CoreApex,
                "It always comes for the light. You have told the others in the Harbour what you mean to do. None of them has moved.",
                "Light the Lantern, then end four turns at signature 100 while the Array charges. Each turn a greater pressure takes from both the signature and the Lantern. If the Lantern goes out, it is over.",
                "The Harbour is quiet again. There is no light over it now.",
                b, new FinaleDef
                {
                    Goal = "Light the Lantern, and be at signature 100 at the end of four turns while the Array charges.", MusicCue = "ending_apex",
                    Decks = Of(
                        new DeckDef { Id = "deck_workshops", Name = "The workshops", Loss = "Mending does 8 less." },
                        new DeckDef { Id = "deck_fore_ward", Name = "The fore ward", Loss = "Two thousand asleep will not wake." },
                        new DeckDef { Id = "deck_signals", Name = "The signal deck", Loss = "Opening channels does 10 less." },
                        new DeckDef { Id = "deck_reactor", Name = "The reactor gallery", Loss = "Stoking does 12 less." },
                        new DeckDef { Id = "deck_aft_ward", Name = "The aft ward", Loss = "Three thousand asleep will not wake." },
                        new DeckDef { Id = "deck_chapel", Name = "The chapel", Loss = "Sixty of the watch went in there to wait.", LossInstead = new TextDef("The forty off the Marguerite are in there.", If(Flags.Answered)) })
                });
            d.Orders.Starved = "The reactor is starved. The ship falls quiet.";
            d.CrossedLines = Closing(Say("ch4_apex_win"));
            d.CrossedTitle = "The Apex";
            d.CrossedText = "The Array fires once. The pressure stops. The stars that had gone out come back. Nobody ever learns what was hit, or whether anything was.";
            d.SummaryLines.Insert(0, new TextDef("The two thousand in the fore ward did not wake.", If("dark_deck_fore_ward")));
            d.SummaryLines.Insert(1, new TextDef("The three thousand in the aft ward did not wake.", If("dark_deck_aft_ward")));
            d.SummaryLines.Insert(2, new TextDef("Every sleeper lived.", Not("dark_deck_fore_ward", "dark_deck_aft_ward")));
            d.SummaryLines.Insert(3, new TextDef("The forty off the Marguerite were in the chapel.", If(Flags.Answered, "dark_deck_chapel")));
            d.SummaryLines.Insert(4, new TextDef("Sixty of the watch were in the chapel.", If("dark_deck_chapel").But(Flags.Answered)));
            return d;
        }

        static ChapterDefinition Broker()
        {
            var d = Harbour(EndingId.Broker, Flags.CoreBroker,
                "It always comes to the note. If it can walk through here and find nobody, it can be done anywhere.",
                "The sweep comes on turn 5. Bring in three peoples before then. Send a rested ship to each point before it gets there. A ship that has gone quiet must rest. From its third turn it listens at two points at once. You can survive one gap, not two.",
                "The Harbour is quiet again, all the way across.",
                Stores(9, 18, 18), new FinaleDef
                {
                    Goal = "Bring in three peoples by turn 5, then keep a rested ship at every point the sweep walks through.", MusicCue = "ending_broker",
                    Points = Of("the Moon", "the Lantern", "the Ring", "the Gap", "the Far Side"),
                    Peoples = Of(GuildPeople(), CinderPeople(), ChoirPeople(), MargueritePeople())
                });
            d.Nodes.Add(new SectorNodeDef { Id = Sisters, DisplayName = "The Marguerite", ShortName = "Marguerite", Type = SectorType.Lifeboat, Position = new SimVector(-6f, -1f, 10f), StartsScanned = true,
                Description = "Forty people, one small boat, and a pilot who has stopped thanking you.", AppearsWithFlag = Flags.Answered });
            d.Events.Add(new ChapterEventDef
            {
                Id = QuarrelEvent, Title = "An Old Quarrel", MinTurn = 3, Note = "Two captains in the Harbour have found out they were on opposite sides of something, years ago. Neither will hold a rope the other has tied.",
                Choices = Of(
                    new EventChoiceDef { Label = "Pay for it to be forgotten", Detail = "{alloy} alloy.", AlloyDelta = -5, ResultText = "It is not forgotten. It is put down." },
                    new EventChoiceDef { Label = "Hear them both out", Detail = "One fewer action next turn.", NextTurnActionDelta = -1, ResultText = "It takes most of the night." })
            });
            d.CrossedLines = Closing(Say("ch4_broker_win"));
            d.CrossedTitle = "The Broker";
            d.CrossedText = "They went quiet for one another, and the sweep went through without finding any of them. Afterwards they tie up hull to hull. It is the first town in six years.";
            return d;
        }

        static ChapterDefinition Judas()
        {
            var d = Harbour(EndingId.Judas, Flags.CoreJudas,
                "It always comes for the light. The heart of the Lantern is small, and a light can be carried.",
                "Take the heart out of the Lantern. Set it down beside somebody else's fleet, and be three lengths away when it wakes. They will talk to you. If their suspicion reaches 100, they will know.",
                "The Harbour is quiet again. Nobody there will ever say your name.",
                Stores(9, 20, 10), new FinaleDef
                {
                    Goal = "Set the Lantern's heart down beside another fleet, and be gone before it wakes.", MusicCue = "ending_judas",
                    Peoples = Of(GuildPeople(), CinderPeople(), ChoirPeople())
                });
            d.Events.Add(new ChapterEventDef
            {
                Id = WaveEvent, Title = "Somebody Waves", When = If("now_alongside"), Note = "You are close enough to see in. There is a kitchen, and a table laid for more people than it has chairs. Somebody at the window is waving.",
                Choices = Of(
                    new EventChoiceDef { Label = "Wave back", Detail = "Suspicion −10. One fewer action next turn.", NextTurnActionDelta = -1, Signal = "suspect:-10", SetFlag = "now_waved", ResultText = "They hold up a cup." },
                    new EventChoiceDef { Label = "Put the shutters down", Detail = "Suspicion +8.", Signal = "suspect:8", ResultText = "After a while they stop." })
            });
            d.CrossedLines = Closing(Say("ch4_judas_call_t", If("betrayed_guild")), Say("ch4_judas_call_d", If("betrayed_cinder")), Say("ch4_judas_call_o", If("betrayed_choir")), Say("film_judas_ines", If(Flags.Answered)), Say("ch4_judas_win"));
            d.CrossedTitle = "The Judas";
            d.CrossedText = "It wakes. They call, in the clear, for a long time. The Vesper hears all of it.";
            d.SummaryLines.Insert(0, new TextDef("The Guild had carried your words, once.", If("betrayed_guild", Flags.GuildWarned)));
            d.SummaryLines.Insert(1, new TextDef("You had saved thirty of them, once.", If("betrayed_cinder", Flags.CinderSaved)));
            d.SummaryLines.Insert(2, new TextDef("They had come to stand beside you, once.", If("betrayed_choir", Flags.RivalFaced)));
            d.SummaryLines.Insert(3, new TextDef("Somebody at a window waved, and you waved back.", If("now_waved")));
            d.SummaryLines.Add(new TextDef("Roe has still not gone down to see her brother.", If(Flags.Answered)));
            return d;
        }

        static PriceDef Price(Condition when, int alloy, int isotopes, string why) => new PriceDef { When = when, Alloy = alloy, Isotopes = isotopes, Why = why };

        static HarbourPeople GuildPeople() => new HarbourPeople
        {
            Faction = Factions.Guild, Name = "the Guild", NodeId = GuildLamps, FirstLine = Say("ch4_tallow_boy", new Condition { All = new List<string> { Flags.RivalSilenced }, Any = new List<string> { Flags.RivalGuild, Flags.RivalAlone } }), JoinLine = Say("ch4_broker_tallow"), Rest = 1, MeshNote = "They rest a turn after each silence.",
            Prices = Of(
                Price(If(Flags.RivalSilenced, Flags.RivalGuild), 12, 0, "For the ship you put out. First you tell her."),
                Price(If(Flags.RivalSilenced, Flags.RivalAlone), 11, 0, "He was one of theirs. First you tell them."),
                Price(If(Flags.DebtOpen), 11, 0, "The map, paid for at last."),
                Price(If(Flags.SharedCoordinates), 0, 0, "They have always known where you sleep."),
                Price(new Condition(), 6, 0, "Friends again. It is cheaper.")),
            CanBeBetrayed = true, WelcomeLine = Say("ch4_judas_tallow"), CallLine = Say("ch4_judas_call_t"),
            Talk = Of("The Guild ask what you paid for your baffles.", "The Guild say Earth would have been a good customer.", "The Guild ask if you are carrying anything they should price.", "The Guild say you have gone very quiet.")
        };

        static HarbourPeople CinderPeople() => new HarbourPeople
        {
            Faction = Factions.Cinder, Name = "the Scavengers", NodeId = CinderLamps, Here = Not(Flags.CinderAbandoned), JoinLine = Say("ch4_broker_dace"), Rest = 2, MeshNote = "They run hot. They rest two turns after each silence.",
            Prices = Of(
                Price(If(Flags.RivalSilenced, Flags.RivalCinder), 10, 0, "For the boat you put out. First you tell him."),
                Price(If(Flags.CinderSaved), 0, 0, "Thirty lives, he says."),
                Price(If(Flags.CinderRefused), 6, 0, "The share you owe from the Kiln."),
                Price(If(Flags.CinderTaught), 4, 0, "They still do it your way. Lights off, pumps off."),
                Price(new Condition(), 4, 0, "A drink, and something to cut.")),
            CanBeBetrayed = true, WelcomeLine = Say("ch4_judas_dace"), CallLine = Say("ch4_judas_call_d"),
            Talk = Of("Dace asks what you are drinking.", "Dace says his mother was from somewhere down there.", "Dace asks why you are running with your lamps off.", "Dace tells a story. He waits for you to laugh.")
        };

        static HarbourPeople ChoirPeople() => new HarbourPeople
        {
            Faction = Factions.Choir, Name = "the Choir", NodeId = ChoirLamps, JoinLine = Say("ch4_broker_oriel"), Rest = 1, Travel = 2, MeshNote = "They rest one turn after each silence, and take two turns to go anywhere.",
            Prices = Of(
                Price(Any(Flags.KeptVigil, Flags.RivalFaced), 0, 0, "You have been silent with them before."),
                Price(If(Flags.ChoirSheltered), 0, 3, "Warmth, for the ones at the end of the rope."),
                Price(new Condition(), 0, 5, "You turned them away once. They ask anyway.")),
            CanBeBetrayed = true, WelcomeLine = Say("ch4_judas_oriel"), CallLine = Say("ch4_judas_call_o"),
            Talk = Of("The Choir say nothing. One of them is knocking, softly, on the hull.", "Oriel asks whether you are cold.", "Oriel asks what the small warm thing is.", "Oriel says they are glad you are here.")
        };

        static HarbourPeople MargueritePeople() => new HarbourPeople
        {
            Faction = Factions.Marguerite, Name = "the Marguerite", NodeId = Sisters, Here = If(Flags.Answered), JoinLine = Say("ch4_broker_ines"), Rest = 2, MeshNote = "One small boat. She goes anywhere without an order, and rests two turns after.",
            Prices = Of(Price(new Condition(), 0, 0, "Ines Perrault is already in her seat."))
        };
    }
}
