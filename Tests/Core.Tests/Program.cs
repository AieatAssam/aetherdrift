using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Aetherdrift.Core;
using C = Aetherdrift.Core.ChapterOneContent;

static class Program
{
    static int failed;

    static void Test(string name, Action body)
    {
        try { body(); Console.WriteLine("ok    " + name); }
        catch (Exception e) { failed++; Console.WriteLine("FAIL  " + name + ": " + e.Message); }
    }

    static void True(bool ok, string why) { if (!ok) throw new Exception(why); }
    static void Eq<T>(T want, T got, string what) => True(Equals(want, got), $"{what}: want {want}, got {got}");
    static GameStateManager New(Action<ChapterDefinition> tweak = null)
    {
        var d = C.Create(); tweak?.Invoke(d); var g = new GameStateManager(d); onNew?.Invoke(g); return g;
    }
    static Action<GameStateManager> onNew;

    static List<string> Listen(GameStateManager g) { var heard = new List<string>(); g.Spoke += l => heard.Add(l.VoiceId); return heard; }

    /// <summary>voice-lines.csv with its [delivery tags] removed.</summary>
    static Dictionary<string, (string speaker, string text)> LoadScript()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(System.IO.Path.Combine(dir.FullName, "Story/voice-lines.csv"))) dir = dir.Parent;
        True(dir != null, "Story/voice-lines.csv not found");
        var lines = new Dictionary<string, (string, string)>();
        foreach (var row in File.ReadLines(System.IO.Path.Combine(dir.FullName, "Story/voice-lines.csv")).Skip(1))
        {
            var f = row.Split(',', 4); string t = f[3];
            if (t.StartsWith("\"")) t = t.Substring(1, t.Length - 2).Replace("\"\"", "\"");
            lines[f[0]] = (f[1], Regex.Replace(Regex.Replace(t, @"\[[^\]]*\]", ""), @"\s+", " ").Trim());
        }
        return lines;
    }

    // ---- Story choices and policies -------------------------------------

    /// <summary>One path through the chapter. Every field is the index of a choice on a card.</summary>
    struct Path
    {
        public int Hum, Guild, Sweep, Wall, Marguerite, Cross;
        public override string ToString() => $"hum {Hum}, guild {Guild}, sweep {Sweep}, wall {Wall}, marguerite {Marguerite}, cross {Cross}";
        public int For(string id) => id switch
        {
            C.HumEvent => Hum, C.GuildEvent => Guild, C.SweepEvent => Sweep, C.WallEvent => Wall,
            C.MargueriteEvent => Marguerite, C.CrossingEvent => Cross, _ => 0
        };
    }

    static IEnumerable<Path> AllPaths(params int[] cross) =>
        from h in new[] { 0, 1 } from g in new[] { 0, 1 } from s in new[] { 0, 1, 2 } from w in new[] { 0, 1 } from m in new[] { 0, 1, 2 } from c in cross
        select new Path { Hum = h, Guild = g, Sweep = s, Wall = w, Marguerite = m, Cross = c };

    static readonly Path Default = new Path { Guild = 1, Cross = 1 };
    static int substituted;

    static void Resolve(GameStateManager g, Path p)
    {
        while (g.PendingEvent != null)
        {
            int i = p.For(g.PendingEvent.Id);
            if (g.WhyNotChoose(i) != null) { substituted++; i = 0; }
            True(g.Choose(i), "choice refused");
        }
    }

    /// <summary>Checks that hold in every state the player can reach.</summary>
    static void Watch(GameStateManager g)
    {
        bool playing = g.State.Outcome == Outcome.Playing;
        True(playing == (g.Orders.Length > 0), "orders missing or left over");
        True(g.Orders.Length <= 80, "orders too long: " + g.Orders);
        True(g.State.Isotopes >= 0 && g.State.Alloy >= 0, "negative holds");
        if (g.PendingEvent != null) True(g.PendingEvent.Choices.Select((_, i) => g.WhyNotChoose(i)).Any(w => w == null), "no way out of " + g.PendingEvent.Id);
    }

    /// <summary>A patient player: hides, works quietly, watches the forecast. Extra is a post or refit bought on the way.</summary>
    static GameStateManager Careful(Path p, string extra = null)
    {
        var g = New(); var b = g.Balance; g.Begin();
        g.Changed += () => Watch(g);
        g.Scan(C.Derelict); Resolve(g, p);
        while (g.State.Outcome == Outcome.Playing)
        {
            Resolve(g, p);
            while (g.State.ActionsLeft > 0 && g.State.Outcome == Outcome.Playing)
            {
                bool known = g.SweepEta > 0, here = g.State.Sweep == SweepPhase.Active;
                float limit = here ? 70 : known ? 84 - g.PingForecast : 72;
                bool hidden = g.State.LocationId == C.Pocket;
                if (known && !hidden && g.State.Signature + g.PingForecast > 80 && g.Drift(C.Pocket)) { }
                else if (extra == "post" && !g.HasPost(C.Pocket) && g.DeployPost(C.Pocket)) { }
                else if (extra != null && extra != "post" && !bought.Contains(g) && g.Refit(extra)) bought.Add(g);
                else if (g.State.Signature + g.Forecast(b.QuietNoise) <= limit)
                {
                    int left = b.TurnsToSurvive - g.State.Turn, fuel = b.CrossingIsotopes + left * g.Upkeep;
                    bool wantFuel = g.State.Isotopes < 6 || (g.State.Isotopes < fuel && g.State.Alloy >= b.CrossingAlloy * (g.State.Isotopes / (float)fuel));
                    if (wantFuel && g.HasFlag(Flags.SharedCoordinates) && g.Trade(C.Guild)) { }
                    else if (!g.Harvest(wantFuel ? C.Pocket : C.Derelict, HarvestMode.Quiet) && !g.Harvest(C.Pocket, HarvestMode.Quiet)) break;
                }
                else if (!hidden && g.State.Isotopes > 6 && g.Drift(C.Pocket)) { }
                else break;
                Resolve(g, p);
            }
            Resolve(g, p);
            g.EndTurn();
        }
        return g;
    }
    static readonly HashSet<GameStateManager> bought = new HashSet<GameStateManager>();

    /// <summary>A player who only wants the holds full: hot harvests every action, wherever the ship is parked.</summary>
    static GameStateManager Reckless(Path p, bool hide)
    {
        var g = New(); g.Begin(); g.Changed += () => Watch(g);
        if (hide) g.Drift(C.Pocket);
        g.Scan(C.Derelict);
        while (g.State.Outcome == Outcome.Playing)
        {
            Resolve(g, p);
            while (g.State.ActionsLeft > 0 && g.State.Outcome == Outcome.Playing)
            {
                bool fuel = g.State.Isotopes < 12;
                if (!g.Harvest(fuel ? C.Pocket : C.Derelict, HarvestMode.Hot) && !g.Harvest(C.Pocket, HarvestMode.Hot)) break;
                Resolve(g, p);
            }
            Resolve(g, p);
            g.EndTurn();
        }
        return g;
    }

    static void Survey()
    {
        foreach (var extra in new[] { null, "post", C.BankedReactor, C.SlowCrucible, C.LayeredBaffles, C.DecoyRack })
            foreach (int cross in new[] { 0, 1 })
            {
                var runs = AllPaths(cross).Select(p => Careful(p, extra)).ToList();
                Console.WriteLine($"careful extra={extra ?? "none",-16} cross={cross} " + string.Join(", ", runs.GroupBy(r => r.State.Outcome + (cross == 0 ? "@" + r.State.Turn : "")).OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Count()}")));
            }
        foreach (bool hide in new[] { false, true })
        {
            var runs = AllPaths(0, 1).Select(p => Reckless(p, hide)).ToList();
            Console.WriteLine($"reckless hide={hide} " + string.Join(", ", runs.GroupBy(r => r.State.Outcome + "@" + r.State.Turn).OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Count()}")));
        }
    }

    static int Main(string[] args)
    {
        if (args.Contains("survey")) { Survey(); return 0; }
        Test("camouflage dampens noise", () =>
        {
            var s = new GameState(); var n = new NoiseSystem(s); float seen = 0; n.OnNoisePulse += (_, i) => seen = i;
            n.Emit(default, 30, 0.6f);
            True(Math.Abs(s.Signature - 12) < 0.001, "signature " + s.Signature); True(seen > 0, "no pulse");
        });
        Test("signature clamps to 0-100", () =>
        {
            var s = new GameState(); var n = new NoiseSystem(s);
            n.Emit(default, 500, 0); Eq(100f, s.Signature, "max"); n.Reduce(500); Eq(0f, s.Signature, "min");
        });
        Test("derelict needs a scan before harvest", () =>
        {
            var g = New(); True(!g.Harvest(C.Derelict, HarvestMode.Quiet), "unscanned harvest allowed");
            True(g.Scan(C.Derelict), "scan"); g.Choose(0); True(g.Harvest(C.Derelict, HarvestMode.Quiet), "harvest");
        });
        Test("hot yields more and is louder than quiet", () =>
        {
            var q = New(); var h = New();
            q.Harvest(C.Pocket, HarvestMode.Quiet); h.Harvest(C.Pocket, HarvestMode.Hot);
            True(h.State.Isotopes > q.State.Isotopes, "yield"); True(h.State.Signature > q.State.Signature + 15, "noise");
        });
        Test("actions are limited per turn", () =>
        {
            var g = New(); True(g.Harvest(C.Pocket, HarvestMode.Quiet) && g.Harvest(C.Pocket, HarvestMode.Quiet), "two");
            True(!g.Harvest(C.Pocket, HarvestMode.Quiet), "third allowed"); g.EndTurn(); Eq(2, g.State.ActionsLeft, "refill");
        });
        Test("reserves never go negative", () =>
        {
            var g = New(d => { d.Nodes[1].Reserves = 14; d.Balance.ActionsPerTurn = 5; }); g.Scan(C.Derelict);
            g.Choose(0); g.Harvest(C.Derelict, HarvestMode.Hot); g.Harvest(C.Derelict, HarvestMode.Hot);
            Eq(0, g.NodeStateOf(C.Derelict).Remaining, "remaining"); Eq(18, g.State.Alloy, "alloy");
            True(g.WhyNotHarvest(C.Derelict) != null, "still harvestable");
        });
        Test("pending event blocks actions and end turn", () =>
        {
            var g = New(); g.Scan(C.Guild); Eq(C.GuildEvent, g.State.PendingEventId, "event");
            True(!g.EndTurn() && !g.Harvest(C.Pocket, HarvestMode.Quiet), "not blocked");
        });
        Test("guild event arrives by turn 3 unprompted", () =>
        {
            var g = New(); g.EndTurn(); g.EndTurn(); Eq(C.GuildEvent, g.State.PendingEventId, "event");
        });
        Test("sharing discounts trade and worsens the sweep", () =>
        {
            GameStateManager Run(string flag)
            {
                var g = New(); if (flag != null) g.State.Flags.Add(flag);
                while (g.State.Turn < 5) { Resolve(g, Default); g.EndTurn(); }
                return g;
            }
            var g1 = New(); g1.Scan(C.Guild); g1.Choose(0); Eq(6, g1.TradeCost, "cost");
            True(Run(Flags.SharedCoordinates).State.Signature > Run(null).State.Signature + 5, "ping not worse");
        });
        Test("spoofing boosts salvage and closes trade", () =>
        {
            var g = New(); int before = g.HarvestAmount(C.Derelict, HarvestMode.Hot); g.Scan(C.Guild); g.Choose(1);
            True(g.HarvestAmount(C.Derelict, HarvestMode.Hot) > before, "yield"); g.State.Alloy = 50;
            True(g.WhyNotTrade(C.Guild) != null, "trade open");
        });
        Test("trade swaps alloy for isotopes", () =>
        {
            var g = New(); g.Scan(C.Guild); g.Choose(0); g.State.Alloy = 10; int iso = g.State.Isotopes;
            True(g.Trade(C.Guild), "trade"); Eq(4, g.State.Alloy, "alloy"); Eq(iso + 12, g.State.Isotopes, "iso");
        });
        Test("unaffordable choice is refused", () =>
        {
            var g = New(); g.State.Alloy = 0;
            while (g.State.Sweep != SweepPhase.Warned) { Resolve(g, Default); g.EndTurn(); }
            while (g.PendingEvent.Id != C.SweepEvent) g.Choose(1);
            True(!g.Choose(2), "decoy without alloy");
        });
        Test("100 noise outside a sweep does not lose", () =>
        {
            var g = New(); g.State.Signature = 99; g.Harvest(C.Pocket, HarvestMode.Hot);
            Eq(100f, g.State.Signature, "sig"); Eq(Outcome.Playing, g.State.Outcome, "outcome");
        });
        Test("100 noise during a sweep loses", () =>
        {
            var g = New(); g.State.Sweep = SweepPhase.Active; g.State.Signature = 99;
            g.Harvest(C.Pocket, HarvestMode.Hot); Eq(Outcome.Extinguished, g.State.Outcome, "outcome");
            True(!g.EndTurn(), "run continues after loss");
        });
        Test("saturated signature brings a warned sweep early", () =>
        {
            var g = New(); g.State.Signature = 100; g.EndTurn();
            Eq(SweepPhase.Warned, g.State.Sweep, "phase"); Eq(C.SweepEvent, g.State.PendingEventId, "event");
            g.Choose(0); g.EndTurn(); Eq(SweepPhase.Active, g.State.Sweep, "phase"); Eq(3, g.State.Turn, "turn");
            Eq(Outcome.Playing, g.State.Outcome, "killing the power should save you");
            Resolve(g, Default); True(g.EndTurn(), "end turn"); Eq(5, g.State.NextSweepTurn, "schedule resumes");
        });
        // ---- Script ----
        Test("every spoken line matches voice-lines.csv", () =>
        {
            var script = LoadScript();
            var d = C.Create();
            var used = Script.Ambient.Concat(d.Events.SelectMany(e => e.Lines.Concat(e.Choices.SelectMany(c => c.Lines)))).ToList();
            foreach (var l in used)
            {
                True(script.TryGetValue(l.VoiceId, out var want), "no such line " + l.VoiceId);
                Eq(want.speaker, l.Speaker, l.VoiceId + " speaker"); Eq(want.text, l.Text, l.VoiceId + " text");
            }
            foreach (var id in script.Keys.Where(k => k.StartsWith("ch1_"))) True(used.Any(l => l.VoiceId == id), id + " is never used");
        });
        Test("text keeps the story bible's rules", () =>
        {
            var d = C.Create(); var text = new List<string>();
            foreach (var n in d.Nodes) { text.Add(n.DisplayName); text.Add(n.Description); }
            foreach (var m in d.Modules) { text.Add(m.Benefit); text.Add(m.Drawback); }
            foreach (var e in d.Events) { text.Add(e.Title); text.Add(e.Note); foreach (var c in e.Choices) { text.Add(c.Label); text.Add(c.Detail); text.Add(c.ResultText); } }
            foreach (var t in text) foreach (var bad in new[] { "aliens", "enemy", "fleet", " eye", "ized", "izing", " he ", " his ", "right choice", "wrong", "guilt", "abandon" })
                True(!t.ToLowerInvariant().Contains(bad), $"\"{bad}\" in: {t}");
        });
        // ---- Beats ----
        Test("arrival is said once, on a new run only", () =>
        {
            var g = New(); var heard = Listen(g); g.Begin(); g.Begin();
            Eq("ch1_open", string.Join(",", heard), "lines"); True(g.PendingEvent == null, "arrival must not block play");
        });
        Test("beats arrive on the turns the bible gives", () =>
        {
            var g = New(); g.Begin(); var on = new Dictionary<string, int>(); g.EventRaised += e => { if (!on.ContainsKey(e.Id)) on[e.Id] = g.State.Turn; };
            g.Scan(C.Derelict);
            while (g.State.Outcome == Outcome.Playing) { Resolve(g, new Path { Marguerite = 1, Cross = 1 }); g.EndTurn(); g.State.Isotopes = 30; g.State.Alloy = 60; }
            Eq(1, on[C.HumEvent], "hum"); Eq(3, on[C.GuildEvent], "guild"); Eq(4, on[C.SweepEvent], "sweep"); Eq(6, on[C.WallEvent], "wall");
            Eq(7, on[C.MargueriteEvent], "marguerite"); Eq(8, on[C.SilentEvent], "outcome"); Eq(10, on[C.CrossingEvent], "crossing, once the second probe has passed");
        });
        Test("the wall needs the derelict scanned, and waits a turn after the hum", () =>
        {
            var g = New(); g.Begin();
            while (g.State.Turn < 7) { Resolve(g, Default); g.EndTurn(); }
            Resolve(g, Default); True(!g.State.SeenEvents.Contains(C.WallEvent), "wall without a scan");
            g.State.Isotopes = 10; g.Scan(C.Derelict); Eq(C.HumEvent, g.State.PendingEventId, "hum"); g.Choose(1); True(g.PendingEvent == null, "wall came straight after the hum");
            g.EndTurn(); Resolve(g, Default); True(g.State.SeenEvents.Contains(C.WallEvent), "wall never came");
        });
        foreach (int m in new[] { 0, 1, 2 }) Test("the Marguerite is on the map from her call until turn 8, choice " + m, () =>
        {
            var g = New(); g.Begin(); True(!g.IsPresent(C.Marguerite), "too early");
            var p = new Path { Guild = 1, Marguerite = m, Cross = 1 };
            while (g.State.Turn < 7) { Resolve(g, p); g.State.Alloy = 20; g.State.Isotopes = 20; g.EndTurn(); }
            while (g.State.PendingEventId != C.MargueriteEvent) g.Choose(p.For(g.State.PendingEventId));
            True(g.IsPresent(C.Marguerite), "not on the map"); Eq(2, g.PendingEvent.Lines.Count, "Ines, then Roe");
            var heard = Listen(g); Resolve(g, p);
            True(g.IsPresent(C.Marguerite), "gone too soon"); True(!g.HasFlag(Flags.MargueriteResolved), "resolved early");
            True(!g.Drift(C.Marguerite) && !g.DeployPost(C.Marguerite) && !g.Harvest(C.Marguerite, HarvestMode.Quiet) && !g.Scan(C.Marguerite), "acted on her");
            g.State.Alloy = 60; g.State.Isotopes = 30; g.Refit(C.DecoyRack); True(g.State.PendingEventId != C.CrossingEvent, "crossing before she is resolved");
            g.EndTurn(); True(!g.IsPresent(C.Marguerite), "still there"); True(g.HasFlag(Flags.MargueriteResolved), "flag");
            Eq(new[] { C.DockedEvent, C.SilentEvent, C.WarnedEvent }[m], g.State.PendingEventId, "outcome");
            if (m == 1) Eq("ch1_marg_silent,ch1_marg_list", string.Join(",", g.PendingEvent.Lines.Select(l => l.VoiceId)), "lines");
            else True(g.PendingEvent.Lines.Count == 0, "unscripted voice");
        });
        Test("the Marguerite docked makes the ship louder every turn", () =>
        {
            float Quiet(bool answered) { var g = New(); g.State.Signature = 50; if (answered) { g.State.Flags.Add(Flags.Answered); g.State.Flags.Add(Flags.MargueriteResolved); } g.EndTurn(); return g.State.Signature; }
            True(Quiet(true) > Quiet(false) + 3, "no louder");
        });
        Test("the Guild charges more once it has been robbed", () =>
        {
            int Price(int guild)
            {
                var g = New(); g.Begin(); var p = new Path { Guild = guild, Marguerite = 2 };
                while (g.State.PendingEventId != C.MargueriteEvent) { if (g.PendingEvent != null) g.Choose(p.For(g.State.PendingEventId)); else { g.State.Alloy = 30; g.State.Isotopes = 20; g.EndTurn(); } }
                g.State.Alloy = 30; True(!g.Describe(g.PendingEvent.Choices[2]).Contains("{"), "unfilled token"); g.Choose(2); return 30 - g.State.Alloy;
            }
            Eq(6, Price(0), "friendly"); Eq(12, Price(1), "robbed");
        });
        Test("the crossing waits until no probe is near", () =>
        {
            var g = New(); g.Begin(); var turns = new List<int>(); g.EventRaised += e => { if (e.Id == C.CrossingEvent) { turns.Add(g.State.Turn); True(g.State.Sweep == SweepPhase.Clear, "near a sweep"); } };
            while (g.State.Outcome == Outcome.Playing) { g.State.Isotopes = 40; g.State.Alloy = 80; g.State.Signature = 5; Resolve(g, Default); g.EndTurn(); }
            Eq("10", string.Join(",", turns), "offered on");
        });
        Test("the Guild can be traded with once it has called", () =>
        { var g = New(); g.EndTurn(); g.EndTurn(); g.Choose(0); g.State.Alloy = 10; True(g.Trade(C.Guild), g.WhyNotTrade(C.Guild)); });
        Test("hot harvests are remarked on, but not every time", () =>
        { var g = New(); var heard = Listen(g); g.Harvest(C.Pocket, HarvestMode.Hot); g.Harvest(C.Pocket, HarvestMode.Hot); Eq("ch1_hot", string.Join(",", heard), "lines"); });
        // ---- Refit and posts ----
        Test("each refit changes what it says it changes", () =>
        {
            GameStateManager Fit(string id) { var g = New(); g.State.Alloy = 40; g.State.Signature = 50; int a = g.State.ActionsLeft; if (id != null) { True(g.Refit(id), id); Eq(40 - g.Module(id).AlloyCost, g.State.Alloy, "price"); Eq(a, g.State.ActionsLeft, "no action used"); True(!g.Refit(id), "fitted twice"); g.State.Signature = 50; } return g; }
            var plain = Fit(null);
            var r = Fit(C.BankedReactor); Eq(1, r.Upkeep, "upkeep"); Eq(3, r.DriftCost, "drift"); True(!r.IsInstalled("cold_drive"), "slot not replaced"); Eq(plain.EndTurnForecast, r.EndTurnForecast, "reactor noise");
            var c = Fit(C.SlowCrucible); Eq(plain.HarvestAmount(C.Pocket, HarvestMode.Quiet) + 2, c.HarvestAmount(C.Pocket, HarvestMode.Quiet), "quiet"); True(c.EndTurnForecast > plain.EndTurnForecast, "crucible noise");
            var h = Fit(C.LayeredBaffles); True(h.EndTurnForecast < plain.EndTurnForecast - 4, "baffles"); Eq(plain.HarvestAmount(C.Pocket, HarvestMode.Hot) - 4, h.HarvestAmount(C.Pocket, HarvestMode.Hot), "hot");
        });
        Test("the decoy rack spends itself on one sweep", () =>
        {
            var g = New(); g.State.Alloy = 40; g.Refit(C.DecoyRack); g.State.Signature = 20; Eq(0f, g.PingForecast, "forecast");
            while (g.State.Turn < 5) { Resolve(g, Default); g.EndTurn(); }
            True(g.State.Signature < 20, "ping landed"); True(!g.IsInstalled(C.DecoyRack), "rack not spent"); True(g.PingForecast > 0, "second is free");
        });
        Test("a listening post warns a turn sooner, dulls the ping beside it, and is never silent", () =>
        {
            GameStateManager At(bool post) { var g = New(); g.Begin(); g.State.Alloy = 20; g.Drift(C.Pocket); if (post) True(g.DeployPost(C.Pocket), g.WhyNotDeployPost(C.Pocket)); g.State.Signature = 40; return g; }
            var with = At(true); var without = At(false); Eq(14, with.State.Alloy, "price"); True(!with.DeployPost(C.Pocket), "two in one place");
            True(with.PingForecast < without.PingForecast * .7f, "ping"); True(with.EndTurnForecast > without.EndTurnForecast, "post noise");
            while (with.State.Turn < 3) { Resolve(with, Default); with.EndTurn(); Resolve(without, Default); without.EndTurn(); }
            Eq(2, with.SweepEta, "notice"); Eq(-1, without.SweepEta, "notice without");
        });
        Test("the End Turn forecast is exact", () =>
        {
            var g = New(); g.Begin(); g.State.Alloy = 30; g.DeployPost(C.Pocket); g.State.Signature = 60;
            for (int i = 0; i < 9 && g.State.Outcome == Outcome.Playing; i++)
            {
                Resolve(g, Default); if (i % 2 == 0) g.Harvest(C.Pocket, HarvestMode.Quiet);
                float want = g.State.Signature + g.EndTurnForecast; int next = g.State.NextSweepTurn; g.EndTurn();
                if (g.State.Sweep != SweepPhase.Active) True(Math.Abs(want - g.State.Signature) < .01f, $"turn {g.State.Turn}: want {want}, got {g.State.Signature}");
            }
        });
        // ---- Balance over every combination of story choices ----
        var extras = new[] { null, "post", C.BankedReactor, C.SlowCrucible, C.LayeredBaffles, C.DecoyRack };
        Test("every story path survives ten turns by careful play, with any refit or a post", () =>
        {
            foreach (var p in AllPaths(1)) foreach (var extra in extras)
            {
                substituted = 0; var g = Careful(p, extra); Eq(Outcome.SurvivedTenTurns, g.State.Outcome, $"{p}, {extra}"); Eq(10, g.State.Turn, "turn");
                Eq("ch1_dark", g.EndingLine.VoiceId, "ending line"); True(g.EndingSummary.Length > 20 && g.EndingSummary.Length < 200, "summary: " + g.EndingSummary);
            }
        });
        Test("every story path can make the crossing by careful play", () =>
        {
            var stuck = new List<string>();
            foreach (var p in AllPaths(0))
            {
                bool any = false;
                foreach (var extra in extras) { substituted = 0; var g = Careful(p, extra); any |= g.State.Outcome == Outcome.ReachedChapterTwo && substituted == 0 && g.State.Turn >= 8 && g.State.Turn <= 10; }
                if (!any) stuck.Add(p.ToString());
            }
            True(stuck.Count == 0, stuck.Count + " paths cannot: " + string.Join("; ", stuck));
        });
        Test("reckless play is extinguished on every story path, hidden or not", () =>
        {
            foreach (var p in AllPaths(0, 1)) foreach (bool hide in new[] { false, true }) { var g = Reckless(p, hide); Eq(Outcome.Extinguished, g.State.Outcome, $"{p}, hide {hide}"); Eq("ch1_lost", g.EndingLine.VoiceId, "line"); }
        });
        Test("a sweep never begins without a turn of warning, and the ping alone cannot end a cool ship", () =>
        {
            foreach (var p in AllPaths(1)) foreach (bool careful in new[] { true, false })
            {
                // Replays the policies while listening to the phases.
                var last = SweepPhase.Clear; int at = 0;
                Action<GameStateManager> watch = g => g.SweepChanged += phase =>
                {
                    if (phase == SweepPhase.Active) True(last == SweepPhase.Warned && at == g.State.Turn - 1, $"unwarned on turn {g.State.Turn}");
                    last = phase; at = g.State.Turn;
                };
                onNew = watch; try { if (careful) Careful(p); else Reckless(p, true); } finally { onNew = null; }
            }
            var worst = New(); worst.State.SweepsPassed = 1; worst.State.Flags.Add(Flags.SoldOut); True(worst.PingForecast < 50, "ping " + worst.PingForecast);
        });
        // ---- Saves ----
        Test("an old or damaged save starts a new run", () =>
        {
            foreach (var spoil in new Action<GameState>[] { s => s.Version = 1, s => s.Nodes.Clear(), s => s.Flags = null, s => s.Modules.Add("gone"), s => s.SeenEvents.Add("x") })
            {
                var old = New().State; old.Turn = 6; spoil(old);
                var g = new GameStateManager(C.Create(), old); Eq(1, g.State.Turn, "turn"); g.Begin(); True(g.EndTurn(), "cannot play");
            }
        });
        Test("JSON save resumes identically", () =>
        {
            var opt = new JsonSerializerOptions { IncludeFields = true };
            var a = New(); a.Begin(); a.State.Alloy = 30; a.Refit(C.BankedReactor); a.DeployPost(C.Pocket); a.Scan(C.Guild);
            var b = new GameStateManager(C.Create(), JsonSerializer.Deserialize<GameState>(JsonSerializer.Serialize(a.State, opt), opt));
            foreach (var g in new[] { a, b }) for (int i = 0; i < 9; i++) { Resolve(g, new Path { Sweep = 1, Cross = 1 }); g.Harvest(C.Pocket, HarvestMode.Quiet); g.EndTurn(); }
            Eq(JsonSerializer.Serialize(a.State, opt), JsonSerializer.Serialize(b.State, opt), "state"); True(a.State.Turn > 8, "run ended early");
            Eq(a.Orders, b.Orders, "orders"); True(!New().Refit("cold_drive"), "fitted a starting module");
        });
        Console.WriteLine(failed == 0 ? "ALL PASSED" : failed + " FAILED");
        return failed;
    }
}
