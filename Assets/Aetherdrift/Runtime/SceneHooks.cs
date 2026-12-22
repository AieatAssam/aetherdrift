using System.Collections.Generic;
using System.Linq;
using Aetherdrift.Core;
using UnityEngine;

namespace Aetherdrift
{
    /// <summary>
    /// Drives the named things a chapter's rules move or switch. GameRoot adds it; nothing needs to be wired by hand, and anything
    /// missing from a scene is simply skipped. Names: Refinery (with Banked and Running), Shadow, The Lantern/…/Light,
    /// OtherArk, Mesh_[faction], Deck_[deck id]. They may start inactive.
    /// </summary>
    public sealed class SceneHooks : MonoBehaviour
    {
        readonly Dictionary<string, Transform> found = new Dictionary<string, Transform>();
        Transform refinery, banked, running, shadow, lantern;
        Light[] lanternLamps = new Light[0]; float[] lanternFull;
        static readonly int Looked = Shader.PropertyToID("_Looked"), LookedOn = Shader.PropertyToID("_LookedOn");
        ParticleSystem[] dust = new ParticleSystem[0];
        /// <summary>The place whose lamps are out because something is looking at it, or "".</summary>
        public static string LookedPlace { get; private set; } = "";
        /// <summary>How brightly the Lantern burns, 0 dark to 1, and where it hangs. VesperLights lays it along her edges.</summary>
        public static float LanternGlow { get; private set; }
        public static Vector3 LanternAt { get; private set; }
        float looked; Vector3 lookedAt, lookSlide, shadowSlide; bool placed;
        GameRoot root;

        void Start()
        {
            root = GetComponent<GameRoot>();
            foreach (var top in gameObject.scene.GetRootGameObjects()) Collect(top.transform);
            Transform Get(string name) => found.TryGetValue(name, out var t) ? t : null;
            refinery = Get("Refinery"); shadow = Get("Shadow");
            if (refinery != null) { banked = refinery.Find("Banked"); running = refinery.Find("Running"); }
            if (Get("The Lantern") is { } wreck) lantern = wreck.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Light");
            if (lantern != null) { lanternLamps = lantern.GetComponentsInChildren<Light>(true); lanternFull = lanternLamps.Select(l => l.intensity).ToArray(); }
            dust = FindObjectsByType<ParticleSystem>().Where(p => p.name == "Dust" || p.name == "Embers").ToArray(); LookedPlace = ""; Shader.SetGlobalFloat(LookedOn, 0f); LanternGlow = 0f; if (lantern != null) LanternAt = lantern.position;
            root.Changed += Refresh; Refresh();
        }

        void OnDestroy() { if (root != null) root.Changed -= Refresh; }

        void Collect(Transform t)
        {
            if (!found.ContainsKey(t.name)) found[t.name] = t;
            foreach (Transform child in t) Collect(child);
        }

        /// <summary>Lit at all, it is a quarter bright.</summary>
        public static float LanternShare(float light) => Mathf.Lerp(.25f, 1f, light);

        static void On(Transform t, bool on) { if (t != null && t.gameObject.activeSelf != on) t.gameObject.SetActive(on); }

        void Refresh()
        {
            var g = root.Game;
            if (g == null) return;
            var r = g.Refinery;
            On(refinery, r != null && r.Anchored && !r.Lost); On(running, r != null && r.Running); On(banked, r != null && !r.Running);
            On(shadow, g.Shadow != null);
            var apex = g.Finale as ApexChapter; var ghost = g.Finale as GhostChapter; var mesh = g.Finale as BrokerChapter;
            On(lantern, apex != null && apex.LanternLit);
            LanternGlow = lantern != null && apex != null && apex.LanternLit ? LanternShare(apex.LanternLight / (float)Mathf.Max(1, g.Chapter.Finale.Apex.LightMax)) : 0f;
            if (apex != null) for (int i = 0; i < lanternLamps.Length; i++) lanternLamps[i].intensity = lanternFull[i] * LanternGlow;
            int deck = 0;
            foreach (var pair in found)
            {
                if (pair.Key == "OtherArk") On(pair.Value, g.HasFlag(Flags.OtherArk));
                else if (pair.Key.StartsWith("Mesh_")) On(pair.Value, mesh != null && mesh.HasJoined(pair.Key.Substring(5)));
                // On the Ghost's voyage the rows light as the decks wake; on the Apex's they go out for good.
                else if (pair.Key.StartsWith("Deck_")) { On(pair.Value, apex != null ? !apex.IsDark(pair.Key.Substring(5)) : ghost == null || deck < ghost.DecksAwake); deck++; }
            }
        }

        /// <summary>The place being searched now, or "". Only ever shown by what it does to whatever is there.</summary>
        static string Searched(GameStateManager g) => g.State.Outcome != Outcome.None ? "" : g.Walk != null ? g.Walk.Place
            : g.State.Sweep == SweepPhase.Active && !(g.Finale is JudasChapter) ? g.State.LocationId : "";

        void Update()
        {
            var g = root.Game;
            if (g == null) return;
            if (shadow != null && g.Shadow != null)
            {
                var to = root.PlaceOf(g.Shadow.Place);
                shadow.position = placed ? Vector3.SmoothDamp(shadow.position, to, ref shadowSlide, 1.6f) : to;
            }
            string at = Searched(g);
            looked = Mathf.MoveTowards(looked, at != "" ? 1f : 0f, Time.deltaTime / 2.2f);
            if (at != "") { var to = root.PlaceOf(at); lookedAt = looked < .05f ? to : Vector3.SmoothDamp(lookedAt, to, ref lookSlide, 1.2f); }
            Shader.SetGlobalVector(Looked, new Vector4(lookedAt.x, lookedAt.y, lookedAt.z, 13f)); Shader.SetGlobalFloat(LookedOn, Mathf.SmoothStep(0, 1, looked));
            LookedPlace = looked > .35f ? at : "";
            // Dust runs back the way it came.
            foreach (var d in dust) { var v = d.velocityOverLifetime; v.speedModifier = Mathf.Lerp(1f, -5f, Mathf.SmoothStep(0, 1, looked)); }
            placed = true;
        }
    }
}
