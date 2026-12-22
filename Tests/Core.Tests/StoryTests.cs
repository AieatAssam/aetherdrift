using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Aetherdrift.Core;
using C2 = Aetherdrift.Core.ChapterTwoContent;
using C3 = Aetherdrift.Core.ChapterThreeContent;
using C4 = Aetherdrift.Core.ChapterFourContent;

/// <summary>The whole game: everything in it can be reached, nothing in it breaks, and it can be won by care and lost without it.</summary>
static class StoryTests
{
    static void True(bool ok, string why) => Suite.True(ok, why);
    static readonly (string name, int number, int core)[] Rows = { ("1 Running Dark", 1, -1), ("2 Amber Drift", 2, -1), ("3 Echoes", 3, -1), ("4 Ghost", 4, 0), ("4 Apex", 4, 1), ("4 Broker", 4, 2), ("4 Judas", 4, 3) };
    static CampaignRecord Record(int number, uint seed, int core) => Json.Copy(Runs.RecordFor(number, seed, core));

    // ---- Everything is reached -------------------------------------------------

    public static void Reach(Suite suite) => suite.Test("every beat, choice, voice line, flag, order and sound cue is reached by some playthrough", () =>
    {
        var seen = new HashSet<string>(); var flags = new HashSet<string>(); var voices = new HashSet<string>(); var want = new HashSet<string>();
        foreach (var d in Runs.Chapters)
            foreach (var e in d.Events)
                for (int i = 0; i < e.Choices.Count; i++) want.Add($"{e.Id}#{i}");
        foreach (var d in C4.All().First(c => c.Finale.Ending == EndingId.Apex).Finale.Decks) want.Add("dark:" + d.Id);
        foreach (var o in "scan quiet hot trade drift post refit end anchor bank run beacon read wake hush muffle stop light mend stoke call fire scrap ask send open visit creep hurry set slip run answer".Split(' ')) want.Add("order " + o);
        foreach (var c in Cues.New.Append(Cues.LightsOff)) want.Add("cue " + c);
        foreach (EndingId e in Enum.GetValues(typeof(EndingId))) if (e != EndingId.None) want.Add("ending " + e);
        foreach (var f in typeof(Flags).GetFields().Where(f => f.IsLiteral && f.Name != "")) want.Add("flag " + f.GetRawConstantValue());
        foreach (var id in Script.Ids.Where(i => !i.StartsWith("pro_") && !i.StartsWith("film_"))) want.Add("voice " + id); // pro_ lines belong to the opening film
        int games = 0; uint seed = 1;
        void Play(GameStateManager g, Player p)
        {
            games++;
            g.Spoke += l => seen.Add("voice " + l.VoiceId); g.Cued += c => seen.Add("cue " + c);
            g.EventRaised += e => { foreach (var l in g.Card.Lines) seen.Add("voice " + l.VoiceId); };
            p.OnChoice = (e, i) => seen.Add(e.Choices[i].Signal.StartsWith("dark:") ? e.Choices[i].Signal : $"{e.Id}#{i}");
            p.OnOrder = (x, o) => seen.Add("order " + o.Split(' ')[0]);
            g.Changed += () => { foreach (var f in g.State.Flags) seen.Add("flag " + f); };
            p.Play(g);
            foreach (var f in g.State.Flags) seen.Add("flag " + f);
            foreach (var l in g.Ending.Lines) seen.Add("voice " + l.VoiceId);
            if (g.State.Outcome == Outcome.Ending) seen.Add("ending " + g.State.Ending);
        }
        while (!want.IsSubsetOf(seen) && seed < 1200)
        {
            var c = new Campaign(Runs.Chapters, seed, seed % 3 == 0 ? Runs.Other : null); int lives = 7;
            while (lives > 0)
            {
                // Mostly careful, so that the later chapters are seen; now and then not, so that losing is.
                var p = new Player(seed * 50 + (uint)lives, seed % 5 == 0 ? 0.33f : 0f) { Wander = seed % 3 == 0 ? 0.1f : 0f, Unseen = x => !seen.Contains(x) };
                Play(c.Game, p);
                if (c.Game.State.Outcome == Outcome.Ending) break;
                if (c.Continue()) continue;
                lives--; c.Retry();
            }
            seed++;
        }
        var missing = want.Except(seen).ToList();
        suite.Print($"      {want.Count} things to reach, {games} chapters played in {seed - 1} campaigns");
        True(missing.Count == 0, "never reached: " + string.Join(", ", missing));
    });

    // ---- Every ending from every road ------------------------------------------

    /// <summary>What Chapters 1 to 3 leave behind that a later rule asks about, in every combination a player can bring.</summary>
    static IEnumerable<CampaignRecord> Roads()
    {
        foreach (var deal in new[] { "shared", "paid", "open" })
        foreach (var drawing in new[] { "", Flags.KeptDrawing, Flags.BurnedDrawing })
        foreach (var answered in new[] { true, false })
        foreach (var kiln in new[] { Flags.CinderPaid, Flags.CinderPartners, Flags.CinderRefused })
        foreach (var still in new[] { Flags.KeptVigil, Flags.ChoirSheltered, Flags.ChoirDeclined })
        foreach (var dace in new[] { Flags.CinderSaved, Flags.CinderTaught, Flags.CinderAbandoned })
        foreach (var threat in new[] { Flags.TributePaid, Flags.RivalSilenced, Flags.RivalFaced })
        {
            var f = new List<string> { deal == "shared" ? Flags.SharedCoordinates : Flags.SalvageMap, answered ? Flags.Answered : Flags.StayedSilent, kiln, still, dace, threat, Flags.DrawingKnown, Flags.ListKept, Flags.ArrivedPoor, Flags.GuildContact };
            if (deal != "shared") f.Add(deal == "paid" ? Flags.DebtPaid : Flags.DebtOpen);
            if (drawing != "") f.Add(drawing);
            bool gone = dace == Flags.CinderAbandoned;
            if (gone && !answered) f.Add(Flags.BrokerClosed);
            string rival = deal == "open" ? Flags.RivalGuild : gone ? Flags.RivalCinder : deal == "shared" ? Flags.RivalGuild : kiln == Flags.CinderRefused && dace != Flags.CinderSaved ? Flags.RivalCinder : Flags.RivalAlone;
            f.Add(rival);
            int guild = (deal == "shared" ? 15 : -40) + (deal == "paid" ? 70 : deal == "open" ? -10 : 0), cinder = (kiln == Flags.CinderPaid ? 15 : kiln == Flags.CinderPartners ? 25 : -30) + (gone ? -80 : dace == Flags.CinderSaved ? 60 : 30);
            int choir = still == Flags.KeptVigil ? 50 : still == Flags.ChoirSheltered ? 15 : -10;
            if (threat == Flags.RivalSilenced) { if (rival == Flags.RivalCinder) cinder -= 60; else guild -= 60; }
            if (threat == Flags.RivalFaced) choir += 20;
            yield return new CampaignRecord
            {
                HasStores = true, Isotopes = 0, Alloy = 0, Flags = f, Modules = new List<string> { "cold_drive", "matte_baffles" },
                Trust = new List<FactionTrust> { new FactionTrust { Faction = Factions.Guild, Trust = guild }, new FactionTrust { Faction = Factions.Cinder, Trust = cinder }, new FactionTrust { Faction = Factions.Choir, Trust = choir } }
            };
        }
    }
    static readonly HashSet<string> Asked = new HashSet<string> { Flags.SharedCoordinates, Flags.DebtPaid, Flags.DebtOpen, Flags.KeptDrawing, Flags.BurnedDrawing, Flags.Answered, Flags.CinderRefused, Flags.KeptVigil, Flags.ChoirSheltered,
        Flags.CinderSaved, Flags.CinderAbandoned, Flags.RivalGuild, Flags.RivalCinder, Flags.RivalAlone, Flags.RivalSilenced, Flags.RivalFaced, Flags.BrokerClosed };
    static string Shape(CampaignRecord r) => string.Join(" ", r.Flags.Where(Asked.Contains).OrderBy(f => f));

    public static void Endings(Suite suite)
    {
        suite.Test("every ending can be reached from every road through Chapters 1 to 3, arriving poor, except the Broker's when it was closed", () =>
        {
            int roads = 0, closed = 0, first = 0; var worst = new int[4]; var hard = new List<string>(); string far = "";
            foreach (var road in Roads())
            {
                roads++;
                for (int core = 0; core < 4; core++)
                {
                    if (core == 2 && road.Flags.Contains(Flags.BrokerClosed)) { closed++; continue; }
                    int tries = 0; bool won = false;
                    while (!won && tries < 25)
                    {
                        var r = Json.Copy(road); r.Core = Runs.Cores[core]; r.Flags.Add(r.Core); r.Flags.Add(Flags.CoreRough); r.Seed = (uint)(roads * 40 + tries++);
                        r.ChapterId = Runs.Chapters.First(c => c.Number == 4 && c.When.All.Contains(r.Core)).Id;
                        var g = Runs.Start(r); new Player(r.Seed, 0f).Play(g); won = g.State.Outcome == Outcome.Ending;
                    }
                    if (core == 2 && tries > worst[2]) far = Shape(road);
                    worst[core] = Math.Max(worst[core], tries);
                    if (core == 2 && tries == 1) first++;
                    if (!won) hard.Add($"{Runs.Cores[core]} from {Shape(road)}");
                }
            }
            suite.Print($"      {roads} roads; most tries a careful player needed: Ghost {worst[0]}, Apex {worst[1]}, Broker {worst[2]}, Judas {worst[3]}; Broker closed on {closed}");
            suite.Print($"      the Broker's ending came at the first try on {first} roads; the longest road was {far}");
            True(hard.Count == 0, $"{hard.Count} closed: " + string.Join("; ", hard.Take(4)));
        });
        suite.Test("real campaigns only ever bring one of those roads", () =>
        {
            var known = new HashSet<string>(Roads().Select(Shape));
            for (uint s = 1; s <= 24; s++) { var r = Record(4, s, (int)s % 4); True(known.Contains(Shape(r)), "a road the list does not have: " + Shape(r)); }
        });
        suite.Test("any core can be built on any road: at the full price, or rough on the last turn", () =>
        {
            var d = Runs.Chapters.First(c => c.Number == 3);
            foreach (var road in Roads().Where((_, i) => i % 9 == 0))
                foreach (var id in new[] { C3.CoreEvent, C3.RoughCoreEvent })
                    for (int core = 0; core < 4; core++)
                    {
                        var r = Json.Copy(road); r.ChapterId = "chapter_3"; var g = Runs.Start(r); g.Begin();
                        g.State.Alloy = id == C3.CoreEvent ? 60 : 0; g.State.PendingEventId = id;
                        string why = g.WhyNotChoose(core); bool shut = core == 2 && r.Flags.Contains(Flags.BrokerClosed);
                        True(shut ? !string.IsNullOrEmpty(why) : why == null, $"core {core} on {Shape(r)}: {why}");
                    }
        });
        suite.Test("when the Broker is closed the game says so at once, and again at the bench and the spine", () =>
        {
            var ch2 = Runs.Chapters.First(c => c.Number == 2); var card = ch2.Events.First(e => e.Id == C2.ClosedEvent);
            True(card.When.All.Contains(Flags.BrokerClosed) && card.Note.Contains("Broker"), "no card");
            True(ch2.Events.First(e => e.Id == C2.BenchEvent).Choices[2].NeedsText != "" && Runs.Chapters.First(c => c.Number == 3).Events.First(e => e.Id == C3.CoreEvent).Choices[2].NeedsText != "", "no reason given");
        });
    }

    // ---- What an ending says ---------------------------------------------------

    /// <summary>One won ending, with everything it says and everything that really happened on the way.</summary>
    sealed class Won
    {
        public EndingId End; public HashSet<string> Flags; public FinaleState F; public List<string> Lines, Film, Sentences, Told = new List<string>(); public HashSet<string> Held = new HashSet<string>(), Seen;
        public bool HoldSaidByThen; public int AwakeAtSong = -1;
        public bool Has(string f) => Flags.Contains(f);
        public bool Joined(string who) => F.Joined.Contains(who);
        public int Dark => F.DarkDecks.Count;
        public bool ChapelDark => F.DarkDecks.Contains("deck_chapel");
        public bool WardDark => F.DarkDecks.Contains("deck_fore_ward") || F.DarkDecks.Contains("deck_aft_ward");
    }

    /// <summary>The voice lines the film of this ending plays. The film must choose the same ones: see Story/ENDINGS-CHECK.md.</summary>
    static List<string> FilmOf(EndingId end, Func<string, bool> has)
    {
        string list = has(Flags.NamesRead) ? "end_read" : has(Flags.ListKept) ? "end_kept" : "end_burned";
        string brother = has(Flags.Answered) ? (has("dark_deck_chapel") ? "end_chapel" : "end_found") : has(Flags.StayedSilent) ? "end_twice" : "end_open";
        switch (end)
        {
            case EndingId.Ghost: return new List<string> { "film_ghost_1", "film_ghost_2", "film_ghost_3", "film_ghost_4", "ch4_ghost_win", list, brother };
            case EndingId.Apex: return new List<string> { "film_apex_1", "film_apex_2", "ch4_apex_win", list, brother };
            case EndingId.Broker:
                string who = (has("mesh_guild") ? "t" : "") + (has("mesh_cinder") ? "d" : "") + (has("mesh_choir") ? "o" : "") + (has("mesh_marguerite") ? "i" : ""); if (who.Length == 4) who = "tdi";
                return new[] { "film_broker_2" }.Concat(who.Select(c => "film_broker_dark_" + c)).Concat(who.Select(c => "film_broker_here_" + c)).Concat(new[] { "ch4_broker_win", brother }).ToList();
            default:
                var o = new List<string> { "film_judas_1", "film_judas_2", "ch4_judas_call_" + (has("betrayed_guild") ? "t" : has("betrayed_cinder") ? "d" : "o") };
                if (has(Flags.Answered)) o.Add("film_judas_ines"); o.Add("ch4_judas_win"); return o;
        }
    }

    /// <summary>What must have happened before a line may be spoken after the last order. A line without a rule here fails the test.</summary>
    static readonly Dictionary<string, Func<Won, bool>> LineIsTrue = new Dictionary<string, Func<Won, bool>>
    {
        ["end_read"] = w => w.Has(Flags.NamesRead), ["end_kept"] = w => w.Has(Flags.ListKept), ["end_burned"] = w => w.Has(Flags.ListBurned),
        ["end_found"] = w => w.Has(Flags.Answered) && !w.ChapelDark && w.End != EndingId.Judas,
        ["end_chapel"] = w => w.Has(Flags.Answered) && w.ChapelDark && w.End == EndingId.Apex && w.HoldSaidByThen,
        ["end_twice"] = w => w.Has(Flags.StayedSilent), ["end_open"] = w => w.Has(Flags.GuildWarned),
        // Every deck awake and whispered to, the note stopped, nobody lost.
        ["film_ghost_1"] = w => w.Seen.Contains(C4.OpenEvent), ["film_ghost_2"] = w => w.F.Awake == 5 && w.Told.Contains("ch4_ghost_wake"), ["film_ghost_3"] = w => w.F.Held >= 3, ["film_ghost_4"] = w => w.F.Held >= 3, ["ch4_ghost_win"] = w => w.F.Held >= 3,
        // "Deck after deck", and somebody was on at least one of them.
        ["film_apex_1"] = w => w.F.Lit, ["film_apex_2"] = w => w.Dark >= 4 && (w.WardDark || w.ChapelDark), ["ch4_apex_win"] = w => w.F.Charge >= 4,
        ["film_broker_2"] = w => w.F.Joined.Count >= 3, ["ch4_broker_win"] = w => w.F.Joined.Count >= 3 && w.F.Gaps <= 1 && w.Held.Count >= 2,
        ["film_broker_dark_t"] = w => w.Joined(Factions.Guild), ["film_broker_here_t"] = w => w.Joined(Factions.Guild),
        ["film_broker_dark_d"] = w => w.Joined(Factions.Cinder) && !w.Has(Flags.CinderAbandoned), ["film_broker_here_d"] = w => w.Joined(Factions.Cinder) && !w.Has(Flags.CinderAbandoned),
        ["film_broker_dark_o"] = w => w.Joined(Factions.Choir), ["film_broker_here_o"] = w => w.Joined(Factions.Choir),
        ["film_broker_dark_i"] = w => w.Joined(Factions.Marguerite) && w.Has(Flags.Answered), ["film_broker_here_i"] = w => w.Joined(Factions.Marguerite) && w.Has(Flags.Answered),
        // They let her come alongside, and the card with the table and the window was seen.
        ["film_judas_1"] = w => w.F.SetDown && w.Seen.Contains(C4.WaveEvent), ["film_judas_2"] = w => w.F.Distance >= 3, ["film_judas_ines"] = w => w.Has(Flags.Answered),
        ["ch4_judas_call_t"] = w => w.F.Victim == Factions.Guild, ["ch4_judas_call_d"] = w => w.F.Victim == Factions.Cinder && !w.Has(Flags.CinderAbandoned), ["ch4_judas_call_o"] = w => w.F.Victim == Factions.Choir,
        ["ch4_judas_win"] = w => w.F.SetDown && w.F.Distance >= 3
    };

    /// <summary>The same for every sentence of the end card.</summary>
    static readonly Dictionary<string, Func<Won, bool>> SentenceIsTrue = new Dictionary<string, Func<Won, bool>>
    {
        ["Nobody answered the Marguerite."] = w => w.Has(Flags.StayedSilent),
        ["The Marguerite was warned. She has not called again."] = w => w.Has(Flags.GuildWarned),
        ["The forty off the Marguerite are still with you."] = w => w.Has(Flags.Answered) && !w.ChapelDark,
        ["You let her finish the song. They still sing it, very quietly."] = w => w.AwakeAtSong > 0 && w.Has("now_song"),
        ["The child on the third deck has not made a sound since."] = w => w.AwakeAtSong > 0 && w.Has("now_no_song"),
        ["The two thousand in the fore ward did not wake."] = w => w.F.DarkDecks.Contains("deck_fore_ward"), ["The three thousand in the aft ward did not wake."] = w => w.F.DarkDecks.Contains("deck_aft_ward"),
        ["Every sleeper lived."] = w => !w.WardDark, ["The forty off the Marguerite were in the chapel."] = w => w.ChapelDark && w.Has(Flags.Answered), ["Sixty of the watch were in the chapel."] = w => w.ChapelDark && !w.Has(Flags.Answered),
        ["The Guild had carried your words, once."] = w => w.F.Victim == Factions.Guild && w.Has(Flags.GuildWarned), ["You had saved thirty of them, once."] = w => w.F.Victim == Factions.Cinder && w.Has(Flags.CinderSaved),
        ["They had come to stand beside you, once."] = w => w.F.Victim == Factions.Choir && w.Has(Flags.RivalFaced), ["Somebody at a window waved, and you waved back."] = w => w.Seen.Contains(C4.WaveEvent) && w.Has("now_waved"),
        ["Roe has still not gone down to see her brother."] = w => w.End == EndingId.Judas && w.Has(Flags.Answered)
    };

    /// <summary>Things that may never be said together in one ending.</summary>
    static readonly (string, string)[] Clash =
    {
        ("Every sleeper lived.", "The two thousand in the fore ward did not wake."), ("Every sleeper lived.", "The three thousand in the aft ward did not wake."),
        ("The forty off the Marguerite are still with you.", "end_chapel"), ("The forty off the Marguerite are still with you.", "The forty off the Marguerite were in the chapel."),
        ("The forty off the Marguerite were in the chapel.", "Sixty of the watch were in the chapel."), ("The forty off the Marguerite were in the chapel.", "end_found"), ("Roe has still not gone down to see her brother.", "end_found"),
        ("Nobody answered the Marguerite.", "end_found"), ("Nobody answered the Marguerite.", "end_open"), ("The Marguerite was warned. She has not called again.", "end_twice"),
        ("You let her finish the song. They still sing it, very quietly.", "The child on the third deck has not made a sound since.")
    };

    public static void EndingWords(Suite suite)
    {
        suite.Test("by the end of Chapter 3 everybody knows what the endings speak of: the Marguerite, the list and the brother", () =>
        {
            int ended = 0;
            for (int number = 1; number <= 3; number++)
                for (uint i = 1; i <= 240; i++)
                {
                    var r = Record(number, i % 40 + 1, -1); r.Seed = i * 53; var g = Runs.Start(r); var told = new List<string>(); g.Spoke += l => told.Add(l.VoiceId);
                    new Player(i, i % 4 * 0.15f) { Wander = i % 3 * 0.2f }.Play(g); if (g.State.Outcome == Outcome.Lost) continue; ended++;
                    int One(params string[] f) => f.Count(g.State.Flags.Contains);
                    Suite.Eq(1, One(Flags.Answered, Flags.StayedSilent, Flags.GuildWarned), "the Marguerite's flags");
                    if (number == 1) True(One(Flags.MargueriteResolved) == 1, "Chapter 1 ended before the Marguerite's story did");
                    if (number == 2) True(told.Contains("ch2_words") == (One(Flags.GuildWarned) == 1) && told.Contains("ch2_key") == (One(Flags.StayedSilent) == 1), "Chapter 2 opened without the news of her");
                    if (number == 3) { Suite.Eq(1, One(Flags.NamesRead, Flags.ListKept, Flags.ListBurned), "the list's flags"); True(g.State.SeenEvents.Contains(C3.ListEvent) && g.State.SeenEvents.Contains(C3.NameEvent), $"left Chapter 3 on turn {g.State.Turn} without the list or the name"); }
                }
            True(ended > 400, "too few chapters ended: " + ended);
        });
        suite.Test("an ending says only what happened on the way to it, once, and never two things that clash", () =>
        {
            var kinds = new HashSet<string>(); var by = new SortedDictionary<string, HashSet<string>>(); var used = new HashSet<string>(); int wins = 0, played = 0, gapped = 0, idle = 0, apart = 0, four = 0, fewest = 9, most = 0, holders = 9;
            var bad = new SortedDictionary<string, int>(); var mixes = new HashSet<string>(); void Check(bool ok, string what) { if (!ok) bad[what] = bad.TryGetValue(what, out int n) ? n + 1 : 1; }
            foreach (var road in Roads())
                for (int core = 0; core < 4; core++)
                    for (int pass = 0; pass < (core == 1 ? 6 : 2); pass++)
                    foreach (string list in new[] { Flags.ListKept, Flags.NamesRead, Flags.ListBurned })
                    foreach (string radio in road.Flags.Contains(Flags.Answered) ? new[] { Flags.Answered } : new[] { Flags.StayedSilent, Flags.GuildWarned })
                    {
                        if (core == 2 && road.Flags.Contains(Flags.BrokerClosed)) continue;
                        var r = Json.Copy(road); r.Seed = (uint)++played; r.Core = Runs.Cores[core]; r.Flags.Add(r.Core); r.ChapterId = Runs.Chapters.First(c => c.Number == 4 && c.When.All.Contains(r.Core)).Id;
                        r.Flags.Remove(Flags.ListKept); r.Flags.Add(list);
                        if (radio == Flags.GuildWarned && r.Flags.Remove(Flags.StayedSilent)) r.Flags.Add(radio);
                        if (pass == 1) { r.Flags.Remove(Flags.ArrivedPoor); r.HasStores = false; }
                        var g = Runs.Start(r); var w = new Won(); bool chapel = false;
                        g.Spoke += l => w.Told.Add(l.VoiceId);
                        g.Changed += () => { if (w.AwakeAtSong < 0 && g.PendingEvent?.Id == C4.SongEvent) w.AwakeAtSong = g.State.Finale.Awake; };
                        g.Logged += t => { if (t.EndsWith(" quiet. It finds nothing.")) w.Held.Add(t.Substring(t.IndexOf(". ") + 2)); };
                        g.Changed += () => { if (!chapel && g.State.Finale.DarkDecks.Contains("deck_chapel")) { chapel = true; w.HoldSaidByThen = w.Told.Contains("ch4_apex_deck"); } };
                        // In the Apex the careful player always gives up a ward or the chapel. The later passes keep them, or choose among them, to see every mixture.
                        string[] rather = pass < 2 ? null : new[] { new[] { "workshops", "signals", "reactor" }, new[] { "workshops", "signals", "reactor", "chapel" }, new[] { "workshops", "signals", "reactor", "fore_ward" }, new[] { "workshops", "signals", "reactor", "aft_ward" } }[pass - 2];
                        new Player(r.Seed, pass == 1 ? 0.25f : 0f) { Wander = pass == 1 ? 0.15f : 0f, Unseen = rather == null ? null : k => k.StartsWith("dark:deck_") && rather.Contains(k.Substring(10)) }.Play(g);
                        var card = g.Ending;
                        if (g.State.Outcome == Outcome.Lost) { Check(card.Summary == "" && card.Lines.Count == 1 && card.Lines[0].VoiceId == "ch4_lost" && card.Text != "", "a loss that says more than it should"); continue; }
                        wins++; w.End = g.State.Ending; w.Flags = new HashSet<string>(g.State.Flags); w.F = g.State.Finale; w.Seen = new HashSet<string>(g.State.SeenEvents);
                        w.Lines = card.Lines.Select(l => l.VoiceId).ToList(); w.Film = FilmOf(w.End, w.Has);
                        w.Sentences = g.Chapter.SummaryLines.Where(l => g.Holds(l.When)).Select(l => l.Text).ToList(); Suite.Eq(string.Join(" ", w.Sentences), card.Summary, "the end card's text");
                        foreach (var id in w.Lines.Concat(w.Film).Distinct()) { used.Add(id); Check(LineIsTrue.TryGetValue(id, out var ok) && ok(w), $"{w.End}: {id}"); }
                        foreach (var s in w.Sentences) { used.Add(s); Check(SentenceIsTrue.TryGetValue(s, out var ok) && ok(w), $"{w.End}: {s}"); }
                        var all = w.Lines.Concat(w.Film).Concat(w.Sentences).ToHashSet();
                        foreach (var (a, b) in Clash) Check(!(all.Contains(a) && all.Contains(b)), $"{w.End}: \"{a}\" with \"{b}\"");
                        Check(w.Lines.Distinct().Count() == w.Lines.Count && w.Film.Distinct().Count() == w.Film.Count, w.End + ": the same line twice");
                        Suite.Eq(1, w.Lines.Count(l => l == "end_read" || l == "end_kept" || l == "end_burned"), "list lines");
                        Suite.Eq(w.End == EndingId.Judas && w.Has(Flags.Answered) ? 0 : 1, w.Lines.Count(l => l == "end_found" || l == "end_twice" || l == "end_open" || l == "end_chapel"), "brother lines");
                        // The card holds whatever a skipped film would have said of the ending itself. Nothing in the film that both share may differ.
                        foreach (var id in w.Film.Where(l => !l.StartsWith("film_"))) Check(w.Lines.Contains(id), $"{w.End}: the film says {id} and the card cannot");
                        if (w.End == EndingId.Apex) { Check(w.WardDark || w.ChapelDark, "an Apex nobody paid for"); Check(w.F.DarkDecks[0] != "deck_chapel", "the chapel went dark before she said hold"); mixes.Add($"{w.F.DarkDecks.Contains("deck_fore_ward")} {w.F.DarkDecks.Contains("deck_aft_ward")} {w.ChapelDark}"); fewest = Math.Min(fewest, w.Dark); most = Math.Max(most, w.Dark); }
                        if (w.End == EndingId.Broker) { holders = Math.Min(holders, w.Held.Count(h => !h.StartsWith("The Vesper"))); if (w.F.Gaps > 0) gapped++; if (w.F.Joined.Count == 4) four++; if (w.Has(Flags.Answered) && !w.Joined(Factions.Marguerite)) apart++; if (w.F.Joined.Any(p => !w.Held.Any(h => h.StartsWith(char.ToUpperInvariant(((LastChapter)g.Finale).People(p).Name[0]) + ((LastChapter)g.Finale).People(p).Name.Substring(1))))) idle++; }
                        string kind = string.Join("|", w.Lines) + "#" + string.Join("|", w.Film) + "#" + card.Summary; kinds.Add(kind);
                        if (!by.TryGetValue(w.End.ToString(), out var set)) by[w.End.ToString()] = set = new HashSet<string>(); set.Add(kind);
                    }
            suite.Print($"      {wins} endings won in {played} games, {kinds.Count} different things to hear and read: {string.Join(", ", by.Select(b => b.Key + " " + b.Value.Count))}");
            suite.Print($"      Apex: {fewest} to {most} decks dark. Broker: {gapped} wins with a gap, {four} with all four peoples, {idle} with a people that never held a point, never fewer than {holders} fleets besides the Vesper that did");
            suite.Print($"      Apex: {mixes.Count} of the 7 mixtures of wards and chapel. Broker: {apart} wins with the Marguerite answered but not in the mesh");
            True(bad.Count == 0, string.Join("; ", bad.Select(b => $"{b.Key} ({b.Value} times)")));
            var never = LineIsTrue.Keys.Concat(SentenceIsTrue.Keys).Where(k => !used.Contains(k)).ToList(); True(never.Count == 0, "never said by any ending: " + string.Join(", ", never));
        });
    }

    // ---- Nothing breaks --------------------------------------------------------

    /// <summary>What must be true in every state anybody can reach.</summary>
    static void Sound(GameStateManager g)
    {
        var s = g.State;
        True(s.Isotopes >= 0 && s.Alloy >= 0 && s.ActionsLeft >= 0 && s.Signature >= 0f && s.Signature <= 100f, $"stores {s.Isotopes}/{s.Alloy}, actions {s.ActionsLeft}, signature {s.Signature}");
        True(s.Refinery.Isotopes >= 0 && s.Refinery.Alloy >= 0 && s.Nodes.All(n => n.Remaining >= 0) && s.Finale.Suspicion >= 0f && s.Finale.Suspicion <= 100f, "a negative store");
        if (s.Outcome != Outcome.None) { True(g.AllOffers().All(o => o.Blocked != null), "an order is offered after the end"); True(g.Ending != null && g.Ending.Title != "" && g.Ending.Text != "", "no end card"); return; }
        True(g.Orders.Length > 0 && g.Orders.Length <= 90, "Roe's order: " + g.Orders);
        if (g.PendingEvent != null) True(g.Card.Choices.Any(c => c.Blocked == null), "no choice can be taken on " + g.PendingEvent.Id);
        else True(g.AllOffers().Any(o => o.Allowed), "no legal order");
    }

    public static Action<Suite> Random(int part) => suite => suite.Test($"random games, part {part + 1} of 2: no exception, no empty hand, no order offered and then refused, no loss without a warning", () =>
    {
        int games = 0, ended = 0;
        for (uint i = 0; games < 1000; i++)
        {
            var row = Rows[(i + part) % Rows.Length]; uint dice = Dice.Seed(i, "random", part + 1);
            // Half begin where a careful player would; the rest have anything at all behind them.
            var r = Record(row.number, i % 12 + 1, row.core); r.Seed = i * 31 + (uint)part;
            if (row.number > 1 && i % 2 == 0) { r.Isotopes = Dice.Below(ref dice, 20); r.Alloy = Dice.Below(ref dice, 20); if (Dice.Below(ref dice, 2) == 0) r.Flags.Add(Flags.ArrivedPoor); }
            var g = Runs.Start(r); g.Begin(); games++;
            for (int step = 0; g.State.Outcome == Outcome.None; step++)
            {
                True(step < 2000, "a chapter that never ends"); Sound(g);
                string at = $"{g.Chapter.Id}, seed {r.Seed}, turn {g.State.Turn}: ";
                if (g.PendingEvent != null)
                {
                    int n = Dice.Below(ref dice, g.PendingEvent.Choices.Count); var view = g.Card.Choices[n];
                    True(g.Choose(n) == (view.Blocked == null), at + "a choice was shown one way and taken another: " + view.Label);
                    True(g.State.Outcome != Outcome.Lost || view.Deadly, at + "lost by a choice without a warning: " + view.Label);
                    continue;
                }
                var all = g.AllOffers().ToList();
                if (Dice.Below(ref dice, 6) == 0) { var shut = all.Where(x => !x.Allowed).ToList(); if (shut.Count > 0) { var no = shut[Dice.Below(ref dice, shut.Count)]; string was = Json.Of(g.State); True(!g.Do(no) && Json.Of(g.State) == was, at + "a blocked order went through: " + no); } }
                var can = all.Where(x => x.Allowed && x.Id != "end").ToList();
                var o = can.Count == 0 || Dice.Below(ref dice, 5) == 0 ? all.First(x => x.Id == "end") : can[Dice.Below(ref dice, can.Count)];
                bool chance = g.Walk != null && g.Walk.ChanceOf(g.State.LocationId) != Chance.None, sure = o.Id == "end" && g.EndTurnDeadly;
                True(g.Do(o), at + "offered and refused: " + o);
                if (g.State.Outcome == Outcome.Lost) True(o.Deadly || chance, at + $"lost without a warning by {o}, signature {g.State.Signature}");
                else True(!sure, at + "the screen said this would lose the ship, and it did not");
            }
            Sound(g); ended++;
        }
        suite.Print($"      {games} games, {ended} finished");
    });

    public static void Saving(Suite suite)
    {
        suite.Test("saving and loading at every step gives the same rest of the game, in every chapter and ending", () =>
        {
            int saves = 0;
            foreach (var row in Rows)
                for (uint seed = 1; seed <= 3; seed++)
                {
                    var r = Record(row.number, seed, row.core); r.Seed = seed + 70;
                    var c = Campaign.Load(Runs.Chapters, new SaveGame { Version = 3, Record = r }); c.Game.Begin();
                    var steps = new List<string>(); var files = new List<string> { Json.Of(c.Save()) }; var p = new Player(seed, Player.Ordinary);
                    p.OnChoice = (e, i) => steps.Add("#" + i); p.OnOrder = (g, o) => { if (!o.StartsWith("answer: ")) steps.Add(o); };
                    while (c.Game.State.Outcome == Outcome.None) { p.Step(c.Game); files.Add(Json.Of(c.Save())); }
                    for (int k = 0; k < steps.Count; k++)
                    {
                        var again = Campaign.Load(Runs.Chapters, Json.To<SaveGame>(files[k])); again.Game.Begin(); saves++;
                        // Every save is checked one step on, and every fifth to the very end.
                        int until = k % 5 == 0 ? steps.Count : k + 1;
                        for (int j = k; j < until; j++) True(Give(again.Game, steps[j]), $"{row.name}: refused after loading: {steps[j]}");
                        Suite.Eq(files[until], Json.Of(again.Save()), $"{row.name}, seed {seed}, saved at step {k}");
                    }
                }
            suite.Print($"      {saves} saves loaded");
        });
        suite.Test("the same seed and the same orders give the same game, and another seed does not", () =>
        {
            foreach (var row in Rows)
            {
                string Go(uint seed) { var r = Record(row.number, 2, row.core); r.Seed = seed; var g = Runs.Start(r); new Player(9, Player.Ordinary).Play(g); return Json.Of(g.State); }
                Suite.Eq(Go(5), Go(5), row.name);
                if (row.number > 1 && row.core != 0 && row.core != 1 && row.core != 3) True(Enumerable.Range(6, 6).Any(s => Go((uint)s) != Go(5)), row.name + " is the same with every seed");
            }
        });
        suite.Test("a version 2 save, a damaged save and no save are refused with a reason", () =>
        {
            var old = Json.To<SaveGame>("{\"Version\":2,\"Turn\":4,\"Isotopes\":9}");
            True(Campaign.Load(Runs.Chapters, old) == null && Campaign.WhyNotLoad(Runs.Chapters, old).Contains("older"), "version 2");
            True(Campaign.Load(Runs.Chapters, null) == null && Campaign.WhyNotLoad(Runs.Chapters, null) != null, "none");
            True(Campaign.WhyNotLoad(Runs.Chapters, new SaveGame { Version = 3, Record = new CampaignRecord { ChapterId = "chapter_9" } }) != null, "damaged");
            Suite.Eq(0, Json.To<SaveGame>("{}").Version, "a file with no version");
        });
        suite.Test("a lost chapter starts again from its checkpoint, and earlier chapters stand", () =>
        {
            var r = Record(3, 4, -1); string before = Json.Of(r);
            var c = Campaign.Load(Runs.Chapters, new SaveGame { Version = 3, Record = r }); c.Game.Begin();
            string start = Json.Of(new { c.Game.State.Isotopes, c.Game.State.Alloy, c.Game.State.Trust, c.Game.State.Modules });
            for (uint i = 0; c.Game.State.Outcome != Outcome.Lost; i++) { if (c.Game.State.Outcome != Outcome.None) c = Campaign.Load(Runs.Chapters, new SaveGame { Version = 3, Record = Json.To<CampaignRecord>(before) }); new Player(i, 1f).Play(c.Game); }
            True(!c.Continue() && c.Retry(), "retry"); c.Game.Begin();
            Suite.Eq(1, c.Game.State.Turn, "turn"); Suite.Eq(start, Json.Of(new { c.Game.State.Isotopes, c.Game.State.Alloy, c.Game.State.Trust, c.Game.State.Modules }), "stores");
            c.Record.Attempt = 1; Suite.Eq(before, Json.Of(c.Record), "the record");
        });
        suite.Test("a game closed on its end card opens there again, and goes on or tries again from it", () =>
        {
            var found = new HashSet<Outcome>();
            foreach (var row in Rows.Where(r => r.number < 4))
                for (uint seed = 1; seed <= 12; seed++)
                {
                    var c = Campaign.Load(Runs.Chapters, new SaveGame { Version = 3, Record = Record(row.number, seed, row.core) }); c.Game.Begin();
                    new Player(seed, seed % 3 == 0 ? 0f : seed % 3 == 1 ? Player.Ordinary : 1f).Play(c.Game);
                    var o = c.Game.State.Outcome; found.Add(o); string file = Json.Of(c.Save());
                    var again = Campaign.Load(Runs.Chapters, Json.To<SaveGame>(file)); again.Game.Begin();
                    Suite.Eq(file, Json.Of(again.Save()), $"{row.name}, {o}"); Suite.Eq(c.Game.Ending.Title + c.Game.Ending.Text, again.Game.Ending.Title + again.Game.Ending.Text, "the end card");
                    bool lost = o == Outcome.Lost; True(lost ? !again.Continue() && again.Retry() : !again.Retry() && again.Continue(), $"{row.name}, {o}: cannot go on");
                    True(lost ? c.Retry() : c.Continue(), "the game left open"); Suite.Eq(Json.Of(c.Save()), Json.Of(again.Save()), $"{row.name}, {o}: a different game follows");
                }
            True(found.SetEquals(new[] { Outcome.Crossed, Outcome.CrossedPoor, Outcome.Lost }), "not every end was met: " + string.Join(", ", found));
        });
        suite.Test("an ending writes the voyage, and a later campaign finds the ship", () =>
        {
            var c = Campaign.Load(Runs.Chapters, new SaveGame { Version = 3, Record = Record(4, 1, 3) });
            for (uint i = 0; c.Game.State.Outcome != Outcome.Ending && i < 20; i++) { new Player(i, 0f).Play(c.Game); c.Retry(); }
            var v = c.Voyage; True(v != null && v.Path == "The Judas" && v.Year == 2308 && v.Fate != "" && v.LastChoices.Count == 3, "voyage");
            var next = new Campaign(Runs.Chapters, 3, Json.Copy(v)); next.Game.Begin();
            var ark = next.Game.Nodes.First(n => n.Type == SectorType.SilentArk); True(next.Game.IsPresent(ark.Id), "the ship is not there");
            next.Game.Scan(ark.Id); for (int i = 0; i < 40 && (next.Game.PendingEvent == null || !next.Game.Card.Note.Contains(v.LastChoices[2])); i++) { if (next.Game.PendingEvent != null) next.Game.Choose(Enumerable.Range(0, 9).First(k => next.Game.WhyNotChoose(k) == null)); else next.Game.EndTurn(); True(next.Game.State.Outcome == Outcome.None, "the log was never found"); }
            True(!new Campaign(Runs.Chapters, 3).Game.IsPresent(ark.Id), "a first run has no other ship");
        });
        suite.Test("everything saved, and everything in a chapter, is plain data that Unity can store", () =>
        {
            var done = new HashSet<Type>();
            void Check(Type t, string at)
            {
                if (t.IsPrimitive || t.IsEnum || t == typeof(string) || !done.Add(t)) return;
                if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(List<>)) { var inner = t.GetGenericArguments()[0]; True(!inner.IsGenericType, at + " is a list of lists"); Check(inner, at); return; }
                True(t.IsDefined(typeof(SerializableAttribute), false), $"{at}: {t.Name} is not [Serializable]"); True(!t.IsAbstract, at + " is abstract");
                True(t.GetFields(BindingFlags.Instance | BindingFlags.NonPublic).Length == 0, $"{t.Name} hides a field");
                foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public)) { True(!f.IsInitOnly, $"{t.Name}.{f.Name} is read only"); Check(f.FieldType, $"{t.Name}.{f.Name}"); }
            }
            Check(typeof(SaveGame), "save"); Check(typeof(ChapterDefinition), "chapter"); Check(typeof(PastVoyage), "voyage");
            foreach (var d in Runs.Chapters) Suite.Eq(Json.Of(d), Json.Of(Json.Copy(d)), d.Id);
        });
    }
    static bool Give(GameStateManager g, string step)
    {
        if (step[0] == '#') return g.Choose(int.Parse(step.Substring(1)));
        int at = step.IndexOf(' '); return at < 0 ? g.Do(step) : g.Do(step.Substring(0, at), step.Substring(at + 1));
    }

    // ---- The players -----------------------------------------------------------

    public static Action<Suite> Players(int number) => suite => suite.Test(number == 4 ? "the careful, the ordinary and the careless player in each ending" : "the same three players in Chapter " + number, () =>
    {
        const int games = 80; var bad = new List<string>();
        foreach (var row in Rows.Where(r => r.number == number))
        {
            var records = Enumerable.Range(1, number == 4 ? 20 : 40).Select(s => Runs.RecordFor(number, (uint)s, row.core)).ToList();
            var rate = new[] { 0f, Player.Ordinary, 1f }.Select(slip => { float w = Runs.Rate(number, row.core, slip, games, out int full, null, records); return (won: w, full: 100f * full / games); }).ToArray();
            suite.Print($"      {row.name,-15} careful {rate[0].won,3:F0}% ({rate[0].full,3:F0}% full)   ordinary {rate[1].won,3:F0}% ({rate[1].full,3:F0}% full)   careless {rate[2].won,3:F0}% ({rate[2].full,3:F0}% full)");
            if (rate[0].won < 85f) bad.Add(row.name + ": careful"); if (rate[1].won < 55f || rate[1].won > 80f) bad.Add(row.name + ": ordinary"); if (rate[2].won >= 35f) bad.Add(row.name + ": careless");
        }
        True(bad.Count == 0, "outside the range: " + string.Join(", ", bad));
    });

    public static void Lazy(Suite suite)
    {
        suite.Test("no last chapter is won by giving the same order over and over, or by doing nothing", () =>
        {
            foreach (var row in Rows.Where(r => r.number == 4))
            {
                var ids = Runs.Start(Record(4, 1, row.core)); ids.Begin(); int most = 0; string which = "";
                foreach (var order in "end wake hush muffle stop light mend stoke call fire scrap ask send open visit creep hurry set slip run answer".Split(' '))
                {
                    int won = 0;
                    for (uint i = 0; i < 20; i++)
                    {
                        var r = Record(4, i % 10 + 1, row.core); r.Seed = i + 400; var g = Runs.Start(r); g.Begin();
                        // One order is given for as long as it can be; any other only when it is the only thing left to do.
                        while (g.State.Outcome == Outcome.None)
                        {
                            if (g.PendingEvent != null) { g.Choose(Enumerable.Range(0, 9).First(k => g.WhyNotChoose(k) == null)); continue; }
                            var o = g.AllOffers().FirstOrDefault(x => x.Id == order && x.Allowed) ?? g.AllOffers().First(x => x.Id == "end"); g.Do(o);
                        }
                        if (g.State.Outcome == Outcome.Ending) won++;
                    }
                    if (won > most) { most = won; which = order; }
                }
                True(most == 0, $"{row.name} is won {most} times in 20 by only ever pressing {which}");
            }
        });
        suite.Test("doing nothing in Chapters 2 and 3 never brings a full crossing, and mostly loses or arrives poor", () =>
        {
            foreach (int n in new[] { 2, 3 }) for (uint i = 0; i < 20; i++)
            {
                var r = Record(n, i % 10 + 1, -1); r.Seed = i; var g = Runs.Start(r); g.Begin();
                while (g.State.Outcome == Outcome.None) if (g.PendingEvent != null) g.Choose(Enumerable.Range(0, 9).Last(k => k < g.PendingEvent.Choices.Count && g.WhyNotChoose(k) == null)); else g.EndTurn();
                True(g.State.Outcome != Outcome.Crossed, "Chapter " + n + " crossed itself");
            }
        });
    }

    // ---- What the screen is told -----------------------------------------------

    public static void Screen(Suite suite)
    {
        suite.Test("the screen is told the truth: forecasts, the probe's next place, the shadow, prices and goals", () =>
        {
            int walks = 0;
            foreach (var row in Rows)
                for (uint seed = 1; seed <= 8; seed++)
                {
                    var r = Record(row.number, seed, row.core); r.Seed = seed + 500; var g = Runs.Start(r); g.Begin(); var p = new Player(seed, 0.5f);
                    while (g.State.Outcome == Outcome.None)
                    {
                        var s = g.State; int turn = s.Turn; float then = s.Signature + g.EndTurnForecast; string shadow = g.Shadow?.NextPlace;
                        var next = g.Walk?.Next.ToList(); var offers = g.PendingEvent == null ? g.AllOffers().ToList() : null; string lured = s.Walk.LuredTo;
                        if (g.Finale != null) True(g.Finale.Goal.Length > 20 && g.Finale.Goal.TrimEnd('.').IndexOf(". ") < 0 && g.Finale.Progress >= 0f && g.Finale.Progress <= 1f && g.Finale.ProgressText != "", "goal or progress: " + g.Finale.Goal + g.Finale.Progress);
                        if (g.Finale is BrokerChapter b && offers != null)
                            foreach (var who in b.PeoplesHere.Where(x => !b.HasJoined(x.Faction))) True(b.PriceOf(who.Faction) != null && offers.Any(o => o.Id == "ask" && o.Target == who.Faction), "no price for " + who.Name);
                        float? cooled = null; if (offers != null) { var copy = new GameStateManager(g.Chapter, Player.Copy(s)); copy.SweepChanged += x => cooled ??= copy.State.Signature; copy.EndTurn(); cooled ??= copy.State.Signature; }
                        p.Step(g);
                        if (g.State.Turn == turn || g.State.Outcome != Outcome.None) continue;
                        if (g.Shadow != null) Suite.Eq(shadow, g.Shadow.Place, "shadow");
                        if (g.Walk != null && g.Walk.Place != "" && next != null && next.Count > 0)
                        {
                            walks++; var hit = next.FirstOrDefault(n => n.NodeId == g.Walk.Place);
                            True(hit.NodeId != null && hit.Chance != Chance.None, $"{row.name}, turn {turn}: it went to {g.Walk.Place}, which was never shown");
                        }
                        else if (g.Walk != null && g.Walk.Place != "" ) True(false, $"turn {turn}: it came to {g.Walk.Place} unannounced");
                        if (g.State.Sweep != SweepPhase.Active && g.Finale == null) True(Math.Abs(g.State.Signature - then) < 0.01f || g.State.Signature <= then, $"{row.name}, turn {turn}: End Turn promised {then}, gave {g.State.Signature}");
                    }
                }
            True(walks > 20, "the probe hardly walked");
        });
        suite.Test("the Ghost's hum does what its card says, and never brings a probe without a turn to answer it", () =>
        {
            for (int hum = 0; hum <= 3; hum++) for (int pick = 0; pick < 2; pick++)
            {
                var g = Runs.Start(Record(4, 1, 0)); g.State.PendingEventId = C4.NoteEvent; g.State.Finale.Hum = hum;
                True(g.Card.Choices[0].Label == "Cut it" && g.Choose(pick), "the card");
                var ghost = (GhostChapter)g.Finale; Suite.Eq(pick == 0 ? 0 : Math.Min(hum + 2, ghost.HumLimit - 1), ghost.Hum, $"hum {hum}, choice {pick}");
            }
        });
        suite.Test("in the last chapters the End Turn warning is right both ways, and the Judas shows the suspicion it will bring", () =>
        {
            int warned = 0, judas = 0;
            for (uint i = 0; i < 1600; i++)
            {
                // Mostly the Judas: what they notice depends on how far the hull cools as the turn ends.
                int core = i % 4 == 0 ? (int)(i / 4 % 4) : 3; uint dice = Dice.Seed(i, "warned", 1);
                var r = Record(4, i % 12 + 1, core); r.Seed = i * 31 + 1; if (i % 2 == 0) r.Flags.Add(Flags.ArrivedPoor);
                var g = Runs.Start(r); g.Begin();
                while (g.State.Outcome == Outcome.None)
                {
                    if (g.PendingEvent != null) { g.Choose(Dice.Below(ref dice, g.PendingEvent.Choices.Count)); continue; }
                    string at = $"{g.Chapter.Id}, game {i}, turn {g.State.Turn}: ";
                    var copy = new GameStateManager(g.Chapter, Player.Copy(g.State)); copy.EndTurn();
                    True(g.EndTurnDeadly == (copy.State.Outcome == Outcome.Lost), at + (g.EndTurnDeadly ? "warned of a loss that does not come" : "lost without a warning"));
                    if (g.EndTurnDeadly) warned++;
                    if (g.Finale is JudasChapter j && copy.State.Finale.Suspicion < 100f)
                    {
                        judas++; float rise = copy.State.Finale.Suspicion - g.State.Finale.Suspicion;
                        True(Math.Abs(j.SuspicionForecast - rise) < 0.01f, at + $"promised suspicion {j.SuspicionForecast}, gave {rise}");
                    }
                    var can = g.AllOffers().Where(x => x.Allowed && x.Id != "end").ToList();
                    if (can.Count == 0 || Dice.Below(ref dice, 5) == 0) g.EndTurn(); else g.Do(can[Dice.Below(ref dice, can.Count)]);
                }
            }
            True(warned > 200 && judas > 2000, $"only {warned} warnings and {judas} Judas turns were tried");
        });
        suite.Test("an order does exactly what its line says to the signature and the stores", () =>
        {
            foreach (var row in Rows)
                for (uint seed = 1; seed <= 4; seed++)
                {
                    var r = Record(row.number, seed, row.core); r.Seed = seed + 900; var g = Runs.Start(r); g.Begin(); var p = new Player(seed, 0.4f);
                    while (g.State.Outcome == Outcome.None)
                    {
                        if (g.PendingEvent == null)
                            foreach (var o in g.AllOffers().Where(o => o.Allowed && o.Id != "end"))
                            {
                                var copy = new GameStateManager(g.Chapter, Player.Copy(g.State)); copy.Do(o); var a = g.State; var z = copy.State;
                                foreach (var (name, before, after) in new[] { ("isotopes", a.Isotopes, z.Isotopes), ("alloy", a.Alloy, z.Alloy) })
                                    if (after != before && z.PendingEventId == "" ) True(o.Hint.Contains(Math.Abs(after - before).ToString()), $"{row.name}: {o} changes {name} by {after - before}, and says \"{o.Hint}\"");
                                if (a.ActionsLeft != z.ActionsLeft != o.UsesAction) True(false, $"{row.name}: {o} uses an action: {!o.UsesAction}");
                            }
                        p.Step(g);
                    }
                }
        });
    }

    // ---- Words -----------------------------------------------------------------

    static readonly string[] Banned = { "hunter", "aliens", "enemy", "ized", "izing", " color", "center", "gray", "right choice", "wrong", "guilt", "warship", "missile", "torpedo", "weapon they", "quantum", "nanite", "ai ", "!!", "...", "\u2014" };

    public static void Words(Suite suite)
    {
        suite.Test("cards, choices and hints fit a phone", () =>
        {
            var long_ = new List<string>();
            foreach (var d in Runs.Chapters.Where(c => c.Number > 1))
                foreach (var e in d.Events)
                {
                    int lines = e.Lines.Sum(l => l.Text.Length), note = e.Note.Length + e.Notes.Select(n => n.Text.Length).DefaultIfEmpty(0).Max();
                    // The words are fixed by the script; what I add under them is not.
                    if (note >= 260 || lines < 200 && lines + note >= 260 && e.Lines.Count < 2) long_.Add($"{e.Id}: {lines}+{note}");
                    foreach (var c in e.Choices)
                    {
                        if (c.Label.Length >= 34) long_.Add("label " + c.Label);
                        string hint = c.Detail.Replace("{alloy}", "−46").Replace("{noise}", "+24").Replace("{isotopes}", "−4");
                        if (hint.Length >= 60) long_.Add($"hint {hint.Length} {hint}");
                        if (c.NeedsText.Length >= 60) long_.Add("reason " + c.NeedsText);
                    }
                }
            True(long_.Count == 0, string.Join(" | ", long_));
        });
        suite.Test("every choice states its cost, and every card has a choice that costs no stores", () =>
        {
            foreach (var d in Runs.Chapters.Where(c => c.Number > 1))
                foreach (var e in d.Events)
                {
                    foreach (var c in e.Choices)
                    {
                        string at = $"{e.Id}, {c.Label}: \"{c.Detail}\"";
                        if (c.AlloyDelta < 0) True(c.Detail.Contains("{alloy}"), "alloy: " + at);
                        if (c.AlloyDelta > 0) True(c.Detail.Contains(c.AlloyDelta.ToString()), "alloy: " + at);
                        if (c.TakesAllAlloy) True(c.Detail.Contains("All your alloy"), "all alloy: " + at);
                        if (c.IsotopeDelta != 0) True(c.Detail.Contains("{isotopes}"), "isotopes: " + at);
                        if (c.NoiseDelta != 0f && c.Result != ChoiceResult.Cross) True(c.Detail.Contains("{noise}"), "noise: " + at);
                        if (c.NextTurnActionDelta != 0) True(c.Detail.ToLowerInvariant().Contains("action"), "actions: " + at);
                    }
                    True(e.Choices.Any(c => c.IsotopeDelta >= 0 && c.AlloyDelta >= 0 && c.Needs.None.Count + c.Needs.All.Count == 0), e.Id + " may leave a poor player nothing to choose");
                }
        });
        suite.Test("every spoken line is the script's, and none is unused", () =>
        {
            var script = Files.VoiceLines();
            foreach (var id in Script.Ids) { var l = Script.Say(id); True(script.TryGetValue(id, out var want), "no such line " + id); Suite.Eq(want.speaker, l.Speaker, id); Suite.Eq(want.text, l.Text, id); }
            Suite.Eq(script.Count, Script.Ids.Count(), "lines in the script");
        });
        suite.Test("text written for the game keeps the story bible's rules", () =>
        {
            var text = new List<(string at, string text)>();
            void Gather(object o, string at)
            {
                if (o is LineDef l && l.VoiceId != "") return;
                foreach (var f in o.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
                {
                    var v = f.GetValue(o); string here = at + "." + f.Name;
                    if (v is string s) { if (s.Contains(' ')) text.Add((here, s)); }
                    else if (v is System.Collections.IEnumerable list) foreach (var x in list) { if (x is string t) { if (t.Contains(' ')) text.Add((here, t)); } else if (x != null && !x.GetType().IsPrimitive) Gather(x, here); }
                    else if (v != null && v.GetType().Namespace == "Aetherdrift.Core" && !v.GetType().IsEnum) Gather(v, here);
                }
            }
            foreach (var d in Runs.Chapters) Gather(d, d.Id);
            var said = new HashSet<string>();
            foreach (var row in Rows) for (uint seed = 1; seed <= 6; seed++)
            {
                var r = Record(row.number, seed, row.core); var g = Runs.Start(r); g.Logged += t => said.Add(t); var p = new Player(seed, 0.4f) { Wander = 0.3f };
                p.OnOrder = (x, o) => { said.Add(x.Orders); foreach (var y in x.AllOffers()) { said.Add(y.Label); said.Add(y.Hint); if (y.Blocked != null) said.Add(y.Blocked); if (y.Hint.Length >= 80 && y.Id != "refit") True(false, "a long hint: " + y.Hint); if (y.Label.Length >= 34) True(false, "a long label: " + y.Label); } };
                p.Play(g);
            }
            foreach (var (at, t) in text.Concat(said.Select(t => ("played", t))))
            {
                string low = " " + t.ToLowerInvariant() + " ";
                foreach (var bad in Banned) True(!low.Contains(bad), $"\"{bad}\" at {at}: {t}");
                True(!t.Contains("  ") && !t.Contains("{") || at != "played", $"unfinished text at {at}: {t}");
            }
        });
    }
}
