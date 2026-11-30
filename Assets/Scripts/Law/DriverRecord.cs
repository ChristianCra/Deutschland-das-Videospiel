using System;
using System.Collections.Generic;
using Deutschland.Data;

namespace Deutschland.Law
{
    /// <summary>Ein Eintrag im Fahreignungsregister in Flensburg.</summary>
    [Serializable]
    public class PunkteEintrag
    {
        public string violationId;
        public string name;
        public int punkte;
        /// <summary>Spielzeit (Sekunden), ab der der Eintrag getilgt ist.</summary>
        public float tilgungBei;
    }

    /// <summary>
    /// Fahrerlaubnis und Flensburg-Akte des Spielers. Wird 1:1 im Spielstand gespeichert.
    /// Alle Zeiten zählen in Spielzeit (spielzeit), damit sie nach dem Laden weiterlaufen.
    /// </summary>
    [Serializable]
    public class DriverRecord
    {
        public float spielzeit;
        public List<PunkteEintrag> punkte = new List<PunkteEintrag>();
        public List<string> klassen = new List<string>();

        public bool entzogen;
        public float sperreBis;
        public bool mpuBestanden;
        public float fahrverbotBis;
        public float seminarGesperrtBis;

        public float mahnTimer;
        public int mahnungen;
        public float vorbildlichTimer;
        /// <summary>Zuletzt erreichte Punktestufe, damit jeder Brief nur einmal kommt.</summary>
        public int letzteStufeAb;
        public int letzterRang;

        public static DriverRecord CreateNew(OrdnungDatabase ordnung, int almanLevel)
        {
            var r = new DriverRecord();
            r.klassen.AddRange(ordnung.fuehrerschein.startKlassen);
            r.letzterRang = ordnung.RangIndex(almanLevel);
            return r;
        }

        public int PunkteSumme
        {
            get
            {
                int sum = 0;
                foreach (var p in punkte) sum += p.punkte;
                return sum;
            }
        }

        public bool HatFahrverbot => fahrverbotBis > spielzeit;
        public bool HatKlasse(string klasse) => !entzogen && klassen.Contains(klasse);
    }
}
