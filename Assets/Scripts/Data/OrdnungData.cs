using System;

// Datenklassen für Assets/StreamingAssets/Data/ordnung.json (Phase 3: Flensburg, Bußgeld, Alman-Level, Führerschein, TÖV).
// Spielzeit: ein "Monat" dauert monatSekunden echte Sekunden (Standard 600 = 10 Minuten).
namespace Deutschland.Data
{
    [Serializable]
    public class OrdnungDatabase
    {
        public float monatSekunden = 600f;
        public float tempoToleranz = 3f;
        public PunkteRegeln punkte = new PunkteRegeln();
        public KatalogEintrag[] katalog = new KatalogEintrag[0];
        public TempoStufe[] tempoInnerorts = new TempoStufe[0];
        public TempoStufe[] tempoAusserorts = new TempoStufe[0];
        public MahnRegeln mahnung = new MahnRegeln();
        public FuehrerscheinRegeln fuehrerschein = new FuehrerscheinRegeln();
        public FahrschuleData fahrschule = new FahrschuleData();
        public QuizFrage[] theorie = new QuizFrage[0];
        public QuizFrage[] mpu = new QuizFrage[0];
        public AlmanRang[] almanRaenge = new AlmanRang[0];
        public ToevRegeln toev = new ToevRegeln();
        public FahndungsRegeln fahndung = new FahndungsRegeln();
        public OrdnungTexte texte = new OrdnungTexte();

        public KatalogEintrag Eintrag(string id)
        {
            foreach (var e in katalog)
                if (e.id == id) return e;
            return null;
        }

        /// <summary>Tempostufe für eine Überschreitung (nach Toleranzabzug), null = kein Verstoß.</summary>
        public TempoStufe Tempo(float ueberKmh, bool innerorts)
        {
            TempoStufe hit = null;
            foreach (var t in innerorts ? tempoInnerorts : tempoAusserorts)
                if (ueberKmh >= t.ueber) hit = t;
            return hit;
        }

        public string Rang(int almanLevel)
        {
            string titel = "";
            foreach (var r in almanRaenge)
                if (almanLevel >= r.ab) titel = r.titel;
            return titel;
        }

        public int RangIndex(int almanLevel)
        {
            int index = 0;
            for (int i = 0; i < almanRaenge.Length; i++)
                if (almanLevel >= almanRaenge[i].ab) index = i;
            return index;
        }

        public FuehrerscheinKlasse Klasse(string id)
        {
            foreach (var k in fuehrerschein.klassen)
                if (k.id == id) return k;
            return null;
        }
    }

    [Serializable]
    public class PunkteRegeln
    {
        public int entzugAb = 8;
        public PunkteStufe[] stufen = new PunkteStufe[0];
        public TilgungsRegel[] tilgung = new TilgungsRegel[0];
        public SeminarRegeln seminar = new SeminarRegeln();

        public PunkteStufe Stufe(int punkte)
        {
            PunkteStufe hit = null;
            foreach (var s in stufen)
                if (punkte >= s.ab) hit = s;
            return hit;
        }

        /// <summary>Tilgungsfrist in Sekunden für einen Verstoß mit so vielen Punkten.</summary>
        public float Tilgung(int punkte)
        {
            float sekunden = 1800f;
            foreach (var t in tilgung)
                if (punkte >= t.punkte) sekunden = t.sekunden;
            return sekunden;
        }
    }

    /// <summary>Stufen des Fahreignungs-Bewertungssystems: Vormerkung, Ermahnung, Verwarnung, Entzug.</summary>
    [Serializable]
    public class PunkteStufe
    {
        public int ab;
        public string name;
        /// <summary>Brief vom Kraftfahrt-Bundesamt beim Erreichen der Stufe, leer = kein Brief.</summary>
        public string brief;
    }

    [Serializable]
    public class TilgungsRegel
    {
        public int punkte;
        public float sekunden;
        public string anzeige;
    }

    [Serializable]
    public class SeminarRegeln
    {
        public int kosten = 400;
        public int abzug = 1;
        public int maxPunkte = 5;
        public float sperreSekunden = 3000f;
    }

    /// <summary>Eintrag im Bußgeldkatalog. fahrverbotMonate in Spielmonaten.</summary>
    [Serializable]
    public class KatalogEintrag
    {
        public string id;
        public string name;
        public int euro;
        public int punkte;
        public int fahrverbotMonate;
        public int almanMalus;
    }

    [Serializable]
    public class TempoStufe
    {
        public int ueber;
        public int euro;
        public int punkte;
        public int fahrverbotMonate;
    }

    [Serializable]
    public class MahnRegeln
    {
        public float fristSekunden = 300f;
        public int gebuehr = 25;
        public int almanMalus = 2;
        public int pfaendungAbMahnungen = 3;
        public int puenktlichBonus = 1;
    }

    [Serializable]
    public class FuehrerscheinRegeln
    {
        public string[] startKlassen = { "B" };
        public FuehrerscheinKlasse[] klassen = new FuehrerscheinKlasse[0];
        public int theorieFragen = 5;
        public int theorieMaxFehler = 1;
        public float sperrfristSekunden = 1200f;
        public int mpuKosten = 800;
        public int mpuFragen = 4;
        public int mpuMaxFehler = 1;
        public float ohneFahrerlaubnisSperreSekunden = 600f;
        public int almanPruefungBonus = 5;
        public float almanVorbildlichSekunden = 300f;
    }

    /// <summary>Führerscheinklasse. route: Straßenknoten der Prüfungsfahrt in Reihenfolge.</summary>
    [Serializable]
    public class FuehrerscheinKlasse
    {
        public string id;
        public string name;
        public int kosten;
        public string[] route = new string[0];
        public float zeitlimitSekunden = 180f;
    }

    [Serializable]
    public class FahrschuleData
    {
        public string name = "Fahrschule";
        public float x, z, rotY;
        public string pruefer = "Prüfer";
        /// <summary>Hier steht der Fahrschulwagen zur Prüfungsfahrt bereit.</summary>
        public string startNode;
        /// <summary>Ab diesem Alman-Level drückt die Polizei bei Mängeln ein Auge zu.</summary>
        public int almanKulanzAb = 50;
    }

    [Serializable]
    public class QuizFrage
    {
        public string frage;
        public string[] antworten = new string[0];
        public int richtig;
    }

    [Serializable]
    public class AlmanRang
    {
        public int ab;
        public string titel;
    }

    [Serializable]
    public class ToevRegeln
    {
        public string name = "TÖV";
        public float x, z, rotY;
        public int kosten = 140;
        public int intervallMonate = 24;
        public int startRestMonate = 2;
        public float mindestZustand = 50f;
        public float reparaturZiel = 60f;
        public int reparaturProProzent = 15;
        public ToevUeberzogen[] ueberzogen = new ToevUeberzogen[0];
        public string pruefer = "Prüfer";
        public string[] maengel = new string[0];
        public string[] bestanden = new string[0];

        /// <summary>Katalog-ID für so viele Monate Überziehung, null = noch keine Strafe.</summary>
        public string Verstoss(float monateUeberzogen)
        {
            string id = null;
            foreach (var u in ueberzogen)
                if (monateUeberzogen >= u.abMonate) id = u.violationId;
            return id;
        }
    }

    [Serializable]
    public class ToevUeberzogen
    {
        public int abMonate;
        public string violationId;
    }

    /// <summary>Polizeiverfolgung: was sie auslöst, wer kommt und wie man sie wieder loswird.</summary>
    [Serializable]
    public class FahndungsRegeln
    {
        public FahndungsAusloeser[] ausloeser = new FahndungsAusloeser[0];
        /// <summary>Nach so vielen Sekunden ohne Fahndung ist eine ganze Stufe Verdacht vergessen.</summary>
        public float vergessenSekunden = 120f;
        /// <summary>So lange muss ein Verfolger neben einem stehen, bis man gefasst ist.</summary>
        public float festhaltenSekunden = 1.5f;
        public FahndungsStufe[] stufen = new FahndungsStufe[0];
        /// <summary>Zollstock vom Fahrrad aus, Sprachdatei fahndung_zuruf_1 usw.</summary>
        public string[] zurufe = new string[0];
        /// <summary>Zollstock beim Aufschreiben, Sprachdatei fahndung_gefasst_1 usw.</summary>
        public string[] gefasstZollstock = new string[0];
        public string[] gefasstStreife = new string[0];
        public string[] abgehaengt = new string[0];
        public string fahrschule;
        public string rempler;

        /// <summary>Wie viele Stufen ein Verstoß bringt (0.5 = erst beim zweiten Mal).</summary>
        public float Stufen(string violationId, int euro)
        {
            foreach (var a in ausloeser)
                if (a.id == violationId && euro >= a.abEuro) return a.stufen;
            return 0f;
        }
    }

    [Serializable]
    public class FahndungsAusloeser
    {
        public string id;
        public int abEuro;
        public float stufen = 1f;
    }

    [Serializable]
    public class FahndungsStufe
    {
        public string name;
        /// <summary>Eintrag im Bußgeldkatalog, wenn man auf dieser Stufe gefasst wird.</summary>
        public string violationId;
        /// <summary>Anzahl Streifenwagen.</summary>
        public int streifen;
        /// <summary>So lange muss man außer Sicht bleiben.</summary>
        public float suchSekunden = 15f;
        /// <summary>Höchsttempo der Streifenwagen.</summary>
        public float maxKmh = 100f;
        public string start;
    }

    [Serializable]
    public class OrdnungTexte
    {
        public string ohneFahrerlaubnisBlitzer;
        public string ohneFahrerlaubnisKontrolle;
        public string einsteigenOhne;
        public string kulanz;
        public string vorbildlich;
        public string puenktlich;
        public string mahnung;
        public string pfaendung;
        public string toevUeberzogen;
    }
}
