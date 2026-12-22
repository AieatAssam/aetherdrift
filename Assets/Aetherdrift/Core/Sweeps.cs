using System;
using System.Collections.Generic;
using System.Linq;

namespace Aetherdrift.Core
{
    /// <summary>Chapters 1 and 3: the probe crosses the whole sector at once, on set turns, with notice.</summary>
    public sealed class CrossingSweep : Mechanic
    {
        public CrossingSweep(GameStateManager game) : base(game) { }

        /// <summary>A post, or friends who pass word along, give one more turn of notice.</summary>
        int Notice => Def.Balance.SweepNotice + (S.Posts.Count > 0 || G.Installed.Any(m => m.HearsNextStep) ? 1 : 0);

        public override bool Heard => S.Sweep == SweepPhase.Active && S.Signature >= NoiseSystem.Max && !G.Hidden;

        public override bool ListensFor100 => true;
        public override bool SureNextTurn => SweepEta == 1;

        public override int SweepEta
        {
            get
            {
                if (S.Sweep == SweepPhase.Active) return 0;
                int turns = S.NextSweepTurn - S.Turn;
                return turns >= 1 && turns <= Notice ? turns : -1;
            }
        }

        public override void EndTurn(bool saturated)
        {
            if (S.Sweep == SweepPhase.Active)
            {
                G.SetFlag(Flags.SweepSurvived);
                G.ClearFlag(Flags.DecoyDeployed);
                S.SweepsPassed++;
                S.NextSweepTurn = Def.Balance.SweepTurns.FirstOrDefault(t => t > S.Turn + 1); // never without a warning turn
                G.Log("The probe has passed.");
                G.Say(Def.Voice.Pass);
                G.SetSweep(SweepPhase.Clear);
            }
            // A saturated signature brings a sweep early, always with a turn of warning, and more when the crew hear further.
            int soonest = S.Turn + 1 + (Def.Balance.LoudNotice > 0 ? Def.Balance.LoudNotice : Notice);
            if (saturated && (S.NextSweepTurn <= S.Turn || S.NextSweepTurn > soonest))
            {
                S.NextSweepTurn = soonest;
                G.Log("Something heard that.");
            }
        }

        public override void StartTurn()
        {
            if (S.NextSweepTurn == S.Turn) G.ProbeArrives();
            else if (S.NextSweepTurn == S.Turn + 1)
            {
                // The first warning is a card. After that Bao only has to say it.
                if (G.HasFlag(Flags.SweepWarned)) G.Say(Def.Voice.Warn);
                G.SetFlag(Flags.SweepWarned);
                if (S.SweepsPassed > 0) G.Log("This one will be stronger.");
                G.SetSweep(SweepPhase.Warned);
            }
            else if (SweepEta == 2 && S.Posts.Count > 0) G.Log("The listening post hears it first.");
        }

        public override void AddOffers(string nodeId, List<Offer> to)
        {
            if (nodeId != "" || !G.Installed.Any(m => m.SetsBeacons)) return;
            to.Add(new Offer
            {
                Id = "beacon", Label = "Set a false beacon", Hint = $"−{Def.Balance.BeaconAlloyCost} alloy. The next ping misses you.",
                Blocked = G.WhyNotAct() ?? (S.Sweep == SweepPhase.Active ? "Too late. The probe is here." : SweepEta < 0 ? "No probe is coming yet." : null)
                    ?? (G.HasFlag(Flags.DecoyDeployed) ? "One is already waiting." : S.Alloy < Def.Balance.BeaconAlloyCost ? $"Needs {Def.Balance.BeaconAlloyCost} alloy." : null)
            });
        }

        public override bool Do(string id, string target)
        {
            if (id != "beacon") return false;
            S.Alloy -= Def.Balance.BeaconAlloyCost;
            G.SetFlag(Flags.DecoyDeployed);
            G.Log("The beacon drifts off, warm, and says your name.");
            return true;
        }
    }

    /// <summary>Somewhere the walking probe may be next turn, and how sure the crew are.</summary>
    public struct NextPlace
    {
        public string NodeId;
        public Chance Chance;
        /// <summary>How loud the place is, as far as the crew can tell. The probe goes to the loudest it can reach.</summary>
        public float Loudness;
    }

    /// <summary>
    /// Chapter 2: the probe walks, one place each turn, to the loudest place it can reach.
    /// It only hears the ship where the ship is, so being elsewhere is worth more than being silent.
    /// </summary>
    public sealed class WalkingSweep : Mechanic
    {
        WalkDef W => Def.Walk;
        WalkState P => S.Walk;

        public WalkingSweep(GameStateManager game) : base(game) { }

        /// <summary>Where the probe is, or empty if it is not in the sector.</summary>
        public string Place => P.Place;
        /// <summary>Where it will arrive next turn from outside the sector, or empty.</summary>
        public string Arriving => P.Arriving;
        /// <summary>Turns it will stay in the sector after this one.</summary>
        public int StepsLeft => P.StepsLeft;
        /// <summary>Turn it is due to arrive for the first time; 0 once it has.</summary>
        public int FirstTurn => P.Walks == 0 && S.Turn < Start ? Start : 0;

        int Start => W.FirstTurn - (G.HasFlag(W.SoonerFlag) ? 1 : 0);

        public IEnumerable<string> Neighbours(string id) => W.Lanes.Where(l => l.A == id).Select(l => l.B).Concat(W.Lanes.Where(l => l.B == id).Select(l => l.A));

        float Known(string id) => Math.Max(0f, G.LoudnessOf(id) - (id == P.CameFrom ? W.JustHeard : 0f));
        float HiddenAt(string id) { int i = Def.Nodes.FindIndex(n => n.Id == id); return i >= 0 && i < P.Hidden.Count ? P.Hidden[i] : 0f; }
        string Loudest(IEnumerable<string> places) => places.OrderByDescending(id => Known(id) + HiddenAt(id)).ThenBy(id => id, StringComparer.Ordinal).First();

        /// <summary>Every place the probe may be next turn, likeliest first. Empty when it is leaving or not here.</summary>
        public List<NextPlace> Next
        {
            get
            {
                var list = new List<NextPlace>();
                if (P.Arriving != "") { list.Add(new NextPlace { NodeId = P.Arriving, Chance = Chance.Certain, Loudness = Known(P.Arriving) }); return list; }
                if (P.Place == "" || P.StepsLeft <= 0) return list;
                if (P.LuredTo != "") { list.Add(new NextPlace { NodeId = P.LuredTo, Chance = Chance.Certain, Loudness = Known(P.LuredTo) }); return list; }
                var near = Neighbours(P.Place).ToList();
                if (G.Installed.Any(m => m.HearsNextStep)) { string to = Loudest(near); list.Add(new NextPlace { NodeId = to, Chance = Chance.Certain, Loudness = Known(to) }); return list; }
                foreach (var id in near.OrderByDescending(Known).ThenBy(x => x, StringComparer.Ordinal))
                {
                    float lead = Known(id) - near.Where(x => x != id).Select(Known).DefaultIfEmpty(-1000f).Max();
                    float sure = W.Uncertainty;
                    var c = lead >= sure ? Chance.Certain : lead >= sure * 0.4f ? Chance.Likely : lead > -sure * 0.4f ? Chance.Even : lead > -sure ? Chance.Unlikely : Chance.None;
                    if (c != Chance.None) list.Add(new NextPlace { NodeId = id, Chance = c, Loudness = Known(id) });
                }
                return list;
            }
        }

        public Chance ChanceOf(string nodeId) => Next.Where(n => n.NodeId == nodeId).Select(n => n.Chance).FirstOrDefault();

        public override bool Heard => P.Place != "" && P.Place == S.LocationId && S.Signature >= NoiseSystem.Max;
        public override int SweepEta => P.Place != "" && P.Place == S.LocationId ? 0 : ChanceOf(S.LocationId) != Chance.None ? 1 : -1;
        public override bool ListensFor100 => true;
        public override bool SureNextTurn => ChanceOf(S.LocationId) == Chance.Certain;
        public override string WhyNotDrift(string nodeId) => P.Place == nodeId ? "The probe is there." : null;
        public override string WhyNotWork(string nodeId) => P.Place == nodeId && S.LocationId != nodeId ? "The probe is there." : null;

        public override string Order
        {
            get
            {
                if (P.Place == "" || G.SweepEta >= 0) return null;
                var next = Next;
                return next.Count == 0 ? "It is leaving. Stay out of its way." : $"It is at the {Short(P.Place)}. Next, {string.Join(" or ", next.Select(n => "the " + Short(n.NodeId)))}.";
            }
        }

        string Short(string id) => G.Node(id)?.ShortName ?? "";

        string LoudestOfAll() => Loudest(Def.Nodes.Where(n => W.Lanes.Any(l => l.A == n.Id || l.B == n.Id)).Select(n => n.Id));

        public override void Setup() => RollHidden();

        void RollHidden()
        {
            P.Hidden.Clear();
            foreach (var _ in Def.Nodes) P.Hidden.Add(Dice.Unit(ref S.Dice) * W.Uncertainty);
        }

        /// <summary>It makes up its mind on what the crew could hear when the turn ended, so it never goes where the screen said it could not.</summary>
        public override void TurnCloses()
        {
            if (P.Place != "" && P.StepsLeft > 0) P.Decided = P.LuredTo != "" ? P.LuredTo : Loudest(Neighbours(P.Place));
        }

        public override void EndTurn(bool saturated)
        {
            if (!saturated || P.Place != "" || P.Arriving != "") return;
            // Too loud: it sets out now, and the crew have the usual turn of warning.
            P.Disturbed = true;
            G.Log("Something heard that.");
        }

        public override void StartTurn()
        {
            string was = P.Place;
            if (P.Place != "")
            {
                if (P.StepsLeft <= 0) { P.CameFrom = ""; P.Place = ""; }
                else { P.CameFrom = P.Place; P.Place = P.Decided; P.StepsLeft--; }
                P.LuredTo = P.Decided = "";
            }
            else if (P.Arriving != "")
            {
                P.Place = P.Arriving; P.Arriving = ""; P.CameFrom = ""; P.StepsLeft = W.Steps - 1; P.Walks++;
            }
            if (P.Place == "" && P.Arriving == "")
            {
                if (P.Walks == 0 && (P.Disturbed || S.Turn >= Start - 1)) P.Arriving = W.FirstPlaceId;
                else if (P.Disturbed || W.ReturnTurn > 0 && S.Turn == W.ReturnTurn - 1) P.Arriving = LoudestOfAll();
                P.Disturbed = false;
                if (P.Arriving != "") G.Log($"The dust near the {Short(P.Arriving)} is moving against the drift.");
            }
            foreach (var n in Def.Nodes) if (n.Id != P.Place) G.ClearFlag(Flags.ProbeAt(n.Id));
            if (P.Place != "") G.SetFlag(Flags.ProbeAt(P.Place));
            RollHidden();

            if (was != "" && was == S.LocationId) G.ProbeLeaves(P.Place != "");
            if (was != "" && P.Place == "")
            {
                G.SetFlag(Flags.SweepSurvived);
                G.Log("It has left the Drift.");
                G.Say(Def.Voice.Pass);
            }
            if (P.Place != "" && P.Place == S.LocationId) G.ProbeArrives();
            else if (P.Place != "") G.Log($"It has gone quiet at the {Short(P.Place)}. The probe is there.");
        }

        public override void Settle()
        {
            var phase = SweepEta == 0 ? SweepPhase.Active : SweepEta > 0 ? SweepPhase.Warned : SweepPhase.Clear;
            if (phase != S.Sweep) G.SetSweep(phase);
        }

        public override void AddOffers(string nodeId, List<Offer> to)
        {
            if (nodeId == "" || !G.Installed.Any(m => m.SetsBeacons) || P.Place == "" || P.StepsLeft <= 0 || !Neighbours(P.Place).Contains(nodeId)) return;
            to.Add(new Offer
            {
                Id = "beacon", Target = nodeId, Label = "Set a false beacon", Hint = $"−{Def.Balance.BeaconAlloyCost} alloy. The probe goes there next.",
                Blocked = G.WhyNotAct() ?? (P.LuredTo != "" ? "It has already turned its head." : S.Alloy < Def.Balance.BeaconAlloyCost ? $"Needs {Def.Balance.BeaconAlloyCost} alloy." : null)
            });
        }

        public override bool Do(string id, string target)
        {
            if (id != "beacon") return false;
            S.Alloy -= Def.Balance.BeaconAlloyCost;
            P.LuredTo = target;
            G.Log("The beacon drifts off, warm, and says your name.");
            return true;
        }
    }
}
