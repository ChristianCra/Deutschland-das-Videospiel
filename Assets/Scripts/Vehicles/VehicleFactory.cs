using Deutschland.Data;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Vehicles
{
    /// <summary>
    /// Baut Graybox-Fahrzeuge zur Laufzeit aus world.json, damit Verkehr ohne Prefabs funktioniert.
    /// Später können hier echte Modelle pro Fahrzeugklasse eingehängt werden.
    /// </summary>
    public static class VehicleFactory
    {
        static PhysicsMaterial _noFriction;

        static PhysicsMaterial NoFriction
        {
            get
            {
                if (_noFriction == null)
                {
                    _noFriction = new PhysicsMaterial("Fahrzeug ohne Reibung")
                    {
                        dynamicFriction = 0f,
                        staticFriction = 0f,
                        bounciness = 0.05f,
                        frictionCombine = PhysicsMaterialCombine.Minimum
                    };
                }
                return _noFriction;
            }
        }

        public static Vehicle Create(VehicleData data, OwnedVehicle record, VehicleMode mode, Vector3 position, float rotY, Transform parent = null, string parkedId = null)
        {
            var root = new GameObject(mode == VehicleMode.Ai ? $"KI {data.name}" : data.name);
            if (parent != null) root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(new Vector3(position.x, Mathf.Max(position.y, 0.05f), position.z), Quaternion.Euler(0f, rotY, 0f));

            var rb = root.AddComponent<Rigidbody>();
            rb.mass = Mathf.Max(100f, data.masse);
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            rb.linearDamping = 0f;
            rb.angularDamping = 5f;
            rb.centerOfMass = new Vector3(0f, 0.3f, 0f);

            var col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(data.breite, data.hoehe - 0.05f, data.laenge);
            col.center = new Vector3(0f, 0.05f + (data.hoehe - 0.05f) / 2f, 0f);
            col.sharedMaterial = NoFriction;

            Color paint = ParseColor(data.farbe, Color.gray);
            // Grafik: Modell aus einem Asset-Paket (grafik.json → modelle, id "fahrzeug_{id}"), sonst die eingebaute Form.
            if (!World.AssetPacks.TrySpawn("fahrzeug_" + data.id, root.transform, Vector3.zero, 0f, new Vector3(data.breite, data.hoehe, data.laenge)))
                BuildBody(root.transform, data, paint);
            AddLights(root.transform, data);

            var vehicle = root.AddComponent<Vehicle>();
            vehicle.Setup(data, record ?? new OwnedVehicle { vehicleId = data.id, fuel = data.tankLiter * 0.6f }, mode, parkedId);
            return vehicle;
        }

        static void BuildBody(Transform root, VehicleData d, Color paint)
        {
            float L = d.laenge, W = d.breite, H = d.hoehe;
            Color glass = new Color(0.18f, 0.22f, 0.28f);
            Color tyre = new Color(0.08f, 0.08f, 0.08f);
            float wheelR = 0.35f;

            switch (d.id)
            {
                case "lkw":
                    Part(root, "Fahrerhaus", new Vector3(0, 0.35f + (H - 0.35f) / 2f, L * 0.5f - 1.1f), new Vector3(W, H - 0.35f, 2.2f), paint);
                    Part(root, "Frontscheibe", new Vector3(0, H * 0.7f, L * 0.5f + 0.01f), new Vector3(W * 0.85f, H * 0.3f, 0.05f), glass);
                    Part(root, "Ladefläche", new Vector3(0, 0.6f + (H - 0.6f) / 2f, -1.2f), new Vector3(W, H - 0.6f, L - 2.5f), new Color(0.85f, 0.85f, 0.82f));
                    wheelR = 0.5f;
                    break;
                case "lieferwagen":
                    Part(root, "Kasten", new Vector3(0, 0.3f + (H - 0.3f) / 2f, -0.2f), new Vector3(W, H - 0.3f, L - 0.6f), paint);
                    Part(root, "Motorhaube", new Vector3(0, 0.3f + 0.45f, L * 0.5f - 0.35f), new Vector3(W, 0.9f, 0.7f), paint);
                    Part(root, "Frontscheibe", new Vector3(0, H * 0.72f, L * 0.5f - 0.69f), new Vector3(W * 0.9f, H * 0.3f, 0.05f), glass);
                    break;
                case "traktor":
                    Part(root, "Motor", new Vector3(0, 0.9f, L * 0.2f), new Vector3(W * 0.45f, 0.9f, L * 0.55f), paint);
                    Part(root, "Kabine", new Vector3(0, 1.1f + (H - 1.1f) / 2f, -L * 0.2f), new Vector3(W * 0.7f, H - 1.1f, L * 0.4f), glass);
                    Part(root, "Dach", new Vector3(0, H - 0.05f, -L * 0.2f), new Vector3(W * 0.75f, 0.1f, L * 0.45f), paint);
                    Wheel(root, new Vector3(-W * 0.42f, 0.8f, -L * 0.22f), 0.8f, 0.5f, tyre);
                    Wheel(root, new Vector3(W * 0.42f, 0.8f, -L * 0.22f), 0.8f, 0.5f, tyre);
                    Wheel(root, new Vector3(-W * 0.35f, 0.45f, L * 0.35f), 0.45f, 0.3f, tyre);
                    Wheel(root, new Vector3(W * 0.35f, 0.45f, L * 0.35f), 0.45f, 0.3f, tyre);
                    return;
                default:
                    // Kleinwagen, Limousine, SUV, Polizei, Taxi: Unterbau plus Kabine.
                    float chassisH = H * 0.5f;
                    Part(root, "Karosserie", new Vector3(0, 0.25f + chassisH / 2f, 0), new Vector3(W, chassisH, L), paint);
                    float cabinH = H - 0.25f - chassisH;
                    Part(root, "Kabine", new Vector3(0, 0.25f + chassisH + cabinH / 2f, -L * 0.05f), new Vector3(W * 0.9f, cabinH, L * 0.5f), glass);
                    if (d.id == "polizei")
                    {
                        Part(root, "Streifen", new Vector3(0, 0.25f + chassisH * 0.5f, 0), new Vector3(W + 0.02f, 0.18f, L * 0.9f), new Color(0.1f, 0.25f, 0.65f));
                        Part(root, "Blaulicht", new Vector3(0, H + 0.08f, -L * 0.05f), new Vector3(W * 0.6f, 0.16f, 0.3f), new Color(0.15f, 0.35f, 1f));
                    }
                    else if (d.id == "taxi")
                    {
                        var sign = Part(root, "Taxischild", new Vector3(0, H + 0.12f, -L * 0.05f), new Vector3(0.6f, 0.22f, 0.25f), new Color(1f, 0.85f, 0.1f));
                        sign.name = "TAXI";
                    }
                    else if (d.id == "mastang")
                    {
                        // Zwei weiße Rennstreifen über Haube, Dach und Heck.
                        foreach (float x in new[] { -0.18f, 0.18f })
                        {
                            Part(root, "Rennstreifen", new Vector3(x, 0.25f + chassisH + 0.01f, 0), new Vector3(0.16f, 0.02f, L * 0.98f), Color.white);
                            Part(root, "Rennstreifen Dach", new Vector3(x, H + 0.01f, -L * 0.05f), new Vector3(0.16f, 0.02f, L * 0.5f), Color.white);
                        }
                    }
                    break;
            }

            float axle = L * 0.5f - Mathf.Max(0.6f, L * 0.18f);
            foreach (float side in new[] { -1f, 1f })
            {
                Wheel(root, new Vector3(side * W * 0.5f, wheelR, axle), wheelR, 0.25f, tyre);
                Wheel(root, new Vector3(side * W * 0.5f, wheelR, -axle), wheelR, 0.25f, tyre);
            }
        }

        static readonly Color Headlight = new Color(1f, 0.97f, 0.88f);
        static readonly Color HeadlightGlow = new Color(2.2f, 2.1f, 1.8f);
        static readonly Color Taillight = new Color(0.6f, 0.05f, 0.05f);
        static readonly Color TaillightGlow = new Color(1.8f, 0.1f, 0.08f);

        /// <summary>Scheinwerfer und Rücklichter. Leuchten nachts (über den Tag-Nacht-Wechsel), tagsüber leicht.</summary>
        static void AddLights(Transform root, VehicleData d)
        {
            float L = d.laenge, W = d.breite;
            float y = d.id == "traktor" ? 1.2f : 0.25f + d.hoehe * 0.25f;
            var front = World.WorldMaterials.Glow(Headlight, HeadlightGlow, alwaysOn: true);
            var back = World.WorldMaterials.Glow(Taillight, TaillightGlow, alwaysOn: true);
            foreach (float side in new[] { -1f, 1f })
            {
                LightPart(root, "Scheinwerfer", new Vector3(side * W * 0.32f, y, L * 0.5f + 0.01f), new Vector3(W * 0.2f, 0.14f, 0.04f), front);
                LightPart(root, "Rücklicht", new Vector3(side * W * 0.38f, y, -L * 0.5f - 0.01f), new Vector3(W * 0.14f, 0.12f, 0.04f), back);
            }
        }

        static void LightPart(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        static GameObject Part(Transform parent, string name, Vector3 localPos, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            // Gemeinsames Material pro Farbe: weniger Materialien, matter Look wie die Stadt.
            go.GetComponent<Renderer>().sharedMaterial = World.WorldMaterials.Get(color);
            return go;
        }

        static void Wheel(Transform parent, Vector3 localPos, float radius, float width, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "Rad";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            go.transform.localScale = new Vector3(radius * 2f, width / 2f, radius * 2f);
            go.GetComponent<Renderer>().sharedMaterial = World.WorldMaterials.Get(color);
        }

        public static Color ParseColor(string hex, Color fallback) =>
            !string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out var c) ? c : fallback;

        /// <summary>Kleines Graybox-Objekt ohne Collider, z. B. für Schilder und Pylonen.</summary>
        public static GameObject Prop(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Color color, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = World.WorldMaterials.Get(color);
            return go;
        }

        public static NameTag Label(GameObject go, string text, float height, Color color)
        {
            var tag = go.AddComponent<NameTag>();
            tag.text = text;
            tag.height = height;
            tag.color = color;
            return tag;
        }
    }
}
