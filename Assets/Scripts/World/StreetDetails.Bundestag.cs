using UnityEngine;

namespace Deutschland.World
{
    /// <summary>Portikus, Giebel, Ecktürme, Glaskuppel, Treppe und Vorplatz der Bundestag-Parodie.</summary>
    internal static partial class StreetDetails
    {
        static readonly Color Sandstein = new Color32(206, 199, 180, 255);
        static readonly Color SandsteinHell = new Color32(222, 216, 199, 255);
        static readonly Color Pflaster = new Color32(168, 162, 147, 255);

        /// <summary>Baut an den Baukörper aus map.json an (90 × 24 × 60 m, Vorderseite -Z). Nur Teile mit Collider versperren den Weg.</summary>
        internal static void Bundestag(Transform landmark)
        {
            // Über Dachhöhe liegen in map.json nur die Kuppel und das Gebälk.
            foreach (Transform part in landmark)
            {
                if (part.localPosition.y < 24f || !part.TryGetComponent<Renderer>(out var renderer)) continue;
                if (part.name.EndsWith("sphere")) renderer.sharedMaterial = WorldMaterials.Lack(new Color32(120, 168, 186, 255), .6f);
                else Texture(part.gameObject, Surface.ConcretePanels, Sandstein, 12f, 1f);
            }

            var r = new GameObject("Bundestag-Details").transform;
            r.SetParent(landmark, false);
            var sides = new[] { -1f, 1f };

            // Kuppel: Tambour, Längs- und Querrippen knapp über der Glasfläche (Ellipsoid 30 × 16 × 30 um y = 30).
            Texture(Part(r, "Tambour", 0f, 24.9f, 0f, 28f, 1.8f, 28f, Sandstein, PrimitiveType.Cylinder), Surface.ConcretePanels, Sandstein, 24f, 1f);
            for (int i = 0; i < 8; i++)
            {
                var rib = Part(r, "Kuppelrippe", 0f, 30f, 0f, 30.3f, .28f, 16.3f, Metall, PrimitiveType.Cylinder);
                rib.transform.localRotation = Quaternion.Euler(90f, i * 22.5f, 0f);
            }
            foreach (float y in new[] { 28f, 31f, 33.6f, 35.8f })
            {
                float width = 30.3f * Mathf.Sqrt(1f - Mathf.Pow((y - 30f) / 8.15f, 2f));
                Part(r, "Kuppelring", 0f, y, 0f, width, .24f, width, Metall, PrimitiveType.Cylinder);
            }
            Part(r, "Aussichtsplattform", 0f, 38.1f, 0f, 5f, .5f, 5f, Metall, PrimitiveType.Cylinder);

            // Ecktürme mit Gesims.
            foreach (float x in sides)
            foreach (float z in sides)
            {
                Gebaeude(Part(r, "Eckturm", x * 40.5f, 15f, z * 25.5f, 10f, 30f, 10f, Sandstein, solid: true),
                    new Vector3(10f, 30f, 10f), "amt", Sandstein);
                Part(r, "Turmgesims", x * 40.5f, 29.6f, z * 25.5f, 11f, .8f, 11f, SandsteinHell);
                Part(r, "Fahnenmast", x * 40.5f, 34f, z * 25.5f, .16f, 8f, .16f, Metall, PrimitiveType.Cylinder);
                Flagge(r, x * 40.5f, 36.6f, z * 25.5f, 3.6f, 2.2f);
            }

            // Treppe mit Podest: vier Stufen zu je 16 cm.
            for (int i = 0; i < 4; i++)
                Texture(Part(r, "Stufe", 0f, .08f + i * .16f, -36.4f + i * .3f, 40f - i * 1.2f, .16f, 12.8f - i * .6f, Sandstein, solid: true),
                    Surface.ConcretePanels, Pflaster, 10f, 3f);

            // Säulen tragen das Gebälk, dahinter die Eingänge.
            for (int i = 0; i < 6; i++)
            {
                float x = -15f + i * 6f;
                Texture(Part(r, "Säule", x, 12.3f, -34.4f, 2f, 22f, 2f, SandsteinHell, PrimitiveType.Cylinder, true), Surface.Plaster, SandsteinHell, 2f, 8f);
                Part(r, "Säulenfuß", x, .94f, -34.4f, 2.7f, .6f, 2.7f, Sandstein);
                Part(r, "Kapitell", x, 23.6f, -34.4f, 2.8f, .8f, 2.8f, Sandstein);
            }
            foreach (float side in sides)
                for (int i = 0; i < 3; i++)
                    Texture(Part(r, "Pilaster", side * (21.5f + i * 6f), 12f, -30.4f, 1.6f, 24f, .8f, SandsteinHell), Surface.Plaster, SandsteinHell, 1f, 8f);
            Texture(Part(r, "Portalwand", 0f, 4.3f, -30.15f, 28f, 7.4f, .3f, Sandstein), Surface.ConcretePanels, Sandstein, 6f, 2f);
            for (int i = -1; i <= 1; i++)
            {
                Part(r, "Türrahmen", i * 6f, 3.1f, -30.36f, 4.1f, 5f, .2f, SandsteinHell);
                Window(r, i * 6f, 2.95f, -30.5f, 3.4f, 4.5f);
                Part(r, "Türgriff", i * 6f, 2f, -30.68f, .5f, .7f, .08f, Warngelb);
            }

            // Giebel über dem Gebälk (Oberkante y = 28).
            var gable = new MeshBuilder();
            Vector3 links = new(-19f, 0f, -2.8f), spitze = new(0f, 7f, -2.8f), rechts = new(19f, 0f, -2.8f), tiefe = Vector3.forward * 5.6f;
            gable.Triangle(links, spitze, rechts, Vector2.zero, new Vector2(4f, 3f), new Vector2(8f, 0f));
            gable.Triangle(rechts + tiefe, spitze + tiefe, links + tiefe, Vector2.zero, new Vector2(4f, 3f), new Vector2(8f, 0f));
            var giebel = Part(r, "Giebel", 0f, 28f, -32.2f, 1f, 1f, 1f, Sandstein);
            giebel.GetComponent<MeshFilter>().sharedMesh = gable.ToMesh("Giebel Bundestag");
            Texture(giebel, Surface.Plaster, SandsteinHell);
            foreach (float side in sides)
            {
                var edge = Part(r, "Giebelgesims", side * 9.5f, 31.6f, -32.2f, 20.6f, .6f, 6.4f, Sandstein);
                edge.transform.localRotation = Quaternion.Euler(0f, 0f, -side * Mathf.Atan2(7f, 19f) * Mathf.Rad2Deg);
            }
            Part(r, "Schrifttafel", 0f, 26f, -35.05f, 36f, 2.6f, .12f, Ink);
            Sign(r, "DEM DEUTSCHEN VOLKE", 0f, 26.4f, -35.16f, .2f);
            Sign(r, "(ANTRAG IN BEARBEITUNG)", 0f, 25.2f, -35.16f, .09f);
            Part(r, "Stempel", 0f, 30.6f, -35.05f, 3f, .12f, 3f, Copper, PrimitiveType.Cylinder).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Sign(r, "§", 0f, 30.6f, -35.2f, .24f);

            // Vorplatz mit Laternen und Fahnen.
            Texture(Part(r, "Vorplatz", 0f, .03f, -50f, 44f, .06f, 15f, Pflaster), Surface.Paving, Pflaster, 14f, 5f);
            foreach (float side in sides)
            {
                Part(r, "Fahnenmast", side * 20f, 5f, -45f, .14f, 10f, .14f, Metall, PrimitiveType.Cylinder, true);
                Flagge(r, side * 20f, 8.9f, -45f, 2.7f, 1.6f);
                Part(r, "Laternenmast", side * 10f, 1.9f, -44f, .14f, 3.8f, .14f, Ink, PrimitiveType.Cylinder, true);
                Leuchte(r, side * 10f, 3.95f, -44f, .6f, new Color(1f, .93f, .72f));
            }
            Baustelle(r);
        }

        static void Flagge(Transform r, float x, float y, float z, float w, float h)
        {
            var stripes = new[] { Ink, Rot, Warngelb };
            for (int i = 0; i < stripes.Length; i++)
                Part(r, "Flagge", x + w * .5f + .08f, y + (1 - i) * h / 3f, z, w, h / 3f, .05f, stripes[i]);
        }
    }
}
