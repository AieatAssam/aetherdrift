using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Aetherdrift.Core;

static class Program
{
    static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "play") { Play(args); return 0; }
        if (args.Length > 0 && args[0] == "losses") { Losses(args); return 0; }
        if (args.Length > 0 && args[0] == "usage") { Usage(args); return 0; }
        if (args.Length > 0 && args[0] == "rates") { Rates(args); return 0; }
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var parts = new (string name, Action<Suite> run)[] 
        {
            ("The three players: endings", StoryTests.Players(4)), ("Everything is reached", StoryTests.Reach), ("Random games 1", StoryTests.Random(0)), ("Random games 2", StoryTests.Random(1)),
            ("The three players: Chapter 3", StoryTests.Players(3)), ("The three players: Chapter 2", StoryTests.Players(2)), ("The three players: Chapter 1", StoryTests.Players(1)), ("Every road", StoryTests.Endings), ("What an ending says", StoryTests.EndingWords),
            ("Saving", StoryTests.Saving), ("Lazy play", StoryTests.Lazy), ("What the screen is told", StoryTests.Screen), ("Words", StoryTests.Words), ("Chapter 1", ChapterOneTests.Run)
        }.Where(p => args.Length == 0 || args.Any(a => p.Item1.Contains(a.Replace("_", " ")))).ToArray();
        var suites = parts.Select(p => new Suite()).ToArray();
        Parallel.ForEach(System.Collections.Concurrent.Partitioner.Create(Enumerable.Range(0, parts.Length), System.Collections.Concurrent.EnumerablePartitionerOptions.NoBuffering), new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => suites[i].Test(parts[i].name + " ran to the end", () => parts[i].run(suites[i])));
        for (int i = 0; i < parts.Length; i++) { Console.WriteLine($"-- {parts[i].name}"); foreach (var l in suites[i].Lines) Console.WriteLine(l); }
        int failed = suites.Sum(s => s.Failed);
        Console.WriteLine($"{(failed == 0 ? "ALL PASSED" : failed + " FAILED")}: {suites.Sum(s => s.Passed)} passed, {clock.Elapsed.TotalSeconds:F1} s, {System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalSeconds:F1} s of processor");
        return failed;
    }

    /// <summary>play chapter seed slip [core]: one game, turn by turn.</summary>
    static void Play(string[] a)
    {
        int number = int.Parse(a[1]), core = a.Length > 4 ? int.Parse(a[4]) : -1; uint seed = uint.Parse(a[2]);
        var r = Json.Copy(Runs.RecordFor(number, seed, core)); r.Seed = seed;
        Console.WriteLine(string.Join(", ", r.Flags));
        Runs.Transcribe(Runs.Start(r), new Player(seed, float.Parse(a[3])), Console.WriteLine);
    }

    /// <summary>losses chapter slip [core]: where and how each game was lost, and what the winners brought out.</summary>
    static void Losses(string[] a)
    {
        int number = int.Parse(a[1]), core = a.Length > 3 ? int.Parse(a[3]) : -1; float slip = float.Parse(a[2]);
        for (uint i = 1; i <= 40; i++)
        {
            var r = Json.Copy(Runs.RecordFor(number, i, core)); r.Seed = i;
            var g = Runs.Start(r); var last = new Queue<string>(); g.Logged += l => { last.Enqueue(l); if (last.Count > 4) last.Dequeue(); };
            string before = ""; var p = new Player(i, slip); p.OnOrder = (x, o) => before = $"{o} [sig {x.State.Signature:F0}]";
            p.Play(g); var s = g.State;
            Console.WriteLine($"{i,2} {s.Outcome,-11} t{s.Turn,-2} iso {s.Isotopes,2} alloy {s.Alloy,3} sig {s.Signature,3:F0} at {s.LocationId,-12} {(s.Outcome == Outcome.Lost ? before + " | " + string.Join(" ", last) : "")} {(g.Finale != null ? g.Finale.ProgressText : g.Records != null ? g.Records.Read + " records" : "")}");
        }
    }

    /// <summary>usage chapter slip [core]: how often each order and choice appears, and the win rate when it does.</summary>
    static void Usage(string[] a)
    {
        int number = int.Parse(a[1]), core = a.Length > 3 ? int.Parse(a[3]) : -1; float slip = float.Parse(a[2]);
        var count = new SortedDictionary<string, (int games, int uses, int won, int full)>(); int all = 0, won = 0;
        for (uint i = 1; i <= 150; i++)
        {
            var r = Json.Copy(Runs.RecordFor(number, i % 60 + 1, core)); r.Seed = i;
            var g = Runs.Start(r); var used = new Dictionary<string, int>(); var p = new Player(i, slip);
            p.OnOrder = (x, o) => used[o] = used.TryGetValue(o, out int n) ? n + 1 : 1;
            p.Play(g); all++; bool win = g.State.Outcome != Outcome.Lost, full = win && g.State.Outcome != Outcome.CrossedPoor; if (win) won++;
            foreach (var u in used) { count.TryGetValue(u.Key, out var c); count[u.Key] = (c.games + 1, c.uses + u.Value, c.won + (win ? 1 : 0), c.full + (full ? 1 : 0)); }
        }
        Console.WriteLine($"won {won} of {all}");
        foreach (var c in count) Console.WriteLine($"{c.Key,-42} in {100 * c.Value.games / all,3}% of games, {c.Value.uses / (float)c.Value.games:F1} times; won {100 * c.Value.won / c.Value.games}%, full {100 * c.Value.full / c.Value.games}%");
    }

    static void Rates(string[] a)
    {
        int games = a.Length > 1 ? int.Parse(a[1]) : 100; string only = a.Length > 2 ? a[2].Replace("_", " ") : ""; var slips = a.Length > 3 ? a[3].Split(',').Select(float.Parse).ToArray() : new[] { 0f, Player.Ordinary, 1f };
        var rows = new (string name, int number, int core)[] { ("1", 1, -1), ("2", 2, -1), ("3", 3, -1), ("4 Ghost", 4, 0), ("4 Apex", 4, 1), ("4 Broker", 4, 2), ("4 Judas", 4, 3) }.Where(r => r.name.StartsWith(only)).ToArray();
        var text = new string[rows.Length];
        Parallel.For(0, rows.Length, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
        {
            var records = Enumerable.Range(1, Math.Min(games, 60)).Select(s => Runs.RecordFor(rows[i].number, (uint)s, rows[i].core)).ToList();
            var cells = slips.Select(slip => { float w = Runs.Rate(rows[i].number, rows[i].core, slip, games, out int full, null, records); return $"{w,5:F0}% ({100f * full / games,3:F0}% full)"; });
            text[i] = $"{rows[i].name,-9} {string.Join("  ", cells)}";
        });
        foreach (var t in text) Console.WriteLine(t);
    }
}
