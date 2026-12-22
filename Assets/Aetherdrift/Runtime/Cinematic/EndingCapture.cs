using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Aetherdrift.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Aetherdrift.Cinematic
{
    /// <summary>
    /// Checks a player build:  Aetherdrift -ending ghost FOLDER   plays the film in real time, logs frame times, quits.
    /// Extras: -endingat 3,12.5,40 (pictures at these seconds); -endingfrom SECONDS; -endingskip press|hold; -endingfacts answered,names_read,mesh_guild,betrayed_choir (the story's own flag names).
    /// -endingafter: then leaves the film's scene as the game does, and pictures the black, the closing picture coming up, the screen turned, and nothing left after Clear.
    /// Nothing is read from or written to the player's saves.
    /// </summary>
    public sealed class EndingCapture : MonoBehaviour
    {
        static string[] Args => Environment.GetCommandLineArgs();
        static string Arg(string name, string otherwise, int step = 1) { var a = Args; int i = Array.IndexOf(a, name); return i >= 0 && i + step < a.Length ? a[i + step] : otherwise; }
        public static bool Wanted => Array.IndexOf(Args, "-ending") >= 0 && Array.IndexOf(Args, "-smoke") < 0;     // a whole playthrough names its ending the same way
        static float Number(string s) => float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);

        string folder; bool finished; EndingId ending;
        public static void Begin() { var g = new GameObject("Ending check"); DontDestroyOnLoad(g); g.AddComponent<EndingCapture>(); }

        void Awake()
        {
            ending = (EndingId)Enum.Parse(typeof(EndingId), Arg("-ending", "ghost"), true); folder = Arg("-ending", "Ending", 2); Directory.CreateDirectory(folder); Application.runInBackground = true;
            var flags = new HashSet<string>(Arg("-endingfacts", "answered,names_read,mesh_guild,mesh_cinder,mesh_choir,betrayed_guild,dark_deck_signals,dark_deck_workshops,dark_deck_reactor,dark_deck_fore_ward").Split(',')); EndingPlayer.StartAt = Number(Arg("-endingfrom", "0")); EndingPlayer.Missing = Arg("-endingmiss", "");
            if (Screen.height > Screen.width) HudController.SafeAreaOverride = new Rect(0, Screen.height * 34f / 932f, Screen.width, Screen.height * (932f - 59f - 34f) / 932f);
            bool found = EndingFilm.Play(ending, EndingFacts.From(flags.Contains), () => { Debug.Log($"ENDING done called, skipped {EndingFilm.Skipped}, heard {string.Join(" ", EndingFilm.Heard)}"); finished = true; });
            Debug.Log($"ENDING {ending} found {found}, {Screen.width}x{Screen.height}, quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}");
        }

        static readonly float[] Hush = { 40.5f, 46.4f, 49.4f, 52f };
        IEnumerator Start()
        {
            EndingPlayer player = null; while (player == null || !player.Running) { player = FindAnyObjectByType<EndingPlayer>(); yield return null; }
            var at = new Queue<float>(Arg("-endingat", "").Split(',').Where(x => x != "").Select(Number).OrderBy(x => x)); string skip = Arg("-endingskip", ""); if (skip != "") StartCoroutine(Skip(player, skip));
            var fine = new List<string>(); var frames = new List<float>(16000); var slow = new List<string>(); float began = Time.realtimeSinceStartup, first = player.Now, drift = 0; int ignore = 3; var heard = new float[200]; var wave = new float[2048];
            while (!finished)
            {
                if (player != null && at.Count > 0 && player.Now >= at.Peek())
                {
                    float t = at.Dequeue(); yield return new WaitForEndOfFrame(); var shot = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(folder, $"t{t.ToString("000.0#", CultureInfo.InvariantCulture)}.png"), shot.EncodeToPNG()); Destroy(shot); ignore = 4;
                }
                yield return null; if (player == null) continue; AudioListener.GetOutputData(wave, 0); float peak = 0; foreach (float v in wave) peak = Mathf.Max(peak, Mathf.Abs(v)); heard[(int)player.Now] = Mathf.Max(heard[(int)player.Now], peak); if (Hush.Any(c => player.Now > c - .1f && player.Now < c + .5f)) fine.Add($"{player.Now:F3}:{peak:F4}");
                if (ignore > 0) { ignore--; continue; } float ms = Time.unscaledDeltaTime * 1000; frames.Add(ms); if (player.Now > first + 1) drift = Mathf.Max(drift, Mathf.Abs(player.Drift)); if (ms > 25) slow.Add($"{player.Now:F1}:{ms:F0}");
            }
            Debug.Log("ENDING loudest sample round the cuts, by frame: " + string.Join(" ", fine)); Debug.Log("ENDING loudest sample by second: " + string.Join(" ", heard.Take(82).Select((v, i) => $"{i}:{v:F4}")));
            float film = player != null ? player.Now - first : 0; frames.Sort(); int n = frames.Count;
            if (n > 0) Debug.Log($"ENDING frame ms median {frames[n / 2]:F2} p99 {frames[(int)(n * .99f)]:F2} max {frames[n - 1]:F1} over {n} frames; {slow.Count} over 25 ms: {string.Join(" ", slow.Take(40))}");
            Debug.Log($"ENDING clock: film {film:F2} s, wall {Time.realtimeSinceStartup - began:F2} s, worst distance from score {drift * 1000:F0} ms"); if (Array.IndexOf(Args, "-endingafter") >= 0) yield return After(); Debug.Log("ENDING done"); Application.Quit();
        }

        /// <summary>The game's own road from the film to the end card, over a loud colour that must not be seen before Clear.</summary>
        IEnumerator After()
        {
            var film = SceneManager.GetActiveScene(); SceneManager.SetActiveScene(SceneManager.CreateScene("After")); yield return SceneManager.UnloadSceneAsync(film); var c = new GameObject("Eye").AddComponent<Camera>(); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.magenta; yield return new WaitForSecondsRealtime(.6f);
            IEnumerator Shoot(string name) { yield return new WaitForEndOfFrame(); var s = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(folder, name + ".png"), s.EncodeToPNG()); Destroy(s); int left = Resources.FindObjectsOfTypeAll<Texture2D>().Count(x => x.name == EndingBlack.Name); Debug.Log($"ENDING after {name}: {Screen.width}x{Screen.height}, {left} pictures held, render scale {UnityEngine.Rendering.Universal.UniversalRenderPipeline.asset.renderScale}"); }
            int w = Screen.width, h = Screen.height; yield return Shoot("x0_black"); Card(); EndingFilm.Release(); yield return new WaitForSecondsRealtime(.8f); EndingFilm.Release(); yield return Shoot("x1_rising"); yield return new WaitForSecondsRealtime(2f); yield return Shoot("x2_up");
            Screen.SetResolution(h * h / w, h, false); yield return new WaitForSecondsRealtime(1.2f); yield return Shoot("x3_turned"); Screen.SetResolution(w, h * 3 / 4, false); yield return new WaitForSecondsRealtime(1.2f); yield return Shoot("x4_resized"); EndingFilm.Clear(); EndingFilm.Release(); yield return new WaitForSecondsRealtime(.3f); yield return Shoot("x5_cleared");
        }

        /// <summary>Words where the game's end card has them, on a panel of the same order as the game's own (0): they must stand over the picture.</summary>
        static void Card()
        {
            var film = FindAnyObjectByType<EndingBlack>().GetComponent<UIDocument>(); var panel = ScriptableObject.CreateInstance<PanelSettings>(); panel.themeStyleSheet = film.panelSettings.themeStyleSheet; panel.sortingOrder = 0; var o = new GameObject("Card"); o.SetActive(false); var d = o.AddComponent<UIDocument>(); d.panelSettings = panel; o.SetActive(true);
            bool tall = Screen.height > Screen.width; var box = new VisualElement(); box.style.position = Position.Absolute; box.style.left = Length.Percent(tall ? 6 : 31); box.style.right = Length.Percent(tall ? 6 : 31); box.style.top = Length.Percent(tall ? 34 : 50); d.rootVisualElement.Add(box);
            foreach (var (words, size) in new[] { ("The end card's title", 28), ("Words of the ending, over the film's own last picture. They have to be easy to read on every part of it, for as long as they stand here.", 18), ("Smaller words under them, in the quieter colour the card uses for its notes.", 13) }) { var l = new Label(words); l.style.fontSize = size; l.style.whiteSpace = WhiteSpace.Normal; l.style.marginBottom = 14; l.style.color = (Color)(size == 13 ? new Color32(186, 199, 190, 255) : new Color32(244, 246, 240, 255)); box.Add(l); }
            Debug.Log($"ENDING after: the film's panel is at {film.panelSettings.sortingOrder}, the card's at {panel.sortingOrder}");
        }

        IEnumerator Skip(EndingPlayer player, string how)
        {
            var k = InputSystem.AddDevice<Keyboard>(); yield return new WaitForSecondsRealtime(Number(Arg("-endingskipat", "3"))); void Send(bool down) => InputSystem.QueueStateEvent(k, down ? new KeyboardState(Key.Space) : new KeyboardState());
            Send(true); yield return new WaitForSecondsRealtime(how == "hold" ? 1.2f : .1f); Send(false); yield return new WaitForSecondsRealtime(.6f);
            if (how != "hold") { Debug.Log($"ENDING first press: shown {player.SkipShown}, leaving {player.Leaving}"); Send(true); yield return new WaitForSecondsRealtime(.1f); Send(false); }
        }
    }
}
