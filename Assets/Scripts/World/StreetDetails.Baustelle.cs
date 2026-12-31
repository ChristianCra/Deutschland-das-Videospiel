using UnityEngine;

namespace Deutschland.World
{
    /// <summary>Dauerbaustelle vor dem Bundestag. Der Weg zur Treppe (x -8 bis 0) und Heizungs-Robbis Platz bleiben frei.</summary>
    internal static partial class StreetDetails
    {
        static readonly Color Erde = new Color32(126, 104, 79, 255);
        static readonly Color Schotter = new Color32(150, 143, 132, 255);
        static readonly Color Baggergruen = new Color32(58, 112, 72, 255);
        static readonly Color Bauorange = new Color32(226, 117, 38, 255);
        static readonly Color Rost = new Color32(134, 74, 45, 255);
        static readonly Color Plane = new Color32(48, 98, 130, 255);

        static void Baustelle(Transform r)
        {
            var rng = new System.Random(2049);
            float Zufall(float von, float bis) => von + (float)rng.NextDouble() * (bis - von);

            // Aufgerissenes Pflaster.
            Texture(Part(r, "Erdreich", 11f, .045f, -51f, 21f, .07f, 12f, Erde), Surface.WeatheredPlaster, Erde, 6f, 4f);
            Texture(Part(r, "Erdreich", -15f, .045f, -51.5f, 11f, .07f, 8f, Erde), Surface.WeatheredPlaster, Erde, 4f, 3f);
            for (int i = 0; i < 26; i++)
            {
                var stein = Part(r, "Pflasterstein", Zufall(1.5f, 21f), .14f, Zufall(-57f, -45.5f), Zufall(.3f, .9f), .14f, Zufall(.3f, .7f), Pflaster);
                stein.transform.localRotation = Quaternion.Euler(Zufall(-12f, 12f), Zufall(0f, 90f), Zufall(-12f, 12f));
            }

            Bagger(r, 15.5f, -51f, 82f, 1f, Baggergruen, "LIEBFRAU");
            Bagger(r, 29f, -46.5f, 205f, .5f, Bauorange, "KUBOTTICH");
            Haufen(r, 7.6f, -50.2f, 3.3f, 2.1f, Schotter, 1);
            Haufen(r, 4.8f, -53.6f, 2.8f, 1.6f, Erde, 2);

            // Rostige Mulde mit Schutt.
            var mulde = Gruppe(r, "Mulde", -16.5f, 0f, -51f, 6f);
            Part(mulde, "Muldenboden", 0f, .3f, 0f, 6f, .2f, 2.4f, Rost);
            foreach (float s in new[] { -1f, 1f })
            {
                Texture(Part(mulde, "Muldenwand", 0f, 1f, s * 1.2f, 6f, 1.6f, .1f, Rost, solid: true), Surface.WeatheredPlaster, Rost, 4f, 1f);
                Texture(Part(mulde, "Muldenwand", s * 3f, 1f, 0f, .1f, 1.6f, 2.4f, Rost, solid: true), Surface.WeatheredPlaster, Rost, 2f, 1f);
                for (int i = -2; i <= 2; i++) Part(mulde, "Muldenrippe", i * 1.3f, 1f, s * 1.28f, .12f, 1.5f, .1f, Rost);
            }
            for (int i = 0; i < 9; i++)
                Part(mulde, "Schutt", Zufall(-2.4f, 2.4f), Zufall(1.2f, 1.6f), Zufall(-.7f, .7f), Zufall(.6f, 1.3f), .4f, Zufall(.4f, .8f), Schotter)
                    .transform.localRotation = Quaternion.Euler(Zufall(-30f, 30f), Zufall(0f, 180f), Zufall(-30f, 30f));

            // Paletten, Sandsäcke, Plattenstapel mit Pfosten und blauer Plane.
            for (int i = 0; i < 4; i++)
                Texture(Part(r, "Palette", -12f, .12f + i * .17f, -47.5f, 1.2f, .12f, 1f, Holz, solid: i == 3), Surface.Wood, Holz);
            for (int i = 0; i < 9; i++)
                Part(r, "Sandsack", -11.8f + i % 3 * .72f + i / 3 * .2f, .16f + i / 3 * .24f, -53.8f + i % 2 * .12f, .75f, .28f, .5f, Ivory, PrimitiveType.Sphere);
            for (int i = 0; i < 14; i++)
                Texture(Part(r, "Gehwegplatten", 10f + i / 7 * 1.5f + Zufall(-.05f, .05f), .1f + i % 7 * .17f, -58.6f, 1.4f, .15f, 1f, Pflaster, solid: true), Surface.Plaster, Pflaster);
            for (int i = 0; i < 4; i++)
                Texture(Part(r, "Holzpfosten", 7.6f + i * 1.9f, .75f, -59.6f, .16f, 1.5f, .16f, Holz), Surface.Wood, Holz);
            Texture(Part(r, "Querbrett", 8.6f, .5f, -59.7f, 2.2f, .5f, .06f, Holz), Surface.Wood, Holz, 2f, 1f);
            Part(r, "Blaue Plane", 9.1f, .75f, -58.8f, .06f, 1.8f, 1.5f, Plane).transform.localRotation = Quaternion.Euler(0f, 0f, 32f);

            // Bürocontainer rechts.
            for (int i = 0; i < 2; i++)
            {
                var size = new Vector3(6f, 2.6f, 2.5f);
                Texture(Part(r, "Baucontainer", 28f + i * 6.4f, 1.3f, -36f, size.x, size.y, size.z, Ivory, solid: true), Surface.RollerDoor, Color.white, 1f, 2f);
                Window(r, 26.8f + i * 6.4f, 1.6f, -37.3f, 1.3f, 1f);
                Part(r, "Containertür", 29.4f + i * 6.4f, 1.1f, -37.3f, 1f, 2.1f, .08f, Ink);
            }

            // Absperrgitter hinten und rechts, vorn offen.
            for (int i = 0; i < 4; i++) Absperrung(r, 10f + i * 2.4f, -45.2f, 0f);
            for (int i = 0; i < 4; i++) Absperrung(r, 21.6f, -47f - i * 2.4f, 90f);
            for (int i = 0; i < 3; i++) Absperrung(r, 14.8f + i * 2.4f, -57f, 0f);

            // Bautafel.
            foreach (float x in new[] { -13f, -9.4f })
                Part(r, "Tafelpfosten", x, 1.6f, -57f, .14f, 3.2f, .14f, Holz, solid: true);
            Part(r, "Bautafel", -11.2f, 2.4f, -57.1f, 4.4f, 2f, .08f, Ink);
            Sign(r, "HIER BAUT DER BUND", -11.2f, 3f, -57.17f, .055f);
            Sign(r, "Bauzeit: 6 Monate", -11.2f, 2.45f, -57.17f, .045f);
            Sign(r, "(seit 2009)", -11.2f, 1.95f, -57.17f, .045f);
        }

        static Transform Gruppe(Transform parent, string name, float x, float y, float z, float rotY)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            g.localPosition = new Vector3(x, y, z);
            g.localRotation = Quaternion.Euler(0f, rotY, 0f);
            return g;
        }

        /// <summary>Kettenbagger, Ausleger zeigt nach -Z.</summary>
        static void Bagger(Transform parent, float x, float z, float rotY, float scale, Color lack, string marke)
        {
            var b = Gruppe(parent, "Bagger", x, 0f, z, rotY);
            b.localScale = Vector3.one * scale;
            foreach (float s in new[] { -1f, 1f })
            {
                Part(b, "Kette", s * 1.35f, .55f, 0f, .65f, .9f, 4.6f, Ink, solid: true);
                foreach (float e in new[] { -2.3f, 2.3f })
                    Part(b, "Kettenrad", s * 1.35f, .55f, e, .9f, .65f, .9f, Ink, PrimitiveType.Cylinder).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                for (int i = -2; i <= 2; i++)
                    Part(b, "Laufrolle", s * 1.7f, .45f, i * .85f, .5f, .1f, .5f, Metall, PrimitiveType.Cylinder).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            Part(b, "Drehkranz", 0f, 1.15f, 0f, 2f, .4f, 2f, Metall, PrimitiveType.Cylinder);
            Part(b, "Oberwagen", 0f, 2.05f, 1.1f, 3.1f, 1.5f, 3.8f, lack, solid: true);
            Part(b, "Plattform", 0f, 1.45f, -.4f, 3.1f, .3f, 3.2f, Ink);
            Part(b, "Gegengewicht", 0f, 1.95f, 3.1f, 3.1f, 1.5f, .6f, Ink);
            Part(b, "Auspuff", .9f, 3.1f, 1.8f, .18f, .8f, .18f, Metall, PrimitiveType.Cylinder);
            Part(b, "Kabine", 1f, 2.55f, -1.2f, 1.1f, 2f, 1.7f, lack, solid: true);
            Part(b, "Kabinenglas", 1f, 2.75f, -1.2f, 1.16f, 1.3f, 1.5f, Glass);
            Part(b, "Frontscheibe", 1f, 2.6f, -2.07f, .95f, 1.6f, .06f, Glass);
            foreach (float s in new[] { -1f, 1f })
                Sign(Gruppe(b, "Schriftzug", s * 1.58f, 2.2f, 1.1f, -90f * s), marke, 0f, 0f, 0f, .075f);

            Vector3 fuss = new(-.2f, 2f, -.9f), knick = new(-.2f, 6f, -3.4f), kopf = new(-.2f, 5.7f, -6f), hand = new(-.2f, 2.7f, -7.5f);
            Balken(b, "Ausleger", fuss, knick, .55f, .75f, lack);
            Balken(b, "Ausleger", knick, kopf, .5f, .65f, lack);
            Balken(b, "Stiel", kopf + new Vector3(0f, .5f, .3f), hand, .42f, .5f, lack);
            Balken(b, "Hydraulik", new Vector3(-.2f, 2f, -2f), new Vector3(-.2f, 4.7f, -3.1f), .2f, .2f, Metall);
            Balken(b, "Hydraulik", new Vector3(-.2f, 6.6f, -3.6f), new Vector3(-.2f, 6.4f, -5.8f), .2f, .2f, Metall);
            Balken(b, "Löffel", hand + new Vector3(0f, .1f, -.1f), new Vector3(-.2f, 1.9f, -6.6f), 1.3f, .7f, Ink);
            for (int i = 0; i < 4; i++)
                Part(b, "Löffelzahn", -.7f + i * .33f, 1.75f, -6.35f, .12f, .15f, .4f, Metall);
        }

        static void Balken(Transform root, string name, Vector3 a, Vector3 b, float w, float h, Color tint)
        {
            Vector3 mid = (a + b) * .5f;
            Part(root, name, mid.x, mid.y, mid.z, w, h, Vector3.Distance(a, b) + h * .5f, tint)
                .transform.localRotation = Quaternion.LookRotation(b - a);
        }

        /// <summary>Unregelmäßiger Kegel mit passendem Collider.</summary>
        static void Haufen(Transform root, float x, float z, float radius, float hoehe, Color tint, int seed)
        {
            const int Ecken = 14;
            var rng = new System.Random(seed);
            var ringe = new Vector3[3, Ecken];
            for (int k = 0; k < 3; k++)
            for (int i = 0; i < Ecken; i++)
            {
                float w = i * Mathf.PI * 2f / Ecken, t = 1f - k * .36f, zackig = .88f + (float)rng.NextDouble() * .2f;
                ringe[k, i] = new Vector3(Mathf.Cos(w) * radius * t * zackig, k * hoehe * .38f, Mathf.Sin(w) * radius * t * zackig);
            }
            var mesh = new MeshBuilder();
            var spitze = new Vector3(0f, hoehe, 0f);
            Vector2 Uv(Vector3 p) => new(p.x * .5f, p.z * .5f);
            for (int i = 0; i < Ecken; i++)
            {
                int j = (i + 1) % Ecken;
                for (int k = 0; k < 2; k++)
                {
                    Vector3 a = ringe[k, i], b = ringe[k, j], c = ringe[k + 1, i], d = ringe[k + 1, j];
                    mesh.Triangle(a, c, b, Uv(a), Uv(c), Uv(b));
                    mesh.Triangle(b, c, d, Uv(b), Uv(c), Uv(d));
                }
                mesh.Triangle(ringe[2, i], spitze, ringe[2, j], Uv(ringe[2, i]), Uv(spitze), Uv(ringe[2, j]));
            }
            var haufen = Part(root, "Schutthaufen", x, 0f, z, 1f, 1f, 1f, tint);
            var form = mesh.ToMesh("Schutthaufen");
            haufen.GetComponent<MeshFilter>().sharedMesh = form;
            var collider = haufen.AddComponent<MeshCollider>();
            collider.convex = true;
            collider.sharedMesh = form;
            Texture(haufen, Surface.Roof, tint);
        }

        static void Absperrung(Transform parent, float x, float z, float rotY)
        {
            var a = Gruppe(parent, "Absperrung", x, 0f, z, rotY);
            foreach (float s in new[] { -1f, 1f }) Part(a, "Gitterfuß", s, .5f, 0f, .07f, 1f, .5f, Metall);
            Part(a, "Gitter", 0f, .55f, 0f, 2.2f, .06f, .06f, Metall);
            for (int i = 0; i < 6; i++)
                Part(a, "Schranke", -.92f + i * .368f, .95f, 0f, .368f, .24f, .06f, i % 2 == 0 ? Rot : Color.white, solid: true);
        }
    }
}
