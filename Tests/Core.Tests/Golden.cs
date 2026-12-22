using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Aetherdrift.Core;
using C = Aetherdrift.Core.ChapterOneContent;

/// <summary>
/// Replays fixed Chapter 1 games and hashes everything the player could notice.
/// Tests/Core.Tests/ch1-golden.txt was written by this file from the tuned rules before they were generalised.
/// </summary>
static class Golden
{
    // One sentence was reworded after the hashes were written, when Chapter 2 began to answer it. Everything else must still match.
    const string Now = "You have not heard whether it arrived.", Then = "You never learned whether it arrived.";

    static readonly string[] Places = { C.Pocket, C.Derelict, C.Guild, C.Marguerite };
    static readonly string[] Fittings = { C.BankedReactor, C.SlowCrucible, C.LayeredBaffles, C.DecoyRack };

    static uint Next(ref uint s) { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; }

    static string F(float f) => f.ToString("F3", CultureInfo.InvariantCulture);

    static int TrustOf(GameStateManager g)
    {
#if OLD
        return g.State.Trust;
#else
        return g.Trust(Factions.Guild);
#endif
    }

    static int End(GameStateManager g) => (int)g.State.Outcome;
#if OLD
    static GameStateManager Fresh() => new GameStateManager(C.Create());
    static bool Over(GameStateManager g) => g.State.Outcome != Outcome.Playing;
    static string Name(GameStateManager g) => g.State.Outcome == Outcome.Playing ? "" : g.State.Outcome == Outcome.SurvivedTenTurns ? "dark" : g.State.Outcome == Outcome.ReachedChapterTwo ? "crossed" : "lost";
#else
    static GameStateManager Fresh() => new GameStateManager(C.Create());
    static bool Over(GameStateManager g) => g.State.Outcome != Outcome.None;
    static string Name(GameStateManager g) => g.State.Outcome == Outcome.None ? "" : g.State.Outcome == Outcome.CrossedPoor ? "dark" : g.State.Outcome == Outcome.Crossed ? "crossed" : "lost";
#endif

    static readonly HashSet<string> Known = new HashSet<string>
    {
        "boarded_derelict", "cut_derelict", "guild_contact", "shared_coordinates", "salvage_map", "sold_out", "sweep_warned", "decoy_deployed", "sweep_survived",
        "kept_drawing", "burned_drawing", "marguerite_calling", "answered", "stayed_silent", "guild_warned", "marguerite_resolved"
    };

    static List<(string name, Func<bool> can, Func<bool> act)> Orders(GameStateManager g)
    {
        var all = new List<(string, Func<bool>, Func<bool>)>();
        foreach (var p in Places)
        {
            all.Add(("scan " + p, () => g.WhyNotScan(p) == null, () => g.Scan(p)));
            all.Add(("quiet " + p, () => g.WhyNotHarvest(p) == null, () => g.Harvest(p, HarvestMode.Quiet)));
            all.Add(("hot " + p, () => g.WhyNotHarvest(p) == null, () => g.Harvest(p, HarvestMode.Hot)));
            all.Add(("trade " + p, () => g.WhyNotTrade(p) == null, () => g.Trade(p)));
            all.Add(("drift " + p, () => g.WhyNotDrift(p) == null, () => g.Drift(p)));
            all.Add(("post " + p, () => g.WhyNotDeployPost(p) == null, () => g.DeployPost(p)));
        }
        foreach (var f in Fittings) all.Add(("refit " + f, () => g.WhyNotRefit(f) == null, () => g.Refit(f)));
        all.Add(("end", () => g.WhyNotEndTurn() == null, g.EndTurn));
        return all;
    }

    /// <summary>One random game. Style 0 picks any order, 1 mostly works quietly, 2 mostly works loudly.</summary>
    static string Play(uint seed, int style, bool full)
    {
        uint s = seed * 2654435761u + 1u; var g = Fresh(); var log = new StringBuilder();
        g.Spoke += l => log.Append("say ").Append(l.VoiceId).Append('\n');
        g.Logged += l => log.Append("log ").Append(l).Append('\n');
        g.EventRaised += e => log.Append("card ").Append(e.Id).Append('\n');
        g.SweepChanged += p => log.Append("sweep ").Append((int)p).Append('\n');
        g.Ended += _ => log.Append("ended ").Append(Name(g)).Append('\n');
        g.Noise.OnNoisePulse += (at, i) => log.Append("pulse ").Append(F(at.X)).Append(' ').Append(F(i)).Append('\n');
        g.Begin();
        var orders = Orders(g);
        for (int step = 0; step < 400 && !Over(g); step++)
        {
            var e = g.PendingEvent;
            if (e != null)
            {
                foreach (var c in e.Choices) log.Append("offer ").Append(c.Label).Append(" | ").Append(g.Describe(c)).Append('\n');
                int i; do i = (int)(Next(ref s) % (uint)e.Choices.Count); while (g.WhyNotChoose(i) != null);
                log.Append("choose ").Append(i).Append('\n'); g.Choose(i);
            }
            else
            {
                var open = orders.Where(o => o.can()).ToList();
                var liked = open.Where(o => style == 1 && o.name.StartsWith("quiet") || style == 2 && o.name.StartsWith("hot")).ToList();
                var from = liked.Count > 0 && Next(ref s) % 10 < 7 ? liked : open;
                var pick = from[(int)(Next(ref s) % (uint)from.Count)];
                log.Append("do ").Append(pick.name).Append('\n'); pick.act();
            }
            var t = g.State;
            log.Append(string.Join(" ", t.Turn, t.ActionsLeft, t.Isotopes, t.Alloy, F(t.Signature), TrustOf(g), t.LocationId, (int)t.Sweep, t.NextSweepTurn, t.PendingEventId, Name(g), g.SweepEta,
                F(g.PingForecast), F(g.EndTurnForecast), g.TradeCost, g.Upkeep, g.DriftCost, F(g.Camouflage), g.HoldsFull)).Append(' ')
                .Append(string.Join(",", t.Flags.Where(Known.Contains))).Append(' ').Append(string.Join(",", t.Modules)).Append(' ').Append(string.Join(",", t.Posts))
                .Append(" | ").Append(g.Orders).Append(" | ").Append(g.EndingSummary.Replace(Now, Then)).Append(" | ").Append(g.EndingLine?.VoiceId).Append('\n');
            foreach (var p in Places) log.Append(g.HarvestAmount(p, HarvestMode.Quiet)).Append('/').Append(g.HarvestAmount(p, HarvestMode.Hot)).Append('/').Append(g.IsPresent(p) ? 1 : 0).Append(' ');
            foreach (var o in new[] { g.WhyNotScan(C.Guild), g.WhyNotHarvest(C.Derelict), g.WhyNotTrade(C.Guild), g.WhyNotDrift(C.Pocket), g.WhyNotRefit(C.DecoyRack), g.WhyNotEndTurn() }) log.Append(o).Append(';');
            log.Append('\n');
        }
        if (full) return log.ToString();
        ulong h = 14695981039346656037; foreach (char c in log.ToString()) { h ^= c; h *= 1099511628211; }
        return $"{seed} {style} {h:x16} {Name(g)}@{g.State.Turn}";
    }

    public static IEnumerable<string> Run() => from style in new[] { 0, 1, 2 } from seed in Enumerable.Range(1, 150) select Play((uint)seed, style, false);
    public static string Trace(uint seed, int style) => Play(seed, style, true);
}
