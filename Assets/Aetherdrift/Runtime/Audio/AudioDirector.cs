using System.Collections.Generic;
using UnityEngine;

namespace Aetherdrift
{
    /// <summary>
    /// All sound goes through here. Clips load from Resources/Audio/{Music,Sfx,Voice}/{id}.
    /// A missing clip is silent, never an error, so voice lines can be recorded later.
    /// Creates itself on first use and survives scene loads.
    /// </summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        const string MuteKey = "aetherdrift.mute";
        const int SfxVoices = 16;
        const float VoiceDuck = 0.42f;
        const float SilentLayer = 0.0005f;

        /// <summary>
        /// Seconds into the prologue cue at which Triton, Titan and Ceres fall silent in the score.
        /// The Lantern motif loses one note at each.
        /// </summary>
        public static readonly float[] PrologueStationsLost = { 29f, 33f, 37.5f };
        /// <summary>station_silence carries for this long before it stops, so start it this much before the station goes dark.</summary>
        public const float StationSilenceLead = 2.2f;
        /// <summary>Second at which the prologue score cuts out with the Lantern.</summary>
        public const float PrologueCut = 71f;
        /// <summary>Second of the title hit.</summary>
        public const float PrologueTitle = 106f;

        // ---- Public API ----------------------------------------------------

        /// <summary>
        /// Cross-fades to a cue: prologue, victory, loss, ending_*, a chapter bed (shallows, drift_bed, rim_bed, harbour_bed), or "" for silence.
        /// Beds loop, with a tension and a sweep layer over them; a chapter without its own borrows those of the Shallows.
        /// Repeating the current cue does nothing.
        /// </summary>
        public static void Music(string cue)
        {
            if (cue != null && cue.EndsWith("_bed")) cue = cue.Substring(0, cue.Length - 4);
            if (Get() is { } d) d.PlayCue(cue ?? "");
        }

        /// <summary>0 calm, 1 dread. Blends the layers of the shallows cue.</summary>
        public static void Tension(float level)
        {
            if (Get() is { } d) d.tensionTarget = Mathf.Clamp01(level);
        }

        public static void Sfx(string id, float volume = 1f, float pitch = 1f) => SfxAt(id, volume, pitch, 0f);

        /// <summary>Speaks a line from Story/voice-lines.csv and ducks the music. Returns its length, or 0 if not recorded.</summary>
        public static float Voice(string lineId) => Get() is { } d ? d.Speak(lineId) : 0f;

        /// <summary>True while a recording is really sounding. On a busy device that can be later than the clock says.</summary>
        public static bool Speaking => instance != null && instance.voice.isPlaying;

        public static void StopVoice()
        {
            if (instance != null) instance.voice.Stop();
        }

        /// <summary>The cue playing or fading in now; "" for silence.</summary>
        public static string CurrentCue => instance != null ? instance.cue : "";

        /// <summary>
        /// Position in the current cue in seconds, for syncing picture to sound; -1 when no cue is playing.
        /// A non-looping cue returns its full length once it has finished.
        /// </summary>
        public static float MusicTime => instance != null ? instance.CueTime() : -1f;

        /// <summary>True once a non-looping cue has played to its end.</summary>
        public static bool CueFinished => instance != null && instance.decks[instance.active].Finished;

        /// <summary>Takes all music down to nothing for as long as one sound lasts. Returns its length, or 0 if it is missing.</summary>
        public static float Under(string sfxId)
        {
            if (!(Get() is { } d) || !(d.Load("Sfx", sfxId) is { } clip)) return 0f;
            d.hushedUntil = Time.realtimeSinceStartup + clip.length;
            return clip.length;
        }

        /// <summary>True while the music is held down by Under.</summary>
        public static bool Hushed => instance != null && Time.realtimeSinceStartup < instance.hushedUntil;

        /// <summary>0 normal, 1 the weight of a sweep: the bed and tension layers go dull and far away.</summary>
        public static void Pressure(float level)
        {
            if (Get() is { } d) d.pressureTarget = Mathf.Clamp01(level);
        }

        /// <summary>Fades a looping sound (derelict_hum, radio_static) to a volume. 0 fades it out and stops it.</summary>
        public static void Loop(string id, float volume)
        {
            if (Get() is { } d) d.SetLoop(id, Mathf.Clamp01(volume));
        }

        /// <summary>As Sfx, with a stereo position from -1 (left) to 1 (right).</summary>
        public static void SfxAt(string id, float volume, float pitch, float pan)
        {
            if (Get() is { } d) d.PlaySfx(id, volume, pitch, pan);
        }

        /// <summary>Silences everything. Remembered between runs.</summary>
        public static bool Muted
        {
            get => muted ??= PlayerPrefs.GetInt(MuteKey, 0) != 0;
            set
            {
                if (Muted == value) return;
                muted = value;
                PlayerPrefs.SetInt(MuteKey, value ? 1 : 0);
                PlayerPrefs.Save();
                if (instance != null) instance.ApplyMute();
            }
        }

        // ---- Lifetime ------------------------------------------------------

        static AudioDirector instance;
        static bool quitting;
        static bool? muted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
            quitting = false;
            muted = null;
        }

        static AudioDirector Get()
        {
            if (instance != null) return instance;
            if (quitting || !Application.isPlaying) return null;
            var go = new GameObject("AudioDirector");
            DontDestroyOnLoad(go);
            return go.AddComponent<AudioDirector>();
        }

        void Awake()
        {
            if (instance != null) { Destroy(gameObject); return; }
            instance = this;
            decks = new[] { new Deck(this, "Deck A"), new Deck(this, "Deck B") };
            voice = NewSource("Voice", 1);
            for (int i = 0; i < SfxVoices; i++) sfx.Add(NewSource("Sfx " + i, 96));
            ApplyMute();
            AudioSettings.OnAudioConfigurationChanged += OnDeviceChanged;
        }

        void OnDestroy()
        {
            AudioSettings.OnAudioConfigurationChanged -= OnDeviceChanged;
            if (instance == this) instance = null;
        }

        void OnApplicationQuit() => quitting = true;

        AudioSource NewSource(string label, int priority)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.dopplerLevel = 0f;
            s.priority = priority;
            s.mute = Muted;
            return s;
        }

        void ApplyMute()
        {
            foreach (var s in GetComponentsInChildren<AudioSource>(true)) s.mute = Muted;
        }

        /// <summary>Plugging in headphones stops every source, so pick the music and loops up where they were.</summary>
        void OnDeviceChanged(bool deviceWasChanged)
        {
            foreach (var d in decks) d.Resume();
            foreach (var l in loops.Values)
                if (l.Target > 0f) l.Source.Play();
        }

        // ---- Music ---------------------------------------------------------

        /// <summary>One cue: one or more sample-aligned layers, each on its own object with its own filter.</summary>
        sealed class Deck
        {
            public float Gain, Target, Rate = 1f;
            readonly AudioDirector owner;
            readonly AudioSource[] sources = new AudioSource[3];
            readonly AudioLowPassFilter[] filters = new AudioLowPassFilter[3];
            int layers, lastSample;
            bool loop, started;
            double startsAt;

            public Deck(AudioDirector owner, string label)
            {
                this.owner = owner;
                for (int i = 0; i < sources.Length; i++)
                {
                    sources[i] = owner.NewSource($"{label} {i}", 0);
                    filters[i] = sources[i].gameObject.AddComponent<AudioLowPassFilter>();
                    filters[i].lowpassResonanceQ = 1f;
                    filters[i].enabled = false;
                }
            }

            public bool Layered => layers > 1;
            public bool Finished => layers > 0 && !loop && started && !sources[0].isPlaying && AudioSettings.dspTime > startsAt + 0.5;

            public void Load(IReadOnlyList<AudioClip> clips, bool looped, double lead)
            {
                Stop();
                loop = looped;
                layers = clips.Count;
                for (int i = 0; i < layers; i++)
                {
                    sources[i].clip = clips[i];
                    sources[i].loop = looped;
                    sources[i].volume = 0f;
                    sources[i].timeSamples = 0;
                    if (clips[i] != null && clips[i].loadState == AudioDataLoadState.Unloaded) clips[i].LoadAudioData();
                }
                Schedule(lead);
            }

            // One dsp time for every layer: this is what keeps them sample-aligned.
            void Schedule(double lead)
            {
                startsAt = AudioSettings.dspTime + lead;
                for (int i = 0; i < layers; i++)
                    if (sources[i].clip != null) sources[i].PlayScheduled(startsAt);
                started = true;
            }

            public void Resume()
            {
                if (layers == 0 || (Gain <= 0f && Target <= 0f) || sources[0].clip == null) return;
                int at = lastSample;
                if (!loop && at >= sources[0].clip.samples - 4800) return;
                for (int i = 0; i < layers; i++)
                {
                    sources[i].Stop();
                    if (sources[i].clip != null) sources[i].timeSamples = Mathf.Min(at, sources[i].clip.samples - 1);
                }
                Schedule(0.3);
            }

            public void Stop()
            {
                for (int i = 0; i < sources.Length; i++) { sources[i].Stop(); sources[i].clip = null; }
                layers = 0;
                lastSample = 0;
                started = false;
                Gain = 0f;
            }

            public float Time()
            {
                if (layers == 0 || sources[0].clip == null) return -1f;
                if (Finished) return sources[0].clip.length;
                return sources[0].timeSamples / (float)sources[0].clip.frequency;
            }

            public void Tick(float dt)
            {
                if (layers == 0) return;
                Gain = Mathf.MoveTowards(Gain, Target, Rate * dt);
                if (Gain <= 0f && Target <= 0f) { Stop(); return; }
                if (sources[0].isPlaying) lastSample = sources[0].timeSamples;

                // Equal-power curve, so a cross-fade does not sag in the middle.
                float level = Mathf.Sin(Gain * Mathf.PI * 0.5f) * owner.duck * owner.hush;
                for (int i = 0; i < layers; i++)
                {
                    float press = Layered && i < 2 ? owner.pressure : 0f;
                    float gain = Layered ? LayerGain(i, owner.tension) : 1f;
                    sources[i].volume = Mathf.Max(SilentLayer, level * gain * Mathf.Lerp(1f, 0.5f, press));
                    bool filter = press > 0.002f;
                    if (filters[i].enabled != filter) filters[i].enabled = filter;
                    if (filter) filters[i].cutoffFrequency = PressureCutoff(press);
                }
            }
        }

        /// <summary>Volume of a shallows layer (0 bed, 1 tension, 2 sweep) at a tension level.</summary>
        public static float LayerGain(int layer, float tension)
        {
            // Three layers add up, so the whole stack steps back as it fills. Audio/measure.py checks the sum.
            float headroom = Mathf.Lerp(0.95f, 0.68f, tension);
            switch (layer)
            {
                case 0: return headroom * Mathf.Lerp(1f, 0.8f, tension);
                case 1: return headroom * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.08f, 0.5f, tension));
                default: return headroom * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 0.95f, tension));
            }
        }

        static float PressureCutoff(float press) => 20000f * Mathf.Pow(420f / 20000f, press);

        Deck[] decks;
        int active;
        string cue = "";
        float tension, tensionTarget, pressure, pressureTarget, duck = 1f, hush = 1f, hushedUntil;

        void PlayCue(string next)
        {
            if (next == cue) return;
            string previous = cue;
            cue = next;

            var outgoing = decks[active];
            outgoing.Target = 0f;
            // The prologue ends on black, and a loss should fall away quickly.
            outgoing.Rate = 1f / (next == "loss" ? 0.6f : next == "prologue" ? 0.4f : 2.5f);
            if (next == "") return;

            var clips = new List<AudioClip>(3);
            bool looped = false;
            if (Load("Music", next) is { } single) clips.Add(single);
            else if (Load("Music", next + "_bed") is { } bed)
            {
                looped = true;
                clips.Add(bed);
                clips.Add(Load("Music", next + "_tension") ?? Load("Music", "shallows_tension"));
                clips.Add(Load("Music", next + "_sweep") ?? Load("Music", "shallows_sweep"));
            }
            if (clips.Count == 0) return;

            active = 1 - active;
            var deck = decks[active];
            deck.Load(clips, looped, looped ? 0.35 : 0.1);
            deck.Target = 1f;
            // Scored cues have their own beginnings; only the loop needs a fade-in.
            if (looped) { deck.Gain = 0f; deck.Rate = 1f / (previous == "" ? 2f : 3.5f); }
            else { deck.Gain = 1f; deck.Rate = 1f; }
        }

        float CueTime() => cue == "" ? -1f : decks[active].Time();

        // ---- Voice, effects, loops -----------------------------------------

        sealed class LoopVoice { public AudioSource Source; public float Target; }

        AudioSource voice;
        readonly List<AudioSource> sfx = new List<AudioSource>();
        readonly Dictionary<string, LoopVoice> loops = new Dictionary<string, LoopVoice>();
        readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        int nextSfx;

        AudioClip Load(string folder, string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            string path = $"Audio/{folder}/{id}";
            if (!cache.TryGetValue(path, out var clip) || (clip == null && !ReferenceEquals(clip, null)))
                cache[path] = clip = Resources.Load<AudioClip>(path);
            return clip != null ? clip : null;
        }

        float Speak(string lineId)
        {
            var clip = Load("Voice", lineId);
            if (clip == null) return 0f;
            voice.Stop();
            voice.clip = clip;
            voice.volume = 1f;
            voice.Play();
            return clip.length;
        }

        void PlaySfx(string id, float volume, float pitch, float pan)
        {
            // "hull_groan" picks one of hull_groan_1..3.
            var clip = id == "hull_groan" ? Load("Sfx", $"hull_groan_{Random.Range(1, 4)}") : Load("Sfx", id);
            if (clip == null || volume <= 0f) return;
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(id, out float last) && now - last < 0.05f) return;
            lastPlayed[id] = now;

            var source = sfx[nextSfx];
            for (int i = 0; i < sfx.Count; i++)
            {
                var candidate = sfx[(nextSfx + i) % sfx.Count];
                if (candidate.isPlaying) continue;
                source = candidate;
                nextSfx = (nextSfx + i) % sfx.Count;
                break;
            }
            nextSfx = (nextSfx + 1) % sfx.Count;

            float spread = PitchSpread(id);
            source.Stop();
            source.clip = clip;
            source.volume = Mathf.Clamp01(volume * Random.Range(0.93f, 1f));
            source.pitch = pitch * (1f + Random.Range(-spread, spread));
            source.panStereo = Mathf.Clamp(pan, -1f, 1f);
            source.Play();
        }

        /// <summary>Sounds with a note in them must stay in tune with the score; the rest may wander.</summary>
        static float PitchSpread(string id)
        {
            if (id.StartsWith("hull_") || id == "noise_pulse") return 0.05f;
            if (id.StartsWith("harvest_") || id == "drift" || id == "refit" || id == "post_deploy") return 0.025f;
            return id.StartsWith("ui_") ? 0.012f : 0f;
        }

        void SetLoop(string id, float volume)
        {
            if (!loops.TryGetValue(id, out var loop))
            {
                if (volume <= 0f) return;
                var clip = Load("Sfx", id);
                if (clip == null) return;
                loop = new LoopVoice { Source = NewSource("Loop " + id, 32) };
                loop.Source.clip = clip;
                loop.Source.loop = true;
                loop.Source.volume = 0f;
                loops[id] = loop;
            }
            loop.Target = volume;
            if (volume > 0f && !loop.Source.isPlaying) loop.Source.Play();
        }

        void Update()
        {
            // Unscaled, and capped so a loading hitch does not swallow a whole fade.
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            tension = Approach(tension, tensionTarget, tensionTarget > tension ? 1.2f : 2.6f, dt);
            pressure = Approach(pressure, pressureTarget, pressureTarget > pressure ? 0.5f : 1.8f, dt);
            bool speaking = voice.isPlaying;
            duck = Approach(duck, speaking ? VoiceDuck : 1f, speaking ? 0.12f : 0.7f, dt);
            hush = Mathf.MoveTowards(hush, Hushed ? 0f : 1f, dt / (Hushed ? 0.15f : 2f));
            foreach (var d in decks) d.Tick(dt);
            foreach (var l in loops.Values)
            {
                l.Source.volume = Mathf.MoveTowards(l.Source.volume, l.Target * (speaking ? 0.6f : 1f), dt * 0.6f);
                if (l.Target <= 0f && l.Source.volume <= 0f && l.Source.isPlaying) l.Source.Stop();
            }
        }

        static float Approach(float value, float target, float seconds, float dt) =>
            Mathf.Abs(target - value) < 0.0005f ? target : Mathf.Lerp(value, target, 1f - Mathf.Exp(-dt / seconds));
    }
}
