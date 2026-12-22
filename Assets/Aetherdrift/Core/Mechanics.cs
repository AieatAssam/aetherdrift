using System;
using System.Collections.Generic;
using System.Linq;

namespace Aetherdrift.Core
{
    /// <summary>
    /// Chapter 2's hidden refinery. Anchored, it runs: each turn it makes more than the last, and is louder.
    /// Banking brings what it made aboard and leaves it cold. The probe takes it, and everything in it, if it is running.
    /// </summary>
    public sealed class ShadowRefinery : Mechanic
    {
        RefineryDef D => Def.Refinery;
        RefineryState R => S.Refinery;

        public ShadowRefinery(GameStateManager game) : base(game) { }

        public bool Anchored => R.Anchored;
        public bool Running => R.Running;
        public bool Lost => R.Lost;
        /// <summary>What banking would bring aboard now.</summary>
        public int Isotopes => R.Isotopes;
        public int Alloy => R.Alloy;
        /// <summary>What it will have made by next turn, if it is not found.</summary>
        public int NextIsotopes => R.Running ? D.IsotopesPerTurn + D.GrowthPerTurn * R.TurnsRunning : 0;
        public int NextAlloy => R.Running ? D.AlloyPerTurn + D.GrowthPerTurn * R.TurnsRunning : 0;
        /// <summary>How likely the probe is to find it next turn. None while it is cold.</summary>
        public Chance Risk => !R.Running || G.Walk == null ? Chance.None : G.Walk.ChanceOf(D.NodeId);

        bool There => S.LocationId == D.NodeId;
        float Loud => R.Running ? D.Noise + D.NoiseGrowth * R.TurnsRunning : 0f;
        public override float NoiseAt(string nodeId) => nodeId == D.NodeId ? Loud : 0f;
        public override float PassiveNoise => R.Running && There ? D.NoiseBeside : 0f;

        public override string Order =>
            R.Running && Risk >= Chance.Even ? (There ? "The probe may come here. Bank the refinery now, or lose it."
                : "The refinery is running, and the probe is close to it.") : null;

        public override void AddOffers(string nodeId, List<Offer> to)
        {
            if (nodeId != D.NodeId || R.Lost) return;
            string away = There ? null : "Anchor there first.";
            if (!R.Anchored)
            {
                if (!G.HasFlag(D.NeedsFlag)) return;
                to.Add(new Offer { Id = "anchor", Target = nodeId, Label = "Anchor the refinery", Hint = $"−{D.AnchorAlloyCost} alloy. Feeds you more each turn, and louder.", Raw = D.AnchorNoise,
                    Blocked = G.WhyNotAct() ?? away ?? (S.Alloy < D.AnchorAlloyCost ? $"Needs {D.AnchorAlloyCost} alloy." : null) });
            }
            else if (R.Running)
                to.Add(new Offer { Id = "bank", Target = nodeId, Label = "Bank the refinery", Hint = $"+{R.Isotopes} isotopes, +{R.Alloy} alloy. It goes cold.", Raw = D.BankNoise,
                    Blocked = G.WhyNotAct() ?? away ?? (R.Isotopes + R.Alloy == 0 ? "It has made nothing yet." : null) });
            else
                to.Add(new Offer { Id = "run", Target = nodeId, Label = "Run the refinery", Hint = $"Signature {GameStateManager.Signed(G.Forecast(D.RunNoise))}. Feeds you more each turn, and louder.", Raw = D.RunNoise,
                    Blocked = G.WhyNotAct() ?? away });
        }

        public override bool Do(string id, string target)
        {
            switch (id)
            {
                case "anchor":
                    S.Alloy -= D.AnchorAlloyCost;
                    R.Anchored = R.Running = true;
                    G.SetFlag(Flags.RefineryAnchored);
                    G.Cue(Cues.RefineryAnchor);
                    G.Log("The refinery goes down into the Fold, and lights.");
                    G.EmitHere(D.AnchorNoise);
                    return true;
                case "bank":
                    S.Isotopes += R.Isotopes; S.Alloy += R.Alloy;
                    G.Cue(Cues.RefineryBank);
                    G.Log($"Banked: +{R.Isotopes} isotopes, +{R.Alloy} alloy. The refinery stands cold.");
                    R.Isotopes = R.Alloy = R.TurnsRunning = 0; R.Running = false;
                    G.EmitHere(D.BankNoise);
                    return true;
                case "run":
                    R.Running = true;
                    G.Log("The refinery is lit again.");
                    G.EmitHere(D.RunNoise);
                    return true;
            }
            return false;
        }

        public override void EndTurn(bool saturated)
        {
            if (!R.Running) return;
            R.Isotopes += NextIsotopes; R.Alloy += NextAlloy; R.TurnsRunning++;
        }

        public override void StartTurn()
        {
            if (!R.Running || G.Walk == null || G.Walk.Place != D.NodeId) return;
            G.Log($"The refinery has stopped answering. {R.Isotopes} isotopes and {R.Alloy} alloy went with it.");
            R.Isotopes = R.Alloy = R.TurnsRunning = 0; R.Running = false; R.Lost = true;
        }
    }

    /// <summary>
    /// Chapter 3's only cover: a shadow that moves one place each turn. In it a probe hears nothing.
    /// Out of it every harvest is richer, and every sound is heard.
    /// </summary>
    public sealed class MovingShadow : Mechanic
    {
        ShadowDef D => Def.Shadow;
        public MovingShadow(GameStateManager game) : base(game) { }

        /// <summary>Where the shadow is now, and where it will be next turn.</summary>
        public string Place => PlaceOn(S.Turn);
        public string NextPlace => PlaceOn(S.Turn + 1);
        public string PlaceOn(int turn) => D.Path[(S.ShadowStart + turn - 1) % D.Path.Count];
        /// <summary>Turns until the shadow covers a place: 0 now, -1 never.</summary>
        public int TurnsUntil(string nodeId)
        {
            for (int i = 0; i < D.Path.Count; i++) if (PlaceOn(S.Turn + i) == nodeId) return i;
            return -1;
        }
        public bool InShadow => S.LocationId == Place;

        public override void Setup()
        {
            // Never over the place the ship arrives at, so the first move is a real one.
            do S.ShadowStart = Dice.Below(ref S.Dice, D.Path.Count); while (Place == S.LocationId);
        }

        public override bool Hidden => InShadow;
        public override bool HiddenNextTurn => S.LocationId == NextPlace;
        public override float CoverNextTurn => S.LocationId == NextPlace ? D.Cover : Math.Max(0f, G.Node(S.LocationId)?.CamouflageBonus ?? 0f);
        public override float CoverAt(string nodeId) => nodeId == Place ? D.Cover : -1f;
        public override float PassiveNoise => InShadow ? 0f : D.LightHeat;
        public override float YieldBonus(string nodeId) => nodeId == Place ? 0f : D.LightYield;

        public override void StartTurn() => G.Log($"The shadow moves to the {G.Node(Place).ShortName}.");

        public override string Order
        {
            get
            {
                int eta = G.SweepEta;
                if (eta == 0) return InShadow ? "It cannot hear us in here. Do not move." : null;
                if (eta < 0) return null;
                string where = G.Node(PlaceOn(S.Turn + eta)).ShortName;
                string when = eta == 1 ? "next turn" : $"in {eta} turns";
                return PlaceOn(S.Turn + eta) == S.LocationId ? $"The probe comes {when}. The shadow will be here for it." : $"The probe comes {when}. The shadow will be at the {where}.";
            }
        }
    }

    /// <summary>Chapter 3's walls. Whichever is read first holds the first record: they are the same story, told from three docks.</summary>
    public sealed class Records : Mechanic
    {
        RecordsDef D => Def.Records;
        public Records(GameStateManager game) : base(game) { }

        /// <summary>Records heard to the end, and how many there are.</summary>
        public int Read => S.Records.Read;
        public int Total => D.Places.Count;
        public int ActionsNeeded => G.HasFlag(D.QuickFlag) ? 1 : D.ActionsNeeded;
        public bool IsWall(string nodeId) => D.Places.Contains(nodeId);
        /// <summary>Actions still needed at a wall; 0 once it is read, or if it is not a wall.</summary>
        public int ActionsLeft(string nodeId) { int i = D.Places.IndexOf(nodeId); return i < 0 ? 0 : Math.Max(0, ActionsNeeded - S.Records.Work[i]); }

        public override void Setup() { foreach (var _ in D.Places) S.Records.Work.Add(0); }

        public override void AddOffers(string nodeId, List<Offer> to)
        {
            int left = ActionsLeft(nodeId);
            if (left == 0) return;
            to.Add(new Offer { Id = "read", Target = nodeId, Label = left < ActionsNeeded ? "Finish the record" : "Read the wall",
                Hint = $"{(left == 1 ? "One action" : left + " actions")}. Signature {GameStateManager.Signed(G.Forecast(D.Noise))}.", Raw = D.Noise,
                Blocked = G.WhyNotAct() ?? (!G.NodeStateOf(nodeId).Scanned ? "Scan it with a drone first." : S.LocationId != nodeId ? "Anchor there first." : null) });
        }

        public override bool Do(string id, string target)
        {
            if (id != "read") return false;
            S.Records.Work[D.Places.IndexOf(target)]++;
            G.Cue(Cues.RecordNeedle);
            G.EmitHere(D.Noise);
            if (ActionsLeft(target) > 0) { G.Log("Bao sets the needle. Half of it is noise."); return true; }
            G.Log("The wall plays to its end.");
            G.SetFlag(D.Flags[S.Records.Read++]);
            return true;
        }
    }
}
