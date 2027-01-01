using System;

namespace Deutschland.Data
{
    /// <summary>
    /// wirtschaft.json (Phase 6): Immobilien, Unternehmen, Ausbauten, Monats-Ereignisse,
    /// Steuern und passive Einnahmen. Abgerechnet wird einmal pro Spielmonat.
    /// </summary>
    [Serializable]
    public class WirtschaftDatabase
    {
        /// <summary>Länge eines Spielmonats in Sekunden. 0 = wie ordnung.json (monatSekunden).</summary>
        public float monatSekunden;
        /// <summary>Anteil, den das Finanzamt von positiven Gewinnen nimmt.</summary>
        public float steuersatz = 0.25f;
        /// <summary>Pauschale pro Monat, sobald man irgendetwas besitzt.</summary>
        public int rundfunkbeitrag = 18;
        /// <summary>Beim Verkauf gehen so viel Prozent an den Makler.</summary>
        public float maklerProvision = 0.1f;
        /// <summary>Unternehmen werden für diesen Anteil des Kaufpreises (plus Ausbauten) zurückgekauft.</summary>
        public float unternehmenRueckkauf = 0.6f;
        public Gewerbeamt gewerbeamt = new Gewerbeamt();
        public ImmobilieData[] immobilien = new ImmobilieData[0];
        public UnternehmenData[] unternehmen = new UnternehmenData[0];
        public AusbauData[] ausbauten = new AusbauData[0];
        public WirtschaftsEreignis[] ereignisse = new WirtschaftsEreignis[0];
        /// <summary>So viele Leute passen in ein Unternehmen.</summary>
        public int maxPersonal = 3;
        public PersonalData[] personal = new PersonalData[0];
        /// <summary>Preisstufen von billig nach teuer. Ohne Auswahl gilt die Stufe mit faktor 1.</summary>
        public PreisStufe[] preise = new PreisStufe[0];
        public Dividende[] dividenden = new Dividende[0];
        public Zinsen zinsen = new Zinsen();
        public WirtschaftTexte texte = new WirtschaftTexte();

        public ImmobilieData Immobilie(string id)
        {
            foreach (var i in immobilien) if (i.id == id) return i;
            return null;
        }

        public UnternehmenData Unternehmen(string id)
        {
            foreach (var u in unternehmen) if (u.id == id) return u;
            return null;
        }

        public AusbauData Ausbau(string id)
        {
            foreach (var a in ausbauten) if (a.id == id) return a;
            return null;
        }

        public PersonalData Person(string id)
        {
            foreach (var p in personal) if (p.id == id) return p;
            return null;
        }
    }

    /// <summary>Schalter im Bürgeramt, an dem man den Gewerbeschein kaufen kann.</summary>
    [Serializable]
    public class Gewerbeamt
    {
        public float x, z;
        public int kosten = 300;
        public string itemId = "gewerbeschein";
        public string name = "Gewerbeamt";
    }

    /// <summary>Gemeinsame Felder für alles, was man kaufen kann und als Gebäude in der Welt steht.</summary>
    [Serializable]
    public class BesitzData
    {
        public string id;
        public string name;
        public string district;
        public string beschreibung;
        /// <summary>Mitte des Gebäudes. Das Schild steht davor (Seite zeigt nach schildRichtung Grad, 180 = Süden).</summary>
        public float x, z;
        public float sx = 12f, sy = 8f, sz = 10f;
        public float rotY;
        public float schildRichtung = 180f;
        public string color = "#C0B8A8";
        public int kaufpreis;
        /// <summary>Voraussetzungen: Gegenstand im Inventar, Freischaltung aus einer Quest, Ruf bei einer Fraktion.</summary>
        public string brauchtItem;
        public string brauchtUnlock;
        public string brauchtFraktion;
        public int brauchtRuf;
    }

    [Serializable]
    public class ImmobilieData : BesitzData
    {
        /// <summary>"wohnung", "haus", "gewerbe", "land".</summary>
        public string typ = "wohnung";
        public int miete;
        public int nebenkosten;
        /// <summary>Wertänderung pro Monat als Anteil (0.01 = +1 %).</summary>
        public float wertsteigerung;
        /// <summary>Chance pro Monat, dass die Miete ausfällt (Mietnomaden, Wasserschaden ...).</summary>
        public float ausfallChance = 0.05f;
    }

    [Serializable]
    public class UnternehmenData : BesitzData
    {
        /// <summary>"imbiss", "kiosk", "restaurant", "waschanlage", "taxi", "casino", "handel", "biergarten", "cafe".</summary>
        public string typ;
        public int umsatzMin;
        public int umsatzMax;
        /// <summary>Feste Kosten pro Monat (Personal, Pacht, Strom).</summary>
        public int kosten;
        /// <summary>Fraktion, bei der man pro Monat etwas Ruf bekommt, solange man das Unternehmen besitzt.</summary>
        public string fraktion;
        public int rufProMonat = 1;
        /// <summary>IDs aus ausbauten, die man hier kaufen kann (in dieser Reihenfolge).</summary>
        public string[] ausbauten = new string[0];
    }

    [Serializable]
    public class AusbauData
    {
        public string id;
        public string name;
        public int kosten;
        /// <summary>Umsatz-Aufschlag als Anteil (0.2 = +20 %).</summary>
        public float umsatzBonus;
        /// <summary>Zusätzliche feste Kosten pro Monat.</summary>
        public int kostenProMonat;
        public string text;
    }

    /// <summary>Bewerber. Jeder arbeitet nur in einem Unternehmen. Die id steht im Spielstand.</summary>
    [Serializable]
    public class PersonalData
    {
        public string id, name, text;
        /// <summary>Monatslohn als Anteil am mittleren Umsatz, damit er zum Kiosk wie zum Casino passt.</summary>
        public float lohn;
        /// <summary>Mehr Kundschaft als Anteil (0.1 = +10 %).</summary>
        public float umsatz;
        /// <summary>Service, 0 bis 1 über alle zusammen: Guter Service verzeiht hohe Preise.</summary>
        public float service;
        /// <summary>Chance pro Monat auf eine Krankschreibung. Der Lohn läuft weiter.</summary>
        public float krank;
    }

    [Serializable]
    public class PreisStufe
    {
        public string id, name;
        public float faktor = 1f;
    }

    /// <summary>
    /// Zufälliges Ereignis bei der Monatsabrechnung, pro Unternehmen gewürfelt.
    /// typen leer = trifft jedes Unternehmen. faktor wirkt auf den Umsatz, gebuehr wird abgezogen.
    /// </summary>
    [Serializable]
    public class WirtschaftsEreignis
    {
        public string id;
        public string[] typen = new string[0];
        public float chance;
        public float faktor = 1f;
        public int gebuehr;
        public string text;
    }

    /// <summary>Passive Einnahme, solange ein Gegenstand im Inventar liegt (z. B. Firmenanteile).</summary>
    [Serializable]
    public class Dividende
    {
        public string itemId;
        public int betrag;
        public string text;
    }

    /// <summary>Zinsen auf den Kontostand, sobald eine Freischaltung vorhanden ist (z. B. "passives_einkommen").</summary>
    [Serializable]
    public class Zinsen
    {
        public string brauchtUnlock = "passives_einkommen";
        public float satz = 0.01f;
        public int maximum = 250;
    }

    [Serializable]
    public class WirtschaftTexte
    {
        public string abrechnungTitel = "Monatsabrechnung";
        public string steuer = "Finanzamt";
        public string rundfunk = "Rundfunkbeitrag";
        public string mietausfall = "Mietausfall";
        public string kaufen = "Kaufen";
        public string verkaufen = "Verkaufen";
        public string makler = "Makler";
        public string[] maklerSprueche = new string[0];
    }
}
