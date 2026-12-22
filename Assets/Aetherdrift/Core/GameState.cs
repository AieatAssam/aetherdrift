using System;
using System.Collections.Generic;
using System.Linq;

namespace Aetherdrift.Core
{
    [Serializable]
    public class NodeState
    {
        public string Id = "";
        public bool Scanned;
        public int Remaining;
    }

    [Serializable]
    public class FactionTrust
    {
        public string Faction = "";
        public int Trust;
    }

    /// <summary>The walking probe. Empty Place means it is not in the sector.</summary>
    [Serializable]
    public class WalkState
    {
        public string Place = "";
        public string CameFrom = "";
        public int StepsLeft;
        /// <summary>Where it has made up its mind to go, between the end of one turn and the start of the next.</summary>
        public string Decided = "";
        /// <summary>The ship was heard from outside the sector, so it is on its way.</summary>
        public bool Disturbed;
        /// <summary>Times it has come into the sector.</summary>
        public int Walks;
        /// <summary>Where it will arrive when it is a turn away; empty otherwise.</summary>
        public string Arriving = "";
        /// <summary>Place the Vesper has drawn it to, for its next step.</summary>
        public string LuredTo = "";
        /// <summary>Loudness the crew cannot hear, one entry per place in chapter order.</summary>
        public List<float> Hidden = new List<float>();
    }

    [Serializable]
    public class RefineryState
    {
        public bool Anchored;
        public bool Running;
        /// <summary>The probe found it.</summary>
        public bool Lost;
        public int TurnsRunning;
        public int Isotopes;
        public int Alloy;
    }

    [Serializable]
    public class RecordsState
    {
        /// <summary>Actions spent on each wall, in RecordsDef order.</summary>
        public List<int> Work = new List<int>();
        public int Read;
    }

    [Serializable]
    public class MeshShip
    {
        /// <summary>Faction id, or "vesper".</summary>
        public string Id = "";
        /// <summary>Point it stands at; -1 while it is not in the mesh.</summary>
        public int Point = -1;
        /// <summary>Point it is on its way to; -1 if it is not moving.</summary>
        public int Going = -1;
        /// <summary>Turns before it arrives.</summary>
        public int Travel;
        /// <summary>Turns before it can go quiet again.</summary>
        public int Rest;
    }

    /// <summary>The last chapter's own state. Each ending uses a few of these.</summary>
    [Serializable]
    public class FinaleState
    {
        // The Ghost
        public int Awake;
        public int Held;
        public int Hum;
        // The Apex
        public bool Lit;
        public int Light;
        public int Charge;
        public int Waves;
        public List<string> DarkDecks = new List<string>();
        // The Broker
        public List<string> Joined = new List<string>();
        public bool MeshUp;
        /// <summary>Points the sweep will visit, in order, and how many it has visited.</summary>
        public List<int> Route = new List<int>();
        public int Step;
        public int Gaps;
        public List<MeshShip> Ships = new List<MeshShip>();
        // The Judas
        public int Opened;
        public bool Taken;
        public string Victim = "";
        public int Distance;
        public float Suspicion;
        public int WakeIn;
        public bool SetDown;
        public int Said;
    }

    /// <summary>One chapter in progress. Public fields only, so JsonUtility can round-trip it.</summary>
    [Serializable]
    public class GameState
    {
        public string ChapterId = "";
        public int Turn = 1;
        public int ActionsLeft;
        public int NextTurnActionDelta;
        public int Isotopes;
        public int Alloy;
        public List<FactionTrust> Trust = new List<FactionTrust>();
        public float Signature;
        /// <summary>Node the Vesper is anchored at; empty means open space.</summary>
        public string LocationId = "";
        public SweepPhase Sweep;
        /// <summary>Turn on which the next crossing sweep is active; 0 if none is planned.</summary>
        public int NextSweepTurn;
        public string PendingEventId = "";
        public Outcome Outcome;
        public EndingId Ending;
        public List<string> Flags = new List<string>();
        public List<string> SeenEvents = new List<string>();
        /// <summary>Turn each entry of SeenEvents was last shown on.</summary>
        public List<int> SeenTurns = new List<int>();
        public List<string> Modules = new List<string>();
        /// <summary>Contacts with a listening post.</summary>
        public List<string> Posts = new List<string>();
        public int SweepsPassed;
        /// <summary>Turn of the last "running hot" warning; 0 if none.</summary>
        public int HotWarningTurn;
        /// <summary>False until the arrival line has been said.</summary>
        public bool Arrived;
        public bool FreeScanUsed;
        public List<NodeState> Nodes = new List<NodeState>();
        /// <summary>Labels of the choices made so far in the campaign, oldest first.</summary>
        public List<string> Choices = new List<string>();
        /// <summary>State of the random numbers.</summary>
        public uint Dice = 1;
        public WalkState Walk = new WalkState();
        public RefineryState Refinery = new RefineryState();
        /// <summary>Place in ShadowDef.Path that the shadow covered on turn 1.</summary>
        public int ShadowStart;
        public RecordsState Records = new RecordsState();
        public FinaleState Finale = new FinaleState();
    }

    /// <summary>A finished run, kept on the device after an ending. A later run may find the ship.</summary>
    [Serializable]
    public class PastVoyage
    {
        /// <summary>Empty means there is no such voyage.</summary>
        public string ShipName = "";
        public string Path = "";
        public int Year;
        public string Fate = "";
        public List<string> LastChoices = new List<string>();
        public bool Exists => !string.IsNullOrEmpty(ShipName);
    }

    /// <summary>
    /// What the player has done, as it stood when the current chapter began. It changes only at a crossing,
    /// so it is also the checkpoint a lost chapter starts again from.
    /// </summary>
    [Serializable]
    public class CampaignRecord
    {
        public string ShipName = "Vesper";
        public uint Seed = 1;
        public string ChapterId = "";
        /// <summary>Times the current chapter has been started.</summary>
        public int Attempt = 1;
        public bool HasStores;
        public int Isotopes;
        public int Alloy;
        public List<string> Flags = new List<string>();
        public List<FactionTrust> Trust = new List<FactionTrust>();
        public List<string> Modules = new List<string>();
        /// <summary>path_ghost and so on, once chosen on Halloran's bench.</summary>
        public string Path = "";
        /// <summary>core_ghost and so on, once the centrepiece is built.</summary>
        public string Core = "";
        public List<string> Choices = new List<string>();
        /// <summary>The Other Ark, if an earlier run finished on this device.</summary>
        public PastVoyage Other = new PastVoyage();
    }

    /// <summary>The save file.</summary>
    [Serializable]
    public class SaveGame
    {
        public const int CurrentVersion = 3;
        public int Version;
        public CampaignRecord Record = new CampaignRecord();
        public GameState Current = new GameState();
    }

    /// <summary>Small random numbers whose whole state is one saved integer.</summary>
    public static class Dice
    {
        public static uint Seed(uint seed, string chapterId, int attempt)
        {
            uint h = 2166136261u ^ seed;
            foreach (char c in chapterId) h = (h ^ c) * 16777619u;
            h = (h ^ (uint)attempt) * 16777619u;
            for (int i = 0; i < 4; i++) { h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; }
            return h == 0 ? 1u : h;
        }

        public static uint Next(ref uint s) { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; }
        public static int Below(ref uint s, int n) => (int)(Next(ref s) % (uint)Math.Max(1, n));
        public static float Unit(ref uint s) => (Next(ref s) >> 8) / 16777216f;
    }
}
