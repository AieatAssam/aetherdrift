using Aetherdrift.Core;
using UnityEngine;

namespace Aetherdrift
{
    /// <summary>
    /// The lifeboat. Adrift and blinking while she calls; alongside the Vesper if she was answered.
    /// Otherwise, once the turn has passed, she is simply not there. Nothing here ever shows why.
    /// </summary>
    public sealed class MargueriteView : MonoBehaviour
    {
        [SerializeField] Transform body;
        [SerializeField] Transform beacon;
        static readonly Vector3 Berth = new Vector3(0f, 0.34f, 1.1f);

        Transform vesper;
        Quaternion adrift;
        Vector3 home, velocity, beaconScale;

        /// <summary>How far she still is from where she belongs.</summary>
        public float Gap => GameRoot.Instance.Game == null ? 0f : Vector3.Distance(transform.position, Goal(GameRoot.Instance.Game));

        public bool Visible => body.gameObject.activeSelf;

        void Start()
        {
            vesper = FindAnyObjectByType<VesperView>().transform;
            home = transform.position; adrift = body.rotation; beaconScale = beacon.localScale;
            GameRoot.Instance.Started += Snap;
            Snap();
        }

        void OnDestroy() { if (GameRoot.Instance != null) GameRoot.Instance.Started -= Snap; }

        static bool Answered(GameStateManager g) => g.HasFlag(Flags.Answered);
        static bool Here(GameStateManager g) => g.IsPresent(ChapterOneContent.Marguerite) || Answered(g);

        Vector3 Goal(GameStateManager g) => Answered(g) ? vesper.TransformPoint(Berth) : home;

        void Snap()
        {
            var g = GameRoot.Instance.Game;
            if (g == null) return;
            body.gameObject.SetActive(Here(g));
            // The whole contact moves, so her selection ring and touch area go with her.
            transform.position = Goal(g); body.rotation = Answered(g) ? vesper.rotation : adrift;
            velocity = Vector3.zero;
        }

        void LateUpdate()
        {
            var g = GameRoot.Instance.Game;
            if (g == null) return;
            if (Here(g) != Visible) Snap();
            if (!Visible) return;
            bool docking = Answered(g);
            transform.position = Vector3.SmoothDamp(transform.position, Goal(g), ref velocity, docking ? 1.7f : 1f);
            body.rotation = Quaternion.Slerp(body.rotation, docking ? vesper.rotation : adrift * Quaternion.Euler(Mathf.Sin(Time.time * .23f) * 7f, Time.time * 1.4f, Mathf.Sin(Time.time * .31f) * 9f), Time.deltaTime * .7f);
            // Two short flashes and a wait, until somebody answers. Then the light holds steady and low.
            float t = Mathf.Repeat(Time.time, 2.2f);
            float lit = docking ? .5f : t < .2f || t > .4f && t < .6f ? 1.8f : .35f;
            beacon.localScale = beaconScale * lit;
        }
    }
}
