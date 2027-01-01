using System.Collections;
using System.Collections.Generic;
using System.Text;
using Deutschland.Alltag;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Law;
using Deutschland.Player;
using Deutschland.Traffic;
using Deutschland.UI;
using Deutschland.Vehicles;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Stadt
{
    /// <summary>
    /// Ein laufendes Rennen oder Zeitfahren (stadt.json → rennen). Kontrollpunkte der Reihe nach abfahren.
    /// Mit Gegnern zählt der Platz, ohne die Zeit. Auf genehmigten Strecken drückt die Polizei beide Augen zu,
    /// bei ungenehmigten fährt sie mit: Wer gefasst wird, ist raus.
    /// Bestzeit und Medaille stehen als Zähler im Alltags-Spielstand, das laufende Rennen wird nicht gespeichert.
    /// </summary>
    public class Rennen : MonoBehaviour
    {
        public static Rennen Instance { get; private set; }

        static readonly string[] Medaillen = { "keine Medaille", "Bronze", "Silber", "Gold" };
        static readonly Color Farbe = new Color(1f, 0.72f, 0.15f);

        RennStrecke _strecke;
        Vehicle _auto;
        Vector3[] _weg;
        readonly List<Rennfahrer> _gegner = new List<Rennfahrer>();
        int _naechster = 1;
        float _countdown = 3.5f, _zeit;
        bool _fertig;
        GameObject _saeule, _saeulenText;

        internal bool Laeuft => _countdown <= 0f;
        /// <summary>Gefahrene Meter des Spielers, damit die Gegner sich an ihn anpassen können.</summary>
        internal float SpielerMeter => Meter(_weg, _naechster, _auto.transform.position);

        static bool ImRennwagen => Instance != null && !Instance._fertig && PlayerDriver.Instance != null && PlayerDriver.Instance.Current == Instance._auto;
        /// <summary>Der Spieler fährt gerade auf einer angemeldeten Strecke: keine Kontrollen, keine Bußgelder.</summary>
        public static bool FreieFahrt => ImRennwagen && Instance._strecke.genehmigt;

        static AlltagState Stand => AlltagSystem.Instance != null ? AlltagSystem.Instance.State : null;
        static string ZeitKey(string id) => $"rennen_{id}_zeit";
        static string MedailleKey(string id) => $"rennen_{id}_medaille";
        static string Zeit(float s) => $"{(int)(s / 60f)}:{s % 60f:00.00}";

        // ---------- Start ----------

        /// <summary>Warum es gerade nicht losgehen kann, sonst null.</summary>
        internal static string Hindernis(RennStrecke s, Vehicle auto)
        {
            var gm = GameManager.Instance;
            if (Instance != null) return "Immer mit der Ruhe. Die Strecke wird noch gefegt.";
            if (Pruefungsfahrt.Instance != null) return "Erst die Fahrprüfung, dann das Vergnügen.";
            if (Fahndung.Instance != null && Fahndung.Instance.Stufe > 0) return "Hinter dir ist die Polizei her. Häng die erst ab, du machst hier alle nervös.";
            bool leihe = !string.IsNullOrEmpty(s.fahrzeug);
            if (leihe) return auto != null ? "Gefahren wird mit unserem Fahrzeug. Steig erst mal aus." : null;
            if (auto == null) return $"Hier fährst du mit deinem eigenen Auto. Komm damit an die Startlinie und drück [{KeyBindings.Label(GameKey.Refuel)}].";
            if (auto.Mode != VehicleMode.Owned || auto.IsExamVehicle) return "Mit dem Wagen nicht. Der gehört dir nicht.";
            if (auto.OutOfFuel) return "Mit leerem Tank wird das ein kurzes Rennen.";
            if (s.genehmigt && !gm.Ordnung.DarfFahren(auto.Data, out _)) return "Ohne gültigen Führerschein keine Startnummer. Das steht in der Genehmigung. Seite elf.";
            return null;
        }

        internal static void Starten(RennStrecke s)
        {
            var driver = PlayerDriver.Instance;
            var db = GameManager.Instance.Database;
            if (driver == null || TrafficManager.Instance == null || Hindernis(s, driver.Current) != null) return;
            new GameObject("Rennen " + s.id).AddComponent<Rennen>().Los(s, driver, db);
        }

        void Los(RennStrecke s, PlayerDriver driver, GameDatabase db)
        {
            _strecke = s;
            _weg = System.Array.ConvertAll(s.punkte, p => new Vector3(p.x, 0f, p.z));
            TrafficManager.Instance.Raeumen(_weg[0], 50f);

            // Startaufstellung: der Spieler hinten rechts, die Gegner versetzt davor.
            var richtung = (_weg[1] - _weg[0]).normalized;
            var rechts = Vector3.Cross(Vector3.up, richtung);
            var drehung = Quaternion.LookRotation(richtung);
            Vector3 Platz(int i) => _weg[0] + richtung * (3f + i * 4.5f) + rechts * (i % 2 == 0 ? 1.9f : -1.9f) + Vector3.up * 0.1f;

            if (string.IsNullOrEmpty(s.fahrzeug))
            {
                _auto = driver.Current;
                _auto.Teleport(Platz(0), drehung);
            }
            else
            {
                _auto = Wagen(db, s.fahrzeug, s.fahrzeugKmh, VehicleMode.Owned, Platz(0), drehung);
                // Wie der Fahrschulwagen: kein Führerschein nötig, gehört nicht in die Garage.
                _auto.IsExamVehicle = true;
                _auto.LabelOverride = s.name;
                driver.Enter(_auto);
            }
            for (int i = 0; i < s.gegner.Length; i++)
            {
                var g = s.gegner[i];
                var wagen = Wagen(db, g.fahrzeug, g.kmh, VehicleMode.Ai, Platz(i + 1), drehung);
                wagen.LabelOverride = g.name;
                var fahrer = wagen.gameObject.AddComponent<Rennfahrer>();
                fahrer.Init(this, _weg, i % 2 == 0 ? -1.9f : 1.9f);
                _gegner.Add(fahrer);
            }
            driver.ForceStop(_countdown);
            if (s.genehmigt) GameManager.Instance.Ordnung.PruefungAbfangen = Abfangen;
            GameManager.Instance.GameStarted += Weg;
            GameEvents.RaiseToast(s.genehmigt
                ? "Strecke ist angemeldet, die Polizei schaut weg. Aussteigen heißt aufgeben."
                : "Hier ist nichts angemeldet. Wer sich erwischen lässt, ist raus. Aussteigen heißt aufgeben.");
            ZeigeZiel();
        }

        static Vehicle Wagen(GameDatabase db, string id, float kmh, VehicleMode mode, Vector3 ort, Quaternion drehung)
        {
            var daten = db.GetVehicle(id);
            if (kmh > 0f)
            {
                // Frisiert: eigene Kopie, damit der normale Verkehr nichts davon merkt.
                daten = JsonUtility.FromJson<VehicleData>(JsonUtility.ToJson(daten));
                daten.beschleunigung = Mathf.Max(daten.beschleunigung, kmh / 15f);
                daten.maxSpeedKmh = kmh;
            }
            return VehicleFactory.Create(daten, new OwnedVehicle { vehicleId = id, fuel = daten.tankLiter, toevBis = float.MaxValue }, mode, ort, drehung.eulerAngles.y);
        }

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.GameStarted -= Weg;
                if (gm.Ordnung != null && gm.Ordnung.PruefungAbfangen == (System.Func<string, bool>)Abfangen) gm.Ordnung.PruefungAbfangen = null;
            }
            if (HUD.Instance != null) HUD.Instance.SetRennen(null);
            Destroy(_saeule);
            Destroy(_saeulenText);
            foreach (var g in _gegner) if (g != null) Destroy(g.gameObject);
            if (_auto != null && !string.IsNullOrEmpty(_strecke.fahrzeug))
            {
                var driver = PlayerDriver.Instance;
                if (driver != null && driver.Current == _auto) driver.Exit(force: true);
                Destroy(_auto.gameObject);
            }
        }

        static bool Abfangen(string verstoss) => FreieFahrt;

        // ---------- Rennen ----------

        void Update()
        {
            if (_fertig || Fahndung.Ruht) return;
            if (!ImRennwagen)
            {
                Abbruch("Ausgestiegen. In der Ergebnisliste steht jetzt ein Strich.");
                return;
            }
            if (!Laeuft)
            {
                float vorher = _countdown;
                _countdown -= Time.deltaTime;
                if (Mathf.CeilToInt(vorher) != Mathf.CeilToInt(_countdown)) Audio.Sfx.Play(_countdown > 0f ? "ui_klick" : "meldung", 1f, 0f);
                HUD.Instance?.SetRennen(_countdown > 0f ? $"<size=52><b>{Mathf.Min(3, Mathf.CeilToInt(_countdown))}</b></size>\nGleich geht's los" : null);
                return;
            }

            _zeit += Time.deltaTime;
            var ort = _auto.transform.position;
            if (Flach(ort, _weg[_naechster]) < _strecke.radius)
            {
                _naechster++;
                if (_naechster >= _weg.Length)
                {
                    Ziel();
                    return;
                }
                Audio.Sfx.Play("meldung", 0.8f, 0f);
                ZeigeZiel();
            }

            var text = new StringBuilder($"<size=38><b>{Zeit(_zeit)}</b></size>");
            if (_gegner.Count > 0) text.Append($"   Platz {Platzierung()}/{_gegner.Count + 1}");
            text.Append($"\nPunkt {_naechster}/{_weg.Length - 1} · {Flach(ort, _weg[_naechster]):0} m {Pfeil(_weg[_naechster])}");
            HUD.Instance?.SetRennen(text.ToString());
        }

        static float Flach(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        /// <summary>Gefahrene Strecke, wenn punkt der nächste Kontrollpunkt ist.</summary>
        internal static float Meter(Vector3[] weg, int punkt, Vector3 ort)
        {
            float summe = 0f;
            for (int i = 1; i < weg.Length && i <= punkt; i++) summe += Flach(weg[i - 1], weg[i]);
            return punkt < weg.Length ? summe - Flach(ort, weg[punkt]) : summe;
        }

        int Platzierung()
        {
            float ich = SpielerMeter;
            int platz = 1;
            foreach (var g in _gegner) if (g != null && g.Meter > ich) platz++;
            return platz;
        }

        string Pfeil(Vector3 ziel)
        {
            var lokal = Quaternion.Inverse(Quaternion.Euler(0f, _auto.transform.eulerAngles.y, 0f)) * (ziel - _auto.transform.position);
            int achtel = Mathf.RoundToInt(Mathf.Atan2(lokal.x, lokal.z) * Mathf.Rad2Deg / 45f);
            return "↑↗→↘↓↙←↖"[(achtel + 8) % 8].ToString();
        }

        void ZeigeZiel()
        {
            Destroy(_saeule);
            Destroy(_saeulenText);
            var ziel = _weg[_naechster];
            bool letzter = _naechster == _weg.Length - 1;
            // Hohe Säule ohne Collider, man fährt einfach durch.
            _saeule = VehicleFactory.Prop(transform, "Kontrollpunkt", PrimitiveType.Cylinder, ziel + Vector3.up * 7f, new Vector3(1.4f, 7f, 1.4f), letzter ? Color.white : Farbe);
            _saeulenText = new GameObject("Kontrollpunkt Text");
            _saeulenText.transform.SetParent(transform, false);
            _saeulenText.transform.position = ziel;
            VehicleFactory.Label(_saeulenText, letzter ? "ZIEL" : $"{_naechster}/{_weg.Length - 1}", 15f, letzter ? Color.white : Farbe);
        }

        // ---------- Ende ----------

        void Ziel()
        {
            _fertig = true;
            int platz = 1;
            foreach (var g in _gegner) if (g != null && g.ImZiel) platz++;
            int medaille = _gegner.Count > 0 ? Mathf.Max(0, 4 - platz)
                : _zeit <= _strecke.gold ? 3 : _zeit <= _strecke.silber ? 2 : _zeit <= _strecke.bronze ? 1 : 0;

            var s = AlltagSystem.Instance;
            int alt = Stand.Get(MedailleKey(_strecke.id));
            // Die Medaille bezahlt sich einmal voll, danach gibt es ein Zehntel als Antrittsgeld.
            int geld = medaille > alt ? Preis(medaille) - Preis(alt) : Preis(medaille) / 10;
            if (medaille > alt)
            {
                Stand.Add(MedailleKey(_strecke.id), medaille - alt);
                if (alt == 0) s.Zaehle("rennen_medaillen");
                if (medaille == 3)
                {
                    s.Zaehle("rennen_gold");
                    s.Zaehle($"rennen_{_strecke.id}_gold");
                }
            }
            if (geld > 0) GameManager.Instance.Stats.AddMoney(geld);

            int hundertstel = Mathf.RoundToInt(_zeit * 100f), best = Stand.Get(ZeitKey(_strecke.id));
            bool rekord = best == 0 || hundertstel < best;
            if (rekord) Stand.Add(ZeitKey(_strecke.id), hundertstel - best);

            Audio.Sfx.Play(medaille > 0 ? "quest_fertig" : "meldung", 1f, 0f);
            GameEvents.RaiseToast($"{_strecke.name}: {Zeit(_zeit)}{(_gegner.Count > 0 ? $", Platz {platz}" : "")}, {Medaillen[medaille]}."
                + (geld > 0 ? $" +{geld:N0} €." : "") + (rekord && best > 0 ? " Neue Bestzeit!" : ""));
            HUD.Instance?.SetRennen($"<size=38><b>{Zeit(_zeit)}</b></size>\n{Medaillen[medaille]}");
            StartCoroutine(Ausrollen());
        }

        int Preis(int medaille) => medaille <= 0 ? 0 : _strecke.preisgeld / (4 - medaille);

        IEnumerator Ausrollen()
        {
            Destroy(_saeule);
            Destroy(_saeulenText);
            if (!string.IsNullOrEmpty(_strecke.fahrzeug)) PlayerDriver.Instance?.ForceStop(4f);
            yield return new WaitForSeconds(4f);
            Weg();
        }

        /// <summary>Rennen ohne Wertung beenden.</summary>
        internal void Abbruch(string text)
        {
            if (_fertig) return;
            _fertig = true;
            GameEvents.RaiseToast(text);
            Weg();
        }

        void Weg() => Destroy(gameObject);

        // ---------- Anzeige am Start und im Handy ----------

        internal static string Aushang(RennStrecke s)
        {
            var weg = System.Array.ConvertAll(s.punkte, p => new Vector3(p.x, 0f, p.z));
            string ziele = s.gegner.Length > 0 ? $"{s.gegner.Length} Gegner, die ersten drei bekommen Medaillen."
                : $"Gold {Zeit(s.gold)}, Silber {Zeit(s.silber)}, Bronze {Zeit(s.bronze)}.";
            int best = Stand.Get(ZeitKey(s.id));
            return $"{s.text} {Meter(weg, weg.Length, default) / 1000f:0.0} km. {ziele} Preisgeld {s.preisgeld:N0} €."
                + (best > 0 ? $" Deine Bestzeit: {Zeit(best / 100f)}, {Medaillen[Stand.Get(MedailleKey(s.id))]}." : "");
        }

        public static string HandyText(GameManager gm)
        {
            var sb = new StringBuilder("<b>Rennkalender</b>\n\n");
            if (Stand == null) return sb.ToString();
            foreach (var s in gm.Database.Stadt.rennen)
            {
                int best = Stand.Get(ZeitKey(s.id)), m = Stand.Get(MedailleKey(s.id));
                string viertel = gm.Database.Map.DistrictAt(s.x, s.z)?.name ?? "Umland";
                sb.Append($"{(m == 3 ? "<color=#2E7D32>✓</color>" : "○")} <b>{s.name}</b>\n    {viertel} · ")
                    .Append(best > 0 ? $"{Zeit(best / 100f)} · {Medaillen[m]}\n" : "noch nicht gefahren\n");
            }
            return sb.Append("\nDie Starts stehen als rosa Punkte auf der Karte.").ToString();
        }
    }

    /// <summary>Starttafel am Straßenrand. Zu Fuß mit [E], im Auto daneben mit der Stations-Taste [T].</summary>
    public class Rennstart : Interactable
    {
        static readonly List<Rennstart> Alle = new List<Rennstart>();

        internal RennStrecke Strecke { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Alle.Clear();

        void OnEnable() => Alle.Add(this);
        void OnDisable() => Alle.Remove(this);

        public override string Prompt => Strecke.name;

        public void Init(RennStrecke s)
        {
            Strecke = s;
            transform.SetPositionAndRotation(new Vector3(s.x, 0f, s.z), Quaternion.Euler(0f, s.rotY, 0f));
            World.StreetDetails.Rennstart(transform);
            var box = gameObject.AddComponent<BoxCollider>();
            box.center = Vector3.up * 1.1f;
            box.size = new Vector3(1.9f, 2.2f, 0.3f);
            StadtUtil.Schild(transform, "Rennen Schild", transform.position, s.name, 3.4f, new Color(1f, 0.72f, 0.15f));
        }

        /// <summary>Startlinie in Reichweite des Autos, nicht während eines Rennens.</summary>
        public static Rennstart At(Vector3 p)
        {
            if (Rennen.Instance != null) return null;
            foreach (var r in Alle)
                if (r != null && new Vector2(p.x - r.transform.position.x, p.z - r.transform.position.z).magnitude < 14f) return r;
            return null;
        }

        public override void Interact(PlayerInteractor player) => Anmelden(null);

        public void Anmelden(Vehicle auto)
        {
            string grund = Rennen.Hindernis(Strecke, auto);
            if (grund != null)
            {
                StadtUtil.Sagen(Strecke.sprecher, $"{Rennen.Aushang(Strecke)} {grund}");
                return;
            }
            StadtUtil.Auswahl(Strecke.sprecher, Rennen.Aushang(Strecke), new List<Dialogue.DialogueChoice>
            {
                new Dialogue.DialogueChoice("An den Start!", () => Rennen.Starten(Strecke))
            }, new Dialogue.DialogueChoice("Lieber zuschauen", null));
        }
    }
}
