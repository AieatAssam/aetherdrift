using Aetherdrift.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aetherdrift
{
    /// <summary>
    /// Turns the simulation's events into music and dread: the chapter's bed, tension, sweeps, noise pulses, endings, and the sounds the story asks for by name.
    /// Attaches itself to any scene with a GameRoot. Player actions make their own sounds elsewhere.
    /// </summary>
    public sealed class AudioReactor : MonoBehaviour
    {
        GameRoot root;
        SweepPhase phase;
        float nextGroan;
        float pulse;
        /// <summary>Set when a bigger sound owns this frame, so the pulse does not stack on it.</summary>
        bool pulseMasked;
        float pulsePan;
        /// <summary>One end-turn can pass a sweep and warn of the next; only the last word is played.</summary>
        string sweepSound;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Attach();
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Attach();

        static void Attach()
        {
            var root = FindAnyObjectByType<GameRoot>();
            if (root != null && root.GetComponent<AudioReactor>() == null)
                root.gameObject.AddComponent<AudioReactor>();
        }

        // Runs before GameRoot.Start, so Started is still to come. If it is not, catch up.
        void Awake()
        {
            root = GetComponent<GameRoot>();
            root.Started += OnStarted;
            root.Changed += OnChanged;
            root.NoisePulse += OnNoisePulse;
            root.SweepChanged += OnSweepChanged;
            root.Cued += OnCued;
            root.Ended += OnEnded;
            if (root.Game != null) OnStarted();
        }

        void OnDestroy()
        {
            if (root == null) return;
            root.Started -= OnStarted;
            root.Changed -= OnChanged;
            root.NoisePulse -= OnNoisePulse;
            root.SweepChanged -= OnSweepChanged;
            root.Cued -= OnCued;
            root.Ended -= OnEnded;
        }

        static bool InPrologue => AudioDirector.CurrentCue == "prologue";
        string Bed => root.Game.Chapter.Bed;
        /// <summary>The sound of the place she is anchored at, if it has one.</summary>
        string loop;
        /// <summary>An ending's score, waiting for the Array to finish sounding.</summary>
        bool Playing => root.Game != null && root.Game.State.Outcome == Outcome.None;

        void OnStarted()
        {
            // A save can begin in the middle of a sweep, so read the state instead of waiting for an event.
            phase = root.Game.State.Sweep;
            pulse = 0f;
            sweepSound = null;
            nextGroan = Time.unscaledTime + Random.Range(18f, 30f);
            if (loop != null) AudioDirector.Loop(loop, 0f);
            loop = null;
            // The intro runs on into Chapter 1. Anywhere else its score has no business being heard.
            closed = false;
            if ((Playing || Journey.Stage == Stage.Title) && !(InPrologue && !AudioDirector.CueFinished && root.Game.Chapter.Number == 1)) AudioDirector.Music(Bed);
            if (Playing) Follow(); else Quieten();
        }

        void OnChanged()
        {
            if (Playing) Follow();
        }

        void Follow()
        {
            float signature = root.Game.State.Signature / NoiseSystem.Max;
            float level = phase == SweepPhase.Active ? 0.9f + 0.1f * signature
                : phase == SweepPhase.Warned ? 0.5f + 0.15f * signature
                : 0.55f * Mathf.SmoothStep(0f, 1f, signature);
            AudioDirector.Tension(level);
            AudioDirector.Pressure(phase == SweepPhase.Active ? 1f : phase == SweepPhase.Warned ? 0.22f : 0f);

            var here = root.Game.Node(root.Game.State.LocationId);
            var selected = root.Game.Node(root.SelectedNodeId);
            bool aboard = here != null && !string.IsNullOrEmpty(here.Loop);
            // A place already searched can be heard from a distance, when it is what the player is looking at.
            bool heard = !aboard && selected != null && !string.IsNullOrEmpty(selected.Loop) && root.Game.NodeStateOf(selected.Id).Scanned;
            string next = InPrologue || Journey.Stage != Stage.Play ? null : aboard ? here.Loop : heard ? selected.Loop : null;
            if (loop != null && loop != next) AudioDirector.Loop(loop, 0f);
            loop = next;
            float volume = aboard ? 0.5f : 0.32f;
            if (loop != null) AudioDirector.Loop(loop, phase == SweepPhase.Active ? volume * 0.25f : volume);
        }

        void OnCued(string id)
        {
            pulseMasked = true;
            if (id == "array_fire") AudioDirector.Under(id);
            AudioDirector.Sfx(id);
        }

        void OnNoisePulse(Vector3 origin, float intensity)
        {
            // Several emissions can land in one frame; keep the strongest and play it once in LateUpdate.
            if (InPrologue || intensity <= pulse) return;
            pulse = intensity;
            var cam = Camera.main;
            pulsePan = cam == null ? 0f : Mathf.Clamp(cam.WorldToViewportPoint(origin).x * 2f - 1f, -1f, 1f) * 0.45f;
        }

        void OnSweepChanged(SweepPhase next)
        {
            var previous = phase;
            phase = next;
            if (InPrologue) return;
            if (next == SweepPhase.Warned) sweepSound = "sweep_warn";
            else if (next == SweepPhase.Active)
            {
                pulseMasked = true;
                sweepSound = "sweep_begin";
                nextGroan = Time.unscaledTime + Random.Range(4f, 7f);
            }
            else if (previous == SweepPhase.Active) sweepSound = "sweep_pass";
        }

        void Quieten()
        {
            sweepSound = null;
            pulseMasked = true;
            AudioDirector.Tension(0f);
            AudioDirector.Pressure(0f);
            if (loop != null) AudioDirector.Loop(loop, 0f);
            loop = null;
            AudioDirector.Loop("radio_static", 0f);
        }

        /// <summary>The end has been heard. A finished voyage opened again from the title has not been yet.</summary>
        bool closed;

        void OnEnded(Outcome outcome)
        {
            closed = true;
            Quieten();
            if (outcome == Outcome.Lost)
            {
                AudioDirector.Sfx("lights_off", 0.5f);
                AudioDirector.Music("loss");
            }
            else if (outcome == Outcome.Ending) AudioDirector.Music("");     // the film brings its own score, and its silence lasts
            else
            {
                if (outcome == Outcome.Crossed) AudioDirector.Sfx("crossing", 0.75f);
                AudioDirector.Music("victory");
            }
        }

        void LateUpdate()
        {
            if (pulse > 0f && !pulseMasked)
                AudioDirector.SfxAt("noise_pulse", Mathf.Lerp(0.18f, 0.7f, pulse), Mathf.Lerp(1.12f, 0.88f, pulse), pulsePan);
            pulse = 0f;
            pulseMasked = false;
            if (sweepSound != null) AudioDirector.Sfx(sweepSound);
            sweepSound = null;

            if (root.Game != null && !Playing && !closed && Journey.Stage == Stage.Play) OnEnded(root.Game.State.Outcome);
            if (!Playing) return;
            // Left alone, the end of the prologue hands over to the game.
            if (InPrologue)
            {
                if (AudioDirector.CueFinished) { AudioDirector.Music(Bed); Follow(); }
                return;
            }

            if (Time.unscaledTime < nextGroan) return;
            float signature = root.Game.State.Signature / NoiseSystem.Max;
            bool sweep = phase == SweepPhase.Active;
            if (sweep || signature > 0.35f)
                AudioDirector.SfxAt("hull_groan", sweep ? 0.6f : 0.2f + 0.3f * signature, 1f, Random.Range(-0.5f, 0.5f));
            nextGroan = Time.unscaledTime + (sweep ? Random.Range(8f, 14f) : Random.Range(20f, 40f));
        }
    }
}
