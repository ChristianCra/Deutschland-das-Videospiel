using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Vehicles;
using UnityEngine;

namespace Deutschland.World
{
    /// <summary>
    /// Zeigt einen Quader aus der Prototyp-Szene als Haus mit Fassade und Dach.
    /// Der Quader bleibt als Kollision, nur sein Renderer geht aus.
    /// </summary>
    public class FassadenHaus : MonoBehaviour
    {
        public string styleId = "innenstadt";
        public int colorIndex;
        Transform _facade;

        void Start()
        {
            var map = GameManager.Instance?.Database?.Map;
            var style = map?.Style(styleId);
            if (style == null || style.colors.Length == 0) return; // Ohne Stil bleibt der Quader sichtbar.

            var size = transform.lossyScale;
            var content = new TileGenerator.TileContent();
            content.buildings.Add(new TileGenerator.Building
            {
                center = transform.position - Vector3.up * (size.y * 0.5f),
                size = size,
                colorIndex = colorIndex,
                styleId = styleId
            });
            var root = new GameObject(name + " (Fassade)").transform;
            _facade = root;
            root.SetParent(transform.parent, false);
            CityMesher.Buildings(content, map,
                (_, i) => VehicleFactory.ParseColor(style.colors[i % style.colors.Length], Color.gray),
                root, new List<Collider>(), detailed: true);
            GetComponent<Renderer>().enabled = false;
        }

        void OnDestroy()
        {
            if (_facade == null) return;
            foreach (var filter in _facade.GetComponentsInChildren<MeshFilter>())
                if (filter.sharedMesh != null) Destroy(filter.sharedMesh);
            Destroy(_facade.gameObject);
        }
    }
}
