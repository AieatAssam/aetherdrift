using System.Collections.Generic;
using UnityEngine;

namespace Aetherdrift
{
    /// <summary>Behind the title there is only the ship and the sky, whatever chapter the voyage has reached. The places come back behind black.</summary>
    [DefaultExecutionOrder(50)]
    public sealed class TitleView : MonoBehaviour
    {
        /// <summary>A layer nothing else uses. The title's camera does not see it.</summary>
        const int Unseen = 31;
        readonly List<(GameObject Of, int Layer)> away = new List<(GameObject, int)>();
        static readonly string[] Scenery = { "Debris", "Noise", "The Long Quay", "Shadow", "Far ring" };
        bool alone;

        void LateUpdate()
        {
            bool title = Journey.Stage == Stage.Title && !GameRoot.Hold;
            if (title == alone) return;
            alone = title;
            Camera.main.cullingMask = title ? Camera.main.cullingMask & ~(1 << Unseen) : Camera.main.cullingMask | 1 << Unseen;
            if (!title) { foreach (var (of, layer) in away) if (of != null) of.layer = layer; away.Clear(); return; }
            foreach (var view in FindObjectsByType<NodeView>(FindObjectsInactive.Include)) Take(view.transform);
            foreach (var top in gameObject.scene.GetRootGameObjects()) if (System.Array.IndexOf(Scenery, top.name) >= 0) Take(top.transform);
        }

        void Take(Transform from) { foreach (var r in from.GetComponentsInChildren<Renderer>(true)) if (r.gameObject.layer != Unseen) { away.Add((r.gameObject, r.gameObject.layer)); r.gameObject.layer = Unseen; } }
    }
}
