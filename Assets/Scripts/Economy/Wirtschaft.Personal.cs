using System;
using System.Collections.Generic;
using Deutschland.Data;
using UnityEngine;

namespace Deutschland.Economy
{
    /// <summary>
    /// Firmen selbst führen: Personal und Preise. Ohne Personal und mit Normalpreis ist alles wie vorher (Faktor 1).
    /// Billig lockt Kundschaft, die aber jemand bedienen muss. Teuer vergrault sie, außer der Service stimmt.
    /// </summary>
    public partial class Wirtschaft
    {
        public PreisStufe Preis(BesitzUnternehmen b) =>
            Array.Find(Data.preise, p => p.id == b.preis) ?? Array.Find(Data.preise, p => p.faktor == 1f) ?? new PreisStufe { name = "normal" };

        static float MittlererUmsatz(UnternehmenData d) => (d.umsatzMin + d.umsatzMax) * 0.5f;

        /// <summary>Monatslohn in diesem Unternehmen, auf 5 € gerundet.</summary>
        public int Lohn(UnternehmenData d, PersonalData p) => Mathf.Max(5, Mathf.RoundToInt(p.lohn * MittlererUmsatz(d) / 5f) * 5);

        int Loehne(UnternehmenData d, BesitzUnternehmen b)
        {
            int summe = 0;
            foreach (var id in b.personal)
                if (Data.Person(id) is { } p) summe += Lohn(d, p);
            return summe;
        }

        /// <summary>Umsatzfaktor aus Preis, Kundschaft und freien Händen. krank = wer diesen Monat fehlt.</summary>
        float Betrieb(BesitzUnternehmen b, PreisStufe preis, List<string> krank = null)
        {
            float kunden = 1f, service = 0f, haende = 1.05f;
            foreach (var id in b.personal)
            {
                var p = Data.Person(id);
                if (p == null || krank != null && krank.Contains(id)) continue;
                kunden += p.umsatz;
                service += p.service;
                haende += 0.15f;
            }
            kunden += (1f - preis.faktor) * (1.8f - 1.5f * Mathf.Clamp01(service));
            return preis.faktor * Mathf.Min(kunden, haende);
        }

        /// <summary>Erwarteter Monatsgewinn vor Steuern bei diesem Preis, ohne Ereignisse und Krankheit.</summary>
        public float Schaetzung(UnternehmenData d, BesitzUnternehmen b, PreisStufe preis)
        {
            Werte(d, b, out float bonus, out int extraKosten);
            return MittlererUmsatz(d) * (1f + bonus) * Betrieb(b, preis) - d.kosten - extraKosten - Loehne(d, b);
        }

        /// <summary>Wer gerade nirgends bei dir arbeitet.</summary>
        public List<PersonalData> Bewerber()
        {
            var frei = new List<PersonalData>();
            foreach (var p in Data.personal)
                if (!State.unternehmen.Exists(u => u.personal.Contains(p.id))) frei.Add(p);
            return frei;
        }

        public bool Einstellen(string unternehmenId, string personId)
        {
            var b = Unternehmen(unternehmenId);
            if (b == null || b.personal.Count >= Data.maxPersonal || !Bewerber().Exists(p => p.id == personId)) return false;
            b.personal.Add(personId);
            Changed?.Invoke();
            return true;
        }

        public bool Kuendigen(string unternehmenId, string personId)
        {
            if (Unternehmen(unternehmenId)?.personal.Remove(personId) != true) return false;
            Changed?.Invoke();
            return true;
        }

        public void SetzePreis(string unternehmenId, string preisId)
        {
            var b = Unternehmen(unternehmenId);
            if (b == null) return;
            b.preis = preisId;
            Changed?.Invoke();
        }
    }
}
