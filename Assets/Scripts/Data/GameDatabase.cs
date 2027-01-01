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
        public ContentDatabase Content { get; private set; } = new ContentDatabase();
        public WirtschaftDatabase Wirtschaft { get; private set; } = new WirtschaftDatabase();
        /// <summary>Tageszeit, Licht, Deko und Ersatzmodelle (optional, grafik.json).</summary>
        public GrafikDatabase Grafik { get; private set; } = new GrafikDatabase();
        /// <summary>Werkstätten, Busnetz, Läden und Pfand (stadt.json).</summary>
        public StadtDatabase Stadt { get; private set; } = new StadtDatabase();
        /// <summary>Eigenes Zuhause: Wohnungen, Grundrisse, Möbel (optional, wohnen.json).</summary>
        public WohnenDatabase Wohnen { get; private set; } = new WohnenDatabase();
        /// <summary>Wer wann wo ist (optional, tagesablauf.json).</summary>
        public TagesablaufDatabase Tagesablauf { get; private set; } = new TagesablaufDatabase();

        /// <summary>Sendungen im Autoradio (optional, radio.json).</summary>
        public RadioDatabase Radio { get; private set; } = new RadioDatabase();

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
            db.Content = Load<ContentDatabase>("content.json") ?? new ContentDatabase();
            db.Wirtschaft = Load<WirtschaftDatabase>("wirtschaft.json") ?? new WirtschaftDatabase();
            db.Grafik = Load<GrafikDatabase>("grafik.json", optional: true) ?? new GrafikDatabase();
            db.Stadt = Load<StadtDatabase>("stadt.json") ?? new StadtDatabase();
            db.Tagesablauf = Load<TagesablaufDatabase>("tagesablauf.json", optional: true) ?? new TagesablaufDatabase();
            db.Wohnen = Load<WohnenDatabase>("wohnen.json", optional: true) ?? new WohnenDatabase();
            db.Radio = Load<RadioDatabase>("radio.json", optional: true) ?? new RadioDatabase();
            db.BuildIndex();
            return db;
        }

        /// <summary>Für Tests und Tools: Datenbank direkt aus JSON-Strings bauen.</summary>
        public static GameDatabase FromJson(string charactersJson, string questsJson, string worldJson, string trafficJson = null, string ordnungJson = null, string mapJson = null, string contentJson = null, string wirtschaftJson = null)
        {
            var db = new GameDatabase();
            db.Characters = JsonUtility.FromJson<CharacterDatabase>(charactersJson) ?? new CharacterDatabase();
            db.Quests = JsonUtility.FromJson<QuestDatabase>(questsJson) ?? new QuestDatabase();
            db.World = JsonUtility.FromJson<WorldDatabase>(worldJson) ?? new WorldDatabase();
            db.Traffic = string.IsNullOrEmpty(trafficJson) ? new TrafficDatabase() : JsonUtility.FromJson<TrafficDatabase>(trafficJson) ?? new TrafficDatabase();
            db.Ordnung = string.IsNullOrEmpty(ordnungJson) ? new OrdnungDatabase() : JsonUtility.FromJson<OrdnungDatabase>(ordnungJson) ?? new OrdnungDatabase();
            db.Map = string.IsNullOrEmpty(mapJson) ? new MapDatabase() : JsonUtility.FromJson<MapDatabase>(mapJson) ?? new MapDatabase();
            db.Content = string.IsNullOrEmpty(contentJson) ? new ContentDatabase() : JsonUtility.FromJson<ContentDatabase>(contentJson) ?? new ContentDatabase();
            db.Wirtschaft = string.IsNullOrEmpty(wirtschaftJson) ? new WirtschaftDatabase() : JsonUtility.FromJson<WirtschaftDatabase>(wirtschaftJson) ?? new WirtschaftDatabase();
            db.BuildIndex();
            return db;
        }

        static T Load<T>(string fileName, bool optional = false) where T : class
        {
            string path = Path.Combine(DataFolder, fileName);
            if (!File.Exists(path))
            {
                if (!optional) Debug.LogError($"[GameDatabase] Datei fehlt: {path}");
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
            ValidateFactions(errors);
            ValidateContent(errors);
            ValidateTagesablauf(errors);
            ValidateWirtschaft(errors);
            ValidateStadt(errors);
            return errors;
        }

        void ValidateStadt(List<string> errors)
        {
            var s = Stadt;
            var ids = new HashSet<string>();
            foreach (var w in s.werkstaetten)
            {
                if (!ids.Add(w.id)) errors.Add($"Stadt: ID '{w.id}' ist doppelt.");
                if (!Map.Contains(w.x, w.z)) errors.Add($"Werkstatt '{w.id}' liegt außerhalb der Karte.");
                if (w.preisProProzent <= 0f) errors.Add($"Werkstatt '{w.id}': preisProProzent muss größer als 0 sein.");
            }
            foreach (var h in s.haltestellen)
            {
                if (!ids.Add(h.id)) errors.Add($"Stadt: ID '{h.id}' ist doppelt.");
                if (!Map.Contains(h.x, h.z)) errors.Add($"Haltestelle '{h.id}' liegt außerhalb der Karte.");
                if (s.LinienAn(h.id).Count == 0) errors.Add($"Haltestelle '{h.id}': keine Linie hält hier.");
            }
            foreach (var l in s.buslinien)
            {
                if (!ids.Add(l.id)) errors.Add($"Stadt: ID '{l.id}' ist doppelt.");
                if (l.haltestellen.Length < 2) errors.Add($"Buslinie '{l.id}' braucht mindestens zwei Haltestellen.");
                foreach (var h in l.haltestellen)
                    if (s.Haltestelle(h) == null) errors.Add($"Buslinie '{l.id}': Haltestelle '{h}' fehlt.");
            }
            if (!string.IsNullOrEmpty(s.bus.ticketItemId) && GetItem(s.bus.ticketItemId) == null)
                errors.Add($"Bus: Ticket '{s.bus.ticketItemId}' fehlt in world.json (items).");
            var aktionen = new HashSet<string> { "", "pfand_abgeben", "bussgelder_zahlen", "auto_verkaufen" };
            foreach (var l in s.laeden)
            {
                if (!ids.Add(l.id)) errors.Add($"Stadt: ID '{l.id}' ist doppelt.");
                if (!Map.Contains(l.x, l.z)) errors.Add($"Laden '{l.id}' liegt außerhalb der Karte.");
                if (l.angebote.Length == 0) errors.Add($"Laden '{l.id}' hat keine Angebote.");
                foreach (var a in l.angebote)
                {
                    if (!string.IsNullOrEmpty(a.itemId) && GetItem(a.itemId) == null) errors.Add($"Laden '{l.id}': Gegenstand '{a.itemId}' fehlt in world.json.");
                    if (!string.IsNullOrEmpty(a.buffId) && GetBuff(a.buffId) == null) errors.Add($"Laden '{l.id}': Buff '{a.buffId}' fehlt in world.json.");
                    if (!aktionen.Contains(a.aktion ?? "")) errors.Add($"Laden '{l.id}': Aktion '{a.aktion}' kennt der Code nicht.");
                    if (!string.IsNullOrEmpty(a.questId) && (GetQuest(a.questId) is not { } quest
                        || !System.Array.Exists(quest.objectives, o => o.type == "collect_item" && o.targetId == a.itemId)))
                        errors.Add($"Laden '{l.id}': Angebot '{a.name}' passt zu keinem Sammelziel der Quest '{a.questId}'.");
                    if (a.nurEinmal && string.IsNullOrEmpty(a.itemId)) errors.Add($"Laden '{l.id}': '{a.name}' ist nurEinmal, braucht dafür aber eine itemId.");
                    if (a.preis < 0) errors.Add($"Laden '{l.id}': '{a.name}' hat einen negativen Preis.");
                }
            }
            if (s.pfand != null && s.pfand.positionen.Length > 0)
            {
                if (GetItem(s.pfand.itemId) == null) errors.Add($"Pfand: Gegenstand '{s.pfand.itemId}' fehlt in world.json.");
                bool automat = false;
                foreach (var l in s.laeden) foreach (var a in l.angebote) if (a.aktion == "pfand_abgeben") automat = true;
                if (!automat) errors.Add("Pfand: Kein Laden nimmt Pfand an (Aktion 'pfand_abgeben').");
                foreach (var p in s.pfand.positionen)
                    if (!Map.Contains(p.x, p.z)) errors.Add($"Pfandflasche bei ({p.x}, {p.z}) liegt außerhalb der Karte.");
            }
            var zwerge = new HashSet<string>();
            foreach (var z in s.zwerge.orte)
            {
                if (!zwerge.Add(z.id)) errors.Add($"Gartenzwerg: ID '{z.id}' ist doppelt.");
                if (!Map.Contains(z.x, z.z)) errors.Add($"Gartenzwerg '{z.id}' steht außerhalb der Karte.");
            }
            foreach (var f in s.tuning.farben)
                if (!UnityEngine.ColorUtility.TryParseHtmlString(f.hex, out _)) errors.Add($"Tuning: Farbe '{f.name}' hat keinen gültigen Farbwert '{f.hex}'.");
            foreach (var t in s.tuning.teile)
                if (t.preise.Length == 0) errors.Add($"Tuning '{t.id}' hat keine Preise.");
            var rennen = new HashSet<string>();
            foreach (var r in s.rennen)
            {
                if (!rennen.Add(r.id)) errors.Add($"Rennen: ID '{r.id}' ist doppelt.");
                if (r.punkte.Length < 2) errors.Add($"Rennen '{r.id}' braucht mindestens Start und Ziel.");
                if (!string.IsNullOrEmpty(r.fahrzeug) && GetVehicle(r.fahrzeug) == null) errors.Add($"Rennen '{r.id}': unbekanntes Fahrzeug '{r.fahrzeug}'.");
                foreach (var g in r.gegner)
                    if (GetVehicle(g.fahrzeug) == null) errors.Add($"Rennen '{r.id}': unbekanntes Fahrzeug '{g.fahrzeug}'.");
                foreach (var p in r.punkte)
                    if (!Map.Contains(p.x, p.z)) errors.Add($"Rennen '{r.id}': Punkt ({p.x}, {p.z}) liegt außerhalb der Karte.");
            }
        }

        void ValidateWirtschaft(List<string> errors)
        {
            var w = Wirtschaft;
            var ids = new HashSet<string>();
            var unlocks = new HashSet<string>();
            foreach (var q in Quests.quests) foreach (var u in q.reward.unlocks) unlocks.Add(u);
            void Besitz(BesitzData d, string art)
            {
                if (!ids.Add(d.id)) errors.Add($"Wirtschaft: ID '{d.id}' ist doppelt.");
                if (d.kaufpreis <= 0) errors.Add($"{art} '{d.id}': kaufpreis fehlt.");
                if (!Map.Contains(d.x, d.z)) errors.Add($"{art} '{d.id}' liegt außerhalb der Karte.");
                if (!string.IsNullOrEmpty(d.district) && Map.District(d.district) == null) errors.Add($"{art} '{d.id}': Bezirk '{d.district}' fehlt in map.json.");
                if (!string.IsNullOrEmpty(d.brauchtItem) && GetItem(d.brauchtItem) == null) errors.Add($"{art} '{d.id}': Gegenstand '{d.brauchtItem}' fehlt in world.json.");
                if (!string.IsNullOrEmpty(d.brauchtUnlock) && !unlocks.Contains(d.brauchtUnlock)) errors.Add($"{art} '{d.id}': Freischaltung '{d.brauchtUnlock}' gibt keine Quest.");
                if (!string.IsNullOrEmpty(d.brauchtFraktion) && GetFaction(d.brauchtFraktion) == null) errors.Add($"{art} '{d.id}': Fraktion '{d.brauchtFraktion}' existiert nicht.");
            }
            foreach (var i in w.immobilien) Besitz(i, "Immobilie");
            foreach (var u in w.unternehmen)
            {
                Besitz(u, "Unternehmen");
                if (u.umsatzMax < u.umsatzMin) errors.Add($"Unternehmen '{u.id}': umsatzMax ist kleiner als umsatzMin.");
                if (!string.IsNullOrEmpty(u.fraktion) && GetFaction(u.fraktion) == null) errors.Add($"Unternehmen '{u.id}': Fraktion '{u.fraktion}' existiert nicht.");
                foreach (var a in u.ausbauten)
                    if (w.Ausbau(a) == null) errors.Add($"Unternehmen '{u.id}': Ausbau '{a}' fehlt in ausbauten.");
            }
            var leute = new HashSet<string>();
            foreach (var p in w.personal)
                if (!leute.Add(p.id)) errors.Add($"Personal: ID '{p.id}' ist doppelt.");
            if (!System.Array.Exists(w.preise, p => p.faktor == 1f)) errors.Add("Wirtschaft: Eine Preisstufe braucht faktor 1, das ist der Normalpreis.");
            foreach (var d in w.dividenden)
                if (GetItem(d.itemId) == null) errors.Add($"Dividende: Gegenstand '{d.itemId}' fehlt in world.json.");
            if (w.zinsen != null && !string.IsNullOrEmpty(w.zinsen.brauchtUnlock) && !unlocks.Contains(w.zinsen.brauchtUnlock))
                errors.Add($"Zinsen: Freischaltung '{w.zinsen.brauchtUnlock}' gibt keine Quest.");
            if (!string.IsNullOrEmpty(w.gewerbeamt.itemId) && GetItem(w.gewerbeamt.itemId) == null)
                errors.Add($"Gewerbeamt: Gegenstand '{w.gewerbeamt.itemId}' fehlt in world.json.");
            foreach (var e in w.ereignisse)
                if (e.chance < 0f || e.chance > 1f) errors.Add($"Wirtschaftsereignis '{e.id}': chance muss zwischen 0 und 1 liegen.");
        }

        void ValidateFactions(List<string> errors)
        {
            var known = new HashSet<string> { "bussgeld_rabatt", "kontrolle_kulanz", "toev_rabatt", "tanken_rabatt", "casino_glueck", "ruf_bonus" };
            for (int i = 1; i < World.factionRanks.Length; i++)
                if (World.factionRanks[i].ab <= World.factionRanks[i - 1].ab) errors.Add("Fraktionsränge müssen nach 'ab' aufsteigend sortiert sein.");
            foreach (var f in World.factions)
            {
                foreach (var p in f.perks)
                    if (!known.Contains(p.id)) errors.Add($"Fraktion '{f.id}': Vorteil '{p.id}' kennt der Code nicht.");
                foreach (var r in f.rivalen)
                    if (GetFaction(r) == null) errors.Add($"Fraktion '{f.id}': Rivale '{r}' existiert nicht.");
            }
            foreach (var c in Characters.characters)
                if (!string.IsNullOrEmpty(c.faction) && GetFaction(c.faction) == null) errors.Add($"Charakter '{c.id}': Fraktion '{c.faction}' existiert nicht.");
            foreach (var q in Quests.quests)
                if (!string.IsNullOrEmpty(q.faction) && GetFaction(q.faction) == null) errors.Add($"Quest '{q.id}': Fraktion '{q.faction}' existiert nicht.");
        }

        /// <summary>
        /// Prüft content.json und ob jede spielbare Quest (prototype = true) alles in der Welt findet:
        /// Questgeber, Zonen, Objekte, Gegenstände und Gesprächspartner.
        /// </summary>
        void ValidateContent(List<string> errors)
        {
            var c = Content;
            var npcs = new HashSet<string>(c.szene.npcs);
            var areas = new HashSet<string>(c.szene.areas) { "umland" };
            var events = new HashSet<string>(c.szene.events);
            var granted = new HashSet<string>(c.szene.items);
            var repeatable = new HashSet<string>();
            var eventCount = new Dictionary<string, int>();

            foreach (var n in c.npcs)
            {
                if (GetCharacter(n.characterId) == null) errors.Add($"Inhalt: Figur '{n.characterId}' fehlt in characters.json.");
                npcs.Add(n.characterId);
            }
            foreach (var r in c.rollatorFahrten)
            {
                if (GetCharacter(r.characterId) == null) errors.Add($"Inhalt: Rollator-Fahrer '{r.characterId}' fehlt in characters.json.");
                if (!npcs.Contains(r.characterId)) errors.Add($"Inhalt: Rollator-Fahrer '{r.characterId}' steht nicht in npcs.");
                if (r.tempoKmh <= 0f) errors.Add($"Inhalt: Rollator von '{r.characterId}' hat kein Tempo.");
            }
            foreach (var a in c.areas)
            {
                if (string.IsNullOrEmpty(a.areaId)) errors.Add("Inhalt: Zone ohne areaId.");
                areas.Add(a.areaId);
            }
            foreach (var l in Map.landmarks) if (!string.IsNullOrEmpty(l.areaId)) areas.Add(l.areaId);
            foreach (var d in Map.districts) areas.Add(d.id);
            var ids = new HashSet<string>();
            foreach (var o in c.objects)
            {
                if (!ids.Add(o.id)) errors.Add($"Inhalt: Objekt '{o.id}' ist doppelt.");
                if (o.kind != "objekt" && o.kind != "gluecksrad" && o.kind != "chat_terminal" &&
                    o.kind != "zaun_reparatur" && o.kind != "haggebuddne_strauch" && o.kind != "dach_reparatur" &&
                    o.kind != "zimmermannshammer" && o.kind != "dachschindeln" && o.kind != "warnhinweis" && o.kind != "festplatte" && o.kind != "leerer_platz")
                    errors.Add($"Inhalt: Objekt '{o.id}' hat unbekannte Art '{o.kind}'.");
                if (o.kind == "leerer_platz" && (o.meldungen == null || o.meldungen.Length == 0)) errors.Add($"Inhalt: Leerer Platz '{o.id}' hat keine meldungen.");
                if (o.shape != "cube" && o.shape != "cylinder" && o.shape != "sphere" && o.shape != "capsule") errors.Add($"Inhalt: Objekt '{o.id}' hat unbekannte Form '{o.shape}'.");
                if (!string.IsNullOrEmpty(o.grantItemId))
                {
                    if (GetItem(o.grantItemId) == null) errors.Add($"Inhalt: Objekt '{o.id}' gibt unbekannten Gegenstand '{o.grantItemId}'.");
                    granted.Add(o.grantItemId);
                }
                if (!string.IsNullOrEmpty(o.questId) && GetQuest(o.questId) == null) errors.Add($"Inhalt: Objekt '{o.id}' gehört zu unbekannter Quest '{o.questId}'.");
                string ev = o.kind == "gluecksrad" ? "gluecksrad" : o.eventId;
                if (string.IsNullOrEmpty(ev)) continue;
                events.Add(ev);
                if (o.repeat || o.kind == "gluecksrad") repeatable.Add(ev);
                eventCount.TryGetValue(ev, out int count);
                eventCount[ev] = count + o.Count;
                foreach (var p in o.Positions())
                    if (!Map.Contains(p.x, p.y)) errors.Add($"Inhalt: Objekt '{o.id}' liegt außerhalb der Karte.");
            }

            // Stadt (stadt.json): Aussteigen, Werkstatt, Einkauf, Pfand und Autoverkauf sind beliebig oft möglich.
            foreach (var h in Stadt.haltestellen) { events.Add(StadtEvents.BusAnkunft + h.id); repeatable.Add(StadtEvents.BusAnkunft + h.id); }
            foreach (var w in Stadt.werkstaetten) { events.Add(StadtEvents.Werkstatt + w.id); repeatable.Add(StadtEvents.Werkstatt + w.id); }
            foreach (var l in Stadt.laeden)
            {
                events.Add(StadtEvents.Laden + l.id);
                repeatable.Add(StadtEvents.Laden + l.id);
                foreach (var a in l.angebote) if (!string.IsNullOrEmpty(a.itemId)) granted.Add(a.itemId);
            }
            events.Add(StadtEvents.Pfand); repeatable.Add(StadtEvents.Pfand);
            events.Add(StadtEvents.AutoVerkauft); repeatable.Add(StadtEvents.AutoVerkauft);
            if (Stadt.pfand != null && Stadt.pfand.positionen.Length > 0) granted.Add(Stadt.pfand.itemId);

            // Quest-Fahrzeuge aus traffic.json melden "gefunden:", "repariert:" und "vollgetankt:" plus ihre ID.
            foreach (var p in Traffic.parkedVehicles)
            {
                if (p.mode != "quest") continue;
                if (string.IsNullOrEmpty(p.questId) || GetQuest(p.questId) == null)
                    errors.Add($"Geparktes Fahrzeug '{p.id}': Quest '{p.questId}' existiert nicht.");
                foreach (var prefix in QuestVehicleEvents.Prefixes) events.Add(prefix + p.id);
            }

            foreach (var q in Quests.quests)
            {
                if (!q.prototype) continue;
                if (!npcs.Contains(q.giverId)) errors.Add($"Quest '{q.id}': Questgeber '{q.giverId}' steht nirgends in der Welt.");
                if (q.trigger != null && q.trigger.type == "enter_area" && !areas.Contains(q.trigger.target))
                    errors.Add($"Quest '{q.id}': Startzone '{q.trigger.target}' gibt es nicht.");
                foreach (var o in q.objectives)
                {
                    if (!string.IsNullOrEmpty(o.consumeItemId)
                        && ((o.type != "interact" && o.type != "talk_to") || GetItem(o.consumeItemId) == null))
                        errors.Add($"Quest '{q.id}': Ungültiger Abgabegegenstand '{o.consumeItemId}' für Ziel '{o.id}'.");
                    switch (o.type)
                    {
                        case "reach_area":
                            if (!areas.Contains(o.targetId)) errors.Add($"Quest '{q.id}': Zone '{o.targetId}' gibt es nicht.");
                            break;
                        case "talk_to":
                            if (!npcs.Contains(o.targetId)) errors.Add($"Quest '{q.id}': Gesprächspartner '{o.targetId}' steht nirgends.");
                            break;
                        case "collect_item":
                            if (GetItem(o.targetId) == null) errors.Add($"Quest '{q.id}': Gegenstand '{o.targetId}' fehlt in world.json.");
                            else if (!granted.Contains(o.targetId)) errors.Add($"Quest '{q.id}': Gegenstand '{o.targetId}' liegt nirgends.");
                            break;
                        case "interact":
                            if (!events.Contains(o.targetId)) errors.Add($"Quest '{q.id}': Objekt '{o.targetId}' gibt es nicht.");
                            else if (!repeatable.Contains(o.targetId) && eventCount.TryGetValue(o.targetId, out int have) && have < o.count)
                                errors.Add($"Quest '{q.id}': braucht {o.count}× '{o.targetId}', es gibt aber nur {have}.");
                            break;
                        default:
                            errors.Add($"Quest '{q.id}': Zieltyp '{o.type}' ist unbekannt.");
                            break;
                    }
                }
            }
        }

        void ValidateTagesablauf(List<string> errors)
        {
            foreach (var f in Tagesablauf.figuren)
            {
                if (GetCharacter(f.characterId) == null) errors.Add($"Tagesablauf: Figur '{f.characterId}' existiert nicht.");
                if (f.orte.Length == 0) errors.Add($"Tagesablauf '{f.characterId}' hat keine Orte.");
                for (int i = 0; i < f.orte.Length; i++)
                    if (f.orte[i].ab < 0f || f.orte[i].ab >= 24f || (i > 0 && f.orte[i].ab <= f.orte[i - 1].ab))
                        errors.Add($"Tagesablauf '{f.characterId}': Uhrzeit {f.orte[i].ab} ist nicht aufsteigend zwischen 0 und 24.");
            }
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
                if (!string.IsNullOrEmpty(l.generator) && !l.HasGenerator)
                    errors.Add($"Wahrzeichen '{l.id}': Generator '{l.generator}' ist unbekannt.");
                if (string.IsNullOrEmpty(l.prefab) && !l.HasGenerator)
                {
                    if (l.parts.Length == 0) errors.Add($"Wahrzeichen '{l.id}' hat keine Bauteile.");
                }
                else if (l.footprintX <= 0f || l.footprintZ <= 0f)
                    errors.Add($"Wahrzeichen '{l.id}': Modell braucht footprintX und footprintZ.");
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
            foreach (var s in o.fahndung.stufen)
                if (o.Eintrag(s.violationId) == null) errors.Add($"Fahndung '{s.name}': Verstoß '{s.violationId}' fehlt im Bußgeldkatalog.");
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
            {
                if (!nodes.Contains(l.nodeId)) errors.Add($"Ampel: Knoten '{l.nodeId}' existiert nicht.");
                if (!string.IsNullOrEmpty(l.exitEdgeId) &&
                    !System.Array.Exists(t.edges, e => e.id == l.exitEdgeId && (e.to == l.nodeId || (!e.oneWay && e.from == l.nodeId))))
                    errors.Add($"Ampel: Ausfahrt '{l.exitEdgeId}' führt nicht zu '{l.nodeId}'.");
            }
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
