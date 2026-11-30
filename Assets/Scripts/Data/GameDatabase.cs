using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Deutschland.Data
{
    /// <summary>
    /// Lädt characters.json, quests.json, world.json und traffic.json aus StreamingAssets/Data
    /// und bietet schnelle Lookups per ID.
    /// Hinweis: File.ReadAllText funktioniert auf Desktop und im Editor.
    /// Für Android/WebGL muss später auf UnityWebRequest umgestellt werden.
    /// </summary>
    public class GameDatabase
    {
        public CharacterDatabase Characters { get; private set; } = new CharacterDatabase();
        public QuestDatabase Quests { get; private set; } = new QuestDatabase();
        public WorldDatabase World { get; private set; } = new WorldDatabase();
        public TrafficDatabase Traffic { get; private set; } = new TrafficDatabase();
        public OrdnungDatabase Ordnung { get; private set; } = new OrdnungDatabase();
        public MapDatabase Map { get; private set; } = new MapDatabase();

        readonly Dictionary<string, CharacterData> _characters = new Dictionary<string, CharacterData>();
        readonly Dictionary<string, QuestData> _quests = new Dictionary<string, QuestData>();
        readonly Dictionary<string, ItemData> _items = new Dictionary<string, ItemData>();
        readonly Dictionary<string, BuffData> _buffs = new Dictionary<string, BuffData>();
        readonly Dictionary<string, FactionData> _factions = new Dictionary<string, FactionData>();
        readonly Dictionary<string, DistrictData> _districts = new Dictionary<string, DistrictData>();
        readonly Dictionary<string, PlayableCharacterData> _playables = new Dictionary<string, PlayableCharacterData>();
        readonly Dictionary<string, VehicleData> _vehicles = new Dictionary<string, VehicleData>();

        public static string DataFolder => Path.Combine(Application.streamingAssetsPath, "Data");

        public static GameDatabase LoadFromStreamingAssets()
        {
            var db = new GameDatabase();
            db.Characters = Load<CharacterDatabase>("characters.json") ?? new CharacterDatabase();
            db.Quests = Load<QuestDatabase>("quests.json") ?? new QuestDatabase();
            db.World = Load<WorldDatabase>("world.json") ?? new WorldDatabase();
            db.Traffic = Load<TrafficDatabase>("traffic.json") ?? new TrafficDatabase();
            db.Ordnung = Load<OrdnungDatabase>("ordnung.json") ?? new OrdnungDatabase();
            db.Map = Load<MapDatabase>("map.json") ?? new MapDatabase();
            db.BuildIndex();
            return db;
        }

        /// <summary>Für Tests und Tools: Datenbank direkt aus JSON-Strings bauen.</summary>
        public static GameDatabase FromJson(string charactersJson, string questsJson, string worldJson, string trafficJson = null, string ordnungJson = null, string mapJson = null)
        {
            var db = new GameDatabase();
            db.Characters = JsonUtility.FromJson<CharacterDatabase>(charactersJson) ?? new CharacterDatabase();
            db.Quests = JsonUtility.FromJson<QuestDatabase>(questsJson) ?? new QuestDatabase();
            db.World = JsonUtility.FromJson<WorldDatabase>(worldJson) ?? new WorldDatabase();
            db.Traffic = string.IsNullOrEmpty(trafficJson) ? new TrafficDatabase() : JsonUtility.FromJson<TrafficDatabase>(trafficJson) ?? new TrafficDatabase();
            db.Ordnung = string.IsNullOrEmpty(ordnungJson) ? new OrdnungDatabase() : JsonUtility.FromJson<OrdnungDatabase>(ordnungJson) ?? new OrdnungDatabase();
            db.Map = string.IsNullOrEmpty(mapJson) ? new MapDatabase() : JsonUtility.FromJson<MapDatabase>(mapJson) ?? new MapDatabase();
            db.BuildIndex();
            return db;
        }

        static T Load<T>(string fileName) where T : class
        {
            string path = Path.Combine(DataFolder, fileName);
            if (!File.Exists(path))
            {
                Debug.LogError($"[GameDatabase] Datei fehlt: {path}");
                return null;
            }
            return JsonUtility.FromJson<T>(File.ReadAllText(path));
        }

        void BuildIndex()
        {
            foreach (var c in Characters.characters) _characters[c.id] = c;
            foreach (var q in Quests.quests) _quests[q.id] = q;
            foreach (var i in World.items) _items[i.id] = i;
            foreach (var b in World.buffs) _buffs[b.id] = b;
            foreach (var f in World.factions) _factions[f.id] = f;
            foreach (var d in World.districts) _districts[d.id] = d;
            foreach (var p in World.playableCharacters) _playables[p.id] = p;
            foreach (var v in World.vehicles) _vehicles[v.id] = v;
        }

        public CharacterData GetCharacter(string id) => id != null && _characters.TryGetValue(id, out var c) ? c : null;
        public QuestData GetQuest(string id) => id != null && _quests.TryGetValue(id, out var q) ? q : null;
        public ItemData GetItem(string id) => id != null && _items.TryGetValue(id, out var i) ? i : null;
        public BuffData GetBuff(string id) => id != null && _buffs.TryGetValue(id, out var b) ? b : null;
        public FactionData GetFaction(string id) => id != null && _factions.TryGetValue(id, out var f) ? f : null;
        public PlayableCharacterData GetPlayable(string id) => id != null && _playables.TryGetValue(id, out var p) ? p : null;
        public DistrictData GetDistrict(string id) => id != null && _districts.TryGetValue(id, out var d) ? d : null;
        public VehicleData GetVehicle(string id) => id != null && _vehicles.TryGetValue(id, out var v) ? v : null;

        /// <summary>Aktueller Literpreis an einer Tankstelle (schwankt über die Zeit, wie in echt).</summary>
        public float FuelPrice(string kraftstoff, float stationOffset, float time)
        {
            float basePrice = 1.8f;
            foreach (var f in Traffic.fuelPrices)
                if (f.kraftstoff == kraftstoff) basePrice = f.basePrice;
            var fl = Traffic.fuelFluctuation;
            float wave = fl.periodSeconds > 0 ? Mathf.Sin(time / fl.periodSeconds * Mathf.PI * 2f) * fl.amplitude : 0f;
            // Auf volle 0,01 € runden und die deutsche 9 hinten dran.
            return Mathf.Floor((basePrice + stationOffset + wave) * 100f) / 100f + 0.009f;
        }

        public string FuelName(string kraftstoff)
        {
            foreach (var f in Traffic.fuelPrices)
                if (f.kraftstoff == kraftstoff) return f.name;
            return kraftstoff;
        }

        public string ItemName(string id) => GetItem(id)?.name ?? id;
        public string FactionName(string id) => GetFaction(id)?.name ?? id;
        public string CharacterName(string id) => GetCharacter(id)?.name ?? id;

        /// <summary>Prüft Verweise zwischen den Dateien und gibt alle Fehler zurück.</summary>
        public List<string> Validate()
        {
            var errors = new List<string>();
            foreach (var q in Quests.quests)
            {
                if (GetCharacter(q.giverId) == null) errors.Add($"Quest '{q.id}': Questgeber '{q.giverId}' existiert nicht.");
                if (!string.IsNullOrEmpty(q.nextQuestId) && GetQuest(q.nextQuestId) == null) errors.Add($"Quest '{q.id}': Folgequest '{q.nextQuestId}' existiert nicht.");
                if (q.trigger != null && q.trigger.type == "quest_completed" && GetQuest(q.trigger.target) == null) errors.Add($"Quest '{q.id}': Trigger-Quest '{q.trigger.target}' existiert nicht.");
                if (q.objectives == null || q.objectives.Length == 0) errors.Add($"Quest '{q.id}': hat keine Ziele.");
                if (q.reward != null)
                    foreach (var r in q.reward.factionRep)
                        if (GetFaction(r.faction) == null) errors.Add($"Quest '{q.id}': Fraktion '{r.faction}' existiert nicht.");
            }
            foreach (var c in Characters.characters)
                foreach (var qid in c.questIds)
                    if (GetQuest(qid) == null) errors.Add($"Charakter '{c.id}': Quest '{qid}' existiert nicht.");
            foreach (var p in World.playableCharacters)
                if (GetFaction(p.faction) == null) errors.Add($"Spielfigur '{p.id}': Fraktion '{p.faction}' existiert nicht.");
            ValidateTraffic(errors);
            ValidateOrdnung(errors);
            ValidateMap(errors);
            return errors;
        }

        void ValidateMap(List<string> errors)
        {
            var m = Map;
            if (m.tileSize <= 0f) { errors.Add("Karte: tileSize muss größer als 0 sein."); return; }
            if (Mathf.Abs(m.mapSize / m.tileSize - Mathf.Round(m.mapSize / m.tileSize)) > 0.001f)
                errors.Add("Karte: mapSize muss ein Vielfaches von tileSize sein.");
            if (Mathf.Abs(m.tileSize - Traffic.settings.tileSize) > 0.01f || Mathf.Abs(m.mapOriginX - Traffic.settings.mapOriginX) > 0.01f || Mathf.Abs(m.mapOriginZ - Traffic.settings.mapOriginZ) > 0.01f)
                errors.Add("Karte: tileSize und Ursprung in map.json und traffic.json (settings) müssen gleich sein.");
            if (m.streaming.loadRadius < 0 || m.streaming.lodRadius < m.streaming.loadRadius)
                errors.Add("Karte: streaming.lodRadius muss mindestens so groß wie loadRadius sein.");
            if (m.Style(m.landStyle) == null) errors.Add($"Karte: landStyle '{m.landStyle}' fehlt in styles.");

            var ids = new HashSet<string>();
            foreach (var d in m.districts)
            {
                if (!ids.Add(d.id)) errors.Add($"Karte: Bezirk '{d.id}' ist doppelt.");
                if (GetDistrict(d.id) == null) errors.Add($"Karte: Bezirk '{d.id}' fehlt in world.json (districts).");
                if (m.Style(d.style) == null) errors.Add($"Karte: Bezirk '{d.id}' nutzt unbekannten Stil '{d.style}'.");
                if (d.maxX <= d.minX || d.maxZ <= d.minZ) errors.Add($"Karte: Bezirk '{d.id}' hat keine Fläche.");
                if (!m.Contains(d.minX, d.minZ) || !m.Contains(d.maxX, d.maxZ)) errors.Add($"Karte: Bezirk '{d.id}' ragt über den Kartenrand.");
            }
            foreach (var s in m.styles)
            {
                if (s.step <= 0f) errors.Add($"Karte: Stil '{s.id}' braucht step > 0.");
                if (s.HasBuildings && s.maxSize > s.step) errors.Add($"Karte: Stil '{s.id}': maxSize ist größer als step, Häuser würden sich überlappen.");
                if (s.colors.Length == 0) errors.Add($"Karte: Stil '{s.id}' hat keine Farben.");
            }
            ids.Clear();
            foreach (var l in m.landmarks)
            {
                if (!ids.Add(l.id)) errors.Add($"Wahrzeichen '{l.id}' ist doppelt.");
                if (!string.IsNullOrEmpty(l.district) && m.District(l.district) == null) errors.Add($"Wahrzeichen '{l.id}': Bezirk '{l.district}' fehlt in map.json.");
                if (!m.Contains(l.x, l.z)) errors.Add($"Wahrzeichen '{l.id}' liegt außerhalb der Karte.");
                if (l.parts.Length == 0) errors.Add($"Wahrzeichen '{l.id}' hat keine Bauteile.");
                foreach (var p in l.parts)
                    if (p.shape != "cube" && p.shape != "cylinder" && p.shape != "sphere" && p.shape != "capsule")
                        errors.Add($"Wahrzeichen '{l.id}': Form '{p.shape}' ist unbekannt (cube, cylinder, sphere, capsule).");
                if (!string.IsNullOrEmpty(l.areaId) && (l.areaSx <= 0f || l.areaSz <= 0f))
                    errors.Add($"Wahrzeichen '{l.id}': Zone '{l.areaId}' braucht areaSx und areaSz.");
            }
            foreach (var n in Traffic.nodes)
                if (!m.Contains(n.x, n.z)) errors.Add($"Straßenknoten '{n.id}' liegt außerhalb der Karte.");
        }

        void ValidateOrdnung(List<string> errors)
        {
            var o = Ordnung;
            var nodes = new HashSet<string>();
            foreach (var n in Traffic.nodes) nodes.Add(n.id);
            foreach (var v in World.vehicles)
                if (o.Klasse(v.fuehrerscheinklasse) == null) errors.Add($"Fahrzeug '{v.id}': Führerscheinklasse '{v.fuehrerscheinklasse}' fehlt in ordnung.json.");
            foreach (var k in o.fuehrerschein.klassen)
                foreach (var nodeId in k.route)
                    if (!nodes.Contains(nodeId)) errors.Add($"Führerscheinklasse '{k.id}': Prüfungsroute nutzt unbekannten Knoten '{nodeId}'.");
            foreach (var k in o.fuehrerschein.startKlassen)
                if (o.Klasse(k) == null) errors.Add($"Startklasse '{k}' fehlt in ordnung.json.");
            if (!string.IsNullOrEmpty(o.fahrschule.startNode) && !nodes.Contains(o.fahrschule.startNode))
                errors.Add($"Fahrschule: Startknoten '{o.fahrschule.startNode}' existiert nicht.");
            foreach (var u in o.toev.ueberzogen)
                if (o.Eintrag(u.violationId) == null) errors.Add($"TÖV: Verstoß '{u.violationId}' fehlt im Bußgeldkatalog.");
            foreach (var id in new[] { "rot_gegangen", "rotlicht", "kontrolle_durchbrochen", "ohne_versicherung", "maengel", "unfall", "ohne_fahrerlaubnis", "fahrverbot_missachtet" })
                if (o.Eintrag(id) == null) errors.Add($"Bußgeldkatalog: Eintrag '{id}' fehlt, der Code braucht ihn.");
            foreach (var q in o.theorie)
                if (q.richtig < 0 || q.richtig >= q.antworten.Length) errors.Add($"Theoriefrage '{q.frage}': richtige Antwort {q.richtig} gibt es nicht.");
            foreach (var q in o.mpu)
                if (q.richtig < 0 || q.richtig >= q.antworten.Length) errors.Add($"MPU-Frage '{q.frage}': richtige Antwort {q.richtig} gibt es nicht.");
            if (o.theorie.Length < o.fuehrerschein.theorieFragen) errors.Add("Zu wenige Theoriefragen für eine Prüfung.");
            if (o.mpu.Length < o.fuehrerschein.mpuFragen) errors.Add("Zu wenige MPU-Fragen.");
        }

        void ValidateTraffic(List<string> errors)
        {
            var t = Traffic;
            var nodes = new HashSet<string>();
            var edges = new HashSet<string>();
            foreach (var n in t.nodes)
                if (!nodes.Add(n.id)) errors.Add($"Straßenknoten '{n.id}' ist doppelt.");
            foreach (var e in t.edges)
            {
                if (!edges.Add(e.id)) errors.Add($"Straße '{e.id}' ist doppelt.");
                if (!nodes.Contains(e.from)) errors.Add($"Straße '{e.id}': Knoten '{e.from}' existiert nicht.");
                if (!nodes.Contains(e.to)) errors.Add($"Straße '{e.id}': Knoten '{e.to}' existiert nicht.");
                if (!string.IsNullOrEmpty(e.district) && GetDistrict(e.district) == null) errors.Add($"Straße '{e.id}': Bezirk '{e.district}' existiert nicht.");
            }
            foreach (var l in t.trafficLights)
                if (!nodes.Contains(l.nodeId)) errors.Add($"Ampel: Knoten '{l.nodeId}' existiert nicht.");
            foreach (var c in t.speedCameras)
                if (!edges.Contains(c.edgeId)) errors.Add($"Blitzer '{c.id}': Straße '{c.edgeId}' existiert nicht.");
            foreach (var c in t.policeChecks)
                if (!edges.Contains(c.edgeId)) errors.Add($"Polizeikontrolle '{c.id}': Straße '{c.edgeId}' existiert nicht.");
            foreach (var c in t.constructionSites)
            {
                if (!edges.Contains(c.edgeId)) errors.Add($"Baustelle '{c.id}': Straße '{c.edgeId}' existiert nicht.");
                if (c.mode != "closed" && c.mode != "narrowed") errors.Add($"Baustelle '{c.id}': mode '{c.mode}' ist unbekannt (closed, narrowed).");
            }
            foreach (var p in t.parkedVehicles)
                if (GetVehicle(p.vehicleId) == null) errors.Add($"Geparktes Fahrzeug '{p.id}': Fahrzeugklasse '{p.vehicleId}' existiert nicht.");
            foreach (var m in t.aiMix)
                if (GetVehicle(m.vehicleId) == null) errors.Add($"KI-Verkehr: Fahrzeugklasse '{m.vehicleId}' existiert nicht.");
            if (!string.IsNullOrEmpty(t.settings.starterVehicleId) && GetVehicle(t.settings.starterVehicleId) == null)
                errors.Add($"Startfahrzeug '{t.settings.starterVehicleId}' existiert nicht.");
            foreach (var v in World.vehicles)
            {
                bool fuelKnown = false;
                foreach (var f in t.fuelPrices) if (f.kraftstoff == v.kraftstoff) fuelKnown = true;
                if (!fuelKnown) errors.Add($"Fahrzeug '{v.id}': Kraftstoff '{v.kraftstoff}' hat keinen Preis in traffic.json.");
            }
        }
    }
}
