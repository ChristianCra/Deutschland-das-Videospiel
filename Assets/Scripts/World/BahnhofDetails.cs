using UnityEngine;

namespace Deutschland.World
{
    internal static partial class StreetDetails
    {
        internal static void RailwayStation(Transform root, string id, string name)
        {
            bool main = id == "hauptbahnhof";
            bool regional = id == "regionalbahnhof";
            float front = main ? 20f : regional ? 21f : 5f;
            float height = main ? 21f : regional ? 8f : 6f;
            float width = main ? 48f : regional ? 40f : 20f;
            float depth = main ? 40f : regional ? 12f : 10f;
            var facade = new GameObject("Bahnhofsfront").transform;
            facade.SetParent(root, false);
            facade.localPosition = Vector3.forward * front;
            facade.localRotation = Quaternion.Euler(0f, 180f, 0f);

            var sandstone = new Color32(189, 168, 138, 255);
            var roof = new Color32(59, 78, 86, 255);
            float doorHeight = main ? 5.2f : 2.8f;
            float doorWidth = main ? 4.1f : 2.2f;
            int columns = main ? 5 : 2;
            for (int i = 0; i < columns; i++)
            {
                float x = (i - (columns - 1) * 0.5f) * width * 0.15f;
                Window(facade, x, doorHeight * 0.5f, 0f, doorWidth, doorHeight);
                Window(facade, x, height * 0.64f, 0f, width * 0.105f, height * 0.29f);
            }

            Part(facade, "Sandsteingesims", 0f, height - 0.25f, 0f, width + 0.4f, 0.65f, 0.55f, sandstone);
            Part(facade, "Bahnhofsschild", 0f, height * 0.83f, -0.22f, width * 0.64f, height * 0.14f, 0.4f, Ink);
            Sign(facade, name.ToUpperInvariant(), 0f, height * 0.83f, -0.44f, main ? 0.20f : regional ? 0.084f : 0.063f);
            Part(root, "Hallendach", 0f, height + 0.35f, front - depth * 0.5f, width + 1.4f, 0.8f, depth + 1.4f, roof);

            if (!main) return;

            foreach (float side in new[] { -1f, 1f })
            {
                Part(facade, "Seitenflügeldach", side * 52f, 14.22f, 20f, 56.8f, 0.6f, 33f, roof);
                Part(facade, "Sockel", side * 52f, 0.72f, 4f, 56f, 1.44f, 0.4f, sandstone);
                for (int bay = 0; bay < 6; bay++)
                {
                    float x = side * (29f + bay * 8.15f);
                    Window(facade, x, 5f, 4f, 4.5f, 4.8f);
                    Window(facade, x, 10.2f, 4f, 4.5f, 3.2f);
                }
                Part(root, "Dachfirst", 0f, 22.94f, side * 9.9f, 48.8f, 0.75f, 21f, roof)
                    .transform.localRotation = Quaternion.Euler(side * 9f, 0f, 0f);
            }

            Part(root, "Turmgesims", -70f, 37.7f, 0f, 14.5f, 0.5f, 14.5f, sandstone);
            Part(root, "Turmdach", -70f, 38.1f, 0f, 14.6f, 0.65f, 14.6f, roof);
            Part(facade, "Bahnhofsuhr", 70f, 32f, 12.9f, 3.5f, 0.26f, 3.5f, Ivory,
                PrimitiveType.Cylinder).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Part(facade, "Minutenzeiger", 70f, 32.43f, 12.735f, 0.14f, 1.05f, 0.08f, Ink);
            Part(facade, "Stundenzeiger", 70.34f, 32f, 12.735f, 0.78f, 0.17f, 0.08f, Ink);

            for (int bay = -3; bay <= 3; bay++)
                Window(root, bay * 6.1f, 10.1f, -20f, 4.3f, 5.2f);
            foreach (float side in new[] { -1f, 1f })
            {
                for (int bay = 0; bay < 6; bay++)
                    Window(root, side * (29f + bay * 8.15f), 7.1f, -16f, 4.5f, 4.4f);

                var endWall = new GameObject("Stirnseite").transform;
                endWall.SetParent(root, false);
                endWall.localPosition = Vector3.right * (side * 80f);
                endWall.localRotation = Quaternion.Euler(0f, side * -90f, 0f);
                for (int bay = -1; bay <= 1; bay++)
                    Window(endWall, bay * 8f, 7.1f, 0f, 4.5f, 4.4f);
            }

            for (int bay = -3; bay <= 3; bay++)
                Part(root, "Bahnsteigdachstütze", bay * 21f, 2.88f, -36f, 0.45f, 5.5f, 0.45f, roof);
            Part(root, "Bahnsteigdach", 0f, 5.65f, -36f, 135f, 0.40f, 10f, roof);
            Part(root, "Bahnsteigkante", 0f, 0.187f, -55.4f, 162f, 0.018f, 0.18f, Ivory);
        }
    }
}
