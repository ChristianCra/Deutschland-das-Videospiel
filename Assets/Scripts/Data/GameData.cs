using System;
using System.Collections.Generic;

// Datenklassen für die JSON-Dateien in Assets/StreamingAssets/Data.
// Alles ist JsonUtility-kompatibel: öffentliche Felder, keine Dictionaries, Arrays statt verschachtelter Maps.
namespace Deutschland.Data
{
    // ---------- Charaktere ----------

    [Serializable]
    public class CharacterDatabase
    {
        public List<CharacterData> characters = new List<CharacterData>();
    }

    [Serializable]
    public class CharacterData
    {
        public string id;
        public string name;
        public string faction;
        public string category;
        public string role;
        public string location;
        public string[] greeting = new string[0];
        public string[] idleLines = new string[0];
        /// <summary>Zurufe als Sprechblase, ohne dass man die Figur anspricht (Sprachdatei ambient_1, _2, ...).</summary>
        public string[] ambientLines = new string[0];
        public string[] abilities = new string[0];
        public string[] questIds = new string[0];
        /// <summary>Figur hat immer eine Vape in der Hand und pafft ab und zu (Characters/DauerVape.cs), z. B. Monti.</summary>
        public bool dauerVape;
        /// <summary>Farbe der Vape als Hex, leer = Standard-Lila.</summary>
        public string vapeFarbe;
    }

    // ---------- Quests ----------

    [Serializable]
    public class QuestDatabase
    {
        public List<QuestData> quests = new List<QuestData>();
    }

    [Serializable]
    public class QuestData
    {
        public string id;
        public string title;
        public string giverId;
        public string faction;
        public string summary;
        /// <summary>true = in der Prototyp-Szene spielbar.</summary>
        public bool prototype;
        public QuestTrigger trigger = new QuestTrigger();
        public StatCondition[] requirements = new StatCondition[0];
        public QuestObjective[] objectives = new QuestObjective[0];
        public QuestReward reward = new QuestReward();
        public string nextQuestId;
        public QuestDialogue dialogue = new QuestDialogue();
    }

    /// <summary>
    /// Wann eine Quest freigeschaltet wird.
    /// type: "none" (sofort), "enter_area" (target = Areal-ID), "quest_completed" (target = Quest-ID),
    /// "talk_to_giver" (sobald man mit dem Questgeber spricht).
    /// </summary>
    [Serializable]
    public class QuestTrigger
    {
        public string type = "none";
        public string target;
    }

    /// <summary>
    /// Bedingung auf einen Spielerwert.
    /// stat: kontostand, almanLevel, flensburgPunkte, ruf, bussgelder, level oder "rep:&lt;fraktion&gt;".
    /// op: &gt;=, &lt;=, &gt;, &lt;, ==
    /// </summary>
    [Serializable]
    public class StatCondition
    {
        public string stat;
        public string op = ">=";
        public float value;
    }

    /// <summary>
    /// Ein Questziel. Ziele werden der Reihe nach abgearbeitet.
    /// type: "reach_area", "interact", "collect_item", "talk_to".
    /// </summary>
    [Serializable]
    public class QuestObjective
    {
        public string id;
        public string description;
        public string type;
        public string targetId;
        public int count = 1;
        public string consumeItemId;
        public int consumeItemCount = 1;
        public string interactPrompt;
        public string[] dialogue = new string[0];
    }

    [Serializable]
    public class QuestReward
    {
        public int money;
        public int almanLevel;
        public int ruf;
        public FactionAmount[] factionRep = new FactionAmount[0];
        public string[] items = new string[0];
        public string[] buffs = new string[0];
        public string[] titles = new string[0];
        public string[] unlocks = new string[0];
    }

    [Serializable]
    public class QuestDialogue
    {
        public string[] offer = new string[0];
        public string[] accept = new string[0];
        public string[] decline = new string[0];
        public string[] inProgress = new string[0];
        public string[] complete = new string[0];
        /// <summary>Text der Antwort-Felder zum Annehmen/Ablehnen. Leer = "Annehmen"/"Ablehnen". Die Spielfigur spricht nicht, das ist nur Text.</summary>
        public string acceptAnswer = "";
        public string declineAnswer = "";
    }

    [Serializable]
    public class FactionAmount
    {
        public string faction;
        public int amount;
    }

    // ---------- Welt ----------

    [Serializable]
    public class WorldDatabase
    {
        public StartStats startStats = new StartStats();
        public FactionAmount[] startFactionRep = new FactionAmount[0];
        public FactionData[] factions = new FactionData[0];
        /// <summary>Ränge, die für jede Fraktion gelten (Phase 5). Der letzte Rang trägt den endTitle der Fraktion, falls gesetzt.</summary>
        public FactionRank[] factionRanks = new FactionRank[0];
        public DistrictData[] districts = new DistrictData[0];
        public VehicleData[] vehicles = new VehicleData[0];
        public ItemData[] items = new ItemData[0];
        public BuffData[] buffs = new BuffData[0];
        public string[] jobs = new string[0];
        public string[] tickets = new string[0];
        public string[] railEvents = new string[0];
        public string[] ratings = new string[0];
        public PlayableCharacterData[] playableCharacters = new PlayableCharacterData[0];
    }

    /// <summary>Spielbare Figur aus der Charakterauswahl. Jede gehört genau einer Fraktion an.</summary>
    [Serializable]
    public class PlayableCharacterData
    {
        public string id;
        public string name;
        public string faction;
        public string job;
        public string description;
        public int kontostandBonus;
        public int almanLevelBonus;
        public int rufBonus;
        /// <summary>Start-Ruf bei der eigenen Fraktion.</summary>
        public int startFactionRep = 15;
        /// <summary>Hex-Farbe, z. B. "#3BA3FF", für Spielfigur und Auswahlkarte.</summary>
        public string color = "#FFFFFF";
        public string perk;
    }

    [Serializable]
    public class StartStats
    {
        public int kontostand = 250;
        public int almanLevel = 10;
        public int flensburgPunkte;
        public int ruf = 5;
        public int bussgelder;
        public int level = 1;
    }

    [Serializable]
    public class FactionData
    {
        public string id;
        public string name;
        public string endTitle;
        /// <summary>Vorteile ab einem bestimmten Ruf bei dieser Fraktion (Phase 5).</summary>
        public FactionPerk[] perks = new FactionPerk[0];
        /// <summary>Wer bei dieser Fraktion Ruf gewinnt, verliert die Hälfte davon bei den Rivalen.</summary>
        public string[] rivalen = new string[0];
    }

    [Serializable]
    public class FactionRank
    {
        public int ab;
        public string titel;
    }

    /// <summary>
    /// Fraktionsvorteil. Der Code kennt: bussgeld_rabatt (Anteil), kontrolle_kulanz, toev_rabatt (Anteil),
    /// tanken_rabatt (€ pro Liter), casino_glueck (zusätzliche Gewinnchance), ruf_bonus (Ruf pro Quest).
    /// </summary>
    [Serializable]
    public class FactionPerk
    {
        public int ab;
        public string id;
        public float wert;
        public string text;
    }

    [Serializable]
    public class DistrictData
    {
        public string id;
        public string name;
        public string[] contents = new string[0];
    }

    /// <summary>
    /// Fahrzeugklasse. Versicherung und Wartung werden pro Abrechnungszeitraum fällig
    /// (traffic.json → settings.costIntervalSeconds). kaufpreis 0 = nicht käuflich.
    /// Maße in Metern, Fahrzeug-Vorderseite zeigt in +Z.
    /// </summary>
    [Serializable]
    public class VehicleData
    {
        public string id;
        public string name;
        public int versicherung;
        public int wartung;
        public int kaufpreis;
        public float maxSpeedKmh = 150f;
        /// <summary>Beschleunigung in m/s².</summary>
        public float beschleunigung = 6f;
        public float tankLiter = 50f;
        public float verbrauchL100km = 7f;
        /// <summary>"benzin" oder "diesel", passend zu traffic.json → fuelPrices.</summary>
        public string kraftstoff = "benzin";
        public float laenge = 4.2f;
        public float breite = 1.8f;
        public float hoehe = 1.5f;
        public float masse = 1200f;
        public string farbe = "#AAAAAA";
        public string beschreibung;
        /// <summary>Nötige Führerscheinklasse aus ordnung.json, z. B. "B", "C" oder "T" (Phase 3).</summary>
        public string fuehrerscheinklasse = "B";
    }

    [Serializable]
    public class ItemData
    {
        public string id;
        public string name;
        public string description;
    }

    [Serializable]
    public class BuffData
    {
        public string id;
        public string name;
        public string description;
        public float speedMultiplier = 1f;
        public float duration = 30f;
    }
}
