using UnityEngine;

namespace Deutschland.World
{
    internal static partial class StreetDetails
    {
        static readonly Color32[] Zwergenmuetzen =
        {
            new(206, 52, 44, 255), new(232, 146, 38, 255), new(46, 112, 186, 255), new(62, 140, 74, 255), new(142, 72, 160, 255)
        };

        /// <summary>Gartenzwerg, gut 70 cm hoch, Gesicht nach -Z. nr wählt Mützenfarbe und was er in der Hand hält.</summary>
        internal static Transform Gartenzwerg(Transform eltern, int nr)
        {
            var b = new Baukasten(eltern, "Gartenzwerg");
            var tinte = WorldMaterials.Get(Ink);
            var haut = WorldMaterials.Get(new Color32(240, 190, 150, 255));
            var bart = WorldMaterials.Get(new Color32(246, 242, 230, 255));
            var muetze = WorldMaterials.Get(Zwergenmuetzen[nr % Zwergenmuetzen.Length]);
            var jacke = WorldMaterials.Get(Zwergenmuetzen[(nr + 2) % Zwergenmuetzen.Length]);

            b.Profil(WorldMaterials.Get(new Color32(104, 138, 66, 255)), 0f, 0f, 12, (.2f, 0f), (.17f, .04f));
            foreach (float s in new[] { -1f, 1f })
            {
                b.Quader(tinte, s * .07f, .07f, -.03f, .1f, .07f, .19f);
                b.Rund(jacke, new Vector3(s * .13f, .3f, 0f), new Vector3(s * .19f, .2f, -.08f), .045f, .04f, 8);
                b.Blatt(haut, new Vector3(s * .19f, .19f, -.1f), Vector3.one * .038f);
                b.Blatt(tinte, new Vector3(s * .045f, .435f, -.115f), new Vector3(.016f, .022f, .012f));
            }
            b.Profil(jacke, 0f, 0f, 12, (.13f, .09f), (.16f, .17f), (.13f, .32f), (.07f, .37f));
            b.Profil(tinte, 0f, 0f, 12, (.165f, .16f), (.16f, .2f));
            b.Quader(WorldMaterials.Get(Warngelb), 0f, .18f, -.16f, .06f, .05f, .02f);
            b.Blatt(haut, new Vector3(0f, .42f, 0f), new Vector3(.125f, .11f, .12f));
            b.Blatt(bart, new Vector3(0f, .345f, -.075f), new Vector3(.11f, .12f, .07f));
            b.Blatt(haut, new Vector3(0f, .405f, -.135f), Vector3.one * .034f);
            // Die Mütze knickt oben ein Stück zur Seite.
            b.Profil(muetze, 0f, 0f, 12, (.145f, .46f), (.13f, .49f), (.08f, .6f));
            b.Rund(muetze, new Vector3(0f, .6f, 0f), new Vector3(.05f, .73f, .02f), .08f, .012f);

            var stiel = WorldMaterials.Get(Holz);
            switch (nr % 3)
            {
                case 0: // Schaufel
                    b.Rund(stiel, new Vector3(-.2f, .05f, -.13f), new Vector3(-.2f, .46f, -.13f), .012f, .012f, 6);
                    b.Quader(WorldMaterials.Get(Metall), -.2f, .5f, -.13f, .09f, .12f, .015f);
                    break;
                case 1: // Laterne, leuchtet nachts
                    b.Quader(tinte, .2f, .15f, -.14f, .07f, .02f, .07f);
                    b.Quader(WorldMaterials.Glow(Ivory, new Color(1f, .8f, .4f)), .2f, .11f, -.14f, .055f, .07f, .055f);
                    break;
                default: // Bierkrug
                    b.Rund(WorldMaterials.Get(Warngelb), new Vector3(.2f, .15f, -.15f), new Vector3(.2f, .24f, -.15f), .035f, .035f, 10);
                    b.Rund(bart, new Vector3(.2f, .24f, -.15f), new Vector3(.2f, .265f, -.15f), .04f, .035f, 10);
                    break;
            }
            return b.Fertig();
        }
    }
}
