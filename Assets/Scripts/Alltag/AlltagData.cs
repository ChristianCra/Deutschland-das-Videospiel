using System;
using System.IO;
using UnityEngine;

namespace Deutschland.Alltag
{
    /// <summary>
    /// alltag.json: deutscher Alltag. Kalender, Wetter, Feste, Mülltrennung und Nachbarn.
    /// Wird getrennt von der GameDatabase geladen, damit die Alltags-Systeme für sich stehen.
    /// </summary>
    [Serializable]
    public class AlltagDatabase
    {
        public KalenderData kalender = new KalenderData();
        public WetterData wetter = new WetterData();
        public FesteData feste = new FesteData();
        public MuellData muell = new MuellData();
        public NachbarnData nachbarn = new NachbarnData();
        /// <summary>Alles, was in der Welt steht: Tonnen, Buden, Grill, Schwarzes Brett ...</summary>
        public AlltagOrt[] orte = new AlltagOrt[0];

        public static string Pfad => Path.Combine(Application.streamingAssetsPath, "Data", "alltag.json");

        public static AlltagDatabase Laden()
        {
            if (!File.Exists(Pfad))
            {
                Debug.LogWarning("[Alltag] alltag.json fehlt, Alltags-Systeme bleiben aus.");
                return new AlltagDatabase();
            }
            try
            {
                return JsonUtility.FromJson<AlltagDatabase>(File.ReadAllText(Pfad)) ?? new AlltagDatabase();
            }
            catch (Exception e)
            {
                Debug.LogError("[Alltag] alltag.json kaputt: " + e.Message);
                return new AlltagDatabase();
            }
        }

        public MuellTonne Tonne(string id)
        {
            foreach (var t in muell.tonnen) if (t.id == id) return t;
            return null;
        }

        public MuellTeil Teil(string id)
        {
            foreach (var t in muell.teile) if (t.id == id) return t;
            return null;
        }

        public WetterArt Wetter(string id)
        {
            foreach (var w in wetter.arten) if (w.id == id) return w;
            return null;
        }
    }

    // ---------- Kalender ----------

    [Serializable]
    public class KalenderData
    {
        /// <summary>Wie viele Spieltage ein Monat dauert. Ein Spieltag dauert so lange wie in grafik.json (Standard 24 Minuten).</summary>
        public int tageProMonat = 2;
        /// <summary>Startmonat einer neuen Partie (1 = Januar).</summary>
        public int startMonat = 5;
        public string[] monate = { "Januar", "Februar", "März", "April", "Mai", "Juni", "Juli", "August", "September", "Oktober", "November", "Dezember" };
        public string[] wochentage = { "Montag", "Dienstag", "Mittwoch", "Donnerstag", "Freitag", "Samstag", "Sonntag" };
        public Jahreszeit[] jahreszeiten = new Jahreszeit[0];
    }

    [Serializable]
    public class Jahreszeit
    {
        public string id;
        public string name;
        /// <summary>Monate 1–12, die zu dieser Jahreszeit gehören.</summary>
        public int[] monate = new int[0];
        public float tempMin = 5f, tempMax = 15f;
        /// <summary>Gewichte für das Wetter: Wetter-ID und Gewicht.</summary>
        public WetterGewicht[] wetter = new WetterGewicht[0];
        /// <summary>Farbe des Bodens und der Bäume wird nicht umgefärbt; das hier färbt nur das Licht leicht ein.</summary>
        public string lichtFarbe = "#FFFFFF";
    }

    [Serializable]
    public class WetterGewicht
    {
        public string id;
        public float gewicht = 1f;
    }

    // ---------- Wetter ----------

    [Serializable]
    public class WetterData
    {
        /// <summary>Wetter wechselt alle n bis m Sekunden.</summary>
        public float wechselMin = 180f, wechselMax = 420f;
        public WetterArt[] arten = new WetterArt[0];
        /// <summary>Glatteis: ab dieser Temperatur und nach Regen oder Schnee.</summary>
        public float glatteisAbGrad = 0f;
        public string[] glatteisMeldungen = new string[0];
    }

    [Serializable]
    public class WetterArt
    {
        public string id;
        public string name;
        /// <summary>Symbol im HUD (Name aus UiStyle.Icon, sonst Text).</summary>
        public string symbol = "";
        /// <summary>regen, schnee oder leer.</summary>
        public string niederschlag = "";
        /// <summary>0–1, wie stark es regnet oder schneit.</summary>
        public float staerke = 0.5f;
        /// <summary>Faktor für das Sonnenlicht (1 = unverändert).</summary>
        public float licht = 1f;
        /// <summary>Faktor für die Sichtweite im Nebel (1 = unverändert).</summary>
        public float sicht = 1f;
        /// <summary>Blitze und Donner.</summary>
        public bool gewitter;
        /// <summary>Verschiebt die Temperatur.</summary>
        public float tempOffset;
        /// <summary>Feste im Freien fallen aus.</summary>
        public bool festeFallenAus;
        public string[] meldungen = new string[0];
    }

    // ---------- Feste ----------

    [Serializable]
    public class FesteData
    {
        public FestData[] feste = new FestData[0];
        public GrillData grill = new GrillData();
    }

    /// <summary>Ein Fest mit Buden, nur in bestimmten Monaten und zu bestimmten Uhrzeiten offen.</summary>
    [Serializable]
    public class FestData
    {
        public string id;
        public string name;
        public int[] monate = new int[0];
        public float vonUhr = 10f, bisUhr = 22f;
        /// <summary>Text, wenn das Fest aufmacht.</summary>
        public string eroeffnung;
        public BudenAngebot[] angebote = new BudenAngebot[0];
    }

    [Serializable]
    public class BudenAngebot
    {
        /// <summary>Gehört zu diesem Ort (AlltagOrt.id).</summary>
        public string ort;
        public string name;
        public int preis;
        public string buff;
        public int alman;
        public int ruf;
        public string text;
    }

    [Serializable]
    public class GrillData
    {
        /// <summary>Sekunden, bis die Wurst gewendet werden muss.</summary>
        public float garzeit = 6f;
        /// <summary>So lange ist das Fenster zum Wenden offen.</summary>
        public float fenster = 2.5f;
        public int preis = 4;
        public string buff = "bratwurst";
        public string[] gut = new string[0];
        public string[] verkohlt = new string[0];
    }

    // ---------- Mülltrennung ----------

    [Serializable]
    public class MuellData
    {
        public MuellTonne[] tonnen = new MuellTonne[0];
        public MuellTeil[] teile = new MuellTeil[0];
        /// <summary>Wie viele Teile man gleichzeitig tragen kann.</summary>
        public int tragenMax = 5;
        /// <summary>Müll liegt in der Nähe herum: höchstens so viele, im Umkreis.</summary>
        public int maxImUmkreis = 4;
        public float spawnRadius = 45f;
        public float spawnAlle = 25f;
        public int richtigAlman = 1;
        /// <summary>Chance, dass ein Nachbar falsches Trennen sieht.</summary>
        public float gesehenChance = 0.6f;
        public int falschBussgeld = 35;
        public int falschAlman = -2;
        public string[] richtigSprueche = new string[0];
        public string[] falschSprueche = new string[0];
    }

    [Serializable]
    public class MuellTonne
    {
        public string id;
        public string name;
        public string farbe = "#808080";
        /// <summary>Uhrzeiten, in denen Einwerfen Lärm ist (Altglas). Leer = immer leise.</summary>
        public bool laut;
    }

    [Serializable]
    public class MuellTeil
    {
        public string id;
        public string name;
        /// <summary>Richtige Tonne.</summary>
        public string tonne;
        public string farbe = "#C8C0B0";
        public float chance = 1f;
        /// <summary>Wird nach dem Einwerfen gezeigt, egal ob richtig oder falsch.</summary>
        public string erklaerung;
    }

    // ---------- Nachbarn ----------

    [Serializable]
    public class NachbarnData
    {
        public Ruhezeit[] ruhezeiten = new Ruhezeit[0];
        /// <summary>Chance auf eine Beschwerde bei Lärm in der Ruhezeit (pro Vorfall).</summary>
        public float beschwerdeChance = 0.7f;
        /// <summary>Bezirke ohne Nachbarn (z. B. Industriehafen).</summary>
        public string[] ohneNachbarn = new string[0];
        public Eskalation[] eskalation = new Eskalation[0];
        public NachbarFigur[] nachbarn = new NachbarFigur[0];
        public ZettelVorlage[] zettel = new ZettelVorlage[0];
        public int kuchenPreis = 15;
        public int kuchenAbbau = 2;
        public int rasenAlman = 2;
        /// <summary>Wie lange ein frisch gemähter Rasen hält (Sekunden).</summary>
        public float rasenWaechst = 600f;
    }

    [Serializable]
    public class Ruhezeit
    {
        public string name;
        /// <summary>Wochentage 0–6 (0 = Montag). Leer = jeden Tag.</summary>
        public int[] tage = new int[0];
        public float von, bis;
    }

    [Serializable]
    public class Eskalation
    {
        public int abBeschwerden;
        public string titel;
        public string text;
        public int bussgeld;
        public int alman;
    }

    [Serializable]
    public class NachbarFigur
    {
        public string name;
        public string unterschrift;
    }

    [Serializable]
    public class ZettelVorlage
    {
        /// <summary>Grund: hupe, rasen, altglas, grill, muell, dackel, kegeln ...</summary>
        public string grund;
        public string text;
    }

    // ---------- Orte ----------

    /// <summary>
    /// Ein Objekt in der Welt. kind sagt, welches System es übernimmt:
    /// tonne (param = Tonnen-ID), bude (param = Fest-ID), grill, brett, rasen, deko.
    /// Positionen liegen 6–7 m neben Straßen: dort baut der Stadtgenerator keine Häuser.
    /// </summary>
    [Serializable]
    public class AlltagOrt
    {
        public string id;
        public string kind = "deko";
        public string param;
        public string label;
        public float x, z, rotY;
        public float sx = 1f, sy = 1f, sz = 1f;
        public string shape = "cube";
        public string farbe = "#B0A890";
    }
}
