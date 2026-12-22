using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aetherdrift.EditorTools
{
    /// <summary>
    /// What stands at each place in Chapters 2 to 4. The ids are the rules' ids; everything else here is staging.
    /// Every model is in the Vesper's own units, so World is the one scale that keeps them true to each other.
    /// </summary>
    public static partial class ProjectBuilder
    {
        const float World = .66f;

        sealed class Site
        {
            public string Id, Name;
            /// <summary>Middle of the place; where the Vesper lies, and what the camera frames, measured from it.</summary>
            public Vector3 At, Anchor = new Vector3(2f, -2.2f, -5.5f), LookAt;
            public float Reach = 4f, Spin, View;
            public Vector3? Post = null;      // where a listening post goes; none if empty
            public Action<Transform> Build = _ => { };
        }

        static Transform Holder(Transform parent, string name, Vector3 at = default, Vector3 euler = default, float scale = 1f)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false);
            t.localPosition = at; t.localEulerAngles = euler; t.localScale = Vector3.one * scale; return t;
        }

        static Transform Put(Transform parent, string model, Vector3 at, Vector3 euler, float scale = World, bool lights = true, float farAt = .10f)
        {
            if (!File.Exists($"Art/Models/{ArtTwo.Parts[model][0].file}.bin")) return null;
            var g = ArtTwo.Place(parent, model, lights, farAt).transform; g.localPosition = at; g.localEulerAngles = euler; g.localScale = Vector3.one * scale; return g;
        }

        static Light Lamp(Transform parent, string name, Vector3 at, Color color, float power, float range)
        {
            var l = Holder(parent, name, at).gameObject.AddComponent<Light>(); l.type = LightType.Point; l.color = color; l.intensity = power; l.range = range; l.shadows = LightShadows.None; return l;
        }

        /// <summary>Someone cutting a hull: a white-hot point, its light on the plate beside it, and a fan of sparks.</summary>
        static void Torch(Transform parent, Vector3 at, Vector3 spray, float size)
        {
            var t = Holder(parent, "Torch", at); Lamp(t, "Torch light", spray.normalized * .35f, new Color(1f, .86f, .70f), 14f * size, 3.2f * size);
            var glare = Part(t, "Torch glare", Resources.GetBuiltinResource<Mesh>("Quad.fbx"), Mat("TorchGlare", Graph("Flare"), m => { m.SetColor("_Tint", new Color(2.2f, 1.5f, .9f)); m.renderQueue = 3100; }), default, default, 1.5f * size); glare.AddComponent<FaceCamera>();
            var sparks = Particles(t, "Sparks", Particle("Sparks", SoftDot(), new Color(9f, 5f, 2f, 1f)), 90, 1.5f); sparks.transform.localRotation = Quaternion.LookRotation(spray);
            var main = sparks.main; main.startSpeed = new ParticleSystem.MinMaxCurve(.5f, 2.2f); main.startSize = new ParticleSystem.MinMaxCurve(.012f, .035f); main.startLifetime = new ParticleSystem.MinMaxCurve(.5f, 1.6f); main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = sparks.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 52; shape.radius = .01f;
            var look = sparks.GetComponent<ParticleSystemRenderer>(); look.renderMode = ParticleSystemRenderMode.Stretch; look.velocityScale = .07f; look.lengthScale = 1.5f;
        }

        static readonly Vector3[] GuildSpots = { new Vector3(0, 0, 0), new Vector3(2.6f, .9f, -1.4f), new Vector3(-2.6f, -.5f, .8f), new Vector3(1.1f, -1.5f, 2.4f), new Vector3(-1.4f, 1.6f, -2.2f) };

        static List<Site> Sites(Material guild, Material boat, Material hull, Material nav, Material plume, Action<Vector3, Vector3, int, float> gas)
        {
            void Guild(Transform body)
            {
                for (int i = 0; i < GuildSpots.Length; i++)
                {
                    var ship = Holder(body, "Whisper " + i, GuildSpots[i], new Vector3(new[] { 0f, 5, -7, 3, -4 }[i], 118 + new[] { 0f, -13, 19, 31, -24 }[i], new[] { -8f, 6, -15, 11, 2 }[i]), new[] { 1.35f, .62f, .92f, .50f, .74f }[i]);
                    Socketed(ship, Ship(ship, "Whisper", guild), nav, plume);
                }
            }
            switch (look.Name)
            {
                case "drift": return new List<Site>
                {
                    new Site
                    {
                        Id = "outer_wrecks", Name = "The Outer Wrecks", At = new Vector3(8.4f, 8.4f, 30f), Anchor = new Vector3(-6.8f, -5.7f, -16.2f), Reach = 5f, Post = new Vector3(-3.2f, 2.2f, -1.5f),
                        Build = b =>
                        {
                            if (!ArtTwo.Parts.ContainsKey("WreckLiner")) return;
                            Put(b, "WreckLiner", new Vector3(1.6f, .6f, 1f), new Vector3(-14, 62, 22), World * 1.15f); Put(b, "WreckBow", new Vector3(-2.6f, -.5f, -1.2f), new Vector3(24, 205, -16)); Put(b, "WreckEngine", new Vector3(2.8f, -2.4f, -2.2f), new Vector3(40, 130, 30));
                        }
                    },
                    new Site
                    {
                        Id = "kiln", Name = "The Kiln", At = new Vector3(12f, -1.6f, 20f), Anchor = new Vector3(-5.5f, -.8f, -9f), Reach = 6f, Post = new Vector3(-4.6f, 3.2f, -2f),
                        Build = b =>
                        {
                            Put(b, "Kiln", new Vector3(0, .4f, 0), new Vector3(4, 118, -6), 1.05f);
                            Put(b, "CinderCrucible", new Vector3(-3.6f, -2.1f, -3.4f), new Vector3(-3, 48, 5)); Put(b, "CinderMaul", new Vector3(3.6f, 2.5f, 2.4f), new Vector3(8, 232, -9)); Put(b, "CinderCrow", new Vector3(-2.6f, 3.0f, 1.0f), new Vector3(-10, 150, 14), World * .85f);
                            Put(b, "CinderCrow", new Vector3(4.6f, -2.2f, -2.6f), new Vector3(6, 285, -12), World * .85f);
                            Lamp(b, "Kiln glow", new Vector3(0, -1f, -2f), new Color(1f, .50f, .22f), 16f, 13f);
                            Torch(b, new Vector3(-2.3f, .5f, -1.9f), new Vector3(-.7f, .5f, -.6f), 1.2f); Torch(b, new Vector3(1.4f, 1.5f, -1.7f), new Vector3(.5f, -.7f, -.8f), 1f); Torch(b, new Vector3(2.9f, -.5f, -1.8f), new Vector3(.8f, .15f, -.6f), .8f);
                            gas(new Vector3(12f, -1.6f, 20f), new Vector3(6, 2.6f, 5), 9, .8f);
                        }
                    },
                    new Site { Id = "guild_moorings", Name = "The Guild's Moorings", At = new Vector3(-2f, 3.6f, 26f), Reach = 3.8f, Spin = .15f, Post = new Vector3(2.2f, 2.2f, -1.9f), Build = Guild },
                    new Site
                    {
                        Id = "still", Name = "The Still", At = new Vector3(-14f, .6f, 19f), Anchor = new Vector3(4.5f, -2.6f, -7.5f), Reach = 5.5f, Post = new Vector3(4f, 3f, -2f),
                        Build = b => { var s = ArtTwo.PlaceStill(b).transform; s.localScale = Vector3.one * World; s.localRotation = Quaternion.Euler(3, 34, 0); Lamp(b, "Vigil light", new Vector3(-1, 5f, -6f), new Color(.92f, .90f, .84f), 60f, 15f); }
                    },
                    new Site
                    {
                        Id = "deep_fold", Name = "The Deep Fold", At = new Vector3(-6.5f, -1.4f, 11.5f), Anchor = new Vector3(.8f, .2f, -1.6f), Reach = 4f, Post = new Vector3(-2.4f, 2.2f, -2f),
                        Build = b =>
                        {
                            gas(new Vector3(-6.5f, -1.4f, 11.5f), new Vector3(4, 1.8f, 3), 16, 1f);
                            var r = Holder(b, "Refinery", new Vector3(-3.6f, 1.5f, 1.5f), new Vector3(6, 30, -5), World * .9f);
                            Put(r, "RefineryBody", default, default, 1f); var banked = Holder(r, "Banked"); Put(banked, "RefineryBanked", default, default, 1f); var running = Holder(r, "Running"); Put(running, "RefineryRunning", default, default, 1f);
                            Lamp(running, "Running glow", new Vector3(0, 1, 0), new Color(1f, .5f, .18f), 24f, 9f); running.gameObject.SetActive(false);
                        }
                    }
                };
                case "rim":
                {
                    // One arc of the nearest ring stands across the sector. A place is an angle along it.
                    var centre = new Vector3(0, -1.4f, 47f); float r = ArtTwo.QuayRadius * World;
                    Vector3 On(float deg, float gap = 0) => centre + new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad), 0, Mathf.Sin(deg * Mathf.Deg2Rad)) * (r + gap);
                    Site Dock(string id, string name, float deg, Action<Transform> build = null) => new Site
                    {
                        Id = id, Name = name, At = On(deg, 1.2f), Anchor = On(deg, 9.5f) - On(deg, 1.2f) + new Vector3(0, -1.2f, 0), LookAt = new Vector3(0, .6f, 0), Reach = 4.6f,
                        Post = On(deg, 5f) - On(deg, 1.2f) + new Vector3(2.5f, 2.6f, 0), Build = build ?? (_ => { })
                    };
                    return new List<Site>
                    {
                        Dock("quay_near", "The Near Docks", -140), Dock("quay_gantry", "The Fuel Gantry", -115),
                        Dock("quay_middle", "The Middle Docks", -90), Dock("quay_slips", "The Dry Slips", -65), Dock("quay_far", "The Far Docks", -40),
                        new Site
                        {
                            Id = "rival_ship", Name = "A Dark Hull", At = new Vector3(2f, 5.6f, 12f), Reach = 2.6f,
                            Build = b =>
                            {
                                foreach (var (flag, model) in new[] { ("rival_guild", ""), ("rival_alone", ""), ("rival_cinder", "CinderMaul") })
                                {
                                    var h = Holder(b, flag, default, new Vector3(4, 292, -7)); Set(h.gameObject.AddComponent<ShowWhen>(), ("flag", flag), ("unlessFlag", "now_threat_over"));
                                    if (model != "") { Put(h, model, default, default, World * .9f, false).gameObject.SetActive(false); continue; }
                                    var ship = Holder(h, "Whisper", default, default, 1.2f); Socketed(ship, Ship(ship, "Whisper", guild), nav, plume); ship.gameObject.SetActive(false);
                                }
                            }
                        }
                    };
                }
                case "harbour": return new List<Site>
                {
                    new Site
                    {
                        Id = "moons_shadow", Name = "The Moon's Shadow", At = new Vector3(-7f, .4f, 8f), Anchor = new Vector3(1.5f, -1f, -5f), Reach = 4.5f, Post = new Vector3(3f, 2.4f, 0),
                        Build = b =>
                        {
                            // Pieces of the Moon near enough to hide behind.
                            var stone = Hull("MoonStone", new Color(.135f, .13f, .125f), Color.black, Color.black, new Color(.03f, .025f, .02f), Color.black, .42f, 1f, "Rock"); var rng = new System.Random(4); float R(float x, float y) => Mathf.Lerp(x, y, (float)rng.NextDouble());
                            for (int i = 0; i < 26; i++)
                            {
                                bool big = i < 3; var at = big ? new[] { new Vector3(-5.4f, 1.9f, 4f), new Vector3(-2.0f, 6.4f, 7f), new Vector3(-5.5f, -2.4f, 1.2f) }[i] : new Vector3(R(-8, 5), R(-3.4f, 4.5f), R(0, 8));
                                Part(b, "Moon stone", Save(ArtTools.Model("Rock" + i % 4, out _)), stone, at, new Vector3(R(0, 360), R(0, 360), R(0, 360)), big ? new[] { 3.1f, 1.9f, 1.5f }[i] : Mathf.Lerp(.05f, .55f, Mathf.Pow(R(0, 1), 4f)), lit: true);
                            }
                        }
                    },
                    new Site
                    {
                        Id = "lantern_wreck", Name = "The Lantern", At = new Vector3(7f, 3.4f, 22f), Anchor = new Vector3(-3f, -4.3f, -10f), Reach = 7f, Post = new Vector3(-4f, 3f, -4f),
                        Build = b =>
                        {
                            var l = Holder(b, "Lantern", default, new Vector3(-14, 24, 9), 1.25f); Put(l, "LanternBroken", default, default, 1f); Put(l, "LanternDeadHalf", default, default, 1f); Put(l, "LanternHeart", default, new Vector3(0, 150, 0), .34f);
                            var on = Holder(l, "Light"); Lamp(on, "The Light", default, new Color(.80f, .90f, 1f), 900f, 70f);
                            var glare = Part(on, "Glare", Resources.GetBuiltinResource<Mesh>("Quad.fbx"), Mat("LanternGlare", Graph("Flare"), m => { m.SetColor("_Tint", new Color(.9f, 1.1f, 1.5f)); m.renderQueue = 3100; }), default, default, 22f); glare.AddComponent<FaceCamera>(); on.gameObject.SetActive(false);
                        }
                    },
                    new Site { Id = "harbour_guild", Name = "The Whispering Guild", At = new Vector3(-3f, 4.4f, 27f), Reach = 3.8f, Spin = .15f, Build = Guild },
                    new Site
                    {
                        Id = "harbour_cinder", Name = "The Cinder Scavengers", At = new Vector3(17f, -.6f, 17f), Reach = 5f,
                        Build = b =>
                        {
                            Put(b, "CinderCrucible", default, new Vector3(3, 236, -4), World * .8f);
                            var rng = new System.Random(9); float R(float x, float y) => Mathf.Lerp(x, y, (float)rng.NextDouble());
                            for (int i = 0; i < 8; i++) { float a = i * 2.4f, d = 2.2f + i * .62f; Put(b, i % 3 == 0 ? "CinderMaul" : "CinderCrow", new Vector3(Mathf.Cos(a) * d, R(-1.7f, 1.9f), Mathf.Sin(a) * d), new Vector3(R(-9, 9), 236 + R(-28, 28), R(-14, 14)), World * R(.42f, .62f), farAt: .30f); }
                        }
                    },
                    new Site { Id = "harbour_choir", Name = "The Quiet Choir", At = new Vector3(-17f, 2.6f, 23f), Reach = 4.5f, Build = b => { var s = ArtTwo.PlaceStill(b).transform; s.localScale = Vector3.one * World * .8f; s.localRotation = Quaternion.Euler(-4, 62, 5); Lamp(b, "Vigil light", new Vector3(1f, 4.5f, -6f), new Color(1f, .90f, .74f), 46f, 15f); } },
                    new Site
                    {
                        Id = "harbour_marguerite", Name = "The Marguerite", At = new Vector3(-1.5f, -1.6f, 6.5f), Reach = 1.7f,
                        Build = b => { var h = Holder(b, "Hull", default, new Vector3(6, 74, -8), .5f); Socketed(h, Ship(h, "Marguerite", boat), nav, plume); }
                    }
                };
            }
            return new List<Site>();
        }

        /// <summary>Things a chapter's rules drive that are not places: rings beyond the first, the walking shadow, the light that searches.</summary>
        static void Fixtures(Transform vesperModel, Material nav)
        {
            if (look.Name == "rim")
            {
                var quay = Holder(null, "The Long Quay", new Vector3(0, -1.4f, 47f), default, World);
                foreach (var (at, middle) in new[] { (-150f, "QuayBerths"), (-100f, "QuayRecordHall"), (-50f, "QuayBroken") }) ArtTwo.PlaceQuay(quay, at, "-QuayEnd", middle, "QuayEnd");
                ArtTwo.PlaceInGap(quay, -120f, 0, "Gantry"); ArtTwo.PlaceInGap(quay, -70f, 0, "Slips");
                // Ring after ring of them, each wider and further, none whole.
                foreach (var (centre, tilt, size, from, list) in new[]
                {
                    (new Vector3(26, 21, 175), new Vector3(9, 0, -9), 1.75f, -150f, "EBHBBHBBE  EHBBHBE  EBBHBE"), (new Vector3(-40, 26, 330), new Vector3(-14, 0, 11), 3.6f, -165f, "EBHBBHBBHBE   EBHBBHBBHBBE  EBHBE"),
                    (new Vector3(30, -64, 190), new Vector3(-13, 0, 8), 2.5f, -170f, "EBHBBHBBE   EHBBHBBHBE  EBBHBE")
                })
                {
                    var ring = ArtTwo.PlaceQuay(null, from, list.Select(c => c switch { 'B' => "QuayBerths", 'H' => "QuayRecordHall", 'E' => "QuayEnd", _ => "" }).ToArray()).transform;
                    ring.name = "Far ring"; ring.position = centre; ring.eulerAngles = tilt; ring.localScale = Vector3.one * size;
                    foreach (var lod in ring.GetComponentsInChildren<LODGroup>()) { var l = lod.GetLODs(); l[0].screenRelativeTransitionHeight = .98f; l[1].screenRelativeTransitionHeight = .0005f; lod.SetLODs(l); }
                }
                // The shadow is cast by something out of frame: a torn plate between the star and the place it covers.
                var shadow = Holder(null, "Shadow"); var toStar = look.ToKey;
                var plate = Part(shadow, "Caster", Save(TornPlate()), nav, toStar * 24f, Quaternion.LookRotation(toStar).eulerAngles, 9.5f); plate.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            }
            if (look.Name is "rim" or "harbour")
                foreach (var (flag, model) in new[] { ("core_ghost", "ModuleGhost"), ("core_apex", "ModuleApex"), ("core_broker", "ModuleBroker"), ("core_judas", "ModuleJudas") })
                {
                    var h = Holder(vesperModel, model); Set(h.gameObject.AddComponent<ShowWhen>(), ("flag", flag), ("unlessFlag", "")); ArtTwo.PlaceModule(h, model); h.GetChild(0).gameObject.SetActive(false);
                }
            // The mesh: small lamps strung through the dark from the Vesper to everyone who has joined.
            if (look.Name == "harbour")
            {
                var thread = Mat("MeshLamp", Graph("Lamp"), m => m.SetColor("_Tint", new Color(1.5f, 3.0f, 4.2f))); var bead = Resources.GetBuiltinResource<Mesh>("Sphere.fbx"); var from = new Vector3(-5.5f, 1.2f, 3f);
                foreach (var (faction, to) in new[] { ("guild", new Vector3(-3f, 3.6f, 26f)), ("cinder", new Vector3(16f, -.6f, 16f)), ("choir", new Vector3(-16f, 2.4f, 22f)), ("marguerite", new Vector3(-1.5f, -1.2f, 6.5f)) })
                {
                    var line = Holder(null, "Mesh_" + faction); int count = Mathf.RoundToInt(Vector3.Distance(from, to) / .8f);
                    for (int i = 1; i < count; i++) { float f = i / (float)count; Part(line, "Mesh lamp", bead, thread, Vector3.Lerp(from, to, f) + Vector3.up * (Mathf.Sin(f * Mathf.PI) * -1.1f + Mathf.Sin(i * 2.4f) * .10f), scale: i % 5 == 0 ? .34f : .20f); }
                    line.gameObject.SetActive(false);
                }
            }
            // The Hunters are never seen, and nothing of theirs is: no lamp, no beam. Where one is looking, light stops (SceneHooks).
        }

        static Mesh TornPlate()
        {
            const int n = 72; var v = new List<Vector3> { Vector3.zero }; var t = new List<int>();
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n, r = .82f + Fractal(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 2.3f, 4) * .7f; v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r)); t.AddRange(new[] { 0, 1 + i, 1 + (i + 1) % n, 0, 1 + (i + 1) % n, 1 + i }); }
            var m = new Mesh { name = "TornPlate" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }
    }
}
