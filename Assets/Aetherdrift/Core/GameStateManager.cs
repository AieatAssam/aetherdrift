using System;
using System.Collections.Generic;
using System.Linq;

namespace Aetherdrift.Core
{
    /// <summary>Turn controller and rules for the slice. Contains no engine types.</summary>
    public sealed class GameStateManager
    {
        readonly ChapterDefinition def;

        public GameState State { get; }
        public NoiseSystem Noise { get; }
        public Balance Balance => def.Balance;
        public EnclaveDef Enclave => def.Enclave;
        public IReadOnlyList<SectorNodeDef> Nodes => def.Nodes;

        public event Action Changed;
        public event Action<string> Logged;
        /// <summary>Somebody says something outside a card.</summary>
        public event Action<LineDef> Spoke;
        public event Action<ChapterEventDef> EventRaised;
        public event Action<SweepPhase> SweepChanged;
        public event Action<Outcome> Ended;

        public GameStateManager(ChapterDefinition definition, GameState saved = null)
        {
            def = definition ?? throw new ArgumentNullException(nameof(definition));
            State = Usable(saved) ? saved : NewState();
            Noise = new NoiseSystem(State);
        }

        /// <summary>A save from another version, or one that no longer matches the chapter, starts a new run instead.</summary>
        bool Usable(GameState s) =>
            s != null && s.Version == GameState.CurrentVersion
            && s.Nodes != null && def.Nodes.All(n => s.Nodes.Any(x => x.Id == n.Id))
            && s.Flags != null && s.SeenEvents != null && s.SeenTurns != null && s.SeenEvents.Count == s.SeenTurns.Count
            && s.Modules != null && s.Modules.All(id => Module(id) != null) && s.Posts != null
            && (string.IsNullOrEmpty(s.PendingEventId) || def.Events.Any(e => e.Id == s.PendingEventId));

        /// <summary>Call once listeners are attached. Says the arrival line on a new run.</summary>
        public void Begin()
        {
            if (State.Arrived) return;
            State.Arrived = true;
            Say(Script.Open);
            Finish();
        }

        GameState NewState()
        {
            var b = def.Balance;
            return new GameState
            {
                ActionsLeft = b.ActionsPerTurn,
                Isotopes = b.StartingIsotopes,
                Alloy = b.StartingAlloy,
                Signature = b.StartingSignature,
                Trust = def.Enclave.StartingTrust,
                NextSweepTurn = b.SweepTurns.Count > 0 ? b.SweepTurns[0] : 0,
                Modules = def.Modules.Where(m => m.StartsInstalled).Select(m => m.Id).ToList(),
                Nodes = def.Nodes.Select(n => new NodeState
                {
                    Id = n.Id, Scanned = n.StartsScanned, Remaining = n.Reserves
                }).ToList()
            };
        }

        // ---- Queries -------------------------------------------------------

        public SectorNodeDef Node(string id) => def.Nodes.FirstOrDefault(n => n.Id == id);
        public NodeState NodeStateOf(string id) => State.Nodes.FirstOrDefault(n => n.Id == id);
        public bool HasFlag(string flag) => State.Flags.Contains(flag);
        public float Camouflage => Node(State.LocationId)?.CamouflageBonus ?? def.Balance.OpenSpaceCamouflage;
        public SimVector VesperPosition => Node(State.LocationId)?.Position ?? new SimVector(0, 0, 0);
        public ChapterEventDef PendingEvent => def.Events.FirstOrDefault(e => e.Id == State.PendingEventId);
        public int TradeCost => HasFlag(Flags.SharedCoordinates) ? def.Enclave.DiscountAlloyCost : def.Enclave.TradeAlloyCost;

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
        public IEnumerable<ShipModuleDef> Refits => def.Modules.Where(m => !m.StartsInstalled);
        public bool HasPost(string id) => State.Posts.Contains(id);
        public int Upkeep => Math.Max(0, def.Balance.IsotopeUpkeep + Installed.Sum(m => m.UpkeepDelta));
        public int DriftCost => Math.Max(0, def.Balance.DriftIsotopeCost + Installed.Sum(m => m.DriftCostDelta));
        public bool HoldsFull => State.Isotopes >= def.Balance.CrossingIsotopes && State.Alloy >= def.Balance.CrossingAlloy;

        /// <summary>Signature an action would add right now, including camouflage and sweep amplification.</summary>
        public float Forecast(float raw) => NoiseSystem.Dampen(Amplified(raw), Camouflage);

        /// <summary>Raw noise the ship makes every turn whatever she does.</summary>
        float PassiveNoise => Installed.Sum(m => m.NoiseDelta) + State.Posts.Count * def.Balance.PostNoise
            + (HasFlag(Flags.Answered) && HasFlag(Flags.MargueriteResolved) ? def.Balance.MargueriteNoise : 0f);

        /// <summary>Cooling at the end of the turn. An action left unused is heat never made, so it cools too.</summary>
        float Decay => def.Balance.BaseDecay + def.Balance.CamouflageDecay * Camouflage + def.Balance.RestDecay * State.ActionsLeft;

        /// <summary>Change in signature if the turn ended here with nothing more done.</summary>
        public float EndTurnForecast
        {
            get
            {
                float raw = PassiveNoise + (State.Isotopes < Upkeep ? def.Balance.StarvedNoise : 0f);
                return Math.Clamp(Math.Max(0f, State.Signature - Decay) + (raw > 0 ? Forecast(raw) : raw), 0f, NoiseSystem.Max) - State.Signature;
            }
        }

        /// <summary>
        /// Turns until a sweep the crew already knows about: 0 while the probe is here, -1 if they know of none.
        /// A listening post gives one more turn of notice.
        /// </summary>
        public int SweepEta
        {
            get
            {
                if (State.Sweep == SweepPhase.Active) return 0;
                int turns = State.NextSweepTurn - State.Turn;
                return turns >= 1 && turns <= (State.Posts.Count > 0 ? 2 : 1) ? turns : -1;
            }
        }

        /// <summary>What the coming ping will add at the current anchorage, as far as the crew can know.</summary>
        public float PingForecast => PingReachesUs ? NoiseSystem.Dampen(Ping(HasFlag(Flags.SoldOut)), Camouflage) : 0f;

        bool PingReachesUs => !HasFlag(Flags.DecoyDeployed) && !Installed.Any(m => m.IsDecoy);

        float Ping(bool soldOut)
        {
            float ping = def.Balance.SweepPing + (State.SweepsPassed > 0 ? def.Balance.LaterSweepPing : 0f) + (soldOut ? def.Balance.SoldOutPing : 0f);
            return HasPost(State.LocationId) ? ping * def.Balance.PostPingFactor : ping;
        }

        float Amplified(float raw) =>
            State.Sweep == SweepPhase.Active ? raw * def.Balance.SweepNoiseMultiplier : raw;

        public int HarvestAmount(string nodeId, HarvestMode mode)
        {
            var node = Node(nodeId);
            if (node == null || node.IsotopeYield + node.AlloyYield <= 0) return 0;
            float amount = node.IsotopeYield + node.AlloyYield;
            if (mode == HarvestMode.Quiet) amount *= def.Balance.QuietYieldFactor;
            if (node.Type == SectorType.Derelict && HasFlag(Flags.SalvageMap)) amount *= def.Balance.SalvageMapFactor;
            if (node.Type == SectorType.Derelict && HasFlag(Flags.BoardedDerelict)) amount += def.Balance.BoardedYieldBonus;
            if (State.LocationId == nodeId) amount += def.Balance.AnchoredYieldBonus;
            amount += Installed.Sum(m => mode == HarvestMode.Quiet ? m.QuietYieldDelta : m.HotYieldDelta);
            int whole = Math.Max(1, (int)Math.Round(amount, MidpointRounding.AwayFromZero));
            return node.Reserves > 0 ? Math.Min(whole, NodeStateOf(nodeId).Remaining) : whole;
        }

        // ---- Orders and endings --------------------------------------------

        /// <summary>What Tamsin Roe wants done next. Never empty while the run lasts, and never takes a side on a story choice.</summary>
        public string Orders
        {
            get
            {
                var b = def.Balance; var s = State;
                if (s.Outcome != Outcome.Playing) return "";
                if (PendingEvent != null) return "The bridge is waiting for your answer.";
                if (s.Sweep == SweepPhase.Active) return "Stay under 100 until the probe has passed.";
                if (SweepEta > 0)
                {
                    if (!PingReachesUs) return "Keep the hull cool. A decoy will meet the probe.";
                    if (s.Signature + PingForecast >= 80f || s.Signature >= b.LoudSignature)
                        return Camouflage < 0.5f ? "Get into the gas and cool the hull before the probe comes." : "Do nothing loud. Let the hull cool before the probe comes.";
                    return "Cool enough. Be quiet when the probe comes.";
                }
                if (s.Signature >= b.LoudSignature) return "We are too loud. Let the hull cool, in the gas if you can.";
                if (s.Isotopes < Upkeep + 1) return "Fuel is almost gone. Harvest the gas pocket.";
                var derelict = def.Nodes.FirstOrDefault(n => n.Type == SectorType.Derelict);
                if (derelict != null && !NodeStateOf(derelict.Id).Scanned) return "Send a drone to the derelict first.";
                if (HoldsFull)
                    return s.Turn >= b.TurnsToSurvive ? "Last turn. Stay dark, and it is done."
                        : HasFlag(Flags.MargueriteResolved) ? "The holds are full. Stay dark, or leave when the way is clear."
                        : "The holds are full. Stay dark. It is too soon to leave.";
                return $"Fill the holds: {Math.Min(s.Isotopes, b.CrossingIsotopes)} of {b.CrossingIsotopes} isotopes, {Math.Min(s.Alloy, b.CrossingAlloy)} of {b.CrossingAlloy} alloy.";
            }
        }

        /// <summary>The spoken line on the ending card, or null.</summary>
        public LineDef EndingLine => State.Outcome == Outcome.Extinguished ? Script.Lost
            : State.Outcome == Outcome.SurvivedTenTurns ? Script.Dark : null;

        /// <summary>The player's main choices, stated and never judged.</summary>
        public string EndingSummary
        {
            get
            {
                string guild = HasFlag(Flags.SharedCoordinates) ? "You told the Guild where you sleep" : HasFlag(Flags.SalvageMap) ? "You took the Guild's map" : "";
                string wall = HasFlag(Flags.KeptDrawing) ? "you kept the drawing of the Lantern" : HasFlag(Flags.BurnedDrawing) ? "you destroyed the drawing of the Lantern" : "";
                string first = guild != "" && wall != "" ? $"{guild}, and {wall}." : guild != "" ? guild + "." : wall != "" ? char.ToUpperInvariant(wall[0]) + wall.Substring(1) + "." : "";
                string marguerite = HasFlag(Flags.Answered) ? (HasFlag(Flags.MargueriteResolved) ? "You answered the Marguerite, and forty people came aboard." : "You answered the Marguerite.")
                    : HasFlag(Flags.StayedSilent) ? "You did not answer the Marguerite."
                    : HasFlag(Flags.GuildWarned) ? "You paid the Guild to warn the Marguerite. You never learned whether it arrived." : "";
                return (first + " " + marguerite).Trim();
            }
        }

        // Each Why* method returns null when the action is allowed, else a player-facing reason.

        string WhyNotAnswered() =>
            State.Outcome != Outcome.Playing ? "The run is over."
            : PendingEvent != null ? "The bridge is waiting for your answer." : null;

        string WhyNotAct() => WhyNotAnswered() ?? (State.ActionsLeft <= 0 ? "No actions left. End the turn." : null);

        string WhyAbsent(string id) => IsPresent(id) ? null : "Nothing is there.";

        public string WhyNotScan(string id)
        {
            var node = Node(id);
            if (node == null) return "Select a contact first.";
            return WhyNotAct() ?? WhyAbsent(id)
                ?? (node.Type == SectorType.Lifeboat ? "You can hear her without a drone." : null)
                ?? (NodeStateOf(id).Scanned ? "Already scanned." : null)
                ?? (State.Isotopes < def.Balance.ScanIsotopeCost ? "Not enough isotopes for a drone." : null);
        }

        public string WhyNotHarvest(string id)
        {
            var node = Node(id);
            if (node == null) return "Select a contact first.";
            if (node.IsotopeYield + node.AlloyYield <= 0) return "Nothing to harvest here.";
            return WhyNotAct()
                ?? (!NodeStateOf(id).Scanned ? "Scan it with a drone first." : null)
                ?? (node.Reserves > 0 && NodeStateOf(id).Remaining <= 0 ? "Picked clean." : null);
        }

        public string WhyNotTrade(string id)
        {
            if (Node(id) == null) return "Select a contact first.";
            if (id != def.Enclave.NodeId) return "No one here to trade with.";
            return WhyNotAct()
                ?? (!HasFlag(Flags.GuildContact) ? "Scan them first to open a channel." : null)
                ?? (State.Trust < def.Enclave.BetrayalRiskThreshold ? "They no longer answer your hails." : null)
                ?? (State.Alloy < TradeCost ? $"Needs {TradeCost} alloy." : null);
        }

        public string WhyNotDrift(string id)
        {
            var node = Node(id);
            if (node == null) return "Select a contact first.";
            return WhyNotAct() ?? WhyAbsent(id)
                ?? (node.Type == SectorType.Lifeboat ? "She is in the open. There is nothing to anchor to." : null)
                ?? (State.LocationId == id ? "Already anchored here." : null)
                ?? (State.Isotopes < DriftCost ? $"Drifting takes {DriftCost} isotopes." : null);
        }

        public string WhyNotDeployPost(string id)
        {
            var node = Node(id);
            if (node == null) return "Select a contact first.";
            return WhyNotAct() ?? WhyAbsent(id)
                ?? (node.Type == SectorType.Lifeboat ? "There is nothing there to hide a post in." : null)
                ?? (HasPost(id) ? "A post is already listening here." : null)
                ?? (State.Alloy < def.Balance.PostAlloyCost ? $"Needs {def.Balance.PostAlloyCost} alloy." : null);
        }

        public string WhyNotRefit(string moduleId)
        {
            var m = Module(moduleId);
            if (m == null || m.StartsInstalled) return "Nothing to fit.";
            if (IsInstalled(moduleId)) return "Fitted.";
            // Fitting takes alloy, not one of the turn's actions, so it can be done at any point in the turn.
            return WhyNotAnswered() ?? (State.Alloy < m.AlloyCost ? $"Needs {m.AlloyCost} alloy." : null);
        }

        public string WhyNotEndTurn() => WhyNotAnswered();

        // ---- Actions -------------------------------------------------------

        public bool Scan(string id)
        {
            if (WhyNotScan(id) != null) return false;
            State.ActionsLeft--;
            State.Isotopes -= def.Balance.ScanIsotopeCost;
            NodeStateOf(id).Scanned = true;
            Log($"The drone is back from the {Node(id).DisplayName.Replace("The ", "")}.");
            SetFlag(Flags.Scanned(id));
            if (id == def.Enclave.NodeId) SetFlag(Flags.GuildContact);
            Emit(Node(id).Position, def.Balance.ScanNoise);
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
            Emit(node.Position, mode == HarvestMode.Hot ? def.Balance.HotNoise : def.Balance.QuietNoise);
            if (mode == HarvestMode.Hot) WarnHot(6);
            Finish();
            return true;
        }

        public bool Trade(string id)
        {
            if (WhyNotTrade(id) != null) return false;
            State.ActionsLeft--;
            State.Alloy -= TradeCost;
            State.Isotopes += def.Enclave.TradeIsotopes;
            State.Trust = Math.Min(100, State.Trust + 5);
            Log($"Encrypted handshake: +{def.Enclave.TradeIsotopes} isotopes.");
            Emit(Node(id).Position, def.Balance.TradeNoise);
            Finish();
            return true;
        }

        public bool Drift(string id)
        {
            if (WhyNotDrift(id) != null) return false;
            State.ActionsLeft--;
            State.Isotopes -= DriftCost;
            // Engines burn before the new cloud can hide them.
            Emit(VesperPosition, def.Balance.DriftNoise);
            State.LocationId = id;
            Log($"The Vesper anchors at the {Node(id).DisplayName.Replace("The ", "")}.");
            Finish();
            return true;
        }

        public bool DeployPost(string id)
        {
            if (WhyNotDeployPost(id) != null) return false;
            State.ActionsLeft--;
            State.Alloy -= def.Balance.PostAlloyCost;
            State.Posts.Add(id);
            Log($"A listening post goes dark at the {Node(id).DisplayName.Replace("The ", "")}.");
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
            State.Modules.RemoveAll(id => Module(id).Slot == m.Slot);
            State.Modules.Add(m.Id);
            Log($"{m.DisplayName} fitted.");
            Emit(VesperPosition, def.Balance.RefitNoise);
            Finish();
            return true;
        }

        public bool Choose(int index)
        {
            var pending = PendingEvent;
            if (State.Outcome != Outcome.Playing || pending == null) return false;
            if (index < 0 || index >= pending.Choices.Count || WhyNotChoose(index) != null) return false;
            var c = pending.Choices[index];
            State.PendingEventId = "";
            State.Isotopes = Math.Max(0, State.Isotopes + c.IsotopeDelta);
            State.Alloy = Math.Max(0, State.Alloy + AlloyDelta(c));
            State.Trust = Math.Clamp(State.Trust + c.TrustDelta, -100, 100);
            State.NextTurnActionDelta += c.NextTurnActionDelta;
            if (!string.IsNullOrEmpty(c.SetFlag)) SetFlag(c.SetFlag);
            if (!string.IsNullOrEmpty(c.MoveToNodeId)) State.LocationId = c.MoveToNodeId;
            if (c.NoiseDelta > 0) Emit(VesperPosition, c.NoiseDelta);
            else Noise.Reduce(-c.NoiseDelta);
            if (!string.IsNullOrEmpty(c.ResultText)) Log(c.ResultText);
            foreach (var line in c.Lines) Say(line);
            if (State.Outcome == Outcome.Playing && c.Result == ChoiceResult.BeginChapterTwo)
            {
                State.Chapter = 2;
                End(Outcome.ReachedChapterTwo);
            }
            Finish();
            return true;
        }

        public string WhyNotChoose(int index)
        {
            if (PendingEvent == null) return "Nothing to answer.";
            var c = PendingEvent.Choices[index];
            if (!string.IsNullOrEmpty(c.MoveToNodeId) && State.LocationId == c.MoveToNodeId) return "You are already there.";
            if (State.Isotopes + c.IsotopeDelta < 0) return $"Needs {-c.IsotopeDelta} isotopes.";
            return State.Alloy + AlloyDelta(c) < 0 ? $"Needs {-AlloyDelta(c)} alloy." : null;
        }

        int AlloyDelta(EventChoiceDef c) =>
            c.AlloyDelta + (State.Trust < def.Enclave.BetrayalRiskThreshold ? c.DistrustAlloyDelta : 0);

        /// <summary>A choice's rules text with today's numbers in it.</summary>
        public string Describe(EventChoiceDef c)
        {
            string Signed(int n) => (n < 0 ? "−" : "+") + Math.Abs(n);
            return c.Detail.Replace("{alloy}", Signed(AlloyDelta(c)))
                .Replace("{noise}", Signed((int)Math.Round(c.NoiseDelta > 0 ? Forecast(c.NoiseDelta) : c.NoiseDelta)));
        }

        public bool EndTurn()
        {
            if (WhyNotEndTurn() != null) return false;
            var b = def.Balance;

            bool saturated = State.Signature >= NoiseSystem.Max;
            State.Isotopes += Installed.Sum(m => m.IsotopeOutput);
            State.Alloy += Installed.Sum(m => m.AlloyOutput);
            float passive = PassiveNoise;
            if (State.Isotopes < Upkeep)
            {
                passive += b.StarvedNoise;
                Log("Reactor starved. Emergency vents flare.");
            }
            State.Isotopes = Math.Max(0, State.Isotopes - Upkeep);
            // The hull cools first, so the change shown on the End Turn button is the whole truth.
            Noise.Reduce(Decay);
            if (passive > 0) Emit(VesperPosition, passive); else Noise.Reduce(-passive);
            if (State.Outcome != Outcome.Playing) { Finish(); return true; }

            if (State.Sweep == SweepPhase.Active)
            {
                SetFlag(Flags.SweepSurvived);
                State.Flags.Remove(Flags.DecoyDeployed);
                State.SweepsPassed++;
                State.NextSweepTurn = b.SweepTurns.FirstOrDefault(t => t > State.Turn + 1); // never without a warning turn
                Log("The probe has passed.");
                Say(Script.SweepPass);
                SetSweep(SweepPhase.Clear);
            }

            // A saturated signature brings a sweep early, always with a turn of warning, and two with a post out.
            int soonest = State.Turn + (State.Posts.Count > 0 ? 3 : 2);
            if (saturated && (State.NextSweepTurn <= State.Turn || State.NextSweepTurn > soonest))
            {
                State.NextSweepTurn = soonest;
                Log("Something heard that.");
            }

            if (State.Turn >= b.TurnsToSurvive)
            {
                End(Outcome.SurvivedTenTurns);
                Finish();
                return true;
            }

            State.Turn++;
            State.ActionsLeft = Math.Max(0, b.ActionsPerTurn + State.NextTurnActionDelta);
            State.NextTurnActionDelta = 0;

            if (State.NextSweepTurn == State.Turn) BeginSweep();
            else if (State.NextSweepTurn == State.Turn + 1)
            {
                // The first warning is a card. After that Bao only has to say it.
                if (HasFlag(Flags.SweepWarned)) Say(Script.SweepWarn);
                SetFlag(Flags.SweepWarned);
                { if (State.SweepsPassed > 0) Log("This one will be stronger."); }
                SetSweep(SweepPhase.Warned);
            }
            else if (SweepEta == 2) Log("The listening post hears it first.");
            Finish();
            return true;
        }

        // ---- Internals -----------------------------------------------------

        void BeginSweep()
        {
            SetSweep(SweepPhase.Active);
            Say(Script.SweepActive);
            var rack = Installed.FirstOrDefault(m => m.IsDecoy);
            if (!PingReachesUs)
            {
                // A decoy already launched goes first; the rack is kept for next time.
                if (!HasFlag(Flags.DecoyDeployed)) State.Modules.Remove(rack.Id);
                Log("The probe turns towards your decoy.");
                CheckExposure();
                return;
            }
            bool sold = HasFlag(Flags.SharedCoordinates);
            if (sold && !HasFlag(Flags.SoldOut))
            {
                SetFlag(Flags.SoldOut);
                Say(Script.Sold);
            }
            float ping = Ping(sold);
            // The ping is the probe's own strength, so sweep amplification does not apply.
            Noise.Emit(VesperPosition, ping, Camouflage);
            CheckExposure();
        }

        void Emit(SimVector origin, float raw)
        {
            Noise.Emit(origin, Amplified(raw), Camouflage);
            CheckExposure();
        }

        void CheckExposure()
        {
            if (State.Sweep == SweepPhase.Active && State.Signature >= NoiseSystem.Max)
                End(Outcome.Extinguished);
        }

        void Finish()
        {
            if (State.Outcome == Outcome.Playing && PendingEvent == null) RaiseNextEvent();
            Changed?.Invoke();
        }

        /// <summary>Halloran speaks up on a hot harvest, but not every time.</summary>
        void WarnHot(int every)
        {
            if (State.Outcome != Outcome.Playing || State.HotWarningTurn > 0 && State.Turn - State.HotWarningTurn < every) return;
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
            foreach (var e in def.Events)
            {
                int seen = SeenOn(e.Id);
                if (seen > 0 && (!e.Repeats || seen >= State.Turn) || !Triggered(e)) continue;
                if (seen > 0) State.SeenTurns[State.SeenEvents.IndexOf(e.Id)] = State.Turn;
                else { State.SeenEvents.Add(e.Id); State.SeenTurns.Add(State.Turn); }
                foreach (var flag in e.RaisesFlags) SetFlag(flag);
                State.PendingEventId = e.Id;
                EventRaised?.Invoke(e);
                return;
            }
        }

        bool Triggered(ChapterEventDef e)
        {
            if (e.Chapter != State.Chapter) return false;
            if (!e.RequiresFlags.All(HasFlag)) return false;
            if (e.NotNearSweep && State.Sweep != SweepPhase.Clear) return false;
            if (e.RequiresFullHolds && !HoldsFull) return false;
            if (!string.IsNullOrEmpty(e.AfterEventId) && (SeenOn(e.AfterEventId) == 0 || SeenOn(e.AfterEventId) >= State.Turn)) return false;
            bool early = !string.IsNullOrEmpty(e.EarlyFlag) && HasFlag(e.EarlyFlag);
            return (early || State.Turn >= e.MinTurn)
                && State.Signature >= e.MinNoise
                && State.Trust >= e.MinTrust && State.Trust <= e.MaxTrust;
        }

        void SetSweep(SweepPhase phase)
        {
            State.Sweep = phase;
            SweepChanged?.Invoke(phase);
        }

        void SetFlag(string flag) { if (!HasFlag(flag)) State.Flags.Add(flag); }
        void Say(LineDef line) => Spoke?.Invoke(line);
        void Log(string line) => Logged?.Invoke(line);

        void End(Outcome outcome)
        {
            if (State.Outcome != Outcome.Playing) return;
            State.Outcome = outcome;
            Ended?.Invoke(outcome);
        }
    }
}
