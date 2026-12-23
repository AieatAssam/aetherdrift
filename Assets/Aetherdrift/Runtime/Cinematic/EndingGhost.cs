using UnityEngine;

namespace Aetherdrift.Cinematic
{
    /// <summary>The Ghost, 80 s. It takes things away until nothing is left. Starlight only; the camera is locked, or as slow as drift.</summary>
    public sealed class EndingGhost : EndingReel
    {
        public const float Stop = 40f;
        public override float Length => 80f;
        protected override float[] Cuts => cuts; static readonly float[] cuts = { 0, 10, 21, 32.5f, Stop, 54, 66.5f };
        public override bool Needs(int shot, string set) => set == (shot == 0 || shot == 2 || shot == 3 ? "Wreck" : "Ark");

        EndingShip ring, half, heart, vesper, module, guest; Transform ark, moonWay; Renderer glare, core;
        protected override void Bound()
        {
            ring = Ship("Wreck", "Ring"); half = Ship("Wreck", "Dead half"); heart = Ship("Wreck", "Heart"); vesper = Ship("Ark", "Vesper"); module = Ship("Ark", "Module"); guest = Ship("Ark", "Marguerite"); ark = Root("Ark").Find("Ship"); moonWay = Root("Ark").Find("Moon way");
            glare = Root("Wreck").Find("Heart glare").GetComponent<Renderer>(); core = Root("Wreck").Find("Heart core").GetComponent<Renderer>();
            guest.gameObject.SetActive(Facts.Answered);
        }

        /// <summary>The note, seen: one slow throb that quickens towards the stop. The phase is written out so that any second can be drawn alone.</summary>
        static float Throb(float t)
        {
            if (t >= Stop) return 0;
            float u = Mathf.Max(0, t - 21f), phase = t * .42f + u * u * .016f + Mathf.Pow(Mathf.Max(0, t - 32.5f), 2) * .045f, x = phase - Mathf.Floor(phase);
            float beat = x < .22f ? Smooth(0, .22f, x) : Mathf.Pow(1 - (x - .22f) / .78f, 1.6f);
            return Smooth(1.2f, 3.5f, t) * (.34f + .66f * beat) * Mathf.Lerp(.8f, 1.5f, Smooth(21, 39, t));
        }

        static readonly Vector3 Left = new Vector3(-.95f, .30f, .12f);
        static readonly float[] lit = { 10.8f, 11.5f, 12.2f, 12.9f, 13.6f };
        const float AllOut = 14.4f;

        public override void Stage(int shot, float t, ref EndingLook l)
        {
            l.Galaxy = .16f; l.Stars = .95f; l.SkyTurn = Quaternion.Euler(18, 118, 52);
            l.Fill = V(-.4f, .5f, -.6f); l.Wrap = .3f; l.FillColor = V(.42f, .58f, .85f) * .9f; l.Ambient = V(.25f, .33f, .48f) * .30f; if (shot == 0) { l.Fill = V(.2f, -.25f, 1f); l.FillColor = V(1f, .42f, .16f) * 3.4f; l.Ambient *= 1.6f; } if (shot == 2) { l.Stars = 1.5f; l.Galaxy = .34f; l.SkyTurn = SkyFrom(V(.30f, .10f, 1f), V(-.7f, .7f, 0)); l.FillColor *= 2f; }
            l.Knots = shot == 2 || shot >= 4; float glow = Throb(t);
            if (Needs(shot, "Wreck"))
            {
                l.Sun = V(-.55f, .45f, .80f); l.SunColor = V(.55f, .66f, .85f) * .7f; l.LampAt = V(0, 0, 0); l.Lamp = glow * 16f; l.LampColor = V(.62f, .82f, 1f); l.LampSoft = .55f;
                ring.Glow = .10f * glow; ring.Wake = 1; ring.Near = half.Near = V(0, 0, 0); heart.Lit = 1; heart.Bright = glow * 1.1f; heart.Glow = 0;
                if (shot == 3) { l.Lamp = glow * .8f; l.LampSoft = .9f; l.FillColor *= .5f; l.SunColor *= .5f; } float size = shot == 3 ? .7f : 1f; Tint(glare, V(.55f, .78f, 1.1f) * glow * (shot == 3 ? .34f : .55f) * size); Tint(core, V(.8f, .95f, 1.1f) * glow * (shot == 3 ? .5f : .8f));
                l.Drift = V(.10f, .015f, -.04f) * t; l.Dust = 1.15f;
                if (shot >= 2)
                {
                    // The dust turns and runs against the drift, away from the wreck's own light, and the far stars go first.
                    l.PassWay = V(.98f, .05f, .10f); l.PassDeep = 13f; l.PassPush = 9f; l.PassAt = Mathf.Lerp(-26, 30, Line(23.5f, 41f, t)); l.PassDark = .75f;
                    l.OutFrom = shot == 2 ? V(.18f, .22f, 1f) : V(-.7f, .25f, .6f); l.Out = shot == 2 ? Mathf.Lerp(.10f, .46f, Mathf.Pow(Line(22.5f, 32.5f, t), 1.2f)) * Smooth(22.4f, 22.6f, t) : Mathf.Lerp(.30f, .62f, Line(32.5f, 40, t)); l.FrayMove = t * .02f;
                }
                return;
            }
            float lamp = 0; vesper.Lit = .42f; vesper.Throat = 0; vesper.LampOn = 0; module.Lit = 0;
            // Bow to stern: six decks in the hull, five bands to see.
            for (int i = 0; i < 6; i++) { float at = lit[Mathf.Min(i, 4)], on = Smooth(at, at + .5f, t) * (1 - Smooth(AllOut, AllOut + .16f, t)); if (shot != 1) on = 0; vesper.Deck(i, on); lamp = Mathf.Max(lamp, on); }
            vesper.Bright = 1.1f; vesper.Band = 0; guest.Lit = 0; guest.LampOn = 0; bool docked = Facts.Docked(Aetherdrift.Core.EndingId.Ghost, shot); if (guest.gameObject.activeSelf != docked) guest.gameObject.SetActive(docked); l.Shape = .85f; l.Dust = 0;
            float slide = shot == 5 ? (t - 54) * .40f : shot == 6 ? 0 : 0; ark.localPosition = shot == 6 ? V(0, -1.2f, 8f + 2.6f * (t - 66.5f) + .045f * Mathf.Pow(t - 66.5f, 2.6f)) : V(0, 0, slide);
            if (shot == 1) { l.Fill = V(.75f, .55f, .1f); l.FillColor = V(.40f, .56f, .85f) * 5f; l.Galaxy = .20f; vesper.Lit = 1; vesper.Bright = 4.5f; vesper.Band = 2.4f; l.Stars = 1.2f; l.SkyTurn = Quaternion.Euler(20, 40, 75); l.Sun = V(-.55f, .75f, -.30f); l.SunColor = V(.55f, .72f, 1f) * 1.7f; }
            // Upright, the eye stands further round towards her bow; the Moon and the light go round with it, so that she stands against the Moon there too.
            var round = shot == 1 && Tall ? Quaternion.AngleAxis(-47, Vector3.up) : Quaternion.identity; moonWay.localRotation = round; if (shot == 1 && Tall) { l.Sun = round * l.Sun; l.Fill = round * l.Fill; vesper.Bright = 4.8f; vesper.Band = 3.0f; }
            if (shot == 4)
            {
                l.Fill = V(-.3f, .85f, -.2f); l.FillColor = V(.42f, .56f, .82f) * 1.6f; l.SkyTurn = SkyFrom(V(-.22f, .28f, .95f), V(-.5f, .8f, .1f)); l.Galaxy = .30f; l.Stars = 1.25f; l.OutFrom = l.BackFrom = Left; l.Fray = .85f;
                l.Out = Mathf.Lerp(.16f, .84f, Line(40.6f, 46f, t)) * Smooth(40.5f, 40.7f, t); if (t >= 46) l.Out = 1; l.Back = t < 50 ? 0 : t > 54 ? 1 : Mathf.Lerp(.16f, .86f, Line(50, 53.8f, t));
                float bare = Smooth(42, 46, t) * (1 - Smooth(50.5f, 53.5f, t)); l.FillColor *= (1 - bare) * 12f; l.Ambient *= 1 - bare; l.Sun = V(.3f, .8f, .75f); l.SunColor = V(.55f, .70f, 1f) * .5f * (1 - bare);
            }
            if (shot == 5) { l.Fill = V(-.7f, .6f, .35f); l.FillColor = V(.40f, .55f, .84f) * 14f; l.Ambient *= 1.6f; l.SkyTurn = SkyFrom(V(-.4f, .8f, .9f), V(-.9f, .1f, .3f)); l.Galaxy = .30f; l.Stars = 1.2f; l.Knots = true; }
            if (shot == 6) { l.Fill = V(-.6f, .7f, -.3f); l.FillColor = V(.40f, .55f, .84f) * 16f; l.Ambient = V(.30f, .40f, .60f) * 1.1f; l.Shape = .45f; l.SkyTurn = SkyFrom(V(.8f, .5f, .7f), Tall ? V(-.5f, .8f, .2f) : V(-.85f, .55f, .2f)); l.Galaxy = .36f; l.Stars = 1.15f; l.Knots = true; }
        }

        protected override float Breath(int shot, float t) => shot == 1 || shot == 4 || shot == 6 ? 0 : .0022f;

        protected override EndingPose Frame(int shot, float t, bool tall)
        {
            var turn = Root("Wreck").Find("Lantern").rotation; Vector3 L(float x, float y, float z) => turn * new Vector3(x, y, z); float k;
            switch (shot)
            {
                case 0: k = Line(0, 11, t); return tall ? EndingPose.Mix(new EndingPose(L(6.6f, .55f, -3.6f), L(-.5f, .1f, .2f), 44, 0), new EndingPose(L(6.9f, .75f, -1.6f), L(-.5f, .1f, .2f), 44, 0), k) : EndingPose.Mix(new EndingPose(L(6.3f, .42f, -4.0f), L(-.9f, .0f, 1.0f), 30, 0), new EndingPose(L(6.9f, .62f, -1.4f), L(-.9f, .05f, .6f), 30, 0), k);
                case 1: return tall ? new EndingPose(V(13.6f, 2.3f, 17.4f), V(0, 1.15f, .5f), 44) : new EndingPose(V(20.5f, 2.2f, 2.6f), V(0, 1.0f, 1.2f), 25);
                case 2: k = Glide(20, 34, t); return tall ? EndingPose.Mix(EndingPose.Along(L(4.6f, 1.3f, -9.4f), V(.02f, .12f, 1), 52, -3), EndingPose.Along(L(4.9f, 1.6f, -7.6f), V(.05f, .12f, 1), 50, -1), k) : EndingPose.Mix(EndingPose.Along(V(6.2f, .3f, -10.2f), V(.02f, .08f, 1), 36, -3), EndingPose.Along(V(6.6f, .7f, -8.4f), V(.07f, .09f, 1), 34, -1), k);
                case 3: k = Mathf.Pow(Line(32.5f, 40, t), 1.35f); return tall ? EndingPose.Mix(new EndingPose(V(-2.3f, -2.5f, -1.4f), V(0, .1f, 0), 40, 2, .05f), new EndingPose(V(-.80f, -.80f, -.48f), V(0, 0, 0), 38, 0, .05f), k) : EndingPose.Mix(new EndingPose(V(-2.2f, -2.2f, -1.3f), V(.15f, .15f, 0), 36, 3, .05f), new EndingPose(V(-.72f, -.72f, -.43f), V(0, 0, 0), 34, 0, .05f), k);
                case 4: return tall ? EndingPose.Along(V(12.2f, -2.9f, -32), V(-.36f, .34f, 1), 56) : EndingPose.Along(V(12.2f, -2.2f, -32), V(-.35f, .235f, 1), 36);
                case 5: k = Line(54, 66.5f, t); return tall ? EndingPose.Mix(EndingPose.Along(V(2.6f, 1.3f, -6.6f), V(-.26f, .10f, 1), 52, -2, .1f), EndingPose.Along(V(2.7f, 1.4f, -6.0f), V(-.24f, .12f, 1), 52, -1, .1f), k) : EndingPose.Mix(EndingPose.Along(V(2.9f, 1.15f, -5.6f), V(-.20f, .13f, 1), 36, -2, .1f), EndingPose.Along(V(3.0f, 1.25f, -5.0f), V(-.18f, .14f, 1), 36, -1, .1f), k);
                default: return tall ? EndingPose.Along(V(1.2f, 1.5f, -14), V(.02f, .12f - .036f * (1 - Glide(67, 75, t)), 1), 50) : EndingPose.Along(V(2.6f, 1.5f, -14), V(.05f, .055f - .070f * (1 - Glide(67, 75, t)), 1), 32);
            }
        }

        public override float ClosingGain => 1.7f;
        public override (float, float, float, float) Closing(bool tall) => tall ? (64f, 11f, 0, 1) : (64f, 0, 6f, 1);
        public override float Black(float t)
        {
            if (t < 4) return 1 - Smooth(1.5f, 4f, t);
            if (t >= 9.7f && t < 10.9f) return t < 10 ? Smooth(9.7f, 9.98f, t) : 1 - Smooth(10, 10.8f, t);
            if (t >= 20.6f && t < 22) return t < 21 ? Smooth(20.6f, 20.98f, t) : 1 - Smooth(21, 21.9f, t);
            return Smooth(79f, 79.95f, t);
        }
    }
}
