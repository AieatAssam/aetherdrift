using UnityEngine;

namespace Aetherdrift
{
    /// <summary>Stars, star glare and planet follow the camera so they never get closer.</summary>
    public sealed class SkyAnchor : MonoBehaviour
    {
        static readonly int Centre = Shader.PropertyToID("_Centre");
        public Material PlanetRing;
        public Transform Planet;
        Camera cam;

        void LateUpdate()
        {
            if (cam == null) cam = Camera.main;
            Follow(cam.transform);
        }

        public void Follow(Transform view)
        {
            // A trace of parallax gives the planet mass without ever letting it look near.
            transform.position = view.position * 0.97f;
            if (PlanetRing != null) PlanetRing.SetVector(Centre, Planet.position);
        }
    }
}
