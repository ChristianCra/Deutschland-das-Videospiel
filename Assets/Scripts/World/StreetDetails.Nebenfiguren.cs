using Deutschland.Data;
using UnityEngine;

namespace Deutschland.World
{
    /// <summary>Modelle für die Objekte aus den Quests der Nebenfiguren (Rewoutside, Dreimacs, Ronny, Politik, Zeitreise).</summary>
    internal static partial class StreetDetails
    {
        /// <summary>Wie BaueRequisite: Vorderseite ist -Z, null = Grundform bleibt.</summary>
        static Renderer BaueNebenfigurRequisite(Transform r, ObjectPlacement o, Color tint)
        {
            float w = o.sx, h = o.sy, d = o.sz, f = -d * .5f;
            GameObject main;
            switch (o.id)
            {
                // ---------- Rewoutside ----------
                case "sample_laubblaeser":
                    main = Part(r, "Motor", 0f, h * .45f, .1f, w * .45f, h * .4f, d * .6f, tint);
                    Part(r, "Rohr", 0f, h * .3f, f, .16f, .16f, d, Ink);
                    Part(r, "Griff", 0f, h * .8f, .1f, .08f, h * .25f, .3f, Ink);
                    for (int i = 0; i < 5; i++) Part(r, "Laub", -w * .4f + i * w * .2f, .04f, f - .2f - i % 2 * .2f, .18f, .06f, .14f, i % 2 == 0 ? Warngelb : Holz);
                    return main.GetComponent<Renderer>();
                case "sample_altglas":
                    main = Part(r, "Container", 0f, h * .45f, 0f, w, h * .9f, d, tint);
                    Part(r, "Haube", 0f, h * .92f, 0f, w * .9f, h * .3f, d * .9f, tint, PrimitiveType.Sphere);
                    foreach (float x in new[] { -w * .22f, w * .22f })
                        Part(r, "Einwurf", x, h * .68f, f - .01f, .3f, .04f, .3f, Ink, PrimitiveType.Cylinder).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    Part(r, "Flasche", w * .4f, .2f, f - .2f, .14f, .4f, .14f, Holz, PrimitiveType.Cylinder);
                    return main.GetComponent<Renderer>();
                case "sample_glocke":
                    main = Part(r, "Stativ", 0f, h * .45f, 0f, .07f, h * .9f, .07f, Ink);
                    Part(r, "Mikrofon", 0f, h * .95f, f * .4f, .2f, .2f, .34f, tint, PrimitiveType.Sphere);
                    Part(r, "Fuß", 0f, .03f, 0f, w, .06f, d, Ink, PrimitiveType.Cylinder);
                    return main.GetComponent<Renderer>();
                case "exit_box":
                {
                    main = Part(r, "Kabel", 0f, .02f, 0f, w, .04f, d, Ink);
                    var box = Danach(r);
                    Part(box, "Lautsprecher", 0f, h * .5f, 0f, w, h, d, tint);
                    foreach (float y in new[] { .32f, .74f })
                    {
                        float size = y < .5f ? w * .75f : w * .45f;
                        Part(box, "Membran", 0f, h * y, f - .01f, size, .04f, size, Metall, PrimitiveType.Cylinder).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    }
                    return main.GetComponent<Renderer>();
                }
                case "exit_pult":
                    main = Part(r, "Pult", 0f, h * .45f, 0f, w, h * .9f, d, Ink);
                    Part(r, "Lichtleiste", 0f, h * .75f, f - .02f, w * .9f, .06f, .03f, tint);
                    foreach (float x in new[] { -w * .3f, w * .3f }) Part(r, "Plattenteller", x, h * .94f, 0f, .56f, .05f, .56f, tint, PrimitiveType.Cylinder);
                    for (int i = 0; i < 4; i++) Leuchte(r, -.15f + i * .1f, h * .94f, f * .4f, .06f, i % 2 == 0 ? Leuchtgruen : Rot);
                    return main.GetComponent<Renderer>();
                case "bass_zaehler":
                    main = Kasten(r, w, h, d, tint);
                    Leuchtfeld(r, 0f, h * .7f, f - .02f, w * .6f, h * .16f, Rot);
                    Blitz(r, 0f, h * .35f, f - .02f, w * .3f);
                    return main.GetComponent<Renderer>();

                // ---------- Schilder und Aushänge ----------
                case "wohnung_schild":
                case "benziner_plakat":
                case "schlagloch_schild":
                {
                    main = Part(r, "Pfosten", 0f, h * .3f, .05f, .1f, h * .6f, .1f, Holz);
                    var schild = Danach(r);
                    Part(schild, "Schild", 0f, h * .72f, 0f, w, h * .5f, .08f, tint);
                    for (int i = 0; i < 3; i++) Part(schild, "Schriftzeile", 0f, h * (.86f - i * .13f), -.05f, w * (.76f - i * .14f), h * .06f, .02f, i == 0 ? Rot : Ink);
                    return main.GetComponent<Renderer>();
                }
                case "dreieck_schild":
                    main = Part(r, "Pfosten", 0f, h * .4f, .04f, .09f, h * .8f, .09f, Metall);
                    foreach (float s in new[] { -1f, 1f })
                        Part(r, "Schenkel", s * w * .23f, h * .8f, 0f, .12f, w * .95f, .06f, Rot).transform.localRotation = Quaternion.Euler(0f, 0f, s * 28f);
                    Part(r, "Grundseite", 0f, h * .8f - w * .42f, 0f, w, .12f, .06f, Rot);
                    foreach (float x in new[] { -.1f, .1f }) Part(r, "Auge", x, h * .8f, -.03f, .09f, .09f, .05f, Ink, PrimitiveType.Sphere);
                    Part(r, "Mund", 0f, h * .8f - .2f, -.03f, .26f, .05f, .05f, Ink);
                    return main.GetComponent<Renderer>();
                case "maggus_foto":
                    main = Part(r, "Kamera", 0f, h * .92f, 0f, .4f, .28f, .24f, Ink);
                    Part(r, "Objektiv", 0f, h * .92f, -.18f, .2f, .16f, .2f, tint, PrimitiveType.Cylinder).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    for (int i = 0; i < 3; i++) Part(r, "Stativbein", Mathf.Sin(i * 2.1f) * .16f, h * .42f, Mathf.Cos(i * 2.1f) * .16f, .05f, h * .84f, .05f, Metall);
                    return main.GetComponent<Renderer>();

                // ---------- Baustelle ----------
                case "vermessungspfahl":
                    main = Part(r, "Pfahl", 0f, h * .5f, 0f, .1f, h, .1f, Holz);
                    Part(r, "Markierung", 0f, h * .88f, 0f, .13f, h * .2f, .13f, tint);
                    return main.GetComponent<Renderer>();
                case "ruettelplatte":
                    main = Part(r, "Motor", 0f, h * .42f, 0f, w * .55f, h * .4f, d * .6f, tint);
                    Part(r, "Platte", 0f, .06f, 0f, w, .12f, d, Metall);
                    foreach (float x in new[] { -.2f, .2f }) Part(r, "Bügel", x, h * .7f, d * .45f, .05f, h * .7f, .05f, Ink);
                    Part(r, "Griff", 0f, h * 1.05f, d * .45f, .5f, .06f, .06f, Ink);
                    return main.GetComponent<Renderer>();
                case "kranplatz":
                {
                    main = Part(r, "Lockerer Boden", 0f, .04f, 0f, w, h, d, tint);
                    for (int i = 0; i < 5; i++) Part(r, "Erdklumpen", Mathf.Sin(i * 2.4f) * w * .3f, h, Mathf.Cos(i * 2.4f) * d * .3f, .4f, .2f, .35f, tint * .85f, PrimitiveType.Sphere);
                    Part(Danach(r), "Verdichtet", 0f, h * 2.2f, 0f, w * 1.02f, .12f, d * 1.02f, Metall);
                    return main.GetComponent<Renderer>();
                }
                case "kranprobe":
                    main = Part(r, "Prüfstab", 0f, h * .5f, 0f, .08f, h, .08f, Metall, PrimitiveType.Cylinder);
                    for (int i = 0; i < 3; i++) Part(r, "Skala", 0f, h * (.3f + i * .2f), 0f, .11f, .08f, .11f, tint, PrimitiveType.Cylinder);
                    Part(r, "Griff", 0f, h, 0f, w, .07f, .07f, Ink);
                    return main.GetComponent<Renderer>();
                case "kaltasphalt":
                    main = Part(r, "Sack", 0f, h * .3f, 0f, w, h * .6f, d, tint, PrimitiveType.Sphere);
                    Part(r, "Sack", .05f, h * .7f, 0f, w * .85f, h * .55f, d * .85f, tint, PrimitiveType.Sphere);
                    Part(r, "Etikett", .05f, h * .97f, 0f, w * .35f, .02f, d * .3f, Warngelb);
                    return main.GetComponent<Renderer>();
                case "schlagloch":
                    main = Part(r, "Loch", 0f, .02f, 0f, w, .04f, d, tint, PrimitiveType.Cylinder);
                    for (int i = 0; i < 6; i++) Part(r, "Bröckel", Mathf.Sin(i * 1.05f) * w * .52f, .05f, Mathf.Cos(i * 1.05f) * d * .52f, .2f, .1f, .16f, Metall);
                    Part(Danach(r), "Flicken", 0f, .06f, 0f, w * 1.05f, .08f, d * 1.05f, Ink, PrimitiveType.Cylinder);
                    return main.GetComponent<Renderer>();

                // ---------- Kisten, Eimer, Geräte ----------
                case "brottuete":
                    main = Part(r, "Mülltonne", 0f, h * .45f, 0f, w * .85f, h * .9f, d * .85f, tint);
                    Part(r, "Deckel", 0f, h * .95f, .1f, w * .95f, .1f, d * .95f, Ink).transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);
                    Part(r, "Brottüte", .08f, h * .95f, f * .5f, .3f, .4f, .12f, Ivory);
                    return main.GetComponent<Renderer>();
                case "kaisersosse":
                    main = Part(r, "Eimer", 0f, h * .45f, 0f, w * .9f, h * .9f, d * .9f, Color.white, PrimitiveType.Cylinder);
                    Part(r, "Soße", 0f, h * .92f, 0f, w * .8f, .04f, d * .8f, tint, PrimitiveType.Cylinder);
                    Part(r, "Banderole", 0f, h * .45f, 0f, w * .93f, h * .3f, d * .93f, tint, PrimitiveType.Cylinder);
                    return main.GetComponent<Renderer>();
                case "erdoelkleber":
                    main = Part(r, "Kanister", 0f, h * .45f, 0f, w, h * .9f, d, tint);
                    Part(r, "Verschluss", w * .3f, h * .96f, 0f, .14f, .12f, .14f, Ink, PrimitiveType.Cylinder);
                    Part(r, "Etikett", 0f, h * .45f, f - .01f, w * .6f, h * .4f, .02f, Warngelb);
                    return main.GetComponent<Renderer>();
                case "waermepumpe":
                case "waermepumpe_anschluss":
                    main = Kasten(r, w, h, d, tint);
                    if (o.id == "waermepumpe") Luefter(r, w, h, f);
                    else
                    {
                        foreach (float x in new[] { -w * .25f, w * .25f }) Part(r, "Rohr", x, h * .4f, f - .08f, .1f, h * .8f, .1f, x < 0f ? Rot : Metall, PrimitiveType.Cylinder);
                        Luefter(Danach(r), w, h, f - .2f);
                    }
                    return main.GetComponent<Renderer>();
                case "co2_ampel":
                {
                    main = Part(r, "Fuß", 0f, .05f, 0f, w, .1f, d, Ink);
                    var ampel = Danach(r);
                    Part(ampel, "Mast", 0f, h * .4f, 0f, .08f, h * .8f, .08f, Metall);
                    Part(ampel, "Gehäuse", 0f, h * .8f, 0f, .34f, h * .42f, .2f, Ink);
                    Leuchte(ampel, 0f, h * .92f, -.12f, .2f, Rot);
                    Part(ampel, "Lampe aus", 0f, h * .8f, -.12f, .17f, .17f, .06f, Metall, PrimitiveType.Sphere);
                    Part(ampel, "Lampe aus", 0f, h * .68f, -.12f, .17f, .17f, .06f, Metall, PrimitiveType.Sphere);
                    return main.GetComponent<Renderer>();
                }
                case "neuland_fax":
                    Part(r, "Tisch", 0f, h * .55f, 0f, w, .06f, d, Holz);
                    foreach (float x in new[] { -w * .42f, w * .42f }) Part(r, "Tischbein", x, h * .27f, 0f, .06f, h * .54f, d * .8f, Ink);
                    main = Part(r, "Faxgerät", 0f, h * .7f, 0f, w * .7f, h * .22f, d * .7f, tint);
                    Part(r, "Hörer", -w * .24f, h * .84f, 0f, .12f, .08f, d * .6f, Ink);
                    Part(r, "Papier", w * .1f, h * .92f, .1f, w * .3f, h * .26f, .02f, Color.white);
                    return main.GetComponent<Renderer>();
                case "neuland_router":
                    Part(r, "Kiste", 0f, h * .3f, 0f, w, h * .6f, d, Holz);
                    main = Part(r, "Router", 0f, h * .68f, 0f, w * .8f, h * .14f, d * .7f, tint);
                    foreach (float x in new[] { -.2f, .2f }) Part(r, "Antenne", x, h * .9f, .12f, .03f, h * .4f, .03f, Ink);
                    Leuchte(r, 0f, h * .68f, f * .72f, .05f, Leuchtgruen);
                    return main.GetComponent<Renderer>();
                case "neuland_anschluss":
                    main = Kasten(r, w, h, d, tint);
                    Part(r, "Dose", 0f, h * .55f, f - .02f, .24f, .24f, .04f, Color.white);
                    var lampen = Danach(r);
                    for (int i = 0; i < 4; i++) Leuchte(lampen, -.18f + i * .12f, h * .8f, f - .03f, .07f, Leuchtgruen);
                    return main.GetComponent<Renderer>();

                // ---------- Papier und Tresen ----------
                case "merkzettel":
                    main = Part(r, "Unterlage", 0f, .03f, 0f, w, .05f, d, tint);
                    Blatt(r, 0f, .07f, 0f, w * .9f, d * .9f, true);
                    return main.GetComponent<Renderer>();
                case "anlage_bierdeckel":
                case "depesche":
                    main = Part(r, "Tischplatte", 0f, h * .8f, 0f, w, .06f, d, Holz);
                    foreach (float x in new[] { -w * .42f, w * .42f }) Part(r, "Tischbein", x, h * .4f, 0f, .06f, h * .78f, d * .8f, Ink);
                    if (o.id == "anlage_bierdeckel") Part(r, "Papierstapel", 0f, h * .89f, 0f, w * .6f, h * .16f, d * .7f, tint);
                    Blatt(r, 0f, h * (o.id == "depesche" ? .85f : .99f), 0f, w * .55f, d * .75f, true);
                    return main.GetComponent<Renderer>();
                case "rotstift":
                    main = Part(r, "Pultplatte", 0f, h * .92f, 0f, w, .07f, d, tint);
                    Part(r, "Säule", 0f, h * .45f, 0f, .2f, h * .9f, .2f, Holz);
                    Part(r, "Fuß", 0f, .04f, 0f, w * .7f, .08f, d * .8f, Holz);
                    Blatt(r, -.1f, h * .97f, 0f, .4f, .5f, true);
                    Part(r, "Rotstift", .28f, h * .98f, 0f, .04f, .04f, .34f, Rot);
                    return main.GetComponent<Renderer>();
                case "bierdeckel":
                    main = Part(r, "Stehtisch", 0f, h * .95f, 0f, w, .07f, d, Holz, PrimitiveType.Cylinder);
                    Part(r, "Säule", 0f, h * .47f, 0f, .12f, h * .94f, .12f, Ink, PrimitiveType.Cylinder);
                    Part(r, "Fuß", 0f, .03f, 0f, w * .6f, .06f, d * .6f, Ink, PrimitiveType.Cylinder);
                    Part(r, "Bierdeckel", -.15f, h + .01f, -.1f, .24f, .02f, .24f, tint);
                    Part(r, "Bierglas", .2f, h + .15f, .05f, .16f, .28f, .16f, Warngelb, PrimitiveType.Cylinder);
                    Part(r, "Schaum", .2f, h + .31f, .05f, .18f, .08f, .18f, Color.white, PrimitiveType.Sphere);
                    return main.GetComponent<Renderer>();
                case "leberkaes_stand":
                    main = Part(r, "Tresen", 0f, h * .22f, 0f, w, h * .44f, d, Holz);
                    foreach (float x in new[] { -w * .47f, w * .47f }) Part(r, "Pfosten", x, h * .5f, 0f, .1f, h, .1f, Holz);
                    for (int i = 0; i < 6; i++) Part(r, "Markise", -w * .42f + i * w * .168f, h, f * .3f, w * .168f, .08f, d * 1.3f, i % 2 == 0 ? new Color32(46, 134, 193, 255) : Color.white);
                    Part(r, "Leberkäse", -.3f, h * .5f, 0f, .8f, .26f, .4f, tint);
                    Part(r, "Semmel", .55f, h * .49f, f * .4f, .34f, .2f, .34f, Holz, PrimitiveType.Sphere);
                    return main.GetComponent<Renderer>();

                // ---------- Kleidung und Kopfbedeckung ----------
                case "designer_blaumann":
                    main = Part(r, "Oberteil", 0f, h * .66f, 0f, w * .5f, h * .34f, .18f, tint);
                    foreach (float s in new[] { -1f, 1f })
                    {
                        Part(r, "Hosenbein", s * w * .13f, h * .3f, 0f, w * .2f, h * .4f, .18f, tint);
                        Part(r, "Ärmel", s * w * .33f, h * .66f, 0f, w * .14f, h * .32f, .16f, tint);
                        Part(r, "Ständer", s * w * .48f, h * .5f, 0f, .05f, h, .05f, Metall);
                    }
                    Part(r, "Stange", 0f, h * .98f, 0f, w, .05f, .05f, Metall);
                    Part(r, "Preisschild", w * .16f, h * .6f, -.11f, .16f, .1f, .02f, Color.white);
                    return main.GetComponent<Renderer>();
                case "kapitaensmuetze":
                    main = Part(r, "Mützenband", 0f, h * .3f, 0f, w * .8f, h * .3f, d * .8f, tint, PrimitiveType.Cylinder);
                    Part(r, "Mützendeckel", 0f, h * .62f, 0f, w, h * .34f, d, Color.white, PrimitiveType.Sphere);
                    Part(r, "Schirm", 0f, h * .2f, f * .8f, w * .6f, .04f, d * .4f, Ink);
                    Part(r, "Anker", 0f, h * .36f, f * .82f, .1f, .12f, .04f, Warngelb);
                    return main.GetComponent<Renderer>();
                case "leihkrone":
                    Part(r, "Kissen", 0f, h * .35f, 0f, w, h * .3f, d, Rot);
                    main = Part(r, "Reif", 0f, h * .62f, 0f, w * .7f, h * .22f, d * .7f, tint, PrimitiveType.Cylinder);
                    for (int i = 0; i < 6; i++) Part(r, "Zacke", Mathf.Sin(i * 1.047f) * w * .3f, h * .85f, Mathf.Cos(i * 1.047f) * d * .3f, .08f, h * .3f, .08f, tint);
                    return main.GetComponent<Renderer>();

                // ---------- Zeitreise ----------
                case "klappthron":
                {
                    main = Part(r, "Zusammengeklappt", 0f, .1f, 0f, w, .2f, d, tint);
                    var thron = Danach(r);
                    Part(thron, "Sitz", 0f, h * .36f, 0f, w, .12f, d, tint);
                    Part(thron, "Lehne", 0f, h * .7f, d * .45f, w, h * .65f, .1f, tint);
                    foreach (float x in new[] { -w * .45f, w * .45f })
                    {
                        Part(thron, "Bein", x, h * .18f, 0f, .08f, h * .36f, d * .9f, Warngelb);
                        Part(thron, "Knauf", x, h * 1.05f, d * .45f, .16f, .16f, .16f, Warngelb, PrimitiveType.Sphere);
                    }
                    return main.GetComponent<Renderer>();
                }
                case "grenzstein":
                {
                    main = Part(r, "Sockel", 0f, .06f, 0f, w, .12f, d, Metall);
                    var stein = Danach(r);
                    Part(stein, "Stein", 0f, h * .5f, 0f, w * .7f, h * .9f, d * .7f, tint);
                    Part(stein, "Kuppe", 0f, h * .95f, 0f, w * .7f, h * .3f, d * .7f, tint, PrimitiveType.Sphere);
                    Part(stein, "Wappen", 0f, h * .6f, f * .72f, w * .3f, w * .34f, .03f, Warngelb);
                    return main.GetComponent<Renderer>();
                }
                case "reichsapfel":
                    main = Part(r, "Reichsapfel", 0f, h * .45f, 0f, w * .85f, w * .85f, d * .85f, tint, PrimitiveType.Sphere);
                    Part(r, "Reif", 0f, h * .45f, 0f, w * .9f, .05f, d * .9f, Rot, PrimitiveType.Cylinder);
                    Part(r, "Kreuz", 0f, h * 1.02f, 0f, .05f, .22f, .05f, tint);
                    Part(r, "Kreuzbalken", 0f, h * 1.05f, 0f, .16f, .05f, .05f, tint);
                    return main.GetComponent<Renderer>();
                case "thesenhammer":
                    Part(r, "Holzklotz", 0f, h * .3f, 0f, w, h * .6f, d, Holz);
                    main = Part(r, "Stiel", 0f, h * .7f, 0f, w * .9f, .06f, .06f, tint);
                    Part(r, "Hammerkopf", w * .4f, h * .72f, 0f, .14f, .16f, .34f, Metall);
                    return main.GetComponent<Renderer>();
                case "thesentuer":
                    main = Part(r, "Tür", 0f, h * .5f, 0f, w, h, .14f, tint);
                    Part(r, "Rahmen", 0f, h * .5f, .05f, w + .2f, h + .1f, .1f, Metall);
                    foreach (float y in new[] { .25f, .8f }) Part(r, "Beschlag", 0f, h * y, -.08f, w * .9f, .07f, .03f, Ink);
                    Blatt(Danach(r), 0f, h * .55f, -.1f, w * .5f, h * .34f, false);
                    return main.GetComponent<Renderer>();
                case "grubenlampe":
                    main = Part(r, "Gehäuse", 0f, h * .2f, 0f, w * .7f, h * .3f, d * .7f, tint, PrimitiveType.Cylinder);
                    Leuchte(r, 0f, h * .52f, 0f, w * .5f, new Color(1f, .85f, .5f));
                    Part(r, "Deckel", 0f, h * .8f, 0f, w * .7f, h * .16f, d * .7f, tint, PrimitiveType.Cylinder);
                    Part(r, "Haken", 0f, h, 0f, .05f, h * .3f, .05f, Metall);
                    return main.GetComponent<Renderer>();
                default: return null;
            }
        }

        static void Luefter(Transform r, float w, float h, float z)
        {
            Part(r, "Lüfterring", 0f, h * .5f, z - .01f, h * .8f, .04f, h * .8f, Ink, PrimitiveType.Cylinder).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            for (int i = 0; i < 3; i++)
                Part(r, "Lüfterblatt", 0f, h * .5f, z - .04f, h * .66f, .1f, .02f, Metall).transform.localRotation = Quaternion.Euler(0f, 0f, i * 60f);
        }
    }
}
