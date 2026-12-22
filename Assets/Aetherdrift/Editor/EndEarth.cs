using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Aetherdrift.Cinematic;
using Aetherdrift.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aetherdrift.EditorTools
{
    /// <summary>
    /// The Earth of the ending films: Chapter 4's, coast for coast. Its surface is worked out by Chapter 4's own shader (HomeEarthBake with EndEarth.hlsl put after it) and kept bare of light,
    /// so every film can look from where it likes, in its own Sun. Each Earth gets a map of the side its cameras see and a mesh of that side only. All of it is built here, from nothing but Textures and code.
    /// </summary>
    public static partial class CinematicBuilder
    {
        sealed class World { public Transform Root; public Renderer Globe; public string Key; }
        static readonly List<World> worlds = new List<World>();

        static Transform EndEarth(string key, Transform parent, Vector3 at, float radius, Quaternion turn, Vector3 sun, Color light, float embers = 1)
        {
            var kept = random; random = new System.Random(8461);
            try
            {
                var root = new GameObject("Earth").transform; root.SetParent(parent, false); root.localPosition = at; root.localRotation = turn; root.localScale = Vector3.one * radius; float heat = .10f * embers;
                void Light(Material m) { m.SetVector("_Sun", sun.normalized); m.SetColor("_SunColor", light); }
                void Loose(Material m) { Light(m); m.SetVector("_Axis", Settled(1) * ArcAxis); m.SetFloat("_Live", 0); m.SetFloat("_Heat", heat); }
                var globe = Part(root, "Globe", null, Mat("EndEarth" + key, "EndEarth", m => { Light(m); m.SetTexture("_Rock", Tex("CinematicRock")); m.SetTexture("_Cracks", EndCracks()); m.SetTexture("_Depths", EndDepths()); m.SetFloat("_Heat", embers); }));
                Part(root, "Air", Sphere("RuinAir", 160, 80), Mat("EndAir" + key, "Shell", m =>
                {
                    Light(m); m.SetFloat("_Film", 0); m.SetFloat("_Top", 1.05f); m.SetFloat("_Scale", .0062f); m.SetFloat("_BandWide", .004f); m.SetFloat("_BandAt", .02f); m.SetFloat("_Dusk", .14f); m.SetFloat("_Hole", .58f); m.SetColor("_Color", new Color(.050f, .098f, .205f, .55f) * 1.3f); m.SetColor("_BandColor", Color.black);
                }), scale: 1.05f);
                Part(root, "Rubble", RuinRubble("End", 1), Mat("EndRock" + key, "RuinRock", m => { Loose(m); m.SetTexture("_Surface", Tex("CinematicEarthSurface")); m.SetTexture("_Clouds", Tex("CinematicEarthClouds")); m.SetTexture("_Rock", Tex("CinematicRock")); }));
                Part(root, "Veil", RuinVeil("End", 1), Mat("EndVeil" + key, "RuinVeil", m => { Loose(m); m.SetTexture("_Rock", Tex("CinematicRock")); m.SetFloat("_Age", 1); m.SetFloat("_Gain", .50f); }));
                Part(root, "Dust", RuinDust("End", 1), Mat("EndRingDust" + key, "RuinDust", m => { Loose(m); m.SetFloat("_Gain", .85f); m.SetColor("_SunColor", light * .71f); }));
                worlds.Add(new World { Root = root, Globe = globe.GetComponent<Renderer>(), Key = key }); return root;
            }
            finally { random = kept; }
        }

        static Texture2D EndCracks()
        {
            var had = AssetDatabase.LoadAssetAtPath<Texture2D>(Gen + "/RuinCracks.asset"); if (had != null) return had; var kept = random; random = new System.Random(8461); had = RuinCracks(); random = kept; return had;
        }

        static ushort[] endDeep; const int DeepSize = 3072; static Texture2D endDepths;
        static ushort[] EndDeep()
        {
            if (endDeep != null) return endDeep; var h = new ushort[DeepSize * DeepSize];
            Parallel.For(0, DeepSize, y => { for (int x = 0; x < DeepSize; x++) { float u = ((x + .5f) / DeepSize * 2 - 1) * WoundReach, v = ((y + .5f) / DeepSize * 2 - 1) * WoundReach; h[y * DeepSize + x] = (ushort)(Mathf.Clamp01(RuinHeight(FromWound(Mathf.Sqrt(u * u + v * v), Mathf.Atan2(v, u)), true)) * 65535); } }); return endDeep = h;
        }

        /// <summary>Chapter 4's broken edge as heights, at half its size: only for the shadows in the hole.</summary>
        static Texture2D EndDepths()
        {
            if (endDepths != null) return endDepths; const int size = DeepSize / 2; var h = EndDeep(); var half = new ushort[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) { int i = y * 2 * DeepSize + x * 2; half[y * size + x] = (ushort)((h[i] + h[i + 1] + h[i + DeepSize] + h[i + DeepSize + 1]) / 4); }
            var map = new Texture2D(size, size, TextureFormat.R16, false, true) { name = "EndDepths", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; map.SetPixelData(half, 0); map.Apply(false, false); return endDepths = Keep(map, "EndDepths.asset");
        }

        /// <summary>Runs the whole film once, held both ways, to learn from where it sees each Earth and how near; then draws the maps and cuts the globe to fit.</summary>
        static void EndWorlds(EndingDirector film)
        {
            foreach (var w in worlds)
            {
                var eyes = new List<Vector3>(); float near = 0;
                foreach (var (sw, sh) in new[] { (1600, 1000), (780, 1684) }) for (float t = .05f; t < film.Length; t += .2f)
                {
                    film.Evaluate(t, sw, sh); if (!w.Globe.gameObject.activeInHierarchy) continue; var eye = w.Root.InverseTransformPoint(film.Main.transform.position); if (eye.magnitude < 1.001f) continue; var cam = film.Main; cam.aspect = sw / (float)sh; if (!GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(cam), new Bounds(w.Root.position, Vector3.one * 2.1f * w.Root.lossyScale.x)) || !InFrame(cam, w.Root.position, w.Root.lossyScale.x * 1.05f)) continue;
                    eyes.Add(eye); near = Mathf.Max(near, 1 / (Mathf.Tan(film.Main.fieldOfView * .5f * Mathf.Deg2Rad) * (eye.magnitude - 1)));
                }
                if (eyes.Count == 0) { Debug.Log($"AETHERDRIFT ENDING Earth {w.Key}: never in the picture, left out"); UnityEngine.Object.DestroyImmediate(w.Root.gameObject); continue; }
                var mid = eyes.Aggregate(Vector3.zero, (a, e) => a + e.normalized).normalized; float reach = Mathf.Min(2.4f, eyes.Max(e => Mathf.Acos(1 / e.magnitude) + Vector3.Angle(e, mid) * Mathf.Deg2Rad) + .10f);
                int size = Mathf.Clamp(Mathf.NextPowerOfTwo(Mathf.RoundToInt(2 * reach * near * 650)), 1024, 4096); var right = Vector3.Cross(Vector3.up, mid).normalized; var up = Vector3.Cross(mid, right);
                var (colour, form) = EndMaps(w.Key, mid, right, up, reach, size); var m = w.Globe.sharedMaterial; m.SetTexture("_Colour", colour); m.SetTexture("_Form", form); m.SetVector("_Mid", mid); m.SetVector("_MidE", right); m.SetVector("_MidN", up); m.SetFloat("_Reach", reach); m.SetFloat("_Near", Mathf.InverseLerp(3f, 8f, near)); EditorUtility.SetDirty(m);
                var mesh = EndGlobe(w.Key, mid, reach, near > 1.2f ? 1 : near > .35f ? .62f : .40f); w.Globe.GetComponent<MeshFilter>().sharedMesh = mesh; Debug.Log($"AETHERDRIFT ENDING Earth {w.Key}: {eyes.Count} views, reach {reach * Mathf.Rad2Deg:0} deg, nearness {near:0.00}, map {size}, {mesh.GetIndexCount(0) / 3000}k triangles, middle {Vector3.Angle(mid, Wound):0} deg from the wound");
            }
            film.Main.ResetAspect(); worlds.Clear();
        }

        static bool InFrame(Camera c, Vector3 at, float radius) => GeometryUtility.CalculateFrustumPlanes(c).Take(4).All(p => p.GetDistanceToPoint(at) > -radius);

        static Mesh EndGlobe(string key, Vector3 mid, float reach, float fine)
        {
            int around = Mathf.RoundToInt(1080 * fine), inner = Mathf.RoundToInt(330 * fine), outer = Mathf.RoundToInt(80 * Mathf.Max(fine, .7f)), rings = inner + outer; const float edge = 76 * Mathf.Deg2Rad; var p = new Vector3[(rings + 1) * around]; float least = Mathf.Cos(Mathf.Min(reach + .06f, Mathf.PI));
            Parallel.For(0, rings + 1, y => { float away = y <= inner ? edge * Mathf.Pow(y / (float)inner, .72f) : Mathf.Lerp(edge, Mathf.PI, (y - inner) / (float)outer); for (int x = 0; x < around; x++) { var d = FromWound(away, 2 * Mathf.PI * x / around); p[y * around + x] = d * RuinHeight(d, true); } });
            var v = new List<Vector3>(); var t = new List<int>(); var where = new int[p.Length]; Array.Fill(where, -1); int At(int i) { if (where[i] < 0) { where[i] = v.Count; v.Add(p[i]); } return where[i]; } bool Seen(int i) => Vector3.Dot(p[i].normalized, mid) > least;
            void Tri(int a, int b, int c) { if (!Seen(a) && !Seen(b) && !Seen(c)) return; if (Vector3.Dot(Vector3.Cross(p[b] - p[a], p[c] - p[a]), p[a]) < 0) (b, c) = (c, b); t.Add(At(a)); t.Add(At(b)); t.Add(At(c)); }
            for (int y = 0; y < rings; y++) for (int x = 0; x < around; x++) { int i = y * around + x, j = y * around + (x + 1) % around; if (y > 0) Tri(i, i + around, j); Tri(j, i + around, j + around); }
            var mesh = new Mesh { name = "EndGlobe" + key, indexFormat = IndexFormat.UInt32 }; mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateBounds(); return Keep(mesh, $"EndGlobe{key}.asset");
        }

        static (Texture2D, Texture2D) EndMaps(string key, Vector3 mid, Vector3 right, Vector3 up, float reach, int size)
        {
            string From(string f) => File.ReadAllText($"{Base}/Editor/{f}"); string home = From("HomeEarthBake.shader"), more = From("EndEarth.hlsl"); string[] files = { $"{Gen}/EndEarth{key}_colour.png", $"{Gen}/EndEarth{key}_form.png" };
            string stamp = Hash128.Compute($"{mid:F3}{reach:F3}{size}" + home + more + From("EndEarth.cs") + From("CinematicRuin.cs") + AssetDatabase.GetAssetDependencyHash($"{Base}/Textures/CinematicEarthSurface.png") + AssetDatabase.GetAssetDependencyHash($"{Base}/Textures/CinematicEarthClouds.png")).ToString();
            if (files.All(f => File.Exists(f) && AssetImporter.GetAtPath(f) is TextureImporter done && done.userData == stamp)) return (AssetDatabase.LoadAssetAtPath<Texture2D>(files[0]), AssetDatabase.LoadAssetAtPath<Texture2D>(files[1]));
            const string Name = "Hidden/Aetherdrift/HomeEarthBake", Entry = "#pragma fragment frag", End = "ENDHLSL"; if (!home.Contains(Name) || !home.Contains(Entry) || !home.Contains(End)) throw new InvalidOperationException("HomeEarthBake has changed; EndEarth.cs can no longer build on it");
            var s = ShaderUtil.CreateShaderAsset(home.Replace(Name, "Hidden/Aetherdrift/EndEarthBake").Replace(Entry, "#pragma fragment EndFrag\n            #pragma use_dxc").Replace(End, more + "\n" + End), true); if (ShaderUtil.ShaderHasError(s)) throw new InvalidOperationException("EndEarthBake failed to compile: " + string.Join(" | ", ShaderUtil.GetShaderMessages(s).Take(6).Select(x => $"{x.line} {x.message}")));
            var clock = System.Diagnostics.Stopwatch.StartNew(); var deep = new Texture2D(DeepSize, DeepSize, TextureFormat.R16, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; deep.SetPixelData(EndDeep(), 0); deep.Apply(false, true); const int tile = 256;
            var m = new Material(s); m.SetTexture("_Surface", Tex("CinematicEarthSurface")); m.SetTexture("_Clouds", Tex("CinematicEarthClouds")); m.SetTexture("_Cracks", EndCracks()); m.SetTexture("_Depths", deep); m.SetVector("_Fwd", mid); m.SetVector("_Right", right); m.SetVector("_Up", up); m.SetFloat("_Tan", reach); var was = RenderTexture.active;
            // Both are drawn before either is imported: an import throws away the shader above, which is no asset, and the second map would come out black.
            var drawn = new byte[2][];
            for (int k = 0; k < 2; k++)
            {
                m.SetFloat("_What", k); var rt = new RenderTexture(tile, tile, 0, RenderTextureFormat.ARGB32, k == 0 ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear); var all = new Texture2D(size, size, TextureFormat.RGBA32, false, k == 1);
                for (int y = 0; y < size; y += tile) for (int x = 0; x < size; x += tile) { m.SetVector("_Tile", new Vector4(x, y, tile, tile) / size); Graphics.Blit(null, rt, m); RenderTexture.active = rt; all.ReadPixels(new Rect(0, 0, tile, tile), x, y, false); }
                RenderTexture.active = was; var got = all.GetPixels32(); int low = 255, high = 0; for (int i = 0; i < got.Length; i += 97) { low = Mathf.Min(low, got[i].g); high = Mathf.Max(high, got[i].g); } if (high - low < 20) throw new InvalidOperationException($"{files[k]} came out blank");
                drawn[k] = all.EncodeToPNG(); UnityEngine.Object.DestroyImmediate(all); rt.Release();
            }
            for (int k = 0; k < 2; k++)
            {
                File.WriteAllBytes(files[k], drawn[k]); AssetDatabase.ImportAsset(files[k]);
                var im = (TextureImporter)AssetImporter.GetAtPath(files[k]); im.sRGBTexture = k == 0; im.mipmapEnabled = true; im.maxTextureSize = size; im.wrapMode = TextureWrapMode.Clamp; im.filterMode = FilterMode.Trilinear; im.anisoLevel = 8; im.textureCompression = TextureImporterCompression.CompressedHQ; im.alphaSource = TextureImporterAlphaSource.FromInput; im.alphaIsTransparency = false;
                foreach (var to in new[] { "iPhone", "Android" }) { var o = im.GetPlatformTextureSettings(to); o.overridden = true; o.maxTextureSize = size; o.format = TextureImporterFormat.ASTC_5x5; im.SetPlatformTextureSettings(o); }
                im.userData = stamp; im.SaveAndReimport();
            }
            UnityEngine.Object.DestroyImmediate(deep); UnityEngine.Object.DestroyImmediate(m); UnityEngine.Object.DestroyImmediate(s); Debug.Log($"AETHERDRIFT ENDING maps {key} in {clock.Elapsed.TotalSeconds:0} s"); return (AssetDatabase.LoadAssetAtPath<Texture2D>(files[0]), AssetDatabase.LoadAssetAtPath<Texture2D>(files[1]));
        }
    }
}
