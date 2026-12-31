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
        /// <summary>Figuren, die auf einem E-Rollator durch die Stadt fahren und dabei streamen (Schradinus).</summary>
        public RollatorFahrt[] rollatorFahrten = new RollatorFahrt[0];

        /// <summary>Grundflächen aller Inhalte, damit dort keine generierten Häuser stehen.</summary>
        public List<Rect> Footprints(float margin)
        {
            var list = new List<Rect>();
            foreach (var n in npcs)
            {
                float radius = n.HasHouse ? 8f : 4f;
                list.Add(new Rect(n.x - radius - margin, n.z - radius - margin,
                    2f * (radius + margin), 2f * (radius + margin)));
            }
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
        public string house;
        public bool wander;
        public bool stationary;
        public bool HasHouse => !string.IsNullOrEmpty(house);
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
        public bool alignToTerrain;
        public float heightOffset;
        public string requiredParkedVehicleId;
        public int copies = 1;
        public float spread = 4f;
        public MapPoint[] positions = new MapPoint[0];
        /// <summary>true = beliebig oft benutzbar.</summary>
        /// <summary>Nur bei kind "leerer_platz": Texte, die beim Ansehen der Reihe nach kommen.</summary>
        public string[] meldungen = new string[0];
        public bool repeat;
        public bool hideAfterUse;

        public int Count => positions != null && positions.Length > 0 ? positions.Length : Mathf.Max(1, copies);

        public List<Vector2> Positions()
        {
            var list = new List<Vector2>();
            if (positions != null && positions.Length > 0)
            {
                // Dieselben Standorte für die Platzreservierung und beim Laden alter Spielstände.
                var random = kind == "haggebuddne_strauch" ? new System.Random(1847) : null;
                foreach (var p in positions)
                {
                    var position = new Vector2(p.x, p.z);
                    if (random != null)
                        position += new Vector2((float)random.NextDouble() - .5f,
                            (float)random.NextDouble() - .5f) * 3f;
                    list.Add(position);
                }
                return list;
            }
            int n = Mathf.Max(1, copies);
            if (n == 1 || kind == "chat_terminal") { list.Add(new Vector2(x, z)); return list; }
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                list.Add(new Vector2(x + Mathf.Cos(a) * spread, z + Mathf.Sin(a) * spread));
            }
            return list;
        }
    }

    /// <summary>
    /// Eine Figur fährt mit E-Rollator auf dem Gehweg über das Straßennetz und streamt live:
    /// LIVE-Anzeige, Zuschauerzahl, Chat neben dem Kopf, Lautsprecher mit eigenem Sound.
    /// </summary>
    [Serializable]
    public class RollatorFahrt
    {
        public string characterId;
        /// <summary>Fahrtempo in km/h.</summary>
        public float tempoKmh = 9f;
        /// <summary>Bleibt höchstens so weit (m) von seinem Platz aus content.json npcs weg, 0 = überall.</summary>
        public float radius = 450f;
        /// <summary>Erlaubte Straßenarten aus traffic.json (roadType). Leer = alle.</summary>
        public string[] strassenarten = { "innerorts" };
        /// <summary>Hält an, wenn der Spieler zu Fuß näher als so viele Meter ist.</summary>
        public float anhalteAbstand = 4.5f;
        /// <summary>Schrift vorne am Korb.</summary>
        public string schild = "KOMPETENZTEAM MOBIL";
        /// <summary>Sound aus StreamingAssets/Sounds. Varianten &lt;name&gt;_2, _3 werden zufällig gemischt, falls vorhanden.</summary>
        public string sound = "krater";
        /// <summary>Text der Blase am Lautsprecher, wenn der Sound läuft.</summary>
        public string soundBlase = "KRATER!";
        public float soundPauseMin = 25f, soundPauseMax = 50f;
        public int zuschauer = 1337;
        public string[] chatNamen = new string[0];
        public string[] chat = new string[0];
        /// <summary>Chat-Zeilen direkt nach dem Lautsprecher-Sound.</summary>
        public string[] soundChat = new string[0];
    }
}
