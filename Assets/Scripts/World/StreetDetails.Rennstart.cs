using UnityEngine;

namespace Deutschland.World
{
    internal static partial class StreetDetails
    {
        /// <summary>Starttafel: Holzpfosten, Tafel mit Zielflaggenmuster und zwei Strohballen. Vorderseite nach -Z.</summary>
        internal static Transform Rennstart(Transform eltern)
        {
            var b = new Baukasten(eltern, "Starttafel");
            var tinte = WorldMaterials.Get(Ink);
            var weiss = WorldMaterials.Get(Ivory);
            var holz = WorldMaterials.Get(Holz);
            foreach (float s in new[] { -.85f, .85f }) b.Quader(holz, s, 1.2f, 0f, .1f, 2.4f, .1f);
            b.Quader(holz, 0f, 1.45f, 0f, 1.9f, 1.15f, .06f);
            b.Quader(weiss, 0f, 1.3f, -.04f, 1.75f, .7f, .03f);
            b.Schild("ANMELDUNG", 0f, 1.32f, -.07f, 1.5f, .3f, weiss, Ink);
            for (int x = 0; x < 10; x++)
                for (int y = 0; y < 2; y++)
                    b.Quader((x + y) % 2 == 0 ? tinte : weiss, -.7875f + x * .175f, 1.77f + y * .16f, -.045f, .175f, .16f, .03f);
            var stroh = WorldMaterials.Get(new Color32(222, 184, 92, 255));
            b.Quader(stroh, -1.7f, .28f, .1f, 1f, .55f, .55f);
            b.Quader(stroh, 1.7f, .28f, .1f, 1f, .55f, .55f);
            return b.Fertig();
        }
    }
}
