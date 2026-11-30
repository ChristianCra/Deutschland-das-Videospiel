using System.Collections.Generic;
using System.Text;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Stats;
using Deutschland.Vehicles;
using UnityEngine;

namespace Deutschland.Law
{
    /// <summary>
    /// Phase 3: Bußgeldstelle und Kraftfahrt-Bundesamt in einem. Reines C# ohne MonoBehaviour.
    /// - Ahndet Verstöße nach dem Bußgeldkatalog (ordnung.json): Euro, Flensburg-Punkte, Fahrverbot, Alman-Malus.
    /// - Führt das Punktekonto mit Tilgung, Briefen (Ermahnung, Verwarnung) und Entzug ab 8 Punkten.
    /// - Verwaltet die Fahrerlaubnis: Klassen, Fahrverbot, Sperrfrist, MPU.
    /// - Verschickt Mahnungen für offene Bußgelder, am Ende kommt der Gerichtsvollzieher.
    /// - Vergibt Alman-Level für vorbildliches Fahren und pünktliches Zahlen und meldet neue Alman-Ränge.
    /// </summary>
    public class Bussgeldstelle
    {
        readonly GameDatabase _db;
        readonly PlayerStats _stats;
        public DriverRecord Record { get; }

        OrdnungDatabase O => _db.Ordnung;
        public float Jetzt => Record.spielzeit;
        public float Monat => Mathf.Max(1f, O.monatSekunden);

        /// <summary>Wird bei jedem Verstoß gefragt. Liefert true, wenn eine Prüfungsfahrt ihn abfängt (dann kein Bußgeld).</summary>
        public System.Func<string, bool> PruefungAbfangen;

        public Bussgeldstelle(GameDatabase db, PlayerStats stats, DriverRecord record)
        {
            _db = db;
            _stats = stats;
            Record = record;
            SyncPunkte(silent: true);
        }

        public void Bind() => GameEvents.StatsChanged += CheckRang;
        public void Unbind() => GameEvents.StatsChanged -= CheckRang;

        // ---------- Zeit ----------

        /// <param name="vorbildlichUnterwegs">Spieler fährt gerade (mit Tempo) ein Auto.</param>
        public void Tick(float dt, bool vorbildlichUnterwegs)
        {
            Record.spielzeit += dt;
            Tilgen();
            Mahnen(dt);

            if (vorbildlichUnterwegs)
            {
                Record.vorbildlichTimer += dt;
                if (Record.vorbildlichTimer >= O.fuehrerschein.almanVorbildlichSekunden)
                {
                    Record.vorbildlichTimer = 0f;
                    _stats.AddAlman(1);
                    Toast(O.texte.vorbildlich, "Vorbildlich gefahren. Alman-Level +1.");
                }
            }
        }

        void Tilgen()
        {
            bool changed = false;
            for (int i = Record.punkte.Count - 1; i >= 0; i--)
            {
                var p = Record.punkte[i];
                if (p.tilgungBei > Jetzt) continue;
                Record.punkte.RemoveAt(i);
                changed = true;
                GameEvents.RaiseToast($"Flensburg: {p.punkte} Punkt(e) für \"{p.name}\" getilgt. Die Akte wird dünner.");
            }
            if (changed) SyncPunkte();
        }

        void Mahnen(float dt)
        {
            var m = O.mahnung;
            if (_stats.bussgelder <= 0)
            {
                Record.mahnTimer = 0f;
                Record.mahnungen = 0;
                return;
            }
            Record.mahnTimer += dt;
            if (Record.mahnTimer < m.fristSekunden) return;
            Record.mahnTimer = 0f;
            Record.mahnungen++;
            _stats.AddBussgeld(m.gebuehr);
            _stats.AddAlman(-m.almanMalus);
            GameEvents.RaiseToast(Format(O.texte.mahnung, "Mahnung: {0} € offen, plus {1} € Mahngebühr.", _stats.bussgelder, m.gebuehr));

            if (Record.mahnungen >= m.pfaendungAbMahnungen)
            {
                int pay = Mathf.Min(_stats.bussgelder, Mathf.Max(0, _stats.kontostand));
                if (pay > 0)
                {
                    _stats.kontostand -= pay;
                    _stats.bussgelder -= pay;
                    GameEvents.RaiseStatsChanged();
                    GameEvents.RaiseToast(Format(O.texte.pfaendung, "Der Gerichtsvollzieher hat {0} € gepfändet.", pay));
                }
                Record.mahnungen = 0;
            }
        }

        /// <summary>Nach [P]: wer alles vor der ersten Mahnung zahlt, bekommt Alman-Level.</summary>
        public void OnFinesPaid(int paid)
        {
            if (paid <= 0) return;
            if (_stats.bussgelder == 0 && Record.mahnungen == 0 && O.mahnung.puenktlichBonus > 0)
            {
                _stats.AddAlman(O.mahnung.puenktlichBonus);
                Toast(O.texte.puenktlich, "Pünktlich bezahlt. Alman-Level +1.");
            }
        }

        // ---------- Verstöße ----------

        /// <summary>Verstoß aus dem Bußgeldkatalog ahnden. prefix ist der lustige Satz davor.</summary>
        public void Ahnden(string violationId, string prefix = null)
        {
            var e = O.Eintrag(violationId);
            if (e == null)
            {
                Debug.LogWarning($"[Bußgeld] Unbekannter Verstoß '{violationId}'.");
                return;
            }
            Anwenden(violationId, e.name, e.euro, e.punkte, e.fahrverbotMonate, e.almanMalus, prefix);
        }

        /// <summary>Geschwindigkeitsverstoß. Toleranz wird hier abgezogen. Gibt false zurück, wenn es keiner war.</summary>
        public bool AhndenTempo(float kmh, float limit, bool innerorts, string prefix)
        {
            if (limit <= 0) return false;
            float ueber = kmh - limit - O.tempoToleranz;
            var stufe = ueber > 0 ? O.Tempo(ueber, innerorts) : null;
            if (stufe == null) return false;
            string name = $"{Mathf.CeilToInt(ueber)} km/h zu schnell {(innerorts ? "innerorts" : "außerorts")} ({kmh:0} statt {limit:0})";
            Anwenden(innerorts ? "tempo_innerorts" : "tempo_ausserorts", name, stufe.euro, stufe.punkte, stufe.fahrverbotMonate,
                stufe.punkte > 0 ? stufe.punkte * 2 : 1, prefix);
            return true;
        }

        void Anwenden(string id, string name, int euro, int punkte, int fahrverbotMonate, int almanMalus, string prefix)
        {
            if (PruefungAbfangen != null && PruefungAbfangen(name)) return;

            // Phase 5: Kollegenrabatt bei hohem Ruf bei der Polizei.
            float rabatt = Factions.FactionSystem.Perk(_db, _stats, "bussgeld_rabatt");
            if (rabatt > 0f && euro > 0) euro = Mathf.Max(1, Mathf.RoundToInt(euro * (1f - Mathf.Clamp01(rabatt))));

            if (euro > 0) _stats.AddBussgeld(euro);
            if (almanMalus > 0) _stats.AddAlman(-almanMalus);
            Record.vorbildlichTimer = 0f;

            var sb = new StringBuilder();
            if (!string.IsNullOrEmpty(prefix)) sb.Append(prefix).Append(' ');
            sb.Append($"{name}: {euro} €");
            if (punkte > 0) sb.Append($", {punkte} Punkt{(punkte > 1 ? "e" : "")} in Flensburg");
            if (fahrverbotMonate > 0) sb.Append($", {fahrverbotMonate} Monat{(fahrverbotMonate > 1 ? "e" : "")} Fahrverbot");
            sb.Append('.');
            GameEvents.RaiseToast(sb.ToString());

            if (fahrverbotMonate > 0)
            {
                Record.fahrverbotBis = Mathf.Max(Record.fahrverbotBis, Jetzt) + fahrverbotMonate * Monat;
                GameEvents.RaiseToast($"Fahrverbot bis in {Dauer(Record.fahrverbotBis - Jetzt)}. Wer trotzdem fährt, fährt ohne Fahrerlaubnis.");
            }

            if (punkte > 0)
            {
                Record.punkte.Add(new PunkteEintrag
                {
                    violationId = id,
                    name = name,
                    punkte = punkte,
                    tilgungBei = Jetzt + O.punkte.Tilgung(punkte)
                });
                SyncPunkte();
                PruefeStufe();
            }

            GameEvents.RaiseTrafficViolation(id, euro);
        }

        void PruefeStufe()
        {
            int summe = Record.PunkteSumme;
            if (summe >= O.punkte.entzugAb)
            {
                Entziehen();
                return;
            }
            var stufe = O.punkte.Stufe(summe);
            if (stufe != null && stufe.ab > Record.letzteStufeAb)
            {
                Record.letzteStufeAb = stufe.ab;
                if (!string.IsNullOrEmpty(stufe.brief)) GameEvents.RaiseToast(stufe.brief);
            }
        }

        void Entziehen()
        {
            var brief = O.punkte.Stufe(O.punkte.entzugAb);
            if (brief != null && !string.IsNullOrEmpty(brief.brief)) GameEvents.RaiseToast(brief.brief);
            Record.entzogen = true;
            Record.klassen.Clear();
            Record.punkte.Clear();
            Record.letzteStufeAb = 0;
            Record.mpuBestanden = false;
            Record.sperreBis = Mathf.Max(Record.sperreBis, Jetzt) + O.fuehrerschein.sperrfristSekunden;
            SyncPunkte();
            GameEvents.RaiseToast($"Führerschein weg. Sperrfrist: {Dauer(Record.sperreBis - Jetzt)}. Danach MPU und neue Prüfung bei der Fahrschule.");
        }

        void SyncPunkte(bool silent = false)
        {
            _stats.flensburgPunkte = Record.PunkteSumme;
            if (Record.PunkteSumme == 0) Record.letzteStufeAb = 0;
            if (!silent) GameEvents.RaiseStatsChanged();
        }

        // ---------- Fahrerlaubnis ----------

        /// <summary>Darf der Spieler dieses Fahrzeug fahren? grund = Katalog-ID des Verstoßes, wenn nicht.</summary>
        public bool DarfFahren(VehicleData vehicle, out string grund)
        {
            grund = null;
            string klasse = vehicle != null && !string.IsNullOrEmpty(vehicle.fuehrerscheinklasse) ? vehicle.fuehrerscheinklasse : "B";
            if (!Record.HatKlasse(klasse))
            {
                grund = "ohne_fahrerlaubnis";
                return false;
            }
            if (Record.HatFahrverbot)
            {
                grund = "fahrverbot_missachtet";
                return false;
            }
            return true;
        }

        /// <summary>
        /// Blitzer, Kontrolle oder Unfall: Führerschein wird geprüft. Ohne gültige Fahrerlaubnis gibt es den
        /// Verstoß obendrauf und die Sperrfrist verlängert sich.
        /// </summary>
        public void FahrerPruefen(Vehicle vehicle, string prefix)
        {
            if (vehicle == null || vehicle.IsExamVehicle) return;
            if (DarfFahren(vehicle.Data, out string grund)) return;
            Ahnden(grund, prefix);
            if (Record.entzogen)
                Record.sperreBis = Mathf.Max(Record.sperreBis, Jetzt) + O.fuehrerschein.ohneFahrerlaubnisSperreSekunden;
        }

        public void KlasseErteilen(string klasse)
        {
            if (Record.entzogen)
            {
                Record.entzogen = false;
                Record.mpuBestanden = false;
            }
            if (!Record.klassen.Contains(klasse)) Record.klassen.Add(klasse);
            _stats.AddAlman(O.fuehrerschein.almanPruefungBonus);
            GameEvents.RaiseStatsChanged();
        }

        public bool SperrfristLaeuft => Record.entzogen && Record.sperreBis > Jetzt;

        public bool SeminarMoeglich
        {
            get
            {
                var s = O.punkte.seminar;
                int p = Record.PunkteSumme;
                return p > 0 && p <= s.maxPunkte && Jetzt >= Record.seminarGesperrtBis;
            }
        }

        /// <summary>Fahreignungsseminar: Punkte abziehen, ältester Eintrag zuerst.</summary>
        public void SeminarAbschliessen()
        {
            var s = O.punkte.seminar;
            int rest = s.abzug;
            Record.punkte.Sort((a, b) => a.tilgungBei.CompareTo(b.tilgungBei));
            for (int i = 0; i < Record.punkte.Count && rest > 0;)
            {
                var p = Record.punkte[i];
                int weg = Mathf.Min(rest, p.punkte);
                p.punkte -= weg;
                rest -= weg;
                if (p.punkte <= 0) Record.punkte.RemoveAt(i);
                else i++;
            }
            Record.seminarGesperrtBis = Jetzt + s.sperreSekunden;
            SyncPunkte();
        }

        // ---------- Anzeige ----------

        public string StufeName
        {
            get
            {
                var s = O.punkte.Stufe(Record.PunkteSumme);
                return s != null ? s.name : "";
            }
        }

        /// <summary>Kurztext für das HUD, z. B. "B, C" oder "Fahrverbot 4:30" oder "entzogen (Sperre 12:00)".</summary>
        public string FuehrerscheinStatus
        {
            get
            {
                if (Record.entzogen)
                {
                    if (SperrfristLaeuft) return $"entzogen (Sperre {Dauer(Record.sperreBis - Jetzt)})";
                    return Record.mpuBestanden ? "entzogen (MPU bestanden)" : "entzogen (MPU fehlt)";
                }
                string klassen = Record.klassen.Count > 0 ? string.Join(", ", Record.klassen) : "keiner";
                return Record.HatFahrverbot ? $"{klassen}, Fahrverbot {Dauer(Record.fahrverbotBis - Jetzt)}" : klassen;
            }
        }

        public List<string> AkteZeilen()
        {
            var lines = new List<string>();
            if (Record.punkte.Count == 0) lines.Add("Keine Einträge. Eine weiße Weste, wie gebügelt.");
            foreach (var p in Record.punkte)
                lines.Add($"{p.punkte} P: {p.name} (getilgt in {Dauer(p.tilgungBei - Jetzt)})");
            return lines;
        }

        void CheckRang()
        {
            int rang = O.RangIndex(_stats.almanLevel);
            if (rang == Record.letzterRang || O.almanRaenge.Length == 0) return;
            bool hoch = rang > Record.letzterRang;
            Record.letzterRang = rang;
            string titel = O.almanRaenge[rang].titel;
            GameEvents.RaiseToast(hoch
                ? $"Neuer Alman-Rang: {titel}! Die Nachbarn grüßen jetzt zurück."
                : $"Alman-Rang verloren. Du bist jetzt: {titel}. Der Gartenzwerg schaut weg.");
        }

        // ---------- Hilfen ----------

        /// <summary>Sekunden als m:ss.</summary>
        public static string Dauer(float sekunden)
        {
            int s = Mathf.Max(0, Mathf.CeilToInt(sekunden));
            return $"{s / 60}:{s % 60:00}";
        }

        static void Toast(string text, string fallback) => GameEvents.RaiseToast(string.IsNullOrEmpty(text) ? fallback : text);

        static string Format(string template, string fallback, params object[] args)
        {
            try { return string.Format(string.IsNullOrEmpty(template) ? fallback : template, args); }
            catch (System.FormatException) { return string.Format(fallback, args); }
        }
    }
}
