using System;
using System.Collections.Generic;
using System.Linq;

namespace Aetherdrift.Core
{
    /// <summary>Chapter 4. One subclass per ending, each with its own rule, orders and way to lose.</summary>
    public abstract class LastChapter : Mechanic
    {
        public const string PressureCard = "apex_pressure";

        protected FinaleDef D => Def.Finale;
        protected FinaleState F => S.Finale;

        protected LastChapter(GameStateManager game) : base(game) { }

        internal static LastChapter Create(GameStateManager g)
        {
            switch (g.Chapter.Finale.Ending)
            {
                case EndingId.Ghost: return new GhostChapter(g);
                case EndingId.Apex: return new ApexChapter(g);
                case EndingId.Broker: return new BrokerChapter(g);
                case EndingId.Judas: return new JudasChapter(g);
                default: return null;
            }
        }

        internal static bool WritesCard(ChapterDefinition def, string id) => def.Finale.Ending == EndingId.Apex && id == PressureCard;

        public EndingId Ending => D.Ending;
        /// <summary>The ending's goal in one sentence.</summary>
        public string Goal => D.Goal;
        /// <summary>0 to 1.</summary>
        public abstract float Progress { get; }
        /// <summary>Where the player stands, in a few words.</summary>
        public abstract string ProgressText { get; }

        protected void Win() => G.End(Outcome.Ending, D.Ending);
        protected static string Signed(float n) => GameStateManager.Signed(n);
        protected string Sig(float raw) => "Signature " + Signed(G.Forecast(raw));

        public IEnumerable<HarbourPeople> PeoplesHere => D.Peoples.Where(p => G.Holds(p.Here));
        public HarbourPeople People(string faction) => D.Peoples.FirstOrDefault(p => p.Faction == faction);
    }

    /// <summary>
    /// The Ghost: wake every deck, bring the signature to 0 with all of them awake, and keep it there for three turns.
    /// The Lantern's hum climbs each turn, and at its limit it brings a sweep that would undo the quiet.
    /// </summary>
    public sealed class GhostChapter : LastChapter
    {
        GhostNumbers N => D.Ghost;
        public GhostChapter(GameStateManager game) : base(game) { }

        public int DecksAwake => F.Awake;
        public int Decks => N.Decks;
        /// <summary>Turns in a row that ended at 0 with every deck awake.</summary>
        public int TurnsHeld => F.Held;
        public int TurnsToHold => N.TurnsToHold;
        /// <summary>The Lantern's hum. At HumLimit a sweep comes.</summary>
        public int Hum => F.Hum;
        public int HumLimit => N.HumLimit;

        public override float Progress => (F.Awake + F.Held) / (float)(N.Decks + N.TurnsToHold);
        public override string ProgressText => F.Awake < N.Decks ? $"{F.Awake} of {N.Decks} decks awake" : $"Held for {F.Held} of {N.TurnsToHold} turns";

        public override bool Heard => S.Sweep == SweepPhase.Active && S.Signature >= NoiseSystem.Max;
        public override bool ListensFor100 => true;
        public override int SweepEta => S.Sweep == SweepPhase.Active ? 0 : F.Hum >= N.HumLimit - 1 ? 1 : -1;
        public override bool SureNextTurn => S.Sweep != SweepPhase.Active && F.Hum >= N.HumLimit - 1;
        public override float PassiveNoise => F.Awake * N.NoisePerDeck;
        float HushNow => N.Hush + N.HushPerDeck * F.Awake;

        public override string Order =>
            S.Sweep == SweepPhase.Active ? "The probe is here. Stay under 100."
            : F.Hum >= N.HumLimit - 1 ? "The hum is about to bring a probe. Muffle the Lantern."
            : F.Held >= N.TurnsToHold ? "Nobody can hear us. Stop the note."
            : F.Awake < N.Decks ? $"Wake every deck, then bring the signature to 0. {F.Awake} of {N.Decks} awake."
            : F.Held > 0 ? $"End the turn at 0 again. {N.TurnsToHold - F.Held} more to go."
            : S.Turn + N.TurnsToHold > Def.Balance.TurnsToSurvive ? "There is little time left. Bring the signature to 0 now." : "Everyone is awake. End three turns running at 0.";

        public override void AddOffers(string nodeId, List<Offer> to)
        {
            if (nodeId != "") return;
            string act = G.WhyNotAct();
            to.Add(new Offer { Id = "wake", Label = "Wake a deck", Hint = $"{Sig(N.WakeNoise)}, and louder every turn after.", Raw = N.WakeNoise, Blocked = act ?? (F.Awake >= N.Decks ? "Everyone is awake." : null) });
            to.Add(new Offer { Id = "hush", Label = "Hush the decks", Hint = $"Signature −{Math.Round(HushNow)}. More for every deck awake.", Blocked = act ?? (S.Sweep == SweepPhase.Active ? "Nobody dares carry the word while it listens." : S.Signature <= 0 ? "There is nothing left to hush." : null) });
            to.Add(new Offer { Id = "muffle", Label = "Muffle the Lantern", Hint = $"Hum −{N.Muffle}. {Sig(N.MuffleNoise)}.", Raw = N.MuffleNoise, Blocked = act ?? (F.Hum <= 0 ? "It is as low as it goes." : null) });
            to.Add(new Offer { Id = "stop", Label = "Stop the note", Hint = "The Lantern goes quiet for good.", Blocked = act ?? (F.Held < N.TurnsToHold ? $"Hold 0 for {N.TurnsToHold} turns first, everyone awake." : null) });
        }

        public override bool Do(string id, string target)
        {
            switch (id)
            {
                case "wake":
                    if (F.Awake == 0) G.Say(Script.Say("ch4_ghost_wake"));
                    F.Awake++;
                    G.Log(F.Awake == 1 ? "The first deck wakes. Two thousand people, all asking where they are." : F.Awake == N.Decks ? "The last deck is awake. All eleven thousand." : "Another deck wakes. Somebody laughs, and is hushed.");
                    G.EmitHere(N.WakeNoise);
                    return true;
                case "hush":
                    G.Noise.Reduce(HushNow);
                    G.Log("The word goes down the ship, mouth to ear.");
                    return true;
                case "muffle":
                    F.Hum = Math.Max(0, F.Hum - N.Muffle);
                    G.Log("Halloran's crew pack the broken ring with sacking. The note sinks.");
                    G.EmitHere(N.MuffleNoise);
                    return true;
                case "stop":
                    G.Cue(Cues.LightsOff);
                    Win();
                    return true;
            }
            return false;
        }

        public override void EndTurn(bool saturated)
        {
            if (S.Sweep == SweepPhase.Active) { G.ProbeLeaves(true); G.SetSweep(SweepPhase.Clear); }
            F.Hum++;
            if (saturated) { F.Hum = Math.Max(F.Hum, N.HumLimit - 1); G.Log("Something heard that."); }
        }

        /// <summary>What counts is the needle as the player left it, before the decks warm the hull again.</summary>
        public override void TurnCloses()
        {
            if (F.Awake < N.Decks) return;
            if (S.Signature < 0.5f) { S.Signature = 0f; F.Held++; G.SetFlag("now_held"); G.Log(F.Held >= N.TurnsToHold ? "Three turns at nothing." : "The needle lies flat."); }
            else { if (F.Held > 0) G.Log("Somebody can be heard. The count begins again."); F.Held = 0; }
        }

        /// <summary>Cards that touch the Lantern use "hum:n".</summary>
        public override void Signal(string word)
        {
            // It can bring the probe no sooner than next turn, so there is always time to muffle it.
            if (word.StartsWith("hum:", StringComparison.Ordinal)) F.Hum = Math.Clamp(F.Hum + int.Parse(word.Substring(4)), 0, N.HumLimit - 1);
        }

        public override void StartTurn()
        {
            if (F.Hum < N.HumLimit) return;
            F.Hum = 0;
            G.Log("The note has brought it.");
            G.ProbeArrives();
        }

        public override void Settle()
        {
            if (S.Sweep != SweepPhase.Active) { var p = SweepEta > 0 ? SweepPhase.Warned : SweepPhase.Clear; if (p != S.Sweep) G.SetSweep(p); }
        }
    }

    /// <summary>
    /// The Apex: light the Lantern and end four turns at 100 while the Array charges. Each turn a pressure comes down on the light and the noise,
    /// and one deck must go dark to hold it. If the Lantern goes out it is over.
    /// </summary>
    public sealed class ApexChapter : LastChapter
    {
        ApexNumbers N => D.Apex;
        public ApexChapter(GameStateManager game) : base(game) { }

        public bool LanternLit => F.Lit;
        /// <summary>0 to 100. At 0 the Lantern is out and the ship is lost.</summary>
        public int LanternLight => Math.Max(0, F.Light);
        public int Charge => F.Charge;
        public int ChargeNeeded => N.ChargeTurns;
        public IReadOnlyList<DeckDef> Decks => D.Decks;
        public bool IsDark(string deckId) => F.DarkDecks.Contains(deckId);
        /// <summary>What the next turn will take from both the signature and the Lantern.</summary>
        public int NextPressure => F.Lit ? N.Pressure + N.PressureGrowth * F.Waves : 0;

        public override void Setup() => F.Light = N.LightStart;
        public override string EndTurnNote => F.Lit && F.Charge < N.ChargeTurns ? $"Lantern −{NextPressure}." + (S.Signature < NoiseSystem.Max ? " The Array will not charge." : "") : "";
        public override bool EndTurnLoses => F.Lit && (F.Light - NextPressure + N.DeckShield <= 0 || F.DarkDecks.Count >= D.Decks.Count);

        public override float Progress => F.Charge / (float)N.ChargeTurns;
        public override string ProgressText => !F.Lit ? "The Lantern is dark" : $"Array {F.Charge} of {N.ChargeTurns}. Lantern at {LanternLight}";
        public override float PassiveNoise => 0f;

        public override string Order =>
            !F.Lit ? (S.Turn + N.ChargeTurns >= Def.Balance.TurnsToSurvive ? "Light it now, or there will be no time to charge." : "Mend the Lantern while it is dark. Light it when you are ready.")
            : F.Charge >= N.ChargeTurns ? "The Array is ready. Fire."
            : S.Signature < NoiseSystem.Max ? $"Be at 100 when the turn ends, or the Array will not charge. {F.Charge} of {N.ChargeTurns}."
            : F.Light <= NextPressure ? $"Next turn takes {NextPressure} from the Lantern. It has {F.Light}. Mend it."
            : $"Loud enough. Next turn takes {NextPressure}. The Lantern has {F.Light}.";

        int StokeNow => (int)N.Stoke - (IsDark("deck_reactor") ? 12 : 0);
        int MendNow => N.Mend - (IsDark("deck_workshops") ? 8 : 0);
        int CallNow => (int)N.Call - (IsDark("deck_signals") ? 10 : 0);

        public override void AddOffers(string nodeId, List<Offer> to)
        {
            if (nodeId != "") return;
            string act = G.WhyNotAct(), dark = F.Lit ? null : "Light the Lantern first.", loud = S.Signature >= NoiseSystem.Max ? "She is as loud as she can be." : null;
            if (!F.Lit) to.Add(new Offer { Id = "light", Label = "Light the Lantern", Hint = "Signature 100. The pressure begins next turn.", Blocked = act });
            to.Add(new Offer { Id = "mend", Label = "Mend the Lantern", Hint = $"−{N.MendAlloy} alloy. Lantern +{Math.Min(MendNow, N.LightMax - F.Light)}.",
                Blocked = act ?? (F.Light >= N.LightMax ? "It is as bright as it can be." : S.Alloy < N.MendAlloy ? $"Needs {N.MendAlloy} alloy." : null) });
            to.Add(new Offer { Id = "stoke", Label = "Stoke the reactor", Hint = $"−{N.StokeIsotopes} isotopes. Signature +{StokeNow}.",
                Blocked = act ?? dark ?? loud ?? (S.Isotopes < N.StokeIsotopes ? $"Needs {N.StokeIsotopes} isotopes." : null) });
            to.Add(new Offer { Id = "call", Label = "Open every channel", Hint = $"Signature +{CallNow}. Lantern −{N.CallLight}.",
                Blocked = act ?? dark ?? loud ?? (F.Light <= N.CallLight ? "It would put the Lantern out." : null) });
            to.Add(new Offer { Id = "fire", Label = "Fire the Array", Hint = "Once. There is not a second time.", Blocked = act ?? (F.Charge < N.ChargeTurns ? $"The Array is at {F.Charge} of {N.ChargeTurns}." : null) });
        }

        public override bool Do(string id, string target)
        {
            switch (id)
            {
                case "light":
                    F.Lit = true;
                    G.Cue(Cues.LanternWake);
                    G.Say(Script.Say("ch4_apex_light"));
                    G.Log("Half a ring of light, over what is left of Earth.");
                    G.EmitHere(1000f);
                    return true;
                case "mend":
                    S.Alloy -= N.MendAlloy; F.Light = Math.Min(N.LightMax, F.Light + MendNow);
                    G.Log("Crews go out along the ring with plate and wire.");
                    return true;
                case "stoke":
                    S.Isotopes -= N.StokeIsotopes; Louder(StokeNow);
                    G.Log("The reactor roars. The whole hull rings with it.");
                    return true;
                case "call":
                    F.Light -= N.CallLight; Louder(CallNow);
                    G.Log("Every channel opens, in every language aboard.");
                    return true;
                case "fire":
                    G.Cue(Cues.ArrayFire);
                    Win();
                    return true;
            }
            return false;
        }

        /// <summary>Here noise is made on purpose, so cover does not dampen it.</summary>
        void Louder(float by) => G.Noise.Emit(G.VesperPosition, by, 0f);

        public override void EndTurn(bool saturated)
        {
            if (!F.Lit || F.Charge >= N.ChargeTurns) return;
            // What counts is the needle as the player left it, not what the baffles have taken since.
            if (saturated) { F.Charge++; G.Log($"The Array takes the charge. {F.Charge} of {N.ChargeTurns}."); }
            else G.Log("Not loud enough. The Array did not charge.");
        }

        public override void StartTurn()
        {
            if (!F.Lit) return;
            int p = NextPressure; F.Waves++;
            F.Light -= p;
            G.Noise.Reduce(p);
            G.Log("Stars are going out, nearer than before.");
            if (S.Sweep != SweepPhase.Active) G.SetSweep(SweepPhase.Active);
            // One deck's power may still hold it up. If even that is too little, it is out.
            bool gone = F.Light + N.DeckShield <= 0;
            F.Light = LanternLight;
            if (gone || F.DarkDecks.Count >= D.Decks.Count) { F.Light = 0; G.Log("The Lantern is out."); G.End(Outcome.Lost); }
            else G.SetFlag("now_pressure");
        }

        public override string WantsCard => G.HasFlag("now_pressure") ? PressureCard : null;

        /// <summary>Three decks that still have light, the same three until one is chosen.</summary>
        public override ChapterEventDef Card(string eventId)
        {
            if (eventId != PressureCard) return null;
            var lit = D.Decks.Where(d => !F.DarkDecks.Contains(d.Id)).ToList();
            var offered = Enumerable.Range(0, Math.Min(3, lit.Count)).Select(i => lit[(F.Waves + i) % lit.Count]).ToList();
            return new ChapterEventDef
            {
                Id = PressureCard, Title = "One Deck Goes Dark",
                Note = $"It is pressing on the light. The Lantern is at {Math.Max(0, F.Light)}. Give it one deck's power to hold it up. That deck will not come back.",
                Choices = offered.Select(d => new EventChoiceDef { Label = d.Name, Detail = $"Lantern +{N.DeckShield}. {(d.LossInstead.Text != "" && G.Holds(d.LossInstead.When) ? d.LossInstead.Text : d.Loss)}", Signal = "dark:" + d.Id }).ToList()
            };
        }

        public override void Signal(string word)
        {
            if (!word.StartsWith("dark:", StringComparison.Ordinal)) return;
            F.DarkDecks.Add(word.Substring(5));
            G.SetFlag("dark_" + word.Substring(5));
            G.ClearFlag("now_pressure");
            F.Light = Math.Min(N.LightMax, F.Light + N.DeckShield);
            G.Cue(Cues.DeckLightsFail);
            if (F.DarkDecks.Count == 1) G.Say(Script.Say("ch4_apex_deck"));
            G.Log($"{D.Decks.First(d => d.Id == word.Substring(5)).Name}: dark.");
        }
    }

    /// <summary>
    /// The Broker: bring three peoples in before the sweep comes, then keep a rested ship at every point it walks through.
    /// Each fleet goes quiet for the others in its own way, so no one ship can do it alone.
    /// </summary>
    public sealed class BrokerChapter : LastChapter
    {
        public const string Vesper = "vesper";
        BrokerNumbers N => D.Broker;
        public BrokerChapter(GameStateManager game) : base(game) { }

        public IReadOnlyList<string> Points => D.Points;
        public IReadOnlyList<MeshShip> Ships => F.Ships;
        public int PeoplesJoined => F.Joined.Count;
        public int PeoplesNeeded => N.PeoplesNeeded;
        public bool HasJoined(string faction) => F.Joined.Contains(faction);
        /// <summary>Turn on which the sweep reaches the first point.</summary>
        public int SweepTurn => Def.Balance.TurnsToSurvive - N.Walk.Count + 1;
        /// <summary>Points the sweep is at now: none before it comes, and two near the end.</summary>
        public List<int> SweepPoints => At(F.Step - 1);
        /// <summary>Points it goes to next, and the points after those. Bao can hear no further.</summary>
        public List<int> NextPoints => At(F.Step);
        public List<int> PointsAfter => At(F.Step + 1);
        List<int> At(int step) => step < 0 || step >= N.Walk.Count ? new List<int>() : F.Route.Skip(N.Walk.Take(step).Sum()).Take(N.Walk[step]).ToList();
        string Named(List<int> points) => string.Join(" and ", points.Select(p => D.Points[p]));
        /// <summary>Of the points it goes to next, those that nobody rested will be holding.</summary>
        public List<int> OpenPoints => NextPoints.Where(p => !F.Ships.Any(s => WillHold(s, p))).ToList();
        public int Gaps => F.Gaps;
        public int GapsAllowed => N.GapsAllowed;

        /// <summary>What a people ask to join: the first price that fits what the player did.</summary>
        public PriceDef PriceOf(string faction) => People(faction)?.Prices.FirstOrDefault(p => G.Holds(p.When));
        /// <summary>The Vesper herself can only hold a point while she is quiet enough.</summary>
        public float VesperLimit => N.VesperLimit;
        public bool CanHold(MeshShip s) => s.Travel == 0 && s.Rest == 0 && (s.Id != Vesper || S.Signature <= N.VesperLimit);
        public string NameOf(string ship) => ship == Vesper ? "The Vesper" : People(ship)?.Name ?? ship;

        public override void Setup()
        {
            F.Ships.Add(new MeshShip { Id = Vesper, Point = 0 });
            // Never the same point twice running, nor twice at once.
            var last = new List<int>();
            foreach (int many in N.Walk)
            {
                var now = new List<int>();
                while (now.Count < many) { int p = Dice.Below(ref S.Dice, D.Points.Count); if (!now.Contains(p) && !last.Contains(p)) now.Add(p); }
                F.Route.AddRange(last = now);
            }
        }

        static string Capital(string s) => char.ToUpperInvariant(s[0]) + s.Substring(1);
        public override bool WinsOnTheClock => true;
        public override bool EndTurnLoses => S.Turn == SweepTurn - 1 && F.Joined.Count < N.PeoplesNeeded
            || S.Turn >= SweepTurn - 1 && F.Gaps + OpenPoints.Count > N.GapsAllowed;

        public override float Progress => S.Turn < SweepTurn ? 0.5f * Math.Min(1f, F.Joined.Count / (float)N.PeoplesNeeded) : 0.5f + 0.5f * F.Step / N.Walk.Count;
        public override string ProgressText => S.Turn < SweepTurn ? $"{F.Joined.Count} joined, {N.PeoplesNeeded} needed" : $"Turn {F.Step} of {N.Walk.Count}. Gaps: {F.Gaps} of {N.GapsAllowed} allowed";
        public override bool Heard => S.Sweep == SweepPhase.Active && S.Signature >= NoiseSystem.Max;
        public override bool ListensFor100 => true;
        public override int SweepEta => S.Turn >= SweepTurn ? 0 : S.Turn == SweepTurn - 1 ? 1 : -1;

        public override string Order
        {
            get
            {
                if (F.Joined.Count < N.PeoplesNeeded) return $"The sweep comes on turn {SweepTurn}. {N.PeoplesNeeded - F.Joined.Count} more must join before then.";
                var next = NextPoints;
                if (next.Count == 0) return "That was the last point. Let it go.";
                var open = OpenPoints;
                string after = PointsAfter.Count > 0 ? $" Then {Named(PointsAfter)}." : "";
                return S.Turn < SweepTurn - 1 ? $"The sweep comes on turn {SweepTurn}, to {Named(next)}.{after}"
                    : open.Count == 0 ? $"Next, {Named(next)}: held.{after}" : $"Next, {Named(next)}. Nobody rested at {Named(open)}.";
            }
        }

        /// <summary>True if a ship will be at a point, rested, when the sweep gets there next turn.</summary>
        public bool WillHold(MeshShip s, int point) =>
            (s.Travel == 0 ? s.Point == point : s.Travel == 1 && s.Going == point) && s.Rest <= 1 && (s.Id != Vesper || S.Signature + G.EndTurnForecast <= N.VesperLimit);

        public override void AddOffers(string nodeId, List<Offer> to)
        {
            string act = G.WhyNotAct();
            if (nodeId == "")
                to.Add(new Offer { Id = "scrap", Label = "Cut scrap from the ring", Hint = $"+{N.ScrapAlloy} alloy. {Sig(N.ScrapNoise)}.", Raw = N.ScrapNoise, Blocked = act });
            foreach (var p in PeoplesHere.Where(p => p.NodeId == nodeId && !HasJoined(p.Faction)))
            {
                var price = PriceOf(p.Faction);
                string cost = price == null ? "" : string.Join(", ", new[] { price.Alloy > 0 ? $"−{price.Alloy} alloy" : "", price.Isotopes > 0 ? $"−{price.Isotopes} isotopes" : "" }.Where(t => t != ""));
                to.Add(new Offer { Id = "ask", Target = p.Faction, Label = $"Ask {p.Name}", Hint = price == null ? "They will not come." : (cost == "" ? "No price. " : cost + ". ") + price.Why,
                    Blocked = act ?? (price == null ? "They will not stand with you." : S.Alloy < price.Alloy ? $"Needs {price.Alloy} alloy." : S.Isotopes < price.Isotopes ? $"Needs {price.Isotopes} isotopes." : null) });
            }
            if (nodeId != "") return;
            foreach (var s in F.Ships)
            {
                bool free = s.Id == Factions.Marguerite; int travel = People(s.Id)?.Travel ?? 0;
                for (int i = 0; i < D.Points.Count; i++)
                {
                    if (s.Point == i && s.Travel == 0 || s.Travel > 0 && s.Going == i) continue;
                    to.Add(new Offer { Id = "send", Target = s.Id + ">" + i, Label = $"{Capital(NameOf(s.Id))} to {D.Points[i]}", UsesAction = !free,
                        Hint = (free ? "No action. " : "") + (travel > 0 ? $"Takes {travel} turns. " : "") + Sig(s.Id == Vesper ? N.SendNoise * 2 : N.SendNoise) + ".", Raw = s.Id == Vesper ? N.SendNoise * 2 : N.SendNoise,
                        Blocked = (free ? (S.Outcome != Outcome.None || G.PendingEvent != null ? act : null) : act) ?? (s.Travel > 0 ? "Already on the way somewhere." : null) });
                }
            }
        }

        public override bool Do(string id, string target)
        {
            switch (id)
            {
                case "scrap":
                    S.Alloy += N.ScrapAlloy;
                    G.Log($"Plate from somebody's roof. +{N.ScrapAlloy} alloy.");
                    G.EmitHere(N.ScrapNoise);
                    return true;
                case "ask":
                    var price = PriceOf(target); var p = People(target);
                    S.Alloy -= price.Alloy; S.Isotopes -= price.Isotopes;
                    F.Joined.Add(target);
                    G.SetFlag("mesh_" + target);
                    F.Ships.Add(new MeshShip { Id = target, Point = -1 });
                    G.Cue(Cues.MeshJoin);
                    G.Say(p.FirstLine);
                    G.Say(p.JoinLine);
                    G.Log($"{Capital(p.Name)}: in the mesh, and at no point yet. {p.MeshNote}");
                    return true;
                case "send":
                    var ship = F.Ships.First(s => target.StartsWith(s.Id + ">", StringComparison.Ordinal));
                    int to = int.Parse(target.Substring(ship.Id.Length + 1)), travel = People(ship.Id)?.Travel ?? 0;
                    if (travel > 0) { ship.Going = to; ship.Travel = travel; ship.Point = -1; } else ship.Point = to;
                    G.Log($"{Capital(NameOf(ship.Id))}: to {D.Points[to]}.");
                    G.EmitHere(ship.Id == Vesper ? N.SendNoise * 2 : N.SendNoise);
                    return true;
            }
            return false;
        }

        public override void EndTurn(bool saturated)
        {
            foreach (var s in F.Ships)
            {
                if (s.Rest > 0) s.Rest--;
                if (s.Travel > 0 && --s.Travel == 0) { s.Point = s.Going; s.Going = -1; }
            }
        }

        public override void StartTurn()
        {
            if (S.Turn < SweepTurn) return;
            if (S.Turn == SweepTurn)
            {
                if (F.Joined.Count < N.PeoplesNeeded) { G.Log("Too few answered. There is no mesh to hide in."); G.End(Outcome.Lost); return; }
                G.SetFlag("now_mesh");
                G.SetSweep(SweepPhase.Active);
            }
            var points = NextPoints;
            F.Step++;
            foreach (int at in points)
            {
                // The ship that rests soonest goes quiet first, and spares the others.
                var holder = F.Ships.Where(s => s.Point == at && CanHold(s)).OrderBy(s => s.Id == Vesper ? 99 : People(s.Id).Rest).FirstOrDefault();
                if (holder == null)
                {
                    F.Gaps++;
                    G.Log($"It is at {D.Points[at]}, and nobody there is quiet." + (F.Gaps <= N.GapsAllowed ? " It stops to listen. Then it goes on." : ""));
                    G.Noise.Emit(G.VesperPosition, N.GapNoise, 0f);
                    continue;
                }
                bool one = holder.Id == Vesper || holder.Id == Factions.Marguerite;
                G.Log($"It is at {D.Points[at]}. {Capital(NameOf(holder.Id))} {(one ? "goes" : "go")} quiet. It finds nothing.");
                if (holder.Id == Vesper) G.Noise.Emit(G.VesperPosition, N.HoldNoise, 0f);
                else holder.Rest = People(holder.Id).Rest + 1;
            }
            if (F.Gaps > N.GapsAllowed) { G.End(Outcome.Lost); return; }
            if (F.Step < N.Walk.Count) return;
            G.Cue(Cues.LampClick);
            Win();
        }

        public override void Settle()
        {
            if (S.Sweep != SweepPhase.Active) { var p = SweepEta == 1 ? SweepPhase.Warned : SweepPhase.Clear; if (p != S.Sweep) G.SetSweep(p); }
        }
    }

    /// <summary>
    /// The Judas: take the Lantern's heart, set it down beside somebody else's fleet, and be gone before it wakes.
    /// They talk the whole time. Suspicion climbs with every move, every silence and every sound the ship makes.
    /// </summary>
    public sealed class JudasChapter : LastChapter
    {
        JudasNumbers N => D.Judas;
        public JudasChapter(GameStateManager game) : base(game) { }

        public bool HeartTaken => F.Taken;
        public bool HeartSetDown => F.SetDown;
        /// <summary>Faction id of the fleet chosen, or empty.</summary>
        public string Victim => F.Victim;
        /// <summary>How far off the ship lies: 0 is alongside.</summary>
        public int Distance => F.Distance;
        public int SafeDistance => N.SafeDistance;
        /// <summary>0 to 100. At 100 they know.</summary>
        public float Suspicion => F.Suspicion;
        /// <summary>Turns until the heart wakes; 0 before it is taken.</summary>
        public int WakesIn => F.Taken ? F.WakeIn : 0;

        /// <summary>Those who trust the ship look less closely.</summary>
        float Watchful(string faction) { int t = G.Trust(faction); return t >= 20 ? 0.8f : t <= -20 ? 1.25f : 1f; }
        float Sus(float raw) => raw * (F.Victim == "" ? 1f : Watchful(F.Victim));
        float NearAt(float signature) => F.Victim == "" || F.Distance >= N.Distance ? 0f : Sus(N.Near + signature * N.SignatureShare);
        /// <summary>Suspicion this turn's end will bring. The hull cools before they listen, so it is not today's signature that counts.</summary>
        public float SuspicionForecast => NearAt(S.Signature + G.EndTurnForecast);

        public override float Progress => (Math.Min(F.Opened, N.OpenActions) / (float)N.OpenActions + (F.Victim == "" ? 0 : F.SetDown ? 1 + Math.Min(1f, F.Distance / (float)N.SafeDistance) : 1f - F.Distance / (float)N.Distance)) / 3f;
        public override string ProgressText => !F.Taken ? "The heart is still in the Lantern" : F.Victim == "" ? $"It wakes in {F.WakeIn}. Nobody chosen" : $"It wakes in {F.WakeIn}. Suspicion {Math.Round(F.Suspicion)}";
        public override bool Heard => F.Suspicion >= 100f;
        public override float PassiveNoise => F.Taken && !F.SetDown ? N.HeartNoise : 0f;
        public override string EndTurnNote => SuspicionForecast > 0f ? $"Suspicion {Signed(SuspicionForecast)}." : "";
        public override bool WinsOnTheClock => EndWins;
        bool EndWins => F.Taken && F.WakeIn <= 1 && F.SetDown && F.Distance >= N.SafeDistance;
        public override bool EndTurnLoses => F.Suspicion + SuspicionForecast >= 100f || F.Taken && F.WakeIn <= 1 && !EndWins;

        public override string Order =>
            !F.Taken ? "Open the Lantern and take the heart out of it."
            : F.Victim == "" ? $"It wakes in {F.WakeIn} turns. Choose whose lamps to go to."
            : F.Suspicion >= 75f ? "They are close to knowing. Answer them, or be quieter."
            : !F.SetDown ? (F.Distance > 0 ? $"Get alongside. {F.Distance} to go, and it wakes in {F.WakeIn}." : $"You are alongside. Set it down. It wakes in {F.WakeIn}.")
            : F.Distance < N.SafeDistance ? $"Leave. {N.SafeDistance - F.Distance} more, and it wakes in {F.WakeIn}." : "Far enough. Wait.";

        public override void AddOffers(string nodeId, List<Offer> to)
        {
            string act = G.WhyNotAct();
            var here = PeoplesHere.FirstOrDefault(p => p.CanBeBetrayed && p.NodeId == nodeId);
            if (here != null && F.Victim == "")
                to.Add(new Offer { Id = "visit", Target = here.Faction, Label = $"Go to {here.Name}", Hint = (Watchful(here.Faction) < 1f ? "They trust you. They will look less closely." : Watchful(here.Faction) > 1f ? "They do not trust you. They will watch." : "They hardly know you.") + " There is no changing it.",
                    Blocked = act ?? (F.Taken ? null : "Take the heart first.") });
            if (nodeId != "") return;
            float open = N.OpenNoise * (G.HasFlag(Flags.KeptDrawing) ? 0.5f : G.HasFlag(Flags.BurnedDrawing) ? 1.4f : 1f);
            if (!F.Taken) to.Add(new Offer { Id = "open", Label = F.Opened == 0 ? "Open the Lantern" : "Lift out the heart", Hint = $"{Sig(open)}.{(F.Opened + 1 >= N.OpenActions ? $" It wakes {N.WakeTurns} turns later." : "")}", Blocked = act });
            if (F.Victim == "") return;
            bool Known(float raw) => F.Suspicion + Sus(raw) >= 100f;
            string Up(float raw) => $"Suspicion {Signed(Sus(raw))}";
            if (!F.SetDown)
            {
                to.Add(new Offer { Id = "creep", Label = "Drift closer", Hint = $"1 nearer. {Up(N.Creep)}.", Deadly = Known(N.Creep), Blocked = act ?? (F.Distance <= 0 ? "You are alongside." : null) });
                to.Add(new Offer { Id = "hurry", Label = "Come in under power", Hint = $"2 nearer. {Up(N.Hurry)}.", Deadly = Known(N.Hurry), Blocked = act ?? (F.Distance <= 1 ? "You are too close for that." : null) });
                to.Add(new Offer { Id = "set", Label = "Set it down", Hint = $"{Up(N.SetDown)}. Then leave.", Deadly = Known(N.SetDown), Blocked = act ?? (F.Distance > 0 ? "You are not alongside yet." : null) });
            }
            else
            {
                to.Add(new Offer { Id = "slip", Label = "Drift away", Hint = $"1 further. {Up(N.Creep)}.", Deadly = Known(N.Creep), Blocked = act ?? (F.Distance >= N.Distance ? "You are far enough." : null) });
                to.Add(new Offer { Id = "run", Label = "Leave under power", Hint = $"2 further. {Up(N.Hurry)}.", Deadly = Known(N.Hurry), Blocked = act ?? (F.Distance >= N.Distance - 1 ? "You are far enough." : null) });
            }
            to.Add(new Offer { Id = "answer", Label = "Answer them", Hint = $"Suspicion −{Math.Round(N.Answer)}. {Sig(4f)}.", Blocked = act ?? (F.Suspicion <= 0 ? "They have not asked anything." : null) });
        }

        /// <summary>Cards that change what they think of the ship use "suspect:n".</summary>
        public override void Signal(string word)
        {
            if (!word.StartsWith("suspect:", StringComparison.Ordinal)) return;
            F.Suspicion = Math.Clamp(F.Suspicion + int.Parse(word.Substring(8)), 0f, 99f);
        }

        public override void Settle()
        {
            if (F.Victim != "" && !F.SetDown && F.Distance <= 1) G.SetFlag("now_alongside");
        }

        void Suspect(float raw) => F.Suspicion = Math.Clamp(F.Suspicion + Sus(raw), 0f, 100f);

        public override bool Do(string id, string target)
        {
            switch (id)
            {
                case "open":
                    float open = N.OpenNoise * (G.HasFlag(Flags.KeptDrawing) ? 0.5f : G.HasFlag(Flags.BurnedDrawing) ? 1.4f : 1f);
                    if (++F.Opened >= N.OpenActions) { F.Taken = true; F.WakeIn = N.WakeTurns; G.Say(Script.Say("ch4_judas_heart")); G.Log("It is warm, and no bigger than a child."); }
                    else G.Log("The housing comes away in one piece.");
                    G.EmitHere(open);
                    return true;
                case "visit":
                    F.Victim = target; F.Distance = N.Distance; G.SetFlag("betrayed_" + target);
                    G.Say(People(target).WelcomeLine);
                    G.Log($"The Vesper turns towards {People(target).Name}.");
                    return true;
                case "creep": F.Distance--; Suspect(N.Creep); G.Log("Engines off. She drifts in among their lamps."); break;
                case "hurry": F.Distance -= 2; Suspect(N.Hurry); G.Log("She comes in faster than a friend would."); break;
                case "slip": F.Distance++; Suspect(N.Creep); G.Log("The ropes go slack. She drifts back."); break;
                case "run": F.Distance += 2; Suspect(N.Hurry); G.Log("The engines light. Somebody asks where you are going."); break;
                case "set": F.SetDown = true; Suspect(N.SetDown); G.Log("It goes over the side, wrapped in canvas."); break;
                case "answer": F.Suspicion = Math.Max(0f, F.Suspicion - N.Answer); G.Log("You say something kind. They believe it."); G.EmitHere(4f); break;
                default: return false;
            }
            if (Heard) { G.Log("They have seen what it is."); G.End(Outcome.Lost); }
            return true;
        }

        public override void EndTurn(bool saturated)
        {
            if (!F.Taken) return;
            F.Suspicion = Math.Min(100f, F.Suspicion + NearAt(S.Signature));
            if (Heard) { G.Log("They have seen what it is."); G.End(Outcome.Lost); return; }
            if (--F.WakeIn > 0) return;
            if (F.SetDown && F.Distance >= N.SafeDistance) { G.Cue(Cues.LanternWake); Win(); return; }
            G.Log(F.SetDown ? "It wakes, and the Vesper is still beside it." : "It wakes, and it is still aboard.");
            G.End(Outcome.Lost);
        }

        public override void StartTurn()
        {
            var talk = F.Victim == "" ? null : People(F.Victim).Talk;
            if (talk != null && F.Distance < N.Distance && F.Said < talk.Count) G.Log(talk[F.Said++]);
        }
    }
}
