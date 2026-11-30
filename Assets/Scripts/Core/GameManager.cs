using System.Collections.Generic;
using Deutschland.Data;
using Deutschland.Player;
using Deutschland.Quests;
using Deutschland.Save;
using Deutschland.Stats;
using UnityEngine;

namespace Deutschland.Core
{
    /// <summary>
    /// Einstiegspunkt. Lädt die Daten, startet über die Charakterauswahl ein neues Spiel
    /// oder lädt einen Spielstand, und hält Stats, Inventar und Quests.
    /// F5 speichert, F9 lädt, P bezahlt offene Bußgelder.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Tooltip("Die Spielfigur in der Szene.")]
        public PlayerController player;

        [Tooltip("Nur Quests anbieten, die in quests.json als prototype markiert sind.")]
        public bool prototypeQuestsOnly = true;

        public GameDatabase Database { get; private set; }
        public PlayerStats Stats { get; private set; }
        public Inventory Inventory { get; private set; }
        public QuestManager Quests { get; private set; }
        public PlayableCharacterData PlayerCharacter { get; private set; }

        /// <summary>True, solange die Charakterauswahl offen ist.</summary>
        public bool InCharacterSelect { get; private set; } = true;

        readonly HashSet<string> _metCharacters = new HashSet<string>();

        public event System.Action GameStarted;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            Database = GameDatabase.LoadFromStreamingAssets();
            foreach (var error in Database.Validate())
                Debug.LogWarning("[Daten] " + error);

            if (player == null) player = FindFirstObjectByType<PlayerController>();
        }

        void Start()
        {
            InCharacterSelect = true;
            if (player != null) player.InputLocked = true;

            // Ohne Auswahlbildschirm in der Szene direkt mit der ersten Figur starten.
            if (FindFirstObjectByType<UI.CharacterSelectScreen>() == null)
            {
                var first = Database.World.playableCharacters.Length > 0 ? Database.World.playableCharacters[0] : null;
                StartNewGame(first);
            }
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Quests?.Unbind();
                Instance = null;
            }
        }

        void Update()
        {
            if (InCharacterSelect) return;
            if (InputReader.SavePressed) SaveGame();
            if (InputReader.LoadPressed) LoadGame();
            if (InputReader.PayFinesPressed)
            {
                int paid = Stats.PayFines();
                GameEvents.RaiseToast(paid > 0 ? $"{paid} € Bußgeld bezahlt. Ordnung muss sein." : "Keine offenen Bußgelder. Oder kein Geld.");
            }
        }

        /// <summary>Wird von der Charakterauswahl aufgerufen.</summary>
        public void StartNewGame(PlayableCharacterData character)
        {
            PlayerCharacter = character;
            Quests?.Unbind();
            Stats = PlayerStats.CreateNew(Database.World, character);
            Inventory = new Inventory();
            Quests = new QuestManager(Database, Stats, Inventory) { PrototypeOnly = prototypeQuestsOnly };
            Quests.Bind();
            _metCharacters.Clear();
            BeginPlay();
            if (character != null)
                GameEvents.RaiseToast($"Du spielst {character.name} ({Database.FactionName(character.faction)}).");
        }

        void BeginPlay()
        {
            InCharacterSelect = false;
            if (player != null)
            {
                player.InputLocked = false;
                player.ApplyAppearance(PlayerCharacter);
            }
            if (UI.HUD.Instance != null) UI.HUD.Instance.SetGameplayVisible(true);
            GameStarted?.Invoke();
            GameEvents.RaiseStatsChanged();
            GameEvents.RaiseQuestsChanged();
        }

        public bool HasMet(string characterId) => _metCharacters.Contains(characterId);
        public void MarkMet(string characterId) => _metCharacters.Add(characterId);

        public void SaveGame()
        {
            if (Stats == null) return;
            var data = new SaveData
            {
                stats = Stats,
                inventory = Inventory,
                quests = Quests.ExportStates(),
                playerPosition = player != null ? player.transform.position : Vector3.zero,
                metCharacters = new List<string>(_metCharacters)
            };
            SaveSystem.Write(data);
            GameEvents.RaiseToast("Spielstand gespeichert.");
        }

        public bool LoadGame()
        {
            var data = SaveSystem.Read();
            if (data == null || data.stats == null)
            {
                GameEvents.RaiseToast("Kein Spielstand gefunden.");
                return false;
            }

            Quests?.Unbind();
            Stats = data.stats;
            Inventory = data.inventory ?? new Inventory();
            Quests = new QuestManager(Database, Stats, Inventory, data.quests) { PrototypeOnly = prototypeQuestsOnly };
            Quests.Bind();
            PlayerCharacter = Database.GetPlayable(Stats.playerCharacterId);
            _metCharacters.Clear();
            foreach (var id in data.metCharacters) _metCharacters.Add(id);
            if (player != null) player.Teleport(data.playerPosition);

            BeginPlay();
            GameEvents.RaiseToast($"Spielstand vom {data.savedAt} geladen.");
            return true;
        }
    }
}
