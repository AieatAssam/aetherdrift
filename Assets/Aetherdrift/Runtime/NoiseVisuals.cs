using System.Collections.Generic;
using Aetherdrift.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Aetherdrift
{
    /// <summary>Drives the diegetic signature ring, one-shot pulses and the sweep tint.</summary>
    public sealed class NoiseVisuals : MonoBehaviour
    {
        static readonly int NoiseLevel = Shader.PropertyToID("_VesperNoiseLevel");
        static readonly int Camouflage = Shader.PropertyToID("_VesperCamouflage");
        static readonly int VesperPosition = Shader.PropertyToID("_VesperPosition");
        static readonly int Sweep = Shader.PropertyToID("_SweepLevel");
        static readonly int PulseAge = Shader.PropertyToID("_PulseAge");
        static readonly int PulseStrength = Shader.PropertyToID("_PulseStrength");

        [SerializeField] Transform vesper;
        [SerializeField] Transform ring;
        [SerializeField] Renderer pulsePrefab;
        [SerializeField] Volume volume;
        [SerializeField] int poolSize = 6;

        sealed class Pulse { public Renderer View; public float Age = 1f, Strength; }

        readonly List<Pulse> pulses = new List<Pulse>();
        MaterialPropertyBlock block;
        Vignette vignette; ColorAdjustments grade; float open, dim = 1f;
        float level, camouflage, sweep, callIn, calling;
        /// <summary>How far the light of a sweep has come up, 0 to 1.</summary>
        public static float SweepLight { get; private set; }

        void Awake()
        {
            block = new MaterialPropertyBlock();
            Shader.SetGlobalFloat(Sweep, 0f); Shader.SetGlobalFloat(NoiseLevel, 0f); Shader.SetGlobalFloat(Camouflage, 0f);
            for (int i = 0; i < poolSize; i++)
            {
                var view = Instantiate(pulsePrefab, transform);
                view.enabled = false;
                pulses.Add(new Pulse { View = view });
            }
            volume.profile.TryGet(out vignette); if (volume.profile.TryGet(out grade)) open = grade.postExposure.value;
        }

        void Start() { GameRoot.Instance.NoisePulse += OnPulse; GameRoot.Instance.Started += Clear; }
        void OnDestroy() { if (GameRoot.Instance != null) { GameRoot.Instance.NoisePulse -= OnPulse; GameRoot.Instance.Started -= Clear; } }

        /// <summary>A new run must not open with the last one's rings still spreading.</summary>
        void Clear() { foreach (var p in pulses) { p.Age = 1f; p.View.enabled = false; } level = sweep = 0f; }

        void OnPulse(Vector3 origin, float intensity)
        {
            var oldest = pulses[0];
            foreach (var p in pulses) if (p.Age > oldest.Age) oldest = p;
            // One pulse and the ship's own ring, never a crowd of them; and the pulse is the fainter of the two.
            foreach (var p in pulses) if (p != oldest && p.View.enabled) { p.Age = 1f; p.View.enabled = false; }
            oldest.Age = 0; oldest.Strength = intensity;
            oldest.View.transform.position = origin;
            // The ship's own pulse lies in the ring plane. Distant ones lean toward the lens, or they would read as a line.
            bool own = (origin - vesper.position).sqrMagnitude < 9f;
            oldest.View.transform.localScale = Vector3.one * (own ? Mathf.Lerp(12f, 60f, intensity) : Mathf.Lerp(12f, 22f, intensity));
            oldest.View.transform.rotation = own ? Quaternion.identity
                : Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, -Camera.main.transform.forward, 0.55f));
            oldest.View.enabled = true;
        }

        /// <summary>The Marguerite calls in the clear: rings from an open transmitter, each stronger than the last. Picture only, no rules.</summary>
        void RingTheCall(GameStateManager game)
        {
            if (!game.IsPresent(ChapterOneContent.Marguerite) || game.HasFlag(Flags.Answered)) { callIn = calling = 0f; return; }
            calling += Time.deltaTime; callIn -= Time.deltaTime;
            if (callIn > 0f) return;
            callIn = 2.2f;
            OnPulse(GameRoot.Instance.PlaceOf(ChapterOneContent.Marguerite), Mathf.Lerp(0.45f, 1f, calling / 30f));
        }

        void Update()
        {
            var game = GameRoot.Instance.Game;
            if (game == null) return;
            float k = 1f - Mathf.Exp(-3f * Time.deltaTime);
            level = Mathf.Lerp(level, game.State.Signature / NoiseSystem.Max, k);
            camouflage = Mathf.Lerp(camouflage, game.Camouflage, k);
            sweep = Mathf.MoveTowards(sweep, game.State.Sweep == SweepPhase.Active ? 1f : game.State.Sweep == SweepPhase.Warned ? 0.35f : 0f, Time.deltaTime);
            Shader.SetGlobalFloat(NoiseLevel, level);
            Shader.SetGlobalFloat(Camouflage, camouflage);
            Shader.SetGlobalFloat(Sweep, sweep); SweepLight = sweep;
            Shader.SetGlobalVector(VesperPosition, vesper.position);

            ring.position = vesper.position + Vector3.down * .62f;      // under the keel: it must never cut through her
            ring.localScale = Vector3.one * Mathf.Lerp(11f, 34f, level);
            // Behind a chapter's name the lens is stopped down, so the star stays white.
            dim = Mathf.MoveTowards(dim, Journey.Stage == Stage.Card ? 1f : 0f, Time.deltaTime / 1.6f);
            if (grade != null) grade.postExposure.value = open - 1.7f * Mathf.SmoothStep(0, 1, dim);
            if (vignette != null)
            {
                vignette.intensity.value = Mathf.Lerp(0.28f, 0.52f, sweep);
                vignette.color.value = Color.Lerp(Color.black, new Color(0.01f, 0.012f, 0.016f), sweep);
            }

            RingTheCall(game);

            foreach (var p in pulses)
            {
                if (!p.View.enabled) continue;
                p.Age += Time.deltaTime / Mathf.Lerp(1.2f, 2.4f, p.Strength);
                if (p.Age >= 1f) { p.View.enabled = false; continue; }
                block.SetFloat(PulseAge, p.Age);
                block.SetFloat(PulseStrength, p.Strength * .5f);
                p.View.SetPropertyBlock(block);
            }
        }
    }
}
