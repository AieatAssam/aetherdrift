using System.Collections.Generic;
using UnityEngine;

namespace Aetherdrift.EditorTools
{
    /// <summary>Everything about a chapter's picture that is not a rule: its sky, its light, its air and what hangs behind it.</summary>
    public sealed class Look
    {
        public string Name, Scene;
        /// <summary>Place the chapter opens at. Only previews need it.</summary>
        public string Start = "";
        /// <summary>Where the hard light comes from, as pitch and yaw. Swung away from the visible star so it rakes across what the chapter is about.</summary>
        /// <summary>Where the visible star stands. Keep Art/Sky/looks.json within a few degrees of it, because the clouds are lit by it.</summary>
        public Vector2 SunAt = new Vector2(-3.6f, 9f);
        public Vector3 ToSun => Quaternion.Euler(SunAt.x, SunAt.y, 0) * Vector3.forward;
        public Vector2 KeyFrom = new Vector2(-28f, -76f);
        public Vector3 ToKey => Quaternion.Euler(KeyFrom.x, KeyFrom.y, 0) * Vector3.forward;
        /// <summary>Where the soft second light comes from: the gas, or the Earth below. It keeps the shadow side of a friend from being a black shape.</summary>
        public Vector3 BounceFrom = new Vector3(.7f, .25f, -.65f);
        public float SkyLevel = 1f;
        /// <summary>A thin light from beyond the ship: the lit gas, the Quay, the day side of Earth. It draws her outline.</summary>
        public Vector3 BackFrom = new Vector3(-.35f, .30f, .88f); public Color Back = new Color(.5f, .8f, .75f); public float BackPower = .8f;
        /// <summary>The visible star's glare, and the colour its light leaves on the hull.</summary>
        public Color Flare, Key, Bounce;
        public float FlareSize = 330f, KeyPower = 6.2f, BouncePower = 1f, Reflections = 1.1f, Exposure = .25f, Contrast = 14f, Saturation = 8f;
        public Color AmbientSky, AmbientEquator, AmbientGround;
        /// <summary>The colour that catches the edge of every hull.</summary>
        public Color Rim;
        /// <summary>What the sky itself lays on the Vesper, so that she is a silhouette and never a hole. Zero where the gas already does it.</summary>
        public Vector3 HullFill;
        /// <summary>Thin gas near the camera, three tints, each a dark and a bright. Amount 0 leaves the air clear.</summary>
        public (Color dark, Color bright, float density)[] Gas;
        public int GasPerShell = 7;
        public (Color dark, Color bright, float density) Pocket;
        public Color Dust = new Color(.75f, .95f, .88f, .35f);
        public int Embers = 30;
        public Backdrop Behind;
        /// <summary>Colour of the star in the reflection map, in the units the sky is baked in.</summary>
        public Vector3 SunTint = new Vector3(26f, 20.3f, 14.3f);

        public enum Backdrop { GasGiant, Moon, DeadStar, Earth }

        static Color C(float r, float g, float b, float a = 1) => new Color(r, g, b, a);

        public static readonly Look[] All =
        {
            // Chapter 1. Thin emerald gas, a warm star, a banded giant.
            new Look
            {
                Name = "shallows", Scene = "EmeraldShallows", SunAt = new Vector2(-3.8f, 17f), Flare = C(1.5f, .74f, .33f), Key = C(1f, .91f, .81f), Bounce = C(.30f, .80f, .72f),
                AmbientSky = C(.030f, .085f, .070f), AmbientEquator = C(.022f, .040f, .048f), AmbientGround = C(.014f, .012f, .026f), Rim = C(.02f, .24f, .17f),
                Gas = new[] { (C(.004f, .055f, .042f), C(.03f, .30f, .21f), .10f), (C(.010f, .016f, .060f), C(.05f, .12f, .32f), .09f), (C(.050f, .018f, .006f), C(.40f, .19f, .07f), .07f) },
                Pocket = (C(.003f, .035f, .030f), C(.13f, .44f, .30f), .85f), Behind = Backdrop.GasGiant
            },
            // Chapter 2. Thick gold cloud, furnace light from below, embers everywhere.
            new Look
            {
                Name = "drift", Scene = "AmberDrift", Start = "outer_wrecks", SunAt = new Vector2(-3f, 36f), KeyFrom = new Vector2(-24f, 112f), Flare = C(1.7f, .80f, .30f), FlareSize = 380f, Key = C(1f, .84f, .66f), KeyPower = 6.4f, Bounce = C(.52f, .78f, .84f), BouncePower = 1.25f, BounceFrom = new Vector3(-.80f, .30f, -.55f), Back = C(1f, .74f, .46f), BackPower = 1f,
                AmbientSky = C(.075f, .046f, .024f), AmbientEquator = C(.052f, .030f, .018f), AmbientGround = C(.040f, .018f, .010f), Rim = C(.26f, .115f, .030f), Reflections = 1f, Saturation = 2f,
                Gas = new[] { (C(.050f, .024f, .008f), C(.42f, .22f, .08f), .12f), (C(.040f, .012f, .008f), C(.32f, .10f, .05f), .10f), (C(.030f, .022f, .014f), C(.30f, .22f, .12f), .09f) },
                Pocket = (C(.040f, .020f, .008f), C(.55f, .30f, .11f), .9f), Dust = C(1f, .82f, .55f, .40f), Embers = 110, Behind = Backdrop.Moon, SunTint = new Vector3(27f, 19f, 11.5f)
            },
            // Chapter 3. A dead white star, black shadows, almost no air to soften anything.
            new Look
            {
                Name = "rim", Scene = "IndigoRim", Start = "quay_near", SunAt = new Vector2(-4.6f, 14f), KeyFrom = new Vector2(-58f, -98f), Flare = C(.62f, .70f, 1.0f), FlareSize = 130f, Key = C(.88f, .93f, 1f), KeyPower = 6.0f, Bounce = C(.36f, .40f, .66f), BouncePower = .55f, BackFrom = new Vector3(.12f, -.58f, .80f), Back = C(.66f, .76f, 1f), BackPower = 1.7f,
                AmbientSky = C(.016f, .018f, .050f), AmbientEquator = C(.012f, .013f, .034f), AmbientGround = C(.010f, .009f, .026f), Rim = C(.05f, .06f, .24f), Contrast = 18f, Saturation = 0f,
                Gas = new[] { (C(.004f, .004f, .020f), C(.05f, .06f, .20f), .035f) }, GasPerShell = 3,
                Pocket = (C(.004f, .004f, .020f), C(.10f, .11f, .34f), .5f), Dust = C(.80f, .86f, 1f, .30f), Embers = 0, Behind = Backdrop.DeadStar, HullFill = new Vector3(.0056f, .0067f, .0120f), SunTint = new Vector3(24f, 25f, 28f)
            },
            // Chapter 4. Home. Our own Sun, our own galaxy, and what is left of Earth.
            new Look
            {
                Name = "harbour", Scene = "Harbour", Start = "moons_shadow", Flare = C(1.0f, .86f, .66f), FlareSize = 260f, Key = C(1f, .96f, .90f), KeyPower = 7f, Bounce = C(.52f, .66f, .84f), BouncePower = 1.5f, BounceFrom = new Vector3(.30f, -.62f, -.55f), SkyLevel = .55f, Exposure = .60f, BackFrom = new Vector3(-.42f, -.44f, .79f), Back = C(.62f, .76f, 1f), BackPower = 2.6f,
                AmbientSky = C(.022f, .021f, .022f), AmbientEquator = C(.020f, .016f, .014f), AmbientGround = C(.024f, .012f, .008f), Rim = C(.16f, .09f, .05f), Contrast = 16f, Saturation = 2f,
                Gas = new (Color, Color, float)[0], GasPerShell = 0,
                Pocket = (C(.012f, .010f, .008f), C(.20f, .16f, .12f), .6f), Dust = C(1f, .94f, .86f, .30f), Embers = 20, Behind = Backdrop.Earth, HullFill = new Vector3(.0105f, .0145f, .0225f), SunTint = new Vector3(27f, 25.6f, 23.5f)
            }
        };

        public static Look Named(string name) => System.Array.Find(All, l => l.Name == name) ?? throw new KeyNotFoundException("No look called " + name);
    }
}
