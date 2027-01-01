using UnityEngine;

namespace Deutschland.World
{
    /// <summary>Modelle der fünf Blitzer. -Z zeigt dem Verkehr entgegen, der auf sie zukommt, -X liegt die Fahrbahn.</summary>
    internal static partial class StreetDetails
    {
        static readonly Color Blitzergrau = new Color32(152, 156, 152, 255);

        internal static void Blitzer(Transform root, string id)
        {
            var b = new Baukasten(root, "Modell " + id);
            switch (id)
            {
                case "blitzer_busch": Starenkasten(b); Busch(b); break;
                case "blitzer_kita": Blitzersaeule(b); break;
                case "blitzer_baustelle": Blitzeranhaenger(b); break;
                case "blitzer_bayern": Maisfeldblitzer(b); break;
                case "blitzer_rhein": Brueckenblitzer(b); break;
                default: Starenkasten(b); break;
            }
            b.Fertig();
        }

        /// <summary>Kameralinse, Blitzfenster und Sichtscheibe auf einer Front bei z.</summary>
        static void Messkopf(Baukasten b, float x, float y, float z, float w, float h)
        {
            b.Quader(Farbe(Ink), x, y, z, w, h, .05f);
            b.Scheibe(Farbe(Metall), x - w * .24f, y, z - .05f, h * .36f, .08f, 14);
            b.Scheibe(WorldMaterials.Lack(new Color32(36, 48, 84, 255), .9f), x - w * .24f, y, z - .09f, h * .27f, .06f, 14);
            b.Quader(WorldMaterials.Lack(new Color32(168, 44, 40, 255), .7f), x + w * .22f, y, z - .04f, w * .42f, h * .62f, .05f);
        }

        /// <summary>Der graue Klassiker auf einem Pfosten.</summary>
        static void Starenkasten(Baukasten b)
        {
            b.Rund(Farbe(Steel), Vector3.zero, new Vector3(0f, 1.25f, 0f), .09f, .09f, 10);
            b.Quader(Farbe(Beton), 0f, .05f, 0f, .6f, .1f, .6f);
            b.Quader(Farbe(Blitzergrau), 0f, 1.65f, 0f, .58f, .85f, .62f);
            b.Quader(Farbe(Dunkelgrau), 0f, 2.1f, -.06f, .68f, .07f, .8f);
            Messkopf(b, 0f, 1.84f, -.32f, .48f, .32f);
            b.Quader(Farbe(Dunkelgrau), 0f, 1.45f, -.32f, .34f, .2f, .03f);
            b.Quader(Farbe(Warngelb), 0f, 1.3f, -.32f, .58f, .05f, .03f);
        }

        /// <summary>Halb verdeckt: Zweige vor Pfosten und Kasten, nur die Linse schaut heraus.</summary>
        static void Busch(Baukasten b)
        {
            var rng = new System.Random(4);
            foreach (var (x, y, z, r) in new[]
            {
                (.75f, .6f, .1f, .8f), (-.7f, .45f, .35f, .62f), (.1f, .6f, .75f, .85f), (.55f, 1.35f, .55f, .62f),
                (-.5f, 1.15f, .65f, .5f), (.25f, .4f, -.55f, .5f), (-.35f, .35f, -.4f, .42f)
            })
                b.Blatt(Farbe(r > .6f ? Hecke : new Color32(92, 136, 70, 255)), new Vector3(x, y, z), new Vector3(r, r * .85f, r), rng);
        }

        /// <summary>Moderne Säule vor der geschlossenen Kita.</summary>
        static void Blitzersaeule(Baukasten b)
        {
            b.Rund(Farbe(Beton), Vector3.zero, new Vector3(0f, .1f, 0f), .45f, .45f, 16);
            b.Rund(WorldMaterials.Lack(Dunkelgrau, .4f), new Vector3(0f, .1f, 0f), new Vector3(0f, 2.5f, 0f), .3f, .3f, 18);
            foreach (float y in new[] { .75f, 1.35f, 1.95f })
            {
                b.Rund(WorldMaterials.Lack(new Color32(30, 34, 44, 255), .85f), new Vector3(0f, y, 0f), new Vector3(0f, y + .34f, 0f), .315f, .315f, 18);
                b.Scheibe(WorldMaterials.Lack(new Color32(56, 74, 128, 255), .9f), 0f, y + .17f, -.31f, .1f, .05f, 12);
            }
            b.Rund(Farbe(Warngelb), new Vector3(0f, 2.3f, 0f), new Vector3(0f, 2.38f, 0f), .32f, .32f, 18);
            b.Profil(WorldMaterials.Lack(Dunkelgrau, .4f), 0f, 0f, 18, (.34f, 2.5f), (.3f, 2.6f), (.05f, 2.66f));

            // Tempo-30-Schild und das Schild der Kita, die es nicht mehr gibt.
            b.Rund(Farbe(Metall), new Vector3(1.1f, 0f, .2f), new Vector3(1.1f, 2.9f, .2f), .04f, .04f, 8);
            b.Scheibe(Farbe(Rot), 1.1f, 2.6f, .14f, .36f, .04f);
            b.Scheibe(Farbe(Weiss), 1.1f, 2.6f, .11f, .27f, .04f);
            b.Schild("30", 1.1f, 2.6f, .16f, .4f, .34f, null, Ink);
            b.Schild("KITA\nGESCHLOSSEN\nSEIT 2019", 1.1f, 1.85f, .14f, .85f, .6f, Farbe(Warngelb), Ink);
        }

        /// <summary>Gepanzerter Anhänger mit Deichsel, Rädern, Warnstreifen und Rundumleuchte.</summary>
        static void Blitzeranhaenger(Baukasten b)
        {
            var lack = WorldMaterials.Lack(new Color32(188, 192, 190, 255), .35f);
            b.Quader(Farbe(Dunkelgrau), 0f, .38f, 0f, 1.5f, .16f, 2.9f);
            b.Quader(lack, 0f, 1.05f, .05f, 1.5f, 1.2f, 2.5f);
            // Abgeschrägte Front und Dachkante, darunter das Messfenster.
            b.Quader(lack, 0f, 1.5f, -1.2f, 1.5f, .5f, .5f, 0f, Quaternion.Euler(-35f, 0f, 0f));
            b.Quader(Farbe(Dunkelgrau), 0f, 1.69f, .1f, 1.56f, .07f, 2.4f);
            Messkopf(b, -.1f, 1.05f, -1.22f, 1.05f, .42f);
            foreach (float s in Beidseitig)
            {
                // Rad mit Kotflügel, abgesenkt: der Anhänger lässt sich nicht wegziehen.
                b.Rund(Farbe(Ink), new Vector3(s * .72f, .33f, .25f), new Vector3(s * .92f, .33f, .25f), .33f, .33f, 16);
                b.Rund(Farbe(Metall), new Vector3(s * .91f, .33f, .25f), new Vector3(s * .94f, .33f, .25f), .18f, .18f, 10);
                b.Quader(lack, s * .84f, .72f, .25f, .26f, .07f, .95f);
                for (int i = 0; i < 8; i++)
                    b.Quader(Farbe(i % 2 == 0 ? Rot : Weiss), s * .757f, .58f, -1.05f + i * .3f, .02f, .2f, .3f);
                b.Quader(Farbe(Dunkelgrau), s * .757f, 1.2f, .5f, .02f, .5f, .7f);
                for (int i = 0; i < 4; i++) b.Quader(Farbe(Metall), s * .768f, 1.02f + i * .12f, .5f, .02f, .03f, .6f);
                b.Quader(Farbe(Dunkelgrau), s * .55f, .17f, -1.2f, .12f, .34f, .12f);
                b.Quader(Farbe(Rot), s * .6f, .62f, 1.32f, .2f, .12f, .04f);
                for (int i = 0; i < 4; i++) b.Quader(Farbe(i % 2 == 0 ? Rot : Weiss), s * (.1f + i * .17f), .85f, 1.31f, .17f, .16f, .03f);
            }
            // Deichsel mit Stützrad.
            foreach (float s in Beidseitig) b.Balken(Farbe(Steel), new Vector3(s * .5f, .4f, 1.4f), new Vector3(0f, .4f, 2.5f), .09f);
            b.Balken(Farbe(Steel), new Vector3(0f, .4f, 2.4f), new Vector3(0f, .4f, 2.85f), .1f);
            b.Rund(Farbe(Ink), new Vector3(-.05f, .13f, 2.3f), new Vector3(.05f, .13f, 2.3f), .13f, .13f, 10);
            b.Balken(Farbe(Steel), new Vector3(0f, .15f, 2.3f), new Vector3(0f, .75f, 2.3f), .06f);
            // Rundumleuchte und Beschriftung.
            b.Rund(Farbe(Ink), new Vector3(.45f, 1.72f, .9f), new Vector3(.45f, 1.78f, .9f), .12f, .12f, 10);
            b.Rund(WorldMaterials.Glow(Bauorange, new Color(1f, .5f, .08f), true), new Vector3(.45f, 1.78f, .9f), new Vector3(.45f, 1.98f, .9f), .1f, .08f, 10);
            b.An(0f, 0f, 90f);
            b.Schild("HIER WIRD GEARBEITET", .6f, 1.2f, -.78f, .9f, .2f, null, Ink);
        }

        /// <summary>Tarnkasten auf Dreibein zwischen Maispflanzen.</summary>
        static void Maisfeldblitzer(Baukasten b)
        {
            var tarn = new Color32(106, 124, 66, 255);
            for (int i = 0; i < 3; i++)
            {
                float w = (i * 120f + 90f) * Mathf.Deg2Rad;
                b.Balken(Muster(Surface.Wood, Holz), new Vector3(Mathf.Cos(w) * .5f, 0f, Mathf.Sin(w) * .5f), new Vector3(0f, 1.25f, 0f), .07f);
            }
            b.Quader(Farbe(tarn), 0f, 1.55f, 0f, .6f, .6f, .6f);
            b.Quader(Farbe(new Color32(78, 92, 50, 255)), .16f, 1.68f, .02f, .32f, .24f, .62f);
            b.Quader(Farbe(new Color32(134, 116, 70, 255)), -.17f, 1.4f, .02f, .28f, .2f, .62f);
            Messkopf(b, 0f, 1.6f, -.31f, .48f, .3f);
            // Strohhut als Tarnung.
            var stroh = Farbe(new Color32(224, 190, 104, 255));
            b.Rund(stroh, new Vector3(0f, 1.86f, 0f), new Vector3(0f, 1.9f, 0f), .55f, .52f, 16);
            b.Rund(stroh, new Vector3(0f, 1.9f, 0f), new Vector3(0f, 2.12f, 0f), .28f, .22f, 14);
            b.Rund(Farbe(Rot), new Vector3(0f, 1.9f, 0f), new Vector3(0f, 1.96f, 0f), .29f, .28f, 14);
            b.Schild("PROVISION HIER", .95f, .85f, -.25f, .9f, .3f, Muster(Surface.Wood, Holz), Ivory);
            b.Balken(Farbe(Holz), new Vector3(.95f, 0f, -.2f), new Vector3(.95f, .8f, -.2f), .06f);

            // Maisreihen hinter und neben dem Kasten.
            var gruen = Farbe(new Color32(96, 140, 58, 255));
            var hell = Farbe(new Color32(128, 168, 72, 255));
            var rng = new System.Random(9);
            for (int reihe = 0; reihe < 3; reihe++)
            for (int i = 0; i < 7; i++)
            {
                float x = .8f + reihe * .65f + (float)rng.NextDouble() * .2f, z = -1.4f + i * .7f + (float)rng.NextDouble() * .25f, h = 1.9f + (float)rng.NextDouble() * .5f;
                if (reihe == 0 && z < .2f) continue;
                b.Rund(gruen, new Vector3(x, 0f, z), new Vector3(x, h, z), .035f, .02f, 5);
                for (int k = 0; k < 5; k++)
                {
                    float w = k * 137f * Mathf.Deg2Rad + i, y = .4f + k * .32f;
                    Vector3 a = new(x, y, z), spitze = new(x + Mathf.Cos(w) * .5f, y + .22f, z + Mathf.Sin(w) * .5f);
                    b.Balken(k % 2 == 0 ? gruen : hell, a, spitze, .05f);
                }
                b.Rund(Farbe(Warngelb), new Vector3(x + .06f, h * .55f, z), new Vector3(x + .12f, h * .55f + .26f, z), .05f, .03f, 6);
                b.Rund(stroh, new Vector3(x, h, z), new Vector3(x, h + .2f, z), .02f, .05f, 5);
            }
        }

        /// <summary>Galgen am Brückengeländer mit zwei Messköpfen, einer je Richtung.</summary>
        static void Brueckenblitzer(Baukasten b)
        {
            b.Quader(Farbe(Steel), 0f, .06f, 0f, .6f, .12f, .6f);
            b.Rund(Farbe(Steel), Vector3.zero, new Vector3(0f, 3.6f, 0f), .13f, .09f, 12);
            b.Balken(Farbe(Steel), new Vector3(.1f, 3.5f, 0f), new Vector3(-1.5f, 3.5f, 0f), .14f);
            b.Balken(Farbe(Steel), new Vector3(0f, 2.8f, 0f), new Vector3(-.8f, 3.45f, 0f), .08f);
            b.Quader(WorldMaterials.Lack(new Color32(40, 74, 124, 255), .4f), -1.25f, 3.15f, 0f, .7f, .55f, .8f);
            b.Quader(Farbe(Dunkelgrau), -1.25f, 3.45f, 0f, .8f, .06f, .95f);
            Messkopf(b, -1.25f, 3.18f, -.41f, .58f, .34f);
            b.Quader(Farbe(Blitzergrau), 0f, 1.3f, -.16f, .4f, .7f, .25f);
            b.Quader(Farbe(Warngelb), 0f, 1.5f, -.3f, .28f, .18f, .03f);
            b.Schild("WENDEN ZWECKLOS", 0f, 2.35f, -.16f, .95f, .3f, Farbe(Weiss), Rot);
            b.An(0f, 0f, 180f);
            Messkopf(b, 1.25f, 3.18f, -.41f, .58f, .34f);
            b.An(0f, 0f);
            // Rettungsring und Möwe: man ist schließlich über dem Rhein.
            for (int i = 0; i < 16; i++)
            {
                float w = i * Mathf.PI / 8f, n = (i + 1) * Mathf.PI / 8f;
                b.Rund(Farbe(i / 2 % 2 == 0 ? Rot : Weiss), new Vector3(.2f, .75f + Mathf.Sin(w) * .26f, Mathf.Cos(w) * .26f), new Vector3(.2f, .75f + Mathf.Sin(n) * .26f, Mathf.Cos(n) * .26f), .06f, .06f, 6);
            }
            b.Blatt(Farbe(Weiss), new Vector3(-1.25f, 3.62f, .05f), new Vector3(.1f, .1f, .2f));
            b.Blatt(Farbe(Weiss), new Vector3(-1.25f, 3.76f, -.12f), Vector3.one * .07f);
            b.Quader(Farbe(Bauorange), -1.25f, 3.75f, -.22f, .03f, .03f, .1f);
            foreach (float s in Beidseitig) b.Quader(Farbe(Metall), -1.25f + s * .09f, 3.64f, .08f, .04f, .08f, .3f);
        }
    }
}
