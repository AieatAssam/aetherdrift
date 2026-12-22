using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aetherdrift.EditorTools
{
    /// <summary>
    /// The Earth of Chapter 4: the prologue's, six years on, seen from one place only. The same hole, rubble and cracks as CinematicRuin, with finer rock;
    /// her light is worked out once into a picture and laid over her shape, so on a phone she costs one texture read.
    /// </summary>
    public static partial class CinematicBuilder
    {
        const string HomePicture = Gen + "/HomeEarth.png"; const int HomeSize = 4096;

        /// <summary>at and turn place her in the parent's frame; the eye stays at the parent's origin (SkyAnchor sees to it).</summary>
        public static Transform HomeEarth(Transform parent, Vector3 at, Quaternion turn, float radius, Vector3 sun, Color sunColor)
        {
            var kept = random; random = new System.Random(8461);
            try
            {
                Directory.CreateDirectory(Gen); var root = new GameObject("Earth") { layer = parent.gameObject.layer }.transform; root.SetParent(parent, false); root.localScale = Vector3.one * radius; root.localPosition = at; root.localRotation = turn;
                Vector3 In(Vector3 v) => Quaternion.Inverse(turn) * v; Vector3 eye = In(-at) / radius, fwd = -eye.normalized, right = In(Vector3.Cross(Vector3.up, at).normalized), up = Vector3.Cross(fwd, right), towards = In(sun.normalized); float tan = Mathf.Tan(Mathf.Asin(1 / eye.magnitude)) * 1.012f;
                var picture = HomeBake(eye, fwd, right, up, tan, towards, sunColor, out float top);
                Part(root, "Globe", HomeGlobe(eye, fwd, right, up, tan), Home("HomeEarth", "HomeEarth", m => { m.SetTexture("_Picture", picture); m.SetFloat("_Gain", top); }));
                void Light(Material m) { m.SetVector("_Sun", sun.normalized); m.SetColor("_SunColor", sunColor); }
                void Loose(Material m) { Light(m); m.SetVector("_Axis", Settled(1) * ArcAxis); m.SetFloat("_Live", 1); m.SetFloat("_Heat", .10f); }
                void Stone(Material m) { Loose(m); m.SetTexture("_Surface", Tex("CinematicEarthSurface")); m.SetTexture("_Clouds", Tex("CinematicEarthClouds")); m.SetTexture("_Rock", Tex("CinematicRock")); }
                // A thin blue line, up to the edge of the hole and a little past it.
                Part(root, "Air", Sphere("RuinAir", 160, 80), Mat("HomeAir", "Shell", m =>
                {
                    Light(m); m.SetFloat("_Film", 0); m.SetFloat("_Top", 1.05f); m.SetFloat("_Scale", .0062f); m.SetFloat("_BandWide", .004f); m.SetFloat("_BandAt", .02f); m.SetFloat("_Dusk", .14f); m.SetFloat("_Hole", .58f); m.SetColor("_Color", new Color(.050f, .098f, .205f, .55f) * .85f); m.SetColor("_BandColor", Color.black);
                }), scale: 1.05f);
                // The ring lies nearly round her middle, its far side lifting clear of the horizon to starboard. Never edge-on to us: that would be a pillar behind the ship.
                var ring = Quaternion.FromToRotation(Settled(1) * ArcAxis, In((Vector3.up * .90f - Vector3.Cross(Vector3.up, at).normalized * .42f - Vector3.ProjectOnPlane(at, Vector3.up).normalized * .30f).normalized));
                Part(root, "Rubble", RuinRubble("Harbour", 1), Mat("RuinRockHarbour", "RuinRock", Stone), turn: ring);
                Part(root, "Fragments", HomeFragments(eye), Mat("RuinRockHarbour", "RuinRock", Stone));
                Part(root, "Veil", RuinVeil("Harbour", 1), Mat("RuinVeilHarbour", "RuinVeil", m => { Loose(m); m.SetTexture("_Rock", Tex("CinematicRock")); m.SetFloat("_Age", 1); m.SetFloat("_Gain", .50f); }), turn: ring);
                Part(root, "Dust", RuinDust("Harbour", 1), Mat("RuinDustHarbour", "RuinDust", m => { Loose(m); m.SetFloat("_Gain", .85f); m.SetColor("_SunColor", sunColor * .71f); }), turn: ring);        // a veil, not salt
                return root;
            }
            finally { random = kept; }
        }

        static Material Home(string name, string shader, Action<Material> fill)
        {
            string path = $"{Gen}/{name}.mat"; var s = AssetDatabase.LoadAssetAtPath<Shader>($"{Base}/Shaders/{shader}.shader"); var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, path); }
            m.shader = s; fill(m); EditorUtility.SetDirty(m); return m;
        }

        /// <summary>Only the side we see. Each point also carries where it lies in the picture.</summary>
        static Mesh HomeGlobe(Vector3 eye, Vector3 fwd, Vector3 right, Vector3 up, float tan)
        {
            const int around = 1080, inner = 330, outer = 60; int rings = inner + outer; var p = new Vector3[(rings + 1) * around]; const float edge = 76 * Mathf.Deg2Rad; float least = 1 / eye.magnitude - .10f; var to = eye.normalized;
            Parallel.For(0, rings + 1, y => { float away = y <= inner ? edge * Mathf.Pow(y / (float)inner, .72f) : Mathf.Lerp(edge, Mathf.PI, (y - inner) / (float)outer); for (int x = 0; x < around; x++) { var d = FromWound(away, 2 * Mathf.PI * x / around); p[y * around + x] = d * RuinHeight(d, true); } });
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>(); var where = new int[p.Length]; Array.Fill(where, -1);
            int At(int i) { if (where[i] < 0) { where[i] = v.Count; v.Add(p[i]); var s = p[i] - eye; n.Add(new Vector3(Vector3.Dot(s, right) / tan, Vector3.Dot(s, up) / tan, Vector3.Dot(s, fwd))); } return where[i]; }
            bool Seen(int i) => Vector3.Dot(p[i].normalized, to) > least;
            void Tri(int a, int b, int c) { if (!Seen(a) && !Seen(b) && !Seen(c)) return; if (Vector3.Dot(Vector3.Cross(p[b] - p[a], p[c] - p[a]), p[a]) < 0) (b, c) = (c, b); t.Add(At(a)); t.Add(At(b)); t.Add(At(c)); }
            for (int y = 0; y < rings; y++) for (int x = 0; x < around; x++) { int i = y * around + x, j = y * around + (x + 1) % around; if (y > 0) Tri(i, i + around, j); Tri(j, i + around, j + around); }
            var mesh = new Mesh { name = "HomeGlobe", indexFormat = IndexFormat.UInt32 }; mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTriangles(t, 0); mesh.RecalculateBounds(); Debug.Log($"AETHERDRIFT HOME globe {v.Count} points {t.Count / 3} faces"); return Keep(mesh, "HomeGlobe.asset");
        }

        /// <summary>Pieces that never fell back or got away: thick along the edge of the hole, fewer and smaller with height.</summary>
        static Mesh HomeFragments(Vector3 eye)
        {
            var b = new Buffer(2);
            for (int i = 0; i < 2600; i++)
            {
                float a = R(0, 6.2832f), away = .5f; while (away < 1.35f && RuinHeight(FromWound(away, a)) < .999f) away += .01f;
                float rise = Mathf.Pow(R(), 2.4f), in0 = -Mathf.Abs(Gauss()) * .06f - .035f - rise * .16f; var d = FromWound(Mathf.Max(.05f, away + in0), a); if (Rough(d * 9f, 3) < R(-.35f, .25f)) continue;
                float size = .00085f * Mathf.Pow(1 - R(0, .995f), -.46f) * Mathf.Lerp(1.15f, .45f, rise); var home = d * (1.004f + rise * .095f);
                // Only where the hole or the sky is behind it: against lit ground a stone is a black speck.
                var ray = (home - eye).normalized; float mid = Vector3.Dot(eye, ray), deep = mid * mid - eye.sqrMagnitude + 1; if (deep > 0 && RuinHeight((eye + ray * (-mid - Mathf.Sqrt(deep))).normalized, true) > .985f) continue; var at = new Vector4(home.x, home.y, home.z, R()); var how = new Vector4(R(.01f, .05f), -1, 0, 0);
                if (size > .0042f) Boulder(b, size, at, how, i); else Chip(b, size, at, how);
            }
            return b.Make("HomeFragments", 3f);
        }

        static Texture2D HomeBake(Vector3 eye, Vector3 fwd, Vector3 right, Vector3 up, float tan, Vector3 sun, Color light, out float top)
        {
            top = 1.25f;
            // The picture takes a minute or two, so it is only drawn again when something it depends on has changed.
            string recipe = $"{eye:F5}{fwd:F5}{right:F5}{tan:F5}{sun:F5}{light}{HomeSize}{top}" + string.Concat(new[] { "HomeEarthBake.shader", "HomeEarth.cs", "CinematicRuin.cs" }.Select(f => File.ReadAllText($"{Base}/Editor/{f}"))) + AssetDatabase.GetAssetDependencyHash($"{Base}/Textures/CinematicEarthSurface.png") + AssetDatabase.GetAssetDependencyHash($"{Base}/Textures/CinematicEarthClouds.png"); string stamp = Hash128.Compute(recipe).ToString();
            if (File.Exists(HomePicture) && AssetImporter.GetAtPath(HomePicture) is TextureImporter done && done.userData == stamp) return AssetDatabase.LoadAssetAtPath<Texture2D>(HomePicture);
            const int size = 3072, tile = 256; var clock = System.Diagnostics.Stopwatch.StartNew(); var h = new ushort[size * size];
            Parallel.For(0, size, y => { for (int x = 0; x < size; x++) { float u = ((x + .5f) / size * 2 - 1) * WoundReach, v = ((y + .5f) / size * 2 - 1) * WoundReach; h[y * size + x] = (ushort)(Mathf.Clamp01(RuinHeight(FromWound(Mathf.Sqrt(u * u + v * v), Mathf.Atan2(v, u)), true)) * 65535); } });
            var deep = new Texture2D(size, size, TextureFormat.R16, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; deep.SetPixelData(h, 0); deep.Apply(false, true);
            var s = AssetDatabase.LoadAssetAtPath<Shader>($"{Base}/Editor/HomeEarthBake.shader"); if (s == null || ShaderUtil.ShaderHasError(s)) throw new InvalidOperationException("HomeEarthBake failed to compile"); var m = new Material(s);
            var cracks = AssetDatabase.LoadAssetAtPath<Texture2D>(Gen + "/RuinCracks.asset"); if (cracks == null) { var kept = random; random = new System.Random(8461); cracks = RuinCracks(); random = kept; }
            m.SetTexture("_Surface", Tex("CinematicEarthSurface")); m.SetTexture("_Clouds", Tex("CinematicEarthClouds")); m.SetTexture("_Cracks", cracks); m.SetTexture("_Depths", deep);
            m.SetVector("_Eye", eye); m.SetVector("_Fwd", fwd); m.SetVector("_Right", right); m.SetVector("_Up", up); m.SetVector("_Sun", sun); m.SetVector("_SunColor", light); m.SetFloat("_Tan", tan); m.SetFloat("_Top", top);
            var rt = new RenderTexture(tile, tile, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var all = new Texture2D(HomeSize, HomeSize, TextureFormat.RGB24, false); var was = RenderTexture.active;
            for (int y = 0; y < HomeSize; y += tile) for (int x = 0; x < HomeSize; x += tile) { m.SetVector("_Tile", new Vector4(x, y, tile, tile) / HomeSize); Graphics.Blit(null, rt, m); RenderTexture.active = rt; all.ReadPixels(new Rect(0, 0, tile, tile), x, y, false); }
            RenderTexture.active = was; File.WriteAllBytes(HomePicture, all.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(all); UnityEngine.Object.DestroyImmediate(deep); UnityEngine.Object.DestroyImmediate(m); rt.Release();
            AssetDatabase.ImportAsset(HomePicture); var im = (TextureImporter)AssetImporter.GetAtPath(HomePicture); im.sRGBTexture = true; im.mipmapEnabled = true; im.maxTextureSize = HomeSize; im.wrapMode = TextureWrapMode.Clamp; im.filterMode = FilterMode.Trilinear; im.textureCompression = TextureImporterCompression.CompressedHQ; im.alphaSource = TextureImporterAlphaSource.None;
            foreach (var to in new[] { "iPhone", "Android" }) { var o = im.GetPlatformTextureSettings(to); o.overridden = true; o.maxTextureSize = HomeSize; o.format = TextureImporterFormat.ASTC_5x5; im.SetPlatformTextureSettings(o); }
            im.userData = stamp; im.SaveAndReimport(); Debug.Log($"AETHERDRIFT HOME picture in {clock.Elapsed.TotalSeconds:0} s"); return AssetDatabase.LoadAssetAtPath<Texture2D>(HomePicture);
        }
    }
}
