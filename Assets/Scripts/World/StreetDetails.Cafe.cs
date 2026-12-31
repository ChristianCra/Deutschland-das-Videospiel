using UnityEngine;

namespace Deutschland.World
{
    internal static partial class StreetDetails
    {
        static readonly Color CafeWood = new Color32(169, 111, 73, 255);

        internal static (GameObject counter, Renderer roof) BuildCafeInterior(Transform root, Vector3 size, Color tint, string title)
        {
            const float wall = .17f;
            const float opening = 1.74f;
            float front = -size.z * .5f;
            float width = size.x;
            float height = size.y;
            float wing = (width - opening) * .5f;

            void Wall(string name, float x, float y, float z, float w, float h, float d)
            {
                Texture(Part(root, name, x, y, z, w, h, d, tint, solid: true), Surface.Plaster, tint, 2f, 1f);
            }

            Texture(Part(root, "Holzboden Café", 0f, .045f, 0f, width, .09f, size.z, CafeWood, solid: true),
                Surface.Wood, CafeWood, 4f, 3f);
            Wall("Rückwand Café", 0f, height * .5f, -front - wall * .5f, width, height, wall);
            foreach (float side in new[] { -1f, 1f })
            {
                Wall("Seitenwand Café", side * (width - wall) * .5f, height * .5f, 0f, wall, height, size.z - wall);
                Wall("Frontwand Café", side * (opening + wing) * .5f, height * .5f, front + wall * .5f, wing, height, wall);
                Part(root, "Türrahmen Café", side * (opening * .5f - .04f), 1.18f, front - .03f, .08f, 2.19f, .14f, Ink);
                float x = side * width * .305f;
                Window(root, x, 1.31f, front, wing * .84f, 1.34f);
                Texture(Part(root, "Holzfensterbank", x, .59f, front - .13f, wing * .9f, .11f, .28f, Copper),
                    Surface.Wood, Copper);
            }

            const float lintel = 2.25f;
            Wall("Türsturz Café", 0f, (height + lintel) * .5f, front + wall * .5f, opening, height - lintel, wall);
            Part(root, "Türrahmen Café", 0f, lintel, front - .03f, opening, .13f, .14f, Ink);
            var roof = Part(root, "Café-Dach", 0f, height - .04f, 0f, width + .20f, .19f, size.z + .20f, Ink, solid: true);
            Texture(roof, Surface.Roof, Ink, 3f, 3f);
            Texture(Part(root, "Gepflasterter Eingang", 0f, .026f, front - .84f, 2.5f, .05f, 1.68f, Ivory),
                Surface.Paving, new Color32(190, 182, 170, 255), 2f, 1f);
            for (int i = 0; i < 10; i++)
            {
                var awning = Part(root, "Markisenstreifen", (i - 4.5f) * width * .083f, 2.49f, front - .46f,
                    width * .083f, .08f, .94f, i % 2 == 0 ? Copper : Ivory);
                awning.transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            }
            Part(root, "Ladenschild", 0f, height - .26f, front - .055f, width * .58f, .36f, .12f, Ink);
            Sign(root, title, 0f, height - .26f, front - .128f, .038f);

            var counter = Part(root, "Café-Theke", 0f, .53f, 1.34f, 2.75f, .88f, .53f, ClinicBlue, solid: true);
            Texture(counter, Surface.Wood, ClinicBlue, 2f, 1f);
            Part(root, "Thekenplatte", 0f, 1.01f, 1.34f, 2.9f, .09f, .64f, CafeWood);
            Part(root, "Espressomaschine", .48f, 1.25f, 1.40f, .74f, .39f, .40f, Steel);
            Part(root, "Bedienblende Espressomaschine", .48f, 1.23f, 1.19f, .65f, .23f, .035f, Ink);
            Part(root, "Espressotasse", -.22f, 1.11f, 1.17f, .10f, .115f, .10f, Ivory, PrimitiveType.Cylinder);
            Part(root, "Kaffeekarte", 0f, 2.18f, -front - .20f, 2.3f, .70f, .095f, Ink);
            Sign(root, "KAFFEE & KUCHEN", 0f, 2.18f, -front - .255f, .041f);
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side * width * .31f;
                Part(root, "Cafétischfuß", x, .45f, -.86f, .15f, .73f, .15f, Ink, PrimitiveType.Cylinder);
                Part(root, "Cafétisch", x, .82f, -.86f, .82f, .07f, .82f, CafeWood, PrimitiveType.Cylinder, true);
                Part(root, "Caféstuhl", x, .42f, -.18f, .48f, .09f, .43f, ClinicBlue);
                Part(root, "Caféstuhl", x, .22f, -.18f, .075f, .36f, .075f, Ink);
                Part(root, "Caféstuhl", x, .62f, .01f, .42f, .38f, .065f, CafeWood);
            }
            return (counter, roof.GetComponent<Renderer>());
        }

        internal static void PriceBoard(GameObject body)
        {
            var root = new GameObject("Preistafel").transform;
            root.SetParent(body.transform, false);
            root.localPosition = Vector3.down * .5f;
            root.localScale = new Vector3(1f / body.transform.localScale.x, 1f / body.transform.localScale.y,
                1f / body.transform.localScale.z);
            body.GetComponent<Renderer>().enabled = false;
            foreach (float x in new[] { -.38f, .38f })
            {
                Part(root, "Holzgestell", x, .56f, -.05f, .065f, 1.12f, .08f, CafeWood);
                var prop = Part(root, "Holzgestell", x, .53f, .12f, .065f, 1.10f, .08f, CafeWood);
                prop.transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);
            }
            Part(root, "Tafelrahmen", 0f, .80f, -.052f, .78f, .58f, .078f, CafeWood);
            Part(root, "Preisschild-Tafel", 0f, .80f, -.100f, .68f, .48f, .028f, Ink);
            Sign(root, "KAFFEE", 0f, .90f, -.12f, .026f);
            Sign(root, "PREISE", 0f, .72f, -.12f, .026f);
        }

        internal static void WestStreetVenue(Transform root, GameObject body, Vector3 size, Color tint, bool table, bool snack = false, string title = null)
        {
            if (table)
            {
                body.GetComponent<Renderer>().enabled = false;
                Texture(Part(root, "Holztisch Stammtisch", 0f, .75f, 0f, 1.70f, .10f, .82f, CafeWood), Surface.Wood, CafeWood);
                foreach (float x in new[] { -.67f, .67f })
                foreach (float z in new[] { -.30f, .30f })
                    Part(root, "Tischbein", x, .36f, z, .10f, .72f, .10f, Ink);
                foreach (float side in new[] { -1f, 1f })
                {
                    float z = side * .72f;
                    Part(root, "Sitzbank Stammtisch", 0f, .41f, z, 1.65f, .09f, .30f, CafeWood);
                    foreach (float x in new[] { -.61f, .61f })
                        Part(root, "Bankbein", x, .20f, z, .075f, .40f, .075f, Ink);
                }
                Part(root, "Spielkarten", -.2f, .806f, .09f, .10f, .012f, .15f, Ivory);
                return;
            }

            float front = -.5f * size.z;
            Texture(body, snack ? Surface.Plaster : Surface.Brick, tint, 2f, 2f);
            Part(root, "Dachvorsprung", 0f, size.y, 0f, size.x + .26f, .16f, size.z + .30f, Ink);
            Part(root, "Beschilderung", 0f, size.y - .30f, front - .08f, size.x * .84f, .36f, .14f, Ink);
            Sign(root, title ?? (snack ? "ZUR WURSTBUDE" : "KEGELKELLER"), 0f, size.y - .30f, front - .18f, .045f);
            Window(root, 0f, snack ? 1.26f : 1.02f, front, size.x * (snack ? .70f : .45f), snack ? .80f : 1.60f);
            if (snack)
                Part(root, "Ausgabetheke Imbiss", 0f, .85f, front - .15f, size.x * .76f, .10f, .38f, CafeWood);
            else
                Part(root, "Türgriff Kegelkeller", .65f, .96f, front - .14f, .13f, .095f, .12f, Ivory);
        }
    }
}
