using System.Collections.Generic;
using static Aetherdrift.Core.Write;

namespace Aetherdrift.Core
{
    /// <summary>Chapter 3, "Echoes of the Silenced": a game of timing under a shadow that moves.</summary>
    public static class ChapterThreeContent
    {
        public const string Near = "quay_near", Gantry = "quay_gantry", Middle = "quay_middle", Slips = "quay_slips", Far = "quay_far", Rival = "rival_ship";

        public const string ShadowEvent = "arc_shadow", RecordOneEvent = "record_one", RecordTwoEvent = "record_two", RecordThreeEvent = "record_three", ProofEvent = "record_proof",
            ThreatEvent = "threat", ReturnEvent = "threat_returns", ListEvent = "roes_list", NameEvent = "one_left_off", CoreEvent = "centrepiece", RoughCoreEvent = "centrepiece_rough", HomeEvent = "home";

        /// <summary>Full price of the centrepiece, and what comes off it.</summary>
        const int CorePrice = 40, PathCut = 12, DrawingCut = 6, RecordCut = 3;

        static readonly Condition CoreBuilt = Any(Flags.CoreGhost, Flags.CoreApex, Flags.CoreBroker, Flags.CoreJudas);
        static Condition NoCore() => Not(Flags.CoreGhost, Flags.CoreApex, Flags.CoreBroker, Flags.CoreJudas);

        static EventChoiceDef Core(string label, string detail, string core, string path, string module, string result, bool rough)
        {
            var c = new EventChoiceDef
            {
                Label = label, SetFlag = core, GivesModuleId = module, Sfx = Cues.ModuleLock, ResultText = result,
                Detail = rough ? "All your alloy. " + detail : "{alloy} alloy. " + detail
            };
            if (rough) { c.TakesAllAlloy = true; c.Extras = Of(Extra(new Condition(), flag: Flags.CoreRough)); }
            else
            {
                c.AlloyDelta = -CorePrice;
                c.Extras = Of(Extra(If(path), alloy: PathCut), Extra(If(Flags.KeptDrawing), alloy: DrawingCut),
                    Extra(If(Flags.RecordOne), alloy: RecordCut), Extra(If(Flags.RecordTwo), alloy: RecordCut), Extra(If(Flags.RecordThree), alloy: RecordCut));
            }
            if (core == Flags.CoreBroker) { c.Needs = Not(Flags.BrokerClosed); c.NeedsText = "There are not three peoples left to join it."; }
            return c;
        }

        static List<EventChoiceDef> Cores(bool rough)
        {
            var list = Of(
                Core("Phase Baffle Core", "To make no sound at all.", Flags.CoreGhost, Flags.PathGhost, Shipyard.PhaseBaffleCore, "It locks, and the hull stops ringing.", rough),
                Core("Deterrence Array", "To be heard, and to answer.", Flags.CoreApex, Flags.PathApex, Shipyard.DeterrenceArray, "It locks. Nobody stands near it for long.", rough),
                Core("Nebula Mesh Spire", "To hide each other. Needs three peoples.", Flags.CoreBroker, Flags.PathBroker, Shipyard.NebulaMeshSpire, "It locks, and begins to listen for friends.", rough),
                Core("Judas Relay", "To make somebody else heard.", Flags.CoreJudas, Flags.PathJudas, Shipyard.JudasRelay, "It locks. Halloran washes his hands.", rough));
            if (!rough) list.Add(new EventChoiceDef { Label = "Not yet", Detail = "He will ask again next turn.", ResultText = "The spine stays open to the dark." });
            return list;
        }

        static EventChoiceDef Pay(int alloy) => new EventChoiceDef { Label = "Pay the tribute", Detail = "{alloy} alloy. They may well come back.", AlloyDelta = -alloy, SetFlag = Flags.TributePaid, Extras = Of(Extra(new Condition(), flag: "now_threat_over")), Lines = Of(Say("ch3_threat_paid")) };

        public static ChapterDefinition Create() => new ChapterDefinition
        {
            Id = "chapter_3", Number = 3, Title = "Echoes of the Silenced", Look = "rim", Bed = "rim_bed", StartNodeId = Near, FreeScanFlag = Flags.Answered, FullHoldsCross = true,
            Balance = new Balance
            {
                TurnsToSurvive = 12, SweepTurns = Of(4, 7, 9, 12), SweepNotice = 2, WorkWhereAnchored = true,
                StartingIsotopes = 12, IsotopeCap = 18, StartingAlloy = 8, AlloyCap = 16, PoorIsotopes = 8, PoorAlloy = 4,
                VentDriftNoise = 10f, LoudNotice = 1, BaseDecay = 12f, HotNoise = 30f, StartingSignature = 20f, SweepPing = 38f, LaterSweepPing = 4f, CrossingIsotopes = 14, CrossingAlloy = 0, OpenSpaceCamouflage = 0f, CamouflageDecay = 8f
            },
            Shadow = new ShadowDef { Enabled = true, Path = Of(Near, Gantry, Middle, Slips, Far), LightHeat = 3f },
            Records = new RecordsDef { Enabled = true, Places = Of(Near, Middle, Far), QuickFlag = Flags.BoardedDerelict, Flags = Of(Flags.RecordOne, Flags.RecordTwo, Flags.RecordThree) },
            Voice = new SweepVoice { Active = Script.SweepActive, Pass = Script.SweepPass },
            Orders = new OrderTexts
            {
                ProbeHere = "It is here, and we are in the light. Do nothing.", DecoyWaiting = "A decoy will meet the probe. Keep the hull cool.", Hide = "We are too loud for the light. Be in the shadow when it comes.",
                CoolDown = "We are too loud. Let the hull cool.", Ready = "Cool enough to risk the light, if we do nothing.", TooLoud = "We are too loud. There is nothing here to soak it up.",
                LowFuel = "Fuel is almost gone. There are tanks at the Gantry.", LastTurn = "Last turn. Keep still, and it is done.", MayLeave = "There is fuel enough. We can go home.", TooSoon = "There is fuel enough."
            },
            LeaveWhen = If(Flags.RecordThree),
            OrderLines = Of(
                new TextDef("Send a drone along the docks. There is writing on the walls.", Not(Flags.Scanned(Near), Flags.Scanned(Middle), Flags.Scanned(Far))),
                new TextDef("Read the walls, and find alloy for Halloran.", NoCore().But(Flags.RecordThree)),
                new TextDef("Find alloy. Halloran has the spine open.", NoCore()),
                new TextDef("Read the last of the walls before we go.", Not(Flags.RecordThree))),
            OpenLines = Of(Say("ch3_open")),
            LostLine = Say("ch3_lost"),
            CrossedTitle = "Home", CrossedText = "The Vesper turns towards the one note she knows.",
            ClockTitle = "Home, Poor", ClockText = "Twelve turns in the light is enough. On every wall the far docks went quiet first, and nobody turned the light off. The same light is still on, at home. The Vesper turns towards it with what she has.",
            LostTitle = "Extinguished", LostText = "The Long Quay is quiet again.",
            SummaryLines = Of(
                new TextDef("You paid to be left alone.", If(Flags.TributePaid)), new TextDef("You put them out. It took four minutes.", If(Flags.RivalSilenced)), new TextDef("The Choir stood beside you.", If(Flags.RivalFaced)),
                new TextDef("The names were read.", If(Flags.NamesRead)), new TextDef("Roe kept the list.", If(Flags.ListKept)), new TextDef("Roe burned the list.", If(Flags.ListBurned))),
            Factions = Of(Peoples.Guild(), Peoples.Cinder(), Peoples.Choir(), Peoples.Marguerite()),
            Modules = Shipyard.All(),
            Nodes = Of(
                new SectorNodeDef { Id = Near, DisplayName = "The Near Docks", ShortName = "Near Docks", Type = SectorType.Derelict, Position = new SimVector(-12f, -0.8f, 12f),
                    Description = "The first arc of the Long Quay. Berths for ten thousand ships, all open to the sky.", CamouflageBonus = 0.05f, AlloyYield = 9, Reserves = 60 },
                new SectorNodeDef { Id = Gantry, DisplayName = "The Fuel Gantry", ShortName = "Gantry", Type = SectorType.DeadStar, Position = new SimVector(-7f, 1.2f, 20f),
                    Description = "Tanks the size of towns. There is a little left in the bottom of each.", CamouflageBonus = 0.05f, IsotopeYield = 14, StartsScanned = true },
                new SectorNodeDef { Id = Middle, DisplayName = "The Middle Docks", ShortName = "Middle Docks", Type = SectorType.Derelict, Position = new SimVector(1f, 2.6f, 25f),
                    Description = "The second arc. The walls are cut from end to end with fine lines.", CamouflageBonus = 0.05f, AlloyYield = 10, Reserves = 60 },
                new SectorNodeDef { Id = Slips, DisplayName = "The Dry Slips", ShortName = "Slips", Type = SectorType.Derelict, Position = new SimVector(8f, 1f, 19f),
                    Description = "Where they built their own ships. Three are still on the blocks, half finished.", CamouflageBonus = 0.05f, AlloyYield = 13, Reserves = 50 },
                new SectorNodeDef { Id = Far, DisplayName = "The Far Docks", ShortName = "Far Docks", Type = SectorType.Derelict, Position = new SimVector(13f, -0.6f, 13f),
                    Description = "The last arc. These are the docks that went quiet first.", CamouflageBonus = 0.05f, AlloyYield = 9, Reserves = 60 },
                new SectorNodeDef { Id = Rival, DisplayName = "A Dark Hull", ShortName = "Visitor", Type = SectorType.Enclave, Position = new SimVector(3f, -2f, 9f), StartsScanned = true,
                    Description = "A ship with its lamps turned down, sitting where it can see you.", NoAnchor = "They would see you come.", AppearsWithFlag = "now_threat", LeavesWithFlag = "now_threat_over" }),
            Events = Of(
                new ChapterEventDef
                {
                    Id = ShadowEvent, Title = "The Shadow", MinTurn = 1, Lines = Of(Say("ch3_shadow")),
                    Note = "In the shadow a probe hears nothing. In the light you harvest 60% more, and every sound is heard.", Choices = Continue()
                },
                new ChapterEventDef { Id = RecordOneEvent, Title = "The First Record", When = If(Flags.RecordOne), Lines = Of(Say("ch3_record_one")), Note = "Halloran copies it down. What he builds next will cost 3 alloy less.",
                    Notes = Of(new TextDef("The crews learned this in the green wreck.", If(Flags.BoardedDerelict)), new TextDef("Nobody aboard has walked inside one before.", If(Flags.CutDerelict))), Choices = Continue() },
                new ChapterEventDef { Id = RecordTwoEvent, Title = "The Second Record", When = If(Flags.RecordTwo), Lines = Of(Say("ch3_record_two"), Say("ch3_signal")), Note = "3 alloy less again.", Choices = Continue() },
                new ChapterEventDef { Id = RecordThreeEvent, Title = "The Third Record", When = If(Flags.RecordThree), Lines = Of(Say("ch3_record_three"), Say("ch3_record_three_b")), Choices = Continue() },
                new ChapterEventDef
                {
                    Id = ProofEvent, Title = "The Key", When = If(Flags.RecordThree),
                    Lines = Of(Say("ch3_proof", If(Flags.KeptDrawing)), Say("ch3_noproof", If(Flags.BurnedDrawing))),
                    Notes = Of(new TextDef("Halloran lays Dace's drawing against the wall. Line for line. He folds it up again and says nothing.", Not(Flags.KeptDrawing, Flags.BurnedDrawing, Flags.CinderAbandoned)),
                        new TextDef("Halloran lays the copy from the Kiln against the wall. Line for line. He folds it up again and says nothing.", If(Flags.CinderAbandoned).But(Flags.KeptDrawing, Flags.BurnedDrawing)),
                        new TextDef("The copy from the Kiln has the lines, but no edges to fit. The panel you destroyed had them.", If(Flags.BurnedDrawing))),
                    Choices = Continue()
                },
                // One demand, whoever makes it. The first that fits comes, and the rest stay away.
                Threat(0, Flags.RivalGuild, If(Flags.DebtOpen), 12, Say("ch3_threat_guild"), "Your debt to the Guild is still open."),
                Threat(1, Flags.RivalCinder, If(Flags.CinderAbandoned), 12, Say("ch3_threat_cinder"), "It is Dace's own boat. There is nobody else left to send."),
                Threat(2, Flags.RivalGuild, If(Flags.SharedCoordinates), 12, Say("ch3_threat_guild"), "You told the Guild where you sleep."),
                Threat(3, Flags.RivalCinder, If(Flags.CinderRefused).But(Flags.CinderSaved), 9, null,
                    "A Scavenger cutter. Dace has not sent them. They want the share you refused, or they read out where you are sitting."),
                Threat(4, Flags.RivalAlone, new Condition(), 9, null,
                    "A Guild captain, acting alone. He wants alloy, or he reads out where you are sitting, on every channel. He sounds young."),
                new ChapterEventDef
                {
                    Id = ReturnEvent, Title = "They Come Back", MinTurn = 10, When = If(Flags.TributePaid), Note = "The same ship, the same question. They have worked out what you can afford.",
                    Choices = Of(
                        new EventChoiceDef { Label = "Pay again", Detail = "{alloy} alloy.", AlloyDelta = -5, ResultText = "They count it twice." },
                        new EventChoiceDef { Label = "Say no", Detail = "Signature {noise}. They shout, once, and run.", NoiseDelta = 26, ResultText = "Your name goes out on every channel, and stops." })
                },
                new ChapterEventDef
                {
                    Id = ListEvent, Title = "Roe's List", MinTurn = 7, Lines = Of(Say("ch3_list")),
                    Notes = Of(new TextDef("She has kept it for six years: every ship that called for help while Earth fell, and got no answer."), new TextDef("The boat Dace lost, covering you, is on it now.", Not(Flags.CinderAbandoned)), new TextDef("The Marguerite is on it too, in newer ink.", If(Flags.StayedSilent)), new TextDef("The Marguerite's passenger list is folded inside it.", If(Flags.Answered)),
                        new TextDef("There is a space left at the end.", If(Flags.GuildWarned))),
                    Choices = Of(
                        new EventChoiceDef { Label = "Read the names aloud", Detail = "Signature {noise}. One fewer action next turn.", NextTurnActionDelta = -1, NoiseDelta = -18, SetFlag = Flags.NamesRead, Lines = Of(Say("ch3_list_read")) },
                        new EventChoiceDef { Label = "Keep the list", Detail = "Nothing changes aboard the Vesper.", SetFlag = Flags.ListKept, Lines = Of(Say("ch3_list_kept")) },
                        new EventChoiceDef { Label = "Let her burn it", Detail = "One more action next turn. Nobody wants to sit still.", NextTurnActionDelta = 1, SetFlag = Flags.ListBurned, Lines = Of(Say("ch3_list_burned")) })
                },
                new ChapterEventDef
                {
                    Id = NameEvent, Title = "The One Left Off", MinTurn = 8, AfterEventId = ListEvent,
                    Lines = Of(Say("ch3_name_ship"), Say("ch3_name_found", If(Flags.Answered)), Say("ch3_name_lost", Not(Flags.Answered))), Choices = Continue()
                },
                new ChapterEventDef
                {
                    Id = RoughCoreEvent, Title = "The Spine", MinTurn = 12, When = NoCore(), Lines = Of(Say("ch3_core")),
                    Note = "There is no more time. He will build it from whatever is left, and it will be rough. It takes everything.", Choices = Cores(true)
                },
                new ChapterEventDef
                {
                    Id = CoreEvent, Title = "The Spine", MinTurn = 8, When = NoCore(), RequiresAffordable = true, Repeats = true, Lines = Of(Say("ch3_core")),
                    Note = "One great module. It cannot be changed, and it decides how this ends.", Choices = Cores(false)
                },
                new ChapterEventDef
                {
                    Id = HomeEvent, Title = "Home", When = new Condition { All = All(Flags.RecordThree), Any = CoreBuilt.Any }, RequiresFullHolds = true, Repeats = true, NotNearSweep = false, Lines = Of(Say("ch3_home")),
                    Note = "Whatever you mean to do, it is done there. Here and at home, everyone was put out, and the note was left playing.",
                    Choices = Of(
                        new EventChoiceDef { Label = "Go", Detail = "Leave for Earth. Ends the chapter.", Result = ChoiceResult.Cross, Sfx = Cues.Crossing, ResultText = "The Vesper turns for home." },
                        new EventChoiceDef { Label = "Stay", Detail = "Gather more first. Turn 12 is the last.", ResultText = "Not yet." })
                })
        };

        static ChapterEventDef Threat(int index, string rival, Condition when, int price, LineDef line, string note)
        {
            string faction = rival == Flags.RivalCinder ? Factions.Cinder : Factions.Guild;
            when.But("now_threat");
            return new ChapterEventDef
            {
                Id = ThreatEvent + "_" + index, Title = "The Threat", MinTurn = 5, When = when, FocusNodeId = Rival, RaisesFlags = All(rival, "now_threat"),
                Lines = line == null ? Of(Say("ch3_ines", If(Flags.Answered))) : Of(line, Say("ch3_ines", If(Flags.Answered))), Note = note,
                Choices = Of(
                    Pay(price),
                    new EventChoiceDef { Label = "Put them out, quietly", Detail = "+14 alloy, cut from what is left. Signature {noise}.", AlloyDelta = 14, NoiseDelta = 16, SetFlag = Flags.RivalSilenced,
                        Extras = Of(Extra(new Condition(), flag: "now_threat_over"), Extra(If(Flags.PathApex), noise: -10f)), Trust = Trust(faction, -60), Sfx = Cues.LightsOff,
                        Lines = Of(Say("ch3_threat_silenced"), Say("ch3_ines_after", If(Flags.Answered))), ResultText = "The lamps on the dark hull go out, one after another." },
                    new EventChoiceDef { Label = "Call the Choir to stand with you", Detail = "{isotopes} isotopes for their crossing. One fewer action next turn.", IsotopeDelta = -4, NextTurnActionDelta = -1, SetFlag = Flags.RivalFaced,
                        Extras = Of(Extra(new Condition(), flag: "now_threat_over"), Extra(If(Flags.KeptVigil), isotopes: 2)), Trust = Trust(Factions.Choir, 20), Lines = Of(Say("ch3_threat_faced")), ResultText = "Eleven hulls say nothing. The dark hull counts its witnesses, and goes." })
            };
        }
    }
}
