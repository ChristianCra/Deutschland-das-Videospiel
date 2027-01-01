using Deutschland.Characters;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Vehicles;
using Deutschland.Vehicles.Modell;
using UnityEngine;

namespace Deutschland.World
{
    /// <summary>Aussehen für Quest-Objekte aus content.json, die sonst nackte Würfel und Zylinder wären.</summary>
    internal static partial class StreetDetails
    {
        static readonly Color Metall = new Color32(150, 160, 168, 255);
        static readonly Color Warngelb = new Color32(246, 197, 60, 255);
        static readonly Color Rot = new Color32(204, 58, 48, 255);
        static readonly Color Holz = new Color32(158, 112, 70, 255);
        static readonly Color Leuchtgruen = new Color32(88, 220, 132, 255);

        /// <summary>
        /// Ersetzt die Grundform durch ein kleines Modell. Größe und Collider bleiben, damit Quests und Wege gleich
        /// funktionieren. Rückgabe: Hauptteil für die Grau-Markierung nach Benutzung, null = Grundform bleibt.
        /// Vorderseite ist -Z.
        /// </summary>
        internal static Renderer Requisite(GameObject go, ObjectPlacement o, Color tint)
        {
            var root = new GameObject("Requisite").transform;
            root.SetPositionAndRotation(go.transform.position - Vector3.up * o.sy * .5f, go.transform.rotation);
            var main = BaueRequisite(root, o, tint);
            if (main == null)
            {
                Object.Destroy(root.gameObject);
                return null;
            }
            Object.DestroyImmediate(go.GetComponent<Collider>());
            Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(go.GetComponent<MeshFilter>());
            go.transform.localScale = Vector3.one;
            go.AddComponent<BoxCollider>().size = new Vector3(o.sx, o.sy, o.sz);
            root.SetParent(go.transform, true);
            return main;
        }

        static Renderer BaueRequisite(Transform r, ObjectPlacement o, Color tint)
        {
            float w = o.sx, h = o.sy, d = o.sz, f = -d * .5f;
            GameObject main;
            switch (o.id)
            {
                // ---------- Leute ----------
                case "saboteur": return Figur(r, "arbeiter", o);
                case "fahrgast":
                case "kunde_sosse": return Figur(r, "kunde", o);

                // ---------- Fahrzeuge ----------
                case "kontrollfahrzeug": return Auto(r, r.position.sqrMagnitude % 2f < 1f ? "kleinwagen" : "limousine");
                case "lieferwagen_sosse": return Auto(r, "lieferwagen");
                case "ersatzbus": return Bus(r, w, h, d, tint);

                // ---------- Papierkram ----------
                case "formular_a":
                case "tarifvertrag":
                case "konkurrenz_angebot":
                    main = Part(r, "Tafel", 0f, h * .62f, 0f, w, h * .75f, .07f, Holz);
                    Part(r, "Ständer", 0f, h * .15f, .06f, .08f, h * .3f, .08f, Ink);
                    Part(r, "Fuß", 0f, .03f, .06f, w * .7f, .06f, .4f, Ink);
                    Blatt(r, 0f, h * .62f, -.045f, w * .84f, h * .66f, false);
                    return main.GetComponent<Renderer>();
                case "sponsorvertrag":
                case "zugangskarte":
                case "antrag":
                    main = Part(r, "Tischchen", 0f, .7f, 0f, .9f, .07f, .7f, Holz);
                    foreach (float x in new[] { -.38f, .38f })
                    foreach (float z in new[] { -.28f, .28f })
                        Part(r, "Tischbein", x, .34f, z, .06f, .68f, .06f, Ink);
                    if (o.id == "zugangskarte")
                    {
                        Part(r, "Karte", 0f, .75f, 0f, .42f, .025f, .27f, tint);
                        Part(r, "Chip", -.1f, .765f, 0f, .09f, .015f, .08f, Warngelb);
                        Part(r, "Streifen", 0f, .765f, .09f, .42f, .012f, .05f, Ink);
                    }
                    else
                    {
                        if (o.id == "antrag")
                            for (int i = 0; i < 3; i++) Part(r, "Akte", .02f * i, .77f + i * .07f, 0f, .6f, .06f, .48f, i == 1 ? Rot : tint);
                        Blatt(r, 0f, o.id == "antrag" ? .96f : .75f, 0f, .34f, .46f, true);
                    }
                    return main.GetComponent<Renderer>();
                case "bericht_ablage":
                    main = Part(r, "Aktenschrank", 0f, h * .5f, 0f, w, h, d, tint);
                    for (int i = 0; i < 3; i++)
                    {
                        float y = h * (.18f + i * .32f);
                        Part(r, "Schublade", 0f, y, f - .015f, w * .9f, h * .28f, .03f, Metall);
                        Part(r, "Griff", 0f, y + .05f, f - .05f, w * .3f, .04f, .05f, Ink);
                    }
                    return main.GetComponent<Renderer>();

                // ---------- Schränke, Automaten, Geräte ----------
                case "verteilerkasten":
                case "sicherungskasten":
                case "sicherung_casino":
                    main = Kasten(r, w, h, d, tint);
                    foreach (float x in new[] { -w * .24f, w * .24f }) Part(r, "Tür", x, h * .5f, f - .012f, w * .45f, h * .86f, .025f, Metall);
                    Part(r, "Griff", w * .06f, h * .5f, f - .05f, .04f, .18f, .05f, Ink);
                    Blitz(r, -w * .24f, h * .66f, f - .035f, Mathf.Min(w, h) * .3f);
                    return main.GetComponent<Renderer>();
                case "server_rack":
                    main = Kasten(r, w, h, d, tint);
                    for (int i = 0; i < 8; i++)
                    {
                        float y = h * (.12f + i * .105f);
                        Part(r, "Einschub", 0f, y, f - .012f, w * .9f, h * .08f, .025f, Ink);
                        for (int k = 0; k < 5; k++) Leuchte(r, -w * .36f + k * .1f, y, f - .03f, .045f, (i + k) % 4 == 0 ? Warngelb : Leuchtgruen);
                    }
                    return main.GetComponent<Renderer>();
                case "nummernautomat":
                case "boersenterminal":
                case "vape_automat":
                case "hochofen":
                    main = Kasten(r, w, h, d, tint);
                    Part(r, "Sockel", 0f, .05f, 0f, w + .08f, .1f, d + .08f, Ink);
                    Leuchtfeld(r, 0f, h * .7f, f - .02f, w * .78f, h * .34f, new Color32(40, 92, 112, 255));
                    if (o.id == "boersenterminal")
                        for (int i = 0; i < 6; i++) Leuchte(r, -w * .3f + i * w * .12f, h * (.6f + (i * 5 % 7) * .025f), f - .045f, .06f, i % 3 == 1 ? Rot : Leuchtgruen);
                    if (o.id == "vape_automat")
                        for (int i = 0; i < 8; i++) Part(r, "Vape", -w * .27f + i % 4 * w * .18f, h * (.61f + i / 4 * .17f), f - .05f, .06f, .2f, .04f, Color.HSVToRGB(i / 8f, .65f, .95f));
                    if (o.id == "hochofen")
                        for (int i = 0; i < 3; i++) Part(r, "Hebel", -w * .3f + i * w * .3f, h * .4f, f - .12f, .06f, .3f, .06f, i == 1 ? Rot : Warngelb).transform.localRotation = Quaternion.Euler(-25f, 0f, 0f);
                    else Part(r, "Ausgabe", 0f, h * .3f, f - .03f, w * .6f, h * .1f, .06f, Ink);
                    return main.GetComponent<Renderer>();
                case "kopierer":
                    main = Kasten(r, w, h * .8f, d, tint);
                    Part(r, "Deckel", 0f, h * .86f, 0f, w * .96f, h * .1f, d * .95f, Metall);
                    Part(r, "Papierfach", w * .62f, h * .55f, 0f, w * .28f, .05f, d * .6f, Metall);
                    Part(r, "Papier", w * .6f, h * .59f, 0f, w * .22f, .04f, d * .45f, Color.white);
                    for (int i = 0; i < 2; i++) Part(r, "Schublade", 0f, h * (.18f + i * .26f), f - .015f, w * .9f, h * .22f, .03f, Metall);
                    Leuchtfeld(r, w * .25f, h * .73f, f - .02f, w * .3f, h * .09f, Leuchtgruen);
                    return main.GetComponent<Renderer>();
                case "stream_pc":
                    main = Kasten(r, w, h, d, tint);
                    for (int i = 0; i < 3; i++) Leuchte(r, 0f, h * (.22f + i * .28f), f - .02f, .28f, Color.HSVToRGB(.55f + i * .15f, .8f, 1f));
                    return main.GetComponent<Renderer>();
                case "router":
                    main = Kasten(r, w, h * .5f, d, tint);
                    foreach (float x in new[] { -.4f, .4f }) Part(r, "Antenne", w * x, h * 1.1f, d * .35f, .03f, h * 1.6f, .03f, Ink);
                    for (int i = 0; i < 4; i++) Leuchte(r, -w * .25f + i * .08f, h * .28f, f - .01f, .035f, i == 3 ? Rot : Leuchtgruen);
                    return main.GetComponent<Renderer>();
                case "stream_button":
                    main = Part(r, "Pult", 0f, h * .4f, 0f, w, h * .8f, d, Metall);
                    Part(r, "Ring", 0f, h * .82f, 0f, w * .85f, .06f, d * .85f, Ink, PrimitiveType.Cylinder);
                    Part(r, "Knopf", 0f, h * .92f, 0f, w * .65f, .2f, d * .65f, tint, PrimitiveType.Cylinder);
                    return main.GetComponent<Renderer>();
                case "notstrom":
                    main = Part(r, "Aggregat", 0f, h * .52f, 0f, w, h * .7f, d, tint);
                    for (int i = 0; i < 6; i++) Part(r, "Lüftung", -w * .22f, h * (.3f + i * .08f), f - .015f, w * .4f, .04f, .03f, Ink);
                    Leuchtfeld(r, w * .27f, h * .6f, f - .02f, w * .3f, h * .22f, Leuchtgruen);
                    Part(r, "Auspuff", w * .35f, h * 1.02f, d * .2f, .12f, .4f, .12f, Ink, PrimitiveType.Cylinder);
                    foreach (float x in new[] { -w * .35f, w * .35f }) Rad(r, x, .2f, f, .2f, .12f, 90f);
                    return main.GetComponent<Renderer>();
                case "bunkertuer":
                    main = Kasten(r, w, h, d, tint);
                    Part(r, "Stahltür", 0f, h * .46f, f - .04f, w * .55f, h * .85f, .1f, Metall);
                    var rad = Part(r, "Handrad", 0f, h * .5f, f - .14f, .7f, .08f, .7f, Rot, PrimitiveType.Cylinder);
                    rad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    for (int i = 0; i < 9; i++) Part(r, "Warnstreifen", -w * .45f + i * w * .1125f, h * .96f, f - .02f, w * .055f, h * .07f, .05f, i % 2 == 0 ? Warngelb : Ink);
                    return main.GetComponent<Renderer>();
                case "blitzer_standort":
                    main = Part(r, "Gehäuse", 0f, h * .72f, 0f, w, h * .5f, d, Metall);
                    Part(r, "Pfosten", 0f, h * .24f, 0f, .16f, h * .48f, .16f, Ink);
                    foreach (float y in new[] { .62f, .84f })
                        Part(r, "Linse", 0f, h * y, f - .02f, w * .36f, .05f, w * .36f, Ink, PrimitiveType.Cylinder).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    Part(r, "Streifen", 0f, h * .98f, 0f, w + .02f, .06f, d + .02f, tint);
                    return main.GetComponent<Renderer>();
                case "signal":
                    main = Part(r, "Mast", 0f, h * .5f, 0f, .16f, h, .16f, tint, PrimitiveType.Cylinder);
                    Part(r, "Signalschirm", 0f, h * .84f, -.12f, .62f, 1.25f, .14f, Ink);
                    Leuchte(r, 0f, h * .84f + .36f, -.22f, .28f, Rot);
                    Leuchte(r, 0f, h * .84f, -.22f, .28f, Warngelb);
                    Leuchte(r, 0f, h * .84f - .36f, -.22f, .28f, Leuchtgruen);
                    Part(r, "Schaltkasten", 0f, .55f, -.2f, .5f, .8f, .3f, Metall);
                    return main.GetComponent<Renderer>();
                case "scheinwerfer":
                    main = Part(r, "Lampenkopf", 0f, h * .88f, 0f, .7f, .7f, .7f, Ink, PrimitiveType.Cylinder);
                    main.transform.localRotation = Quaternion.Euler(75f, 0f, 0f);
                    Leuchte(r, 0f, h * .8f, -.32f, .56f, new Color(1f, .95f, .75f));
                    for (int i = 0; i < 3; i++)
                    {
                        var bein = Part(r, "Stativbein", 0f, h * .4f, 0f, .06f, h * .84f, .06f, Metall);
                        bein.transform.localRotation = Quaternion.Euler(0f, i * 120f, 0f) * Quaternion.Euler(14f, 0f, 0f);
                        bein.transform.localPosition += Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(0f, 0f, -.25f);
                    }
                    return main.GetComponent<Renderer>();

                // ---------- Kleinkram ----------
                case "stempel":
                    Part(r, "Stempelkissen", 0f, .05f, 0f, .5f, .1f, .4f, Ink);
                    main = Part(r, "Stempelfuß", 0f, .16f, 0f, .34f, .12f, .28f, tint);
                    Part(r, "Stiel", 0f, .32f, 0f, .1f, .26f, .1f, Holz, PrimitiveType.Cylinder);
                    Part(r, "Knauf", 0f, .48f, 0f, .2f, .2f, .2f, Holz, PrimitiveType.Sphere);
                    return main.GetComponent<Renderer>();
                case "spendendose":
                    main = Part(r, "Dose", 0f, h * .5f, 0f, w, h, d, tint, PrimitiveType.Cylinder);
                    Part(r, "Deckel", 0f, h, 0f, w * 1.06f, .05f, d * 1.06f, Rot, PrimitiveType.Cylinder);
                    Part(r, "Schlitz", 0f, h + .03f, 0f, w * .5f, .015f, .05f, Ink);
                    Part(r, "Banderole", 0f, h * .5f, 0f, w * 1.03f, h * .4f, d * 1.03f, Color.white, PrimitiveType.Cylinder);
                    return main.GetComponent<Renderer>();
                case "kabeltrommel":
                    main = Part(r, "Kabel", 0f, h * .75f, 0f, w * .72f, .6f, w * .72f, tint, PrimitiveType.Cylinder);
                    main.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    foreach (float x in new[] { -.34f, .34f }) Rad(r, x, h * .75f, 0f, w * .5f, .08f, 0f, Holz);
                    return main.GetComponent<Renderer>();
                case "megafon":
                    main = Part(r, "Griff", 0f, .16f, .05f, .08f, .3f, .08f, Ink);
                    for (int i = 0; i < 5; i++)
                        Part(r, "Trichter", 0f, .38f, .22f - i * .12f, .16f + i * .08f, .13f, .16f + i * .08f, i == 4 ? Color.white : tint, PrimitiveType.Cylinder)
                            .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    return main.GetComponent<Renderer>();
                case "lebende_currywurst":
                    Part(r, "Pappschale", 0f, .06f, 0f, .5f, .08f, 1f, Color.white);
                    main = Part(r, "Wurst", 0f, .26f, 0f, .3f, .9f, .3f, new Color32(168, 74, 38, 255), PrimitiveType.Capsule);
                    main.transform.localScale = new Vector3(.3f, .45f, .3f);
                    main.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    for (int i = 0; i < 4; i++) Part(r, "Soße", (i % 2 - .5f) * .08f, .39f, -.27f + i * .18f, .2f, .07f, .16f, Rot, PrimitiveType.Sphere);
                    foreach (float x in new[] { -.08f, .08f })
                    {
                        Part(r, "Auge", x, .36f, -.4f, .12f, .14f, .1f, Color.white, PrimitiveType.Sphere);
                        Part(r, "Pupille", x, .36f, -.45f, .05f, .07f, .04f, Ink, PrimitiveType.Sphere);
                    }
                    return main.GetComponent<Renderer>();
                case "friedensdoener":
                    main = Part(r, "Teller", 0f, .06f, 0f, .9f, .06f, .9f, Color.white, PrimitiveType.Cylinder);
                    Part(r, "Fladenbrot unten", 0f, .2f, 0f, .75f, .2f, .75f, tint, PrimitiveType.Sphere);
                    Part(r, "Salat", 0f, .29f, -.05f, .78f, .1f, .74f, new Color32(104, 172, 74, 255), PrimitiveType.Sphere);
                    Part(r, "Fleisch", 0f, .36f, -.03f, .7f, .14f, .7f, new Color32(140, 84, 50, 255), PrimitiveType.Sphere);
                    Part(r, "Rotkohl", 0f, .42f, -.06f, .66f, .08f, .66f, new Color32(128, 56, 116, 255), PrimitiveType.Sphere);
                    Part(r, "Fladenbrot oben", 0f, .5f, .05f, .75f, .22f, .75f, tint, PrimitiveType.Sphere);
                    return main.GetComponent<Renderer>();
                case "bestellung":
                    main = Part(r, "Karton", 0f, .08f, 0f, w, .14f, d, Holz);
                    Part(r, "Karton", .03f, .23f, .02f, w, .14f, d, tint);
                    Part(r, "Karton", -.02f, .38f, 0f, w, .14f, d, Holz);
                    Part(r, "Aufdruck", -.02f, .455f, 0f, w * .6f, .01f, d * .6f, Rot, PrimitiveType.Cylinder);
                    return main.GetComponent<Renderer>();
                case "feuer":
                    main = Flamme(r, 0f, 0f, 1f, new Color32(255, 92, 24, 255));
                    Flamme(r, -.3f, .1f, .62f, new Color32(255, 140, 32, 255));
                    Flamme(r, .28f, .16f, .7f, new Color32(255, 120, 26, 255));
                    Flamme(r, .04f, -.24f, .55f, new Color32(255, 214, 74, 255));
                    foreach (float a in new[] { 35f, -35f }) Part(r, "Scheit", 0f, .08f, 0f, 1.1f, .14f, .16f, Holz).transform.localRotation = Quaternion.Euler(0f, a, 0f);
                    return main.GetComponent<Renderer>();
                case "ofen_before_checkout":
                    main = Part(r, "Holzschachtel", 0f, h * .35f, 0f, w * 1.1f, h * .7f, d * 1.1f, Holz, PrimitiveType.Cylinder);
                    Part(r, "Käserinde", 0f, h * .72f, 0f, w, h * .3f, d, tint, PrimitiveType.Cylinder);
                    Part(r, "Schmelzkäse", 0f, h * .88f, 0f, w * .72f, .03f, d * .72f, Warngelb, PrimitiveType.Cylinder);
                    for (int i = 0; i < 5; i++) Part(r, "Kräuter", Mathf.Sin(i * 2.3f) * w * .24f, h * .97f, Mathf.Cos(i * 2.3f) * d * .24f, .05f, .02f, .03f, new Color32(74, 128, 62, 255));
                    return main.GetComponent<Renderer>();
                case "schanzendorf_raenga_parkbucht":
                    main = Part(r, "Schild", 0f, h + .35f, 0f, .62f, .62f, .06f, tint);
                    Part(r, "Pfosten", 0f, h * .5f, .05f, .08f, h + .5f, .08f, Metall, PrimitiveType.Cylinder);
                    Sign(r, "P", 0f, h + .35f, -.05f, .07f);
                    return main.GetComponent<Renderer>();

                // ---------- Aufbauten ----------
                case "kueche":
                    main = Part(r, "Küchenzeile", 0f, h * .45f, 0f, w, h * .9f, d * .8f, tint);
                    Part(r, "Arbeitsplatte", 0f, h * .93f, 0f, w + .08f, .08f, d * .85f, Holz);
                    for (int i = 0; i < 4; i++) Part(r, "Kochfeld", -w * .32f + i % 2 * .42f, h * .98f, -.2f + i / 2 * .42f, .32f, .02f, .32f, Ink, PrimitiveType.Cylinder);
                    Part(r, "Topf", -w * .32f, h * 1.12f, .22f, .32f, .26f, .32f, Metall, PrimitiveType.Cylinder);
                    Part(r, "Backofen", -w * .25f, h * .45f, -d * .4f - .02f, w * .3f, h * .6f, .04f, Ink);
                    foreach (float x in new[] { w * .1f, w * .35f }) Part(r, "Schranktür", x, h * .45f, -d * .4f - .02f, w * .23f, h * .75f, .04f, Color.white);
                    return main.GetComponent<Renderer>();
                case "turnier_aufbau":
                    main = Part(r, "Tisch", 0f, h * .72f, 0f, w, .08f, d, tint);
                    foreach (float x in new[] { -w * .45f, w * .45f }) Part(r, "Tischbein", x, h * .35f, 0f, .08f, h * .7f, d * .8f, Ink);
                    Part(r, "Monitor", 0f, h * 1.1f, .2f, w * .5f, h * .52f, .06f, Ink);
                    Leuchtfeld(r, 0f, h * 1.1f, .16f, w * .46f, h * .46f, new Color32(70, 130, 230, 255));
                    Part(r, "Tastatur", 0f, h * .78f, -.2f, .55f, .04f, .2f, Ink);
                    Part(r, "Rechner", w * .38f, h * .96f, .1f, .22f, .42f, .42f, Ink);
                    return main.GetComponent<Renderer>();
                case "turnier_finale":
                    main = Part(r, "Bühne", 0f, h * .5f, 0f, w, h, d, tint);
                    foreach (float x in new[] { -w * .47f, w * .47f }) Part(r, "Traverse", x, h + 1.6f, d * .42f, .18f, 3.2f, .18f, Metall);
                    Part(r, "Quertraverse", 0f, h + 3.1f, d * .42f, w, .18f, .18f, Metall);
                    Leuchtfeld(r, 0f, h + 1.65f, d * .4f, w * .78f, 2.1f, new Color32(142, 80, 210, 255));
                    Part(r, "Pokal", 0f, h + .5f, -d * .15f, .32f, .4f, .32f, Warngelb, PrimitiveType.Sphere);
                    Part(r, "Pokalfuß", 0f, h + .16f, -d * .15f, .22f, .3f, .22f, Warngelb, PrimitiveType.Cylinder);
                    for (int i = 0; i < 5; i++) Leuchte(r, -w * .4f + i * w * .2f, h + 2.95f, d * .3f, .24f, new Color(1f, .95f, .75f));
                    return main.GetComponent<Renderer>();
                case "konferenzraum":
                    main = Part(r, "Konferenztisch", 0f, h * .92f, 0f, w, .12f, d, Holz);
                    Part(r, "Tischfuß", 0f, h * .45f, 0f, w * .6f, h * .85f, d * .3f, Ink);
                    for (int i = 0; i < 6; i++)
                    {
                        float x = -w * .32f + i % 3 * w * .32f, side = i < 3 ? -1f : 1f;
                        Part(r, "Sitz", x, .48f, side * (d * .5f + .4f), .5f, .08f, .5f, tint);
                        Part(r, "Lehne", x, .85f, side * (d * .5f + .64f), .5f, .7f, .07f, tint);
                        Part(r, "Stuhlfuß", x, .23f, side * (d * .5f + .4f), .1f, .44f, .1f, Ink);
                        Part(r, "Unterlagen", x, h + .01f, side * d * .3f, .3f, .015f, .22f, Color.white);
                    }
                    return main.GetComponent<Renderer>();
                case "kartoffelsalat":
                    main = Part(r, "Tisch", 0f, h * .9f, 0f, w * 1.7f, .07f, d, Holz);
                    foreach (float x in new[] { -.7f, .7f }) Part(r, "Tischbein", x, h * .45f, 0f, .07f, h * .85f, d * .8f, Ink);
                    Part(r, "Schüssel", -.3f, h + .08f, 0f, .55f, .18f, .55f, Color.white, PrimitiveType.Cylinder);
                    Part(r, "Kartoffelsalat", -.3f, h + .18f, 0f, .48f, .2f, .48f, tint, PrimitiveType.Sphere);
                    Part(r, "Grill", .45f, h + .12f, 0f, .55f, .16f, .45f, Ink);
                    for (int i = 0; i < 3; i++) Part(r, "Würstchen", .3f + i * .15f, h + .23f, 0f, .07f, .06f, .34f, new Color32(168, 74, 38, 255));
                    return main.GetComponent<Renderer>();
                case "tribuene":
                    main = Part(r, "Unterbau", 0f, h * .16f, 0f, w * 1.6f, h * .32f, d, Metall);
                    for (int i = 0; i < 4; i++)
                    {
                        Part(r, "Stufe", -w * .6f + i * w * .4f, h * (.2f + i * .16f), 0f, w * .4f, h * .32f * (i + 1), d, i % 2 == 0 ? Metall : Ivory);
                        for (int k = 0; k < 7; k++) Part(r, "Sitz", -w * .6f + i * w * .4f, h * (.4f + i * .32f), -d * .42f + k * d * .14f, .42f, .3f, .5f, tint);
                    }
                    return main.GetComponent<Renderer>();
                case "eierkopf_container":
                    main = Part(r, "Container", 0f, h * .5f, 0f, w, h, d, tint);
                    for (int i = 0; i < 22; i++)
                    foreach (float side in new[] { -1f, 1f })
                        Part(r, "Sicke", side * (w * .5f + .02f), h * .5f, -d * .47f + i * d * .0447f, .06f, h * .9f, .16f, tint * .82f);
                    foreach (float x in new[] { -w * .24f, w * .24f })
                    {
                        Part(r, "Tür", x, h * .5f, f - .02f, w * .45f, h * .9f, .05f, tint * .9f);
                        Part(r, "Riegel", x * .5f, h * .5f, f - .07f, .05f, h * .86f, .05f, Metall);
                    }
                    return main.GetComponent<Renderer>();
                case "sportplatz":
                    main = Part(r, "Rasen", 0f, h * .5f, 0f, w, h, d, new Color32(86, 150, 74, 255));
                    foreach (float side in new[] { -1f, 1f })
                    {
                        Part(r, "Seitenlinie", 0f, h + .01f, side * d * .46f, w * .94f, .02f, .14f, Color.white);
                        Part(r, "Torlinie", side * w * .47f, h + .01f, 0f, .14f, .02f, d * .92f, Color.white);
                        Part(r, "Strafraum", side * w * .33f, h + .01f, 0f, .14f, .02f, d * .5f, Color.white);
                        foreach (float z in new[] { -d * .25f, d * .25f }) Part(r, "Strafraumlinie", side * w * .4f, h + .01f, z, w * .14f, .02f, .14f, Color.white);
                        foreach (float z in new[] { -1.8f, 1.8f }) Part(r, "Torpfosten", side * w * .47f, h + 1.1f, z, .12f, 2.2f, .12f, Color.white);
                        Part(r, "Latte", side * w * .47f, h + 2.2f, 0f, .12f, .12f, 3.72f, Color.white);
                    }
                    Part(r, "Mittellinie", 0f, h + .01f, 0f, .14f, .02f, d * .92f, Color.white);
                    return main.GetComponent<Renderer>();
                case "gestrandeter_wal":
                    main = Part(r, "Wal", 0f, h * .42f, 0f, w, h * .95f, d * .85f, tint, PrimitiveType.Sphere);
                    Part(r, "Bauch", 0f, h * .3f, -d * .03f, w * .92f, h * .66f, d * .8f, new Color32(196, 206, 212, 255), PrimitiveType.Sphere);
                    Part(r, "Schwanzstiel", 0f, h * .4f, d * .44f, w * .3f, h * .3f, d * .3f, tint, PrimitiveType.Sphere);
                    foreach (float side in new[] { -1f, 1f })
                    {
                        Part(r, "Fluke", side * w * .3f, h * .45f, d * .57f, w * .6f, .3f, 1.7f, tint, PrimitiveType.Sphere).transform.localRotation = Quaternion.Euler(0f, side * -28f, 0f);
                        Part(r, "Flosse", side * w * .56f, h * .16f, -d * .1f, w * .5f, .3f, 1.5f, tint, PrimitiveType.Sphere).transform.localRotation = Quaternion.Euler(0f, side * 30f, side * -16f);
                        Part(r, "Auge", side * w * .39f, h * .5f, -d * .29f, .34f, .4f, .4f, Color.white, PrimitiveType.Sphere);
                        Part(r, "Pupille", side * w * .425f, h * .49f, -d * .3f, .2f, .22f, .22f, Ink, PrimitiveType.Sphere);
                    }
                    return main.GetComponent<Renderer>();
                case "wal_schild_1":
                case "wal_schild_2":
                case "wal_schild_3":
                case "wal_schild_4":
                case "innenstadt_haider_hinweise":
                case "wg_bernd_thorsten":
                {
                    // Der Text schwebt als Beschriftung darüber, das Schild steht auf Pfosten.
                    bool haider = o.id == "innenstadt_haider_hinweise";
                    main = Part(r, "Schild", 0f, h * .72f, 0f, w, h * .56f, .1f, tint);
                    Part(r, "Rahmen", 0f, h * .72f, .03f, w + .12f, h * .56f + .12f, .08f, Ink);
                    foreach (float x in new[] { -w * .36f, w * .36f }) Part(r, "Pfosten", x, h * .24f, .03f, .1f, h * .48f, .1f, Holz);
                    for (int i = 0; i < 3; i++) Part(r, "Schriftzeile", i == 2 ? -w * .1f : 0f, h * (.84f - i * .12f), -.06f, w * (i == 2 ? .5f : .74f), h * .05f, .02f, haider ? Rot : Ink);
                    if (haider) r.localRotation *= Quaternion.Euler(0f, 0f, 9f);
                    return main.GetComponent<Renderer>();
                }
                case "umzugskarton": return Karton(r, 0f, 0f, 0f, w, h, d, tint).GetComponent<Renderer>();
                case "wg_kartonplatz":
                {
                    main = Part(r, "Klebeband", 0f, .01f, -d * .5f, w, .02f, .06f, tint);
                    Part(r, "Klebeband", 0f, .01f, d * .5f, w, .02f, .06f, tint);
                    foreach (float x in new[] { -w * .5f, w * .5f }) Part(r, "Klebeband", x, .01f, 0f, .06f, .02f, d, tint);
                    var stapel = Danach(r);
                    var pappe = new Color32(185, 138, 85, 255);
                    Karton(stapel, 0f, 0f, 0f, .75f, .55f, .6f, pappe);
                    Karton(stapel, .04f, .55f, .02f, .7f, .5f, .56f, pappe);
                    Karton(stapel, -.05f, 1.05f, 0f, .6f, .4f, .5f, pappe);
                    return main.GetComponent<Renderer>();
                }
                case "wg_putzplan":
                    main = Part(r, "Putzplan", 0f, h * .5f, 0f, w, h, d, tint);
                    Blatt(r, 0f, h + .012f, 0f, w, d, true);
                    return main.GetComponent<Renderer>();
                case "wg_kruemel":
                    main = Part(r, "Krümel", 0f, .03f, 0f, w * .7f, h, d * .7f, tint, PrimitiveType.Sphere);
                    for (int i = 0; i < 9; i++)
                    {
                        float winkel = i * 2.4f, abstand = w * (.2f + i % 3 * .13f);
                        Part(r, "Krümel", Mathf.Cos(winkel) * abstand, .03f, Mathf.Sin(winkel) * abstand, .08f, .06f, .07f, tint);
                    }
                    return main.GetComponent<Renderer>();
                case "wg_briefkasten":
                    main = Part(r, "Briefkasten", 0f, h * .8f, 0f, w, h * .36f, d, tint);
                    Part(r, "Deckel", 0f, h, 0f, w + .06f, .05f, d + .08f, Ink);
                    Part(r, "Schlitz", 0f, h * .88f, f - .005f, w * .7f, .04f, .02f, Ink);
                    Part(r, "Postkarte", .04f, h * .9f, f - .05f, w * .5f, .02f, .14f, Color.white);
                    Part(r, "Pfosten", 0f, h * .31f, 0f, .08f, h * .62f, .08f, Holz);
                    return main.GetComponent<Renderer>();
                case "wg_schild_dienstag":
                {
                    main = Part(r, "Magnet", 0f, h * .9f, f, .07f, .07f, .03f, Rot);
                    var schild = Danach(r);
                    Part(schild, "Schild", 0f, h * .5f, 0f, w, h, .03f, tint);
                    for (int i = 0; i < 2; i++) Part(schild, "Schriftzeile", 0f, h * (.68f - i * .2f), -.02f, w * (.76f - i * .2f), h * .1f, .01f, Ink);
                    foreach (float x in new[] { -.36f, -.12f, .12f, .36f })
                        Part(schild, "Herzchen", w * x, h * .2f, -.02f, .055f, .055f, .02f, Rot).transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                    return main.GetComponent<Renderer>();
                }
                case "buergeramt":
                    main = Part(r, "Bürgeramt", 0f, h * .5f, 0f, w, h, d, tint);
                    Gebaeude(main, new Vector3(w, h, d), "amt", tint);
                    Part(r, "Eingang", 0f, 1.35f, f - .06f, 3f, 2.7f, .16f, Glass);
                    Part(r, "Vordach", 0f, 2.95f, f - .8f, 4.4f, .2f, 1.8f, Ink);
                    foreach (float x in new[] { -1.9f, 1.9f }) Part(r, "Säule", x, 1.45f, f - 1.45f, .24f, 2.9f, .24f, Ivory, PrimitiveType.Cylinder);
                    return main.GetComponent<Renderer>();
                default: return BaueNebenfigurRequisite(r, o, tint);
            }
        }

        // ---------- Bausteine ----------

        static GameObject Kasten(Transform r, float w, float h, float d, Color tint)
        {
            Part(r, "Deckplatte", 0f, h, 0f, w + .06f, .05f, d + .06f, Ink);
            return Part(r, "Gehäuse", 0f, h * .5f, 0f, w, h, d, tint);
        }

        /// <summary>Eltern-Objekt für Teile, die erst nach der Benutzung zu sehen sind.</summary>
        static Transform Danach(Transform r)
        {
            var danach = new GameObject("Danach").transform;
            danach.SetParent(r, false);
            return danach;
        }

        static GameObject Karton(Transform r, float x, float y, float z, float w, float h, float d, Color tint)
        {
            Part(r, "Klebeband", x, y + h * .5f, z, .09f, h + .012f, d + .012f, Ivory);
            Part(r, "Aufkleber", x + w * .28f, y + h * .6f, z - d * .5f - .008f, w * .22f, h * .24f, .01f, Rot);
            return Part(r, "Karton", x, y + h * .5f, z, w, h, d, tint);
        }

        static void Blatt(Transform r, float x, float y, float z, float w, float h, bool liegend)
        {
            var blatt = new GameObject("Blatt").transform;
            blatt.SetParent(r, false);
            blatt.localPosition = new Vector3(x, y, z);
            if (liegend) blatt.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Part(blatt, "Papier", 0f, 0f, 0f, w, h, .02f, Color.white);
            for (int i = 0; i < 5; i++) Part(blatt, "Zeile", i == 4 ? -w * .15f : 0f, h * (.34f - i * .13f), -.015f, w * (i == 4 ? .45f : .76f), h * .035f, .01f, Ink);
            Part(blatt, "Siegel", w * .28f, -h * .36f, -.018f, w * .2f, w * .2f, .02f, Rot, PrimitiveType.Sphere);
        }

        static void Blitz(Transform r, float x, float y, float z, float size)
        {
            var schild = Part(r, "Warnschild", x, y, z, size * .72f, size * .72f, .02f, Warngelb);
            schild.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            foreach (float s in new[] { -1f, 1f })
                Part(r, "Blitz", x + s * size * .05f, y - s * size * .13f, z - .015f, size * .1f, size * .34f, .015f, Ink).transform.localRotation = Quaternion.Euler(0f, 0f, -24f);
        }

        static void Leuchte(Transform r, float x, float y, float z, float size, Color c) =>
            Part(r, "Leuchte", x, y, z, size, size, size * .4f, c, PrimitiveType.Sphere).GetComponent<Renderer>().sharedMaterial = WorldMaterials.Glow(c, c * .8f, true);

        static void Leuchtfeld(Transform r, float x, float y, float z, float w, float h, Color c)
        {
            Part(r, "Bildschirmrahmen", x, y, z + .01f, w + .06f, h + .06f, .03f, Ink);
            Part(r, "Bildschirm", x, y, z - .01f, w, h, .02f, c).GetComponent<Renderer>().sharedMaterial = WorldMaterials.Glow(c, c * .55f, true);
        }

        static void Rad(Transform r, float x, float y, float z, float radius, float breite, float yaw, Color? farbe = null) =>
            Part(r, "Rad", x, y, z, radius * 2f, breite, radius * 2f, farbe ?? Ink, PrimitiveType.Cylinder).transform.localRotation = Quaternion.Euler(0f, yaw, 90f);

        static GameObject Flamme(Transform r, float x, float z, float size, Color c)
        {
            var mb = new MeshBuilder();
            LowPoly.Cone(mb, new Vector3(0f, .28f, 0f), .42f, 1.15f, 7);
            var go = Part(r, "Flamme", x, 0f, z, size, size, size, c);
            go.GetComponent<MeshFilter>().sharedMesh = mb.ToMesh("Flamme");
            Part(r, "Glut", x, .3f * size, z, .86f * size, .6f * size, .86f * size, c, PrimitiveType.Sphere).GetComponent<Renderer>().sharedMaterial =
                go.GetComponent<Renderer>().sharedMaterial = WorldMaterials.Glow(c, c, true);
            return go;
        }

        static Renderer Figur(Transform r, string id, ObjectPlacement o)
        {
            // Gleicher Drehpunkt wie bei NPCs: 1 m über dem Boden.
            var figur = new GameObject("Figur " + id);
            figur.transform.SetParent(r, false);
            figur.transform.localPosition = Vector3.up;
            figur.transform.localRotation = Quaternion.Euler(0f, 180f + Mathf.Repeat(r.position.x * 37f, 70f) - 35f, 0f);
            FigurRig.Attach(figur, id, false);
            return figur.GetComponentInChildren<Renderer>();
        }

        static Renderer Auto(Transform r, string vehicleId)
        {
            var data = GameManager.Instance?.Database.GetVehicle(vehicleId);
            if (data == null) return null;
            string seed = r.position.ToString("F0");
            var lack = Fahrzeugmodelle.Lack(data, seed, VehicleFactory.ParseColor(data.farbe, Color.gray));
            return Fahrzeugmodelle.Aufstellen(Fahrzeugmodelle.Modell(data, lack), r, Fahrzeugmodelle.Kennzeichen(data, seed), "").Karosserie;
        }

        static Renderer Bus(Transform r, float w, float h, float d, Color tint)
        {
            var main = Part(r, "Aufbau", 0f, h * .55f, 0f, w, h * .8f, d, tint);
            Part(r, "Dach", 0f, h * .97f, 0f, w * .94f, h * .06f, d * .97f, Ivory);
            foreach (float side in new[] { -1f, 1f })
            {
                Part(r, "Fensterband", side * (w * .5f + .005f), h * .66f, 0f, .03f, h * .32f, d * .92f, Glass);
                for (int i = 0; i < 7; i++) Part(r, "Fenstersteg", side * (w * .5f + .012f), h * .66f, -d * .42f + i * d * .14f, .03f, h * .33f, .1f, tint);
                foreach (float z in new[] { -d * .32f, d * .3f }) Rad(r, side * w * .46f, .48f, z, .48f, .3f, 0f);
                Leuchte(r, side * w * .36f, h * .25f, -d * .5f, .3f, new Color(1f, .95f, .75f));
                Leuchte(r, side * w * .36f, h * .25f, d * .5f, .24f, Rot);
            }
            Part(r, "Frontscheibe", 0f, h * .62f, -d * .5f - .01f, w * .88f, h * .42f, .04f, Glass);
            Part(r, "Zielanzeige", 0f, h * .89f, -d * .5f - .02f, w * .8f, h * .11f, .05f, Ink);
            Sign(r, "ERSATZVERKEHR", 0f, h * .89f, -d * .5f - .06f, .035f);
            return main.GetComponent<Renderer>();
        }

        /// <summary>Gibt einem Würfel mit Skalierung <paramref name="size"/> eine Fensterfassade und ein Flachdach.</summary>
        internal static void Gebaeude(GameObject cube, Vector3 size, string fassade, Color tint)
        {
            var f = FacadeTextures.Get(fassade);
            // Ganze Fensterachsen und Geschosse, damit an Ecken und Traufe nichts angeschnitten ist.
            float Kacheln(float meter, float kachel) => Mathf.Max(1f, Mathf.Round(meter / kachel * 8f)) / 8f;
            float v = Kacheln(size.y, f.tileHeight), a = Kacheln(size.x, f.tileWidth), b = Kacheln(size.z, f.tileWidth);
            var walls = new MeshBuilder();
            LowPoly.Box(walls, Vector3.down * .5f, Vector3.one, 0f, 0f, false);
            for (int i = 0; i < walls.uvs.Count; i++)
                walls.uvs[i] = Vector2.Scale(walls.uvs[i], new Vector2(Mathf.Abs(walls.normals[i].z) > .5f ? a : b, v));
            cube.GetComponent<MeshFilter>().sharedMesh = walls.ToMesh(CityMesher.BuildingMeshPrefix + " Fassade " + cube.name);
            cube.GetComponent<Renderer>().sharedMaterial = WorldMaterials.Facade(fassade, tint);

            var dach = VehicleFactory.Prop(cube.transform, "Dach", PrimitiveType.Cube, Vector3.zero, Vector3.one, tint);
            dach.transform.localPosition = Vector3.up * .5f;
            dach.transform.localScale = new Vector3(1f + .5f / size.x, .5f / size.y, 1f + .5f / size.z);
            Texture(dach, Surface.Roof, new Color32(122, 120, 116, 255), size.x / 5f, size.z / 5f);
        }
    }
}
