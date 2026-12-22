using UnityEngine;

namespace Aetherdrift.Cinematic
{
    /// <summary>One hull in an ending film. The film writes these numbers every frame and Apply hands them to its renderers.</summary>
    public sealed class EndingShip : MonoBehaviour
    {
        public Renderer[] Skins = new Renderer[0], Lamps = new Renderer[0];
        [Tooltip("Tells the hulls of one fleet apart.")] public float Seed;
        /// <summary>How it lies when nothing disturbs it, in degrees.</summary>
        public Vector3 Rest;
        /// <summary>Share of windows lit, their brightness, engine throats, and how hot the light is (0 is cold iron).</summary>
        [Range(0, 1)] public float Lit; public float Bright = 1, Throat, Heat = 1;
        public Vector4 DecksA = Vector4.one, DecksB = Vector4.one;
        public Vector4 Near = new Vector4(0, 0, 0, 1); [ColorUsage(false, true)] public Color NearColor = Color.black;
        /// <summary>For the Lantern: how bright, how far round it is lit, and the run of lamps that failed.</summary>
        public float Glow, Wake; public Vector4 Cut;
        /// <summary>One window alone: where it is, how near a pane must be to belong to it, and how lit.</summary>
        public Vector4 One; public float OneLit; public Vector3 OneTint = new Vector3(1f, .5f, .17f);
        public float LampOn, LampOff, LampGain = 1;
        /// <summary>Below 1 the whole hull is held in shadow.</summary>
        public float Shade = 1;
        /// <summary>Below 1 it dissolves into the dark, and the stars behind it come back.</summary>
        public float Thin = 1;
        /// <summary>Below 1 the plates are darker but her lamps are not. Band is the light the decks throw on her own side.</summary>
        public float Base = 1, Band;
        /// <summary>Soft light from the ships beside her: the side it comes from (world) and its colour.</summary>
        public Vector3 KinFrom = Vector3.up; public Vector3 Kin;

        static readonly int LitId = Shader.PropertyToID("_Lit"), LightsId = Shader.PropertyToID("_Lights"), ThroatId = Shader.PropertyToID("_Throat"), HeatId = Shader.PropertyToID("_Heat"), AId = Shader.PropertyToID("_DecksA"), BId = Shader.PropertyToID("_DecksB"),
            NearId = Shader.PropertyToID("_Near"), NearColorId = Shader.PropertyToID("_NearColor"), GlowId = Shader.PropertyToID("_Glow"), WakeId = Shader.PropertyToID("_Wake"), CutId = Shader.PropertyToID("_Cut"),
            KinId = Shader.PropertyToID("_Kin"), KinColorId = Shader.PropertyToID("_KinColor"), OneColorId = Shader.PropertyToID("_OneColor"), BaseId = Shader.PropertyToID("_Base"), BandId = Shader.PropertyToID("_Band"), ShadeId = Shader.PropertyToID("_Shade"), ThinId = Shader.PropertyToID("_Thin"), OneId = Shader.PropertyToID("_One"), OneLitId = Shader.PropertyToID("_OneLit"),
            OnId = Shader.PropertyToID("_On"), OffId = Shader.PropertyToID("_Off"), GainId = Shader.PropertyToID("_Gain");
        MaterialPropertyBlock skin, lamp;

        public void Deck(int i, float v) { if (i < 4) DecksA[i] = v; else DecksB[i - 4] = v; }
        public void Decks(float v) { DecksA = DecksB = Vector4.one * v; }

        public void Apply()
        {
            skin ??= new MaterialPropertyBlock(); lamp ??= new MaterialPropertyBlock();
            skin.SetFloat(LitId, Lit); skin.SetFloat(LightsId, Bright); skin.SetFloat(ThroatId, Throat); skin.SetFloat(HeatId, Heat); skin.SetFloat(ShadeId, Shade); skin.SetFloat(ThinId, Thin); skin.SetFloat(BaseId, Base); skin.SetFloat(BandId, Band); skin.SetVector(KinId, new Vector4(KinFrom.x, KinFrom.y, KinFrom.z, .4f)); skin.SetVector(KinColorId, Kin); skin.SetVector(AId, DecksA); skin.SetVector(BId, DecksB);
            skin.SetVector(NearId, Near); skin.SetVector(NearColorId, NearColor); skin.SetFloat(GlowId, Glow); skin.SetFloat(WakeId, Wake); skin.SetVector(CutId, Cut); skin.SetVector(OneId, One); skin.SetFloat(OneLitId, OneLit); skin.SetVector(OneColorId, OneTint);
            foreach (var r in Skins) if (r != null) { r.SetPropertyBlock(skin); r.enabled = Thin > .01f; }
            lamp.SetFloat(OnId, LampOn); lamp.SetFloat(OffId, LampOff); lamp.SetFloat(GainId, LampGain); lamp.SetFloat(HeatId, Heat);
            foreach (var r in Lamps) if (r != null) { r.SetPropertyBlock(lamp); r.enabled = LampOn > 0 && LampGain > 0 && LampOff < 1; }
        }
    }
}
