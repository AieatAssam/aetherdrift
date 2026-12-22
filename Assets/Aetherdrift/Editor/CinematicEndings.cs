using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Aetherdrift.Cinematic;
using Aetherdrift.Core;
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
    /// The four ending films: one scene each, built from code like the prologue and saved beside it. Needs the prologue's own assets,
    /// so run Aetherdrift/Rebuild Prologue first on a fresh project. Models come straight from Art/Models; nothing outside Generated/Cinematic is written.
    /// </summary>
    public static partial class CinematicBuilder
    {
        public static string EndingScene(EndingId e) => $"{Base}/Scenes/Ending{e}.unity";
        static readonly EndingId[] Films = { EndingId.Ghost, EndingId.Apex, EndingId.Broker, EndingId.Judas };

        [MenuItem("Aetherdrift/Rebuild Endings")]
        public static void SetupEndings() => SetupEndings(Films);

        static void SetupEndings(IEnumerable<EndingId> films)
        {
            Directory.CreateDirectory(Gen); AssetDatabase.Refresh(); ShaderUtil.allowAsyncCompilation = false; models.Clear(); lampSets.Clear();
            foreach (var film in films)
            {
                random = new System.Random(2308 + (int)film); var s = new Stand(film);
                if (film == EndingId.Ghost) Ghost(s); else if (film == EndingId.Apex) Apex(s); else if (film == EndingId.Broker) Broker(s); else Judas(s);
                s.Save(); AssetDatabase.SaveAssets(); Debug.Log($"AETHERDRIFT ENDING {film} OK, {UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include).Sum(f => (long)f.sharedMesh.GetIndexCount(0) / 3) / 1000}k triangles");
            }
        }

        // ---- What every film stands on -------------------------------------

        static T Had<T>(string file) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(Gen + "/" + file) ?? throw new InvalidOperationException($"Missing {file}. Run Aetherdrift/Rebuild Prologue.");

        sealed class Stand
        {
            public readonly EndingId Film; readonly UnityEngine.SceneManagement.Scene scene; readonly List<GameObject> sets = new List<GameObject>(); readonly Material stars;
            public Stand(EndingId film)
            {
                Film = film; scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); stars = Mat("EndStars", "EndStars");
                RenderSettings.skybox = Mat("EndSky", "EndSky", m => { foreach (var side in new[] { "Front", "Back", "Left", "Right", "Up", "Down" }) m.SetTexture("_G" + side, AssetDatabase.LoadAssetAtPath<Texture2D>($"{Base}/Generated/Sky_harbour_{side.ToLowerInvariant()}.exr") ?? throw new InvalidOperationException("Run Aetherdrift/Import Skies")); });
                RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; RenderSettings.fog = false; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.reflectionIntensity = 0;
                Part(new GameObject("Stars").transform, "Field", Had<Mesh>("Stars.asset"), stars);
            }
            public Transform Set(string name) { var g = new GameObject(name); sets.Add(g); return g.transform; }
            public void Dust(int count, float box, float size, float gain) => Part(new GameObject("Dust").transform, "Motes", Motes(count), Mat("EndDust" + Film, "Dust", m => { m.SetFloat("_Box", box); m.SetFloat("_Size", size); m.SetFloat("_Gain", gain); }));

            public void Save()
            {
                var c = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }.GetComponent<Camera>(); c.clearFlags = CameraClearFlags.Skybox; c.backgroundColor = Color.black; c.allowHDR = true; c.allowMSAA = true; c.useOcclusionCulling = false;
                var x = c.GetUniversalAdditionalCameraData(); x.renderPostProcessing = true; x.requiresDepthTexture = false; x.requiresColorTexture = false; x.dithering = true; x.renderShadows = true;
                Part(new GameObject("Overlay").transform, "Fade", Had<Mesh>("Quad.asset"), Had<Material>("Overlay.mat"));
                var key = new GameObject("Key").AddComponent<Light>(); key.type = LightType.Directional; key.intensity = 1; key.shadows = LightShadows.Soft; key.shadowStrength = 1; key.shadowBias = .4f; key.shadowNormalBias = .25f; RenderSettings.sun = key;
                var volume = new GameObject("Grade").AddComponent<Volume>(); volume.isGlobal = true; volume.sharedProfile = EndGrade(Film);
                var ui = new GameObject("Titles"); var doc = ui.AddComponent<UIDocument>(); doc.panelSettings = Panel(); doc.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Base + "/UI/Prologue.uxml");
                var d = new GameObject("Ending").AddComponent<EndingDirector>(); d.Ending = Film; d.Main = c; d.Key = key; d.Sets = sets.ToArray(); d.Cues = EndingCues(Film);
                var p = d.gameObject.AddComponent<EndingPlayer>(); p.Director = d; p.Titles = doc; d.Evaluate(d.Length * .3f, 1600, 1000); EditorSceneManager.SaveScene(scene, EndingScene(Film));
            }
        }

        /// <summary>Its own panel, because the player lowers it under the HUD when the film is over.</summary>
        static PanelSettings Panel()
        {
            string path = Gen + "/EndingPanel.asset"; var p = AssetDatabase.LoadAssetAtPath<PanelSettings>(path); if (p == null) { p = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(p, path); }
            p.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Base + "/UI/Runtime.tss"); p.scaleMode = PanelScaleMode.ConstantPixelSize; p.scale = 1; p.sortingOrder = 100; EditorUtility.SetDirty(p); return p;
        }

        static VolumeProfile EndGrade(EndingId film)
        {
            string path = $"{Gen}/Grade{film}.asset"; var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path); if (profile == null) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, path); }
            T Effect<T>() where T : VolumeComponent { if (profile.TryGet<T>(out var c)) return c; c = profile.Add<T>(true); AssetDatabase.AddObjectToAsset(c, profile); return c; }
            var bloom = Effect<Bloom>(); bloom.threshold.value = 1.0f; bloom.intensity.value = film == EndingId.Apex ? .60f : .50f; bloom.scatter.value = .74f; bloom.highQualityFiltering.value = true; bloom.clamp.value = 40; Effect<Tonemapping>().mode.value = TonemappingMode.ACES;
            var g = Effect<ColorAdjustments>(); g.postExposure.value = film == EndingId.Ghost ? .45f : .30f; g.contrast.value = film == EndingId.Apex ? 16 : film == EndingId.Ghost ? 6 : 10; g.saturation.value = film == EndingId.Ghost ? -34 : film == EndingId.Apex ? -4 : 6;
            var grain = Effect<FilmGrain>(); grain.type.value = FilmGrainLookup.Thin1; grain.intensity.value = .16f; grain.response.value = .8f; var v = Effect<Vignette>(); v.intensity.value = .26f; v.smoothness.value = .55f; EditorUtility.SetDirty(profile); return profile;
        }

        /// <summary>Story/ending-timing.csv (film, kind, id, start, length, note) with the words of Story/voice-lines.csv. Loudness of a sound may stand in the note as vol=.5.</summary>
        static EndingDirector.Cue[] EndingCues(EndingId film)
        {
            var words = Rows("Story/voice-lines.csv").Where(r => r.Length > 3).GroupBy(r => r[0]).ToDictionary(g => g.Key, g => g.Last()[3]); var o = new List<EndingDirector.Cue>();
            foreach (var r in Rows("Story/ending-timing.csv").Where(r => r.Length >= 4 && r[0].Trim().Equals(film.ToString(), StringComparison.OrdinalIgnoreCase)))
            {
                float N(int i) => i < r.Length && float.TryParse(r[i], NumberStyles.Float, CultureInfo.InvariantCulture, out float f) ? f : 0; string id = Path.GetFileNameWithoutExtension(r[2].Trim()), note = r.Length > 5 ? r[5] : ""; var loud = Regex.Match(note, @"vol(?:ume)?\s*=?\s*(\d*\.?\d+)", RegexOptions.IgnoreCase); var pitch = Regex.Match(note, @"pitch\s*=?\s*(\d*\.?\d+)", RegexOptions.IgnoreCase);
                string s = words.TryGetValue(id, out var w) ? w : ""; s = Regex.Replace(s, @"\s*\[(short |long )?pause\]\s*", " | "); s = Regex.Replace(s, @"\[[^\]]*\]\s*", "").Trim(); if (id.StartsWith("judas_call_far")) s = id.EndsWith("o") ? "Any ship." : "Any ship. Any ship."; if (id.StartsWith("judas_call_last")) s = id.EndsWith("o") ? "Any sh\u2014" : "Any ship. Any sh\u2014";
                o.Add(new EndingDirector.Cue { Kind = r[1].Trim().ToLowerInvariant(), Id = id, Text = s, At = N(3), Length = N(4), Volume = loud.Success ? float.Parse(loud.Groups[1].Value, CultureInfo.InvariantCulture) : 0, Pitch = pitch.Success ? float.Parse(pitch.Groups[1].Value, CultureInfo.InvariantCulture) : 1, Starts = Pauses(id, s) });
                if (o[o.Count - 1].Kind == "voice" && s == "") Debug.LogWarning("AETHERDRIFT no words for " + id);
            }
            return o.ToArray();
        }
        /// <summary>Listens for the pauses between sentences, so that a subtitle changes when the voice does. Empty when there is no recording yet.</summary>
        static float[] Pauses(string id, string text)
        {
            var parts = ProloguePlayer.Sentences(text, out var weight, out _); string path = $"{Base}/Resources/Audio/Voice/{id}.wav"; if (parts.Count < 2 || !File.Exists(path)) return new float[0];
            var b = File.ReadAllBytes(path); int channels = BitConverter.ToInt16(b, 22), rate = BitConverter.ToInt32(b, 24), bits = BitConverter.ToInt16(b, 34), at = 12; if (bits != 16) return new float[0];
            while (at + 8 < b.Length && !(b[at] == 'd' && b[at + 1] == 'a' && b[at + 2] == 't' && b[at + 3] == 'a')) at += 8 + BitConverter.ToInt32(b, at + 4); at += 8;
            int step = rate / 100, n = (b.Length - at) / (2 * channels * step); var loud = new float[n]; for (int i = 0; i < n; i++) { double s = 0; for (int k = 0; k < step; k++) { float v = BitConverter.ToInt16(b, at + (i * step + k) * 2 * channels) / 32768f; s += v * v; } loud[i] = Mathf.Sqrt((float)(s / step)); }
            float floor = loud.Max() * .035f; var gaps = new List<(float from, float to)>(); for (int i = 0; i < n; i++) { if (loud[i] > floor) continue; int j = i; while (j < n && loud[j] <= floor) j++; if (i > 10 && j < n - 5 && j - i > 9) gaps.Add((i * .01f, j * .01f)); i = j; }
            var starts = new float[parts.Count - 1]; float sum = weight.Sum(), run = 0, last = 0; for (int i = 0; i < starts.Length; i++) { run += weight[i] / sum * n * .01f; float best = -9, pick = -1; foreach (var g in gaps) { float score = (g.to - g.from) - Mathf.Abs((g.from + g.to) * .5f - run) * .35f; if (g.from > last && score > best) { best = score; pick = g.to; } } if (pick < 0) return new float[0]; starts[i] = pick - .04f; last = pick; }
            return starts;
        }
        static IEnumerable<string[]> Rows(string file)
        {
            foreach (var line in File.ReadAllLines(file).Skip(1).Where(x => x.Trim().Length > 0 && x[0] != '#')) { var o = new List<string>(); var s = new System.Text.StringBuilder(); bool q = false; foreach (char ch in line) { if (ch == '"') q = !q; else if (ch == ',' && !q) { o.Add(s.ToString()); s.Clear(); } else s.Append(ch); } o.Add(s.ToString()); yield return o.ToArray(); }
        }

        // ---- Models --------------------------------------------------------

        static readonly Dictionary<string, Mesh> models = new Dictionary<string, Mesh>(), lampSets = new Dictionary<string, Mesh>();
        static Mesh Model(string file) => models.TryGetValue(file, out var m) && m != null ? m : models[file] = file is "Vesper" or "Vesper_Lite" or "Lantern" ? Had<Mesh>(file + ".asset") : file == LitRing ? MoreLamps(Model("LanternBroken")) : file == "LanternBroken" ? Belled(Windowed(file), 30, 18) : file == "LanternBroken_d" ? Whole(Belled(Windowed(file), 16, 12)) : file.StartsWith("LanternBroken_d") ? Whole(Windowed(file)) : file.StartsWith("ChoirTaper_b") ? Tucked(Windowed(file), -3.40f) : file.StartsWith("ChoirReed_b") ? Tucked(Windowed(file), -3.33f) : Windowed(file);

        /// <summary>Carving this small would catch the cold rim light one pixel at a time and glitter. It keeps the warm light and half of the rim.</summary>
        static Mesh Calm(Mesh m) { var c = m.colors32; for (int i = 0; i < c.Length; i++) c[i].r = (byte)(c[i].r * .45f); m.colors32 = c; EditorUtility.SetDirty(m); return m; }

        const string LitRing = "LanternBrokenLit";
        static readonly float[] BellOuter = { -.092f, .030f, -.080f, .043f, -.072f, .0465f, -.070f, .0515f, -.061f, .0525f, -.059f, .0490f, -.030f, .0540f, .005f, .0590f, .022f, .0615f, .0245f, .0665f, .030f, .0700f, .037f, .0700f, .0415f, .0672f, .0425f, .0635f, .0405f, .0600f },
            BellInner = { .0405f, .0600f, .032f, .0575f, .018f, .0535f, .004f, .0495f, -.006f, .0470f }, Glass = { -.007f, .0475f, -.002f, .0440f, .004f, .0350f, .0085f, .0200f, .010f, 0 };

        /// <summary>Close to, the wreck's bells have too few sides. The films' copy gets turned ones: a neck ring, a rolled lip, a wall with some thickness, a bright bowl and a lens.</summary>
        static Mesh Belled(Mesh m, int sides, int few)
        {
            var v = m.vertices.ToList(); var n = m.normals.ToList(); var c = m.colors32.ToList(); var uv = m.uv.ToList(); var x = new List<Vector4>(); m.GetUVs(1, x); var win = m.uv3.ToList(); var lens = new List<Vector4>(); m.GetUVs(3, lens); var t = m.triangles; int old = v.Count;
            int Kind(int i) => Mathf.RoundToInt(x[i].x * 255 / 16f); const int Trim = 2, Pane = 6; var root = Enumerable.Range(0, old).ToArray(); int Find(int i) { while (root[i] != i) i = root[i] = root[root[i]]; return i; }
            for (int i = 0; i < t.Length; i += 3) if (Kind(t[i]) == Pane) { int a = Find(t[i]); root[Find(t[i + 1])] = a; root[Find(t[i + 2])] = a; }
            // Every whole lamp glass is a flat disc of 28 points: it says where its bell sits, which way it looks and how big it is.
            var discs = Enumerable.Range(0, old).Where(i => Kind(i) == Pane).GroupBy(Find).Select(g => g.ToArray()).Where(g => g.Length == 28 && g.All(i => Vector3.Dot(n[i], n[g[0]]) > .97f)).ToArray(); var bells = new List<(Vector3 at, Vector3 way, float size, int glass)>();
            foreach (var g in discs) { var at = g.Aggregate(Vector3.zero, (s, i) => s + v[i]) / g.Length; float r = g.Max(i => (v[i] - at).magnitude); if (r > .1f) continue; float size = r / .054f; size = size > 1.12f ? 1.26f : size > .80f ? .91f : .675f; bells.Add((at, n[g[0]].normalized, size, g[0])); }
            // Old bells and glasses go. A grid keeps the search short.
            Vector3Int Cell(Vector3 p) => Vector3Int.FloorToInt(p / .2f); var near = new Dictionary<Vector3Int, List<int>>(); for (int b = 0; b < bells.Count; b++) { var k = Cell(bells[b].at); for (int i = -1; i < 2; i++) for (int j = -1; j < 2; j++) for (int l = -1; l < 2; l++) { var q = k + new Vector3Int(i, j, l); if (!near.TryGetValue(q, out var list)) near[q] = list = new List<int>(); list.Add(b); } }
            bool Old(int i) { int k = Kind(i); if (k != Trim && k != Pane || !near.TryGetValue(Cell(v[i]), out var list)) return false; foreach (int b in list) { var d = v[i] - bells[b].at; float s = bells[b].size, al = Vector3.Dot(d, bells[b].way); if (al > -.108f * s && al < .052f * s && (d - bells[b].way * al).magnitude < .079f * s) return true; } return false; }
            var gone = new bool[old]; for (int i = 0; i < old; i++) gone[i] = Old(i); var tris = new List<int>(t.Length); for (int i = 0; i < t.Length; i += 3) if (!(gone[t[i]] && gone[t[i + 1]] && gone[t[i + 2]])) { tris.Add(t[i]); tris.Add(t[i + 1]); tris.Add(t[i + 2]); } int dropped = (t.Length - tris.Count) / 3;
            foreach (var (at, way, s, glass) in bells)
            {
                int k = s > 1 ? sides : few; var side = Vector3.Cross(Mathf.Abs(way.y) < .9f ? Vector3.up : Vector3.right, way).normalized; var up = Vector3.Cross(way, side); byte lit = c[glass].a, part = (byte)Mathf.RoundToInt(x[glass].w * 255); var w = lit > 4 ? win[glass] : new Vector2(.5f, 0); float seed = Mathf.Repeat(at.x * 7.13f + at.z * 3.71f, 1);
                var eye = new Vector4(at.x, at.y, at.z, .054f * s * 1.4f); var wide = eye; wide.w *= 1.55f;
                void Turned(float[] row, int kind, float ao0, float ao1, float glow0, float glow1, Vector4 l, float tone, float wear)
                {
                    int rows = row.Length / 2, from = v.Count; for (int i = 0; i < rows; i++)
                    {
                        // Smooth along the curve; the light catches the lip, not the facets.
                        int a = Mathf.Max(0, i - 1), b = Mathf.Min(rows - 1, i + 1); float dz = row[b * 2] - row[a * 2], dr = row[b * 2 + 1] - row[a * 2 + 1], u = i / (rows - 1f);
                        for (int j = 0; j <= k; j++)
                        {
                            float q = 2 * Mathf.PI * j / k; var e = side * Mathf.Cos(q) + up * Mathf.Sin(q); v.Add(at + (way * row[i * 2] + e * row[i * 2 + 1]) * s); n.Add((e * dz - way * dr).normalized); uv.Add(new Vector2(row[i * 2] * s + seed * 5, q * .06f * s + seed * 3));
                            c.Add(new Color32((byte)Mathf.Lerp(ao0, ao1, u), (byte)(tone * 255), (byte)(wear * 255), (byte)(lit > 4 ? Mathf.Lerp(glow0, glow1, u) * lit : 0))); x.Add(new Vector4(kind * 16 / 255f, 0, x[glass].z * (kind == Pane ? .4f : 1), part / 255f)); win.Add(new Vector2(w.x, Mathf.Lerp(glow0, glow1, u))); lens.Add(l);
                        }
                    }
                    for (int i = 0; i + 1 < rows; i++) for (int j = 0; j < k; j++) { int a = from + i * (k + 1) + j, b = a + k + 1; foreach (var (p, q, r) in new[] { (a, a + 1, b + 1), (a, b + 1, b) }) { var f = Vector3.Cross(v[q] - v[p], v[r] - v[p]); if (f.sqrMagnitude < 1e-18f) continue; tris.Add(p); if (Vector3.Dot(f, n[p] + n[q] + n[r]) > 0) { tris.Add(q); tris.Add(r); } else { tris.Add(r); tris.Add(q); } } }
                }
                Turned(BellOuter, Trim, 150, 235, 0, 0, eye, .55f, .5f); Turned(BellInner, Trim, 225, 90, .03f, .34f, wide, .62f, .2f); Turned(Glass, Pane, 150, 215, 1, 1, eye, .5f, .1f);
            }
            m.Clear(); m.indexFormat = IndexFormat.UInt32; m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetUVs(0, uv); m.SetUVs(1, x); m.SetUVs(2, win); m.SetUVs(3, lens); m.SetTriangles(tris, 0); m.RecalculateBounds(); EditorUtility.SetDirty(m);
            Debug.Log($"AETHERDRIFT {m.name}: {bells.Count} bells turned, {dropped} old triangles out, {tris.Count / 3} now"); return m;
        }

        /// <summary>The Apex needs a ring that still has most of its lamps. Dark ones stay in runs, as they fail.</summary>
        static Mesh MoreLamps(Mesh from)
        {
            var m = UnityEngine.Object.Instantiate(from); m.name = "Cine" + LitRing; var c = m.colors32; var win = m.uv3; var lens = new List<Vector4>(); m.GetUVs(3, lens); var x = new List<Vector4>(); m.GetUVs(1, x); int woken = 0; var seen = new Dictionary<Vector3, (bool on, float order)>();
            for (int i = 0; i < c.Length; i++)
            {
                int kind = Mathf.RoundToInt(x[i].x * 255 / 16f); if (kind != 6 && kind != 2 || lens[i].w <= 0 || win[i].y <= 0) continue; var at = (Vector3)lens[i];
                if (!seen.TryGetValue(at, out var s)) { float turn = Mathf.Atan2(at.z, at.x) / (2 * Mathf.PI) * 36 + 50, run = Mathf.Repeat(Mathf.Sin(Mathf.Floor(turn) * 91.7f + Mathf.Floor(new Vector2(at.x, at.z).magnitude * 1.3f) * 17.3f) * 43758.5f, 1), own = Mathf.Repeat(Mathf.Sin(at.x * 311.7f + at.z * 127.1f) * 43758.5f, 1); seen[at] = s = (run < .58f && own < .88f, own); if (s.on) woken++; }
                if (!s.on || c[i].a > 0) continue; float r = win[i].y; c[i].a = (byte)(Mathf.Lerp(105, 160, s.order) * r); win[i] = new Vector2(Mathf.Repeat(s.order * 7.7f, 1), r);
            }
            m.colors32 = c; m.uv3 = win; Debug.Log($"AETHERDRIFT {woken} of {seen.Count} lamps of the ring burn in the Apex"); return Keep(m, LitRing + ".asset");
        }

        /// <summary>The loose twist of cloth behind the Choir's stern: against an empty sky it looks like a hand. Only the films' copy is changed.</summary>
        static Mesh Tucked(Mesh m, float end)
        {
            var v = m.vertices; var t = m.triangles; var kept = new List<int>(t.Length); for (int i = 0; i < t.Length; i += 3) { if (Mathf.Min(v[t[i]].z, Mathf.Min(v[t[i + 1]].z, v[t[i + 2]].z)) < end) continue; kept.Add(t[i]); kept.Add(t[i + 1]); kept.Add(t[i + 2]); }
            m.SetTriangles(kept, 0); EditorUtility.SetDirty(m); return m;
        }

        /// <summary>The dead half without the pieces that float beside it: alone against the sky any of them could be taken for a ship. Only the films' copy is changed.</summary>
        static Mesh Whole(Mesh m)
        {
            Bounds B(float a, float b, float c, float d, float e, float f) { var o = new Bounds(); o.SetMinMax(new Vector3(a, b, c), new Vector3(d, e, f)); return o; }
            var loose = new[] { B(-2.28f, -0.36f, -3.12f, -2.04f, -0.12f, -2.76f), B(-2.4f, -1.8f, -2.76f, -2.04f, -1.32f, -2.52f), B(-2.16f, -0.48f, -3.84f, -1.92f, -0.12f, -3.48f), B(-2.16f, -0.12f, -2.76f, -1.8f, 0.36f, -2.52f), B(-1.8f, -0.48f, -2.88f, -1.44f, -0.24f, -2.52f), B(-1.8f, 0f, -1.44f, -1.56f, 0.24f, -1.2f), B(-1.56f, 0.96f, 2.88f, -1.32f, 1.2f, 3.12f), B(-2.16f, -0.24f, -1.08f, -1.8f, 0f, -0.84f), B(-1.92f, 0.24f, -0.12f, -1.68f, 0.36f, 0.12f), B(-1.92f, 0f, -3.24f, -1.8f, 0.24f, -3f), B(-1.56f, -0.24f, 0.72f, -1.44f, 0f, 0.96f), B(-1.68f, -0.36f, -3.72f, -1.56f, -0.12f, -3.6f), B(-1.68f, 0f, -3.36f, -1.56f, 0.12f, -3.12f), B(-2.64f, 0.24f, 0.12f, -2.4f, 0.36f, 0.24f), B(-1.56f, 0.36f, -2.16f, -1.44f, 0.6f, -2.04f), B(-1.56f, 0.48f, -0.12f, -1.32f, 0.6f, 0f), B(-2.04f, 0f, -2.16f, -1.92f, 0.24f, -2.04f) };
            var v = m.vertices; var t = m.triangles; var kept = new List<int>(t.Length); for (int i = 0; i < t.Length; i += 3) { var c = (v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3; if (c.y > 1.22f || c.y < -1.46f || c.x > -1.25f || loose.Any(b => b.Contains(c))) continue; kept.Add(t[i]); kept.Add(t[i + 1]); kept.Add(t[i + 2]); }
            Debug.Log($"AETHERDRIFT {m.name}: {(t.Length - kept.Count) / 3} of {t.Length / 3} triangles were loose"); m.SetTriangles(kept, 0); EditorUtility.SetDirty(m); return m;
        }

        /// <summary>The game's own coat of paint on the films' shader.</summary>
        static Material Coat(string source, Action<Material> more = null)
        {
            string path = $"{Base}/Generated/Materials/{source}.mat"; var from = source is "VesperHull" or "LanternHull" ? Had<Material>(source + ".mat") : AssetDatabase.LoadAssetAtPath<Material>(path) ?? throw new InvalidOperationException("Missing " + path);
            return Mat("End" + source, "Fleet", m =>
            {
                foreach (var t in new[] { "_DetailNormal", "_DetailMask", "_Micro" }) m.SetTexture(t, from.GetTexture(t)); foreach (var c in new[] { "_HullColor", "_TrimColor", "_PaintColor", "_GlowColor" }) m.SetColor(c, from.GetColor(c)); foreach (var f in new[] { "_DetailScale", "_Gloss" }) m.SetFloat(f, from.GetFloat(f)); more?.Invoke(m);
            });
        }

        static readonly Dictionary<string, (string file, string coat)[]> Craft = new Dictionary<string, (string, string)[]>
        {
            ["Vesper"] = new[] { ("Vesper", "VesperHull") }, ["Whisper"] = new[] { ("Whisper", "GuildHull") }, ["Marguerite"] = new[] { ("Marguerite", "MargueriteHull") }, ["Lantern"] = new[] { ("Lantern", "LanternHull") }, [LitRing] = new[] { (LitRing, ArtTwo.Parts["LanternBroken"][0].mat) }
        };

        /// <summary>One hull with its lamps. lite picks the light mesh, for ships never seen near.</summary>
        static EndingShip Hull(Transform parent, string model, string name, Vector3 at, Vector3 turn, float size, bool lite = false, Mesh lamps = null, float seed = 0)
        {
            var parts = Craft.TryGetValue(model, out var own) ? own : ArtTwo.Parts[model].Select(p => (p.file, p.mat)).ToArray();
            var g = new GameObject(name).transform; g.SetParent(parent, false); g.localPosition = at; g.localRotation = Quaternion.Euler(turn); g.localScale = Vector3.one * size; var s = g.gameObject.AddComponent<EndingShip>(); s.Seed = seed; s.Rest = turn;
            s.Skins = parts.Select(p => (Renderer)Part(g, p.Item1, Model(p.Item1 + (lite ? "_Lite" : "")), Coat(p.Item2, m => { if (p.Item1.StartsWith("Lantern") && p.Item1 != "LanternHeart") m.SetFloat("_Lamp", 1); if (p.Item1.StartsWith("Vesper")) { m.SetFloat("_Decked", 1); m.SetFloat("_Take", 6); } if (p.Item1.StartsWith("Module")) m.SetFloat("_Take", p.Item1.StartsWith("ModuleApex") ? 1.1f : 3); if (p.Item2 == "ChoirCloth") m.SetFloat("_Thru", .55f); }), shadows: true).GetComponent<Renderer>()).ToArray();
            if (lamps != null) s.Lamps = new[] { (Renderer)Part(g, "Lamps", lamps, Mat("EndLamps", "Lamps")).GetComponent<Renderer>() }; return s;
        }

        /// <summary>Working lamps on a hull: its own beads, and a few more where a crew would hang them. All on faces that see the sky.</summary>
        static Mesh HullLamps(string model, int more, Color tint, float size, float bright, float pixels = 1.7f, float furnace = 0, string key = "")
        {
            string file = "HullLamps" + model + key; if (lampSets.TryGetValue(file, out var had) && had != null) return had;
            var m = ArtTools.Model(Craft.TryGetValue(model, out var own) ? own[0].file : ArtTwo.Parts[model][0].file, out var sockets); var v = m.vertices; var n = m.normals; var c = m.colors32; var l = new Lights(); var kept = random; random = new System.Random(model.Length * 77 + model[0]);
            foreach (var s in sockets) { if (s.Kind == "nav") l.Add(s.At, Color.Lerp(tint, White, .3f), size * 1.1f, bright * 1.2f, R(0, .5f), -1, R(), pixels); if (s.Kind == "furnace" && furnace > 0) l.Add(s.At, new Color(1f, .42f, .10f), s.Size * .55f, furnace, 0, -1, 0, pixels); }
            for (int i = 0, tries = 0; i < more && tries < 4000; tries++) { int k = random.Next(v.Length); if (c[k].r < 190 || Mathf.Abs(n[k].y) > .8f) continue; l.Add(v[k] + n[k] * .03f, Color.Lerp(tint, White, R(0, .5f)), size * R(.6f, 1.1f), bright * R(.5f, 1.2f), R(0, .9f), -1, R(), pixels); i++; }
            random = kept; UnityEngine.Object.DestroyImmediate(m); return lampSets[file] = l.Make(file, 12);
        }

        static Mesh Motes(int count)
        {
            var kept = random; random = new System.Random(17); var v = new List<Vector3>(); var u = new List<Vector4>(); var t = new List<int>();
            for (int i = 0; i < count; i++) { var p = new Vector3(R(-1, 1), R(-1, 1), R(-1, 1)); float a = R(), b = R(); int k = v.Count; foreach (var q in new[] { new Vector2(-1, -1), new Vector2(-1, 1), new Vector2(1, 1), new Vector2(1, -1) }) { v.Add(p); u.Add(new Vector4(q.x, q.y, a, b)); } t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 }); }
            random = kept; var m = new Mesh { name = "Motes", indexFormat = IndexFormat.UInt32 }; m.SetVertices(v); m.SetUVs(0, u); m.SetTriangles(t, 0); m.bounds = new Bounds(Vector3.zero, Vector3.one * 9000); return Keep(m, "Motes" + count + ".asset");
        }

        /// <summary>The broken Earth as the Harbour shows it, in this film's sunlight.</summary>
        static Transform EndEarth(EndingId film, Transform parent, Vector3 at, float radius, Quaternion turn, Vector3 sun, Color light, float embers = 1)
        {
            var root = new GameObject("Earth").transform; root.SetParent(parent, false); root.localPosition = at; root.localRotation = turn; root.localScale = Vector3.one * radius;
            Material Own(string from, string shader) { var src = Had<Material>(from + "Harbour.mat"); return Mat($"End{film}{from}", shader, m => { m.CopyPropertiesFromMaterial(src); m.SetVector("_Sun", sun.normalized); m.SetColor("_SunColor", light); if (m.HasFloat("_Heat")) m.SetFloat("_Heat", src.GetFloat("_Heat") * embers); if (m.HasFloat("_Live")) m.SetFloat("_Live", 0); }); }
            Part(root, "Globe", Had<Mesh>("RuinGlobe.asset"), Own("Ruin", "Ruin")); Part(root, "Air", Had<Mesh>("RuinAir.asset"), Own("RuinAir", "Shell"), scale: 1.05f); Part(root, "Rubble", Had<Mesh>("RuinRubbleHarbour.asset"), Own("RuinRock", "RuinRock"));
            Part(root, "Veil", Had<Mesh>("RuinVeilHarbour.asset"), Own("RuinVeil", "RuinVeil")); Part(root, "Dust", Had<Mesh>("RuinDustHarbour.asset"), Own("RuinDust", "RuinDust")); return root;
        }

        /// <summary>What is left of the Earth still has the outline of a world: a thin line of dead grey air all round and a dark hollow where the rest was.</summary>
        static void Rounded(Transform earth, string name, Color limb)
        {
            Part(earth, "Hollow", Had<Mesh>("RuinAir.asset"), Dark("EndHollow", new Color(.0016f, .0020f, .0030f)), scale: .93f); var air = earth.Find("Air").GetComponent<Renderer>(); var src = air.sharedMaterial;
            air.sharedMaterial = Mat(name, "Shell", m => { m.CopyPropertiesFromMaterial(src); m.SetColor("_Color", limb); m.SetColor("_BandColor", Color.black); m.SetFloat("_Scale", .006f); m.SetFloat("_Dusk", .35f); m.SetFloat("_Hole", 0); });
        }

        /// <summary>A plain dark body: it only keeps the stars from showing through a broken world.</summary>
        static Material Dark(string name, Color c)
        {
            string path = $"{Gen}/{name}.mat"; var s = Shader.Find("Universal Render Pipeline/Unlit"); var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, path); } m.shader = s; m.SetColor("_BaseColor", c); EditorUtility.SetDirty(m); return m;
        }

        /// <summary>What air is left, lit from behind: a thin gold edge on the side of the Sun. No belt here, it reads as a loose hoop.</summary>
        static void GoldAir(Transform earth, string file, float strength)
        {
            foreach (string n in new[] { "Rubble", "Veil", "Dust" }) earth.Find(n).gameObject.SetActive(false); var air = earth.Find("Air").GetComponent<Renderer>(); var src = air.sharedMaterial;
            air.sharedMaterial = Mat(file, "Shell", m => { m.CopyPropertiesFromMaterial(src); m.SetColor("_Color", new Color(1f, .56f, .22f) * 1.5f * strength); m.SetColor("_BandColor", Color.black); m.SetFloat("_Scale", .010f); m.SetFloat("_Dusk", .20f); });
        }

        /// <summary>The Moon with a piece missing. The wound looks along +y.</summary>
        static Mesh WoundMoon()
        {
            const int around = 720, rings = 420; var p = new Vector3[(rings + 1) * around]; const float edge = 46 * Mathf.Deg2Rad; var centre = new Vector3(.05f, 1.02f, 0);
            System.Threading.Tasks.Parallel.For(0, rings + 1, y =>
            {
                float away = y < 300 ? edge * Mathf.Pow(y / 300f, .9f) : Mathf.Lerp(edge, Mathf.PI, (y - 300) / 120f);
                for (int x = 0; x < around; x++)
                {
                    float a = 2 * Mathf.PI * x / around; var d = new Vector3(Mathf.Sin(away) * Mathf.Cos(a), Mathf.Cos(away), Mathf.Sin(away) * Mathf.Sin(a)); float r = 1;
                    if (away < edge) { float b = .40f * (1 + Rough(d * 4.3f, 4) * .62f + Plate(d * 7f) * .16f), along = Vector3.Dot(d, centre), q = b * b - (centre.sqrMagnitude - along * along); if (q > 0) r = Mathf.Min(1, along - Mathf.Sqrt(q) + Rough(d * 15f, 4) * .05f * Mathf.Clamp01(q * 40) + Plate(d * 26f) * .018f * Mathf.Clamp01(q * 40)); }
                    p[y * around + x] = d * r;
                }
            });
            var t = new List<int>(rings * around * 6); for (int y = 0; y < rings; y++) for (int x = 0; x < around; x++) { int i = y * around + x, j = y * around + (x + 1) % around; t.AddRange(new[] { i, j, i + around, j, j + around, i + around }); }
            int probe = 380 * around * 6; if (Vector3.Dot(Vector3.Cross(p[t[probe + 1]] - p[t[probe]], p[t[probe + 2]] - p[t[probe]]), p[t[probe]]) < 0) for (int i = 0; i < t.Count; i += 3) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
            var n = new Vector3[p.Length]; for (int i = 0; i < t.Count; i += 3) { var c = Vector3.Cross(p[t[i + 1]] - p[t[i]], p[t[i + 2]] - p[t[i]]); n[t[i]] += c; n[t[i + 1]] += c; n[t[i + 2]] += c; }
            var m = new Mesh { name = "WoundMoon", indexFormat = IndexFormat.UInt32 }; m.SetVertices(p); m.SetNormals(p.Select((q, i) => q.magnitude > .9995f || n[i].sqrMagnitude < 1e-16f ? q.normalized : n[i].normalized).ToArray()); m.SetTriangles(t, 0); m.RecalculateBounds(); return Keep(m, "WoundMoon.asset");
        }
        static Mesh woundMoon;
        static Transform EndMoon(EndingId film, Transform parent, Vector3 at, float radius, Vector3 wound, Vector3 up, float share) => Part(parent, "Moon", woundMoon = woundMoon != null ? woundMoon : WoundMoon(), Mat("EndMoon" + film, "WoundMoon", m => { m.SetFloat("_Share", share); m.SetFloat("_Night", film == EndingId.Broker ? 1 : 0); m.SetTexture("_Moon", Tex("CinematicMoon")); m.SetTexture("_Rock", Tex("CinematicRock")); }), at, radius, Quaternion.LookRotation(Vector3.ProjectOnPlane(up, wound).normalized, wound.normalized)).transform;

        /// <summary>Stones between us and them, all in one mesh. place gives where and how big.</summary>
        static void Stones(Transform parent, string file, int count, Func<int, (Vector3 at, float size)> place)
        {
            var rocks = Enumerable.Range(0, 4).SelectMany(i => new[] { ArtTools.Model("Rock" + i, out _), ArtTools.Model($"Rock{i}_Lite", out _) }).ToArray(); var all = new List<CombineInstance>();
            for (int i = 0; i < count; i++) { var (at, size) = place(i); all.Add(new CombineInstance { mesh = rocks[(i % 4) * 2 + (size > .9f ? 0 : 1)], transform = Matrix4x4.TRS(at, Quaternion.Euler(R(0, 360), R(0, 360), R(0, 360)), new Vector3(R(.7f, 1.3f), R(.6f, 1.1f), R(.7f, 1.3f)) * size) }); }
            var m = new Mesh { name = file, indexFormat = IndexFormat.UInt32 }; m.CombineMeshes(all.ToArray(), true, true); m.RecalculateBounds(); foreach (var r in rocks) UnityEngine.Object.DestroyImmediate(r);
            Part(parent, "Stones", Keep(m, file + ".asset"), Coat("MoonStone_harbour"));
        }

        static Material Glare(string name, bool behind = false, float streak = .10f, float core = .10f) => Mat(name, "Flare", m => { m.SetColor("_Color", Color.black); m.SetFloat("_Lamp", 0); m.SetFloat("_Core", core); m.SetFloat("_Streak", streak); m.SetFloat("_Back", behind ? 3 : 0); m.SetFloat("_Over", 4); });

        static Transform Wreck(Transform parent, Quaternion turn, string ring = "LanternBroken")
        {
            var l = new GameObject("Lantern").transform; l.SetParent(parent, false); l.localRotation = turn;
            Hull(l, ring, "Ring", default, default, 1); Hull(l, "LanternDeadHalf", "Dead half", default, default, 1); return l;
        }

        static Transform Ark(Transform parent, Vector3 at, Vector3 turn, float size, string module)
        {
            var g = new GameObject("Ship").transform; g.SetParent(parent, false); g.localPosition = at; g.localRotation = Quaternion.Euler(turn); g.localScale = Vector3.one * size;
            Hull(g, "Vesper", "Vesper", default, default, 1, lamps: HullLamps("Vesper", 0, Warm, .035f, 3.2f)); if (module != null) Hull(g, module, module == "ModuleApex" ? "Array" : "Module", default, default, 1, lamps: module == "ModuleBroker" ? HullLamps("ModuleBroker", 0, Warm, .05f, 5f) : null); return g;
        }

        // ---- Ghost ---------------------------------------------------------

        static void Ghost(Stand s)
        {
            var quad = Had<Mesh>("Quad.asset"); s.Dust(9000, 16, .020f, 1.0f); var w = s.Set("Wreck"); var turn = Quaternion.Euler(-9, 30, 16); Wreck(w, turn); Hull(w, "LanternHeart", "Heart", default, new Vector3(-9, 180, 16), .34f);
            Part(w, "Heart glare", quad, Glare("EndHeartGlare", false, .10f), default, 5f); Part(w, "Heart core", quad, Glare("EndHeartCore", false, 0), default, .42f);
            EndEarth(EndingId.Ghost, w, new Vector3(-210, -40, 150), 78, WoundTowards(new Vector3(.75f, .55f, -.35f), new Vector3(.1f, .3f, 1)), new Vector3(-.55f, .45f, .80f), new Color(.9f, 1f, 1.2f) * .30f, .55f);
            var a = s.Set("Ark"); var ship = Ark(a, default, default, 1, "ModuleGhost"); Hull(ship, "Marguerite", "Marguerite", new Vector3(1.75f, -.55f, 1.1f), new Vector3(0, 4, 12), .55f);
            var way = new GameObject("Moon way").transform; way.SetParent(a, false); EndMoon(EndingId.Ghost, way, new Vector3(-330, -205, 60), 240, new Vector3(-1f, -.35f, .1f), Vector3.up, .05f);
        }

        // ---- Apex ----------------------------------------------------------

        static void Apex(Stand s)
        {
            var quad = Had<Mesh>("Quad.asset"); var ball = Had<Mesh>("Ball.asset"); s.Dust(9000, 22, .022f, 1.1f); var centre = new Vector3(6, -113, 42); var turn = Quaternion.Euler(EndingApex.LanternTurn);
            // The opening's own first picture, piece for piece.
            var b = s.Set("Before"); var e = new GameObject("Earth").transform; e.SetParent(b, false); e.localPosition = centre; e.localScale = Vector3.one * 100; e.localRotation = Facing(14f, 41f, new Vector3(-.05f, 1f, -.34f), new Vector3(.15f, .3f, 1f));
            Part(e, "Globe", Had<Mesh>("Globe.asset"), Had<Material>("Earth.mat")); Part(e, "Air", ball, Had<Material>("AtmosphereNear.mat"), scale: 1.010f); Part(b, "Lantern", Had<Mesh>("Lantern.asset"), Had<Material>("LanternHull.mat"), turn: turn, shadows: true); Part(b, "Lantern light", quad, Had<Material>("LanternFlare.mat"), scale: 46);
            var a = s.Set("After"); var l = Wreck(a, turn, LitRing); Hull(l, "LanternHeart", "Heart", default, new Vector3(0, 150, 0), .34f);
            EndEarth(EndingId.Apex, a, centre, 100, WoundTowards(new Vector3(.62f, .62f, .30f), new Vector3(.3f, .2f, 1f)), new Vector3(-.80f, .30f, -.38f), new Color(1f, .95f, .88f) * 1.6f, 1.6f);
            // The last picture has its own: the wound turned to us, over the shoulder of the ship.
            var way = new GameObject("Last way").transform; way.SetParent(a, false); way.localPosition = new Vector3(1.5f, .8f, -19); var last = new GameObject("Last Earth").transform; last.SetParent(way, false); last.localPosition = new Vector3(.42f, -.66f, 1).normalized * 222;
            var end = EndEarth(EndingId.Apex, last, default, 100, WoundTowards(new Vector3(.72f, .40f, -.45f), new Vector3(.2f, .8f, .4f)), new Vector3(-.80f, .30f, -.38f), new Color(1f, .95f, .88f) * .75f, 2.6f); Rounded(end, "EndAirLast", new Color(.40f, .52f, .68f) * .95f); foreach (string n in new[] { "Rubble", "Veil", "Dust" }) end.Find(n).gameObject.SetActive(false);
            var ship = Ark(a, EndingApex.ShipAt, EndingApex.ShipTurn, EndingApex.ShipSize, "ModuleApex"); Hull(ship, "Marguerite", "Marguerite", new Vector3(-1.75f, -.55f, 1.1f), new Vector3(0, 4, -12), .55f, lamps: HullLamps("Marguerite", 4, Warm, .03f, 3f));
            Bead(ship, "Bow lamp", new Vector3(.22f, .48f, 4.3f), .11f, 2.6f); Bead(ship, "Chapel lamp", new Vector3(.62f, .62f, 1.0f), .11f, 2.6f);
            var bolt = new Lights(); for (int i = 0; i < 700; i++) { float z = i < 260 ? Mathf.Lerp(.4f, 5f, i / 260f) : 5f + Mathf.Pow((i - 260) / 440f, 1.6f) * 110f; bolt.Add(new Vector3(0, i < 260 ? 1.52f : 1.42f, z), new Color(.75f, .9f, 1.1f), i < 260 ? .10f : .16f, 7f, i / 700f, -1, 0, 1.6f); }
            var run = new GameObject("Bolt").AddComponent<EndingShip>(); run.transform.SetParent(ship, false); run.Lamps = new[] { (Renderer)Part(run.transform, "Run", bolt.Make("EndBolt", 130), Mat("EndLamps", "Lamps")).GetComponent<Renderer>() };
            Part(ship, "Muzzle flash", quad, Glare("EndFlash", false, .9f, .6f), new Vector3(0, 1.42f, 5.1f), 26); Part(a, "Ring glare", quad, Glare("EndRingGlare", true, .5f, 0), l.TransformPoint(new Vector3(2.4f, 0, 0)), 34); Part(a, "Heart core", quad, Glare("EndHeartCore", false, 0), default, .5f);
            Part(a, "First star", quad, Glare("EndFirstStar", false, .05f, .30f), new Vector3(6.4f, .5f, -10.4f) + new Vector3(.17f, .20f, 1f).normalized * 900, 60);
        }

        // ---- Fleets --------------------------------------------------------

        static readonly Color GuildLamp = new Color(.62f, .86f, 1f), ChoirLamp = new Color(1f, .74f, .42f), Torch = new Color(1f, .52f, .18f);

        static void GuildFleet(Transform root, bool warm, params (Vector3 at, Vector3 turn, float size)[] berths) { int i = 0; foreach (var (at, turn, size) in berths) { Hull(root, "Whisper", "Whisper " + i, at, turn, size, lamps: warm ? HullLamps("Whisper", 26, new Color(1f, .70f, .36f), .030f, 5.5f, 1.9f, key: "Warm") : HullLamps("Whisper", 7, GuildLamp, .030f, 2.6f), seed: .13f + i * .37f); i++; } }
        static void CinderFleet(Transform root, params (string model, Vector3 at, Vector3 turn, float size, bool lite)[] berths) { int i = 0; foreach (var (model, at, turn, size, lite) in berths) { Hull(root, model, "Scavenger " + i, at, turn, size, lite, HullLamps(model, model == "CinderCrucible" ? 16 : 9, Torch, .05f, 4.5f, 1.8f, 1.2f), .21f + i * .37f); i++; } }
        static void ChoirFleet(Transform root, float size, Vector3 turn)
        {
            var still = new GameObject("The Still").transform; still.SetParent(root, false); still.localScale = Vector3.one * size; still.localRotation = Quaternion.Euler(turn); Hull(still, "ChoirRopes", "Ropes", default, default, 1, seed: .5f); ArtTools.Model("ChoirRopes", out var hulls); int i = 0;
            foreach (var h in hulls)
            {
                var f = h.Kind.Split(':'); if (f.Length < 4) continue; string model = new[] { "ChoirTaper", "ChoirVeil", "ChoirReed" }[int.Parse(f[0])];
                Hull(still, model, "Hull " + i, h.At, new Vector3(int.Parse(f[2]), int.Parse(f[1]), int.Parse(f[3])), h.Size, lamps: HullLamps(model, 7, ChoirLamp, .034f, 4.2f, 2.0f), seed: .17f + i * .37f); i++;
            }
        }

        // ---- Broker --------------------------------------------------------

        static void Broker(Stand s)
        {
            var quad = Had<Mesh>("Quad.asset"); s.Dust(9000, 30, .030f, 1.0f);
            var sky = s.Set("Sky"); EndEarth(EndingId.Broker, sky, new Vector3(-270, -215, -560), 170, WoundTowards(new Vector3(.05f, .80f, .60f), new Vector3(1, .1f, .1f)), EndingBroker.SunBehind, new Color(1f, .86f, .68f) * 1.5f, .22f); GoldAir(sky.Find("Earth"), "EndAirBroker", 1.0f);
            EndMoon(EndingId.Broker, sky, EndingBroker.SunBehind * 900 + new Vector3(20, -118, 0), 150, new Vector3(.1f, .05f, -1f), Vector3.up, .02f); Part(sky, "Sun", quad, Glare("EndSun", false, .7f, 2f), EndingBroker.SunBehind * 2600, 1500);
            var ship = s.Set("Ship"); var near = Ark(ship, EndingBroker.ShipAt, EndingBroker.ShipTurn, 1, "ModuleBroker").Find("Vesper").GetComponent<EndingShip>(); near.Skins = near.Skins.Append(Part(near.transform, "Carving", Calm(Windowed("VesperSpire")), near.Skins[0].sharedMaterial, shadows: true).GetComponent<Renderer>()).ToArray();
            GuildFleet(s.Set("Guild"), false, (new Vector3(-9, 1.5f, 3), new Vector3(3, 70, -6), 1.7f), (new Vector3(-3.4f, -1.6f, -2), new Vector3(-2, 96, 5), 1.9f), (new Vector3(1.5f, 2.6f, 7), new Vector3(4, 120, 3), 1.8f), (new Vector3(6.5f, .4f, 1), new Vector3(0, 78, -4), 2.0f), (new Vector3(10, 3.6f, 10), new Vector3(-4, 102, 8), 1.7f), (new Vector3(-6, 5.2f, 13), new Vector3(2, 84, 0), 1.7f));
            CinderFleet(s.Set("Cinder"), ("CinderCrucible", new Vector3(1.5f, .2f, 5), new Vector3(3, 78, -4), 1.35f, false), ("CinderMaul", new Vector3(-7.5f, -1.0f, .5f), new Vector3(-4, 104, 6), 1.0f, false), ("CinderCrow", new Vector3(8.8f, 1.6f, -.5f), new Vector3(3, 64, -9), 1.0f, false), ("CinderCrow", new Vector3(-3, 4.6f, 10), new Vector3(6, 98, 4), 1.0f, true), ("CinderMaul", new Vector3(11, -3.2f, 9), new Vector3(0, 84, 5), 1.0f, true), ("CinderCrow", new Vector3(-12, 3.4f, 12), new Vector3(2, 70, 12), 1.0f, true));
            ChoirFleet(s.Set("Choir"), 1.15f, new Vector3(-4, 96, 5));
            var m = s.Set("Marguerite"); Hull(m, "Marguerite", "Marguerite", new Vector3(0, .4f, 0), new Vector3(4, 74, -6), 2.6f, lamps: HullLamps("Marguerite", 9, Warm, .035f, 4f), seed: .4f);
            // The mooring line from ship to ship. Order runs from the Vesper to the far end.
            var thread = s.Set("Thread"); float ax = EndingBroker.AX, bx = EndingBroker.BX, cx = EndingBroker.CX;
            Line(thread, "String", "EndString", .35f, new Vector3(-6.6f, .5f, -.9f), new Vector3(cx + 6, 2.2f, 1), new Vector3(cx - 6, 1.6f, 1), new Vector3(bx + 7, 2.0f, .5f), new Vector3(bx - 7, 1.6f, .5f), new Vector3(ax + 7, 2.2f, .5f), new Vector3(ax - 7, 1.4f, .5f), new Vector3(EndingBroker.FarX, .8f, 1));
            Bead(thread, "Far lamp", new Vector3(EndingBroker.FarX, .4f, 1), .30f, 2.8f);

            // The answer: the far lamp, then each fleet nearer and larger. The reel puts the three that came into their places.
            var answer = s.Set("Answer"); Vector3 E(float r, float u, float f) => new Vector3(-r, u, -f); Transform Group(Transform parent, string name) { var g = new GameObject(name).transform; g.SetParent(parent, false); return g; }
            GuildFleet(Group(answer, "Guild"), true, (E(-.8f, .5f, .5f), new Vector3(2, 292, -5), 1.75f), (E(-4.4f, -1.3f, 3.5f), new Vector3(-3, 304, 6), 1.6f), (E(4.6f, -1.0f, 3.0f), new Vector3(3, 284, 4), 1.6f), (E(2.4f, 2.7f, 6), new Vector3(0, 298, 0), 1.6f));
            CinderFleet(Group(answer, "Cinder"), ("CinderCrucible", E(.6f, .3f, 1.5f), new Vector3(3, 290, -4), 1.15f, false), ("CinderCrow", E(-4.6f, 1.7f, .5f), new Vector3(4, 306, 7), .85f, false), ("CinderMaul", E(4.6f, -2.0f, 4), new Vector3(-3, 282, -6), .9f, false));
            var still = Group(answer, "Choir"); ChoirFleet(still, .92f, new Vector3(-4, 286, 5)); Hull(Group(answer, "Marguerite"), "Marguerite", "Marguerite", default, new Vector3(3, 296, -6), 3.6f, lamps: HullLamps("Marguerite", 16, Amber, .034f, 5f, 2.2f, key: "Amber"), seed: .4f);
            foreach (bool tall in new[] { false, true }) { var p = EndingBroker.AnswerAt(tall); Line(answer, tall ? "Line upright" : "Line", tall ? "EndLineTall" : "EndLine", .55f, p[0], p[1] + E(-2, 1.4f, 0), p[1] + E(2, 1.2f, 0), p[2] + E(-3, 1.2f, 0), p[2] + E(3, .9f, 0), p[3] + E(-4, 1.0f, -1), p[3] + E(5, .2f, -2)); }
            Bead(answer, "Far lamp", default, .5f, 4.4f); Part(answer, "Far glow", quad, Glare("EndFarGlow", false, .05f, .05f), default, 26);

            // The morning, arranged for one picture: the line leads from the nearest hull past everybody to the Sun.
            var dawn = s.Set("Morning"); EndEarth(EndingId.Broker, dawn, new Vector3(-268, -385, -600), 350, WoundTowards(new Vector3(.10f, .50f, .80f), new Vector3(1, .1f, .1f)), EndingBroker.SunBehind, new Color(1f, .86f, .68f) * 1.5f, .22f); GoldAir(dawn.Find("Earth"), "EndAirDawn", 1.7f); static Vector3 Way(float r, float f, float pitch, float roll) => new Vector3(pitch, Mathf.Atan2(-r, -f) * Mathf.Rad2Deg, roll);
            var morning = Ark(dawn, E(-1.6f, -2.0f, 27), Way(1, .42f, -2, 3), 1, "ModuleBroker");
            GuildFleet(Group(dawn, "Guild"), true, (E(-4.6f, -2.9f, 15), Way(.75f, 1, -4, -9), 1.6f), (E(-9.6f, 2.0f, 21), Way(.6f, 1, -3, 5), 1.6f), (E(-17, -.8f, 36), Way(.8f, 1, 0, -4), 1.7f));
            CinderFleet(Group(dawn, "Cinder"), ("CinderCrucible", E(7.6f, -3.1f, 18.5f), Way(1, .5f, 2, -4), 1.1f, false), ("CinderCrow", E(5.0f, -3.1f, 12.5f), Way(.6f, 1, -3, 8), .8f, false), ("CinderCrow", E(17, -.6f, 36), Way(1, .8f, 0, 6), .9f, true));
            var sails = Group(dawn, "Choir"); ChoirFleet(sails, 1.0f, new Vector3(-4, 250, 5)); sails.localPosition = E(4.6f, 4.4f, 44); Hull(Group(dawn, "Marguerite"), "Marguerite", "Marguerite", E(1.5f, .9f, 15), Way(.7f, 1, -3, -7), 1.7f, lamps: HullLamps("Marguerite", 16, Amber, .034f, 5f, 2.2f, key: "Amber"), seed: .4f);
            Line(dawn, "Line", "EndRoad", .6f, E(-8, -2.6f, 3), E(-3.4f, -.1f, 10), E(.6f, .1f, 25), E(11, 3.0f, 44), E(25, 8.0f, 84), E(52, 18.0f, 165));
        }

        static readonly Color Amber = new Color(1f, .60f, .26f);

        static void Bead(Transform parent, string name, Vector3 at, float size, float pixels)
        {
            var l = new Lights(); l.Add(default, new Color(1f, .66f, .32f), size, 11f, 0, -1, 0, pixels); var b = new GameObject(name).AddComponent<EndingShip>(); b.transform.SetParent(parent, false); b.transform.localPosition = at;
            b.Lamps = new[] { (Renderer)Part(b.transform, "Bead", l.Make("Bead" + parent.name, 200), Mat("EndLamps", "Lamps")).GetComponent<Renderer>() };
        }

        /// <summary>A slack line with lamps hung from it. The lamps light the line near them; between two lamps it is lost in the dark.</summary>
        static void Line(Transform parent, string name, string file, float drop, params Vector3[] node)
        {
            var path = new List<Vector3>(); for (int i = 0; i + 1 < node.Length; i++) { float d = Vector3.Distance(node[i], node[i + 1]); int n = Mathf.CeilToInt(d / .13f); for (int k = 0; k < n; k++) { float u = k / (float)n; path.Add(Vector3.Lerp(node[i], node[i + 1], u) + Vector3.down * (4 * u * (1 - u) * Mathf.Min(d * .06f, 1.0f))); } }
            var l = new Lights(); float all = path.Count, next = 1.1f, run = 0; var lamps = new List<int>(); for (int i = 1; i < path.Count; i++) { run += Vector3.Distance(path[i - 1], path[i]); if (run >= next) { lamps.Add(i); next = run + R(1.7f, 2.9f); } }
            int at = 0; for (int i = 0; i < path.Count; i++)
            {
                while (at + 1 < lamps.Count && Mathf.Abs(lamps[at + 1] - i) < Mathf.Abs(lamps[at] - i)) at++; float away = lamps.Count == 0 ? 9 : Mathf.Abs(lamps[at] - i) * .13f;
                l.Add(path[i], Amber, .016f, .10f + 1.5f * Mathf.Exp(-away * 3.2f), i / all, -1, 0, .55f);
            }
            foreach (int i in lamps) { bool big = R() < .22f; float d = drop * R(.7f, 1.4f); for (float y = .06f; y < d; y += .05f) l.Add(path[i] + Vector3.down * y, Amber, .014f, .9f, i / all, -1, 0, .5f); l.Add(path[i] + Vector3.down * d, Color.Lerp(Amber, Warm, R(0, .4f)), big ? .15f : .10f, big ? 7.5f : 5f, i / all, -1, R(), big ? 2.1f : 1.6f); }
            var s = new GameObject(name).AddComponent<EndingShip>(); s.transform.SetParent(parent, false); s.Lamps = new[] { (Renderer)Part(s.transform, "Beads", l.Make(file, 200), Mat("EndLamps", "Lamps")).GetComponent<Renderer>() };
        }

        // ---- Judas ---------------------------------------------------------

        static void Judas(Stand s)
        {
            var quad = Had<Mesh>("Quad.asset"); s.Dust(9000, 26, .024f, 1.1f);
            var sky = s.Set("Sky"); EndEarth(EndingId.Judas, sky, new Vector3(330, -190, -880), 105, WoundTowards(new Vector3(.62f, .42f, .66f), new Vector3(.2f, .9f, .1f)), EndingJudas.SunFrom, new Color(1f, .90f, .78f) * 1.6f); Rounded(sky.Find("Earth"), "EndAirJudas", new Color(.42f, .52f, .66f) * .75f); foreach (string n in new[] { "Rubble", "Veil", "Dust" }) sky.Find("Earth").Find(n).gameObject.SetActive(false);
            EndMoon(EndingId.Judas, sky, new Vector3(760, 330, -900), 120, new Vector3(-.5f, .3f, .8f), Vector3.up, .02f);
            // Her stern is the black edge at the bottom of the frame. The eye stands on her aft deck.
            var stern = s.Set("Stern"); Hull(stern, "Vesper", "Vesper", new Vector3(0, .79f, 3.6f), default, 1);
            var f = s.Set("Field"); Hull(f, "LanternHeart", "Heart", EndingJudas.HeartAt, new Vector3(8, 40, -6), .42f); Part(f, "Heart glare", quad, Mat("EndJudasGlare", "Flare", m => { m.CopyPropertiesFromMaterial(Glare("EndHeartGlare", false, .10f)); m.SetFloat("_Over", 8); }), EndingJudas.HeartAt, 7); Part(f, "Heart core", quad, Mat("EndHeartFar", "Flare", m => { m.SetColor("_Color", Color.black); m.SetFloat("_Lamp", 0); m.SetFloat("_Core", .10f); m.SetFloat("_Streak", 0); m.SetFloat("_Back", 0); m.SetFloat("_Over", 8); }), EndingJudas.HeartAt, .6f);
            // No dead Lantern here: unlit against the stars it is a black hoop, and in the emptied sky a pale one. Nothing may hang there.
            GuildFleet(s.Set("Guild"), true, (new Vector3(-3.1f, 1.15f, -5.2f), new Vector3(2, 62, -5), 1.7f), (new Vector3(3.5f, 1.7f, -5.6f), new Vector3(-3, -58, 6), 1.7f), (new Vector3(-1.7f, 2.9f, -8.6f), new Vector3(4, 100, 4), 1.7f), (new Vector3(5.6f, .2f, -9.5f), new Vector3(0, -76, -4), 1.8f), (new Vector3(-6.4f, -.4f, -10.5f), new Vector3(0, 70, 4), 1.8f), (new Vector3(1.6f, -.5f, -11.5f), new Vector3(-4, 118, 7), 1.7f), (new Vector3(-9.5f, 3.2f, -16f), new Vector3(3, 58, 0), 1.8f));
            CinderFleet(s.Set("Cinder"), ("CinderCrow", new Vector3(-2.9f, 1.3f, -5.6f), new Vector3(4, 58, -6), .95f, false), ("CinderMaul", new Vector3(4.0f, 1.2f, -7.2f), new Vector3(-3, -64, 7), .9f, false), ("CinderCrucible", new Vector3(-1.6f, 2.8f, -13.0f), new Vector3(3, 82, -3), 1.25f, false), ("CinderCrow", new Vector3(8.0f, 3.2f, -12f), new Vector3(2, -76, 10), .95f, true), ("CinderCrow", new Vector3(-7.4f, -.6f, -11f), new Vector3(-6, 66, 0), .95f, true), ("CinderMaul", new Vector3(2.6f, -1.2f, -12.5f), new Vector3(0, 70, 5), .9f, true), ("CinderMaul", new Vector3(-9.2f, 4.0f, -18f), new Vector3(0, 60, -8), .95f, true));
            var c = s.Set("Choir"); ChoirFleet(c, 1.0f, new Vector3(-4, 158, 5)); c.GetChild(0).localPosition = new Vector3(-.6f, 1.5f, -8.6f);
        }

        // ---- Checking ------------------------------------------------------

        /// <summary>-films ghost,apex -stills FOLDER [-times 3,12.5 | -each 4] [-facts answered,...] [-portrait|-both] [-size 1200] [-rebuild]: graded, letterboxed frames named film_w_012.500.png.</summary>
        public static void EndingStills()
        {
            ShaderUtil.allowAsyncCompilation = false; var args = Environment.GetCommandLineArgs(); string Arg(string n, string d) { int i = Array.IndexOf(args, n); return i < 0 || i + 1 >= args.Length ? d : args[i + 1]; }
            var films = Arg("-films", "ghost,apex,broker,judas").Split(',').Select(f => (EndingId)Enum.Parse(typeof(EndingId), f, true)).ToArray(); if (args.Contains("-rebuild")) SetupEndings(films);
            string folder = Arg("-stills", "Stills"); Directory.CreateDirectory(folder); int size = int.Parse(Arg("-size", "1200")); QualitySettings.SetQualityLevel(Array.FindIndex(QualitySettings.names, q => q.Contains("Mobile") == args.Contains("-phone")), true);
            var flags = new HashSet<string>(Arg("-facts", "answered,names_read,mesh_guild,mesh_cinder,mesh_choir,betrayed_guild,dark_deck_signals,dark_deck_workshops,dark_deck_reactor,dark_deck_fore_ward").Split(','));
            foreach (var film in films)
            {
                EditorSceneManager.OpenScene(EndingScene(film)); var d = UnityEngine.Object.FindAnyObjectByType<EndingDirector>(); d.Facts = EndingFacts.From(flags.Contains); float step = float.Parse(Arg("-each", "4"), CultureInfo.InvariantCulture);
                var times = args.Contains("-times") ? Arg("-times", "").Split(';').Select(x => x.Split(':')).Where(x => x.Length == 1 || x[0] == film.ToString().ToLowerInvariant()).SelectMany(x => x[x.Length - 1].Split(',')).Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray() : Enumerable.Range(0, Mathf.CeilToInt(d.Length / step)).Select(i => i * step + step * .5f).ToArray();
                var eyes = args.Contains("-eyes") ? Arg("-eyes", "").Split(';') : null;      // a free camera per time: x,y,z,lookx,looky,lookz,fov
                foreach (bool tall in args.Contains("-both") ? new[] { false, true } : new[] { args.Contains("-portrait") })
                {
                    int w = tall ? Mathf.RoundToInt(size * 9 / 19.5f) : size, h = tall ? size : Mathf.RoundToInt(size / 1.6f); var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; var tex = new Texture2D(w, h, TextureFormat.RGB24, false); d.Main.targetTexture = rt; bool cold = true;
                    if (args.Contains("-closing")) { d.Main.targetTexture = null; var shot = EndingBlack.Take(d, w, h, true); File.WriteAllBytes($"{folder}/{film.ToString().ToLowerInvariant()}_{(tall ? "p" : "w")}_closing.png", shot.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(shot); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); continue; }
                    foreach (float t in times)
                    {
                        d.Evaluate(t, w, h); if (eyes != null) { var e = eyes[Array.IndexOf(times, t)].Split(',').Select(q => float.Parse(q, CultureInfo.InvariantCulture)).ToArray(); d.Main.transform.position = new Vector3(e[0], e[1], e[2]); d.Main.transform.LookAt(new Vector3(e[3], e[4], e[5])); d.Main.fieldOfView = e[6]; } for (int i = 0; i < (cold ? 3 : 1); i++) d.Main.Render(); cold = false; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                        var (top, bottom) = ProloguePlayer.Bars((float)w / h); int a = Mathf.RoundToInt(top * h), b = Mathf.RoundToInt(bottom * h); if (a > 0) tex.SetPixels32(0, h - a, w, a, new Color32[w * a]); if (b > 0) tex.SetPixels32(0, 0, w, b, new Color32[w * b]);
                        tex.Apply(); File.WriteAllBytes($"{folder}/{film.ToString().ToLowerInvariant()}_{(tall ? "p" : "w")}_{t.ToString("000.000", CultureInfo.InvariantCulture)}.png", tex.EncodeToPNG());
                    }
                    d.Main.targetTexture = null; RenderTexture.active = null; UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
                }
            }
            Debug.Log("AETHERDRIFT ENDING STILLS OK");
        }

        /// <summary>A Mac player that holds the prologue's door and the four films, for timed runs.</summary>
        public static void BuildEndings()
        {
            string path = "Builds/macOS/Aetherdrift.app"; Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }.Concat(Films.Select(EndingScene)).ToArray(), target = BuildTarget.StandaloneOSX, locationPathName = path, options = BuildOptions.None });
            if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException($"Build {report.summary.result}: {report.summary.totalErrors} errors"); Debug.Log("AETHERDRIFT ENDINGS BUILD OK");
        }
    }
}
