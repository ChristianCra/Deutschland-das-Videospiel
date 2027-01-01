using UnityEngine;

namespace Deutschland.World
{
    /// <summary>Aussehen der Werkstätten, der TÖV-Prüfstelle, der Fahrschule und der Ladentheken.</summary>
    internal static partial class StreetDetails
    {
        /// <summary>Texturiert die Halle aus Werkstatt.Init und richtet sie ein. Halle: 12 × 10 m, Mitte z = 11, Tore bei z = 6,2.</summary>
        internal static void Werkstatt(Transform root, string id, string name)
        {
            bool hinterhof = id == "kalle", land = id == "huber";
            Color wand = hinterhof ? new Color32(182, 170, 150, 255) : land ? new Color32(150, 92, 62, 255) : new Color32(222, 218, 206, 255);
            Color tor = hinterhof ? Rost : land ? Baggergruen : Himmelblau;
            var mauer = hinterhof ? Muster(Surface.WeatheredPlaster, wand) : land ? Muster(Surface.Wood, wand) : Muster(Surface.Brick, wand);

            foreach (Transform teil in root)
                switch (teil.name)
                {
                    case "Seitenwand": case "Rückwand": case "Torpfeiler": Wand(teil.gameObject, mauer, hinterhof ? 4f : 2f); break;
                    case "Hallendach": Texture(teil.gameObject, Surface.Roof, land ? Dachrot : Dunkelgrau, 3f, 2f); break;
                    case "Werkstatthof": Texture(teil.gameObject, hinterhof ? Surface.Roof : Surface.ConcretePanels, new Color32(128, 128, 130, 255), 4f, 4f); NearGrass.OhneGras(teil.GetComponent<Renderer>()); break;
                    case "Rolltor": Wand(teil.gameObject, Muster(Surface.RollerDoor, tor), 2f); break;
                    case "Büro": Wand(teil.gameObject, mauer, hinterhof ? 4f : 2f); break;
                    case "Reifenstapel": case "Hebebühne": Aus(teil.gameObject); break;
                }

            var halle = Part(root, "Hallenboden", 0f, .03f, 11f, 12f, .06f, 10f, Beton);
            Texture(halle, Surface.ConcretePanels, new Color32(150, 150, 148, 255), 3f, 2.5f);
            NearGrass.OhneGras(halle.GetComponent<Renderer>());
            var b = new Baukasten(root, "Ausbau Werkstatt");
            b.Schild(name.ToUpperInvariant(), 0f, 5.75f, 5.7f, 11.6f, 1.1f, Farbe(tor), Ivory);
            foreach (float s in Beidseitig)
            {
                b.Quader(Farbe(Dunkelgrau), s * 5.8f, 2.5f, 5.95f, .6f, 5f, .2f);
                for (int i = 0; i < 4; i++) b.Quader(Farbe(i % 2 == 0 ? Warngelb : Ink), s * 5.8f, .25f + i * .4f, 5.82f, .62f, .4f, .08f);
                // Außenwände: Fensterband.
                b.An(0f, 11f, s * 90f);
                b.Fenster(0f, 3.3f, -6.04f, 6f, 1.1f, Ink);
                b.Quader(Farbe(Dunkelgrau), 0f, .3f, -6.03f, 10f, .6f, .1f);
                b.An(0f, 0f);
                // Neonröhren.
                b.Quader(WorldMaterials.Glow(Weiss, new Color(.95f, 1f, 1.05f), true), s * 3f, 4.9f, 11f, .16f, .1f, 5f);
            }

            // Hebebühne: zwei Säulen, Tragarme, gelbe Auffahrschienen.
            foreach (float s in Beidseitig)
            {
                b.Quader(Farbe(tor), 3f + s * 1.5f, 1.5f, 11f, .3f, 3f, .5f);
                b.Quader(Farbe(Warngelb), 3f + s * .75f, .14f, 11f, .5f, .16f, 5f);
                b.Quader(Farbe(Ink), 3f + s * 1.1f, .3f, 11f, .9f, .12f, .2f);
            }

            // Rückwand innen: Werkbank, Lochwand, Regal.
            b.Quader(Muster(Surface.Wood, Holz), -3f, .95f, 15.2f, 4.6f, .1f, .8f, 2f);
            foreach (float x in new[] { -5f, -3f, -1f }) b.Quader(Farbe(Dunkelgrau), x, .45f, 15.2f, .12f, .9f, .7f);
            b.Quader(Farbe(Dunkelgrau), -3f, 2.1f, 15.65f, 4.4f, 1.5f, .08f);
            for (int i = 0; i < 9; i++)
            {
                b.Quader(Farbe(i % 3 == 0 ? Rot : Metall), -4.9f + i * .47f, 2.15f, 15.56f, .09f, .5f + i % 3 * .2f, .06f);
                b.Quader(Farbe(Metall), -4.9f + i * .47f, 2.45f + i % 3 * .1f, 15.55f, .22f, .12f, .06f);
            }
            b.Quader(Farbe(Rot), -1.2f, 1.25f, 15.2f, .6f, .5f, .4f);
            for (int f = 0; f < 3; f++)
            {
                b.Quader(Farbe(Dunkelgrau), 3f, .6f + f * .8f, 15.4f, 4f, .08f, .6f);
                for (int i = 0; i < 7; i++)
                    b.Rund(Farbe(new[] { Warngelb, Rot, Himmelblau, Metall }[(i + f) % 4]), new Vector3(1.3f + i * .55f, .64f + f * .8f, 15.35f), new Vector3(1.3f + i * .55f, .98f + f * .8f, 15.35f), .15f, .15f, 8);
            }

            // Reifenstapel: fünf einzelne Reifen mit Felge.
            for (int i = 0; i < 5; i++)
            {
                float x = -8f + (i % 2) * .06f, y = .02f + i * .35f;
                b.Rund(Farbe(Ink), new Vector3(x, y, 9f), new Vector3(x, y + .31f, 9f), .58f, .58f, 16);
                b.Rund(Farbe(Dunkelgrau), new Vector3(x, y + .3f, 9f), new Vector3(x, y + .33f, 9f), .34f, .34f, 12);
            }

            // Büro: Tür, Fenster, Dach.
            b.An(-8.2f, 13f);
            b.Dach(0f, 3f, 0f, 4.3f, 4.3f, Dunkelgrau);
            b.Tuer(1f, -2.05f, 1f, 2.1f, Ink);
            b.Fenster(-.8f, 1.6f, -2.05f, 1.6f, 1.1f, Ink);
            b.Schild(hinterhof ? "CHEF IST GLEICH DA" : land ? "HOFLADEN & TÖV" : "ANMELDUNG", 0f, 2.6f, -2.1f, 3.4f, .5f, Farbe(Ivory), Ink);
            b.An(0f, 0f);

            if (hinterhof)
            {
                b.Schild("NUR BARES IST WAHRES", 3f, 3.1f, 15.7f, 4f, .6f, Farbe(Rost), Ivory);
                // Alte Motorhauben und Auspuffrohre an der Wand.
                for (int i = 0; i < 3; i++) b.Quader(Farbe(new[] { Rot, Himmelblau, Baggergruen }[i]), 6.25f + i * .12f, .75f, 7.6f + i * .25f, .06f, 1.4f, 1.7f, 0f, Quaternion.Euler(0f, 0f, 12f));
                for (int i = 0; i < 4; i++) b.Rund(Farbe(Rost), new Vector3(6.3f, .12f + i * .16f, 10.5f), new Vector3(6.3f, .12f + i * .16f, 14.5f), .07f, .07f, 6);
            }
            else if (land)
            {
                var stroh = Muster(Surface.Roof, new Color32(222, 188, 96, 255));
                foreach (var (z, y) in new[] { (8f, .75f), (9.6f, .75f), (8.8f, 2.1f) }) b.Rund(stroh, new Vector3(6.2f, y, z), new Vector3(7.5f, y, z), .75f, .75f, 14, 1f);
            }
            else
                for (int i = 0; i < 3; i++) b.Rund(Farbe(i == 1 ? Himmelblau : Dunkelgrau), new Vector3(6.6f, 0f, 7.5f + i * .8f), new Vector3(6.6f, .9f, 7.5f + i * .8f), .32f, .32f, 12);
            b.Fertig();
        }

        /// <summary>Prüfhalle der TÖV-Station: 9 × 6 m, Mitte z = 3, vorn und hinten offen.</summary>
        internal static void Toev(Transform root)
        {
            foreach (Transform teil in root)
                switch (teil.name)
                {
                    case "Hallenwand": Wand(teil.gameObject, Muster(Surface.Brick, new Color32(226, 224, 216, 255)), 2f); break;
                    case "Prüfhalle": Texture(teil.gameObject, Surface.Roof, Dunkelgrau, 3f, 2f); break;
                    case "TÖV Hof": Texture(teil.gameObject, Surface.ConcretePanels, new Color32(150, 154, 158, 255), 3f, 3f); NearGrass.OhneGras(teil.GetComponent<Renderer>()); break;
                }
            var b = new Baukasten(root, "Ausbau TÖV");
            var blau = Farbe(Himmelblau);
            foreach (float yaw in new[] { 0f, 180f })
            {
                b.An(0f, 3f, yaw);
                b.Schild("TÖV PRÜFSTELLE", 0f, 5.35f, -3.15f, 9.4f, 1.1f, blau, Weiss);
                foreach (float s in Beidseitig)
                    for (int i = 0; i < 5; i++) b.Quader(Farbe(i % 2 == 0 ? Warngelb : Ink), s * 4.2f, .25f + i * .4f, -3.05f, .5f, .4f, .12f);
            }
            b.An(0f, 0f);
            // Grube mit Rost, Bremsenprüfstand, Messgerät. Alles flach, damit man durchfahren kann.
            b.Quader(Farbe(Ink), 0f, .045f, 3f, 1f, .02f, 5f);
            for (int i = 0; i < 12; i++) b.Quader(Farbe(Metall), 0f, .06f, .75f + i * .41f, 1f, .02f, .07f);
            foreach (float s in Beidseitig)
            {
                b.Quader(Farbe(Warngelb), s * .6f, .05f, 3f, .12f, .03f, 5f);
                b.Rund(Farbe(Steel), new Vector3(s * 1.1f, .03f, 1f), new Vector3(s * 2.3f, .03f, 1f), .07f, .07f, 8);
                b.Rund(Farbe(Steel), new Vector3(s * 1.1f, .03f, 1.35f), new Vector3(s * 2.3f, .03f, 1.35f), .07f, .07f, 8);
                b.Quader(WorldMaterials.Glow(Weiss, new Color(.95f, 1f, 1.05f), true), s * 2.5f, 4.95f, 3f, .16f, .1f, 4.5f);
                b.An(0f, 3f, s * 90f);
                b.Fenster(0f, 3.2f, -4.44f, 3.6f, 1.1f, Ink);
                b.An(0f, 0f);
            }
            b.Quader(blau, 3.65f, .9f, 4.6f, .5f, 1.8f, .6f);
            b.Quader(WorldMaterials.Glow(Leuchtgruen, new Color(.2f, .6f, .3f), true), 3.38f, 1.5f, 4.6f, .04f, .35f, .45f);
            b.Fertig();
        }

        /// <summary>Fahrschule: Haus 10 × 4 × 7 m, Vorderseite z = -3,5.</summary>
        internal static void Fahrschule(Transform root, GameObject haus, GameObject schild)
        {
            Gebaeude(haus, haus.transform.localScale, "altbau", new Color32(236, 232, 218, 255));
            Aus(schild);
            var b = new Baukasten(root, "Ausbau Fahrschule");
            b.Quader(Muster(Surface.ConcretePanels, new Color32(226, 222, 210, 255)), 0f, 1.9f, -3.56f, 10.1f, 3.8f, .16f, 4f);
            b.Quader(Farbe(Himmelblau), 0f, .2f, -3.62f, 10.14f, .4f, .2f);
            b.Tuer(0f, -3.7f, 1.8f, 2.5f, Ink);
            foreach (float s in Beidseitig)
            {
                b.Fenster(s * 3.1f, 1.6f, -3.68f, 3f, 1.7f, Ink);
                b.Lampe(s * 1.3f, 2.7f, -3.72f, .35f);
            }
            b.Schild("THEORIE: DI 19 UHR", -3.1f, 1.75f, -3.84f, 1.8f, .5f, Farbe(Warngelb), Ink);
            b.Schild("DURCHFALLQUOTE: GEHEIM", 3.1f, 1.75f, -3.84f, 1.8f, .5f, Farbe(Warngelb), Ink);
            b.Schild("FAHRSCHULE", 0f, 4.45f, -3.75f, 6f, .9f, Farbe(Himmelblau), Weiss);
            // Das L, das hier jeder einmal tragen musste.
            b.Quader(Farbe(Weiss), 4.1f, 4.9f, -3.3f, 1.3f, 1.3f, .12f);
            b.Quader(Farbe(Himmelblau), 3.85f, 4.95f, -3.38f, .2f, .9f, .05f);
            b.Quader(Farbe(Himmelblau), 4.1f, 4.6f, -3.38f, .7f, .2f, .05f);
            b.Fertig();
        }

        /// <summary>Holzbude aus alltag.json mit Giebeldach: Verkaufsstand, Schießbude oder Tierheim.</summary>
        internal static void Bude(Transform root, GameObject body, string kind, string label, Color tint)
        {
            var s = body.transform.localScale;
            if (s.y < 1.5f) { Theke(root, body, tint); return; }

            var wand = Muster(Surface.Wood, tint);
            Wand(body, wand, 2.5f);
            var b = new Baukasten(root, "Ausbau " + label);
            float f = -s.z * .5f;
            b.Satteldach(Muster(Surface.Brick, Dachrot), wand, 0f, s.y, 0f, s.x, .65f, s.z, .2f, 1.6f);
            b.Schild(label.ToUpperInvariant(), 0f, s.y - .25f, f - .1f, s.x * .94f, .4f, Farbe(Ink), Ivory);
            if (kind == "tierheim")
            {
                b.Tuer(s.x * .25f, f - .03f, .9f, 1.75f, Ink);
                b.Fenster(-s.x * .2f, 1.15f, f - .03f, 1.1f, .9f, Ivory);
                // Napf und Hundehütte neben dem Eingang.
                b.Rund(Farbe(Rot), new Vector3(-.25f, 0f, f - .5f), new Vector3(-.25f, .1f, f - .5f), .18f, .14f);
                b.Quader(wand, -s.x * .36f, .35f, f - .45f, .7f, .7f, .8f, 2f);
                b.Quader(Farbe(Ink), -s.x * .36f, .28f, f - .86f, .36f, .5f, .03f);
                b.Satteldach(Farbe(Dachrot), wand, -s.x * .36f, .7f, f - .45f, .7f, .3f, .8f, .08f, 0f);
            }
            else
            {
                b.Quader(Farbe(Ink), 0f, 1.45f, f - .02f, s.x * .86f, 1.1f, .06f);
                b.Quader(Muster(Surface.Wood, Holz), 0f, .88f, f - .2f, s.x * .92f, .08f, .5f, 2f);
                int lichter = Mathf.RoundToInt(s.x * 3f);
                for (int i = 0; i < lichter; i++)
                    b.Quader(WorldMaterials.Glow(Warngelb, new Color(1f, .75f, .3f), true), (i - (lichter - 1) * .5f) * s.x * .9f / lichter, s.y - .52f, f - .14f, .08f, .08f, .08f);
                if (kind == "schiessbude")
                    for (int i = 0; i < 6; i++)
                    {
                        float x = (i - 2.5f) * s.x * .135f;
                        b.Scheibe(Farbe(Weiss), x, 1.5f, f - .07f, .24f, .03f);
                        b.Scheibe(Farbe(Rot), x, 1.5f, f - .09f, .16f, .03f);
                        b.Scheibe(Farbe(Weiss), x, 1.5f, f - .11f, .07f, .03f);
                    }
                else
                    for (int i = 0; i < 5; i++)
                        b.Rund(Farbe(new[] { Rot, Warngelb, Ivory }[i % 3]), new Vector3((i - 2f) * s.x * .15f, .92f, f - .2f), new Vector3((i - 2f) * s.x * .15f, 1.12f, f - .2f), .09f, .08f, 8);
            }
            b.Fertig();
        }

        /// <summary>Ladentheke mit Holzfront, Arbeitsplatte und Kasse. Der Würfel bleibt als Kollision und Ansprechpunkt.</summary>
        internal static void Theke(Transform parent, GameObject theke, Color tint)
        {
            var s = theke.transform.localScale;
            Wand(theke, Muster(Surface.Wood, tint), 2.5f);
            var b = new Baukasten(parent, "Ausbau " + theke.name);
            b.wurzel.SetPositionAndRotation(theke.transform.position - Vector3.up * (s.y * .5f), theke.transform.rotation);
            b.Quader(Farbe(Ivory), 0f, s.y + .03f, 0f, s.x + .16f, .07f, s.z + .16f);
            b.Quader(Farbe(Ink), 0f, .06f, 0f, s.x + .04f, .12f, s.z + .04f);
            b.Quader(Farbe(Ink), s.x * .28f, s.y + .17f, 0f, .36f, .2f, .32f);
            b.Quader(WorldMaterials.Glow(Leuchtgruen, new Color(.2f, .6f, .3f), true), s.x * .28f, s.y + .32f, .05f, .26f, .12f, .04f);
            b.Fertig();
        }
    }
}
