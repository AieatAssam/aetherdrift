using UnityEngine;

namespace Aetherdrift.Cinematic
{
    /// <summary>The Apex, 76 s. The broken ring at full light over the dead Earth. Hard blue-white, hard cuts, always closer; then one stroke, and nothing.</summary>
    public sealed class EndingApex : EndingReel
    {
        public const float Fire = 45f, Stop = 46.4f;
        public override float Length => 76f;
        protected override float[] Cuts => cuts; static readonly float[] cuts = { 0, 5, 8, 11, 14, 17, 20, 23, 26, 29, 38, 42, 43, 44, 44.5f, Fire, Stop, 49.8f, 58.6f };
        public override bool Needs(int shot, string set) => set == "Before" ? shot == 0 : set == "After" ? shot > 0 && shot != 16 : false;

        EndingShip ring, half, heart, vesper, array, guest, bolt, bow, chapel; Transform ship, lantern; Renderer glare, flash, coreLight, first; Transform before, earth, lastEarth; Renderer[] belt;
        protected override void Bound()
        {
            ring = Ship("After", "Ring"); half = Ship("After", "Dead half"); heart = Ship("After", "Heart"); vesper = Ship("After", "Vesper"); array = Ship("After", "Array"); guest = Ship("After", "Marguerite"); bolt = Ship("After", "Bolt"); bow = Ship("After", "Bow lamp"); chapel = Ship("After", "Chapel lamp");
            ship = Root("After").Find("Ship"); lantern = Root("After").Find("Lantern"); glare = Root("After").Find("Ring glare").GetComponent<Renderer>(); flash = ship.Find("Muzzle flash").GetComponent<Renderer>(); coreLight = Root("After").Find("Heart core").GetComponent<Renderer>(); first = Root("After").Find("First star").GetComponent<Renderer>();
            lost.Clear(); foreach (int d in order) if (Facts.DeckDark(d)) lost.Add(d);
            before = Root("Before"); earth = Root("After").Find("Earth"); lastEarth = Root("After").Find("Last way").Find("Last Earth"); belt = System.Array.ConvertAll(new[] { "Veil", "Rubble", "Dust" }, n => Root("After").Find("Earth").Find(n).GetComponent<Renderer>()); guest.gameObject.SetActive(Facts.Answered);
        }

        static readonly float[] beats = { 17.15f, 20.15f, 23.15f, 26.15f };
        // Exactly the decks that went dark on this voyage, one to a beat; a fifth goes right after the fourth. The chapel is never first.
        static readonly int[] order = { 1, 3, 5, 0, 4, EndingFacts.Chapel }; readonly System.Collections.Generic.List<int> lost = new System.Collections.Generic.List<int>();
        static float BeatOf(int i) => i < 4 ? beats[i] : beats[3] + .55f * (i - 3);
        // Where a lamp hangs on her side, by band.
        static readonly Vector3[] side = { V(.22f, .48f, 4.3f), V(.42f, .55f, 2.6f), V(.62f, .62f, 1.0f), V(.82f, .60f, -.5f), V(1.05f, .60f, -2.1f), V(.85f, .50f, -3.6f) };

        /// <summary>Full from 17 on; it shakes as the Array draws on it.</summary>
        static float Power(float t)
        {
            if (t < 8 || t >= Stop) return 0;
            float v = t < 17 ? .85f + .25f * Pulse(8.1f, t, .15f, 1.1f) + .25f * Pulse(11.1f, t, .15f, 1.1f) + .35f * Pulse(14.1f, t, .15f, 1.1f) : 1.05f;
            float strain = Smooth(29, 45, t); v *= 1 + strain * (.10f * Mathf.Sin(t * 21f) * Mathf.PerlinNoise(t * 3.1f, 2.2f) + .16f * (Mathf.PerlinNoise(t * 9f, 7.7f) - .5f));
            if (t >= Fire) v = t < Fire + .45f ? 1.05f + .9f * Pulse(Fire + .02f, t, .06f, .25f) : 1.05f * (1 - Smooth(Fire + .45f, Stop, t)) + .1f;
            return v * Mathf.Lerp(1, 1.35f, Smooth(38, 45, t));
        }
        static float Wake(float t) => t < 8 ? 0 : t < 11 ? .36f * Smooth(8.1f, 10.2f, t) : t < 14 ? Mathf.Lerp(.36f, .70f, Smooth(11.1f, 13.0f, t)) : Mathf.Lerp(.70f, 1.02f, Smooth(14.1f, 15.8f, t));

        static readonly Vector3 Far = new Vector3(.25f, .55f, 1f);

        public override void Stage(int shot, float t, ref EndingLook l)
        {
            l.SkyTurn = Quaternion.Euler(10, 200, 38); l.Galaxy = .16f; l.Stars = .8f;
            if (shot == 0)
            {
                // The prologue's own first picture, with its own light. Its clock runs nine seconds ahead of this one.
                float p = t + 9; l.Sun = V(.90f, -.50f, .38f); l.SunColor = V(1, .93f, .84f) * 3.8f; l.Fill = V(-.35f, -.45f, -1f); l.Wrap = .35f; l.FillColor = V(1f, .74f, .50f) * 7f; l.Ambient = V(.17f, .15f, .14f) * .10f;
                l.City = new Vector4(-1, .62f, .05f, p * .00006f); l.Earth = before.Find("Earth"); l.LampAt = before.Find("Lantern").position; float v = .30f; foreach (float c in new[] { 6.6f, 10.4f, 14.2f }) { float x = p - c; if (x > 0) v += Smooth(0, .35f, x) * Mathf.Exp(-Mathf.Max(0, x - .35f) / 1.15f); } l.Flare = v; l.Dust = 0; return;
            }
            float power = Power(t); bool after = t >= Stop;
            l.Sun = V(-.80f, .30f, -.38f); l.SunColor = V(1f, .95f, .88f) * (shot >= 10 && shot <= 13 ? .75f : 1.1f); l.Fill = V(-.3f, .5f, -.6f); l.Wrap = .3f; l.FillColor = V(.42f, .55f, .8f) * .8f; l.Ambient = V(.25f, .33f, .48f) * .15f;
            l.LampAt = lantern.TransformPoint(V(2.6f, 0, 0)); l.LampColor = V(.66f, .84f, 1f); l.LampSoft = 7f; l.Lamp = power * Wake(t) * 60f;
            ring.Glow = power; ring.Wake = Wake(t); ring.Cut = new Vector4(.72f, .085f, (shot == 13 ? 0 : 1) * Smooth(33.2f, 33.5f, t) * (t < 33.8f ? .6f + .4f * Mathf.PerlinNoise(t * 31f, 1f) : 1), 0); heart.Lit = 1; heart.Bright = after ? 0 : 1.2f * Mathf.Max(.12f, power); Tint(coreLight, V(.8f, .95f, 1.1f) * (after ? 0 : .2f + power));
            Tint(glare, V(.60f, .80f, 1.12f) * power * Wake(t) * .85f); Tint(first, Vector3.zero);
            if (shot == 13) Tint(glare, V(.60f, .80f, 1.12f) * power * .35f);
            bool seen = shot != 6; foreach (Transform x in lantern) if (x.gameObject.activeSelf != seen) x.gameObject.SetActive(seen);
            if (shot == 1 || shot == 2) { l.FillColor *= 3.5f; l.Ambient *= 1.8f; } if (shot >= 6 && shot <= 9 || shot == 12 || shot == 14) { l.FillColor *= shot == 6 || shot == 12 ? 7f : shot == 14 ? 5f : shot == 8 ? 22f : 8f; l.Ambient *= shot == 8 ? 5f : 2f; } if (shot == 10 || shot == 11) l.FillColor *= 5f; l.Drift = V(-.06f, .02f, .05f) * t; l.Dust = shot >= 8 && shot <= 15 ? 0 : 1.0f;

            // Every beat a deck goes, and a quarter of the sky with it.
            l.OutFrom = Far; float gone = 0; for (int i = 0; i < 4; i++) gone += Smooth(beats[i], beats[i] + 1.7f, t) * (i == 3 ? .40f : .20f); l.Out = gone; l.Fray = .8f;
            vesper.Lit = .92f; vesper.Bright = .75f; vesper.Throat = t < Stop ? .35f : 0; vesper.LampOn = t < Stop ? 1 : 0; vesper.LampGain = .8f;
            vesper.Decks(1); for (int i = 0; i < lost.Count; i++) { float at = BeatOf(i); vesper.Deck(lost[i], 1 - Smooth(at, at + .22f, t) * (1 - .8f * Pulse(at + .28f, t, .03f, .05f))); }
            if (after) vesper.Lit = .30f;      // what is still lit is only what was never lost
            bool docked = Facts.Docked(Aetherdrift.Core.EndingId.Apex, shot); if (guest.gameObject.activeSelf != docked) guest.gameObject.SetActive(docked); guest.Lit = 0; guest.LampOn = Facts.ChapelDark || t >= Stop ? 0 : 1;
            float draw = t < 20 ? 0 : Smooth(20, 45, t); array.Lit = Mathf.Lerp(0, 1, Smooth(20, 41, t)); array.Bright = after ? 0 : draw * 1.6f + 6f * Pulse(Fire, t, .05f, .30f); array.Heat = 1; // The charge climbs the barrel one coil at a time, quicker and quicker.
            float climb = t < 29 ? 0 : (t - 29) * .35f + Mathf.Pow(Mathf.Max(0, t - 36), 2) * .045f, coil = climb - Mathf.Floor(climb), rung = Mathf.Floor(coil * 11) / 10f; array.Near = new Vector4(0, 1.42f, Mathf.Lerp(.5f, 4.8f, rung), .30f); array.NearColor = after ? Color.black : t >= Fire ? new Color(.5f, .8f, 1.2f) * array.Bright * .35f : new Color(.45f, .78f, 1.25f) * draw * 7f * Mathf.Lerp(1.15f, .75f, coil * 11 - Mathf.Floor(coil * 11)); vesper.Near = array.Near; vesper.NearColor = array.NearColor * .35f; array.Base = t >= 29 && t < Fire ? .14f : 1; if (array.Base < 1) { array.NearColor *= 6f; if (shot == 14) l.Lamp *= .3f; }
            ship.localPosition = shipAt + ship.localRotation * V(0, 0, t >= Fire && t < Stop ? -.10f * Smooth(Fire + .02f, Fire + .12f, t) - .05f * Smooth(Fire + .12f, Stop, t) : after ? -.15f : 0);

            // The stroke: white along her spine and out of the frame. Nothing out there takes its light.
            float run = t < Fire ? 0 : (t - Fire - .10f) / .42f; bolt.LampOn = Mathf.Clamp01(run * 1.15f); bolt.LampOff = Mathf.Clamp01(run * 1.15f - .30f); bolt.LampGain = t >= Fire && run < 1.4f ? 1 : 0;
            float f = t < Fire ? 0 : Pulse(Fire + .10f, t, .05f, .16f); Tint(flash, V(1.1f, 1.25f, 1.45f) * f * 3.2f); if (f > .001f) { l.LampAt = Vector3.Lerp(l.LampAt, ship.TransformPoint(V(0, 1.5f, 5.4f)), Smooth(0, .4f, f)); l.Lamp += f * 40f; l.LampSoft = 5; l.PassBlow = 0; }
            if (t >= Fire && t < Stop) { l.PassBlow = 5f * Smooth(Fire + .1f, Stop, t); }

            if (shot == 17)
            {
                l.SkyTurn = SkyFrom(V(.35f, .30f, 1f), V(-.8f, .6f, 0)); l.Out = 1; l.BackFrom = V(.14f, .16f, 1f); l.Back = Mathf.Lerp(.10f, 1f, Mathf.Pow(Line(51.4f, 57.2f, t), 1.5f)) * Smooth(51.3f, 51.5f, t); l.Fray = 1.15f; l.Galaxy = .26f; l.Knots = true; l.Stars = 1.4f; Tint(first, V(1f, 1.02f, 1.1f) * .55f * Smooth(49.95f, 50.6f, t));
            }
            foreach (var r in belt) r.enabled = false; lastEarth.parent.localRotation = Tall ? Quaternion.Euler(-6, -19, 0) : Quaternion.identity; lastEarth.localRotation = Tall ? Quaternion.AngleAxis(20, Vector3.up) : Quaternion.identity; lastEarth.localScale = Vector3.one * (Tall ? .72f : 1);     // upright she stands under the ship with her wound in the frame
            bool last = shot == 18; if (lastEarth.gameObject.activeSelf != last) { lastEarth.gameObject.SetActive(last); earth.gameObject.SetActive(!last); }
            if (shot == 18) { l.Out = 0; l.Stars = 1.0f; l.Galaxy = .22f; l.SunColor *= 3f; l.FillColor *= 6f; l.Ambient *= 2.5f;
                // What is left of the ring: iron going from cherry to black while they speak.
                float warm = Mathf.Exp(-(t - 58.6f) / 7.5f) * (1 - Smooth(66f, 71.8f, t)); ring.Wake = 1.02f; ring.Glow = .42f * Smooth(0, .05f, warm); ring.Heat = .44f * Mathf.Pow(warm, .7f); ring.Base = half.Base = Mathf.Lerp(.02f, .8f, Mathf.Clamp01(warm * 1.6f)); l.Cool = 1; ring.Shade = half.Shade = Mathf.Lerp(.30f, 1, Mathf.Clamp01(warm * 1.6f)) ; ring.Thin = half.Thin = heart.Thin = 1 - Line(66.8f, 71.6f, t); l.Dust = 0;
                int hung = 0; for (int i = 0; i < 6 && hung < 2; i++) if (!Facts.DeckDark(i)) { var one = hung++ == 0 ? bow : chapel; one.transform.localPosition = side[i]; one.LampOn = 1; one.LampGain = 1; } if (hung < 2) chapel.LampOn = 0; if (hung < 1) bow.LampOn = 0; Tint(glare, V(1f, .16f, .04f) * .07f * warm); vesper.KinFrom = V(-1, .2f, .1f).normalized; vesper.Kin = V(1f, .30f, .10f) * 2.2f * warm; ship.localPosition = V(8.0f, 1.5f, -6f); }
            else { ring.Base = half.Base = ring.Shade = half.Shade = ring.Thin = half.Thin = heart.Thin = 1; bow.LampOn = chapel.LampOn = 0; ring.Heat = 1; vesper.Kin = Vector3.zero; }
        }
        static readonly Vector3 shipAt = new Vector3(1.8f, -4.7f, -7.5f);
        public static Vector3 ShipAt => shipAt;

        protected override float Breath(int shot, float t) => shot == 0 || shot == 1 ? .0032f : shot >= 10 && shot <= 14 ? .0032f + .010f * Line(38, 45, t) : shot == 15 ? .02f * Pulse(Fire + .1f, t, .04f, .3f) : shot == 17 ? 0 : .003f;

        protected override EndingPose Frame(int shot, float t, bool tall)
        {
            float k; Vector3 S(float x, float y, float z) => shipAt + Quaternion.Euler(ShipTurn) * (new Vector3(x, y, z) * ShipSize); Vector3 L(float x, float y, float z) => Quaternion.Euler(LanternTurn) * new Vector3(x, y, z);
            switch (shot)
            {
                case 0: case 1:
                    k = Glide(4, 19, t + 9);
                    return tall ? EndingPose.Mix(new EndingPose(V(-14, 9, -44), V(-.5f, -10.5f, 0), 44, -3, .5f), new EndingPose(V(-8, 4.5f, -36), V(-.3f, -4.2f, 0), 42, -1, .5f), k) : EndingPose.Mix(new EndingPose(V(-17, 13.5f, -34), V(5.6f, -7.4f, 0), 36, -4, .5f), new EndingPose(V(-7, 8.6f, -22), V(3.9f, -.5f, 0), 34, -1, .5f), k);
                case 2: k = Line(8, 11, t); return EndingPose.Mix(new EndingPose(L(2, 5.5f, -17), L(1.6f, -.3f, 0), tall ? 46 : 32, -2), new EndingPose(L(1.8f, 5.0f, -15.4f), L(1.6f, -.3f, 0), tall ? 46 : 32, -2), k);
                case 3: k = Line(11, 14, t); return EndingPose.Mix(new EndingPose(L(9.6f, 1.5f, -5.6f), L(2.4f, -.1f, .6f), tall ? 46 : 32, 3), new EndingPose(L(9.0f, 1.35f, -4.9f), L(2.4f, -.1f, .6f), tall ? 46 : 32, 3), k);
                case 4: k = Line(14, 17, t); return EndingPose.Mix(new EndingPose(L(4.9f, .75f, 6.9f), L(3.6f, .1f, 1.0f), tall ? 44 : 32, -3), new EndingPose(L(5.0f, .65f, 6.1f), L(3.6f, .1f, 1.0f), tall ? 44 : 32, -3), k);
                case 5: k = Line(17, 20, t); return tall ? EndingPose.Mix(new EndingPose(V(-13, 2, -30), V(0, 2.0f, 0), 46, 2), new EndingPose(V(-12.4f, 2, -28.6f), V(0, 2.0f, 0), 46, 2), k) : EndingPose.Mix(new EndingPose(V(-13, -1, -28), V(1.4f, 1.6f, 0), 34, 2), new EndingPose(V(-12.4f, -1, -26.6f), V(1.4f, 1.6f, 0), 34, 2), k);
                case 6: k = Line(20, 23, t); return tall ? EndingPose.Mix(new EndingPose(S(-17, 3, 9), S(0, 2.4f, .5f), 44), new EndingPose(S(-16, 2.8f, 8), S(0, 2.4f, .5f), 44), k) : EndingPose.Mix(new EndingPose(S(-18, 2, 4), S(0, 1.7f, 1.2f), 32), new EndingPose(S(-17, 1.8f, 3.4f), S(0, 1.7f, 1.2f), 32), k);
                case 7: k = Line(23, 26, t); return EndingPose.Mix(new EndingPose(S(-5.0f, 1.0f, 6.2f), S(0, .4f, .6f), tall ? 46 : 34, -3, .05f), new EndingPose(S(-4.5f, .9f, 5.4f), S(0, .4f, .4f), tall ? 46 : 34, -3, .05f), k);
                case 8: k = Line(26, 29, t); return EndingPose.Mix(new EndingPose(S(-4.2f, -4.6f, 7.6f), S(.2f, .8f, .8f), tall ? 50 : 38, 5, .05f), new EndingPose(S(-3.8f, -4.2f, 6.8f), S(.2f, .8f, .8f), tall ? 50 : 38, 5, .05f), k);
                case 9:
                    k = Glide(28, 38.5f, t);
                    return tall ? EndingPose.Mix(new EndingPose(S(-5.2f, -2.4f, 10.5f), S(0, .6f, 1.2f), 48, 4, .05f), new EndingPose(S(-3.6f, 3.6f, 8.6f), S(.0f, 1.6f, 2.0f), 46, 0, .05f), k) : EndingPose.Mix(new EndingPose(S(-5.6f, -2.6f, 9.6f), S(0, .5f, 1.6f), 36, 4, .05f), new EndingPose(S(-3.4f, 3.1f, 7.8f), S(.2f, 1.5f, 2.2f), 34, 0, .05f), k);
                case 10: k = Mathf.Pow(Line(38, 42, t), 1.8f); return tall ? EndingPose.Mix(new EndingPose(V(-20, 7, -50), V(0, -3, 0), 46, 2), new EndingPose(V(-15, 5, -38), V(0, -2, 0), 46, 2), k) : EndingPose.Mix(new EndingPose(V(-17, 5.6f, -34), V(2.4f, -2.6f, 0), 36, 2), new EndingPose(V(-12.5f, 4.0f, -25), V(1.9f, -1.9f, 0), 36, 2), k);
                case 11: k = Line(42, 43, t); return EndingPose.Mix(new EndingPose(V(-15.4f, 4.2f, -32), V(1.6f, tall ? -3.4f : -2.6f, 0), tall ? 50 : 36, 1), new EndingPose(V(-14.4f, 3.9f, -30), V(1.6f, tall ? -3.4f : -2.6f, 0), tall ? 50 : 36, 1), k);
                case 12: k = Line(43, 44, t); return EndingPose.Mix(new EndingPose(S(-13, 4.5f, 15), S(0, 1.4f, 1.8f), tall ? 46 : 32, 0, .05f), new EndingPose(S(-11.6f, 4.1f, 13.4f), S(0, 1.4f, 1.8f), tall ? 46 : 32, 0, .05f), k);
                case 13: k = Line(44, 44.5f, t); return EndingPose.Mix(new EndingPose(L(5.2f, .75f, -7.6f), L(1.7f, .05f, -4.4f), tall ? 50 : 34, 4, .05f), new EndingPose(L(4.8f, .68f, -7.2f), L(1.7f, .05f, -4.4f), tall ? 50 : 34, 4, .05f), k);
                case 14: k = Line(44.5f, 45, t); return EndingPose.Mix(new EndingPose(S(-2.6f, 2.3f, 7.4f), S(0, 1.42f, tall ? 3.7f : 2.6f), tall ? 56 : 30, 0, .03f), new EndingPose(S(-2.2f, 2.1f, 6.7f), S(0, 1.42f, tall ? 3.7f : 2.6f), tall ? 56 : 30, 0, .03f), k);
                case 15: case 16: return tall ? new EndingPose(S(-13.5f, 3.4f, -4.5f), S(0, 1.3f, 2.4f), 52, 0, .05f) : new EndingPose(S(-13.0f, 2.7f, 1.0f), S(0, 1.15f, 2.6f), 34, 0, .05f);
                case 17: return tall ? EndingPose.Along(V(4.2f, 1.6f, -10.5f), V(.02f, .16f, 1), 52, -2) : EndingPose.Along(V(6.4f, .5f, -10.4f), V(.06f, .10f, 1), 36, -2);
                default:
                    k = Mathf.Clamp01((t - 58.6f) / 14f); k = 1 - Mathf.Pow(1 - k, 2.4f);
                    return tall ? EndingPose.Mix(EndingPose.Along(V(1.5f, 1.4f, -26), V(.08f, -.02f, 1), 50, 1), EndingPose.Along(V(3f, 3.4f, -40), V(.05f, .03f, 1), 50, 0), k) : EndingPose.Mix(EndingPose.Along(V(1.5f, .8f, -19), V(.10f, -.045f, 1), 36, 1), EndingPose.Along(V(4.5f, 2.8f, -29), V(.14f, -.03f, 1), 36, 0), k);
            }
        }
        public static readonly Vector3 LanternTurn = new Vector3(14, 20, 9), ShipTurn = new Vector3(-3, 62, 4); public const float ShipSize = .42f;

        public override (float, float, float, float) Closing(bool tall) => tall ? (72.5f, 19f, 1f, .80f) : (72.5f, 10f, 0, .86f);
        public override float Black(float t)
        {
            if (t < 1.2f) return 1 - Smooth(0, 1.1f, t);
            if (t >= Stop && t < 49.8f) return 1;
            return Smooth(74.2f, 75.9f, t);
        }
    }
}
