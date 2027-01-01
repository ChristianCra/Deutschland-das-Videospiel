using System;
using System.Collections.Generic;
using System.Text;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Factions;
using Deutschland.Stats;
using UnityEngine;

namespace Deutschland.Economy
{
    /// <summary>Gespeicherter Besitz. Steht im Spielstand (Version 4).</summary>
    [Serializable]
    public class WirtschaftState
    {
        public List<BesitzImmobilie> immobilien = new List<BesitzImmobilie>();
        public List<BesitzUnternehmen> unternehmen = new List<BesitzUnternehmen>();
        public float monatTimer;
        public int monat;
        public int einnahmenGesamt;
        /// <summary>Zeilen der letzten Monatsabrechnung für die Besitzübersicht.</summary>
        public List<string> letzteAbrechnung = new List<string>();
    }

    [Serializable]
    public class BesitzImmobilie
    {
        public string id;
        public int gekauftFuer;
        /// <summary>Aktueller Marktwert, ändert sich jeden Monat.</summary>
        public float wert;
    }

    [Serializable]
    public class BesitzUnternehmen
    {
        public string id;
        public int gekauftFuer;
        public List<string> ausbauten = new List<string>();
        public int letzterGewinn;
        /// <summary>IDs der Angestellten aus wirtschaft.json → personal.</summary>
        public List<string> personal = new List<string>();
        /// <summary>ID der Preisstufe. Leer = Normalpreis.</summary>
        public string preis;
    }

    /// <summary>
    /// Wirtschaftssystem (Phase 6): Kaufen, Verkaufen, Ausbauen und die Monatsabrechnung
    /// mit Miete, Umsatz, Ereignissen, Steuern, Rundfunkbeitrag, Dividenden und Zinsen.
    /// Reines C#, die Welt-Objekte (Schilder) rufen nur die öffentlichen Methoden auf.
    /// </summary>
    public partial class Wirtschaft
    {
        readonly GameDatabase _db;
        readonly PlayerStats _stats;
        readonly Inventory _inventory;
        public WirtschaftState State { get; }

        WirtschaftDatabase Data => _db.Wirtschaft;

        /// <summary>Wird nach jeder Abrechnung und jedem Kauf ausgelöst (UI aktualisieren).</summary>
        public event Action Changed;

        /// <summary>Wohnt der Spieler selbst in dieser Immobilie? Dann gibt es keine Miete (setzt das Zuhause).</summary>
        public Func<string, bool> SelbstGenutzt;

        bool Selbst(string id) => SelbstGenutzt != null && SelbstGenutzt(id);

        /// <summary>Für andere Systeme, die den Besitz betreffen (z. B. Einziehen): UI aktualisieren.</summary>
        public void MeldeAenderung() => Changed?.Invoke();

        public Wirtschaft(GameDatabase db, PlayerStats stats, Inventory inventory, WirtschaftState state = null)
        {
            _db = db;
            _stats = stats;
            _inventory = inventory;
            State = state ?? new WirtschaftState();
        }

        public float MonatSekunden => Data.monatSekunden > 0f ? Data.monatSekunden : Mathf.Max(60f, _db.Ordnung.monatSekunden);
        public float SekundenBisAbrechnung => Mathf.Max(0f, MonatSekunden - State.monatTimer);

        public void Tick(float dt)
        {
            State.monatTimer += dt;
            if (State.monatTimer < MonatSekunden) return;
            State.monatTimer -= MonatSekunden;
            Abrechnen();
        }

        // ---------- Besitz abfragen ----------

        public BesitzImmobilie Immobilie(string id) => State.immobilien.Find(i => i.id == id);
        public BesitzUnternehmen Unternehmen(string id) => State.unternehmen.Find(u => u.id == id);
        public bool Besitzt(string id) => Immobilie(id) != null || Unternehmen(id) != null;
        public bool HatIrgendwas => State.immobilien.Count > 0 || State.unternehmen.Count > 0;

        /// <summary>Was alles zusammen wert ist: Immobilien zum Marktwert, Unternehmen zum Rückkaufpreis.</summary>
        public int Vermoegen()
        {
            float sum = 0f;
            foreach (var i in State.immobilien) sum += i.wert;
            foreach (var u in State.unternehmen) sum += Rueckkaufpreis(u);
            return Mathf.RoundToInt(sum);
        }

        /// <summary>Grobe Schätzung des Monatsgewinns vor Steuern, ohne Ereignisse.</summary>
        public int GeschaetzterMonatsgewinn()
        {
            float sum = 0f;
            foreach (var b in State.immobilien)
            {
                var d = Data.Immobilie(b.id);
                if (d != null) sum += (Selbst(b.id) ? 0 : d.miete) - d.nebenkosten;
            }
            foreach (var b in State.unternehmen)
            {
                var d = Data.Unternehmen(b.id);
                if (d == null) continue;
                sum += Schaetzung(d, b, Preis(b));
            }
            if (HatIrgendwas) sum -= Data.rundfunkbeitrag;
            return Mathf.RoundToInt(sum);
        }

        // ---------- Voraussetzungen ----------

        /// <summary>null, wenn alles passt, sonst der Grund.</summary>
        public string FehlendeVoraussetzung(BesitzData d)
        {
            if (!string.IsNullOrEmpty(d.brauchtItem) && !_inventory.Has(d.brauchtItem))
                return $"Du brauchst: {_db.ItemName(d.brauchtItem)}.";
            if (!string.IsNullOrEmpty(d.brauchtUnlock) && !_stats.unlocks.Contains(d.brauchtUnlock))
                return "Das musst du dir erst in einer Quest verdienen.";
            if (!string.IsNullOrEmpty(d.brauchtFraktion) && _stats.GetFactionRep(d.brauchtFraktion) < d.brauchtRuf)
                return $"Du brauchst {d.brauchtRuf} Ruf bei {_db.FactionName(d.brauchtFraktion)}.";
            return null;
        }

        // ---------- Kaufen, Verkaufen, Ausbauen ----------

        public bool KaufeImmobilie(string id, out string meldung)
        {
            var d = Data.Immobilie(id);
            if (!PruefeKauf(d, out meldung)) return false;
            _stats.AddMoney(-d.kaufpreis);
            State.immobilien.Add(new BesitzImmobilie { id = id, gekauftFuer = d.kaufpreis, wert = d.kaufpreis });
            meldung = $"Gekauft: {d.name} für {d.kaufpreis:N0} €. Die Grunderwerbsteuer zahlen wir heute mal nicht.";
            Changed?.Invoke();
            return true;
        }

        public bool KaufeUnternehmen(string id, out string meldung)
        {
            var d = Data.Unternehmen(id);
            if (!PruefeKauf(d, out meldung)) return false;
            _stats.AddMoney(-d.kaufpreis);
            State.unternehmen.Add(new BesitzUnternehmen { id = id, gekauftFuer = d.kaufpreis });
            meldung = $"Gekauft: {d.name} für {d.kaufpreis:N0} €. Ab jetzt bist du Chef. Und Hausmeister.";
            Changed?.Invoke();
            return true;
        }

        bool PruefeKauf(BesitzData d, out string meldung)
        {
            meldung = null;
            if (d == null) { meldung = "Das gibt es nicht."; return false; }
            if (Besitzt(d.id)) { meldung = "Gehört dir schon."; return false; }
            meldung = FehlendeVoraussetzung(d);
            if (meldung != null) return false;
            if (_stats.kontostand < d.kaufpreis) { meldung = $"Zu wenig Geld. Es fehlen {d.kaufpreis - _stats.kontostand:N0} €."; return false; }
            return true;
        }

        public int Verkaufspreis(BesitzImmobilie b) => Mathf.RoundToInt(b.wert * (1f - Mathf.Clamp01(Data.maklerProvision)));

        public int Rueckkaufpreis(BesitzUnternehmen b)
        {
            var d = Data.Unternehmen(b.id);
            if (d == null) return 0;
            float sum = d.kaufpreis;
            foreach (var a in b.ausbauten)
            {
                var ad = Data.Ausbau(a);
                if (ad != null) sum += ad.kosten;
            }
            return Mathf.RoundToInt(sum * Mathf.Clamp01(Data.unternehmenRueckkauf));
        }

        public bool Verkaufe(string id, out string meldung)
        {
            var imm = Immobilie(id);
            if (imm != null)
            {
                int preis = Verkaufspreis(imm);
                _stats.AddMoney(preis);
                State.immobilien.Remove(imm);
                meldung = $"Verkauft für {preis:N0} € ({Mathf.RoundToInt(Data.maklerProvision * 100f)} % gingen an den Makler).";
                Changed?.Invoke();
                return true;
            }
            var un = Unternehmen(id);
            if (un != null)
            {
                int preis = Rueckkaufpreis(un);
                _stats.AddMoney(preis);
                State.unternehmen.Remove(un);
                meldung = $"Verkauft für {preis:N0} €. Der Nachfolger hat schon die Leuchtreklame abmontiert.";
                Changed?.Invoke();
                return true;
            }
            meldung = "Gehört dir nicht.";
            return false;
        }

        /// <summary>Nächster Ausbau, den man für dieses Unternehmen kaufen kann, oder null.</summary>
        public AusbauData NaechsterAusbau(string unternehmenId)
        {
            var d = Data.Unternehmen(unternehmenId);
            var b = Unternehmen(unternehmenId);
            if (d == null || b == null) return null;
            foreach (var a in d.ausbauten)
                if (!b.ausbauten.Contains(a)) return Data.Ausbau(a);
            return null;
        }

        public bool Ausbauen(string unternehmenId, out string meldung)
        {
            var a = NaechsterAusbau(unternehmenId);
            var b = Unternehmen(unternehmenId);
            if (a == null || b == null) { meldung = "Mehr geht nicht. Hier ist alles ausgebaut."; return false; }
            if (_stats.kontostand < a.kosten) { meldung = $"Zu wenig Geld für {a.name} ({a.kosten:N0} €)."; return false; }
            _stats.AddMoney(-a.kosten);
            b.ausbauten.Add(a.id);
            meldung = $"{a.name} eingebaut. {a.text}";
            Changed?.Invoke();
            return true;
        }

        void Werte(UnternehmenData d, BesitzUnternehmen b, out float bonus, out int extraKosten)
        {
            bonus = 0f;
            extraKosten = 0;
            foreach (var id in b.ausbauten)
            {
                var a = Data.Ausbau(id);
                if (a == null) continue;
                bonus += a.umsatzBonus;
                extraKosten += a.kostenProMonat;
            }
        }

        // ---------- Monatsabrechnung ----------

        /// <summary>Rechnet einen Monat ab und bucht das Ergebnis auf das Konto. Öffentlich für Tests und Debug.</summary>
        public void Abrechnen()
        {
            State.monat++;
            var zeilen = new List<string>();
            int steuerpflichtig = 0;
            int summe = 0;

            foreach (var b in State.immobilien)
            {
                var d = Data.Immobilie(b.id);
                if (d == null) continue;
                b.wert = Mathf.Max(0f, b.wert * (1f + d.wertsteigerung));
                bool selbst = Selbst(b.id);
                bool ausfall = !selbst && UnityEngine.Random.value < d.ausfallChance;
                int miete = ausfall || selbst ? 0 : d.miete;
                int ergebnis = miete - d.nebenkosten;
                summe += ergebnis;
                if (ergebnis > 0) steuerpflichtig += ergebnis;
                zeilen.Add(selbst
                    ? $"{d.name}: selbst bewohnt, Nebenkosten -{d.nebenkosten:N0} €"
                    : ausfall
                    ? $"{d.name}: {Data.texte.mietausfall}, Nebenkosten -{d.nebenkosten:N0} €"
                    : $"{d.name}: Miete {miete:N0} €, Nebenkosten -{d.nebenkosten:N0} €");
            }

            foreach (var b in State.unternehmen)
            {
                var d = Data.Unternehmen(b.id);
                if (d == null) continue;
                Werte(d, b, out float bonus, out int extraKosten);
                var krank = b.personal.FindAll(p => UnityEngine.Random.value < (Data.Person(p)?.krank ?? 0f));
                float umsatz = UnityEngine.Random.Range(d.umsatzMin, d.umsatzMax + 1) * (1f + bonus) * Betrieb(b, Preis(b), krank);
                int gebuehren = 0;
                string ereignis = null;
                foreach (var e in Data.ereignisse)
                {
                    if (e.typen.Length > 0 && Array.IndexOf(e.typen, d.typ) < 0) continue;
                    if (UnityEngine.Random.value >= e.chance) continue;
                    umsatz *= e.faktor;
                    gebuehren += e.gebuehr;
                    ereignis = e.text;
                    break; // Ein Ereignis pro Unternehmen und Monat reicht.
                }
                int gewinn = Mathf.RoundToInt(umsatz) - d.kosten - extraKosten - gebuehren - Loehne(d, b);
                b.letzterGewinn = gewinn;
                summe += gewinn;
                if (gewinn > 0) steuerpflichtig += gewinn;
                zeilen.Add($"{d.name}: {(gewinn >= 0 ? "+" : "")}{gewinn:N0} €" + (ereignis != null ? $" ({ereignis})" : "")
                    + (krank.Count > 0 ? $" (krank: {string.Join(", ", krank.ConvertAll(p => Data.Person(p).name))})" : ""));
                if (!string.IsNullOrEmpty(d.fraktion) && d.rufProMonat != 0)
                    FactionSystem.GiveRep(_db, _stats, d.fraktion, d.rufProMonat);
            }

            int steuer = Mathf.RoundToInt(steuerpflichtig * Mathf.Clamp01(Data.steuersatz));
            if (steuer > 0)
            {
                summe -= steuer;
                zeilen.Add($"{Data.texte.steuer}: -{steuer:N0} €");
            }
            if (HatIrgendwas && Data.rundfunkbeitrag > 0)
            {
                summe -= Data.rundfunkbeitrag;
                zeilen.Add($"{Data.texte.rundfunk}: -{Data.rundfunkbeitrag} €");
            }

            // Steuerfrei, weil Satire: Dividenden und Zinsen.
            foreach (var div in Data.dividenden)
            {
                if (!_inventory.Has(div.itemId)) continue;
                summe += div.betrag;
                zeilen.Add($"{div.text}: +{div.betrag:N0} €");
            }
            var z = Data.zinsen;
            if (z != null && !string.IsNullOrEmpty(z.brauchtUnlock) && _stats.unlocks.Contains(z.brauchtUnlock) && _stats.kontostand > 0)
            {
                int zinsen = Mathf.Min(z.maximum, Mathf.RoundToInt(_stats.kontostand * z.satz));
                if (zinsen > 0)
                {
                    summe += zinsen;
                    zeilen.Add($"Zinsen: +{zinsen:N0} €");
                }
            }

            if (zeilen.Count == 0) return; // Nichts besessen, nichts abzurechnen.

            _stats.AddMoney(summe);
            if (summe > 0) State.einnahmenGesamt += summe;
            zeilen.Add($"<b>Ergebnis: {(summe >= 0 ? "+" : "")}{summe:N0} €</b>");
            State.letzteAbrechnung = zeilen;

            GameEvents.RaiseToast($"{Data.texte.abrechnungTitel} Monat {State.monat}: {(summe >= 0 ? "+" : "")}{summe:N0} € (Details mit B)");
            Changed?.Invoke();
        }

        /// <summary>Kurzer Text für die Besitzübersicht.</summary>
        public string Uebersicht()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Vermögen in Besitz: <b>{Vermoegen():N0} €</b>   Geschätzter Monatsgewinn: <b>{GeschaetzterMonatsgewinn():N0} €</b> (vor Steuern)");
            sb.AppendLine($"Nächste Abrechnung in {Mathf.CeilToInt(SekundenBisAbrechnung / 60f)} min   Bisher eingenommen: {State.einnahmenGesamt:N0} €");
            return sb.ToString();
        }
    }
}
