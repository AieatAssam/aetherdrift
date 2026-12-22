using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aetherdrift.Cinematic
{
    public enum Shot { Black, Lantern, Waiting, Triton, Titan, Ceres, StarsOut, MoonShadow, LastEvening, CrustClose, BreakWide, Aftermath, Rule, Title }

    /// <summary>
    /// The prologue as a pure function of time. Evaluate(t) sets the cameras, lights and every shader value,
    /// so any second can be drawn alone. Nothing here keeps state between frames.
    /// The Hunters are never drawn. The only signs of them are lights that stop.
    /// </summary>
    public sealed class PrologueDirector : MonoBehaviour
    {
        public const float Length = 112f;

        [Serializable] public struct Cue { public string Id; public string Text; public float At; }

        public Camera Main, Next;
        public Light Key;
        [Tooltip("One root per Shot that has a picture; layers match.")] public GameObject[] Sets;
        public Transform LanternFar, WideEarth;
        [Tooltip("The loose sections of crust: hinge, axis and outward direction, in Earth's frame.")] public Vector3[] SectionPivot, SectionAxis, SectionUp;
        public Cue[] Cues;

        public const int FirstLayer = 12;

        // Shot boundaries. The outer times are the composer's contract (Story/prologue-timing.csv).
        static readonly (float start, Shot shot)[] Cuts =
        {
            (0, Shot.Black), (4, Shot.Lantern), (18, Shot.Waiting), (25, Shot.Triton), (30.2f, Shot.Titan), (35f, Shot.Ceres), (42, Shot.StarsOut),
            (54, Shot.MoonShadow), (64, Shot.LastEvening), (76f, Shot.CrustClose), (79.6f, Shot.BreakWide), (84, Shot.Aftermath), (95, Shot.Rule), (106, Shot.Title)
        };
        // Slow dissolves; everything else is a hard cut. Time of the cut, and how long the pictures overlap before it.
        static readonly (float at, float length)[] Dissolves = { (18f, 2.0f) };
        // The Lantern's calls: when, and how strong. After 48 it falters; at 71 it is dead.
        static readonly Vector2[] Calls =
        {
            new Vector2(6.6f, 1), new Vector2(10.4f, 1), new Vector2(14.2f, 1), new Vector2(18.6f, 1), new Vector2(21.4f, 1), new Vector2(42.4f, 1), new Vector2(45.6f, .9f),
            new Vector2(48.9f, .55f), new Vector2(50.7f, .32f), new Vector2(52.9f, .16f), new Vector2(64.6f, .8f), new Vector2(67.2f, .6f), new Vector2(69.4f, .4f)
        };

        public Shot ShotAt(float t) { var s = Shot.Black; foreach (var c in Cuts) if (t >= c.start) s = c.shot; return s; }
        /// <summary>Two shots may share one set.</summary>
        static Shot SetOf(Shot shot) => shot == Shot.BreakWide || shot == Shot.CrustClose ? Shot.LastEvening : shot == Shot.Title ? Shot.Rule : shot;

        static readonly int CineTime = Shader.PropertyToID("_CineTime"), Sun = Shader.PropertyToID("_CineSun"), SunColor = Shader.PropertyToID("_CineSunColor"), Fill = Shader.PropertyToID("_CineFill"),
            FillColor = Shader.PropertyToID("_CineFillColor"), Ambient = Shader.PropertyToID("_CineAmbient"), Earth = Shader.PropertyToID("_CineEarth"), EarthInv = Shader.PropertyToID("_CineEarthInv"),
            Sections = Shader.PropertyToID("_CineSection"), Sweep = Shader.PropertyToID("_CineSweep"), City = Shader.PropertyToID("_CineCity"), Break = Shader.PropertyToID("_CineBreak"), Lantern = Shader.PropertyToID("_CineLantern"), Sky = Shader.PropertyToID("_CineSky"),
            Row0 = Shader.PropertyToID("_CineRow0"), Row1 = Shader.PropertyToID("_CineRow1"), Row2 = Shader.PropertyToID("_CineRow2"), Call = Shader.PropertyToID("_CineCall"),
            Windows = Shader.PropertyToID("_CineWindows"), Giant = Shader.PropertyToID("_CineGiant"), Fade = Shader.PropertyToID("_CineFade"), NextTex = Shader.PropertyToID("_CineNext");

        float time;
        Shot mainShot, nextShot;
        RenderTexture nextTarget;

        void OnEnable() { RenderPipelineManager.beginCameraRendering += Begin; }
        void OnDisable() { RenderPipelineManager.beginCameraRendering -= Begin; if (nextTarget != null) { nextTarget.Release(); DestroyImmediate(nextTarget); } }

        /// <summary>Two cameras may show two shots at once, each with its own sun, so shader values are set per camera.</summary>
        void Begin(ScriptableRenderContext context, Camera cam)
        {
            if (cam == Main) Stage(mainShot, time);
            else if (cam == Next) Stage(nextShot, time);
        }

        public void Evaluate(float t, int width, int height)
        {
            time = t = Mathf.Clamp(t, 0, Length);
            float aspect = (float)width / height;
            mainShot = ShotAt(t); nextShot = Shot.Black; float mix = 0;
            foreach (var d in Dissolves) if (t >= d.at - d.length && t < d.at) { nextShot = ShotAt(d.at); mix = Smooth(d.at - d.length, d.at, t); }
            for (int i = 0; i < Sets.Length; i++) if (Sets[i] != null) Sets[i].SetActive(i == (int)SetOf(mainShot) || i == (int)SetOf(nextShot));
            Place(Main, mainShot, t, aspect);
            Next.enabled = nextShot != Shot.Black;
            if (Next.enabled)
            {
                if (nextTarget == null || nextTarget.width != width || nextTarget.height != height)
                {
                    if (nextTarget != null) nextTarget.Release();
                    nextTarget = new RenderTexture(width, height, 24, RenderTextureFormat.DefaultHDR) { name = "Dissolve", antiAliasing = 4 };
                }
                Next.targetTexture = nextTarget; Shader.SetGlobalTexture(NextTex, nextTarget);
                Place(Next, nextShot, t, aspect);
            }
            Shader.SetGlobalVector(Fade, new Vector4(mix, Black(t), 0, 0));
            Stage(mainShot, t);
        }

        // The score's blows on the last evening, and how much of the Earth is dark after each. All of it is gone at the cut, 71.
        static readonly Vector2[] Blows = { new Vector2(64f, .12f), new Vector2(65.75f, .30f), new Vector2(67.5f, .44f), new Vector2(68.38f, .52f), new Vector2(69.25f, .64f), new Vector2(69.69f, .72f),
            new Vector2(70.12f, .80f), new Vector2(70.40f, .87f), new Vector2(70.62f, .93f), new Vector2(70.80f, .97f), new Vector2(70.93f, 1.01f) };
        static float Darkness(float t)
        {
            float x = -.03f;
            for (int i = 0; i < Blows.Length; i++) { if (t < Blows[i].x) break; float gap = (i + 1 < Blows.Length ? Blows[i + 1].x : 71f) - Blows[i].x, k = Mathf.Clamp01((t - Blows[i].x) / Mathf.Min(gap, 1.1f)); x = Mathf.Lerp(x, Blows[i].y, 1 - (1 - k) * (1 - k)); }
            return x;
        }

        /// <summary>1 is black.</summary>
        static float Black(float t)
        {
            if (t < 4f) return 1;
            if (t < 7f) return 1 - Smooth(4f, 6.4f, t);
            if (t >= 24.6f && t < 25.8f) return t < 25f ? Smooth(24.6f, 25f, t) : 1 - Smooth(25f, 25.7f, t);
            if (t >= 53.5f && t < 55.6f) return t < 54f ? Smooth(53.5f, 53.98f, t) : 1 - Smooth(54f, 55.5f, t);
            if (t >= 63.6f && t < 65f) return t < 64f ? Smooth(63.6f, 63.98f, t) : 1 - Smooth(64f, 64.4f, t);
            if (t >= 84f && t < 85.6f) return 1 - Smooth(84.1f, 85.5f, t);
            if (t >= 93.9f && t < 96.4f) return t < 95f ? Smooth(93.9f, 94.95f, t) : 1 - Smooth(95.02f, 96.4f, t);      // two pictures of one ship can not be laid over each other
            if (t > 103.4f) return Mathf.Max(.34f * Smooth(103.4f, 106.5f, t), Smooth(110.8f, 111.9f, t));     // the name stands over the sky the game opens on
            return 0;
        }

        // ---- Small maths ---------------------------------------------------

        static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        static float Ease(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * x * (x * (x * 6 - 15) + 10); }
        static float Line(float a, float b, float x) => Mathf.Clamp01((x - a) / (b - a));
        /// <summary>Starts moving and never quite settles: a camera on a long, heavy arm.</summary>
        static float Glide(float a, float b, float x) => Mathf.Lerp(Line(a, b, x), Smooth(a, b, x), .5f);

        static float LanternGlow(float t)
        {
            float lit = Smooth(5.6f, 7.0f, t); if (t > 40 && t < 54) lit = 1; if (t >= 71f) lit = 0;
            float hold = t < 48 ? .30f : t < 54 ? Mathf.Lerp(.30f, .07f, Line(48, 53, t)) : Mathf.Lerp(.22f, .10f, Line(64, 71, t));
            float v = hold;
            foreach (var c in Calls) { float x = t - c.x; if (x > 0) v += c.y * Smooth(0, .35f, x) * Mathf.Exp(-Mathf.Max(0, x - .35f) / 1.15f); }
            if (t > 48 && t < 54) v *= .78f + .22f * Mathf.PerlinNoise(t * 7f, 3.1f);           // failing, not flashing
            if (t > 70.6f && t < 71f) v *= 1 - Smooth(70.6f, 71f, t);
            return v * lit;
        }

        static Vector4 Waves(float t, float duration)
        {
            var w = new Vector4(-1, -1, -1, 1); int k = 0;
            for (int i = Calls.Length - 1; i >= 0 && k < 3; i--) if (Calls[i].x <= t && t - Calls[i].x < duration) w[k++] = (t - Calls[i].x) / duration;
            return w;
        }

        // ---- Light and shader state ----------------------------------------

        static Vector4 Dir(Vector3 v, float w = 0) { v.Normalize(); return new Vector4(v.x, v.y, v.z, w); }
        static Vector4 Rgb(float r, float g, float b, float k = 1, float w = 0) => new Vector4(r * k, g * k, b * k, w);

        void Stage(Shot shot, float t)
        {
            Shader.SetGlobalFloat(CineTime, t);
            Vector4 sun = Dir(new Vector3(.4f, .3f, .8f)), sunColor = Rgb(1, .93f, .84f, 5f), fill = Dir(Vector3.up, .4f), fillColor = Vector4.zero, ambient = Rgb(.02f, .025f, .035f, .5f);
            Vector4 city = new Vector4(-1, 1, .05f, t * .00006f), broken = new Vector4(0, 0, 0, 1), sky = new Vector4(.10f, 0, 0, .7f), windows = new Vector4(0, 1, 0, 0);
            Vector3 lantern = Vector3.zero; float glow = 0; var skyTurn = Quaternion.Euler(28, 40, 62); Transform earth = null; float earthRadius = 1;

            switch (shot)
            {
                case Shot.Lantern:
                    sun = Dir(new Vector3(.90f, -.50f, .38f)); glow = LanternGlow(t); earth = Sets[(int)shot].transform.Find("Earth"); ambient = Rgb(.17f, .15f, .14f, .10f, 5f);
                    fill = Dir(new Vector3(-.35f, -.45f, -1f), .35f); fillColor = Rgb(1f, .74f, .50f, 7f); sunColor = Rgb(1, .93f, .84f, 3.8f); city.y = .62f; city.z = .05f; skyTurn = Quaternion.Euler(10, 200, 38); sky.x = .16f;
                    break;
                case Shot.Waiting:
                    sun = Dir(new Vector3(.93f, -.20f, .31f)); sunColor = Rgb(1, .92f, .82f, 3.2f); glow = LanternGlow(t); earth = Sets[(int)shot].transform.Find("Earth"); city.y = 1.0f; city.z = .05f; skyTurn = Quaternion.Euler(18, 118, 52); sky.x = .30f;
                    fill = Dir(new Vector3(-.5f, -.5f, -1), .4f); fillColor = Rgb(1f, .76f, .53f, 4.6f); ambient = Rgb(.17f, .15f, .14f, .10f);
                    break;
                case Shot.Triton: sun = Dir(new Vector3(-.82f, .16f, .48f)); sky.w = .7f; sunColor = Rgb(.95f, .97f, 1, 3.0f); skyTurn = Quaternion.Euler(70, 10, 20); ambient = Rgb(.10f, .20f, .45f, .035f); fill = Dir(new Vector3(.4f, .4f, .5f), .5f); fillColor = Rgb(.12f, .28f, .75f, .10f); break;
                case Shot.Titan: sun = Dir(new Vector3(.90f, .40f, .02f)); sunColor = Rgb(1, .96f, .90f, 3.0f); skyTurn = Quaternion.Euler(-40, 150, 80); break;
                case Shot.Ceres: sun = Dir(new Vector3(-.78f, .40f, .10f)); sunColor = Rgb(1, .95f, .88f, 5.0f); skyTurn = Quaternion.Euler(12, 262, 24); sky.x = .16f; ambient = Rgb(.10f, .12f, .2f, .02f); break;
                case Shot.StarsOut:
                    sun = Dir(new Vector3(-.9f, .3f, -.5f)); sunColor = Rgb(1, .92f, .82f, 1.0f); glow = LanternGlow(t); skyTurn = StarsOutSky; sky.x = .24f; sky.w = 1.5f; sky.z = Mathf.Pow(Line(43.6f, 53.6f, t), 1.15f);
                    fill = Dir(new Vector3(-.4f, -.6f, -1), .4f); fillColor = Rgb(1f, .76f, .53f, 4.2f); ambient = Rgb(.17f, .15f, .14f, .08f);
                    break;
                case Shot.MoonShadow:
                    sun = Dir(new Vector3(-1, .1f, .3f)); sunColor = Vector4.zero; fill = Dir(new Vector3(.75f, .50f, .50f), .04f); fillColor = Rgb(.45f, .68f, 1f, 5.4f); ambient = Rgb(.10f, .15f, .28f, .25f);
                    windows = new Vector4(1 - Mathf.Pow(Line(54.8f, 62.6f, t), .8f) * 1.02f, 1.0f, 0, .92f); skyTurn = Quaternion.Euler(-14, 190, 66); sky.x = .16f; sky.w = .8f;
                    break;
                case Shot.LastEvening: case Shot.CrustClose: case Shot.BreakWide:
                    earth = WideEarth; sun = EarthSun; glow = shot == Shot.LastEvening ? LanternGlow(t) : 0; ambient.w = 0; sunColor = Rgb(1, .93f, .84f, shot == Shot.CrustClose ? 5.0f : 4.6f);
                    city.x = Darkness(t); city.z = shot == Shot.CrustClose ? .34f : Mathf.Lerp(.035f, .15f, Smooth(69, 74, t)); city.y = 1.25f; skyTurn = Quaternion.Euler(40, 70, 118); sky.x = .16f;
                    // Seconds since the first light. The cut to the wide view skips ahead: it is already well under way, and it hardly moves.
                    broken = new Vector4(shot == Shot.BreakWide ? 9.6f + (t - 79.6f) * .75f : shot == Shot.CrustClose ? 3.3f + (t - 76f) * .62f : Mathf.Max(0, t - 74f), shot == Shot.BreakWide ? .42f + .13f * (t - 79.6f) : 0, 1, 1);
                    break;
                case Shot.Aftermath:
                    earth = Sets[(int)shot].transform.Find("Earth"); sun = RuinSun; sunColor = Rgb(1, .92f, .82f, 2.5f); city.x = 2; city.z = .008f; ambient = Rgb(.42f, .34f, .30f, .02f);
                    broken = new Vector4(46f + (t - 84), 2.7f + (t - 84) * .012f, .60f, .09f); skyTurn = RuinTurn * Quaternion.Euler(40, 70, 118); sky.x = .20f;
                    windows = new Vector4(0, 1, 0, 2);
                    break;
                case Shot.Rule: case Shot.Title:
                    sun = Dir(new Vector3(.797f, .063f, .602f)); sunColor = Rgb(1, .80f, .58f, 7f); fill = Dir(new Vector3(-.3f, .6f, -.55f), .35f); fillColor = Rgb(.20f, .95f, .68f, 1.0f); ambient = Rgb(.05f, .30f, .22f, .6f);
                    sky = new Vector4(0, 1f, 0, .30f); windows = new Vector4(.16f, .8f, 0, 0);
                    break;
            }
            if (shot == Shot.Lantern || shot == Shot.Waiting || shot == Shot.StarsOut) lantern = Sets[(int)shot].transform.Find("Lantern").position;
            else if (shot == Shot.LastEvening || shot == Shot.BreakWide) lantern = LanternFar.position;

            LanternFar.gameObject.SetActive(t < 71f);
            if (earth != null)
            {
                for (int i = 0; i < sections.Length; i++) sections[i] = i < SectionPivot.Length ? Loose(i, broken.y) : Matrix4x4.identity;
                Shader.SetGlobalMatrixArray(Sections, sections);
                earthRadius = earth.lossyScale.x; Shader.SetGlobalVector(Earth, new Vector4(earth.position.x, earth.position.y, earth.position.z, earthRadius));
                Shader.SetGlobalMatrix(EarthInv, Matrix4x4.Rotate(Quaternion.Inverse(earth.rotation)));
            }
            Shader.SetGlobalVector(Sun, sun); Shader.SetGlobalVector(SunColor, sunColor); Shader.SetGlobalVector(Fill, fill); Shader.SetGlobalVector(FillColor, fillColor); Shader.SetGlobalVector(Ambient, ambient);
            Shader.SetGlobalVector(City, city); Shader.SetGlobalVector(Break, broken); Shader.SetGlobalVector(Sky, sky); Shader.SetGlobalVector(Windows, windows);
            Shader.SetGlobalVector(Lantern, new Vector4(lantern.x, lantern.y, lantern.z, glow));
            var call = Waves(t, shot == Shot.Waiting ? 5.5f : 6.5f); call.w = shot == Shot.Lantern || shot == Shot.Waiting ? 0 : shot == Shot.StarsOut ? Mathf.Lerp(1f, .25f, Line(46, 53, t)) : 1f; Shader.SetGlobalVector(Call, call);
            if (shot == Shot.Titan) { var g = Sets[(int)shot].transform.Find("Saturn"); Shader.SetGlobalVector(Giant, new Vector4(g.position.x, g.position.y, g.position.z, g.lossyScale.x)); }
            Shader.SetGlobalVector(Sweep, new Vector4(SweepFrom.x, SweepFrom.y, SweepFrom.z, SweepStart)); var m = Matrix4x4.Rotate(skyTurn); Shader.SetGlobalVector(Row0, m.GetRow(0)); Shader.SetGlobalVector(Row1, m.GetRow(1)); Shader.SetGlobalVector(Row2, m.GetRow(2));
            Key.transform.rotation = Quaternion.LookRotation(-(Vector3)sun);
            Key.enabled = shot != Shot.MoonShadow;
        }

        // The Sun stands still for every picture of the breaking Earth; only the eye moves.
        static readonly Vector4 EarthSun = Dir(new Vector3(-0.91058f, 0.25465f, 0.38170f));
        /// <summary>Weeks later, seen from further round. The builder gives it to the broken Earth as well.</summary>
        public static readonly Vector4 RuinSun = Dir(new Vector3(-0.82307f, 0.42902f, -0.37215f));
        // The last look back shows the same Earth, sky and Sun as the wide view, turned to where the Vesper is.
        static readonly Quaternion RuinTurn = Quaternion.LookRotation(new Vector3(-0.47477f, -0.28867f, 0.83142f), new Vector3(0.16346f, 0.89932f, 0.40559f));
        readonly Matrix4x4[] sections = new Matrix4x4[4];
        /// <summary>A section turns about its far edge, so the side at the rupture rises. Later it drifts off whole, turning slowly.</summary>
        Matrix4x4 Loose(int i, float open)
        {
            float early = Mathf.Min(open, 1.2f), late = Mathf.Max(0, open - 1.2f); float angle = early * new[] { 19f, 8f, -5f, 0 }[i] + late * new[] { 11f, 30f, 16f, 0 }[i]; float rise = early * new[] { .022f, .006f, -.012f, 0 }[i] + late * new[] { .15f, .11f, .08f, 0 }[i];
            var spin = Quaternion.AngleAxis(late * new[] { 14f, -22f, 9f, 0 }[i], SectionUp[i]) * Quaternion.AngleAxis(angle, SectionAxis[i]);
            return Matrix4x4.Translate(SectionPivot[i] + SectionUp[i] * rise) * Matrix4x4.Rotate(spin) * Matrix4x4.Translate(-SectionPivot[i]);
        }

        /// <summary>The quiet comes from one side and crosses the whole sky: one front, open at both ends, never a shape.</summary>
        public static readonly Vector3 SweepFrom = new Vector3(.93f, .34f, .12f).normalized; public const float SweepStart = .98f, SweepWidth = 1.12f;

        /// <summary>How the galaxy lies in the stars-out shot. The builder uses it to choose which stars go.</summary>
        public static Quaternion StarsOutSky { get { var x = new Vector3(.30f, .20f, 1f).normalized; var y = Vector3.ProjectOnPlane(new Vector3(-.80f, .60f, 0), x).normalized; return Quaternion.LookRotation(Vector3.Cross(x, y), y); } }
        public static readonly Vector3 StarsOutView = new Vector3(.20f, .16f, 1f);

        static float Opening(float t) => t < 76.4f ? 0 : t < 79.6f ? .30f * Mathf.Pow(Line(76.4f, 79.6f, t), 1.6f) : .30f + .62f * Glide(79.6f, 85.5f, t);

        // ---- Camera --------------------------------------------------------

        struct Pose
        {
            public Vector3 At, Look; public float Fov, Roll;
            public Pose(Vector3 at, Vector3 look, float fov, float roll = 0) { At = at; Look = look; Fov = fov; Roll = roll; }
            public static Pose Mix(Pose a, Pose b, float k) => new Pose(Vector3.LerpUnclamped(a.At, b.At, k), Vector3.LerpUnclamped(a.Look, b.Look, k), Mathf.LerpUnclamped(a.Fov, b.Fov, k), Mathf.LerpUnclamped(a.Roll, b.Roll, k));
        }

        // Over Tunisia, looking north along the terminator: Italy, Sardinia and Corsica from the south. Directions in the set's frame.
        static readonly Vector3 CloseEye = new Vector3(-0.19845f, 0.21759f, -0.95565f), CloseLook = new Vector3(-0.16651f, 0.40065f, -0.90098f);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>Fov is vertical for a 16:10 screen. Portrait has its own framing, not a crop.</summary>
        void Place(Camera cam, Shot shot, float t, float aspect)
        {
            cam.cullingMask = (cam == Main ? 1 : 0) | (1 << (FirstLayer + (int)SetOf(shot)));
            float tall = Smooth(1.25f, .62f, aspect); var wide = Frame(shot, t, false); var p = tall <= 0 ? wide : Pose.Mix(wide, Frame(shot, t, true), tall);
            // Breath in the frame: far below anything you would notice on its own.
            float shake = p.Fov * (shot == Shot.CrustClose ? .0065f : .0032f);
            var drift = new Vector3(Mathf.PerlinNoise(t * .33f, 1.7f) - .5f + (Mathf.PerlinNoise(t * 1.3f, 5.1f) - .5f) * .25f, Mathf.PerlinNoise(t * .29f, 9.3f) - .5f + (Mathf.PerlinNoise(t * 1.1f, 2.9f) - .5f) * .25f, (Mathf.PerlinNoise(t * .21f, 4.4f) - .5f) * .8f) * shake * 2f;
            cam.transform.position = p.At;
            cam.transform.rotation = Quaternion.LookRotation(p.Look - p.At, Vector3.up) * Quaternion.Euler(drift.x, drift.y, p.Roll + drift.z);
            cam.fieldOfView = p.Fov;
        }

        static Pose Frame(Shot shot, float t, bool tall)
        {
            float k;
            switch (shot)
            {
                case Shot.Lantern:
                    k = Glide(4, 19, t);
                    return tall ? Pose.Mix(new Pose(V(-14, 9, -44), V(-.5f, -10.5f, 0), 44, -3), new Pose(V(-8, 4.5f, -36), V(-.3f, -4.2f, 0), 42, -1), k)
                                : Pose.Mix(new Pose(V(-17, 13.5f, -34), V(5.6f, -7.4f, 0), 36, -4), new Pose(V(-7, 8.6f, -22), V(3.9f, -.5f, 0), 34, -1), k);
                case Shot.Waiting:
                    k = Glide(16, 25, t);
                    return tall ? Pose.Mix(new Pose(V(-3, -5, -40), V(0, .2f, 0), 40, 3), new Pose(V(-2, -3.6f, -32), V(0, -.2f, 0), 40, 1), k)
                                : Pose.Mix(new Pose(V(-7, -4.5f, -36), V(4.4f, .6f, 0), 36, 3), new Pose(V(-5, -3.2f, -28), V(3.6f, .4f, 0), 36, 1), k);
                case Shot.Triton:
                    k = Line(25, 30.2f, t);
                    return tall ? Pose.Mix(new Pose(V(0, 2.2f, -46), V(3.0f, 1.5f, 0), 44), new Pose(V(1.2f, 2.6f, -42), V(3.4f, 1.5f, 0), 44), k) : Pose.Mix(new Pose(V(-2, 2, -46), V(3, 2.4f, 0), 22, 2), new Pose(V(.5f, 2.4f, -42), V(3.6f, 2.4f, 0), 22, 1), k);
                case Shot.Titan:
                    k = Line(30.2f, 35, t);
                    return tall ? Pose.Mix(new Pose(V(0, 1, -52), V(.4f, 0, 0), 56), new Pose(V(-1.4f, 1.2f, -48), V(-.4f, 0, 0), 56), k) : Pose.Mix(new Pose(V(2, 1, -52), V(-1, .6f, 0), 22, -2), new Pose(V(-.5f, 1.2f, -48), V(-1.6f, .6f, 0), 22, -1), k);
                case Shot.Ceres:
                    k = Glide(35, 42, t);
                    return tall ? Pose.Mix(new Pose(V(1, 1, -40), V(0, 1.5f, 0), 36), new Pose(V(0, 1.2f, -47), V(0, 1.5f, 0), 36), k) : Pose.Mix(new Pose(V(3, 1, -38), V(3, 1.2f, 0), 20, 2), new Pose(V(2, 1.4f, -47), V(4, 1.6f, 0), 20, 0), k);
                case Shot.StarsOut:
                    k = Glide(42, 54, t);
                    return tall ? Pose.Mix(new Pose(V(3.6f, 1.6f, -12f), V(3.6f, 1.6f, -12f) + V(.05f, .16f, 1), 52, -3), new Pose(V(4.0f, 1.9f, -13.4f), V(4.0f, 1.9f, -13.4f) + V(.09f, .17f, 1), 50, -1), k)
                                : Pose.Mix(new Pose(V(6.2f, .3f, -10.2f), V(6.2f, .3f, -10.2f) + V(.05f, .08f, 1), 36, -3), new Pose(V(6.7f, .7f, -11.6f), V(6.7f, .7f, -11.6f) + V(.11f, .11f, 1), 34, -1), k);
                case Shot.MoonShadow:
                    k = Glide(54, 64, t);
                    return tall ? Pose.Mix(new Pose(V(-7.5f, 1.0f, -13), V(-1.6f, 1.2f, -1), 48, 0), new Pose(V(-5.6f, 1.8f, -15f), V(-1.6f, 1.2f, -1), 48, 0), k)
                                : Pose.Mix(new Pose(V(-9.0f, 1.1f, -9.0f), V(-1.0f, 1.25f, -.6f), 30, -1), new Pose(V(-4.2f, 1.7f, -14.5f), V(.8f, 1.15f, 0), 34, 0), k);
                case Shot.LastEvening:
                    k = Glide(62, 77, t);
                    return tall ? Pose.Mix(new Pose(V(0, 1.5f, -66), V(0, -1.6f, 0), 48), new Pose(V(0, 1.2f, -59), V(0, -1.6f, 0), 48), k) : Pose.Mix(new Pose(V(-3, 2, -66), V(3.0f, .2f, 0), 34, 2), new Pose(V(-1, 1.6f, -55), V(2.0f, .1f, 0), 33, 1), k);
                case Shot.CrustClose:
                    k = Line(76, 79.6f, t);
                    return tall ? Pose.Mix(new Pose(CloseEye * 15.4f, CloseLook * 10, 46, 6), new Pose(CloseEye * 15.1f, CloseLook * 10, 45, 5.4f), k) : Pose.Mix(new Pose(CloseEye * 14.9f, CloseLook * 10, 35, 6), new Pose(CloseEye * 14.65f, CloseLook * 10, 34.4f, 5.4f), k);
                case Shot.BreakWide:
                    k = Line(79.6f, 84f, t);
                    return tall ? Pose.Mix(new Pose(V(-24, -19, -47), V(0, 3.2f, 0), 40, 8), new Pose(V(-23.6f, -19.2f, -48.5f), V(0, 3.2f, 0), 40, 7.6f), k) : Pose.Mix(new Pose(V(-22, -18, -42), V(2.4f, 7.4f, 0), 25, 8), new Pose(V(-21.6f, -18.2f, -43.2f), V(2.4f, 7.4f, 0), 25, 7.6f), k);
                case Shot.Aftermath:
                    k = Glide(84, 96, t);
                    return tall ? Pose.Mix(new Pose(V(-4.6f, 1.0f, -26), V(-2.1f, 1.9f, 0), 50, 0), new Pose(V(-3.7f, 1.3f, -27.5f), V(-1.6f, 1.7f, 0), 50, 0), k) : Pose.Mix(new Pose(V(-3, 1.2f, -17), V(.2f, 1.7f, 0), 34, -1), new Pose(V(-2.6f, 1.6f, -18.2f), V(-1.2f, 1.7f, 0), 34, 0), k);
                case Shot.Rule: case Shot.Title:
                    k = Glide(92, 107, t);
                    return tall ? Pose.Mix(new Pose(V(-19, 2.6f, 3), V(0, .4f, 0), 44, 1), new Pose(V(-24, 5.2f, 1.5f), V(0, 3.0f, 0), 46, 0), k) : Pose.Mix(new Pose(V(-11, 1.4f, -12f), V(.6f, 1.1f, .4f), 34, 1), new Pose(V(-15, 4.0f, -13f), V(1.0f, 3.3f, 0), 36, 0), k);
            }
            return new Pose(V(0, 0, -10), Vector3.zero, 30);
        }
    }
}
