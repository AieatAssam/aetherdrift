using UnityEngine;

namespace Aetherdrift.EditorTools
{
    /// <summary>What Chapter 4 alone has behind it: the light round a hidden Sun, and the Earth she came from.</summary>
    public static partial class ProjectBuilder
    {
        /// <summary>The Sun is behind the Moon, but the dust it lights is not. This stands behind the cathedral.</summary>
        static void DuskGlow(Transform sky)
        {
            var to = look.ToSun; var right = Vector3.Cross(Vector3.up, to).normalized; var up = Vector3.Cross(to, right);
            var card = Part(sky, "Dusk glow", Resources.GetBuiltinResource<Mesh>("Quad.fbx"), Mat("DuskGlow", Shader.Find("Aetherdrift/DuskGlow"), m =>
            {
                m.SetColor("_Color", new Color(.200f, .180f, .172f)); m.SetColor("_Core", new Color(.085f, .060f, .036f)); m.renderQueue = 2985;
            }), to * 600f);
            card.transform.localRotation = Quaternion.LookRotation(to, (right * .46f + up * .89f).normalized); card.transform.localScale = new Vector3(300f, 620f, 1f);
        }

        /// <summary>Six years on. She fills everything below the ship. We come in over the south: the Cape points at us, Madagascar lies this side of it, and north of them is the hole.</summary>
        static void HomeEarth(Transform sky)
        {
            var home = Quaternion.Euler(39.5f, 22f, 0) * Vector3.forward * 360f; var facing = -home.normalized; var right = Vector3.Cross(Vector3.up, home).normalized;
            // The same side is lit as on the Moon.
            var day = (look.ToSun * .55f + Vector3.up * .45f + facing * .42f + right * .22f).normalized;
            // Turned so that both shores, and the sea between them, lie above the order panel on a phone and to the left of it on a wide screen.
            var hole = (right * .86f + Vector3.up * .55f).normalized; var side = Vector3.Cross(Vector3.up, hole).normalized; const float Lean = 163f * Mathf.Deg2Rad; var north = Vector3.Cross(hole, side) * Mathf.Cos(Lean) + side * Mathf.Sin(Lean);
            CinematicBuilder.HomeEarth(sky, home, CinematicBuilder.WoundTowards(hole, north), 190f, day, new Color(2.6f, 2.45f, 2.3f));
        }
    }
}
