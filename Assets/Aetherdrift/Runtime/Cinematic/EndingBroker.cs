using System.Collections.Generic;
using UnityEngine;

namespace Aetherdrift.Cinematic
{
    /// <summary>
    /// The Broker, 80 s. A string of lamps goes out ship by ship and comes back ship by ship. One sideways glide, left to right, never back.
    /// The string lies along x: the far lamp, places A, B and C, then the Vesper. The first half is seen from the Earth's side, the walk through from the other.
    /// </summary>
    public sealed class EndingBroker : EndingReel
    {
        public const float Turn = 47f, Spire = 57.1f, FarX = -152, AX = -114, BX = -76, CX = -38;
        public override float Length => 80f;
        protected override float[] Cuts => cuts; static readonly float[] cuts = { 0, 22, Turn, Spire, 68.5f };
        public override bool Needs(int shot, string set) => set == "Sky" ? shot != 2 : set == "Answer" ? shot == 2 : set == "Morning" ? shot == 4 : shot != 2 && shot != 4;

        // The mooring line by day-side places, from the Vesper outwards. The builder hangs its lamps on the same points.
        static Vector3 Out(float r, float u, float f) => new Vector3(-r, u, -f);
        /// <summary>Where the answer comes from: the far lamp, then places A, B and C, each nearer. Upright they stand above each other.</summary>
        public static Vector3[] AnswerAt(bool tall) => tall ? new[] { Out(-9, 27, 140), Out(-6, 6.5f, 58), Out(2.0f, 2.4f, 34), Out(-.6f, -2.8f, 19) } : new[] { Out(-58, 13, 140), Out(-16.5f, 1.6f, 50), Out(-2.6f, 1.0f, 28), Out(5.6f, -.2f, 13.5f) };

        sealed class Fleet { public Transform Root, Near; public EndingShip[] Hulls, Close, Dawn; public char Who; public int Place; }
        readonly List<Fleet> places = new List<Fleet>(); Fleet extra; EndingShip vesper, spire, thread, far, line, upright, far2, road, vesper2, spire2; Renderer sun, farGlow; Transform moon, earth; Vector3 moonAt;
        protected override void Bound()
        {
            var names = new Dictionary<char, string> { ['t'] = "Guild", ['d'] = "Cinder", ['o'] = "Choir", ['i'] = "Marguerite" }; string order = Facts.Places; float[] xs = { AX, BX, CX };
            foreach (string n in names.Values) { Root(n).localPosition = V(0, -4000, 0); Root("Answer").Find(n).gameObject.SetActive(false); Root("Morning").Find(n).gameObject.SetActive(false); }
            Fleet Put(char who, Vector3 at, int place)
            {
                string n = names[who]; var f = new Fleet { Who = who, Place = place, Root = Root(n), Near = Root("Answer").Find(n) }; var dawn = Root("Morning").Find(n); f.Root.localPosition = at; dawn.gameObject.SetActive(true); f.Near.gameObject.SetActive(place < 3);
                f.Hulls = f.Root.GetComponentsInChildren<EndingShip>(true); f.Close = f.Near.GetComponentsInChildren<EndingShip>(true); f.Dawn = dawn.GetComponentsInChildren<EndingShip>(true); return f;
            }
            places.Clear(); for (int i = 0; i < 3; i++) if (order[i] != '-') places.Add(Put(order[i], V(xs[i], 0, 0), i));
            extra = Facts.Guild && Facts.Cinder && Facts.Choir && Facts.Marguerite ? Put('o', V(-58, 11, 26), 3) : null;
            vesper = Ship("Ship", "Vesper"); spire = Ship("Ship", "Module"); thread = Ship("Thread", "String"); far = Ship("Thread", "Far lamp"); sun = Root("Sky").Find("Sun").GetComponent<Renderer>(); moon = Root("Sky").Find("Moon"); earth = Root("Sky").Find("Earth"); moonAt = SunBehind * 900 + V(20, -118, 0);
            line = Ship("Answer", "Line"); upright = Ship("Answer", "Line upright"); far2 = Ship("Answer", "Far lamp"); farGlow = Root("Answer").Find("Far glow").GetComponent<Renderer>(); road = Ship("Morning", "Line"); vesper2 = Ship("Morning", "Vesper"); spire2 = Ship("Morning", "Module");
        }

        // When each place says it is dark, and when it answers again.
        static readonly float[] darkAt = { 28.4f, 35.4f, 41.9f, 39.2f }, hereAt = { 48.3f, 51.3f, 54.6f, 53.4f }, joinAt = { 18f, 14f, 10.6f, 12.4f };
        static readonly Vector3 Gold = new Vector3(1f, .58f, .25f);

        public override void Stage(int shot, float t, ref EndingLook l)
        {
            l.Galaxy = .20f; l.Stars = 1f; l.SkyTurn = SkyFrom(V(1f, .10f, .9f), V(-.1f, 1f, .1f)); l.Ambient = V(.30f, .32f, .42f) * .30f; l.Dust = 1.1f; l.Drift = V(-.05f, .01f, -.02f) * t; l.Wrap = .4f;
            l.Sun = SunBehind; l.SunColor = Vector3.zero; l.Fill = V(.35f, .60f, .65f); l.FillColor = V(.56f, .60f, .80f) * 6.5f; moon.localPosition = moonAt; sun.transform.localPosition = SunBehind * 2600; Tint(sun, V(1.5f, 1.2f, .9f) * (shot == 0 ? .8f : 0));
            if (shot == 0) { var eye = Glided(t); moon.localPosition = eye + SunBehind * 900 + V(0, -139, 0); sun.transform.localPosition = eye + SunBehind * 2600; l.Dust = 0; l.Stars = .55f; }

            if (shot == 2) { Answer(t, ref l); return; }
            if (shot == 4) { Morning(t, ref l); return; }
            if (!earth.gameObject.activeSelf) earth.gameObject.SetActive(true);

            // Who is lit. Every lamp has gone out by 46 and nothing is left to see by.
            foreach (var f in places) Moored(f, t); if (extra != null) Moored(extra, t);
            float own = t < Turn ? Smooth(2f, 3.4f, t) * (1 - Smooth(45.0f, 45.35f, t)) : 0, window = Smooth(58.5f, 58.72f, t), going = Smooth(43.6f, 45.2f, t);
            vesper.Decks(1); if (t < Turn) for (int i = 0; i < 6; i++) vesper.Deck(i, 1 - Smooth(i * .13f, i * .13f + .22f, going));
            vesper.Lit = t < Turn ? .7f : 0; vesper.Bright = 1.0f; vesper.LampOn = t < Turn ? 1 : 0; vesper.LampGain = own * 1.5f; vesper.Throat = 0; vesper.KinFrom = V(-.6f, -.1f, .5f); vesper.Kin = Gold * .7f * own;
            vesper.One = new Vector4(.10f, 2.8f, -2.4f, .13f); vesper.OneLit = window * .9f; vesper.OneTint = V(1f, .36f, .07f); vesper.Near = new Vector4(.62f, 2.80f, -2.02f, .42f); vesper.NearColor = new Color(1f, .47f, .15f) * window * 26f;
            spire.Lit = 0; spire.LampOn = vesper.LampOn; spire.LampGain = vesper.LampGain; spire.KinFrom = vesper.KinFrom; spire.Kin = vesper.Kin;
            // The line: lit from the Vesper out, taken from its far end.
            thread.LampOff = 0; thread.LampGain = 1.15f; thread.LampOn = t < Turn ? Glide(9.6f, 21.4f, t) : 0;
            if (t >= 23.2f && t < Turn) thread.LampOn = 1 - (t < 29 ? .26f * Smooth(23.4f, 28.8f, t) : t < 36 ? Mathf.Lerp(.26f, .52f, Smooth(29f, 35.6f, t)) : t < 42.8f ? Mathf.Lerp(.52f, .77f, Smooth(36f, 42.6f, t)) : Mathf.Lerp(.77f, 1.01f, Smooth(42.8f, 45f, t)));
            far.LampOn = 1; far.LampOff = 0; far.LampGain = t < Turn ? Smooth(20.6f, 21.3f, t) * (1 - Smooth(23.1f, 23.2f, t)) : 0;

            if (shot == 1)
            {
                l.Fill = V(.1f, .5f, -1f); l.FillColor = V(.45f, .56f, .85f) * 5.2f * Mathf.Lerp(1, .04f, Smooth(42.5f, 45.8f, t)); l.PassWay = V(1, .03f, .04f); l.PassDeep = 24; l.PassPush = 13; l.PassAt = Mathf.Lerp(-190, 60, Line(21.5f, 47.5f, t)); l.PassDark = .8f; l.Galaxy = .26f;
                l.OutFrom = V(-1f, .12f, .28f); l.Out = Mathf.Lerp(.06f, .92f, Line(21.8f, 44.6f, t)); if (t > 45.4f) l.Out = 1; l.FrayMove = (t - 22) * .012f; l.Dust = 1.5f; l.Ambient *= Mathf.Lerp(1, .1f, Smooth(43f, 46f, t));
            }
            if (shot == 3) { l.Fill = V(.45f, .55f, .75f); l.Shape = .55f; l.FillColor = V(.42f, .54f, .84f) * 7f; l.Ambient = V(.30f, .36f, .52f) * 1.3f; l.Dust = .4f; l.Knots = true; l.Galaxy = Tall ? .24f : .55f; l.SkyTurn = SkyFrom(V(.35f, .30f, -1f), V(-.5f, .8f, .1f)); }
        }

        /// <summary>One lamp far off, and then everybody, each nearer than the last and lit by nothing but their own lamps.</summary>
        void Answer(float t, ref EndingLook l)
        {
            l.Knots = true; var at = AnswerAt(Tall); far2.transform.localPosition = farGlow.transform.localPosition = at[0]; float first = Smooth(Turn, Turn + .22f, t); far2.LampOn = 1; far2.LampGain = 2.4f * first; Tint(farGlow, V(1f, .60f, .27f) * .75f * Smooth(Turn, Turn + .35f, t) * (1 - .5f * Smooth(49, 56, t)));
            l.OutFrom = V(1, .12f, -1f); l.Out = 1; l.BackFrom = V(.42f, .06f, -1f); l.Back = Mathf.Lerp(0, .62f, Mathf.Pow(Line(48.6f, 57.6f, t), 1.5f)); l.FillColor = V(.45f, .56f, .85f) * .5f * Smooth(50, 56, t); l.Fill = V(-.3f, .7f, .6f); l.Ambient = V(.30f, .32f, .42f) * .12f * Smooth(48, 54, t); l.Dust = .5f; l.Stars = 1.1f; l.Galaxy = .24f;
            l.SkyTurn = SkyFrom(V(.35f, .30f, -1f), V(-.5f, .8f, .1f));
            var on = Tall ? upright : line; var off = Tall ? line : upright; off.LampOn = 0; on.LampGain = 1.3f; on.LampOff = 0;
            on.LampOn = t < 51 ? .50f * Smooth(48.2f, 50.4f, t) : t < 54.4f ? Mathf.Lerp(.50f, .72f, Smooth(51.2f, 53.2f, t)) : Mathf.Lerp(.72f, 1f, Smooth(54.4f, 56.2f, t));
            foreach (var f in places)
            {
                f.Near.localPosition = at[f.Place + 1] + V(0, 0, .10f * (t - hereAt[f.Place])); float big = f.Place == 2 ? 1 : 1.15f;
                // Nobody is seen before they have a lamp lit: an unlit hull against the sky would be a black shape hanging there.
                bool come = t >= hereAt[f.Place]; if (f.Near.gameObject.activeSelf != come) f.Near.gameObject.SetActive(come);
                foreach (var s in f.Close)
                {
                    float r = Mathf.Repeat(s.Seed * 7.31f, 1), start = hereAt[f.Place] + r * .5f, v = Smooth(start, start + .45f, t); Light(s, f.Who, v, 1.5f * big, Vector3.zero, false);
                    if (f.Who == 'd') s.Heat = Mathf.Lerp(.75f, 1, Smooth(start, start + 1.2f, t));
                    s.KinFrom = V(-.25f, -.80f, .50f).normalized; s.Kin = (f.Who == 'd' ? V(1f, .46f, .16f) * 2.6f : f.Who == 'o' || f.Who == 'i' ? Gold * 5f : Gold * 3.5f) * v;
                }
            }
        }

        /// <summary>The Sun leaves the Moon and finds all of them, moored on one line.</summary>
        void Morning(float t, ref EndingLook l)
        {
            if (earth.gameObject.activeSelf) earth.gameObject.SetActive(false);
            var end = V(-.30f, .108f, -.94f).normalized; var dark = (end + V(.185f, .100f, 0)).normalized; float k = Mathf.Lerp(.58f, 1.0f, Smooth(69.0f, 77f, t)), clear = Smooth(.74f, .92f, k); var now = Vector3.LerpUnclamped(dark, end, k).normalized;
            moon.localPosition = dark * 900; sun.transform.localPosition = now * 2600; l.Sun = V(-.80f, .32f, .30f); l.SunColor = V(1f, .72f, .42f) * 8f * clear; l.UmbraWay = V(0, 0, -1); l.UmbraSoft = 16; l.UmbraAt = Mathf.Lerp(70, -24, Smooth(71.6f, 75.0f, t));
            Tint(sun, V(1.6f, 1.15f, .72f) * (.45f + 2.1f * clear)); l.Fill = V(.5f, .55f, .8f); l.FillColor = Vector3.Lerp(V(.50f, .58f, .85f) * 3.2f, V(.72f, .62f, .66f) * 3.0f, clear); l.Ambient = V(.32f, .31f, .38f) * .35f; l.Dust = 0; l.Stars = Mathf.Lerp(.75f, .42f, clear); l.Galaxy = .18f; l.SkyTurn = SkyFrom(V(-.2f, .5f, -1f), V(-.8f, .5f, .1f));
            foreach (var f in places) foreach (var s in f.Dawn) { Light(s, f.Who, 1, 1.2f, Vector3.zero, false); s.KinFrom = V(.2f, -.3f, .7f).normalized; s.Kin = Gold * 1.5f; }
            if (extra != null) foreach (var s in extra.Dawn) { Light(s, 'o', 1, 1.2f, Vector3.zero, false); s.KinFrom = V(.2f, -.3f, .7f).normalized; s.Kin = Gold * .75f; }
            vesper2.Decks(1); vesper2.Lit = .85f; vesper2.Bright = 1.1f; vesper2.LampOn = 1; vesper2.LampGain = 1.4f; vesper2.KinFrom = V(.2f, -.3f, .7f).normalized; vesper2.Kin = Gold * 1.6f; vesper2.One = new Vector4(.10f, 2.8f, -2.4f, .13f); vesper2.OneLit = 5;
            spire2.Lit = 0; spire2.LampOn = 1; spire2.LampGain = 1.5f; spire2.KinFrom = vesper2.KinFrom; spire2.Kin = vesper2.Kin; road.LampOn = 1; road.LampGain = 1.25f;
        }

        /// <summary>A fleet at its berth, from when it joins until it says that it is dark.</summary>
        void Moored(Fleet f, float t)
        {
            foreach (var s in f.Hulls)
            {
                float r = Mathf.Repeat(s.Seed * 7.31f, 1), off = darkAt[f.Place] + r * 1.2f - .2f, up = joinAt[f.Place] - .4f + r * 1.6f, turned = Smooth(up, up + .8f, t), gone = Smooth(off, off + .28f, t);
                // Before they join, each keeps a few lamps, turned away. Joined, they turn them to each other.
                float v = Mathf.Lerp(.35f, 1f, turned) * (1 - gone); if (t >= Turn) v = 0; var p = s.transform.position; Light(s, f.Who, v, t < 22 ? 1.8f : 1.2f, V(p.x, 1.0f, .8f), true);
                // Torches do not go out, they cool: white, cherry, black.
                if (f.Who == 'd') { s.Heat = 1 - .97f * Mathf.Pow(Line(off - .4f, off + 3.2f, t), .55f); float left = Smooth(.03f, .12f, s.Heat) * Mathf.Lerp(.5f, 1, turned); s.Bright = 1.3f * left; s.LampGain = left * (t < 22 ? 1.8f : 1.2f); s.NearColor = new Color(1f, .44f, .12f) * 3.2f * left; s.Kin = V(1f, .46f, .16f) * .8f * left * turned; }
                else { s.KinFrom = (V(p.x, 1.0f, .8f) - p).normalized; s.Kin = Gold * (f.Who == 'o' || f.Who == 'i' ? 5f : 2f) * v * turned; if (f.Who == 'o' || f.Who == 'i') s.LampGain *= 1.8f; }
                if (t < 22) { s.KinFrom = V(-.2f, -.35f, .8f).normalized; }
            }
        }

        static void Light(EndingShip s, char who, float v, float gain, Vector3 lamp, bool lit)
        {
            s.Decks(1); s.Throat = 0; s.LampOn = 1; s.LampOff = 0; s.LampGain = v * gain; s.Lit = .9f; s.Bright = v * 1.3f; s.Heat = 1;
            // The nearest lamp of the line, as this hull sees it.
            if (lit) { var a = s.transform.InverseTransformPoint(lamp); s.Near = new Vector4(a.x, a.y, a.z, 1.5f); s.NearColor = new Color(1f, .58f, .25f) * v * 2.2f; }
            else { s.Near = new Vector4(.2f, 1.1f, .4f, 1.0f); s.NearColor = new Color(1f, who == 'd' ? .44f : .60f, who == 'd' ? .13f : .28f) * v * 2.4f; }
        }
        public static readonly Vector3 SunBehind = new Vector3(-.30f, .17f, -.94f).normalized;

        protected override float Breath(int shot, float t) => shot == 2 ? 0 : .0024f;

        // Where the glide has come to: seconds and x, read as one smooth curve.
        static readonly float[] when = { 20, 22, 25.5f, 29, 32.5f, 36, 39.5f, 42.5f, 45.4f, 47, 48 }, x = { -176, -164, -141, -118, -97, -77, -56, -36, -14, -9, -9 };
        // Upright only one berth fits: stay with each until its lamps are out, then cross to the next from further off.
        static readonly float[] whenTall = { 20, 22, 23.4f, 25.4f, 27, 31, 34.2f, 37.6f, 40.6f, 42.7f, 44.4f, 47, 48 }, xTall = { -166, -164, -160, -134, -117, -113, -80, -75, -43, -38, -14, -6, -6 };
        static float Track(float t, bool tall)
        {
            var when = tall ? whenTall : EndingBroker.when; var x = tall ? xTall : EndingBroker.x;
            int i = 0; while (i < when.Length - 2 && t >= when[i + 1]) i++; float M(int j) => j <= 0 || j >= when.Length - 1 ? 0 : (x[j + 1] - x[j - 1]) / (when[j + 1] - when[j - 1]);
            float h = when[i + 1] - when[i], u = Mathf.Clamp01((t - when[i]) / h), u2 = u * u, u3 = u2 * u; return (2 * u3 - 3 * u2 + 1) * x[i] + (u3 - 2 * u2 + u) * h * M(i) + (3 * u2 - 2 * u3) * x[i + 1] + (u3 - u2) * h * M(i + 1);
        }

        static Vector3 Glided(float t) { float go = Mathf.Lerp(20, 4, Ease(1, 14, t)) + (t > 9 ? -138 * Mathf.Pow(Line(9f, 22.6f, t), 1.25f) : 0) - .25f * t, z = Mathf.Lerp(128, 33, Ease(1, 14, t)); return V(go, Mathf.Lerp(20, 5, Ease(1, 14, t)), z); }

        protected override EndingPose Frame(int shot, float t, bool tall)
        {
            float k;
            switch (shot)
            {
                case 0:
                {
                    // Seen from the other side, so the string still runs left to right.
var at = Glided(t); float aside = Mathf.Lerp(.50f, .20f, Ease(1, 14, t));
                    return tall ? EndingPose.Along(at + V(0, 3, 10), V(-aside * .8f, -.13f, -1), 52) : EndingPose.Along(at, V(-aside, -.005f, -1), 36);
                }
                case 1:
                {
                    float at = Track(t, tall), near = Mathf.Lerp(20, 15.5f, Smooth(22, 26, t)), back = 8 + 14 * Smooth(23, 25, t) + 16 * (Smooth(30.6f, 32.6f, t) * (1 - Smooth(32.6f, 34.8f, t)) + Smooth(37.2f, 39.1f, t) * (1 - Smooth(39.1f, 41.0f, t))); return tall ? EndingPose.Along(V(at, 1.8f, -near - back), V(.03f, .02f, 1), 50) : EndingPose.Along(V(at, 1.6f, -near), V(.10f, .015f, 1), 38);
                }
                case 2: return tall ? EndingPose.Along(Vector3.zero, V(0, .05f, -1), 52) : EndingPose.Along(Vector3.zero, V(0, .02f, -1), 40);
                case 3:
                    k = Mathf.Pow(Line(Spire, 68.5f, t), .85f); var w = V(.1f, 2.8f, -2.4f); Vector3 S(float a, float b, float c) => ShipAt + Quaternion.Euler(ShipTurn) * new Vector3(a, b, c);
                    return tall ? EndingPose.Mix(new EndingPose(S(8.8f, 1.8f, 2.6f), S(0, 1.7f, -1.4f), 40, 0, .05f), new EndingPose(S(1.55f, 2.86f, -1.65f), S(0, 2.76f, -2.28f), 31, 0, .05f), k) : EndingPose.Mix(new EndingPose(S(8.4f, 1.6f, 2.4f), S(0, 1.5f, -.9f), 32, -2, .05f), new EndingPose(S(1.55f, 2.86f, -1.55f), S(0, 2.72f, -2.30f), 27, 0, .05f), k);
                default:
                    k = Glide(67.5f, 82, t); return tall ? EndingPose.Mix(EndingPose.Along(Out(-.5f, .2f, -8), V(-.17f, .02f, -1), 52), EndingPose.Along(Out(-1.0f, 1.6f, -17), V(-.17f, .03f, -1), 52), k) : EndingPose.Mix(EndingPose.Along(Out(.8f, -.5f, 3), V(-.16f, .02f, -1), 40), EndingPose.Along(Out(-.2f, 1.1f, -4.5f), V(-.15f, .025f, -1), 40), k);
            }
        }
        public static readonly Vector3 ShipAt = Vector3.zero, ShipTurn = new Vector3(-2, 262, 3);

        public override (float, float, float, float) Closing(bool tall) => tall ? (77f, 14f, 2f, 1) : (77f, 3f, 0, 1);
        public override float Black(float t)
        {
            if (t < 2.4f) return 1 - Smooth(.1f, 2.4f, t);
            if (t >= 45.6f && t < Turn + .3f) return t < Turn ? Smooth(45.6f, 46.4f, t) : 0;
            if (t >= 56.6f && t < 58.2f) return t < Spire ? Smooth(56.6f, 57.08f, t) : 1 - Smooth(Spire, 58.1f, t);
            return Smooth(77.8f, 79.9f, t);
        }
    }
}
