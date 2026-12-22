using System;
using System.Collections.Generic;

namespace Aetherdrift.Core
{
    public enum SectorType { NebulaPocket, Derelict, Enclave, DeadStar, Lifeboat, SilentArk, Shelter }
    public enum ModuleSlot { Drive, Refinery, Sensor, HullStealth, CommsWeapon, Bench, Spine, Learned }
    public enum HarvestMode { Quiet, Hot }
    /// <summary>How a chapter finished. None while it is being played.</summary>
    public enum Outcome { None, Crossed, CrossedPoor, Lost, Ending }
    public enum EndingId { None, Ghost, Apex, Broker, Judas }
    /// <summary>Clear; a probe may reach the ship next turn; a probe is on the ship now.</summary>
    public enum SweepPhase { Clear, Warned, Active }
    public enum ChoiceResult { None, Cross }
    /// <summary>How sure the crew are that the walking probe goes somewhere next.</summary>
    public enum Chance { None, Unlikely, Even, Likely, Certain }

    /// <summary>Engine-free vector; the Unity layer converts it to Vector3.</summary>
    [Serializable]
    public struct SimVector
    {
        public float X, Y, Z;
        public SimVector(float x, float y, float z) { X = x; Y = y; Z = z; }
    }

    /// <summary>Holds when every flag in All is set, at least one in Any (if there are any), none in None, and trust is in range.</summary>
    [Serializable]
    public class Condition
    {
        public List<string> All = new List<string>();
        public List<string> Any = new List<string>();
        public List<string> None = new List<string>();
        /// <summary>Faction whose trust must lie between MinTrust and MaxTrust. Empty means trust does not matter.</summary>
        public string Faction = "";
        public int MinTrust = -100;
        public int MaxTrust = 100;
    }

    /// <summary>Words somebody says. VoiceId is the line's id in Story/voice-lines.csv; Text is the script without its tags.</summary>
    [Serializable]
    public class LineDef
    {
        public string Speaker = "";
        public string VoiceId = "";
        public string Text = "";
        /// <summary>The line is only said when this holds. The manager filters; the screen never needs to look.</summary>
        public Condition When = new Condition();
        public LineDef() { }
        public LineDef(string voiceId, string speaker, string text) { VoiceId = voiceId; Speaker = speaker; Text = text; }
    }

    /// <summary>Unspoken text that depends on what the player did.</summary>
    [Serializable]
    public class TextDef
    {
        public Condition When = new Condition();
        public string Text = "";
        public TextDef() { }
        public TextDef(string text, Condition when = null) { Text = text; if (when != null) When = when; }
    }

    /// <summary>A change to a place that depends on what the player did.</summary>
    [Serializable]
    public class PlaceChange
    {
        public Condition When = new Condition();
        public float Camouflage;
        public int Yield;
        /// <summary>Added to 1 to scale the noise of working here.</summary>
        public float WorkNoise;
        /// <summary>Added to the place's own noise, which the walking probe follows.</summary>
        public float Ambient;
    }

    [Serializable]
    public class SectorNodeDef
    {
        public string Id = "";
        public string DisplayName = "";
        /// <summary>Fits a tab on a phone held upright.</summary>
        public string ShortName = "";
        public string Description = "";
        public SectorType Type;
        public SimVector Position;
        /// <summary>0-1 share of emitted noise absorbed while the Vesper is anchored here.</summary>
        public float CamouflageBonus;
        public int IsotopeYield;
        public int AlloyYield;
        /// <summary>Total units that can be harvested. Zero or less means inexhaustible.</summary>
        public int Reserves;
        public bool StartsScanned;
        /// <summary>The node is only on the map while the first flag is set and the second is not. Empty means always.</summary>
        public string AppearsWithFlag = "";
        public string LeavesWithFlag = "";
        /// <summary>Why the Vesper cannot anchor here. Empty means she can.</summary>
        public string NoAnchor = "";
        /// <summary>How loud other people make this place. A walking probe follows it.</summary>
        public float Ambient;
        /// <summary>Sound that plays while the Vesper is anchored here; an AudioDirector loop id.</summary>
        public string Loop = "";
        public List<PlaceChange> Changes = new List<PlaceChange>();
        public int ChapterTag = 1;
    }

    [Serializable]
    public class ShipModuleDef
    {
        public string Id = "";
        public string DisplayName = "";
        /// <summary>What it does and what it costs you, in one line each.</summary>
        public string Benefit = "";
        public string Drawback = "";
        /// <summary>Fitting a module replaces whatever was in its slot, except in Learned.</summary>
        public ModuleSlot Slot;
        /// <summary>Part of the ship from the start, so not offered as a refit.</summary>
        public bool StartsInstalled;
        /// <summary>Comes from a story choice, so never sold in the yard.</summary>
        public bool FromStory;
        public int AlloyCost;
        public int IsotopeOutput;
        public int AlloyOutput;
        /// <summary>Noise added (or removed) every turn.</summary>
        public float NoiseDelta;
        public int UpkeepDelta;
        public int DriftCostDelta;
        public int QuietYieldDelta;
        public int HotYieldDelta;
        /// <summary>Added to every harvest of alloy.</summary>
        public int WreckYieldDelta;
        /// <summary>Taken off the alloy price of every trade.</summary>
        public int TradeDiscount;
        /// <summary>Other ships pass word along, so the crew know for certain where the walking probe goes next.</summary>
        public bool HearsNextStep;
        /// <summary>Can set false beacons to turn a probe.</summary>
        public bool SetsBeacons;
        /// <summary>Draws one sweep's ping away, then is gone.</summary>
        public bool IsDecoy;
    }

    /// <summary>A people the Vesper deals with. Trust, prices and debts belong to the faction, in every chapter.</summary>
    [Serializable]
    public class FactionDef
    {
        public string Id = "";
        public string DisplayName = "";
        /// <summary>Where they are in this chapter. Empty if they cannot be visited.</summary>
        public string NodeId = "";
        public bool Trades;
        /// <summary>Trust on first meeting. Later chapters keep what the player earned.</summary>
        public int StartingTrust;
        public int TradeAlloyCost = 10;
        public int DiscountAlloyCost = 6;
        /// <summary>Flag that earns the discount.</summary>
        public string DiscountFlag = "";
        /// <summary>Flag that must be set before they will trade.</summary>
        public string ContactFlag = "";
        public int TradeIsotopes = 12;
        /// <summary>Below this trust the faction refuses to trade.</summary>
        public int BetrayalRiskThreshold = -20;
    }

    [Serializable]
    public class TrustChange
    {
        public string Faction = "";
        public int Delta;
        public TrustChange() { }
        public TrustChange(string faction, int delta) { Faction = faction; Delta = delta; }
    }

    /// <summary>Extra cost, gain or flag of a choice that applies only when the condition holds.</summary>
    [Serializable]
    public class ChoiceExtra
    {
        public Condition When = new Condition();
        public int IsotopeDelta;
        public int AlloyDelta;
        public float NoiseDelta;
        public string SetFlag = "";
    }

    [Serializable]
    public class EventChoiceDef
    {
        public string Label = "";
        /// <summary>Plain rules text. {noise}, {alloy} and {isotopes} are filled in with what the choice does right now.</summary>
        public string Detail = "";
        public string ResultText = "";
        /// <summary>What is said once it is chosen.</summary>
        public List<LineDef> Lines = new List<LineDef>();
        /// <summary>AudioDirector.Sfx id; empty for an ordinary tap.</summary>
        public string Sfx = "";
        public int IsotopeDelta;
        public int AlloyDelta;
        public float NoiseDelta;
        public List<TrustChange> Trust = new List<TrustChange>();
        public List<ChoiceExtra> Extras = new List<ChoiceExtra>();
        public int NextTurnActionDelta;
        public string SetFlag = "";
        public string ClearFlag = "";
        /// <summary>Module fitted, free, by this choice.</summary>
        public string GivesModuleId = "";
        public string MoveToNodeId = "";
        /// <summary>The walking probe comes to the Vesper next.</summary>
        public bool DrawsProbe;
        /// <summary>Takes all the alloy there is, however little, instead of being refused.</summary>
        public bool TakesAllAlloy;
        /// <summary>Hands the choice to the chapter's own mechanic, with this word.</summary>
        public string Signal = "";
        /// <summary>The choice is shown but refused, with NeedsText as the reason, unless this holds.</summary>
        public Condition Needs = new Condition();
        public string NeedsText = "";
        public ChoiceResult Result;
    }

    [Serializable]
    public class ChapterEventDef
    {
        public string Id = "";
        public string Title = "";
        /// <summary>The spoken words on the card, in order.</summary>
        public List<LineDef> Lines = new List<LineDef>();
        /// <summary>Unspoken text: what the player needs to know to choose.</summary>
        public string Note = "";
        /// <summary>Added to Note, in order, when their conditions hold.</summary>
        public List<TextDef> Notes = new List<TextDef>();
        /// <summary>Contact the camera glances at while the card is up.</summary>
        public string FocusNodeId = "";
        /// <summary>Sound cue raised as the card appears.</summary>
        public string Cue = "";
        public int MinTurn;
        /// <summary>Only once the holds meet Balance.CrossingIsotopes and CrossingAlloy.</summary>
        public bool RequiresFullHolds;
        /// <summary>Only once something other than the last choice can be afforded.</summary>
        public bool RequiresAffordable;
        public float MinNoise;
        public Condition When = new Condition();
        /// <summary>Another event that must have been seen on an earlier turn.</summary>
        public string AfterEventId = "";
        /// <summary>Flags set as the card appears.</summary>
        public List<string> RaisesFlags = new List<string>();
        /// <summary>Offered again on later turns, once a turn, instead of once a chapter.</summary>
        public bool Repeats;
        /// <summary>Held back while a probe is here or may be next turn.</summary>
        public bool NotNearSweep;
        /// <summary>Flag that satisfies the trigger at once, bypassing MinTurn.</summary>
        public string EarlyFlag = "";
        public List<EventChoiceDef> Choices = new List<EventChoiceDef>();
    }

    [Serializable]
    public class Balance
    {
        /// <summary>The chapter's last turn.</summary>
        public int TurnsToSurvive = 10;
        public int ActionsPerTurn = 2;
        /// <summary>Stores on arrival. A ship that crossed with less than these keeps these; one with more keeps up to the caps.</summary>
        public int StartingIsotopes = 10;
        public int StartingAlloy = 4;
        public int IsotopeCap = 10;
        public int AlloyCap = 4;
        /// <summary>Stores on arrival when the last chapter ended with the clock.</summary>
        public int PoorIsotopes = 10;
        public int PoorAlloy = 4;
        public float StartingSignature = 18f;
        public float OpenSpaceCamouflage = 0.1f;
        public int IsotopeUpkeep = 2;
        public float StarvedNoise = 14f;
        public float BaseDecay = 5f;
        public float CamouflageDecay = 8f;
        public float RestDecay = 6f;
        public float ScanNoise = 5f;
        public int ScanIsotopeCost = 1;
        public float QuietNoise = 9f;
        public float HotNoise = 36f;
        public float QuietYieldFactor = 0.5f;
        /// <summary>Extra units per harvest while the Vesper is anchored at the contact she is working.</summary>
        public int AnchoredYieldBonus = 2;
        /// <summary>Work can only be done where the Vesper is anchored.</summary>
        public bool WorkWhereAnchored;
        public float TradeNoise = 5f;
        public float DriftNoise = 6f;
        public int DriftIsotopeCost = 1;
        /// <summary>Without the fuel to drift, the ship may still move on her vents, this much louder. 0 means she cannot.</summary>
        public float VentDriftNoise;
        public float RefitNoise = 5f;
        public int PostAlloyCost = 6;
        public float PostDeployNoise = 4f;
        /// <summary>Noise each listening post adds every turn.</summary>
        public float PostNoise = 2f;
        /// <summary>Share of a ping that still reaches the Vesper beside one of her own posts.</summary>
        public float PostPingFactor = 0.6f;
        /// <summary>Noise the Hunters' probe provokes when a sweep begins.</summary>
        public float SweepPing = 26f;
        /// <summary>Each sweep after the first is stronger by this much, once.</summary>
        public float LaterSweepPing = 12f;
        public float SweepNoiseMultiplier = 1.5f;
        public float SoldOutPing = 12f;
        public float SalvageMapFactor = 1.6f;
        /// <summary>Alloy per harvest that a crew aboard the derelict adds.</summary>
        public int BoardedYieldBonus = 2;
        /// <summary>Noise every turn with the Marguerite docked.</summary>
        public float MargueriteNoise = 5f;
        public float LoudSignature = 65f;
        public int CrossingIsotopes = 22;
        public int CrossingAlloy = 50;
        /// <summary>Turns a sweep that crosses the whole sector is active.</summary>
        public List<int> SweepTurns = new List<int> { 5, 9 };
        /// <summary>Turns of notice the crew have of a crossing sweep. A listening post gives one more.</summary>
        public int SweepNotice = 1;
        public int BeaconAlloyCost = 5;
        /// <summary>Turns of warning when a full signature brings a crossing sweep early; 0 for the usual notice.</summary>
        public int LoudNotice;
    }

    // ---- What a chapter adds. Each block is ignored unless Enabled. ----------

    /// <summary>What is said around a probe, in every kind of sweep. A line with no VoiceId is not said.</summary>
    [Serializable]
    public class SweepVoice
    {
        public LineDef Warn = new LineDef();
        public LineDef Active = new LineDef();
        public LineDef Pass = new LineDef();
        /// <summary>Said once, and SoldOutPing added, when the player shared the ship's position.</summary>
        public LineDef Sold = new LineDef();
    }

    [Serializable]
    public class Lane
    {
        public string A = "", B = "";
        public Lane() { }
        public Lane(string a, string b) { A = a; B = b; }
    }

    /// <summary>A sweep that walks from place to place, one each turn, towards whatever is loudest.</summary>
    [Serializable]
    public class WalkDef
    {
        public bool Enabled;
        public List<Lane> Lanes = new List<Lane>();
        public string FirstPlaceId = "";
        public int FirstTurn = 6;
        public int Steps = 4;
        /// <summary>Turn it comes back, at the loudest place; 0 for never.</summary>
        public int ReturnTurn;
        /// <summary>The walk starts a turn sooner when this flag is set.</summary>
        public string SoonerFlag = "";
        /// <summary>Share of the ship's signature that counts towards how loud her anchorage is.</summary>
        public float ShipShare = 0.6f;
        /// <summary>How much louder a place may be than the crew believe.</summary>
        public float Uncertainty = 14f;
        /// <summary>A place it has just left interests it less by this much.</summary>
        public float JustHeard = 20f;
    }

    /// <summary>A hidden refinery: anchor it, let it run, bank what it made before anything hears it.</summary>
    [Serializable]
    public class RefineryDef
    {
        public bool Enabled;
        public string NodeId = "";
        public string NeedsFlag = "";
        public int AnchorAlloyCost = 8;
        public float AnchorNoise = 8f;
        public float BankNoise = 8f;
        public float RunNoise = 5f;
        public int IsotopesPerTurn = 3;
        public int AlloyPerTurn = 4;
        /// <summary>More of each, for every turn it has been running without a break.</summary>
        public int GrowthPerTurn = 1;
        public float Noise = 14f;
        public float NoiseGrowth = 6f;
        /// <summary>Noise that reaches the Vesper every turn she is anchored beside it.</summary>
        public float NoiseBeside = 6f;
    }

    /// <summary>A shadow that moves one place each turn, and is the only cover there is.</summary>
    [Serializable]
    public class ShadowDef
    {
        public bool Enabled;
        /// <summary>Places in the order the shadow visits them.</summary>
        public List<string> Path = new List<string>();
        public float Cover = 0.7f;
        /// <summary>Noise the star adds at the end of a turn spent in its light.</summary>
        public float LightHeat = 5f;
        /// <summary>Extra share of every harvest in the light.</summary>
        public float LightYield = 0.6f;
    }

    /// <summary>Walls that can be read like a record.</summary>
    [Serializable]
    public class RecordsDef
    {
        public bool Enabled;
        public List<string> Places = new List<string>();
        public int ActionsNeeded = 2;
        /// <summary>One action is enough when this flag is set.</summary>
        public string QuickFlag = "";
        public float Noise = 4f;
        /// <summary>Flags set by the first, second and third record read, whichever walls they are on.</summary>
        public List<string> Flags = new List<string>();
    }

    [Serializable]
    public class PriceDef
    {
        public Condition When = new Condition();
        public int Alloy;
        public int Isotopes;
        /// <summary>Why they ask it, in a few words.</summary>
        public string Why = "";
    }

    /// <summary>One people in the Harbour.</summary>
    [Serializable]
    public class HarbourPeople
    {
        public string Faction = "";
        public string Name = "";
        public string NodeId = "";
        public Condition Here = new Condition();
        /// <summary>First price whose condition holds is the one they ask to join the mesh.</summary>
        public List<PriceDef> Prices = new List<PriceDef>();
        /// <summary>Said before JoinLine, when its condition holds.</summary>
        public LineDef FirstLine = new LineDef();
        public LineDef JoinLine = new LineDef();
        /// <summary>Turns they must rest after holding a point; their ships may be sent anywhere at any time.</summary>
        public int Rest = 1;
        /// <summary>Turns their ships take to reach a new point.</summary>
        public int Travel;
        public string MeshNote = "";
        // The Judas only.
        public bool CanBeBetrayed;
        public LineDef WelcomeLine = new LineDef();
        public LineDef CallLine = new LineDef();
        /// <summary>What they say while the Vesper sits beside them. Not voiced.</summary>
        public List<string> Talk = new List<string>();
    }

    [Serializable]
    public class DeckDef
    {
        public string Id = "";
        public string Name = "";
        /// <summary>What is lost with it.</summary>
        public string Loss = "";
        /// <summary>Said instead of Loss when its condition holds. Empty for never.</summary>
        public TextDef LossInstead = new TextDef();
    }

    /// <summary>Numbers and content of a last chapter. Which fields matter depends on Ending.</summary>
    [Serializable]
    public class FinaleDef
    {
        public EndingId Ending = EndingId.None;
        /// <summary>The ending's goal in one sentence.</summary>
        public string Goal = "";
        public string MusicCue = "";
        public List<HarbourPeople> Peoples = new List<HarbourPeople>();
        public List<DeckDef> Decks = new List<DeckDef>();
        public List<string> Points = new List<string>();
        public GhostNumbers Ghost = new GhostNumbers();
        public ApexNumbers Apex = new ApexNumbers();
        public BrokerNumbers Broker = new BrokerNumbers();
        public JudasNumbers Judas = new JudasNumbers();
    }

    [Serializable]
    public class GhostNumbers
    {
        public int Decks = 5;
        public float WakeNoise = 30f;
        public float NoisePerDeck = 6f;
        public float Hush = 16f;
        public float HushPerDeck = 3f;
        public int TurnsToHold = 3;
        public int HumLimit = 4;
        public int Muffle = 3;
        public float MuffleNoise = 8f;
    }

    [Serializable]
    public class ApexNumbers
    {
        public int ChargeTurns = 4;
        public int LightStart = 60;
        public int LightMax = 100;
        public int Pressure = 22;
        public int PressureGrowth = 9;
        public int StokeIsotopes = 3;
        public float Stoke = 34f;
        public int MendAlloy = 5;
        public int Mend = 24;
        public float Call = 22f;
        public int CallLight = 10;
        public int DeckShield = 12;
    }

    [Serializable]
    public class BrokerNumbers
    {
        public int PeoplesNeeded = 3;
        /// <summary>How many points the sweep listens at on each turn of its walk.</summary>
        public List<int> Walk = new List<int> { 1, 1, 2, 2, 2 };
        public float GapNoise = 38f;
        public int GapsAllowed = 1;
        public float SendNoise = 5f;
        public float VesperLimit = 40f;
        public float HoldNoise = 32f;
        public int ScrapAlloy = 9;
        public float ScrapNoise = 16f;
    }

    [Serializable]
    public class JudasNumbers
    {
        public int OpenActions = 2;
        public float OpenNoise = 14f;
        public int WakeTurns = 6;
        public int Distance = 4;
        public int SafeDistance = 3;
        public float Creep = 7f;
        public float Hurry = 26f;
        public float SetDown = 12f;
        public float Answer = 16f;
        public float Near = 6f;
        public float SignatureShare = 0.15f;
        public float HeartNoise = 5f;
    }

    /// <summary>The sentences behind GameStateManager.Orders. The defaults are Chapter 1's.</summary>
    [Serializable]
    public class OrderTexts
    {
        public string ProbeHere = "Stay under 100 until the probe has passed.";
        public string DecoyWaiting = "Keep the hull cool. A decoy will meet the probe.";
        public string Hide = "Get into the gas and cool the hull before the probe comes.";
        public string CoolDown = "Do nothing loud. Let the hull cool before the probe comes.";
        public string Ready = "Cool enough. Be quiet when the probe comes.";
        public string TooLoud = "We are too loud. Let the hull cool, in the gas if you can.";
        public string LowFuel = "Fuel is almost gone. Harvest the gas pocket.";
        public string LastTurn = "Last turn. Stay dark, and it is done.";
        public string MayLeave = "The holds are full. Stay dark, or leave when the way is clear.";
        public string TooSoon = "The holds are full. Stay dark. It is too soon to leave.";
        public string Starved = "Reactor starved. Emergency vents flare.";
    }

    /// <summary>Everything a chapter differs in. Data only; Unity keeps one asset per chapter.</summary>
    [Serializable]
    public class ChapterDefinition
    {
        public string Id = "chapter_1";
        public int Number = 1;
        public string Title = "";
        /// <summary>The first chapter with this Number whose condition holds is the one played.</summary>
        public Condition When = new Condition();
        /// <summary>Look profile and music bed, by name.</summary>
        public string Look = "";
        public string Bed = "";
        public Balance Balance = new Balance();
        public string StartNodeId = "";
        /// <summary>What the chapter becomes if the last turn ends: CrossedPoor, or Lost where there is no more time.</summary>
        public Outcome ClockOut = Outcome.CrossedPoor;
        /// <summary>With full holds, and everything done that must be, the end of the last turn counts as a full crossing.</summary>
        public bool FullHoldsCross;
        /// <summary>No scanning, harvesting, trading, drifting or posts: the chapter has its own orders.</summary>
        public bool OwnOrdersOnly;
        /// <summary>The first scan of the chapter is free when this flag is set.</summary>
        public string FreeScanFlag = "";
        public List<SectorNodeDef> Nodes = new List<SectorNodeDef>();
        public List<ShipModuleDef> Modules = new List<ShipModuleDef>();
        public List<FactionDef> Factions = new List<FactionDef>();
        public List<ChapterEventDef> Events = new List<ChapterEventDef>();

        public SweepVoice Voice = new SweepVoice();
        public WalkDef Walk = new WalkDef();
        public RefineryDef Refinery = new RefineryDef();
        public ShadowDef Shadow = new ShadowDef();
        public RecordsDef Records = new RecordsDef();
        public FinaleDef Finale = new FinaleDef();

        /// <summary>Said as the chapter opens.</summary>
        public List<LineDef> OpenLines = new List<LineDef>();
        /// <summary>Said when the ship is lost, and when the clock runs out.</summary>
        public LineDef LostLine = new LineDef();
        public LineDef ClockLine = new LineDef();
        /// <summary>Said, in order, when the chapter is crossed or its ending is reached.</summary>
        public List<LineDef> CrossedLines = new List<LineDef>();
        public OrderTexts Orders = new OrderTexts();
        /// <summary>What must have happened before the ship may leave with full holds.</summary>
        public Condition LeaveWhen = new Condition();
        /// <summary>What Roe wants done next. The first that holds is shown when nothing more urgent is.</summary>
        public List<TextDef> OrderLines = new List<TextDef>();
        /// <summary>The player's main choices, stated and never judged. All that hold are shown, in order.</summary>
        public List<TextDef> SummaryLines = new List<TextDef>();
        /// <summary>Title and one sentence for each way the chapter can finish.</summary>
        public string CrossedTitle = "", CrossedText = "", ClockTitle = "", ClockText = "", LostTitle = "", LostText = "";
    }

    public static class Factions
    {
        public const string Guild = "guild", Cinder = "cinder", Choir = "choir", Marguerite = "marguerite";
    }

    /// <summary>Sounds the rules ask for, by the file names in Story/PRODUCTION.md.</summary>
    public static class Cues
    {
        public const string KilnTorches = "kiln_torches", ChoirRopes = "choir_ropes", RecordNeedle = "record_needle", RefineryAnchor = "refinery_anchor",
            RefineryBank = "refinery_bank", ModuleLock = "module_lock", DeckLightsFail = "deck_lights_fail", LanternWake = "lantern_wake", ArrayFire = "array_fire",
            MeshJoin = "mesh_join", LampClick = "lamp_click", LightsOff = "lights_off", Crossing = "crossing";
        public static readonly string[] New = { KilnTorches, ChoirRopes, RecordNeedle, RefineryAnchor, RefineryBank, ModuleLock, DeckLightsFail, LanternWake, ArrayFire, MeshJoin, LampClick };
    }

    public static class Flags
    {
        // Chapter 1
        public const string BoardedDerelict = "boarded_derelict";
        public const string CutDerelict = "cut_derelict";
        public const string GuildContact = "guild_contact";
        public const string SharedCoordinates = "shared_coordinates";
        public const string SalvageMap = "salvage_map";
        public const string SoldOut = "sold_out";
        public const string SweepWarned = "sweep_warned";
        public const string DecoyDeployed = "decoy_deployed";
        public const string SweepSurvived = "sweep_survived";
        public const string KeptDrawing = "kept_drawing";
        public const string BurnedDrawing = "burned_drawing";
        public const string MargueriteCalling = "marguerite_calling";
        public const string Answered = "answered";
        public const string StayedSilent = "stayed_silent";
        public const string GuildWarned = "guild_warned";
        public const string MargueriteResolved = "marguerite_resolved";
        /// <summary>A finished run is on record, so its ship may be found.</summary>
        public const string OtherArk = "other_ark";
        // Chapter 2
        public const string CinderPaid = "cinder_paid", CinderPartners = "cinder_partners", CinderRefused = "cinder_refused";
        public const string DebtPaid = "guild_debt_paid", DebtOpen = "guild_debt_open";
        public const string KeptVigil = "kept_vigil", ChoirSheltered = "choir_sheltered", ChoirDeclined = "choir_declined";
        public const string RefineryAnchored = "refinery_anchored";
        public const string CinderSaved = "cinder_saved", CinderTaught = "cinder_taught", CinderAbandoned = "cinder_abandoned";
        public const string DrawingKnown = "drawing_known";
        public const string PathGhost = "path_ghost", PathApex = "path_apex", PathBroker = "path_broker", PathJudas = "path_judas";
        /// <summary>Fewer than three peoples are left who could ever join, so the Broker's ending is closed.</summary>
        public const string BrokerClosed = "broker_closed";
        // Chapter 3
        public const string RecordOne = "record_one", RecordTwo = "record_two", RecordThree = "record_three";
        public const string RivalGuild = "rival_guild", RivalCinder = "rival_cinder", RivalAlone = "rival_alone";
        public const string TributePaid = "tribute_paid", RivalSilenced = "rival_silenced", RivalFaced = "rival_faced";
        public const string NamesRead = "names_read", ListKept = "list_kept", ListBurned = "list_burned";
        public const string CoreGhost = "core_ghost", CoreApex = "core_apex", CoreBroker = "core_broker", CoreJudas = "core_judas";
        /// <summary>The centrepiece was built from scraps on the last turn.</summary>
        public const string CoreRough = "core_rough";
        /// <summary>The last chapter ended with the clock instead of full holds. Set afresh at each crossing.</summary>
        public const string ArrivedPoor = "arrived_poor";

        /// <summary>Set when a contact is first scanned.</summary>
        public static string Scanned(string nodeId) => "scanned_" + nodeId;
        /// <summary>Set while the walking probe is at a place.</summary>
        public static string ProbeAt(string nodeId) => "probe_at_" + nodeId;

        /// <summary>True for flags that describe one chapter's moment and are dropped at the crossing.</summary>
        public static bool IsLocal(string flag) =>
            flag == SweepWarned || flag == SweepSurvived || flag == SoldOut || flag == DecoyDeployed || flag == MargueriteCalling || flag == ArrivedPoor
            || flag.StartsWith("scanned_", StringComparison.Ordinal) || flag.StartsWith("probe_at_", StringComparison.Ordinal) || flag.StartsWith("now_", StringComparison.Ordinal);
    }
}
