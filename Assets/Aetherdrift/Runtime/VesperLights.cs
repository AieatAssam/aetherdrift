using System.Collections.Generic;
using System.Linq;
using Aetherdrift.Core;
using UnityEngine;

namespace Aetherdrift
{
    /// <summary>
    /// Her lights follow her signature: quiet, a few rooms and no flame; loud, every window and both engines. When she is lost the dark
    /// walks up the hull from the stern, and only the light of the star is left on her. Rows named Deck_… that are switched off keep their deck dark.
    /// </summary>
    public sealed class VesperLights : MonoBehaviour
    {
        [SerializeField] Transform model;
        /// <summary>Half the size of the box, in the model's space, inside which a window is hers.</summary>
        [SerializeField] Vector3 box = new Vector3(4f, 8f, 13f);
        /// <summary>What the sky itself lays on her, as a colour: enough for a silhouette where no star reaches. Zero where the chapter has light of its own.</summary>
        [SerializeField] Vector3 fill;
        const float DarkSeconds = 3f;
        /// <summary>How much of the Sun still reaches her behind the Moon: only what the sky gives back.</summary>
        public const float ShadowKey = .17f;

        static readonly int Hull = Shader.PropertyToID("_VesperHull"), Box = Shader.PropertyToID("_VesperBox"), Lit = Shader.PropertyToID("_VesperLit"),
            DecksA = Shader.PropertyToID("_VesperDecksA"), DecksB = Shader.PropertyToID("_VesperDecksB"), Fill = Shader.PropertyToID("_VesperFill"), Lamp = Shader.PropertyToID("_VesperLamp");
        public static readonly string[] Decks = { "deck_signals", "deck_fore_ward", "deck_chapel", "deck_workshops", "deck_aft_ward", "deck_reactor" };

        readonly List<(Transform card, Vector3 full)> plumes = new List<(Transform, Vector3)>();
        readonly List<(Renderer lamp, float along)> beacons = new List<(Renderer, float)>();
        (Light light, float full)[] lamps;
        readonly Transform[] rows = new Transform[6]; readonly float[] deck = { 1, 1, 1, 1, 1, 1 };
        float share = .3f, dark, thrust, sunPower, shade, lamp; Vector3 last; Light sun;

        void Start()
        {
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Plume") plumes.Add((t, t.localScale));
                else if (t.name == "Nav light" && t.TryGetComponent<Renderer>(out var r)) beacons.Add((r, model.InverseTransformPoint(t.position).z / box.z * .5f + .5f));
                for (int i = 0; i < Decks.Length; i++) if (t.name == "Deck_" + Decks[i]) rows[i] = t;
            }
            lamps = model.GetComponentsInChildren<Light>(true).Select(l => (l, l.intensity)).ToArray();
            last = transform.position; sun = RenderSettings.sun; if (sun != null) sunPower = sun.intensity;
        }

        void OnDisable() { Shader.SetGlobalVector(Lit, Vector4.zero); Outline(Vector3.zero, Vector3.zero, 0f); }

        /// <summary>Draws her outline: the sky's fill, and the Lantern from where it stands, 0 dark to 1 blazing.</summary>
        public static void Outline(Vector3 fill, Vector3 lanternAt, float lantern)
        {
            Shader.SetGlobalVector(Fill, fill); Shader.SetGlobalVector(Lamp, new Vector4(lanternAt.x, lanternAt.y, lanternAt.z, lantern));
        }

        /// <summary>How deep in the shadow each voyage ends: the fleets see a dawn together, the one who sold them never comes out.</summary>
        static float EndShade(EndingId e) => e == EndingId.Broker ? 0f : e == EndingId.Apex ? .35f : e == EndingId.Ghost ? .6f : 1f;

        void LateUpdate()
        {
            var root = GameRoot.Instance; var g = root != null ? root.Game : null;
            if (g == null) return;
            float level = Mathf.Clamp01(g.State.Signature / NoiseSystem.Max), dt = Time.deltaTime;
            bool lost = g.State.Outcome == Outcome.Lost;
            bool over = g.State.Outcome == Outcome.Ending, hiding = g.State.LocationId == "moons_shadow";
            // In the Moon's shadow she shows what she showed on the night Earth died: a few rooms where somebody is awake.
            float want = hiding ? over ? .03f : .13f : Mathf.Lerp(.30f, 1f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.06f, .92f, level)));
            if (SceneHooks.LookedPlace != "" && SceneHooks.LookedPlace == g.State.LocationId) want = 0f;
            shade = Mathf.MoveTowards(shade, over ? EndShade(g.State.Ending) : hiding ? 1 : 0, dt / (over ? 9f : 2.5f));
            if (sun != null) sun.intensity = sunPower * Mathf.Lerp(1f, ShadowKey, Mathf.SmoothStep(0, 1, shade));
            share = Mathf.MoveTowards(share, want, dt * (want == 0f ? 1.2f : .35f));
            dark = lost ? Mathf.MoveTowards(dark, 1f, dt / DarkSeconds) : 0f;
            float speed = dt > 0 ? (transform.position - last).magnitude / dt : 0; last = transform.position;
            thrust = Mathf.MoveTowards(thrust, lost ? 0 : Mathf.Clamp01(Mathf.Max(Mathf.InverseLerp(.15f, .85f, level) * .8f, speed * .5f)), dt * (lost ? 1.4f : .5f));
            foreach (var (card, full) in plumes)
            {
                card.localScale = new Vector3(full.x * Mathf.Lerp(.55f, 1f, thrust), full.y * Mathf.Lerp(.05f, 1.1f, thrust), 1);
                if (card.gameObject.activeSelf != thrust > .01f) card.gameObject.SetActive(thrust > .01f);
            }
            foreach (var (lamp, along) in beacons) lamp.enabled = along > dark * 1.08f - .02f && share > (hiding ? .15f : .05f);
            foreach (var (light, full) in lamps) light.intensity = full * Mathf.Lerp(.35f, 1f, share) * (1 - dark);
            for (int i = 0; i < 6; i++) deck[i] = Mathf.MoveTowards(deck[i], rows[i] == null || rows[i].gameObject.activeSelf ? 1 : 0, dt / 1.5f);
            Shader.SetGlobalMatrix(Hull, model.worldToLocalMatrix); Shader.SetGlobalVector(Box, box);
            Shader.SetGlobalVector(Lit, new Vector4(share, dark, Mathf.Lerp(.75f, 1.15f, level), 1));
            Shader.SetGlobalVector(DecksA, new Vector4(deck[0], deck[1], deck[2], deck[3])); Shader.SetGlobalVector(DecksB, new Vector4(deck[4], deck[5], over || g.Finale is ApexChapter ? 0 : 1, 0));     // a sleeping deck still has a watch; one that is given up has not
            lamp = Mathf.MoveTowards(lamp, SceneHooks.LanternGlow, dt / 1.5f); Outline(fill, SceneHooks.LanternAt, lamp);
        }
    }
}
