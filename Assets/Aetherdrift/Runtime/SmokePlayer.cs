using System;
using System.Collections.Generic;
using System.Linq;
using Aetherdrift.Core;
using C1 = Aetherdrift.Core.ChapterOneContent;
using C2 = Aetherdrift.Core.ChapterTwoContent;
using C3 = Aetherdrift.Core.ChapterThreeContent;

namespace Aetherdrift
{
/// <summary>
/// For SmokeCapture only. The same player the rules are tuned with (Tests/Core.Tests/Players.cs), except that its decisions can be
/// handed over to be pressed on the real screen.
/// Plays any chapter with the orders the screen offers and the numbers the screen shows, never the hidden ones.
/// There are only two ways to decide: with care, or by taking the most of whatever is in reach.
/// Slip is how often a decision is made the second way: 0 is the careful player, 1 the careless one, Ordinary the one in between.
/// The same Slip is used in every chapter; the chapters are tuned to the players, not the other way round.
/// </summary>
sealed class SmokePlayer
{
    static class Suite { public static void True(bool ok, string why) { if (!ok) throw new InvalidOperationException("Smoke player: " + why); } }
    /// <summary>When set, an order or a choice goes here instead of straight to the game.</summary>
    public Action<string> Hand; public Action<int> HandChoice;
    public bool Careless => slip >= 1f;

    public const float Ordinary = 0.35f;
    uint dice; readonly float slip;
    /// <summary>Card id to choice. Cards not listed are answered at random.</summary>
    public Dictionary<string, int> Plan = new Dictionary<string, int>();
    /// <summary>Order ids this player never gives.</summary>
    public HashSet<string> Never = new HashSet<string>();
    public Action<GameStateManager, string> OnOrder;
    public Action<ChapterEventDef, int> OnChoice;
    /// <summary>For the test that everything can be reached: choices and orders not yet seen are tried first, now and then.</summary>
    public Func<string, bool> Unseen;
    /// <summary>How often any allowed order at all is given, out of curiosity.</summary>
    public float Wander;

    public SmokePlayer(uint seed, float slip) { dice = Dice.Seed(seed, "player", 7); this.slip = slip; }

    int Below(int n) => Dice.Below(ref dice, n);

    /// <summary>Plays to the end of the chapter.</summary>
    public void Play(GameStateManager g)
    {
        g.Begin();
        for (int guard = 0; g.State.Outcome == Outcome.None; guard++)
        {
            Suite.True(guard < 1000, "a chapter that never ends");
            Step(g);
        }
    }

    public void Step(GameStateManager g)
    {
        if (g.PendingEvent != null) { Answer(g); return; }
        bool careless = slip > 0f && Dice.Unit(ref dice) < slip;
        string order = careless ? Eager(g) : Care(g);
        // Anyone but the careless player heeds the screen when it says an order will lose the ship.
        if (careless && slip < 1f && g.AllOffers().Any(o => o.Deadly && o.ToString() == order)) order = Care(g);
        if (Wander > 0f && Dice.Unit(ref dice) < Wander) { var any = g.AllOffers().Where(o => o.Allowed && !o.Deadly).ToList(); var fresh = Unseen == null ? any : any.Where(o => Unseen("order " + o.Id)).ToList(); if (fresh.Count > 0) any = fresh; if (any.Count > 0) order = any[Below(any.Count)].ToString(); }
        Suite.True(order != null, "no decision");
        if (Hand != null) { Hand(order); return; }
        OnOrder?.Invoke(g, order);
        int at = order.IndexOf(' ');
        string id = at < 0 ? order : order.Substring(0, at), target = at < 0 ? "" : order.Substring(at + 1);
        Suite.True(g.Do(id, target), $"{g.Chapter.Id} turn {g.State.Turn}: refused {order}");
    }

    void Answer(GameStateManager g)
    {
        var e = g.PendingEvent; int i = -1;
        if (Plan.TryGetValue(e.Id, out int want) && want < e.Choices.Count && g.WhyNotChoose(want) == null) i = want;
        // Which deck goes dark is a move, not a story: the careful keep the ones that work.
        else if (Unseen == null && e.Id == LastChapter.PressureCard && slip < 1f && Dice.Unit(ref dice) >= slip) i = Math.Max(0, e.Choices.FindIndex(c => c.Signal.EndsWith("ward") || c.Signal.EndsWith("chapel")));
        else if (e.Id == C3.CoreEvent && Plan.ContainsKey(e.Id) && g.TurnsLeft > 0) i = 4;
        else if (e.Choices.Any(c => c.Result == ChoiceResult.Cross)) i = 0;
        else if (e.Id == C3.CoreEvent) { i = Below(4); if (g.WhyNotChoose(i) != null) i = CoreOnTheWay(g) ? 4 : Enumerable.Range(0, 5).First(k => g.WhyNotChoose(k) == null); }
        if (Unseen != null) { int fresh = Enumerable.Range(0, e.Choices.Count).Where(k => g.WhyNotChoose(k) == null && Unseen(e.Choices[k].Signal.StartsWith("dark:") ? e.Choices[k].Signal : $"{e.Id}#{k}")).DefaultIfEmpty(-1).First(); if (fresh >= 0) i = fresh; }
        if (i < 0) do i = Below(e.Choices.Count); while (g.WhyNotChoose(i) != null);
        if (HandChoice != null) { HandChoice(i); return; }
        OnOrder?.Invoke(g, "answer: " + e.Choices[i].Label); OnChoice?.Invoke(e, i);
        Suite.True(g.Choose(i), "choice refused");
    }
    static bool CoreOnTheWay(GameStateManager g) => g.TurnsLeft > 2;

    // ---- What an order is, and whether it can be given -----------------------

    List<Offer> open; GameStateManager openFor;
    bool Can(GameStateManager g, string order)
    {
        int at = order.IndexOf(' '); string id = at < 0 ? order : order.Substring(0, at), target = at < 0 ? "" : order.Substring(at + 1);
        if (Never.Contains(id) || Never.Contains(order)) return false;
        switch (id)
        {
            case "scan": return g.WhyNotScan(target) == null;
            case "quiet": case "hot": return g.WhyNotHarvest(target) == null;
            case "trade": return g.WhyNotTrade(target) == null;
            case "drift": return g.WhyNotDrift(target) == null;
            case "post": return g.WhyNotDeployPost(target) == null;
            case "refit": return g.WhyNotRefit(target) == null;
            case "end": return g.WhyNotEndTurn() == null;
        }
        open = g.SpecialOffers(); openFor = g;
        return open.Any(o => o.Id == id && o.Target == target && o.Blocked == null);
    }
    string First(GameStateManager g, params string[] orders) => orders.FirstOrDefault(o => o != null && Can(g, o)) ?? "end";

    string Care(GameStateManager g) => g.Chapter.Number switch { 1 => Care1(g), 2 => Think(g, Value2), 3 => Think(g, Value3), _ => Care4(g) };
    string Eager(GameStateManager g) => g.Chapter.Number switch { 1 => Eager1(g), 2 => Eager2(g), 3 => Eager3(g), _ => Eager4(g) };

    // ---- Chapter 1 -----------------------------------------------------------

    static float Sig(GameStateManager g) => g.State.Signature;
    static bool At(GameStateManager g, string id) => g.State.LocationId == id;

    string Care1(GameStateManager g)
    {
        var b = g.Balance; var s = g.State;
        if (!g.NodeStateOf(C1.Derelict).Scanned) return First(g, "scan " + C1.Derelict);
        if (s.ActionsLeft <= 0) return "end";
        bool known = g.SweepEta > 0, here = s.Sweep == SweepPhase.Active, hidden = At(g, C1.Pocket);
        float limit = here ? 70 : known ? 84 - g.PingForecast : 72;
        if (known && !hidden && Sig(g) + g.PingForecast > 80 && Can(g, "drift " + C1.Pocket)) return "drift " + C1.Pocket;
        if (Sig(g) + g.Forecast(b.QuietNoise) <= limit)
        {
            int left = g.TurnsLeft, fuel = b.CrossingIsotopes + left * g.Upkeep;
            bool wantFuel = s.Isotopes < 6 || s.Isotopes < fuel && s.Alloy >= b.CrossingAlloy * (s.Isotopes / (float)fuel);
            return wantFuel ? First(g, g.HasFlag(Flags.SharedCoordinates) ? "trade " + C1.Guild : null, "quiet " + C1.Pocket)
                : First(g, "quiet " + C1.Derelict, "quiet " + C1.Pocket);
        }
        return !hidden && s.Isotopes > 6 ? First(g, "drift " + C1.Pocket) : "end";
    }

    string Eager1(GameStateManager g)
    {
        if (g.State.ActionsLeft <= 0) return "end";
        if (!g.NodeStateOf(C1.Derelict).Scanned) return First(g, "scan " + C1.Derelict);
        return g.State.Isotopes < 12 ? First(g, "hot " + C1.Pocket) : First(g, "hot " + C1.Derelict, "hot " + C1.Pocket);
    }

    // ---- Chapter 2 -----------------------------------------------------------

    string Eager2(GameStateManager g)
    {
        if (g.State.ActionsLeft <= 0 || g.HoldsFull) return "end";
        string rich = g.State.Isotopes < 6 || g.State.Alloy >= g.Balance.CrossingAlloy ? C2.Fold : C2.Kiln;
        if (g.Walk.Place == rich) rich = g.State.LocationId;
        if (!g.NodeStateOf(rich).Scanned) return First(g, "scan " + rich);
        if (At(g, C2.Fold)) { string o = First(g, "anchor " + C2.Fold); if (o != "end") return o; }
        return At(g, rich) ? First(g, "hot " + rich) : First(g, "drift " + rich);
    }

    // ---- Chapter 3 -----------------------------------------------------------

    string Eager3(GameStateManager g)
    {
        if (g.State.ActionsLeft <= 0) return "end";
        if (g.State.Isotopes < 6) return !g.NodeStateOf(C3.Gantry).Scanned ? First(g, "scan " + C3.Gantry) : At(g, C3.Gantry) ? First(g, "hot " + C3.Gantry) : First(g, "drift " + C3.Gantry);
        if (!g.NodeStateOf(C3.Slips).Scanned) return First(g, "scan " + C3.Slips);
        string wall = new[] { C3.Near, C3.Middle, C3.Far }.FirstOrDefault(w => At(g, w) && g.Records.ActionsLeft(w) > 0);
        if (wall != null && Below(2) == 0) return g.NodeStateOf(wall).Scanned ? First(g, "read " + wall) : First(g, "scan " + wall);
        string rich = g.NodeStateOf(C3.Slips).Remaining > 0 ? C3.Slips : C3.Middle;
        if (!g.NodeStateOf(rich).Scanned) return First(g, "scan " + rich);
        return At(g, rich) ? First(g, "hot " + rich) : First(g, "drift " + rich);
    }

    // ---- Looking one turn ahead ----------------------------------------------

    /// <summary>
    /// Tries every run of orders this turn could hold, on a copy, and scores where each would leave the ship.
    /// Nothing is rolled inside a turn, so the copy tells the player nothing the screen would not.
    /// </summary>
    string Think(GameStateManager g, Func<GameStateManager, float> value)
    {
        // The rest of a run already chosen still stands, unless a card or a careless order came between.
        string now = Mark(g);
        if (ahead.Count > 0 && ahead.Peek().mark == now) return ahead.Dequeue().order;
        ahead.Clear();
        var best = new List<(string order, string mark)>(); float top = value(g); var seen = new HashSet<string> { now };
        Look(g, new List<(string order, string mark)>());
        foreach (var step in best.Skip(1)) ahead.Enqueue(step);
        ahead.Enqueue(("end", best.Count == 0 ? now : last));
        return best.Count == 0 ? ahead.Dequeue().order : best[0].order;

        void Look(GameStateManager at, List<(string order, string mark)> path)
        {
            string here = Mark(at);
            foreach (var o in at.AllOffers())
            {
                if (o.Blocked != null || o.Id == "end" || o.Id == "post" || Never.Contains(o.Id) || Never.Contains(o.ToString())) continue;
                if (o.Id == "refit" && (at.State.Turn > 6 || g.Chapter.Number == 3 && o.Target != "layered_baffles" || o.Target == "decoy_rack")) continue;
                if (o.Id == "scan" && !Useful.Contains(o.Target)) continue;
                var copy = Copy(at.State); Blind(copy);
                var next = new GameStateManager(g.Chapter, copy);
                Suite.True(next.Do(o.Id, o.Target), "offered and refused: " + o);
                string mark = Mark(next);
                if (!seen.Add(mark)) continue;
                var run = new List<(string order, string mark)>(path) { (o.ToString(), here) };
                float v = next.State.Outcome == Outcome.Lost ? -99f : value(next) - 0.0004f * run.Count;
                if (v > top + 0.0001f) { top = v; best = run; last = mark; }
                if (run.Count < 3 && next.State.Outcome == Outcome.None && next.PendingEvent == null) Look(next, run);
            }
        }
    }
    readonly Queue<(string order, string mark)> ahead = new Queue<(string order, string mark)>(); string last = "";
    static readonly HashSet<string> Useful = new HashSet<string> { C2.Kiln, C2.Fold, C2.Wrecks, C3.Near, C3.Middle, C3.Far, C3.Gantry, C3.Slips };

    /// <summary>Everything about a state that an order within the turn can change.</summary>
    static string Mark(GameStateManager g)
    {
        var s = g.State;
        return $"{s.Turn}|{s.ActionsLeft}|{s.LocationId}|{s.Isotopes}|{s.Alloy}|{(int)(s.Signature * 4f)}|{s.Flags.Count}|{s.Modules.Count}|{s.Refinery.Running}{s.Refinery.Anchored}|{s.Walk.LuredTo}|{string.Join(",", s.Records.Work)}|{string.Join(",", s.Nodes.Select(n => n.Scanned ? n.Remaining + 1000 : n.Remaining))}|{s.PendingEventId}|{s.Finale.Suspicion}";
    }

    /// <summary>A player thinks ahead without the dice: what the game has rolled in secret is put out of sight. With Relays the screen tells it, so it stays.</summary>
    static void Blind(GameState s)
    {
        if (s.Modules.Contains(Shipyard.BenchRelays)) return;
        s.Dice = s.Dice * 2654435761u + 12345u | 1u;
        for (int i = 0; i < s.Walk.Hidden.Count; i++) s.Walk.Hidden[i] = 0f;
    }

    public static GameState Copy(GameState s)
    {
        var c = (GameState)Clone.Invoke(s, null);
        c.Trust = s.Trust.Select(t => new FactionTrust { Faction = t.Faction, Trust = t.Trust }).ToList();
        c.Flags = new List<string>(s.Flags); c.SeenEvents = new List<string>(s.SeenEvents); c.SeenTurns = new List<int>(s.SeenTurns); c.Modules = new List<string>(s.Modules);
        c.Posts = new List<string>(s.Posts); c.Choices = new List<string>(s.Choices);
        c.Nodes = s.Nodes.Select(n => new NodeState { Id = n.Id, Scanned = n.Scanned, Remaining = n.Remaining }).ToList();
        c.Walk = (WalkState)Clone.Invoke(s.Walk, null); c.Walk.Hidden = new List<float>(s.Walk.Hidden);
        c.Refinery = (RefineryState)Clone.Invoke(s.Refinery, null);
        c.Records = new RecordsState { Read = s.Records.Read, Work = new List<int>(s.Records.Work) };
        c.Finale = (FinaleState)Clone.Invoke(s.Finale, null); var f = s.Finale;
        c.Finale.DarkDecks = new List<string>(f.DarkDecks); c.Finale.Joined = new List<string>(f.Joined); c.Finale.Route = new List<int>(f.Route);
        c.Finale.Ships = f.Ships.Select(x => (MeshShip)Clone.Invoke(x, null)).ToList();
        return c;
    }
    static readonly System.Reflection.MethodInfo Clone = typeof(object).GetMethod("MemberwiseClone", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

    static float Weight(Chance c) => c switch { Chance.Certain => 1f, Chance.Likely => 0.75f, Chance.Even => 0.5f, Chance.Unlikely => 0.2f, _ => 0f };
    /// <summary>What it is worth not to be this loud under a probe.</summary>
    static float Fear(float signature) => signature >= 98f ? 6f : signature >= 88f ? 1.2f : signature >= 78f ? 0.3f : 0f;

    static float Value2(GameStateManager g)
    {
        var s = g.State; var b = g.Balance; var w = g.Walk; var r = g.Refinery; int left = g.TurnsLeft;
        float end = s.Signature + g.EndTurnForecast;
        float fuel = b.CrossingIsotopes + Math.Min(left, 5) * g.Upkeep, iso = s.Isotopes, alloy = s.Alloy;
        float v = 1.6f * Math.Min(1f, iso / fuel) + 2.2f * Math.Min(1f, alloy / b.CrossingAlloy) + 0.002f * (iso + alloy);
        if (iso < g.Upkeep) v -= 0.6f;
        // Under a probe now, and where it may be next turn.
        if (g.SweepEta == 0 && end >= 100f) return -50f;
        v -= Weight(w.ChanceOf(s.LocationId)) * Fear(end + g.PingForecast);
        bool near = w.Place != "" || w.Arriving != "" || w.FirstTurn > 0 && w.FirstTurn - s.Turn <= 2;
        v -= (near ? 0.012f : 0.0035f) * Math.Max(0f, end - (near ? 35f : 45f));
        if (s.NextTurnActionDelta <= -2 && w.FirstTurn > 0 && w.FirstTurn - s.Turn <= 2 && s.LocationId == ChapterTwoContent.Kiln) v -= Fear(end - 8f + g.PingForecast);
        // The refinery is worth what it holds and what it will make, less the chance of losing it.
        if (r.Anchored && !r.Lost)
        {
            float held = (r.Isotopes + r.NextIsotopes) / fuel * 1.6f + (r.Alloy + r.NextAlloy) / (float)b.CrossingAlloy * 2.2f;
            bool there = s.LocationId == ChapterTwoContent.Fold;
            if (r.Running) v += held * (1f - Weight(r.Risk)) * (left >= (there ? 1 : 2) ? 0.85f : 0f) + (left >= 3 && !(w.Place != "" && w.StepsLeft > 0) ? 0.45f : 0f) - (w.Arriving != "" && !there ? 0.1f : 0f);
            else if (there && left >= 3) v += 0.05f;
        }
        else if (!r.Lost && left >= 5) v += s.LocationId == ChapterTwoContent.Fold && g.NodeStateOf(ChapterTwoContent.Fold).Scanned && alloy >= 8 ? 0.2f : 0f;
        foreach (var id in new[] { ChapterTwoContent.Kiln, ChapterTwoContent.Fold, ChapterTwoContent.Wrecks }) if (g.NodeStateOf(id).Scanned) v += left >= 3 ? id == ChapterTwoContent.Wrecks ? 0.08f : 0.24f : 0f;
        // Being somewhere useful next turn.
        var here = g.Node(s.LocationId);
        if (g.NodeStateOf(here.Id).Scanned)
        {
            float gain = here.IsotopeYield > 0 ? (iso < fuel ? g.HarvestAmount(here.Id, HarvestMode.Quiet) / fuel * 1.6f : 0f) : (alloy < b.CrossingAlloy ? g.HarvestAmount(here.Id, HarvestMode.Quiet) / (float)b.CrossingAlloy * 2.2f : 0f);
            v += gain * 0.8f * (1f - Weight(w.ChanceOf(here.Id)));
        }
        foreach (var m in g.Installed) v += (m.Slot == ModuleSlot.HullStealth && m.NoiseDelta < -4f ? 0.33f : m.Id == "banked_reactor" ? 0.05f : m.Id == "slow_crucible" ? 0.1f : 0f) * left / 12f;
        return v;
    }

    static float Value3(GameStateManager g)
    {
        var s = g.State; var b = g.Balance; var sh = g.Shadow; var rec = g.Records; int left = g.TurnsLeft, eta = g.SweepEta;
        float end = s.Signature + g.EndTurnForecast;
        bool core = s.Flags.Any(f => f.StartsWith("core_"));
        var cores = g.Chapter.Events.First(e => e.Id == ChapterThreeContent.CoreEvent).Choices.Take(4);
        float price = core ? 0f : 3f + cores.Min(c => -(c.AlloyDelta + c.Extras.Where(x => g.Holds(x.When)).Sum(x => x.AlloyDelta)));
        float fuel = b.CrossingIsotopes + Math.Min(left, 4) * g.Upkeep;
        float v = 1.6f * Math.Min(1f, s.Isotopes / fuel) + (core ? 2f : 2f * Math.Min(1f, s.Alloy / price)) + 0.002f * (s.Isotopes + s.Alloy);
        if (s.Isotopes < g.Upkeep) v -= 0.6f;
        foreach (var p in g.Chapter.Records.Places)
        {
            if (g.NodeStateOf(p).Scanned) v += 0.35f;
            v += 1.4f * (1f - rec.ActionsLeft(p) / (float)rec.ActionsNeeded);
        }
        if (g.NodeStateOf(ChapterThreeContent.Gantry).Scanned) v += s.Isotopes < fuel || s.Turn < 4 ? 0.35f : 0f;
        if (g.NodeStateOf(ChapterThreeContent.Slips).Scanned) v += core ? 0f : 0.15f;
        if (eta == 0 && !g.Hidden && end >= 100f) return -50f;
        string dark = eta > 0 ? sh.PlaceOn(s.Turn + eta) : null; bool ready = dark == s.LocationId; bool decoy = g.HasFlag(Flags.DecoyDeployed);
        if (eta == 1 && !ready) v -= Fear(end + (decoy ? 0f : 1f) * NoiseSystem.Dampen(b.SweepPing + (s.SweepsPassed > 0 ? b.LaterSweepPing : 0f), 0.05f));
        if (eta == 2 && ready) v += 0.12f;
        v -= 0.006f * Math.Max(0f, end - 45f) + (s.Signature >= 100f && (eta < 0 || eta > 2) ? 0.5f : 0f);
        var here = g.Node(s.LocationId); float gain = 0f;
        if (g.NodeStateOf(here.Id).Scanned)
        {
            bool lit = sh.NextPlace != here.Id; float amount = g.HarvestAmount(here.Id, HarvestMode.Quiet) * (lit == (sh.Place != here.Id) ? 1f : lit ? 1.6f : 0.625f);
            gain = here.IsotopeYield > 0 ? (s.Isotopes < fuel ? amount / fuel * 1.6f : 0f) : (s.Alloy < price ? amount / price * 2f : 0f);
        }
        if (rec.ActionsLeft(here.Id) > 0) gain = Math.Max(gain, 1f / rec.ActionsNeeded + 0.1f);
        return v + 0.7f * gain;
    }

    // ---- Chapter 4 -----------------------------------------------------------

    string Care4(GameStateManager g)
    {
        if (g.State.ActionsLeft <= 0 && !(g.Finale is BrokerChapter)) return "end";
        switch (g.Finale)
        {
            case GhostChapter f: return CareGhost(g, f);
            case ApexChapter f: return CareApex(g, f);
            case BrokerChapter f: return CareBroker(g, f);
            case JudasChapter f: return CareJudas(g, f);
        }
        return "end";
    }

    string CareGhost(GameStateManager g, GhostChapter f)
    {
        var n = g.Chapter.Finale.Ghost; bool here = g.SweepEta == 0, warned = g.SweepEta == 1;
        if (Can(g, "stop")) return "stop";
        float wake = g.Forecast(n.WakeNoise), muffle = g.Forecast(n.MuffleNoise), hush = n.Hush + n.HushPerDeck * f.DecksAwake; int left = g.State.ActionsLeft;
        if (warned && f.Hum > 0) return First(g, "muffle", "hush");
        if (f.DecksAwake < f.Decks) return Sig(g) + wake < (here ? 92f : 100f) ? First(g, "wake") : First(g, "hush");
        if (f.Hum >= 1 && left > 1 && Sig(g) + muffle <= hush * (left - 1)) return First(g, "muffle", "hush");
        return Sig(g) > 0f ? First(g, "hush") : "end";
    }

    string CareApex(GameStateManager g, ApexChapter f)
    {
        var s = g.State; var n = g.Chapter.Finale.Apex;
        if (Can(g, "fire")) return "fire";
        if (!f.LanternLit)
        {
            // Mend first: the dark costs nothing but fuel, and there are turns to spare.
            if (f.LanternLight < n.LightMax - 8 && s.Alloy >= n.MendAlloy * 3) return First(g, "mend", "light");
            return First(g, "light");
        }
        if (Sig(g) >= 100f) return First(g, "mend");
        float need = 100f - Sig(g); bool wide = f.LanternLight - n.CallLight > f.NextPressure;
        return First(g, wide && need <= CallOf(g, f) ? "call" : null, "stoke", "call", "mend");
    }
    static float CallOf(GameStateManager g, ApexChapter f) => g.Chapter.Finale.Apex.Call - (f.IsDark("deck_signals") ? 10f : 0f);

    string CareBroker(GameStateManager g, BrokerChapter f)
    {
        var s = g.State;
        if (s.Turn < f.SweepTurn && f.PeoplesJoined < 4 && s.ActionsLeft > 0)
        {
            var ask = g.Finale.PeoplesHere.Where(p => !f.HasJoined(p.Faction) && Can(g, "ask " + p.Faction)).OrderBy(p => f.PriceOf(p.Faction).Alloy + f.PriceOf(p.Faction).Isotopes).FirstOrDefault();
            // Whoever costs least first. A fourth people is worth having while there is time.
            if (ask != null && (f.PeoplesJoined < f.PeoplesNeeded || s.Turn < f.SweepTurn - 1)) return "ask " + ask.Faction;
            // Three can only just hold it. While there is time, cut scrap for a fourth.
            if (f.PeoplesJoined < f.PeoplesNeeded || s.Turn <= 2 && g.Finale.PeoplesHere.Count() > f.PeoplesJoined) return First(g, "scrap");
        }
        // The next points first, then the ones after, never sending away a ship that is needed where it is.
        var used = new HashSet<string>(); int soon = Math.Max(1, f.SweepTurn - s.Turn);
        foreach (var (point, away) in f.NextPoints.Select(p => (p, soon)).Concat(f.PointsAfter.Select(p => (p, soon + 1))).ToList())
        {
            // A ship that holds next turn will be tired the turn after.
            bool Fit(MeshShip x) => !used.Contains(x.Id) && x.Rest <= away && (x.Id != BrokerChapter.Vesper || Sig(g) + 4f < f.VesperLimit);
            var there = f.Ships.Where(x => (x.Travel > 0 ? x.Going : x.Point) == point && Fit(x)).OrderBy(x => x.Rest).FirstOrDefault();
            if (there != null) { used.Add(there.Id); continue; }
            foreach (var x in f.Ships.Where(Fit).OrderBy(x => x.Id == Factions.Choir ? 0 : x.Id == Factions.Marguerite ? 1 : x.Id == BrokerChapter.Vesper ? 9 : 2))
                if (!(x.Id == Factions.Choir && away < 2) && Can(g, $"send {x.Id}>{point}")) return $"send {x.Id}>{point}";
        }
        return "end";
    }

    string CareJudas(GameStateManager g, JudasChapter f)
    {
        var n = g.Chapter.Finale.Judas;
        if (!f.HeartTaken) return First(g, "open");
        if (f.Victim == "") return g.SpecialOffers().Where(o => o.Id == "visit" && o.Blocked == null).OrderByDescending(o => g.Trust(o.Target)).Select(o => "visit " + o.Target).FirstOrDefault() ?? "end";
        int steps = f.HeartSetDown ? f.SafeDistance - f.Distance : f.Distance + 1 + f.SafeDistance;
        int spare = (f.WakesIn - 1) * 2 + g.State.ActionsLeft - steps;
        if (steps <= 0) return f.Suspicion > 70f ? First(g, "answer") : "end";
        if (f.Suspicion > 58f && spare > 0 || f.Suspicion > 80f) return First(g, "answer");
        bool rush = spare < 1 || spare < 2 && f.Suspicion < 40f;
        if (!rush && spare > 1 && f.Suspicion > n.Answer) return First(g, "answer");
        return f.HeartSetDown ? First(g, rush && steps > 1 ? "run" : null, "slip") : First(g, "set", rush ? "hurry" : null, "creep");
    }

    string Eager4(GameStateManager g)
    {
        if (g.State.ActionsLeft <= 0) return "end";
        switch (g.Finale)
        {
            case GhostChapter _: return First(g, "stop", "wake", "hush");
            case ApexChapter _: return First(g, "fire", "light", "stoke", "call");
            case BrokerChapter f:
                if (f.PeoplesJoined >= f.PeoplesNeeded) 
                {
                    // Sends whoever comes to hand to the next point, and never asks if they are rested.
                    var sends = g.SpecialOffers().Where(o => o.Id == "send" && o.Blocked == null && f.NextPoints.Count > 0 && f.NextPoints.Any(p => o.Target.EndsWith(">" + p))).ToList();
                    return sends.Count == 0 ? "end" : sends[Below(sends.Count)].ToString();
                }
                var ask = g.SpecialOffers().FirstOrDefault(o => o.Id == "ask" && o.Blocked == null);
                if (ask != null && f.PeoplesJoined < f.PeoplesNeeded) return "ask " + ask.Target;
                return f.PeoplesJoined < f.PeoplesNeeded ? First(g, "scrap") : "end";
            case JudasChapter f:
                if (f.HeartTaken && f.Victim == "") return "visit " + g.SpecialOffers().First(o => o.Id == "visit" && o.Blocked == null).Target;
                return First(g, "open", "set", "hurry", "creep", "run", "slip");
        }
        return "end";
    }
}
}
