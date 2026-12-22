using Aetherdrift.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aetherdrift
{
    /// <summary>
    /// Turns the simulation's events into music and dread: tension, sweeps, noise pulses, win and loss.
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
            root.Ended -= OnEnded;
        }

        static bool InPrologue => AudioDirector.CurrentCue == "prologue";
        bool Playing => root.Game != null && root.Game.State.Outcome == Outcome.Playing;

        void OnStarted()
        {
            // A save can begin in the middle of a sweep, so read the state instead of waiting for an event.
            phase = root.Game.State.Sweep;
            pulse = 0f;
            sweepSound = null;
            nextGroan = Time.unscaledTime + Random.Range(18f, 30f);
            if (!InPrologue && Playing) AudioDirector.Music("shallows");
            Follow();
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
            bool aboard = here != null && here.Type == SectorType.Derelict;
            bool heard = selected != null && selected.Type == SectorType.Derelict && root.Game.NodeStateOf(selected.Id).Scanned;
            float hum = InPrologue ? 0f : aboard ? 0.5f : heard ? 0.32f : 0f;
            AudioDirector.Loop("derelict_hum", phase == SweepPhase.Active ? hum * 0.25f : hum);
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

        void OnEnded(Outcome outcome)
        {
            sweepSound = null;
            pulseMasked = true;
            AudioDirector.Tension(0f);
            AudioDirector.Pressure(0f);
            AudioDirector.Loop("derelict_hum", 0f);
            AudioDirector.Loop("radio_static", 0f);
            if (outcome == Outcome.Extinguished)
            {
                AudioDirector.Sfx("lights_off", 0.5f);
                AudioDirector.Music("loss");
                return;
            }
            if (outcome == Outcome.ReachedChapterTwo) AudioDirector.Sfx("crossing", 0.75f);
            AudioDirector.Music("victory");
        }

        void LateUpdate()
        {
            if (pulse > 0f && !pulseMasked)
                AudioDirector.SfxAt("noise_pulse", Mathf.Lerp(0.18f, 0.7f, pulse), Mathf.Lerp(1.12f, 0.88f, pulse), pulsePan);
            pulse = 0f;
            pulseMasked = false;
            if (sweepSound != null) AudioDirector.Sfx(sweepSound);
            sweepSound = null;

            if (!Playing) return;
            // Left alone, the end of the prologue hands over to the game.
            if (InPrologue)
            {
                if (AudioDirector.CueFinished) { AudioDirector.Music("shallows"); Follow(); }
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
