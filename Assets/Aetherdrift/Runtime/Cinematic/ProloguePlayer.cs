using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Aetherdrift.Cinematic
{
    /// <summary>Runs the prologue: clock, voice, subtitles, title, skip, and the way into the game.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class ProloguePlayer : MonoBehaviour
    {
        const string GameScene = "EmeraldShallows";
        const float Picture = 2.39f;

        public PrologueDirector Director;
        public UIDocument Titles;

        /// <summary>Automated captures: ignore saves, and end without loading the game.</summary>
        public static bool Captured;
        public bool Running { get; private set; }
        public float Now { get; private set; }
        public bool Leaving { get; private set; }
        public bool SkipShown => skipUntil > Time.unscaledTime;
        public event Action Finished;

        struct Line { public string Text; public float From, To; }
        readonly List<Line> lines = new List<Line>();
        VisualElement top, bottom, black, words;
        Label subtitle, title, chapter, skip;
        bool scored;
        int spoken, quiet; float skipUntil = -1, heldSince = -1;
        Vector2Int laidOut; Rect safeSeen;

        void Awake()
        {
            var args = Environment.GetCommandLineArgs();
            if (EndingCapture.Wanted) { enabled = false; Director.enabled = false; Director.Main.enabled = false; EndingCapture.Begin(); return; }
            Captured = Array.IndexOf(args, "-prologue") >= 0;
            Application.targetFrameRate = 120;
            if (!Captured && (Array.IndexOf(args, "-smoke") >= 0 && Array.IndexOf(args, "-intro") < 0 || SaveStore.Load() != null)) { enabled = false; Director.enabled = false; Director.Main.enabled = false; SceneManager.LoadScene(GameScene); return; }
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            // The film moves slowly under grain; steady frames matter more here than the last pixel.
            var urp = UniversalRenderPipeline.asset;
            if (!Application.isEditor && urp != null) { scaled = urp; fullScale = urp.renderScale; urp.renderScale = Mathf.Min(fullScale, Mathf.Sqrt((Application.isMobilePlatform ? 1.9e6f : 3.4e6f) / Mathf.Max(1, Screen.width * Screen.height))); }
        }

        UniversalRenderPipelineAsset scaled; float fullScale;
        void OnDestroy() { if (scaled != null) scaled.renderScale = fullScale; }

        IEnumerator Start()
        {
            var root = Titles.rootVisualElement; T Q<T>(string n) where T : VisualElement => root.Q<T>(n);
            top = Q<VisualElement>("bar-top"); bottom = Q<VisualElement>("bar-bottom"); black = Q<VisualElement>("black"); words = Q<VisualElement>("words");
            subtitle = Q<Label>("subtitle"); title = Q<Label>("title"); chapter = Q<Label>("chapter"); skip = Q<Label>("skip");
            black.style.opacity = 1; Layout();
            // Draw every shot once behind black, so no cut has to wait for the GPU to compile it.
            foreach (float t in new[] { 9f, 17f, 21f, 27f, 32f, 38f, 47f, 58f, 67f, 78f, 82f, 89f, 94f, 101f }) { Director.Evaluate(t, Screen.width, Screen.height); yield return null; }
            Director.Evaluate(0, Screen.width, Screen.height); yield return null; yield return null;
            Begin(StartAt());
        }

        static float StartAt()
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-prologuefrom");
            return i >= 0 && i + 1 < a.Length && float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float t) ? t : 0;
        }

        void Begin(float from)
        {
            if (from <= 0) AudioDirector.Music("prologue");
            while (spoken < Director.Cues.Length && Director.Cues[spoken].At < from) spoken++;
            scored = from <= 0; while (quiet < AudioDirector.PrologueStationsLost.Length && Lead(quiet) < from) quiet++;
            Now = from; Running = true;
        }

        void Update()
        {
            Layout();
            if (!Running || Leaving) return;
            Tick(); Speak(); Stations(); Input();
            Director.Evaluate(Now, Screen.width, Screen.height);
            Show(Now);
            if (Now >= PrologueDirector.Length) Leave();
        }

        /// <summary>
        /// The score is the master clock. Its position moves in buffer-sized steps, so the picture runs on frame time and leans towards it;
        /// after a stall or a trip to the background it jumps to where the sound is. With no score it runs on unscaled time.
        /// </summary>
        void Tick()
        {
            float next = Now + Mathf.Min(Time.unscaledDeltaTime, .5f), sound = scored && AudioDirector.CurrentCue == "prologue" && !AudioDirector.CueFinished ? AudioDirector.MusicTime : -1f;
            if (sound > 0f && sound < PrologueDirector.Length - .1f) { float off = sound - next; next = Mathf.Abs(off) > .20f ? sound : next + off * .04f; Drift = off; }
            Now = Mathf.Max(Now, next);
        }
        /// <summary>How far the picture last was from the score, in seconds.</summary>
        public float Drift { get; private set; }

        static float Lead(int i) => AudioDirector.PrologueStationsLost[i] - AudioDirector.StationSilenceLead;
        void Stations()
        {
            while (quiet < AudioDirector.PrologueStationsLost.Length && Now >= Lead(quiet)) { if (Now - Lead(quiet) < .3f) AudioDirector.Sfx("station_silence", .4f); quiet++; }
        }

        // ---- Words ---------------------------------------------------------

        void Speak()
        {
            while (spoken < Director.Cues.Length && Now >= Director.Cues[spoken].At)
            {
                var cue = Director.Cues[spoken++];
                if (Now - cue.At > 2f) continue;                       // the moment passed while we were away
                Lay(cue, AudioDirector.Voice(cue.Id));
            }
        }

        // Where each sentence starts in the recordings, measured from the masters. Used only while a recording still has this length.
        static readonly Dictionary<string, (float length, float[] starts)> Spoken = new Dictionary<string, (float, float[])>
        {
            ["pro_01"] = (11.27f, new[] { 0, 4.76f, 9.01f }), ["pro_02"] = (3.18f, new[] { 0f }), ["pro_03"] = (10.63f, new[] { 0, 2.83f, 4.23f, 5.63f, 6.82f, 8.24f }), ["pro_04"] = (6.12f, new[] { 0, 3.44f, 4.78f }),
            ["pro_05"] = (6.57f, new[] { 0, 4.09f }), ["pro_06"] = (1.71f, new[] { 0f }), ["pro_07"] = (5.50f, new[] { 0, 1.90f, 4.34f }), ["pro_08"] = (7.43f, new[] { 0, 3.83f, 6.18f })
        };

        /// <summary>One sentence at a time, at its measured moment. Without a measured recording, its share of the length follows its letters and pauses.</summary>
        void Lay(PrologueDirector.Cue cue, float length)
        {
            var parts = Sentences(cue.Text, out var weight, out var first); float sum = 0; foreach (float w in weight) sum += w;
            float room = spoken < Director.Cues.Length ? Director.Cues[spoken].At - cue.At - .3f : 9f;
            bool recorded = length > .1f; if (!recorded) length = Mathf.Min(sum / 15f + parts.Count * .55f, room);
            lines.Clear(); float at = cue.At;
            if (recorded && Spoken.TryGetValue(cue.Id, out var known) && Mathf.Abs(known.length - length) < .25f && first[first.Count - 1] < known.starts.Length)
            {
                for (int i = 0; i < parts.Count; i++) lines.Add(new Line { Text = parts[i], From = cue.At + known.starts[first[i]] - (i > 0 ? .08f : 0), To = i + 1 < parts.Count ? cue.At + known.starts[first[i + 1]] - .08f : cue.At + length + .6f });
                return;
            }
            for (int i = 0; i < parts.Count; i++)
            {
                float d = length * weight[i] / sum; bool last = i == parts.Count - 1;
                lines.Add(new Line { Text = parts[i], From = at, To = last ? at + Mathf.Max(d, 1.2f) + .9f : at + d }); at += d;
            }
        }

        public static List<string> Sentences(string text, out List<float> weight, out List<int> first)
        {
            var o = new List<string>(); weight = new List<float>(); first = new List<int>(); int from = 0, ended = 0; bool rest = false;
            for (int i = 0; i < text.Length; i++)
            {
                bool pause = text[i] == '|', end = (text[i] == '.' || text[i] == '?') && (i + 1 == text.Length || text[i + 1] == ' ');
                if (!pause && !end && i + 1 < text.Length) continue;
                string s = text.Substring(from, i - from + (pause ? 0 : 1)).Trim(); from = i + 1; int index = ended; if (end) ended++;
                if (pause && weight.Count > 0) { weight[weight.Count - 1] += 9; rest = true; }   // the silence belongs to the line before it
                if (s.Length == 0) continue;
                // Very short sentences share a line: "Then Titan. Then Ceres."
                if (!pause && !rest && o.Count > 0 && o[o.Count - 1].Length + s.Length < 34) { o[o.Count - 1] += " " + s; weight[weight.Count - 1] += s.Length + 5; }
                else { o.Add(s); weight.Add(s.Length + 5); first.Add(index); }
                rest = pause;
            }
            return o;
        }

        void Show(float t)
        {
            string text = ""; float a = 0;
            foreach (var l in lines) if (t >= l.From && t < l.To) { text = l.Text; a = Mathf.Min(1, Mathf.Min((t - l.From) / .12f, (l.To - t) / .25f)); }
            if (text != "" && subtitle.text != text) subtitle.text = text;
            subtitle.style.opacity = a;
            float In(float from, float to) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, t));
            title.style.opacity = In(106.05f, 107.1f) * (1 - In(110.6f, 111.7f)); chapter.style.opacity = In(108.0f, 109.0f) * (1 - In(110.6f, 111.7f));
            title.style.letterSpacing = unit * Mathf.Lerp(.30f, .42f, Mathf.InverseLerp(106, 112, t)) * titleSize;
            black.style.opacity = t < 4f || t > 111.9f ? 1 : 0;
            skip.style.opacity = Mathf.MoveTowards(skip.resolvedStyle.opacity, SkipShown ? 1 : 0, Time.unscaledDeltaTime * 5);
        }

        /// <summary>Letterbox, as fractions of the screen's height. Portrait keeps a taller picture and gives the words the space below.</summary>
        public static (float top, float bottom) Bars(float aspect)
        {
            if (aspect < 1f) return (.10f, .19f);
            float each = Mathf.Max(0, (1 - aspect / Picture) * .5f); return (each, each);
        }

        float unit = 40, titleSize = 3;

        void Layout()
        {
            var size = new Vector2Int(Screen.width, Screen.height); var safe = HudController.SafeAreaOverride ?? Screen.safeArea;
            if (top == null || (size == laidOut && safe == safeSeen)) return;
            laidOut = size; safeSeen = safe; float w = size.x, h = size.y, scale = 1; bool tall = w < h; var (a, b) = Bars(w / h);
            float dpi = Screen.dpi > 0 ? Screen.dpi : 160;
            // Never smaller than 17 points on a phone; on a large screen it follows the picture.
            unit = Mathf.Max(tall ? w * .044f : h * .030f, Application.isMobilePlatform ? dpi / 163f * 17f : 0) / scale; titleSize = tall ? 1.55f : 3.0f;
            top.style.height = h * a; bottom.style.height = h * b;
            float left = safe.xMin, right = w - safe.xMax, under = safe.yMin;
            float side = Mathf.Max(Mathf.Max(left, right) + unit, tall ? w * .07f : w * .18f);
            words.style.left = side; words.style.right = side;
            if (tall) { words.style.top = h * (1 - b) + unit * .7f; words.style.bottom = StyleKeyword.Auto; }
            else { words.style.top = StyleKeyword.Auto; words.style.bottom = Mathf.Max(under + unit * .4f, h * b * .5f - unit * .75f); }
            subtitle.style.fontSize = unit; title.style.fontSize = unit * titleSize; chapter.style.fontSize = unit * (tall ? 1.1f : 1.25f); chapter.style.marginTop = unit * .9f; title.parent.style.bottom = h * (tall ? .36f : .34f);      // the name stands in the empty sky over the ship
            skip.style.fontSize = unit * .85f; skip.style.right = right + unit * 1.4f; skip.style.top = (h - safe.yMax) + unit * 1.1f;
        }

        // ---- Skip ----------------------------------------------------------

        void Input()
        {
            var k = Keyboard.current; var m = Mouse.current; var s = Touchscreen.current; var g = Gamepad.current;
            bool down = k != null && (k.escapeKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) || m != null && m.leftButton.wasPressedThisFrame || s != null && s.primaryTouch.press.wasPressedThisFrame || g != null && g.buttonSouth.wasPressedThisFrame;
            bool held = k != null && (k.escapeKey.isPressed || k.spaceKey.isPressed) || m != null && m.leftButton.isPressed || s != null && s.primaryTouch.press.isPressed || g != null && g.buttonSouth.isPressed;
            float now = Time.unscaledTime;
            if (down) { if (SkipShown) { Leave(); return; } skipUntil = now + 3.5f; heldSince = now; }
            if (!held) heldSince = -1; else if (heldSince >= 0 && now - heldSince > .8f) Leave();
        }

        void Leave() { if (!Leaving) { Leaving = true; StartCoroutine(Go()); } }

        IEnumerator Go()
        {
            bool early = Now < PrologueDirector.Length - .5f; AudioDirector.StopVoice();
            Debug.Log($"PROLOGUE leaving at {Now:F1}, {(early ? "skipped" : "finished")}");
            if (early)
            {
                AudioDirector.Music("shallows");
                float from = Mathf.Max(0, black.resolvedStyle.opacity);
                for (float x = 0; x < 1; x += Time.unscaledDeltaTime / .7f) { black.style.opacity = Mathf.Lerp(from, 1, x); subtitle.style.opacity = Mathf.Min(subtitle.resolvedStyle.opacity, 1 - x); title.style.opacity = Mathf.Min(title.resolvedStyle.opacity, 1 - x); chapter.style.opacity = Mathf.Min(chapter.resolvedStyle.opacity, 1 - x); skip.style.opacity = 1 - x; yield return null; }
                black.style.opacity = 1; yield return null;
            }
            Finished?.Invoke();
            if (Captured && Finished != null) yield break;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            // Hold black over the load, then lift it from the game's first frames.
            var veil = Titles.gameObject.AddComponent<PrologueVeil>(); Titles.transform.SetParent(null); DontDestroyOnLoad(Titles.gameObject);
            black.style.opacity = 1; title.style.opacity = 0; chapter.style.opacity = 0; subtitle.style.opacity = 0; skip.style.opacity = 0; top.style.height = 0; bottom.style.height = 0; veil.Black = black;
            Titles.sortingOrder = 1000;
            SceneManager.LoadScene(GameScene);
        }
    }

    /// <summary>The fade that carries over from the prologue into the game.</summary>
    public sealed class PrologueVeil : MonoBehaviour
    {
        public VisualElement Black;
        IEnumerator Start()
        {
            for (int i = 0; i < 6; i++) yield return null;
            for (float x = 0; x < 1; x += Mathf.Min(Time.unscaledDeltaTime, .05f) / 1.4f) { Black.style.opacity = 1 - Mathf.SmoothStep(0, 1, x); yield return null; }
            Destroy(gameObject);
        }
    }
}
