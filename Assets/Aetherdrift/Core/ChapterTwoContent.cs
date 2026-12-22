using System.Collections.Generic;
using static Aetherdrift.Core.Write;

namespace Aetherdrift.Core
{
    /// <summary>Chapter 2, "The Amber Drift": a game of position against a probe that walks.</summary>
    public static class ChapterTwoContent
    {
        public const string Kiln = "kiln", Wrecks = "outer_wrecks", Guild = "guild_moorings", Still = "still", Fold = "deep_fold";

        public const string KilnEvent = "kiln_hail", DebtEvent = "guild_debt", StillEvent = "still_vigil", VoicesEvent = "two_voices", FoldEvent = "fold_refinery", WalkEvent = "long_listening",
            DaceEvent = "dace_calls", ClosedEvent = "broker_closes", DrawingEvent = "same_drawing", ChoirDrawingEvent = "choir_drawing", BenchEvent = "hallorans_bench", CrossingEvent = "rim_crossing";

        public static ChapterDefinition Create() => new ChapterDefinition
        {
            Id = "chapter_2", Number = 2, Title = "The Amber Drift", Look = "drift", Bed = "drift_bed", StartNodeId = Wrecks, FreeScanFlag = Flags.Answered, FullHoldsCross = true,
            Balance = new Balance
            {
                TurnsToSurvive = 12, SweepTurns = new List<int>(), WorkWhereAnchored = true,
                StartingIsotopes = 12, IsotopeCap = 16, StartingAlloy = 10, AlloyCap = 16, PoorIsotopes = 9, PoorAlloy = 8, VentDriftNoise = 10f, SalvageMapFactor = 1.3f,
                StartingSignature = 20f, BaseDecay = 10f, HotNoise = 29f, SweepPing = 21f, LaterSweepPing = 6f, CrossingIsotopes = 28, CrossingAlloy = 72
            },
            Walk = new WalkDef
            {
                Enabled = true, FirstPlaceId = Kiln, FirstTurn = 6, Steps = 4, ReturnTurn = 12, SoonerFlag = Flags.SharedCoordinates,
                Lanes = Of(new Lane(Kiln, Fold), new Lane(Kiln, Wrecks), new Lane(Wrecks, Fold), new Lane(Wrecks, Guild), new Lane(Guild, Still), new Lane(Still, Fold))
            },
            Refinery = new RefineryDef { Enabled = true, NodeId = Fold, NeedsFlag = Flags.Scanned(Fold), AnchorAlloyCost = 6, IsotopesPerTurn = 3, AlloyPerTurn = 5, GrowthPerTurn = 1 },
            Voice = new SweepVoice { Active = Script.SweepActive, Pass = Script.SweepPass },
            Orders = new OrderTexts
            {
                ProbeHere = "It is here. Move away, or stay under 100.", Hide = "The probe may be here next turn. Move, or let the hull cool.", CoolDown = "The probe may be here next turn. Do nothing loud.",
                Ready = "The probe may be here next turn. She is cool enough to sit still.", TooLoud = "We are too loud. It goes to whatever is loudest.", LowFuel = "Fuel is almost gone. The Fold has gas.",
                LastTurn = "Last turn. Stay out of its way, and it is done.", MayLeave = "The holds are full. Leave when it is not near.", TooSoon = "The holds are full. Halloran is not ready to go."
            },
            LeaveWhen = If(Flags.DrawingKnown),
            OrderLines = Of(
                new TextDef("Send a drone to the Kiln, or to the wrecks. We need alloy.", Not(Flags.Scanned(Kiln), Flags.Scanned(Wrecks))),
                new TextDef("There is gas in the Deep Fold. Scan it.", Not(Flags.Scanned(Fold)))),
            OpenLines = Of(Say("ch2_open", Not(Flags.ArrivedPoor)), Say("ch2_open_poor", If(Flags.ArrivedPoor)), Say("ch2_ines", If(Flags.Answered)), Say("ch2_key", If(Flags.StayedSilent)), Say("ch2_words", If(Flags.GuildWarned))),
            LostLine = Say("ch2_lost"), ClockLine = Say("ch2_dace_cover", Not(Flags.CinderAbandoned)), CrossedLines = Of(Say("ch2_dace_cover", Not(Flags.CinderAbandoned))),
            CrossedTitle = "The Indigo Rim", CrossedText = "The Vesper follows the drawing out of the amber, to where there is hardly any cloud.",
            ClockTitle = "Out of the Amber", ClockText = "Twelve turns. The holds are not full, and it is time to go and ask where the drawing came from. She will reach the Rim poor.",
            LostTitle = "Extinguished", LostText = "One more place in the Drift has gone quiet.",
            SummaryLines = Of(
                new TextDef("You paid the Scavengers their share.", If(Flags.CinderPaid)), new TextDef("You cut beside the Scavengers.", If(Flags.CinderPartners)), new TextDef("You refused the Scavengers.", If(Flags.CinderRefused)),
                new TextDef("You turned the probe's head for them.", If(Flags.CinderSaved)), new TextDef("You told them how to go dark.", If(Flags.CinderTaught)), new TextDef("When they called, you did not answer.", If(Flags.CinderAbandoned)),
                new TextDef("You kept a night with the Choir.", If(Flags.KeptVigil)), new TextDef("You owe the Guild for a map.", If(Flags.DebtOpen))),
            Factions = Of(Peoples.Guild(Guild), Peoples.Cinder(Kiln), Peoples.Choir(Still), Peoples.Marguerite()),
            Modules = Shipyard.All(),
            Nodes = Of(
                new SectorNodeDef
                {
                    Id = Kiln, DisplayName = "The Kiln", ShortName = "Kiln", Type = SectorType.Derelict, Position = new SimVector(12f, -0.6f, 14f),
                    Description = "A hot knot of gas where the Scavengers cut wrecks. Rich, bright, and never quiet.",
                    CamouflageBonus = 0.15f, AlloyYield = 15, Reserves = 90, Ambient = 38f, Loop = Cues.KilnTorches,
                    Changes = Of(
                        new PlaceChange { When = If(Flags.CinderPartners), Yield = 6, WorkNoise = 0.3f },
                        new PlaceChange { When = If(Flags.CinderRefused), Yield = -5 },
                        new PlaceChange { When = If(Flags.CinderAbandoned), Ambient = -20f })
                },
                new SectorNodeDef
                {
                    Id = Wrecks, DisplayName = "The Outer Wrecks", ShortName = "Wrecks", Type = SectorType.Derelict, Position = new SimVector(4f, 1.4f, 10f),
                    Description = "Old hulls, picked over twice. Poorer than the Kiln, and nobody else is here.",
                    CamouflageBonus = 0.35f, AlloyYield = 10, Reserves = 45, Ambient = 14f
                },
                new SectorNodeDef
                {
                    Id = Guild, DisplayName = "The Guild's Moorings", ShortName = "Guild", Type = SectorType.Enclave, Position = new SimVector(-3f, 3.2f, 26f),
                    Description = "Five dark hulls, the same five. They were here before you.", CamouflageBonus = 0.35f, Ambient = 18f
                },
                new SectorNodeDef
                {
                    Id = Still, DisplayName = "The Still", ShortName = "Still", Type = SectorType.Shelter, Position = new SimVector(-13f, 0.4f, 18f), StartsScanned = false,
                    Description = "The Choir's anchorage. Eleven hulls with no engines lit, roped together.", CamouflageBonus = 0.45f, Ambient = 3f, Loop = Cues.ChoirRopes,
                    Changes = Of(new PlaceChange { When = Any(Flags.KeptVigil, Flags.ChoirSheltered), Camouflage = 0.35f })
                },
                new SectorNodeDef
                {
                    Id = Fold, DisplayName = "The Deep Fold", ShortName = "Fold", Type = SectorType.NebulaPocket, Position = new SimVector(-6f, -1.2f, 11f),
                    Description = "The thickest gas in the Drift. Good fuel, and room to hide something.", CamouflageBonus = 0.55f, IsotopeYield = 9, Ambient = 8f
                }),
            // Order is priority: when two could appear at once, the first in the list does.
            Events = Of(
                new ChapterEventDef
                {
                    Id = WalkEvent, Title = "The Long Listening", When = Any(Flags.ProbeAt(Kiln)), FocusNodeId = Kiln, Lines = Of(Say("ch2_walk")),
                    Note = "It hears you only where you are. It goes to the loudest place it can reach.",
                    Notes = Of(new TextDef("It is early. Whoever bought your position said it out loud.", If(Flags.SharedCoordinates))), Choices = Continue("Watch it")
                },
                new ChapterEventDef
                {
                    Id = DaceEvent, Title = "Dace Calls", When = If(Flags.ProbeAt(Kiln)), FocusNodeId = Kiln, Lines = Of(Say("ch2_dace_call")),
                    Choices = Of(
                        new EventChoiceDef { Label = "Draw it off", Detail = "Signature {noise}. It comes to where you are next.", NoiseDelta = 20, DrawsProbe = true, SetFlag = Flags.CinderSaved,
                            Trust = Trust(Factions.Cinder, 60), Lines = Of(Say("ch2_dace_saved")), ResultText = "Every lamp on the Vesper comes on, and goes off." },
                        new EventChoiceDef { Label = "Tell them how to go dark", Detail = "Signature {noise}. One fewer action next turn.", NoiseDelta = 10, NextTurnActionDelta = -1, SetFlag = Flags.CinderTaught,
                            Trust = Trust(Factions.Cinder, 30), Lines = Of(Say("ch2_dace_taught")), ResultText = "Halloran talks them down, one switch at a time." },
                        new EventChoiceDef { Label = "Stay silent", Detail = "Costs nothing. They will never stand with you.", SetFlag = Flags.CinderAbandoned, Trust = Trust(Factions.Cinder, -80),
                            Extras = Of(Extra(Not(Flags.Answered), flag: Flags.BrokerClosed)), Lines = Of(Say("ch2_dace_gone")), ResultText = "The channel stays open. Nobody speaks." })
                },
                new ChapterEventDef
                {
                    Id = ClosedEvent, Title = "Who Is Left", When = If(Flags.BrokerClosed),
                    Note = "The Marguerite was not answered, and now the Scavengers were not. There are no longer three peoples who would ever stand with you. One way for this to end is closed: the Broker's, who would have spoken for all of them.",
                    Choices = Continue()
                },
                new ChapterEventDef
                {
                    Id = BenchEvent, Title = "Halloran's Bench", MinTurn = 9, Lines = Of(Say("ch2_bench")), Note = "It also makes one great thing cheaper, later. The sleeping berths have a year left in them.",
                    Choices = Of(
                        new EventChoiceDef { Label = "Baffles", Detail = "The hull cools faster every turn.", SetFlag = Flags.PathGhost, GivesModuleId = Shipyard.BenchBaffles, Sfx = Cues.ModuleLock, ResultText = "Halloran lines the hull with it, by hand." },
                        new EventChoiceDef { Label = "A weapon", Detail = "+3 alloy from every wreck. A little louder.", SetFlag = Flags.PathApex, GivesModuleId = Shipyard.BenchLance, Sfx = Cues.ModuleLock, ResultText = "It cuts hulls. It would cut other things." },
                        new EventChoiceDef { Label = "Relays", Detail = "Others tell you where it goes. Trades cost 3 less.", SetFlag = Flags.PathBroker, GivesModuleId = Shipyard.BenchRelays, Sfx = Cues.ModuleLock,
                            Needs = Not(Flags.BrokerClosed), NeedsText = "Too few are left who would answer.", ResultText = "Somebody out there taps back, twice." },
                        new EventChoiceDef { Label = "False beacons", Detail = "For 5 alloy, send the probe somewhere else.", SetFlag = Flags.PathJudas, GivesModuleId = Shipyard.BenchBeacons, Sfx = Cues.ModuleLock, ResultText = "They look like small ships. They sound like yours." })
                },
                new ChapterEventDef
                {
                    Id = DrawingEvent, Title = "The Same Drawing", When = If(Flags.SweepSurvived), FocusNodeId = Kiln, RaisesFlags = All(Flags.DrawingKnown),
                    Lines = Of(Say("ch2_drawing_dace", Not(Flags.CinderAbandoned)), Say("ch2_drawing_keep", Not(Flags.BurnedDrawing)), Say("ch2_drawing_burn", If(Flags.BurnedDrawing))),
                    Notes = Of(new TextDef("The Lantern, that is. Everybody in the dark saw it lit.", Not(Flags.CinderAbandoned)),
                        new TextDef("Halloran built it from a sheet like this one.", Not(Flags.KeptDrawing, Flags.BurnedDrawing)),
                        new TextDef("Nobody speaks on the Kiln's channel. A drawing comes through it, over and over: the Lantern, from another wreck.", If(Flags.CinderAbandoned))),
                    Choices = Continue()
                },
                new ChapterEventDef
                {
                    Id = ChoirDrawingEvent, Title = "The Choir's Copy", When = If(Flags.DrawingKnown), FocusNodeId = Still, Lines = Of(Say("ch2_drawing_choir"), Say("ch2_drawing_guild")), Choices = Continue()
                },
                new ChapterEventDef
                {
                    Id = KilnEvent, Title = "The Kiln", MinTurn = 2, FocusNodeId = Kiln, Cue = Cues.KilnTorches, Lines = Of(Say("ch2_kiln")),
                    Choices = Of(
                        new EventChoiceDef { Label = "Pay the share", Detail = "{alloy} alloy. The Kiln is open to you.", AlloyDelta = -6, SetFlag = Flags.CinderPaid, Trust = Trust(Factions.Cinder, 15), Lines = Of(Say("ch2_kiln_paid")) },
                        new EventChoiceDef { Label = "Cut beside them", Detail = "The Kiln yields 6 more. Work there is 30% louder.", SetFlag = Flags.CinderPartners, Trust = Trust(Factions.Cinder, 25), Lines = Of(Say("ch2_kiln_partner")) },
                        new EventChoiceDef { Label = "Refuse", Detail = "Costs nothing. The Kiln yields 5 less.", SetFlag = Flags.CinderRefused, Trust = Trust(Factions.Cinder, -30), Lines = Of(Say("ch2_kiln_refuse")) })
                },
                new ChapterEventDef
                {
                    Id = DebtEvent, Title = "The Debt", MinTurn = 3, When = If(Flags.SalvageMap), FocusNodeId = Guild, Lines = Of(Say("ch2_debt")),
                    Choices = Of(
                        new EventChoiceDef { Label = "Pay the debt", Detail = "{alloy} alloy, and the map. The Guild trades again.", AlloyDelta = -10, SetFlag = Flags.DebtPaid, Trust = Trust(Factions.Guild, 70), Lines = Of(Say("ch2_debt_paid")) },
                        new EventChoiceDef { Label = "Keep the map", Detail = "Wrecks go on yielding more. The debt stays open.", SetFlag = Flags.DebtOpen, Trust = Trust(Factions.Guild, -10), Lines = Of(Say("ch2_debt_open")) })
                },
                new ChapterEventDef
                {
                    Id = StillEvent, Title = "The Still", MinTurn = 4, EarlyFlag = Flags.Scanned(Still), FocusNodeId = Still, Cue = Cues.ChoirRopes, Lines = Of(Say("ch2_still")),
                    Choices = Of(
                        new EventChoiceDef { Label = "Keep the night with them", Detail = "No actions next turn. The hull is quieter for good.", NextTurnActionDelta = -2, SetFlag = Flags.KeptVigil, GivesModuleId = Shipyard.QuietHabit,
                            Trust = Trust(Factions.Choir, 50), Lines = Of(Say("ch2_still_kept")), ResultText = "Eleven thousand asleep, and three hundred holding their breath." },
                        new EventChoiceDef { Label = "Ask only for shelter", Detail = "{isotopes} isotopes. The Still hides you far better.", IsotopeDelta = -3, SetFlag = Flags.ChoirSheltered, Trust = Trust(Factions.Choir, 15), Lines = Of(Say("ch2_still_shelter")) },
                        new EventChoiceDef { Label = "Decline", Detail = "Costs nothing. The Still hides you as it is.", SetFlag = Flags.ChoirDeclined, Trust = Trust(Factions.Choir, -10), Lines = Of(Say("ch2_still_decline")) })
                },
                new ChapterEventDef
                {
                    Id = VoicesEvent, Title = "The Other Voice", MinTurn = 5, AfterEventId = StillEvent, FocusNodeId = Still, Lines = Of(Say("ch2_two_voices")), Choices = Continue()
                },
                new ChapterEventDef
                {
                    Id = FoldEvent, Title = "The Fold", When = If(Flags.Scanned(Fold)), FocusNodeId = Fold, Lines = Of(Say("ch2_fold")),
                    Note = "Anchor there and give the order. What it makes is yours once you bank it. If the probe finds it running, all of it is gone.", Choices = Continue()
                },
                new ChapterEventDef
                {
                    Id = CrossingEvent, Title = "The Crossing", When = If(Flags.DrawingKnown), AfterEventId = BenchEvent, RequiresFullHolds = true, Repeats = true, NotNearSweep = true, Lines = Of(Say("ch2_cross")),
                    Choices = Of(
                        new EventChoiceDef { Label = "Go", Detail = "Leave for the Rim, loudly. Ends the chapter.", NoiseDelta = 40, Result = ChoiceResult.Cross, Sfx = Cues.Crossing, ResultText = "The Vesper leaves the amber behind." },
                        new EventChoiceDef { Label = "Stay", Detail = "Work on until turn 12 is over.", ResultText = "Not yet." })
                })
        };

    }
}
