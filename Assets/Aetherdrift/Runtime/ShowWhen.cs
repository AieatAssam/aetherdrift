using UnityEngine;

namespace Aetherdrift
{
    /// <summary>Shows its children while the story holds a flag: a module once it is built, a visitor while it is here. Empty means any.</summary>
    public sealed class ShowWhen : MonoBehaviour
    {
        [SerializeField] string flag = "";
        [SerializeField] string unlessFlag = "";
        public string Flag => flag;

        void Start() { GameRoot.Instance.Changed += Refresh; GameRoot.Instance.Started += Refresh; Refresh(); }
        void OnDestroy() { if (GameRoot.Instance != null) { GameRoot.Instance.Changed -= Refresh; GameRoot.Instance.Started -= Refresh; } }

        void Refresh()
        {
            var game = GameRoot.Instance.Game;
            bool on = game != null && (flag.Length == 0 || game.HasFlag(flag)) && (unlessFlag.Length == 0 || !game.HasFlag(unlessFlag));
            foreach (Transform child in transform) child.gameObject.SetActive(on);
        }
    }
}
