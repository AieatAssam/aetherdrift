using UnityEngine;

namespace Aetherdrift.Cinematic
{
    /// <summary>
    /// The Judas, 70 s. One take, from the Vesper's stern, looking back, only ever moving away. She stands still in this scene and everything
    /// she leaves is carried off behind her, so the far end of the film is as steady as the near one.
    /// </summary>
    public sealed class EndingJudas : EndingReel
    {
        public const float Stop = 52f;
        public override float Length => 70f;
        protected override float[] Cuts => cuts; static readonly float[] cuts = { 0 };
        public override System.Collections.Generic.IEnumerable<float> Warm { get { yield return 4; yield return 24; yield return 34; yield return 47; yield return 60; } }
        public override bool Needs(int shot, string set) => set == "Stern" || set == "Sky" || set == "Field" || set == Sold;
        string Sold => Facts.Betrayed == "cinder" ? "Cinder" : Facts.Betrayed == "choir" ? "Choir" : "Guild";

        EndingShip stern, heart; EndingShip[] hulls; Quaternion[] turns; Transform fleet, field, earth; Vector3 earthAt; Renderer glare, core;
        protected override void Bound()
        {
            stern = Ship("Stern", "Vesper"); fleet = Root(Sold); field = Root("Field"); earth = Root("Sky").Find("Earth"); earthAt = earth.localPosition; heart = Ship("Field", "Heart"); hulls = fleet.GetComponentsInChildren<EndingShip>(true); turns = new Quaternion[hulls.Length];
            for (int i = 0; i < hulls.Length; i++) turns[i] = Quaternion.Euler(0, Mathf.Lerp(-34, 34, Mathf.Repeat(hulls[i].Seed * 5.17f, 1)), 0);
            glare = Root("Field").Find("Heart glare").GetComponent<Renderer>(); core = Root("Field").Find("Heart core").GetComponent<Renderer>();
        }

        // How far behind they are. She never slows.
        static readonly float[] when = { 0, 9, 14, 20.5f, 26, 36, 44, 52, 60, 70 }, gone = { 0, 1.6f, 6.5f, 21, 42, 104, 172, 254, 344, 462 };
        static float Away(float t)
        {
            int i = 0; while (i < when.Length - 2 && t >= when[i + 1]) i++; float M(int j) => j == 0 ? .09f : j == when.Length - 1 ? 11.8f : (gone[j + 1] - gone[j - 1]) / (when[j + 1] - when[j - 1]);
            float h = when[i + 1] - when[i], u = Mathf.Clamp01((t - when[i]) / h), u2 = u * u, u3 = u2 * u; return (2 * u3 - 3 * u2 + 1) * gone[i] + (u3 - 2 * u2 + u) * h * M(i) + (3 * u2 - 2 * u3) * gone[i + 1] + (u3 - u2) * h * M(i + 1);
        }

        static readonly float[] pulses = { 20.7f, 23.4f, 25.9f, 28.2f, 30.3f, 32.2f, 34.0f, 35.7f, 37.3f, 38.9f, 40.4f, 41.9f, 43.3f, 44.7f, 46.0f, 47.3f, 48.5f, 49.7f, 50.8f };
        static float Awake(float t)
        {
            if (t < 20.6f || t >= Stop) return 0; float v = 0; foreach (float p in pulses) v = Mathf.Max(v, Pulse(p, t, .28f, Mathf.Lerp(.7f, 1.6f, Line(20, 40, t))));
            return (Mathf.Lerp(.16f, .5f, Smooth(24, 38, t)) + v * .7f) * Mathf.Lerp(1.5f, 1.6f, Smooth(20.6f, 40, t));
        }

        public override void Stage(int shot, float t, ref EndingLook l)
        {
            // Upright the picture is narrow: the Earth comes in under them, so that when they stop there is still a world in it.
            earth.localPosition = Tall ? V(84, -214, -880) : earthAt; l.Disc = earth; float away = Away(t), call = Awake(t); fleet.localPosition = field.localPosition = V(Tall ? .075f * away * Smooth(14, 30, t) : 0, 1.2f, 1 - away);     // upright they pass clear of our spire
             bool stopped = t >= Stop;
            l.SkyTurn = SkyFrom(V(.62f, .47f, -1f), V(-.4f, .9f, .1f)); l.Galaxy = .34f; l.RichAt = V(.06f, .06f, -1f); l.Rich = 1; l.MendAt = V(-.0104f, .015f, -1f); l.HideAt = V(-.1296f, .028f, -1f); l.Hide = .012f; l.Stars = 1.05f; l.Ambient = V(.30f, .30f, .36f) * .20f; float cold = Smooth(17f, 34f, t);
            l.Sun = SunFrom; l.SunColor = V(1f, .86f, .70f) * Mathf.Lerp(3.2f, 4f, cold); l.Fill = V(-.5f, .4f, .6f); l.Wrap = .4f; l.FillColor = Vector3.Lerp(V(1f, .60f, .30f) * 1.8f, V(.55f, .60f, .75f) * 1.5f, cold);
            // The Moon's shadow crosses them while they call: hours have gone by.
            l.UmbraWay = V(1f, .15f, .10f); l.UmbraSoft = 22; l.UmbraAt = Mathf.Lerp(-70, 110, Smooth(26, 47, t)) + -away * .10f;
            l.LampAt = field.position + HeartAt; l.LampColor = V(.70f, .86f, 1f); l.Lamp = call * Mathf.Lerp(80f, 26f, Smooth(24, 40, t)); l.LampSoft = 1.2f;
            heart.Lit = 1; heart.Bright = call * 1.5f; float far = 1 + away * .020f; Tint(glare, V(.62f, .82f, 1.15f) * call * .75f * Mathf.Lerp(.45f, 1.0f, Line(20, 60, away))); Tint(core, V(.85f, .97f, 1.1f) * call * 1.6f); glare.transform.localScale = Vector3.one * 7f * far;
            l.Drift = V(.03f, .015f, -away); l.Dust = 1.0f; l.PassWay = V(.05f, 0, -1); l.PassDeep = 26; l.PassPush = 30 ; l.PassAt = Mathf.Lerp(-70, 260, Line(35.5f, 47f, t)); l.PassDark = .6f;
            if (t >= 47) l.PassAt = 400;
            l.OutFrom = V(.02f, -.05f, -1); l.Fray = 1.35f; l.FrayMove = Mathf.Min(t, Stop) * .015f; l.Out = Mathf.Lerp(.13f, .52f, Mathf.Pow(Line(36.4f, 49.5f, t), .9f)) * Smooth(36.2f, 36.5f, t); l.BackFrom = V(.3f, .45f, 1f); l.Back = t < 53.2f ? 0 : Mathf.Lerp(.42f, 1f, Line(53.2f, 61f, t));

            stern.Lit = 0; stern.Shade = Mathf.Lerp(.75f, .34f, Smooth(12f, 32f, t)); stern.KinFrom = V(-.7f, .1f, -.7f).normalized; stern.Kin = V(1f, .56f, .24f) * 3.5f * (1 - cold); stern.NearColor = Color.black; stern.LampOn = 0; stern.Throat = 0; l.Shape = 0;
            // Nobody is left to light her. When the stars come back they give her spire an edge.
            if (stopped) { float back = Smooth(53.2f, 60f, t); l.Shape = back; l.Fill = V(-.6f, .55f, -.35f); l.FillColor = V(.46f, .54f, .74f) * Mathf.Lerp(.7f, 34f, back); }
            if (!stopped) { l.QuietAt = fleet.position - V(0, 0, 4) - D.Main.transform.position; l.Quiet = .20f * Smooth(14, 27, t); }
            bool choir = Sold == "Choir", torches = Sold == "Cinder";
            for (int i = 0; i < hulls.Length; i++)
            {
                var s = hulls[i]; float r = Mathf.Repeat(s.Seed * 7.31f, 1), off = i == hulls.Length - 1 ? Stop : Mathf.Lerp(44.2f, 51.2f, Mathf.Pow((Order(i) + .5f) / hulls.Length, .8f)), v = t < off ? 1 : 0;
                // One of them dips a lamp and lifts it, as if somebody waved.
                if (i == 0) v *= 1 - .9f * Smooth(10.6f, 11.0f, t) * (1 - Smooth(11.3f, 11.7f, t)); 
                s.LampOn = 1; s.LampOff = 0; s.LampGain = v * (choir ? 2.4f : 1f) * Mathf.Lerp(1.5f, 4.5f, Smooth(20, 160, away)) * Mathf.Lerp(1, .6f, Smooth(14, 26, t)); s.Lit = .9f; s.Bright = v * Mathf.Lerp(3.2f, 1.6f, cold); s.Heat = 1; s.KinFrom = (V(.4f, .8f, -5.5f) + V(0, 0, 3.5f * (1 - cold)) - s.transform.localPosition).normalized; s.Kin = V(1f, .57f, .25f) * Mathf.Lerp(choir ? 4.2f : 2.6f, .5f, cold) * v; s.Throat = 0; if (!torches) s.Near = new Vector4(.2f, 1.0f, .5f, 1.0f); s.NearColor = (torches ? new Color(1f, .40f, .10f) * 2.6f : choir ? new Color(1f, .68f, .36f) * 2.0f : new Color(1f, .74f, .42f) * 2.2f) * v;
                s.transform.localRotation = Rest(s, i) * Quaternion.Slerp(Quaternion.identity, turns[i], choir ? 0 : Ease(25.5f + r * 2f, 34f + r * 2, t));
            }
            if (stopped) l.Lamp = 0; if (field.gameObject.activeSelf == stopped) field.gameObject.SetActive(!stopped); if (fleet.gameObject.activeSelf == stopped) fleet.gameObject.SetActive(!stopped);
        }
        int Order(int i) => (i * 7 + 3) % hulls.Length;
        Quaternion[] rest; Quaternion Rest(EndingShip s, int i) { if (rest == null) { rest = new Quaternion[hulls.Length]; for (int k = 0; k < hulls.Length; k++) rest[k] = Quaternion.Euler(hulls[k].Rest); } return rest[i]; }
        public static readonly Vector3 SunFrom = new Vector3(.86f, .42f, -.22f); public static readonly Vector3 HeartAt = new Vector3(.55f, .92f, -4.6f);

        protected override float Breath(int shot, float t) => .0022f;
        protected override EndingPose Frame(int shot, float t, bool tall) => // Over our own roofs, looking back: the spire stands black at the right of everything they were to us.
            tall ? EndingPose.Along(V(.62f, 4.05f, 6.6f), V(.02f, -.075f, -1), 52, 0, .05f) : EndingPose.Along(V(1.15f, 3.95f, 6.0f), V(0, -.055f, -1), 36, 0, .05f);

        public override (float, float, float, float) Closing(bool tall) => tall ? (66f, 8f, 0, 1) : (66f, 0, 0, 1);
        public override float Black(float t) => t < 2.2f ? 1 - Smooth(.2f, 2.2f, t) : Smooth(68.4f, 69.9f, t);
    }
}
