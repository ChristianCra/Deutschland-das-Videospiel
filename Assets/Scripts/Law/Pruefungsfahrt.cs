using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Player;
using Deutschland.Traffic;
using Deutschland.Vehicles;
using UnityEngine;

namespace Deutschland.Law
{
    /// <summary>
    /// Praktische Prüfung: Fahrschulwagen steht am Startknoten, der Prüfer sitzt daneben.
    /// Die Route aus ordnung.json der Reihe nach abfahren, im Zeitlimit, ohne einen einzigen Verstoß.
    /// Ein Verstoß kostet hier kein Bußgeld, sondern die Prüfung.
    /// </summary>
    public class Pruefungsfahrt : MonoBehaviour
    {
        public static Pruefungsfahrt Instance { get; private set; }

        public Vehicle Fahrzeug { get; private set; }
        public FuehrerscheinKlasse Klasse { get; private set; }

        RoadGraph.Node[] _route;
        int _next;
        float _timeLeft;
        bool _started;
        GameObject _marker, _markerLabel;
        string _pruefer;

        /// <summary>Läuft gerade eine Prüfung und sitzt der Spieler im Prüfungsauto?</summary>
        public static bool LaeuftMit(Vehicle v) => Instance != null && v != null && Instance.Fahrzeug == v;

        public static bool Starten(FuehrerscheinKlasse klasse, VehicleData fahrzeug)
        {
            var tm = TrafficManager.Instance;
            var gm = GameManager.Instance;
            if (Instance != null || tm == null || tm.Graph == null || gm == null || fahrzeug == null) return false;
            var o = gm.Database.Ordnung;
            var start = tm.Graph.GetNode(o.fahrschule.startNode);
            RoadGraph.Edge edge = null;
            if (start != null)
                foreach (var e in start.outgoing)
                    if (!e.Closed) { edge = e; break; }
            if (edge == null) return false;

            var go = new GameObject("Prüfungsfahrt " + klasse.id);
            var p = go.AddComponent<Pruefungsfahrt>();
            p.Klasse = klasse;
            p._pruefer = o.fahrschule.pruefer;
            p._timeLeft = klasse.zeitlimitSekunden;
            p._route = new RoadGraph.Node[klasse.route.Length];
            for (int i = 0; i < klasse.route.Length; i++) p._route[i] = tm.Graph.GetNode(klasse.route[i]);

            Vector3 pos = edge.LanePoint(Mathf.Clamp01(10f / Mathf.Max(1f, edge.length)), tm.Graph.Settings.laneOffset);
            var record = new OwnedVehicle { vehicleId = fahrzeug.id, fuel = fahrzeug.tankLiter, zustand = 100f, toevBis = float.MaxValue };
            p.Fahrzeug = VehicleFactory.Create(fahrzeug, record, VehicleMode.Owned, pos, Quaternion.LookRotation(edge.direction).eulerAngles.y);
            p.Fahrzeug.IsExamVehicle = true;
            VehicleFactory.Dachschild(p.Fahrzeug, "FAHRSCHULE", new Color(0.1f, 0.3f, 0.75f));
            p.Fahrzeug.LabelOverride = "FAHRSCHULE\nPrüfungswagen";

            gm.Ordnung.PruefungAbfangen = p.Abfangen;
            gm.GameStarted += p.Abbrechen;
            GameEvents.RaiseToast($"{p._pruefer}: Der Prüfungswagen steht am {start.data.name}. Einsteigen, anschnallen, Spiegel. Sie haben {Bussgeldstelle.Dauer(klasse.zeitlimitSekunden)} Minuten.");
            p.ZeigeZiel();
            return true;
        }

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.GameStarted -= Abbrechen;
                if (gm.Ordnung != null && gm.Ordnung.PruefungAbfangen == (System.Func<string, bool>)Abfangen) gm.Ordnung.PruefungAbfangen = null;
            }
            if (_marker != null) Destroy(_marker);
            if (_markerLabel != null) Destroy(_markerLabel);
        }

        bool Abfangen(string verstoss)
        {
            var tm = TrafficManager.Instance;
            if (tm == null || !LaeuftMit(tm.PlayerVehicle)) return false;
            Ende(false, $"{_pruefer}: \"{verstoss}\"? Rechts ran, wir fahren zurück. Durchgefallen.");
            return true;
        }

        void Update()
        {
            if (Fahrzeug == null)
            {
                Destroy(gameObject);
                return;
            }
            var driver = PlayerDriver.Instance;
            bool imAuto = driver != null && driver.Current == Fahrzeug;
            if (imAuto) _started = true;
            if (!_started) return;

            _timeLeft -= Time.deltaTime;
            if (_timeLeft <= 0f)
            {
                Ende(false, $"{_pruefer}: Die Zeit ist um. Wir sind hier nicht auf Kaffeefahrt. Durchgefallen.");
                return;
            }

            if (_next >= _route.Length) return;
            var ziel = _route[_next];
            if (ziel == null) { _next++; return; }
            Vector3 p = Fahrzeug.transform.position;
            p.y = 0f;
            if (Vector3.Distance(p, ziel.position) < 9f)
            {
                _next++;
                if (_next >= _route.Length)
                {
                    Ende(true, $"{_pruefer}: Bestanden. Ich hätte nicht gedacht, dass ich das heute noch sage. Herzlichen Glückwunsch zur {Klasse.name}!");
                    return;
                }
                ZeigeZiel();
            }
        }

        void ZeigeZiel()
        {
            if (_marker != null) Destroy(_marker);
            if (_markerLabel != null) Destroy(_markerLabel);
            if (_next >= _route.Length || _route[_next] == null) return;
            var ziel = _route[_next];
            // Hohe Säule ohne Collider, damit man sie von weitem sieht und durchfahren kann.
            _marker = VehicleFactory.Prop(transform, "Prüfungsziel", PrimitiveType.Cylinder, ziel.position + Vector3.up * 4f, new Vector3(1.2f, 4f, 1.2f), new Color(0.2f, 0.8f, 1f));
            _markerLabel = new GameObject("Prüfungsziel Text");
            _markerLabel.transform.SetParent(transform, false);
            _markerLabel.transform.position = ziel.position;
            VehicleFactory.Label(_markerLabel, $"PRÜFUNG {_next + 1}/{_route.Length}", 9f, new Color(0.2f, 0.8f, 1f));
            GameEvents.RaiseToast($"{_pruefer}: Fahren Sie bitte zum {ziel.data.name}.");
        }

        void Ende(bool bestanden, string text)
        {
            var gm = GameManager.Instance;
            GameEvents.RaiseToast(text);
            if (bestanden && gm != null && gm.Ordnung != null) gm.Ordnung.KlasseErteilen(Klasse.id);

            var driver = PlayerDriver.Instance;
            if (driver != null && driver.Current == Fahrzeug) driver.Exit(force: true);
            if (Fahrzeug != null) Destroy(Fahrzeug.gameObject);
            Destroy(gameObject);
        }

        /// <summary>Spielstand geladen oder neues Spiel: Prüfung lautlos beenden.</summary>
        void Abbrechen()
        {
            if (Fahrzeug != null) Destroy(Fahrzeug.gameObject);
            Destroy(gameObject);
        }
    }
}
