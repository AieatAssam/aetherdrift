using System;
using System.Collections.Generic;
using System.Linq;

namespace Aetherdrift.Core
{
    /// <summary>A card as the screen should show it: only the lines that apply, with today's numbers filled in.</summary>
    public sealed class CardView
    {
        public string Id = "";
        public string Title = "";
        public List<LineDef> Lines = new List<LineDef>();
        public string Note = "";
        public string FocusNodeId = "";
        public List<ChoiceView> Choices = new List<ChoiceView>();
    }

    public sealed class ChoiceView
    {
        public string Label = "";
        public string Hint = "";
        public string Sfx = "";
        /// <summary>Null when it can be chosen, else the reason.</summary>
        public string Blocked;
        /// <summary>True when choosing it now would certainly lose the ship. The screen should say so on the button.</summary>
        public bool Deadly;
    }

    /// <summary>How a chapter ended, as the screen should show it.</summary>
    public sealed class EndView
    {
        public string Title = "";
        public string Text = "";
        /// <summary>The player's main choices, stated and never judged.</summary>
        public string Summary = "";
        public List<LineDef> Lines = new List<LineDef>();
        /// <summary>Music for a full ending, played once; empty otherwise.</summary>
        public string MusicCue = "";
    }

    /// <summary>Turn controller and rules for one chapter, whichever it is. Contains no engine types.</summary>
    public sealed class GameStateManager
    {
        readonly ChapterDefinition def;
        readonly List<Mechanic> mechanics = new List<Mechanic>();
        readonly PastVoyage other;

        public ChapterDefinition Chapter => def;
        public GameState State { get; }
        public NoiseSystem Noise { get; }
        public Balance Balance => def.Balance;
        public IReadOnlyList<SectorNodeDef> Nodes => def.Nodes;

        // What a chapter adds. Null when the chapter does not have it.
        public WalkingSweep Walk { get; }
        public ShadowRefinery Refinery { get; }
        public MovingShadow Shadow { get; }
        public Records Records { get; }
        public LastChapter Finale { get; }

        public event Action Changed;
        public event Action<string> Logged;
        /// <summary>Somebody says something outside a card.</summary>
        public event Action<LineDef> Spoke;
        public event Action<ChapterEventDef> EventRaised;
        public event Action<SweepPhase> SweepChanged;
        /// <summary>A sound from Cues should play once.</summary>
        public event Action<string> Cued;
        /// <summary>The Vesper anchored somewhere else. Its Loop, if any, should fade in.</summary>
        public event Action<string> Moved;
        public event Action<Outcome> Ended;

        public GameStateManager(ChapterDefinition definition, GameState saved = null, CampaignRecord record = null)
        {
            def = definition ?? throw new ArgumentNullException(nameof(definition));
            other = record?.Other;
            bool resume = Usable(saved);
            State = resume ? saved : NewState(record);
            Noise = new NoiseSystem(State);
            // The shadow moves before the probe looks.
            if (def.Shadow.Enabled) mechanics.Add(Shadow = new MovingShadow(this));
            if (def.Walk.Enabled) mechanics.Add(Walk = new WalkingSweep(this));
            else if (def.Balance.SweepTurns.Count > 0) mechanics.Add(new CrossingSweep(this));
            if (def.Refinery.Enabled) mechanics.Add(Refinery = new ShadowRefinery(this));
            if (def.Records.Enabled) mechanics.Add(Records = new Records(this));
            Finale = LastChapter.Create(this);
            if (Finale != null) mechanics.Add(Finale);
            if (resume) return;
            foreach (var m in mechanics) m.Setup();
            foreach (var m in mechanics) m.Settle();
        }

        /// <summary>A save that no longer matches the chapter starts it again instead.</summary>
        bool Usable(GameState s) =>
            s != null && s.ChapterId == def.Id && s.Turn >= 1
            && s.Nodes != null && def.Nodes.All(n => s.Nodes.Any(x => x.Id == n.Id))
            && s.Flags != null && s.Trust != null && s.Choices != null && s.SeenEvents != null && s.SeenTurns != null && s.SeenEvents.Count == s.SeenTurns.Count
            && s.Modules != null && s.Modules.All(id => Module(id) != null) && s.Posts != null
            && s.Walk != null && s.Refinery != null && s.Records != null && s.Finale != null
            && (string.IsNullOrEmpty(s.PendingEventId) || def.Events.Any(e => e.Id == s.PendingEventId) || LastChapter.WritesCard(def, s.PendingEventId));

        /// <summary>Call once listeners are attached. Says the arrival line on a new run.</summary>
        public void Begin()
        {
            if (State.Arrived) return;
            State.Arrived = true;
            SayAll(def.OpenLines);
            Finish();
        }

        GameState NewState(CampaignRecord r)
        {
            var b = def.Balance; r = r ?? new CampaignRecord();
            bool poor = r.Flags.Contains(Flags.ArrivedPoor);
            int Stores(int had, int least, int most, int ifPoor) => !r.HasStores ? least : poor ? ifPoor : Math.Clamp(had, least, Math.Max(least, most));
            var modules = def.Modules.Where(m => m.StartsInstalled).Select(m => m.Id).ToList();
            foreach (var id in r.Modules.Where(id => Module(id) != null)) Install(modules, id);
            return new GameState
            {
                ChapterId = def.Id,
                Dice = Dice.Seed(r.Seed, def.Id, r.Attempt),
                ActionsLeft = b.ActionsPerTurn,
                Isotopes = Stores(r.Isotopes, b.StartingIsotopes, b.IsotopeCap, b.PoorIsotopes),
                Alloy = Stores(r.Alloy, b.StartingAlloy, b.AlloyCap, b.PoorAlloy),
                Signature = b.StartingSignature,
                LocationId = def.StartNodeId,
                Flags = new List<string>(r.Flags),
                Choices = new List<string>(r.Choices),
                Trust = def.Factions.Select(f => new FactionTrust { Faction = f.Id, Trust = r.Trust.FirstOrDefault(t => t.Faction == f.Id)?.Trust ?? f.StartingTrust })
                    .Concat(r.Trust.Where(t => def.Factions.All(f => f.Id != t.Faction)).Select(t => new FactionTrust { Faction = t.Faction, Trust = t.Trust })).ToList(),
                NextSweepTurn = b.SweepTurns.Count > 0 ? b.SweepTurns[0] : 0,
                Modules = modules,
                Nodes = def.Nodes.Select(n => new NodeState { Id = n.Id, Scanned = n.StartsScanned, Remaining = n.Reserves }).ToList()
            };
        }

        // ---- Queries -------------------------------------------------------

        public SectorNodeDef Node(string id) => def.Nodes.FirstOrDefault(n => n.Id == id);
        public NodeState NodeStateOf(string id) => State.Nodes.FirstOrDefault(n => n.Id == id);
        public FactionDef Faction(string id) => def.Factions.FirstOrDefault(f => f.Id == id);
        /// <summary>Who can be met at a place, or null.</summary>
        public FactionDef FactionAt(string nodeId) => string.IsNullOrEmpty(nodeId) ? null : def.Factions.FirstOrDefault(f => f.NodeId == nodeId);
        /// <summary>-100 to 100. Zero for a people nobody has met.</summary>
        public int Trust(string faction) => State.Trust.FirstOrDefault(t => t.Faction == faction)?.Trust ?? 0;
        public bool HasFlag(string flag) => State.Flags.Contains(flag);
        public bool Holds(Condition c) =>
            c == null || (c.All.All(HasFlag) && (c.Any.Count == 0 || c.Any.Any(HasFlag)) && !c.None.Any(HasFlag)
                && (string.IsNullOrEmpty(c.Faction) || Trust(c.Faction) >= c.MinTrust && Trust(c.Faction) <= c.MaxTrust));
        public float Camouflage => CoverAt(State.LocationId);
        /// <summary>0-1 share of the ship's noise a place hides, with everything that changes it counted.</summary>
        public float CoverAt(string nodeId)
        {
            foreach (var m in mechanics) { float c = m.CoverAt(nodeId); if (c >= 0f) return c; }
            var n = Node(nodeId);
            return n == null ? def.Balance.OpenSpaceCamouflage : Math.Clamp(n.CamouflageBonus + ChangesAt(n).Sum(x => x.Camouflage), 0f, 0.95f);
        }
        IEnumerable<PlaceChange> ChangesAt(SectorNodeDef n) => n.Changes.Where(x => Holds(x.When));
        public SimVector VesperPosition => Node(State.LocationId)?.Position ?? new SimVector(0, 0, 0);
        public ChapterEventDef PendingEvent => string.IsNullOrEmpty(State.PendingEventId) ? null
            : def.Events.FirstOrDefault(e => e.Id == State.PendingEventId) ?? mechanics.Select(m => m.Card(State.PendingEventId)).FirstOrDefault(e => e != null);

        /// <summary>The card on screen, or null.</summary>
        public CardView Card
        {
            get
            {
                var e = PendingEvent;
                if (e == null || State.Outcome != Outcome.None) return null;
                return new CardView
                {
                    Id = e.Id, Title = e.Title, FocusNodeId = e.FocusNodeId, Lines = e.Lines.Where(l => Holds(l.When)).ToList(),
                    Note = Fill(string.Join(" ", new[] { e.Note }.Concat(e.Notes.Where(n => Holds(n.When)).Select(n => n.Text)).Where(t => !string.IsNullOrEmpty(t)))),
                    Choices = e.Choices.Select((c, i) => new ChoiceView { Label = c.Label, Hint = Describe(c), Sfx = c.Sfx, Blocked = WhyNotChoose(i), Deadly = WouldBeHeard(NoiseOf(c)) }).ToList()
                };
            }
        }

        /// <summary>Puts the Other Ark's log into a card's text.</summary>
        string Fill(string text) => other == null || !other.Exists ? text
            : text.Replace("{ark_fate}", other.Fate).Replace("{ark_log}", string.Join(". ", other.LastChoices) + ".");

        /// <summary>Alloy price of a trade with the people of a place.</summary>
        public int TradeCostAt(string nodeId)
        {
            var f = FactionAt(nodeId);
            if (f == null) return 0;
            int price = !string.IsNullOrEmpty(f.DiscountFlag) && HasFlag(f.DiscountFlag) ? f.DiscountAlloyCost : f.TradeAlloyCost;
            return Math.Max(1, price - Installed.Sum(m => m.TradeDiscount));
        }
        public int TradeCost => TradeCostAt(def.Factions.FirstOrDefault(f => f.Trades)?.NodeId);

        /// <summary>False while a contact is not on the map.</summary>
        public bool IsPresent(string id)
        {
            var n = Node(id);
            return n != null && (string.IsNullOrEmpty(n.AppearsWithFlag) || HasFlag(n.AppearsWithFlag))
                && (string.IsNullOrEmpty(n.LeavesWithFlag) || !HasFlag(n.LeavesWithFlag));
        }

        public ShipModuleDef Module(string id) => def.Modules.FirstOrDefault(m => m.Id == id);
        public bool IsInstalled(string id) => State.Modules.Contains(id);
        public IEnumerable<ShipModuleDef> Installed => def.Modules.Where(m => IsInstalled(m.Id));
        /// <summary>Modules the yard can fit.</summary>
        public IEnumerable<ShipModuleDef> Refits => def.OwnOrdersOnly ? Enumerable.Empty<ShipModuleDef>() : def.Modules.Where(m => !m.StartsInstalled && !m.FromStory);
        public bool HasPost(string id) => State.Posts.Contains(id);
        public int Upkeep => Math.Max(0, def.Balance.IsotopeUpkeep + Installed.Sum(m => m.UpkeepDelta));
        public int DriftCost => Math.Max(0, def.Balance.DriftIsotopeCost + Installed.Sum(m => m.DriftCostDelta));
        public bool HoldsFull => State.Isotopes >= def.Balance.CrossingIsotopes && State.Alloy >= def.Balance.CrossingAlloy;
        public int TurnsLeft => def.Balance.TurnsToSurvive - State.Turn;
        /// <summary>The next scan costs nothing and makes no noise: Ines Perrault flies it.</summary>
        public bool FreeScan => !string.IsNullOrEmpty(def.FreeScanFlag) && HasFlag(def.FreeScanFlag) && !State.FreeScanUsed;

        /// <summary>Signature an action would add right now, including camouflage and sweep amplification.</summary>
        public float Forecast(float raw) => NoiseSystem.Dampen(Amplified(raw), Camouflage);
        /// <summary>True when a probe is on the ship and this much more raw noise would give her away.</summary>
        bool WouldBeHeard(float raw) => raw > 0f && State.Sweep == SweepPhase.Active && mechanics.Any(m => m.ListensFor100) && !Hidden && State.Signature + Forecast(raw) >= NoiseSystem.Max;

        /// <summary>True when ending the turn now would certainly lose the ship to a probe the crew already know about.</summary>
        public bool EndTurnDeadly
        {
            get
            {
                if (State.Outcome != Outcome.None) return false;
                if (mechanics.Any(m => m.EndTurnLoses) || def.ClockOut == Outcome.Lost && State.Turn >= def.Balance.TurnsToSurvive && !mechanics.Any(m => m.WinsOnTheClock)) return true;
                if (!mechanics.Any(m => m.ListensFor100)) return false;
                float then = State.Signature + EndTurnForecast;
                if (State.Sweep == SweepPhase.Active && !Hidden && then >= NoiseSystem.Max) return true;
                return State.Turn < def.Balance.TurnsToSurvive && mechanics.Any(m => m.SureNextTurn) && !mechanics.Any(m => m.HiddenNextTurn) && then + (DecoyReady ? 0f : PingForecastNext) >= NoiseSystem.Max;
            }
        }
        float NextCover { get { foreach (var m in mechanics) if (m.CoverNextTurn >= 0f) return m.CoverNextTurn; return Camouflage; } }
        float PingForecastNext => NoiseSystem.Dampen(Ping(HasFlag(Flags.SoldOut) || def.Voice.Sold.VoiceId != "" && HasFlag(Flags.SharedCoordinates)), NextCover);

        /// <summary>What a harvest at a place would add to the signature.</summary>
        public float HarvestNoise(string nodeId, HarvestMode mode) => Forecast(RawHarvestNoise(nodeId, mode));
        float RawHarvestNoise(string nodeId, HarvestMode mode)
        {
            var n = Node(nodeId);
            return (mode == HarvestMode.Hot ? def.Balance.HotNoise : def.Balance.QuietNoise) * (1f + (n == null ? 0f : ChangesAt(n).Sum(x => x.WorkNoise)));
        }

        /// <summary>Raw noise the ship makes every turn whatever she does.</summary>
        float PassiveNoise => Installed.Sum(m => m.NoiseDelta) + State.Posts.Count * def.Balance.PostNoise
            + (HasFlag(Flags.Answered) && HasFlag(Flags.MargueriteResolved) ? def.Balance.MargueriteNoise : 0f) + mechanics.Sum(m => m.PassiveNoise);

        /// <summary>Cooling at the end of the turn. An action left unused is heat never made, so it cools too.</summary>
        float Decay => def.Balance.BaseDecay + def.Balance.CamouflageDecay * Camouflage + def.Balance.RestDecay * State.ActionsLeft;

        /// <summary>Change in signature if the turn ended here with nothing more done.</summary>
        public float EndTurnForecast
        {
            get
            {
                float raw = PassiveNoise + (State.Isotopes + Installed.Sum(m => m.IsotopeOutput) < Upkeep ? def.Balance.StarvedNoise : 0f);
                return Math.Clamp(Math.Max(0f, State.Signature - Decay) + (raw > 0 ? Forecast(raw) : raw), 0f, NoiseSystem.Max) - State.Signature;
            }
        }

        /// <summary>
        /// Turns until a sweep the crew already knows about may reach the ship: 0 while the probe is here, -1 if they know of none.
        /// </summary>
        public int SweepEta
        {
            get
            {
                int soonest = -1;
                foreach (var m in mechanics) { int eta = m.SweepEta; if (eta >= 0 && (soonest < 0 || eta < soonest)) soonest = eta; }
                return soonest;
            }
        }

        /// <summary>What the coming ping will add at the current anchorage, as far as the crew can know.</summary>
        public float PingForecast => PingReachesUs ? NoiseSystem.Dampen(Ping(HasFlag(Flags.SoldOut)), Camouflage) : 0f;
        /// <summary>The same for another place, if the ship were there.</summary>
        public float PingForecastAt(string nodeId) => PingReachesUs ? NoiseSystem.Dampen(Ping(HasFlag(Flags.SoldOut)), CoverAt(nodeId)) : 0f;

        /// <summary>True when the probe will be drawn off by a decoy, or the ship is where nothing can be heard.</summary>
        bool PingReachesUs => !Hidden && !DecoyReady;
        internal bool DecoyReady => HasFlag(Flags.DecoyDeployed) || Installed.Any(m => m.IsDecoy);
        /// <summary>True while the ship lies where a probe hears nothing.</summary>
        public bool Hidden => mechanics.Any(m => m.Hidden);

        float Ping(bool soldOut)
        {
            float ping = def.Balance.SweepPing + (State.SweepsPassed > 0 ? def.Balance.LaterSweepPing : 0f) + (soldOut ? def.Balance.SoldOutPing : 0f);
            return HasPost(State.LocationId) ? ping * def.Balance.PostPingFactor : ping;
        }

        float Amplified(float raw) =>
            State.Sweep == SweepPhase.Active && !Hidden ? raw * def.Balance.SweepNoiseMultiplier : raw;

        public int HarvestAmount(string nodeId, HarvestMode mode)
        {
            var node = Node(nodeId);
            if (node == null || node.IsotopeYield + node.AlloyYield <= 0) return 0;
            float amount = Math.Max(1, node.IsotopeYield + node.AlloyYield + ChangesAt(node).Sum(x => x.Yield));
            if (mode == HarvestMode.Quiet) amount *= def.Balance.QuietYieldFactor;
            // Paying the Guild's debt means giving the map back.
            if (node.Type == SectorType.Derelict && HasFlag(Flags.SalvageMap) && !HasFlag(Flags.DebtPaid)) amount *= def.Balance.SalvageMapFactor;
            if (node.Type == SectorType.Derelict && HasFlag(Flags.BoardedDerelict)) amount += def.Balance.BoardedYieldBonus;
            if (State.LocationId == nodeId) amount += def.Balance.AnchoredYieldBonus;
            amount += Installed.Sum(m => (mode == HarvestMode.Quiet ? m.QuietYieldDelta : m.HotYieldDelta) + (node.AlloyYield > 0 ? m.WreckYieldDelta : 0));
            amount *= 1f + mechanics.Sum(m => m.YieldBonus(nodeId));
            int whole = Math.Max(1, (int)Math.Round(amount, MidpointRounding.AwayFromZero));
            return node.Reserves > 0 ? Math.Min(whole, NodeStateOf(nodeId).Remaining) : whole;
        }

        /// <summary>How loud a place is to a walking probe, as far as the crew can tell.</summary>
        public float LoudnessOf(string nodeId)
        {
            var n = Node(nodeId);
            if (n == null) return 0f;
            return Math.Max(0f, n.Ambient + ChangesAt(n).Sum(x => x.Ambient) + mechanics.Sum(m => m.NoiseAt(nodeId))
                + (State.LocationId == nodeId ? State.Signature * def.Walk.ShipShare : 0f));
        }

        // ---- Orders and endings --------------------------------------------

        /// <summary>What Tamsin Roe wants done next. Never empty while the run lasts, and never takes a side on a story choice.</summary>
        public string Orders
        {
            get
            {
                var b = def.Balance; var s = State; var t = def.Orders;
                if (s.Outcome != Outcome.None) return "";
                if (PendingEvent != null) return "The bridge is waiting for your answer.";
                if (Finale != null) return Finale.Order;
                if (s.Sweep == SweepPhase.Active && !Hidden) return t.ProbeHere;
                var special = mechanics.Select(m => m.Order).FirstOrDefault(o => o != null);
                if (special != null) return special;
                if (SweepEta > 0 && !Hidden)
                {
                    if (!PingReachesUs) return t.DecoyWaiting;
                    if (s.Signature + PingForecast >= 80f || s.Signature >= b.LoudSignature)
                        return Camouflage < 0.5f ? t.Hide : t.CoolDown;
                    return t.Ready;
                }
                if (s.Signature >= b.LoudSignature) return t.TooLoud;
                if (s.Isotopes < Upkeep + 1) return t.LowFuel;
                var line = def.OrderLines.FirstOrDefault(o => Holds(o.When));
                if (line != null) return line.Text;
                if (HoldsFull) return s.Turn >= b.TurnsToSurvive ? t.LastTurn : Holds(def.LeaveWhen) ? t.MayLeave : t.TooSoon;
                return b.CrossingAlloy > 0
                    ? $"Fill the holds: {Math.Min(s.Isotopes, b.CrossingIsotopes)} of {b.CrossingIsotopes} isotopes, {Math.Min(s.Alloy, b.CrossingAlloy)} of {b.CrossingAlloy} alloy."
                    : $"Fuel for the way: {Math.Min(s.Isotopes, b.CrossingIsotopes)} of {b.CrossingIsotopes} isotopes.";
            }
        }

        /// <summary>The first spoken line on the ending card, or null.</summary>
        public LineDef EndingLine => Ending?.Lines.FirstOrDefault();

        /// <summary>The player's main choices, stated and never judged.</summary>
        public string EndingSummary => string.Join(" ", def.SummaryLines.Where(l => Holds(l.When)).Select(l => l.Text));

        /// <summary>How the chapter ended, or null while it lasts.</summary>
        public EndView Ending
        {
            get
            {
                var o = State.Outcome;
                if (o == Outcome.None) return null;
                bool lost = o == Outcome.Lost, clock = o == Outcome.CrossedPoor;
                var lines = lost ? new List<LineDef> { def.LostLine } : clock ? new List<LineDef> { def.ClockLine } : def.CrossedLines;
                return new EndView
                {
                    Title = lost ? def.LostTitle : clock ? def.ClockTitle : def.CrossedTitle,
                    Text = lost ? def.LostText : clock ? def.ClockText : def.CrossedText,
                    Summary = lost && Finale != null ? "" : EndingSummary,
                    Lines = lines.Where(l => l.VoiceId != "" && Holds(l.When)).ToList(),
                    MusicCue = o == Outcome.Ending ? def.Finale.MusicCue : ""
                };
            }
        }

        // ---- Offers --------------------------------------------------------

        /// <summary>Every order that belongs to a place, or to the ship herself when nodeId is empty. Blocked ones say why.</summary>
        public List<Offer> Offers(string nodeId)
        {
            var list = new List<Offer>();
            nodeId = nodeId ?? "";
            var b = def.Balance; var node = Node(nodeId);
            string Sig(float raw) => "Signature " + Signed(Forecast(raw));
            if (node != null && !def.OwnOrdersOnly && IsPresent(nodeId))
            {
                bool known = NodeStateOf(nodeId).Scanned, works = node.IsotopeYield + node.AlloyYield > 0;
                if (!known) list.Add(new Offer { Id = "scan", Target = nodeId, Label = FreeScan ? "Send the Marguerite" : "Send a drone",
                    Hint = FreeScan ? "Free, once this chapter. No noise, no action." : $"−{Units(b.ScanIsotopeCost)}. {Sig(b.ScanNoise)}.", UsesAction = !FreeScan, Raw = FreeScan ? 0f : b.ScanNoise, Blocked = WhyNotScan(nodeId) });
                if (works)
                {
                    string what = node.IsotopeYield > 0 ? "isotopes" : "alloy";
                    foreach (var mode in new[] { HarvestMode.Quiet, HarvestMode.Hot })
                        list.Add(new Offer { Id = mode == HarvestMode.Quiet ? "quiet" : "hot", Target = nodeId, Label = mode == HarvestMode.Quiet ? "Harvest, quiet" : "Harvest, hot",
                            Hint = $"+{HarvestAmount(nodeId, mode)} {what}. Signature {Signed(HarvestNoise(nodeId, mode))}.", Raw = RawHarvestNoise(nodeId, mode), Blocked = WhyNotHarvest(nodeId) });
                }
                var f = FactionAt(nodeId);
                if (f != null && f.Trades) list.Add(new Offer { Id = "trade", Target = nodeId, Label = "Trade", Hint = $"−{TradeCostAt(nodeId)} alloy, +{f.TradeIsotopes} isotopes. {Sig(b.TradeNoise)}.", Raw = b.TradeNoise, Blocked = WhyNotTrade(nodeId) });
                if (State.LocationId != nodeId && string.IsNullOrEmpty(node.NoAnchor) && node.Type != SectorType.Lifeboat)
                    list.Add(new Offer { Id = "drift", Target = nodeId, Label = "Drift here", Hint = $"{(State.Isotopes < DriftCost ? "No fuel: on her vents." : $"−{Units(DriftCost)}.")} {Sig(RawDriftNoise)}. {Math.Round(CoverAt(nodeId) * 100)}% cover.", Raw = RawDriftNoise, Blocked = WhyNotDrift(nodeId) });
                if (!HasPost(nodeId) && string.IsNullOrEmpty(node.NoAnchor) && node.Type != SectorType.Lifeboat)
                    list.Add(new Offer { Id = "post", Target = nodeId, Label = "Leave a listening post", Hint = $"−{b.PostAlloyCost} alloy. {Sig(b.PostDeployNoise)}.", Raw = b.PostDeployNoise, Blocked = WhyNotDeployPost(nodeId) });
            }
            foreach (var m in mechanics) m.AddOffers(nodeId, list);
            if (nodeId == "")
            {
                foreach (var m in Refits.Where(m => !IsInstalled(m.Id)))
                    list.Add(new Offer { Id = "refit", Target = m.Id, Label = m.DisplayName, Hint = $"−{m.AlloyCost} alloy. {m.Benefit} {m.Drawback}", UsesAction = false, Raw = b.RefitNoise, Blocked = WhyNotRefit(m.Id) });
                list.Add(new Offer { Id = "end", Label = "End turn", Hint = $"−{Units(Upkeep)}. Signature {Signed(EndTurnForecast)}. {string.Join(" ", mechanics.Select(m => m.EndTurnNote))}".TrimEnd(), UsesAction = false, Blocked = WhyNotEndTurn(), Deadly = EndTurnDeadly });
            }
            foreach (var o in list) if (o.Raw > 0f) o.Deadly = WouldBeHeard(o.Raw);
            return list;
        }

        /// <summary>Every order in the chapter, place by place and then the ship's own.</summary>
        public IEnumerable<Offer> AllOffers() => def.Nodes.SelectMany(n => Offers(n.Id)).Concat(Offers(""));

        public bool Do(Offer offer) => offer != null && Do(offer.Id, offer.Target);

        /// <summary>Gives any order by its id. False, and nothing happens, if it is not allowed now.</summary>
        public bool Do(string id, string target = "")
        {
            switch (id)
            {
                case "scan": return Scan(target);
                case "quiet": return Harvest(target, HarvestMode.Quiet);
                case "hot": return Harvest(target, HarvestMode.Hot);
                case "trade": return Trade(target);
                case "drift": return Drift(target);
                case "post": return DeployPost(target);
                case "refit": return Refit(target);
                case "end": return EndTurn();
            }
            var offer = SpecialOffers().FirstOrDefault(o => o.Id == id && o.Target == target);
            if (offer == null || offer.Blocked != null) return false;
            if (offer.UsesAction) State.ActionsLeft--;
            foreach (var m in mechanics) if (m.Do(id, target)) { Finish(); return true; }
            throw new InvalidOperationException("Nobody carries out the order " + offer);
        }

        /// <summary>Orders that only this chapter's mechanics or the ship's special modules give.</summary>
        public List<Offer> SpecialOffers()
        {
            var list = new List<Offer>();
            foreach (var m in mechanics) { foreach (var n in def.Nodes) m.AddOffers(n.Id, list); m.AddOffers("", list); }
            return list;
        }

        // Each Why* method returns null when the action is allowed, else a player-facing reason.

        string WhyNotAnswered() =>
            State.Outcome != Outcome.None ? "The run is over."
            : PendingEvent != null ? "The bridge is waiting for your answer." : null;

        internal string WhyNotAct() => WhyNotAnswered() ?? (State.ActionsLeft <= 0 ? "No actions left. End the turn." : null);

        string WhyAbsent(string id) => IsPresent(id) ? null : "Nothing is there.";
        string WhyNotUsual() => def.OwnOrdersOnly ? "There is no time for that here." : null;
        string WhyNot(Func<Mechanic, string> ask) => mechanics.Select(ask).FirstOrDefault(w => w != null);

        public string WhyNotScan(string id)
        {
            var node = Node(id);
            if (node == null) return "Select a contact first.";
            return WhyNotUsual() ?? (FreeScan ? WhyNotAnswered() : WhyNotAct()) ?? WhyAbsent(id)
                ?? (node.Type == SectorType.Lifeboat ? "You can hear her without a drone." : null)
                ?? (NodeStateOf(id).Scanned ? "Already scanned." : null)
                ?? WhyNot(m => m.WhyNotWork(id))
                ?? (!FreeScan && State.Isotopes < def.Balance.ScanIsotopeCost ? "Not enough isotopes for a drone." : null);
        }

        public string WhyNotHarvest(string id)
        {
            var node = Node(id);
            if (node == null) return "Select a contact first.";
            if (node.IsotopeYield + node.AlloyYield <= 0) return "Nothing to harvest here.";
            return WhyNotUsual() ?? WhyNotAct()
                ?? (IsPresent(id) ? null : "Nothing is there.")
                ?? (!NodeStateOf(id).Scanned ? "Scan it with a drone first." : null)
                ?? (def.Balance.WorkWhereAnchored && State.LocationId != id ? "Anchor there first." : null)
                ?? (node.Reserves > 0 && NodeStateOf(id).Remaining <= 0 ? "Picked clean." : null);
        }

        public string WhyNotTrade(string id)
        {
            if (Node(id) == null) return "Select a contact first.";
            var f = FactionAt(id);
            if (f == null || !f.Trades) return "No one here to trade with.";
            return WhyNotUsual() ?? WhyNotAct()
                ?? (!string.IsNullOrEmpty(f.ContactFlag) && !HasFlag(f.ContactFlag) ? "Scan them first to open a channel." : null)
                ?? (Trust(f.Id) < f.BetrayalRiskThreshold ? "They no longer answer your hails." : null)
                ?? WhyNot(m => m.WhyNotWork(id))
                ?? (State.Alloy < TradeCostAt(id) ? $"Needs {TradeCostAt(id)} alloy." : null);
        }

        public string WhyNotDrift(string id)
        {
            var node = Node(id);
            if (node == null) return "Select a contact first.";
            return WhyNotUsual() ?? WhyNotAct() ?? WhyAbsent(id)
                ?? (node.Type == SectorType.Lifeboat ? "She is in the open. There is nothing to anchor to." : null)
                ?? (string.IsNullOrEmpty(node.NoAnchor) ? null : node.NoAnchor)
                ?? (State.LocationId == id ? "Already anchored here." : null)
                ?? WhyNot(m => m.WhyNotDrift(id))
                ?? (State.Isotopes < DriftCost && def.Balance.VentDriftNoise <= 0f ? $"Drifting takes {DriftCost} isotopes." : null);
        }

        public string WhyNotDeployPost(string id)
        {
            var node = Node(id);
            if (node == null) return "Select a contact first.";
            return WhyNotUsual() ?? WhyNotAct() ?? WhyAbsent(id)
                ?? (node.Type == SectorType.Lifeboat || !string.IsNullOrEmpty(node.NoAnchor) ? "There is nothing there to hide a post in." : null)
                ?? (HasPost(id) ? "A post is already listening here." : null)
                ?? WhyNot(m => m.WhyNotWork(id))
                ?? (State.Alloy < def.Balance.PostAlloyCost ? $"Needs {def.Balance.PostAlloyCost} alloy." : null);
        }

        public string WhyNotRefit(string moduleId)
        {
            var m = Module(moduleId);
            if (m == null || m.StartsInstalled || m.FromStory) return "Nothing to fit.";
            if (IsInstalled(moduleId)) return "Fitted.";
            // Fitting takes alloy, not one of the turn's actions, so it can be done at any point in the turn.
            return WhyNotUsual() ?? WhyNotAnswered() ?? (State.Alloy < m.AlloyCost ? $"Needs {m.AlloyCost} alloy." : null);
        }

        public string WhyNotEndTurn() => WhyNotAnswered();

        // ---- Actions -------------------------------------------------------

        static string Plain(string name) => name.StartsWith("The ", StringComparison.Ordinal) ? name.Substring(4) : name;

        public bool Scan(string id)
        {
            if (WhyNotScan(id) != null) return false;
            bool free = FreeScan;
            if (free) State.FreeScanUsed = true;
            else
            {
                State.ActionsLeft--;
                State.Isotopes -= def.Balance.ScanIsotopeCost;
            }
            NodeStateOf(id).Scanned = true;
            Log($"The {(free ? "Marguerite" : "drone")} is back from the {Plain(Node(id).DisplayName)}.");
            SetFlag(Flags.Scanned(id));
            var f = FactionAt(id);
            if (f != null && !string.IsNullOrEmpty(f.ContactFlag)) SetFlag(f.ContactFlag);
            if (!free) Emit(Node(id).Position, def.Balance.ScanNoise);
            Finish();
            return true;
        }

        public bool Harvest(string id, HarvestMode mode)
        {
            if (WhyNotHarvest(id) != null) return false;
            var node = Node(id);
            int amount = HarvestAmount(id, mode);
            State.ActionsLeft--;
            if (node.Reserves > 0) NodeStateOf(id).Remaining -= amount;
            bool isotopes = node.IsotopeYield > 0;
            if (isotopes) State.Isotopes += amount; else State.Alloy += amount;
            Log($"Refineries run {(mode == HarvestMode.Hot ? "hot" : "quiet")}: +{amount} {(isotopes ? "isotopes" : "alloy")}.");
            Emit(node.Position, RawHarvestNoise(id, mode));
            if (mode == HarvestMode.Hot) WarnHot(6);
            Finish();
            return true;
        }

        public bool Trade(string id)
        {
            if (WhyNotTrade(id) != null) return false;
            var f = FactionAt(id);
            State.ActionsLeft--;
            State.Alloy -= TradeCostAt(id);
            State.Isotopes += f.TradeIsotopes;
            ChangeTrust(f.Id, 5);
            Log($"Encrypted handshake: +{f.TradeIsotopes} isotopes.");
            Emit(Node(id).Position, def.Balance.TradeNoise);
            Finish();
            return true;
        }

        public bool Drift(string id)
        {
            if (WhyNotDrift(id) != null) return false;
            State.ActionsLeft--;
            float noise = RawDriftNoise;
            State.Isotopes = Math.Max(0, State.Isotopes - DriftCost);
            // Engines burn before the new cloud can hide them.
            Emit(VesperPosition, noise);
            MoveTo(id);
            Log($"The Vesper anchors at the {Plain(Node(id).DisplayName)}.");
            Finish();
            return true;
        }

        /// <summary>Noise of the next drift. A ship out of fuel moves on her vents, and is louder.</summary>
        float RawDriftNoise => def.Balance.DriftNoise + (State.Isotopes < DriftCost ? def.Balance.VentDriftNoise : 0f);

        public bool DeployPost(string id)
        {
            if (WhyNotDeployPost(id) != null) return false;
            State.ActionsLeft--;
            State.Alloy -= def.Balance.PostAlloyCost;
            State.Posts.Add(id);
            Log($"A listening post goes dark at the {Plain(Node(id).DisplayName)}.");
            Emit(Node(id).Position, def.Balance.PostDeployNoise);
            Finish();
            return true;
        }

        /// <summary>Fits a module, replacing whatever was in its slot.</summary>
        public bool Refit(string moduleId)
        {
            if (WhyNotRefit(moduleId) != null) return false;
            var m = Module(moduleId);
            State.Alloy -= m.AlloyCost;
            Install(State.Modules, m.Id);
            Log($"{m.DisplayName} fitted.");
            Emit(VesperPosition, def.Balance.RefitNoise);
            Finish();
            return true;
        }

        void Install(List<string> modules, string id)
        {
            var slot = Module(id).Slot;
            if (slot != ModuleSlot.Learned) modules.RemoveAll(x => Module(x).Slot == slot);
            if (!modules.Contains(id)) modules.Add(id);
        }

        public bool Choose(int index)
        {
            var pending = PendingEvent;
            if (State.Outcome != Outcome.None || pending == null) return false;
            if (index < 0 || index >= pending.Choices.Count || WhyNotChoose(index) != null) return false;
            var c = pending.Choices[index];
            int isotopes = IsotopesOf(c), alloy = AlloyOf(c); float noise = NoiseOf(c);
            var extraFlags = c.Extras.Where(x => Holds(x.When) && x.SetFlag != "").Select(x => x.SetFlag).ToList();
            State.PendingEventId = "";
            if (pending.Choices.Count > 1) State.Choices.Add(c.Label);
            if (!string.IsNullOrEmpty(c.Sfx)) Cue(c.Sfx);
            State.Isotopes = Math.Max(0, State.Isotopes + isotopes);
            State.Alloy = Math.Max(0, State.Alloy + alloy);
            foreach (var t in c.Trust) ChangeTrust(t.Faction, t.Delta);
            State.NextTurnActionDelta += c.NextTurnActionDelta;
            if (!string.IsNullOrEmpty(c.SetFlag)) SetFlag(c.SetFlag);
            if (!string.IsNullOrEmpty(c.ClearFlag)) State.Flags.Remove(c.ClearFlag);
            foreach (var f in extraFlags) SetFlag(f);
            if (!string.IsNullOrEmpty(c.GivesModuleId)) Install(State.Modules, c.GivesModuleId);
            if (!string.IsNullOrEmpty(c.MoveToNodeId)) MoveTo(c.MoveToNodeId);
            if (c.DrawsProbe) State.Walk.LuredTo = State.LocationId;
            if (noise > 0) Emit(VesperPosition, noise);
            else Noise.Reduce(-noise);
            if (!string.IsNullOrEmpty(c.ResultText)) Log(c.ResultText);
            SayAll(c.Lines);
            if (!string.IsNullOrEmpty(c.Signal)) foreach (var m in mechanics) m.Signal(c.Signal);
            if (State.Outcome == Outcome.None && c.Result == ChoiceResult.Cross) End(Outcome.Crossed);
            Finish();
            return true;
        }

        public string WhyNotChoose(int index)
        {
            var e = PendingEvent;
            return e == null ? "Nothing to answer." : WhyNotChoose(e.Choices[index]);
        }

        string WhyNotChoose(EventChoiceDef c)
        {
            if (!Holds(c.Needs)) return c.NeedsText;
            if (!string.IsNullOrEmpty(c.MoveToNodeId))
            {
                if (State.LocationId == c.MoveToNodeId) return "You are already there.";
                var why = WhyNot(m => m.WhyNotDrift(c.MoveToNodeId));
                if (why != null) return why;
            }
            if (State.Isotopes + IsotopesOf(c) < 0) return $"Needs {-IsotopesOf(c)} isotopes.";
            return State.Alloy + AlloyOf(c) < 0 ? $"Needs {-AlloyOf(c)} alloy." : null;
        }

        int IsotopesOf(EventChoiceDef c) => c.IsotopeDelta + c.Extras.Where(x => Holds(x.When)).Sum(x => x.IsotopeDelta);
        int AlloyOf(EventChoiceDef c) => c.TakesAllAlloy ? -State.Alloy : c.AlloyDelta + c.Extras.Where(x => Holds(x.When)).Sum(x => x.AlloyDelta);
        float NoiseOf(EventChoiceDef c) => c.NoiseDelta + c.Extras.Where(x => Holds(x.When)).Sum(x => x.NoiseDelta);

        static string Units(int isotopes) => isotopes + (isotopes == 1 ? " isotope" : " isotopes");
        internal static string Signed(float n) { int i = (int)Math.Round(n); return (i < 0 ? "−" : "+") + Math.Abs(i); }

        /// <summary>A choice's rules text with today's numbers in it.</summary>
        public string Describe(EventChoiceDef c)
        {
            float noise = NoiseOf(c);
            return c.Detail.Replace("{alloy}", Signed(AlloyOf(c))).Replace("{isotopes}", Signed(IsotopesOf(c)))
                .Replace("{noise}", Signed(noise > 0 ? Forecast(noise) : noise));
        }

        public bool EndTurn()
        {
            if (WhyNotEndTurn() != null) return false;
            var b = def.Balance;

            bool saturated = State.Signature >= NoiseSystem.Max;
            foreach (var m in mechanics) m.TurnCloses();
            State.Isotopes += Installed.Sum(m => m.IsotopeOutput);
            State.Alloy += Installed.Sum(m => m.AlloyOutput);
            float passive = PassiveNoise;
            if (State.Isotopes < Upkeep)
            {
                passive += b.StarvedNoise;
                Log(def.Orders.Starved);
            }
            State.Isotopes = Math.Max(0, State.Isotopes - Upkeep);
            // The hull cools first, so the change shown on the End Turn button is the whole truth.
            Noise.Reduce(Decay);
            if (passive > 0) Emit(VesperPosition, passive); else Noise.Reduce(-passive);
            if (State.Outcome != Outcome.None) { Finish(); return true; }

            foreach (var m in mechanics) m.EndTurn(saturated);
            if (State.Outcome != Outcome.None) { Finish(); return true; }

            if (State.Turn >= b.TurnsToSurvive)
            {
                End(def.FullHoldsCross && HoldsFull && Holds(def.LeaveWhen) ? Outcome.Crossed : def.ClockOut);
                Finish();
                return true;
            }

            State.Turn++;
            State.ActionsLeft = Math.Max(0, b.ActionsPerTurn + State.NextTurnActionDelta);
            State.NextTurnActionDelta = 0;
            foreach (var m in mechanics) if (State.Outcome == Outcome.None) m.StartTurn();
            Finish();
            return true;
        }

        // ---- Used by the mechanics -------------------------------------------

        /// <summary>A probe is on the ship: the ping lands unless a decoy meets it or the ship cannot be heard.</summary>
        internal void ProbeArrives()
        {
            SetSweep(SweepPhase.Active);
            if (Hidden)
            {
                Log("It passes over the dark, and hears nothing.");
                return;
            }
            Say(def.Voice.Active);
            if (DecoyReady)
            {
                // A decoy already launched goes first; the rack is kept for next time.
                if (!HasFlag(Flags.DecoyDeployed)) State.Modules.Remove(Installed.First(m => m.IsDecoy).Id);
                Log("The probe turns towards your decoy.");
                CheckExposure();
                return;
            }
            bool sold = def.Voice.Sold.VoiceId != "" && HasFlag(Flags.SharedCoordinates);
            if (sold && !HasFlag(Flags.SoldOut))
            {
                SetFlag(Flags.SoldOut);
                Say(def.Voice.Sold);
            }
            // The ping is the probe's own strength, so sweep amplification does not apply.
            Noise.Emit(VesperPosition, Ping(sold), Camouflage);
            CheckExposure();
        }

        /// <summary>The probe has left the ship.</summary>
        internal void ProbeLeaves(bool say)
        {
            State.Flags.Remove(Flags.DecoyDeployed);
            State.SweepsPassed++;
            if (say) { Log("The probe has passed."); Say(def.Voice.Pass); }
        }

        internal void Emit(SimVector origin, float raw)
        {
            Noise.Emit(origin, Amplified(raw), Camouflage);
            CheckExposure();
        }

        internal void EmitHere(float raw) => Emit(VesperPosition, raw);

        void CheckExposure()
        {
            if (mechanics.Any(m => m.Heard)) End(Outcome.Lost);
        }

        internal void MoveTo(string id)
        {
            State.LocationId = id;
            Moved?.Invoke(id);
        }

        internal void ChangeTrust(string faction, int delta)
        {
            var t = State.Trust.FirstOrDefault(x => x.Faction == faction);
            if (t == null) State.Trust.Add(t = new FactionTrust { Faction = faction });
            t.Trust = Math.Clamp(t.Trust + delta, -100, 100);
        }

        internal void SetSweep(SweepPhase phase)
        {
            State.Sweep = phase;
            SweepChanged?.Invoke(phase);
        }

        internal void SetFlag(string flag) { if (!HasFlag(flag)) State.Flags.Add(flag); }
        internal void ClearFlag(string flag) => State.Flags.Remove(flag);
        internal void Say(LineDef line) { if (line != null && line.VoiceId != "" && Holds(line.When)) Spoke?.Invoke(line); }
        void SayAll(IEnumerable<LineDef> lines) { foreach (var l in lines) Say(l); }
        internal void Log(string line) => Logged?.Invoke(line);
        internal void Cue(string cue) => Cued?.Invoke(cue);

        internal void End(Outcome outcome, EndingId ending = EndingId.None)
        {
            if (State.Outcome != Outcome.None) return;
            State.Outcome = outcome;
            State.Ending = ending;
            Ended?.Invoke(outcome);
        }

        // ---- Internals -----------------------------------------------------

        void Finish()
        {
            foreach (var m in mechanics) m.Settle();
            if (State.Outcome == Outcome.None && PendingEvent == null) RaiseNextEvent();
            Changed?.Invoke();
        }

        /// <summary>Halloran speaks up on a hot harvest, but not every time.</summary>
        void WarnHot(int every)
        {
            if (State.Outcome != Outcome.None || State.HotWarningTurn > 0 && State.Turn - State.HotWarningTurn < every) return;
            State.HotWarningTurn = State.Turn;
            Say(Script.Hot);
        }

        int SeenOn(string eventId)
        {
            int at = State.SeenEvents.IndexOf(eventId);
            return at < 0 ? 0 : State.SeenTurns[at];
        }

        void RaiseNextEvent()
        {
            foreach (var m in mechanics)
            {
                string id = m.WantsCard;
                if (id == null) continue;
                Raise(m.Card(id));
                return;
            }
            foreach (var e in def.Events)
            {
                int seen = SeenOn(e.Id);
                if (seen > 0 && (!e.Repeats || seen >= State.Turn) || !Triggered(e)) continue;
                Raise(e);
                return;
            }
        }

        void Raise(ChapterEventDef e)
        {
            if (SeenOn(e.Id) > 0) State.SeenTurns[State.SeenEvents.IndexOf(e.Id)] = State.Turn;
            else { State.SeenEvents.Add(e.Id); State.SeenTurns.Add(State.Turn); }
            foreach (var flag in e.RaisesFlags) SetFlag(flag);
            State.PendingEventId = e.Id;
            if (!string.IsNullOrEmpty(e.Cue)) Cue(e.Cue);
            EventRaised?.Invoke(e);
        }

        bool Triggered(ChapterEventDef e)
        {
            if (!Holds(e.When)) return false;
            if (e.NotNearSweep && State.Sweep != SweepPhase.Clear) return false;
            if (e.RequiresFullHolds && !HoldsFull) return false;
            if (e.RequiresAffordable && !e.Choices.Take(e.Choices.Count - 1).Any(c => WhyNotChoose(c) == null)) return false;
            if (!string.IsNullOrEmpty(e.AfterEventId) && (SeenOn(e.AfterEventId) == 0 || SeenOn(e.AfterEventId) >= State.Turn)) return false;
            bool early = !string.IsNullOrEmpty(e.EarlyFlag) && HasFlag(e.EarlyFlag);
            return (early || State.Turn >= e.MinTurn) && State.Signature >= e.MinNoise;
        }
    }
}
