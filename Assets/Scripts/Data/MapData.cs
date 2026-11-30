using System;
using UnityEngine;

namespace Deutschland.Data
{
    /// <summary>
    /// map.json: die 4 × 4 km Spielwelt (Phase 4).
    /// Bezirke sind Rechtecke mit einem Bau-Stil. Häuser werden daraus pro Kachel erzeugt,
    /// Wahrzeichen sind fest aus Grundformen gebaut. Koordinaten in Metern, Prototyp-Kreuzung = (0, 0).
    /// </summary>
    [Serializable]
    public class MapDatabase
    {
        public float mapSize = 4000f;
        public float mapOriginX = -2000f;
        public float mapOriginZ = -2000f;
        public float tileSize = 250f;
        public int seed = 1990;
        public MapStreamingSettings streaming = new MapStreamingSettings();
        /// <summary>Handgebaute Flächen aus der Prototyp-Szene. Dort erzeugt der Generator nichts.</summary>
        public MapRect[] handmade = new MapRect[0];
        public MapRiver river = new MapRiver();
        public MapDistrict[] districts = new MapDistrict[0];
        public BuildingStyle[] styles = new BuildingStyle[0];
        public LandmarkData[] landmarks = new LandmarkData[0];
        /// <summary>Stil für alles außerhalb der Bezirke (Felder, Wiesen).</summary>
        public string landStyle = "land";

        public int TilesPerSide => tileSize > 0 ? Mathf.CeilToInt(mapSize / tileSize) : 0;

        public Vector2Int TileOf(float x, float z) =>
            new Vector2Int(Mathf.FloorToInt((x - mapOriginX) / tileSize), Mathf.FloorToInt((z - mapOriginZ) / tileSize));

        public Rect TileRect(Vector2Int tile) =>
            new Rect(mapOriginX + tile.x * tileSize, mapOriginZ + tile.y * tileSize, tileSize, tileSize);

        public bool TileExists(Vector2Int tile) =>
            tile.x >= 0 && tile.y >= 0 && tile.x < TilesPerSide && tile.y < TilesPerSide;

        public bool Contains(float x, float z) =>
            x >= mapOriginX && z >= mapOriginZ && x <= mapOriginX + mapSize && z <= mapOriginZ + mapSize;

        /// <summary>Bezirk an einer Position. Bei Überlappung gewinnt der erste Eintrag in map.json.</summary>
        public MapDistrict DistrictAt(float x, float z)
        {
            foreach (var d in districts)
                if (d.Contains(x, z)) return d;
            return null;
        }

        public MapDistrict District(string id)
        {
            foreach (var d in districts)
                if (d.id == id) return d;
            return null;
        }

        public BuildingStyle Style(string id)
        {
            foreach (var s in styles)
                if (s.id == id) return s;
            return null;
        }

        public bool InHandmade(float x, float z, float margin)
        {
            foreach (var r in handmade)
                if (x >= r.minX - margin && x <= r.maxX + margin && z >= r.minZ - margin && z <= r.maxZ + margin) return true;
            return false;
        }

        public bool InRiver(float x, float margin) =>
            river != null && river.maxX > river.minX && x >= river.minX - margin && x <= river.maxX + margin;
    }

    [Serializable]
    public class MapStreamingSettings
    {
        /// <summary>Kacheln in diesem Radius um den Spieler sind voll geladen (Collider, Bäume, Container, Zonen).</summary>
        public int loadRadius = 1;
        /// <summary>Bis zu diesem Radius stehen nur die Häuser als zusammengefasstes Modell.</summary>
        public int lodRadius = 3;
        /// <summary>Puffer, damit Kacheln am Rand nicht ständig neu gebaut werden.</summary>
        public int unloadExtra = 1;
        /// <summary>So viele Kacheln werden pro Frame gebaut oder umgestellt.</summary>
        public int tilesPerFrame = 1;
    }

    [Serializable]
    public class MapRect
    {
        public string id;
        public float minX, minZ, maxX, maxZ;
    }

    [Serializable]
    public class MapRiver
    {
        public string name = "Rhein";
        public float minX;
        public float maxX;
        public string color = "#24546B";
        public float bankHeight = 1.2f;
    }

    [Serializable]
    public class MapDistrict
    {
        public string id;
        public string name;
        public float minX, minZ, maxX, maxZ;
        /// <summary>ID aus styles.</summary>
        public string style;
        /// <summary>Bodenfarbe als Hex.</summary>
        public string ground = "#7B8073";

        public bool Contains(float x, float z) => x >= minX && x < maxX && z >= minZ && z < maxZ;
        public Vector3 Center => new Vector3((minX + maxX) * 0.5f, 0f, (minZ + maxZ) * 0.5f);
    }

    /// <summary>
    /// Bau-Stil eines Bezirks. Der Generator legt ein Raster mit Abstand step über den Bezirk
    /// und baut auf jeder Parzelle mit Wahrscheinlichkeit fill ein Haus.
    /// </summary>
    [Serializable]
    public class BuildingStyle
    {
        public string id;
        public float step = 20f;
        public float minSize = 10f;
        public float maxSize = 16f;
        public float minHeight = 8f;
        public float maxHeight = 20f;
        public float fill = 0.7f;
        public string[] colors = new string[0];
        /// <summary>Deko auf leeren Parzellen: "baum", "container", "feld" oder leer.</summary>
        public string props = "";
        /// <summary>
        /// Fassade (Grafik): "altbau", "buero", "platte", "amt", "lager", "bauernhaus" oder leer (schlicht).
        /// Bestimmt Fensterraster und Nachtbeleuchtung.
        /// </summary>
        public string fassade = "";
        /// <summary>Dachform: "flach" oder "sattel". Satteldächer nur bis zu dachMaxHoehe Metern Gebäudehöhe.</summary>
        public string dach = "flach";
        public float dachMaxHoehe = 18f;
        /// <summary>Dachfarben (Hex). Leer: dunkles Grau.</summary>
        public string[] dachFarben = new string[0];
        /// <summary>Anteil Nadelbäume bei Baum-Deko (0–1).</summary>
        public float nadelbaeume = 0.2f;

        public bool HasBuildings => maxSize > 0f && maxHeight > 0f;
    }

    [Serializable]
    public class LandmarkData
    {
        public string id;
        public string name;
        public string district;
        public float x;
        public float z;
        public float rotY;
        public string label;
        public float labelHeight = 10f;
        /// <summary>AreaTrigger-ID für Quests ("reach_area"). Leer = keine Zone.</summary>
        public string areaId;
        public float areaSx;
        public float areaSz;
        public LandmarkPart[] parts = new LandmarkPart[0];

        /// <summary>Grundfläche in Weltkoordinaten (achsparallel, Drehung eingerechnet).</summary>
        public Rect Footprint()
        {
            float minX = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxZ = float.MinValue;
            var rot = Quaternion.Euler(0f, rotY, 0f);
            foreach (var p in parts)
            {
                var prot = Quaternion.Euler(0f, p.rotY, 0f);
                for (int cx = -1; cx <= 1; cx += 2)
                for (int cz = -1; cz <= 1; cz += 2)
                {
                    Vector3 local = new Vector3(p.x, 0f, p.z) + prot * new Vector3(cx * p.sx * 0.5f, 0f, cz * p.sz * 0.5f);
                    Vector3 w = rot * local;
                    minX = Mathf.Min(minX, x + w.x);
                    maxX = Mathf.Max(maxX, x + w.x);
                    minZ = Mathf.Min(minZ, z + w.z);
                    maxZ = Mathf.Max(maxZ, z + w.z);
                }
            }
            if (parts.Length == 0) return new Rect(x, z, 0f, 0f);
            return Rect.MinMaxRect(minX, minZ, maxX, maxZ);
        }
    }

    /// <summary>Ein Bauteil eines Wahrzeichens. Position relativ zum Wahrzeichen, y = Mitte des Bauteils.</summary>
    [Serializable]
    public class LandmarkPart
    {
        /// <summary>"cube", "cylinder", "sphere" oder "capsule".</summary>
        public string shape = "cube";
        public float x, y, z;
        public float sx = 1f, sy = 1f, sz = 1f;
        public float rotY;
        public string color = "#B0B0B0";
        public bool collider = true;
    }
}
