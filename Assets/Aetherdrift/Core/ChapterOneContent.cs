using System.Collections.Generic;

namespace Aetherdrift.Core
{
    /// <summary>
    /// The spoken lines of Chapter 1, word for word from Story/voice-lines.csv with the delivery tags removed.
    /// The tests fail if the two ever differ.
    /// </summary>
    public static class Script
    {
        const string Roe = "Tamsin Roe", Halloran = "Josip Halloran", Bao = "Bao Lindqvist", Tallow = "Mother Tallow", Perrault = "Ines Perrault";

        public static LineDef Open => new LineDef("ch1_open", Roe, "Commander. Fuel for days, not weeks. There is a wreck ahead, and gas we can hide in. Fill the holds, and do it quietly.");
        public static LineDef Hum => new LineDef("ch1_hum", Bao, "Commander? The wreck is humming. One note, very low. There is no power in it. I checked twice.");
        public static LineDef HumBoard => new LineDef("ch1_hum_board", Halloran, "Lamps off, gloves on. If it hums, we do not hum back.");
        public static LineDef HumCut => new LineDef("ch1_hum_cut", Halloran, "Good. I would sooner cut from outside than knock.");
        public static LineDef Hot => new LineDef("ch1_hot", Halloran, "She is running hot, Commander. You will feel that in the hull. So will anyone else.");
        public static LineDef Guild => new LineDef("ch1_guild", Tallow, "You are quiet, Vesper. We like quiet. Tell us where you sleep, and our prices become kind.");
        public static LineDef GuildShare => new LineDef("ch1_guild_share", Tallow, "Sleep well, Vesper.");
        public static LineDef GuildSpoof => new LineDef("ch1_guild_spoof", Tallow, "Ah. We will remember your voice.");
        public static LineDef SweepWarn => new LineDef("ch1_sweep_warn", Bao, "The dust ahead is moving the wrong way. Something is listening.");
        public static LineDef SweepActive => new LineDef("ch1_sweep_active", Roe, "Nobody move. Nobody speak.");
        public static LineDef SweepPass => new LineDef("ch1_sweep_pass", Bao, "It is gone. I think it is gone.");
        public static LineDef Sold => new LineDef("ch1_sold", Roe, "It knew where to look. The Guild sold us.");
        public static LineDef Wall => new LineDef("ch1_wall", Halloran, "There is a drawing cut into the wall in here. It is the Lantern, Commander. Our Lantern. It is older than our cities.");
        public static LineDef MargueriteCall => new LineDef("ch1_marg_call", Perrault, "Any ship. Any ship. This is the Marguerite, out of Earth. Forty aboard. We have been calling for six days. Please. Somebody.");
        public static LineDef MargueriteRoe => new LineDef("ch1_marg_roe", Roe, "They are in the open, and they are getting louder. Commander. We have been here before.");
        public static LineDef MargueriteAnswer => new LineDef("ch1_marg_answer", Perrault, "Oh. Oh, thank you. We see you. We are coming in.");
        /// <summary>Stops in the middle of a word. The missing full stop is deliberate.</summary>
        public static LineDef MargueriteSilent => new LineDef("ch1_marg_silent", Perrault, "Any ship. This is the Marguerite. We are still here. We are still");
        public static LineDef MargueriteList => new LineDef("ch1_marg_list", Roe, "I will add them to the list.");
        public static LineDef MargueriteGuild => new LineDef("ch1_marg_guild", Tallow, "We will carry your words. We do not promise that anyone hears them.");
        public static LineDef Cross => new LineDef("ch1_cross", Roe, "The holds are full. Beyond the Shallows there is amber light. They will hear us leave. Let them find nothing.");
        public static LineDef Lost => new LineDef("ch1_lost", Roe, "We were loud. Only for a moment.");
        public static LineDef Dark => new LineDef("ch1_dark", Roe, "Ten turns, and nothing found us. It is not peace. But it will do.");

        public static string Role(string speaker) => speaker switch
        {
            Roe => "First officer", Halloran => "Chief engineer", Bao => "Listener", Tallow => "The Whispering Guild", Perrault => "Pilot of the Marguerite", _ => ""
        };

        /// <summary>Said during play or on the ending card, rather than by an event.</summary>
        public static LineDef[] Ambient => new[] { Open, Hot, SweepWarn, SweepActive, SweepPass, Sold, Lost, Dark };
    }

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

        public const string HumEvent = "derelict_hum";
        public const string GuildEvent = "guild_encounter";
        public const string SweepEvent = "first_hunter_sweep";
        public const string WallEvent = "derelict_wall";
        public const string MargueriteEvent = "marguerite_call";
        public const string DockedEvent = "marguerite_docked";
        public const string SilentEvent = "marguerite_silent";
        public const string WarnedEvent = "marguerite_warned";
        public const string CrossingEvent = "amber_crossing";

        public const string BankedReactor = "banked_reactor";
        public const string SlowCrucible = "slow_crucible";
        public const string LayeredBaffles = "layered_baffles";
        public const string DecoyRack = "decoy_rack";

        static List<LineDef> Says(params LineDef[] lines) => new List<LineDef>(lines);
        static List<string> All(params string[] flags) => new List<string>(flags);
        static List<EventChoiceDef> Continue(string label) => new List<EventChoiceDef> { new EventChoiceDef { Label = label } };

        public static ChapterDefinition Create() => new ChapterDefinition
        {
            Nodes = new List<SectorNodeDef>
            {
                new SectorNodeDef
                {
                    Id = Pocket, DisplayName = "Dense Gas Pocket", ShortName = "Gas Pocket", Type = SectorType.NebulaPocket,
                    Description = "Ionised gas, thick enough to swallow a reactor's heat. The best cover in the Shallows.",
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
                }
            },
            Modules = new List<ShipModuleDef>
            {
                new ShipModuleDef { Id = "cold_drive", DisplayName = "Cold Drive", Slot = ModuleSlot.Drive, NoiseDelta = 5f, StartsInstalled = true },
                new ShipModuleDef { Id = "matte_baffles", DisplayName = "Matte Baffles", Slot = ModuleSlot.HullStealth, NoiseDelta = -2f, StartsInstalled = true },
                new ShipModuleDef { Id = BankedReactor, DisplayName = "Banked Reactor", Slot = ModuleSlot.Drive, AlloyCost = 8, NoiseDelta = 5f, UpkeepDelta = -1, DriftCostDelta = 2,
                    Benefit = "Burns 1 isotope a turn, not 2.", Drawback = "Drifting costs 3 isotopes, not 1." },
                new ShipModuleDef { Id = SlowCrucible, DisplayName = "Slow Crucible", Slot = ModuleSlot.Refinery, AlloyCost = 8, NoiseDelta = 4f, QuietYieldDelta = 2,
                    Benefit = "Quiet harvests bring in 2 more.", Drawback = "The hull runs louder every turn." },
                new ShipModuleDef { Id = LayeredBaffles, DisplayName = "Layered Baffles", Slot = ModuleSlot.HullStealth, AlloyCost = 10, NoiseDelta = -8f, HotYieldDelta = -4,
                    Benefit = "The hull cools faster every turn.", Drawback = "Hot harvests bring in 4 less." },
                new ShipModuleDef { Id = DecoyRack, DisplayName = "Decoy Rack", Slot = ModuleSlot.CommsWeapon, AlloyCost = 12, IsDecoy = true,
                    Benefit = "Draws the next sweep's ping away.", Drawback = "Works once, then the rack is empty." }
            },
            Enclave = new EnclaveDef { Id = "whispering_guild", DisplayName = "The Whispering Guild", NodeId = Guild },
            // Order is priority: when two could appear at once, the first in the list does.
            Events = new List<ChapterEventDef>
            {
                new ChapterEventDef
                {
                    Id = SweepEvent, Title = "Something Is Listening", RequiresFlags = All(Flags.SweepWarned),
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
                    Choices = new List<EventChoiceDef>
                    {
                        new EventChoiceDef { Label = "Answer", Detail = "They come aboard. Signature {noise} now, and the Vesper runs louder every turn.",
                            NoiseDelta = 14, SetFlag = Flags.Answered, ResultText = "The Marguerite turns towards you.", Lines = Says(Script.MargueriteAnswer) },
                        new EventChoiceDef { Label = "Stay silent", Detail = "Nothing changes aboard the Vesper.",
                            SetFlag = Flags.StayedSilent, ResultText = "The channel stays open. Nobody speaks." },
                        new EventChoiceDef { Label = "Pay the Guild to warn them", Detail = "{alloy} alloy. The Guild carries the words, not you.",
                            AlloyDelta = -6, DistrustAlloyDelta = -6, SetFlag = Flags.GuildWarned, ResultText = "The Guild takes your alloy and your words.", Lines = Says(Script.MargueriteGuild) }
                    }
                },
                new ChapterEventDef
                {
                    Id = DockedEvent, Title = "Forty Aboard", MinTurn = 8, AfterEventId = MargueriteEvent, RequiresFlags = All(Flags.Answered), RaisesFlags = All(Flags.MargueriteResolved),
                    Note = "The Marguerite is docked. Forty people are aboard, and the Vesper runs louder with them. Her transmitter is off.",
                    Choices = Continue("Carry on")
                },
                new ChapterEventDef
                {
                    Id = SilentEvent, Title = "The Marguerite", MinTurn = 8, AfterEventId = MargueriteEvent, RequiresFlags = All(Flags.StayedSilent), RaisesFlags = All(Flags.MargueriteResolved),
                    Lines = Says(Script.MargueriteSilent, Script.MargueriteList),
                    Choices = Continue("Carry on")
                },
                new ChapterEventDef
                {
                    Id = WarnedEvent, Title = "No Word", MinTurn = 8, AfterEventId = MargueriteEvent, RequiresFlags = All(Flags.GuildWarned), RaisesFlags = All(Flags.MargueriteResolved),
                    Note = "The calling has stopped. The Guild took your warning out. Nobody can tell you whether it arrived.",
                    Choices = Continue("Carry on")
                },
                new ChapterEventDef
                {
                    Id = GuildEvent, Title = "The Whispering Guild", MinTurn = 3, EarlyFlag = Flags.GuildContact, FocusNodeId = Guild, RaisesFlags = All(Flags.GuildContact),
                    Lines = Says(Script.Guild),
                    Choices = new List<EventChoiceDef>
                    {
                        new EventChoiceDef { Label = "Share your position", Detail = "Trades cost 6 alloy, not 10. Someone else may learn where you are.",
                            TrustDelta = 30, SetFlag = Flags.SharedCoordinates, ResultText = "The Guild has your position.", Lines = Says(Script.GuildShare) },
                        new EventChoiceDef { Label = "Spoof your signal, steal their map", Detail = "The derelict yields 60% more. Signature {noise}. The Guild will sell you no more fuel.",
                            TrustDelta = -60, NoiseDelta = 10, SetFlag = Flags.SalvageMap, ResultText = "Their salvage map opens across the bridge.", Lines = Says(Script.GuildSpoof) }
                    }
                },
                new ChapterEventDef
                {
                    Id = HumEvent, Title = "The Hum", RequiresFlags = All(Flags.Scanned(Derelict)), FocusNodeId = Derelict,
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
                    Id = WallEvent, Title = "The Wall", RequiresFlags = All(Flags.SweepSurvived), AfterEventId = HumEvent, FocusNodeId = Derelict,
                    Lines = Says(Script.Wall),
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
                    Id = CrossingEvent, Title = "The Crossing", RequiresFlags = All(Flags.MargueriteResolved), RequiresFullHolds = true, Repeats = true, NotNearSweep = true,
                    Lines = Says(Script.Cross),
                    Choices = new List<EventChoiceDef>
                    {
                        new EventChoiceDef { Label = "Go", Detail = "Leave for the Amber Drift, loudly. Ends the chapter.",
                            NoiseDelta = 40, Result = ChoiceResult.BeginChapterTwo, ResultText = "The Vesper leaves the Shallows." },
                        new EventChoiceDef { Label = "Stay", Detail = "Stay dark here until turn 10 is over.",
                            ResultText = "Not yet." }
                    }
                }
            }
        };
    }
}
