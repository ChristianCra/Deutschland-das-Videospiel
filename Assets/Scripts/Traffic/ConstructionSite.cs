using Deutschland.Data;
using Deutschland.Vehicles;
using UnityEngine;

namespace Deutschland.Traffic
{
    /// <summary>
    /// Baustelle auf einer Straße. "closed": Straße gesperrt, Absperrung an beiden Enden, die KI fährt nicht hinein.
    /// "narrowed": Tempolimit runter, Baken in der Mitte. In beiden Fällen ist niemand zu sehen, der arbeitet.
    /// </summary>
    public class ConstructionSite : MonoBehaviour
    {
        public ConstructionSiteData data;

        static readonly Color Orange = new Color(1f, 0.45f, 0.05f);
        static readonly Color White = new Color(0.95f, 0.95f, 0.95f);

        public void Init(ConstructionSiteData siteData, RoadGraph graph)
        {
            data = siteData;
            var edges = graph.EdgesById(data.edgeId);
            if (edges.Count == 0) return;
            var edge = edges[0];

            foreach (var e in edges)
            {
                if (data.mode == "closed") e.closedByConstruction = true;
                else e.constructionLimit = data.speedLimit;
            }

            transform.position = Vector3.Lerp(edge.from.position, edge.to.position, 0.5f);
            Vector3 right = Vector3.Cross(Vector3.up, edge.direction);
            float half = edge.data.width * 0.5f;

            if (data.mode == "closed")
            {
                // Absperrungen 3 m hinter Anfang und vor Ende, mit Collider. Hier kommt keiner durch.
                foreach (float t in new[] { 3f / edge.length, 1f - 3f / edge.length })
                {
                    Vector3 c = Vector3.Lerp(edge.from.position, edge.to.position, Mathf.Clamp01(t));
                    var barrier = VehicleFactory.Prop(transform, "Absperrung", PrimitiveType.Cube, c + Vector3.up * 0.6f, Vector3.one, White, keepCollider: true);
                    barrier.transform.rotation = Quaternion.LookRotation(edge.direction);
                    barrier.transform.localScale = new Vector3(edge.data.width, 1.2f, 0.25f);
                    barrier.AddComponent<TrafficObstacle>();
                    VehicleFactory.Prop(transform, "Warnleuchte", PrimitiveType.Sphere, c + Vector3.up * 1.4f, Vector3.one * 0.3f, Orange);
                }
                // Ein Bagger, der sich nie bewegt.
                var bagger = VehicleFactory.Prop(transform, "Bagger", PrimitiveType.Cube, transform.position + Vector3.up * 1.2f, new Vector3(2.5f, 2.4f, 4f), new Color(0.95f, 0.75f, 0.1f), keepCollider: true);
                bagger.transform.rotation = Quaternion.LookRotation(edge.direction);
            }
            else
            {
                // Baken auf der Mittellinie.
                int count = Mathf.Max(2, Mathf.FloorToInt(edge.length / 8f));
                for (int i = 1; i < count; i++)
                {
                    Vector3 c = Vector3.Lerp(edge.from.position, edge.to.position, i / (float)count);
                    VehicleFactory.Prop(transform, "Bake", PrimitiveType.Cylinder, c + Vector3.up * 0.5f, new Vector3(0.3f, 0.5f, 0.3f), i % 2 == 0 ? Orange : White);
                }
                // Tempo-Schild an beiden Enden.
                foreach (var e in edges)
                {
                    Vector3 r = Vector3.Cross(Vector3.up, e.direction);
                    Vector3 pos = e.from.position + e.direction * 4f + r * (half + 1f);
                    VehicleFactory.Prop(transform, "Tempo-Schild", PrimitiveType.Cylinder, pos + Vector3.up * 1.1f, new Vector3(0.1f, 1.1f, 0.1f), new Color(0.5f, 0.5f, 0.5f));
                    // Beschriftung an einem eigenen, unskalierten Objekt, sonst wird der Text verzerrt.
                    var signLabel = new GameObject("Tempo-Schild Text");
                    signLabel.transform.SetParent(transform, false);
                    signLabel.transform.position = pos;
                    VehicleFactory.Label(signLabel, $"{data.speedLimit:0}", 2.4f, new Color(0.9f, 0.1f, 0.1f));
                }
            }

            var label = new GameObject("Baustellenschild");
            label.transform.SetParent(transform, false);
            label.transform.position = transform.position + right * (half + 2f);
            VehicleFactory.Label(label, $"{data.name}\n{data.sign}", 3.5f, Orange);
        }
    }
}
