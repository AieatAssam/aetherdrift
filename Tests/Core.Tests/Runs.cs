using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Aetherdrift.Core;

/// <summary>Whole campaigns, and the checkpoints they pass through.</summary>
static class Runs
{
    public static readonly string[] Cores = { Flags.CoreGhost, Flags.CoreApex, Flags.CoreBroker, Flags.CoreJudas };
    public static PastVoyage Other => new PastVoyage { ShipName = "Vesper", Path = "The Ghost", Year = 2308, Fate = "Nobody heard from her again", LastChoices = new List<string> { "Keep the list", "Phase Baffle Core", "Let her finish" } };

    /// <summary>A record as a careful player would bring it to a chapter, with story choices made at random. Core only matters for Chapter 4.</summary>
    public static CampaignRecord RecordFor(int number, uint seed, int core = -1)
    {
        // While tuning Chapter 4 the way there does not change, so it may be kept: set AETHER_RECORDS to a folder.
        string folder = Environment.GetEnvironmentVariable("AETHER_RECORDS"), file = folder == null ? null : System.IO.Path.Combine(folder, $"r{number}_{seed}_{core}.json");
        if (file != null && System.IO.File.Exists(file)) return Json.To<CampaignRecord>(System.IO.File.ReadAllText(file));
        var r = Travel(number, seed, core);
        if (file != null) System.IO.File.WriteAllText(file, Json.Of(r));
        return r;
    }

    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Lazy<CampaignRecord>> made = new System.Collections.Concurrent.ConcurrentDictionary<string, Lazy<CampaignRecord>>();

    /// <summary>Each record is made once, from the one before it, and shared by every test.</summary>
    static CampaignRecord Travel(int number, uint seed, int core)
    {
        if (number < 4) core = -1;
        return made.GetOrAdd($"{number}/{seed}/{core}", _ => new Lazy<CampaignRecord>(() =>
        {
            for (uint again = 0; ; again++)
            {
                Suite.True(again < 8, "no road to chapter " + number + (core >= 0 ? " with " + Cores[core] : ""));
                uint from = seed + again * 1000;
                if (number == 1) return new Campaign(StoryContent.Chapters(), from * 31).Record;
                var before = RecordFor(number - 1, from);
                // The Broker may be closed on this road. Then try another.
                if (core == 2 && before.Flags.Contains(Flags.BrokerClosed)) continue;
                var c = Campaign.Load(StoryContent.Chapters(), new SaveGame { Version = SaveGame.CurrentVersion, Record = Json.Copy(before) });
                for (uint tries = 0; tries < 6 && c.Game.Chapter.Number < number; tries++)
                {
                    var p = new Player(from * 977 + tries, 0f);
                    if (core >= 0) p.Plan[ChapterThreeContent.CoreEvent] = p.Plan[ChapterThreeContent.RoughCoreEvent] = core;
                    p.Play(c.Game);
                    if (!c.Continue()) c.Retry();
                }
                if (c.Game.Chapter.Number == number && (core < 0 || c.Record.Core == Cores[core])) return c.Record;
            }
        })).Value;
    }

    static List<ChapterDefinition> shared;
    /// <summary>Definitions are read only, so every test may share one set.</summary>
    public static List<ChapterDefinition> Chapters { get { lock (Cores) return shared ??= Tuned(StoryContent.Chapters()); } }

    /// <summary>For tuning by hand: AETHER_SET="chapter_4_ghost:Finale.Ghost.Hush=12;chapter_3:Balance.BaseDecay=8".</summary>
    static List<ChapterDefinition> Tuned(List<ChapterDefinition> all)
    {
        foreach (var set in (Environment.GetEnvironmentVariable("AETHER_SET") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var side = set.Split(':', '='); object at = all.First(c => c.Id == side[0]); var path = side[1].Split('.');
            foreach (var p in path.SkipLast(1)) at = at.GetType().GetField(p).GetValue(at);
            var f = at.GetType().GetField(path[^1]); f.SetValue(at, Convert.ChangeType(side[2], f.FieldType));
        }
        return all;
    }
    public static GameStateManager Start(CampaignRecord r) => new GameStateManager(Chapters.First(c => c.Id == r.ChapterId), null, r);

    /// <summary>A game written out as a player would see it.</summary>
    public static void Transcribe(GameStateManager g, Player p, Action<string> to)
    {
        int turn = 0;
        string Head()
        {
            var s = g.State; var t = new StringBuilder($"\n== {g.Chapter.Id} turn {s.Turn}/{g.Balance.TurnsToSurvive}  iso {s.Isotopes} alloy {s.Alloy}  sig {s.Signature:F0}  at {g.Node(s.LocationId)?.ShortName ?? "open"}  {s.Sweep}");
            if (g.Walk != null) t.Append($"\n   probe: {(g.Walk.Place == "" ? "away" : g.Walk.Place)} -> {string.Join(", ", g.Walk.Next.Select(n => $"{n.NodeId} {n.Chance} {n.Loudness:F0}"))}");
            if (g.Refinery != null && g.Refinery.Anchored) t.Append($"   refinery: {(g.Refinery.Running ? "running" : g.Refinery.Lost ? "LOST" : "cold")} {g.Refinery.Isotopes}/{g.Refinery.Alloy} risk {g.Refinery.Risk}");
            if (g.Shadow != null) t.Append($"\n   shadow: {g.Shadow.Place} -> {g.Shadow.NextPlace}   probe in {g.SweepEta}   records {g.Records.Read}/{g.Records.Total}");
            if (g.Finale != null) t.Append($"\n   {g.Finale.ProgressText}");
            t.Append($"\n   ROE: {g.Orders}");
            return t.ToString();
        }
        g.Spoke += l => to($"   {l.Speaker}: \"{l.Text}\"");
        g.Logged += l => to("   . " + l);
        g.Cued += c => to("   ~ " + c);
        g.EventRaised += e => { var c = g.Card; to($"   [{c.Title}] {string.Join(" / ", c.Lines.Select(l => $"{l.Speaker}: \"{l.Text}\""))} {c.Note}"); if (c.Choices.Count > 1) foreach (var x in c.Choices) to($"       ({x.Label}: {x.Blocked ?? x.Hint})"); };
        g.Ended += o => to($"   *** {o} {g.State.Ending}");
        p.OnOrder = (x, o) =>
        {
            if (x.State.Turn != turn) { turn = x.State.Turn; to(Head()); }
            to($" > {o}   [sig {x.State.Signature:F0}, {x.State.ActionsLeft} left, iso {x.State.Isotopes}, alloy {x.State.Alloy}]");
        };
        p.Play(g);
        var end = g.Ending;
        to($"\n   {end.Title}. {end.Text}\n   {end.Summary}\n   {string.Join(" / ", end.Lines.Select(l => $"{l.Speaker}: \"{l.Text}\""))}");
    }

    public static float Rate(int number, int core, float slip, int games, out int crossed, Action<Player> tweak = null, List<CampaignRecord> records = null)
    {
        int won = 0; crossed = 0;
        for (uint i = 0; i < games; i++)
        {
            var r = records != null ? records[(int)i % records.Count] : RecordFor(number, i + 1, core);
            r = Json.Copy(r); r.Seed = i * 7919 + 17;
            var g = Start(r); var p = new Player(i + 101, slip); tweak?.Invoke(p); p.Play(g);
            if (g.State.Outcome != Outcome.Lost) won++;
            if (g.State.Outcome == Outcome.Crossed || g.State.Outcome == Outcome.Ending) crossed++;
        }
        return 100f * won / games;
    }
}
