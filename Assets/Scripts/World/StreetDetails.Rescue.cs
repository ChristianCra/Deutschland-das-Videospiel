using UnityEngine;

namespace Deutschland.World
{
    internal static partial class StreetDetails
    {
        static readonly Color ClinicStone = new Color32(213, 221, 218, 255);
        static readonly Color ClinicBlue = new Color32(40, 85, 100, 255);
        static readonly Color FireBrick = new Color32(180, 95, 78, 255);
        static readonly Color Steel = new Color32(126, 145, 153, 255);
        static readonly Color Marking = new Color32(249, 203, 79, 255);

        internal static void Klinikum(Transform root, GameObject shell)
        {
            Texture(shell, Surface.ConcretePanels, ClinicStone, 7f, 4f);
            var windows = WorldMaterials.Facade("klinikum", new Color32(220, 229, 228, 255));
            FacadePanel(root, new Vector3(0f, 13.15f, -13.017f), 0f, 45.6f, 17.5f, 15, windows);
            FacadePanel(root, new Vector3(0f, 13.15f, 13.017f), 180f, 45.6f, 17.5f, 15, windows);
            FacadePanel(root, new Vector3(-23.017f, 13.15f, 0f), 90f, 25.6f, 17.5f, 8, windows);
            FacadePanel(root, new Vector3(23.017f, 13.15f, 0f), -90f, 25.6f, 17.5f, 8, windows);

            foreach (float y in new[] { 4.42f, 7.93f, 11.43f, 14.93f, 18.43f })
                Part(root, "Geschossblende Klinikum", 0f, y, -13.09f, 46.14f, .20f, .22f, ClinicBlue);

            Texture(Part(root, "Dachbahn Klinikum", 0f, 22.61f, 0f, 46.8f, .02f, 26.8f, ClinicStone),
                Surface.Roof, new Color32(140, 157, 162, 255), 8f, 5f);
            RoofEdge(root, 23.2f, 13.2f, 22.94f, ClinicBlue);
            Ventilation(root, -15.5f, 22.61f, 7f);
            Ventilation(root, 15.5f, 22.61f, 7f);

            Part(root, "Namensschild Klinikum", 0f, 23.56f, -12.36f, 22.4f, 1.66f, .18f, ClinicBlue);
            Sign(root, "KLINIKUM ST. WARTEZIMMER", 0f, 23.58f, -12.48f, .19f);
            Part(root, "Blende Notaufnahme", 14f, 3.19f, -17.04f, 11.9f, .78f, .17f,
                new Color32(156, 47, 49, 255));
            Sign(root, "NOTAUFNAHME", 14f, 3.19f, -17.15f, .101f);
            GlazedDoor(root, 14f, 1.37f, -13.14f, 5.1f, 2.71f);
            Window(root, 8.5f, 1.87f, -13.08f, 3.55f, 1.84f);
            Window(root, 20f, 1.87f, -13.08f, 3.1f, 1.84f);
            foreach (float x in new[] { 10.55f, 17.45f })
                WallLight(Part(root, "Vordachleuchte Notaufnahme", x, 2.77f, -15.9f, 1.52f, .13f, .28f, Ivory),
                    Ivory, new Color(.85f, .83f, .68f));
            Part(root, "Sockel Notaufnahme", 14f, .023f, -15f, 7.2f, .044f, 3.9f, ClinicStone);
        }

        internal static void Helipad(Transform hospital, GameObject pad, Vector3 surface)
        {
            pad.name = "Textur Landefläche";
            Texture(pad, Surface.Roof, new Color32(93, 110, 117, 255), 2f, 2f);
            var root = new GameObject("Hubschrauberlandeplatz").transform;
            root.SetParent(hospital, false);
            root.localPosition = surface;
            foreach (float side in new[] { -1f, 1f })
            {
                Part(root, "H Landefläche", side * 1.65f, .006f, 0f, .46f, .013f, 5.2f, Marking);
                Part(root, "Landeflächenrand", 0f, .006f, side * 5.55f, 11.1f, .012f, .15f, Marking);
                Part(root, "Landeflächenrand", side * 5.55f, .006f, 0f, .15f, .012f, 11.1f, Marking);
                foreach (float z in new[] { -5.65f, 5.65f })
                    WallLight(Part(root, "Bodenleuchte Helipad", side * 5.65f, .06f, z, .24f, .12f, .24f, Marking),
                        Marking, new Color(.78f, .46f, .13f));
            }
            Part(root, "H Landefläche", 0f, .006f, 0f, 3.25f, .013f, .46f, Marking);
        }

        internal static void Feuerwache(Transform root, GameObject shell)
        {
            Texture(shell, Surface.Brick, FireBrick, 15f, 5f);
            Texture(Part(root, "Dachbahn Feuerwache", 0f, 9.609f, 0f, 30.8f, .018f, 18.8f, Steel),
                Surface.Roof, Steel, 5f, 4f);
            RoofEdge(root, 15.31f, 9.31f, 9.71f, Ink);
            Part(root, "Schildträger Feuerwache", 0f, 10.5f, -8.38f, 14.7f, 2.12f, .19f, Ink);
            Sign(root, "FEUERWACHE", -1.6f, 10.5f, -8.5f, .205f);
            Part(root, "Notruf-Tafel", 5.65f, 10.5f, -8.51f, 2.55f, 1.48f, .095f,
                new Color32(153, 39, 43, 255));
            Sign(root, "112", 5.65f, 10.5f, -8.58f, .19f);
            Texture(Part(root, "Gepflasterter Vorplatz", 0f, .061f, -14f, 29.98f, .002f, 9.98f, Steel),
                Surface.Paving, new Color32(158, 162, 163, 255), 8f, 3f);

            for (int bay = 0; bay < 3; bay++)
            {
                float x = (bay - 1) * 9f;
                Part(root, "Torrahmen Feuerwache", x, 2.81f, -9.19f, 6.12f, 5.63f, .21f, Ink);
                Texture(Part(root, "Lamellentor " + (bay + 1), x, 2.79f, -9.32f, 5.77f, 5.39f, .12f, Steel),
                    Surface.RollerDoor, Steel, 1f, 4f);
                for (int pane = -1; pane <= 1; pane++)
                {
                    float paneX = x + pane * 1.67f;
                    Part(root, "Rahmen Torfenster", paneX, 3.51f, -9.41f, 1.40f, .60f, .08f, Ink);
                    var glass = Part(root, "Glas Torfenster", paneX, 3.51f, -9.46f, 1.26f, .46f, .035f, Glass);
                    glass.GetComponent<Renderer>().sharedMaterial = WorldMaterials.Lack(Glass, .30f);
                }
                Part(root, "Schild Tor-Nummer", x, 6.04f, -9.17f, 1.35f, .78f, .16f, Ink);
                Sign(root, "0" + (bay + 1), x, 6.03f, -9.27f, .091f);
                WallLight(Part(root, "Außenleuchte Feuerwache", x, 6.58f, -9.28f, .92f, .24f, .40f, Ivory),
                    Ivory, new Color(.82f, .67f, .43f));
                Part(root, "Haltelinie Vorplatz", x, .065f, -18.18f, 5.25f, .005f, .11f, Marking);
            }

            var sideWindows = WorldMaterials.Facade("amt", new Color32(210, 170, 147, 255));
            FacadePanel(root, new Vector3(-15.012f, 5.8f, 0f), 90f, 16.8f, 4.0f, 4, sideWindows, 1);
            FacadePanel(root, new Vector3(15.012f, 5.8f, -2.0f), -90f, 12.8f, 4.0f, 3, sideWindows, 1);
            Ventilation(root, -10.6f, 9.62f, 5.15f);
        }

        static void FacadePanel(Transform root, Vector3 position, float yaw, float width, float height, int bays,
            Material material, int floors = 5)
        {
            var plane = Part(root, "Fensterfassade", position.x, position.y, position.z, width, height, 1f, Color.white,
                PrimitiveType.Quad);
            plane.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var renderer = plane.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            var properties = new MaterialPropertyBlock();
            properties.SetVector("_MainTex_ST", new Vector4(bays / 8f, floors / 8f, 0f, 0f));
            renderer.SetPropertyBlock(properties);
        }

        static void RoofEdge(Transform root, float halfWidth, float halfDepth, float y, Color tint)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                Part(root, "Dachkante", 0f, y, halfDepth * side, halfWidth * 2f + .2f, .22f, .22f, tint);
                Part(root, "Dachkante", halfWidth * side, y, 0f, .22f, .22f, halfDepth * 2f, tint);
            }
        }

        static void Ventilation(Transform root, float x, float baseY, float z)
        {
            Part(root, "Lüftung Dach", x, baseY + .61f, z, 3.1f, 1.22f, 1.72f, Steel);
            Texture(Part(root, "Lüftungsgitter", x, baseY + .61f, z - .87f, 2.72f, .88f, .07f, Ink),
                Surface.RollerDoor, Ink);
            Part(root, "Abdeckung Lüftung", x, baseY + 1.26f, z, 3.20f, .12f, 1.81f, ClinicStone);
        }

        static void GlazedDoor(Transform root, float x, float y, float z, float w, float h)
        {
            Window(root, x, y, z, w, h);
            Part(root, "Griffleiste Notaufnahme", x, y - .29f, z - .135f, w * .84f, .064f, .08f, ClinicStone);
        }

        static void WallLight(GameObject light, Color baseColor, Color emission)
        {
            light.GetComponent<Renderer>().sharedMaterial = WorldMaterials.Glow(baseColor, emission);
        }
    }
}
