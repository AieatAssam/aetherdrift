using System;
using System.Collections.Generic;
using Aetherdrift.Core;
using UnityEngine;

namespace Aetherdrift.Cinematic
{
    /// <summary>
    /// Shows one ending as a pure function of time, like the prologue: Evaluate(t) sets the camera, the light and every shader value,
    /// so any second can be drawn alone. What happens in each film is in its reel (EndingGhost, EndingApex, EndingBroker, EndingJudas).
    /// The Hunters are never drawn. The only signs of them are stars that go out and dust that runs the wrong way.
    /// </summary>
    public sealed class EndingDirector : MonoBehaviour
    {
        /// <summary>A row of Story/ending-timing.csv, with the words from Story/voice-lines.csv.</summary>
        [Serializable] public struct Cue { public string Kind, Id, Text; public float At, Length, Volume, Pitch; [Tooltip("Where each further sentence starts in the recording, in seconds.")] public float[] Starts; }

        public EndingId Ending;
        public Camera Main; public Light Key;
        [Tooltip("Pictures by name. A reel says which of them a shot needs.")] public GameObject[] Sets;
        public Cue[] Cues;

        EndingReel reel; EndingFacts facts;
        public EndingReel Reel => reel ??= Make();
        public float Length => Reel.Length;
        public EndingFacts Facts { get => facts; set { facts = value; reel = null; } }

        EndingReel Make()
        {
            EndingReel r = Ending == EndingId.Ghost ? new EndingGhost() : Ending == EndingId.Apex ? new EndingApex() : Ending == EndingId.Broker ? new EndingBroker() : new EndingJudas();
            r.Bind(this, facts); return r;
        }

        static readonly int CineTime = Shader.PropertyToID("_CineTime"), Sun = Shader.PropertyToID("_CineSun"), SunColor = Shader.PropertyToID("_CineSunColor"), Fill = Shader.PropertyToID("_CineFill"), FillColor = Shader.PropertyToID("_CineFillColor"),
            Ambient = Shader.PropertyToID("_CineAmbient"), Sky = Shader.PropertyToID("_CineSky"), Row0 = Shader.PropertyToID("_CineRow0"), Row1 = Shader.PropertyToID("_CineRow1"), Row2 = Shader.PropertyToID("_CineRow2"), Fade = Shader.PropertyToID("_CineFade"),
            Out = Shader.PropertyToID("_EndOut"), Back = Shader.PropertyToID("_EndBack"), Fray = Shader.PropertyToID("_EndFray"), Umbra = Shader.PropertyToID("_EndUmbra"), Umbra2 = Shader.PropertyToID("_EndUmbra2"),
            Lamp = Shader.PropertyToID("_EndLamp"), LampColor = Shader.PropertyToID("_EndLampColor"), Drift = Shader.PropertyToID("_EndDrift"), Pass = Shader.PropertyToID("_EndPass"), Pass2 = Shader.PropertyToID("_EndPass2"), Shape = Shader.PropertyToID("_EndShape"), CoolId = Shader.PropertyToID("_EndCool"), KnotsId = Shader.PropertyToID("_EndKnots"), MendId = Shader.PropertyToID("_EndMend"), HideId = Shader.PropertyToID("_EndHide"), RichId = Shader.PropertyToID("_EndRich"), DiscId = Shader.PropertyToID("_EndDisc"), QuietId = Shader.PropertyToID("_EndQuiet"),
            Earth = Shader.PropertyToID("_CineEarth"), EarthInv = Shader.PropertyToID("_CineEarthInv"), City = Shader.PropertyToID("_CineCity"), Break = Shader.PropertyToID("_CineBreak"), Lantern = Shader.PropertyToID("_CineLantern"), Windows = Shader.PropertyToID("_CineWindows"), Sections = Shader.PropertyToID("_CineSection");
        static readonly Matrix4x4[] whole = { Matrix4x4.identity, Matrix4x4.identity, Matrix4x4.identity, Matrix4x4.identity };

        public void Evaluate(float t, int width, int height)
        {
            t = Mathf.Clamp(t, 0, Length); int shot = Reel.ShotAt(t); var look = EndingLook.Plain;
            foreach (var s in Sets) if (s != null) { bool on = Reel.Needs(shot, s.name); if (s.activeSelf != on) s.SetActive(on); }
            var p = Reel.View(shot, t, (float)width / height);
            Main.transform.SetPositionAndRotation(p.At, p.Turn); Main.fieldOfView = p.Fov; Main.nearClipPlane = p.Near; Main.farClipPlane = 4000;
            Reel.Stage(shot, t, ref look);
            foreach (var s in Reel.Ships) if (s != null && s.isActiveAndEnabled) s.Apply();

            Shader.SetGlobalFloat(CineTime, t);
            Shader.SetGlobalVector(Sun, look.Sun.normalized); Shader.SetGlobalVector(SunColor, look.SunColor); Shader.SetGlobalVector(Fill, EndingReel.With(look.Fill.normalized, look.Wrap)); Shader.SetGlobalVector(FillColor, look.FillColor); Shader.SetGlobalVector(Ambient, look.Ambient);
            Shader.SetGlobalVector(Sky, new Vector4(look.Galaxy, 0, 0, look.Stars)); var m = Matrix4x4.Rotate(look.SkyTurn); Shader.SetGlobalVector(Row0, m.GetRow(0)); Shader.SetGlobalVector(Row1, m.GetRow(1)); Shader.SetGlobalVector(Row2, m.GetRow(2));
            Shader.SetGlobalVector(Out, EndingReel.With(look.OutFrom.normalized, Tide(look.Out))); Shader.SetGlobalVector(Back, EndingReel.With(look.BackFrom.normalized, Tide(look.Back))); Shader.SetGlobalVector(Fray, new Vector4(look.Fray, look.FrayMove, 0, 0));
            Shader.SetGlobalVector(Umbra, EndingReel.With(look.UmbraWay.normalized, look.UmbraAt)); Shader.SetGlobalVector(Umbra2, new Vector4(look.UmbraSoft, 0, 0, 0));
            Shader.SetGlobalVector(Lamp, EndingReel.With(look.LampAt, look.Lamp)); Shader.SetGlobalVector(LampColor, EndingReel.With(look.LampColor, look.LampSoft));
            Shader.SetGlobalVector(Drift, EndingReel.With(look.Drift, look.Dust)); Shader.SetGlobalVector(Pass, EndingReel.With(look.PassWay.normalized, look.PassAt)); Shader.SetGlobalVector(Pass2, new Vector4(look.PassPush, look.PassDeep, look.PassBlow, look.PassDark));
            Shader.SetGlobalFloat(Shape, look.Shape); Shader.SetGlobalFloat(CoolId, look.Cool); Shader.SetGlobalFloat(KnotsId, look.Knots ? 1 : 0); Shader.SetGlobalVector(MendId, EndingReel.With(look.MendAt.normalized, look.MendAt.sqrMagnitude > 0 ? 1 : 0)); Shader.SetGlobalVector(HideId, EndingReel.With(look.HideAt.normalized, look.Hide)); Shader.SetGlobalVector(RichId, EndingReel.With(look.RichAt.normalized, look.Rich)); Shader.SetGlobalVector(DiscId, look.Disc != null ? EndingReel.With(look.Disc.position, look.Disc.lossyScale.x) : Vector4.zero); Shader.SetGlobalVector(QuietId, EndingReel.With(look.QuietAt.normalized, look.Quiet)); Shader.SetGlobalVector(Fade, new Vector4(0, Mathf.Clamp01(Reel.Black(t)), 0, 0));
            // Only the first five seconds of the Apex show the Earth as it was; it reads the prologue's own values.
            Shader.SetGlobalVector(City, look.City); Shader.SetGlobalVector(Break, new Vector4(0, 0, 0, 1)); Shader.SetGlobalVector(Lantern, EndingReel.With(look.LampAt, look.Flare)); Shader.SetGlobalVector(Windows, new Vector4(0, 1, 0, 0)); Shader.SetGlobalMatrixArray(Sections, whole);
            if (look.Earth != null) { var e = look.Earth; Shader.SetGlobalVector(Earth, EndingReel.With(e.position, e.lossyScale.x)); Shader.SetGlobalMatrix(EarthInv, Matrix4x4.Rotate(Quaternion.Inverse(e.rotation))); }

            float power = Mathf.Max(look.SunColor.x, Mathf.Max(look.SunColor.y, look.SunColor.z)); Key.enabled = power > .001f; Key.transform.rotation = Quaternion.LookRotation(-look.Sun);
        }

        /// <summary>Draws the film's closing picture instead of a moment of the film: the one that stays behind the end card.</summary>
        public float StillGain => Reel.ClosingGain;
        public void Still(int width, int height)
        {
            var s = Reel.Closing(height > width); Evaluate(s.At, width, height); Shader.SetGlobalVector(Fade, Vector4.zero); Main.transform.rotation *= Quaternion.Euler(s.Down, s.Right, 0); Main.fieldOfView *= s.Wide;
        }

        /// <summary>0 nothing has changed, 1 the whole sky has. The noise in the edge needs room at both ends.</summary>
        static float Tide(float k) => k <= 0 ? -.5f : Mathf.Lerp(-.36f, 1.36f, k);
    }

    /// <summary>The light and the sky of one moment.</summary>
    public struct EndingLook
    {
        public Vector3 Sun, SunColor, Fill, FillColor, Ambient, LampAt, LampColor, Drift, PassWay, OutFrom, BackFrom, UmbraWay;
        public float Wrap, Galaxy, Stars, Out, Back, Fray, FrayMove, Lamp, LampSoft, Flare, Dust, PassAt, PassPush, PassDeep, PassBlow, PassDark, UmbraAt, UmbraSoft, Shape;
        public Quaternion SkyTurn; public Vector4 City; public Vector3 RichAt, MendAt, HideAt, QuietAt; public float Rich, Hide, Quiet, Cool; public bool Knots; public Transform Earth, Disc;
        public static EndingLook Plain => new EndingLook
        {
            Sun = Vector3.up, Fill = Vector3.up, Wrap = .4f, Ambient = new Vector3(.010f, .013f, .018f), LampColor = Vector3.one, LampSoft = 1, PassWay = Vector3.right, PassAt = -1e4f, PassDeep = 1, OutFrom = Vector3.left, BackFrom = Vector3.left, Fray = 1,
            UmbraWay = Vector3.up, UmbraAt = -1e6f, UmbraSoft = 1, Galaxy = .2f, Stars = 1, SkyTurn = Quaternion.identity, City = new Vector4(-1, 1, .05f, 0), Dust = 1
        };
    }

    public struct EndingPose
    {
        public Vector3 At; public Quaternion Turn; public float Fov, Near;
        public EndingPose(Vector3 at, Vector3 look, float fov, float roll = 0, float near = .3f) { At = at; Turn = Quaternion.LookRotation(look - at, Vector3.up) * Quaternion.Euler(0, 0, roll); Fov = fov; Near = near; }
        public static EndingPose Along(Vector3 at, Vector3 way, float fov, float roll = 0, float near = .3f) => new EndingPose(at, at + way, fov, roll, near);
        public static EndingPose Mix(EndingPose a, EndingPose b, float k) => new EndingPose { At = Vector3.LerpUnclamped(a.At, b.At, k), Turn = Quaternion.SlerpUnclamped(a.Turn, b.Turn, k), Fov = Mathf.LerpUnclamped(a.Fov, b.Fov, k), Near = Mathf.Lerp(a.Near, b.Near, k) };
    }

    /// <summary>One film: its cuts, its cameras and what is lit when. No state is kept from frame to frame.</summary>
    public abstract class EndingReel
    {
        protected EndingDirector D; protected EndingFacts Facts; protected Transform Root(string set) => Set(set).transform;
        public readonly List<EndingShip> Ships = new List<EndingShip>();
        public abstract float Length { get; }
        /// <summary>Second at which each shot starts.</summary>
        protected abstract float[] Cuts { get; }
        /// <summary>Set by View before Stage runs: some pictures are arranged differently upright.</summary>
        protected bool Tall;
        /// <summary>Seconds drawn once behind black, so that no cut waits for the GPU.</summary>
        public virtual IEnumerable<float> Warm { get { for (int i = 0; i < Cuts.Length; i++) yield return Mathf.Min(Length - .1f, Cuts[i] + ((i + 1 < Cuts.Length ? Cuts[i + 1] : Length) - Cuts[i]) * .6f); } }

        public void Bind(EndingDirector d, EndingFacts facts) { D = d; Facts = facts; Bound(); foreach (var s in d.Sets) if (s != null) Ships.AddRange(s.GetComponentsInChildren<EndingShip>(true)); }
        protected virtual void Bound() { }
        public int ShotAt(float t) { int s = 0; for (int i = 0; i < Cuts.Length; i++) if (t >= Cuts[i]) s = i; return s; }
        public abstract bool Needs(int shot, string set);
        public abstract void Stage(int shot, float t, ref EndingLook l);
        protected abstract EndingPose Frame(int shot, float t, bool tall);
        public abstract float Black(float t);
        /// <summary>The second, and how far the eye turns from there (degrees) and opens, for the picture behind the end card. The card's words cover the lower two thirds upright, and a column in the lower half when wide.</summary>
        public abstract (float At, float Down, float Right, float Wide) Closing(bool tall);
        /// <summary>How much brighter that picture is shown than in the film. It stands for as long as the card is read.</summary>
        public virtual float ClosingGain => 1;
        /// <summary>How much the frame breathes, as a share of its field of view. 0 is a camera bolted down.</summary>
        protected virtual float Breath(int shot, float t) => .0030f;

        /// <summary>Fov is vertical for a 16:10 screen. Portrait has its own framing, not a crop.</summary>
        public EndingPose View(int shot, float t, float aspect)
        {
            float tall = Smooth(1.25f, .62f, aspect); Tall = tall > .5f; var p = tall <= 0 ? Frame(shot, t, false) : tall >= 1 ? Frame(shot, t, true) : EndingPose.Mix(Frame(shot, t, false), Frame(shot, t, true), tall);
            float shake = p.Fov * Breath(shot, t) * 2f; if (shake <= 0) return p;
            p.Turn *= Quaternion.Euler((Mathf.PerlinNoise(t * .33f, 1.7f) - .5f + (Mathf.PerlinNoise(t * 1.3f, 5.1f) - .5f) * .25f) * shake, (Mathf.PerlinNoise(t * .29f, 9.3f) - .5f + (Mathf.PerlinNoise(t * 1.1f, 2.9f) - .5f) * .25f) * shake, (Mathf.PerlinNoise(t * .21f, 4.4f) - .5f) * .8f * shake);
            return p;
        }

        // ---- Small things every reel uses ----------------------------------

        protected GameObject Set(string name) { foreach (var s in D.Sets) if (s != null && s.name == name) return s; throw new InvalidOperationException("No picture called " + name); }
        protected EndingShip Ship(string set, string name) { foreach (var s in Set(set).GetComponentsInChildren<EndingShip>(true)) if (s.name == name) return s; throw new InvalidOperationException($"No {name} in {set}"); }
        protected static void Tint(Renderer r, Vector3 rgb) { var b = new MaterialPropertyBlock(); b.SetVector(ColorId, With(rgb, 1)); r.SetPropertyBlock(b); r.enabled = rgb.sqrMagnitude > 1e-9f; }
        static readonly int ColorId = Shader.PropertyToID("_Color");

        public static Vector4 With(Vector3 v, float w) => new Vector4(v.x, v.y, v.z, w);
        protected static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        protected static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        protected static float Ease(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * x * (x * (x * 6 - 15) + 10); }
        protected static float Line(float a, float b, float x) => Mathf.Clamp01((x - a) / (b - a));
        /// <summary>Starts moving and never quite settles: a camera on a long, heavy arm.</summary>
        protected static float Glide(float a, float b, float x) => Mathf.Lerp(Line(a, b, x), Smooth(a, b, x), .5f);
        /// <summary>Up fast, then a long fall.</summary>
        protected static float Pulse(float at, float t, float rise, float fall) => t < at ? 0 : t < at + rise ? Smooth(at, at + rise, t) : Mathf.Exp(-(t - at - rise) / fall);
        /// <summary>The Earth, the Moon and the galaxy hold still between shots of one film; only this turns the sky.</summary>
        protected static Quaternion SkyFrom(Vector3 band, Vector3 pole) { var x = band.normalized; var y = Vector3.ProjectOnPlane(pole, x).normalized; return Quaternion.LookRotation(Vector3.Cross(x, y), y); }
    }
}
