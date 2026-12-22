using System;
using UnityEngine;

namespace Aetherdrift
{
    /// <summary>
    /// Wisps of gas anchored in the sector at several depths. Real positions give real parallax
    /// against the baked sky; each card simply turns to face the camera.
    /// </summary>
    public sealed class NebulaLayers : MonoBehaviour
    {
        static readonly int LayerOffset = Shader.PropertyToID("_LayerOffset");
        [Serializable] public struct Wisp { public Renderer View; public Vector4 Offset; }
        public Wisp[] Wisps = Array.Empty<Wisp>();
        MaterialPropertyBlock block;
        Camera cam;

        void OnEnable()
        {
            block = new MaterialPropertyBlock();
            foreach (var w in Wisps) { block.SetVector(LayerOffset, w.Offset); w.View.SetPropertyBlock(block); }
        }

        void LateUpdate()
        {
            if (cam == null) cam = Camera.main;
            Face(cam.transform);
        }

        public void Face(Transform view)
        {
            foreach (var w in Wisps)
            {
                var t = w.View.transform;
                t.rotation = Quaternion.LookRotation(t.position - view.position, view.up);
            }
        }
    }
}
