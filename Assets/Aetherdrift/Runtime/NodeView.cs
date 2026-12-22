using Aetherdrift.Core;
using UnityEngine;

namespace Aetherdrift
{
    public sealed class NodeView : MonoBehaviour
    {
        [SerializeField] string nodeId;
        [SerializeField] Transform spin;
        [SerializeField] float spinSpeed = 2f;
        [SerializeField] Renderer selectionRing;
        /// <summary>The listening post, shown once one is out. May be empty.</summary>
        [SerializeField] GameObject post;
        Collider touch;

        public string NodeId => nodeId;

        void Start()
        {
            touch = GetComponent<Collider>();
            GameRoot.Instance.Changed += Refresh;
            Refresh();
        }

        void OnDestroy() { if (GameRoot.Instance != null) GameRoot.Instance.Changed -= Refresh; }

        void Refresh()
        {
            var game = GameRoot.Instance.Game;
            selectionRing.enabled = GameRoot.Instance.SelectedNodeId == nodeId;
            // Only what can be touched is hidden here. This object stays on, so it hears about the next change.
            if (touch != null) touch.enabled = game != null && game.IsPresent(nodeId);
            if (post != null) post.SetActive(game != null && game.HasPost(nodeId));
        }

        void Update()
        {
            if (spin != null) spin.Rotate(0, spinSpeed * Time.deltaTime, 0, Space.Self);
            // Lean the ring toward the lens; level with the camera it would collapse to a line.
            if (selectionRing.enabled)
                selectionRing.transform.rotation = Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, -Camera.main.transform.forward, 0.6f));
        }
    }
}
