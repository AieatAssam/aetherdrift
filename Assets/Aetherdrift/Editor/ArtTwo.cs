using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aetherdrift.EditorTools
{
    /// <summary>
    /// The models of Chapters 2 to 4: which parts and materials each one has, and how to put it in a scene.
    /// ArtTwo.Place(parent, "CinderMaul") is all a scene builder needs. Models come from Art/make_models.py -- cinder choir ...
    /// </summary>
    static partial class ArtTwo
    {
        const string Base = "Assets/Aetherdrift", Gen = Base + "/Generated";

        /// <summary>When false, meshes and materials live in memory only (the preview uses this).</summary>
        public static bool Persist = true;

        // ---- Materials -----------------------------------------------------

        struct Look { public Color Hull, Trim, Paint, Rim, Glow; public float Scale, Gloss; public string Detail; }

        static Color C(float r, float g, float b) => new Color(r, g, b);

        static readonly Dictionary<string, Look> Looks = new Dictionary<string, Look>
        {
            // The Scavengers' own steel wears red lead. Paint is hazard yellow. The other two are what was left on the wrecks.
            ["CinderHull"] = new Look { Hull = C(.120f, .056f, .036f), Trim = C(.27f, .20f, .13f), Paint = C(.46f, .27f, .075f), Rim = C(.05f, .025f, .01f), Glow = C(15f, 4.1f, .55f), Scale = .55f, Gloss = .82f, Detail = "HullDetail" },
            ["CinderLiner"] = new Look { Hull = C(.30f, .285f, .25f), Trim = C(.26f, .22f, .16f), Paint = C(.055f, .11f, .20f), Rim = C(.05f, .03f, .012f), Glow = C(8f, 4.4f, 1.5f), Scale = .7f, Gloss = .9f, Detail = "HullDetail" },
            ["CinderWarship"] = new Look { Hull = C(.082f, .098f, .078f), Trim = C(.20f, .19f, .17f), Paint = C(.30f, .29f, .25f), Rim = C(.04f, .03f, .014f), Glow = C(10f, 4f, 1f), Scale = .45f, Gloss = .85f, Detail = "HullDetail" },
            ["KilnWreck"] = new Look { Hull = C(.215f, .235f, .245f), Trim = C(.20f, .17f, .13f), Paint = C(.34f, .085f, .040f), Rim = C(.05f, .03f, .012f), Glow = C(16f, 4.6f, .7f), Scale = .5f, Gloss = .85f, Detail = "Liner" },
            // The Outer Wrecks: the same yards' paint after years in the dark. Nothing on them glows.
            ["WreckLiner"] = new Look { Hull = C(.20f, .20f, .19f), Trim = C(.15f, .135f, .115f), Paint = C(.23f, .235f, .235f), Rim = C(.010f, .013f, .018f), Glow = Color.black, Scale = .9f, Gloss = .72f, Detail = "HullDetail" },
            ["WreckHull"] = new Look { Hull = C(.080f, .088f, .086f), Trim = C(.16f, .14f, .115f), Paint = C(.42f, .41f, .37f), Rim = C(.010f, .013f, .018f), Glow = Color.black, Scale = .8f, Gloss = .74f, Detail = "HullDetail" },
            // The Choir: undyed cloth over tarred timber-dark hulls. No glow of any kind.
            ["ChoirHull"] = new Look { Hull = C(.022f, .021f, .022f), Trim = C(.050f, .046f, .040f), Paint = C(.055f, .052f, .046f), Rim = C(.030f, .022f, .012f), Glow = Color.black, Scale = .5f, Gloss = .50f, Detail = "HullDetail" },
            ["ChoirCloth"] = new Look { Hull = C(.060f, .053f, .044f), Trim = C(.080f, .071f, .059f), Paint = C(.070f, .061f, .052f), Rim = C(.045f, .032f, .016f), Glow = Color.black, Scale = 1.6f, Gloss = .42f, Detail = "Cloth" },
            // The Refinery hides in amber gas: two dull earths in hard-edged patches.
            ["RefineryHull"] = new Look { Hull = C(.115f, .066f, .031f), Trim = C(.24f, .17f, .10f), Paint = C(.040f, .030f, .024f), Rim = C(.07f, .035f, .010f), Glow = C(9f, 3.6f, .8f), Scale = .6f, Gloss = .55f, Detail = "HullDetail" },
            // The Quay is the derelict's own stone and bronze, cut finer because it is seen from much further away.
            ["QuayStone"] = new Look { Hull = C(.165f, .175f, .18f), Trim = C(.15f, .23f, .21f), Paint = C(.10f, .10f, .10f), Rim = C(.010f, .012f, .016f), Glow = C(6f, .5f, .2f), Scale = .55f, Gloss = 1f, Detail = "Quay" },
            ["QuayRecord"] = new Look { Hull = C(.180f, .188f, .188f), Trim = C(.15f, .23f, .21f), Paint = C(.10f, .10f, .10f), Rim = C(.010f, .012f, .016f), Glow = Color.black, Scale = .72f, Gloss = .9f, Detail = "Record" },
            ["LanternDead"] = new Look { Hull = C(.115f, .118f, .122f), Trim = C(.21f, .155f, .09f), Paint = C(.22f, .21f, .20f), Rim = C(.008f, .012f, .020f), Glow = Color.black, Scale = .5f, Gloss = .8f, Detail = "HullDetail" },
            ["LanternHeart"] = new Look { Hull = C(.165f, .175f, .18f), Trim = C(.50f, .34f, .16f), Paint = C(.62f, .60f, .55f), Rim = C(.02f, .05f, .09f), Glow = C(6f, 9f, 13f), Scale = 1.4f, Gloss = 1f, Detail = "Quay" },
            // Modules take the Vesper's own coat so that they read as hers.
            ["ModuleHull"] = new Look { Hull = C(.021f, .027f, .035f), Trim = C(.27f, .18f, .105f), Paint = C(.30f, .31f, .31f), Rim = C(.02f, .06f, .08f), Glow = C(5f, 9f, 14f), Scale = .8f, Gloss = 1f, Detail = "HullDetail" },
            ["ModuleBaffle"] = new Look { Hull = C(.0105f, .0115f, .0145f), Trim = C(.07f, .055f, .04f), Paint = C(.03f, .03f, .035f), Rim = C(.012f, .022f, .040f), Glow = Color.black, Scale = 1.1f, Gloss = .62f, Detail = "Cloth" },
            // The Other Ark: the same yard's coat under six years of frost and dust. Paint is the frost here.
            ["ArkDead"] = new Look { Hull = C(.024f, .027f, .031f), Trim = C(.085f, .070f, .055f), Paint = C(.20f, .225f, .25f), Rim = C(.006f, .010f, .016f), Glow = Color.black, Scale = .4f, Gloss = .72f, Detail = "HullDetail" },
        };

        static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();

        public static Material Mat(string name)
        {
            // Not one of ours: ProjectBuilder makes it, once for every chapter.
            if (!Looks.TryGetValue(name, out var k)) return AssetDatabase.LoadAssetAtPath<Material>($"{Gen}/Materials/{name}_{ProjectBuilder.Chapter}.mat") ?? throw new InvalidOperationException($"No material {name} for {ProjectBuilder.Chapter}");
            if (Mats.TryGetValue(name, out var done) && done != null) return done;
            string path = $"{Gen}/Materials/{name}.mat";
            var saved = AssetDatabase.LoadAssetAtPath<Material>(path);
            var m = saved; if (m == null || !Persist) m = new Material(AssetDatabase.LoadAssetAtPath<Shader>($"{Base}/Shaders/RimShip.shadergraph")) { name = name };
            m.SetColor("_HullColor", k.Hull); m.SetColor("_TrimColor", k.Trim); m.SetColor("_PaintColor", k.Paint); m.SetColor("_RimColor", k.Rim); m.SetColor("_GlowColor", k.Glow);
            m.SetFloat("_RimPower", 4.5f); m.SetFloat("_DetailScale", k.Scale); m.SetFloat("_Gloss", k.Gloss);
            m.SetTexture("_Micro", Tex("HullMicro")); m.SetTexture("_DetailNormal", Tex(k.Detail + "Normal")); m.SetTexture("_DetailMask", Tex(k.Detail + "Mask"));
            if (Persist) { if (saved == null) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m); }
            return Mats[name] = m;
        }

        static Texture2D Tex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Base}/Textures/{name}.png");

        /// <summary>Import settings for the textures this file adds. Same rules as ProjectBuilder.ImportTextures.</summary>
        public static void ImportTextures()
        {
            foreach (var name in new[] { "QuayNormal", "QuayMask", "RecordNormal", "RecordMask", "ClothNormal", "ClothMask", "LinerNormal", "LinerMask" })
            {
                string path = $"{Base}/Textures/{name}.png"; if (!File.Exists(path)) continue;
                AssetDatabase.ImportAsset(path);
                var im = (TextureImporter)AssetImporter.GetAtPath(path);
                if (!im.sRGBTexture && im.anisoLevel == 8 && im.GetPlatformTextureSettings("iPhone").overridden) continue;
                im.sRGBTexture = false; im.mipmapEnabled = true; im.wrapMode = TextureWrapMode.Repeat;
                im.anisoLevel = 8; im.filterMode = FilterMode.Trilinear; im.textureCompression = TextureImporterCompression.CompressedHQ;
                im.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "iPhone", overridden = true, maxTextureSize = 2048, format = TextureImporterFormat.ASTC_5x5 });
                im.SaveAndReimport();
            }
        }

        // ---- Models --------------------------------------------------------

        /// <summary>Model name to (file, material) for every part. A file called X has a light version X_Lite.</summary>
        public static readonly Dictionary<string, (string file, string mat)[]> Parts = new Dictionary<string, (string, string)[]>
        {
            ["CinderMaul"] = new[] { ("CinderMaul", "CinderHull"), ("CinderMaul_b", "CinderLiner"), ("CinderMaul_c", "CinderWarship") },
            ["CinderCrow"] = new[] { ("CinderCrow", "CinderHull"), ("CinderCrow_b", "CinderLiner"), ("CinderCrow_c", "CinderWarship") },
            ["CinderCrucible"] = new[] { ("CinderCrucible", "CinderHull"), ("CinderCrucible_b", "CinderLiner") },
            ["ChoirTaper"] = new[] { ("ChoirTaper", "ChoirHull"), ("ChoirTaper_b", "ChoirCloth") },
            ["ChoirVeil"] = new[] { ("ChoirVeil", "ChoirHull"), ("ChoirVeil_b", "ChoirCloth") },
            ["ChoirReed"] = new[] { ("ChoirReed", "ChoirHull"), ("ChoirReed_b", "ChoirCloth") },
            ["ChoirRopes"] = new[] { ("ChoirRopes", "ChoirCloth") },
            ["Kiln"] = new[] { ("Kiln", "CinderHull"), ("Kiln_c", "KilnWreck") },
            ["RefineryBody"] = new[] { ("Refinery", "RefineryHull") },
            ["RefineryBanked"] = new[] { ("Refinery_b", "RefineryHull") },
            ["RefineryRunning"] = new[] { ("Refinery_r", "RefineryHull") },
            ["QuayBerths"] = new[] { ("QuayBerths", "QuayStone"), ("QuayBerths_w", "QuayRecord") },
            ["QuayBroken"] = new[] { ("QuayBroken", "QuayStone"), ("QuayBroken_w", "QuayRecord") },
            ["QuayEnd"] = new[] { ("QuayEnd", "QuayStone"), ("QuayEnd_w", "QuayRecord") },
            ["QuayRecordHall"] = new[] { ("QuayRecordHall", "QuayStone"), ("QuayRecordHall_w", "QuayRecord") },
            ["LanternBroken"] = new[] { ("LanternBroken", "LanternHull") },
            ["LanternDeadHalf"] = new[] { ("LanternBroken_d", "LanternDead") },
            ["LanternHeart"] = new[] { ("LanternHeart", "LanternHeart") },
            ["ModuleGhost"] = new[] { ("ModuleGhost", "ModuleHull"), ("ModuleGhost_b", "ModuleBaffle") },
            ["ModuleApex"] = new[] { ("ModuleApex", "ModuleHull") },
            ["ModuleBroker"] = new[] { ("ModuleBroker", "ModuleHull") },
            ["ModuleJudas"] = new[] { ("ModuleJudas", "ModuleHull") },
            ["Gantry"] = new[] { ("Gantry", "QuayStone"), ("Gantry_w", "QuayRecord") },
            ["Slips"] = new[] { ("Slips", "QuayStone"), ("Slips_w", "QuayRecord") },
            ["WreckLiner"] = new[] { ("WreckLiner", "WreckHull"), ("WreckLiner_b", "WreckLiner") },
            ["WreckBow"] = new[] { ("WreckBow", "WreckHull") },
            ["WreckEngine"] = new[] { ("WreckEngine", "WreckHull") },
            ["OtherArk"] = new[] { ("OtherArk", "ArkDead") },
        };

        static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();

        public static Mesh MeshOf(string file, out List<ArtTools.Socket> sockets)
        {
            var m = ArtTools.Model(file, out sockets);
            if (!Persist) return Meshes.TryGetValue(file, out var mem) && mem != null ? mem : Meshes[file] = m;
            string path = $"{Gen}/Meshes/{file}.asset";
            if (Meshes.TryGetValue(path, out var done) && done != null) return done;
            var had = AssetDatabase.LoadAssetAtPath<Mesh>(path);                       // rebuilt in place, so scenes already saved keep their meshes
            if (had == null) { AssetDatabase.CreateAsset(m, path); return Meshes[path] = m; }
            EditorUtility.CopySerialized(m, had); had.name = file; EditorUtility.SetDirty(had); return Meshes[path] = had;
        }

        static Renderer Skin(Transform parent, string name, Mesh mesh, Material mat, ShadowCastingMode cast)
        {
            var g = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(parent, false);
            g.GetComponent<MeshFilter>().sharedMesh = mesh; var r = g.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat; r.shadowCastingMode = cast; r.receiveShadows = cast != ShadowCastingMode.ShadowsOnly; return r;
        }

        /// <summary>
        /// Puts a model in the scene: full detail near, the light mesh far away and always on phones, shadows from the light mesh.
        /// Lamps come from sockets: nav (bead), engine (plume), furnace and heart (point light). lights = false leaves it dark.
        /// </summary>
        public static GameObject Place(Transform parent, string name, bool lights = true, float farAt = .10f, float cull = .003f)
        {
            var root = new GameObject(name); root.transform.SetParent(parent, false);
            var near = new List<Renderer>(); var far = new List<Renderer>(); var sockets = new List<ArtTools.Socket>();
            foreach (var (file, mat) in Parts[name])
            {
                var m = Mat(mat); near.Add(Skin(root.transform, file, MeshOf(file, out var s), m, ShadowCastingMode.Off)); sockets.AddRange(s);
                var lite = MeshOf(file + "_Lite", out _);
                near.Add(Skin(root.transform, file + " shadow", lite, m, ShadowCastingMode.ShadowsOnly)); far.Add(Skin(root.transform, file + " light", lite, m, ShadowCastingMode.On));
            }
            var lod = root.AddComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(farAt, near.ToArray()), new LOD(cull, far.ToArray()) }); lod.RecalculateBounds();
            if (lights) foreach (var s in sockets) Lamp(root.transform, s);
            return root;
        }

        static void Lamp(Transform parent, ArtTools.Socket s)
        {
            if (s.Kind == "nav")
            {
                var bead = Skin(parent, "Nav light", Resources.GetBuiltinResource<Mesh>("Sphere.fbx"), Mat("NavAmber"), ShadowCastingMode.Off).transform;
                bead.localPosition = s.At; bead.localScale = Vector3.one * s.Size; return;
            }
            if (s.Kind == "engine")
            {
                var axis = new GameObject("Engine").transform; axis.SetParent(parent, false); axis.localPosition = s.At; axis.localRotation = Quaternion.LookRotation(Vector3.back);
                var card = Skin(axis, "Plume", PlumeCard(), Mat("EnginePlume"), ShadowCastingMode.Off); card.transform.localScale = new Vector3(s.Size * 3.4f, s.Size * 9f, 1); card.transform.localPosition = new Vector3(0, 0, s.Size * -1.35f); card.gameObject.AddComponent<FaceCamera>().KeepForwardAxis = true; return;
            }
            if (s.Kind != "furnace" && s.Kind != "heart") return;
            var l = new GameObject(s.Kind == "heart" ? "Heart light" : "Furnace light").AddComponent<Light>(); l.transform.SetParent(parent, false); l.transform.localPosition = s.At;
            l.type = LightType.Point; l.shadows = LightShadows.None; l.range = s.Size * 3.2f;
            l.color = s.Kind == "heart" ? new Color(.62f, .82f, 1f) : new Color(1f, .43f, .12f); l.intensity = (s.Kind == "heart" ? 1.6f : 3.2f) * s.Size * s.Size;
        }

        static Mesh plume;
        static Mesh PlumeCard()
        {
            var saved = AssetDatabase.FindAssets("t:Mesh Plume", new[] { Gen + "/Meshes" }).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Mesh>).FirstOrDefault();
            if (saved != null) return saved; if (plume != null) return plume;
            plume = new Mesh { name = "PlumeCard2" }; plume.vertices = new[] { new Vector3(-.5f, 0), new Vector3(.5f, 0), new Vector3(.5f, 0, 1), new Vector3(-.5f, 0, 1) };
            plume.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }; plume.triangles = new[] { 0, 1, 2, 0, 2, 3 }; plume.RecalculateNormals(); return plume;
        }

        // ---- Arrangements --------------------------------------------------

        /// <summary>The Still: eleven hulls and the ropes between them. The layout is stored in the ropes model.</summary>
        public static GameObject PlaceStill(Transform parent)
        {
            var root = new GameObject("The Still"); root.transform.SetParent(parent, false);
            Place(root.transform, "ChoirRopes", false);
            ArtTools.Model("ChoirRopes", out var hulls);
            foreach (var h in hulls)
            {
                var f = h.Kind.Split(':'); if (f.Length < 4) continue;                    // variant : yaw : pitch : roll
                var go = Place(root.transform, new[] { "ChoirTaper", "ChoirVeil", "ChoirReed" }[int.Parse(f[0])], false);
                go.transform.localPosition = h.At; go.transform.localScale = Vector3.one * h.Size; go.transform.localRotation = Quaternion.Euler(int.Parse(f[2]), int.Parse(f[1]), int.Parse(f[3]));
            }
            return root;
        }

        /// <summary>Quay geometry: every segment is an arc of this many degrees about its own origin, which is the ring's centre.</summary>
        public const float QuayRadius = 48f, QuayStep = 10f;

        /// <summary>Lays quay segments end to end. Spaces in the list leave gaps. The first one starts at startDegrees.</summary>
        public static GameObject PlaceQuay(Transform parent, float startDegrees, params string[] segments)
        {
            var root = new GameObject("The Long Quay"); root.transform.SetParent(parent, false);
            for (int i = 0; i < segments.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(segments[i])) continue;
                bool flip = segments[i][0] == '-';                                          // "-QuayEnd" closes the other end of an arc
                var go = Place(root.transform, segments[i].TrimStart('-'), false, .22f, .002f);
                go.transform.localRotation = Quaternion.Euler(0, -(startDegrees + i * QuayStep), 0);
                if (flip) go.transform.localScale = new Vector3(1, 1, -1);                  // mirrored, not turned: she has an up side
            }
            return root;
        }

        /// <summary>
        /// Stands "Gantry" or "Slips" in a gap two empty segments wide, facing the harbour. quay is what PlaceQuay returned, startDegrees the same number,
        /// firstEmpty the index of the first of the two empty strings in its list.
        /// </summary>
        public static GameObject PlaceInGap(Transform quay, float startDegrees, int firstEmpty, string name)
        {
            float a = (startDegrees + (firstEmpty + .5f) * QuayStep) * Mathf.Deg2Rad; var go = Place(quay, name, false, .22f, .002f); var face = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            go.transform.localPosition = face * GapRadius; go.transform.localRotation = Quaternion.LookRotation(face); return go;
        }
        public const float GapRadius = 47f;

        /// <summary>Hangs a centrepiece on a Vesper. vesperModel is the transform her mesh sits under; no offset is needed.</summary>
        public static GameObject PlaceModule(Transform vesperModel, string module) => Place(vesperModel, module);
    }
}
