using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Aetherdrift.EditorTools
{
    /// <summary>
    /// Studies of the later chapters' models with the game's pipeline, post and 4x MSAA. Saves nothing to the scene.
    /// -executeMethod Aetherdrift.EditorTools.ArtTwo.Preview -list FILE -out DIR [-phone]
    /// Each line of FILE: name light stage yaw pitch distance [x y z [width height [options]]]
    ///   light: emerald, amber, rim, harbour, or any of them with "-back" for a near silhouette or "-side" for a raking key from behind the right shoulder
    ///   options: noise=0.3, frames=24 step=1.5 (a turntable, without grain), fov=32
    /// </summary>
    static partial class ArtTwo
    {
        public static void Preview() => Preview(Environment.GetCommandLineArgs());

        public static void Preview(string[] args)
        {
            string Arg(string k) => args[Array.IndexOf(args, k) + 1]; var ci = CultureInfo.InvariantCulture;
            Persist = false; ImportTextures(); ShaderUtil.allowAsyncCompilation = false; Directory.CreateDirectory(Arg("-out"));
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Aetherdrift/Scenes/EmeraldShallows.unity");
            bool phone = Array.IndexOf(args, "-phone") >= 0; QualitySettings.SetQualityLevel(Array.FindIndex(QualitySettings.names, q => q.Contains("Mobile") == phone), true);
            foreach (var g in new[] { "Vesper", "Nebula", "Noise", "Debris" }) { var o = GameObject.Find(g); if (o != null) o.SetActive(false); }
            foreach (var n in UnityEngine.Object.FindObjectsByType<NodeView>()) n.gameObject.SetActive(false);
            foreach (var ps in UnityEngine.Object.FindObjectsByType<ParticleSystem>()) ps.gameObject.SetActive(false);
            Shader.SetGlobalFloat("_VesperCamouflage", .1f); Shader.SetGlobalFloat("_SweepLevel", 0f);
            var cam = Camera.main; cam.nearClipPlane = .05f; float fov = cam.fieldOfView;
            foreach (var line in File.ReadAllLines(Arg("-list")))
            {
                var f = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries); if (f.Length < 6 || f[0][0] == '#') continue;
                float F(int i, float d) => i < f.Length && f[i].IndexOf('=') < 0 ? float.Parse(f[i], ci) : d;
                float O(string k, float d) { var h = f.FirstOrDefault(x => x.StartsWith(k + "=")); return h == null ? d : float.Parse(h.Substring(k.Length + 1), ci); }
                Light(f[1]); Shader.SetGlobalFloat("_VesperNoiseLevel", O("noise", .3f)); cam.fieldOfView = O("fov", fov);
                var stage = new GameObject("Stage"); try { Stage(stage.transform, f[2]); } catch (Exception e) { Debug.Log("AETHERDRIFT ART2 skipped " + f[0] + ": " + e.Message); UnityEngine.Object.DestroyImmediate(stage); continue; }
                int frames = (int)O("frames", 1); float step = O("step", 1.5f); int w = (int)F(9, 1600), h2 = (int)F(10, 1000);
                var rt = new RenderTexture(w, h2, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt;
                var grain = UnityEngine.Object.FindAnyObjectByType<Volume>().sharedProfile.TryGet<FilmGrain>(out var fg) ? fg : null; if (grain != null) grain.active = frames == 1;
                for (int k = 0; k < frames; k++)
                {
                    // The model turns, not the camera, so every study gets the same star and sky. Yaw 0 looks at its nose.
                    stage.transform.rotation = Quaternion.Euler(0, 180f + OrbitCamera.HomeYaw - F(3, 40) - k * step, 0);
                    var target = stage.transform.TransformPoint(new Vector3(F(6, 0), F(7, 0), F(8, 0)));
                    cam.transform.rotation = Quaternion.Euler(F(4, 10), OrbitCamera.HomeYaw, 0); cam.transform.position = target - cam.transform.forward * F(5, 10);
                    var anchor = UnityEngine.Object.FindAnyObjectByType<SkyAnchor>(); if (anchor != null) anchor.Follow(cam.transform);
                    foreach (var b in UnityEngine.Object.FindObjectsByType<FaceCamera>()) b.Face(cam.transform);
                    for (int i = 0; i < (k == 0 ? 3 : 1); i++) cam.Render();
                    RenderTexture.active = rt; var t = new Texture2D(w, h2, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h2), 0, 0); t.Apply();
                    File.WriteAllBytes($"{Arg("-out")}/{f[0]}{(frames > 1 ? "_" + k.ToString("000") : "")}.png", t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t);
                }
                cam.targetTexture = null; RenderTexture.active = null; UnityEngine.Object.DestroyImmediate(stage); UnityEngine.Object.DestroyImmediate(rt);
            }
            Debug.Log("AETHERDRIFT ART2 PREVIEW OK");
        }

        /// <summary>A model name, a list of them joined with "+", or one of the staged sets below.</summary>
        static void Stage(Transform root, string what)
        {
            foreach (var name in what.Split('+'))
                switch (name)
                {
                    case "Still": PlaceStill(root); break;
                    case "Refinery0": Place(root, "RefineryBody"); Place(root, "RefineryBanked"); break;
                    case "Refinery1": Place(root, "RefineryBody"); Place(root, "RefineryRunning"); break;
                    case "Quay":                                                         // an arc seen from inside the ring, moved so the origin is on its face
                        var q = PlaceQuay(root, -25f, "-QuayEnd", "QuayBerths", "QuayBroken", "QuayRecordHall", "QuayBerths", "QuayEnd"); q.transform.localPosition = new Vector3(-QuayRadius, 0, 0); break;
                    case "QuayGantry": case "QuaySlips":                                 // each place where it belongs: between two arcs
                        var qg = PlaceQuay(root, -25f, "-QuayEnd", "QuayBerths", "", "", "QuayBerths", "QuayEnd"); PlaceInGap(qg.transform, -25f, 2, name.Substring(4)); qg.transform.localPosition = new Vector3(-QuayRadius, 0, 0); break;
                    case "Lantern2":
                        Place(root, "LanternBroken"); Place(root, "LanternDeadHalf"); var h = Place(root, "LanternHeart").transform; h.localScale = Vector3.one * .34f; h.localRotation = Quaternion.Euler(0, 150, 0); break;
                    case "VesperGhost": Ark(root, "ModuleGhost"); break;
                    case "VesperApex": Ark(root, "ModuleApex"); break;
                    case "VesperBroker": Ark(root, "ModuleBroker"); break;
                    case "VesperJudas": Ark(root, "ModuleJudas"); break;
                    case "Vesper": Ark(root, null); break;
                    default:
                        var go = Place(root, name); if (name.StartsWith("Quay")) go.transform.localPosition = new Vector3(-QuayRadius, 0, 0); break;
                }
        }

        static void Ark(Transform root, string module)
        {
            var s = Skin(root, "Vesper", MeshOf("Vesper", out var sockets), Mat("VesperHull"), ShadowCastingMode.On); foreach (var k in sockets) Lamp(s.transform, k);
            if (module != null) PlaceModule(s.transform, module);
        }

        /// <summary>Stand-ins for each chapter's light, until its real scene exists.</summary>
        static void Light(string rig)
        {
            bool back = rig.EndsWith("-back"), side = rig.EndsWith("-side"); if (back || side) rig = rig.Substring(0, rig.Length - 5);
            var key = GameObject.Find("Star light").GetComponent<Light>(); var bounce = GameObject.Find("Nebula bounce").GetComponent<Light>(); var sky = RenderSettings.skybox;
            if (skyCopy == null) { skyCopy = new Material(sky); RenderSettings.skybox = skyCopy; props = new[] { "Star glare", "Dead world" }.Select(GameObject.Find).Where(g => g != null).ToArray(); } sky = skyCopy;
            void Set(Color tint, float exposure, Color k, float ki, LightShadows sh, Color b, float bi, Color up, Color mid, Color low, float refl, bool star)
            {
                sky.SetColor("_Tint", tint); sky.SetFloat("_Exposure", exposure); key.color = k; key.intensity = ki; key.shadows = sh; bounce.color = b; bounce.intensity = bi;
                RenderSettings.ambientSkyColor = up; RenderSettings.ambientEquatorColor = mid; RenderSettings.ambientGroundColor = low; RenderSettings.reflectionIntensity = refl; foreach (var p in props) p.SetActive(star);
            }
            switch (rig)
            {
                case "amber": Set(new Color(.70f, .47f, .26f), 1.15f, new Color(1f, .80f, .55f), 7f, LightShadows.Soft, new Color(.95f, .50f, .18f), 1.1f, new Color(.085f, .050f, .022f), new Color(.050f, .030f, .018f), new Color(.024f, .014f, .012f), 1.1f, false); break;
                case "rim": Set(new Color(.10f, .11f, .19f), .35f, new Color(.93f, .96f, 1f), 9f, LightShadows.Soft, new Color(.20f, .26f, .60f), .45f, new Color(.006f, .008f, .016f), new Color(.005f, .006f, .012f), new Color(.003f, .003f, .006f), .22f, false); break;
                case "harbour": Set(new Color(.16f, .16f, .17f), .30f, new Color(1f, .97f, .92f), 7.5f, LightShadows.Soft, new Color(.45f, .55f, .75f), .30f, new Color(.012f, .015f, .022f), new Color(.009f, .011f, .016f), new Color(.005f, .006f, .010f), .4f, false); break;
                default: Set(new Color(.5f, .5f, .5f), 1f, new Color(1f, .89f, .76f), 7f, LightShadows.Soft, new Color(.30f, .80f, .72f), 1f, new Color(.030f, .085f, .070f), new Color(.022f, .040f, .048f), new Color(.014f, .012f, .026f), 1.35f, true); break;
            }
            key.transform.rotation = Quaternion.LookRotation(-(Quaternion.Euler(back ? -16f : side ? -34f : -28f, back ? 38f : side ? 118f : -76f, 0) * Vector3.forward));
        }
        static Material skyCopy; static GameObject[] props = new GameObject[0];
    }
}
