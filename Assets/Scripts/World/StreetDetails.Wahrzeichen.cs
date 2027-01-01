using System.Collections.Generic;
using Deutschland.Data;
using UnityEngine;

namespace Deutschland.World
{
    /// <summary>
    /// Fassaden und Anbauten für die Wahrzeichen aus map.json, die sonst einfarbige Grundformen wären.
    /// Die Grundformen bleiben als Kollision stehen, hier kommt nur das Aussehen dazu. Vorderseite ist -Z.
    /// </summary>
    internal static partial class StreetDetails
    {
        static readonly Color Weiss = new Color32(240, 238, 230, 255);
        static readonly Color Ziegelrot = new Color32(158, 82, 62, 255);
        static readonly Color Dachrot = new Color32(150, 70, 50, 255);
        static readonly Color Gold = new Color32(232, 192, 64, 255);
        static readonly Color Beton = new Color32(176, 174, 168, 255);
        static readonly Color Asphalt = new Color32(92, 94, 98, 255);
        static readonly Color Himmelblau = new Color32(58, 110, 181, 255);
        static readonly Color Hecke = new Color32(70, 112, 62, 255);
        static readonly Color Polizeiblau = new Color32(46, 92, 138, 255);
        static readonly Color Dunkelgrau = new Color32(70, 73, 78, 255);

        static readonly float[] Beidseitig = { -1f, 1f };

        static Material Farbe(Color c) => WorldMaterials.Get(c);

        /// <summary>Gibt die Wurzel der Anbauten zurück (mit ihren Hindernissen) oder null, wenn das Wahrzeichen keine braucht.</summary>
        internal static Transform Wahrzeichen(Transform root, LandmarkData l, List<GameObject> g)
        {
            var b = new Baukasten(root, "Ausbau " + l.name);
            switch (l.id)
            {
                case "dom": Dom(b, g); break;
                case "karneval": Karneval(b, g); break;
                case "ministerien": Ministerien(b); break;
                case "fernsehturm": Fernsehturm(b, g); break;
                case "kran_1": case "kran_2": case "kran_3": case "kran_4": Kran(b, g, l.id[^1..]); break;
                case "stahlwerk": Stahlwerk(b, g); break;
                case "logistikzentrum": Logistikzentrum(b); break;
                case "hauptbahnhof":
                    for (int i = 0; i < 4; i++) Wand(g[i], Muster(Surface.ConcretePanels, Sandstein), 5f);
                    break;
                case "regionalbahnhof": BahnhofRueckseite(b, g[0], 40f, 8f, 12f, 15f, "REGIONALBAHNHOF"); break;
                case "dorfbahnhof": BahnhofRueckseite(b, g[0], 20f, 6f, 10f, 0f, "SCHANZENDORF"); break;
                case "stadion": Stadion(b, g); break;
                case "brauerei": Brauerei(b, g); break;
                case "festplatz_bayern": Festzelt(b, g); break;
                case "maibaum": Maibaum(b, g); break;
                case "casino": Casino(b, g); break;
                case "baeckerei":
                    Ladenhaus(b, g, 12f, 7f, 9f, "altbau", new Color32(233, 217, 182, 255), Dachrot, "KRUSTE & KRÜMEL", Ivory, Farbe(Holz));
                    Brezel(b, 4.9f, 4.3f, -5.1f);
                    break;
                case "apotheke":
                    Ladenhaus(b, g, 11f, 8f, 9f, "altbau", new Color32(243, 241, 234, 255), new Color32(46, 139, 87, 255), "APOTHEKE", Weiss, Farbe(Rot));
                    Apothekenkreuz(b, 4.6f, 4.6f, -5.3f);
                    break;
                case "post":
                    Ladenhaus(b, g, 16f, 7f, 11f, "altbau", new Color32(242, 208, 75, 255), Dunkelgrau, "POST & PAKETE", Warngelb, Farbe(Ink));
                    Paketwand(b);
                    break;
                case "kneipe":
                    Ladenhaus(b, g, 14f, 7f, 12f, "bauernhaus", new Color32(196, 150, 110, 255), new Color32(62, 107, 58, 255), "ZUM DURSTIGEN DACKEL", Ink, Farbe(Gold));
                    Kneipe(b);
                    break;
                case "supermarkt": Supermarkt(b, g); break;
                case "baumarkt": Baumarkt(b, g); break;
                case "polizeiwache": Polizeiwache(b, g); break;
                case "wertstoffhof": Wertstoffhof(b, g); break;
                case "freibad": Freibad(b, g); break;
                case "feuerwache": Schlauchturm(b, g[6]); break;
                case "schule": Schule(b, g); break;
                case "friedhof": Friedhof(b, g); break;
                case "dorfkirche": Dorfkirche(b, g); break;
                case "parkhaus": Parkhaus(b, g); break;
                case "kleingaerten": Kleingaerten(b, g); break;
                case "autohaus": Autohaus(b, g); break;
                case "gebrauchtwagen": Gebrauchtwagen(b, g); break;
                default:
                    Object.Destroy(b.wurzel.gameObject);
                    return null;
            }
            return b.Fertig();
        }

        // ---------- Läden ----------

        /// <summary>Zweigeschossiges Ladenhaus. Teile: Haus, Vordach, Schildträger, Vorplatz.</summary>
        static void Ladenhaus(Baukasten b, List<GameObject> g, float w, float h, float d, string fassade, Color wand, Color akzent,
            string name, Color schrift, Material tafel)
        {
            float f = -d * .5f;
            Gebaeude(g[0], new Vector3(w, h, d), fassade, wand);
            Aus(g[1]);
            Texture(g[3], Surface.Paving, Pflaster, w * .5f, 3f);

            // Erdgeschoss mit Sockel, Schaufenstern und Eingang.
            b.Quader(Muster(Surface.ConcretePanels, Color.Lerp(wand, Ivory, .35f)), 0f, 1.62f, f - .06f, w + .1f, 3.24f, .18f, 4f);
            b.Quader(Farbe(akzent), 0f, .2f, f - .1f, w + .14f, .4f, .2f);
            b.Tuer(0f, f - .22f, 1.7f, 2.5f, Ink);
            foreach (float s in Beidseitig)
            {
                b.Fenster(s * w * .29f, 1.55f, f - .2f, w * .3f, 1.75f, Ink);
                b.Lampe(s * 1.35f, 2.55f, f - .25f, .3f);
                b.Rund(Farbe(Steel), new Vector3(s * (w * .5f - .15f), 0f, f - .24f), new Vector3(s * (w * .5f - .15f), h, f - .24f), .07f, .07f, 6);
            }

            // Gestreifte Markise mit Volant.
            int streifen = Mathf.RoundToInt(w * .85f / .6f);
            float breite = w * .85f / streifen;
            var neigung = Quaternion.Euler(-14f, 0f, 0f);
            for (int i = 0; i < streifen; i++)
            {
                var stoff = Farbe(i % 2 == 0 ? akzent : Weiss);
                float x = (i - (streifen - 1) * .5f) * breite;
                b.Quader(stoff, x, 3.02f, f - .95f, breite, .07f, 1.75f, 0f, neigung);
                b.Quader(stoff, x, 2.68f, f - 1.78f, breite, .3f, .05f);
            }

            float schildBreite = g[2].transform.localScale.x;
            b.Schild(name, 0f, h + .62f, g[2].transform.localPosition.z - .26f, schildBreite, 1.2f, tafel, schrift);

            // Rückseite: Lieferantentür und Klimagerät.
            b.An(0f, 0f, 180f);
            b.Quader(Farbe(Dunkelgrau), w * .2f, 1.1f, f - .05f, 1.1f, 2.2f, .12f);
            b.Lampe(w * .2f, 2.45f, f - .15f, .35f);
            b.An(0f, 0f);
            b.Lueftung(w * .2f, h + .2f, d * .2f);
        }

        static void Brezel(Baukasten b, float x, float y, float z)
        {
            b.Balken(Farbe(Ink), new Vector3(x, y + .95f, z + .6f), new Vector3(x, y + .95f, z - .1f), .06f);
            var teig = WorldMaterials.Lack(new Color32(168, 96, 44, 255), .35f);
            // Geschlungene Kurve: großer Bogen oben, zwei Schlaufen, Enden kreuzen sich.
            var punkte = new List<Vector3>();
            for (int i = 0; i <= 28; i++)
            {
                float t = Mathf.Lerp(-.22f, 1.22f, i / 28f) * Mathf.PI;
                float r = .55f + .22f * Mathf.Cos(2f * t);
                punkte.Add(new Vector3(x + Mathf.Cos(t) * r * 1.15f, y + .1f + Mathf.Sin(t) * r * .95f, z + (i % 2) * .01f));
            }
            punkte.Insert(0, new Vector3(x - .2f, y + .35f, z - .09f));
            punkte.Add(new Vector3(x + .2f, y + .35f, z - .09f));
            for (int i = 1; i < punkte.Count; i++) b.Rund(teig, punkte[i - 1], punkte[i], .1f, .1f, 6);
        }

        static void Apothekenkreuz(Baukasten b, float x, float y, float z)
        {
            var licht = WorldMaterials.Glow(new Color32(60, 190, 100, 255), new Color(.2f, .85f, .4f), true);
            b.Balken(Farbe(Ink), new Vector3(x, y, z + .8f), new Vector3(x, y, z), .08f);
            b.Quader(licht, x, y, z, 1.3f, .42f, .16f);
            b.Quader(licht, x, y, z, .42f, 1.3f, .16f);
        }

        static void Paketwand(Baukasten b)
        {
            // Briefkasten und Abholfächer an der Seitenwand, Pakete neben dem Eingang.
            b.An(0f, 0f, 90f);
            b.Quader(Farbe(Dunkelgrau), 0f, 1.1f, -8.35f, 5f, 2.2f, .6f);
            for (int i = 0; i < 6; i++)
            for (int j = 0; j < 4; j++)
                b.Quader(Farbe(Warngelb), -2.05f + i * .82f, .32f + j * .52f, -8.68f, .74f, .44f, .06f);
            b.Schild("PAKETWAND: FACH KLEMMT", 0f, 2.5f, -8.4f, 5f, .5f, Farbe(Ink), Warngelb);
            b.An(0f, 0f);
            b.Quader(Farbe(Warngelb), 6.9f, .85f, -6.1f, .7f, 1.1f, .5f);
            b.Quader(Farbe(Ink), 6.9f, 1.2f, -6.37f, .5f, .07f, .04f);
            b.Quader(Farbe(Ink), 6.9f, .15f, -6.1f, .2f, .3f, .2f);
            var pappe = Farbe(new Color32(186, 142, 92, 255));
            b.Quader(pappe, -6.9f, .35f, -6.05f, .9f, .7f, .7f);
            b.Quader(pappe, -6.95f, .95f, -6.05f, .6f, .5f, .55f);
            b.Quader(pappe, -6.05f, .25f, -6f, .6f, .5f, .5f);
        }

        static void Kneipe(Baukasten b)
        {
            // Dackel als Ausleger über der Tür.
            float x = 5.6f, y = 4.2f, z = -7.1f;
            b.Balken(Farbe(Ink), new Vector3(x, y + .85f, -6.1f), new Vector3(x, y + .85f, z - .1f), .08f);
            b.Scheibe(Farbe(Ivory), x, y, z, .8f, .1f);
            b.Scheibe(Farbe(new Color32(62, 107, 58, 255)), x, y, z + .03f, .9f, .1f);
            var hund = Farbe(new Color32(120, 66, 36, 255));
            b.Quader(hund, x, y - .05f, z - .1f, .85f, .24f, .08f);
            b.Quader(hund, x - .46f, y + .18f, z - .1f, .3f, .24f, .09f);
            b.Quader(hund, x - .62f, y + .12f, z - .1f, .2f, .12f, .08f);
            b.Quader(Farbe(Ink), x - .36f, y + .1f, z - .15f, .1f, .26f, .04f);
            foreach (float bein in new[] { -.32f, -.2f, .2f, .32f }) b.Quader(hund, x + bein, y - .25f, z - .1f, .08f, .18f, .08f);
            b.Quader(hund, x + .5f, y + .12f, z - .1f, .08f, .3f, .06f, 0f, Quaternion.Euler(0f, 0f, -30f));

            // Stehfass mit Gläsern und Tageskarte.
            b.Profil(Muster(Surface.Wood, Holz), 5.7f, -7.3f, 12, (.34f, 0f), (.44f, .5f), (.34f, 1f));
            foreach (float ring in new[] { .22f, .78f }) b.Rund(Farbe(Ink), new Vector3(5.7f, ring, -7.3f), new Vector3(5.7f, ring + .06f, -7.3f), .43f, .43f);
            b.Rund(Farbe(Gold), new Vector3(5.6f, 1f, -7.35f), new Vector3(5.6f, 1.2f, -7.35f), .06f, .07f, 8);
            b.Rund(Farbe(Weiss), new Vector3(5.6f, 1.2f, -7.35f), new Vector3(5.6f, 1.25f, -7.35f), .075f, .07f, 8);
            b.Fest(5.7f, .5f, -7.3f, .8f, 1f, .8f);
            b.Schild("HEUTE:\nGESTERN", -5.9f, .75f, -6.7f, .9f, 1.2f, Farbe(Ink), Ivory);
        }

        static void Supermarkt(Baukasten b, List<GameObject> g)
        {
            Wand(g[0], Muster(Surface.ConcretePanels, new Color32(230, 225, 211, 255)), 6f);
            Texture(g[1], Surface.Roof, Himmelblau, 8f, 6f);
            Texture(g[3], Surface.Roof, Asphalt, 8f, 4f);
            b.Schild("KNAUSERMARKT", 0f, 8.5f, -13.38f, 20f, 2.4f, Farbe(Warngelb), Himmelblau);

            // Glasfront mit Schiebetür und Angebotsplakaten.
            b.Quader(Farbe(Himmelblau), 0f, 3.7f, -14.12f, 40.2f, .8f, .24f);
            foreach (float x in new[] { -15f, -8.5f, 8.5f, 15f }) b.Fenster(x, 1.75f, -14.08f, 5.6f, 2.5f, Ink, 1.9f);
            b.Tuer(0f, -14.12f, 4.4f, 2.9f, Ink);
            var plakate = new[] { "QUARK 0,99", "3 ZUM\nPREIS VON 4", "KASSE 2\nZU", "PFAND\nDEFEKT" };
            for (int i = 0; i < 4; i++)
                b.Schild(plakate[i], new[] { -15f, -8.5f, 8.5f, 15f }[i] - 1.2f, 1.8f, -14.24f, 1.7f, 1.3f, Farbe(i % 2 == 0 ? Rot : Warngelb), i % 2 == 0 ? Weiss : Ink);
            b.Quader(Farbe(Himmelblau), 0f, 3.35f, -15.2f, 8f, .2f, 2.2f);
            foreach (float s in Beidseitig)
            {
                b.Lampe(s * 2f, 3.2f, -15.2f, .8f);
                // Einkaufswagen unter dem Dach.
                for (int i = 0; i < 5; i++)
                {
                    float x = s * (17.5f - i * .32f);
                    if (s < 0f) continue;
                    b.Quader(Farbe(Metall), x, .75f, -15f, .28f, .45f, .8f);
                    b.Quader(Farbe(Himmelblau), x, 1.02f, -14.58f, .3f, .06f, .06f);
                    b.Quader(Farbe(Ink), x, .25f, -15f, .2f, .5f, .6f);
                }
            }

            // Anlieferung hinten, Technik auf dem Dach.
            b.An(0f, 0f, 180f);
            b.Rolltor(-10f, -14.05f, 4f, 3.6f, Steel);
            b.Rolltor(-4f, -14.05f, 4f, 3.6f, Steel);
            b.Tuer(8f, -14.05f, 1.1f, 2.2f, Ink);
            foreach (float s in Beidseitig)
            {
                b.An(0f, 0f, s * 90f);
                b.Quader(Farbe(Himmelblau), 0f, 3.7f, -20.08f, 28.1f, .8f, .2f);
                b.Fassade("lager", new Color32(230, 225, 211, 255), 0f, 4.15f, -20.06f, 24f, 2.6f);
            }
            b.An(0f, 0f);
            b.Lueftung(-9f, 7.6f, 3f);
            b.Lueftung(0f, 7.6f, 5f);
            b.Lueftung(9f, 7.6f, 3f);
        }

        static void Baumarkt(Baukasten b, List<GameObject> g)
        {
            var orange = new Color32(217, 127, 26, 255);
            Wand(g[0], Muster(Surface.Plastic, orange), 3f);
            Texture(g[1], Surface.Roof, Dunkelgrau, 9f, 6f);
            Texture(g[3], Surface.Roof, Asphalt, 9f, 4f);
            b.Schild("SCHRAUBE & DÜBEL", 0f, 11.5f, -14.38f, 22f, 2.4f, Farbe(Ivory), Rost);

            // Eingangsportal, Fensterband und Holzzuschnitt.
            b.Quader(Farbe(Dunkelgrau), 0f, 3.6f, -15.4f, 12f, 7.2f, .9f);
            b.Quader(Farbe(Dunkelgrau), 0f, .5f, -15.08f, 44.2f, 1f, .2f);
            b.Fenster(0f, 5.2f, -15.9f, 10f, 2.6f, Ink, 2f);
            b.Tuer(0f, -15.9f, 5f, 3.2f, Ink);
            b.Schild("EINGANG", -4f, 3.1f, -15.92f, 2.2f, .7f, Farbe(Ivory), Ink);
            b.Schild("AUSGANG\nÜBER KASSE", 4f, 3.1f, -15.92f, 2.2f, .8f, Farbe(Ivory), Ink);
            foreach (float x in new[] { -17f, -11f, 11f, 17f }) b.Fenster(x, 7f, -15.06f, 4.4f, 2f, Ink);
            b.Rolltor(14f, -15.06f, 5f, 4.2f, Steel);
            b.Schild("HOLZZUSCHNITT: NUR DI 9 BIS 9:15 UHR", 14f, 5f, -15.1f, 6f, .7f, Farbe(Ivory), Ink);

            // Palettenware und Holzstapel an der Wand.
            var bretter = Muster(Surface.Wood, Holz);
            for (int i = 0; i < 4; i++)
            {
                b.Quader(bretter, -13f, .22f + i * .34f, -15.9f, 4.2f, .28f, 1f, 2f);
                b.Quader(Farbe(Erde), -13f, .05f + i * .34f, -15.9f, 3.6f, .07f, .9f);
            }
            b.Fest(-13f, .7f, -15.9f, 4.2f, 1.4f, 1f);
            foreach (float x in new[] { -18.6f, -17.2f })
            {
                b.Quader(Farbe(Erde), x, .08f, -15.9f, 1.2f, .16f, 1f);
                b.Quader(Farbe(x < -18f ? Ivory : Baggergruen), x, .6f, -15.9f, 1.1f, .9f, .9f);
            }
            b.Fest(-17.9f, .55f, -15.9f, 2.7f, 1.1f, 1f);

            b.An(0f, 0f, 180f);
            foreach (float x in new[] { -12f, -5f, 2f }) b.Rolltor(x, -15.05f, 4.6f, 4.4f, Steel);
            b.Tuer(12f, -15.05f, 1.2f, 2.2f, Ink);
            foreach (float s in Beidseitig)
            {
                b.An(0f, 0f, s * 90f);
                b.Quader(Farbe(Dunkelgrau), 0f, .5f, -22.08f, 30.1f, 1f, .2f);
                b.Fassade("lager", new Color32(232, 150, 60, 255), 0f, 4.6f, -22.06f, 24f, 5f);
            }
            b.An(0f, 0f);
            foreach (float x in new[] { -14f, 0f, 14f }) b.Lueftung(x, 10.6f, 4f);
        }

        // ---------- Ämter und Schulen ----------

        static void Polizeiwache(Baukasten b, List<GameObject> g)
        {
            var putz = new Color32(217, 214, 204, 255);
            Gebaeude(g[0], new Vector3(24f, 10f, 16f), "amt", putz);
            Texture(g[1], Surface.Roof, Polizeiblau, 5f, 3f);
            b.Schild("POLIZEI", 0f, 11.5f, -7.38f, 12f, 2.4f, Farbe(Polizeiblau), Weiss);
            b.Quader(Farbe(Polizeiblau), 0f, 4.95f, -8.08f, 24.2f, .5f, .2f);

            // Eingang mit Vordach und Blaulicht.
            b.Quader(Muster(Surface.ConcretePanels, Beton), 0f, 2.1f, -8.08f, 6.4f, 4.2f, .2f, 4f);
            b.Tuer(0f, -8.24f, 2.6f, 2.8f, Ink);
            b.Quader(Farbe(Polizeiblau), 0f, 3.3f, -8.7f, 5f, .2f, 1.3f);
            b.Schild("REVIER MITTE", 0f, 3.8f, -8.2f, 4.4f, .6f, Farbe(Weiss), Polizeiblau);
            b.Rund(WorldMaterials.Glow(Himmelblau, new Color(.15f, .4f, 1f), true), new Vector3(0f, 3.4f, -9.1f), new Vector3(0f, 3.75f, -9.1f), .18f, .14f, 10);
            foreach (float s in Beidseitig)
            {
                b.Lampe(s * 2.2f, 3.1f, -8.7f);
                b.Rund(Farbe(Metall), new Vector3(s * 11f, 10f, -7.4f), new Vector3(s * 11f, 15f, -7.4f), .07f, .05f, 8);
                for (int i = 0; i < 3; i++)
                    b.Quader(Farbe(new[] { Ink, Rot, Warngelb }[i]), s * 11f + .95f, 14.6f - i * .4f, -7.4f, 1.8f, .4f, .05f);
            }
            b.An(0f, 0f, 180f);
            b.Rolltor(-6f, -8.05f, 4f, 3.2f, Polizeiblau);
            b.Rolltor(0f, -8.05f, 4f, 3.2f, Polizeiblau);
            b.An(0f, 0f);
            b.Lueftung(5f, 10.6f, 2f);

            // Statt blauer Quader zwei Streifenwagen. Die Kollision bleibt.
            for (int i = 3; i < 7; i++) Aus(g[i]);
            foreach (float s in Beidseitig)
            {
                var platz = new GameObject("Streifenwagen").transform;
                platz.SetParent(b.wurzel, false);
                platz.SetLocalPositionAndRotation(new Vector3(s * 8f, 0f, -11f), Quaternion.Euler(0f, 90f, 0f));
                Auto(platz, "polizei");
            }
        }

        static void Schule(Baukasten b, List<GameObject> g)
        {
            var gelb = new Color32(227, 199, 122, 255);
            Gebaeude(g[0], new Vector3(36f, 10f, 14f), "klinikum", gelb);
            Gebaeude(g[1], new Vector3(10f, 10f, 14f), "klinikum", gelb);
            Texture(g[2], Surface.Roof, Dachrot, 7f, 3f);
            Texture(g[3], Surface.Roof, new Color32(138, 138, 136, 255), 6f, 3f);

            // Eingang mit Vordach, Uhr und Namen.
            b.Quader(Muster(Surface.Brick, Ziegelrot), 6f, 5f, -7.2f, 8f, 10f, .5f, 2f);
            b.Tuer(6f, -7.5f, 4.4f, 3f, Ink);
            b.Quader(Farbe(Dunkelgrau), 6f, 3.5f, -8.6f, 7f, .25f, 2.8f);
            foreach (float s in Beidseitig)
            {
                b.Rund(Farbe(Metall), new Vector3(6f + s * 3.2f, 0f, -9.8f), new Vector3(6f + s * 3.2f, 3.4f, -9.8f), .09f, .09f, 8);
                b.Lampe(6f + s * 1.5f, 3.32f, -8.6f, .7f);
            }
            b.Schild("GESAMTSCHULE\nKREIDEZEIT", 6f, 5f, -7.55f, 6.4f, 1.6f, Farbe(Ink), Ivory);
            b.Scheibe(Farbe(Ink), 6f, 7.9f, -7.5f, 1.15f);
            b.Scheibe(Farbe(Weiss), 6f, 7.9f, -7.55f, 1f);
            b.Quader(Farbe(Ink), 6f, 8.2f, -7.63f, .09f, .7f, .04f);
            b.Quader(Farbe(Ink), 6.25f, 7.9f, -7.63f, .55f, .09f, .04f);
            b.Schild("WLAN: GEPLANT", -12f, 2.2f, -7.15f, 3.2f, .8f, Farbe(Weiss), Rot);

            // Basketballfeld: Linien und Korbringe an den vorhandenen Masten.
            var linie = Farbe(Weiss);
            foreach (float z in new[] { -20f, -14f, -8.6f }) b.Quader(linie, -7f, .07f, z, 21f, .02f, .1f);
            foreach (float x in new[] { -17.5f, -7f, 3.5f }) b.Quader(linie, x, .07f, -14.3f, .1f, .02f, 11.4f);
            b.Rund(Farbe(Rost), new Vector3(-17.55f, 2.85f, -17.6f), new Vector3(-17.55f, 2.92f, -17.6f), .3f, .3f, 10);
            b.Rund(Farbe(Rost), new Vector3(3.55f, 2.85f, -16.4f), new Vector3(3.55f, 2.92f, -16.4f), .3f, .3f, 10);

            // Fahrradständer an der Wand.
            for (int i = 0; i < 7; i++) b.Quader(Farbe(Metall), -5f + i * .7f, .45f, -7.6f, .06f, .9f, .8f);
            b.Lueftung(-10f, 10.8f, 1f);
        }

        static void Schlauchturm(Baukasten b, GameObject turm)
        {
            Wand(turm, Muster(Surface.Brick, FireBrick), 2f);
            b.An(17f, 4f);
            b.Dach(0f, 18f, 0f, 4.5f, 4.5f, Steel);
            b.Rund(Farbe(Rot), new Vector3(0f, 18.3f, 0f), new Vector3(0f, 19f, 0f), .35f, .5f);
            foreach (float yaw in new[] { 0f, 90f, 180f, -90f })
            {
                b.An(17f, 4f, yaw);
                for (int i = 0; i < 4; i++) b.Fenster(0f, 4f + i * 3.6f, -2.03f, .9f, 1.8f, Ink);
                b.Quader(Farbe(Ivory), 0f, 16.6f, -2.05f, 4.1f, .4f, .14f);
            }
            b.An(17f, 4f);
            b.Schild("112", 0f, 2.2f, -2.05f, 1.8f, 1f, Farbe(Ivory), Rot);
        }

        static void Ministerien(Baukasten b)
        {
            var namen = new[] { "MINISTERIUM FÜR FORMULARE", "MINISTERIUM FÜR ZUSTÄNDIGKEIT", "MINISTERIUM FÜR WARTEZEIT" };
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 40f;
                b.Quader(Muster(Surface.ConcretePanels, SandsteinHell), x, 3.6f, -30.5f, 14f, 7.2f, 1f, 5f);
                b.Tuer(x, -31.05f, 4.4f, 4.2f, Ink);
                b.Schild(namen[i], x, 5.8f, -31.05f, 13f, 1.3f, Farbe(Ink), Ivory);
                foreach (float s in Beidseitig)
                {
                    b.Rund(Muster(Surface.Plaster, SandsteinHell), new Vector3(x + s * 4.6f, 0f, -31.6f), new Vector3(x + s * 4.6f, 7.2f, -31.6f), .5f, .42f, 14, 3f);
                    b.Lampe(x + s * 2.8f, 3.2f, -31.1f, .3f);
                }
                b.Quader(Farbe(Sandstein), x, 7.4f, -31.3f, 14.6f, .5f, 2.8f);
                for (int j = 0; j < 2; j++) b.Quader(Farbe(Pflaster), x, .08f + j * .16f, -32f + j * .4f, 12f - j, .16f, 3f - j * .8f);
                b.Lueftung(x - 6f, 30.2f, 8f);
                b.Lueftung(x + 6f, 30.2f, -8f);
            }
        }

        static void BahnhofRueckseite(Baukasten b, GameObject haus, float w, float h, float d, float mitteZ, string name)
        {
            // Die Gleisseite (+Z) hat schon Türen und Schild, hier fehlen Stadtseite und Stirnwände.
            Wand(haus, Muster(Surface.Brick, new Color32(186, 138, 108, 255)), 2f);
            b.An(0f, mitteZ);
            float f = -d * .5f;
            int achsen = Mathf.RoundToInt(w / 5f);
            for (int i = 0; i < achsen; i++)
            {
                float x = (i - (achsen - 1) * .5f) * w / achsen;
                if (Mathf.Abs(x) > w * .1f) b.Fenster(x, 1.7f, f - .04f, 2f, 1.9f, Ivory);
                b.Fenster(x, h * .68f, f - .04f, 1.7f, h * .2f, Ivory);
            }
            b.Tuer(0f, f - .06f, 2.4f, 2.7f, Ink);
            b.Quader(Farbe(Dunkelgrau), 0f, 3f, f - .8f, 4.4f, .18f, 1.7f);
            b.Schild(name, 0f, h * .87f, f - .08f, w * .5f, h * .13f, Farbe(Ink), Ivory);
            b.Quader(Farbe(Sandstein), 0f, .35f, f - .05f, w + .1f, .7f, .16f);
            foreach (float s in Beidseitig)
            {
                b.An(0f, mitteZ, s * 90f);
                foreach (float x in new[] { -d * .25f, d * .25f })
                {
                    b.Fenster(x, 1.7f, -w * .5f - .04f, 1.6f, 1.8f, Ivory);
                    b.Fenster(x, h * .68f, -w * .5f - .04f, 1.5f, h * .2f, Ivory);
                }
            }
        }

        // ---------- Kirchen ----------

        static void Dom(Baukasten b, List<GameObject> g)
        {
            var stein = new Color32(122, 116, 108, 255);
            var hell = Farbe(new Color32(150, 144, 134, 255));
            var mauer = Muster(Surface.ConcretePanels, stein);
            var blei = Muster(Surface.Roof, new Color32(92, 104, 104, 255));
            foreach (var teil in g) Wand(teil, mauer, 5f);

            // Langhaus: Strebepfeiler, Spitzdach und hohe Fenster. Der Haupteingang liegt zwischen den Türmen (+Z).
            Aus(g[5]);
            b.Satteldach(blei, mauer, 0f, 30f, -4f, 34f, 17f, 62f, .6f, 5f);
            foreach (float s in Beidseitig)
            {
                b.An(0f, 0f, s * 90f);
                for (int i = -4; i <= 3; i++)
                {
                    float x = s * (i * 8f + 1f);
                    b.Bogenfenster(x, 5f, -17.05f, 3f, 18f, hell);
                    b.Quader(mauer, x + 4f, 12f, -17.35f, 1.2f, 24f, .8f, 5f);
                    b.Rund(hell, new Vector3(x + 4f, 24f, -17.35f), new Vector3(x + 4f, 27.5f, -17.35f), .6f, 0f, 4);
                }
                b.Quader(hell, 0f, 29.6f, -17.15f, 70f, .8f, .5f);
            }

            // Türme: Gesimse, Schallfenster, Helme.
            foreach (float s in Beidseitig)
            {
                foreach (float yaw in new[] { 0f, 90f, 180f, -90f })
                {
                    b.An(s * 9f, 32f, yaw);
                    foreach (float y in new[] { 38f, 56f, 73f }) b.Bogenfenster(0f, y, -5.06f, 3f, 13f, hell);
                    foreach (float y in new[] { 35f, 53f, 71f, 89.5f }) b.Quader(hell, 0f, y, -5.15f, 10.8f, .9f, .5f);
                    foreach (float e in Beidseitig) b.Rund(hell, new Vector3(e * 4.6f, 90f, -4.6f), new Vector3(e * 4.6f, 97f, -4.6f), .9f, 0f, 4);
                }
                b.An(s * 9f, 32f);
                b.Rund(blei, new Vector3(0f, 100f, 0f), new Vector3(0f, 124f, 0f), 4f, .1f, 8);
                b.Quader(Farbe(Gold), 0f, 125f, 0f, .3f, 3.4f, .3f);
                b.Quader(Farbe(Gold), 0f, 125.6f, 0f, 1.6f, .3f, .3f);
            }

            // Hauptportal mit Rosette.
            b.An(0f, 0f, 180f);
            b.Quader(mauer, 0f, 15f, -35.6f, 8f, 30f, 1.4f, 5f);
            b.Bogenfenster(0f, .1f, -36.4f, 4.4f, 9f, hell);
            b.Quader(Muster(Surface.Wood, new Color32(96, 62, 40, 255)), 0f, 2.6f, -36.56f, 4f, 5.2f, .12f, 2f);
            b.Quader(Farbe(Ink), 0f, 2.6f, -36.64f, .08f, 5.2f, .05f);
            b.Scheibe(hell, 0f, 17f, -36.35f, 3.6f, .2f, 24);
            b.Scheibe(Schaufensterglas, 0f, 17f, -36.45f, 3.1f, .2f, 24);
            for (int i = 0; i < 6; i++) b.Quader(hell, 0f, 17f, -36.58f, .18f, 6.2f, .08f, 0f, Quaternion.Euler(0f, 0f, i * 30f));
            b.Scheibe(hell, 0f, 17f, -36.6f, .7f, .1f);

            // Chorseite: drei hohe Fenster.
            b.An(0f, 0f);
            foreach (float x in new[] { -10f, 0f, 10f }) b.Bogenfenster(x, 6f, -35.06f, 4f, 20f, hell);
            b.Scheibe(hell, 0f, 37f, -35.1f, 2.4f, .2f);
            b.Scheibe(Schaufensterglas, 0f, 37f, -35.2f, 2f, .2f);
        }

        static void Dorfkirche(Baukasten b, List<GameObject> g)
        {
            var putz = Muster(Surface.Plaster, new Color32(237, 230, 214, 255));
            var stein = Farbe(Sandstein);
            Wand(g[0], putz, 3f);
            Aus(g[1]);
            Wand(g[2], putz, 3f);
            Aus(g[3]);
            b.Satteldach(Muster(Surface.Brick, Dachrot), putz, 0f, 10f, 0f, 12f, 6.5f, 24f, .5f, 1.6f);
            foreach (float s in Beidseitig)
            {
                b.An(0f, 0f, s * 90f);
                for (int i = 0; i < 4; i++) b.Bogenfenster(-7.5f + i * 5f, 3f, -6.04f, 1.5f, 4.6f, stein);
                b.Quader(stein, 0f, .4f, -6.06f, 24.1f, .8f, .2f);
            }
            // Turm mit Uhr, Schallfenstern und Zwiebelhaube.
            foreach (float yaw in new[] { 0f, 90f, 180f, -90f })
            {
                b.An(0f, -14f, yaw);
                if (yaw != 180f) b.Bogenfenster(0f, 9f, -3.04f, 1f, 2.4f, stein);
                b.Scheibe(Farbe(Ink), 0f, 14f, -3.05f, 1.2f);
                b.Scheibe(Farbe(Weiss), 0f, 14f, -3.1f, 1.05f);
                b.Quader(Farbe(Ink), 0f, 14.35f, -3.18f, .1f, .75f, .05f);
                b.Quader(Farbe(Ink), -.25f, 14f, -3.18f, .55f, .1f, .05f);
                b.Bogenfenster(0f, 16f, -3.04f, 1.4f, 2.8f, stein);
                b.Quader(stein, 0f, 19.8f, -3.05f, 6.5f, .5f, .5f);
            }
            b.An(0f, -14f);
            b.Profil(WorldMaterials.Lack(new Color32(86, 142, 116, 255), .35f), 0f, 0f, 14,
                (3.4f, 20f), (2.6f, 20.8f), (2.9f, 21.8f), (2.7f, 22.8f), (1.7f, 23.8f), (.7f, 24.6f), (.3f, 25.6f));
            b.Quader(Farbe(Gold), 0f, 26.6f, 0f, 1.3f, .16f, .16f);
            b.An(0f, 0f);
            b.Bogenfenster(0f, .1f, -17.06f, 2f, 3.6f, stein);
            b.Quader(Muster(Surface.Wood, new Color32(110, 70, 42, 255)), 0f, 1.35f, -17.18f, 2f, 2.7f, .1f, 2f);
            for (int i = 0; i < 2; i++) b.Quader(stein, 0f, .07f + i * .14f, -17.7f + i * .2f, 3.4f - i * .6f, .14f, 1.2f - i * .4f);
            b.Schild("10 UHR MESSE, 11 UHR MASS", 2.05f, 1.6f, -17.1f, 1.5f, .8f, Farbe(Holz), Ivory);
        }

        static void Friedhof(Baukasten b, List<GameObject> g)
        {
            var mauer = Muster(Surface.Brick, new Color32(140, 134, 124, 255));
            for (int i = 0; i < 5; i++) Wand(g[i], mauer, 2f);
            var deckel = Farbe(Dunkelgrau);
            b.Quader(deckel, 0f, 1.66f, 28f, 70.4f, .12f, .5f);
            foreach (float s in Beidseitig)
            {
                b.Quader(deckel, s * 35f, 1.66f, 0f, .5f, .12f, 56f);
                b.Quader(deckel, s * 19.5f, 1.66f, -28f, 31.2f, .12f, .5f);
                b.Quader(mauer, s * 4f, 1.3f, -28f, .8f, 2.6f, .8f, 2f);
                b.Rund(deckel, new Vector3(s * 4f, 2.6f, -28f), new Vector3(s * 4f, 3.1f, -28f), .6f, 0f, 4);
            }
            b.Balken(Farbe(Ink), new Vector3(-4f, 2.9f, -28f), new Vector3(4f, 2.9f, -28f), .1f);
            b.Schild("FRIEDHOF", 0f, 3.2f, -28f, 3f, .6f, Farbe(Ink), Ivory);

            // Kapelle.
            var putz = Muster(Surface.WeatheredPlaster, new Color32(196, 188, 170, 255));
            Wand(g[6], putz, 3f);
            Wand(g[7], putz, 3f);
            b.Satteldach(Muster(Surface.Roof, Dunkelgrau), putz, 0f, 7f, 20f, 10f, 3.4f, 8f);
            b.Rund(Muster(Surface.Roof, Dunkelgrau), new Vector3(0f, 11f, 20f), new Vector3(0f, 14f, 20f), 1.7f, 0f, 4);
            b.Bogenfenster(0f, .1f, 15.94f, 2f, 3.6f, Farbe(Sandstein));
            b.Quader(Muster(Surface.Wood, Holz), 0f, 1.3f, 15.82f, 2f, 2.6f, .1f, 2f);
            foreach (float s in Beidseitig)
            {
                b.Bogenfenster(s * 3.2f, 2f, 15.94f, 1f, 2.8f, Farbe(Sandstein));
                b.An(0f, 20f, s * 90f);
                foreach (float x in new[] { -2f, 2f }) b.Bogenfenster(x, 2f, -5.04f, 1f, 2.8f, Farbe(Sandstein));
                b.An(0f, 0f);
            }

            // Grabsteine mit rundem Abschluss, Beet und Grablicht.
            for (int i = 8; i < g.Count; i++)
            {
                var s = g[i].transform;
                if (Mathf.Abs(s.localScale.y - 1.2f) > .01f) continue;
                var p = s.localPosition;
                var stein = i % 3 == 0 ? new Color32(104, 104, 108, 255) : i % 3 == 1 ? new Color32(154, 150, 140, 255) : new Color32(132, 120, 110, 255);
                Texture(g[i], Surface.Plaster, stein);
                b.Scheibe(Muster(Surface.Plaster, stein), p.x, 1.2f, p.z, .6f, .3f, 16);
                b.Quader(Farbe(Ink), p.x, .85f, p.z - .16f, .7f, .05f, .03f);
                b.Quader(Farbe(Ink), p.x, .68f, p.z - .16f, .5f, .05f, .03f);
                b.Quader(Farbe(Erde), p.x, .08f, p.z - 1.1f, 1.1f, .1f, 1.7f);
                b.Blatt(Farbe(i % 2 == 0 ? Hecke : Rot), new Vector3(p.x - .2f, .2f, p.z - .9f), new Vector3(.25f, .18f, .25f));
                b.Rund(WorldMaterials.Glow(Rot, new Color(.9f, .2f, .1f), true), new Vector3(p.x + .3f, .1f, p.z - .6f), new Vector3(p.x + .3f, .32f, p.z - .6f), .07f, .06f, 8);
            }
        }

        // ---------- Industrie und Türme ----------

        static void Schornstein(Baukasten b, Color farbe, float x, float z, float ru, float ro, float h, bool warnringe)
        {
            b.Rund(Muster(Surface.Brick, farbe), new Vector3(x, 0f, z), new Vector3(x, h, z), ru, ro, 18, 3f);
            for (int i = 1; i <= 4; i++)
            {
                float y = h * i / 4f - 1.2f, r = Mathf.Lerp(ru, ro, y / h) + .12f;
                b.Rund(warnringe ? Farbe(i % 2 == 0 ? Rot : Weiss) : Farbe(Dunkelgrau), new Vector3(x, y, z), new Vector3(x, y + (warnringe ? 3f : .5f) * .4f, z), r, r, 18);
            }
            b.Rund(Farbe(Ink), new Vector3(x, h, z), new Vector3(x, h + .05f, z), ro * .75f, ro * .75f, 18);
            // Steigleiter.
            b.Quader(Farbe(Steel), x - .3f, h * .5f, z - ru - .1f, .06f, h, .06f, 0f, Quaternion.Euler(Mathf.Atan2(ru - ro, h) * Mathf.Rad2Deg, 0f, 0f));
            b.Quader(Farbe(Steel), x + .3f, h * .5f, z - ru - .1f, .06f, h, .06f, 0f, Quaternion.Euler(Mathf.Atan2(ru - ro, h) * Mathf.Rad2Deg, 0f, 0f));
        }

        static void Stahlwerk(Baukasten b, List<GameObject> g)
        {
            Aus(g[1]);
            Aus(g[2]);
            Schornstein(b, new Color32(134, 96, 82, 255), -40f, 25f, 4f, 2.8f, 80f, true);
            Schornstein(b, new Color32(134, 96, 82, 255), -20f, 25f, 4f, 2.8f, 80f, true);

            for (int i = 0; i < 4; i++)
            {
                b.Rolltor(-45f + i * 24f, -35.1f, 8f, 8f, Steel);
                b.Schild("TOR " + (i + 1), -45f + i * 24f, 9.4f, -35.15f, 3f, 1.2f, Farbe(Warngelb), Ink);
            }
            b.Schild("STAHLWERK", 0f, 20.6f, -35.15f, 44f, 4.4f, Farbe(Ink), Ivory);
            b.Schild("SEIT 1871 KNAPP VOR DER PLEITE", 0f, 16.8f, -35.15f, 34f, 1.8f, Farbe(Rost), Ivory);

            // Glühender Ofenspalt am Hochbau, Rohrbrücke vor der Front.
            b.Quader(Farbe(Ink), 30f, 28f, -25.1f, 16f, 3f, .2f);
            b.Quader(WorldMaterials.Glow(Bauorange, new Color(1f, .42f, .1f), true), 30f, 28f, -25.24f, 15f, 1.8f, .12f);
            foreach (float y in new[] { 11.4f, 12.8f }) b.Rund(Farbe(y < 12f ? Rost : Steel), new Vector3(-58f, y, -36f), new Vector3(58f, y, -36f), .5f, .5f, 10);
            for (int i = 0; i < 9; i++) b.Quader(Farbe(Dunkelgrau), -56f + i * 14f, 12f, -35.6f, .4f, 3.4f, 1f);
            foreach (float x in new[] { -50f, -5f, 10f }) b.Lueftung(x, 24.2f, 5f);
        }

        static void Brauerei(Baukasten b, List<GameObject> g)
        {
            Aus(g[1]);
            Aus(g[2]);
            Schornstein(b, Ziegelrot, 15f, 10f, 4f, 3f, 40f, false);

            // Kupferner Sudkessel mit Haube und Rohr ins Haus.
            var kupfer = WorldMaterials.Lack(new Color32(190, 116, 62, 255), .6f);
            b.Profil(kupfer, -12f, -25f, 20, (4.9f, 0f), (4.9f, 8.6f), (4.2f, 10f), (2.6f, 11.2f), (1f, 12f), (.7f, 14f), (.9f, 14.3f));
            foreach (float y in new[] { .5f, 4.4f, 8.3f }) b.Rund(Farbe(Copper), new Vector3(-12f, y, -25f), new Vector3(-12f, y + .3f, -25f), 5f, 5f, 20);
            b.Rund(kupfer, new Vector3(-12f, 13.4f, -25f), new Vector3(-12f, 13.4f, -15f), .45f, .45f, 10);
            b.Scheibe(Farbe(Ink), -12f, 3f, -29.95f, .9f);
            b.Scheibe(Schaufensterglas, -12f, 3f, -30.02f, .7f);

            b.Schild("BRAUEREI", 7f, 13.6f, -15.1f, 20f, 2.6f, Farbe(new Color32(62, 107, 58, 255)), Ivory);
            b.Rolltor(4f, -15.06f, 4.6f, 4.4f, new Color32(62, 107, 58, 255));
            b.Tuer(11f, -15.06f, 2.2f, 2.8f, Ink);
            // Fassstapel.
            for (int i = 0; i < 6; i++)
            {
                float x = 14.6f + (i < 3 ? i * 1.15f : i < 5 ? (i - 3) * 1.15f + .58f : 1.15f), y = i < 3 ? .5f : i < 5 ? 1.5f : 2.5f;
                b.Rund(Muster(Surface.Wood, Holz), new Vector3(x, y, -16.9f), new Vector3(x, y, -15.5f), .52f, .52f, 12, 1f);
                b.Rund(Farbe(Ink), new Vector3(x, y, -16.7f), new Vector3(x, y, -16.6f), .55f, .55f);
            }
            b.Fest(15.75f, 1.5f, -16.2f, 3.4f, 3f, 1.5f);
        }

        static void Logistikzentrum(Baukasten b)
        {
            for (int i = 0; i < 10; i++)
            {
                float x = -81f + i * 18f;
                b.Rolltor(x, -45.1f, 5f, 4.6f, Steel, 1f);
                b.Schild((i + 1).ToString("00"), x, 7.2f, -45.15f, 2f, 1.4f, Farbe(Warngelb), Ink);
                foreach (float s in Beidseitig) b.Quader(Farbe(Ink), x + s * 2.9f, .8f, -45.5f, .5f, 1.1f, .6f);
            }
            b.Schild("LOGISTIKZENTRUM", 0f, 14.4f, -45.15f, 60f, 4f, Farbe(Himmelblau), Weiss);
            b.Schild("NICHT ANGETROFFEN SEIT 1998", 0f, 10.6f, -45.15f, 36f, 1.6f, Farbe(Warngelb), Ink);
            foreach (float x in new[] { -60f, -20f, 20f, 60f }) b.Lueftung(x, 20.2f, 6f);
        }

        static void Kran(Baukasten b, List<GameObject> g, string nummer)
        {
            // Die Beine bekommen Warnstreifen, der Ausleger Fachwerk, dazu Kabine und Containerlast.
            foreach (float s in Beidseitig)
            {
                for (int i = 0; i < 3; i++) b.Quader(Farbe(i % 2 == 0 ? Ink : Weiss), s * 6f, .5f + i, 0f, 2.1f, 1f, 2.1f);
                b.Quader(Farbe(Steel), s * 6f, 18f, -1.3f, .5f, 34f, .1f);
                for (int i = 0; i < 20; i++)
                    b.Balken(Farbe(Dunkelgrau), new Vector3(s * 2.08f, i % 2 == 0 ? 34.7f : 37.3f, -15f + i * 3f), new Vector3(s * 2.08f, i % 2 == 0 ? 37.3f : 34.7f, -12f + i * 3f), .22f);
                b.Balken(Farbe(Steel), new Vector3(s * 6f, 10f, 0f), new Vector3(-s * 6f, 24f, 0f), .35f);
                for (int i = 0; i < 7; i++) b.Quader(Farbe(Rost), s * 2.02f, 30f, 38.3f + i * .57f, .08f, 5.8f, .18f);
            }
            b.Quader(Farbe(Weiss), 4.4f, 33.2f, 4f, 3f, 2.8f, 3.4f);
            b.Quader(Schaufensterglas, 4.4f, 33.4f, 4f, 3.1f, 1.5f, 3.5f);
            b.Schild("KRAN " + nummer, 0f, 36f, -15.1f, 3.8f, 1.6f, Farbe(Ink), Ivory);
            b.An(0f, 15f, 90f);
            b.Schild("HAFEN 35 T", 0f, 36f, -2.15f, 12f, 1.8f, Farbe(Weiss), Ink);
        }

        static void Fernsehturm(Baukasten b, List<GameObject> g)
        {
            foreach (var teil in g) Aus(teil);
            var beton = Muster(Surface.ConcretePanels, new Color32(204, 202, 194, 255));
            b.Rund(beton, Vector3.zero, new Vector3(0f, 182f, 0f), 4.8f, 3.2f, 24, 5f);
            foreach (float y in new[] { 40f, 80f, 120f, 160f })
            for (int i = 0; i < 4; i++)
            {
                b.An(0f, 0f, i * 90f);
                b.Quader(Farbe(Ink), 0f, y, -Mathf.Lerp(4.8f, 3.2f, y / 182f) - .02f, .8f, 2.4f, .3f);
            }
            b.An(0f, 0f);

            // Kugel mit Aussichtsgeschoss.
            var ringe = new (float, float)[13];
            for (int i = 0; i < ringe.Length; i++)
            {
                float w = Mathf.Lerp(-90f, 90f, i / 12f) * Mathf.Deg2Rad;
                ringe[i] = (14f * Mathf.Cos(w), 190f + 14f * Mathf.Sin(w));
            }
            b.Profil(WorldMaterials.Lack(new Color32(160, 174, 184, 255), .65f), 0f, 0f, 28, ringe);
            b.Rund(Schaufensterglas, new Vector3(0f, 188f, 0f), new Vector3(0f, 192f, 0f), 14.2f, 14.2f, 28);
            foreach (float y in new[] { 187.6f, 192f }) b.Rund(Farbe(Weiss), new Vector3(0f, y, 0f), new Vector3(0f, y + .5f, 0f), 14.5f, 14.5f, 28);
            for (int i = 0; i < 28; i++)
            {
                b.An(0f, 0f, i * 360f / 28f);
                b.Quader(Farbe(Weiss), 0f, 190f, -14.22f, .25f, 4f, .2f);
            }
            b.An(0f, 0f);

            // Antenne rot-weiß mit Leuchtfeuer.
            for (int i = 0; i < 6; i++)
                b.Rund(Farbe(i % 2 == 0 ? Rot : Weiss), new Vector3(0f, 203f + i * 7.8f, 0f), new Vector3(0f, 210.8f + i * 7.8f, 0f), 1.1f - i * .15f, .95f - i * .15f, 10);
            b.Rund(WorldMaterials.Glow(Rot, new Color(1f, .12f, .08f), true), new Vector3(0f, 249.8f, 0f), new Vector3(0f, 250.8f, 0f), .5f, .3f, 8);

            // Eingangspavillon.
            b.Rund(Schaufensterglas, Vector3.zero, new Vector3(0f, 3.6f, 0f), 7f, 7f, 20);
            b.Rund(Farbe(Dunkelgrau), new Vector3(0f, 3.6f, 0f), new Vector3(0f, 4.2f, 0f), 7.8f, 7.8f, 20);
            for (int i = 0; i < 20; i++)
            {
                b.An(0f, 0f, i * 18f);
                b.Quader(Farbe(Weiss), 0f, 1.8f, -6.95f, .16f, 3.6f, .2f);
            }
            b.An(0f, 0f);
            b.Tuer(0f, -7.05f, 2.2f, 2.7f, Ink);
            b.Schild("FERNSEHTURM\nAUFZUG: DEFEKT", 0f, 4.9f, -7.3f, 6f, 1.5f, Farbe(Ink), Ivory);
            b.Fest(0f, 2f, 0f, 11.5f, 4f, 11.5f);
        }

        // ---------- Feste ----------

        static void Karneval(Baukasten b, List<GameObject> g)
        {
            Texture(g[0], Surface.Roof, new Color32(201, 180, 138, 255), 16f, 12f);
            void Zelt(GameObject teil, Color farbe, string name)
            {
                Vector3 p = teil.transform.localPosition, s = teil.transform.localScale;
                Texture(teil, Surface.Plaster, farbe, 4f, 2f);
                b.An(p.x, p.z);
                b.Zeltdach(Farbe(farbe), Farbe(Weiss), 0f, s.y, 0f, s.x + 1.2f, 6f, s.z + 1.2f, 8);
                foreach (float yaw in new[] { 0f, 90f, 180f, -90f })
                {
                    b.An(p.x, p.z, yaw);
                    bool quer = Mathf.Abs(yaw) == 90f;
                    float breite = quer ? s.z : s.x, f = -(quer ? s.x : s.z) * .5f;
                    int n = Mathf.RoundToInt(breite / 2f);
                    for (int i = 0; i < n; i += 2) b.Quader(Farbe(Weiss), -breite * .5f + (i + .5f) * breite / n, s.y * .5f, f - .03f, breite / n, s.y, .08f);
                    // Zackenborte und Lichterkette unter dem Dachrand.
                    for (int i = 0; i < n * 2; i++)
                    {
                        float x = -breite * .5f + (i + .5f) * breite / (n * 2f);
                        b.Quader(Farbe(i % 2 == 0 ? Warngelb : farbe), x, s.y - .25f, f - .5f, .7f, .7f, .06f, 0f, Quaternion.Euler(0f, 0f, 45f));
                        b.Quader(WorldMaterials.Glow(Ivory, new Color(1f, .86f, .58f), true), x, s.y - .9f, f - .55f, .16f, .16f, .16f);
                    }
                }
                b.An(p.x, p.z);
                float front = -s.z * .5f;
                b.Quader(Farbe(Ink), 0f, 1.9f, front - .08f, 3.6f, 3.8f, .1f);
                foreach (float seite in Beidseitig) b.Quader(Farbe(Warngelb), seite * 1.6f, 1.9f, front - .16f, .7f, 3.8f, .12f, 0f, Quaternion.Euler(0f, 0f, seite * 6f));
                b.Schild(name, 0f, 4.8f, front - .15f, Mathf.Min(9f, s.x * .6f), 1.3f, Farbe(Ink), Warngelb);
                b.Rund(Farbe(Metall), new Vector3(0f, s.y + 5.8f, 0f), new Vector3(0f, s.y + 8.6f, 0f), .08f, .06f, 6);
                b.Quader(Farbe(Rot), .8f, s.y + 8.2f, 0f, 1.5f, .7f, .05f);
            }
            Zelt(g[1], Rot, "ALAAF-ZELT");
            Zelt(g[2], Himmelblau, "HELAU-BAR");
            b.An(0f, 0f);

            // Riesenrad statt Scheibe: zwei Felgen, Speichen, zwölf Gondeln.
            Aus(g[3]);
            Aus(g[4]);
            var nabe = new Vector3(10f, 18f, -18f);
            const int n2 = 24;
            Vector3 Rand(int i, float z, float r = 11f) => nabe + new Vector3(Mathf.Cos(i * 2f * Mathf.PI / n2) * r, Mathf.Sin(i * 2f * Mathf.PI / n2) * r, z);
            foreach (float z in new[] { -1f, 1f })
            {
                for (int i = 0; i < n2; i++)
                {
                    b.Balken(Farbe(Rot), Rand(i, z), Rand(i + 1, z), .3f);
                    if (i % 2 == 0) b.Balken(Farbe(Weiss), nabe + Vector3.forward * z, Rand(i, z), .14f);
                    b.Quader(WorldMaterials.Glow(Warngelb, new Color(1f, .7f, .2f), true), Rand(i, z * 1.2f).x, Rand(i, z).y, nabe.z + z * 1.2f, .3f, .3f, .1f);
                }
                foreach (float s in Beidseitig) b.Balken(Farbe(Himmelblau), nabe + Vector3.forward * (z * 1.7f), new Vector3(10f + s * 6f, 0f, -18f + z * 2.4f), .55f);
            }
            b.Rund(Farbe(Warngelb), nabe + Vector3.back * 2f, nabe + Vector3.forward * 2f, .9f, .9f, 14);
            var gondel = new Color[] { Rot, Warngelb, Himmelblau, new Color32(70, 150, 90, 255) };
            for (int i = 0; i < 12; i++)
            {
                var p = Rand(i * 2, 0f);
                b.Balken(Farbe(Metall), Rand(i * 2, -1f), Rand(i * 2, 1f), .12f);
                b.Quader(Farbe(gondel[i % 4]), p.x, p.y - 1.5f, p.z, 1.5f, .9f, 1.4f);
                b.Quader(Farbe(Weiss), p.x, p.y - .35f, p.z, 1.7f, .12f, 1.6f);
                foreach (float s in Beidseitig) b.Quader(Farbe(Metall), p.x + s * .68f, p.y - .7f, p.z, .07f, .8f, .07f);
            }
            b.Quader(Muster(Surface.Wood, Holz), 10f, .25f, -18f, 9f, .5f, 4.4f, 2f);
            b.Schild("RIESENRAD: EINMAL DREHEN 9 €", 10f, 1.1f, -20.3f, 6f, .9f, Farbe(Ink), Warngelb);
        }

        static void Festzelt(Baukasten b, List<GameObject> g)
        {
            Texture(g[0], Surface.Roof, new Color32(201, 180, 138, 255), 18f, 14f);
            Texture(g[1], Surface.Plaster, Weiss, 10f, 4f);
            Aus(g[2]);
            var blau = Farbe(Himmelblau);
            var weiss = Farbe(Weiss);
            foreach (float yaw in new[] { 0f, 90f, 180f, -90f })
            {
                b.An(0f, 0f, yaw);
                bool quer = Mathf.Abs(yaw) == 90f;
                float breite = quer ? 30f : 50f, f = quer ? -25f : -15f;
                int n = Mathf.RoundToInt(breite / 2f);
                for (int i = 0; i < n; i += 2) b.Quader(blau, -breite * .5f + i * 2f + 1f, 7f, f - .03f, 2f, 14f, .08f);
            }
            // First entlang der langen Seite, in Streifen gedeckt.
            b.An(0f, 0f, 90f);
            for (int i = 0; i < 26; i++) b.Satteldach(i % 2 == 0 ? blau : weiss, weiss, 0f, 14f, -25f + i * 2f, 31f, 4.4f, 2f, 0f, 0f);

            b.An(0f, 0f);
            b.Quader(weiss, 0f, 4f, -15.2f, 20f, 8f, .2f);
            foreach (float x in new[] { -6f, 0f, 6f }) b.Quader(Farbe(Ink), x, 2.4f, -15.35f, 4f, 4.8f, .1f);
            b.Schild("FESTZELT", 0f, 7.2f, -15.35f, 14f, 2f, blau, Weiss);
            b.Schild("MASS 15 €, LEITUNGSWASSER 9 €", 0f, 5.6f, -15.35f, 12f, .8f, Farbe(Gold), Ink);
            var gruen = Farbe(Hecke);
            for (int i = 0; i < 24; i++) b.Blatt(gruen, new Vector3(-9.8f + i * .85f, 8.3f - .35f * Mathf.Sin(i * Mathf.PI / 4f), -15.5f), new Vector3(.55f, .35f, .35f));

            // Biertischgarnituren vor dem Zelt.
            var tisch = Muster(Surface.Wood, Bauorange);
            foreach (float s in Beidseitig)
            for (int i = 0; i < 6; i++)
            {
                float x = s * (12f + i % 3 * 5f), z = -20f - i / 3 * 4f;
                b.Quader(tisch, x, .76f, z, 2.2f, .06f, .5f, 2f);
                foreach (float k in Beidseitig)
                {
                    b.Quader(tisch, x, .46f, z + k * .6f, 2.2f, .05f, .26f, 2f);
                    b.Quader(Farbe(Dunkelgrau), x + k * .8f, .38f, z, .06f, .74f, .4f);
                    b.Quader(Farbe(Dunkelgrau), x + k * .8f, .23f, z, .05f, .44f, 1.3f);
                }
                b.Rund(Farbe(Gold), new Vector3(x + .3f, .79f, z), new Vector3(x + .3f, 1f, z), .07f, .07f, 8);
                b.Rund(weiss, new Vector3(x + .3f, 1f, z), new Vector3(x + .3f, 1.06f, z), .08f, .07f, 8);
                b.Fest(x, .4f, z, 2.2f, .8f, 1.4f);
            }
        }

        static void Maibaum(Baukasten b, List<GameObject> g)
        {
            Aus(g[0]);
            for (int i = 0; i < 20; i++)
                b.Rund(Farbe(i % 2 == 0 ? Himmelblau : Weiss), new Vector3(0f, i * 1.5f, 0f), new Vector3(0f, i * 1.5f + 1.5f, 0f), .5f - i * .012f, .488f - i * .012f, 12);
            // Kränze und Zunfttafeln.
            foreach (var (y, r) in new[] { (22f, 2.4f), (26f, 1.7f) })
            {
                for (int i = 0; i < 16; i++)
                {
                    float w = i * Mathf.PI / 8f;
                    b.Blatt(Farbe(Hecke), new Vector3(Mathf.Cos(w) * r, y, Mathf.Sin(w) * r), new Vector3(.55f, .3f, .55f));
                    if (i % 4 == 0) b.Balken(Farbe(Rot), new Vector3(Mathf.Cos(w) * r, y, Mathf.Sin(w) * r), new Vector3(0f, y + 2f, 0f), .07f);
                }
            }
            b.Blatt(Farbe(new Color32(44, 84, 52, 255)), new Vector3(0f, 31f, 0f), new Vector3(1f, 1.8f, 1f));
            var tafeln = new[] { "BRAUER", "BÄCKER", "METZGER", "BAUER", "FEUERWEHR", "STAMMTISCH" };
            for (int i = 0; i < tafeln.Length; i++)
            {
                float y = 9f + i / 2 * 3.6f, x = i % 2 == 0 ? -1.9f : 1.9f;
                b.Balken(Farbe(Holz), new Vector3(0f, y + .9f, 0f), new Vector3(x * 1.5f, y + .9f, 0f), .14f);
                b.Schild(tafeln[i], x, y, -.1f, 2.2f, 1.3f, Farbe(i % 2 == 0 ? Himmelblau : Weiss), i % 2 == 0 ? Weiss : Himmelblau);
            }
        }

        static void Casino(Baukasten b, List<GameObject> g)
        {
            var rot = new Color32(128, 34, 46, 255);
            var gold = WorldMaterials.Lack(Gold, .55f);
            var birne = WorldMaterials.Glow(Ivory, new Color(1f, .8f, .4f), true);
            Wand(g[0], Muster(Surface.Plaster, rot), 4f);
            g[1].GetComponent<Renderer>().sharedMaterial = gold;
            g[2].GetComponent<Renderer>().sharedMaterial = WorldMaterials.Lack(Gold, .8f);
            g[3].GetComponent<Renderer>().sharedMaterial = gold;
            Texture(g[4], Surface.Roof, Asphalt, 14f, 8f);
            b.Dach(0f, 14f, 0f, 50.4f, 30.4f, Dunkelgrau);

            foreach (float yaw in new[] { 0f, 90f, 180f, -90f })
            {
                b.An(0f, 0f, yaw);
                bool quer = Mathf.Abs(yaw) == 90f;
                float breite = quer ? 30f : 50f, f = quer ? -25f : -15f;
                int felder = quer ? 5 : 8;
                float feld = breite / felder;
                b.Quader(Farbe(Ink), 0f, .5f, f - .1f, breite + .3f, 1f, .3f);
                b.Quader(gold, 0f, 13.4f, f - .15f, breite + .4f, .6f, .5f);
                for (int i = 0; i <= felder; i++) b.Quader(gold, -breite * .5f + i * feld, 7f, f - .15f, .7f, 13f, .5f);
                for (int i = 0; i < felder; i++)
                {
                    float x = -breite * .5f + (i + .5f) * feld;
                    if (yaw != 0f || Mathf.Abs(x) > 8f) b.Bogenfenster(x, 2.2f, f - .06f, 2.6f, 5.6f, gold);
                    b.Fenster(x, 10.6f, f - .06f, 2.6f, 2.2f, Gold);
                }
            }

            // Eingang: drei Türen, Lichterdach auf Säulen, roter Teppich.
            b.An(0f, 0f);
            foreach (float x in new[] { -4f, 0f, 4f }) b.Tuer(x, -15.2f, 2.6f, 3.2f, Gold);
            foreach (float s in Beidseitig)
            {
                b.Rund(gold, new Vector3(s * 7.3f, 0f, -20.3f), new Vector3(s * 7.3f, 3.8f, -20.3f), .25f, .25f);
                b.Fest(s * 7.3f, 1.9f, -20.3f, .5f, 3.8f, .5f);
                for (int i = 0; i < 9; i++) b.Quader(birne, s * 8.05f, 4f, -15.4f - i * .65f, .1f, .22f, .22f);
            }
            for (int i = 0; i < 24; i++) b.Quader(birne, -7.7f + i * .67f, 4f, -20.95f, .22f, .22f, .1f);
            b.Schild("DIE BANK GEWINNT. DIE SHOW AUCH.", 0f, 5.1f, -20.6f, 12f, 1f, Farbe(Ink), Gold);
            b.Quader(Farbe(Rot), 0f, .11f, -21f, 5f, .03f, 11f);

            b.Schild("CASINO GOLDENE KUGEL", 0f, 15f, -15.1f, 36f, 1.9f, Farbe(Ink), Gold);
            for (int i = 0; i < 40; i++)
            foreach (float y in new[] { 14f, 16f })
                b.Quader(birne, -19.5f + i, y, -15.08f, .24f, .24f, .16f);
        }

        // ---------- Sport und Freizeit ----------

        static void Stadion(Baukasten b, List<GameObject> g)
        {
            for (int i = 0; i < 4; i++) Aus(g[i]);
            var beton = Muster(Surface.ConcretePanels, Beton);
            var bloecke = new[] { "NORD", "WEST", "SÜD", "OST" };
            for (int t = 0; t < 4; t++)
            {
                bool lang = t % 2 == 0;
                float laenge = lang ? 200f : 150f, innen = -(lang ? 64f : 99f), aussen = innen - 12f;
                var sitz = t == 1 ? Rot : t == 3 ? Himmelblau : new Color32(210, 210, 206, 255);
                b.An(0f, 0f, new[] { 180f, 90f, 0f, -90f }[t]);

                // Außenwand mit Pfeilern, Fensterband und Blockeingängen.
                b.Quader(beton, 0f, 9f, aussen + .4f, laenge, 18f, .8f, 6f);
                int pfeiler = Mathf.RoundToInt(laenge / 10f);
                for (int i = 0; i < pfeiler; i++) b.Quader(Farbe(Dunkelgrau), -laenge * .5f + 5f + i * 10f, 10.5f, aussen - .25f, .8f, 21f, .6f);
                for (int i = 0; i < pfeiler - 1; i++) b.Fenster(-laenge * .5f + 10f + i * 10f, 9f, aussen - .04f, 8f, 2.4f, Ink, 2.7f);
                foreach (float x in new[] { -60f, 0f, 60f })
                {
                    b.Rolltor(x, aussen - .06f, 7f, 4f, Steel);
                    b.Schild($"BLOCK {bloecke[t]} {(x < 0f ? 1 : x > 0f ? 3 : 2)}", x, 5.6f, aussen - .12f, 7f, 1.3f, Farbe(t == 1 ? Rot : Himmelblau), Weiss);
                }
                b.Schild(t == 2 ? "STADION: HEIMAT DER ULTRAS" : "STADION", 0f, 14.6f, aussen - .6f, t == 2 ? 60f : 30f, 4f, Farbe(Ink), Ivory);

                // Ränge mit Sitzreihen, innen von unten nach oben.
                for (int i = 0; i < 8; i++)
                {
                    float z = innen - .7f - i * 1.4f, oben = 3f + i * 1.9f;
                    b.Quader(beton, 0f, oben * .5f, z, laenge, oben, 1.4f, 6f);
                    b.Quader(Muster(Surface.Plastic, i % 4 == 3 ? Weiss : sitz), 0f, oben + .22f, z - .3f, laenge - 1f, .44f, .5f, 2f);
                }
                b.Quader(Farbe(Weiss), 0f, 1.9f, innen + .05f, laenge, 1f, .06f);
                for (int i = 0; i < 6; i++)
                    b.Schild(new[] { "KNAUSERMARKT", "BRATWURST 7 €", "GOLDENE KUGEL", "TEMPO 130? NÖ." }[(i + t) % 4], -laenge * .42f + i * laenge * .168f, 1.9f, innen + .08f, 12f, .8f, null, Ink);

                // Dach auf Kragarmen.
                b.Quader(Muster(Surface.Roof, new Color32(190, 196, 200, 255)), 0f, 21.2f, aussen + 7f, laenge + 2f, .4f, 15f, 5f);
                b.Quader(Farbe(sitz), 0f, 21.2f, aussen + 14.5f, laenge + 2f, .9f, .3f);
            }

            b.An(0f, 0f);
            var rasen = new[] { Farbe(new Color32(66, 146, 62, 255)), Farbe(new Color32(56, 130, 54, 255)) };
            for (int i = 0; i < 18; i++) b.Quader(rasen[i % 2], -85f + i * 10f, .1f, 0f, 10f, .06f, 120f);
            var linie = Farbe(Weiss);
            void Linie(float x, float z, float w, float d) => b.Quader(linie, x, .15f, z, w, .03f, d);
            foreach (float s in Beidseitig)
            {
                Linie(0f, s * 34f, 105f, .3f);
                Linie(s * 52.5f, 0f, .3f, 68f);
                Linie(s * 36f, 0f, .3f, 40.3f);
                foreach (float k in Beidseitig)
                {
                    Linie(s * 44.25f, k * 20.15f, 16.5f, .3f);
                    b.Quader(linie, s * 52.5f, 1.4f, k * 3.66f, .14f, 2.6f, .14f);
                    // Flutlicht in den Ecken.
                    float x = s * 95f, z = k * 60f;
                    b.Rund(Farbe(Metall), new Vector3(x, 0f, z), new Vector3(x, 34f, z), .7f, .4f, 10);
                    b.Fest(x, 4f, z, 1.4f, 8f, 1.4f);
                    var dreh = Quaternion.LookRotation(new Vector3(x, 12f, z));
                    b.Quader(Farbe(Dunkelgrau), x, 35f, z, 9f, 5f, .5f, 0f, dreh);
                    b.Quader(WorldMaterials.Glow(Weiss, new Color(1.2f, 1.2f, 1.1f)), x - s * .25f, 34.95f, z - k * .2f, 8.4f, 4.4f, .5f, 0f, dreh);
                }
                b.Quader(linie, s * 52.5f, 2.7f, 0f, .14f, .14f, 7.46f);
            }
            Linie(0f, 0f, .3f, 68f);
            for (int i = 0; i < 24; i++)
            {
                float w = i * Mathf.PI / 12f;
                b.Quader(linie, Mathf.Cos(w) * 9.15f, .15f, Mathf.Sin(w) * 9.15f, .3f, .03f, 2.4f, 0f, Quaternion.Euler(0f, -w * Mathf.Rad2Deg, 0f));
            }
        }

        static void Freibad(Baukasten b, List<GameObject> g)
        {
            var hecke = Muster(Surface.Roof, Hecke);
            for (int i = 0; i < 5; i++) Wand(g[i], hecke, 1.5f);
            g[5].GetComponent<Renderer>().sharedMaterial = WorldMaterials.Lack(new Color32(66, 170, 210, 255), .85f);
            for (int i = 6; i < 10; i++) Wand(g[i], Muster(Surface.Paving, Weiss), 1f);
            for (int i = 1; i < 5; i++) b.Quader(Farbe(Himmelblau), 0f, .11f, -1.5f + i * 3.8f, 38f, .02f, .25f);

            // Sprungturm: Leiter, Geländer, Brett.
            Aus(g[10]);
            foreach (float s in Beidseitig)
            {
                b.Rund(Farbe(Metall), new Vector3(18f + s * .45f, 0f, 21.3f), new Vector3(18f + s * .45f, 6f, 21.3f), .07f, .07f, 8);
                b.Rund(Farbe(Metall), new Vector3(18f + s * .45f, 0f, 20.4f), new Vector3(18f + s * .45f, 6f, 20.4f), .09f, .09f, 8);
                b.Balken(Farbe(Metall), new Vector3(18f + s * .55f, 6f, 21.3f), new Vector3(18f + s * .55f, 6f, 18.6f), .06f);
            }
            for (int i = 0; i < 12; i++) b.Quader(Farbe(Metall), 18f, .4f + i * .4f, 21.3f, .9f, .05f, .05f);
            b.Schild("3 M (GEFÜHLT 10 M)", 18f, 4.2f, 20.25f, 2f, .6f, Farbe(Weiss), Himmelblau);

            // Kiosk mit Kasse.
            Wand(g[11], Muster(Surface.Wood, new Color32(226, 220, 204, 255)), 2.5f);
            b.An(-24f, -15f);
            b.Dach(0f, 4f, 0f, 10.6f, 6.6f, Himmelblau);
            b.Fenster(-1.8f, 1.7f, -3.05f, 4.6f, 1.5f, Ink);
            b.Quader(Muster(Surface.Wood, Holz), -1.8f, .9f, -3.3f, 5f, .1f, .6f, 2f);
            b.Tuer(3.2f, -3.05f, 1.1f, 2.2f, Ink);
            b.Schild("POMMES ROT-WEISS", 0f, 3.6f, -3.3f, 8f, .7f, Farbe(Rot), Weiss);

            // Liegen und Sonnenschirme auf der Wiese. Flach, damit man nicht hängen bleibt.
            b.An(0f, 0f);
            for (int i = 0; i < 6; i++)
            {
                float x = -12f + i * 7f, z = -10f - i % 2 * 4f;
                var farbe = new[] { Rot, Warngelb, Himmelblau }[i % 3];
                b.Rund(Farbe(Weiss), new Vector3(x, 0f, z), new Vector3(x, 2.5f, z), .05f, .05f, 6);
                for (int k = 0; k < 2; k++) b.Rund(Farbe(k == 0 ? farbe : Weiss), new Vector3(x, 2.1f + k * .28f, z), new Vector3(x, 2.38f + k * .28f, z), 1.5f - k * .75f, .75f - k * .7f, 10);
                b.Quader(Farbe(farbe), x + 1.1f, .05f, z, .9f, .05f, 1.9f);
                b.Fest(x, 1.2f, z, .2f, 2.4f, .2f);
            }
        }

        static void Kleingaerten(Baukasten b, List<GameObject> g)
        {
            Texture(g[0], Surface.Roof, new Color32(112, 148, 70, 255), 18f, 10f);
            var hecke = Muster(Surface.Roof, Hecke);
            var spruch = new[] { "LAUBE 1", "HIER WACHT\nDER ZWERG", "RUHE!", "GRILLVERBOT\n(AUSSER MIR)" };
            int laube = 0;
            for (int i = 1; i < g.Count; i++)
            {
                Vector3 p = g[i].transform.localPosition, s = g[i].transform.localScale;
                if (s.y == 1f) Wand(g[i], hecke, 1.5f);
                else if (s.y > 2f)
                {
                    var farbe = g[i].GetComponent<Renderer>().sharedMaterial.color;
                    Wand(g[i], Muster(Surface.Wood, farbe), 2.5f);
                    b.An(p.x, p.z);
                    b.Satteldach(Muster(Surface.Brick, Dachrot), Muster(Surface.Wood, farbe), 0f, 3.1f, 0f, 4.2f, 1.2f, 3.1f, .2f, 1.6f);
                    b.Tuer(-1f, -1.55f, .95f, 2f, Weiss);
                    b.Fenster(.9f, 1.6f, -1.55f, 1.2f, 1f, Weiss);
                    b.Quader(Farbe(Erde), .9f, 1f, -1.75f, 1.2f, .22f, .25f);
                    for (int k = 0; k < 4; k++) b.Blatt(Farbe(k % 2 == 0 ? Rot : Warngelb), new Vector3(.45f + k * .3f, 1.18f, -1.77f), Vector3.one * .11f);
                    b.Schild(spruch[laube % 4], -1f, 2.45f, -1.6f, 1.5f, .5f, Farbe(Ivory), Ink);
                    // Beete und Gartenzwerg.
                    for (int k = 0; k < 3; k++)
                    {
                        b.Quader(Farbe(Erde), 0f, .09f, -7f - k * 2.2f, 5f, .1f, 1.1f);
                        for (int q = 0; q < 6; q++) b.Blatt(Farbe(k == 1 ? Rot : Hecke), new Vector3(-2f + q * .8f, .24f, -7f - k * 2.2f), new Vector3(.24f, .2f, .24f));
                    }
                    b.Rund(Farbe(Himmelblau), new Vector3(1.6f, .06f, -3.2f), new Vector3(1.6f, .42f, -3.2f), .16f, .1f, 8);
                    b.Blatt(Farbe(new Color32(232, 190, 160, 255)), new Vector3(1.6f, .5f, -3.2f), Vector3.one * .1f);
                    b.Rund(Farbe(Rot), new Vector3(1.6f, .55f, -3.2f), new Vector3(1.6f, .85f, -3.2f), .11f, 0f, 8);
                    laube++;
                }
                else if (Mathf.Abs(s.y - .3f) < .01f) Aus(g[i]);
            }
            b.An(0f, 0f);
            b.Schild("SPIEßERGLÜCK E. V.\nORDNUNG MUSS SEIN", -33f, 1.8f, -20.62f, 3.4f, 1.2f, Farbe(Ivory), Ink);
        }

        // ---------- Autos und Abfall ----------

        static void Parkhaus(Baukasten b, List<GameObject> g)
        {
            // Offene Parkdecks: dunkle Öffnung, davor Brüstungen und Stützen.
            for (int i = 0; i < 3; i++) g[i].GetComponent<Renderer>().sharedMaterial = Farbe(new Color32(48, 50, 54, 255));
            Texture(g[3], Surface.Roof, Asphalt, 6f, 8f);
            Aus(g[4]);
            var beton = Muster(Surface.ConcretePanels, Beton);
            foreach (float yaw in new[] { 0f, 90f, 180f, -90f })
            {
                b.An(0f, 0f, yaw);
                bool quer = Mathf.Abs(yaw) == 90f;
                float breite = quer ? 40f : 30f, f = quer ? -15f : -20f;
                for (int deck = 0; deck < 4; deck++)
                {
                    bool einfahrt = yaw == 0f && deck == 0;
                    float y = deck * 3f + .55f;
                    // Vorn unten bleibt die Einfahrt frei (x 7 bis 13).
                    b.Quader(beton, einfahrt ? -4.1f : 0f, y, f - .2f, einfahrt ? 22.2f : breite + .6f, 1.1f, .4f, 4f);
                    if (einfahrt) b.Quader(beton, 14.1f, y, f - .2f, 2.2f, 1.1f, .4f, 4f);
                    if (deck < 3)
                        for (int i = 0; i < 3; i++) b.Lampe(-breite * .3f + i * breite * .3f, deck * 3f + 2.75f, f - .06f, 1.4f);
                }
                int stuetzen = Mathf.RoundToInt(breite / 5f);
                for (int i = 0; i <= stuetzen; i++)
                {
                    float x = -breite * .5f + i * breite / stuetzen;
                    if (yaw == 0f && x > 8f && x < 12f) continue;
                    b.Quader(beton, x, 4.8f, f - .15f, .5f, 9.6f, .5f, 4f);
                }
            }
            b.An(0f, 0f);
            b.Quader(Farbe(Ink), 10f, 1.4f, -20.1f, 5.6f, 2.8f, .3f);
            b.Quader(Farbe(Warngelb), 10f, 3.05f, -20.5f, 6f, .5f, .3f);
            for (int i = 0; i < 6; i++) b.Quader(Farbe(Ink), 7.5f + i, 3.05f, -20.67f, .45f, .5f, .04f);
            b.Schild("EINFAHRT 2,10 M", 10f, 3.75f, -20.55f, 5f, .8f, Farbe(Himmelblau), Weiss);
            // Schranke, offen: sie ist natürlich defekt.
            b.Quader(Farbe(Warngelb), 7.2f, .55f, -21f, .4f, 1.1f, .4f);
            for (int i = 0; i < 5; i++) b.Quader(Farbe(i % 2 == 0 ? Rot : Weiss), 7.2f + .12f * i, 1.3f + i * .7f, -21f, .12f, .7f, .08f, 0f, Quaternion.Euler(0f, 0f, -10f));
            b.Schild("P", -8f, 10.85f, -18.28f, 6f, 3f, null, Weiss);
            b.Schild("EBENE 3 GESPERRT SEIT 2019", -6f, 7.1f, -20.5f, 9f, .9f, Farbe(Rot), Weiss);
        }

        static void Autohaus(Baukasten b, List<GameObject> g)
        {
            g[0].GetComponent<Renderer>().sharedMaterial = WorldMaterials.Glow(new Color32(118, 158, 176, 255), new Color(.72f, .68f, .55f));
            Texture(g[1], Surface.Roof, new Color32(58, 61, 66, 255), 7f, 4f);
            Gebaeude(g[2], new Vector3(8f, 10f, 18f), "buero", Weiss);
            Texture(g[4], Surface.Paving, new Color32(190, 190, 184, 255), 14f, 7f);

            // Glasfront des Verkaufsraums mit Pfosten und Riegeln.
            var rahmen = Farbe(new Color32(58, 61, 66, 255));
            for (int i = 0; i <= 9; i++) b.Quader(rahmen, -9.9f + i * 3.1f, 4f, .94f, .14f, 8f, .16f);
            foreach (float y in new[] { .2f, 2.9f, 5.5f }) b.Quader(rahmen, 4f, y, .94f, 28f, .14f, .16f);
            b.Tuer(4f, .84f, 3f, 2.8f, Ink);
            foreach (float s in Beidseitig)
            for (int i = 0; i < 3; i++) b.Quader(Farbe(Weiss), 4f + s * (5f + i * 2.9f), 6.8f, .9f, 1.8f, 1.6f, .05f);
            b.Schild("BLECHLE & SÖHNE", 4f, 9.6f, .66f, 22f, 2f, Farbe(Rot), Weiss);
            b.Schild("0 %*", 9f, 6.8f, .84f, 1.7f, 1.3f, null, Rot);
            b.Tuer(-14f, .9f, 2f, 2.6f, Ink);
            b.Schild("VERKAUF", -14f, 3.2f, .9f, 4f, .8f, Farbe(Rot), Weiss);

            b.An(0f, 10f, 180f);
            b.Quader(Muster(Surface.ConcretePanels, Beton), -4f, 4f, -9.1f, 28f, 8f, .2f, 5f);
            foreach (float x in new[] { -12f, -5f, 2f }) b.Rolltor(x, -9.24f, 4.4f, 3.8f, Steel);
            b.Schild("SERVICE: TERMIN IN 11 WOCHEN", -5f, 5.4f, -9.28f, 12f, .9f, Farbe(Ivory), Ink);
            b.An(0f, 0f);
            foreach (var i in new[] { 6, 8, 10, 12 })
                if (i < g.Count) b.Quader(Farbe(Weiss), g[i].transform.localPosition.x, 7f, -17f, 1.42f, .3f, .07f);
        }

        static void Gebrauchtwagen(Baukasten b, List<GameObject> g)
        {
            Texture(g[0], Surface.Roof, new Color32(138, 138, 134, 255), 9f, 5f);
            Wand(g[1], Muster(Surface.Plastic, Weiss), 1.6f);
            b.An(16f, 9f);
            b.Fenster(-2.2f, 1.6f, -2.04f, 2.6f, 1.2f, Ink);
            b.Tuer(2.6f, -2.04f, 1f, 2.1f, Ink);
            b.Quader(Farbe(Dunkelgrau), 2.6f, .1f, -2.5f, 1.4f, .2f, .8f);
            b.Schild("EHRLICHER EDE", 0f, 3.6f, -2.1f, 8f, 1f, Farbe(Warngelb), Rot);
            b.Schild("UNFALLFREI*", .5f, 1.9f, -2.1f, 1.7f, .5f, Farbe(Rot), Weiss);
            b.An(16f, 9f, 180f);
            foreach (float x in new[] { -2.5f, 2f }) b.Fenster(x, 1.7f, -2.04f, 1.6f, .9f, Ink);
            b.An(0f, 0f);
        }

        static void Wertstoffhof(Baukasten b, List<GameObject> g)
        {
            var zaun = Muster(Surface.Plastic, new Color32(104, 122, 116, 255));
            for (int i = 0; i < 5; i++) Wand(g[i], zaun, 2f);
            foreach (float s in Beidseitig)
            {
                b.Quader(Farbe(Warngelb), s * 4f, 1.3f, -18f, .4f, 2.6f, .4f);
                b.Quader(Farbe(Ink), s * 4f, 2f, -18f, .42f, .4f, .42f);
            }

            // Vier Mulden mit Rippen und Inhalt.
            var inhalt = new[] { "GLAS", "GELBER SACK", "PAPIER", "SPERRMÜLL" };
            var fuellung = new[] { new Color32(120, 170, 130, 255), new Color32(236, 206, 84, 255), new Color32(190, 150, 104, 255), new Color32(128, 92, 62, 255) };
            var rng = new System.Random(7);
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = g[5 + i].transform.localPosition, s = g[5 + i].transform.localScale;
                Color farbe = g[5 + i].GetComponent<Renderer>().sharedMaterial.color;
                var stahl = Farbe(Color.Lerp(farbe, Ink, .25f));
                Wand(g[5 + i], Muster(Surface.WeatheredPlaster, farbe), 3f);
                b.An(p.x, p.z);
                foreach (float seite in Beidseitig)
                {
                    b.Quader(stahl, 0f, s.y, seite * s.z * .5f, s.x + .3f, .22f, .22f);
                    b.Quader(stahl, seite * s.x * .5f, s.y, 0f, .22f, .22f, s.z);
                    for (int k = 0; k < 6; k++) b.Quader(stahl, -s.x * .45f + k * s.x * .18f, s.y * .5f, seite * (s.z * .5f + .06f), .16f, s.y, .14f);
                }
                for (int k = 0; k < 9; k++)
                    b.Blatt(Farbe(fuellung[i]), new Vector3((float)rng.NextDouble() * s.x * .7f - s.x * .35f, s.y + .1f, (float)rng.NextDouble() * s.z * .6f - s.z * .3f), new Vector3(.9f, .45f, .7f), rng);
                b.Schild(inhalt[i], 0f, 1.6f, -s.z * .5f - .2f, s.x * .55f, .9f, Farbe(Weiss), Ink);
            }

            // Büro.
            Wand(g[9], Muster(Surface.Plastic, new Color32(217, 214, 204, 255)), 2f);
            b.An(-18f, -8f);
            b.Dach(0f, 4f, 0f, 8.3f, 8.3f, Dunkelgrau);
            b.Tuer(2.2f, -4.05f, 1.1f, 2.2f, Ink);
            b.Fenster(-1.4f, 1.7f, -4.05f, 3.4f, 1.4f, Ink);
            b.Schild("ANNAHME: HEUTE NICHT", 0f, 3.3f, -4.1f, 6.4f, .7f, Farbe(Warngelb), Ink);
            foreach (float s in Beidseitig)
            {
                b.An(-18f, -8f, s * 90f);
                b.Fenster(0f, 1.9f, -4.05f, 2.6f, 1.2f, Ink);
            }
            b.An(0f, 0f);
        }
    }
}
