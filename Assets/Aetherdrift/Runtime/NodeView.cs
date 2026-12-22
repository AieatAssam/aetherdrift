using System.Linq;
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
        /// <summary>Where the Vesper lies when she is here, and what the camera frames, both measured from this object. 0 leaves the camera's distance alone.</summary>
        [SerializeField] Vector3 anchor;
        [SerializeField] Vector3 lookAt;
        [SerializeField] float viewDistance;
        Collider touch;
        Transform body;

        public Vector3 Anchorage => transform.position + anchor;
        public Vector3 Focus => transform.position + lookAt;
        public float ViewDistance => viewDistance;

        public string NodeId => nodeId;

        void Awake()
        {
            GameRoot.Instance.Register(this);
            // The Marguerite's own view shows and hides her: she stays in sight alongside once she is no longer a contact.
            if (GetComponent<MargueriteView>() == null) body = transform.Find("Body");
        }

        void Start()
        {
            touch = GetComponent<Collider>();
            GameRoot.Instance.Changed += Refresh;
            Refresh();
        }

        void OnDestroy() { if (GameRoot.Instance != null) GameRoot.Instance.Changed -= Refresh; }

        // ---- In a sweep, people stay themselves --------------------------------
        // Hulls that belong to somebody must never read as what is searching: they only go dim.

        static readonly int SweepLevel = Shader.PropertyToID("_SweepLevel");
        static readonly int[] Paints = { Shader.PropertyToID("_HullColor"), Shader.PropertyToID("_TrimColor"), Shader.PropertyToID("_PaintColor"), Shader.PropertyToID("_RimColor"), Shader.PropertyToID("_GlowColor") };
        Renderer[] people; float dimmed;

        void KeepThemselves()
        {
            float to = NoiseVisuals.SweepLight;
            if (Mathf.Abs(to - dimmed) < .01f && !(to == 0f && dimmed > 0f)) return;
            if (people == null)
            {
                var game = GameRoot.Instance.Game; var kind = game?.Node(nodeId)?.Type;
                bool somebody = game != null && (game.FactionAt(nodeId) != null || kind == SectorType.Enclave || kind == SectorType.Shelter || nodeId == ChapterThreeContent.Rival || game.Chapter.OwnOrdersOnly && nodeId.StartsWith("harbour_"));
                people = somebody && body != null ? body.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            }
            dimmed = to;
            var block = new MaterialPropertyBlock();
            foreach (var r in people)
            {
                if (to <= 0f) { r.SetPropertyBlock(null); continue; }
                block.Clear(); block.SetFloat(SweepLevel, 0f); var m = r.sharedMaterial;
                foreach (int id in Paints) if (m != null && m.HasProperty(id)) { var c = m.GetColor(id) * Mathf.Lerp(1f, .5f, to); c.a = m.GetColor(id).a; block.SetColor(id, c); }
                r.SetPropertyBlock(block);
            }
        }

        // ---- Looked at ---------------------------------------------------------
        Renderer[] lamps; Light[] lights; bool lampsOut;

        /// <summary>Every lamp here goes out at once, and comes back when it has gone.</summary>
        void LampsOut()
        {
            bool off = SceneHooks.LookedPlace == nodeId && body != null;
            if (off == lampsOut) return;
            lampsOut = off;
            if (off)
            {
                lights = body.GetComponentsInChildren<Light>().Where(l => l.enabled).ToArray();
                lamps = body.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.sharedMaterial != null && Lampish.Any(r.sharedMaterial.name.StartsWith)).ToArray();
            }
            foreach (var l in lights) if (l != null) l.enabled = !off;
            foreach (var r in lamps) if (r != null) r.enabled = !off;
        }

        static readonly string[] Lampish = { "Nav", "DerelictBeacon", "TorchGlare", "Sparks", "EnginePlume", "Lamp", "MeshLamp" };

        void Refresh()
        {
            var game = GameRoot.Instance.Game;
            selectionRing.enabled = GameRoot.Instance.SelectedNodeId == nodeId;
            // A place that is not in this chapter, or not here yet, is neither seen nor touched. This object stays on, so it hears about the next change.
            bool here = game != null && game.IsPresent(nodeId);
            if (touch != null) touch.enabled = here;
            if (body != null && body.gameObject.activeSelf != here) body.gameObject.SetActive(here);
            if (post != null) post.SetActive(game != null && game.HasPost(nodeId));
        }

        void Update()
        {
            KeepThemselves(); LampsOut();
            if (spin != null) spin.Rotate(0, spinSpeed * Time.deltaTime, 0, Space.Self);
            // Lean the ring toward the lens; level with the camera it would collapse to a line.
            if (selectionRing.enabled)
                selectionRing.transform.rotation = Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, -Camera.main.transform.forward, 0.6f));
        }
    }
}
