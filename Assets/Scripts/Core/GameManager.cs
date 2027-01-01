using System.Collections.Generic;
using Deutschland.Characters;
using Deutschland.Data;
using Deutschland.Law;
using Deutschland.Player;
using Deutschland.Quests;
using Deutschland.Save;
using Deutschland.Stats;
using Deutschland.Traffic;
using Deutschland.Vehicles;
using UnityEngine;

namespace Deutschland.Core
{
    /// <summary>
    /// Einstiegspunkt. Lädt die Daten, startet über die Charakterauswahl ein neues Spiel
    /// oder lädt einen Spielstand, und hält Stats, Inventar und Quests.
    /// F5 speichert, F9 lädt, P bezahlt offene Bußgelder, Esc pausiert.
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
        /// <summary>Ränge, Vorteile und Rivalen der Fraktionen (Phase 5).</summary>
        public Deutschland.Factions.FactionSystem Factions { get; private set; }
        /// <summary>Immobilien, Unternehmen und Monatsabrechnung (Phase 6).</summary>
        public Deutschland.Economy.Wirtschaft Wirtschaft { get; private set; }
        /// <summary>Eigenes Zuhause: Wohnsitz, Möbel, Gemütlichkeit (wohnen.json).</summary>
        public Deutschland.Wohnen.Zuhause Zuhause { get; private set; }
        public PlayerStats Stats { get; private set; }
        public Inventory Inventory { get; private set; }
        public QuestManager Quests { get; private set; }
        /// <summary>Eigene Fahrzeuge, Versicherung und Wartung (Phase 2).</summary>
        public Garage Garage { get; private set; }
        /// <summary>Bußgeldstelle, Flensburg und Führerschein (Phase 3).</summary>
        public Bussgeldstelle Ordnung { get; private set; }
        public PlayableCharacterData PlayerCharacter { get; private set; }
        public PlayerLook PlayerAppearance { get; private set; }

        /// <summary>True, solange kein Spiel läuft (Hauptmenü oder Charakterauswahl).</summary>
        public bool InCharacterSelect { get; private set; } = true;

        /// <summary>Pausenmenü offen: Zeit steht, Eingaben in der Welt sind gesperrt.</summary>
        public bool Paused { get; private set; }

        /// <summary>Gespielte Zeit dieses Spielstands in Sekunden.</summary>
        public float PlayTime { get; private set; }

        [Tooltip("Automatisch speichern alle n Sekunden Spielzeit (0 = aus).")]
        public float autosaveSeconds = 300f;
        float _autosaveTimer;

        readonly HashSet<string> _metCharacters = new HashSet<string>();
        Vector3 _startPosition;

        readonly Dictionary<string, World.WorldInteractable> _questObjects = new Dictionary<string, World.WorldInteractable>();
        public event System.Action GameStarted;

        internal void RegisterQuestObject(string id, World.WorldInteractable target) => _questObjects.Add(id, target);

        void RestoreQuestObjects(List<QuestObjectUse> uses)
        {
            foreach (var target in _questObjects.Values) target.RestoreUseCount(0);
            if (uses == null) return;
            foreach (var use in uses)
                if (!string.IsNullOrEmpty(use.id) && _questObjects.TryGetValue(use.id, out var target))
                    target.RestoreUseCount(use.count);
        }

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
            if (player != null) _startPosition = player.transform.position;

            GameSettings.Apply();
            // Szenen, die vor den Menüs gebaut wurden, bekommen das Menü hier dazu.
            if (FindFirstObjectByType<UI.MenuSystem>() == null) gameObject.AddComponent<UI.MenuSystem>();
            // Dasselbe für den Tag-Nacht-Wechsel aus der Grafik-Phase.
            if (FindFirstObjectByType<World.DayNightCycle>() == null) gameObject.AddComponent<World.DayNightCycle>();
            // Alltag: Wetter, Jahreszeiten, Feste, Mülltrennung, Nachbarn (alltag.json).
            if (FindFirstObjectByType<Alltag.AlltagSystem>() == null) gameObject.AddComponent<Alltag.AlltagSystem>();
            // Haustüren und Innenräume fürs eigene Zuhause.
            if (FindFirstObjectByType<Deutschland.Wohnen.ZuhauseWelt>() == null) gameObject.AddComponent<Deutschland.Wohnen.ZuhauseWelt>();
            if (FindFirstObjectByType<Koop.KoopManager>() == null) gameObject.AddComponent<Koop.KoopManager>();
        }

        void Start()
        {
            InCharacterSelect = true;
            if (player != null) player.InputLocked = true;

            foreach (var target in FindObjectsByType<World.WorldInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!target.oneShot || string.IsNullOrEmpty(target.requiredActiveQuestId)) continue;
                var position = target.transform.position;
                string id = System.FormattableString.Invariant(
                    $"scene:{target.gameObject.scene.name}:{target.requiredActiveQuestId}:{target.eventId}:{position.x:R}:{position.y:R}:{position.z:R}");
                RegisterQuestObject(id, target);
            }

            var characters = Database.World.playableCharacters;
            var first = characters.Length > 0 ? characters[0] : null;

            // Ohne Menü und Auswahlbildschirm in der Szene direkt mit der ersten Figur starten.
            if (FindFirstObjectByType<UI.MenuSystem>() == null && FindFirstObjectByType<UI.CharacterSelectScreen>() == null)
            {
                StartNewGame(first);
            }
            else if (player != null)
            {
                player.ApplyAppearance(first);
            }
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Quests?.Unbind();
                Ordnung?.Unbind();
                Factions?.Unbind();
                Time.timeScale = 1f;
                Instance = null;
            }
        }

        void Update()
        {
            if (InCharacterSelect || Paused) return;
            PlayTime += Time.unscaledDeltaTime;
            if (autosaveSeconds > 0f)
            {
                _autosaveTimer += Time.deltaTime;
                if (_autosaveTimer >= autosaveSeconds && CanSaveNow)
                {
                    _autosaveTimer = 0f;
                    SaveGame(SaveSystem.AutoSlot, quiet: true);
                }
            }
            Garage?.Tick(Time.deltaTime, Database, Stats);
            Wirtschaft?.Tick(Time.deltaTime);
            if (Ordnung != null)
            {
                var driver = PlayerDriver.Instance;
                bool unterwegs = driver != null && driver.IsDriving && driver.Current.SpeedKmh > 15f;
                Ordnung.Tick(Time.deltaTime, unterwegs);
            }
            if (InputReader.SavePressed)
            {
                if (CanSaveNow) SaveGame();
                else GameEvents.RaiseToast("Gerade kann nicht gespeichert werden.");
            }
            if (InputReader.LoadPressed) LoadGame();
            if (InputReader.PayFinesPressed)
            {
                int paid = Stats.PayFines();
                Ordnung?.OnFinesPaid(paid);
                GameEvents.RaiseToast(paid > 0 ? $"{paid} € Bußgeld bezahlt. Ordnung muss sein." : "Keine offenen Bußgelder. Oder kein Geld.");
            }
        }

        /// <summary>Wird von der Charakterauswahl aufgerufen.</summary>
        public void StartNewGame(PlayableCharacterData character, PlayerLook look = default)
        {
            Audio.Sfx.ResetTracking();
            PlayerCharacter = character;
            PlayerAppearance = look;
            ExitVehicleNow();
            Quests?.Unbind();
            Stats = PlayerStats.CreateNew(Database.World, character);
            Inventory = new Inventory();
            Garage = Garage.CreateNew(Database);
            SetOrdnung(DriverRecord.CreateNew(Database.Ordnung, Stats.almanLevel));
            Quests = new QuestManager(Database, Stats, Inventory) { PrototypeOnly = prototypeQuestsOnly };
            Quests.Bind();
            SetFactions();
            Wirtschaft = new Deutschland.Economy.Wirtschaft(Database, Stats, Inventory);
            Zuhause = new Deutschland.Wohnen.Zuhause(Database, Stats, Wirtschaft);
            _metCharacters.Clear();
            PlayTime = 0f;
            _autosaveTimer = 0f;
            World.DayNightCycle.Instance?.SetHour(Database.Grafik.tageszeit.startStunde);
            Alltag.AlltagSystem.Import(null);
            RestoreQuestObjects(null);
            // Aus dem Hauptmenü neu gestartet: nicht dort weitermachen, wo das alte Spiel stand.
            if (player != null) player.Teleport(_startPosition);
            BeginPlay();
            if (character != null)
                GameEvents.RaiseToast($"Du spielst {character.name} ({Database.FactionName(character.faction)}).");
            UI.Tutorial.BeginIfWanted();
        }

        void BeginPlay()
        {
            SetPaused(false);
            InCharacterSelect = false;
            if (player != null)
            {
                player.InputLocked = false;
                player.ApplyAppearance(PlayerCharacter, PlayerAppearance);
            }
            if (UI.HUD.Instance != null) UI.HUD.Instance.SetGameplayVisible(true);
            GameStarted?.Invoke();
            GameEvents.RaiseStatsChanged();
            GameEvents.RaiseQuestsChanged();
        }

        void SetFactions()
        {
            Factions?.Unbind();
            Factions = new Deutschland.Factions.FactionSystem(Database, Stats);
            Factions.Bind();
        }

        public void ChangeAppearance(PlayerLook look)
        {
            PlayerAppearance = look;
            if (player != null) player.ApplyAppearance(PlayerCharacter, PlayerAppearance);
        }

        void SetOrdnung(DriverRecord record)
        {
            Ordnung?.Unbind();
            Ordnung = new Bussgeldstelle(Database, Stats, record);
            Ordnung.Bind();
        }

        static void ExitVehicleNow()
        {
            var driver = PlayerDriver.Instance;
            if (driver != null && driver.IsDriving) driver.Exit(force: true);
            Koop.KoopManager.Instance?.Aussteigen(force: true);
        }

        /// <summary>Pausenmenü: Zeit anhalten und Spielfigur sperren. Im Koop läuft die Zeit weiter, die anderen warten nicht.</summary>
        public void SetPaused(bool paused)
        {
            Paused = paused;
            Time.timeScale = paused && !Koop.KoopManager.Aktiv ? 0f : 1f;
            bool dialog = Dialogue.DialogueManager.Instance != null && Dialogue.DialogueManager.Instance.IsOpen;
            if (player != null && !InCharacterSelect) player.InputLocked = paused || dialog || Alltag.MinispielFenster.Offen != null;
        }

        /// <summary>Laufendes Spiel verlassen und zurück ins Hauptmenü. Nicht gespeicherter Fortschritt geht verloren.</summary>
        public void ReturnToMainMenu()
        {
            if (Dialogue.DialogueManager.Instance != null) Dialogue.DialogueManager.Instance.Abort();
            UI.Tutorial.Stop();
            ExitVehicleNow();
            SetPaused(false);
            InCharacterSelect = true;
            if (player != null) player.InputLocked = true;
            if (UI.HUD.Instance != null)
            {
                UI.HUD.Instance.HideDialogue();
                UI.HUD.Instance.SetGameplayVisible(false);
            }
        }

        /// <summary>Bahnfahrt oder Schlaf läuft: Pause, Speichern und Laden würden den Ablauf zerreißen.</summary>
        public bool AblaufLaeuft => BahnAutomat.Unterwegs || Deutschland.Wohnen.ZuhauseWelt.Instance?.Schlaeft == true;

        /// <summary>Während eines Dialogs wird nicht gespeichert.</summary>
        public bool CanSaveNow => !AblaufLaeuft && Stats != null && !InCharacterSelect && player?.IsClimbing != true && (Dialogue.DialogueManager.Instance == null || !Dialogue.DialogueManager.Instance.IsOpen);

        public bool HasMet(string characterId) => _metCharacters.Contains(characterId);
        public void MarkMet(string characterId) => _metCharacters.Add(characterId);

        public void SaveGame() => SaveGame(SaveSystem.QuickSlot);

        public void SaveGame(int slot, bool quiet = false)
        {
            if (Stats == null || player?.IsClimbing == true) return;
            if (TrafficManager.Instance != null) TrafficManager.Instance.WriteBackOwned();
            var driver = PlayerDriver.Instance;
            Vector3 position = player != null ? player.transform.position : Vector3.zero;
            // Im Auto gespeichert: nach dem Laden steht man neben dem Auto.
            if (driver != null && driver.IsDriving) position = driver.ExitPosition();
            position = Koop.KoopManager.Instance?.Ausstieg ?? position;
            // Im eigenen Zuhause gespeichert: nach dem Laden steht man vor der Haustür.
            var heim = Deutschland.Wohnen.ZuhauseWelt.Instance;
            if (heim != null && heim.Drinnen) position = heim.AussenPosition;
            var data = new SaveData
            {
                stats = Stats,
                inventory = Inventory,
                quests = Quests.ExportStates(),
                playerPosition = position,
                metCharacters = new List<string>(_metCharacters),
                garage = Garage,
                fahrer = Ordnung != null ? Ordnung.Record : null,
                wirtschaft = Wirtschaft != null ? Wirtschaft.State : null,
                zuhause = Zuhause != null ? Zuhause.State : null,
                figur = PlayerCharacter != null ? PlayerCharacter.name : Stats.playerCharacterId,
                aussehen = PlayerAppearance,
                spielzeit = PlayTime,
                alltag = Alltag.AlltagSystem.Export(),
                uhrzeit = World.DayNightCycle.Instance != null ? World.DayNightCycle.Instance.Hour : -1f
            };
            foreach (var entry in _questObjects)
                if (entry.Value.UseCount > 0)
                    data.questObjectUses.Add(new QuestObjectUse { id = entry.Key, count = entry.Value.UseCount });
            if (!SaveSystem.Write(data, slot))
            {
                GameEvents.RaiseToast($"Speichern fehlgeschlagen: {SaveSystem.SlotName(slot)}.");
                return;
            }
            if (!quiet) GameEvents.RaiseToast($"Gespeichert: {SaveSystem.SlotName(slot)}.");
        }

        public bool LoadGame() => LoadGame(SaveSystem.QuickSlot);

        public bool LoadGame(int slot)
        {
            if (player?.IsClimbing == true || AblaufLaeuft) return false;
            var data = SaveSystem.Read(slot);
            if (data == null)
            {
                GameEvents.RaiseToast("Kein Spielstand gefunden.");
                return false;
            }

            Audio.Sfx.ResetTracking();
            UI.Tutorial.Stop();
            // Sonst wirken die Antworten eines offenen Gesprächs auf den geladenen Spielstand.
            if (Dialogue.DialogueManager.Instance != null) Dialogue.DialogueManager.Instance.Abort();
            Alltag.MinispielFenster.Offen?.Schliessen();
            ExitVehicleNow();
            Quests?.Unbind();
            Stats = data.stats;
            Inventory = data.inventory ?? new Inventory();
            // Spielstände aus Phase 1 haben noch keine Garage.
            Garage = data.version >= 2 && data.garage != null ? data.garage : Garage.CreateNew(Database);
            // Spielstände vor Phase 3: Führerschein Klasse B, leere Akte, TÖV bald fällig.
            bool hatAkte = data.version >= 3 && data.fahrer != null && data.fahrer.klassen != null;
            SetOrdnung(hatAkte ? data.fahrer : DriverRecord.CreateNew(Database.Ordnung, Stats.almanLevel));
            if (data.version < 3)
                foreach (var v in Garage.vehicles)
                    v.toevBis = Ordnung.Jetzt + Database.Ordnung.toev.startRestMonate * Database.Ordnung.monatSekunden;
            Quests = new QuestManager(Database, Stats, Inventory, data.quests) { PrototypeOnly = prototypeQuestsOnly };
            Quests.Bind();
            SetFactions();
            // Spielstände vor Phase 6 haben noch keinen Besitz.
            Wirtschaft = new Deutschland.Economy.Wirtschaft(Database, Stats, Inventory, data.version >= 4 ? data.wirtschaft : null);
            // Ältere Spielstände haben noch kein Zuhause: dann leer.
            Zuhause = new Deutschland.Wohnen.Zuhause(Database, Stats, Wirtschaft, data.zuhause);
            PlayerCharacter = Database.GetPlayable(Stats.playerCharacterId);
            PlayerAppearance = data.aussehen;
            _metCharacters.Clear();
            foreach (var id in data.metCharacters) _metCharacters.Add(id);
            PlayTime = data.spielzeit;
            _autosaveTimer = 0f;
            if (data.uhrzeit >= 0f) World.DayNightCycle.Instance?.SetHour(data.uhrzeit);
            // Spielstände ohne Alltag starten mit frischem Kalender und Sonne.
            Alltag.AlltagSystem.Import(data.alltag != null && data.alltag.zaehler != null ? data.alltag : null);
            RestoreQuestObjects(data.questObjectUses);
            if (player != null)
            {
                var landscape = World.WorldStreamer.Instance?.Landscape;
                player.Teleport(landscape != null ? landscape.RecoverSavedPosition(data.playerPosition) : data.playerPosition);
            }

            Quests.ReconcileCollectionProgress();
            BeginPlay();
            GameEvents.RaiseToast($"Spielstand vom {data.savedAt} geladen.");
            return true;
        }
    }
}
