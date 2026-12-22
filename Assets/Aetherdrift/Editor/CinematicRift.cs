using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Aetherdrift.Cinematic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aetherdrift.EditorTools
{
    /// <summary>
    /// The rupture: one line drawn on the globe, with a few splits. Everything that breaks reads this one line:
    /// the ground shader (as a map of distance and arrival time), the sections of crust that lift, the pits under them, and the ejecta.
    /// </summary>
    public static partial class CinematicBuilder
    {
        const float RiftReach = 1.18f;       // the map covers this many radians around RiftCentre
        const float RiftSeconds = 9f;        // how long the main line would need from one end to the other
        static Vector3 Lon(float lon, float lat) { lon *= Mathf.Deg2Rad; lat *= Mathf.Deg2Rad; return new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon)); }
        static readonly Vector3 RiftCentre = Lon(7, 38), RiftEast = Vector3.Cross(RiftCentre, Vector3.up).normalized, RiftNorth = Vector3.Cross(RiftEast, RiftCentre);

        sealed class Crack { public Vector3[] P; public float[] At; public float Weight; }       // At: seconds after the first light
        sealed class Section { public Vector3[] Front, Back; public float[] FrontAt; public float Thick, Deep; public Vector3 Pivot, Axis, Up; }

        static Vector3[] Spline(params float[] lonlat)
        {
            var c = Enumerable.Range(0, lonlat.Length / 2).Select(i => Lon(lonlat[i * 2], lonlat[i * 2 + 1])).ToArray(); var o = new List<Vector3>();
            for (int i = 0; i + 1 < c.Length; i++) for (int k = 0; k < 40; k++)
            {
                Vector3 a = c[Mathf.Max(0, i - 1)], b = c[i], d = c[i + 1], e = c[Mathf.Min(c.Length - 1, i + 2)]; float t = k / 40f;
                o.Add((.5f * (2 * b + (d - a) * t + (2 * a - 5 * b + 4 * d - e) * t * t + (3 * b - a - 3 * d + e) * t * t * t)).normalized);
            }
            o.Add(c[^1]); return Resample(o, .0016f);
        }
        static Vector3[] Resample(IReadOnlyList<Vector3> p, float step, int count = 0)
        {
            var len = new float[p.Count]; for (int i = 1; i < p.Count; i++) len[i] = len[i - 1] + (p[i] - p[i - 1]).magnitude; int n = count > 0 ? count : Mathf.Max(8, Mathf.CeilToInt(len[^1] / step)); var o = new Vector3[n]; int j = 0;
            for (int i = 0; i < n; i++) { float x = len[^1] * i / (n - 1f); while (j + 2 < p.Count && len[j + 1] < x) j++; o[i] = Vector3.Lerp(p[j], p[j + 1], Mathf.InverseLerp(len[j], len[j + 1], x)).normalized; }
            return o;
        }
        /// <summary>Rock tears in straight runs and sudden turns, so the wander is a sum of kinked lines, not of waves.</summary>
        static Vector3[] Jag(Vector3[] p, float seed, float amount, bool pinned)
        {
            float Kink(float x, float s) { int i = Mathf.FloorToInt(x); float H(int k) { float v = Mathf.Sin(k * 127.1f + s * 311.7f) * 43758.547f; return (v - Mathf.Floor(v)) * 2 - 1; } return Mathf.Lerp(H(i), H(i + 1), x - i); }
            var o = new Vector3[p.Length]; float at = 0;
            for (int i = 0; i < p.Length; i++)
            {
                if (i > 0) at += (p[i] - p[i - 1]).magnitude; var t = (p[Mathf.Min(i + 3, p.Length - 1)] - p[Mathf.Max(0, i - 3)]).normalized; var side = Vector3.Cross(p[i], t).normalized;
                float w = Kink(at * 11, seed) * .020f + Kink(at * 27, seed + 1) * .0105f + Kink(at * 66, seed + 2) * .0052f + Kink(at * 160, seed + 3) * .0024f + Kink(at * 390, seed + 4) * .0011f;
                float e = i / (p.Length - 1f); if (pinned) w *= Mathf.Clamp01(e * 14) * Mathf.Clamp01((1 - e) * 14); o[i] = (p[i] + side * w * amount).normalized;
            }
            return o;
        }
        static int Closest(Vector3[] p, Vector3 q) { int b = 0; for (int i = 1; i < p.Length; i++) if ((p[i] - q).sqrMagnitude < (p[b] - q).sqrMagnitude) b = i; return b; }

        static (Crack main, List<Crack> all, List<Section> sections) Rift()
        {
            var line = Jag(Spline(2.5f, 5, 4, 12, 5, 23, 6.5f, 31, 7, 36.5f, 6.7f, 41, 8.2f, 44.2f, 7.4f, 49, 4.4f, 54.5f, 4, 61, 9, 68, 19, 73), 3, 1, false);
            int first = Closest(line, Lon(6.7f, 40.4f)); // It opens in several places, each on its own, and the lengths grow until they meet: where along the line, and how long after the first.
            var starts = new (int at, float wait)[] { (first, 0), (Closest(line, Lon(7.6f, 47.6f)), .5f), (Closest(line, Lon(6.4f, 33.4f)), .9f), (Closest(line, Lon(4.4f, 55)), 1.4f), (Closest(line, Lon(5, 25)), 2.1f), (Closest(line, Lon(8, 67)), 2.8f), (Closest(line, Lon(3.6f, 11)), 3.4f) };
            var main = new Crack { P = line, At = line.Select((_, i) => starts.Min(o => o.wait + Mathf.Abs(i - o.at) / (line.Length - 1f) * RiftSeconds * 2.6f)).ToArray(), Weight = 1 };
            var all = new List<Crack> { main };
            Crack Split(float seed, float weight, float speed, Vector3[] p)
            {
                int root = Closest(line, p[0]); p[0] = line[root]; p = Jag(Resample(p, .0016f), seed, .8f, true); float start = main.At[root] + .5f; var c = new Crack { P = p, At = p.Select((_, i) => start + i * .0016f / speed).ToArray(), Weight = weight }; all.Add(c); return c;
            }
            // Some start at the line, some far from it and run in to join it.
            void Lone(float seed, float weight, float speed, float wait, float from, Vector3[] p) { var c = Split(seed, weight, speed, p); int o = (int)(from * (c.P.Length - 1)); for (int i = 0; i < c.At.Length; i++) c.At[i] = wait + Mathf.Abs(i - o) * .0016f / speed; }
            Lone(11, .85f, .050f, .7f, .45f, Spline(6.9f, 37.2f, 2.6f, 35.6f, -2.5f, 36.4f, -7, 34.8f)); Lone(17, .80f, .045f, 1.2f, .70f, Spline(7.0f, 39.4f, 10.4f, 38.0f, 13.6f, 39.2f, 17.4f, 37.4f)); Lone(19, .75f, .050f, 1.7f, .60f, Spline(7.6f, 43.2f, 11.2f, 44.6f, 13.8f, 43.6f, 17.6f, 45.8f));
            Lone(29, .70f, .045f, .9f, .55f, Spline(6.8f, 41.6f, 3.4f, 41.4f, .6f, 42.8f, -3.4f, 42.0f)); Lone(37, .60f, .045f, 2.0f, .40f, Spline(11.0f, 38.2f, 12.2f, 35.4f, 11.2f, 33.0f, 13.0f, 30.6f));
            Split(23, .42f, .045f, Spline(5, 22, 10.5f, 19.5f, 15, 20)); Split(31, .40f, .05f, Spline(4.1f, 58, -1, 59.4f, -6, 58.5f)); Split(47, .3f, .04f, Spline(4.2f, 13.5f, 0, 15.5f, -3, 15));
            // Sections of crust between the line and a crack behind it.
            var sections = new List<Section>();
            void Cut(Vector3[] back, float seed, float thick, float deep)
            {
                int a = Closest(line, back[0]), b = Closest(line, back[^1]); back[0] = line[a]; back[^1] = line[b]; back = Jag(Resample(back, .0016f), seed, 1.0f, true); back[0] = line[a]; back[^1] = line[b];
                var front = a < b ? line[a..(b + 1)] : line[b..(a + 1)].Reverse().ToArray(); var at = a < b ? main.At[a..(b + 1)] : main.At[b..(a + 1)].Reverse().ToArray();
                all.Add(new Crack { P = back, At = back.Select((_, i) => 1.6f + 4.2f * Mathf.Min(i, back.Length - 1 - i) / (back.Length * .5f)).ToArray(), Weight = .34f });
                var hinge = back[back.Length / 2]; var axis = (back[back.Length * 7 / 10] - back[back.Length * 3 / 10]).normalized; var mid = front[front.Length / 2]; if (Vector3.Dot(Vector3.Cross(axis, mid - hinge), hinge) < 0) axis = -axis;
                sections.Add(new Section { Front = front, Back = back, FrontAt = at, Thick = thick, Deep = deep, Pivot = hinge * .97f, Axis = axis, Up = (mid + hinge).normalized });
            }
            Cut(Spline(6.7f, 36.6f, 15, 36.6f, 26, 40, 31, 48, 26, 57, 15, 62, 5.2f, 63.5f), 61, .075f, .115f);
            Cut(Spline(8, 43.4f, 3.5f, 44.2f, 0.2f, 47.6f, 1.2f, 51.2f, 5.6f, 52.8f), 73, .050f, .080f);
            Cut(Spline(5.2f, 25, 9.8f, 27, 11.3f, 31, 7, 35.2f), 89, .045f, .070f);
            return (main, all, sections);
        }

        static Vector2 RiftPlane(Vector3 d) { float c = Mathf.Clamp(Vector3.Dot(d, RiftCentre), -1, 1), th = Mathf.Acos(c); var t = d - RiftCentre * c; float m = t.magnitude; return m < 1e-7f ? Vector2.zero : new Vector2(Vector3.Dot(t, RiftEast), Vector3.Dot(t, RiftNorth)) / m * th; }
        static Vector3 RiftUnplane(Vector2 q) { float th = q.magnitude; return th < 1e-7f ? RiftCentre : (RiftCentre * Mathf.Cos(th) + (RiftEast * q.x + RiftNorth * q.y) / th * Mathf.Sin(th)).normalized; }

        /// <summary>Two maps around the rupture. Line: signed distance to it, its arrival, distance to the splits, their arrival. Hole: distance to the edge of the loose sections, negative inside.</summary>
        static (Texture2D line, Texture2D hole) RiftMaps(Crack main, List<Crack> all, List<Section> sections)
        {
            const int N = 1536, B = 16; var a = new ushort[N * N * 4]; var h = new ushort[N * N]; var splits = all.Skip(1).ToList();
            var polys = sections.Select(s => s.Front.Concat(s.Back.Reverse()).Select(RiftPlane).ToArray()).ToList();
            Parallel.For(0, N / B, by =>
            {
                var near = new List<(Crack c, int i)>(); var holes = new List<(Vector2 a, Vector2 b)>();
                for (int bx = 0; bx < N / B; bx++)
                {
                    Vector2 At(float x, float y) => new Vector2((x + .5f) / N * 2 - 1, (y + .5f) / N * 2 - 1) * RiftReach;
                    var mid = RiftUnplane(At(bx * B + B * .5f, by * B + B * .5f)); float slack = B * 1.6f * 2 * RiftReach / N; near.Clear(); holes.Clear();
                    foreach (var group in new[] { new List<Crack> { main }, splits })
                    {
                        float best = 9; foreach (var c in group) foreach (var p in c.P) best = Mathf.Min(best, (p - mid).magnitude);
                        foreach (var c in group) for (int i = 0; i + 1 < c.P.Length; i++) if ((c.P[i] - mid).magnitude < best + slack * 2.2f) near.Add((c, i));
                    }
                    var m2 = At(bx * B + B * .5f, by * B + B * .5f); float hb = 9; foreach (var q in polys) foreach (var p in q) hb = Mathf.Min(hb, (p - m2).magnitude);
                    foreach (var q in polys) for (int i = 0; i < q.Length; i++) if ((q[i] - m2).magnitude < hb + slack * 2.2f) holes.Add((q[i], q[(i + 1) % q.Length]));
                    for (int y = by * B; y < by * B + B; y++) for (int x = bx * B; x < bx * B + B; x++)
                    {
                        var q = At(x, y); var d = RiftUnplane(q); float m = 9, s = 9, sm = 1, tm = 0, ts = 0;
                        foreach (var (c, i) in near)
                        {
                            Vector3 p0 = c.P[i], e = c.P[i + 1] - p0; float u = Mathf.Clamp01(Vector3.Dot(d - p0, e) / Mathf.Max(e.sqrMagnitude, 1e-12f)); float r = (d - p0 - e * u).magnitude, t = Mathf.Lerp(c.At[i], c.At[i + 1], u);
                            if (c == main) { if (r < m) { m = r; tm = t; sm = Vector3.Dot(Vector3.Cross(p0, e), d - p0) < 0 ? 1 : -1; } } else { r /= Mathf.Lerp(.55f, 1f, c.Weight); if (r < s) { s = r; ts = t; } }
                        }
                        int k = (y * N + x) * 4; a[k] = Mathf.FloatToHalf(m * sm); a[k + 1] = Mathf.FloatToHalf(tm); a[k + 2] = Mathf.FloatToHalf(s); a[k + 3] = Mathf.FloatToHalf(ts);
                        float w = 9; foreach (var (p, r) in holes) { var e = r - p; float u = Mathf.Clamp01(Vector2.Dot(q - p, e) / Mathf.Max(e.sqrMagnitude, 1e-12f)); w = Mathf.Min(w, (q - p - e * u).magnitude); }
                        foreach (var poly in polys) { bool inside = false; for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++) if ((poly[i].y > q.y) != (poly[j].y > q.y) && q.x < (poly[j].x - poly[i].x) * (q.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) inside = !inside; if (inside) { w = -w; break; } }
                        h[y * N + x] = Mathf.FloatToHalf(w);
                    }
                }
            });
            Texture2D Save(string name, TextureFormat f, ushort[] data) { var t = new Texture2D(N, N, f, false, true) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; t.SetPixelData(data, 0); t.Apply(false, true); return Keep(t, name + ".asset"); }
            return (Save("RiftLine", TextureFormat.RGBAHalf, a), Save("RiftHole", TextureFormat.RHalf, h));
        }

        // ---- Loose crust ---------------------------------------------------

        /// <summary>Adds a grid of points with smooth normals. The side it shows is the one that faces "towards" at its middle.</summary>
        static void Patch(Buffer b, Vector3[,] p, Vector3 towards, Func<int, int, Vector4> one, Func<int, int, Vector4> two)
        {
            int U = p.GetLength(0), V = p.GetLength(1), at = b.Count; Vector3 N(int i, int j) => Vector3.Cross(p[Mathf.Min(i + 1, U - 1), j] - p[Mathf.Max(i - 1, 0), j], p[i, Mathf.Min(j + 1, V - 1)] - p[i, Mathf.Max(j - 1, 0)]);
            var sum = Vector3.zero; for (int i = U / 5; i < U * 4 / 5; i++) for (int j = 0; j < V; j++) sum += N(i, j); bool flip = Vector3.Dot(sum, towards) < 0;
            for (int i = 0; i < U; i++) for (int j = 0; j < V; j++) { var n = N(i, j); n = n.sqrMagnitude < 1e-20f ? towards : n.normalized; b.Add(p[i, j], flip ? -n : n, one(i, j), two(i, j)); }
            for (int i = 0; i + 1 < U; i++) for (int j = 0; j + 1 < V; j++) { int q = at + i * V + j; if (flip) { b.Tri(q, q + 1, q + V); b.Tri(q + 1, q + V + 1, q + V); } else { b.Tri(q, q + V, q + 1); b.Tri(q + 1, q + V, q + V + 1); } }
        }

        static Mesh Crusts(List<Section> sections)
        {
            // one: kind (1 ground, 2 rock of a loose section, 3 pit), section, depth 0..1 through the crust, distance along.   two: arrival, across, 0, 0
            var b = new Buffer(2); const int U = 420, V = 84, ROWS = 36;
            for (int k = 0; k < sections.Count; k++)
            {
                var s = sections[k]; var f = Resample(s.Front, 0, U); var g = Resample(s.Back, 0, U); var at = Enumerable.Range(0, U).Select(i => s.FrontAt[Mathf.Min(i * s.FrontAt.Length / U, s.FrontAt.Length - 1)]).ToArray();
                Vector3 Flat(int i, float v) => Vector3.Slerp(f[i], g[i], v).normalized;
                float Body(int i) => Mathf.SmoothStep(0, 1, Mathf.Min(i, U - 1 - i) / (U * .16f)) * .8f + .2f;
                float Rough(Vector3 p, float q) => Noise(p * 14 + Vector3.one * q) + Noise(p * 37 + Vector3.one * q) * .5f + Noise(p * 95 + Vector3.one * q) * .25f;
                float Across(int j) => j / (V - 1f);
                // Broken shelves: harder layers stand out, softer ones fall back.
                float Shelf(Vector3 p, float z) { float t = z * 5 + Noise(p * 9) * 1.4f; float c = t - Mathf.Floor(t); return (c < .7f ? c / .7f : 1 - (c - .7f) / .3f); }
                foreach (bool pit in new[] { false, true })
                {
                    float kind = pit ? 3 : 2, depth = pit ? s.Deep : s.Thick;
                    float Floor(int i, float v) { var p = Flat(i, v); float r = Rough(p, pit ? 7 : 3); return depth * Body(i) * (1 + r * (pit ? .55f : .42f)); }
                    if (!pit) { var top = new Vector3[U, V]; for (int i = 0; i < U; i++) for (int j = 0; j < V; j++) top[i, j] = Flat(i, Across(j)); Patch(b, top, s.Up, (i, j) => new Vector4(1, k, 0, 0), (i, j) => new Vector4(at[i], Across(j), 0, 0)); }
                    var under = new Vector3[U, V]; for (int i = 0; i < U; i++) for (int j = 0; j < V; j++) under[i, j] = Flat(i, Across(j)) * (1 - Floor(i, Across(j))); Patch(b, under, pit ? s.Up : -s.Up, (i, j) => new Vector4(kind, k, 1, i / (U - 1f)), (i, j) => new Vector4(at[i], Across(j), 0, 0));
                    foreach (int side in new[] { 0, 1 })
                    {
                        var wall = new Vector3[U, ROWS]; for (int i = 0; i < U; i++) for (int r = 0; r < ROWS; r++)
                        {
                            float z = r / (ROWS - 1f); var edge = Flat(i, side); var inward = (Flat(i, side == 0 ? .1f : .9f) - edge).normalized; var here = edge * (1 - z * depth * 1.6f); float cut = Mathf.Sin(z * Mathf.PI) * (.003f * Shelf(here, z) + .007f * (Rough(here * 1.3f, 11 + k) + Noise(here * 210) * .16f + .5f)) * Body(i); wall[i, r] = (edge + inward * cut * (pit ? -.6f : 1)).normalized * (1 - Floor(i, side) * z);
                        }
                        var look = (Flat(U / 2, side == 0 ? .2f : .8f) - Flat(U / 2, side)).normalized * (pit ? 1 : -1); Patch(b, wall, look, (i, r) => new Vector4(kind, k, r / (ROWS - 1f), i / (U - 1f)), (i, r) => new Vector4(at[i], side, 0, 0));
                    }
                }
            }
            return b.Make("Crust", 2.4f);
        }

        // ---- What rises from the line --------------------------------------

        static float Force(float s) => Mathf.SmoothStep(0, 1, s / .12f) * Mathf.SmoothStep(0, 1, (1 - s) / .10f) * Mathf.Lerp(.30f, 1.0f, Mathf.Pow(Mathf.Clamp01(Mathf.PerlinNoise(s * 9.3f + 2.1f, 4.4f) * 1.25f), 1.6f)) * Mathf.Lerp(.7f, 1.15f, Mathf.SmoothStep(.25f, .7f, s));

        /// <summary>Points on ballistic paths. Threads leave one place in one direction, one point after another, so they draw arcs; the rest makes the curtain between them.</summary>
        static Mesh Ejecta(Crack main)
        {
            var b = new Buffer(2); int n = main.P.Length; bool drop = false;      // the numbers of what is left out are still drawn: the stars and windows after it depend on them
            void Point(float s, Vector3 way, float speed, float wait, float size, float light)
            {
                int i = Mathf.Clamp(Mathf.RoundToInt(s * (n - 1)), 0, n - 1); var p = main.P[i]; var v = way.normalized * speed; int q = b.Count; float seed = R(); if (drop) return;
                foreach (var c in new[] { new Vector2(-1, -1), new Vector2(-1, 1), new Vector2(1, 1), new Vector2(1, -1) }) b.Add(p, v, new Vector4(c.x, c.y, size, light), new Vector4(main.At[i] + wait, seed, s, 0)); b.Tri(q, q + 1, q + 2); b.Tri(q, q + 2, q + 3);
            }
            Vector3 Lean(float s, float amount) { int i = Mathf.Clamp(Mathf.RoundToInt(s * (n - 1)), 1, n - 2); var p = main.P[i]; var t = (main.P[Mathf.Min(i + 6, n - 1)] - main.P[Mathf.Max(i - 6, 0)]).normalized; var side = Vector3.Cross(p, t); return p + side * Gauss() * amount + t * Gauss() * amount * .8f; }
            for (int j = 0; j < 120; j++)
            {
                float s = R(.02f, .98f), f = Force(s); if (R() > f + .1f) continue; var way = Lean(s, .13f); float speed = .040f * f * Mathf.Pow(R(.45f, 1f), .8f), spread = R(.010f, .034f), from = R(0, 5f), length = R(4f, 10f); int count = (int)(R(150, 420) * (.4f + f));
                drop = j % 10 >= 2; for (int i = 0; i < count; i++) Point(s + Gauss() * .0025f, way + new Vector3(Gauss(), Gauss(), Gauss()) * spread, speed * R(.90f, 1.06f), .3f + from + length * R(), .0008f * Mathf.Pow(1 - R(0, .995f), -.30f), R(.18f, .55f));
            }
            for (int i = 0; i < 90000; i++)
            {
                float s = R(.01f, .99f), f = Force(s) * (1 + Noise(new Vector3(s * 130, 0, 3)) * .9f); if (R() > f * 1.4f) continue; drop = i % 10 >= 3;
                Point(s, Lean(s, .05f + .08f * R() * R()), .030f * f * Mathf.Pow(R(), .8f), .2f + 13f * R(), .0009f * Mathf.Pow(1 - R(0, .995f), -.32f), R(.3f, .9f));
            }
            Debug.Log($"AETHERDRIFT ejecta {b.Count / 4} points"); return b.Make("Ejecta", 2.4f);
        }

        /// <summary>Finer dust than points can show: thin sheets standing on the line.</summary>
        static Mesh Sheets(Crack main)
        {
            var b = new Buffer(1); const int ROWS = 20; int n = main.P.Length;
            for (int layer = 0; layer < 5; layer++)
            {
                int at = b.Count, cols = 0; float lean = (layer - 2) * .13f;
                for (int i = 0; i < n; i += 2)
                {
                    float s = i / (n - 1f); var p = main.P[i]; var t = (main.P[Mathf.Min(i + 9, n - 1)] - main.P[Mathf.Max(i - 9, 0)]).normalized; var side = Vector3.Cross(p, t).normalized; float f = Force(s) * (1 + Noise(new Vector3(s * 60, layer * 3, 8)) * .8f);
                    for (int r = 0; r < ROWS; r++) b.Add(p, (p + side * (lean + Noise(new Vector3(s * 24, layer * 5, 1)) * .3f)), new Vector4(s, r / (ROWS - 1f), f, main.At[i] + layer * .23f)); cols++;
                }
                for (int i = 0; i + 1 < cols; i++) for (int r = 0; r + 1 < ROWS; r++) { int q = at + i * ROWS + r; b.Tri(q, q + 1, q + ROWS); b.Tri(q + 1, q + ROWS + 1, q + ROWS); }
            }
            return b.Make("Sheets", 2.4f);
        }

        /// <summary>The debris arc. It has no edges: every count falls off smoothly in all directions.</summary>
        static Vector3 ArcPlace(out float speed, out float a)
        {
            a = Gauss() * 1.45f; float wide = .018f + .030f * Mathf.Exp(-a * a * .9f) + .025f * Mathf.Abs(a), r = 1.52f + .17f * a + Gauss() * wide * (1 + .5f * Mathf.PerlinNoise(a * 5 + 9, 2)); if (R() < .12f) r += Mathf.Abs(Gauss()) * .35f; r = Mathf.Max(r, 1.10f);
            speed = .013f * Mathf.Pow(r, -1.5f); return new Vector3(Mathf.Cos(a) * r, Gauss() * .028f * (1 + .8f * Mathf.Abs(a)), Mathf.Sin(a) * r);
        }
        /// <summary>The first debris arc is gone, but its random numbers are still drawn, so the windows, stars and settlements after it stay where they were.</summary>
        static void SpentDraws()
        {
            for (int i = 0; i < 5200; i++) { ArcPlace(out _, out _); R(); R(); for (int k = 0; k < 6; k++) { R(); Gauss(); Gauss(); Gauss(); } }
            for (int i = 0; i < 90000; i++) { var p = ArcPlace(out _, out _); if (Noise(p * 6) + Noise(p * 17) * .6f < R(-.65f, .45f)) continue; R(); R(); R(); }
        }
    }
}
