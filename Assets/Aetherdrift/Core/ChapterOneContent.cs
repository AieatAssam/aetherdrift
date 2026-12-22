using System.Collections.Generic;

namespace Aetherdrift.Core
{
    /// <summary>
    /// Authored defaults for "Running Dark". The editor bootstrap bakes these into ScriptableObjects,
    /// which are what the game loads; tests use them directly.
    /// </summary>
    public static class ChapterOneContent
    {
        public const string Pocket = "dense_gas_pocket";
        public const string Derelict = "alien_derelict";
        public const string Guild = "whispering_guild";
        public const string Marguerite = "marguerite";

        public const string OtherArk = "other_ark_hull";

        public const string HumEvent = "derelict_hum";
        public const string GuildEvent = "guild_encounter";
        public const string SweepEvent = "first_hunter_sweep";
        public const string WallEvent = "derelict_wall";
        public const string MargueriteEvent = "marguerite_call";
        public const string DockedEvent = "marguerite_docked";
        public const string SilentEvent = "marguerite_silent";
        public const string WarnedEvent = "marguerite_warned";
        public const string CrossingEvent = "amber_crossing";
        public const string OtherArkEvent = "other_ark";

        public const string BankedReactor = Shipyard.BankedReactor, SlowCrucible = Shipyard.SlowCrucible, LayeredBaffles = Shipyard.LayeredBaffles, DecoyRack = Shipyard.DecoyRack;

        static List<LineDef> Says(params LineDef[] lines) => new List<LineDef>(lines);
        static List<string> All(params string[] flags) => new List<string>(flags);
        static Condition If(params string[] flags) => new Condition { All = All(flags) };
        static List<EventChoiceDef> Continue(string label) => new List<EventChoiceDef> { new EventChoiceDef { Label = label } };

        public static ChapterDefinition Create() => new ChapterDefinition
        {
            Id = "chapter_1", Number = 1, Title = "Running Dark", Look = "shallows", Bed = "shallows",
            OpenLines = Says(Script.Open), LostLine = Script.Lost, ClockLine = Script.Dark,
            Voice = new SweepVoice { Warn = Script.SweepWarn, Active = Script.SweepActive, Pass = Script.SweepPass, Sold = Script.Sold },
            LeaveWhen = If(Flags.MargueriteResolved),
            OrderLines = new List<TextDef> { new TextDef("Send a drone to the derelict first.", new Condition { None = All(Flags.Scanned(Derelict)) }) },
            SummaryLines = Summary(),
            CrossedTitle = "The Amber Drift", CrossedText = "The Vesper left the Shallows with her holds full.",
            ClockTitle = "Still Dark", ClockText = "Ten turns, and nothing found you. The fuel is low, and she must go on.",
            LostTitle = "Extinguished", LostText = "Something heard the Vesper. The Shallows are quiet again.",
            Nodes = new List<SectorNodeDef>
            {
                new SectorNodeDef
                {
                    Id = Pocket, DisplayName = "Dense Gas Pocket", ShortName = "Gas Pocket", Type = SectorType.NebulaPocket,
                    Description = "Thick enough to swallow a reactor's heat. Poor fuel. Halloran would not have come here for it.",
                    Position = new SimVector(-6.5f, -0.4f, 13f), CamouflageBonus = 0.55f, IsotopeYield = 8, StartsScanned = true
                },
                new SectorNodeDef
                {
                    Id = Derelict, DisplayName = "Alien Derelict", ShortName = "Derelict", Type = SectorType.Derelict,
                    Description = "A broken ring, struck down where it drifted. Whoever built it was loud.",
                    Position = new SimVector(12.5f, 1.2f, 15f), CamouflageBonus = 0.2f, AlloyYield = 12, Reserves = 90
                },
                new SectorNodeDef
                {
                    Id = Guild, DisplayName = "The Whispering Guild", ShortName = "Guild", Type = SectorType.Enclave,
                    Description = "Five dark hulls. They never light the windows on the side facing you.",
                    Position = new SimVector(2.5f, 3.4f, 27f), CamouflageBonus = 0.3f
                },
                new SectorNodeDef
                {
                    Id = Marguerite, DisplayName = "Marguerite", ShortName = "Marguerite", Type = SectorType.Lifeboat,
                    Description = "A lifeboat out of Earth. Forty aboard, one working transmitter.",
                    Position = new SimVector(1.4f, 1.3f, 11f), StartsScanned = true,
                    AppearsWithFlag = Flags.MargueriteCalling, LeavesWithFlag = Flags.MargueriteResolved
                },
                new SectorNodeDef
                {
                    Id = OtherArk, DisplayName = "The Other Ark", ShortName = "Dark Hull", Type = SectorType.SilentArk,
                    Description = "A black hull, spires and all. Somebody has cut her name away.",
                    Position = new SimVector(-13f, 2.2f, 22f), CamouflageBonus = 0.25f, AlloyYield = 8, Reserves = 16, AppearsWithFlag = Flags.OtherArk
                }
            },
            Modules = Shipyard.All(),
            Factions = new List<FactionDef> { Peoples.Guild(Guild) },
            // Order is priority: when two could appear at once, the first in the list does.
            Events = new List<ChapterEventDef>
            {
                new ChapterEventDef
                {
                    Id = SweepEvent, Title = "Something Is Listening", When = If(Flags.SweepWarned),
                    Lines = Says(Script.SweepWarn),
                    Note = "A probe crosses the Shallows next turn. If your signature reaches 100 while it is here, the run ends.",
                    Choices = new List<EventChoiceDef>
                    {
                        new EventChoiceDef { Label = "Kill the power", Detail = "Signature −25. One fewer action next turn.",
                            NoiseDelta = -25, NextTurnActionDelta = -1, ResultText = "The Vesper goes dark, deck by deck." },
                        new EventChoiceDef { Label = "Hide in the gas", Detail = "−3 isotopes. Anchor in the Dense Gas Pocket.", Sfx = "drift",
                            IsotopeDelta = -3, MoveToNodeId = Pocket, ResultText = "Green fog closes over the hull." },
                        new EventChoiceDef { Label = "Launch a decoy", Detail = "−8 alloy. The probe's ping misses you.",
                            AlloyDelta = -8, SetFlag = Flags.DecoyDeployed, ResultText = "The decoy drifts away, warm and bright." }
                    }
                },
                new ChapterEventDef
                {
                    Id = MargueriteEvent, Title = "The Marguerite", MinTurn = 7, FocusNodeId = Marguerite, RaisesFlags = All(Flags.MargueriteCalling),
                    Lines = Says(Script.MargueriteCall, Script.MargueriteRoe),
                    Note = "Six years ago the boats off Earth were told to hide here, and sleep. Your coming woke this one. Roe knew the name before it was said. That last evening, the order not to answer was yours.",
                    Choices = new List<EventChoiceDef>
                    {
                        new EventChoiceDef { Label = "Answer", Detail = "They come aboard. Signature {noise} now, and the Vesper runs louder every turn.",
                            NoiseDelta = 14, SetFlag = Flags.Answered, ResultText = "The Marguerite turns towards you.", Lines = Says(Script.MargueriteAnswer) },
                        new EventChoiceDef { Label = "Stay silent", Detail = "Nothing changes aboard the Vesper.",
                            SetFlag = Flags.StayedSilent, ResultText = "The channel stays open. Nobody speaks." },
                        new EventChoiceDef { Label = "Pay the Guild to warn them", Detail = "{alloy} alloy. The Guild carries the words, not you.",
                            AlloyDelta = -6, Extras = new List<ChoiceExtra> { new ChoiceExtra { When = new Condition { Faction = Factions.Guild, MaxTrust = -21 }, AlloyDelta = -6 } }, SetFlag = Flags.GuildWarned, ResultText = "The Guild takes your alloy and your words.", Lines = Says(Script.MargueriteGuild) }
                    }
                },
                new ChapterEventDef
                {
                    Id = DockedEvent, Title = "Forty Aboard", MinTurn = 8, AfterEventId = MargueriteEvent, When = If(Flags.Answered), RaisesFlags = All(Flags.MargueriteResolved),
                    Note = "The Marguerite is docked. Forty people are aboard, and the Vesper runs louder with them. Her transmitter is off. Roe reads the passenger list twice, and keeps it.",
                    Choices = Continue("Carry on")
                },
                new ChapterEventDef
                {
                    Id = SilentEvent, Title = "The Marguerite", MinTurn = 8, AfterEventId = MargueriteEvent, When = If(Flags.StayedSilent), RaisesFlags = All(Flags.MargueriteResolved),
                    Lines = Says(Script.MargueriteSilent, Script.MargueriteList),
                    Note = "It takes her longer to write than a name should.",
                    Choices = Continue("Carry on")
                },
                new ChapterEventDef
                {
                    Id = WarnedEvent, Title = "No Word", MinTurn = 8, AfterEventId = MargueriteEvent, When = If(Flags.GuildWarned), RaisesFlags = All(Flags.MargueriteResolved),
                    Note = "The calling has stopped. The Guild took your warning out. Nobody can tell you whether it arrived. Roe has the channel kept open. She does not say why.",
                    Choices = Continue("Carry on")
                },
                new ChapterEventDef
                {
                    Id = GuildEvent, Title = "The Whispering Guild", MinTurn = 3, EarlyFlag = Flags.GuildContact, FocusNodeId = Guild, RaisesFlags = All(Flags.GuildContact),
                    Lines = Says(Script.Guild),
                    Choices = new List<EventChoiceDef>
                    {
                        new EventChoiceDef { Label = "Share your position", Detail = "Trades cost 6 alloy, not 10. Someone else may learn where you are.",
                            Trust = new List<TrustChange> { new TrustChange(Factions.Guild, 30) }, SetFlag = Flags.SharedCoordinates, ResultText = "The Guild has your position.", Lines = Says(Script.GuildShare) },
                        new EventChoiceDef { Label = "Spoof your signal, steal their map", Detail = "The derelict yields 60% more. Signature {noise}. The Guild will sell you no more fuel.",
                            Trust = new List<TrustChange> { new TrustChange(Factions.Guild, -60) }, NoiseDelta = 10, SetFlag = Flags.SalvageMap, ResultText = "Their salvage map opens across the bridge.", Lines = Says(Script.GuildSpoof) }
                    }
                },
                new ChapterEventDef
                {
                    Id = HumEvent, Title = "The Hum", When = If(Flags.Scanned(Derelict)), FocusNodeId = Derelict,
                    Lines = Says(Script.Hum),
                    Choices = new List<EventChoiceDef>
                    {
                        new EventChoiceDef { Label = "Go aboard in the dark", Detail = "Every derelict harvest brings in 2 more. One fewer action next turn.",
                            NextTurnActionDelta = -1, SetFlag = Flags.BoardedDerelict, ResultText = "A crew goes into the wreck without lamps.", Lines = Says(Script.HumBoard) },
                        new EventChoiceDef { Label = "Cut from outside", Detail = "+8 alloy now. Signature {noise}.",
                            AlloyDelta = 8, NoiseDelta = 8, SetFlag = Flags.CutDerelict, ResultText = "The cutters take what they can reach. +8 alloy.", Lines = Says(Script.HumCut) }
                    }
                },
                new ChapterEventDef
                {
                    Id = WallEvent, Title = "The Wall", When = If(Flags.SweepSurvived), AfterEventId = HumEvent, FocusNodeId = Derelict,
                    Lines = Says(Script.Wall),
                    Note = "Halloran built the Lantern. Nine years of it. The crews were told the design was human.",
                    Notes = new List<TextDef> { new TextDef("The cutters have opened a way in, and nobody can stop looking.", If(Flags.CutDerelict)) },
                    Choices = new List<EventChoiceDef>
                    {
                        new EventChoiceDef { Label = "Keep the drawing", Detail = "Cut the panel out. +6 alloy with it. Signature {noise}.",
                            AlloyDelta = 6, NoiseDelta = 10, SetFlag = Flags.KeptDrawing, ResultText = "The drawing comes aboard, wrapped in canvas." },
                        new EventChoiceDef { Label = "Destroy it", Detail = "The refineries stand cold while it is done. Signature −12.",
                            NoiseDelta = -12, SetFlag = Flags.BurnedDrawing, ResultText = "The drawing is gone. Nobody says what it was." }
                    }
                },
                new ChapterEventDef
                {
                    Id = OtherArkEvent, Title = "The Other Ark", When = If(Flags.OtherArk, Flags.Scanned(OtherArk)), FocusNodeId = OtherArk,
                    Lines = Says(Script.Say("other_ark")),
                    Note = "Her log ends: {ark_log} Under it somebody has scratched: {ark_fate}. There is alloy left in her holds.",
                    Choices = Continue("Carry on")
                },
                new ChapterEventDef
                {
                    Id = CrossingEvent, Title = "The Crossing", When = If(Flags.MargueriteResolved), RequiresFullHolds = true, Repeats = true, NotNearSweep = true,
                    Lines = Says(Script.Cross),
                    Choices = new List<EventChoiceDef>
                    {
                        new EventChoiceDef { Label = "Go", Detail = "Leave for the Amber Drift, loudly. Ends the chapter.",
                            NoiseDelta = 40, Result = ChoiceResult.Cross, ResultText = "The Vesper leaves the Shallows." },
                        new EventChoiceDef { Label = "Stay", Detail = "Stay dark here until turn 10 is over.",
                            ResultText = "Not yet." }
                    }
                }
            }
        };

        static List<TextDef> Summary()
        {
            const string told = "You told the Guild where you sleep", took = "You took the Guild's map", kept = "ou kept the drawing of the Lantern.", burned = "ou destroyed the drawing of the Lantern.";
            TextDef T(string text, List<string> all, params string[] none) => new TextDef(text, new Condition { All = all, None = All(none) });
            return new List<TextDef>
            {
                T(told + ", and y" + kept, All(Flags.SharedCoordinates, Flags.KeptDrawing)), T(told + ", and y" + burned, All(Flags.SharedCoordinates, Flags.BurnedDrawing)),
                T(told + ".", All(Flags.SharedCoordinates), Flags.KeptDrawing, Flags.BurnedDrawing),
                T(took + ", and y" + kept, All(Flags.SalvageMap, Flags.KeptDrawing)), T(took + ", and y" + burned, All(Flags.SalvageMap, Flags.BurnedDrawing)),
                T(took + ".", All(Flags.SalvageMap), Flags.KeptDrawing, Flags.BurnedDrawing),
                T("Y" + kept, All(Flags.KeptDrawing), Flags.SharedCoordinates, Flags.SalvageMap), T("Y" + burned, All(Flags.BurnedDrawing), Flags.SharedCoordinates, Flags.SalvageMap),
                T("You answered the Marguerite, and forty people came aboard.", All(Flags.Answered, Flags.MargueriteResolved)), T("You answered the Marguerite.", All(Flags.Answered), Flags.MargueriteResolved),
                T("You did not answer the Marguerite.", All(Flags.StayedSilent)),
                T("You paid the Guild to warn the Marguerite. You have not heard whether it arrived.", All(Flags.GuildWarned))
            };
        }
    }
}
