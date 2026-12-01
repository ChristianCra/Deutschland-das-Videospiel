using System;
using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Economy;
using Deutschland.Stats;
using UnityEngine;

namespace Deutschland.Wohnen
{
    /// <summary>Gespeichertes Zuhause: wo man wohnt, was wo steht, was im Lager liegt.</summary>
    [Serializable]
    public class ZuhauseState
    {
        /// <summary>ID der Immobilie, in der man selbst wohnt. Leer = obdachlos (im Spiel nicht schlimm).</summary>
        public string wohnsitz;
        public List<PlatzBelegung> plaetze = new List<PlatzBelegung>();
        /// <summary>Möbel, die gerade nirgends stehen. Ein Eintrag pro Stück.</summary>
        public List<string> lager = new List<string>();
        /// <summary>Möbel, die man schon einmal gekauft hat (Alman-Level gibt es nur beim ersten Mal).</summary>
        public List<string> gekauft = new List<string>();
        /// <summary>Immobilien, in die man schon einmal eingezogen ist (Einzugstext nur einmal).</summary>
        public List<string> eingezogen = new List<string>();
        public int naechte;
    }

    [Serializable]
    public class PlatzBelegung
    {
        public string platz;
        public string moebel;
    }

    /// <summary>
    /// Eigenes Zuhause: Einziehen in eine gekaufte Immobilie, Möbel kaufen, umstellen und verkaufen,
    /// Gemütlichkeit. Reines C#, die Welt-Objekte (Haustür, Stellplätze, Bett) rufen nur die Methoden auf.
    /// Solange man selbst drin wohnt, bringt die Immobilie keine Miete.
    /// </summary>
    public class Zuhause
    {
        readonly GameDatabase _db;
        readonly PlayerStats _stats;
        readonly Wirtschaft _wirtschaft;
        public ZuhauseState State { get; }

        WohnenDatabase Data => _db.Wohnen;

        /// <summary>Nach jeder Änderung an Wohnsitz oder Möbeln (Innenraum neu aufbauen).</summary>
        public event Action Changed;

        public Zuhause(GameDatabase db, PlayerStats stats, Wirtschaft wirtschaft, ZuhauseState state = null)
        {
            _db = db;
            _stats = stats;
            _wirtschaft = wirtschaft;
            State = state ?? new ZuhauseState();
            if (_wirtschaft != null)
            {
                _wirtschaft.SelbstGenutzt = id => !string.IsNullOrEmpty(State.wohnsitz) && State.wohnsitz == id;
                _wirtschaft.Changed += PruefeBesitz;
            }
        }

        // ---------- Wohnsitz ----------

        public bool HatWohnsitz => !string.IsNullOrEmpty(State.wohnsitz);
        public WohnungData Wohnung => HatWohnsitz ? Data.Wohnung(State.wohnsitz) : null;
        public GrundrissData Grundriss => Wohnung != null ? Data.Grundriss(Wohnung.grundriss) : null;
        public ImmobilieData Immobilie => HatWohnsitz ? _db.Wirtschaft.Immobilie(State.wohnsitz) : null;

        public bool Bewohnbar(string immobilieId) => Data.Wohnung(immobilieId) != null && Data.Grundriss(Data.Wohnung(immobilieId).grundriss) != null;
        public bool Gehoert(string immobilieId) => _wirtschaft != null && _wirtschaft.Immobilie(immobilieId) != null;

        /// <summary>Selbst einziehen. Die Möbel aus dem alten Zuhause wandern ins Lager.</summary>
        public bool Einziehen(string immobilieId, out string meldung)
        {
            if (!Bewohnbar(immobilieId)) { meldung = "Hier kann man nicht wohnen. Laut Bebauungsplan jedenfalls."; return false; }
            if (!Gehoert(immobilieId)) { meldung = "Gehört dir nicht. Hausfriedensbruch ist auch in diesem Spiel verboten."; return false; }
            if (State.wohnsitz == immobilieId) { meldung = "Du wohnst hier schon."; return false; }

            bool umzug = HatWohnsitz;
            AllesInsLager();
            State.wohnsitz = immobilieId;
            // Was beim Einzug schon drinsteht: Isomatte, Campingstuhl, Umzugskartons.
            var g = Grundriss;
            foreach (var p in g.plaetze)
                if (!string.IsNullOrEmpty(p.start) && Data.Moebel(p.start) != null) Setze(p.id, p.start);

            meldung = umzug ? Data.texte.umzug : Data.texte.anmeldung;
            Changed?.Invoke();
            _wirtschaft?.MeldeAenderung();
            return true;
        }

        /// <summary>Ausziehen und wieder vermieten. Möbel kommen ins Lager.</summary>
        public void Ausziehen()
        {
            if (!HatWohnsitz) return;
            AllesInsLager();
            State.wohnsitz = null;
            Changed?.Invoke();
            _wirtschaft?.MeldeAenderung();
        }

        /// <summary>Wurde der Wohnsitz verkauft, ist man raus. Die Möbel rettet man ins Lager.</summary>
        void PruefeBesitz()
        {
            if (!HatWohnsitz || Gehoert(State.wohnsitz)) return;
            AllesInsLager();
            State.wohnsitz = null;
            GameEvents.RaiseToast("Dein Zuhause ist verkauft. Die Möbel hast du noch schnell ins Lager gerettet.");
            Changed?.Invoke();
        }

        void AllesInsLager()
        {
            foreach (var b in State.plaetze)
            {
                var m = Data.Moebel(b.moebel);
                // Gratis-Kram (Isomatte, Kartons) bleibt einfach stehen.
                if (m != null && m.preis > 0) State.lager.Add(b.moebel);
            }
            State.plaetze.Clear();
        }

        public bool ErstesMal(string immobilieId)
        {
            if (State.eingezogen.Contains(immobilieId)) return false;
            State.eingezogen.Add(immobilieId);
            return true;
        }

        // ---------- Möbel ----------

        public MoebelData Belegung(string platzId)
        {
            var b = State.plaetze.Find(p => p.platz == platzId);
            return b != null ? Data.Moebel(b.moebel) : null;
        }

        void Setze(string platzId, string moebelId)
        {
            State.plaetze.RemoveAll(p => p.platz == platzId);
            if (!string.IsNullOrEmpty(moebelId)) State.plaetze.Add(new PlatzBelegung { platz = platzId, moebel = moebelId });
        }

        /// <summary>Was gerade auf dem Platz steht, kommt ins Lager (Gratis-Kram fliegt weg).</summary>
        void Raeumen(string platzId)
        {
            var alt = Belegung(platzId);
            if (alt != null && alt.preis > 0) State.lager.Add(alt.id);
            Setze(platzId, null);
        }

        /// <summary>Verschiedene Möbel im Lager, die auf einen Platz dieser Art passen, mit Anzahl.</summary>
        public List<(MoebelData moebel, int anzahl)> LagerFuer(string art)
        {
            var result = new List<(MoebelData, int)>();
            var seen = new Dictionary<string, int>();
            foreach (var id in State.lager)
            {
                var m = Data.Moebel(id);
                if (m == null || m.art != art) continue;
                if (seen.TryGetValue(id, out int i)) result[i] = (m, result[i].Item2 + 1);
                else { seen[id] = result.Count; result.Add((m, 1)); }
            }
            return result;
        }

        public List<MoebelData> KatalogFuer(string art)
        {
            var result = new List<MoebelData>();
            foreach (var m in Data.moebel)
                if (m.art == art && m.preis > 0) result.Add(m);
            return result;
        }

        public bool Kaufen(string platzId, string moebelId, out string meldung)
        {
            var m = Data.Moebel(moebelId);
            if (m == null) { meldung = "Gibt es nicht mehr. Ausverkauft seit 1987."; return false; }
            if (_stats.kontostand < m.preis) { meldung = $"Zu wenig Geld. {m.name} kostet {m.preis:N0} €. Ratenkauf gibt es hier nicht."; return false; }
            _stats.AddMoney(-m.preis);
            Raeumen(platzId);
            Setze(platzId, m.id);
            meldung = $"{m.name} aufgestellt. {m.text}";
            if (!State.gekauft.Contains(m.id))
            {
                State.gekauft.Add(m.id);
                if (m.alman > 0)
                {
                    _stats.AddAlman(m.alman);
                    meldung += $" Alman-Level +{m.alman}.";
                }
            }
            Changed?.Invoke();
            return true;
        }

        public bool AusDemLager(string platzId, string moebelId, out string meldung)
        {
            var m = Data.Moebel(moebelId);
            if (m == null || !State.lager.Remove(moebelId)) { meldung = "Das liegt nicht im Lager."; return false; }
            Raeumen(platzId);
            Setze(platzId, m.id);
            meldung = $"{m.name} aus dem Lager geholt und aufgestellt.";
            Changed?.Invoke();
            return true;
        }

        public void InsLager(string platzId, out string meldung)
        {
            var m = Belegung(platzId);
            Raeumen(platzId);
            meldung = m == null ? "Da steht nichts." : m.preis > 0 ? $"{m.name} steht jetzt im Lager." : $"{m.name} ist weg. Hat eh keiner vermisst.";
            Changed?.Invoke();
        }

        public int Kleinanzeigenpreis(MoebelData m) => m == null ? 0 : Mathf.RoundToInt(m.preis * Mathf.Clamp01(Data.kleinanzeigenAnteil));

        public bool Verkaufen(string platzId, out string meldung)
        {
            var m = Belegung(platzId);
            if (m == null || m.preis <= 0) { meldung = "Das will nicht mal jemand geschenkt."; return false; }
            int preis = Kleinanzeigenpreis(m);
            Setze(platzId, null);
            _stats.AddMoney(preis);
            var sprueche = Data.texte.kleinanzeigen;
            string spruch = sprueche.Length > 0 ? sprueche[UnityEngine.Random.Range(0, sprueche.Length)] + " " : "";
            meldung = $"{spruch}{m.name} verkauft für {preis:N0} €.";
            Changed?.Invoke();
            return true;
        }

        public int Gemuetlichkeit()
        {
            int sum = 0;
            foreach (var b in State.plaetze)
            {
                var m = Data.Moebel(b.moebel);
                if (m != null) sum += m.gemuetlichkeit;
            }
            return sum;
        }

        public GemuetlichkeitStufe Stufe => Data.Stufe(Gemuetlichkeit());

        public bool HatBett()
        {
            foreach (var b in State.plaetze)
            {
                var m = Data.Moebel(b.moebel);
                if (m != null && m.art == "bett") return true;
            }
            return false;
        }

        public static string ArtName(string art)
        {
            switch (art)
            {
                case "bett": return "Bett";
                case "sitz": return "Sitzplatz";
                case "tisch": return "Tisch";
                case "schrank": return "Schrank";
                case "deko": return "Deko";
                case "garten": return "Garten";
                default: return art;
            }
        }

        /// <summary>Prüft wohnen.json gegen wirtschaft.json und world.json.</summary>
        public static List<string> Validate(GameDatabase db)
        {
            var errors = new List<string>();
            var w = db.Wohnen;
            foreach (var wo in w.wohnungen)
            {
                var imm = db.Wirtschaft.Immobilie(wo.immobilie);
                if (imm == null) errors.Add($"Wohnen: Immobilie '{wo.immobilie}' fehlt in wirtschaft.json.");
                if (w.Grundriss(wo.grundriss) == null) errors.Add($"Wohnen '{wo.immobilie}': Grundriss '{wo.grundriss}' fehlt.");
            }
            foreach (var g in w.grundrisse)
            {
                var ids = new HashSet<string>();
                foreach (var p in g.plaetze)
                {
                    if (!ids.Add(p.id)) errors.Add($"Grundriss '{g.id}': Platz '{p.id}' ist doppelt.");
                    if (!string.IsNullOrEmpty(p.start))
                    {
                        var m = w.Moebel(p.start);
                        if (m == null) errors.Add($"Grundriss '{g.id}': Start-Möbel '{p.start}' fehlt.");
                        else if (m.art != p.art) errors.Add($"Grundriss '{g.id}': '{p.start}' passt nicht auf Platz '{p.id}' ({p.art}).");
                    }
                }
            }
            var moebelIds = new HashSet<string>();
            foreach (var m in w.moebel)
            {
                if (!moebelIds.Add(m.id)) errors.Add($"Möbel '{m.id}' ist doppelt.");
                if (m.teile.Length == 0) errors.Add($"Möbel '{m.id}': hat keine Teile.");
            }
            for (int i = 1; i < w.stufen.Length; i++)
                if (w.stufen[i].ab <= w.stufen[i - 1].ab) errors.Add("Gemütlichkeits-Stufen müssen nach 'ab' aufsteigend sortiert sein.");
            foreach (var s in w.stufen)
                if (!string.IsNullOrEmpty(s.buff) && db.GetBuff(s.buff) == null) errors.Add($"Gemütlichkeits-Stufe '{s.name}': Buff '{s.buff}' fehlt in world.json.");
            return errors;
        }
    }
}
