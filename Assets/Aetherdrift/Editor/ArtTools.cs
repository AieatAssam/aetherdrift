using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aetherdrift.EditorTools
{
    /// <summary>Reads generated models and bakes the sky.</summary>
    static class ArtTools
    {
        public struct Socket { public string Kind; public Vector3 At; public float Size; }

        /// <summary>Loads Art/Models/name.bin, written by Art/make_models.py.</summary>
        public static Mesh Model(string name, out List<Socket> sockets)
        {
            sockets = new List<Socket>();
            byte[] b = File.ReadAllBytes($"Art/Models/{name}.bin");
            if (b[0] != 'A' || b[1] != 'E' || b[2] != 'M' || b[3] != 'D') throw new InvalidDataException(name);
            int nv = BitConverter.ToInt32(b, 4), nt = BitConverter.ToInt32(b, 8), ns = BitConverter.ToInt32(b, 12), at = 16;
            T[] Take<T>(int count) where T : struct
            {
                int bytes = count * Marshal.SizeOf<T>();
                var a = MemoryMarshal.Cast<byte, T>(new ReadOnlySpan<byte>(b, at, bytes)).ToArray();
                at += bytes; return a;
            }
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.vertices = Take<Vector3>(nv);
            mesh.normals = Take<Vector3>(nv);
            mesh.colors32 = Take<Color32>(nv);
            mesh.triangles = Take<int>(nt * 3);
            mesh.RecalculateBounds();
            for (int i = 0; i < ns; i++, at += 32)
                sockets.Add(new Socket
                {
                    Kind = System.Text.Encoding.ASCII.GetString(b, at, 16).TrimEnd('\0'),
                    At = new Vector3(BitConverter.ToSingle(b, at + 16), BitConverter.ToSingle(b, at + 20), BitConverter.ToSingle(b, at + 24)),
                    Size = BitConverter.ToSingle(b, at + 28)
                });
            // Optional block: surface coordinates, then material id / heat / soot / part random.
            if (at + 4 <= b.Length && b[at] == 'A' && b[at + 1] == 'E' && b[at + 2] == 'X' && b[at + 3] == '1')
            {
                at += 4;
                mesh.SetUVs(0, Take<Vector2>(nv));
                var extra = Take<Color32>(nv); var wide = new Vector4[nv];
                for (int i = 0; i < nv; i++) wide[i] = (Color)extra[i];
                mesh.SetUVs(1, wide);
            }
            Compact(mesh);
            mesh.UploadMeshData(false);
            return mesh;
        }

        /// <summary>Repacks vertices from 68 to 36 bytes, which is what phones feel.</summary>
        static void Compact(Mesh mesh)
        {
            var p = mesh.vertices; var n = mesh.normals; var c = mesh.colors32; var uv = mesh.uv; var x = new List<Vector4>(); mesh.GetUVs(1, x);
            int count = p.Length; bool has = uv.Length == count; var bounds = mesh.bounds;
            var data = new Packed[count];
            short S(float f) => (short)Mathf.RoundToInt(Mathf.Clamp(f, -1, 1) * 32767);
            for (int i = 0; i < count; i++)
                data[i] = new Packed { P = p[i], Nx = S(n[i].x), Ny = S(n[i].y), Nz = S(n[i].z), C = c[i], UV = has ? uv[i] : new Vector2(p[i].z, p[i].x + p[i].y), X = x.Count == count ? (Color32)(Color)x[i] : default };
            mesh.SetVertexBufferParams(count,
                new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm16, 4),
                new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm8, 4));
            mesh.SetVertexBufferData(data, 0, 0, count);
            mesh.bounds = bounds;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        struct Packed { public Vector3 P; public short Nx, Ny, Nz, Nw; public Color32 C; public Vector2 UV; public Color32 X; }

        /// <summary>
        /// Close-up renders for judging models: -executeMethod Aetherdrift.EditorTools.ArtTools.Lookdev
        /// -shots "file:Model:Material:yaw:pitch:distance[:tx:ty:tz[:width:height]];..." -out DIR [-phone]
        /// Yaw is the side the camera sits on, relative to the model. Uses the built scene's sky and lights; saves nothing.
        /// </summary>
        public static void Lookdev()
        {
            var args = Environment.GetCommandLineArgs(); string Arg(string k) => args[Array.IndexOf(args, k) + 1];
            ShaderUtil.allowAsyncCompilation = false;
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Aetherdrift/Scenes/EmeraldShallows.unity");
            QualitySettings.SetQualityLevel(Array.FindIndex(QualitySettings.names, q => q.Contains("Mobile") == Array.IndexOf(args, "-phone") >= 0), true);
            foreach (var g in new[] { "Vesper", "Nebula", "Noise", "Debris" }) { var o = GameObject.Find(g); if (o != null) o.SetActive(false); }
            foreach (var n in UnityEngine.Object.FindObjectsByType<NodeView>()) n.gameObject.SetActive(false);
            Shader.SetGlobalFloat("_VesperNoiseLevel", .3f); Shader.SetGlobalFloat("_VesperCamouflage", .1f); Shader.SetGlobalFloat("_SweepLevel", 0f);
            var cam = Camera.main; var ci = System.Globalization.CultureInfo.InvariantCulture; Directory.CreateDirectory(Arg("-out"));
            foreach (var spec in Arg("-shots").Split(';'))
            {
                var f = spec.Split(':'); float F(int i, float d) => i < f.Length ? float.Parse(f[i], ci) : d;
                var go = new GameObject("Study", typeof(MeshFilter), typeof(MeshRenderer));
                go.GetComponent<MeshFilter>().sharedMesh = Model(f[1], out _);
                go.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Aetherdrift/Generated/Materials/{f[2]}.mat");
                // The model turns, not the camera, so every study gets the same star and sky. Yaw 0 looks at its nose.
                go.transform.rotation = Quaternion.Euler(0, 180f + OrbitCamera.HomeYaw - F(3, 40), 0);
                var target = go.transform.TransformPoint(new Vector3(F(6, 0), F(7, 0), F(8, 0)));
                var rt = new RenderTexture((int)F(9, 1600), (int)F(10, 1000), 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                cam.targetTexture = rt; cam.nearClipPlane = .05f;
                cam.transform.rotation = Quaternion.Euler(F(4, 10), OrbitCamera.HomeYaw, 0); cam.transform.position = target - cam.transform.forward * F(5, 10);
                UnityEngine.Object.FindAnyObjectByType<SkyAnchor>().Follow(cam.transform);
                foreach (var b in UnityEngine.Object.FindObjectsByType<FaceCamera>()) b.Face(cam.transform);
                for (int i = 0; i < 3; i++) cam.Render();
                RenderTexture.active = rt;
                var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply();
                File.WriteAllBytes($"{Arg("-out")}/{f[0]}.png", t.EncodeToPNG());
                cam.targetTexture = null; RenderTexture.active = null; UnityEngine.Object.DestroyImmediate(go);
            }
            Debug.Log("AETHERDRIFT LOOKDEV OK");
        }

        public static readonly string[] SkySides = { "front", "back", "left", "right", "up", "down" };

        /// <summary>
        /// Takes in a sky rendered by Art/Sky/bake.sh: imports its six sides and makes the reflection cube and the stars that show through its gas.
        /// Every asset is named after the look, so one chapter's sky never replaces another's.
        /// </summary>
        public static void BakeSky(string folder, string look, Vector3 sun, Vector3 sunTint)
        {
            ShaderUtil.allowAsyncCompilation = false;
            var mat = new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/Aetherdrift/Editor/SkyBake.shader"));
            mat.SetVector("_Sun", sun); mat.SetVector("_SunTint", sunTint); ShaderUtil.CompilePass(mat, 0, true);
            const int width = 2048, height = 1024;
            var bytes = File.ReadAllBytes("Art/Sky/cache/" + look + ".f32"); var flat = new float[width * height * 4]; Buffer.BlockCopy(bytes, 0, flat, 0, bytes.Length);
            var pano = new Texture2D(width, height, TextureFormat.RGBAHalf, false, true); var px = new Color[width * height];
            for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
            {
                int i = (y * width + x) * 4; px[(height - 1 - y) * width + x] = new Color(flat[i], flat[i + 1], flat[i + 2], flat[i + 3]);
            }
            pano.SetPixels(px); pano.Apply(); pano.wrapModeU = TextureWrapMode.Repeat; pano.wrapModeV = TextureWrapMode.Clamp;
            mat.SetTexture("_Pano", pano);
            const int n = 128;
            var cube = new Cubemap(n, TextureFormat.RGBAHalf, true) { name = "SkyReflection_" + look };
            var axes = new[]
            {
                (-Vector3.forward, Vector3.right), (Vector3.forward, Vector3.left), (Vector3.right, Vector3.up),
                (Vector3.right, Vector3.down), (Vector3.right, Vector3.forward), (Vector3.left, Vector3.back)
            };
            var ups = new[] { Vector3.up, Vector3.up, Vector3.back, Vector3.forward, Vector3.up, Vector3.up };
            for (int mip = 0; mip < cube.mipmapCount; mip++)
            {
                int size = Mathf.Max(1, n >> mip);
                var face = new RenderTexture(size, size, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
                var read = new Texture2D(size, size, TextureFormat.RGBAHalf, false, true);
                float perceptual = Mathf.Clamp01(mip / 6f);
                mat.SetFloat("_Rough", perceptual);
                for (int f = 0; f < 6; f++)
                {
                    // Cube faces store rows top-down, so +V in the target points along -up.
                    mat.SetVector("_FaceX", axes[f].Item1); mat.SetVector("_FaceY", -ups[f]); mat.SetVector("_FaceZ", axes[f].Item2);
                    Graphics.Blit(null, face, mat, 0);
                    RenderTexture.active = face;
                    read.ReadPixels(new Rect(0, 0, size, size), 0, 0, false); read.Apply();
                    cube.SetPixelData(read.GetPixelData<byte>(0), mip, (CubemapFace)f);
                }
                RenderTexture.active = null;
                UnityEngine.Object.DestroyImmediate(face); UnityEngine.Object.DestroyImmediate(read);
            }
            cube.Apply(false);
            AssetDatabase.DeleteAsset(folder + "/SkyReflection_" + look + ".cubemap");
            AssetDatabase.CreateAsset(cube, folder + "/SkyReflection_" + look + ".cubemap");
            Stars(pano, folder + "/Stars_" + look + ".asset");
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(pano); UnityEngine.Object.DestroyImmediate(mat);

            foreach (var side in SkySides)
            {
                string path = $"{folder}/Sky_{look}_{side}.exr"; AssetDatabase.ImportAsset(path);
                var im = (TextureImporter)AssetImporter.GetAtPath(path);
                im.mipmapEnabled = false; im.wrapMode = TextureWrapMode.Clamp; im.maxTextureSize = 4096; im.npotScale = TextureImporterNPOTScale.None; im.alphaSource = TextureImporterAlphaSource.None;
                im.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Standalone", overridden = true, maxTextureSize = 4096, format = TextureImporterFormat.BC6H });
                im.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "iPhone", overridden = true, maxTextureSize = 2048, format = TextureImporterFormat.ASTC_HDR_6x6 });
                im.SaveAndReimport();
            }
        }

        /// <summary>Stars are geometry so they stay pin-sharp at any resolution. The dust hides them.</summary>
        static void Stars(Texture2D pano, string path)
        {
            int seed = 11; foreach (char ch in Path.GetFileName(path)) seed = seed * 31 + ch; var r = new System.Random(seed);     // every chapter has its own stars
            double U() => r.NextDouble();
            var v = new List<Vector3>(); var c = new List<Color>(); var uv = new List<Vector4>(); var t = new List<int>();
            var axis = new Vector3((float)U() - .5f, 1f, (float)U() - .5f).normalized;
            for (int i = 0; i < 24000; i++)
            {
                float z = (float)(U() * 2 - 1), a = (float)(U() * Math.PI * 2), s = Mathf.Sqrt(1 - z * z);
                var d = new Vector3(s * Mathf.Cos(a), z, s * Mathf.Sin(a));
                if (i % 2 == 0) d = Vector3.ProjectOnPlane(d, axis).normalized + axis * (float)((U() + U() + U() - 1.5) * .35);
                d.Normalize();
                float through = pano.GetPixelBilinear(.5f - Mathf.Atan2(d.z, d.x) / (2 * Mathf.PI), 1 - Mathf.Acos(Mathf.Clamp(d.y, -1, 1)) / Mathf.PI).a;
                float mag = Mathf.Pow((float)U(), 11f);                      // a few brilliant, thousands faint
                float bright = Mathf.Lerp(.12f, 5f, mag) * Mathf.Lerp(.05f, 1f, through * through);
                float size = Mathf.Lerp(.040f, .105f, mag) * (mag > .955f ? 9f : 1f);   // big quads leave room for spikes
                float k = (float)U();
                var tint = k < .55f ? Color.Lerp(new Color(.62f, .76f, 1f), Color.white, k / .55f) : Color.Lerp(Color.white, new Color(1f, .62f, .34f), (k - .55f) / .45f);
                var right = Vector3.Cross(Mathf.Abs(d.y) < .95f ? Vector3.up : Vector3.right, d).normalized; var up = Vector3.Cross(d, right);
                const float R = 400f; float h = R * Mathf.Tan(size * Mathf.Deg2Rad); int b = v.Count;
                for (int q = 0; q < 4; q++)
                {
                    float x = q == 0 || q == 1 ? -1 : 1, y = q == 0 || q == 3 ? -1 : 1;
                    v.Add(d * R + (right * x + up * y) * h); c.Add(tint); uv.Add(new Vector4(x * .5f + .5f, y * .5f + .5f, bright, mag > .955f ? 1 : 0));
                }
                t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            }
            var m = new Mesh { name = "Stars", indexFormat = IndexFormat.UInt32 };
            m.SetVertices(v); m.SetColors(c); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 2000);
            AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(m, path);
        }
    }
}
