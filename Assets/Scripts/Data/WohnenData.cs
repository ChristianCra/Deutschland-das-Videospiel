using System;

namespace Deutschland.Data
{
    /// <summary>
    /// wohnen.json: Welche gekauften Immobilien man bewohnen kann, wie es drinnen aussieht,
    /// welche Möbel es gibt und wie Schlafen funktioniert. Die Immobilien selbst stehen in wirtschaft.json.
    /// </summary>
    [Serializable]
    public class WohnenDatabase
    {
        /// <summary>Ab dieser Uhrzeit darf man richtig schlafen (bis morgens).</summary>
        public float schlafenAb = 20f;
        /// <summary>Bis zu dieser Uhrzeit (morgens) zählt es auch noch als Nacht.</summary>
        public float schlafenBis = 5f;
        /// <summary>Uhrzeit nach dem Aufwachen.</summary>
        public float aufwachStunde = 7f;
        /// <summary>Tagsüber: so viele Stunden dauert das Nickerchen.</summary>
        public float nickerchenStunden = 2f;
        /// <summary>Die Innenräume schweben so hoch über dem Gebäude, damit die Stadt nicht stört.</summary>
        public float innenHoehe = 400f;
        /// <summary>Anteil des Kaufpreises, den man bei Kleinanzeigen für ein Möbelstück bekommt.</summary>
        public float kleinanzeigenAnteil = 0.4f;
        public WohnungData[] wohnungen = new WohnungData[0];
        public GrundrissData[] grundrisse = new GrundrissData[0];
        public MoebelData[] moebel = new MoebelData[0];
        /// <summary>Stufen nach Gemütlichkeit, aufsteigend nach "ab".</summary>
        public GemuetlichkeitStufe[] stufen = new GemuetlichkeitStufe[0];
        public WohnenTexte texte = new WohnenTexte();

        public WohnungData Wohnung(string immobilieId)
        {
            foreach (var w in wohnungen) if (w.immobilie == immobilieId) return w;
            return null;
        }

        public GrundrissData Grundriss(string id)
        {
            foreach (var g in grundrisse) if (g.id == id) return g;
            return null;
        }

        public MoebelData Moebel(string id)
        {
            foreach (var m in moebel) if (m.id == id) return m;
            return null;
        }

        public GemuetlichkeitStufe Stufe(int punkte)
        {
            GemuetlichkeitStufe best = null;
            foreach (var s in stufen) if (punkte >= s.ab) best = s;
            return best;
        }
    }

    /// <summary>Eine bewohnbare Immobilie aus wirtschaft.json.</summary>
    [Serializable]
    public class WohnungData
    {
        /// <summary>ID der Immobilie in wirtschaft.json.</summary>
        public string immobilie;
        public string grundriss;
        public string tapete = "#E8DCC0";
        public string boden = "#A0754A";
        /// <summary>Was man um den Raum herum sieht: "garten" (Rasen) oder "treppenhaus" (grauer Flur).</summary>
        public string umgebung = "treppenhaus";
        /// <summary>Solange man nicht selbst drin wohnt, wohnt hier ein Mieter.</summary>
        public string mieter = "Mieter";
        public string[] mieterSprueche = new string[0];
        /// <summary>Wird beim ersten Betreten gezeigt.</summary>
        public string einzugText;
    }

    /// <summary>Raum mit Stellplätzen für Möbel. Koordinaten relativ zur Raummitte, z positiv = hinten.</summary>
    [Serializable]
    public class GrundrissData
    {
        public string id;
        public float breite = 8f;
        public float tiefe = 6f;
        public float wandHoehe = 2.8f;
        /// <summary>Tiefe des Gartens vor dem Haus (0 = kein Garten, dann Wohnungstür vorne).</summary>
        public float garten;
        /// <summary>Breite des Gartens, falls breiter als das Haus.</summary>
        public float gartenBreite;
        public PlatzData[] plaetze = new PlatzData[0];
    }

    [Serializable]
    public class PlatzData
    {
        public string id;
        /// <summary>Welche Möbel hierhin passen: bett, sitz, tisch, schrank, deko, garten.</summary>
        public string art;
        public float x, z;
        public float rotY;
        /// <summary>Möbel, das hier beim Einzug schon steht (kostenlos, z. B. Isomatte).</summary>
        public string start;
    }

    [Serializable]
    public class MoebelData
    {
        public string id;
        public string name;
        public string art;
        public int preis;
        public int gemuetlichkeit;
        /// <summary>Alman-Level beim allerersten Kauf dieses Möbelstücks.</summary>
        public int alman;
        public string text;
        /// <summary>Platzhalter aus Grundformen, bis es echte Modelle gibt (Resources/Modelle, Eintrag "moebel_&lt;id&gt;" in grafik.json).</summary>
        public MoebelTeil[] teile = new MoebelTeil[0];
    }

    /// <summary>Eine Grundform: "box", "zylinder" oder "kugel". Position ist die Mitte, relativ zum Stellplatz.</summary>
    [Serializable]
    public class MoebelTeil
    {
        public string form = "box";
        public float x, y, z;
        public float sx = 1f, sy = 1f, sz = 1f;
        public string farbe = "#A0754A";
        /// <summary>Leuchtet nachts (Lampen, Fernseher).</summary>
        public bool leuchtet;
    }

    [Serializable]
    public class GemuetlichkeitStufe
    {
        public int ab;
        public string name;
        /// <summary>Buff aus world.json nach einer ganzen Nacht.</summary>
        public string buff;
        public string text;
    }

    [Serializable]
    public class WohnenTexte
    {
        public string einziehen = "Selbst einziehen";
        public string umzug = "Umzug! Deine Möbel stehen jetzt in Kartons im Lager. Beschriftet hat sie natürlich niemand.";
        public string anmeldung = "Nicht vergessen: Innerhalb von 14 Tagen beim Bürgeramt ummelden. Termine gibt es ab März.";
        public string rundfunk = "Der Beitragsservice hat deine neue Adresse übrigens schon. Woher auch immer.";
        public string nickerchen = "Kurzes Nickerchen. Mittagsruhe von 13 bis 15 Uhr wird eingehalten.";
        public string[] traeume = new string[0];
        /// <summary>Sprüche beim Verkauf über Kleinanzeigen.</summary>
        public string[] kleinanzeigen = new string[0];
        public string ordner = "Leitz-Ordner \"Wichtige Unterlagen\"";
    }
}
