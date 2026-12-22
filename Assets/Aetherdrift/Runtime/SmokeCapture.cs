using System;
using System.Collections;
using System.IO;
using System.Linq;
using Aetherdrift.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;
using C = Aetherdrift.Core.ChapterOneContent;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Aetherdrift
{
    /// <summary>
    /// Scripted playthrough for checking a player build:
    /// Aetherdrift.app/Contents/MacOS/Aetherdrift -smoke /output/folder
    /// Checks input, plays one loss and three careful runs (one per Marguerite choice), saves screenshots, logs frame times and quits.
    /// </summary>
    public sealed class SmokeCapture : MonoBehaviour
    {
        string folder;
        HudController hud;

        void Awake()
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-smoke");
            if (at < 0 || at + 1 >= args.Length) { Destroy(this); return; }
            folder = args[at + 1];
            Directory.CreateDirectory(folder);
            GetComponent<GameRoot>().Persist = false;
            Application.runInBackground = true;
            AudioSettings.OnAudioConfigurationChanged += changed => Debug.Log($"SMOKE note audio reset at {Time.unscaledTime:F2}, device changed {changed}, speaking {string.Join(",", PlayingClips("ch1_"))}");
            // Other work on the machine may hold the focus. Queued device events should reach the game all the same.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        }

        /// <summary>-sizes phone:390x844,wide:1600x1000 plays the whole script once at each size, into a folder of that name.</summary>
        IEnumerator Start()
        {
            var args = Environment.GetCommandLineArgs(); string into = folder;
            int at = Array.IndexOf(args, "-sizes");
            foreach (string size in at < 0 || at + 1 >= args.Length ? new[] { "" } : args[at + 1].Split(','))
            {
                if (size != "")
                {
                    var part = size.Split(':', 'x');
                    folder = Path.Combine(into, part[0]); Directory.CreateDirectory(folder);
                    int w = int.Parse(part[1]), h = int.Parse(part[2]);
                    Screen.SetResolution(w, h, FullScreenMode.Windowed);
                    for (float t = 0; (Screen.width != w || Screen.height != h) && t < 10f; t += Time.unscaledDeltaTime) yield return null;
                    yield return new WaitForSeconds(1f);
                }
                Debug.Log($"SMOKE size {Path.GetFileName(folder)}");
                // Stand in for an iPhone's notch and home indicator.
                HudController.SafeAreaOverride = Screen.height > Screen.width ? new Rect(0, Screen.height * 34f / 932f, Screen.width, Screen.height * (932f - 59f - 34f) / 932f) : new Rect(0, 0, Screen.width, Screen.height);
                yield return PlayAll();
                if (finger != null) InputSystem.RemoveDevice(finger);
                if (mouse != null) InputSystem.RemoveDevice(mouse);
                finger = null; mouse = null; answers.Clear();
            }
            Application.Quit();
        }

        IEnumerator PlayAll()
        {
            var root = GameRoot.Instance;
            hud = FindAnyObjectByType<HudController>();
            GameRoot.Hold = true;
            yield return null;
            root.Restart();
            yield return null; yield return null; yield return null;
            Expect("the run waits while the prologue holds it", !root.Game.State.Arrived && !hud.SubtitleVisible);
            GameRoot.Hold = false;
            yield return new WaitForSeconds(2.5f);
            yield return Shot("01_opening");
            for (float t = 0; hud.SubtitleVisible && t < 14f; t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSeconds(.5f);
            yield return Shot("01_opening_quiet");
            var view = FindAnyObjectByType<UIDocument>().rootVisualElement;
            float all = view.Q("safe").worldBound.height, open = (view.Q("foot").worldBound.yMin + 20f - (view.Q("top").worldBound.yMax - 20f)) / all;
            Expect($"the scene keeps at least half the opening view ({open * 100f:F0}%)", open >= .5f);

            Debug.Log($"SMOKE focused {Application.isFocused}, {Screen.fullScreenMode} {Screen.width}x{Screen.height}");
            root.Restart();
            yield return new WaitForSeconds(.5f);
            yield return CheckInput(root);
            root.Restart();
            yield return new WaitForSeconds(.3f);

            var g = root.Game;
            finger = Screen.height > Screen.width ? InputSystem.AddDevice<Touchscreen>() : null;
            mouse = finger == null ? InputSystem.AddDevice<Mouse>() : null;
            yield return On(C.Derelict, "scan");
            yield return new WaitForSeconds(.7f);
            yield return Shot("02_scan_pulse");
            yield return Card(); yield return Press("choice-1");
            yield return On(C.Derelict, "harvest"); yield return new WaitForSeconds(.4f); yield return Shot("03_harvest_choice"); yield return Press("hot");
            yield return new WaitForSeconds(.6f);
            yield return Shot("03_hot_pulse");
            for (int guard = 0; g.State.Outcome == Outcome.Playing && guard < 60; guard++)
            {
                if (g.PendingEvent != null) { yield return Card(); yield return Press("choice-0"); continue; }
                if (g.State.Sweep == SweepPhase.Active) { yield return new WaitForSeconds(1.5f); yield return Shot("05_sweep_loud"); }
                string from = g.WhyNotHarvest(C.Derelict) == null ? C.Derelict : g.WhyNotHarvest(C.Pocket) == null ? C.Pocket : null;
                if (from == null) yield return Press("end-turn");
                else { yield return On(from, "harvest"); yield return Press("hot"); }
            }
            yield return new WaitForSeconds(.8f);
            yield return Shot("06_loss");
            Expect("reckless run is lost", g.State.Outcome == Outcome.Extinguished);

            yield return Play(root, "a_answered", marguerite: 0, guild: 1, wall: 0, cross: 0);
            Expect("answered run crosses", root.Game.State.Outcome == Outcome.ReachedChapterTwo);
            yield return Play(root, "b_silent", marguerite: 1, guild: 0, wall: 1, cross: 1);
            Expect("silent run survives ten turns", root.Game.State.Outcome == Outcome.SurvivedTenTurns);
            yield return Play(root, "c_guild", marguerite: 2, guild: 1, wall: 1, cross: 0);
            Expect("guild run is not lost", root.Game.State.Outcome != Outcome.Extinguished);

            var frames = new float[600];
            for (int i = 0; i < frames.Length; i++) { yield return null; frames[i] = Time.unscaledDeltaTime * 1000f; }
            var sorted = frames.OrderBy(f => f).ToArray();
            Debug.Log($"SMOKE frame ms median {sorted[300]:F2} p99 {sorted[594]:F2} at {Screen.width}x{Screen.height}");
            if (answers.Count > 0) Debug.Log($"SMOKE presses {answers.Count}, frames from press to pressed look: worst {answers.Max()}, average {answers.Average():F2}");
        }

        // ---- Story ---------------------------------------------------------

        static void Expect(string what, bool ok) => Debug.Log($"SMOKE story {(ok ? "ok  " : "FAIL")} {what}");

        /// <summary>Waits for the pending card to open and saves it.</summary>
        IEnumerator Card(string prefix = "04")
        {
            string id = GameRoot.Instance.Game.State.PendingEventId;
            if (!hud.CardVisible && hud.SubtitleVisible && (finger != null || mouse != null)) yield return At(new Vector2(Screen.width * .5f, Screen.height * .6f));
            for (float t = 0; !hud.CardVisible && t < 16f; t += Time.unscaledDeltaTime) yield return null;
            if (!hud.CardVisible) Expect("card opens for " + id, false);
            if (prefix == "b_silent" && (id == C.MargueriteEvent || id == C.SilentEvent)) yield return Listen(id);
            else
            {
                // While the view turns to face the contact, note who is heard and whether two ever speak at once.
                heard = 0; crowd = 0; float opened = Time.unscaledTime;
                while (Time.unscaledTime - opened < (prefix == "04" ? .5f : 1.4f))
                {
                    yield return null;
                    int now = PlayingClips("ch1_").Length; heard += now > 0 ? 1 : 0; crowd = Mathf.Max(crowd, now);
                }
            }
            yield return Shot($"{prefix}_event_{id}");
        }

        int heard, crowd;

        static string[] PlayingClips(string prefix) => FindObjectsByType<AudioSource>()
            .Where(a => a.isPlaying && a.clip != null && a.clip.name.StartsWith(prefix)).Select(a => a.clip.name).ToArray();

        /// <summary>Hears a two-voice card to the end and checks that nobody talks over anybody.</summary>
        IEnumerator Listen(string id)
        {
            bool silent = id == C.SilentEvent, overlap = false, staticHeard = false, staticAfter = false;
            string first = silent ? "ch1_marg_silent" : "ch1_marg_call", second = silent ? "ch1_marg_list" : "ch1_marg_roe";
            float firstAt = -1, firstEnd = -1, secondAt = -1, start = Time.realtimeSinceStartup;
            while (secondAt < 0 && Time.realtimeSinceStartup - start < 20f)
            {
                yield return null;
                var voices = PlayingClips("ch1_"); bool hiss = PlayingClips("radio_static").Length > 0; float now = Time.realtimeSinceStartup - start;
                overlap |= voices.Length > 1;
                if (voices.Contains(first)) { if (firstAt < 0) firstAt = now; firstEnd = now; staticHeard |= hiss; }
                else if (firstAt >= 0 && voices.Length == 0 && now - firstEnd > .12f) staticAfter |= hiss && silent;
                if (voices.Contains(second)) secondAt = now;
            }
            float length = Resources.Load<AudioClip>("Audio/Voice/" + first).length;
            Debug.Log($"SMOKE voice {first} {firstAt:F2} to {firstEnd:F2} (clip {length:F2}), {second} at {secondAt:F2}");
            Expect(first + " is heard in full, then " + second, firstAt >= 0 && firstEnd - firstAt > length - .6f && secondAt > firstEnd && !overlap);
            Expect("static runs under " + first, staticHeard);
            if (silent) Expect("the static stops with her, and a beat of silence follows", !staticAfter && secondAt - firstEnd > 1f);
        }

        /// <summary>A careful run: hide, harvest quietly, and stop when the numbers say stop.</summary>
        IEnumerator Play(GameRoot root, string prefix, int marguerite, int guild, int wall, int cross)
        {
            AudioDirector.Voice("ch1_wall");
            missed = 0;
            if (root.Game.State.Outcome != Outcome.Playing) yield return Press("restart"); else root.Restart();
            Expect(prefix + " starts a new run", root.Game.State.Turn == 1 && root.Game.State.Outcome == Outcome.Playing);
            var g = root.Game; var b = g.Balance; yield return null;
            Expect(prefix + " restarting stops the last voice", !PlayingClips("ch1_").Contains("ch1_wall")); bool sweepShot = false, postShot = false; int guard = 0;
            var ship = FindAnyObjectByType<MargueriteView>();
            yield return new WaitForSeconds(.4f);
            Expect(prefix + " no Marguerite at the start", !ship.Visible && !g.IsPresent(C.Marguerite));
            yield return Shot(prefix + "_01_arrival");
            yield return On(C.Derelict, "scan");
            while (g.State.Outcome == Outcome.Playing && guard++ < 200)
            {
                if (g.PendingEvent != null)
                {
                    string id = g.State.PendingEventId; var pending = g.PendingEvent;
                    yield return Card(prefix);
                    int pick = id == C.MargueriteEvent ? marguerite : id == C.GuildEvent ? guild : id == C.WallEvent ? wall : id == C.CrossingEvent ? cross : id == C.HumEvent ? 1 : 0;
                    if (g.WhyNotChoose(pick) != null) { Expect($"{prefix} can afford choice {pick} of {id}", false); pick = 0; }
                    bool replies = pending.Choices[pick].Lines.Count > 0;
                    if (id == C.SweepEvent) Expect($"{prefix} the card is read out by one voice (heard in {heard} frames, at most {crowd} at once)", heard > 0 && crowd == 1);
                    yield return Press("choice-" + pick);
                    if (!replies && id != C.CrossingEvent) Expect($"{prefix} {id} is silent once dismissed", PlayingClips("ch1_").Length == 0);
                    yield return new WaitForSeconds(.6f);
                    if (id == C.MargueriteEvent)
                    {
                        Expect(prefix + " Marguerite on the map", ship.Visible);
                        yield return Press("contact-" + C.Marguerite); yield return new WaitForSeconds(1.6f); yield return Shot(prefix + "_marguerite_present"); yield return Press("contact-" + C.Marguerite);
                    }
                    if (id == C.DockedEvent || id == C.SilentEvent || id == C.WarnedEvent)
                    {
                        Expect(prefix + " Marguerite " + (marguerite == 0 ? "docked" : "gone"), ship.Visible == (marguerite == 0) && !g.IsPresent(C.Marguerite));
                        if (root.SelectedNodeId != "") yield return Press("contact-" + root.SelectedNodeId);
                        yield return new WaitForSeconds(6f); yield return Shot(prefix + "_marguerite_after"); Debug.Log($"SMOKE {prefix} Marguerite gap {ship.Gap:F2}");
                    }
                    continue;
                }
                if (g.State.Sweep == SweepPhase.Active && !sweepShot) { sweepShot = true; yield return new WaitForSeconds(1.6f); yield return Shot(prefix + "_sweep"); }
                if (guild == 0 && g.State.Turn == 2 && !postShot)
                {
                    postShot = true; yield return Choose(C.Pocket); yield return new WaitForSeconds(1.2f); yield return Shot(prefix + "_post_before");
                    yield return Press("post"); Expect(prefix + " post deployed", g.HasPost(C.Pocket)); yield return new WaitForSeconds(1.8f); yield return Shot(prefix + "_post_after");
                }
                if (guild == 0 && g.State.Turn == 3 && g.State.ActionsLeft == b.ActionsPerTurn) { Expect(prefix + " post gives two turns' notice", g.SweepEta == 2); yield return Shot(prefix + "_post_notice"); }
                float limit = g.State.Sweep == SweepPhase.Active ? 70f : g.SweepEta > 0 ? 84f - g.PingForecast : 72f;
                bool hidden = g.State.LocationId == C.Pocket; string where = null, what = null;
                if (g.SweepEta > 0 && !hidden && g.State.Signature + g.PingForecast > 80f) (where, what) = (C.Pocket, "drift");
                else if (g.State.Signature + g.Forecast(b.QuietNoise) <= limit)
                {
                    int fuel = b.CrossingIsotopes + (b.TurnsToSurvive - g.State.Turn) * g.Upkeep;
                    bool wantFuel = g.State.Isotopes < 6 || g.State.Isotopes < fuel && g.State.Alloy >= b.CrossingAlloy * (g.State.Isotopes / (float)fuel);
                    (where, what) = wantFuel && g.HasFlag(Flags.SharedCoordinates) && g.WhyNotTrade(C.Guild) == null ? (C.Guild, "trade") : (wantFuel ? C.Pocket : C.Derelict, "harvest");
                }
                else if (!hidden && g.State.Isotopes > 6) (where, what) = (C.Pocket, "drift");
                string no = what == "drift" ? g.WhyNotDrift(where) : what == "harvest" ? g.WhyNotHarvest(where) : null;
                if (what == null || no != null) yield return Press("end-turn");
                else { yield return On(where, what); if (what == "harvest") yield return Press("quiet"); }
                yield return new WaitForSeconds(.15f);
            }
            yield return new WaitForSeconds(.8f);
            yield return Shot(prefix + "_ending");
            Expect(prefix + " needed no help", missed == 0);
            Debug.Log($"SMOKE {prefix} outcome {g.State.Outcome} on turn {g.State.Turn}: {g.EndingSummary}");
        }

        // ---- Playing by hand: a finger in portrait, a mouse in landscape ----

        Touchscreen finger; Mouse mouse; int touches = 100, missed;
        readonly System.Collections.Generic.List<int> answers = new System.Collections.Generic.List<int>();

        void Point(Vector2 at, bool down, bool begins)
        {
            if (finger != null) InputSystem.QueueStateEvent(finger, new TouchState { touchId = touches, position = at, phase = begins ? TouchPhase.Began : TouchPhase.Ended });
            else InputSystem.QueueStateEvent(mouse, new MouseState { position = at }.WithButton(MouseButton.Left, down));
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
            var ui = FindAnyObjectByType<UIDocument>().rootVisualElement;
            for (int i = 0; i < 14; i++) yield return null; // a card ignores presses until it has been seen
            yield return new WaitForSeconds(.22f); // a panel finishes easing in
            var b = ui.Q<Button>(name);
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

        IEnumerator Choose(string contact) { if (GameRoot.Instance.SelectedNodeId != contact) yield return Press("contact-" + contact); }
        IEnumerator On(string contact, string action) { yield return Choose(contact); yield return Press(action); }

        // ---- Real input, sent through the Input System as a device would ----

        static void Check(string what, bool ok)
        {
            Debug.Log($"SMOKE input {(ok ? "ok  " : "FAIL")} {what}{(Application.isFocused ? "" : " (window not focused)")}");
        }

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
            var root = FindAnyObjectByType<UIDocument>().rootVisualElement;
            var button = root.Q<Button>(name);
            if (button == null) return Vector2.zero;
            var c = button.worldBound.center;
            float scale = Screen.width / root.panel.visualTree.worldBound.width;
            return new Vector2(c.x * scale, Screen.height - c.y * scale);
        }

        static bool TapContact(GameRoot root)
        {
            var b = FindAnyObjectByType<UIDocument>().rootVisualElement.Q<Button>("contact-" + C.Pocket);
            using (var e = NavigationSubmitEvent.GetPooled()) { e.target = b; b.SendEvent(e); }
            return root.SelectedNodeId == C.Pocket;
        }

        IEnumerator CheckInput(GameRoot root)
        {
            var cam = Camera.main; var orbit = cam.GetComponent<OrbitCamera>();
            var screen = InputSystem.AddDevice<Touchscreen>(); var keys = InputSystem.AddDevice<Keyboard>();
            var g = root.Game;
            Vector2 At(string id) => cam.WorldToScreenPoint(GameRoot.ToWorld(g.Node(id).Position));

            yield return Tap(screen, 1, At(C.Derelict));
            Check("tap selects a node", root.SelectedNodeId == C.Derelict);
            yield return null;
            yield return Tap(screen, 2, ButtonAt("scan"));
            Check("tap Scan", g.NodeStateOf(C.Derelict).Scanned && root.SelectedNodeId == C.Derelict);
            Check("the hum waits for the arrival line", g.State.PendingEventId == C.HumEvent && !hud.CardVisible && hud.SubtitleVisible);
            if (g.PendingEvent == null) { InputSystem.RemoveDevice(screen); InputSystem.RemoveDevice(keys); yield break; }
            yield return new WaitForSeconds(1f);
            yield return Shot("00_card_waiting");
            // An impatient double tap on the prompt itself, which is where the choices are about to be.
            var prompt = new Vector2(Screen.width * .5f, Screen.height * .1f);
            yield return Tap(screen, 11, prompt); yield return Tap(screen, 16, prompt);
            Check("a tap skips to the waiting card", hud.CardVisible);
            Check("a double tap decides nothing", g.State.PendingEventId == C.HumEvent);
            Check("skipping keeps the selection", root.SelectedNodeId == C.Derelict);
            yield return Card("00");
            yield return Tap(screen, 6, ButtonAt("choice-1"));
            Check("tap a card's choice", g.HasFlag(Flags.CutDerelict) && g.PendingEvent == null);
            yield return null;
            int alloy = g.State.Alloy;
            yield return Key(keys, UnityEngine.InputSystem.Key.Digit2);
            yield return Key(keys, UnityEngine.InputSystem.Key.Digit1);
            Check("keys 2 then 1 harvest quietly", g.State.Alloy > alloy);
            yield return Key(keys, UnityEngine.InputSystem.Key.Space);
            Check("Space ends the turn", g.State.Turn == 2);

            g.State.Alloy = 40; // enough to try every new control
            yield return Tap(screen, 7, ButtonAt("post"));
            Check("tap Listening post", g.HasPost(C.Derelict));
            root.Select(null); yield return null; yield return null;
            // The tightest case: a sweep warning, long orders and a subtitle all on screen with the list open.
            int nextSweep = g.State.NextSweepTurn; g.State.NextSweepTurn = g.State.Turn + 1;
            yield return Tap(screen, 13, ButtonAt("refit"));
            int purse = g.State.Alloy; g.State.Alloy = 0; root.Select(null); yield return null;
            yield return Tap(screen, 14, ButtonAt("refit-" + C.LayeredBaffles));
            Check("a refused tap says why", FindAnyObjectByType<UIDocument>().rootVisualElement.Q<Label>("hint").text == "Needs 10 alloy.");
            yield return new WaitForSeconds(.4f); yield return Shot("00_refused"); g.State.Alloy = purse; yield return Tap(screen, 15, ButtonAt("refit")); root.Select(null); yield return null; yield return null;
            yield return Tap(screen, 8, ButtonAt("refit"));
            yield return null;
            Check("tap Refit opens the list", FindAnyObjectByType<UIDocument>().rootVisualElement.Q("refit-list").resolvedStyle.display == DisplayStyle.Flex);
            yield return new WaitForSeconds(1.5f);
            yield return Shot("00_refit_open");
            var ui = FindAnyObjectByType<UIDocument>().rootVisualElement;
            Check("the open list leaves End Turn on screen", ui.Q("end-turn").worldBound.yMax <= ui.Q("safe").worldBound.yMax && ui.Q("sheet").worldBound.yMin >= ui.Q("top").worldBound.yMax - 1f);
            g.State.NextSweepTurn = nextSweep;
            yield return Tap(screen, 9, ButtonAt("refit-" + C.LayeredBaffles));
            Check("tap a module fits it", g.IsInstalled(C.LayeredBaffles) && !g.IsInstalled("matte_baffles"));
            yield return Shot("00_refit_fitted");
            bool wasOpen = FindAnyObjectByType<UIDocument>().rootVisualElement.Q("refit-list").resolvedStyle.display == DisplayStyle.Flex;
            yield return Key(keys, UnityEngine.InputSystem.Key.R);
            Check("key R closes the list", wasOpen && FindAnyObjectByType<UIDocument>().rootVisualElement.Q("refit-list").resolvedStyle.display == DisplayStyle.None);
            bool muted = AudioDirector.Muted;
            yield return Tap(screen, 10, ButtonAt("mute"));
            bool tapped = AudioDirector.Muted != muted;
            Check("tap Sound mutes everything", tapped);
            yield return Key(keys, UnityEngine.InputSystem.Key.M);
            Check("key M switches it back", tapped && AudioDirector.Muted == muted);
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

            var mouse = InputSystem.AddDevice<Mouse>();
            yield return new WaitForSeconds(1f);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = ButtonAt("scan") });
            yield return new WaitForSeconds(.3f);
            var tip = FindAnyObjectByType<UIDocument>().rootVisualElement.Q("tooltip");
            Check("hover shows a tooltip", tip.resolvedStyle.display == DisplayStyle.Flex && tip.Q<Label>("tooltip-text").text.Length > 0);
            yield return Shot("00_tooltip");
            var p = At(C.Guild);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = p }); yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = p }.WithButton(MouseButton.Left)); yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = p }); yield return null; yield return null;
            Check("mouse click selects a node", root.SelectedNodeId == C.Guild);
            before = orbit.DistanceGoal;
            for (int i = 0; i < 5; i++) { InputSystem.QueueStateEvent(mouse, new MouseState { position = p, scroll = new Vector2(0, 3) }); yield return null; yield return null; }
            InputSystem.QueueStateEvent(mouse, new MouseState { position = p });
            yield return new WaitForSeconds(1f);
            Check("scroll zooms in", orbit.DistanceGoal < before - 1f);
            Check("contact button selects", TapContact(root));
            orbit.ResetView();
            InputSystem.RemoveDevice(mouse); InputSystem.RemoveDevice(keys);
            yield return new WaitForSeconds(1f);
        }

        /// <summary>Every word on screen must fit its box and the screen. Reports what does not.</summary>
        static void CheckLayout(string shot)
        {
            var ui = FindAnyObjectByType<UIDocument>().rootVisualElement; var bounds = ui.panel.visualTree.worldBound;
            // Text must also keep clear of the notch and the home indicator.
            if (Screen.height > Screen.width) bounds = Rect.MinMaxRect(bounds.xMin, bounds.height * 59f / 932f, bounds.xMax, bounds.height * (932f - 34f) / 932f);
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
            var refits = ui.Q<ScrollView>("refit-list");
            if (refits.resolvedStyle.display == DisplayStyle.Flex && refits.contentContainer.layout.height > refits.contentViewport.layout.height + 1f) bad += $" [refit list {refits.contentViewport.layout.height:F0} of {refits.contentContainer.layout.height:F0}]";
            var list = ui.Q("card-layer").resolvedStyle.display == DisplayStyle.Flex ? ui.Q("card-layer").Q<ScrollView>() : null;
            if (list != null && list.contentContainer.layout.height > list.contentViewport.layout.height + 1f) bad += " [card needs scrolling]";
            if (bad != "") Debug.Log($"SMOKE layout FAIL {shot}:{bad.Replace("\n", " / ")}");
        }

        IEnumerator Shot(string name)
        {
            CheckLayout(name);
            yield return new WaitForEndOfFrame();
            var t = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), t.EncodeToPNG());
            Destroy(t);
        }
    }
}
