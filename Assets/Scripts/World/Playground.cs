using Deutschland.Data;
using UnityEngine;

namespace Deutschland.World
{
    static class Playground
    {
        internal static void Build(Transform parent, LandmarkData landmark)
        {
            var root = new GameObject("Spielplatzgeräte und Grünanlage").transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(new Vector3(landmark.x, 0.08f, landmark.z), Quaternion.Euler(0, landmark.rotY, 0));

            var wood = new Color32(137, 83, 50, 255);
            var plank = new Color32(193, 128, 74, 255);
            var steel = new Color32(60, 79, 87, 255);
            var red = new Color32(184, 67, 55, 255);
            var teal = new Color32(52, 124, 114, 255);
            var yellow = new Color32(238, 174, 53, 255);
            var rubber = new Color32(94, 122, 115, 255);
            Transform Box(string name, Vector3 p, Vector3 size, Color color, bool solid = false) =>
                WorldLife.Part(root, name, PrimitiveType.Cube, p, size, color, solid);

            void Beam(string name, Vector3 a, Vector3 b, float width, Color color, bool solid = false)
            {
                var span = b - a;
                Box(name, (a + b) * 0.5f, new Vector3(width, width, span.magnitude), color, solid)
                    .localRotation = Quaternion.LookRotation(span, Mathf.Abs(span.normalized.y) > 0.98f ? Vector3.forward : Vector3.up);
            }

            Box("Fallschutz unter den Schaukeln", new Vector3(-5.4f, 0.02f, 1.7f), new Vector3(7.7f, 0.04f, 5.3f), rubber);
            foreach (float x in new[] { -8.5f, -2.3f })
                foreach (float z in new[] { 0.15f, 3.25f })
                    Beam("A-Rahmen", new Vector3(x, 0.08f, z), new Vector3(x, 2.85f, 1.7f), 0.19f, wood, true);
            Box("Schaukelbalken", new Vector3(-5.4f, 2.85f, 1.7f), new Vector3(6.6f, 0.22f, 0.26f), red);
            foreach (float x in new[] { -6.85f, -3.95f })
            {
                Box("Schaukelsitz", new Vector3(x, 0.66f, 1.7f), new Vector3(0.78f, 0.09f, 0.37f), steel);
                foreach (float side in new[] { -0.32f, 0.32f })
                    Beam("Schaukelkette", new Vector3(x + side, 0.69f, 1.7f), new Vector3(x + side, 2.75f, 1.7f), 0.04f, steel);
            }

            Box("Fallschutz unter dem Kletterturm", new Vector3(4.6f, 0.025f, 0.3f), new Vector3(5.2f, 0.05f, 10.1f), rubber);
            foreach (float x in new[] { 3.45f, 5.75f })
                foreach (float z in new[] { 1.25f, 3.45f })
                    Box("Turmpfosten", new Vector3(x, 1.64f, z), new Vector3(0.2f, 3.28f, 0.2f), wood, true);
            Box("Podest", new Vector3(4.6f, 1.78f, 2.35f), new Vector3(2.6f, 0.20f, 2.45f), plank, true);
            foreach (float x in new[] { 3.48f, 5.72f })
            {
                Box("Seitengeländer", new Vector3(x, 2.17f, 2.35f), new Vector3(0.18f, 0.46f, 2.15f), teal, true);
                Box("Handlauf", new Vector3(x, 2.45f, 2.35f), new Vector3(0.23f, 0.12f, 2.35f), yellow);
            }
            foreach (int side in new[] { -1, 1 })
            {
                Box("Giebeldach", new Vector3(4.6f + side * 0.72f, 3.29f, 2.35f), new Vector3(1.65f, 0.16f, 2.95f), red)
                    .localRotation = Quaternion.Euler(0, 0, -side * 27f);
                Beam("Rutschenrand", new Vector3(4.6f + side * 0.7f, 0.43f, -3.7f),
                    new Vector3(4.6f + side * 0.7f, 1.98f, 1.18f), 0.17f, yellow, true);
            }
            var slideStart = new Vector3(4.6f, 0.28f, -3.7f);
            var slideEnd = new Vector3(4.6f, 1.84f, 1.18f);
            Box("Rutschbahn", (slideStart + slideEnd) * 0.5f, new Vector3(1.52f, 0.13f, (slideEnd - slideStart).magnitude), yellow, true)
                .localRotation = Quaternion.LookRotation(slideEnd - slideStart);
            for (int step = 0; step < 7; step++)
            {
                float height = 0.27f * (step + 1);
                Box("Treppe", new Vector3(4.6f, height * 0.5f, 5.57f - step * 0.34f),
                    new Vector3(1.18f, height, 0.36f), plank, true);
            }

            Box("Sandfläche", new Vector3(-5.2f, 0.085f, -5.35f), new Vector3(4.4f, 0.17f, 3.1f), new Color32(230, 193, 124, 255));
            foreach (int side in new[] { -1, 1 })
            {
                Box("Sandkastenrand", new Vector3(-5.2f + side * 2.25f, 0.19f, -5.35f), new Vector3(0.21f, 0.36f, 3.3f), wood);
                Box("Sandkastenrand", new Vector3(-5.2f, 0.19f, -5.35f + side * 1.62f), new Vector3(4.52f, 0.36f, 0.21f), wood);
            }
            WorldLife.Part(root, "Eimer", PrimitiveType.Cylinder, new Vector3(-5.6f, 0.29f, -5.15f), new Vector3(0.28f, 0.12f, 0.28f), teal);
            Box("Schaufel", new Vector3(-4.8f, 0.20f, -5.1f), new Vector3(0.11f, 0.055f, 0.43f), red)
                .localRotation = Quaternion.Euler(0, 32f, 0);

            foreach (float x in new[] { -9.1f, 8.65f })
            {
                Box("Bankauflage", new Vector3(x, 0.52f, -6.8f), new Vector3(2.3f, 0.15f, 0.58f), plank, true);
                Box("Banklehne", new Vector3(x, 0.90f, -7.05f), new Vector3(2.3f, 0.26f, 0.1f), wood);
                foreach (float side in new[] { -0.8f, 0.8f })
                    Box("Bankfuß", new Vector3(x + side, 0.24f, -6.8f), new Vector3(0.14f, 0.48f, 0.42f), steel);
            }
            WorldLife.Part(root, "Papierkorb", PrimitiveType.Cylinder, new Vector3(10.6f, 0.41f, -6.8f),
                new Vector3(0.48f, 0.41f, 0.48f), steel, true);

            var leaf = new Color32(81, 122, 62, 255);
            var tips = new Color32(114, 149, 74, 255);
            Box("Pflanzstreifen", new Vector3(0, 0.025f, 8.2f), new Vector3(23f, 0.05f, 2.25f), new Color32(104, 132, 75, 255));
            for (int i = 0; i < 13; i++)
            {
                float x = -10.8f + i * 1.8f;
                WorldLife.Part(root, "Heckenlaub", PrimitiveType.Sphere, new Vector3(x, 0.53f, 8.8f),
                    new Vector3(2.2f, 1.04f + i % 3 * 0.22f, 1.37f), i % 3 == 0 ? tips : leaf);
            }
            foreach (float x in new[] { -11.2f, 10.6f })
            {
                WorldLife.Part(root, "Baumstamm", PrimitiveType.Cylinder, new Vector3(x, 1.49f, 8.1f),
                    new Vector3(0.3f, 1.49f, 0.3f), wood, true);
                WorldLife.Part(root, "Baumkrone", PrimitiveType.Sphere, new Vector3(x, 3.2f, 8.1f), new Vector3(3.2f, 2.5f, 3f), leaf);
                WorldLife.Part(root, "Baumkrone", PrimitiveType.Sphere, new Vector3(x + 0.65f, 3.92f, 8.1f), new Vector3(2.15f, 2.1f, 2.12f), tips);
            }

            WorldLife.AddAnimal(root, new Vector3(-3.2f, 0.01f, -8.1f), new Vector3(1.5f, 0.01f, -7.55f), false, 1f);
            WorldLife.AddAnimal(root, new Vector3(1.1f, 0.01f, -7.15f), new Vector3(-2.2f, 0.01f, -8.7f), false, 5f);
            WorldLife.AddAnimal(root, new Vector3(0.3f, 0.01f, 7.3f), new Vector3(8.7f, 0.01f, 6.9f), true, 3f);
        }
    }
}
