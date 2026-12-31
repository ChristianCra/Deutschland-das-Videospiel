using Deutschland.Vehicles;
using UnityEngine;

namespace Deutschland.World
{
    internal static class SignalHousing
    {
        static readonly Color Casing = new Color32(32, 38, 41, 255);
        static readonly Color Rim = new Color32(70, 80, 83, 255);
        static readonly Color Steel = new Color32(116, 128, 132, 255);
        internal static readonly Color Red = new Color32(244, 44, 44, 255);
        internal static readonly Color Yellow = new Color32(255, 190, 39, 255);
        internal static readonly Color Green = new Color32(45, 217, 101, 255);
        static Mesh _visor;

        internal static void Pole(Transform parent, Vector3 bottom, float height)
        {
            var origin = new GameObject("Mast").transform;
            origin.SetParent(parent, false);
            origin.SetPositionAndRotation(bottom, Quaternion.identity);
            Part(origin, "Runder Ampelmast", PrimitiveType.Cylinder, Vector3.up * (height / 2f),
                new Vector3(0.13f, height / 2f, 0.13f), Steel);
            Part(origin, "Mastfuß", PrimitiveType.Cylinder, Vector3.up * 0.075f,
                new Vector3(0.24f, 0.075f, 0.24f), Rim);
            Part(origin, "Befestigungsschelle", PrimitiveType.Cylinder, Vector3.up * (height - 0.18f),
                new Vector3(0.20f, 0.045f, 0.20f), Rim);
        }

        internal static Renderer[] Vehicle(Transform parent, Vector3 center, Vector3 forward)
        {
            var housing = Head(parent, center, forward, 1.02f);
            var lenses = new Renderer[3];
            lenses[2] = Socket(housing, 0.29f, Red);
            lenses[1] = Socket(housing, 0f, Yellow);
            lenses[0] = Socket(housing, -0.29f, Green);
            return lenses;
        }

        internal static (GameObject standing, GameObject walking) Pedestrian(Transform parent, Vector3 center, Vector3 forward)
        {
            var housing = Head(parent, center, forward, 0.73f);
            Socket(housing, 0.16f, Casing);
            Socket(housing, -0.16f, Casing);
            return (Person(housing, 0.16f, false), Person(housing, -0.16f, true));
        }

        internal static void SetLens(Renderer lens, Color color, bool lit)
        {
            if (lens == null) return;
            lens.sharedMaterial = lit ? WorldMaterials.Glow(color, color * 1.8f, alwaysOn: true) : WorldMaterials.Get(color * 0.19f);
        }

        static Transform Head(Transform parent, Vector3 center, Vector3 forward, float height)
        {
            var head = new GameObject("Signalgehäuse").transform;
            head.SetParent(parent, false);
            head.SetPositionAndRotation(center, Quaternion.LookRotation(forward));
            Part(head, "Abgerundete Rückschale", PrimitiveType.Capsule, new Vector3(0f, 0f, -0.045f),
                new Vector3(0.43f, height * 0.5f, 0.28f), Casing);
            Part(head, "Frontplatte", PrimitiveType.Capsule, new Vector3(0f, 0f, 0.015f),
                new Vector3(0.41f, height * 0.49f, 0.23f), Casing);
            return head;
        }

        static Renderer Socket(Transform housing, float height, Color color)
        {
            var p = new Vector3(0f, height, 0.13f);
            var socket = Part(housing, "Runder Linsenring", PrimitiveType.Cylinder, p,
                new Vector3(0.265f, 0.026f, 0.265f), Rim);
            socket.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var lens = Part(housing, "Signallinse", PrimitiveType.Sphere, p + Vector3.forward * 0.035f,
                new Vector3(0.218f, 0.218f, 0.075f), color * 0.19f);
            var shade = new GameObject("Gewölbte Sonnenblende", typeof(MeshFilter), typeof(MeshRenderer));
            shade.transform.SetParent(housing, false);
            shade.transform.localPosition = p + Vector3.forward * 0.027f;
            shade.GetComponent<MeshFilter>().sharedMesh = Visor();
            shade.GetComponent<MeshRenderer>().sharedMaterial = WorldMaterials.Get(Casing);
            return lens.GetComponent<Renderer>();
        }

        static Mesh Visor()
        {
            if (_visor != null) return _visor;
            var mesh = new MeshBuilder();
            const int segments = 14;
            for (int i = 0; i < segments; i++)
            {
                float a = Mathf.Lerp(-1.72f, 1.72f, i / (float)segments);
                float b = Mathf.Lerp(-1.72f, 1.72f, (i + 1f) / segments);
                Vector3 Point(float angle, float radius, bool front)
                {
                    float depth = 0.06f + Mathf.Max(0f, Mathf.Cos(angle)) * 0.11f;
                    return new Vector3(Mathf.Sin(angle) * radius, Mathf.Cos(angle) * radius, front ? depth : 0f);
                }
                mesh.Quad(Point(a, 0.141f, false), Point(b, 0.141f, false), Point(b, 0.141f, true), Point(a, 0.141f, true));
                mesh.Quad(Point(b, 0.126f, false), Point(a, 0.126f, false), Point(a, 0.126f, true), Point(b, 0.126f, true));
                mesh.Quad(Point(a, 0.126f, true), Point(a, 0.141f, true), Point(b, 0.141f, true), Point(b, 0.126f, true));
            }
            return _visor = mesh.ToMesh("Ampelblende");
        }

        static GameObject Person(Transform housing, float height, bool walking)
        {
            var symbol = new GameObject(walking ? "Gehendes Ampelmännchen" : "Stehendes Ampelmännchen");
            symbol.transform.SetParent(housing, false);
            symbol.transform.localPosition = new Vector3(0f, height, 0.205f);
            var color = walking ? Green : Red;
            var material = WorldMaterials.Glow(color, color * 2f, alwaysOn: true);
            void Bar(Vector2 a, Vector2 b, float width)
            {
                Vector2 delta = b - a;
                var limb = Part(symbol.transform, "Symbol", PrimitiveType.Capsule, (a + b) * 0.5f,
                    new Vector3(width, delta.magnitude * 0.5f + width * 0.22f, width), color);
                limb.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(-delta.x, delta.y) * Mathf.Rad2Deg);
                limb.GetComponent<Renderer>().sharedMaterial = material;
            }
            var head = Part(symbol.transform, "Kopf", PrimitiveType.Sphere, new Vector3(0f, 0.071f, 0f),
                new Vector3(0.042f, 0.042f, 0.023f), color);
            head.GetComponent<Renderer>().sharedMaterial = material;
            Bar(new Vector2(0f, 0.035f), new Vector2(0f, -0.025f), 0.027f);
            if (walking)
            {
                Bar(new Vector2(-0.037f, -0.004f), new Vector2(0.047f, 0.027f), 0.017f);
                Bar(new Vector2(0f, -0.015f), new Vector2(-0.048f, -0.073f), 0.019f);
                Bar(new Vector2(0f, -0.015f), new Vector2(0.044f, -0.075f), 0.019f);
            }
            else
            {
                Bar(new Vector2(-0.066f, 0.024f), new Vector2(0.066f, 0.024f), 0.018f);
                Bar(new Vector2(-0.012f, -0.019f), new Vector2(-0.016f, -0.076f), 0.018f);
                Bar(new Vector2(0.012f, -0.019f), new Vector2(0.016f, -0.076f), 0.018f);
            }
            return symbol;
        }

        static GameObject Part(Transform parent, string name, PrimitiveType type, Vector3 point, Vector3 scale, Color color)
        {
            var part = VehicleFactory.Prop(parent, name, type, parent.TransformPoint(point), scale, color);
            part.transform.localRotation = Quaternion.identity;
            return part;
        }
    }
}
