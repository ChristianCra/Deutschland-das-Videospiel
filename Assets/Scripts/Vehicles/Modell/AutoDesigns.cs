using System.Collections.Generic;
using Deutschland.Data;
using Deutschland.World;
using UnityEngine;
using Schraege = Deutschland.Vehicles.Modell.MeshKit.Schraege;

namespace Deutschland.Vehicles.Modell
{
    /// <summary>
    /// Die Baupläne: wie jeder Fahrzeugtyp aussieht. Stil: rund, knuffig, übertrieben, leicht spielzeughaft,
    /// große Räder, Kulleraugen-Scheinwerfer, dicke Konturlinie. Marken sind nur Parodie, keine echten Logos.
    /// Koordinaten: Ursprung am Boden in der Mitte, +Z vorne, +Y oben, Maße in Metern aus world.json.
    /// </summary>
    public static class AutoDesigns
    {
        // ---------- Materialien ----------
        static Material Glas => WorldMaterials.Lack(new Color(0.17f, 0.25f, 0.34f), 0.85f);
        static Material GlasHell => WorldMaterials.Lack(new Color(0.48f, 0.66f, 0.78f), 0.85f);
        static Material Reifen => WorldMaterials.Get(new Color(0.13f, 0.13f, 0.14f));
        static Material Plastik => WorldMaterials.Get(new Color(0.21f, 0.21f, 0.23f));
        static Material Dunkel => WorldMaterials.Get(new Color(0.07f, 0.07f, 0.08f));
        static Material Chrom => WorldMaterials.Lack(new Color(0.86f, 0.87f, 0.9f), 0.8f);
        static Material Weiss => WorldMaterials.Lack(new Color(0.97f, 0.97f, 0.95f), 0.3f);
        static Material EuBlau => WorldMaterials.Get(new Color(0.1f, 0.22f, 0.68f));
        static Material Scheinwerfer => WorldMaterials.Glow(new Color(1f, 0.97f, 0.88f), new Color(2.2f, 2.1f, 1.8f), alwaysOn: true);
        static Material RuecklichtAus => WorldMaterials.Glow(new Color(0.6f, 0.05f, 0.05f), new Color(1.8f, 0.1f, 0.08f), alwaysOn: true);
        static Material RuecklichtAn => WorldMaterials.Glow(new Color(1f, 0.15f, 0.1f), new Color(4.2f, 0.3f, 0.2f), alwaysOn: true);
        static Material BlinkerAus => WorldMaterials.Lack(new Color(0.95f, 0.55f, 0.12f), 0.6f);
        static Material BlinkerAn => WorldMaterials.Glow(new Color(1f, 0.65f, 0.15f), new Color(3.2f, 1.5f, 0.2f), alwaysOn: true);
        static Material BlauAus => WorldMaterials.Lack(new Color(0.16f, 0.3f, 0.8f), 0.7f);
        static Material BlauAn => WorldMaterials.Glow(new Color(0.35f, 0.55f, 1f), new Color(0.4f, 0.9f, 4.5f), alwaysOn: true);
        static Material OrangeAus => WorldMaterials.Lack(new Color(0.95f, 0.5f, 0.1f), 0.7f);
        static Material OrangeAn => WorldMaterials.Glow(new Color(1f, 0.6f, 0.15f), new Color(3.6f, 1.6f, 0.1f), alwaysOn: true);

        static readonly Dictionary<string, AutoModell.Rad> _raeder = new Dictionary<string, AutoModell.Rad>();

        /// <summary>Werkbank für ein Fahrzeug: Hauptbausatz, Lichtgruppen, Räder, Schriften.</summary>
        class Werkbank
        {
            public readonly Bausatz b = new Bausatz();
            public readonly AutoModell m = new AutoModell();
            public readonly Dictionary<AutoModell.LichtArt, (Bausatz satz, Material aus, Material an)> gruppen =
                new Dictionary<AutoModell.LichtArt, (Bausatz, Material, Material)>();
            public Material lack;
            public Color lackFarbe;

            public Bausatz Gruppe(AutoModell.LichtArt art, Material aus, Material an)
            {
                if (!gruppen.TryGetValue(art, out var g))
                {
                    g = (b.Gruppe(aus), aus, an);
                    gruppen[art] = g;
                }
                return g.satz;
            }

            public void Rad(AutoModell.Rad rad, float x, float z, bool lenkt)
            {
                m.raeder.Add(new AutoModell.RadPlatz { rad = rad, position = new Vector3(x, rad.radius, z), links = x < 0f, lenkt = lenkt });
            }

            /// <summary>Text auf einer Fläche mit Normale <paramref name="normale"/>, lesbar von außen.</summary>
            public void Schrift(string text, Vector3 pos, Vector3 normale, float maxB, float maxH, Color farbe, bool comic = true,
                AutoModell.SchriftArt art = AutoModell.SchriftArt.Fest)
            {
                m.schriften.Add(new AutoModell.Schrift
                {
                    art = art, text = text, position = pos + normale * 0.012f, drehung = Quaternion.LookRotation(-normale),
                    maxBreite = maxB, maxHoehe = maxH, farbe = farbe, comic = comic
                });
            }

            /// <summary>Text auf beiden Seiten (x = ± Abstand der Fläche zur Mitte).</summary>
            public void SchriftBeideSeiten(string text, float x, float y, float z, float maxB, float maxH, Color farbe, bool comic = true)
            {
                Schrift(text, new Vector3(x, y, z), Vector3.right, maxB, maxH, farbe, comic);
                Schrift(text, new Vector3(-x, y, z), Vector3.left, maxB, maxH, farbe, comic);
            }

            /// <summary>Deutsches Kennzeichen 52 × 11 cm mit EU-Streifen. normale = +Z (vorne) oder -Z (hinten).</summary>
            public void Kennzeichen(Vector3 mitte, Vector3 normale, float skala = 1f)
            {
                var rot = Quaternion.LookRotation(normale);
                b.Kasten(mitte, new Vector3(0.52f, 0.12f, 0.02f) * skala, 0.012f * skala, Weiss, default, rot);
                // EU-Streifen links aus Sicht des Betrachters.
                var links = Vector3.Cross(Vector3.up, normale).normalized;
                b.Kasten(mitte + links * 0.235f * skala + normale * 0.004f, new Vector3(0.045f, 0.11f, 0.02f) * skala, 0.006f * skala, EuBlau, default, rot, false);
                Schrift(null, mitte + normale * 0.008f - links * 0.02f * skala, normale, 0.4f * skala, 0.08f * skala, new Color(0.05f, 0.05f, 0.06f), false,
                    AutoModell.SchriftArt.Kennzeichen);
            }

            public void Aufkleber(Vector3 pos, Vector3 normale, float maxB = 0.42f, float maxH = 0.07f)
            {
                Schrift(null, pos + normale * 0.006f, normale, maxB, maxH, new Color(0.12f, 0.1f, 0.14f), true, AutoModell.SchriftArt.Aufkleber);
            }

            public AutoModell Fertig()
            {
                m.karosserie = b.Backen(out m.materialien);
                foreach (var kv in gruppen)
                {
                    var mesh = kv.Value.satz.Backen(out _);
                    if (mesh == null) continue;
                    m.gruppen.Add(new AutoModell.Leuchtgruppe { art = kv.Key, mesh = mesh, aus = kv.Value.aus, an = kv.Value.an });
                }
                m.kontur = b.BackenKontur();
                return m;
            }
        }

        // ---------- Einstieg ----------

        public static AutoModell Bauen(VehicleData d, Color lack)
        {
            var w = new Werkbank { lackFarbe = lack, lack = WorldMaterials.Lack(lack, 0.5f) };
            switch (d.id)
            {
                case "kleinwagen": Kleinwagen(w, d); break;
                case "limousine": Limousine(w, d, false); break;
                case "taxi": Limousine(w, d, true); break;
                case "suv": Suv(w, d); break;
                case "polizei": Polizei(w, d); break;
                case "kombi": Pkw(w, KombiForm(d)); break;
                case "pickup": Pickup(w, d); break;
                case "mastang": Mastang(w, d); break;
                case "lieferwagen": Lieferwagen(w, d); break;
                case "lkw": Lkw(w, d); break;
                case "traktor": Traktor(w, d); break;
                default: Pkw(w, Standard(d)); break;
            }
            return w.Fertig();
        }

        // ---------- Pkw-Grundform ----------

        /// <summary>Maße der Pkw-Grundform. Alle Höhen ab Boden, alle Z ab Fahrzeugmitte.</summary>
        class P
        {
            public float L, W;
            public float boden = 0.24f, guertel = 0.8f, dach = 1.42f;
            public float kabV = 0.6f, kabH = -1.3f, schrV = 0.65f, schrH = 0.45f, obenBreite = 0.84f;
            public float nase = 0.2f, heck = 0.1f;
            public float radR = 0.36f, radB = 0.24f, radRHinten = 0f, radBHinten = 0f;
            public float achseV = 1.5f, achseH = -1.5f;
            public bool rundeAugen;
            public float augenR = 0.11f;
            public bool chrom;
            public bool viertuerer = true;
            /// <summary>Hinteres Kennzeichen unten auf der Stoßstange (z. B. wenn ein Ersatzrad die Klappe belegt).</summary>
            public bool kennzeichenUnten;
            /// <summary>Lage des Heckaufklebers als Anteil der Karosseriebreite (rechts).</summary>
            public float aufkleberX = 0.27f;
            public Material radlauf;
            public Color felge = new Color(0.82f, 0.83f, 0.86f);
            public Color nabe = new Color(0.25f, 0.25f, 0.28f);

            // abgeleitet
            public float bw => W - 0.12f;
            public float bl => L - 0.12f;
            public float cw => bw * 0.86f;
            public float koerperH => guertel - boden;
            public float kabH_ => dach - guertel;

            public float T(float y) => Mathf.Clamp01((y - boden) / koerperH);
            /// <summary>Z der Frontfläche in Höhe y.</summary>
            public float FrontZ(float y) => bl * 0.5f - nase * T(y);
            public float HeckZ(float y) => -bl * 0.5f + heck * T(y);
            /// <summary>X der Seitenfläche in Höhe y (rechte Seite).</summary>
            public float SeiteX(float y) => bw * 0.5f * Mathf.Lerp(1f, 0.94f, T(y));
            public Vector3 FrontNormale => new Vector3(0f, nase, koerperH).normalized;
            public Vector3 HeckNormale => new Vector3(0f, heck, -koerperH).normalized;
        }

        static P Standard(VehicleData d) => new P { L = d.laenge, W = d.breite, dach = Mathf.Min(d.hoehe, 1.5f) };

        /// <summary>Baut die gemeinsame Pkw-Form: Karosserie, Kabine mit Fenstern, Räder, Lichter, Stoßstangen, Spiegel, Kennzeichen.</summary>
        static void Pkw(Werkbank w, P p)
        {
            var b = w.b;
            float L = p.L;

            // Karosserie: runder Unterbau, oben etwas schmaler, Nase und Heck abgeschrägt.
            b.Kasten(new Vector3(0f, (p.boden + p.guertel) * 0.5f, 0f), new Vector3(p.bw, p.koerperH, p.bl), Mathf.Min(0.22f, p.koerperH * 0.45f), w.lack,
                new Schraege(0.94f, p.nase, p.heck));

            Kabine(w, p);

            // Räder mit dunklem Radhaus und dicken Radläufen.
            var vorne = Rad(p.radR, p.radB, p.felge, p.nabe, 5);
            var hinten = p.radRHinten > 0f ? Rad(p.radRHinten, p.radBHinten > 0f ? p.radBHinten : p.radB, p.felge, p.nabe, 5) : Rad(p.radR, p.radBHinten > 0f ? p.radBHinten : p.radB, p.felge, p.nabe, 5);
            foreach (float s in new[] { -1f, 1f })
            {
                RadMitHaus(w, p, vorne, s, p.achseV, true);
                RadMitHaus(w, p, hinten, s, p.achseH, false);
            }

            Front(w, p);
            Heck(w, p);
            Seiten(w, p);
        }

        static void RadMitHaus(Werkbank w, P p, AutoModell.Rad rad, float s, float z, bool lenkt)
        {
            float x = s * (p.W * 0.5f - 0.02f - p.radB * 0.5f);
            w.Rad(rad, x, z, lenkt);
            float seite = p.SeiteX(rad.radius);
            // Dunkles Radhaus als Halbscheibe direkt auf der Seitenwand.
            w.b.Radlauf(new Vector3(s * (seite - 0.02f), rad.radius, z), 0f, rad.radius + 0.07f, 0.05f, Dunkel, false);
            // Radlauf: dicke, runde Lippe.
            w.b.Radlauf(new Vector3(s * (seite - 0.015f), rad.radius, z), rad.radius + 0.06f, rad.radius + 0.14f, 0.1f, p.radlauf ?? w.lack);
        }

        /// <summary>Kabine in Lackfarbe mit eingesetzten Scheiben. Lücke zwischen den Seitenfenstern = B-Säule.</summary>
        static void Kabine(Werkbank w, P p)
        {
            var b = w.b;
            float ch = p.kabH_;
            float laenge = p.kabV - p.kabH;
            var mitte = new Vector3(0f, (p.guertel + p.dach) * 0.5f, (p.kabV + p.kabH) * 0.5f);
            // Die Kabine sitzt etwas in der Karosserie, damit an der Gürtellinie keine Lücke bleibt.
            b.Kasten(mitte + Vector3.down * 0.03f, new Vector3(p.cw, ch + 0.06f, laenge), 0.15f, w.lack,
                new Schraege(p.obenBreite, p.schrV * (ch + 0.06f) / ch, p.schrH * (ch + 0.06f) / ch));

            // Windschutzscheibe
            Scheibe(b, p, ch, p.schrV, true);
            // Heckscheibe
            Scheibe(b, p, ch, p.schrH, false);

            // Seitenfenster: vorne und hinten, getrennt durch die B-Säule.
            float y0 = p.guertel + 0.07f, y1 = p.dach - 0.11f;
            float wh = y1 - y0;
            float vorneUnten = p.kabV - p.schrV * (0.07f / ch) - 0.1f;
            float hintenUnten = p.kabH + p.schrH * (0.07f / ch) + 0.1f;
            float bSaeule = Mathf.Lerp(hintenUnten, vorneUnten, p.viertuerer ? 0.5f : 0.36f);
            foreach (float s in new[] { -1f, 1f })
            {
                Seitenfenster(b, p, s, y0, y1, bSaeule + 0.05f, vorneUnten, p.schrV * wh / ch, 0f);
                Seitenfenster(b, p, s, y0, y1, hintenUnten, bSaeule - 0.05f, 0f, p.schrH * wh / ch);
            }
        }

        static void Scheibe(Bausatz b, P p, float ch, float schraege, bool vorne)
        {
            float f = vorne ? 1f : -1f;
            float zUnten = vorne ? p.kabV : p.kabH;
            var hoch = new Vector3(0f, ch, -f * schraege).normalized;
            var normale = new Vector3(0f, schraege, f * ch).normalized;
            float laenge = Mathf.Sqrt(ch * ch + schraege * schraege);
            var mitte = new Vector3(0f, p.guertel + ch * 0.5f, zUnten - f * schraege * 0.5f) + normale * 0.008f;
            float breite = p.cw * Mathf.Lerp(1f, p.obenBreite, 0.5f) - 0.16f;
            b.Kasten(mitte, new Vector3(breite / Mathf.Lerp(1f, p.obenBreite, 0.5f), laenge - 0.2f, 0.03f), 0.06f, Glas,
                new Schraege(p.obenBreite), Quaternion.LookRotation(normale, hoch));
        }

        /// <summary>Trapez-Fenster auf der schrägen Kabinenseite. z0/z1 = hinten/vorne an der Unterkante.</summary>
        static void Seitenfenster(Bausatz b, P p, float s, float y0, float y1, float z0, float z1, float schrVorne, float schrHinten)
        {
            if (z1 - z0 < 0.15f) return;
            float ch = p.kabH_;
            float dx = p.cw * 0.5f * (1f - p.obenBreite);
            var hoch = new Vector3(-s * dx, ch, 0f).normalized;
            float tm = ((y0 + y1) * 0.5f - p.guertel) / ch;
            float x = s * (p.cw * 0.5f * Mathf.Lerp(1f, p.obenBreite, tm) + 0.006f);
            float wh = (y1 - y0) / hoch.y;
            b.Kasten(new Vector3(x, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), new Vector3(0.03f, wh, z1 - z0), 0.05f, Glas,
                new Schraege(1f, schrVorne, schrHinten), Quaternion.LookRotation(Vector3.forward, hoch));
        }

        static void Front(Werkbank w, P p)
        {
            var b = w.b;
            var n = p.FrontNormale;
            var rot = Quaternion.LookRotation(n, Vector3.up);
            float yLicht = p.boden + p.koerperH * 0.62f;
            float yGrill = p.boden + p.koerperH * 0.36f;

            // Scheinwerfer: runde Kulleraugen mit Chromring oder breite, runde Rechtecke.
            foreach (float s in new[] { -1f, 1f })
            {
                var pos = new Vector3(s * p.bw * 0.31f, yLicht, p.FrontZ(yLicht));
                if (p.rundeAugen)
                {
                    b.Zylinder(pos - n * 0.005f, n, p.augenR * 2.5f, 0.05f, Chrom);
                    b.Dreh(Linse(p.augenR), pos + n * 0.01f, n, Scheinwerfer);
                }
                else
                {
                    b.Kasten(pos, new Vector3(p.bw * 0.24f, 0.13f, 0.06f), 0.05f, Plastik, default, rot);
                    b.Kasten(pos + n * 0.02f, new Vector3(p.bw * 0.21f, 0.1f, 0.05f), 0.045f, Scheinwerfer, default, rot, false);
                }
                // Blinker außen neben dem Scheinwerfer.
                var blinkPos = new Vector3(s * p.bw * 0.445f, yLicht - 0.02f, p.FrontZ(yLicht) - 0.04f);
                w.Gruppe(s > 0 ? AutoModell.LichtArt.BlinkerRechts : AutoModell.LichtArt.BlinkerLinks, BlinkerAus, BlinkerAn)
                    .Kasten(blinkPos, new Vector3(0.07f, 0.06f, 0.09f), 0.025f, BlinkerAus, default, rot, false);
            }

            // Kühlergrill
            var grill = new Vector3(0f, yGrill, p.FrontZ(yGrill) + 0.005f);
            if (p.chrom) b.Kasten(grill - n * 0.005f, new Vector3(p.bw * 0.48f, p.koerperH * 0.34f, 0.05f), 0.05f, Chrom, default, rot);
            b.Kasten(grill + n * 0.006f, new Vector3(p.bw * 0.42f, p.koerperH * 0.26f, 0.05f), 0.04f, Dunkel, default, rot, !p.chrom);
            for (int i = -1; i <= 1; i++)
                b.Kasten(grill + n * 0.03f + Vector3.up * i * p.koerperH * 0.075f, new Vector3(p.bw * 0.38f, 0.018f, 0.02f), 0.008f, p.chrom ? Chrom : Plastik, default, rot, false);

            // Stoßstange mit Kennzeichen
            float zS = p.L * 0.5f - 0.09f;
            b.Kasten(new Vector3(0f, p.boden + 0.06f, zS), new Vector3(p.bw + 0.04f, 0.2f, 0.22f), 0.09f, p.chrom ? Chrom : Plastik);
            w.Kennzeichen(new Vector3(0f, p.boden + 0.06f, zS + 0.115f), Vector3.forward);
        }

        static void Heck(Werkbank w, P p)
        {
            var b = w.b;
            var n = p.HeckNormale;
            var rot = Quaternion.LookRotation(n, Vector3.up);
            float yLicht = p.boden + p.koerperH * 0.66f;
            foreach (float s in new[] { -1f, 1f })
            {
                var pos = new Vector3(s * p.bw * 0.36f, yLicht, p.HeckZ(yLicht));
                b.Kasten(pos, new Vector3(p.bw * 0.24f, 0.14f, 0.05f), 0.04f, Plastik, default, rot);
                w.Gruppe(AutoModell.LichtArt.Bremslicht, RuecklichtAus, RuecklichtAn)
                    .Kasten(pos + n * 0.018f, new Vector3(p.bw * 0.2f, 0.1f, 0.04f), 0.035f, RuecklichtAus, default, rot, false);
                var blinkPos = new Vector3(s * p.bw * 0.36f, yLicht - 0.11f, p.HeckZ(yLicht - 0.11f) + 0.005f);
                w.Gruppe(s > 0 ? AutoModell.LichtArt.BlinkerRechts : AutoModell.LichtArt.BlinkerLinks, BlinkerAus, BlinkerAn)
                    .Kasten(blinkPos + n * 0.012f, new Vector3(p.bw * 0.16f, 0.05f, 0.03f), 0.02f, BlinkerAus, default, rot, false);
            }

            float zS = -p.L * 0.5f + 0.09f;
            b.Kasten(new Vector3(0f, p.boden + 0.06f, zS), new Vector3(p.bw + 0.04f, 0.2f, 0.22f), 0.09f, p.chrom ? Chrom : Plastik);
            float yKz = p.boden + p.koerperH * 0.38f;
            if (p.kennzeichenUnten) w.Kennzeichen(new Vector3(0f, p.boden + 0.06f, zS - 0.115f), Vector3.back);
            else w.Kennzeichen(new Vector3(0f, yKz, p.HeckZ(yKz) - 0.012f), Vector3.back);
            // Aufkleber links über der Stoßstange (nur manche Autos, Text pro Auto).
            float yA = p.boden + p.koerperH * 0.42f;
            w.Aufkleber(new Vector3(p.bw * p.aufkleberX, yA, p.HeckZ(yA) - 0.02f), Vector3.back, 0.36f, 0.06f);

            // Auspuff
            b.Zylinder(new Vector3(-p.bw * 0.3f, p.boden + 0.02f, -p.L * 0.5f + 0.06f), Vector3.back, 0.08f, 0.2f, Chrom);
        }

        /// <summary>Spiegel, Türfugen, Türgriffe.</summary>
        static void Seiten(Werkbank w, P p)
        {
            var b = w.b;
            float ch = p.kabH_;
            float vorneUnten = p.kabV - p.schrV * (0.07f / ch) - 0.1f;
            float hintenUnten = p.kabH + p.schrH * (0.07f / ch) + 0.1f;
            float bSaeule = Mathf.Lerp(hintenUnten, vorneUnten, p.viertuerer ? 0.5f : 0.36f);
            float tuerVorne = p.kabV + 0.08f;
            float tuerHinten = p.viertuerer ? hintenUnten - 0.05f : bSaeule - 0.02f;

            foreach (float s in new[] { -1f, 1f })
            {
                // Spiegel: dick und knuffig, auf einem kurzen Arm.
                var fuss = new Vector3(s * p.cw * 0.5f, p.guertel + 0.05f, p.kabV - 0.12f);
                var spiegel = new Vector3(s * (p.cw * 0.5f + 0.16f), p.guertel + 0.13f, p.kabV - 0.14f);
                b.Balken(fuss, spiegel, 0.04f, Plastik, false);
                b.Kasten(spiegel, new Vector3(0.17f, 0.12f, 0.09f), 0.045f, w.lack);
                b.Kasten(spiegel + Vector3.back * 0.045f, new Vector3(0.13f, 0.085f, 0.01f), 0.02f, Chrom, default, null, false);

                // Türfugen
                float yF0 = p.boden + 0.09f, yF1 = p.guertel - 0.03f;
                foreach (float z in p.viertuerer ? new[] { tuerVorne, bSaeule, tuerHinten } : new[] { tuerVorne, tuerHinten })
                {
                    float x = s * (p.SeiteX((yF0 + yF1) * 0.5f) + 0.002f);
                    b.Balken(new Vector3(x, yF0, z), new Vector3(x, yF1, z), 0.014f, Dunkel, false);
                }

                // Türgriffe
                float yG = p.guertel - 0.12f;
                float xG = s * (p.SeiteX(yG) + 0.012f);
                b.Kasten(new Vector3(xG, yG, bSaeule + 0.17f), new Vector3(0.03f, 0.035f, 0.15f), 0.015f, Chrom, default, null, false);
                if (p.viertuerer) b.Kasten(new Vector3(xG, yG, tuerHinten + 0.17f), new Vector3(0.03f, 0.035f, 0.15f), 0.015f, Chrom, default, null, false);

                // Seitenblinker im Kotflügel
                float yB = p.guertel - 0.1f;
                w.Gruppe(s > 0 ? AutoModell.LichtArt.BlinkerRechts : AutoModell.LichtArt.BlinkerLinks, BlinkerAus, BlinkerAn)
                    .Kasten(new Vector3(s * (p.SeiteX(yB) + 0.005f), yB, p.achseV + p.radR + 0.12f), new Vector3(0.03f, 0.04f, 0.09f), 0.015f, BlinkerAus, default, null, false);
            }

            // Antenne hinten auf dem Dach
            float zA = p.kabH + p.schrH + 0.12f;
            b.Balken(new Vector3(0.2f, p.dach - 0.02f, zA), new Vector3(0.2f, p.dach + 0.32f, zA - 0.1f), 0.012f, Dunkel, false);
        }

        static Vector2[] Linse(float r) => new[]
        {
            new Vector2(0f, 0f), new Vector2(r, 0f), new Vector2(r, 0.02f), new Vector2(r * 0.75f, 0.05f), new Vector2(0f, 0.065f)
        };

        // ---------- Räder ----------

        /// <summary>Rad mit runder Reifenschulter, schüsselförmiger Felge, Speichen und Nabenkappe. Außenseite zeigt nach +X.</summary>
        static AutoModell.Rad Rad(float r, float breite, Color felge, Color nabe, int speichen, bool stollen = false)
        {
            string key = $"{r:F3}|{breite:F3}|{ColorUtility.ToHtmlStringRGB(felge)}|{ColorUtility.ToHtmlStringRGB(nabe)}|{speichen}|{stollen}";
            if (_raeder.TryGetValue(key, out var fertig) && fertig.mesh != null) return fertig;

            var b = new Bausatz();
            var achse = Quaternion.FromToRotation(Vector3.up, Vector3.right);
            float h = breite * 0.5f;
            float ri = r * (stollen ? 0.58f : 0.64f);
            float sch = Mathf.Min(0.07f, r * 0.18f);
            b.Teil(MeshKit.Drehteil(new[]
            {
                new Vector2(ri, -h), new Vector2(r - sch, -h), new Vector2(r - sch * 0.3f, -h + sch * 0.3f), new Vector2(r, -h + sch),
                new Vector2(r, h - sch), new Vector2(r - sch * 0.3f, h - sch * 0.3f), new Vector2(r - sch, h), new Vector2(ri, h)
            }, 20), Vector3.zero, achse, Vector3.one, Reifen);

            var felgeMat = WorldMaterials.Lack(felge, 0.6f);
            b.Teil(MeshKit.Drehteil(new[]
            {
                new Vector2(0f, -h * 0.6f), new Vector2(ri + 0.005f, -h * 0.6f), new Vector2(ri + 0.005f, h - 0.03f),
                new Vector2(ri * 0.86f, h - 0.012f), new Vector2(ri * 0.82f, h - 0.04f), new Vector2(ri * 0.4f, h - 0.05f), new Vector2(0f, h - 0.05f)
            }, 18), Vector3.zero, achse, Vector3.one, felgeMat);

            // Speichen (sternförmig) und Nabenkappe
            var nabeMat = WorldMaterials.Lack(nabe, 0.6f);
            for (int i = 0; i < speichen; i++)
            {
                float a = i * Mathf.PI * 2f / speichen;
                var radial = new Vector3(0f, Mathf.Cos(a), Mathf.Sin(a));
                b.Kasten(new Vector3(h - 0.045f, 0f, 0f) + radial * ri * 0.55f, new Vector3(ri * 0.22f, 0.035f, ri * 0.62f), 0.015f, felgeMat, default,
                    Quaternion.LookRotation(radial, Vector3.right), false);
            }
            b.Teil(MeshKit.Drehteil(new[]
            {
                new Vector2(0f, h - 0.06f), new Vector2(ri * 0.32f, h - 0.06f), new Vector2(ri * 0.3f, h - 0.025f), new Vector2(ri * 0.18f, h + 0.002f), new Vector2(0f, h + 0.01f)
            }, 14), Vector3.zero, achse, Vector3.one, nabeMat);

            if (stollen)
            {
                // Traktorstollen: schräge Klötze rundherum.
                int n = 18;
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2f / n;
                    var radial = new Vector3(0f, Mathf.Cos(a), Mathf.Sin(a));
                    var tangente = new Vector3(0f, -Mathf.Sin(a), Mathf.Cos(a));
                    foreach (float seite in new[] { -1f, 1f })
                    {
                        var pos = radial * (r + 0.015f) + Vector3.right * seite * breite * 0.24f + tangente * seite * 0.04f;
                        var rot = Quaternion.LookRotation(Quaternion.AngleAxis(seite * 25f, radial) * tangente, radial);
                        b.Kasten(pos, new Vector3(breite * 0.46f, 0.06f, 0.1f), 0.025f, Reifen, default, rot, false);
                    }
                }
            }

            fertig = new AutoModell.Rad { radius = r };
            fertig.mesh = b.Backen(out fertig.materialien);
            fertig.kontur = b.BackenKontur();
            _raeder[key] = fertig;
            return fertig;
        }

        // ---------- Die Typen ----------

        /// <summary>Kleinwagen: kurz, hoch, rund, Kulleraugen. Der Liebling von Oma und Fahranfänger.</summary>
        static void Kleinwagen(Werkbank w, VehicleData d)
        {
            var p = new P
            {
                L = d.laenge, W = d.breite, boden = 0.24f, guertel = 0.8f, dach = d.hoehe,
                kabV = 0.4f, kabH = -1.62f, schrV = 0.58f, schrH = 0.22f, obenBreite = 0.8f,
                nase = 0.3f, heck = 0.06f, radR = 0.35f, radB = 0.23f,
                achseV = d.laenge * 0.5f - 0.68f, achseH = -d.laenge * 0.5f + 0.62f,
                rundeAugen = true, augenR = 0.13f, viertuerer = false,
                felge = new Color(0.95f, 0.95f, 0.93f), nabe = new Color(0.85f, 0.2f, 0.2f)
            };
            Pkw(w, p);
            // Dachreling mit Dachbox für den Ostseeurlaub.
            float y = p.dach;
            foreach (float s in new[] { -1f, 1f })
                w.b.Balken(new Vector3(s * p.cw * 0.33f, y + 0.02f, p.kabV - p.schrV - 0.05f), new Vector3(s * p.cw * 0.33f, y + 0.02f, p.kabH + p.schrH + 0.05f), 0.035f, Plastik);
            w.b.Kasten(new Vector3(0f, y + 0.14f, (p.kabV - p.schrV + p.kabH + p.schrH) * 0.5f), new Vector3(p.cw * 0.6f, 0.2f, 1.0f), 0.09f,
                WorldMaterials.Lack(new Color(0.25f, 0.27f, 0.3f), 0.4f), new Schraege(0.92f, 0.15f, 0.05f));
        }

        /// <summary>Limousine und Taxi: lange Haube, Chromgrill, Stufenheck.</summary>
        static void Limousine(Werkbank w, VehicleData d, bool taxi)
        {
            var p = new P
            {
                L = d.laenge, W = d.breite, boden = 0.22f, guertel = 0.8f, dach = d.hoehe - 0.02f,
                kabV = 0.62f, kabH = -1.3f, schrV = 0.68f, schrH = 0.52f, obenBreite = 0.84f,
                nase = 0.2f, heck = 0.12f, radR = 0.36f, radB = 0.24f,
                achseV = d.laenge * 0.5f - 0.92f, achseH = -d.laenge * 0.5f + 0.95f,
                chrom = !taxi, felge = taxi ? new Color(0.55f, 0.57f, 0.6f) : new Color(0.86f, 0.87f, 0.9f), nabe = new Color(0.15f, 0.15f, 0.17f)
            };
            Pkw(w, p);
            var b = w.b;

            if (!taxi)
            {
                // Chromleiste an der Gürtellinie und Kühlerfigur (ein Ring, kein echter Stern).
                foreach (float s in new[] { -1f, 1f })
                {
                    float x = s * (p.SeiteX(p.guertel - 0.04f) + 0.005f);
                    b.Balken(new Vector3(x, p.guertel - 0.04f, p.kabV), new Vector3(x, p.guertel - 0.04f, p.kabH), 0.02f, Chrom, false);
                }
                float zF = p.FrontZ(p.guertel) - 0.12f;
                b.Balken(new Vector3(0f, p.guertel - 0.01f, zF), new Vector3(0f, p.guertel + 0.06f, zF), 0.02f, Chrom, false);
                b.Zylinder(new Vector3(0f, p.guertel + 0.11f, zF), Vector3.forward, 0.1f, 0.015f, Chrom, 16, false);
                // Zweiter Auspuff
                b.Zylinder(new Vector3(p.bw * 0.3f, p.boden + 0.02f, -p.L * 0.5f + 0.06f), Vector3.back, 0.08f, 0.2f, Chrom);
                return;
            }

            // Taxi: leuchtendes Dachschild und Schriftzug an den Vordertüren.
            float zDach = (p.kabV - p.schrV + p.kabH + p.schrH) * 0.5f;
            var schild = new Vector3(0f, p.dach + 0.13f, zDach);
            b.Kasten(new Vector3(0f, p.dach + 0.015f, zDach), new Vector3(0.5f, 0.05f, 0.22f), 0.02f, Plastik);
            w.Gruppe(AutoModell.LichtArt.Dauerlicht, WorldMaterials.Lack(new Color(1f, 0.85f, 0.2f), 0.4f),
                    WorldMaterials.Glow(new Color(1f, 0.86f, 0.25f), new Color(2.4f, 1.9f, 0.4f), alwaysOn: true))
                .Kasten(schild, new Vector3(0.66f, 0.2f, 0.3f), 0.06f, null, new Schraege(0.86f));
            w.Schrift("TAXI", schild + Vector3.forward * 0.15f, Vector3.forward, 0.46f, 0.12f, new Color(0.08f, 0.08f, 0.08f), false);
            w.Schrift("TAXI", schild + Vector3.back * 0.15f, Vector3.back, 0.46f, 0.12f, new Color(0.08f, 0.08f, 0.08f), false);
            float yT = p.boden + p.koerperH * 0.5f;
            w.SchriftBeideSeiten("TAXI-RUF 08/15", p.SeiteX(yT), yT, p.kabV - 0.55f, 0.9f, 0.13f, new Color(0.1f, 0.1f, 0.12f));
        }

        /// <summary>SUV: hoch, breit, schwarze Plastik-Radläufe, Dachreling, Ersatzrad hinten, Rammbügel.</summary>
        static void Suv(Werkbank w, VehicleData d)
        {
            var p = new P
            {
                L = d.laenge, W = d.breite, boden = 0.4f, guertel = 1.08f, dach = d.hoehe - 0.06f,
                kabV = 0.78f, kabH = -1.98f, schrV = 0.52f, schrH = 0.14f, obenBreite = 0.88f,
                nase = 0.14f, heck = 0.05f, radR = 0.44f, radB = 0.3f,
                achseV = d.laenge * 0.5f - 0.95f, achseH = -d.laenge * 0.5f + 0.95f,
                radlauf = Plastik, kennzeichenUnten = true, aufkleberX = 0.35f, felge = new Color(0.35f, 0.36f, 0.4f), nabe = new Color(0.8f, 0.8f, 0.82f)
            };
            Pkw(w, p);
            var b = w.b;

            // Dachreling auf Füßen
            float z0 = p.kabV - p.schrV - 0.05f, z1 = p.kabH + p.schrH + 0.05f;
            foreach (float s in new[] { -1f, 1f })
            {
                float x = s * p.cw * p.obenBreite * 0.44f;
                b.Balken(new Vector3(x, p.dach + 0.07f, z0), new Vector3(x, p.dach + 0.07f, z1), 0.04f, Chrom);
                foreach (float z in new[] { z0 + 0.05f, z1 - 0.05f })
                    b.Kasten(new Vector3(x, p.dach + 0.03f, z), new Vector3(0.05f, 0.07f, 0.1f), 0.02f, Plastik, default, null, false);
            }

            // Trittbretter
            foreach (float s in new[] { -1f, 1f })
                b.Kasten(new Vector3(s * (p.bw * 0.5f + 0.02f), p.boden - 0.04f, (p.achseV + p.achseH) * 0.5f),
                    new Vector3(0.16f, 0.06f, p.achseV - p.achseH - 2f * p.radR - 0.2f), 0.03f, Plastik);

            // Ersatzrad an der Heckklappe
            var rad = Rad(p.radR * 0.92f, p.radB, p.felge, p.nabe, 5);
            // Hoch genug, dass Kennzeichen (unten) und Aufkleber (seitlich) frei bleiben.
            float yE = p.boden + p.koerperH * 0.88f;
            b.Teil(rad.mesh != null ? MeshKit.Drehteil(new[] { new Vector2(0f, -0.13f), new Vector2(rad.radius - 0.06f, -0.13f), new Vector2(rad.radius, -0.07f),
                new Vector2(rad.radius, 0.07f), new Vector2(rad.radius - 0.06f, 0.13f), new Vector2(rad.radius * 0.6f, 0.13f), new Vector2(rad.radius * 0.6f, 0.09f), new Vector2(0f, 0.09f) }, 20) : null,
                new Vector3(0f, yE, p.HeckZ(yE) - 0.14f), Quaternion.FromToRotation(Vector3.up, Vector3.back), Vector3.one, Reifen);
            b.Zylinder(new Vector3(0f, yE, p.HeckZ(yE) - 0.255f), Vector3.back, rad.radius * 1.05f, 0.02f, WorldMaterials.Lack(p.felge, 0.6f), 18, false);

            // Rammbügel vorne
            float zR = p.L * 0.5f + 0.06f;
            foreach (float s in new[] { -1f, 1f })
                b.Balken(new Vector3(s * p.bw * 0.28f, p.boden - 0.02f, zR), new Vector3(s * p.bw * 0.28f, p.boden + 0.48f, zR - 0.06f), 0.06f, Chrom);
            b.Balken(new Vector3(-p.bw * 0.28f, p.boden + 0.46f, zR - 0.06f), new Vector3(p.bw * 0.28f, p.boden + 0.46f, zR - 0.06f), 0.06f, Chrom);
            b.Balken(new Vector3(-p.bw * 0.28f, p.boden + 0.2f, zR - 0.02f), new Vector3(p.bw * 0.28f, p.boden + 0.2f, zR - 0.02f), 0.05f, Chrom);
        }

        static void Pickup(Werkbank w, VehicleData d)
        {
            var p = new P
            {
                L = d.laenge, W = d.breite, boden = .38f, guertel = 1.03f, dach = d.hoehe - .08f,
                kabV = .98f, kabH = -.57f, schrV = .49f, schrH = .12f, obenBreite = .90f,
                nase = .12f, heck = .04f, radR = .42f, radB = .28f,
                achseV = d.laenge * .5f - .92f, achseH = -d.laenge * .5f + .98f,
                radlauf = Plastik, kennzeichenUnten = true
            };
            Pkw(w, p);

            float bedFront = p.kabH - .04f;
            float bedRear = p.HeckZ(p.guertel) + .09f;
            float bedLength = bedFront - bedRear;
            float bedCenter = (bedFront + bedRear) * .5f;
            float bedY = p.guertel + .02f;
            float bedWidth = p.bw * .9f;
            w.b.Kasten(new Vector3(0f, bedY, bedCenter), new Vector3(bedWidth, .045f, bedLength), .015f, Plastik);
            foreach (float side in new[] { -1f, 1f })
                w.b.Kasten(new Vector3(side * (bedWidth * .5f + .045f), bedY + .15f, bedCenter),
                    new Vector3(.13f, .34f, bedLength), .045f, w.lack);
            w.b.Kasten(new Vector3(0f, bedY + .15f, bedRear),
                new Vector3(bedWidth + .17f, .34f, .13f), .04f, w.lack);
            w.b.Kasten(new Vector3(0f, bedY + .21f, bedRear - .07f),
                new Vector3(.24f, .055f, .045f), .018f, Plastik);
            for (float x = -.60f; x <= .61f; x += .20f)
                w.b.Kasten(new Vector3(x, bedY + .028f, bedCenter), new Vector3(.042f, .016f, bedLength - .22f),
                    .005f, Dunkel, default, null, false);
        }

        static P KombiForm(VehicleData d) => new P
        {
            L = d.laenge, W = d.breite, boden = 0.24f, guertel = 0.82f, dach = d.hoehe - 0.12f,
            kabV = 0.6f, kabH = -1.95f, schrV = 0.66f, schrH = 0.14f, obenBreite = 0.85f,
            nase = 0.2f, heck = 0.06f, radR = 0.36f, radB = 0.24f,
            achseV = d.laenge * 0.5f - 0.9f, achseH = -d.laenge * 0.5f + 0.92f,
            felge = new Color(0.6f, 0.62f, 0.66f), nabe = new Color(0.12f, 0.2f, 0.5f)
        };

        /// <summary>Streifenwagen mit blauem Band, Lichtbalken und POLIZEI-Schriftzug.</summary>
        static void Polizei(Werkbank w, VehicleData d)
        {
            var p = KombiForm(d);
            Pkw(w, p);
            var b = w.b;
            var blau = WorldMaterials.Lack(new Color(0.1f, 0.26f, 0.66f), 0.5f);

            // Blaues Band an den Seiten mit POLIZEI
            float yBand = p.boden + 0.3f;
            float x = p.SeiteX(yBand) + 0.004f;
            float bandL = p.achseV - p.achseH - 2f * p.radR - 0.35f;
            float zBand = (p.achseV + p.achseH) * 0.5f;
            foreach (float s in new[] { -1f, 1f })
                b.Kasten(new Vector3(s * x, yBand, zBand), new Vector3(0.02f, 0.24f, bandL), 0.01f, blau, default, null, false);
            w.SchriftBeideSeiten("POLIZEI", x + 0.01f, yBand, zBand, bandL * 0.8f, 0.17f, Color.white, false);
            // Blaue Haube vorne
            b.Kasten(new Vector3(0f, p.guertel - 0.005f, (p.kabV + p.FrontZ(p.guertel)) * 0.5f), new Vector3(p.bw * 0.6f, 0.02f, p.FrontZ(p.guertel) - p.kabV - 0.3f), 0.01f, blau, default, null, false);
            float yH = p.boden + p.koerperH * 0.6f;
            w.Schrift("POLIZEI", new Vector3(0f, yH + 0.12f, p.HeckZ(yH + 0.12f) - 0.01f), Vector3.back, 0.6f, 0.09f, new Color(0.1f, 0.26f, 0.66f), false);

            // Lichtbalken: Sockel, zwei blaue Hauben im Wechsel.
            float zL = p.kabV - p.schrV - 0.25f;
            b.Kasten(new Vector3(0f, p.dach + 0.03f, zL), new Vector3(1.05f, 0.07f, 0.28f), 0.03f, Plastik);
            foreach (float s in new[] { -1f, 1f })
                w.Gruppe(s < 0 ? AutoModell.LichtArt.BlaulichtA : AutoModell.LichtArt.BlaulichtB, BlauAus, BlauAn)
                    .Kasten(new Vector3(s * 0.28f, p.dach + 0.11f, zL), new Vector3(0.42f, 0.11f, 0.24f), 0.05f, null);
            b.Kasten(new Vector3(0f, p.dach + 0.1f, zL), new Vector3(0.12f, 0.09f, 0.22f), 0.03f, Weiss);
            // Frontblitzer im Grill
            float yG = p.boden + p.koerperH * 0.36f;
            foreach (float s in new[] { -1f, 1f })
                w.Gruppe(s < 0 ? AutoModell.LichtArt.BlaulichtB : AutoModell.LichtArt.BlaulichtA, BlauAus, BlauAn)
                    .Kasten(new Vector3(s * p.bw * 0.15f, yG, p.FrontZ(yG) + 0.04f), new Vector3(0.12f, 0.05f, 0.04f), 0.02f, null);
        }

        /// <summary>Mr. Geils Fjord Mastang: lange Haube, Fastback, Rennstreifen, Lufthutze, Heckspoiler, dicke Hinterreifen.</summary>
        static void Mastang(Werkbank w, VehicleData d)
        {
            var p = new P
            {
                L = d.laenge, W = d.breite, boden = 0.2f, guertel = 0.78f, dach = d.hoehe - 0.04f,
                kabV = 0.02f, kabH = -1.52f, schrV = 0.58f, schrH = 0.88f, obenBreite = 0.8f,
                nase = 0.12f, heck = 0.1f, radR = 0.37f, radB = 0.26f, radRHinten = 0.39f, radBHinten = 0.32f,
                achseV = d.laenge * 0.5f - 0.88f, achseH = -d.laenge * 0.5f + 0.9f,
                chrom = true, viertuerer = false, rundeAugen = true, augenR = 0.1f,
                felge = new Color(0.88f, 0.88f, 0.9f), nabe = new Color(0.1f, 0.1f, 0.12f)
            };
            Pkw(w, p);
            var b = w.b;

            // Rennstreifen über Haube, Dach und Kofferraum
            foreach (float x in new[] { -0.16f, 0.16f })
            {
                float zHaubeV = p.FrontZ(p.guertel) - 0.18f;
                b.Kasten(new Vector3(x, p.guertel + 0.004f, (p.kabV + zHaubeV) * 0.5f), new Vector3(0.15f, 0.012f, zHaubeV - p.kabV), 0.005f, Weiss, default, null, false);
                float zDV = p.kabV - p.schrV - 0.05f, zDH = p.kabH + p.schrH + 0.05f;
                b.Kasten(new Vector3(x * p.obenBreite, p.dach + 0.004f, (zDV + zDH) * 0.5f), new Vector3(0.13f, 0.012f, zDV - zDH), 0.005f, Weiss, default, null, false);
                float zK = p.HeckZ(p.guertel) + 0.14f;
                b.Kasten(new Vector3(x, p.guertel + 0.004f, (p.kabH + zK) * 0.5f), new Vector3(0.15f, 0.012f, p.kabH - zK), 0.005f, Weiss, default, null, false);
            }

            // Lufthutze
            float zH = p.FrontZ(p.guertel) * 0.5f;
            b.Kasten(new Vector3(0f, p.guertel + 0.06f, zH), new Vector3(0.5f, 0.13f, 0.62f), 0.06f, w.lack, new Schraege(0.8f, 0.12f, 0f));
            b.Kasten(new Vector3(0f, p.guertel + 0.06f, zH + 0.3f), new Vector3(0.36f, 0.06f, 0.03f), 0.015f, Dunkel, default, null, false);

            // Heckspoiler
            float zS = p.HeckZ(p.guertel) + 0.16f;
            foreach (float s in new[] { -1f, 1f })
                b.Balken(new Vector3(s * p.bw * 0.34f, p.guertel - 0.02f, zS + 0.02f), new Vector3(s * p.bw * 0.34f, p.guertel + 0.13f, zS - 0.04f), 0.05f, Dunkel);
            b.Kasten(new Vector3(0f, p.guertel + 0.15f, zS - 0.05f), new Vector3(p.bw * 0.86f, 0.04f, 0.24f), 0.02f, w.lack);

            // Zweiter Auspuff (Doppelrohr)
            b.Zylinder(new Vector3(p.bw * 0.3f, p.boden + 0.02f, -p.L * 0.5f + 0.06f), Vector3.back, 0.09f, 0.22f, Chrom);
            // Seitenschweller in Weiß
            foreach (float s in new[] { -1f, 1f })
                b.Kasten(new Vector3(s * (p.SeiteX(p.boden + 0.08f) + 0.004f), p.boden + 0.08f, (p.achseV + p.achseH) * 0.5f),
                    new Vector3(0.02f, 0.06f, p.achseV - p.achseH - 2f * p.radR - 0.3f), 0.01f, Weiss, default, null, false);
        }

        /// <summary>Lieferwagen vom Päckchen-Blitz. Klassischer Kastenwagen mit Schiebetür.</summary>
        static void Lieferwagen(Werkbank w, VehicleData d)
        {
            var b = w.b;
            float L = d.laenge, W = d.breite;
            var p = new P
            {
                L = L, W = W, boden = 0.32f, guertel = 1.05f, dach = d.hoehe - 0.05f,
                kabV = L * 0.5f - 0.9f, kabH = -L * 0.5f + 0.08f, schrV = 0.62f, schrH = 0f, obenBreite = 0.95f,
                nase = 0.28f, heck = 0.02f, radR = 0.38f, radB = 0.25f,
                achseV = L * 0.5f - 0.82f, achseH = -L * 0.5f + 1.05f,
                rundeAugen = true, augenR = 0.12f,
                felge = new Color(0.9f, 0.9f, 0.9f), nabe = new Color(0.3f, 0.3f, 0.33f)
            };

            // Unterbau, darüber der große Kasten
            b.Kasten(new Vector3(0f, (p.boden + p.guertel) * 0.5f, 0f), new Vector3(p.bw, p.koerperH, p.bl), 0.2f, w.lack, new Schraege(0.97f, p.nase, p.heck));
            float ch = p.kabH_;
            float laenge = p.kabV - p.kabH;
            var mitte = new Vector3(0f, (p.guertel + p.dach) * 0.5f - 0.03f, (p.kabV + p.kabH) * 0.5f);
            float bwOben = p.bw - 0.02f;
            b.Kasten(mitte, new Vector3(bwOben, ch + 0.06f, laenge), 0.16f, w.lack, new Schraege(p.obenBreite, p.schrV, 0f));

            // Scheiben nur vorne: Windschutzscheibe und Fahrerfenster.
            var pv = new P { L = L, W = W, boden = p.boden, guertel = p.guertel, dach = p.dach, kabV = p.kabV, kabH = p.kabH, schrV = p.schrV, schrH = 0f, obenBreite = p.obenBreite };
            Scheibe(b, pv, ch, p.schrV, true);
            float y0 = p.guertel + 0.08f, y1 = p.guertel + ch * 0.62f;
            float vorneUnten = p.kabV - p.schrV * (0.08f / ch) - 0.1f;
            foreach (float s in new[] { -1f, 1f })
                Seitenfenster(b, pv, s, y0, y1, vorneUnten - 0.75f, vorneUnten, p.schrV * (y1 - y0) / ch, 0f);

            foreach (float s in new[] { -1f, 1f })
            {
                RadMitHaus(w, p, Rad(p.radR, p.radB, p.felge, p.nabe, 6), s, p.achseV, true);
                RadMitHaus(w, p, Rad(p.radR, p.radB, p.felge, p.nabe, 6), s, p.achseH, false);
            }
            Front(w, p);

            // Heck: zwei Flügeltüren, hohe Rückleuchten
            float zHeck = p.kabH - 0.005f;
            b.Balken(new Vector3(0f, p.boden + 0.1f, zHeck), new Vector3(0f, p.dach - 0.1f, zHeck), 0.015f, Dunkel, false);
            foreach (float s in new[] { -1f, 1f })
            {
                b.Kasten(new Vector3(s * 0.12f, p.guertel + 0.1f, zHeck - 0.01f), new Vector3(0.05f, 0.14f, 0.03f), 0.012f, Chrom, default, null, false);
                var pos = new Vector3(s * (p.bw * 0.5f - 0.1f), p.guertel + 0.05f, zHeck - 0.005f);
                b.Kasten(pos, new Vector3(0.16f, 0.46f, 0.05f), 0.04f, Plastik);
                w.Gruppe(AutoModell.LichtArt.Bremslicht, RuecklichtAus, RuecklichtAn)
                    .Kasten(pos + new Vector3(0f, 0.08f, -0.02f), new Vector3(0.12f, 0.18f, 0.03f), 0.03f, null, default, null, false);
                w.Gruppe(s > 0 ? AutoModell.LichtArt.BlinkerRechts : AutoModell.LichtArt.BlinkerLinks, BlinkerAus, BlinkerAn)
                    .Kasten(pos + new Vector3(0f, -0.13f, -0.02f), new Vector3(0.12f, 0.1f, 0.03f), 0.03f, null, default, null, false);
            }
            b.Kasten(new Vector3(0f, p.boden + 0.06f, -L * 0.5f + 0.09f), new Vector3(p.bw + 0.04f, 0.2f, 0.22f), 0.09f, Plastik);
            w.Kennzeichen(new Vector3(0f, p.boden + 0.3f, zHeck - 0.015f), Vector3.back);
            w.Aufkleber(new Vector3(-p.bw * 0.22f, p.dach - 0.3f, zHeck - 0.02f), Vector3.back, 0.5f, 0.08f);
            b.Zylinder(new Vector3(-p.bw * 0.3f, p.boden + 0.02f, -L * 0.5f + 0.06f), Vector3.back, 0.08f, 0.2f, Chrom);

            // Seiten: oranger Streifen, Schiebetür-Fuge, Schriftzug
            var orange = WorldMaterials.Lack(new Color(0.96f, 0.55f, 0.12f), 0.5f);
            float xS = bwOben * 0.5f * Mathf.Lerp(1f, p.obenBreite, 0.25f) + 0.004f;
            float zLade = (vorneUnten - 0.8f + p.kabH) * 0.5f;
            float ladeL = vorneUnten - 0.8f - p.kabH - 0.1f;
            foreach (float s in new[] { -1f, 1f })
            {
                b.Kasten(new Vector3(s * xS, p.guertel + 0.24f, zLade), new Vector3(0.02f, 0.12f, ladeL), 0.01f, orange, default, null, false);
                float xF = s * (p.SeiteX(p.guertel - 0.2f) + 0.003f);
                float zTuer = vorneUnten - 0.85f;
                b.Balken(new Vector3(xF, p.boden + 0.1f, zTuer), new Vector3(s * (xS - 0.003f), p.dach - 0.12f, zTuer), 0.014f, Dunkel, false);
                b.Balken(new Vector3(xF, p.boden + 0.1f, zTuer - 1.05f), new Vector3(s * (xS - 0.003f), p.dach - 0.12f, zTuer - 1.05f), 0.014f, Dunkel, false);
                b.Kasten(new Vector3(xF + s * 0.01f, p.guertel - 0.1f, zTuer - 0.2f), new Vector3(0.03f, 0.035f, 0.15f), 0.015f, Chrom, default, null, false);
                // Spiegel: groß, Transporter eben.
                var fuss = new Vector3(s * bwOben * 0.5f, p.guertel + 0.08f, p.kabV - 0.15f);
                var sp = new Vector3(s * (bwOben * 0.5f + 0.2f), p.guertel + 0.2f, p.kabV - 0.18f);
                b.Balken(fuss, sp, 0.04f, Plastik, false);
                b.Kasten(sp, new Vector3(0.16f, 0.24f, 0.09f), 0.045f, Plastik);
            }
            var dunkelblau = new Color(0.12f, 0.16f, 0.42f);
            w.SchriftBeideSeiten("PÄCKCHEN-BLITZ", xS, p.guertel + 0.68f, zLade, ladeL * 0.85f, 0.32f, dunkelblau);
            w.SchriftBeideSeiten("Leider nicht angetroffen.", xS, p.guertel + 0.42f, zLade, ladeL * 0.7f, 0.12f, dunkelblau);

            // Dachlüfter
            b.Kasten(new Vector3(0f, p.dach + 0.03f, -0.6f), new Vector3(0.5f, 0.08f, 0.5f), 0.04f, Weiss);
        }

        /// <summary>LKW: Frontlenker-Kabine mit Dachspoiler, Koffer der Spedition Bummel &amp; Söhne, drei Achsen.</summary>
        static void Lkw(Werkbank w, VehicleData d)
        {
            var b = w.b;
            float L = d.laenge, W = d.breite, H = d.hoehe;
            float bw = W - 0.1f;
            float radR = 0.52f, radB = 0.34f;
            var rad = Rad(radR, radB, new Color(0.85f, 0.86f, 0.88f), new Color(0.3f, 0.3f, 0.33f), 8);

            float kabV = L * 0.5f - 0.05f, kabHz = L * 0.5f - 2.15f;
            float kabUnten = 0.75f, kabOben = 3.05f;
            float kabMitteZ = (kabV + kabHz) * 0.5f;

            // Rahmen
            b.Kasten(new Vector3(0f, 0.72f, -0.2f), new Vector3(W * 0.55f, 0.28f, L - 0.6f), 0.06f, Dunkel);

            // Kabine
            b.Kasten(new Vector3(0f, (kabUnten + kabOben) * 0.5f, kabMitteZ), new Vector3(bw, kabOben - kabUnten, kabV - kabHz), 0.22f, w.lack, new Schraege(0.96f, 0.14f, 0f));
            float ch = kabOben - kabUnten;
            // Windschutzscheibe: großes Panorama
            var nF = new Vector3(0f, 0.14f, ch).normalized;
            float yW = kabUnten + ch * 0.72f;
            float zW = kabV - 0.14f * (yW - kabUnten) / ch;
            b.Kasten(new Vector3(0f, yW, zW) + nF * 0.01f, new Vector3(bw * 0.86f, ch * 0.38f, 0.03f), 0.07f, Glas, default, Quaternion.LookRotation(nF, Vector3.up));
            b.Balken(new Vector3(0f, yW - ch * 0.19f, zW + 0.03f), new Vector3(0f, yW + ch * 0.19f, zW + 0.002f), 0.03f, w.lack, false);
            // Sonnenblende
            b.Kasten(new Vector3(0f, kabOben - 0.06f, kabV - 0.06f), new Vector3(bw * 0.92f, 0.06f, 0.28f), 0.025f, w.lack);
            // Seitenfenster
            foreach (float s in new[] { -1f, 1f })
            {
                float x = s * (bw * 0.5f * Mathf.Lerp(1f, 0.96f, 0.7f) + 0.006f);
                b.Kasten(new Vector3(x, kabUnten + ch * 0.7f, kabV - 0.75f), new Vector3(0.03f, ch * 0.34f, 1.0f), 0.06f, Glas, new Schraege(1f, 0.08f, 0f));
                // Tür, Griff, Trittstufen
                float xT = s * (bw * 0.5f + 0.003f);
                b.Balken(new Vector3(xT, kabUnten + 0.15f, kabHz + 0.2f), new Vector3(xT, kabOben - 0.25f, kabHz + 0.2f), 0.016f, Dunkel, false);
                b.Kasten(new Vector3(xT + s * 0.01f, kabUnten + ch * 0.48f, kabHz + 0.42f), new Vector3(0.03f, 0.04f, 0.2f), 0.015f, Chrom, default, null, false);
                b.Kasten(new Vector3(s * (bw * 0.5f - 0.1f), 0.5f, kabV - 0.6f), new Vector3(0.24f, 0.05f, 0.5f), 0.02f, Chrom);
                b.Kasten(new Vector3(s * (bw * 0.5f - 0.1f), 0.25f, kabV - 0.6f), new Vector3(0.24f, 0.05f, 0.5f), 0.02f, Chrom);
                // Große Spiegel an Bügeln
                var fuss = new Vector3(s * bw * 0.5f, kabUnten + ch * 0.62f, kabV - 0.3f);
                var sp = new Vector3(s * (bw * 0.5f + 0.32f), kabUnten + ch * 0.62f, kabV - 0.15f);
                b.Balken(fuss, sp, 0.04f, Plastik, false);
                b.Kasten(sp + Vector3.down * 0.05f, new Vector3(0.12f, 0.42f, 0.1f), 0.045f, Plastik);
                // Hupen auf dem Dach
                b.Zylinder(new Vector3(s * 0.35f, kabOben + 0.05f, kabMitteZ + 0.2f), Vector3.forward, 0.08f, 0.5f, Chrom);
            }
            // Dachspoiler
            b.Kasten(new Vector3(0f, kabOben + 0.24f, kabMitteZ - 0.15f), new Vector3(bw * 0.92f, 0.5f, 1.7f), 0.16f, w.lack, new Schraege(0.95f, 0.95f, 0f));
            // Grill mit Chromstreben, Scheinwerfer in der Stoßstange
            var rotF = Quaternion.LookRotation(nF, Vector3.up);
            float yG = kabUnten + 0.55f;
            float zG = kabV - 0.14f * (yG - kabUnten) / ch + 0.01f;
            b.Kasten(new Vector3(0f, yG, zG), new Vector3(bw * 0.7f, 0.75f, 0.05f), 0.06f, Dunkel, default, rotF);
            for (int i = 0; i < 4; i++)
                b.Kasten(new Vector3(0f, yG - 0.27f + i * 0.18f, zG + 0.03f), new Vector3(bw * 0.66f, 0.04f, 0.03f), 0.015f, Chrom, default, rotF, false);
            w.Schrift("BUMMEL", new Vector3(0f, kabUnten + ch * 0.48f, kabV - 0.14f * 0.48f + 0.01f), nF, 0.9f, 0.18f, Color.white, false);
            float zBumper = L * 0.5f + 0.05f;
            b.Kasten(new Vector3(0f, 0.55f, zBumper - 0.15f), new Vector3(bw + 0.02f, 0.36f, 0.32f), 0.1f, Plastik);
            foreach (float s in new[] { -1f, 1f })
            {
                b.Kasten(new Vector3(s * bw * 0.36f, 0.58f, zBumper + 0.01f), new Vector3(0.36f, 0.16f, 0.04f), 0.05f, Scheinwerfer, default, null, false);
                w.Gruppe(s > 0 ? AutoModell.LichtArt.BlinkerRechts : AutoModell.LichtArt.BlinkerLinks, BlinkerAus, BlinkerAn)
                    .Kasten(new Vector3(s * bw * 0.47f, 0.58f, zBumper), new Vector3(0.1f, 0.12f, 0.04f), 0.03f, null, default, null, false);
            }
            w.Kennzeichen(new Vector3(0f, 0.42f, zBumper + 0.02f), Vector3.forward);

            // Koffer
            float kofferV = kabHz - 0.15f, kofferH = -L * 0.5f + 0.02f;
            float kofferUnten = 1.15f;
            var weiss = WorldMaterials.Lack(new Color(0.94f, 0.94f, 0.92f), 0.35f);
            b.Kasten(new Vector3(0f, (kofferUnten + H) * 0.5f, (kofferV + kofferH) * 0.5f), new Vector3(W - 0.04f, H - kofferUnten, kofferV - kofferH), 0.1f, weiss);
            float kofferL = kofferV - kofferH;
            float xK = (W - 0.04f) * 0.5f + 0.004f;
            float zK = (kofferV + kofferH) * 0.5f;
            foreach (float s in new[] { -1f, 1f })
            {
                b.Kasten(new Vector3(s * xK, kofferUnten + 0.35f, zK), new Vector3(0.02f, 0.22f, kofferL - 0.3f), 0.01f, w.lack, default, null, false);
                // Seitenschutz unten
                b.Kasten(new Vector3(s * (W * 0.5f - 0.08f), 0.85f, zK + 0.3f), new Vector3(0.05f, 0.22f, 2.4f), 0.02f, Plastik);
            }
            var textFarbe = Color.Lerp(w.lackFarbe, Color.black, 0.35f);
            w.SchriftBeideSeiten("SPEDITION BUMMEL & SÖHNE", xK, kofferUnten + 1.45f, zK, kofferL * 0.8f, 0.55f, textFarbe);
            w.SchriftBeideSeiten("Pünktlich wie die Bahn.", xK, kofferUnten + 0.85f, zK, kofferL * 0.55f, 0.28f, textFarbe);
            // Hecktüren
            float zHeck = kofferH - 0.005f;
            b.Balken(new Vector3(0f, kofferUnten + 0.1f, zHeck), new Vector3(0f, H - 0.1f, zHeck), 0.02f, Dunkel, false);
            foreach (float s in new[] { -0.35f, 0.35f })
                b.Balken(new Vector3(s, kofferUnten + 0.15f, zHeck - 0.03f), new Vector3(s, H - 0.15f, zHeck - 0.03f), 0.04f, Chrom, false);
            w.Aufkleber(new Vector3(0.7f, kofferUnten + 0.5f, zHeck - 0.01f), Vector3.back, 0.7f, 0.12f);
            w.Schrift("Wie fahre ich? 0800-BUMMEL", new Vector3(-0.55f, H - 0.4f, zHeck - 0.01f), Vector3.back, 1.0f, 0.12f, textFarbe);
            // Unterfahrschutz mit Rückleuchten und Kennzeichen
            b.Kasten(new Vector3(0f, 0.62f, kofferH + 0.1f), new Vector3(W - 0.2f, 0.14f, 0.12f), 0.04f, Plastik);
            foreach (float s in new[] { -1f, 1f })
            {
                w.Gruppe(AutoModell.LichtArt.Bremslicht, RuecklichtAus, RuecklichtAn)
                    .Kasten(new Vector3(s * (W * 0.5f - 0.3f), 0.85f, kofferH - 0.02f), new Vector3(0.3f, 0.14f, 0.05f), 0.04f, null, default, null, false);
                w.Gruppe(s > 0 ? AutoModell.LichtArt.BlinkerRechts : AutoModell.LichtArt.BlinkerLinks, BlinkerAus, BlinkerAn)
                    .Kasten(new Vector3(s * (W * 0.5f - 0.55f), 0.85f, kofferH - 0.02f), new Vector3(0.14f, 0.14f, 0.05f), 0.04f, null, default, null, false);
            }
            w.Kennzeichen(new Vector3(0f, 0.88f, kofferH - 0.02f), Vector3.back, 1.35f);

            // Achsen: eine vorne, zwei hinten. Kotflügel und Schmutzfänger.
            float zV = L * 0.5f - 1.25f;
            float[] hinten = { -L * 0.5f + 1.5f, -L * 0.5f + 2.65f };
            float xR = W * 0.5f - 0.02f - radB * 0.5f;
            foreach (float s in new[] { -1f, 1f })
            {
                w.Rad(rad, s * xR, zV, true);
                b.Radlauf(new Vector3(s * xR, radR, zV), radR + 0.06f, radR + 0.12f, radB + 0.08f, Plastik);
                foreach (float z in hinten) w.Rad(rad, s * xR, z, false);
                b.Kasten(new Vector3(s * xR, radR + 0.62f, (hinten[0] + hinten[1]) * 0.5f), new Vector3(radB + 0.1f, 0.05f, 2.4f), 0.02f, Plastik);
                b.Kasten(new Vector3(s * xR, 0.45f, hinten[0] - radR - 0.15f), new Vector3(radB + 0.08f, 0.55f, 0.03f), 0.01f, Dunkel);
            }
            // Dieseltank und Werkzeugkasten
            float zTank = (zV + hinten[1]) * 0.5f + 0.1f;
            b.Zylinder(new Vector3(W * 0.5f - 0.32f, 0.72f, zTank), Vector3.forward, 0.55f, 1.3f, Chrom, 18);
            b.Kasten(new Vector3(-(W * 0.5f - 0.32f), 0.72f, zTank), new Vector3(0.5f, 0.45f, 1.0f), 0.05f, Plastik);
        }

        /// <summary>Traktor: riesige Hinterräder mit Stollen, Motorhaube, Glaskabine mit Rundumleuchte, Auspuff nach oben.</summary>
        static void Traktor(Werkbank w, VehicleData d)
        {
            var b = w.b;
            float L = d.laenge, W = d.breite, H = d.hoehe;
            var felge = new Color(0.95f, 0.78f, 0.25f);
            var gross = Rad(0.82f, 0.5f, felge, felge, 0, true);
            var klein = Rad(0.46f, 0.3f, felge, felge, 0, true);
            float zHinten = -L * 0.5f + 1.25f, zVorne = L * 0.5f - 0.72f;
            float xG = W * 0.5f - 0.02f - 0.25f;
            float xK = W * 0.5f - 0.25f - 0.15f;

            // Rahmen und Motorhaube
            b.Kasten(new Vector3(0f, 0.72f, 0.3f), new Vector3(0.62f, 0.4f, L - 1.0f), 0.1f, Dunkel);
            float haubeV = L * 0.5f - 0.15f, haubeH = -0.2f;
            b.Kasten(new Vector3(0f, 1.18f, (haubeV + haubeH) * 0.5f), new Vector3(0.84f, 0.72f, haubeV - haubeH), 0.18f, w.lack, new Schraege(0.86f, 0.12f, 0f));
            // Grill vorne, Frontgewichte, Scheinwerfer
            var rotF = Quaternion.LookRotation(Vector3.forward);
            b.Kasten(new Vector3(0f, 1.15f, haubeV + 0.005f), new Vector3(0.56f, 0.48f, 0.04f), 0.05f, Dunkel, default, rotF);
            for (int i = 0; i < 4; i++)
                b.Kasten(new Vector3(0f, 0.97f + i * 0.12f, haubeV + 0.03f), new Vector3(0.5f, 0.03f, 0.02f), 0.01f, Chrom, default, null, false);
            for (int i = 0; i < 3; i++)
                b.Kasten(new Vector3(0f, 0.6f + i * 0.0f, L * 0.5f - 0.05f - i * 0.0f) + Vector3.up * i * 0.14f, new Vector3(0.9f, 0.12f, 0.12f), 0.04f, WorldMaterials.Get(new Color(0.3f, 0.3f, 0.32f)));
            foreach (float s in new[] { -1f, 1f })
            {
                var lp = new Vector3(s * 0.3f, 1.42f, haubeV - 0.02f);
                b.Zylinder(lp, Vector3.forward, 0.22f, 0.06f, Chrom);
                b.Dreh(Linse(0.085f), lp + Vector3.forward * 0.03f, Vector3.forward, Scheinwerfer);
            }

            // Kabine: Rahmen in Lackfarbe, große Scheiben, weißes Dach
            float k0 = -L * 0.5f + 0.55f, k1 = -0.15f;
            float yU = 1.3f, yO = H - 0.2f;
            float kb = 1.3f;
            b.Kasten(new Vector3(0f, (yU + yO) * 0.5f, (k0 + k1) * 0.5f), new Vector3(kb - 0.06f, yO - yU, k1 - k0 - 0.06f), 0.06f, GlasHell);
            foreach (float sx in new[] { -1f, 1f })
                foreach (float z in new[] { k0, k1 })
                    b.Balken(new Vector3(sx * kb * 0.5f, yU, z), new Vector3(sx * kb * 0.5f, yO, z), 0.08f, w.lack);
            b.Kasten(new Vector3(0f, yU + 0.05f, (k0 + k1) * 0.5f), new Vector3(kb + 0.04f, 0.14f, k1 - k0 + 0.04f), 0.05f, w.lack);
            b.Kasten(new Vector3(0f, yO + 0.07f, (k0 + k1) * 0.5f), new Vector3(kb + 0.16f, 0.14f, k1 - k0 + 0.22f), 0.06f, Weiss);
            // Rundumleuchte
            var rl = new Vector3(-kb * 0.32f, yO + 0.14f, k0 + 0.2f);
            b.Zylinder(rl, Vector3.up, 0.16f, 0.04f, Plastik);
            w.Gruppe(AutoModell.LichtArt.Rundumleuchte, OrangeAus, OrangeAn)
                .Teil(MeshKit.Drehteil(new[] { new Vector2(0f, 0f), new Vector2(0.07f, 0f), new Vector2(0.07f, 0.08f), new Vector2(0.04f, 0.13f), new Vector2(0f, 0.14f) }, 12),
                    rl + Vector3.up * 0.02f, Quaternion.identity, Vector3.one, null);
            // Arbeitsscheinwerfer am Dach
            foreach (float s in new[] { -1f, 1f })
                b.Kasten(new Vector3(s * kb * 0.38f, yO + 0.05f, k1 + 0.13f), new Vector3(0.14f, 0.09f, 0.05f), 0.03f, Scheinwerfer, default, null, false);

            // Auspuff nach oben mit Klappe
            var ap = new Vector3(0.28f, 0f, k1 + 0.32f);
            b.Zylinder(new Vector3(ap.x, 1.95f, ap.z), Vector3.up, 0.1f, 1.3f, Dunkel);
            b.Kasten(new Vector3(ap.x, 2.62f, ap.z - 0.02f), new Vector3(0.12f, 0.02f, 0.14f), 0.008f, Dunkel, default, Quaternion.Euler(-20f, 0f, 0f));

            // Räder mit Kotflügeln
            foreach (float s in new[] { -1f, 1f })
            {
                w.Rad(gross, s * xG, zHinten, false);
                w.Rad(klein, s * xK, zVorne, true);
                b.Radlauf(new Vector3(s * xG, 0.82f, zHinten), 0.88f, 0.94f, 0.56f, w.lack);
                b.Radlauf(new Vector3(s * xK, 0.46f, zVorne), 0.52f, 0.57f, 0.34f, w.lack);
                // Rücklicht auf dem Kotflügel hinten
                w.Gruppe(AutoModell.LichtArt.Bremslicht, RuecklichtAus, RuecklichtAn)
                    .Kasten(new Vector3(s * (xG + 0.12f), 1.0f, zHinten - 0.88f), new Vector3(0.14f, 0.1f, 0.06f), 0.03f, null, default, null, false);
                w.Gruppe(s > 0 ? AutoModell.LichtArt.BlinkerRechts : AutoModell.LichtArt.BlinkerLinks, BlinkerAus, BlinkerAn)
                    .Kasten(new Vector3(s * (xG - 0.06f), 1.0f, zHinten - 0.88f), new Vector3(0.1f, 0.1f, 0.06f), 0.03f, null, default, null, false);
                // Trittleiter
                b.Kasten(new Vector3(s * (kb * 0.5f + 0.06f), 0.95f, k1 - 0.05f), new Vector3(0.18f, 0.04f, 0.26f), 0.015f, Dunkel);
                b.Kasten(new Vector3(s * (kb * 0.5f + 0.06f), 0.65f, k1 - 0.05f), new Vector3(0.18f, 0.04f, 0.26f), 0.015f, Dunkel);
            }

            // Hinten: Anhängerkupplung und Kennzeichen
            b.Kasten(new Vector3(0f, 0.6f, -L * 0.5f + 0.15f), new Vector3(0.36f, 0.16f, 0.3f), 0.05f, Dunkel);
            w.Kennzeichen(new Vector3(0f, 1.05f, -L * 0.5f + 0.4f), Vector3.back, 0.8f);
        }
    }
}
