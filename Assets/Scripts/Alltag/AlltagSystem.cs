using System;
using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Player;
using Deutschland.Vehicles;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Alltag
{
    /// <summary>Spielstand der Alltags-Systeme. Steht im Spielstand unter "alltag".</summary>
    [Serializable]
    public class AlltagState
    {
        /// <summary>Gezählte Spieltage seit Spielbeginn (0 = erster Tag).</summary>
        public int tag;
        public float letzteStunde = -1f;
        public string wetter = "sonnig";
        public float temperatur = 15f;
        public bool glatteis;
        /// <summary>Getragener Müll (Teil-IDs).</summary>
        public List<string> muell = new List<string>();
        public int beschwerden;
        public int hoechsteEskalation;
        public List<Zettel> zettel = new List<Zettel>();
        public float rasenGemaehtUm = -9999f;
        public List<Post> feed = new List<Post>();
        public int feedUngelesen;
        public DackelState dackel = new DackelState();
        /// <summary>Zähler für Statistik und Erfolge, z. B. "muell_richtig".</summary>
        public List<Zaehler> zaehler = new List<Zaehler>();

        public int Get(string key)
        {
            foreach (var z in zaehler) if (z.key == key) return z.wert;
            return 0;
        }

        public int Add(string key, int n)
        {
            foreach (var z in zaehler)
                if (z.key == key) return z.wert += n;
            zaehler.Add(new Zaehler { key = key, wert = n });
            return n;
        }
    }

    [Serializable]
    public class Zaehler
    {
        public string key;
        public int wert;
    }

    [Serializable]
    public class DackelState
    {
        public bool adoptiert;
        public string name;
        public float zufriedenheit = 80f;
        public float gassiMeter;
    }

    [Serializable]
    public class Post
    {
        public string konto;
        public string text;
        public int likes;
        public float zeit;
    }

    [Serializable]
    public class Zettel
    {
        public string datum;
        public string text;
        public string von;
        public bool gelesen;
    }

    /// <summary>
    /// Herz der Alltags-Systeme: lädt alltag.json, zählt den Kalender, baut die Orte in die Welt
    /// und verteilt Update, Speichern und Laden an Mülltrennung, Wetter, Feste und Nachbarn.
    /// GameManager legt die Komponente selbst an, die Szene muss nicht neu gebaut werden.
    /// </summary>
    public class AlltagSystem : MonoBehaviour
    {
        public static AlltagSystem Instance { get; private set; }

        public AlltagDatabase Daten { get; private set; }
        public AlltagState State { get; private set; } = new AlltagState();

        public Muelltrennung Muell { get; private set; }
        public Wetter Wetter { get; private set; }
        public Feste Feste { get; private set; }
        public Nachbarn Nachbarn { get; private set; }
        public Minispiele Minispiele { get; private set; }
        public Dackel Dackel { get; private set; }
        public Erfolge Erfolge { get; private set; }

        /// <summary>Ein Zähler ist gestiegen (Schlüssel, neuer Wert). Für Erfolge und Handy.</summary>
        public static event Action<string, int> Gezaehlt;
        /// <summary>Etwas Lautes ist passiert (Grund, Weltposition). Die Nachbarn hören zu.</summary>
        public static event Action<string, Vector3> Laerm;
        /// <summary>Ein neuer Tag hat begonnen.</summary>
        public static event Action NeuerTag;

        readonly Dictionary<string, AlltagObjekt> _objekte = new Dictionary<string, AlltagObjekt>();
        bool _gebaut;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Gezaehlt = null;
            Laerm = null;
            NeuerTag = null;
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            Daten = AlltagDatabase.Laden();
            Muell = new Muelltrennung(this);
            Wetter = new Wetter(this);
            Feste = new Feste(this);
            Nachbarn = new Nachbarn(this);
            Minispiele = new Minispiele(this);
            Dackel = new Dackel(this);
            Erfolge = new Erfolge(this);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Wetter?.Aufraeumen();
            Erfolge?.Abmelden();
        }

        void Start()
        {
            BaueOrte();
            gameObject.AddComponent<Handy>().Init(this);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.InCharacterSelect || gm.Paused || gm.Stats == null) return;
            ZaehleTage();
            float dt = Time.deltaTime;
            Wetter.Tick(dt);
            Feste.Tick(dt);
            Muell.Tick(dt);
            Nachbarn.Tick(dt);
            Dackel.Tick(dt);
            Erfolge.Tick(dt);
        }

        void LateUpdate() => Wetter?.LateTick();

        // ---------- Spielstand ----------

        /// <summary>Für den GameManager: neues Spiel oder alter Spielstand ohne Alltag.</summary>
        public void SetState(AlltagState state)
        {
            bool neu = state == null;
            State = state ?? new AlltagState();
            // Das Laden stellt die Uhr um: ohne das zählte es als neuer Tag.
            State.letzteStunde = -1f;
            if (neu) Wetter.NeuesSpiel();
            if (State.dackel == null) State.dackel = new DackelState();
            if (State.feed == null) State.feed = new List<Post>();
            Muell.Zuruecksetzen();
            Dackel.Zuruecksetzen();
            Wetter.Anwenden(sofort: true);
        }

        public static AlltagState Export() => Instance != null ? Instance.State : null;

        public static void Import(AlltagState state)
        {
            if (Instance != null) Instance.SetState(state);
        }

        // ---------- Kalender ----------

        public float Stunde => DayNightCycle.Instance != null ? DayNightCycle.Instance.Hour : 12f;

        void ZaehleTage()
        {
            float h = Stunde;
            // Stunde springt zurück = Mitternacht vorbei (oder geschlafen bis zum Morgen).
            if (State.letzteStunde >= 0f && h + 0.01f < State.letzteStunde)
            {
                State.tag++;
                NeuerTag?.Invoke();
                GameEvents.RaiseToast($"{Wochentag}, {Datum}. {Wetter.Kurzbericht}");
            }
            State.letzteStunde = h;
        }

        int TageProMonat => Mathf.Max(1, Daten.kalender.tageProMonat);

        /// <summary>Monat 1–12.</summary>
        public int Monat => ((Daten.kalender.startMonat - 1 + State.tag / TageProMonat) % 12 + 12) % 12 + 1;

        /// <summary>Tag im Monat, auf 1–30 gestreckt, damit das Datum nach echtem Kalender aussieht.</summary>
        public int TagImMonat => 1 + (State.tag % TageProMonat) * 30 / TageProMonat + Mathf.Min(29 / TageProMonat, 3);

        /// <summary>0 = Montag … 6 = Sonntag.</summary>
        public int WochentagIndex => State.tag % 7;
        public bool IstSonntag => WochentagIndex == 6;

        public string Wochentag
        {
            get
            {
                var w = Daten.kalender.wochentage;
                return w.Length == 7 ? w[WochentagIndex] : "Tag " + (WochentagIndex + 1);
            }
        }

        public string MonatName
        {
            get
            {
                var m = Daten.kalender.monate;
                return m.Length == 12 ? m[Monat - 1] : Monat.ToString();
            }
        }

        public string Datum => $"{TagImMonat}. {MonatName}";

        public Jahreszeit Jahreszeit
        {
            get
            {
                foreach (var j in Daten.kalender.jahreszeiten)
                    foreach (var m in j.monate)
                        if (m == Monat) return j;
                return null;
            }
        }

        // ---------- Hilfen für die Systeme ----------

        /// <summary>Wo der Spieler gerade ist, auch im Auto.</summary>
        public static Vector3 SpielerPosition
        {
            get
            {
                var driver = PlayerDriver.Instance;
                if (driver != null && driver.IsDriving) return driver.Current.transform.position;
                var gm = GameManager.Instance;
                return gm != null && gm.player != null ? gm.player.transform.position : Vector3.zero;
            }
        }

        public static bool SpielerFaehrt => PlayerDriver.Instance != null && PlayerDriver.Instance.IsDriving;

        public int Zaehle(string key, int n = 1)
        {
            int wert = State.Add(key, n);
            Gezaehlt?.Invoke(key, wert);
            return wert;
        }

        /// <summary>Lärm melden: Hupe, Rasenmäher, Altglas, Grill, Dackel ...</summary>
        public static void MeldeLaerm(string grund, Vector3 wo) => Laerm?.Invoke(grund, wo);

        public static string Zufall(string[] liste, string fallback = "")
        {
            if (liste == null || liste.Length == 0) return fallback;
            return liste[UnityEngine.Random.Range(0, liste.Length)];
        }

        public AlltagObjekt Objekt(string ortId) => ortId != null && _objekte.TryGetValue(ortId, out var o) ? o : null;

        // ---------- Orte bauen ----------

        void BaueOrte()
        {
            if (_gebaut) return;
            _gebaut = true;
            var root = new GameObject("Alltag (alltag.json)").transform;
            foreach (var ort in Daten.orte)
            {
                var obj = BaueOrt(root, ort);
                if (obj == null) continue;
                _objekte[ort.id] = obj;
                switch (ort.kind)
                {
                    case "tonne": Muell.Binde(obj); break;
                    case "bude":
                    case "festdeko":
                    case "grill": Feste.Binde(obj); break;
                    case "brett":
                    case "rasen": Nachbarn.Binde(obj); break;
                    case "kegelbahn":
                    case "skat":
                    case "schiessbude": Minispiele.Binde(obj); break;
                    case "tierheim": Dackel.Binde(obj); break;
                    default: BindeWeitere(obj); break;
                }
            }
        }

        /// <summary>Andere Ort-Arten übernehmen spätere Systeme (Minispiele, Tierheim ...).</summary>
        void BindeWeitere(AlltagObjekt obj) => OrtGebunden?.Invoke(obj);

        /// <summary>Für Systeme, die eigene Ort-Arten übernehmen (kind).</summary>
        public static event Action<AlltagObjekt> OrtGebunden;

        static AlltagObjekt BaueOrt(Transform root, AlltagOrt ort)
        {
            var type = ort.shape == "cylinder" ? PrimitiveType.Cylinder : ort.shape == "sphere" ? PrimitiveType.Sphere : ort.shape == "capsule" ? PrimitiveType.Capsule : PrimitiveType.Cube;
            var holder = new GameObject(ort.id);
            holder.transform.SetParent(root, false);
            holder.transform.position = new Vector3(ort.x, 0f, ort.z);
            holder.transform.rotation = Quaternion.Euler(0f, ort.rotY, 0f);

            var body = GameObject.CreatePrimitive(type);
            body.name = "Körper";
            body.transform.SetParent(holder.transform, false);
            bool tall = type == PrimitiveType.Cylinder || type == PrimitiveType.Capsule;
            body.transform.localPosition = new Vector3(0f, ort.sy * 0.5f, 0f);
            body.transform.localScale = new Vector3(ort.sx, tall ? ort.sy * 0.5f : ort.sy, ort.sz);
            var tint = VehicleFactory.ParseColor(ort.farbe, Color.gray);
            body.GetComponent<Renderer>().sharedMaterial = WorldMaterials.Get(tint);
            if (ort.kind == "tonne")
                StreetDetails.Bin(holder.transform, body, new Vector3(ort.sx, ort.sy, ort.sz), tint, ort.param);
            else if (ort.id == "stammtisch_west" || ort.id == "kegelbahn_west")
                StreetDetails.WestStreetVenue(holder.transform, body, new Vector3(ort.sx, ort.sy, ort.sz), tint, ort.id == "stammtisch_west");
            else if (ort.kind == "bude" || ort.kind == "schiessbude" || ort.kind == "tierheim")
                StreetDetails.Bude(holder.transform, body, ort.kind, ort.label, tint);

            if (!string.IsNullOrEmpty(ort.label))
                VehicleFactory.Label(holder, ort.label, ort.sy + (ort.sy > 1.5f && (ort.kind is "bude" or "schiessbude" or "tierheim") ? 1.4f : 0.8f), new Color(1f, 0.9f, 0.55f));
            if (ort.kind == "deko") return null;

            var obj = holder.AddComponent<AlltagObjekt>();
            obj.Ort = ort;
            return obj;
        }
    }
}
