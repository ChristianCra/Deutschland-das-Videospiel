using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Deutschland.Data
{
    /// <summary>
    /// Lädt characters.json, quests.json und world.json aus StreamingAssets/Data
    /// und bietet schnelle Lookups per ID.
    /// Hinweis: File.ReadAllText funktioniert auf Desktop und im Editor.
    /// Für Android/WebGL muss später auf UnityWebRequest umgestellt werden.
    /// </summary>
    public class GameDatabase
    {
        public CharacterDatabase Characters { get; private set; } = new CharacterDatabase();
        public QuestDatabase Quests { get; private set; } = new QuestDatabase();
        public WorldDatabase World { get; private set; } = new WorldDatabase();

        readonly Dictionary<string, CharacterData> _characters = new Dictionary<string, CharacterData>();
        readonly Dictionary<string, QuestData> _quests = new Dictionary<string, QuestData>();
        readonly Dictionary<string, ItemData> _items = new Dictionary<string, ItemData>();
        readonly Dictionary<string, BuffData> _buffs = new Dictionary<string, BuffData>();
        readonly Dictionary<string, FactionData> _factions = new Dictionary<string, FactionData>();
        readonly Dictionary<string, DistrictData> _districts = new Dictionary<string, DistrictData>();
        readonly Dictionary<string, PlayableCharacterData> _playables = new Dictionary<string, PlayableCharacterData>();

        public static string DataFolder => Path.Combine(Application.streamingAssetsPath, "Data");

        public static GameDatabase LoadFromStreamingAssets()
        {
            var db = new GameDatabase();
            db.Characters = Load<CharacterDatabase>("characters.json") ?? new CharacterDatabase();
            db.Quests = Load<QuestDatabase>("quests.json") ?? new QuestDatabase();
            db.World = Load<WorldDatabase>("world.json") ?? new WorldDatabase();
            db.BuildIndex();
            return db;
        }

        /// <summary>Für Tests und Tools: Datenbank direkt aus JSON-Strings bauen.</summary>
        public static GameDatabase FromJson(string charactersJson, string questsJson, string worldJson)
        {
            var db = new GameDatabase();
            db.Characters = JsonUtility.FromJson<CharacterDatabase>(charactersJson) ?? new CharacterDatabase();
            db.Quests = JsonUtility.FromJson<QuestDatabase>(questsJson) ?? new QuestDatabase();
            db.World = JsonUtility.FromJson<WorldDatabase>(worldJson) ?? new WorldDatabase();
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
        }

        public CharacterData GetCharacter(string id) => id != null && _characters.TryGetValue(id, out var c) ? c : null;
        public QuestData GetQuest(string id) => id != null && _quests.TryGetValue(id, out var q) ? q : null;
        public ItemData GetItem(string id) => id != null && _items.TryGetValue(id, out var i) ? i : null;
        public BuffData GetBuff(string id) => id != null && _buffs.TryGetValue(id, out var b) ? b : null;
        public FactionData GetFaction(string id) => id != null && _factions.TryGetValue(id, out var f) ? f : null;
        public PlayableCharacterData GetPlayable(string id) => id != null && _playables.TryGetValue(id, out var p) ? p : null;
        public DistrictData GetDistrict(string id) => id != null && _districts.TryGetValue(id, out var d) ? d : null;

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
            return errors;
        }
    }
}
