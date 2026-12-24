using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    /// Regenerates the slice's data assets, materials and scene from code, and makes player builds.
    /// Rebuilding overwrites the generated scene, so hand edits belong in the source here.
    /// </summary>
    public static partial class ProjectBuilder
    {
        const string Base = "Assets/Aetherdrift";
        const string Gen = Base + "/Generated";
        static string ScenePath => $"{Base}/Scenes/{look.Scene}.unity";

        [MenuItem("Aetherdrift/Rebuild Slice")]
        public static void Setup()
        {
            foreach (var dir in new[] { Gen, Gen + "/Materials", Gen + "/Meshes", Base + "/Scenes" })
                Directory.CreateDirectory(dir);
            AssetDatabase.DeleteAsset(Gen + "/Data");
            AssetDatabase.Refresh();
            Saved.Clear();
            ShaderUtil.allowAsyncCompilation = false;
            ConfigureProject();
            ConfigurePipeline();
            var scenes = new List<EditorBuildSettingsScene>();
            foreach (var l in Look.All)
            {
                if (!File.Exists($"{Gen}/Sky_{l.Name}_front.exr")) { Debug.LogWarning("No sky yet for " + l.Name); continue; }
                look = l; BuildScene(NodesOf(look.Name));
                scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            }
            look = Look.All[0];
            if (!Environment.GetCommandLineArgs().Contains("-nointro")) CinematicBuilder.Setup();
            scenes.Insert(0, new EditorBuildSettingsScene(CinematicBuilder.ScenePath, true));
            if (!Environment.GetCommandLineArgs().Contains("-nointro")) CinematicBuilder.SetupEndings();
            foreach (var film in new[] { EndingId.Ghost, EndingId.Apex, EndingId.Broker, EndingId.Judas }) scenes.Add(new EditorBuildSettingsScene(CinematicBuilder.EndingScene(film), true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("AETHERDRIFT SETUP OK");
        }

        // ---- Project -------------------------------------------------------

        static void ConfigureProject()
        {
            PlayerSettings.productName = "The Quiet Dark";
            PlayerSettings.companyName = "AieatAssam";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "net.aieat.thequietdark");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "net.aieat.thequietdark");
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneOSX, new[] { GraphicsDeviceType.Metal });
            PlayerSettings.SetGraphicsAPIs(BuildTarget.iOS, new[] { GraphicsDeviceType.Metal });
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 800;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;

            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            SetIfPresent(settings, "appleEnableProMotion", p => p.boolValue = true);
            SetIfPresent(settings, "activeInputHandler", p => p.intValue = 1);
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetIfPresent(SerializedObject o, string name, Action<SerializedProperty> set)
        {
            var p = o.FindProperty(name);
            if (p == null) Debug.LogWarning($"Project setting '{name}' not found.");
            else set(p);
        }

        static void ConfigurePipeline()
        {
            var assets = new HashSet<UniversalRenderPipelineAsset>();
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset def) assets.Add(def);
            for (int i = 0; i < QualitySettings.names.Length; i++)
                if (QualitySettings.GetRenderPipelineAssetAt(i) is UniversalRenderPipelineAsset a) assets.Add(a);
            if (assets.Count == 0) throw new InvalidOperationException("No URP asset is assigned.");
            foreach (var a in assets)
            {
                a.supportsHDR = true;
                a.supportsCameraDepthTexture = true;
                a.supportsCameraOpaqueTexture = false;
                a.msaaSampleCount = 4;
                a.renderScale = 1f;
                a.shadowDistance = 60f;
                a.shadowCascadeCount = 2;
                bool phone = a.name.Contains("Mobile");
                var so = new SerializedObject(a);
                SetIfPresent(so, "m_MainLightShadowsSupported", p => p.boolValue = true);
                SetIfPresent(so, "m_MainLightShadowmapResolution", p => p.intValue = phone ? 2048 : 4096);
                SetIfPresent(so, "m_SoftShadowsSupported", p => p.boolValue = true);
                SetIfPresent(so, "m_AdditionalLightsRenderingMode", p => p.intValue = (int)LightRenderingMode.PerPixel);
                SetIfPresent(so, "m_HDRColorBufferPrecision", p => p.intValue = phone ? 0 : 1);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(a);
            }
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.vSyncCount = 1;
                QualitySettings.lodBias = 2f;
                QualitySettings.maximumLODLevel = QualitySettings.names[i].Contains("Mobile") ? 1 : 0;
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
            }
        }

        // ---- Data ----------------------------------------------------------

        /// <summary>Every place any chapter with this look has, once each. The four last chapters share one scene.</summary>
        static List<SectorNodeDef> NodesOf(string name) =>
            StoryContent.Chapters().Where(c => c.Look == name).SelectMany(c => c.Nodes).GroupBy(n => n.Id).Select(g => g.First()).ToList();

        // ---- Look ----------------------------------------------------------

        /// <summary>The chapter being built. Materials carry its name, so no chapter can repaint another.</summary>
        static Look look = Look.All[0];
        internal static string Chapter => look.Name;

        static Material Mat(string name, Shader shader, Action<Material> fill = null)
        {
            if (shader == null) throw new InvalidOperationException("Missing shader for " + name);
            string path = $"{Gen}/Materials/{name}_{look.Name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            fill?.Invoke(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Shader Graph(string name)
        {
            var s = AssetDatabase.LoadAssetAtPath<Shader>($"{Base}/Shaders/{name}.shadergraph");
            if (s == null || ShaderUtil.ShaderHasError(s)) throw new InvalidOperationException("Shader Graph failed to compile: " + name);
            return s;
        }

        static readonly Dictionary<string, Mesh> Saved = new Dictionary<string, Mesh>();

        static Mesh Save(Mesh mesh)
        {
            string path = $"{Gen}/Meshes/{mesh.name}.asset";
            if (Saved.TryGetValue(path, out var done)) return done;     // one asset per name per rebuild
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return Saved[path] = mesh;
        }

        static Texture2D Tex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Base}/Textures/{name}.png");

        static void ImportTextures()
        {
            foreach (var name in new[] { "HullDetailNormal", "HullDetailMask", "HullMicro", "ShellNormal", "ShellMask", "RockNormal", "RockMask", "Wisps", "GasGiant" })
            {
                var im = (TextureImporter)AssetImporter.GetAtPath($"{Base}/Textures/{name}.png");
                im.sRGBTexture = false; im.mipmapEnabled = true; im.maxTextureSize = 4096; im.wrapMode = TextureWrapMode.Repeat;
                im.anisoLevel = 8; im.filterMode = FilterMode.Trilinear; im.textureCompression = TextureImporterCompression.CompressedHQ;
                if (name != "Wisps") im.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "iPhone", overridden = true, maxTextureSize = 2048, format = TextureImporterFormat.ASTC_5x5 });
                im.SaveAndReimport();
            }
        }

        /// <summary>Colours: hull coating, trim metal, marking paint. detail picks the texture set: Hull plating, Shell (Lamplighter ceramic) or Rock.</summary>
        static Material Hull(string name, Color hull, Color trim, Color paint, Color rim, Color glow, float scale, float gloss = 1f, string detail = "HullDetail") => Mat(name, Graph("RimShip"), m =>
        {
            m.SetColor("_TrimColor", trim); m.SetColor("_PaintColor", paint); m.SetTexture("_Micro", Tex("HullMicro"));
            m.SetColor("_HullColor", hull); m.SetColor("_RimColor", rim); m.SetColor("_GlowColor", glow);
            m.SetFloat("_RimPower", 4.5f); m.SetFloat("_DetailScale", scale); m.SetFloat("_Gloss", gloss);
            m.SetTexture("_DetailNormal", Tex(detail + "Normal")); m.SetTexture("_DetailMask", Tex(detail + "Mask"));
        });

        static Material Glow(string name, Color color) => Mat(name, Shader.Find("Universal Render Pipeline/Unlit"), m => m.SetColor("_BaseColor", color));

        static Texture2D SoftDot()
        {
            string path = Gen + "/Materials/SoftDot.png";
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float r = Vector2.Distance(new Vector2(x + .5f, y + .5f), Vector2.one * n * .5f) / (n * .5f);
                float a = Mathf.Pow(Mathf.Clamp01(1 - r), 2f);
                t.SetPixel(x, y, new Color(1, 1, 1, a));
            }
            File.WriteAllBytes(path, t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material Particle(string name, Texture2D tex, Color color) => Mat(name, Shader.Find("Universal Render Pipeline/Particles/Unlit"), m =>
        {
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 2);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.One);
            m.SetFloat("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", color);
        });

        // ---- Scene ---------------------------------------------------------

        static GameObject Part(Transform parent, string name, Mesh mesh, Material mat, Vector3 at = default, Vector3 euler = default, float scale = 1f, bool lit = false)
        {
            var g = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            g.transform.SetParent(parent, false);
            g.transform.localPosition = at; g.transform.localEulerAngles = euler; g.transform.localScale = Vector3.one * scale;
            g.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat; r.shadowCastingMode = lit ? ShadowCastingMode.On : ShadowCastingMode.Off; r.receiveShadows = lit;
            return g;
        }

        static void Set(UnityEngine.Object target, params (string name, object value)[] fields)
        {
            var o = new SerializedObject(target);
            foreach (var (name, value) in fields)
            {
                var p = o.FindProperty(name) ?? throw new MissingFieldException(target.GetType().Name, name);
                switch (value)
                {
                    case UnityEngine.Object u: p.objectReferenceValue = u; break;
                    case string s: p.stringValue = s; break;
                    case float f: p.floatValue = f; break;
                    case Vector3 at: p.vector3Value = at; break;
                    case Renderer[] list:
                        p.arraySize = list.Length;
                        for (int i = 0; i < list.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
                        break;
                    default: throw new ArgumentException(name);
                }
            }
            o.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Direction to the star. The sky is baked around it, so rebake after changing it.</summary>
        static Vector3 Sun => look.ToSun;

        /// <summary>Takes in the skies rendered by Art/Sky/bake.sh. Run that first.</summary>
        [MenuItem("Aetherdrift/Import Skies")]
        public static void BakeSky()
        {
            foreach (var l in Look.All)
                if (File.Exists($"{Gen}/Sky_{l.Name}_front.exr")) ArtTools.BakeSky(Gen, l.Name, l.ToSun, l.SunTint);
        }

        /// <summary>Full detail up close; the light version at a distance, and always on phones (see ConfigurePipeline).</summary>
        static List<ArtTools.Socket> Ship(Transform parent, string name, Material mat)
        {
            var full = Part(parent, "Plating", Save(ArtTools.Model(name, out var sockets)), mat, lit: true);
            if (name == "Vesper")
            {
                // Her shadow comes from the light mesh: same outline, a quarter of the triangles in every cascade.
                full.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                Part(parent, "Plating shadow", Save(ArtTools.Model(name + "_Lite", out _)), mat, lit: true).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            }
            if (name != "Whisper") return sockets;     // the ships you see up close keep every plate, on phones too
            var lite = Part(parent, "Plating light", Save(ArtTools.Model(name + "_Lite", out _)), mat, lit: true);
            var lod = parent.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(.16f, new[] { full.GetComponent<Renderer>() }), new LOD(.004f, new[] { lite.GetComponent<Renderer>() }) });
            lod.RecalculateBounds();
            return sockets;
        }

        static void Socketed(Transform parent, List<ArtTools.Socket> sockets, Material nav, Material plume)
        {
            var sphere = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            foreach (var s in sockets)
            {
                if (s.Kind == "nav") { Part(parent, "Nav light", sphere, nav, s.At, scale: s.Size * 5f); continue; }
                var axis = new GameObject("Engine").transform;
                axis.SetParent(parent, false); axis.localPosition = s.At; axis.localRotation = Quaternion.LookRotation(Vector3.back);
                var card = Part(axis, "Plume", Save(PlumeCard()), plume, new Vector3(0, 0, s.Size * -1.35f));
                card.transform.localScale = new Vector3(s.Size * 3.4f, s.Size * 9f, 1);
                card.AddComponent<FaceCamera>().KeepForwardAxis = true;
            }
        }

        static void BuildScene(List<SectorNodeDef> nodes)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ImportTextures();
            var random = new System.Random(5);
            float Range(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());

            RenderSettings.skybox = Mat("Sky", Shader.Find("Skybox/6 Sided"), m =>
            {
                foreach (var side in ArtTools.SkySides)
                {
                    var face = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Gen}/Sky_{look.Name}_{side}.exr");
                    if (face == null) throw new InvalidOperationException("Run Art/Sky/bake.sh, then Aetherdrift/Import Skies.");
                    m.SetTexture("_" + char.ToUpperInvariant(side[0]) + side.Substring(1) + "Tex", face);
                }
                m.SetFloat("_Exposure", look.SkyLevel); m.SetColor("_Tint", new Color(.5f, .5f, .5f));
            });
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = look.AmbientSky;
            RenderSettings.ambientEquatorColor = look.AmbientEquator;
            RenderSettings.ambientGroundColor = look.AmbientGround;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = AssetDatabase.LoadAssetAtPath<Cubemap>(Gen + "/SkyReflection_" + look.Name + ".cubemap");
            RenderSettings.reflectionIntensity = look.Reflections;
            RenderSettings.fog = false;

            var rim = look.Rim;
            var hullMat = Hull("VesperHull", new Color(.0085f, .0105f, .0135f), new Color(.20f, .145f, .095f), new Color(.24f, .25f, .25f), rim, new Color(11f, 4.6f, 1.2f), .4f);
            var deadMat = Hull("DerelictHull", new Color(.076f, .083f, .087f), new Color(.15f, .23f, .21f), new Color(.10f, .10f, .10f), new Color(.05f, .07f, .05f), new Color(6f, .5f, .2f), .45f, 1f, "Shell");
            var guildMat = Hull("GuildHull", new Color(.040f, .042f, .058f), new Color(.24f, .21f, .17f), new Color(.105f, .088f, .150f), new Color(.05f, .07f, .16f), new Color(9f, 4.2f, 1.3f), .52f);
            var rockMat = Hull("Rock", new Color(.115f, .098f, .085f), Color.black, Color.black, new Color(.02f, .06f, .05f), Color.black, .5f, 1f, "Rock");
            // Used by the intro and by Chapter 1, not by this scene.
            Hull("LanternHull", new Color(.26f, .27f, .28f), new Color(.52f, .38f, .20f), new Color(.62f, .60f, .55f), new Color(.02f, .05f, .09f), new Color(7f, 8.5f, 11f), .5f);
            var boatMat = Hull("MargueriteHull", new Color(.165f, .160f, .145f), new Color(.20f, .19f, .18f), new Color(.36f, .115f, .03f), new Color(.02f, .10f, .08f), new Color(9f, 5f, 1.8f), .8f);
            var amber = Mat("NavAmber", Graph("Lamp"), m => m.SetColor("_Tint", new Color(7f, 2.0f, .34f)));
            var beacon = Mat("DerelictBeacon", Graph("Lamp"), m => m.SetColor("_Tint", new Color(8f, .42f, .16f)));
            var select = Glow("Selection", new Color(1.5f, .95f, .38f));
            var plume = Mat("EnginePlume", Graph("Plume"), m => { m.SetColor("_Tint", new Color(.10f, .72f, .85f)); m.SetFloat("_Seed", 3); });
            var dot = SoftDot();
            var sphere = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            var quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");

            // Game root
            var rootGo = new GameObject("Game");
            Set(rootGo.AddComponent<GameRoot>(), ("look", look.Name));

            // Camera
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = Color.black;
            cam.fieldOfView = OrbitCamera.FieldOfView; cam.nearClipPlane = .3f; cam.farClipPlane = 1000; cam.allowHDR = true;
            var extra = cam.GetUniversalAdditionalCameraData();
            extra.renderPostProcessing = true; extra.requiresDepthTexture = true; extra.dithering = true; extra.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            camGo.AddComponent<OrbitCamera>();

            // Light: one hard star, and a faint emerald bounce so the shadow side keeps its shape.
            var key = new GameObject("Star light").AddComponent<Light>();
            key.type = LightType.Directional; key.color = look.Key; key.intensity = look.KeyPower;
            key.shadows = LightShadows.Soft; key.shadowStrength = 1f; key.shadowBias = .4f; key.shadowNormalBias = .25f;
            // Swung wide of the visible star: the same mood, but it rakes across the plating.
            key.transform.rotation = Quaternion.LookRotation(-look.ToKey);
            RenderSettings.sun = key;
            var bounce = new GameObject("Nebula bounce").AddComponent<Light>();
            bounce.type = LightType.Directional; bounce.color = look.Bounce; bounce.intensity = look.BouncePower; bounce.shadows = LightShadows.None;
            bounce.transform.rotation = Quaternion.LookRotation(-look.BounceFrom);
            var back = new GameObject("Light from beyond").AddComponent<Light>();
            back.type = LightType.Directional; back.color = look.Back; back.intensity = look.BackPower; back.shadows = LightShadows.None; back.transform.rotation = Quaternion.LookRotation(-look.BackFrom);

            // Sky
            var sky = new GameObject("Sky").transform;
            Part(sky, "Stars", AssetDatabase.LoadAssetAtPath<Mesh>(Gen + "/Stars_" + look.Name + ".asset"), Mat("Stars", Graph("Star"), m => m.renderQueue = 2990), scale: 1.5f);     // beyond every moon and planet
            var flare = Part(sky, "Star glare", quad, Mat("StarGlare", Graph("Flare"), m => { m.SetColor("_Tint", look.Flare); m.renderQueue = 2991; }), Sun * 420f, scale: look.FlareSize);
            flare.AddComponent<FaceCamera>();
            Backdrop(sky);

            // Wisps
            var nebula = new GameObject("Nebula");
            var wisps = new List<NebulaLayers.Wisp>();
            Material Gas(string name, Color a, Color b, float density) => Mat(name, Graph("Nebula"), m =>
            {
                m.SetColor("_TintA", a); m.SetColor("_TintB", b); m.SetFloat("_Density", density); m.SetFloat("_FadeDistance", 5f);
                m.SetTexture("_Wisps", Tex("Wisps"));
            });
            var gas = look.Gas.Select((g, i) => Gas("Gas" + i, g.dark, g.bright, g.density)).ToArray();
            var pocketGas = Gas("GasPocket", look.Pocket.dark, look.Pocket.bright, look.Pocket.density);
            var dustGas = Gas("GasDust", new Color(.004f, .005f, .006f), new Color(.020f, .016f, .014f), .85f);
            void Wisp(Material m, Vector3 at, float size, float bright)
            {
                var g = Part(nebula.transform, "Wisp", quad, m, at, scale: size);
                wisps.Add(new NebulaLayers.Wisp { View = g.GetComponent<Renderer>(), Offset = new Vector4(Range(0, 1), Range(0, 1), Range(0, 6.28f), bright) });
            }
            for (int shell = 0; shell < 4; shell++) for (int i = 0; i < look.GasPerShell; i++)
            {
                float a = (i + Range(-.3f, .3f)) / look.GasPerShell * Mathf.PI * 2 + shell, r = new[] { 24f, 40f, 62f, 92f }[shell];
                Wisp(i % 4 == 3 ? dustGas : gas[random.Next(gas.Length)], new Vector3(Mathf.Cos(a) * r, Range(-.34f, .30f) * r, Mathf.Sin(a) * r), r * Range(.7f, 1.15f), Range(.6f, 1.1f));
            }

            // Vesper
            var vesper = new GameObject("Vesper");
            vesper.transform.rotation = Quaternion.Euler(0, 128, 0);
            var hull = new GameObject("Hull").transform; hull.SetParent(vesper.transform, false);
            var model = new GameObject("Model").transform; model.SetParent(hull, false); model.localScale = Vector3.one * .66f; model.localPosition = new Vector3(0, -.3f, -.5f);
            var sockets = Ship(model, "Vesper", hullMat);
            Socketed(model, sockets, amber, plume);
            Set(vesper.AddComponent<VesperView>(), ("hull", hull));
            Set(vesper.AddComponent<VesperLights>(), ("model", model), ("fill", look.HullFill));
            // Six rows of lamps along her flanks. Chapter 4 puts them out one deck at a time.
            if (look.Name == "harbour")
            {
                var decks = new[] { "deck_signals", "deck_fore_ward", "deck_chapel", "deck_workshops", "deck_aft_ward", "deck_reactor" };
                for (int d = 0; d < decks.Length; d++)
                {
                    var row = Holder(model, "Deck_" + decks[d]);
                    for (int i = 0; i < 2; i++) foreach (int side in new[] { -1, 1 })
                    {
                        if (i == 1 && (d + (side > 0 ? 1 : 0)) % 3 != 0) continue;      // a lamp a deck, now and then two: a working ship, not a string of lights
                        float z = 4.4f - d * 1.55f - i * .5f - ((d * 37 + side * 11 + 40) % 9) * .07f; Part(row, "Deck lamp", sphere, amber, new Vector3(side * Mathf.Lerp(1.02f, .42f, Mathf.InverseLerp(-1f, 5f, z)), .30f, z), scale: .085f);
                    }
                }
            }

            // Built-in shapes carry no vertex colours, which the hull shader needs, so they get a plain dark metal.
            var plain = Mat("PlainMetal", Shader.Find("Universal Render Pipeline/Lit"), m => { m.SetColor("_BaseColor", new Color(.17f, .18f, .19f)); m.SetFloat("_Metallic", .5f); m.SetFloat("_Smoothness", .35f); });
            void GasCloud(Vector3 at, Vector3 spread, int count, float bright)
            {
                for (int i = 0; i < count; i++) Wisp(pocketGas, at + new Vector3(Range(-1, 1) * spread.x, Range(-1, 1) * spread.y, Range(-1, 1) * spread.z), Range(5f, 9.5f), Range(.5f, 1.1f) * bright);
            }
            ArtTwo.ImportTextures();
            var sites = Sites(guildMat, boatMat, hullMat, amber, plume, GasCloud);
            foreach (var s in sites)
            {
                var go = new GameObject(s.Name); go.transform.position = s.At;
                var body = Holder(go.transform, "Body"); s.Build(body);
                go.AddComponent<SphereCollider>().radius = s.Reach * .8f;
                var ring = Part(go.transform, "Selection", Save(Torus(1f, .0022f)), select, s.LookAt, scale: s.Reach);
                var view = go.AddComponent<NodeView>();
                Set(view, ("nodeId", s.Id), ("spinSpeed", s.Spin), ("selectionRing", ring.GetComponent<Renderer>()), ("anchor", s.Anchor), ("lookAt", s.LookAt), ("viewDistance", s.View));
                if (s.Spin != 0) Set(view, ("spin", body));
                if (s.Post == null) continue;
                var post = Holder(go.transform, "Listening post", s.Post.Value, new Vector3(6, 40, -4), .8f);
                Socketed(post, Ship(post, "Post", hullMat), amber, plume); post.gameObject.SetActive(false); Set(view, ("post", post.gameObject));
            }
            Fixtures(model, amber);
            if (sites.Count == 0) foreach (var n in nodes)
            {
                var go = new GameObject(n.DisplayName);
                go.transform.position = GameRoot.ToWorld(n.Position);
                var body = new GameObject("Body").transform; body.SetParent(go.transform, false);
                float spin = .5f, reach = 3f; var centre = Vector3.zero; var anchor = n.Type == SectorType.NebulaPocket ? Vector3.zero : n.Type == SectorType.Derelict ? new Vector3(-1.5f, -1.6f, -7f) : new Vector3(2f, -2.2f, -5.5f);
                bool lifeboat = n.Type == SectorType.Lifeboat;
                switch (n.Type)
                {
                    case SectorType.Derelict when File.Exists("Art/Models/Derelict.bin"):
                        reach = 5.2f; body.localRotation = Quaternion.Euler(-24, 28, 14);
                        Socketed(body, Ship(body, "Derelict", deadMat), beacon, plume);
                        break;
                    case SectorType.Enclave when File.Exists("Art/Models/Whisper.bin"):
                        var spots = new[] { new Vector3(0, 0, 0), new Vector3(2.6f, .9f, -1.4f), new Vector3(-2.6f, -.5f, .8f), new Vector3(1.1f, -1.5f, 2.4f), new Vector3(-1.4f, 1.6f, -2.2f) };
                        for (int i = 0; i < spots.Length; i++)
                        {
                            var ship = new GameObject("Whisper " + i).transform; ship.SetParent(body, false);
                            ship.localPosition = spots[i]; ship.localRotation = Quaternion.Euler(0, 118 + i * 7, i * 5 - 8); ship.localScale = Vector3.one * (i == 0 ? 1.35f : .8f);
                            Socketed(ship, Ship(ship, "Whisper", guildMat), amber, plume);
                        }
                        reach = 3.8f; spin = .15f;
                        break;
                    case SectorType.SilentArk:
                        // An ark like her own, years dead. It lies above and beyond the gas pocket, or the gas would hide it.
                        reach = 4.6f; spin = 0; centre = new Vector3(-1.5f, 4.6f, 6f); body.localPosition = centre; body.localRotation = Quaternion.Euler(9, 214, -16); Put(body, "OtherArk", Vector3.zero, Vector3.zero, World, false);
                        break;
                    case SectorType.NebulaPocket:
                        reach = 3.6f;
                        for (int i = 0; i < 12; i++)
                            Wisp(pocketGas, go.transform.position + new Vector3(Range(-3.2f, 3.2f), Range(-1.5f, 1.5f), Range(-2.4f, 2.4f)), Range(5f, 9.5f), Range(.5f, 1.1f));
                        break;
                    case SectorType.Lifeboat:
                        reach = 1.7f; body.localRotation = Quaternion.Euler(8, 64, -12); body.localScale = Vector3.one * .5f;
                        if (File.Exists("Art/Models/Marguerite.bin")) Socketed(body, Ship(body, "Marguerite", boatMat), amber, plume);
                        else Part(body, "Hull", Resources.GetBuiltinResource<Mesh>("Capsule.fbx"), plain, Vector3.zero, new Vector3(90, 0, 0), .8f, lit: true);
                        var call = Part(body, "Distress light", Resources.GetBuiltinResource<Mesh>("Sphere.fbx"), amber, new Vector3(.2f, .93f, -.44f), scale: .7f);
                        Set(go.AddComponent<MargueriteView>(), ("body", body), ("beacon", call.transform));
                        break;
                }
                go.AddComponent<SphereCollider>().radius = reach * .8f;
                var ring = Part(go.transform, "Selection", Save(Torus(1f, .0022f)), select, Vector3.zero, scale: reach);
                var view = go.AddComponent<NodeView>();
                Set(view, ("nodeId", n.Id), ("spinSpeed", spin), ("selectionRing", ring.GetComponent<Renderer>()), ("anchor", anchor), ("lookAt", centre)); ring.transform.localPosition = centre;
                if (lifeboat) continue;     // MargueriteView moves her, and nobody can plant a post on her
                var post = new GameObject("Listening post"); post.transform.SetParent(go.transform, false);
                post.transform.localPosition = new Vector3(n.Position.X < 0 ? .55f : -.55f, .5f, -.5f) * reach; post.transform.localScale = Vector3.one * .8f;
                Socketed(post.transform, Ship(post.transform, "Post", hullMat), amber, plume); post.transform.localRotation = Quaternion.Euler(6, 40, -4);
                post.SetActive(false);
                Set(view, ("spin", body), ("post", post));
            }
            if (File.Exists("Art/Models/Rock0.bin") && look.Name != "harbour" && look.Name != "rim")
            {
                var rocks = Enumerable.Range(0, 4).Select(i => Save(ArtTools.Model("Rock" + i, out _))).ToArray();
                var pebbles = Enumerable.Range(0, 4).Select(i => Save(ArtTools.Model($"Rock{i}_Lite", out _))).ToArray();
                var field = new GameObject("Debris").transform;
                var centre = sites.Count > 0 ? sites[0].At : GameRoot.ToWorld(nodes.First(n => n.Type == SectorType.Derelict).Position);
                for (int i = 0; i < 130; i++)
                {
                    float a = Range(0, 6.28f), r = Range(5f, 26f); float size = Mathf.Lerp(.03f, .75f, Mathf.Pow(Range(0, 1), 9f));
                    var at = centre + new Vector3(Mathf.Cos(a) * r, Range(-1, 1) * Range(0, 4f), Mathf.Sin(a) * r);
                    if (at.magnitude < 9f + size * 2) continue;     // keep the Vesper's space clear
                    // Nothing large may crowd the cathedral or the Guild in the opening frame.
                    var home = -(Quaternion.Euler(OrbitCamera.HomePitch, OrbitCamera.HomeYaw, 0) * Vector3.forward) * OrbitCamera.HomeDistance;
                    if (size > .1f && Vector3.Angle(at - home, new Vector3(-2f, 2f, 0) - home) < 9f) continue;
                    Part(field, "Rock", (size > .14f ? rocks : pebbles)[i % 4], rockMat, at, new Vector3(Range(0, 360), Range(0, 360), 0), size, lit: true);
                }
            }
            nebula.AddComponent<NebulaLayers>().Wisps = wisps.ToArray();

            // Noise
            var noise = new GameObject("Noise");
            var flat = Save(GroundQuad());
            var ringGo = Part(noise.transform, "Signature ring", flat, Mat("NoiseRing", Graph("NoiseRing")));
            var pulseGo = Part(null, "NoisePulse", flat, Mat("NoisePulse", Graph("NoisePulse")));
            var pulse = PrefabUtility.SaveAsPrefabAsset(pulseGo, Gen + "/NoisePulse_" + look.Name + ".prefab");
            UnityEngine.Object.DestroyImmediate(pulseGo);

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Gen + "/Grade_" + look.Name + ".asset");
            if (profile != null) AssetDatabase.DeleteAsset(Gen + "/Grade_" + look.Name + ".asset");
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, Gen + "/Grade_" + look.Name + ".asset");
            T Effect<T>() where T : VolumeComponent { var c = profile.Add<T>(true); AssetDatabase.AddObjectToAsset(c, profile); return c; }
            var bloom = Effect<Bloom>(); bloom.threshold.value = 1.15f; bloom.intensity.value = .42f; bloom.scatter.value = .72f; bloom.highQualityFiltering.value = true;
            Effect<Tonemapping>().mode.value = TonemappingMode.ACES;
            var grade = Effect<ColorAdjustments>(); grade.postExposure.value = look.Exposure; grade.contrast.value = look.Contrast; grade.saturation.value = look.Saturation;
            var grain = Effect<FilmGrain>(); grain.type.value = FilmGrainLookup.Thin1; grain.intensity.value = .14f; grain.response.value = .8f;
            var vig = Effect<Vignette>(); vig.intensity.value = .28f; vig.smoothness.value = .5f;
            var volume = new GameObject("Grade").AddComponent<Volume>();
            volume.isGlobal = true; volume.sharedProfile = profile;
            Set(noise.AddComponent<NoiseVisuals>(), ("vesper", vesper.transform), ("ring", ringGo.transform), ("pulsePrefab", pulse.GetComponent<Renderer>()), ("volume", volume));

            Dust(Particle("Dust", dot, look.Dust), "Dust", 420, .012f, .05f, .10f);
            if (look.Embers > 0) Dust(Particle("Embers", dot, new Color(4f, 1.3f, .3f, .8f)), "Embers", look.Embers, .015f, .04f, .22f);

            // HUD
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(Gen + "/Panel.asset");
            if (panel == null) { panel = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(panel, Gen + "/Panel.asset"); }
            string themePath = Base + "/UI/Runtime.tss";
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(themePath);
            if (panel.themeStyleSheet == null) throw new InvalidOperationException("Missing theme " + themePath);
            // Constant physical size keeps 52-unit buttons finger-sized on every screen.
            panel.scaleMode = PanelScaleMode.ConstantPhysicalSize;
            panel.referenceDpi = 160; panel.fallbackDpi = 160;
            EditorUtility.SetDirty(panel);
            var hud = new GameObject("HUD");
            var doc = hud.AddComponent<UIDocument>();
            doc.panelSettings = panel;
            doc.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Base + "/UI/Hud.uxml");
            hud.AddComponent<HudController>();

            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        /// <summary>What hangs behind the chapter, too far away ever to get closer.</summary>
        static void Backdrop(Transform sky)
        {
            var anchor = sky.gameObject.AddComponent<SkyAnchor>();
            GameObject Body(string name, string map, Vector3 euler, float radius, Color grade, float lit, bool rings, Vector3 tilt, Mesh shape = null)
            {
                var at = Quaternion.Euler(euler) * Vector3.forward * 420f;
                // Lit from the visible star's side; lit sets how much of the disc is in daylight.
                var toward = -at.normalized; var side = Vector3.Cross(toward, Vector3.up).normalized; if (Vector3.Dot(side, Sun * 190f - at) < 0) side = -side;
                var sun = (toward * lit + side * .88f + Vector3.up * .28f).normalized;
                var body = Part(sky, name, shape != null ? shape : Save(SmoothSphere()), Mat(name, Graph("Planet"), m =>
                {
                    m.SetVector("_SunDirection", sun); m.SetTexture("_Clouds", Tex(map)); m.SetColor("_Grade", grade); m.SetFloat("_Rings", rings ? 1 : 0);
                }), at, tilt, radius);
                if (!rings) return body;
                var ring = Mat(name + "Ring", Graph("PlanetRing"), m => { m.SetVector("_SunDirection", sun); m.SetFloat("_Radius", radius); m.SetTexture("_Wisps", Tex("Wisps")); m.renderQueue = 2992; });
                Part(body.transform, "Ring", Save(Annulus(1.35f, 2.35f)), ring);
                anchor.PlanetRing = ring; anchor.Planet = body.transform;
                return body;
            }
            switch (look.Behind)
            {
                case Look.Backdrop.GasGiant:
                    Body("Dead world", "GasGiant", new Vector3(-4.5f, 33f, 0), 46f, new Color(1.02f, .87f, .72f), .38f, true, new Vector3(16, 0, -20));
                    break;
                case Look.Backdrop.Moon when Tex("CinematicMoon") != null:
                    Body("Cinder moon", "CinematicMoon", new Vector3(-3.2f, 31f, 0), 15f, new Color(1.9f, 1.15f, .66f), -.15f, false, new Vector3(24, 130, 0));
                    break;
                case Look.Backdrop.Earth when Tex("CinematicMoon") != null:
                    // She hides where she hid six years ago. The Moon is a near thing, not part of the sky: from the place called its shadow
                    // it stands in front of the Sun, and from everywhere else it has slid aside.
                    var luna = new GameObject("The Moon").transform; luna.position = new Vector3(-9.2f, 5.2f, 50f); const float Radius = 13.5f;
                    var turned = Quaternion.FromToRotation(Wound, new Vector3(.66f, .52f, -.54f)) * Quaternion.Euler(8, 0, 0); var dawn = (look.ToSun * .62f + new Vector3(.62f, .30f, -.46f)).normalized;
                    var stone = Mat("Broken Moon", Graph("Planet"), m => { m.SetVector("_SunDirection", dawn); m.SetTexture("_Clouds", Tex("CinematicMoon")); m.SetColor("_Grade", new Color(1.25f, 1.18f, 1.10f)); m.SetFloat("_Rings", -1); });
                    Part(luna, "Broken Moon", Save(BrokenSphere()), stone, default, turned.eulerAngles, Radius);
                    var rng = new System.Random(11); float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
                    var shards = Enumerable.Range(0, 3).Select(i => Save(Shard(i))).ToArray(); var wound = turned * Wound;
                    for (int i = 0; i < 110; i++)
                    {
                        // Pieces hang where they were thrown: thick near the wound, thinning out along one shallow arc.
                        float far = Mathf.Pow(R(0, 1), 1.7f); var drift = (wound + new Vector3(.75f, .10f, .15f) * far * 1.5f).normalized;
                        var at = drift * Radius * (1.02f + far * 1.5f) + new Vector3(R(-1, 1), R(-1, 1) * .45f, R(-1, 1)) * (1.1f + far * 3.8f);
                        Part(luna, "Moon shard", shards[i % 3], stone, at, new Vector3(R(0, 360), R(0, 360), R(0, 360)), Mathf.Lerp(.05f, 1.5f, Mathf.Pow(R(0, 1), 6f)));
                    }
                    DuskGlow(sky);
                    HomeEarth(sky);
                    break;
            }
        }

        static readonly Vector3 Wound = new Vector3(-.62f, .50f, -.66f).normalized;

        /// <summary>A Moon with a piece missing. Every point is still visible from the centre, so a height per direction is enough.</summary>
        static Mesh BrokenSphere()
        {
            const int a = 640, b = 420; var v = new List<Vector3>(); var t = new List<int>();
            var turn = Quaternion.FromToRotation(Vector3.up, Wound);     // the fine end of the grid sits in the wound
            for (int y = 0; y <= b; y++) for (int x = 0; x <= a; x++)
            {
                float k = y / (float)b, th = Mathf.PI * Mathf.Lerp(k * k, k, .35f), ph = 2 * Mathf.PI * (x % a) / a;
                var d = turn * new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                float rough = Fractal(d * 3.1f, 6), edge = Fractal(d * 9f + Vector3.one * 7, 4), r = 1f;
                // Two overlapping bites, their walls broken into steps.
                foreach (var (at, size) in new[] { (Wound * 1.12f, .60f), ((Wound + new Vector3(.18f, .34f, -.05f)).normalized * 1.16f, .44f) })
                {
                    float s = size * (1f + rough * .55f + edge * .16f), m = Vector3.Dot(d, at), q = m * m - at.sqrMagnitude + s * s;
                    if (q > 0 && m > 0) r = Mathf.Min(r, m - (Mathf.Sqrt(q + .012f) - .11f));     // eased, so no wall is too steep for the grid
                }
                if (r < .999f) r = Mathf.Min(.999f, r + (Mathf.Round(r * 22f) / 22f - r) * .55f + Fractal(d * 26f, 3) * .020f);
                v.Add(d * r);
                if (y == b || x == a) continue;
                int i = y * (a + 1) + x; t.AddRange(new[] { i, i + 1, i + a + 1, i + 1, i + a + 2, i + a + 1 });
            }
            var mesh = new Mesh { name = "BrokenSphere", indexFormat = IndexFormat.UInt32 }; mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateNormals();
            var n = mesh.normals; for (int i = 0; i < n.Length; i++) if (v[i].magnitude > .9985f) n[i] = v[i].normalized;
            for (int y = 0; y <= b; y++) n[y * (a + 1) + a] = n[y * (a + 1)];
            mesh.normals = n; mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh Shard(int seed)
        {
            const int a = 40, b = 24; var v = new List<Vector3>(); var t = new List<int>(); var o = Vector3.one * (seed * 17 + 3);
            var cuts = Enumerable.Range(0, 9).Select(i => (Quaternion.Euler(seed * 71 + i * 137.5f, i * 83f + seed * 29, 0) * Vector3.forward, .42f + .30f * Mathf.PerlinNoise(i * 3.7f, seed * 5.1f))).ToArray();
            for (int y = 0; y <= b; y++) for (int x = 0; x <= a; x++)
            {
                float th = Mathf.PI * y / b, ph = 2 * Mathf.PI * (x % a) / a; var d = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                float r = .95f; foreach (var (n, h) in cuts) { float c = Vector3.Dot(d, n); if (c > .01f) r = Mathf.Min(r, h / c); }
                v.Add(Vector3.Scale(d * r * (1 + Fractal(d * 4f + o, 4) * .22f), new Vector3(1, .7f, .85f)));
                if (y == b || x == a) continue;
                int i = y * (a + 1) + x; t.AddRange(new[] { i, i + 1, i + a + 1, i + 1, i + a + 2, i + a + 1 });
            }
            var m = new Mesh { name = "MoonShard" + seed }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// <summary>Smooth noise from about -.5 to .5.</summary>
        static float Fractal(Vector3 p, int octaves)
        {
            float sum = 0, amp = .5f;
            for (int i = 0; i < octaves; i++)
            {
                sum += amp * (Mathf.PerlinNoise(p.x + 31.7f, p.y + 11.3f) + Mathf.PerlinNoise(p.y + 57.1f, p.z + 83.9f) + Mathf.PerlinNoise(p.z + 7.7f, p.x + 41.2f) - 1.5f) * .8f;
                p = new Vector3(p.y, p.z, p.x) * 2.03f + Vector3.one * 5.3f; amp *= .5f;
            }
            return sum;
        }

        static Mesh GroundQuad()
        {
            var m = new Mesh { name = "GroundQuad" };
            m.vertices = new[] { new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        static Mesh PlumeCard()
        {
            // Lies in XY with Y along the exhaust, so FaceCamera can spin it about that axis.
            var m = new Mesh { name = "PlumeCard" };
            m.vertices = new[] { new Vector3(-.5f, 0, 0), new Vector3(-.5f, 1, 0), new Vector3(.5f, 1, 0), new Vector3(.5f, 0, 0) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 }; m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        static Mesh SmoothSphere()
        {
            const int a = 160, b = 80; var v = new List<Vector3>(); var t = new List<int>();
            for (int y = 0; y <= b; y++) for (int x = 0; x <= a; x++)
            {
                float th = Mathf.PI * y / b, ph = 2 * Mathf.PI * x / a;
                v.Add(new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph)));
                if (y == b || x == a) continue;
                int i = y * (a + 1) + x; t.AddRange(new[] { i, i + 1, i + a + 1, i + 1, i + a + 2, i + a + 1 });
            }
            var m = new Mesh { name = "SmoothSphere" }; m.SetVertices(v); m.SetNormals(v); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }

        static Mesh Annulus(float inner, float outer)
        {
            const int n = 256; var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= n; i++)
            {
                float a = 2 * Mathf.PI * i / n; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                v.Add(d * inner); v.Add(d * outer); uv.Add(new Vector2(0, i / (float)n)); uv.Add(new Vector2(1, i / (float)n));
                if (i < n) t.AddRange(new[] { i * 2, i * 2 + 1, i * 2 + 2, i * 2 + 1, i * 2 + 3, i * 2 + 2 });
            }
            var m = new Mesh { name = "Annulus" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// <summary>Renders the opening frame of each look to -preview PATH without a player build. -looks a,b picks some.</summary>
        public static void Preview()
        {
            ShaderUtil.allowAsyncCompilation = false;
            if (Environment.GetCommandLineArgs().Contains("-sky")) BakeSky();
            if (Environment.GetCommandLineArgs().Contains("-rebuild")) Setup();
            var args = Environment.GetCommandLineArgs(); int pick = Array.IndexOf(args, "-looks");
            foreach (var name in pick < 0 ? new[] { "shallows" } : args[pick + 1].Split(',')) { look = Look.Named(name); EditorSceneManager.OpenScene(ScenePath); Shots(args); }
            Debug.Log("AETHERDRIFT PREVIEW OK");
        }

        static void Shots(string[] args)
        {
            string path = args[Array.IndexOf(args, "-preview") + 1];
            var cam = Camera.main;
            Shader.SetGlobalFloat("_VesperNoiseLevel", .3f); Shader.SetGlobalFloat("_VesperCamouflage", .1f); Shader.SetGlobalFloat("_SweepLevel", 0f);
            foreach (var n in UnityEngine.Object.FindObjectsByType<NodeView>()) n.transform.Find("Selection").gameObject.SetActive(false);
            GameObject.Find("Signature ring").transform.localScale = Vector3.one * 17f;
            var start = UnityEngine.Object.FindObjectsByType<NodeView>().FirstOrDefault(n => n.NodeId == look.Start); var ship = GameObject.Find("Vesper").transform; if (start != null) ship.position = start.Anchorage;
            GameObject.Find("Signature ring").transform.position = ship.position; var eye = ship.position - Vector3.ClampMagnitude(ship.position * .5f, 4f);
            foreach (var h in UnityEngine.Object.FindObjectsByType<ShowWhen>()) if (h.Flag == "core_ghost" || h.Flag == "rival_guild") h.transform.GetChild(0).gameObject.SetActive(true);
            foreach (var ps in UnityEngine.Object.FindObjectsByType<ParticleSystem>()) ps.Simulate(20, true, true);
            void Rooms(float share, float dark)
            {
                Shader.SetGlobalMatrix("_VesperHull", ship.Find("Hull/Model").worldToLocalMatrix); Shader.SetGlobalVector("_VesperBox", new Vector4(4, 8, 13)); Shader.SetGlobalVector("_VesperLit", new Vector4(share, dark, .9f, 1));
                Shader.SetGlobalVector("_VesperDecksA", Vector4.one); Shader.SetGlobalVector("_VesperDecksB", Vector4.one);
                foreach (var r in ship.GetComponentsInChildren<Renderer>(true)) if (r.name == "Plume" || r.name == "Nav light") r.enabled = dark == 0 && (r.name != "Plume" || share > .2f);
            }
            // -phone renders what an iPhone gets: its pipeline asset and the light meshes.
            bool phone = args.Contains("-phone");
            QualitySettings.SetQualityLevel(Array.FindIndex(QualitySettings.names, q => q.Contains("Mobile") == phone), true);
            Debug.Log($"AETHERDRIFT PREVIEW quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}, max LOD {QualitySettings.maximumLODLevel}");
            // -places also frames every place with the ship lying there, as the game does.
            var stops = args.Contains("-places") ? UnityEngine.Object.FindObjectsByType<NodeView>().Select(n => ("_at_" + n.NodeId, 1280, 800, OrbitCamera.HomeYaw, OrbitCamera.HomePitch, OrbitCamera.HomeDistance)) : Enumerable.Empty<(string, int, int, float, float, float)>();
            foreach (var shot in new[] { ("", 1600, 1000, OrbitCamera.HomeYaw, OrbitCamera.HomePitch, OrbitCamera.HomeDistance), ("_close", 1600, 1000, 62f, 9f, 8f), ("_quiet", 1280, 800, OrbitCamera.HomeYaw, OrbitCamera.HomePitch, OrbitCamera.HomeDistance), ("_losing", 1280, 800, OrbitCamera.HomeYaw, OrbitCamera.HomePitch, OrbitCamera.HomeDistance), ("_portrait", 590, 1278, OrbitCamera.HomeYaw, OrbitCamera.HomePitch, OrbitCamera.HomeDistance) }.Concat(stops))
            {
                var stop = shot.Item1.StartsWith("_at_") ? UnityEngine.Object.FindObjectsByType<NodeView>().First(n => "_at_" + n.NodeId == shot.Item1) : null;
                if (stop != null) { ship.position = stop.Anchorage; eye = Vector3.Lerp(ship.position, stop.Focus, .4f); GameObject.Find("Signature ring").transform.position = ship.position; }
                var rt = new RenderTexture(shot.Item2, shot.Item3, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                cam.targetTexture = rt;
                OrbitCamera.Place(cam.transform, (float)shot.Item2 / shot.Item3, shot.Item1 == "_close" ? ship.position : eye, shot.Item4, shot.Item5, shot.Item6);
                UnityEngine.Object.FindAnyObjectByType<SkyAnchor>().Follow(cam.transform);
                foreach (var f in UnityEngine.Object.FindObjectsByType<FaceCamera>()) f.Face(cam.transform);
                var layers = UnityEngine.Object.FindAnyObjectByType<NebulaLayers>(); layers.Face(cam.transform);
                var block = new MaterialPropertyBlock();
                foreach (var w in layers.Wisps) { block.SetVector("_LayerOffset", w.Offset); w.View.SetPropertyBlock(block); }
                if (GameObject.Find("Shadow") is { } shade) shade.transform.position = stop != null && stop.NodeId == "quay_middle" ? ship.position : new Vector3(0, -900, 0);
                if (look.Name == "harbour") RenderSettings.sun.intensity = shot.Item1 == "" || shot.Item1 == "_close" || shot.Item1 == "_portrait" || shot.Item1 == "_at_moons_shadow" ? look.KeyPower * VesperLights.ShadowKey : look.KeyPower;
                VesperLights.Outline(look.HullFill, Vector3.zero, 0f);
                Rooms(shot.Item1 == "_quiet" || look.Name == "harbour" && (shot.Item1 == "" || shot.Item1 == "_close" || shot.Item1 == "_at_moons_shadow") ? .13f : .38f, shot.Item1 == "_losing" ? .55f : 0);
                for (int i = 0; i < 3; i++) cam.Render();
                RenderTexture.active = rt;
                var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply();
                File.WriteAllBytes(path.Replace(".png", "_" + look.Name + shot.Item1 + ".png"), t.EncodeToPNG());
                cam.targetTexture = null; RenderTexture.active = null;
            }
        }

        static Mesh Torus(float radius, float tube)
        {
            const int n = 96, k = 6;
            var v = new List<Vector3>(); var t = new List<int>();
            // Three arcs with gaps between them, so it is never taken for a ring of sound.
            for (int i = 0; i < n; i++) for (int j = 0; j < k; j++)
            {
                float a = i * Mathf.PI * 2 / n, b = j * Mathf.PI * 2 / k, r = radius + Mathf.Cos(b) * tube;
                v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(b) * tube, Mathf.Sin(a) * r));
                int p = i * k + j, q = i * k + (j + 1) % k, s = (i + 1) % n * k + j, u = (i + 1) % n * k + (j + 1) % k;
                if (i * 3f / n % 1f < .74f) t.AddRange(new[] { p, q, u, p, u, s });
            }
            var m = new Mesh { name = "SelectionRing" };
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        static ParticleSystem Particles(Transform parent, string name, Material mat, int max, float life)
        {
            var go = new GameObject(name, typeof(ParticleSystem));
            go.transform.SetParent(parent, false);
            var ps = go.GetComponent<ParticleSystem>();
            ps.Stop();
            var main = ps.main;
            main.maxParticles = max; main.startLifetime = life; main.startSpeed = 0; main.prewarm = true; main.loop = true;
            var emission = ps.emission; emission.rateOverTime = max / life;
            var fade = ps.colorOverLifetime; fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .25f), new GradientAlphaKey(1, .75f), new GradientAlphaKey(0, 1) });
            fade.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.maxParticleSize = 2f;
            return ps;
        }

        static void Dust(Material mat, string name, int count, float minSize, float maxSize, float drift)
        {
            var ps = Particles(null, name, mat, count, 18f);
            var main = ps.main;
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize); main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(44, 18, 44);
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(drift, drift * 2.5f); v.y = new ParticleSystem.MinMaxCurve(-drift * .4f, drift * .4f); v.z = new ParticleSystem.MinMaxCurve(-drift, drift * .3f);
        }

        // ---- Builds --------------------------------------------------------

        public static void BuildMac() => Build(BuildTarget.StandaloneOSX, "Builds/macOS/The Quiet Dark.app");
        public static void BuildIOS() => Build(BuildTarget.iOS, "Builds/iOS");

        /// <summary>One picture, from which Unity makes every size each platform asks for.</summary>
        static void SetIcon()
        {
            const string path = "Assets/Aetherdrift/Icon/AppIcon.png";
            var import = (TextureImporter)AssetImporter.GetAtPath(path);
            if (import.textureCompression != TextureImporterCompression.Uncompressed || import.mipmapEnabled)
            {
                import.textureCompression = TextureImporterCompression.Uncompressed; import.mipmapEnabled = false; import.alphaSource = TextureImporterAlphaSource.None;
                import.npotScale = TextureImporterNPOTScale.None; import.maxTextureSize = 1024; import.SaveAndReimport();
            }
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { AssetDatabase.LoadAssetAtPath<Texture2D>(path) }, IconKind.Any);
            AssetDatabase.SaveAssets();
        }

        static void Build(BuildTarget target, string path)
        {
            SetIcon();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Select(x => x.path).ToArray(), target = target, locationPathName = path, options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"{target} build {report.summary.result}: {report.summary.totalErrors} errors");
            Debug.Log($"AETHERDRIFT BUILD OK {target}");
        }
    }
}
