using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Aetherdrift.Cinematic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Aetherdrift.EditorTools
{
    /// <summary>
    /// Generates the prologue scene, its meshes and materials from code. Rebuilding overwrites them.
    /// Everything it saves lives in Generated/Cinematic and keeps its asset ids across rebuilds.
    /// </summary>
    public static partial class CinematicBuilder
    {
        const string Base = "Assets/Aetherdrift", Gen = Base + "/Generated/Cinematic";
        public const string ScenePath = Base + "/Scenes/Prologue.unity";
        static System.Random random;
        static float R(float a = 0, float b = 1) => Mathf.Lerp(a, b, (float)random.NextDouble());
        static Vector3 OnSphere() { float z = R(-1, 1), a = R(0, 6.2831853f), s = Mathf.Sqrt(1 - z * z); return new Vector3(s * Mathf.Cos(a), z, s * Mathf.Sin(a)); }
        static float Gauss() => (R() + R() + R() + R() + R() + R() - 3f) * 1.41f;

        [MenuItem("Aetherdrift/Rebuild Prologue")]
        public static void Setup()
        {
            Directory.CreateDirectory(Gen); AssetDatabase.Refresh();
            ShaderUtil.allowAsyncCompilation = false; random = new System.Random(2302);
            ImportTextures(); BuildScene(); AssetDatabase.SaveAssets();
            Debug.Log("AETHERDRIFT PROLOGUE SETUP OK");
        }

        // ---- Assets --------------------------------------------------------

        static void ImportTextures()
        {
            // name, wrap both ways, desktop format, phone format, compressed
            var list = new (string, bool, TextureImporterFormat, TextureImporterFormat, int)[]
            {
                ("CinematicEarthSurface", false, TextureImporterFormat.BC7, TextureImporterFormat.ASTC_4x4, 4096), ("CinematicEarthLights", false, TextureImporterFormat.BC4, TextureImporterFormat.ASTC_5x5, 8192),
                ("CinematicNearSurface", false, TextureImporterFormat.BC7, TextureImporterFormat.ASTC_5x5, 4096), ("CinematicNearLights", false, TextureImporterFormat.BC4, TextureImporterFormat.ASTC_5x5, 8192), ("CinematicNearClouds", false, TextureImporterFormat.BC4, TextureImporterFormat.ASTC_5x5, 8192),
                ("CinematicEarthClouds", false, TextureImporterFormat.BC4, TextureImporterFormat.ASTC_5x5, 4096), ("CinematicEarthGrid", false, TextureImporterFormat.RGBA32, TextureImporterFormat.RGBA32, 2048),
                ("CinematicMoon", false, TextureImporterFormat.BC7, TextureImporterFormat.ASTC_5x5, 4096), ("CinematicRock", true, TextureImporterFormat.BC7, TextureImporterFormat.ASTC_5x5, 1024),
                ("CinematicGalaxy", false, TextureImporterFormat.BC7, TextureImporterFormat.ASTC_5x5, 2048)
            };
            foreach (var (name, tile, mac, phone, size) in list)
            {
                var im = (TextureImporter)AssetImporter.GetAtPath($"{Base}/Textures/{name}.png");
                if (im == null) throw new InvalidOperationException($"Missing {name}.png. Run Art/make_cinematic_textures.py.");
                im.sRGBTexture = false; im.mipmapEnabled = true; im.wrapModeU = TextureWrapMode.Repeat; im.wrapModeV = tile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                im.anisoLevel = 8; im.filterMode = FilterMode.Trilinear; im.maxTextureSize = size; im.alphaSource = TextureImporterAlphaSource.FromInput; im.alphaIsTransparency = false;
                im.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Standalone", overridden = true, maxTextureSize = size, format = mac, compressionQuality = 60 });
                im.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "iPhone", overridden = true, maxTextureSize = size, format = phone, compressionQuality = 50 });
                if (EditorUtility.IsDirty(im) || AssetDatabase.LoadAssetAtPath<Texture2D>(im.assetPath).width != size) im.SaveAndReimport();
            }
        }

        static T Keep<T>(T made, string file) where T : UnityEngine.Object
        {
            string path = Gen + "/" + file; var old = AssetDatabase.LoadAssetAtPath<T>(path);
            if (old == null) { AssetDatabase.CreateAsset(made, path); return made; }
            EditorUtility.CopySerialized(made, old); old.name = Path.GetFileNameWithoutExtension(file); EditorUtility.SetDirty(old); UnityEngine.Object.DestroyImmediate(made);
            // A copied mesh keeps its old GPU buffers until it is loaded again.
            AssetDatabase.SaveAssetIfDirty(old); Resources.UnloadAsset(old); return AssetDatabase.LoadAssetAtPath<T>(path);
        }

        static Texture2D Tex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Base}/Textures/{name}.png") ?? throw new InvalidOperationException("Missing texture " + name);

        static string ShaderFaults() => string.Join(" | ", AssetDatabase.FindAssets("Cinematic t:Shader", new[] { Base + "/Shaders" }).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Shader>)
            .SelectMany(s => ShaderUtil.GetShaderMessages(s).Where(m => m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error).Select(m => $"{s.name}:{m.line} {m.message}")).Distinct().Take(12));

        static Material Mat(string name, string shader, Action<Material> fill = null)
        {
            var s = AssetDatabase.LoadAssetAtPath<Shader>($"{Base}/Shaders/Cinematic{shader}.shader");
            if (s == null || ShaderUtil.ShaderHasError(s)) throw new InvalidOperationException("Shader failed to compile: " + ShaderFaults());
            string path = $"{Gen}/{name}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, path); }
            m.shader = s; m.renderQueue = -1; fill?.Invoke(m); EditorUtility.SetDirty(m); return m;
        }

        // ---- Meshes --------------------------------------------------------

        static Mesh Sphere(string name, int a, int b)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int y = 0; y <= b; y++) for (int x = 0; x <= a; x++)
            {
                float th = Mathf.PI * y / b, ph = 2 * Mathf.PI * x / a; v.Add(new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph)));
                if (y == b || x == a) continue;
                int i = y * (a + 1) + x; t.AddRange(new[] { i, i + 1, i + a + 1, i + 1, i + a + 2, i + a + 1 });
            }
            var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 }; m.SetVertices(v); m.SetNormals(v); m.SetTriangles(t, 0); m.RecalculateBounds(); return Keep(m, name + ".asset");
        }

        static Mesh Annulus(float inner, float outer)
        {
            const int n = 360; var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= n; i++)
            {
                float a = 2 * Mathf.PI * i / n; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); v.Add(d * inner); v.Add(d * outer); uv.Add(new Vector2(0, i / (float)n)); uv.Add(new Vector2(1, i / (float)n));
                if (i < n) t.AddRange(new[] { i * 2, i * 2 + 1, i * 2 + 2, i * 2 + 1, i * 2 + 3, i * 2 + 2 });
            }
            var m = new Mesh { name = "CineAnnulus" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds(); return Keep(m, "Annulus.asset");
        }

        static Mesh Quad()
        {
            var m = new Mesh { name = "CineQuad", vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f), new Vector3(.5f, -.5f) }, triangles = new[] { 0, 1, 2, 0, 2, 3 } };
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 2); return Keep(m, "Quad.asset");
        }

        /// <summary>Half-precision extra channels keep the crust and rubble small on disk and in memory.</summary>
        sealed class Buffer
        {
            readonly int extra; readonly List<byte> data = new List<byte>(); public readonly List<int> Tris = new List<int>(); public int Count;
            public Buffer(int extra) { this.extra = extra; }
            void F(float f) => data.AddRange(BitConverter.GetBytes(f));
            void H(Vector4 v) { for (int i = 0; i < 4; i++) data.AddRange(BitConverter.GetBytes(Mathf.FloatToHalf(v[i]))); }
            public int Add(Vector3 p, Vector3 n, params Vector4[] uv)
            {
                F(p.x); F(p.y); F(p.z); H(new Vector4(n.x, n.y, n.z, 0)); if (uv.Length != extra) throw new ArgumentException(); foreach (var u in uv) H(u); return Count++;
            }
            public void Tri(int a, int b, int c) { Tris.Add(a); Tris.Add(b); Tris.Add(c); }
            public Mesh Make(string name, float bounds)
            {
                var m = new Mesh { name = name };
                var layout = new List<VertexAttributeDescriptor> { new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.Float16, 4) };
                for (int i = 0; i < extra; i++) layout.Add(new VertexAttributeDescriptor((VertexAttribute)((int)VertexAttribute.TexCoord0 + i), VertexAttributeFormat.Float16, 4));
                m.SetVertexBufferParams(Count, layout.ToArray()); m.SetVertexBufferData(data.ToArray(), 0, 0, data.Count);
                m.indexFormat = IndexFormat.UInt32; m.SetTriangles(Tris, 0, false); m.bounds = new Bounds(Vector3.zero, Vector3.one * bounds * 2); return Keep(m, name + ".asset");
            }
        }

        static float Noise(Vector3 p)
        {
            float N(float a, float b) => Mathf.PerlinNoise(a + 57.3f, b + 91.7f) - .5f;
            return (N(p.x, p.y) + N(p.y + 11.3f, p.z) + N(p.z + 23.9f, p.x)) * .8f;
        }

        static (Vector3[] v, int[] t) Icosphere(int level)
        {
            float g = (1 + Mathf.Sqrt(5)) / 2;
            var v = new List<Vector3> { new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0), new Vector3(0, -1, g), new Vector3(0, 1, g), new Vector3(0, -1, -g), new Vector3(0, 1, -g), new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1) }.Select(q => q.normalized).ToList();
            var t = new[] { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            for (int l = 0; l < level; l++)
            {
                var mid = new Dictionary<long, int>(); var n = new int[t.Length * 4]; int k = 0;
                int Mid(int a, int b) { long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a; if (!mid.TryGetValue(key, out int i)) { i = v.Count; v.Add((v[a] + v[b]).normalized); mid[key] = i; } return i; }
                for (int i = 0; i < t.Length; i += 3) { int a = t[i], b = t[i + 1], c = t[i + 2], x = Mid(a, b), y = Mid(b, c), z = Mid(c, a); foreach (int q in new[] { a, x, z, b, y, x, c, z, y, x, y, z }) n[k++] = q; }
                t = n;
            }
            // Unity winds clockwise seen from outside.
            for (int i = 0; i < t.Length; i += 3) if (Vector3.Dot(Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]), v[t[i]]) < 0) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
            return (v.ToArray(), t);
        }

        static void Chip(Buffer b, float size, Vector4 home, Vector4 vel)
        {
            var c = new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back }.Select(a => (a * R(.45f, 1.2f) + new Vector3(Gauss(), Gauss(), Gauss()) * .16f) * size).ToArray(); c[2] *= .55f; c[3] *= .55f;
            foreach (var f in new[] { (0, 2, 4), (4, 2, 1), (1, 2, 5), (5, 2, 0), (4, 3, 0), (1, 3, 4), (5, 3, 1), (0, 3, 5) })
            {
                Vector3 x = c[f.Item1], y = c[f.Item2], z = c[f.Item3]; var n = Vector3.Cross(y - x, z - x).normalized; if (Vector3.Dot(n, x + y + z) < 0) { (y, z) = (z, y); n = -n; }
                b.Tri(b.Add(x, n, home, vel), b.Add(y, n, home, vel), b.Add(z, n, home, vel));
            }
        }

        static void Card(Buffer b, float size, Vector4 home, Vector4 vel)
        {
            int k = b.Count; foreach (var c in new[] { new Vector2(-1, -1), new Vector2(-1, 1), new Vector2(1, 1), new Vector2(1, -1) }) b.Add(new Vector3(c.x, c.y, size), Vector3.up, home, vel); b.Tri(k, k + 1, k + 2); b.Tri(k, k + 2, k + 3);
        }

        /// <summary>The whole globe, fine enough that its edge is a curve at any distance used here.</summary>
        static Mesh Globe(int level)
        {
            var (v, t) = Icosphere(level); var b = new Buffer(2); foreach (var p in v) b.Add(p, p, Vector4.zero, Vector4.zero); b.Tris.AddRange(t); return b.Make("Globe", 1.05f);
        }

        static Mesh Gas()
        {
            // The last shot's gas: thin near the lens, thick beyond the ship. She slides into it.
            var b = new Buffer(2);
            for (int i = 0; i < 34; i++) { float d = R(); var p = new Vector3(R(-34, 26), R(-9, 9), Mathf.Lerp(-34, 4, d)); Card(b, R(8f, 17f), new Vector4(p.x, p.y, p.z, R()), new Vector4(R(.05f, .16f), R(-.02f, .02f), R(.05f, .15f), R(.35f, .9f))); }
            for (int i = 0; i < 9; i++) { var p = new Vector3(R(-3, 14), R(-3.5f, 2.5f), R(5, 11)); Card(b, R(3.5f, 6.5f), new Vector4(p.x, p.y, p.z, R()), new Vector4(R(-.35f, -.12f), R(-.03f, .03f), R(-.05f, .08f), R(.10f, .28f))); }
            return b.Make("Gas", 90f);
        }

        // ---- Points of light -----------------------------------------------

        sealed class Lights
        {
            readonly List<Vector3> v = new List<Vector3>(); readonly List<Color> c = new List<Color>(); readonly List<Vector4> look = new List<Vector4>(), life = new List<Vector4>(); readonly List<int> t = new List<int>();
            public void Add(Vector3 p, Color tint, float size, float bright, float off = 999, float on = -1, float seed = 0, float pixels = 1.6f)
            {
                int b = v.Count; foreach (var k in new[] { new Vector2(-1, -1), new Vector2(-1, 1), new Vector2(1, 1), new Vector2(1, -1) }) { v.Add(p); c.Add(tint); look.Add(new Vector4(k.x, k.y, size, bright)); life.Add(new Vector4(off, on, seed, pixels)); }
                t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            }
            public Mesh Make(string name, float bounds) { var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 }; m.SetVertices(v); m.SetColors(c); m.SetUVs(0, look); m.SetUVs(1, life); m.SetTriangles(t, 0); m.bounds = new Bounds(Vector3.zero, Vector3.one * bounds * 2); return Keep(m, name + ".asset"); }
        }

        static readonly Color Warm = new Color(1f, .62f, .28f), White = new Color(1f, .93f, .82f), Cool = new Color(.70f, .86f, 1f), Red = new Color(1f, .16f, .08f);

        static Mesh Stars()
        {
            var l = new Lights();
            for (int i = 0; i < 90000; i++)
            {
                var d = OnSphere(); if (R() < .52f) { d.y = Gauss() * (.055f + .06f * R()); d = new Vector3(d.x, 0, d.z).normalized + Vector3.up * d.y; d.Normalize(); }
                float mag = Mathf.Pow(R(), 6.5f), k = R(); var tint = k < .55f ? Color.Lerp(new Color(.60f, .75f, 1f), Color.white, k / .55f) : Color.Lerp(Color.white, new Color(1f, .64f, .38f), (k - .55f) / .45f);
                var w = PrologueDirector.StarsOutSky * d; float off = 10;
                // One front, coming from one side. It bends and frays, so there is never a line to follow, only a direction.
                off = (PrologueDirector.SweepStart - Mathf.Asin(Mathf.Clamp(Vector3.Dot(w, PrologueDirector.SweepFrom), -1, 1))) / PrologueDirector.SweepWidth + Noise(w * 1.7f) * .20f + Noise(w * 5.5f) * .085f + Noise(w * 19f) * .04f + Gauss() * .016f;
                off = off > 1.02f ? 10 : Mathf.Max(off, .01f);
                l.Add(d, tint, 0, Mathf.Lerp(.42f, 2.4f, mag) * R(.6f, 1.3f), off, -1, R(), mag > .955f ? 5.6f + 5.5f * Mathf.Pow(R(), 2.5f) : Mathf.Lerp(1.05f, 2.1f, Mathf.Sqrt(mag)));
            }
            return l.Make("Stars", 5000);
        }

        /// <summary>A settlement on a sphere of the given radius: streets of lamps round a few domes, some ships on approach. Districts go quiet in turn.</summary>
        static Mesh Station(string name, Vector3 up, float radius, float spread, float from, float to, Color main, int count, float hubSize = 1, float hubLight = 6)
        {
            var l = new Lights(); up.Normalize(); var a = Vector3.Cross(up, Vector3.up).normalized; var b = Vector3.Cross(a, up);
            Vector3 On(float x, float y, float h = .004f) => (up + a * x + b * y).normalized * (radius + h * radius);
            int hubs = 5; var hub = new List<(Vector2 p, float off)>(); for (int i = 0; i < hubs; i++) hub.Add((i == 0 ? Vector2.zero : new Vector2(Gauss(), Gauss() * .7f) * spread * .75f, Mathf.Lerp(from, to, i == 0 ? 1 : R(0, .85f))));
            foreach (var (p, off) in hub)
            {
                l.Add(On(p.x, p.y, .006f), White, spread * radius * .034f * hubSize, hubLight, off, -1, 0, Mathf.Lerp(1.3f, 2.6f, hubSize));
                // A town: dense at the middle, thinning by a power law, broken into quarters by its own noise. No rays.
                for (int i = 0; i < count / 2; i++)
                {
                    float r = spread * .030f * (Mathf.Pow(1 - R(0, .985f), -.62f) - .8f), an = R(0, 6.283f); var q = p + new Vector2(Mathf.Cos(an), Mathf.Sin(an) * .75f) * r; if (Mathf.PerlinNoise(q.x / spread * 14 + 40, q.y / spread * 14 + 40) < .36f) continue;
                    l.Add(On(q.x, q.y), Color.Lerp(main, White, R(0, .8f)), spread * radius * .010f, R(.5f, 2.6f) * Mathf.Lerp(1.2f, .5f, r / spread * 2), off - R(0, .35f), -1, 0, 1.25f);
                }
            }
            // Roads between towns, crooked and thinly lit, going dark towards the town that went first.
            for (int k = 1; k < hubs; k++)
            {
                var (p, offP) = hub[k]; var (q, offQ) = hub[k == 1 ? 0 : random.Next(0, k)]; float phase = R(0, 50);
                for (int i = 0; i < count / 6; i++) { float u = R(); var side = new Vector2(p.y - q.y, q.x - p.x); var at = Vector2.Lerp(p, q, u) + side * ((Mathf.PerlinNoise(u * 3 + phase, 3) - .5f) * .55f + (Mathf.PerlinNoise(u * 13 + phase, 9) - .5f) * .10f) * Mathf.Sin(u * 3.1416f); if (R() > .35f + .65f * Mathf.Abs(u - .5f) * 2) continue; l.Add(On(at.x, at.y), Color.Lerp(main, White, R(0, .3f)), spread * radius * .008f, R(.25f, 1.0f), Mathf.Lerp(offP, offQ, u) - R(0, .2f), -1, 0, 1.1f); }
            }
            for (int i = 0; i < 9; i++) { var q = new Vector2(Gauss(), Gauss()) * spread * 1.1f; l.Add(On(q.x, q.y, R(.02f, .12f)), i % 3 == 0 ? Red : Cool, spread * radius * .012f, R(1.2f, 2.8f), R(from, to), -1, 0, 1.7f); }
            return l.Make(name, radius * 2);
        }

        /// <summary>Ships that got away from the ground, calling. One by one they stop.</summary>
        static Mesh Callers()
        {
            var l = new Lights();
            for (int i = 0; i < 46; i++) { var d = OnSphere(); d.y *= .45f; d.Normalize(); var p = d * R(1.45f, 3.6f); l.Add(p, R() < .7f ? White : Warm, .004f, R(2.5f, 6f), Mathf.Lerp(86.4f, 94.2f, Mathf.Pow(R(), .75f)), 84.5f, 2.5f + R(0, 6f), 2.0f); }
            return l.Make("Callers", 4f);
        }

        static Mesh Engines()
        {
            var l = new Lights(); foreach (var (x, y, s) in new[] { (1.42f, -.12f, .19f), (-1.42f, -.12f, .19f), (0f, .12f, .27f), (.33f, -.16f, .17f), (-.33f, -.16f, .17f) }) { l.Add(new Vector3(x, y, -5.0f), new Color(.35f, .9f, 1f), s * 1.7f, .55f, 999, -1, 0, 1.5f); l.Add(new Vector3(x, y, -5.0f), new Color(.8f, 1f, 1f), s * .55f, 1.8f, 999, -1, 0, 1.2f); }
            return l.Make("Engines", 8f);
        }

        /// <summary>Finds the thin straight wires of a model and gives each vertex the point on the wire's middle line beside it, with -1 as a mark.</summary>
        static void Rigging(Vector3[] v, int[] t, Color32[] c, Vector4[] lens)
        {
            var root = Enumerable.Range(0, v.Length).ToArray(); int Find(int i) { while (root[i] != i) i = root[i] = root[root[i]]; return i; } var weld = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < v.Length; i++) { var q = Vector3Int.RoundToInt(v[i] * 2000); if (weld.TryGetValue(q, out int o)) root[Find(i)] = Find(o); else weld[q] = i; }
            for (int i = 0; i < t.Length; i += 3) { int a = Find(t[i]); root[Find(t[i + 1])] = a; root[Find(t[i + 2])] = a; } int wires = 0;
            foreach (var g in Enumerable.Range(0, v.Length).GroupBy(Find))
            {
                var ids = g.ToArray(); if (ids.Length > 400 || ids.Any(i => c[i].a > 4)) continue; var p0 = v[ids[0]]; var e0 = ids.OrderByDescending(i => (v[i] - p0).sqrMagnitude).First(); var e1 = ids.OrderByDescending(i => (v[i] - v[e0]).sqrMagnitude).First(); var axis = v[e1] - v[e0]; float length = axis.magnitude; if (length < .8f) continue; axis /= length;
                var mid = ids.Aggregate(Vector3.zero, (s, i) => s + v[i]) / ids.Length; float wide = ids.Max(i => Vector3.ProjectOnPlane(v[i] - mid, axis).magnitude); if (wide > .05f || wide * 40 > length) continue; wires++;
                foreach (int i in ids) { var on = mid + axis * Vector3.Dot(v[i] - mid, axis); lens[i] = new Vector4(on.x, on.y, on.z, -1); }
            }
            Debug.Log($"AETHERDRIFT rigging: {wires} wires");
        }

        /// <summary>A model with one number per window, so a whole window goes dark at once and the ship empties from the bow aft.</summary>
        static Mesh Windowed(string name)
        {
            var m = ArtTools.Model(name, out _); var v = m.vertices; var c = m.colors32; var t = m.triangles; var root = Enumerable.Range(0, v.Length).ToArray();
            int Find(int i) { while (root[i] != i) i = root[i] = root[root[i]]; return i; }
            for (int i = 0; i < t.Length; i += 3) if (c[t[i]].a > 4) { int a = Find(t[i]); root[Find(t[i + 1])] = a; root[Find(t[i + 2])] = a; }
            var weld = new Dictionary<Vector3Int, int>(); for (int i = 0; i < v.Length; i++) if (c[i].a > 4) { var q = Vector3Int.RoundToInt(v[i] * 400); if (weld.TryGetValue(q, out int o)) root[Find(i)] = Find(o); else weld[q] = i; }
            var span = new Dictionary<int, Bounds>(); for (int i = 0; i < v.Length; i++) if (c[i].a > 4) { int r = Find(i); if (span.TryGetValue(r, out var s)) { s.Encapsulate(v[i]); span[r] = s; } else span[r] = new Bounds(v[i], Vector3.zero); }
            // Panes that share a window frame go out together. Between the panes of one window the gap is a glazing bar; between windows it is a wall.
            var panes = span.ToArray(); if (name.StartsWith("Vesper"))
                for (int i = 0; i < panes.Length; i++) for (int j = 0; j < i; j++) { var a = panes[i].Value; a.Expand(.044f); if (a.Intersects(panes[j].Value)) root[Find(panes[i].Key)] = Find(panes[j].Key); }
            var uv = new Vector2[v.Length]; var given = new Dictionary<int, float>(); float back = m.bounds.min.z, length = m.bounds.size.z;
            for (int i = 0; i < v.Length; i++) if (c[i].a > 4) { int r = Find(i); if (!given.TryGetValue(r, out float g)) given[r] = g = Mathf.Clamp(.60f * R() + .40f * Mathf.Clamp01((v[r].z - back) / length * 1.7f), .004f, .996f); uv[i] = new Vector2(g, c[r].a > 250 && v[r].z < back + .6f && name.StartsWith("Vesper") ? 1 : 0); }       // y marks engine throats
            m.SetUVs(2, uv); if (name.StartsWith("Lantern")) { var lens = new Vector4[v.Length]; for (int i = 0; i < v.Length; i++) if (c[i].a > 4) { var s = span[Find(i)]; lens[i] = new Vector4(s.center.x, s.center.y, s.center.z, s.extents.magnitude); } Rigging(v, t, c, lens); m.SetUVs(3, lens); }       // each lamp knows its middle, so it can be bright there and fall off
            m.name = "Cine" + name; Debug.Log($"AETHERDRIFT {name}: {given.Count} lamps"); return Keep(m, name + ".asset");
        }

        // ---- Scene ---------------------------------------------------------

        static GameObject Part(Transform parent, string name, Mesh mesh, Material mat, Vector3 at = default, float scale = 1, Quaternion? turn = null, bool shadows = false)
        {
            var g = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(parent, false); g.layer = parent.gameObject.layer;
            g.transform.localPosition = at; g.transform.localScale = Vector3.one * scale; g.transform.localRotation = turn ?? Quaternion.identity; g.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off; r.receiveShadows = shadows; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; return g;
        }

        /// <summary>Turns a body so that the place at lon, lat faces dir, with north towards up.</summary>
        static Quaternion Facing(float lon, float lat, Vector3 dir, Vector3 up)
        {
            lon *= Mathf.Deg2Rad; lat *= Mathf.Deg2Rad; var d = new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon));
            return Quaternion.LookRotation(dir, up) * Quaternion.Inverse(Quaternion.LookRotation(d, Vector3.up));
        }

        static PrologueDirector.Cue[] ReadCues()
        {
            // The spoken script and its times come from Story/, so a changed line changes the film.
            static string[] Split(string line) { var o = new List<string>(); var s = new StringBuilder(); bool q = false; foreach (char ch in line) { if (ch == '"') q = !q; else if (ch == ',' && !q) { o.Add(s.ToString()); s.Clear(); } else s.Append(ch); } o.Add(s.ToString()); return o.ToArray(); }
            var text = File.ReadAllLines("Story/voice-lines.csv").Skip(1).Where(x => x.Length > 0).Select(Split).ToDictionary(x => x[0], x => x[3]);
            var cues = new List<PrologueDirector.Cue>();
            foreach (var row in File.ReadAllLines("Story/prologue-timing.csv").Skip(1).Where(x => x.Length > 0).Select(Split))
            {
                if (row.Length < 5 || !row[4].Contains("@")) continue; var p = row[4].Trim().Split('@');
                // A pause tag becomes a break between subtitles; every other tag is direction for the voice.
                string s = Regex.Replace(text[p[0]], @"\s*\[(short )?pause\]\s*", " | "); s = Regex.Replace(s, @"\[[^\]]*\]\s*", "").Trim();
                cues.Add(new PrologueDirector.Cue { Id = p[0], Text = s, At = float.Parse(p[1], CultureInfo.InvariantCulture) });
            }
            if (cues.Count != 8) throw new InvalidOperationException("Expected 8 prologue lines, found " + cues.Count);
            return cues.ToArray();
        }

        static VolumeProfile Grade()
        {
            string path = Gen + "/PrologueGrade.asset"; var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, path); }
            T Effect<T>() where T : VolumeComponent { if (profile.TryGet<T>(out var c)) return c; c = profile.Add<T>(true); AssetDatabase.AddObjectToAsset(c, profile); return c; }
            var bloom = Effect<Bloom>(); bloom.threshold.value = 1.0f; bloom.intensity.value = .50f; bloom.scatter.value = .74f; bloom.highQualityFiltering.value = true; bloom.clamp.value = 40;
            Effect<Tonemapping>().mode.value = TonemappingMode.ACES;
            var g = Effect<ColorAdjustments>(); g.postExposure.value = .25f; g.contrast.value = 12f; g.saturation.value = 6f;
            var grain = Effect<FilmGrain>(); grain.type.value = FilmGrainLookup.Thin1; grain.intensity.value = .16f; grain.response.value = .8f;
            var v = Effect<Vignette>(); v.intensity.value = .26f; v.smoothness.value = .55f; EditorUtility.SetDirty(profile); return profile;
        }

        static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rock = Tex("CinematicRock"); var moonTex = Tex("CinematicMoon"); var quad = Quad(); var ball = Sphere("Ball", 256, 128);
            var sky = Mat("ProSky", "Sky", m =>
            {
                m.SetTexture("_Rock", rock); foreach (var side in new[] { "Front", "Back", "Left", "Right", "Up", "Down" }) foreach (var (key, look) in new[] { ("_G", "harbour"), ("_N", "shallows") })
                    m.SetTexture(key + side, AssetDatabase.LoadAssetAtPath<Texture2D>($"{Base}/Generated/Sky_{look}_{side.ToLowerInvariant()}.exr") ?? throw new InvalidOperationException("Run Art/Sky/bake.sh, then Aetherdrift/Import Skies: " + look));
            });
            RenderSettings.skybox = sky; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; RenderSettings.fog = false; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.reflectionIntensity = 0;

            var (rift, cracks, sections) = Rift(); var (riftLine, riftHole) = RiftMaps(rift, cracks, sections);
            void Water(Material m) { m.SetTexture("_Surface", Tex("CinematicEarthSurface")); m.SetTexture("_Lights", Tex("CinematicEarthLights")); m.SetTexture("_Clouds", Tex("CinematicEarthClouds")); m.SetTexture("_Grid", Tex("CinematicEarthGrid")); m.SetTexture("_Rock", rock); m.SetTexture("_NearSurface", Tex("CinematicNearSurface")); m.SetTexture("_NearLights", Tex("CinematicNearLights")); m.SetTexture("_NearClouds", Tex("CinematicNearClouds")); m.SetTexture("_RiftLine", riftLine); m.SetTexture("_RiftHole", riftHole); }
            var earthMat = Mat("Earth", "Earth", Water); var airMat = Mat("Atmosphere", "Atmosphere"); var airNear = Mat("AtmosphereNear", "Atmosphere", m => { m.SetFloat("_Scale", .0011f); m.SetFloat("_Top", 1.010f); m.SetFloat("_Band", .0070f); m.SetFloat("_Dawn", 1); });
            var ejectaMat = Mat("Ejecta", "Ejecta"); var sheetMat = Mat("Sheets", "Sheet", m => { m.SetTexture("_Rock", rock); m.SetFloat("_Gain", .12f); });
            var wisps = Tex("Wisps");
            var gas = Mat("LastGas", "Haze", m => { m.SetTexture("_Wisps", wisps); m.SetColor("_Color", new Color(.002f, .016f, .013f)); m.SetColor("_Color2", new Color(.012f, .11f, .075f)); m.SetFloat("_Density", .40f); });
            var starMat = Mat("ProStars", "Points", m => { m.SetFloat("_Sky", 1); m.SetFloat("_Gain", 1.0f); m.renderQueue = 2950; }); var lampMat = Mat("Lamps", "Points", m => m.SetFloat("_Gain", 1f));
            var lampFlare = Mat("LanternFlare", "Flare", m => { m.SetColor("_Color", new Color(1.12f, 1.18f, 1.32f)); m.SetFloat("_Lamp", 1); m.SetFloat("_Core", .10f); m.SetFloat("_Streak", .8f); m.SetFloat("_Back", 7); });
            var lampFar = Mat("LanternFarFlare", "Flare", m => { m.SetColor("_Color", new Color(1.7f, 1.85f, 2.2f)); m.SetFloat("_Lamp", 1); m.SetFloat("_Core", .6f); m.SetFloat("_Streak", .8f); m.SetFloat("_Over", 8); });
            var sunFlare = Mat("SunFlare", "Flare", m => { m.SetColor("_Color", new Color(1.5f, 1.2f, .9f)); m.SetFloat("_Core", 2); m.SetFloat("_Streak", .7f); });
            Material Wave(int i) => Mat("Wave" + i, "Wave", m => { m.SetColor("_Color", new Color(.70f, .82f, 1f) * .42f); m.SetFloat("_Phase", i); m.SetFloat("_Reach", 95); });
            var waves = new[] { Wave(0), Wave(1), Wave(2) };
            // The game's own hull colours (ProjectBuilder), so the ship and the Lantern look the same in both.
            void Plate(Material m, Color c, Color trim, Color paint, Color glow, float scale, float gloss) { m.SetTexture("_Micro", Tex("HullMicro")); m.SetColor("_TrimColor", trim); m.SetColor("_PaintColor", paint); m.SetTexture("_DetailNormal", Tex("HullDetailNormal")); m.SetTexture("_DetailMask", Tex("HullDetailMask")); m.SetColor("_HullColor", c); m.SetColor("_GlowColor", glow); m.SetFloat("_DetailScale", scale); m.SetFloat("_Gloss", gloss); }
            var hull = Mat("VesperHull", "Hull", m => Plate(m, new Color(.0085f, .0105f, .0135f), new Color(.20f, .145f, .095f), new Color(.24f, .25f, .25f), new Color(11f, 4.6f, 1.2f), .4f, 1f));
            var lanternHull = Mat("LanternHull", "Hull", m => { Plate(m, new Color(.26f, .27f, .28f), new Color(.52f, .38f, .20f), new Color(.62f, .60f, .55f), new Color(7f, 8.5f, 11f), .5f, 1f); m.SetFloat("_Lamp", 1); });

            var globe = Globe(7); var crusts = Crusts(sections); var ejecta = Ejecta(rift); var sheets = Sheets(rift); SpentDraws();
            var vesper = Windowed("Vesper"); var vesperLite = Windowed("Vesper_Lite"); var lantern = Windowed("Lantern"); var stars = Stars();

            var sets = new GameObject[Enum.GetValues(typeof(Shot)).Length];
            Transform Set(Shot s) { var g = new GameObject(s.ToString()) { layer = PrologueDirector.FirstLayer + (int)s }; sets[(int)s] = g; Part(g.transform, "Stars", stars, starMat); return g.transform; }
            Transform Earth(Transform set, Vector3 at, float radius, Quaternion turn, bool breaks = false, bool near = false, bool risen = true)
            {
                var e = new GameObject("Earth") { layer = set.gameObject.layer }.transform; e.SetParent(set, false); e.localPosition = at; e.localScale = Vector3.one * radius; e.localRotation = turn;
                Part(e, "Globe", globe, earthMat); Part(e, "Air", ball, near ? airNear : airMat, scale: near ? 1.010f : 1.03f); if (!breaks) return e;
                Part(e, "Crust", crusts, earthMat); if (risen) Part(e, "Sheets", sheets, sheetMat); if (risen) Part(e, "Ejecta", ejecta, ejectaMat); return e;
            }
            Transform LanternAt(Transform set, Quaternion turn, Vector3 at = default, float scale = 1)
            {
                var g = Part(set, "Lantern", lantern, lanternHull, at, scale, turn, true); return g.transform;
            }
            void Calls(Transform set) { foreach (var w in waves) Part(set, "Call", ball, w); }
            void Ship(Transform set, Vector3 at, Quaternion turn)
            {
                var s = new GameObject("Vesper") { layer = set.gameObject.layer }.transform; s.SetParent(set, false); s.localPosition = at; s.localRotation = turn;
                var full = Part(s, "Plating", vesper, hull, shadows: true); var lite = Part(s, "Plating light", vesperLite, hull, shadows: true); var lod = s.gameObject.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(.01f, new[] { full.GetComponent<Renderer>() }), new LOD(.0001f, new[] { lite.GetComponent<Renderer>() }) }); lod.RecalculateBounds();
            }

            // 4-18: over the Mediterranean at night, the Lantern hanging in orbit.
            var set1 = Set(Shot.Lantern); var centre = new Vector3(6, -113, 42); Earth(set1, centre, 100, Facing(14f, 41f, new Vector3(-.05f, 1f, -.34f), new Vector3(.15f, .3f, 1f)), near: true);
            LanternAt(set1, Quaternion.Euler(14, 20, 9)); Part(set1, "Lantern light", quad, lampFlare, scale: 46); Calls(set1);
            // 18-25: from below, looking out.
            var set2 = Set(Shot.Waiting); Earth(set2, new Vector3(40, -97, 85), 100, Facing(9f, 47f, new Vector3(-.22f, .78f, -.59f), new Vector3(0, .6f, .8f)), near: true); LanternAt(set2, Quaternion.Euler(-66, 14, 0)); Part(set2, "Lantern light", quad, Mat("LanternOutFlare", "Flare", m => { m.SetColor("_Color", new Color(.62f, .68f, .80f)); m.SetFloat("_Lamp", 1); m.SetFloat("_Core", .10f); m.SetFloat("_Streak", .35f); m.SetFloat("_Back", 7); }), scale: 60); Calls(set2);
            // 25-42: the outer stations.
            var tri = Set(Shot.Triton); var ice = Mat("Triton", "Body", m => { m.SetTexture("_Moon", moonTex); m.SetTexture("_Rock", rock); m.SetFloat("_Kind", 1); m.SetColor("_Color", new Color(.62f, .55f, .54f)); });
            Part(tri, "Triton", ball, ice, new Vector3(-1.5f, -13.5f, 4), 14, Quaternion.Euler(20, 40, 0)); Part(tri, "Neptune", ball, Mat("Neptune", "Body", m => { m.SetTexture("_Rock", rock); m.SetTexture("_Moon", moonTex); m.SetFloat("_Kind", 4); m.SetColor("_Color", Color.white); }), new Vector3(150, 62, 420), 92, Quaternion.Euler(24, 0, -28));
            Part(tri, "Station", Station("TritonLamps", new Vector3(.10f, 1f, -.42f), 14, .11f, 27.8f, 29.0f, Cool, 220, .34f, 4.5f), lampMat, new Vector3(-1.5f, -13.5f, 4)); Part(tri, "Sun", quad, sunFlare, new Vector3(-820, 160, 480) * 1.0f, 60);
            var tit = Set(Shot.Titan); Part(tit, "Titan", ball, Mat("Titan", "Body", m => { m.SetTexture("_Rock", rock); m.SetTexture("_Moon", moonTex); m.SetFloat("_Kind", 2); m.SetColor("_Color", new Color(.80f, .665f, .455f)); }), new Vector3(-5.5f, -4.5f, 6), 8.2f);
            Part(tit, "Haze", ball, Mat("TitanHaze", "Shell", m => { m.SetFloat("_Top", 1.09f); m.SetFloat("_Scale", .0125f); m.SetColor("_Color", new Color(.120f, .088f, .085f, .8f)); m.SetFloat("_BandAt", .043f); m.SetFloat("_BandWide", .0055f); m.SetColor("_BandColor", new Color(.026f, .029f, .062f)); m.SetFloat("_Dusk", .42f); }), new Vector3(-5.5f, -4.5f, 6), 8.2f * 1.09f);
            var saturn = Part(tit, "Saturn", ball, Mat("Saturn", "Body", m => { m.SetTexture("_Rock", rock); m.SetTexture("_Moon", moonTex); m.SetFloat("_Kind", 3); m.SetColor("_Color", new Color(1f, .955f, .87f)); }), new Vector3(66, 25, 420), 21, Quaternion.Euler(-9, 0, 20));
            Part(saturn.transform, "Rings", Annulus(1.24f, 2.27f), Mat("SaturnRings", "Body", m => { m.SetTexture("_Rock", rock); m.SetTexture("_Moon", moonTex); m.SetFloat("_Kind", 5); m.SetColor("_Color", new Color(.80f, .75f, .66f)); m.SetFloat("_Src", 1); m.SetFloat("_Dst", 10); m.SetFloat("_Z", 0); m.SetFloat("_Cull", 0); m.renderQueue = 3001; }));
            Station("TitanLamps", new Vector3(.42f, .60f, -.70f), 8.2f, .13f, 31.9f, 33.0f, Warm, 200);       // drawn again below on its own numbers; this keeps every later shot as it was
            var before = random; random = new System.Random(61); Part(tit, "Station", Station("TitanLamps", new Vector3(-.38f, .50f, -.78f), 8.2f, .15f, 31.9f, 33.0f, Warm, 260), lampMat, new Vector3(-5.5f, -4.5f, 6)); random = before;
            var cer = Set(Shot.Ceres); Part(cer, "Ceres", ball, Mat("Ceres", "Body", m => { m.SetTexture("_Moon", moonTex); m.SetTexture("_Rock", rock); m.SetFloat("_Kind", 0); m.SetColor("_Color", new Color(.60f, .58f, .57f)); m.SetFloat("_Relief", 1.25f); }), new Vector3(-1, -3.8f, 2), 5.2f, Quaternion.Euler(30, 200, 10));
            Part(cer, "Station", Station("CeresLamps", new Vector3(.34f, .62f, -.60f), 5.2f, .16f, 36.1f, 37.5f, Warm, 260), lampMat, new Vector3(-1, -3.8f, 2)); Part(cer, "Sun", quad, sunFlare, new Vector3(-600, 340, 420), 95);
            // 42-54: beside the Lantern, looking out.
            var so = Set(Shot.StarsOut); LanternAt(so, Quaternion.Euler(-9, 30, 16)); Part(so, "Lantern light", quad, Mat("LanternSideFlare", "Flare", m => { m.SetColor("_Color", new Color(1.12f, 1.18f, 1.32f)); m.SetFloat("_Lamp", 1); m.SetFloat("_Core", .10f); m.SetFloat("_Streak", .10f); m.SetFloat("_Back", 7); }), scale: 26); Calls(so);
            // 54-64: the Moon's night side, lit by the Earth, and the ship.
            var ms = Set(Shot.MoonShadow); var moonMat = Mat("Moon", "Body", m => { m.SetTexture("_Moon", moonTex); m.SetTexture("_Rock", rock); m.SetFloat("_Kind", 0); m.SetColor("_Color", new Color(.42f, .42f, .43f)); });
            Part(ms, "Moon", ball, moonMat, new Vector3(60, -119.5f, 175), 150, Quaternion.Euler(15, 100, 30)); Ship(ms, Vector3.zero, Quaternion.Euler(0, 62, 0));
            // 64-84: Earth, wide. Africa, Arabia and Europe face us.
            var wideTurn = Facing(27f, 24f, new Vector3(-.03f, .06f, -1f), new Vector3(.16f, 1f, 0));
            var le = Set(Shot.LastEvening); var wide = Earth(le, Vector3.zero, 10, wideTurn, true); var far = LanternAt(le, Quaternion.Euler(20, 30, 10), new Vector3(9.6f, 5.0f, -9.5f), .032f); Part(far, "Lantern light", quad, lampFar, scale: 9f / .032f * .55f);
            // 84-95: what is left.
            var af = Set(Shot.Aftermath); var ruin = BrokenEarth(af, 29, 0, PrologueDirector.RuinSun, new Color(1f, .945f, .88f) * 2.75f, "Film", true); ruin.localPosition = new Vector3(20, 12.2f, 210); ruin.localRotation = WoundTowards(new Vector3(.17440f, .86885f, -.46335f), new Vector3(.14725f, .19697f, .96929f));
            var ring = new GameObject("Arc") { layer = af.gameObject.layer }.transform; ring.SetParent(af, false); ring.localPosition = ruin.localPosition; ring.localScale = Vector3.one * 26; ring.localRotation = Quaternion.LookRotation(new Vector3(0.13250f, -0.39026f, -0.91112f), new Vector3(0.40032f, 0.86199f, -0.31100f));
            Part(ring, "Callers", Callers(), lampMat); Ship(af, new Vector3(0, -.4f, 0), Quaternion.Euler(0, 74, 0));
            // 95-112: into the green.
            var ru = Set(Shot.Rule); Ship(ru, Vector3.zero, Quaternion.Euler(0, 128, 0)); Part(ru.Find("Vesper"), "Engines", Engines(), lampMat); Part(ru, "Gas", Gas(), gas);

            Camera Eye(string name, bool grade)
            {
                var c = new GameObject(name, typeof(Camera)).GetComponent<Camera>(); c.clearFlags = CameraClearFlags.Skybox; c.backgroundColor = Color.black; c.nearClipPlane = .5f; c.farClipPlane = 2500; c.allowHDR = true; c.allowMSAA = true; c.useOcclusionCulling = false;
                var x = c.GetUniversalAdditionalCameraData(); x.renderPostProcessing = grade; x.requiresDepthTexture = false; x.requiresColorTexture = false; x.dithering = grade; x.renderShadows = true; return c;
            }
            var main = Eye("Main Camera", true); main.tag = "MainCamera"; main.depth = 1; main.gameObject.AddComponent<AudioListener>(); var next = Eye("Dissolve Camera", false); next.enabled = false; next.depth = 0;
            Part(new GameObject("Overlay").transform, "Fade", quad, Mat("Overlay", "Overlay")).GetComponent<MeshFilter>().sharedMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 5000);
            var key = new GameObject("Key").AddComponent<Light>(); key.type = LightType.Directional; key.intensity = 1; key.shadows = LightShadows.Soft; key.shadowStrength = 1; key.shadowBias = .4f; key.shadowNormalBias = .25f; RenderSettings.sun = key;
            var volume = new GameObject("Grade").AddComponent<Volume>(); volume.isGlobal = true; volume.sharedProfile = Grade();

            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(Gen + "/ProloguePanel.asset"); if (panel == null) { panel = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(panel, Gen + "/ProloguePanel.asset"); }
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Base + "/UI/Runtime.tss"); panel.scaleMode = PanelScaleMode.ConstantPixelSize; panel.scale = 1; panel.sortingOrder = 100; EditorUtility.SetDirty(panel);
            var ui = new GameObject("Titles"); var doc = ui.AddComponent<UIDocument>(); doc.panelSettings = panel; doc.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Base + "/UI/Prologue.uxml");

            var director = new GameObject("Prologue").AddComponent<PrologueDirector>(); director.Main = main; director.Next = next; director.Key = key; director.Sets = sets; director.LanternFar = far; director.WideEarth = wide; director.SectionPivot = sections.Select(x => x.Pivot).ToArray(); director.SectionAxis = sections.Select(x => x.Axis).ToArray(); director.SectionUp = sections.Select(x => x.Up).ToArray(); director.Cues = ReadCues();
            var player = director.gameObject.AddComponent<ProloguePlayer>(); player.Director = director; player.Titles = doc; director.gameObject.AddComponent<PrologueCapture>();
            director.Evaluate(0, 1600, 1000); EditorSceneManager.SaveScene(scene, ScenePath);
        }

        // ---- Checking ------------------------------------------------------

        /// <summary>-stills FOLDER -times 8,16,22 [-portrait] [-size 1600] [-rebuild]: renders graded frames, letterboxed as in the player.</summary>
        public static void Stills()
        {
            ShaderUtil.allowAsyncCompilation = false; var args = Environment.GetCommandLineArgs(); string Arg(string n, string d) { int i = Array.IndexOf(args, n); return i < 0 || i + 1 >= args.Length ? d : args[i + 1]; }
            if (args.Contains("-rebuild")) Setup(); if (args.Contains("-ruin")) RuinStills(); if (args.Contains("-times")) EditorSceneManager.OpenScene(ScenePath);
            string folder = Arg("-stills", "Stills"); Directory.CreateDirectory(folder); int size = int.Parse(Arg("-size", "1600"));
            QualitySettings.SetQualityLevel(Array.FindIndex(QualitySettings.names, q => q.Contains("Mobile") == args.Contains("-phone")), true);
            var d = UnityEngine.Object.FindAnyObjectByType<PrologueDirector>(); d.enabled = false; d.enabled = true; d.SendMessage("OnDisable", SendMessageOptions.DontRequireReceiver); d.SendMessage("OnEnable", SendMessageOptions.DontRequireReceiver);
            foreach (bool tall in args.Contains("-both") ? new[] { false, true } : new[] { args.Contains("-portrait") })
            {
                int w = tall ? Mathf.RoundToInt(size * 9 / 19.5f) : size, h = tall ? size : Mathf.RoundToInt(size / 1.6f);
                foreach (var s in Arg("-times", "8,16,22,28,32,38,44,52,57,61,66,70,73,76,78,81,83.8,88,93,98,103").Split(','))
                {
                    float t = float.Parse(s, CultureInfo.InvariantCulture); var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                    d.Main.targetTexture = rt; d.Evaluate(t, w, h);
                    for (int i = 0; i < 2; i++) { if (d.Next.enabled) d.Next.Render(); d.Main.Render(); }
                    RenderTexture.active = rt; var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                    var (top, bottom) = ProloguePlayer.Bars((float)w / h); int a = Mathf.RoundToInt(top * h), b = Mathf.RoundToInt(bottom * h);
                    if (a > 0) tex.SetPixels32(0, h - a, w, a, new Color32[w * a]); if (b > 0) tex.SetPixels32(0, 0, w, b, new Color32[w * b]);
                    tex.Apply(); File.WriteAllBytes($"{folder}/{(tall ? "p" : "w")}_{t.ToString("000.0##", CultureInfo.InvariantCulture)}.png", tex.EncodeToPNG());
                    d.Main.targetTexture = null; RenderTexture.active = null; UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
                }
            }
            Debug.Log("AETHERDRIFT STILLS OK");
        }

        /// <summary>A Mac player with the prologue first, then the game.</summary>
        public static void BuildMac()
        {
            string path = "Builds/macOS/The Quiet Dark.app"; Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath, Base + "/Scenes/EmeraldShallows.unity" }, target = BuildTarget.StandaloneOSX, locationPathName = path, options = BuildOptions.None });
            if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException($"Build {report.summary.result}: {report.summary.totalErrors} errors");
            Debug.Log("AETHERDRIFT PROLOGUE BUILD OK");
        }
    }
}
