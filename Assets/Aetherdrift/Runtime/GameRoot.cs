using System;
using Aetherdrift.Core;
using UnityEngine;

namespace Aetherdrift
{
    /// <summary>Connects the pure simulation to the scene.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameRoot : MonoBehaviour
    {
        [SerializeField] ChapterSO chapter;

        public static GameRoot Instance { get; private set; }
        public GameStateManager Game { get; private set; }
        public string SelectedNodeId { get; private set; } = "";
        /// <summary>When false the run is never written to disk (automated captures).</summary>
        public bool Persist { get; set; } = true;

        /// <summary>While true the run waits: no arrival line, no interface, no input. For the prologue.</summary>
        public static bool Hold { get; set; }

        public event Action Started;
        public event Action Changed;
        public event Action<string> Logged;
        public event Action<LineDef> Spoke;
        /// <summary>The player picked a contact (not raised when a selection is cleared).</summary>
        public event Action<string> Picked;
        public event Action<Vector3, float> NoisePulse;
        public event Action<SweepPhase> SweepChanged;
        public event Action<Outcome> Ended;

        public static Vector3 ToWorld(SimVector v) => new Vector3(v.X, v.Y, v.Z);

        void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 120;
        }

        void Start() => Begin(SaveStore.Load());

        // A frame after Begin, so every view is listening before the first line is said.
        void Update() { if (!Hold && Game != null && !Game.State.Arrived) Game.Begin(); }

        public void Restart()
        {
            if (Persist) SaveStore.Clear();
            Begin(null);
        }

        void Begin(GameState saved)
        {
            Game = new GameStateManager(chapter.Build(), saved);
            Game.Noise.OnNoisePulse += (origin, intensity) => NoisePulse?.Invoke(ToWorld(origin), intensity);
            Game.Logged += line => Logged?.Invoke(line);
            Game.Spoke += line => Spoke?.Invoke(line);
            Game.SweepChanged += phase => SweepChanged?.Invoke(phase);
            Game.Ended += outcome => Ended?.Invoke(outcome);
            Game.Changed += OnChanged;
            SelectedNodeId = "";
            Started?.Invoke();
            Changed?.Invoke();
        }

        void OnChanged()
        {
            if (Persist)
            {
                if (Game.State.Outcome == Outcome.Playing) SaveStore.Save(Game.State);
                else SaveStore.Clear();
            }
            if (!Game.IsPresent(SelectedNodeId)) SelectedNodeId = "";
            Changed?.Invoke();
        }

        public void Select(string nodeId)
        {
            SelectedNodeId = Game.IsPresent(nodeId) ? nodeId : "";
            if (SelectedNodeId != "") Picked?.Invoke(SelectedNodeId);
            Changed?.Invoke();
        }
    }
}
