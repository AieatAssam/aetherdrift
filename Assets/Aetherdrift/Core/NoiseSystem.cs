using System;

namespace Aetherdrift.Core
{
    /// <summary>Owns the 0-100 signature. All noise in the game passes through here.</summary>
    public sealed class NoiseSystem
    {
        public const float Max = 100f;
        readonly GameState state;

        public NoiseSystem(GameState state) { this.state = state; }

        public float GlobalSignature => state.Signature;

        /// <summary>Raised for each emission: origin and intensity (0-1) after dampening.</summary>
        public event Action<SimVector, float> OnNoisePulse;

        public static float Dampen(float raw, float camouflage) =>
            raw * (1f - Math.Clamp(camouflage, 0f, 1f));

        public float Emit(SimVector origin, float raw, float camouflage)
        {
            if (raw <= 0f) return 0f;
            float heard = Dampen(raw, camouflage);
            state.Signature = Math.Min(Max, state.Signature + heard);
            OnNoisePulse?.Invoke(origin, Math.Clamp(heard / 30f, 0.05f, 1f));
            return heard;
        }

        public void Reduce(float amount) =>
            state.Signature = Math.Max(0f, state.Signature - Math.Max(0f, amount));
    }
}
