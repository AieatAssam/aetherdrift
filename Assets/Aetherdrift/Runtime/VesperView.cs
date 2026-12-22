using Aetherdrift.Core;
using UnityEngine;

namespace Aetherdrift
{
    /// <summary>Moves the ship to its anchorage and gives it weight.</summary>
    public sealed class VesperView : MonoBehaviour
    {
        [SerializeField] Transform hull;
        Vector3 velocity;

        void Start()
        {
            GameRoot.Instance.Started += Snap;
            Snap();
        }

        void OnDestroy() { if (GameRoot.Instance != null) GameRoot.Instance.Started -= Snap; }

        Vector3 Goal()
        {
            var root = GameRoot.Instance; string at = root.Game.State.LocationId;
            return string.IsNullOrEmpty(at) ? Vector3.zero : root.AnchorageOf(at);
        }

        void Snap()
        {
            if (GameRoot.Instance.Game == null) return;
            transform.position = Goal();
            velocity = Vector3.zero;
        }

        void Update()
        {
            if (GameRoot.Instance.Game == null) return;
            transform.position = Vector3.SmoothDamp(transform.position, Goal(), ref velocity, 1.5f);
            var heading = Vector3.ProjectOnPlane(velocity, Vector3.up);
            if (heading.sqrMagnitude > 0.2f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(heading), Time.deltaTime * 0.9f);
            float t = Time.time;
            hull.localPosition = Vector3.up * (Mathf.Sin(t * 0.5f) * 0.08f);
            hull.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.31f) * 0.8f, 0, Mathf.Sin(t * 0.23f) * 1.5f);
        }
    }
}
