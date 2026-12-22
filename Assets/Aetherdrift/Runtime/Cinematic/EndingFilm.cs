using System;
using System.Collections.Generic;
using Aetherdrift.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aetherdrift.Cinematic
{
    /// <summary>What the player did, as far as an ending film shows it.</summary>
    [Serializable]
    public struct EndingFacts
    {
        public bool NamesRead, ListKept, ListBurned;
        public bool Answered, StayedSilent, GuildWarned;
        /// <summary>Which decks went dark in the Apex, one bit for each band of the hull. See Decks.</summary>
        public int Dark;
        /// <summary>The six decks from bow to stern: the one place that says which band of the model each of them is.</summary>
        public static readonly string[] Decks = { "dark_deck_fore_ward", "dark_deck_signals", "dark_deck_chapel", "dark_deck_workshops", "dark_deck_aft_ward", "dark_deck_reactor" };
        public const int Chapel = 2;
        public bool DeckDark(int band) => (Dark & 1 << band) != 0;
        public bool ChapelDark => DeckDark(Chapel);
        public bool Guild, Cinder, Choir, Marguerite;
        /// <summary>guild, cinder or choir. Used by the Judas only.</summary>
        public string Betrayed;

        /// <summary>Reads the story flags by name: EndingFacts.From(flag => state.Flags.Contains(flag)).</summary>
        public static EndingFacts From(Func<string, bool> flag) => new EndingFacts
        {
            NamesRead = flag("names_read"), ListKept = flag("list_kept"), ListBurned = flag("list_burned"),
            Answered = flag("answered"), StayedSilent = flag("stayed_silent"), GuildWarned = flag("guild_warned"), Dark = DarkOnes(flag),
            Guild = flag("mesh_guild"), Cinder = flag("mesh_cinder"), Choir = flag("mesh_choir"), Marguerite = flag("mesh_marguerite"),
            Betrayed = flag("betrayed_cinder") ? "cinder" : flag("betrayed_choir") ? "choir" : "guild"
        };

        static int DarkOnes(Func<string, bool> flag) { int d = 0; for (int i = 0; i < Decks.Length; i++) if (flag(Decks[i])) d |= 1 << i; return d; }

        public string ListLine => NamesRead ? "end_read" : ListKept ? "end_kept" : ListBurned ? "end_burned" : "";
        /// <summary>The sentence about Roe's brother that belongs to this voyage, or "".</summary>
        public string BrotherLine(EndingId ending) => Answered ? ending == EndingId.Judas ? "" : ending == EndingId.Apex && ChapelDark ? "end_chapel" : "end_found" : StayedSilent ? "end_twice" : GuildWarned ? "end_open" : "";

        /// <summary>The fleets that speak in the Broker by their place on the line, far to near: t, d, o or i, and - for a place nobody took. All four: the Choir joins without a line of its own.</summary>
        public string Places
        {
            get
            {
                string s = (Guild ? "t" : "") + (Cinder ? "d" : "") + (Choir ? "o" : "") + (Marguerite ? "i" : "");
                return s.Length >= 4 ? "tdi" : s.Length == 3 ? s : s.Length == 2 ? $"{s[0]}-{s[1]}" : s.Length == 1 ? "--" + s : "---";
            }
        }

        /// <summary>Is the Marguerite tied to our side in this shot?</summary>
        public bool Docked(EndingId ending, int shot) => Answered && (ending == EndingId.Ghost || ending == EndingId.Apex);
        /// <summary>Lines this voyage must not hear, by id. Every line and its subtitle can be silenced here.</summary>
        public string[] Unsaid;
        public bool Hears(string id) => Unsaid == null || Array.IndexOf(Unsaid, id) < 0;
    }

    /// <summary>
    /// The one door to the ending films. Play loads the film's own scene; when it is over, or skipped, the screen stays black
    /// under the HUD and done runs. Release brings the film's own closing picture up out of that black, to stand behind the end card; Clear takes it away. Heard tells the end card which lines were already spoken.
    /// </summary>
    public static class EndingFilm
    {
        public static EndingId Playing { get; private set; }
        public static EndingFacts Facts { get; private set; }
        public static bool Skipped { get; private set; }
        public static readonly HashSet<string> Heard = new HashSet<string>();
        static Action done; static EndingBlack black;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Playing = EndingId.None; done = null; black = null; Heard.Clear(); Skipped = false; }

        public static string SceneOf(EndingId ending) => "Ending" + ending;
        public static string CueOf(EndingId ending) => "ending_" + ending.ToString().ToLowerInvariant();

        /// <summary>False when the film is not in this build; then done has already run.</summary>
        public static bool Play(EndingId ending, EndingFacts facts, Action done)
        {
            Clear(); Heard.Clear(); Skipped = false; Facts = facts;
            if (ending == EndingId.None || !Application.CanStreamedLevelBeLoaded(SceneOf(ending))) { Playing = EndingId.None; done?.Invoke(); return false; }
            Playing = ending; EndingFilm.done = done; AudioDirector.StopVoice(); AudioDirector.Music(""); SceneManager.LoadScene(SceneOf(ending)); return true;
        }

        internal static void Finish(bool skipped, EndingBlack held)
        {
            Skipped = skipped; Playing = EndingId.None; Clear(); black = held;
            var act = done; done = null; act?.Invoke();
        }

        /// <summary>The end card is open: the last picture of the film comes up behind it, in two seconds. Safe to call twice, or when there is no film.</summary>
        public static void Release() { if (black != null) black.Show(); }

        /// <summary>Takes the picture and its black away and frees both. Call it on the way to the title.</summary>
        public static void Clear() { if (black != null) black.Drop(); black = null; }
    }
}
