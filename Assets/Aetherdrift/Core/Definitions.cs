using System;
using System.Collections.Generic;

namespace Aetherdrift.Core
{
    public enum SectorType { NebulaPocket, Derelict, Enclave, DeadStar, Lifeboat }
    public enum ModuleSlot { Drive, Refinery, Sensor, HullStealth, CommsWeapon }
    public enum HarvestMode { Quiet, Hot }
    public enum Outcome { Playing, SurvivedTenTurns, ReachedChapterTwo, Extinguished }
    public enum SweepPhase { Clear, Warned, Active }
    public enum ChoiceResult { None, BeginChapterTwo }

    /// <summary>Engine-free vector; the Unity layer converts it to Vector3.</summary>
    [Serializable]
    public struct SimVector
    {
        public float X, Y, Z;
        public SimVector(float x, float y, float z) { X = x; Y = y; Z = z; }
    }

    /// <summary>Words somebody says. VoiceId is the line's id in Story/voice-lines.csv; Text is the script without its tags.</summary>
    [Serializable]
    public class LineDef
    {
        public string Speaker = "";
        public string VoiceId = "";
        public string Text = "";
        public LineDef() { }
        public LineDef(string voiceId, string speaker, string text) { VoiceId = voiceId; Speaker = speaker; Text = text; }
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
        public ModuleSlot Slot;
        /// <summary>Part of the ship from the start, so not offered as a refit.</summary>
        public bool StartsInstalled;
        public int AlloyCost;
        public int IsotopeOutput;
        public int AlloyOutput;
        /// <summary>Noise added (or removed) every turn.</summary>
        public float NoiseDelta;
        public int UpkeepDelta;
        public int DriftCostDelta;
        public int QuietYieldDelta;
        public int HotYieldDelta;
        /// <summary>Draws one sweep's ping away, then is gone.</summary>
        public bool IsDecoy;
    }

    [Serializable]
    public class EnclaveDef
    {
        public string Id = "";
        public string DisplayName = "";
        public string NodeId = "";
        public int StartingTrust;
        public int TradeAlloyCost = 10;
        public int DiscountAlloyCost = 6;
        public int TradeIsotopes = 12;
        /// <summary>Below this trust the enclave refuses to trade.</summary>
        public int BetrayalRiskThreshold = -20;
    }

    [Serializable]
    public class EventChoiceDef
    {
        public string Label = "";
        /// <summary>Plain rules text. {noise} and {alloy} are filled in with what the choice does right now.</summary>
        public string Detail = "";
        public string ResultText = "";
        /// <summary>What is said once it is chosen.</summary>
        public List<LineDef> Lines = new List<LineDef>();
        /// <summary>AudioDirector.Sfx id; empty for an ordinary tap. The crossing and the lights going off are AudioReactor's.</summary>
        public string Sfx = "";
        public int IsotopeDelta;
        public int AlloyDelta;
        /// <summary>Added to AlloyDelta when the enclave no longer trusts the Vesper.</summary>
        public int DistrustAlloyDelta;
        public float NoiseDelta;
        public int TrustDelta;
        public int NextTurnActionDelta;
        public string SetFlag = "";
        public string MoveToNodeId = "";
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
        /// <summary>Contact the camera glances at while the card is up.</summary>
        public string FocusNodeId = "";
        public int Chapter = 1;
        public int MinTurn;
        /// <summary>Only once the holds meet Balance.CrossingIsotopes and CrossingAlloy.</summary>
        public bool RequiresFullHolds;
        public float MinNoise;
        public int MinTrust = -100;
        public int MaxTrust = 100;
        /// <summary>Flags that must all be set.</summary>
        public List<string> RequiresFlags = new List<string>();
        /// <summary>Another event that must have been seen on an earlier turn.</summary>
        public string AfterEventId = "";
        /// <summary>Flags set as the card appears.</summary>
        public List<string> RaisesFlags = new List<string>();
        /// <summary>Offered again on later turns, once a turn, instead of once a run.</summary>
        public bool Repeats;
        /// <summary>Held back while a probe is here or a turn away.</summary>
        public bool NotNearSweep;
        /// <summary>Flag that satisfies the trigger at once, bypassing MinTurn.</summary>
        public string EarlyFlag = "";
        public List<EventChoiceDef> Choices = new List<EventChoiceDef>();
    }

    [Serializable]
    public class Balance
    {
        public int TurnsToSurvive = 10;
        public int ActionsPerTurn = 2;
        public int StartingIsotopes = 10;
        public int StartingAlloy = 4;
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
        public float TradeNoise = 5f;
        public float DriftNoise = 6f;
        public int DriftIsotopeCost = 1;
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
        public List<int> SweepTurns = new List<int> { 5, 9 };
    }

    /// <summary>Everything static the simulation needs. Built from ScriptableObjects in Unity.</summary>
    [Serializable]
    public class ChapterDefinition
    {
        public Balance Balance = new Balance();
        public List<SectorNodeDef> Nodes = new List<SectorNodeDef>();
        public List<ShipModuleDef> Modules = new List<ShipModuleDef>();
        public EnclaveDef Enclave = new EnclaveDef();
        public List<ChapterEventDef> Events = new List<ChapterEventDef>();
    }

    public static class Flags
    {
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
        /// <summary>Set when a contact is first scanned.</summary>
        public static string Scanned(string nodeId) => "scanned_" + nodeId;
    }
}
