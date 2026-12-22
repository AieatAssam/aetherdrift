using System.Collections.Generic;
using UnityEngine;

namespace Aetherdrift.EditorTools
{
    /// <summary>Everything about a chapter's picture that is not a rule: its sky, its light, its air and what hangs behind it.</summary>
    public sealed class Look
    {
        public string Name, Scene;
        /// <summary>The visible star's glare, and the colour its light leaves on the hull.</summary>
        public Color Flare, Key, Bounce;
        public float FlareSize = 330f, KeyPower = 6.2f, BouncePower = 1f, Reflections = 1.1f, Exposure = .25f, Contrast = 14f, Saturation = 8f;
        public Color AmbientSky, AmbientEquator, AmbientGround;
        /// <summary>The colour that catches the edge of every hull.</summary>
        public Color Rim;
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
                Name = "shallows", Scene = "EmeraldShallows", Flare = C(1.5f, .74f, .33f), Key = C(1f, .91f, .81f), Bounce = C(.30f, .80f, .72f),
                AmbientSky = C(.030f, .085f, .070f), AmbientEquator = C(.022f, .040f, .048f), AmbientGround = C(.014f, .012f, .026f), Rim = C(.02f, .24f, .17f),
                Gas = new[] { (C(.004f, .055f, .042f), C(.03f, .30f, .21f), .10f), (C(.010f, .016f, .060f), C(.05f, .12f, .32f), .09f), (C(.050f, .018f, .006f), C(.40f, .19f, .07f), .07f) },
                Pocket = (C(.003f, .035f, .030f), C(.13f, .44f, .30f), .85f), Behind = Backdrop.GasGiant
            },
            // Chapter 2. Thick gold cloud, furnace light from below, embers everywhere.
            new Look
            {
                Name = "drift", Scene = "AmberDrift", Flare = C(1.7f, .80f, .30f), FlareSize = 380f, Key = C(1f, .84f, .66f), KeyPower = 5.6f, Bounce = C(.95f, .48f, .20f), BouncePower = 1.25f,
                AmbientSky = C(.075f, .046f, .024f), AmbientEquator = C(.052f, .030f, .018f), AmbientGround = C(.040f, .018f, .010f), Rim = C(.26f, .115f, .030f), Reflections = 1f, Saturation = 2f,
                Gas = new[] { (C(.050f, .024f, .008f), C(.42f, .22f, .08f), .12f), (C(.040f, .012f, .008f), C(.32f, .10f, .05f), .10f), (C(.030f, .022f, .014f), C(.30f, .22f, .12f), .09f) },
                Pocket = (C(.040f, .020f, .008f), C(.55f, .30f, .11f), .9f), Dust = C(1f, .82f, .55f, .40f), Embers = 110, Behind = Backdrop.Moon, SunTint = new Vector3(27f, 19f, 11.5f)
            },
            // Chapter 3. A dead white star, black shadows, almost no air to soften anything.
            new Look
            {
                Name = "rim", Scene = "IndigoRim", Flare = C(.55f, .66f, 1.0f), FlareSize = 230f, Key = C(.88f, .93f, 1f), KeyPower = 7.4f, Bounce = C(.24f, .26f, .70f), BouncePower = .55f,
                AmbientSky = C(.016f, .018f, .050f), AmbientEquator = C(.012f, .013f, .034f), AmbientGround = C(.010f, .009f, .026f), Rim = C(.05f, .06f, .24f), Contrast = 18f, Saturation = 0f,
                Gas = new[] { (C(.004f, .004f, .020f), C(.05f, .06f, .20f), .035f) }, GasPerShell = 3,
                Pocket = (C(.004f, .004f, .020f), C(.10f, .11f, .34f), .5f), Dust = C(.80f, .86f, 1f, .30f), Embers = 0, Behind = Backdrop.DeadStar, SunTint = new Vector3(24f, 25f, 28f)
            },
            // Chapter 4. Home. Our own Sun, our own galaxy, and what is left of Earth.
            new Look
            {
                Name = "harbour", Scene = "Harbour", Flare = C(1.0f, .86f, .66f), FlareSize = 260f, Key = C(1f, .96f, .90f), KeyPower = 7f, Bounce = C(.80f, .36f, .20f), BouncePower = .6f,
                AmbientSky = C(.022f, .021f, .022f), AmbientEquator = C(.020f, .016f, .014f), AmbientGround = C(.024f, .012f, .008f), Rim = C(.16f, .09f, .05f), Contrast = 16f, Saturation = 2f,
                Gas = new (Color, Color, float)[0], GasPerShell = 0,
                Pocket = (C(.012f, .010f, .008f), C(.20f, .16f, .12f), .6f), Dust = C(1f, .94f, .86f, .30f), Embers = 20, Behind = Backdrop.Earth, SunTint = new Vector3(27f, 25.6f, 23.5f)
            }
        };

        public static Look Named(string name) => System.Array.Find(All, l => l.Name == name) ?? throw new KeyNotFoundException("No look called " + name);
    }
}
