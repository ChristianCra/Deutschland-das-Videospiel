using System.Collections.Generic;
using Deutschland.Alltag;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Dialogue;
using Deutschland.Npcs;
using Deutschland.Player;
using Deutschland.Traffic;
using Deutschland.UI;
using Deutschland.Vehicles;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Law
{
    /// <summary>
    /// Polizeiverfolgung. Verstöße (ordnung.json → fahndung) bringen Stufen: 1 = Zollstock auf dem Damenfahrrad,
    /// ab 2 Streifenwagen. Wer lange genug außer Sicht bleibt, ist sie los. Wer gefasst wird, bekommt Papierkram
    /// und ein Bußgeld und steht danach noch an derselben Stelle, Quests laufen also einfach weiter.
    /// </summary>
    public class Fahndung : MonoBehaviour
    {
        public const int MaxStufe = 4;
        public const string Zollstock = "oberwachtmeister_zollstock";

        public static Fahndung Instance { get; private set; }

        /// <summary>0 = niemand sucht.</summary>
        public int Stufe { get; private set; }
        /// <summary>Mindestens ein Verfolger sieht den Spieler gerade.</summary>
        public bool Gesehen { get; private set; }
        /// <summary>Wo der Spieler zuletzt gesehen wurde.</summary>
        public Vector3 LetzterOrt { get; private set; }

        internal FahndungsRegeln Regeln { get; private set; }
        internal FahndungsStufe Aktuell => Regeln.stufen[Stufe - 1];

        readonly List<Verfolger> _verfolger = new List<Verfolger>();
        float _verdacht, _ausserSicht, _griff, _anfahrtBis, _ruheBis, _ahntBis, _abzugBis;
        float _naechsterBlick, _naechsterRuf, _naechsteSirene, _naechsterRempler;
        NPC _npc;

        int Hoechste => Mathf.Min(MaxStufe, Regeln.stufen.Length);

        internal void Init(FahndungsRegeln regeln) => Regeln = regeln;

        void Awake() => Instance = this;

        void Start()
        {
            GameEvents.TrafficViolation += OnVerstoss;
            GameManager.Instance.GameStarted += Aufloesen;
        }

        void OnDestroy()
        {
            GameEvents.TrafficViolation -= OnVerstoss;
            if (GameManager.Instance != null) GameManager.Instance.GameStarted -= Aufloesen;
            if (Instance == this) Instance = null;
        }

        /// <summary>Gespräch, Minispiel, Reise oder Schlaf: Die Polizei wartet höflich.</summary>
        internal static bool Ruht
        {
            get
            {
                var gm = GameManager.Instance;
                return gm == null || gm.InCharacterSelect || gm.Paused || gm.AblaufLaeuft || Stadt.BusReise.Wartet
                    || MinispielFenster.Offen != null || (DialogueManager.Instance != null && DialogueManager.Instance.IsOpen);
            }
        }

        static bool ImFahrschulwagen => TrafficManager.Instance?.PlayerVehicle?.IsExamVehicle == true;

        void OnVerstoss(string id, int euro)
        {
            float plus = Regeln.Stufen(id, euro);
            if (plus <= 0f || Tutorial.Instance?.IsRunning == true || ImFahrschulwagen) return;
            _verdacht = Mathf.Min(_verdacht + plus, Hoechste);
            int neu = Mathf.FloorToInt(_verdacht);
            if (neu <= Stufe) return;
            if (Stufe == 0)
            {
                _griff = 0f;
                // Anfahrt: Bis der erste Verfolger da ist, zählt Nichtsehen noch nicht als Abhängen.
                _anfahrtBis = Time.time + 20f;
            }
            _ausserSicht = 0f;
            Stufe = neu;
            _ruheBis = Time.time + 1.5f;
            GameEvents.RaiseToast(Aktuell.start);
        }

        void Update()
        {
            if (Ruht)
            {
                // Im Hauptmenü gehört auch die Anzeige weg.
                if (GameManager.Instance == null || GameManager.Instance.InCharacterSelect) Zeige();
                return;
            }
            Aufraeumen();
            if (Stufe == 0)
            {
                _verdacht = Mathf.Max(0f, _verdacht - Time.deltaTime / Mathf.Max(1f, Regeln.vergessenSekunden));
                return;
            }
            if (ImFahrschulwagen)
            {
                Ende(Regeln.fahrschule);
                return;
            }

            Zurufe.SpielerPosition(out var spieler);
            if (Time.time >= _naechsterBlick)
            {
                _naechsterBlick = Time.time + 0.2f;
                Gesehen = _verfolger.Exists(v => v != null && v.Sieht(spieler));
                if (Gesehen)
                {
                    _anfahrtBis = 0f;
                    // Hinter der nächsten Ecke ahnen sie noch kurz, wohin man abgebogen ist.
                    _ahntBis = Time.time + 3f;
                }
                if (Time.time > _ruheBis) Anfordern(spieler);
            }

            bool anfahrt = Time.time < _anfahrtBis;
            if (Time.time < _ahntBis || anfahrt) LetzterOrt = spieler;
            _ausserSicht = Gesehen || anfahrt ? 0f : _ausserSicht + Time.deltaTime * (SpielerVersteckt() ? 2f : 1f);
            if (_ausserSicht >= Aktuell.suchSekunden)
            {
                Ende(TrafficTexts.Pick(Regeln.abgehaengt, "Abgehängt."));
                return;
            }

            var greifer = Gesehen ? _verfolger.Find(v => v != null && v.Greift(spieler)) : null;
            _griff = Mathf.Clamp(_griff + (greifer != null ? Time.deltaTime : -Time.deltaTime * 2f), 0f, Regeln.festhaltenSekunden);
            if (_griff >= Regeln.festhaltenSekunden)
            {
                Gefasst(greifer is ZollstockRad);
                return;
            }
            Geraeusche(spieler);
            Zeige();
        }

        /// <summary>Zu Fuß und ganz still: Dann geben sie doppelt so schnell auf.</summary>
        static bool SpielerVersteckt()
        {
            var gm = GameManager.Instance;
            return Zurufe.SpielerZuFuss && gm.player != null && gm.player.HorizontalSpeed < 0.3f;
        }

        // ---------- Verfolger ----------

        void Anfordern(Vector3 spieler)
        {
            bool rad = _verfolger.Exists(v => v is ZollstockRad);
            // Ab Stufe 2 fährt er nur noch mit, wenn man zu Fuß ist. Einem Auto kommt er eh nicht hinterher.
            if (!rad && (Stufe == 1 || Zurufe.SpielerZuFuss)) Hinzu(ZollstockRad.Losfahren(spieler, Npc()));
            int streifen = _verfolger.FindAll(v => v is Streifenwagen).Count;
            if (streifen < Aktuell.streifen) Hinzu(Streifenwagen.Losfahren(spieler));

            // Wer auf ein Questgespräch mit Zollstock wartet, soll ihn auch antreffen. Dann radelt ein Kollege.
            var npc = Npc();
            if (npc == null) return;
            bool gebraucht = npc.WaitingQuest != null;
            foreach (var v in _verfolger)
                if (v is ZollstockRad z) z.Vertretung(gebraucht);
            npc.gameObject.SetActive(gebraucht || !_verfolger.Exists(v => v is ZollstockRad));
        }

        void Hinzu(Verfolger v)
        {
            if (v != null) _verfolger.Add(v);
        }

        NPC Npc()
        {
            if (_npc == null)
                foreach (var n in FindObjectsByType<NPC>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (n.characterId == Zollstock) _npc = n;
            return _npc;
        }

        /// <summary>Nach der Fahndung fahren alle weg und verschwinden, sobald keiner mehr hinsieht, spätestens nach 20 s.</summary>
        void Aufraeumen()
        {
            Zurufe.SpielerPosition(out var spieler);
            for (int i = _verfolger.Count - 1; i >= 0; i--)
            {
                var v = _verfolger[i];
                bool zuWeit = v != null && v is ZollstockRad && Stufe > 1 && Verfolger.Flach(v.transform.position, spieler) > 150f;
                if (v != null && !zuWeit && (Stufe > 0 || Time.time < _abzugBis && Verfolger.ImBlick(v.transform.position, spieler))) continue;
                _verfolger.RemoveAt(i);
                if (v != null) Destroy(v.gameObject);
                if (v is ZollstockRad && _npc != null) _npc.gameObject.SetActive(true);
            }
        }

        // ---------- Ende ----------

        /// <summary>Papierkram. Die Fahndung ist schon vorbei, bevor das Gespräch aufgeht, es kann also nichts hängen bleiben.</summary>
        public void Gefasst(bool vonZollstock)
        {
            if (Stufe == 0) return;
            string verstoss = Aktuell.violationId;
            Ende(null);
            Stadt.Rennen.Instance?.Abbruch("Rennen vorbei. Die Siegerehrung findet auf der Wache statt.");
            var texte = vonZollstock ? Regeln.gefasstZollstock : Regeln.gefasstStreife;
            string name = vonZollstock ? GameManager.Instance.Database.GetCharacter(Zollstock)?.name ?? "Zollstock" : "Streifenpolizist";
            var zeilen = new List<DialogueLine>();
            for (int i = 0; i < texte.Length; i++)
                zeilen.Add(new DialogueLine(name, texte[i], vonZollstock ? $"{Zollstock}/fahndung_gefasst_{i + 1}" : "-"));
            DialogueManager.Instance?.Show(zeilen);
            GameManager.Instance.Ordnung?.Ahnden(verstoss, "Gefasst!");
        }

        void Ende(string meldung)
        {
            Stufe = 0;
            _abzugBis = Time.time + 20f;
            _verdacht = _ausserSicht = _griff = 0f;
            Gesehen = false;
            Zeige();
            if (!string.IsNullOrEmpty(meldung)) GameEvents.RaiseToast(meldung);
        }

        /// <summary>Neues Spiel oder Spielstand geladen: alles sofort weg.</summary>
        void Aufloesen()
        {
            Ende(null);
            foreach (var v in _verfolger)
                if (v != null) Destroy(v.gameObject);
            _verfolger.Clear();
            if (_npc != null) _npc.gameObject.SetActive(true);
        }

        internal void Rempler()
        {
            if (Time.time < _naechsterRempler) return;
            _naechsterRempler = Time.time + 8f;
            GameEvents.RaiseToast(Regeln.rempler);
        }

        // ---------- Anzeige und Ton ----------

        void Geraeusche(Vector3 spieler)
        {
            if (Time.time >= _naechsteSirene)
            {
                var wagen = _verfolger.Find(v => v is Streifenwagen);
                if (wagen != null) Audio.Sfx.PlayAt("sirene", wagen.transform.position, 0.5f, 3f);
                _naechsteSirene = Time.time + 7f;
            }
            if (Time.time < _naechsterRuf || !Gesehen || Regeln.zurufe.Length == 0) return;
            if (_verfolger.Find(v => v is ZollstockRad && Verfolger.Flach(v.transform.position, spieler) < 25f) is ZollstockRad rad)
            {
                int i = Random.Range(0, Regeln.zurufe.Length);
                rad.Rufe(Regeln.zurufe[i], i + 1);
                _naechsterRuf = Time.time + Random.Range(5f, 8f);
            }
        }

        void Zeige()
        {
            if (HUD.Instance == null) return;
            string text = "";
            if (Stufe > 0)
            {
                string lage = _griff > 0.2f ? "Gleich haben sie dich!"
                    : Time.time < _anfahrtBis ? "Noch sieht dich keiner"
                    : Gesehen ? "Du wirst gesehen"
                    : $"Außer Sicht, noch {Mathf.CeilToInt(Aktuell.suchSekunden - _ausserSicht)} s";
                text = $"<b>{Aktuell.name}</b> · {lage}";
            }
            HUD.Instance.SetFahndung(Stufe, Gesehen, text);
        }
    }

    /// <summary>Gemeinsames von Fahrrad und Streifenwagen: sehen, zugreifen, suchen, wegfahren.</summary>
    public abstract class Verfolger : MonoBehaviour
    {
        protected abstract float Sichtweite { get; }
        Vector3 _suchpunkt;
        float _naechsteSuche;

        internal static float Flach(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        internal abstract bool Greift(Vector3 spieler);

        internal bool Sieht(Vector3 spieler)
        {
            if (Vector3.Distance(transform.position, spieler) > Sichtweite) return false;
            return Frei(transform.position, spieler);
        }

        /// <summary>Freie Sicht. Autos und Figuren verdecken niemanden, Häuser und Mauern schon.</summary>
        // shortcut: nur das erste Hindernis zählt, eine Mauer direkt hinter einem Auto wird übersehen; RaycastAll, falls das auffällt.
        static bool Frei(Vector3 von, Vector3 bis)
        {
            if (!Physics.Linecast(von + Vector3.up * 1.2f, bis + Vector3.up * 0.4f, out var hit, ~0, QueryTriggerInteraction.Ignore)) return true;
            return hit.collider is CharacterController || hit.collider.GetComponentInParent<Vehicle>() != null;
        }

        /// <summary>Der Spieler könnte sehen, wie hier etwas auftaucht oder verschwindet.</summary>
        internal static bool ImBlick(Vector3 ort, Vector3 spieler)
        {
            float d = Flach(ort, spieler);
            if (d < 30f) return true;
            if (d > 140f || Camera.main == null) return false;
            var v = Camera.main.WorldToViewportPoint(ort + Vector3.up);
            return v.z > 0f && v.x > -0.1f && v.x < 1.1f && v.y > -0.1f && v.y < 1.1f && Frei(Camera.main.transform.position, ort);
        }

        /// <summary>Wohin jetzt: zum Spieler, sonst rund um den letzten bekannten Ort suchen, nach der Fahndung weg.</summary>
        protected Vector3 Ziel()
        {
            var f = Fahndung.Instance;
            if (f.Stufe > 0 && (f.Gesehen || Flach(transform.position, f.LetzterOrt) > 12f && Time.time > _naechsteSuche)) return f.LetzterOrt;
            if (Time.time > _naechsteSuche)
            {
                _naechsteSuche = Time.time + 6f;
                Zurufe.SpielerPosition(out var spieler);
                var weg = transform.position - spieler;
                weg.y = 0f;
                var zufall = Random.insideUnitCircle * 30f;
                _suchpunkt = f.Stufe > 0 ? f.LetzterOrt + new Vector3(zufall.x, 0f, zufall.y) : transform.position + weg.normalized * 120f;
            }
            return _suchpunkt;
        }
    }
}
