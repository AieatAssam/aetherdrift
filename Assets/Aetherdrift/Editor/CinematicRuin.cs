using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aetherdrift.EditorTools
{
    /// <summary>The broken Earth, for the prologue and for any scene that looks back at it.</summary>
    public static partial class CinematicBuilder
    {
        // In the Earth's own frame: the middle of the wound (where the rupture of 76-84 s ran), and east and north there. Shaders/CinematicRuin.hlsl holds the same numbers.
        static readonly Vector3 Wound = new Vector3(.78213f, .61566f, .09603f), WoundEast = new Vector3(-.12187f, 0, .99255f), WoundNorth = new Vector3(-.61107f, .78801f, -.07503f);
        const float WoundReach = 1.45f, CrackReach = 2.20f, CrackFar = .04f;
        /// <summary>Beds of rock down into the hole: how deep each lies, and how far out from the middle it has gone, in degrees. Many thin steps, so the edge is low and the wall is a long broken slope.</summary>
        static readonly float[] BedDepth = { .009f, .020f, .034f, .052f, .080f, .115f, .160f, .215f, .285f, .365f, .445f, .520f }, BedEdge = { 47, 46.2f, 45.2f, 44, 41.4f, 38.2f, 34.6f, 30.6f, 26, 21, 15.5f, 9.5f };

        /// <summary>Turns the broken Earth so its wound faces one way and north at the wound leans another. Both in the parent's frame.</summary>
        public static Quaternion WoundTowards(Vector3 facing, Vector3 north) => Quaternion.LookRotation(facing, north) * Quaternion.Inverse(Quaternion.LookRotation(Wound, WoundNorth));

        /// <summary>
        /// Builds the broken Earth under parent, centred on it: the globe with a piece gone, the air it has left, slabs, rubble and dust. Call it from an editor scene builder;
        /// the result needs no script and no global shader value. Place and turn the returned transform (see WoundTowards); its scale is the radius.
        /// age 0 is weeks after (the film), 1 is six years after: embers almost out, the rubble spread into one thin ring. Values between are allowed.
        /// sun points towards the Sun in world space. key names the saved materials and debris meshes, so two different ages need two keys.
        /// </summary>
        public static Transform BrokenEarth(Transform parent, float radius, float age, Vector3 sun, Color sunColor, string key, bool filmClock = false)
        {
            var kept = random; random = new System.Random(8461);
            try
            {
                System.IO.Directory.CreateDirectory(Gen); age = Mathf.Clamp01(age);
                var root = new GameObject("Earth") { layer = parent.gameObject.layer }.transform; root.SetParent(parent, false); root.localScale = Vector3.one * radius;
                var (globe, depths, form) = RuinGlobe(); var cracks = RuinCracks(); float heat = Mathf.Lerp(1f, .10f, Mathf.Pow(age, .5f)); var axis = Settled(age) * ArcAxis;
                void Light(Material m) { m.SetVector("_Sun", sun.normalized); m.SetColor("_SunColor", sunColor); }
                void Skin(Material m) { Light(m); m.SetTexture("_Surface", Tex("CinematicEarthSurface")); m.SetTexture("_Clouds", Tex("CinematicEarthClouds")); m.SetTexture("_Rock", Tex("CinematicRock")); m.SetFloat("_Heat", heat); }
                Part(root, "Globe", globe, Mat("Ruin" + key, "Ruin", m => { Skin(m); m.SetTexture("_Depths", depths); m.SetTexture("_Form", form); m.SetTexture("_Cracks", cracks); m.SetFloat("_Age", age); }));
                Part(root, "Air", Sphere("RuinAir", 160, 80), Mat("RuinAir" + key, "Shell", m =>
                {
                    Light(m); m.SetFloat("_Film", 0); m.SetFloat("_Top", 1.05f); m.SetFloat("_Scale", .0075f); m.SetFloat("_BandWide", .004f); m.SetFloat("_BandAt", .02f); m.SetFloat("_Dusk", .14f); m.SetFloat("_Hole", .85f);
                    m.SetColor("_Color", new Color(.060f, .105f, .20f, .6f) * Mathf.Lerp(1f, .55f, age)); m.SetColor("_BandColor", Color.black);
                }), scale: 1.05f);
                void Loose(Material m) { m.SetVector("_Axis", axis); m.SetFloat("_Live", filmClock ? 0 : 1); }
                Part(root, "Rubble", RuinRubble(key, age), Mat("RuinRock" + key, "RuinRock", m => { Skin(m); Loose(m); }));
                Part(root, "Veil", RuinVeil(key, age), Mat("RuinVeil" + key, "RuinVeil", m => { Light(m); m.SetTexture("_Rock", Tex("CinematicRock")); m.SetFloat("_Live", filmClock ? 0 : 1); m.SetFloat("_Heat", heat); m.SetFloat("_Age", age); m.SetFloat("_Gain", Mathf.Lerp(.22f, .50f, age)); }));
                Part(root, "Dust", RuinDust(key, age), Mat("RuinDust" + key, "RuinDust", m => { Light(m); Loose(m); m.SetFloat("_Heat", heat); m.SetFloat("_Gain", Mathf.Lerp(1.5f, 1.1f, age)); }));
                return root;
            }
            finally { random = kept; }
        }

        // ---- Noise that may run on every core ------------------------------

        static float Hash(int x, int y, int z, int w) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177 + w * 974634777); h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; h *= 2246822519u; return ((h ^ (h >> 13)) & 0xffffff) / 16777215f; } }
        static float Value(Vector3 p)
        {
            int x = (int)Math.Floor(p.x), y = (int)Math.Floor(p.y), z = (int)Math.Floor(p.z); float a = p.x - x, b = p.y - y, c = p.z - z; a = a * a * (3 - 2 * a); b = b * b * (3 - 2 * b); c = c * c * (3 - 2 * c); float r = 0;
            for (int i = 0; i < 8; i++) r += Hash(x + (i & 1), y + (i >> 1 & 1), z + (i >> 2), 0) * ((i & 1) > 0 ? a : 1 - a) * ((i >> 1 & 1) > 0 ? b : 1 - b) * ((i >> 2) > 0 ? c : 1 - c);
            return r - .5f;
        }
        static float Rough(Vector3 p, int octaves) { float s = 0, a = .75f; for (int i = 0; i < octaves; i++) { s += Value(p) * a; p = p * 2 + Vector3.one * 7.3f; a *= .5f; } return s; }
        /// <summary>One number per cell of a broken plate, -.5 to .5.</summary>
        static float Plate(Vector3 p)
        {
            int x = (int)Math.Floor(p.x), y = (int)Math.Floor(p.y), z = (int)Math.Floor(p.z); float best = 9, v = 0;
            for (int i = x - 1; i <= x + 1; i++) for (int j = y - 1; j <= y + 1; j++) for (int k = z - 1; k <= z + 1; k++)
            {
                float a = i + Hash(i, j, k, 1) - p.x, b = j + Hash(i, j, k, 2) - p.y, c = k + Hash(i, j, k, 3) - p.z, q = a * a + b * b + c * c; if (q < best) { best = q; v = Hash(i, j, k, 4); }
            }
            return v - .5f;
        }

        /// <summary>Unity's own normalized gives zero for anything this small.</summary>
        static Vector3 Unit(Vector3 v) { float m = Mathf.Sqrt(v.x * v.x + v.y * v.y + v.z * v.z); return m > 1e-18f ? v / m : Vector3.up; }

        // ---- The globe -----------------------------------------------------

        static Vector3 FromWound(float away, float around) => (Wound * Mathf.Cos(away) + (WoundEast * Mathf.Cos(around) + WoundNorth * Mathf.Sin(around)) * Mathf.Sin(away)).normalized;

        /// <summary>
        /// How far from the centre the rock still reaches in one direction. The crust came away bed by bed. Each bed breaks along its own small plates, never two along the same line,
        /// so no cliff is taller than a bed or two; between the ledges the rock lies as rubble slopes.
        /// </summary>
        static float RuinHeight(Vector3 d, bool fine = false)
        {
            float a = Mathf.Acos(Mathf.Clamp(Vector3.Dot(d, Wound), -1, 1)) * Mathf.Rad2Deg; if (a > 88) return 1;
            float b = Mathf.Acos(Mathf.Clamp(Vector3.Dot(d, (Wound + WoundEast * .52f - WoundNorth * .10f).normalized), -1, 1)) * Mathf.Rad2Deg; a /= 1.22f; b /= .66f;
            float shared = Rough(d * 2.3f + Vector3.one * 20, 3) * 16 + Rough(d * 7f + Vector3.one * 33, 3) * 5, r = 1;
            if (fine) { var pit = d - new Vector3(.8753f, -.2122f, .4346f); shared += 8 * Mathf.Exp(-pit.sqrMagnitude / .0036f); }      // from Chapter 4's side a lone pit by the edge reads as a blot
            for (int k = 0; k < BedDepth.Length; k++)
            {
                var o = Vector3.one * (k * 5.1f + 40); float e = (k < 7 ? Smin(a, b, 5) : a) + shared + Rough(d * 5f + o, 4) * (k < 4 ? 1.6f + k * .5f : 4.5f + k * .6f) + (Plate(d * (13f + k * .7f) + o) * 2.2f + Plate(d * 29f + o) * .9f) * (1 - k * .04f);
                float s = Mathf.Clamp01((BedEdge[k] - e) / (.7f + k * .16f) + .5f), slope = Mathf.Clamp01((BedEdge[k] - e) / (k < 4 ? 2.5f : 6f) + .75f); s = s * s * (3 - 2 * s); s = Mathf.Lerp(slope * slope * (3 - 2 * slope), s, .62f);
                r -= (BedDepth[k] - (k > 0 ? BedDepth[k - 1] : 0)) * s;
            }
            float open = Mathf.Clamp01((1 - r) * 22);
            if (open > 0)
            {
                // Rubble and gullies, finer and finer.
                float ridge = 0, g = .5f, f = fine ? 52 : 11, tall = fine ? .0110f : .034f; for (int i = 0; i < 5; i++) { ridge += (.25f - Mathf.Abs(Value(d * f + Vector3.one * (i * 9.7f)))) * g; f *= 2.1f; g *= .5f; }
                r = Mathf.Min(1, r + open * (ridge * tall - .003f + Rough(d * 34f, 3) * .0060f + Plate(d * 60f) * .0030f));
            }
            return r;
        }
        static float Smin(float a, float b, float k) { float h = Mathf.Clamp01(.5f + .5f * (b - a) / k); return Mathf.Lerp(b, a, h) - k * h * (1 - h); }

        static (Mesh, Texture2D, Texture2D) RuinGlobe()
        {
            const int around = 1080, inner = 380, outer = 44; int rings = inner + outer; var p = new Vector3[(rings + 1) * around]; const float edge = 76 * Mathf.Deg2Rad;
            Parallel.For(0, rings + 1, y =>
            {
                float away = y <= inner ? edge * Mathf.Pow(y / (float)inner, .80f) : Mathf.Lerp(edge, Mathf.PI, (y - inner) / (float)outer);
                for (int x = 0; x < around; x++) { var d = FromWound(away, 2 * Mathf.PI * x / around); p[y * around + x] = d * RuinHeight(d); }
            });
            var t = new List<int>(rings * around * 6);
            for (int y = 0; y < rings; y++) for (int x = 0; x < around; x++) { int i = y * around + x, j = y * around + (x + 1) % around; t.Add(i); t.Add(i + around); t.Add(j); t.Add(j); t.Add(i + around); t.Add(j + around); }
            if (Vector3.Dot(Vector3.Cross(p[t[30000 * 6 + 1]] - p[t[30000 * 6]], p[t[30000 * 6 + 2]] - p[t[30000 * 6]]), p[t[30000 * 6]]) < 0) for (int i = 0; i < t.Count; i += 3) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
            var n = new Vector3[p.Length]; for (int i = 0; i < t.Count; i += 3) { var c = Vector3.Cross(p[t[i + 1]] - p[t[i]], p[t[i + 2]] - p[t[i]]); n[t[i]] += c; n[t[i + 1]] += c; n[t[i + 2]] += c; }
            var b = new Buffer(0); for (int i = 0; i < p.Length; i++) b.Add(p[i], p[i].magnitude > .9985f || n[i].sqrMagnitude < 1e-20f ? p[i].normalized : Unit(n[i])); b.Tris.AddRange(t); var mesh = b.Make("RuinGlobe", 1.05f);

            const int size = 1536; var h = new ushort[size * size]; var q = new Vector3[size * size]; var at = new float[size * size];
            Parallel.For(0, size, y => { for (int x = 0; x < size; x++) { float u = ((x + .5f) / size * 2 - 1) * WoundReach, v = ((y + .5f) / size * 2 - 1) * WoundReach; int i = y * size + x; var d = FromWound(Mathf.Sqrt(u * u + v * v), Mathf.Atan2(v, u)); at[i] = RuinHeight(d); q[i] = d * at[i]; h[i] = (ushort)(Mathf.Clamp01(at[i]) * 65535); } });
            var map = new Texture2D(size, size, TextureFormat.R16, false, true) { name = "RuinDepths", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; map.SetPixelData(h, 0); map.Apply(false, false);
            // The finer shape as normals, and how much sky each place sees.
            var px = new Color32[size * size]; float cell = 2 * WoundReach / size;
            Parallel.For(0, size, y =>
            {
                for (int x = 0; x < size; x++)
                {
                    int i = y * size + x, l = y * size + Mathf.Max(0, x - 1), r = y * size + Mathf.Min(size - 1, x + 1), d = Mathf.Max(0, y - 1) * size + x, u = Mathf.Min(size - 1, y + 1) * size + x; var m = Vector3.Cross(q[r] - q[l], q[u] - q[d]); m = Unit(m); if (Vector3.Dot(m, q[i]) < 0) m = -m; float sky = 0;
                    for (int k = 0; k < 12; k++)
                    {
                        float c = Mathf.Cos(k * .5236f + .2f), s = Mathf.Sin(k * .5236f + .2f), top = 0;
                        for (float go = 3; go < 190; go *= 1.75f) { int xx = Mathf.Clamp((int)(x + c * go), 0, size - 1), yy = Mathf.Clamp((int)(y + s * go), 0, size - 1); top = Mathf.Max(top, (at[yy * size + xx] - at[i]) / (go * cell * at[i])); }
                        sky += 1 / Mathf.Sqrt(1 + top * top) - .0f;
                    }
                    px[i] = new Color32((byte)Mathf.RoundToInt((m.x * .5f + .5f) * 255), (byte)Mathf.RoundToInt((m.y * .5f + .5f) * 255), (byte)Mathf.RoundToInt((m.z * .5f + .5f) * 255), (byte)Mathf.RoundToInt(Mathf.Clamp01(sky / 12) * 255));
                }
            });
            var form = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { name = "RuinForm", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 }; form.SetPixels32(px); form.Apply(true, false);
            return (mesh, Keep(map, "RuinDepths.asset"), Keep(form, "RuinForm.asset"));
        }

        /// <summary>Cracks that run out from the hole. Red: distance to the nearest. Green: how strong it is there, fading towards its end.</summary>
        static Texture2D RuinCracks()
        {
            const int size = 2048; var far = new float[size * size]; var strong = new float[size * size]; Array.Fill(far, CrackFar);
            void Stroke(Vector2 a, Vector2 b, float sa, float sb)
            {
                float k = size / (2 * CrackReach); Vector2 lo = (Vector2.Min(a, b) - Vector2.one * (CrackFar - CrackReach)) * k, hi = (Vector2.Max(a, b) + Vector2.one * (CrackFar + CrackReach)) * k; var ab = b - a; float len = Mathf.Max(ab.sqrMagnitude, 1e-9f);
                for (int y = Mathf.Max(0, (int)lo.y); y <= Mathf.Min(size - 1, (int)hi.y); y++) for (int x = Mathf.Max(0, (int)lo.x); x <= Mathf.Min(size - 1, (int)hi.x); x++)
                {
                    var q = new Vector2((x + .5f) / k - CrackReach, (y + .5f) / k - CrackReach); float u = Mathf.Clamp01(Vector2.Dot(q - a, ab) / len), d = (q - a - ab * u).magnitude; int i = y * size + x; if (d < far[i]) { far[i] = d; strong[i] = Mathf.Lerp(sa, sb, u); }
                }
            }
            void Run(Vector2 at, float heading, float length, float power, int depth)
            {
                float done = 0, bend = 0;
                while (done < length)
                {
                    float step = R(.006f, .022f); bend = bend * .55f + R(-.62f, .62f); var next = at + new Vector2(Mathf.Cos(heading + bend), Mathf.Sin(heading + bend)) * step; float a = power * Mathf.Pow(1 - done / length, .8f), c = power * Mathf.Pow(Mathf.Max(0, 1 - (done + step) / length), .8f);
                    Stroke(at, next, a, c); if (depth < 4 && done > .012f && R() < (depth == 0 ? .30f : .20f)) Run(next, heading + (R() < .5f ? 1 : -1) * R(.40f, 1.15f), (length - done) * R(.18f, .55f), a * .62f, depth + 1);
                    at = next; done += step; heading += R(-.10f, .10f); if (at.magnitude > CrackReach - .02f) break;
                }
            }
            for (int i = 0; i < 34; i++)
            {
                // Two are the old rupture itself, running on north and south.
                bool main = i == 0 || i == 17; float a = main ? (i == 0 ? -1.50f : 1.62f) : i * .1848f + R(-.08f, .08f), start = .70f; for (float x = .4f; x < 1.35f; x += .01f) if (RuinHeight(FromWound(x, a)) > .999f) { start = x - .02f; break; }
                Run(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * start, a, main ? 1.05f : R(.10f, .62f), main ? 1f : R(.25f, .70f), 0);
            }
            var px = new ushort[size * size * 2]; for (int i = 0; i < far.Length; i++) { px[i * 2] = (ushort)(Mathf.Clamp01(far[i] / CrackFar) * 65535); px[i * 2 + 1] = (ushort)(strong[i] * 65535 * Mathf.Clamp01((CrackFar - far[i]) / CrackFar * 4)); }
            var map = new Texture2D(size, size, TextureFormat.RG32, true, true) { name = "RuinCracks", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; map.SetPixelData(px, 0); map.Apply(true, false); return Keep(map, "RuinCracks.asset");
        }

        // ---- What came out of it -------------------------------------------

        // The arc climbs out of the hole and trails away westward; after years the same pieces close into a ring in the same plane.
        static Vector3 ArcOut => (-WoundEast * .92f - WoundNorth * .28f).normalized;
        static Vector3 ArcAxis => Vector3.Cross(Wound, ArcOut).normalized;
        static Quaternion Settled(float age) => Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(ArcAxis, (Wound * .80f + ArcAxis * .34f + WoundEast * .16f).normalized), age);
        static Vector3 ArcAt(float turn, float r, float side) { var o = Vector3.ProjectOnPlane(ArcOut, Wound).normalized; return (Wound * Mathf.Cos(turn) + o * Mathf.Sin(turn)) * r + ArcAxis * side; }

        static float ArcRadius(float along) => .74f + 1.02f * Mathf.Pow(along, .52f);
        static float ArcWide(float along) => .026f + .070f * along;

        /// <summary>Sheets of dust along the same path: three that cross at small angles while it is young, one flat band when it is old.</summary>
        static Mesh RuinVeil(string key, float age)
        {
            const int along = 360, across = 12; var b = new Buffer(1); int sheets = age > .5f ? 1 : 3; var turn = Settled(age);
            for (int s = 0; s < sheets; s++)
            {
                int first = b.Count; Vector3 At(int i, int j) { float k = i / (float)along, u = j / (float)across * 2 - 1, wide = ArcWide(k) * 2.5f, lean = (s - 1) * .40f * (1 - age); float r = Mathf.Lerp(ArcRadius(k) + u * wide, 1.555f + u * .042f, age); return turn * ArcAt(Mathf.Lerp(k * 2.95f, k * Mathf.PI * 2, age), r, (u * lean + (s - 1) * .25f) * wide * (1 - age)); }
                for (int i = 0; i <= along; i++) for (int j = 0; j <= across; j++) { float k = i / (float)along; b.Add(At(i, j), turn * ArcAxis, new Vector4(j / (float)across * 2 - 1, k, Mathf.Lerp(Mathf.SmoothStep(0, 1, k * 5) * Mathf.Pow(1 - k, 1.1f) * 1.3f, 1, age), s * .37f + .11f)); }
                for (int i = 0; i < along; i++) for (int j = 0; j < across; j++) { int q = first + i * (across + 1) + j; b.Tri(q, q + 1, q + across + 1); b.Tri(q + 1, q + across + 2, q + across + 1); }
            }
            return b.Make("RuinVeil" + key, 3f);
        }

        static Vector3 Strewn(float age, out float speed, out float along)
        {
            along = Mathf.Pow(R(), 1.35f); float turn = along * 2.75f + Gauss() * .035f, r = ArcRadius(along), wide = ArcWide(along); r += Gauss() * wide * .9f; float side = Gauss() * wide * .75f; if (R() < .07f) { r += Mathf.Abs(Gauss()) * .16f; side += Gauss() * .07f; }
            float ringTurn = R(0, 6.2832f), ring = 1.55f + Gauss() * .012f + (R() < .15f ? .030f : 0); turn = Mathf.Lerp(turn, ringTurn, age); r = Mathf.Lerp(r, ring, age); side = Mathf.Lerp(side, Gauss() * .0016f, age);
            speed = .010f * Mathf.Pow(Mathf.Max(r, .9f), -1.5f); return Settled(age) * ArcAt(turn, r, side);
        }

        static Mesh RuinDust(string key, float age)
        {
            var b = new Buffer(2);
            for (int i = 0; i < (age > .5f ? 12000 : 24000); i++)
            {
                var p = Strewn(age, out float w, out _); if (Rough(p * 5f, 3) < R(-.42f, .22f) * Mathf.Lerp(1, .5f, age)) continue; int q = b.Count; float seed = R(), size = .0008f * Mathf.Pow(1 - R(0, .997f), -.33f), light = R(.25f, .9f);
                foreach (var c in new[] { new Vector2(-1, -1), new Vector2(-1, 1), new Vector2(1, 1), new Vector2(1, -1) }) b.Add(p, Vector3.up, new Vector4(c.x, c.y, size, light), new Vector4(w, seed, 0, 0)); b.Tri(q, q + 1, q + 2); b.Tri(q, q + 2, q + 3);
            }
            return b.Make("RuinDust" + key, 3f);
        }

        static Mesh RuinRubble(string key, float age)
        {
            var b = new Buffer(2);
            // Whole pieces of crust, still beside the hole they left: turn along the arc, sideways, distance, size, tilt.
            var slabs = new List<(float turn, float side, float r, float size, float tilt)> { (.30f, .02f, 1.20f, .062f, 38), (-.34f, .14f, 1.16f, .046f, -52), (.55f, -.12f, 1.30f, .044f, 66), (.10f, -.20f, 1.28f, .030f, 24), (-.12f, .05f, 1.36f, .026f, 80), (.80f, .08f, 1.40f, .030f, -35), (-.52f, -.05f, 1.09f, .034f, 30), (.44f, .16f, 1.46f, .020f, 55), (1.20f, -.04f, 1.56f, .022f, 70), (-.26f, -.18f, 1.08f, .024f, 15), (.18f, .10f, 1.12f, .028f, -20), (.70f, -.02f, 1.24f, .018f, 48), (.02f, -.06f, 1.17f, .021f, -66), (.36f, -.08f, 1.38f, .016f, 12) };
            if (age > .5f) slabs = slabs.Where((_, i) => i % 3 == 0).Select((s, i) => (i * 1.7f + .4f, 0f, 1.55f + .008f * (i % 3 - 1), s.size * .40f, s.tilt)).ToList();
            int number = 0; foreach (var s in slabs) Slab(b, Settled(age) * ArcAt(s.turn, s.r, s.side), s.size, s.tilt, number++, age);
            for (int i = 0; i < 90; i++) { var p = Strewn(age, out float w, out float along); Boulder(b, Mathf.Lerp(.0035f, .019f, Mathf.Pow(R(), 4f)) * Mathf.Lerp(1.1f, .5f, along) * Mathf.Lerp(1, .5f, age), new Vector4(p.x, p.y, p.z, R()), new Vector4(R(.02f, .12f), -1, 0, w), i); }
            for (int i = 0; i < (age > .5f ? 1500 : 3200); i++) { var p = Strewn(age, out float w, out float along); Chip(b, .0010f * Mathf.Pow(1 - R(0, .998f), -.42f) * Mathf.Lerp(1.2f, .7f, along), new Vector4(p.x, p.y, p.z, R()), new Vector4(R(.05f, .4f), -1, 0, w)); }
            return b.Make("RuinRubble" + key, 3f);
        }

        /// <summary>Adds shapes with their own smooth normals; every strip given is one surface.</summary>
        static void Sew(Buffer b, Vector3[] v, int[] t, Func<int, Vector4> how, Vector4 home)
        {
            var n = new Vector3[v.Length]; for (int i = 0; i < t.Length; i += 3) { var c = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]); n[t[i]] += c; n[t[i + 1]] += c; n[t[i + 2]] += c; }
            int k = b.Count; for (int i = 0; i < v.Length; i++) b.Add(v[i], Unit(n[i]), home, how(i)); foreach (int i in t) b.Tris.Add(k + i);
        }

        static void Slab(Buffer b, Vector3 at, float size, float tilt, int seed, float age)
        {
            const int around = 56, flat = 9, wall = 9; var home = new Vector4(at.x, at.y, at.z, Mathf.Repeat(seed * .377f + .13f, 1)); var o = Vector3.one * (seed * 13.7f + 5); float thick = size * Mathf.Lerp(.42f, .30f, Hash(seed, 1, 2, 3));
            // It lies as it lay in the ground, then leans.
            var up = at.normalized; var turn = Quaternion.AngleAxis(tilt, Vector3.Cross(up, new Vector3(Hash(seed, 5, 1, 1) - .5f, Hash(seed, 6, 1, 1) - .5f, Hash(seed, 7, 1, 1) - .5f)).normalized) * Quaternion.FromToRotation(Vector3.up, up); float speed = .010f * Mathf.Pow(Mathf.Max(at.magnitude, 1), -1.5f) * (age > .5f ? 1 : .25f);
            var cuts = Enumerable.Range(0, 7).Select(i => (a: (i + (Hash(seed, i, 9, 0) - .5f) * .7f) / 7f * Mathf.PI * 2, h: Mathf.Lerp(.62f, .98f, Hash(seed, i, 9, 1)))).ToArray();
            float Rim(float a) { float r = 1.12f; foreach (var c in cuts) { float k = Mathf.Cos(a - c.a); if (k > .05f) r = Mathf.Min(r, c.h / k); } return r * (1 + Rough(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 3f + o, 3) * .22f); }
            Vector3 Flat(float k, float a, float y) { float r = Rim(a) * size * k; var p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); p.y = y - (p.x * p.x + p.z * p.z) * .5f; return p; }
            int[] Net(int rows, bool flip) { var t = new List<int>(); for (int y = 0; y < rows; y++) for (int x = 0; x < around; x++) { int i = y * around + x, j = y * around + (x + 1) % around; if (flip) t.AddRange(new[] { i, j, i + around, j, j + around, i + around }); else t.AddRange(new[] { i, i + around, j, j, i + around, j + around }); } return t.ToArray(); }
            var how = new Vector4(.012f + .01f * Hash(seed, 3, 3, 3), 0, Mathf.Lerp(1f, .1f, age), speed);
            var top = new Vector3[(flat + 1) * around]; for (int y = 0; y <= flat; y++) for (int x = 0; x < around; x++) { float a = 2 * Mathf.PI * x / around; var p = Flat(y / (float)flat, a, 0); p.y += Rough(p * 14 / size * .15f + o, 3) * size * .05f; top[y * around + x] = turn * p; }
            // Broken edge: beds stand out and fall back, never one smooth wall.
            var side = new Vector3[(wall + 1) * around]; for (int y = 0; y <= wall; y++) for (int x = 0; x < around; x++) { float a = 2 * Mathf.PI * x / around, k = y / (float)wall; if (y == 0) { side[x] = top[flat * around + x]; continue; } float ledge = (Hash(seed, y / 2, 4, 4) - .5f) * .16f - k * k * .26f + Rough(new Vector3(Mathf.Cos(a) * 4, k * 3, Mathf.Sin(a) * 4) + o, 3) * .30f; side[y * around + x] = turn * Flat(1 + ledge, a, -thick * k * (1 + Rough(new Vector3(Mathf.Cos(a) * 2, 7, Mathf.Sin(a) * 2) + o, 2) * .5f)); }
            var under = new Vector3[(flat + 1) * around]; for (int y = 0; y <= flat; y++) for (int x = 0; x < around; x++) { float a = 2 * Mathf.PI * x / around, k = y / (float)flat; if (y == flat) { under[y * around + x] = side[wall * around + x]; continue; } var p = Quaternion.Inverse(turn) * side[wall * around + x] * k; p.y = Mathf.Lerp(-thick * 1.25f, p.y / Mathf.Max(k, .01f), k * k) + Rough(new Vector3(p.x, 3, p.z) * 5 / size + o, 4) * thick * .55f * (1 - k * k); under[y * around + x] = turn * p; }
            Sew(b, top, Net(flat, false), _ => how, home); Sew(b, side, Net(wall, false), i => how + new Vector4(0, .06f + .94f * (i / around) / wall, 0, 0), home); Sew(b, under, Net(flat, true), _ => how + new Vector4(0, 1, 0, 0), home);
        }

        static void Boulder(Buffer b, float size, Vector4 home, Vector4 how, int seed)
        {
            var (v, t) = Icosphere(3); var o = Vector3.one * (seed * 3.9f); var cuts = Enumerable.Range(0, 9).Select(i => (n: OnSphere(), h: R(.45f, .80f))).ToArray(); var stretch = new Vector3(1, R(.55f, .9f), R(.65f, 1));
            for (int i = 0; i < v.Length; i++) { var d = v[i]; float r = .95f; foreach (var c in cuts) { float k = Vector3.Dot(d, c.n); if (k > .02f) r = Mathf.Min(r, c.h / k); } v[i] = Vector3.Scale(d * r * (1 + Rough(d * 3f + o, 3) * .30f), stretch) * size; }
            Sew(b, v, t, _ => how, home);
        }

        // ---- Checking ------------------------------------------------------

        /// <summary>-ruin FOLDER: the Earth six years on, alone in an empty scene, with every film global filled with nonsense. Nothing of the prologue may be needed.</summary>
        public static void RuinStills()
        {
            var args = Environment.GetCommandLineArgs(); string folder = args[Array.IndexOf(args, "-ruin") + 1]; System.IO.Directory.CreateDirectory(folder); ShaderUtil.allowAsyncCompilation = false;
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
            foreach (string g in new[] { "_CineSun", "_CineSunColor", "_CineEarth", "_CineBreak", "_CineCity", "_CineFill", "_CineSky", "_CineAmbient", "_CineLantern" }) Shader.SetGlobalVector(g, new Vector4(-7, 3, .1f, 9)); Shader.SetGlobalFloat("_CineTime", 5555);
            var c = new GameObject("Eye", typeof(Camera)).GetComponent<Camera>(); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(.004f, .004f, .006f); c.allowHDR = true; c.allowMSAA = true; c.fieldOfView = 30; c.farClipPlane = 3000;
            var volume = new GameObject("Grade").AddComponent<Volume>(); volume.isGlobal = true; volume.sharedProfile = Grade(); UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(c).renderPostProcessing = true;
            // Alone in space, then as a horizon: three times the size, its top just under the middle of the frame.
            foreach (float age in new[] { 0f, 1f }) foreach (bool horizon in new[] { false, true })
            {
                var stand = new GameObject("Stand").transform; stand.position = horizon ? new Vector3(0, -152, 300) : new Vector3(40, -20, 300); var e = BrokenEarth(stand, horizon ? 135 : 45, age, new Vector3(-.78f, .45f, -.43f), new Color(3.4f, 3.2f, 3.0f), age > .5f ? "Late" : "Early");
                e.localRotation = horizon ? WoundTowards(new Vector3(.18f, .97f, -.12f), new Vector3(.05f, .1f, 1)) : WoundTowards(new Vector3(.22f, .89f, -.40f), new Vector3(.05f, .1f, 1)); c.transform.LookAt(horizon ? Vector3.forward * 300 : stand.position + Vector3.up * 8);
                foreach (var (w, h) in new[] { (1600, 1000), (740, 1600) })
                {
                    c.fieldOfView = horizon ? (w > h ? 32 : 54) : w > h ? 26 : 56; var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; c.targetTexture = rt; c.Render(); c.Render(); RenderTexture.active = rt; var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); System.IO.File.WriteAllBytes($"{folder}/{(w > h ? "w" : "p")}_{(horizon ? "horizon" : "age")}{age:0}.png", tex.EncodeToPNG()); c.targetTexture = null; RenderTexture.active = null;
                }
                UnityEngine.Object.DestroyImmediate(stand.gameObject);
            }
            Debug.Log("AETHERDRIFT RUIN OK");
        }
    }
}
