using System;
using System.Collections.Generic;

namespace Aetherdrift.Core
{
    [Serializable]
    public class NodeState
    {
        public string Id = "";
        public bool Scanned;
        public int Remaining;
    }

    /// <summary>The complete save file. Public fields only, so JsonUtility can round-trip it.</summary>
    [Serializable]
    public class GameState
    {
        public const int CurrentVersion = 2;
        public int Version = CurrentVersion;
        public int Chapter = 1;
        public int Turn = 1;
        public int ActionsLeft;
        public int NextTurnActionDelta;
        public int Isotopes;
        public int Alloy;
        public int Trust;
        public float Signature;
        /// <summary>Node the Vesper is anchored at; empty means open space.</summary>
        public string LocationId = "";
        public SweepPhase Sweep;
        /// <summary>Turn on which the next sweep is active; 0 if none is planned.</summary>
        public int NextSweepTurn;
        public string PendingEventId = "";
        public Outcome Outcome;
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
        public List<NodeState> Nodes = new List<NodeState>();
    }
}
