using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deutschland.Data
{
    /// <summary>
    /// stadt.json: was eine deutsche Stadt zum Leben braucht.
    /// Autowerkstätten, Busnetz mit Haltestellen, Läden mit Theke (Bäckerei, Apotheke, Polizei ...) und Pfandflaschen.
    /// Die Gebäude dazu stehen als Wahrzeichen in map.json, hier steht nur, was man dort tun kann.
    /// </summary>
    [Serializable]
    public class StadtDatabase
    {
        public WerkstattData[] werkstaetten = new WerkstattData[0];
        public BusEinstellungen bus = new BusEinstellungen();
        public BusLinie[] buslinien = new BusLinie[0];
        public HaltestelleData[] haltestellen = new HaltestelleData[0];
        public LadenData[] laeden = new LadenData[0];
        public PfandEinstellungen pfand = new PfandEinstellungen();
        public ZwergeEinstellungen zwerge = new ZwergeEinstellungen();
        public RennStrecke[] rennen = new RennStrecke[0];
        public TuningEinstellungen tuning = new TuningEinstellungen();

        public HaltestelleData Haltestelle(string id)
        {
            foreach (var h in haltestellen)
                if (h.id == id) return h;
            return null;
        }

        /// <summary>Alle Linien, die an dieser Haltestelle halten.</summary>
        public List<BusLinie> LinienAn(string haltestelleId)
        {
            var list = new List<BusLinie>();
            foreach (var l in buslinien)
                if (Array.IndexOf(l.haltestellen, haltestelleId) >= 0) list.Add(l);
            return list;
        }

        /// <summary>Haltestellen, die man von hier ohne Umsteigen erreicht, in Linienreihenfolge.</summary>
        public List<HaltestelleData> Ziele(string vonId)
        {
            var seen = new HashSet<string> { vonId };
            var list = new List<HaltestelleData>();
            foreach (var l in LinienAn(vonId))
                foreach (var id in l.haltestellen)
                {
                    if (!seen.Add(id)) continue;
                    var h = Haltestelle(id);
                    if (h != null) list.Add(h);
                }
            return list;
        }

        /// <summary>Grundflächen, damit dort keine generierten Häuser stehen.</summary>
        public List<Rect> Footprints()
        {
            var list = new List<Rect>();
            void Add(float x, float z, float r) => list.Add(new Rect(x - r, z - r, r * 2f, r * 2f));
            foreach (var w in werkstaetten)
            {
                // Hof vorne, Halle dahinter: Mitte etwas nach hinten schieben, dafür großzügiger Radius.
                var back = Quaternion.Euler(0f, w.rotY, 0f) * Vector3.forward * 6f;
                Add(w.x + back.x, w.z + back.z, 16f);
            }
            foreach (var h in haltestellen) Add(h.x, h.z, 5f);
            foreach (var l in laeden) Add(l.x, l.z, Mathf.Max(l.sx, l.sz) * 0.75f + 2f);
            if (pfand != null)
                foreach (var p in pfand.positionen) Add(p.x, p.z, 1f);
            return list;
        }
    }

    /// <summary>
    /// Freie Werkstatt. Mit dem eigenen Auto auf den Hof, anhalten, [T].
    /// Mit Rechnung: voll repariert, Alman +1. Ohne Rechnung: billiger, nicht ganz fertig, Alman −1.
    /// </summary>
    [Serializable]
    public class WerkstattData
    {
        public string id;
        public string name;
        public string meister;
        public float x, z, rotY;
        /// <summary>Euro pro Prozentpunkt Zustand.</summary>
        public float preisProProzent = 12f;
        /// <summary>Rabatt ohne Rechnung (0–1).</summary>
        public float ohneRechnungRabatt = 0.35f;
        /// <summary>So weit wird ohne Rechnung repariert (Prozent).</summary>
        public float ohneRechnungZiel = 90f;
        /// <summary>"Nur das Nötigste": so weit wird repariert (Prozent).</summary>
        public float notduerftigZiel = 60f;
        /// <summary>Inspektion, wenn nichts kaputt ist.</summary>
        public int inspektionPreis = 89;
        public string[] begruessung = new string[0];
        public string[] fertig = new string[0];
        public string[] ohneRechnung = new string[0];
        public string[] nichtsKaputt = new string[0];
    }

    [Serializable]
    public class BusEinstellungen
    {
        public int einzelfahrt = 3;
        public int deutschlandticketPreis = 58;
        /// <summary>Gegenstand, mit dem man umsonst fährt.</summary>
        public string ticketItemId = "deutschlandticket";
        /// <summary>Wartezeit an der Haltestelle in Sekunden (Spielzeit).</summary>
        public float warteMin = 3f;
        public float warteMax = 6f;
        public float verspaetungChance = 0.35f;
        public float verspaetungSekunden = 4f;
        public float ausfallChance = 0.08f;
        public float ausfallSekunden = 7f;
        public float kontrolleChance = 0.3f;
        /// <summary>Erhöhtes Beförderungsentgelt, landet bei den offenen Bußgeldern.</summary>
        public int schwarzfahrStrafe = 60;
        /// <summary>Wer sich beim Warten weiter entfernt, verpasst den Bus.</summary>
        public float abbruchRadius = 14f;
        public string automat = "Fahrkartenautomat";
        public string fahrer = "Busfahrer";
        public string kontrolleur = "Kontrolleur";
        public string[] automatSprueche = new string[0];
        public string[] ansagen = new string[0];
        public string[] verspaetungen = new string[0];
        public string[] ausfaelle = new string[0];
        public string[] einfahrt = new string[0];
        public string[] ankunft = new string[0];
        public string[] kontrolle = new string[0];
        public string[] kontrolleOk = new string[0];
        public string[] schwarzErwischt = new string[0];
        public string[] schwarzDurch = new string[0];
        public string[] verpasst = new string[0];
    }

    [Serializable]
    public class BusLinie
    {
        public string id;
        public string name;
        public string farbe = "#C23B3B";
        /// <summary>IDs aus haltestellen, in Fahrtrichtung.</summary>
        public string[] haltestellen = new string[0];
    }

    /// <summary>Haltestelle am Straßenrand. rotY: lokales +Z zeigt von der Straße weg.</summary>
    [Serializable]
    public class HaltestelleData
    {
        public string id;
        public string name;
        public float x, z, rotY;
    }

    /// <summary>Theke mit Angeboten. Mit [E] ansprechen.</summary>
    [Serializable]
    public class LadenData
    {
        public string id;
        public string name;
        public string verkaeufer;
        public string label;
        public float x, z, rotY;
        public string shape = "cube";
        public string color = "#C8B070";
        public float sx = 2.6f, sy = 1.1f, sz = 0.9f;
        public string[] begruessung = new string[0];
        public LadenAngebot[] angebote = new LadenAngebot[0];
    }

    /// <summary>
    /// Ein Angebot an der Theke. Alles optional außer name:
    /// itemId kommt ins Inventar, buffId gibt einen Tempo-Buff, alman/ruf ändern die Werte.
    /// aktion: "pfand_abgeben", "bussgelder_zahlen" oder "auto_verkaufen" (Ankauf: Listenpreis × faktor × Zustand).
    /// nurEinmal: nur solange man itemId noch nicht hat.
    /// </summary>
    [Serializable]
    public class LadenAngebot
    {
        public string name;
        public int preis;
        public string itemId;
        public string buffId;
        public int alman;
        public int ruf;
        public string aktion;
        public bool nurEinmal;
        public string questId;
        public string text;
        /// <summary>Nur für "auto_verkaufen": Anteil vom Listenpreis, den der Händler bei 100 % Zustand zahlt.</summary>
        public float faktor = 0.5f;
    }

    [Serializable]
    public class PfandEinstellungen
    {
        public string itemId = "pfandflasche";
        public int centProFlasche = 25;
        /// <summary>Chance, dass der Automat eine Flasche ablehnt.</summary>
        public float ablehnChance = 0.1f;
        /// <summary>Nach so vielen Sekunden liegt wieder eine Flasche da.</summary>
        public float respawnSekunden = 300f;
        public MapPoint[] positionen = new MapPoint[0];
        public string[] ablehnSprueche = new string[0];
    }

    /// <summary>Versteckte Gartenzwerge zum Sammeln. Jeder zählt pro Spielstand einmal.</summary>
    [Serializable]
    public class ZwergeEinstellungen
    {
        /// <summary>Euro pro gefundenem Zwerg.</summary>
        public int belohnung = 50;
        public string[] sprueche = new string[0];
        public ZwergMeilenstein[] meilensteine = new ZwergMeilenstein[0];
        public ZwergOrt[] orte = new ZwergOrt[0];
    }

    [Serializable]
    public class ZwergMeilenstein
    {
        public int anzahl;
        public int geld;
        public string titel;
        public string text;
    }

    /// <summary>Versteck. Die id steht im Spielstand, also nicht umbenennen. rotY: Blickrichtung, 180 = Norden.</summary>
    [Serializable]
    public class ZwergOrt
    {
        public string id;
        public float x, y, z, rotY;
    }

    /// <summary>
    /// Rennen (mit gegner) oder Zeitfahren (ohne). Die id steht im Spielstand, also nicht umbenennen.
    /// Die Starttafel steht bei x, z, gefahren wird vom ersten bis zum letzten Punkt.
    /// </summary>
    [Serializable]
    public class RennStrecke
    {
        public string id, name, sprecher, text;
        public float x, z, rotY;
        /// <summary>Geliehenes Fahrzeug (world.json). Leer = mit dem eigenen Auto.</summary>
        public string fahrzeug;
        /// <summary>Höchsttempo des geliehenen Fahrzeugs, 0 = wie in world.json.</summary>
        public float fahrzeugKmh;
        /// <summary>false: Die Polizei weiß von nichts und fährt entsprechend mit.</summary>
        public bool genehmigt = true;
        /// <summary>Für Gold. Silber bringt die Hälfte, Bronze ein Drittel.</summary>
        public int preisgeld;
        /// <summary>Zeiten in Sekunden, nur ohne Gegner.</summary>
        public float gold, silber, bronze;
        /// <summary>So nah (Meter) muss man an einen Kontrollpunkt heran.</summary>
        public float radius = 12f;
        public RennGegner[] gegner = new RennGegner[0];
        public RennPunkt[] punkte = new RennPunkt[0];
    }

    [Serializable]
    public class RennGegner
    {
        public string name, fahrzeug;
        /// <summary>Höchsttempo, 0 = wie in world.json.</summary>
        public float kmh;
    }

    [Serializable]
    public class RennPunkt
    {
        public float x, z;
    }

    /// <summary>Lack und Umbauten in allen Werkstätten.</summary>
    [Serializable]
    public class TuningEinstellungen
    {
        public int lackPreis = 600;
        public TuningFarbe[] farben = new TuningFarbe[0];
        public TuningTeil[] teile = new TuningTeil[0];
    }

    [Serializable]
    public class TuningFarbe
    {
        public string name, hex;
    }

    /// <summary>
    /// Umbau mit einer Stufe pro Preis. Wirkung je id: motor, bremsen und reifen in Vehicle, spoiler und neon in Anbauteile.
    /// Die id steht im Spielstand, also nicht umbenennen.
    /// </summary>
    [Serializable]
    public class TuningTeil
    {
        public string id, name, wirkung;
        public int[] preise = new int[0];
        public string[] sprueche = new string[0];
    }

    /// <summary>Event-IDs, die die Stadt an das Quest-System meldet (Ziel-Typ "interact").</summary>
    public static class StadtEvents
    {
        /// <summary>"bus:" + Haltestellen-ID, beim Aussteigen.</summary>
        public const string BusAnkunft = "bus:";
        /// <summary>"werkstatt:" + Werkstatt-ID, nach jeder Reparatur.</summary>
        public const string Werkstatt = "werkstatt:";
        /// <summary>"laden:" + Laden-ID, nach jedem Kauf.</summary>
        public const string Laden = "laden:";
        /// <summary>Eigenes Auto beim Händler verkauft.</summary>
        public const string AutoVerkauft = "auto_verkauft";
        /// <summary>Pfand abgegeben.</summary>
        public const string Pfand = "pfand_abgegeben";
    }
}
