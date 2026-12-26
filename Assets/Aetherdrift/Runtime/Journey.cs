using System;
using System.Collections.Generic;
using Aetherdrift.Cinematic;
using Aetherdrift.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aetherdrift
{
    /// <summary>What the screen is doing around the chapter: the title, a chapter's name, or play.</summary>
    public enum Stage { Title, Card, Play }

    /// <summary>
    /// The whole voyage. It outlives every scene: one scene per look, and GameRoot attaches whichever is loaded to the game held here.
    /// Every change of chapter goes one way: the screen darkens, the campaign moves on, it is saved, the scene loads, the screen clears.
    /// </summary>
    public static class Journey
    {
        static readonly Dictionary<string, string> Scenes = new Dictionary<string, string>
        {
            { "shallows", "EmeraldShallows" }, { "drift", "AmberDrift" }, { "rim", "IndigoRim" }, { "harbour", "Harbour" }
        };

        public static Campaign Campaign { get; private set; }
        public static Stage Stage { get; set; }
        /// <summary>Why the saved game cannot be used, or null.</summary>
        public static string Problem { get; private set; }
        public static bool CanContinue { get; private set; }

        /// <summary>1 black, 0 clear. Kept here so it holds across a scene load.</summary>
        public static float Dark { get; private set; }
        public static bool Leaving => then != null;
        static Action then;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { FilmSeen = false; Campaign = null; Stage = Stage.Title; Problem = null; CanContinue = false; Dark = 0f; then = null; }

        /// <summary>By its real size, since a model's name says nothing about ones not made yet.</summary>
        public static bool Tablet => SystemInfo.deviceModel.StartsWith("iPad") || Screen.dpi > 0f && Mathf.Min(Screen.width, Screen.height) / Screen.dpi > 3.4f;

        /// <summary>A phone held sideways has no room for the orders. Tablets may turn as they like.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void HoldPhonesUpright()
        {
            if (!Application.isMobilePlatform || Tablet) return;
            Screen.autorotateToLandscapeLeft = Screen.autorotateToLandscapeRight = Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToPortrait = true; Screen.orientation = ScreenOrientation.Portrait;
        }

        /// <summary>First scene of a session: the save if there is one, or a new voyage straight out of the prologue.</summary>
        public static void Open()
        {
            if (Campaign != null) return;
            var chapters = StoryContent.Chapters(); var save = SaveStore.Load();
            if (save == null) { Start(NewCampaign(), Stage.Card); return; }
            Problem = Campaign.WhyNotLoad(chapters, save);
            CanContinue = Problem == null;
            Campaign = Campaign.Load(chapters, save) ?? NewCampaign();
            Stage = Stage.Title;
        }

        static Campaign NewCampaign() => new Campaign(StoryContent.Chapters(), (uint)Environment.TickCount * 2654435761u | 1u, SaveStore.LoadVoyage());

        /// <summary>Puts a campaign in play. Load follows.</summary>
        static void Start(Campaign campaign, Stage stage) { FilmSeen = false; Campaign = campaign; Stage = stage; Problem = null; CanContinue = true; }

        /// <summary>Plays a campaign made elsewhere (scripted checks).</summary>
        public static void Adopt(Campaign campaign, Stage stage) => Go(() => Start(campaign, stage));

        public static void NewVoyage() => Go(() => { SaveStore.Clear(); Start(NewCampaign(), Stage.Card); });
        public static void Next() => Go(() => { if (Campaign.Continue()) Stage = Stage.Card; });
        public static void Retry() => Go(() => { if (Campaign.Retry()) Stage = Stage.Play; });
        public static void ToTitle() => Go(() => { FilmSeen = false; Campaign = null; Stage = Stage.Title; });

        /// <summary>From the title into the game that is already waiting behind it.</summary>
        public static void Resume() { then ??= () => Stage = Campaign.Game.State.Arrived ? Stage.Play : Stage.Card; }

        /// <summary>True once this voyage's ending film has run, or been passed over. The words of the ending wait for it.</summary>
        public static bool FilmSeen { get; private set; }

        /// <summary>
        /// Out of the harbour and into the ending's own film, then back to the same place for the end card. The voyage is saved already,
        /// so whoever leaves in the middle sees the film again from the title.
        /// </summary>
        public static void PlayFilm()
        {
            if (then != null || FilmSeen) return;
            then = () => { var s = Campaign.Game.State; FilmSeen = true; EndingFilm.Play(s.Ending, EndingFacts.From(Campaign.Game.HasFlag), () => { Dark = 0f; Load(); }); };
        }

        static void Go(Action change)
        {
            if (then != null) return;
            then = () => { EndingFilm.Clear(); change(); Open(); Save(); Load(); };
        }

        static void Load()
        {
            if (Scenes.TryGetValue(Campaign.Game.Chapter.Look, out string scene)) SceneManager.LoadScene(scene);
            else throw new InvalidOperationException("No scene for the look " + Campaign.Game.Chapter.Look);
        }

        /// <summary>True when this scene shows the chapter. If not, the right one is on its way, behind black.</summary>
        public static bool Fits(string look)
        {
            if (Campaign.Game.Chapter.Look == look) return true;
            Dark = 1f; Load();
            return false;
        }

        /// <summary>Written after every change. Kept even when the run is over, so a loss can be tried again and an ending read again.</summary>
        public static void Save()
        {
            if (!CanContinue) return;
            SaveStore.Save(Campaign.Save());
            if (Campaign.Voyage is { } finished) SaveStore.SaveVoyage(finished);
        }

        /// <summary>Called once a frame by whichever screen is up.</summary>
        public static void Tick(float dt)
        {
            Dark = Mathf.MoveTowards(Dark, then != null ? 1f : 0f, Mathf.Min(dt, 1f / 20f) / (then != null ? .55f : 1.1f));
            if (then == null || Dark < 1f) return;
            var act = then; then = null; act();
        }
    }
}
