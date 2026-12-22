using System.Collections.Generic;
using System.Linq;

namespace Aetherdrift.Core
{
    /// <summary>Everything that can be fitted to the Vesper in any chapter, so what she carries always makes sense to the next one.</summary>
    public static class Shipyard
    {
        public const string BankedReactor = "banked_reactor", SlowCrucible = "slow_crucible", LayeredBaffles = "layered_baffles", DecoyRack = "decoy_rack";
        /// <summary>What Halloran builds on his one bench in Chapter 2.</summary>
        public const string BenchBaffles = "bench_baffles", BenchLance = "bench_lance", BenchRelays = "bench_relays", BenchBeacons = "bench_beacons";
        /// <summary>What a night with the Choir teaches the crew.</summary>
        public const string QuietHabit = "quiet_habit";
        /// <summary>The centrepiece, one of four.</summary>
        public const string PhaseBaffleCore = "phase_baffle_core", DeterrenceArray = "deterrence_array", NebulaMeshSpire = "nebula_mesh_spire", JudasRelay = "judas_relay";

        public static List<ShipModuleDef> All() => new List<ShipModuleDef>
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
                Benefit = "Draws the next sweep's ping away.", Drawback = "Works once, then the rack is empty." },

            new ShipModuleDef { Id = BenchBaffles, DisplayName = "Halloran's Baffles", Slot = ModuleSlot.Bench, NoiseDelta = -4f, FromStory = true,
                Benefit = "The hull cools faster every turn." },
            new ShipModuleDef { Id = BenchLance, DisplayName = "Relic Lance", Slot = ModuleSlot.Bench, WreckYieldDelta = 3, NoiseDelta = 2f, FromStory = true,
                Benefit = "Every harvest of alloy brings in 3 more.", Drawback = "The hull runs a little louder." },
            new ShipModuleDef { Id = BenchRelays, DisplayName = "Mesh Relays", Slot = ModuleSlot.Bench, TradeDiscount = 3, HearsNextStep = true, FromStory = true,
                Benefit = "Others pass word of the probe. Trades cost 3 alloy less." },
            new ShipModuleDef { Id = BenchBeacons, DisplayName = "False Beacons", Slot = ModuleSlot.Bench, SetsBeacons = true, FromStory = true,
                Benefit = "A beacon can turn the probe's head.", Drawback = "Each one costs alloy." },
            new ShipModuleDef { Id = QuietHabit, DisplayName = "The Choir's Habit", Slot = ModuleSlot.Learned, NoiseDelta = -3f, FromStory = true,
                Benefit = "The crew have learned to be quieter." },

            new ShipModuleDef { Id = PhaseBaffleCore, DisplayName = "Phase Baffle Core", Slot = ModuleSlot.Spine, NoiseDelta = -8f, FromStory = true, Benefit = "The hull all but stops ringing." },
            new ShipModuleDef { Id = DeterrenceArray, DisplayName = "Deterrence Array", Slot = ModuleSlot.Spine, FromStory = true, Benefit = "It can be fired once." },
            new ShipModuleDef { Id = NebulaMeshSpire, DisplayName = "Nebula Mesh Spire", Slot = ModuleSlot.Spine, FromStory = true, Benefit = "Ships that trust each other can hide each other." },
            new ShipModuleDef { Id = JudasRelay, DisplayName = "Judas Relay", Slot = ModuleSlot.Spine, FromStory = true, Benefit = "It can carry the Lantern's heart." }
        };
    }

    /// <summary>The peoples, with the terms they keep in every chapter. Only where they are changes.</summary>
    public static class Peoples
    {
        public static FactionDef Guild(string nodeId = "") => new FactionDef
        {
            Id = Factions.Guild, DisplayName = "The Whispering Guild", NodeId = nodeId, Trades = nodeId != "", DiscountFlag = Flags.SharedCoordinates, ContactFlag = Flags.GuildContact
        };
        public static FactionDef Cinder(string nodeId = "") => new FactionDef { Id = Factions.Cinder, DisplayName = "The Cinder Scavengers", NodeId = nodeId };
        public static FactionDef Choir(string nodeId = "") => new FactionDef { Id = Factions.Choir, DisplayName = "The Quiet Choir", NodeId = nodeId };
        public static FactionDef Marguerite() => new FactionDef { Id = Factions.Marguerite, DisplayName = "The people of the Marguerite" };
    }

    /// <summary>The whole game, in order.</summary>
    public static class StoryContent
    {
        public static List<ChapterDefinition> Chapters() => new List<ChapterDefinition> { ChapterOneContent.Create(), ChapterTwoContent.Create(), ChapterThreeContent.Create() }
            .Concat(ChapterFourContent.All()).ToList();
    }

    /// <summary>Short words for writing chapters down.</summary>
    static class Write
    {
        public static List<T> Of<T>(params T[] items) => new List<T>(items);
        public static List<string> All(params string[] flags) => new List<string>(flags);
        public static Condition If(params string[] flags) => new Condition { All = All(flags) };
        public static Condition Not(params string[] flags) => new Condition { None = All(flags) };
        public static Condition Any(params string[] flags) => new Condition { Any = All(flags) };
        public static Condition But(this Condition c, params string[] flags) { c.None.AddRange(flags); return c; }
        /// <summary>A recorded line, said only when the condition holds.</summary>
        public static LineDef Say(string voiceId, Condition when = null) { var l = Script.Say(voiceId); if (when != null) l.When = when; return l; }
        public static List<EventChoiceDef> Continue(string label = "Carry on") => Of(new EventChoiceDef { Label = label });
        public static List<TrustChange> Trust(string faction, int delta) => Of(new TrustChange(faction, delta));
        public static ChoiceExtra Extra(Condition when, int alloy = 0, int isotopes = 0, float noise = 0f, string flag = "") =>
            new ChoiceExtra { When = when, AlloyDelta = alloy, IsotopeDelta = isotopes, NoiseDelta = noise, SetFlag = flag };
    }
}
