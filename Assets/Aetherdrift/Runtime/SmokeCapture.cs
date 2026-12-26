using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Aetherdrift.Cinematic;
using Aetherdrift.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using C = Aetherdrift.Core.ChapterOneContent;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Aetherdrift
{
    /// <summary>
    /// Plays a player build by hand, as it were: every order is a press where the button is drawn.
    /// Aetherdrift.app/Contents/MacOS/Aetherdrift -smoke /output/folder [-sizes phone:390x844,wide:1600x1000] [-chapter N] [-ending ghost|apex|broker|judas] [-one]
    /// With no chapter: input checks, a loss and its retry, the whole campaign to one ending, the other three endings, title, save and load, and the Other Ark.
    /// With a chapter: from there to the end (with -one, that chapter only). Earlier chapters are played out of sight. Nothing touches the player's own saves.
    /// </summary>
    public sealed class SmokeCapture : MonoBehaviour
    {
        const string Self = "Smoke";
        static readonly string[] Endings = { "ghost", "apex", "broker", "judas" };
        string folder;

        /// <summary>How the test was asked for. iOS does not hand a launch's options to the game, so there they come in AETHERDRIFT_ARGS.</summary>
        static readonly string[] Line = Environment.GetCommandLineArgs().Concat((Environment.GetEnvironmentVariable("AETHERDRIFT_ARGS") ?? "").Split(' ')).ToArray();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Early()
        {
            if (Array.IndexOf(Line, "-smoke") < 0) return;
            // With -disk the saving is real, in that folder: run it twice, once to begin and once to go on.
            if (Arg("-disk") is { } disk) { Directory.CreateDirectory(disk); SaveStore.Folder = disk; } else SaveStore.OnDisk = false;
            var go = new GameObject(Self); DontDestroyOnLoad(go); go.AddComponent<SmokeCapture>();
        }

        static string Arg(string name) { var a = Line; int i = Array.IndexOf(a, name); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

        GameRoot Root => GameRoot.Instance;
        GameStateManager G => Root != null ? Root.Game : null;
        HudController hudNow;
        HudController hud => hudNow != null ? hudNow : hudNow = FindAnyObjectByType<HudController>();
        static VisualElement Ui => FindAnyObjectByType<HudController>().GetComponent<UIDocument>().rootVisualElement;
        static bool Seen(string name) { var e = Ui.Q(name); for (var x = e; x != null; x = x.parent) if (x.resolvedStyle.display == DisplayStyle.None) return false; return e != null; }

        void Awake()
        {
            folder = Arg("-smoke");
            if (folder != null && !Path.IsPathRooted(folder)) folder = Path.Combine(Application.persistentDataPath, folder); // on a phone or tablet
            if (name != Self || folder == null) { Destroy(this); return; }
            Directory.CreateDirectory(folder);
            Application.runInBackground = true;
            // Other work on the machine may hold the focus. Queued device events should reach the game all the same.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            // Whoever is at the computer must not play along by accident, nor have to listen.
            foreach (var d in InputSystem.devices.Where(d => d.native).ToArray()) InputSystem.DisableDevice(d);
            AudioListener.volume = 0;
        }

        float alive;

        float paceFrom, worst; int paceFrames, paceSlow; double wallBefore; readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();

        /// <summary>How smoothly it runs, once a minute. Saving a picture costs a slow frame or two of its own.</summary>
        void Pace()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            float d = Time.unscaledDeltaTime; double wall = clock.Elapsed.TotalSeconds; if (d > 1f || wall - wallBefore > 1.0) Debug.Log($"SMOKE long frame {Time.frameCount}: {d * 1000f:F0} ms by the game's clock, {(wall - wallBefore) * 1000.0:F0} ms by the wall"); wallBefore = wall; paceFrames++; worst = Mathf.Max(worst, d); if (d > .034f) paceSlow++;
            if (Time.unscaledTime - paceFrom < 60f) return;
            Debug.Log($"SMOKE pace {paceFrames / (Time.unscaledTime - paceFrom):F1} frames a second, {paceSlow} of {paceFrames} slow, worst {worst * 1000f:F0} ms, {Screen.width}x{Screen.height}");
            paceFrom = Time.unscaledTime; paceFrames = paceSlow = 0; worst = 0;
        }

        /// <summary>An error inside the game can end the script without a word. Then stop, and say so, rather than sit there.</summary>
        void Update()
        {
            Pace();
            if (Time.realtimeSinceStartup - alive < 400f) return;
            Expect("the script went on to its end", false); Debug.Log("SMOKE stopped early"); enabled = false; Application.Quit();
        }

        IEnumerator Start()
        {
            Application.focusChanged += f => Debug.Log($"SMOKE focus {f} at frame {Time.frameCount}");
            GameRoot.Selected = (id, by) => Debug.Log($"SMOKE select '{id}' by {by}, focus {Application.isFocused}, frame {Time.frameCount}");
            Application.logMessageReceived += (what, trace, kind) => { if (kind == LogType.Exception) Expect("no errors: " + what, false); };
            string into = folder; bool quiet = AudioDirector.Muted;
            Debug.Log($"SMOKE starts {(Application.isFocused ? "with" : "without")} the focus, sound {(quiet ? "off" : "on")}");
            if (quiet) AudioDirector.Muted = false; // put back at the end
            foreach (string size in (Arg("-sizes") ?? "").Split(','))
            {
                if (size != "")
                {
                    var part = size.Split(':', 'x');
                    folder = Path.Combine(into, part[0]); Directory.CreateDirectory(folder);
                    int w = int.Parse(part[1]), h = int.Parse(part[2]);
                    Screen.SetResolution(w, h, FullScreenMode.Windowed);
                    for (float t = 0; (Screen.width != w || Screen.height != h) && t < 10f; t += Time.unscaledDeltaTime) yield return null;
                    StandIn(part);
                    yield return new WaitForSeconds(1f);
                }
                Debug.Log($"SMOKE size {Path.GetFileName(folder)} {Screen.width}x{Screen.height}");
                // Stand in for an iPhone's notch and home indicator.
                HudController.SafeAreaOverride = Screen.height > Screen.width && Screen.height < Screen.width * 1.9f ? new Rect(0, 0, Screen.width, Screen.height * 647f / 667f) : Screen.height > Screen.width ? new Rect(0, Screen.height * 34f / 932f, Screen.width, Screen.height * (932f - 59f - 34f) / 932f) : new Rect(0, 0, Screen.width, Screen.height);
                for (float t = 0; G == null && t < 60f; t += Time.unscaledDeltaTime) yield return null;
                finger = Screen.height > Screen.width ? InputSystem.AddDevice<Touchscreen>() : null;
                mouse = finger == null ? InputSystem.AddDevice<Mouse>() : null;
                if (Arg("-strip") == "lantern") StartCoroutine(LanternStrip()); else if (Arg("-strip") != null) { yield return Strips(); continue; }
                if (Arg("-store") != null) { yield return CheckInput(); Journey.ToTitle(); yield return AtTitle(); yield return new WaitForSeconds(1.5f); yield return Shot("title"); yield return Run(1, 0, 1); if (finger != null) InputSystem.RemoveDevice(finger); if (mouse != null) InputSystem.RemoveDevice(mouse); continue; }
                if (Arg("-saves") != null) { yield return Saves(); continue; }
                if (Arg("-disk") is { } disk) { yield return RealSaves(disk); continue; }
                int ending = Mathf.Max(0, Array.IndexOf(Endings, (Arg("-ending") ?? "ghost").ToLowerInvariant()));
                if (Arg("-chapter") is { } from)
                {
                    int n = int.Parse(from);
                    yield return Run(n, ending, Array.IndexOf(Line, "-one") >= 0 ? n : 4);
                }
                else yield return Everything(ending);
                if (finger != null) InputSystem.RemoveDevice(finger);
                if (mouse != null) InputSystem.RemoveDevice(mouse);
                finger = null; mouse = null;
                if (answers.Count > 0) Debug.Log($"SMOKE presses {answers.Count}, frames from press to pressed look: worst {answers.Max()}, average {answers.Average():F2}");
                answers.Clear();
            }
            AudioDirector.Muted = quiet;
            Debug.Log($"SMOKE {handed / 2} presses were handed to the panel because the window did not have the focus");
            Debug.Log("SMOKE done");
            Application.Quit();
        }

        /// <summary>
        /// Store pictures:  -store yes -sizes iphone-6.9:440x956x3x460,ipad-13:1376x1032x2x264   (window, times larger, the device's dots an inch).
        /// The panels are as large as on that device, and nothing after Chapter One is shown.
        /// </summary>
        void StandIn(string[] part)
        {
            times = part.Length > 3 ? int.Parse(part[3]) : 1;
            if (part.Length > 4) { float dpi = float.Parse(part[4], System.Globalization.CultureInfo.InvariantCulture); HudController.StandInDpi = Screen.dpi * times * HudController.ReferenceFor(dpi, Mathf.Min(Screen.width, Screen.height) * times / dpi > 3.4f) / dpi; if (hud != null) hud.GetComponent<UnityEngine.UIElements.UIDocument>().panelSettings.referenceDpi = HudController.StandInDpi.Value; }
        }

        IEnumerator Everything(int ending)
        {
            yield return CheckInput();
            yield return LoseAndRetry();
            yield return Run(1, ending, 4);
            for (int i = 0; i < Endings.Length; i++) if (i != ending) yield return Run(4, i, 4);
            yield return Saves();
        }

        // ---- Campaigns -----------------------------------------------------

        static void Expect(string what, bool ok) => Debug.Log($"SMOKE story {(ok ? "ok  " : "FAIL")} {what}");

        static Campaign CopyOf(Campaign c) => Campaign.Load(StoryContent.Chapters(), JsonUtility.FromJson<SaveGame>(JsonUtility.ToJson(c.Save())));

        static SmokePlayer PlayerFor(uint seed, int ending)
        {
            var p = new SmokePlayer(seed, 0f);
            p.Plan[C.MargueriteEvent] = ending == 2 ? 0 : 1; // the mesh needs the Marguerite
             p.Plan[ChapterThreeContent.CoreEvent] = p.Plan[ChapterThreeContent.RoughCoreEvent] = ending;
            return p;
        }

        /// <summary>A campaign that stands at the start of a chapter, having been played there by the careful player.</summary>
        static Campaign Prepare(int number, int ending)
        {
            for (uint seed = 1; seed < 60; seed++)
            {
                var c = new Campaign(StoryContent.Chapters(), seed * 31);
                for (uint tries = 0; tries < 12 && c.Game.Chapter.Number < number; tries++)
                {
                    PlayerFor(seed * 977 + tries, ending).Play(c.Game);
                    if (!c.Continue()) c.Retry();
                }
                if (ending == 2 && c.Game.HasFlag(Flags.BrokerClosed)) continue;
                if (c.Game.Chapter.Number == number && (number < 4 || c.Game.Chapter.Finale.Ending == (EndingId)(ending + 1))) return c;
            }
            throw new InvalidOperationException($"no road to chapter {number}, ending {Endings[ending]}");
        }

        /// <summary>A seed with which the careful player gets through this chapter. Nothing is random but the seeds, so the same presses win on screen.</summary>
        static uint Winning(Campaign c, int ending, uint tries = 80)
        {
            bool second = c.Game.Chapter.Number == 2; uint any = 0;
            for (uint s = 1; s < tries; s++)
            {
                var trial = CopyOf(c); PlayerFor(s, ending).Play(trial.Game); var o = trial.Game.State.Outcome;
                if (o == Outcome.Ending || o == Outcome.Crossed && trial.NextChapter != null && !(ending == 2 && trial.Game.HasFlag(Flags.BrokerClosed)))
                {
                    if (!second) return s;
                    // Some roads through the second chapter leave the third one very hard. Take one that does not, if there is one.
                    if (any == 0) any = s;
                    if (trial.Continue() && Winning(trial, ending, 6) != 0) return s;
                    if (s > 12) break;
                }
            }
            return any;
        }

        IEnumerator Await<T>(Task<T> work, Action<T> then)
        {
            while (!work.IsCompleted) yield return null;
            if (work.IsFaulted) { Expect("prepared out of sight: " + work.Exception.InnerException, false); yield break; }
            then(work.Result);
        }

        IEnumerator Run(int from, int ending, int last)
        {
            Campaign made = null; yield return Await(Task.Run(() => Prepare(from, ending)), c => made = c);
            if (made == null) yield break;
            Journey.Adopt(made, Stage.Card);
            for (int number = from; number <= last; number++)
            {
                string prefix = number < 4 ? "ch" + number : "ch4_" + Endings[ending];
                yield return Arrive(number, prefix);
                uint seed = 0; var copy = CopyOf(Journey.Campaign); yield return Await(Task.Run(() => Winning(copy, ending)), s => seed = s);
                Expect($"{prefix} can be won by careful play", seed != 0);
                yield return PlayChapter(prefix, PlayerFor(seed, ending));
                var o = G.State.Outcome; bool won = number < 4 ? o == Outcome.Crossed || o == Outcome.CrossedPoor : o == Outcome.Ending;
                Expect($"{prefix} ends well: {o} {G.State.Ending} on turn {G.State.Turn}", won);
                yield return TheEnd(prefix);
                if (!won || number == last) yield break;
                yield return Press("go-on");
            }
        }

        /// <summary>Waits for a chapter's scene, and sees its name.</summary>
        IEnumerator Arrive(int number, string prefix)
        {
            float began = Time.realtimeSinceStartup;
            while (Journey.Leaving || G == null || G.Chapter.Number != number || Journey.Stage == Stage.Title || G.State.Outcome != Outcome.None)
            {
                if (Time.realtimeSinceStartup - began > 90f) { Expect($"{prefix} opens", false); yield break; }
                yield return null;
            }
            Expect($"{prefix} opens in {SceneManager.GetActiveScene().name} after {Time.realtimeSinceStartup - began:F1} s", true);
            if (Journey.Stage == Stage.Card) { yield return new WaitForSeconds(2f); yield return Shot(prefix + "_00_name"); }
            for (float t = 0; Journey.Stage != Stage.Play && t < 15f; t += Time.unscaledDeltaTime) yield return null;
            foreach (var n in G.Nodes) if (Root.View(n.Id) == null) Expect($"{prefix} has a view for {n.Id}", false);
        }

        readonly HashSet<string> taken = new HashSet<string>();

        IEnumerator PlayChapter(string prefix, SmokePlayer player)
        {
            string order = null; int choice = -1, turn = 0; missed = 0; taken.Clear();
            player.Hand = o => order = o; player.HandChoice = i => choice = i;
            yield return new WaitForSeconds(1.2f);
            if (G.PendingEvent == null) yield return Shot(prefix + "_01_arrival");
            for (int guard = 0; G.State.Outcome == Outcome.None && guard < 400; guard++)
            {
                order = null; choice = -1; string before = Mark();
                if (G.PendingEvent != null)
                {
                    string id = G.State.PendingEventId;
                    yield return Card(prefix, id);
                    player.Step(G); yield return Press("choice-" + choice);
                    if (G.State.PendingEventId == id && Mark() == before) { Expect($"{prefix} answer {choice} to {id}", false); G.Choose(choice); }
                    if (taken.Add("after " + id) && G.State.Outcome == Outcome.None && G.PendingEvent == null) { yield return new WaitForSeconds(.9f); yield return Shot($"{prefix}_after_{id}"); }
                    continue;
                }
                if (G.State.Turn != turn)
                {
                    turn = G.State.Turn;
                    yield return Reach(prefix); yield return new WaitForSeconds(1f); yield return Shot($"{prefix}_t{turn:00}");
                }
                if (G.PendingEvent != null || G.State.Outcome != Outcome.None) { Debug.Log($"SMOKE outside input: {G.State.PendingEventId} opened while waiting, focus {Application.isFocused}, frame {Time.frameCount}"); continue; }
                player.Step(G);
                yield return ByHand(prefix, order);
                if (Mark() == before) { Expect($"{prefix} turn {turn}: '{order}' by hand", false); int at = order.IndexOf(' '); G.Do(at < 0 ? order : order.Substring(0, at), at < 0 ? "" : order.Substring(at + 1)); }
            }
            Expect($"{prefix} needed no help", missed == 0);
        }

        string Mark() { var s = G.State; return $"{s.Turn}|{s.ActionsLeft}|{s.LocationId}|{s.Isotopes}|{s.Alloy}|{s.Signature}|{s.Flags.Count}|{s.Modules.Count}|{s.PendingEventId}|{s.Outcome}|{JsonUtility.ToJson(s.Finale)}|{JsonUtility.ToJson(s.Records)}"; }

        static string PeopleAt(GameStateManager g, string faction) => g.Finale.People(faction)?.NodeId;

        /// <summary>Gives one order the way a player would: pick the place, then press what is there.</summary>
        IEnumerator ByHand(string prefix, string order)
        {
            int at = order.IndexOf(' '); string id = at < 0 ? order : order.Substring(0, at), target = at < 0 ? "" : order.Substring(at + 1);
            if (id == "end") { yield return Press("end-turn"); yield break; }
            if (id == "refit") { yield return Clear(); yield return Press("refit"); if (taken.Add("refit")) { yield return new WaitForSeconds(1.6f); yield return Shot(prefix + "_refit"); } yield return Press("refit-" + target); yield return Press("refit"); yield break; }
            if (id == "send")
            {
                var to = target.Split('>'); yield return Clear(); yield return Press("send"); if (taken.Add("send")) yield return Shot(prefix + "_send");
                yield return Press("ship-" + to[0]); if (taken.Add("sendto")) yield return Shot(prefix + "_send_to"); yield return Press($"send-{to[0]}-{to[1]}"); yield break;
            }
            bool people = id == "ask" || id == "visit"; string place = people ? PeopleAt(G, target) : target;
            if (place == "") yield return Clear(); else yield return Choose(place);
            if (taken.Add(id + " " + place)) { yield return new WaitForSeconds(1.2f); yield return Shot($"{prefix}_{id}{(place == "" ? "" : "_" + place)}"); }
            if (id == "quiet" || id == "hot") yield return Press("harvest");
            yield return Press(people ? id + "-" + target : id);
        }

        /// <summary>Everything the rules allow now must have a button on the way to it.</summary>
        IEnumerator Reach(string prefix)
        {
            string was = Root.SelectedNodeId, bad = "";
            foreach (var place in new[] { "" }.Concat(G.Nodes.Where(n => G.IsPresent(n.Id)).Select(n => n.Id)).ToList())
            {
                var allowed = G.Offers(place).Where(o => o.Allowed).ToList();
                if (allowed.Count == 0) continue;
                Root.Select(place);
                if (place != "" && !Seen("contact-" + place)) bad += $" [no contact {place}]";
                foreach (var o in allowed)
                {
                    string b = o.Id == "end" ? "end-turn" : o.Id == "quiet" || o.Id == "hot" ? "harvest" : o.Id == "refit" || o.Id == "send" ? o.Id : o.Target == "" || G.Node(o.Target) != null ? o.Id : o.Id + "-" + o.Target;
                    if (Ui.Q<Button>(b) == null) bad += $" [{o}]";
                }
            }
            Root.Select(was); yield return null;
            if (bad != "") Expect($"{prefix} turn {G.State.Turn}: every order has a button, but not{bad}", false);
        }

        /// <summary>Waits for the pending card to open and saves it once.</summary>
        IEnumerator Card(string prefix, string id)
        {
            if (!hud.CardVisible && hud.SubtitleVisible) yield return At(new Vector2(Screen.width * .5f, Screen.height * .6f));
            for (float t = 0; !hud.CardVisible && t < 24f; t += Time.unscaledDeltaTime) yield return null;
            if (!hud.CardVisible) Expect($"card opens for {id}", false);
            if (!taken.Add("card " + id)) yield break;
            if (id == C.MargueriteEvent || id == C.SilentEvent) { yield return Listen(id); yield return Shot($"{prefix}_card_{id}"); yield break; }
            // While the view turns to face the contact, note whether two ever speak at once.
            int crowd = 0; float opened = Time.unscaledTime;
            while (Time.unscaledTime - opened < 1.3f) { yield return null; crowd = Mathf.Max(crowd, Voices().Length); }
            if (crowd > 1) Expect($"one voice at a time on {id}", false);
            yield return Shot($"{prefix}_card_{id}");
        }

        static string[] Voices() => FindObjectsByType<AudioSource>().Where(a => a.isPlaying && a.clip != null && (a.clip.name.StartsWith("ch") && !a.clip.name.StartsWith("choir") || a.clip.name.StartsWith("end_"))).Select(a => a.clip.name).ToArray();

        /// <summary>
        /// Hears the two voices of a Marguerite card and checks that the first is not cut off and nobody talks over anybody.
        /// Judged by how far the recording itself got, not by the clock: a frame may be seconds late on a busy machine.
        /// </summary>
        IEnumerator Listen(string id)
        {
            string first = id == C.SilentEvent ? "ch1_marg_silent" : "ch1_marg_call", second = id == C.SilentEvent ? "ch1_marg_list" : "ch1_marg_roe";
            float got = 0, began = -1, stopped = -1, next = -1, slowest = 0, start = Time.realtimeSinceStartup, last = start; bool overlap = false, hiss = false, hissAfter = false;
            while (next < 0 && Time.realtimeSinceStartup - start < 30f)
            {
                yield return null;
                float now = Time.realtimeSinceStartup; slowest = Mathf.Max(slowest, now - last); last = now; now -= start;
                var on = FindObjectsByType<AudioSource>().Where(a => a.isPlaying && a.clip != null).ToArray(); bool still = on.Any(a => a.clip.name == "radio_static");
                overlap |= Voices().Length > 1; var a1 = on.FirstOrDefault(a => a.clip.name == first);
                if (a1 != null) { if (began < 0) began = now; got = Mathf.Max(got, a1.time); stopped = now; hiss |= still; }
                else if (began >= 0 && now - stopped > .15f) hissAfter |= still && id == C.SilentEvent;
                if (on.Any(a => a.clip.name == second)) next = now;
            }
            float length = Resources.Load<AudioClip>("Audio/Voice/" + first).length;
            Debug.Log($"SMOKE voice {first}: recording reached {got:F2} of {length:F2} s, heard {began:F2} to {stopped:F2}, {second} at {next:F2}, slowest frame {slowest:F2} s");
            Expect($"{first} is heard in full, then {second}", began >= 0 && got > length - .1f - slowest && next > stopped && !overlap);
            Expect("static runs under " + first + (id == C.SilentEvent ? " and stops with her" : ""), hiss && !hissAfter);
        }

        IEnumerator TheEnd(string prefix)
        {
            bool film = G.State.Outcome == Outcome.Ending; if (film) yield return Film(prefix);
            for (float t = 0; !hud.EndVisible && t < 20f; t += Time.unscaledDeltaTime) yield return null;
            Expect($"{prefix} shows its end", hud.EndVisible);
            yield return new WaitForSeconds(3f); yield return Shot(prefix + "_zz_end");
            if (!film) yield break;
            Expect($"{prefix} keeps the voyage", SaveStore.LoadVoyage() != null);
        }

        /// <summary>The ending's film: seen to its end on the first size, left early on the others. Then the card must say what it left out, and only that.</summary>
        IEnumerator Film(string prefix)
        {
            for (float t = 0; EndingFilm.Playing == EndingId.None && t < 20f; t += Time.unscaledDeltaTime) yield return null;
            var film = EndingFilm.Playing; Expect($"{prefix} plays its film", film != EndingId.None);
            if (film == EndingId.None) yield break;
            bool whole = Arg("-films") == "whole" || Path.GetFileName(folder) == "wide"; float began = Time.unscaledTime, next = 5f; int slow = 0, frames = 0;
            yield return new WaitForSeconds(1f);
            while (EndingFilm.Playing != EndingId.None && Time.unscaledTime - began < 120f)
            {
                float at = Time.unscaledTime - began; alive = Time.realtimeSinceStartup; frames++; if (Time.unscaledDeltaTime > .034f) slow++;
                if (at >= next)
                {
                    yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(folder, $"{prefix}_film_{at:00}.png"), t.EncodeToPNG()); Destroy(t); next += 8f;
                    if (!whole && at > 12f) for (int i = 0; i < 2; i++) { Point(new Vector2(Screen.width * .5f, Screen.height * .5f), true, true); yield return null; yield return null; Point(new Vector2(Screen.width * .5f, Screen.height * .5f), false, false); yield return new WaitForSeconds(.6f); }
                }
                yield return null;
            }
            Expect($"{prefix} film ends by itself or on two presses: {(EndingFilm.Skipped ? "left" : "seen")} after {Time.unscaledTime - began:F0} s, {slow} of {frames} frames slow, heard {string.Join(" ", EndingFilm.Heard)}", EndingFilm.Playing == EndingId.None && EndingFilm.Skipped != whole);
            for (float t = 0; (G == null || hud == null) && t < 30f; t += Time.unscaledDeltaTime) yield return null;
        }

        // ---- Loss, title, saves --------------------------------------------

        IEnumerator LoseAndRetry()
        {
            Journey.Adopt(new Campaign(StoryContent.Chapters(), 5), Stage.Play); yield return Arrive(1, "loss");
            var p = new SmokePlayer(3, 1f); string order = null; int choice = 0; p.Hand = o => order = o; p.HandChoice = i => choice = i;
            // Out of sight: only the last screen matters here.
            for (int guard = 0; G.State.Outcome == Outcome.None && guard < 300; guard++)
            {
                if (!G.State.Arrived) { yield return null; continue; }
                if (G.PendingEvent != null) { p.Step(G); G.Choose(choice); }
                else { p.Step(G); int at = order.IndexOf(' '); G.Do(at < 0 ? order : order.Substring(0, at), at < 0 ? "" : order.Substring(at + 1)); }
                if (guard % 6 == 0) yield return null;
            }
            Expect("reckless play is lost", G.State.Outcome == Outcome.Lost);
            yield return TheEnd("loss");
            Expect("a lost chapter is still saved", SaveStore.Load()?.Current.Outcome == Outcome.Lost);
            yield return Press("go-on"); yield return Arrive(1, "retry");
            Expect("the retry starts at turn 1, second attempt", G.State.Turn == 1 && Journey.Campaign.Record.Attempt == 2);
            yield return new WaitForSeconds(1f); yield return Shot("retry_01");
        }

        IEnumerator Saves()
        {
            // Left in the middle of Chapter 3, and taken up again from the title.
            Campaign made = null; yield return Await(Task.Run(() => Prepare(3, 0)), c => made = c);
            if (made == null) yield break;
            Journey.Adopt(made, Stage.Play); yield return Arrive(3, "save");
            while (!G.State.Arrived) yield return null;
            if (G.PendingEvent != null) { yield return Card("save", G.State.PendingEventId); G.Choose(0); }
            G.EndTurn(); if (G.PendingEvent != null) G.Choose(0);      // nothing waiting, so nothing but Continue itself can bring the screen back
            string was = Mark();
            Journey.ToTitle(); yield return AtTitle();
            yield return Press("title-about"); yield return new WaitForSeconds(.5f); yield return Shot("title_about");
            Expect("privacy, help and credits open over the title", Seen("open-privacy") && Seen("open-support") && Seen("credits") && !Seen("title-name"));
            yield return Press("about-close"); Expect("and close again", !Seen("about-layer") && Seen("title-name"));
            yield return new WaitForSeconds(1.5f); yield return Shot("title_continue");
            Expect("the title offers to go on", Seen("continue") && Mark() == was);
            yield return Press("new-voyage"); yield return Shot("title_sure"); Expect("one press does not throw the voyage away", Journey.Stage == Stage.Title && !Journey.Leaving);
            yield return Press("continue"); yield return new WaitForSeconds(1f);
            Expect("Continue goes on where it was left", Journey.Stage == Stage.Play && Mark() == was && G.Chapter.Number == 3);
            yield return Shot("title_continued"); Expect("and the game is on the screen, not the title", !Seen("title-layer") && Seen("end-turn"));
            yield return Key(UnityEngine.InputSystem.Key.Escape); Expect("Escape opens the menu", hud.MenuUp && Seen("menu-layer"));
            yield return Key(UnityEngine.InputSystem.Key.Space); yield return Key(UnityEngine.InputSystem.Key.D); Expect("no order is given behind the menu", Mark() == was);
            yield return Press("menu-help"); yield return new WaitForSeconds(.4f); yield return Shot("menu_help_ch3");
            yield return Key(UnityEngine.InputSystem.Key.Escape); Expect("Escape goes back from help to the menu", Seen("menu-layer") && !Seen("help-layer"));
            yield return Press("menu-close"); Expect("the menu closes", !hud.MenuUp && Mark() == was);
            yield return Hold("end-turn", .9f, "hold_end_turn"); Expect("a held button is explained and gives no order", tipSeen && Mark() == was);
            yield return Hold("end-turn", .05f, null); Expect("a short touch gives the order", !tipSeen && G.State.Turn > int.Parse(was.Split('|')[0]));
            // An unusable save says so and offers a new voyage.
            var old = SaveStore.Load(); old.Version = 1; SaveStore.Save(old);
            Journey.ToTitle();
            yield return AtTitle();
            yield return new WaitForSeconds(1f); yield return Shot("title_old_save"); Expect("an unusable save is refused in words", Journey.Problem != null && !Seen("continue"));
            // A new voyage from here finds the ship of the last finished one.
            SaveStore.SaveVoyage(new PastVoyage { ShipName = "Vesper", Path = "The Ghost", Year = 2308, Fate = "Nobody heard from her again", LastChoices = new List<string> { "Keep the list", "Phase Baffle Core", "Let her finish" } });
            yield return Press("new-voyage"); if (!Journey.Leaving) yield return Press("new-voyage");
            yield return Arrive(1, "again");
            Expect("a new voyage after a finished one finds the Other Ark", G.IsPresent(C.OtherArk));
            yield return new WaitForSeconds(1.5f); yield return Press("contact-" + C.OtherArk); yield return new WaitForSeconds(2f); yield return Shot("other_ark");
            yield return MenuInPlay();
        }

        /// <summary>The menu over a first turn, over a line that a tap would pass, and over a card; then away to the title and back.</summary>
        IEnumerator MenuInPlay()
        {
            for (float t = 0; hud.SubtitleVisible && t < 40f; t += Time.unscaledDeltaTime) yield return null;
            yield return Press("menu"); yield return new WaitForSeconds(.4f); yield return Shot("menu"); Expect("the menu opens", hud.MenuUp);
            yield return Press("menu-help"); yield return new WaitForSeconds(.4f); yield return Shot("menu_help"); Expect("how to play opens", Seen("help-layer"));
            yield return Press("help-close"); yield return Press("menu-close");
            HudController.ForgetHold(); yield return Choose(C.Derelict); yield return new WaitForSeconds(.5f); yield return Shot("hold_hint");
            if (finger != null) Expect("a new player is told to hold", Ui.Q<Label>("node-info").text.Contains("Hold any button"));
            foreach (string b in new[] { "scan", "drift" }) { string was = Mark(); yield return Hold(b, .9f, "hold_" + b); Expect($"{b} is explained when held", tipSeen && Mark() == was); }
            yield return Press("scan");
            for (float t = 0; !hud.CardVisible && t < 24f; t += Time.unscaledDeltaTime) yield return null;
            string card = G.State.PendingEventId, at = Mark(); yield return new WaitForSeconds(.6f);
            yield return Press("menu"); yield return new WaitForSeconds(.4f); yield return Shot("menu_over_card"); Expect("the menu covers a card", hud.MenuUp && hud.CardVisible && card != "" && Ui.Q("card-layer").resolvedStyle.visibility == Visibility.Hidden);
            yield return Key(UnityEngine.InputSystem.Key.Digit1); Expect("no answer is given behind the menu", G.State.PendingEventId == card);
            yield return Press("menu-close"); Expect("the card is still there", hud.CardVisible && Ui.Q("card-layer").resolvedStyle.visibility == Visibility.Visible);
            yield return Press("menu"); yield return Press("menu-title"); yield return AtTitle(); yield return Press("continue"); yield return new WaitForSeconds(1.5f);
            Expect("leaving by the menu and going on keeps the place", Journey.Stage == Stage.Play && Mark() == at && !hud.MenuUp);
            // A card that waits for somebody to finish: the press that opens the menu must not count as "go on".
            Journey.Adopt(new Campaign(StoryContent.Chapters(), 5), Stage.Play); yield return Arrive(1, "line");
            for (float t = 0; (Journey.Dark > 0f || !hud.SubtitleVisible) && t < 20f; t += Time.unscaledDeltaTime) yield return null;
            G.Scan(C.Derelict); bool line = hud.SubtitleVisible && G.PendingEvent != null && !hud.CardVisible;
            yield return Press("menu"); yield return new WaitForSeconds(1f);
            Expect("a press on the menu does not pass a spoken line", line && hud.MenuUp && !hud.CardVisible);
            yield return new WaitForSeconds(8f); Expect("and no card opens behind it", !hud.CardVisible && hud.MenuUp);
            yield return Press("menu-close"); for (float t = 0; !hud.CardVisible && t < 24f; t += Time.unscaledDeltaTime) yield return null;
            Expect("the card opens once the menu is gone", hud.CardVisible);
        }

        bool tipSeen;

        /// <summary>A finger rests on a button, and is lifted. Handed to the panel, so it is a finger whatever this Mac has.</summary>
        IEnumerator Hold(string name, float seconds, string shot)
        {
            alive = Time.realtimeSinceStartup; yield return new WaitForSeconds(.4f);
            var ui = Ui; var b = ui.Q<Button>(name); tipSeen = false; if (b == null) { Expect($"{name} is there to hold", false); yield break; }
            var t = new UnityEngine.Touch { fingerId = 0, position = b.worldBound.center, phase = UnityEngine.TouchPhase.Began, tapCount = 1 };
            using (var down = PointerDownEvent.GetPooled(t)) ui.panel.visualTree.SendEvent(down);
            for (float left = seconds; left > 0f; left -= Mathf.Min(Time.unscaledDeltaTime, 1f / 30f)) yield return null;
            tipSeen = Seen("tooltip"); if (shot != null) yield return Shot(shot);
            t.phase = UnityEngine.TouchPhase.Ended;
            using (var up = PointerUpEvent.GetPooled(t)) ui.panel.visualTree.SendEvent(up);
            yield return null; yield return null;
        }

        static IEnumerator Key(UnityEngine.InputSystem.Key key)
        {
            var k = InputSystem.AddDevice<Keyboard>(); yield return null; yield return Key(k, key); InputSystem.RemoveDevice(k);
        }

        bool filming;      // presses wait

        /// <summary>Consecutive frames while the Lantern burns, which is when her edges are likeliest to sparkle. Runs beside an ordinary Apex voyage.</summary>
        IEnumerator LanternStrip()
        {
            while (SceneHooks.LanternGlow > 0f) yield return null;      // left over from the size before
            while (SceneHooks.LanternGlow < .4f || G == null || G.PendingEvent != null || Seen("subtitle")) yield return null;
            filming = true; yield return new WaitForSeconds(9f);        // the camera settles, and she stops talking
            string into = Path.Combine(folder, "lantern"); Directory.CreateDirectory(into); Time.captureFramerate = 60;
            for (int i = 0; i < 40; i++) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(into, $"{i:00}.png"), t.EncodeToPNG()); Destroy(t); alive = Time.realtimeSinceStartup; }
            Time.captureFramerate = 0; filming = false;
        }

        /// <summary>Consecutive frames of every chapter at a steady sixtieth of a second: at rest, then under way. For finding flicker.</summary>
        IEnumerator Strips()
        {
            for (int number = 1; number <= 4; number++)
            {
                Campaign made = null; yield return Await(Task.Run(() => Prepare(number, 0)), c => made = c);
                Journey.Adopt(made, Stage.Play); yield return Arrive(number, "strip" + number);
                while (!G.State.Arrived) yield return null;
                if (G.PendingEvent != null) G.Choose(0);
                yield return new WaitForSeconds(16f);
                foreach (string part in new[] { "rest", "move" })
                {
                    if (part == "move" && G.Nodes.FirstOrDefault(n => n.Id != G.State.LocationId && Root.View(n.Id) != null && Root.View(n.Id).isActiveAndEnabled) is { } to) { Root.Select(to.Id); yield return new WaitForSeconds(.5f); }
                    string into = Path.Combine(folder, $"c{number}_{part}"); Directory.CreateDirectory(into); Time.captureFramerate = 60;
                    for (int i = 0; i < 60; i++) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(into, $"{i:00}.png"), t.EncodeToPNG()); Destroy(t); alive = Time.realtimeSinceStartup; }
                    Time.captureFramerate = 0;
                }
            }
        }

        /// <summary>The first launch begins a voyage and quits in the middle of it. The second must open on the title and go on from the same place.</summary>
        IEnumerator RealSaves(string disk)
        {
            string note = Path.Combine(disk, "left_at.txt");
            if (!File.Exists(note))
            {
                // With -intro the opening plays first, as it does for a player, and is not touched.
                for (float t = 0; G == null && t < 240f; t += Time.unscaledDeltaTime) yield return null;
                yield return Arrive(1, "first");
                for (int i = 0; i < 4 && G.State.Outcome == Outcome.None; i++)
                {
                    while (!G.State.Arrived) yield return null;
                    if (G.PendingEvent != null) G.Choose(0); else G.EndTurn();
                    yield return new WaitForSeconds(.6f);
                }
                Expect("the voyage is on the disk", File.Exists(Path.Combine(disk, "vesper.json"))); File.WriteAllText(note, Mark()); yield return Shot("first_left"); yield break;
            }
            string was = File.ReadAllText(note); yield return AtTitle(); yield return new WaitForSeconds(1.5f); yield return Shot("second_title");
            Expect("the second launch offers to go on", Seen("continue"));
            yield return Press("continue"); yield return new WaitForSeconds(1.5f); yield return Shot("second_continued");
            Expect($"it goes on from the same place: {was} / {Mark()}", Journey.Stage == Stage.Play && Mark() == was && !Seen("title-layer"));
        }

        IEnumerator AtTitle()
        {
            for (float t = 0; (Journey.Leaving || Journey.Stage != Stage.Title || G == null || Journey.Dark > 0f) && t < 60f; t += Time.unscaledDeltaTime) yield return null;
            Expect("the title is up", Journey.Stage == Stage.Title && Seen("title-layer"));
        }

        // ---- Playing by hand: a finger in portrait, a mouse in landscape ----

        Touchscreen finger; Mouse mouse; int touches = 100, missed;
        readonly System.Collections.Generic.List<int> answers = new System.Collections.Generic.List<int>();

        void Point(Vector2 at, bool down, bool begins)
        {
            if (finger != null) InputSystem.QueueStateEvent(finger, new TouchState { touchId = touches, position = at, phase = begins ? TouchPhase.Began : TouchPhase.Ended });
            else InputSystem.QueueStateEvent(mouse, new MouseState { position = at }.WithButton(MouseButton.Left, down));
            if (!Application.isFocused && hud != null && (down || !begins && held)) Hand(Ui, at, down); // a film has no HUD
            held = down;
        }

        bool held; static int handed;

        /// <summary>
        /// UI Toolkit drops every press while another window has the focus. The same press is then given to the panel itself:
        /// it still has to find the button under that point, and the button still has to answer it. The log says how many went this way.
        /// </summary>
        static void Hand(VisualElement ui, Vector2 at, bool down)
        {
            float scale = ui.panel.visualTree.worldBound.width / Screen.width; handed++;
            var e = new Event { type = down ? EventType.MouseDown : EventType.MouseUp, button = 0, clickCount = 1, mousePosition = new Vector2(at.x * scale, (Screen.height - at.y) * scale) };
            if (down) { using var press = PointerDownEvent.GetPooled(e); ui.panel.visualTree.SendEvent(press); }
            else { using var lift = PointerUpEvent.GetPooled(e); ui.panel.visualTree.SendEvent(lift); }
        }

        /// <summary>Presses and lets go at a place on the screen.</summary>
        IEnumerator At(Vector2 at)
        {
            touches++;
            if (mouse != null) { Point(at, false, false); yield return null; }
            Point(at, true, true); yield return null; yield return null;
            Point(at, false, false); yield return null; yield return null;
        }

        /// <summary>Presses a button where it is drawn. Fails if it is missing, covered, or slow to look pressed.</summary>
        IEnumerator Press(string name)
        {
            while (filming) yield return null;
            alive = Time.realtimeSinceStartup;
            var ui = Ui;
            for (int i = 0; i < 14; i++) yield return null; // a card ignores presses until it has been seen
            yield return new WaitForSeconds(.22f); // a panel finishes easing in
            var b = ui.Q<Button>(name);
            // Anyone would push a long list up to reach what is below. That it had to be is reported by the layout check.
            var list = b?.GetFirstAncestorOfType<ScrollView>(); if (list != null) { list.ScrollTo(b); yield return null; yield return null; }
            var hit = b == null || b.worldBound.width < 1 ? null : ui.panel.Pick(b.worldBound.center);
            if (hit == null || hit != b && !b.Contains(hit)) { missed++; Expect($"{name} can be pressed (found {(hit == null ? "nothing" : hit.name)})", false); yield break; }
            var at = ButtonAt(name); touches++;
            if (mouse != null) { Point(at, false, false); yield return null; yield return null; }
            Point(at, true, true);
            int frames = 0;
            do { yield return new WaitForEndOfFrame(); frames++; } while (b.resolvedStyle.scale.value.x > .99f && frames < 8);
            answers.Add(frames);
            Point(at, false, false); yield return null; yield return null;
            if (mouse != null) { Point(new Vector2(Screen.width * .5f, Screen.height * .55f), false, false); yield return null; }
        }

        IEnumerator Clear() { if (Root.SelectedNodeId != "") yield return Press("contact-" + Root.SelectedNodeId); if (Seen("pick-list")) for (int i = 0; i < 2 && Seen("pick-list"); i++) yield return Press(Ui.Q<Button>("back") != null ? "back" : "refit"); }
        IEnumerator Choose(string contact)
        {
            if (Seen("pick-list")) yield return Clear();
            if (Root.SelectedNodeId == contact) yield break;
            yield return Press("contact-" + contact);
            // A contact toggles, so give a late click time to land before pressing again. The log keeps every retry in sight.
            for (int i = 0; i < 10 && Root.SelectedNodeId != contact; i++) yield return null;
            if (Root.SelectedNodeId == contact) yield break;
            Debug.Log($"SMOKE press lost on contact-{contact}: selected '{Root.SelectedNodeId}', focus {Application.isFocused}, handed {handed}, frame {Time.frameCount}");
            yield return Press("contact-" + contact);
        }

        // ---- Real input, sent through the Input System as a device would ----

        /// <summary>Without the focus the system may hold input back, which says nothing about the game: such a miss is skipped, not failed.</summary>
        static void Check(string what, bool ok) => Debug.Log($"SMOKE input {(ok ? "ok  " : Application.isFocused ? "FAIL" : "SKIP")} {what}{(Application.isFocused ? "" : " (window not focused)")}");

        static IEnumerator Touch(Touchscreen screen, int id, Vector2 at, TouchPhase phase)
        {
            InputSystem.QueueStateEvent(screen, new TouchState { touchId = id, position = at, phase = phase });
            yield return null; yield return null;
        }

        static IEnumerator Tap(Touchscreen screen, int id, Vector2 at)
        {
            yield return Touch(screen, id, at, TouchPhase.Began);
            yield return Touch(screen, id, at, TouchPhase.Ended);
            yield return null;
        }

        static IEnumerator Key(Keyboard k, UnityEngine.InputSystem.Key key)
        {
            InputSystem.QueueStateEvent(k, new KeyboardState(key)); yield return null; yield return null;
            InputSystem.QueueStateEvent(k, new KeyboardState()); yield return null; yield return null;
        }

        static Vector2 ButtonAt(string name)
        {
            var root = Ui;
            var button = root.Q<Button>(name);
            if (button == null) return Vector2.zero;
            var c = button.worldBound.center;
            float scale = Screen.width / root.panel.visualTree.worldBound.width;
            return new Vector2(c.x * scale, Screen.height - c.y * scale);
        }

        IEnumerator CheckInput()
        {
            Journey.Adopt(new Campaign(StoryContent.Chapters(), 5), Stage.Card); yield return Arrive(1, "input");
            yield return new WaitForSeconds(2f); yield return Shot("01_opening");
            var ui = Ui; float all = ui.Q("safe").worldBound.height, open = (ui.Q("foot").worldBound.yMin + 50f - (ui.Q("top").worldBound.yMax - 42f)) / all;
            for (float t = 0; hud.SubtitleVisible && t < 14f; t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSeconds(.5f); yield return Shot("01_opening_quiet");
            open = (ui.Q("foot").worldBound.yMin + 50f - (ui.Q("top").worldBound.yMax - 42f)) / all;
            Expect($"the scene keeps at least half the opening view ({open * 100f:F0}%)", open >= .5f);

            var cam = Camera.main; var orbit = cam.GetComponent<OrbitCamera>(); var g = G; var root = Root;
            var screen = InputSystem.AddDevice<Touchscreen>(); var keys = InputSystem.AddDevice<Keyboard>();
            Vector2 On(string id) => cam.WorldToScreenPoint(root.PlaceOf(id));
            yield return Tap(screen, 1, On(C.Derelict));
            Check("tap selects a node", root.SelectedNodeId == C.Derelict);
            root.Select(C.Derelict); yield return null; yield return null;
            yield return Tap(screen, 2, ButtonAt("scan"));
            Check("tap Scan", g.NodeStateOf(C.Derelict).Scanned && root.SelectedNodeId == C.Derelict);
            if (g.PendingEvent == null) g.Scan(C.Derelict);
            if (g.PendingEvent == null) { InputSystem.RemoveDevice(screen); InputSystem.RemoveDevice(keys); yield break; }
            var prompt = new Vector2(Screen.width * .5f, Screen.height * .1f);
            yield return Tap(screen, 11, prompt); yield return Tap(screen, 16, prompt);
            Check("a double tap decides nothing", g.State.PendingEventId == C.HumEvent);
            yield return Card("00", C.HumEvent);
            yield return new WaitForSeconds(.6f);     // a card takes no answer in its first moments
            yield return Tap(screen, 6, ButtonAt("choice-1"));
            Check("tap a card's choice", g.HasFlag(Flags.CutDerelict) && g.PendingEvent == null);
            if (g.PendingEvent != null) g.Choose(1);
            root.Select(C.Derelict); yield return null; yield return null;
            int alloy = g.State.Alloy;
            yield return Key(keys, UnityEngine.InputSystem.Key.Digit1); yield return Key(keys, UnityEngine.InputSystem.Key.Digit2);
            Check("keys 1 then 2 harvest quietly", g.State.Alloy > alloy);
            yield return Key(keys, UnityEngine.InputSystem.Key.Space);
            Check("Space ends the turn", g.State.Turn == 2);
            g.State.Alloy = 40; root.Select(C.Derelict); yield return null; yield return null; // enough to try every control
            yield return Tap(screen, 7, ButtonAt("post"));
            Check("tap Listening post", g.HasPost(C.Derelict));
            root.Select(null); yield return null; yield return null;
            // The tightest case: a sweep warning with the list open.
            int nextSweep = g.State.NextSweepTurn; g.State.NextSweepTurn = g.State.Turn + 1;
            yield return Tap(screen, 8, ButtonAt("refit")); yield return null;
            Check("tap Refit opens the list", Seen("pick-list"));
            yield return new WaitForSeconds(1f); yield return Shot("00_refit_open");
            Check("the open list leaves End Turn on screen", ui.Q("end-turn").worldBound.yMax <= ui.Q("safe").worldBound.yMax && ui.Q("sheet").worldBound.yMin >= ui.Q("top").worldBound.yMax - 51f);
            g.State.NextSweepTurn = nextSweep; int fitted = g.State.Modules.Count;
            yield return Key(keys, UnityEngine.InputSystem.Key.Digit1);
            Check("key 1 fits the first module on the list", g.State.Modules.Count > fitted || g.State.Alloy < 40);
            yield return Shot("00_refit_fitted");
            yield return Key(keys, UnityEngine.InputSystem.Key.R);
            Check("key R closes the list", !Seen("pick-list"));
            bool muted = AudioDirector.Muted;
            yield return Tap(screen, 10, ButtonAt("menu")); yield return new WaitForSeconds(.4f);
            Check("tap Menu opens it", hud.MenuUp);
            yield return Tap(screen, 12, ButtonAt("menu-sound"));
            bool tapped = AudioDirector.Muted != muted;
            Check("tap Sound mutes everything", tapped);
            yield return Key(keys, UnityEngine.InputSystem.Key.M);
            Check("key M switches it back", tapped && AudioDirector.Muted == muted);
            yield return Tap(screen, 13, ButtonAt("menu-close")); Check("tap Back to the game closes it", !hud.MenuUp);
            AudioDirector.Muted = muted;
            root.Select(C.Derelict);
            yield return new WaitForSeconds(1f);

            float yaw = orbit.YawGoal; var mid = new Vector2(Screen.width * .5f, Screen.height * .75f);
            yield return Touch(screen, 3, mid, TouchPhase.Began);
            for (int i = 1; i <= 8; i++) yield return Touch(screen, 3, mid + Vector2.right * i * Screen.width * .04f, TouchPhase.Moved);
            yield return Touch(screen, 3, mid + Vector2.right * Screen.width * .32f, TouchPhase.Ended);
            Check("drag orbits", Mathf.Abs(orbit.YawGoal - yaw) > 5f);
            orbit.YawGoal = yaw;
            Check("drag keeps the selection", root.SelectedNodeId == C.Derelict);

            yield return new WaitForSeconds(1f);
            float before = orbit.DistanceGoal;
            yield return Touch(screen, 4, mid + Vector2.left * 40, TouchPhase.Began);
            yield return Touch(screen, 5, mid + Vector2.right * 40, TouchPhase.Began);
            for (int i = 1; i <= 6; i++)
            {
                yield return Touch(screen, 4, mid + Vector2.left * (40 + i * 8), TouchPhase.Moved);
                yield return Touch(screen, 5, mid + Vector2.right * (40 + i * 8), TouchPhase.Moved);
            }
            yield return Touch(screen, 4, mid + Vector2.left * 88, TouchPhase.Ended);
            yield return Touch(screen, 5, mid + Vector2.right * 88, TouchPhase.Ended);
            yield return new WaitForSeconds(1f);
            Check("pinch zooms in", orbit.DistanceGoal < before - 1f);
            orbit.ResetView();
            InputSystem.RemoveDevice(screen);

            InputSystem.RemoveDevice(keys);
            yield return new WaitForSeconds(.5f);
        }

        /// <summary>Every word on screen must fit its box and the screen. Reports what does not.</summary>
        static void CheckLayout(string shot)
        {
            var ui = Ui; var bounds = ui.panel.visualTree.worldBound;
            // Text must also keep clear of the notch and the home indicator.
            if (HudController.SafeAreaOverride is { } clear) bounds = Rect.MinMaxRect(bounds.xMin, bounds.height * (1f - clear.yMax / Screen.height), bounds.xMax, bounds.height * (1f - clear.yMin / Screen.height));
            string bad = "";
            ui.Query<TextElement>().ForEach(t =>
            {
                if (string.IsNullOrEmpty(t.text) || t.GetFirstAncestorOfType<Scroller>() != null || t.name.StartsWith("tooltip")) return;
                for (VisualElement e = t; e != null; e = e.parent) if (e.resolvedStyle.display == DisplayStyle.None) return;
                var at = t.worldBound; var size = t.MeasureTextSize(t.text, t.contentRect.width + 1f, VisualElement.MeasureMode.AtMost, 0, VisualElement.MeasureMode.Undefined);
                bool scrolls = t.GetFirstAncestorOfType<ScrollView>() != null;
                if (at.xMin < bounds.xMin - 1 || at.xMax > bounds.xMax + 1 || !scrolls && (at.yMin < bounds.yMin - 1 || at.yMax > bounds.yMax + 1)) bad += $" [{t.name} '{t.text}' off screen]";
                if (size.y > t.contentRect.height + 2f || size.x > t.contentRect.width + 2f) bad += $" [{t.name} '{t.text}' clipped {size.x:F0}x{size.y:F0} in {t.contentRect.width:F0}x{t.contentRect.height:F0}]";
            });
            var refits = ui.Q<ScrollView>("pick-list");
            if (refits.resolvedStyle.display == DisplayStyle.Flex && refits.contentContainer.layout.height > refits.contentViewport.layout.height + 1f) bad += $" [list {refits.contentViewport.layout.height:F0} of {refits.contentContainer.layout.height:F0}]";
            var list = ui.Q("card-layer").resolvedStyle.display == DisplayStyle.Flex ? ui.Q("card-layer").Q<ScrollView>() : null;
            if (list != null && list.contentContainer.layout.height > list.contentViewport.layout.height + 1f) bad += " [card needs scrolling]";
            if (bad != "") Debug.Log($"SMOKE layout FAIL {shot}:{bad.Replace("\n", " / ")}");
        }

        int times = 1;

        /// <summary>A picture larger than the window. Enlarging the screen leaves the lettering in blocks, so the panels are drawn again at full size over the scene.</summary>
        IEnumerator Large(string name)
        {
            var doc = hud.GetComponent<UnityEngine.UIElements.UIDocument>(); var panel = doc.panelSettings; var root = doc.rootVisualElement;
            float dpi = panel.referenceDpi; bool clears = panel.clearColor;
            root.style.opacity = 0f; yield return null; yield return new WaitForEndOfFrame();
            var shot = ScreenCapture.CaptureScreenshotAsTexture(times);
            var scene = new Texture2D(shot.width, shot.height, TextureFormat.RGBA32, false, false); scene.SetPixels32(shot.GetPixels32()); scene.Apply(); Destroy(shot);     // the same dots, marked as ordinary colours, or the scene comes out washed pale
            root.style.opacity = UnityEngine.UIElements.StyleKeyword.Null;
            var whole = new RenderTexture(scene.width, scene.height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); whole.Create();
            panel.clearColor = false; panel.targetTexture = whole; panel.referenceDpi = dpi / times;
            for (int i = 0; i < 4; i++) { Graphics.Blit(scene, whole); yield return new WaitForEndOfFrame(); if (i < 3) yield return null; }
            var was = RenderTexture.active; RenderTexture.active = whole;
            var t = new Texture2D(whole.width, whole.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, whole.width, whole.height), 0, 0); t.Apply(); RenderTexture.active = was;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), t.EncodeToPNG());
            panel.targetTexture = null; panel.referenceDpi = dpi; panel.clearColor = clears;
            Destroy(scene); Destroy(t); yield return null; whole.Release(); Destroy(whole); yield return null;
        }

        IEnumerator Shot(string name)
        {
            CheckLayout(name);
            if (times > 1) { yield return Large(name); yield break; }
            yield return new WaitForEndOfFrame();
            var t = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), t.EncodeToPNG());
            Destroy(t);
        }
    }
}
