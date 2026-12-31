using System;

// Datenklassen für Assets/StreamingAssets/Data/traffic.json (Phase 2: Fahrzeuge, Verkehr, Tankstellen).
// Alle Positionen sind Weltkoordinaten in Metern (x/z). Sie hängen nicht an einer Szene,
// damit die Daten später beim Kachel-Streaming der 4 × 4 km Karte (Phase 4) weiter passen.
namespace Deutschland.Data
{
    [Serializable]
    public class TrafficDatabase
    {
        public TrafficSettings settings = new TrafficSettings();
        public RoadNodeData[] nodes = new RoadNodeData[0];
        public RoadEdgeData[] edges = new RoadEdgeData[0];
        public TrafficLightData[] trafficLights = new TrafficLightData[0];
        public SpeedCameraData[] speedCameras = new SpeedCameraData[0];
        public PoliceCheckData[] policeChecks = new PoliceCheckData[0];
        public ConstructionSiteData[] constructionSites = new ConstructionSiteData[0];
        public FuelPriceData[] fuelPrices = new FuelPriceData[0];
        public FuelFluctuation fuelFluctuation = new FuelFluctuation();
        public GasStationData[] gasStations = new GasStationData[0];
        public ParkedVehicleData[] parkedVehicles = new ParkedVehicleData[0];
        public WeightedVehicle[] aiMix = new WeightedVehicle[0];
        public TrafficTexts texts = new TrafficTexts();
        /// <summary>Bahn: Fahrkartenautomaten an den Bahnhöfen, Fahrten mit Verspätung und Ausfall.</summary>
        public BahnData bahn = new BahnData();
    }

    [Serializable]
    public class BahnData
    {
        public string name = "Bahn";
        /// <summary>Fraktion, die bei jeder Fahrt +1 Ruf gibt (leer = keine).</summary>
        public string fraktion = "";
        public int preisGrund = 4;
        public float preisProKm = 2.5f;
        /// <summary>Wahrscheinlichkeiten. Was übrig bleibt, ist Schienenersatzverkehr.</summary>
        public float puenktlich = 0.45f;
        public float verspaetung = 0.38f;
        public float ausfall = 0.1f;
        /// <summary>Verspätung in Minuten (Anzeige). Echte Wartezeit: Minuten / 10 Sekunden.</summary>
        public int verspaetungMin = 5;
        public int verspaetungMax = 55;
        public int erstattungProzent = 25;
        public BahnStationData[] stationen = new BahnStationData[0];
        public string[] gruende = new string[0];
        public BahnTexte texte = new BahnTexte();

        public BahnStationData Station(string id)
        {
            foreach (var s in stationen) if (s != null && s.id == id) return s;
            return null;
        }
    }

    [Serializable]
    public class BahnStationData
    {
        public string id;
        public string name;
        /// <summary>Fahrkartenautomat.</summary>
        public float x, z, rotY;
        /// <summary>Hier steht man nach der Fahrt.</summary>
        public float ankunftX, ankunftZ;
    }

    [Serializable]
    public class BahnTexte
    {
        public string automat = "Fahrkartenautomat.";
        public string puenktlich = "Pünktlich!";
        public string ausfall = "Zug fällt aus. {erstattung} € zurück.";
        public string imAuto = "Erst aussteigen.";
        public string keinGeld = "Zu wenig Geld.";
    }

    [Serializable]
    public class TrafficSettings
    {
        /// <summary>Kantenlänge einer Streaming-Kachel (Phase 4).</summary>
        public float tileSize = 250f;
        public float mapSize = 4000f;
        public float mapOriginX = -2000f;
        public float mapOriginZ = -2000f;

        /// <summary>Abstand der Fahrspur-Mitte zur Straßenmitte (Rechtsverkehr).</summary>
        public float laneOffset = 2f;
        /// <summary>Abstand der Haltelinie vor einer Ampel-Kreuzung.</summary>
        public float stopLineDistance = 7f;
        public float autobahnRichtgeschwindigkeit = 130f;
        public int aiCarCount = 8;
        /// <summary>KI-Autos entstehen in diesem Umkreis um den Spieler (Phase 4: die Karte ist 4 × 4 km groß).</summary>
        public float aiSpawnRadius = 450f;
        /// <summary>Weiter weg werden KI-Autos außer Sicht neu in der Nähe eingesetzt.</summary>
        public float aiDespawnRadius = 800f;
        /// <summary>So nah am Spieler taucht kein KI-Auto plötzlich auf.</summary>
        public float aiMinSpawnDistance = 80f;

        public string starterVehicleId = "kleinwagen";
        public float starterX, starterZ, starterRotY;

        /// <summary>So oft werden Versicherung und Wartung fällig ("ein Spielmonat").</summary>
        public float costIntervalSeconds = 600f;
        public int selbstbeteiligung = 150;
        public int schadenOhneVersicherung = 1500;
        public float accidentMinImpactKmh = 15f;
        public int pannenhilfeKosten = 80;
        public float pannenhilfeLiter = 5f;

        public float accidentChancePerMinute = 0.25f;
        public float accidentDurationSeconds = 45f;
        public float jamSpeedKmh = 8f;
        public int jamMinCars = 3;
        public float jamAnnounceCooldown = 60f;
    }

    /// <summary>Knoten im Straßengraph: Kreuzung, Kurve oder Sackgasse.</summary>
    [Serializable]
    public class RoadNodeData
    {
        public string id;
        public string name;
        public float x;
        public float z;
    }

    /// <summary>
    /// Straßenabschnitt zwischen zwei Knoten.
    /// speedLimit in km/h, 0 = unbegrenzt (Autobahn, Richtgeschwindigkeit gilt für die KI).
    /// roadType: "innerorts", "landstrasse", "autobahn".
    /// </summary>
    [Serializable]
    public class RoadEdgeData
    {
        public string id;
        public string name;
        public string from;
        public string to;
        public float speedLimit = 50f;
        public string roadType = "innerorts";
        public bool oneWay;
        public float width = 8f;
        public string district;
    }

    /// <summary>
    /// Ampel an einem Knoten. Zwei Phasen: Zufahrten entlang der X-Achse, dann entlang der Z-Achse.
    /// followPedestrianLight: Autos haben Grün, solange die Fußgängerampel (RedLightZone) Rot zeigt.
    /// </summary>
    [Serializable]
    public class TrafficLightData
    {
        public string nodeId;
        public float greenSeconds = 8f;
        public float yellowSeconds = 2f;
        public bool followPedestrianLight;
        public string exitEdgeId;
    }

    /// <summary>Blitzer. speedLimit 0 = Tempolimit der Kante (inkl. Baustelle).</summary>
    [Serializable]
    public class SpeedCameraData
    {
        public string id;
        public string edgeId;
        public float x;
        public float z;
        public float speedLimit;
        public string description;
    }

    [Serializable]
    public class PoliceCheckData
    {
        public string id;
        public string edgeId;
        public float x;
        public float z;
        public float activeSeconds = 60f;
        public float pauseSeconds = 90f;
    }

    /// <summary>mode: "closed" (Kante gesperrt) oder "narrowed" (Tempolimit speedLimit).</summary>
    [Serializable]
    public class ConstructionSiteData
    {
        public string id;
        public string edgeId;
        public string mode = "narrowed";
        public float speedLimit = 30f;
        public string name;
        public string sign;
    }

    [Serializable]
    public class FuelPriceData
    {
        public string kraftstoff;
        public string name;
        public float basePrice;
    }

    [Serializable]
    public class FuelFluctuation
    {
        public float amplitude = 0.1f;
        public float periodSeconds = 240f;
    }

    [Serializable]
    public class GasStationData
    {
        public string id;
        public string name;
        public float x;
        public float z;
        public float rotY;
        public float priceOffset;
        public string slogan;
    }

    /// <summary>mode: "for_sale" (kaufbar), "locked" (nur ansehen).</summary>
    [Serializable]
    public class ParkedVehicleData
    {
        public string id;
        public string vehicleId;
        public float x;
        public float z;
        public float rotY;
        /// <summary>locked (nur ansehen), for_sale (beim Händler) oder quest (gehört zu einer Quest).</summary>
        public string mode = "locked";

        // Nur für mode "for_sale":
        /// <summary>Preis beim Händler. 0 = Listenpreis (kaufpreis aus world.json).</summary>
        public int preis;
        /// <summary>Zustand (0–100), in dem das Auto beim Händler steht.</summary>
        public float verkaufZustand = 90f;

        // Nur für mode "quest":
        /// <summary>Quest, in der das Auto gesucht wird. Vorher und nachher ist es abgeschlossen.</summary>
        public string questId;
        /// <summary>Zustand (0–100) und Liter im Tank, wenn man das Auto findet.</summary>
        public float startZustand = 100f;
        public float startFuel = -1f;
        /// <summary>Wo das Auto nach der Quest steht, und das Schild darüber.</summary>
        public float rueckgabeX;
        public float rueckgabeZ;
        public float rueckgabeRotY;
        public string rueckgabeLabel;
    }

    /// <summary>
    /// Ereignisse, die ein Quest-Fahrzeug meldet, jeweils mit der ID aus parkedVehicles dahinter.
    /// In quests.json als Ziel vom Typ "interact" nutzbar, z. B. "repariert:geil_mastang".
    /// </summary>
    public static class QuestVehicleEvents
    {
        public const string Gefunden = "gefunden:";
        public const string Repariert = "repariert:";
        public const string Vollgetankt = "vollgetankt:";
        public static readonly string[] Prefixes = { Gefunden, Repariert, Vollgetankt };
    }

    [Serializable]
    public class WeightedVehicle
    {
        public string vehicleId;
        public int weight = 1;
    }

    [Serializable]
    public class TrafficTexts
    {
        public string[] blitzer = new string[0];
        public string[] rotlicht = new string[0];
        public string[] kontrolleStart = new string[0];
        public string[] kontrolleOk = new string[0];
        public string[] unfall = new string[0];
        public string[] stau = new string[0];
        public string[] stauGruende = new string[0];
        public string[] liegengeblieben = new string[0];

        public static string Pick(string[] pool, string fallback)
        {
            if (pool == null || pool.Length == 0) return fallback;
            return pool[UnityEngine.Random.Range(0, pool.Length)];
        }
    }
}
