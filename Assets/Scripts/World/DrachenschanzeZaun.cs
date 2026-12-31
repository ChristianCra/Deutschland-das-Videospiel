using System.Linq;
using Deutschland.Data;
using Deutschland.Vehicles;
using UnityEngine;

namespace Deutschland.World
{
    internal static class DrachenschanzeZaun
    {
        static readonly Color Frame = new Color32(92, 82, 76, 255);
        static readonly Color Bars = new Color32(115, 111, 101, 255);
        static readonly Color Rust = new Color32(126, 69, 53, 255);

        public static (GameObject damaged, GameObject fixedPanel) Build(Transform parent, MapDatabase map, TrafficDatabase traffic)
        {
            var house = map.landmarks.First(l => l.id == "drachenschanze");
            var lot = Child(parent, "Grundstückszaun Drachenschanze", Vector3.zero);
            float ground = WorldStreamer.Instance?.Landscape?.Height(house.x, house.z) ?? 0f;
            lot.SetPositionAndRotation(new Vector3(house.x, ground, house.z), Quaternion.Euler(0f, house.rotY, 0f));

            var leftFront = new Vector3(-6.5f, 0f, -6.5f);
            var rightFront = new Vector3(6.5f, 0f, -6.5f);
            var leftBack = new Vector3(-6.5f, 0f, 6.5f);
            var rightBack = new Vector3(6.5f, 0f, 6.5f);
            var gateLeft = new Vector3(-1.45f, 0f, -6.5f);
            var gateRight = new Vector3(1.45f, 0f, -6.5f);
            var breakEnd = new Vector3(4.1f, 0f, -6.5f);

            void Post(Vector3 at) => Box(lot, "Zaunpfosten", at + Vector3.up * .67f,
                new Vector3(.105f, 1.34f, .105f), Rust, true);

            void Run(Vector3 from, Vector3 to, int fields)
            {
                for (int i = 0; i < fields; i++)
                {
                    var start = Vector3.Lerp(from, to, (float)i / fields);
                    var end = Vector3.Lerp(from, to, (float)(i + 1) / fields);
                    Post(start);
                    Field(lot, "Zaunfeld", start, end, Frame, true);
                }
            }

            Run(leftFront, gateLeft, 2);
            Run(breakEnd, rightFront, 1);
            Run(rightFront, rightBack, 4);
            Run(rightBack, leftBack, 4);
            Run(leftBack, leftFront, 4);
            Post(gateLeft);
            Post(gateRight);
            StreetDetails.DrachenschanzeHof(lot, traffic);

            var repaired = Field(lot, "Repariertes Zaunfeld", gateRight, breakEnd, Frame, true);
            repaired.gameObject.SetActive(false);

            var midpoint = (gateRight + breakEnd) * .5f;
            var damaged = Child(lot, "Beschädigtes Zaunfeld", midpoint);
            float halfGap = (breakEnd.x - gateRight.x) * .5f;
            var bent = Field(damaged, "Verbogenes Gitter", new Vector3(-halfGap, 0f, 0f),
                new Vector3(-.25f, 0f, 0f), Rust, false);
            bent.localRotation = Quaternion.Euler(26f, -12f, -15f);
            var fallen = Field(damaged, "Umgestürztes Gitter", new Vector3(.10f, 0f, .30f),
                new Vector3(halfGap, 0f, .30f), Rust, false);
            fallen.localPosition += new Vector3(0f, .04f, .11f);
            fallen.localRotation = Quaternion.Euler(-80f, 12f, 0f);

            Box(damaged, "Werkzeugkasten", new Vector3(-.65f, .15f, -.62f), new Vector3(.48f, .30f, .29f),
                new Color32(167, 107, 39, 255));
            Box(damaged, "Griff", new Vector3(-.65f, .33f, -.62f), new Vector3(.19f, .06f, .07f), Frame);
            var interaction = damaged.gameObject.AddComponent<BoxCollider>();
            interaction.center = Vector3.up * .6f;
            interaction.size = new Vector3(2f * halfGap, 1.2f, .42f);
            interaction.isTrigger = true;
            return (damaged.gameObject, repaired.gameObject);
        }

        static Transform Field(Transform parent, string name, Vector3 from, Vector3 to, Color frame, bool solid)
        {
            var delta = to - from;
            float width = delta.magnitude - .07f;
            var field = Child(parent, name, (from + to) * .5f);
            field.localRotation = Quaternion.LookRotation(Vector3.Cross(delta, Vector3.up));
            foreach (float height in new[] { .18f, 1.16f })
                Box(field, "Querstrebe", Vector3.up * height, new Vector3(width, .062f, .062f), frame);
            int bars = Mathf.Max(2, Mathf.RoundToInt(width / .33f));
            for (int i = 0; i < bars; i++)
            {
                float x = Mathf.Lerp(-width * .5f, width * .5f, (i + .5f) / bars);
                Box(field, "Gitterstab", new Vector3(x, .67f, 0f), new Vector3(.036f, 1f, .036f), Bars);
            }
            if (solid)
            {
                var collider = field.gameObject.AddComponent<BoxCollider>();
                collider.center = Vector3.up * .6f;
                collider.size = new Vector3(width, 1.23f, .105f);
            }
            return field;
        }

        static Transform Child(Transform parent, string name, Vector3 position)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = position;
            return child;
        }

        static void Box(Transform parent, string name, Vector3 position, Vector3 size, Color tint, bool solid = false) =>
            VehicleFactory.Prop(parent, name, PrimitiveType.Cube, parent.TransformPoint(position), size, tint, solid);
    }
}
