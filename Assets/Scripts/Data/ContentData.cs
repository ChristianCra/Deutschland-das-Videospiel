using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deutschland.Data
{
    /// <summary>
    /// content.json: wo Figuren, Quest-Zonen und Quest-Objekte in der offenen Welt stehen (Phase 5).
    /// Der ContentSpawner baut daraus beim Start die Szene, der Bezirks-Generator lässt dort Platz.
    /// </summary>
    [Serializable]
    public class ContentDatabase
    {
        /// <summary>IDs, die die handgebaute Prototyp-Szene schon mitbringt. Nur für die Datenprüfung.</summary>
        public SceneIds szene = new SceneIds();
        public NpcPlacement[] npcs = new NpcPlacement[0];
        public AreaPlacement[] areas = new AreaPlacement[0];
        public ObjectPlacement[] objects = new ObjectPlacement[0];

        /// <summary>Grundflächen aller Inhalte, damit dort keine generierten Häuser stehen.</summary>
        public List<Rect> Footprints(float margin)
        {
            var list = new List<Rect>();
            foreach (var n in npcs) list.Add(new Rect(n.x - 2f - margin, n.z - 2f - margin, 4f + margin * 2f, 4f + margin * 2f));
            foreach (var a in areas) list.Add(new Rect(a.x - a.sx * 0.5f - margin, a.z - a.sz * 0.5f - margin, a.sx + margin * 2f, a.sz + margin * 2f));
            foreach (var o in objects)
                foreach (var p in o.Positions())
                {
                    float r = Mathf.Max(o.sx, o.sz) * 0.75f + margin;
                    list.Add(new Rect(p.x - r, p.y - r, r * 2f, r * 2f));
                }
            return list;
        }
    }

    [Serializable]
    public class SceneIds
    {
        public string[] areas = new string[0];
        public string[] events = new string[0];
        public string[] items = new string[0];
        public string[] npcs = new string[0];
    }

    [Serializable]
    public class NpcPlacement
    {
        public string characterId;
        public float x, z, rotY;
        public string color = "#B08A60";
    }

    [Serializable]
    public class AreaPlacement
    {
        public string areaId;
        /// <summary>Wird beim Betreten eingeblendet. Leer = still.</summary>
        public string name;
        public float x, z;
        public float sx = 20f, sz = 20f;
    }

    [Serializable]
    public class MapPoint
    {
        public float x, z;
    }

    /// <summary>
    /// Ein Quest-Objekt. kind "objekt" = WorldInteractable, "gluecksrad" = Glücksrad im Casino.
    /// copies Stück werden im Kreis mit Radius spread verteilt, oder genau an positions.
    /// </summary>
    [Serializable]
    public class ObjectPlacement
    {
        public string id;
        public string kind = "objekt";
        public string eventId;
        public string grantItemId;
        public string prompt = "Untersuchen";
        public string message;
        public string label;
        public string shape = "cube";
        public string color = "#C8B070";
        public float x, z;
        public float sx = 1f, sy = 1f, sz = 1f;
        public float rotY;
        /// <summary>Nur benutzbar, solange diese Quest aktiv ist. Leer = immer.</summary>
        public string questId;
        public int copies = 1;
        public float spread = 4f;
        public MapPoint[] positions = new MapPoint[0];
        /// <summary>true = beliebig oft benutzbar.</summary>
        public bool repeat;
        public bool hideAfterUse;

        public int Count => positions != null && positions.Length > 0 ? positions.Length : Mathf.Max(1, copies);

        public List<Vector2> Positions()
        {
            var list = new List<Vector2>();
            if (positions != null && positions.Length > 0)
            {
                foreach (var p in positions) list.Add(new Vector2(p.x, p.z));
                return list;
            }
            int n = Mathf.Max(1, copies);
            if (n == 1) { list.Add(new Vector2(x, z)); return list; }
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                list.Add(new Vector2(x + Mathf.Cos(a) * spread, z + Mathf.Sin(a) * spread));
            }
            return list;
        }
    }
}
