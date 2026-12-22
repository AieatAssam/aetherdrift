using System;
using System.Collections;
using System.Collections.Generic;
using Aetherdrift.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Aetherdrift.Cinematic
{
    /// <summary>Runs an ending film: clock, voice, subtitles, sounds, skip, and the black that waits for the end card.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class EndingPlayer : MonoBehaviour
    {
        public EndingDirector Director;
        public UIDocument Titles;

        public bool Running { get; private set; }
        public float Now { get; private set; }
        public bool Leaving { get; private set; }
        public bool SkipShown => skipUntil > Time.unscaledTime;
        /// <summary>How far the picture last was from the score, in seconds.</summary>
        public float Drift { get; private set; }
        /// <summary>Captures start late, or end without telling the game.</summary>
        internal static float StartAt; internal static Action Captured;

        struct Line { public string Text; public float From, To; }
        readonly List<Line> lines = new List<Line>(); readonly List<EndingDirector.Cue> cues = new List<EndingDirector.Cue>();
        VisualElement top, bottom, black, words; Label subtitle, skip;
        string cue; bool scored, cut; int next; float skipUntil = -1, heldSince = -1, unit = 40; Vector2Int laidOut; Rect safeSeen;
        UniversalRenderPipelineAsset scaled; float fullScale;

        void Awake()
        {
            Application.targetFrameRate = 120; Screen.sleepTimeout = SleepTimeout.NeverSleep; Titles.panelSettings.sortingOrder = 100;     // the film before this one may have left it lowered
            var urp = UniversalRenderPipeline.asset;
            if (!Application.isEditor && urp != null) { scaled = urp; fullScale = urp.renderScale; urp.renderScale = Mathf.Min(fullScale, Mathf.Sqrt((Application.isMobilePlatform ? 1.9e6f : 3.4e6f) / Mathf.Max(1, Screen.width * Screen.height))); }
        }
        void OnDestroy() { if (scaled != null) scaled.renderScale = fullScale; }

        /// <summary>Which rows of the table this voyage hears. Rows for other choices stay silent.</summary>
        public static List<EndingDirector.Cue> Chosen(EndingDirector.Cue[] all, EndingId ending, EndingFacts f)
        {
            var o = new List<EndingDirector.Cue>(); string places = f.Places; char sold = f.Betrayed == "cinder" ? 'd' : f.Betrayed == "choir" ? 'o' : 't';
            float At(string group, int place, float otherwise)
            {
                // The table gives each fleet's line one time; which place a fleet stands in depends on who came. The first row at or after a place's time sets that place.
                float best = otherwise; foreach (var c in all) if (c.Kind == "voice" && c.Id.StartsWith(group) && Mathf.Abs(c.At - otherwise) < 1.6f) { best = c.At; break; }
                return best;
            }
            foreach (var row in all)
            {
                var c = row; string id = c.Id; if (c.Kind != "voice" && c.Kind != "sfx" || !f.Hears(id)) continue;
                if (id == "end_read" || id == "end_kept" || id == "end_burned") { if (id != f.ListLine) continue; }
                else if (id == "end_found" || id == "end_twice" || id == "end_open" || id == "end_chapel") { if (id != f.BrotherLine(ending)) continue; }
                else if (id.StartsWith("judas_call_")) { if (id[id.Length - 1] != sold) continue; }
                else if (id == "choir_ropes" && ending == EndingId.Judas) { if (sold != 'o') continue; }
                else if (id == "kiln_torches" && ending == EndingId.Judas) { if (sold != 'd') continue; }
                else if (id == "film_judas_ines") { if (!f.Answered) continue; }
                else if (id.StartsWith("ch4_judas_call_")) { if (id[id.Length - 1] != sold) continue; }
                else if (id.StartsWith("film_broker_dark_") || id.StartsWith("film_broker_here_"))
                {
                    int place = places.IndexOf(id[id.Length - 1]); if (place < 0) continue; bool dark = id.Contains("dark");
                    if (o.Exists(x => x.Id == id)) continue; c.At = At(dark ? "film_broker_dark_" : "film_broker_here_", place, dark ? new[] { 26.5f, 33.5f, 40.5f }[place] : new[] { 48.5f, 51.5f, 54.8f }[place]);
                }
                o.Add(c);
            }
            o.Sort((a, b) => a.At.CompareTo(b.At)); return o;
        }

        IEnumerator Start()
        {
            var root = Titles.rootVisualElement; T Q<T>(string n) where T : VisualElement => root.Q<T>(n);
            top = Q<VisualElement>("bar-top"); bottom = Q<VisualElement>("bar-bottom"); black = Q<VisualElement>("black"); words = Q<VisualElement>("words"); subtitle = Q<Label>("subtitle"); skip = Q<Label>("skip");
            Q<Label>("title").style.display = DisplayStyle.None; Q<Label>("chapter").style.display = DisplayStyle.None; black.style.opacity = 1; Layout();
            if (EndingFilm.Playing != EndingId.None) Director.Facts = EndingFilm.Facts;
            cues.AddRange(Chosen(Director.Cues, Director.Ending, Director.Facts)); cue = EndingFilm.CueOf(Director.Ending);
            Prepare();
            // Draw every shot once behind black, so no cut has to wait for the GPU.
            foreach (float t in Director.Reel.Warm) { Director.Evaluate(t, Screen.width, Screen.height); yield return null; }
            Director.Evaluate(0, Screen.width, Screen.height); yield return null; yield return null;
            float from = StartAt; StartAt = 0; while (next < cues.Count && cues[next].At < from) next++; foreach (var e in effects) e.Booked = e.Cue.At < from;
            scored = from <= 0; if (scored) { if (AudioDirector.CurrentCue == cue) AudioDirector.Music(""); AudioDirector.Music(cue); }
            Now = from; Running = true;
        }

        void Update()
        {
            if (top == null) return; Layout(); if (!Running || Leaving) return;
            Tick(); Sound(); Speak(); Input(); Director.Evaluate(Now, Screen.width, Screen.height); Show(Now); if (Now >= Director.Length) Leave();
        }

        /// <summary>
        /// The score is the master clock, as in the prologue: the picture runs on frame time and leans towards it. A score shorter than the film
        /// hands the clock over when it ends; with no score at all the film runs on unscaled time.
        /// </summary>
        void Tick()
        {
            float to = Now + Mathf.Min(Time.unscaledDeltaTime, .5f), sound = scored && AudioDirector.CurrentCue == cue && !AudioDirector.CueFinished ? AudioDirector.MusicTime : -1f;
            if (sound > 0f && !(sound < to - 3f)) { float off = sound - to; to = Mathf.Abs(off) > .20f ? sound : to + off * .04f; Drift = off; } else Drift = 0;
            Now = Mathf.Max(Now, to);
        }

        readonly List<(string Id, float Until)> speaking = new List<(string, float)>();
        /// <summary>For the check only: this line behaves as if its recording were gone.</summary>
        public static string Missing;

        void Speak()
        {
            while (next < cues.Count && Now >= cues[next].At)
            {
                var c = cues[next++]; if (Now - c.At > 2f) continue;                   // the moment passed while we were away
                if (c.Kind == "sfx") { if (!string.IsNullOrEmpty(c.Text)) Lay(c, c.Length); continue; }
                // Heard means spoken to its end. A line with no recording, or one that a skip cuts short, is left for the end card.
                float length = AudioDirector.Voice(c.Id == Missing ? "missing" : c.Id); if (length > .1f) speaking.Add((c.Id, Now + length - .1f)); Lay(c, length);
            }
            speaking.RemoveAll(x => { if (Now < x.Until) return false; EndingFilm.Heard.Add(x.Id); return true; });
            // The call that breaks off at the stop has been heard as far as anybody will hear it.
            if (!cut && Director.Ending == EndingId.Judas && Now >= EndingJudas.Stop) { foreach (var x in speaking) EndingFilm.Heard.Add(x.Id); speaking.Clear(); cut = true; if (Now < EndingJudas.Stop + 1.5f) AudioDirector.StopVoice(); lines.Clear(); }
        }

        // ---- Effects -------------------------------------------------------
        // They run on the audio clock, not on frames: booked a little ahead, and cut on the sample where the film goes silent.

        sealed class Effect { public EndingDirector.Cue Cue; public AudioSource Source; public bool Booked; }
        readonly List<Effect> effects = new List<Effect>();
        /// <summary>From here on nothing but a voice may sound. The hall gets half a second in the Ghost.</summary>
        static float Silence(EndingId e) => e == EndingId.Ghost ? 40f : e == EndingId.Apex ? EndingApex.Stop : e == EndingId.Judas ? EndingJudas.Stop : float.MaxValue;

        void Prepare()
        {
            // Whatever the game left running, ambience above all, has no place in a film.
            AudioDirector.Tension(0); AudioDirector.Pressure(0);
            foreach (var s in FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude)) { if (s.name.StartsWith("Loop ")) { AudioDirector.Loop(s.name.Substring(5), 0); s.Stop(); } else if (s.name.StartsWith("Sfx ")) s.Stop(); }
            foreach (var c in cues)
            {
                if (c.Kind != "sfx") continue; var clip = Resources.Load<AudioClip>("Audio/Sfx/" + c.Id); if (clip == null) continue; clip.LoadAudioData();
                var s = gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0; s.priority = 64; s.clip = clip; s.volume = c.Volume > 0 ? c.Volume : .8f; s.pitch = c.Pitch > 0 ? c.Pitch : 1; effects.Add(new Effect { Cue = c, Source = s });
            }
        }

        void Sound()
        {
            float film = scored && AudioDirector.CurrentCue == cue && !AudioDirector.CueFinished && AudioDirector.MusicTime > 0 ? AudioDirector.MusicTime : Now; double zero = AudioSettings.dspTime - film; float end = Silence(Director.Ending);
            foreach (var e in effects)
            {
                e.Source.mute = AudioDirector.Muted; float at = e.Cue.At;
                if (e.Cue.Id == "kiln_torches") e.Source.volume = e.Cue.Volume * (1 - Mathf.SmoothStep(0, 1, (Now - 6.5f) / 4.3f));
                if (e.Booked || Now < at - .4f) continue; e.Booked = true; if (Now > at + .5f) continue;       // too late to be true
                e.Source.PlayScheduled(Math.Max(AudioSettings.dspTime, zero + at)); if (at < end) e.Source.SetScheduledEndTime(zero + end);
            }
        }

        /// <summary>One sentence at a time; its share of the recording follows its letters and pauses.</summary>
        void Lay(EndingDirector.Cue c, float length)
        {
            var parts = ProloguePlayer.Sentences(c.Text, out var weight, out _); float sum = 0; foreach (float w in weight) sum += w; float after = Director.Length; foreach (var o in cues) if (o.At > c.At && o.Kind == "voice") { after = o.At; break; }
            if (length <= .1f) length = Mathf.Min(sum / 15f + parts.Count * .55f, Mathf.Max(1.2f, after - c.At - .3f));
            lines.Clear(); float at = c.At; bool heard = c.Starts != null && c.Starts.Length == parts.Count - 1 && c.Kind == "voice" && length > .1f;
            for (int i = 0; i < parts.Count; i++) { float d = heard ? (i < c.Starts.Length ? c.Starts[i] : length) - (i == 0 ? 0 : c.Starts[i - 1]) : length * weight[i] / sum; bool last = i == parts.Count - 1; lines.Add(new Line { Text = parts[i], From = at, To = last ? Mathf.Min(at + Mathf.Max(d, 1.2f) + .9f, after - .05f) : at + d }); at += d; }
        }

        void Show(float t)
        {
            string text = ""; float a = 0; foreach (var l in lines) if (t >= l.From && t < l.To) { text = l.Text; a = Mathf.Min(1, Mathf.Min((t - l.From) / .12f, (l.To - t) / .25f)); }
            if (text != "" && subtitle.text != text) subtitle.text = text; subtitle.style.opacity = a;
            black.style.opacity = t <= 0 ? 1 : 0; skip.style.opacity = Mathf.MoveTowards(skip.resolvedStyle.opacity, SkipShown ? 1 : 0, Time.unscaledDeltaTime * 5);
        }

        void Layout()
        {
            var size = new Vector2Int(Screen.width, Screen.height); var safe = HudController.SafeAreaOverride ?? Screen.safeArea; if (size == laidOut && safe == safeSeen) return;
            laidOut = size; safeSeen = safe; float w = size.x, h = size.y; bool tall = w < h; var (a, b) = ProloguePlayer.Bars(w / h); float dpi = Screen.dpi > 0 ? Screen.dpi : 160;
            unit = Mathf.Max(tall ? w * .044f : h * .030f, Application.isMobilePlatform ? dpi / 163f * 17f : 0); top.style.height = h * a; bottom.style.height = h * b;
            float left = safe.xMin, right = w - safe.xMax, under = safe.yMin, side = Mathf.Max(Mathf.Max(left, right) + unit, tall ? w * .07f : w * .18f); words.style.left = side; words.style.right = side;
            if (tall) { words.style.top = h * (1 - b) + unit * .7f; words.style.bottom = StyleKeyword.Auto; } else { words.style.top = StyleKeyword.Auto; words.style.bottom = Mathf.Max(under + unit * .4f, h * b * .5f - unit * .75f); }
            subtitle.style.fontSize = unit; skip.style.fontSize = unit * .85f; skip.style.right = right + unit * 1.4f; skip.style.top = (h - safe.yMax) + unit * 1.1f;
        }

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
            bool early = Now < Director.Length - .5f; if (early) { AudioDirector.StopVoice(); AudioDirector.Music(""); } else foreach (var x in speaking) EndingFilm.Heard.Add(x.Id); speaking.Clear();
            Debug.Log($"ENDING {Director.Ending} leaving at {Now:F1}, {(early ? "skipped" : "finished")}");
            if (early) for (float x = 0; x < 1; x += Time.unscaledDeltaTime / .7f) { black.style.opacity = x; subtitle.style.opacity = Mathf.Min(subtitle.resolvedStyle.opacity, 1 - x); skip.style.opacity = 1 - x; foreach (var e in effects) e.Source.volume = Mathf.Min(e.Source.volume, 1 - x); yield return null; }
            foreach (var e in effects) e.Source.Stop();
            black.style.opacity = 1; subtitle.style.opacity = 0; skip.style.opacity = 0; yield return null;
            Screen.sleepTimeout = SleepTimeout.SystemSetting; if (Captured != null) { var c = Captured; Captured = null; c(); yield break; }
            // The black outlives this scene, under the HUD, and carries the closing picture with it until the game clears it.
            if (scaled != null) scaled.renderScale = fullScale; var held = Titles.gameObject.AddComponent<EndingBlack>(); held.Hold(Director, black); Titles.transform.SetParent(null); DontDestroyOnLoad(Titles.gameObject); top.style.height = 0; bottom.style.height = 0; Titles.panelSettings.sortingOrder = -10;
            EndingFilm.Finish(early, held);
        }
    }

    /// <summary>
    /// What an ending film leaves under the end card: black, and on it the film's own last picture, once for each way the screen can be held.
    /// They are plain textures, not render targets, so they outlive the scene and a trip to the background.
    /// </summary>
    public sealed class EndingBlack : MonoBehaviour
    {
        public const string Name = "Ending still";
        VisualElement picture; Texture2D wide, tall; bool showing; float up; int shown = -1;

        internal void Hold(EndingDirector film, VisualElement black)
        {
            int a = Mathf.Max(Screen.width, Screen.height), b = Mathf.Min(Screen.width, Screen.height); float k = Mathf.Min(1, 1800f / a); a = Mathf.RoundToInt(a * k); b = Mathf.RoundToInt(b * k);
            wide = Take(film, a, b); tall = Take(film, b, a); picture = new VisualElement { name = "still", pickingMode = PickingMode.Ignore }; var s = picture.style;
            s.position = Position.Absolute; s.left = s.right = s.top = s.bottom = 0; s.opacity = 0; s.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover); s.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center); s.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center); s.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat);
            black.style.opacity = 1; black.Add(picture); Turn();
        }

        public void Show() => showing = true;
        public void Drop() { if (this != null) Destroy(gameObject); }

        void Turn() { int way = Screen.width >= Screen.height ? 1 : 0; if (way == shown) return; shown = way; picture.style.backgroundImage = new StyleBackground(way == 1 ? wide : tall); }
        void Update() { if (picture == null) return; Turn(); if (showing && up < 1) { up = Mathf.Min(1, up + Mathf.Min(Time.unscaledDeltaTime, .05f) / 2f); picture.style.opacity = Mathf.SmoothStep(0, 1, up); } }
        void OnDestroy() { if (picture != null) picture.style.backgroundImage = StyleKeyword.None; if (wide != null) Destroy(wide); if (tall != null) Destroy(tall); }

        /// <summary>Draws the closing picture once, with no bars, and darkens it where the card's words will stand.</summary>
        public static Texture2D Take(EndingDirector film, int w, int h, bool keep = false)
        {
            film.Still(w, h); var cam = film.Main; var before = cam.targetTexture; var active = RenderTexture.active; var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
            cam.targetTexture = rt; for (int i = 0; i < 2; i++) cam.Render(); cam.targetTexture = before; RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = Name, wrapMode = TextureWrapMode.Clamp }; t.ReadPixels(new Rect(0, 0, w, h), 0, 0, false); RenderTexture.active = active; RenderTexture.ReleaseTemporary(rt);
            float gain = film.StillGain; var p = t.GetPixels32(); bool high = h > w; var across = new float[w]; for (int x = 0; x < w; x++) across[x] = high ? 1 : 1 - Mathf.SmoothStep(0, 1, (Mathf.Abs((x + .5f) / w - .5f) - .20f) / .20f);
            for (int y = 0; y < h; y++)
            {
                float down = 1 - (y + .5f) / h, under = high ? Mathf.SmoothStep(0, 1, (down - .22f) / .16f) : Mathf.SmoothStep(0, 1, (down - .26f) / .22f);
                for (int x = 0; x < w; x++) { int i = y * w + x; float k = Mathf.Lerp(.90f, high ? .32f : .36f, under * across[x]) * gain; var c = p[i]; p[i] = new Color32((byte)Mathf.Min(255, c.r * k), (byte)Mathf.Min(255, c.g * k), (byte)Mathf.Min(255, c.b * k), 255); }
            }
            t.SetPixels32(p); t.Apply(false, !keep); return t;
        }
    }
}
