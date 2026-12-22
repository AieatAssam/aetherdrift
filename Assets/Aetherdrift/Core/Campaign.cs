using System;
using System.Collections.Generic;
using System.Linq;

namespace Aetherdrift.Core
{
    /// <summary>
    /// The whole game: an ordered list of chapters, what the player has done, and the chapter being played.
    /// The screen holds one of these, listens to ChapterStarted, attaches to Game and calls Game.Begin().
    /// </summary>
    public sealed class Campaign
    {
        readonly List<ChapterDefinition> chapters;

        public IReadOnlyList<ChapterDefinition> Chapters => chapters;
        /// <summary>What the player had done when this chapter began: the checkpoint.</summary>
        public CampaignRecord Record { get; private set; }
        public GameStateManager Game { get; private set; }
        /// <summary>The finished run to write to the device, once an ending is reached; null before.</summary>
        public PastVoyage Voyage => Game.State.Outcome != Outcome.Ending ? null : new PastVoyage
        {
            ShipName = Record.ShipName, Path = PathName(Game.State.Ending), Year = 2308, Fate = FateOf(Game.State.Ending),
            LastChoices = Game.State.Choices.Skip(Math.Max(0, Game.State.Choices.Count - 3)).ToList()
        };

        /// <summary>A new Game is ready: attach to its events, then call its Begin().</summary>
        public event Action<GameStateManager> ChapterStarted;

        /// <summary>A new campaign. Pass the last finished run on this device, if there is one, and its ship may be found.</summary>
        public Campaign(IEnumerable<ChapterDefinition> chapters, uint seed, PastVoyage other = null)
        {
            this.chapters = chapters.ToList();
            Record = new CampaignRecord { Seed = seed, ChapterId = this.chapters[0].Id, Other = other ?? new PastVoyage() };
            if (Record.Other.Exists) Record.Flags.Add(Flags.OtherArk);
            Game = new GameStateManager(this.chapters[0], null, Record);
        }

        Campaign(List<ChapterDefinition> chapters, SaveGame save)
        {
            this.chapters = chapters;
            Record = save.Record;
            Game = new GameStateManager(chapters.First(c => c.Id == Record.ChapterId), save.Current, Record);
        }

        // ---- Saving --------------------------------------------------------

        /// <summary>Null if a save can be used, else why not in one plain sentence. Offer a new game when it cannot.</summary>
        public static string WhyNotLoad(IEnumerable<ChapterDefinition> chapters, SaveGame save)
        {
            if (save == null) return "There is no saved game.";
            if (save.Version != SaveGame.CurrentVersion) return "This save is from an older version of the game.";
            if (save.Record == null || save.Record.Flags == null || save.Record.Trust == null || save.Record.Modules == null || save.Record.Choices == null
                || chapters.All(c => c.Id != save.Record.ChapterId)) return "This save is damaged.";
            return null;
        }

        /// <summary>Resumes a save, or returns null if WhyNotLoad gives a reason. A chapter that no longer matches starts again from its checkpoint.</summary>
        public static Campaign Load(IEnumerable<ChapterDefinition> chapters, SaveGame save)
        {
            var list = chapters.ToList();
            return WhyNotLoad(list, save) == null ? new Campaign(list, save) : null;
        }

        /// <summary>The save file as it stands. Write it out at once: it shares the running game's lists.</summary>
        public SaveGame Save() => new SaveGame { Version = SaveGame.CurrentVersion, Record = Record, Current = Game.State };

        // ---- From chapter to chapter ---------------------------------------

        /// <summary>The chapter that would follow this one, or null.</summary>
        public ChapterDefinition NextChapter => chapters.FirstOrDefault(c => c.Number == Game.Chapter.Number + 1 && Game.Holds(c.When));

        /// <summary>After a crossing: carries everything over and starts the next chapter.</summary>
        public bool Continue()
        {
            var s = Game.State; var next = NextChapter;
            if (s.Outcome != Outcome.Crossed && s.Outcome != Outcome.CrossedPoor || next == null) return false;
            var flags = s.Flags.Where(f => !Flags.IsLocal(f)).ToList();
            if (s.Outcome == Outcome.CrossedPoor) flags.Add(Flags.ArrivedPoor);
            Record = new CampaignRecord
            {
                ShipName = Record.ShipName, Seed = Record.Seed, Other = Record.Other, ChapterId = next.Id, HasStores = true,
                Isotopes = s.Isotopes, Alloy = s.Alloy, Flags = flags, Modules = new List<string>(s.Modules), Choices = new List<string>(s.Choices),
                Trust = s.Trust.Select(t => new FactionTrust { Faction = t.Faction, Trust = t.Trust }).ToList(),
                Path = flags.FirstOrDefault(f => f.StartsWith("path_", StringComparison.Ordinal)) ?? "",
                Core = flags.FirstOrDefault(f => f.StartsWith("core_", StringComparison.Ordinal) && f != Flags.CoreRough) ?? ""
            };
            Start(next);
            return true;
        }

        /// <summary>After a loss: starts the chapter again from its checkpoint. Earlier chapters stand.</summary>
        public bool Retry()
        {
            if (Game.State.Outcome != Outcome.Lost) return false;
            Record.Attempt++;
            Start(Game.Chapter);
            return true;
        }

        void Start(ChapterDefinition chapter)
        {
            Game = new GameStateManager(chapter, null, Record);
            ChapterStarted?.Invoke(Game);
        }

        static string PathName(EndingId e) => e switch { EndingId.Ghost => "The Ghost", EndingId.Apex => "The Apex", EndingId.Broker => "The Broker", EndingId.Judas => "The Judas", _ => "" };

        static string FateOf(EndingId e) => e switch
        {
            EndingId.Ghost => "Nobody heard from her again", EndingId.Apex => "She lit the Lantern a second time", EndingId.Broker => "She kept other people's secrets",
            EndingId.Judas => "She left somebody else to be found", _ => ""
        };
    }
}
