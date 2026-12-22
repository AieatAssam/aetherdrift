using UnityEngine;

namespace Aetherdrift
{
    /// <summary>Stars, star glare and planet follow the camera so they never get closer.</summary>
    public sealed class SkyAnchor : MonoBehaviour
    {
        static readonly int Centre = Shader.PropertyToID("_Centre");
        public Material PlanetRing;
        public Transform Planet;
        static readonly int Tint = Shader.PropertyToID("_Tint");
        Renderer glare; Renderer Glare => glare != null ? glare : transform.Find("Star glare") is { } g ? glare = g.GetComponent<Renderer>() : null;
        Camera cam; HudController hud; MaterialPropertyBlock block; float veil;

        void LateUpdate()
        {
            if (cam == null) cam = Camera.main;
            Follow(cam.transform);
            Veil();
        }

        /// <summary>Behind a panel the star sinks to an ember. A light can never be greyer than its own halo.</summary>
        void Veil()
        {
            if (Glare == null) return;
            if (hud == null) hud = FindAnyObjectByType<HudController>();
            var at = cam.WorldToViewportPoint(Glare.transform.position); float to = hud == null || at.z < 0f ? 0f : hud.ShadeAt(at);
            veil = Mathf.MoveTowards(veil, to, Time.unscaledDeltaTime * 2.5f);
            block ??= new MaterialPropertyBlock(); block.SetColor(Tint, Glare.sharedMaterial.GetColor(Tint) * Mathf.Lerp(1f, .1f, veil)); Glare.SetPropertyBlock(block);
        }

        public void Follow(Transform view)
        {
            // A trace of parallax gives the planet mass without ever letting it look near.
            transform.position = view.position * 0.97f;
            if (PlanetRing != null) PlanetRing.SetVector(Centre, Planet.position);
        }
    }
}
