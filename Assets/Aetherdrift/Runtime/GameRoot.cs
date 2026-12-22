using System;
using System.Collections.Generic;
using Aetherdrift.Core;
using UnityEngine;

namespace Aetherdrift
{
    /// <summary>Connects the running chapter to this scene. The campaign itself lives in Journey.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameRoot : MonoBehaviour
    {
        /// <summary>Which chapters this scene can show: ChapterDefinition.Look.</summary>
        [SerializeField] string look = "shallows";

        public static GameRoot Instance { get; private set; }
        public GameStateManager Game { get; private set; }
        public string SelectedNodeId { get; private set; } = "";

        /// <summary>When false nothing is read from or written to the player's saves (captures).</summary>
        public bool Persist { get => SaveStore.OnDisk; set => SaveStore.OnDisk = value; }

        /// <summary>While true the run waits: no arrival line, no interface, no input. For the prologue.</summary>
        public static bool Hold { get; set; }

        public event Action Started;
        public event Action Changed;
        public event Action<string> Logged;
        public event Action<LineDef> Spoke;
        /// <summary>A sound the story asks for, by id.</summary>
        public event Action<string> Cued;
        /// <summary>The player picked a contact (not raised when a selection is cleared).</summary>
        public event Action<string> Picked;
        public event Action<Vector3, float> NoisePulse;
        public event Action<SweepPhase> SweepChanged;
        public event Action<Outcome> Ended;

        public static Vector3 ToWorld(SimVector v) => new Vector3(v.X, v.Y, v.Z);

        // ---- Where things stand. The scene owns that; the rules only know names. ----

        readonly Dictionary<string, NodeView> views = new Dictionary<string, NodeView>();
        public void Register(NodeView view) => views[view.NodeId] = view;
        public NodeView View(string nodeId) => nodeId != null && views.TryGetValue(nodeId, out var v) ? v : null;

        /// <summary>The place itself.</summary>
        public Vector3 PlaceOf(string nodeId) => View(nodeId) is { } v ? v.transform.position : Game?.Node(nodeId) is { } n ? ToWorld(n.Position) : Vector3.zero;
        /// <summary>Where the Vesper lies when she is there.</summary>
        public Vector3 AnchorageOf(string nodeId) => View(nodeId) is { } v ? v.Anchorage : PlaceOf(nodeId);
        /// <summary>What the camera should frame.</summary>
        public Vector3 FocusOf(string nodeId) => View(nodeId) is { } v ? v.Focus : PlaceOf(nodeId);

        void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 120;
            gameObject.AddComponent<SceneHooks>(); gameObject.AddComponent<TitleView>();
        }

        void Start()
        {
            Journey.Open();
            if (!Journey.Fits(look)) return;
            Game = Journey.Campaign.Game;
            Game.Noise.OnNoisePulse += OnNoise; Game.Logged += OnLogged; Game.Spoke += OnSpoke; Game.Cued += OnCued;
            Game.SweepChanged += OnSweep; Game.Ended += OnEnded; Game.Changed += OnChanged;
            Started?.Invoke();
            Changed?.Invoke();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (Game == null) return;
            Game.Noise.OnNoisePulse -= OnNoise; Game.Logged -= OnLogged; Game.Spoke -= OnSpoke; Game.Cued -= OnCued;
            Game.SweepChanged -= OnSweep; Game.Ended -= OnEnded; Game.Changed -= OnChanged;
        }

        /// <summary>True while orders can be given.</summary>
        public static bool Playing => !Hold && Journey.Stage == Stage.Play && !Journey.Leaving && Instance != null && Instance.Game != null;

        // Not before the title and the chapter's name are gone, and every view is listening.
        void Update() { if (Playing && !Game.State.Arrived && Journey.Dark < .5f) Game.Begin(); }

        void OnNoise(SimVector origin, float intensity)
        {
            string at = Game.State.LocationId;
            var here = Game.Node(at);
            if (here == null || !Same(here.Position, origin))
            {
                at = "";
                foreach (var n in Game.Nodes) if (Same(n.Position, origin)) { at = n.Id; break; }
                NoisePulse?.Invoke(at == "" ? ToWorld(origin) : PlaceOf(at), intensity);
            }
            else NoisePulse?.Invoke(AnchorageOf(at), intensity);
        }
        static bool Same(SimVector a, SimVector b) => a.X == b.X && a.Y == b.Y && a.Z == b.Z;

        void OnLogged(string line) => Logged?.Invoke(line);
        void OnSpoke(LineDef line) => Spoke?.Invoke(line);
        void OnCued(string sfx) => Cued?.Invoke(sfx);
        void OnSweep(SweepPhase phase) => SweepChanged?.Invoke(phase);
        void OnEnded(Outcome outcome) => Ended?.Invoke(outcome);

        void OnChanged()
        {
            Journey.Save();
            if (!Game.IsPresent(SelectedNodeId)) SelectedNodeId = "";
            Changed?.Invoke();
        }

        /// <summary>For the automated player only: who chose what.</summary>
        public static System.Action<string, string> Selected;

        public void Select(string nodeId)
        {
            Selected?.Invoke(nodeId, new System.Diagnostics.StackTrace().GetFrame(1)?.GetMethod()?.Name);
            if (Game == null) return;
            SelectedNodeId = !string.IsNullOrEmpty(nodeId) && Game.IsPresent(nodeId) ? nodeId : "";
            if (SelectedNodeId != "") Picked?.Invoke(SelectedNodeId);
            Changed?.Invoke();
        }
    }
}
