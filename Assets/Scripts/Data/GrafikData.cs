using System;
using UnityEngine;

namespace Deutschland.Data
{
    /// <summary>
    /// grafik.json: Tageszeit, Licht, Nachbearbeitung, Straßendeko und Modelle aus Asset-Paketen.
    /// Alles optional: Fehlt die Datei, läuft das Spiel mit den Standardwerten hier.
    /// </summary>
    [Serializable]
    public class GrafikDatabase
    {
        public TageszeitData tageszeit = new TageszeitData();
        public PostFxData nachbearbeitung = new PostFxData();
        public StrassenDekoData strassenDeko = new StrassenDekoData();
        /// <summary>Ersatzmodelle aus Asset-Paketen, die prozedurale Formen ersetzen (siehe Docs/Grafik.md).</summary>
        public ModellData[] modelle = new ModellData[0];
        /// <summary>Verwendete Asset-Pakete, erscheinen in den Credits, wenn aktiv.</summary>
        public AssetPaketData[] pakete = new AssetPaketData[0];
    }

    [Serializable]
    public class TageszeitData
    {
        /// <summary>Echte Sekunden für einen Spieltag (24 Stunden). 0 = Zeit steht.</summary>
        public float tagSekunden = 1440f;
        /// <summary>Uhrzeit beim Spielstart.</summary>
        public float startStunde = 9f;
        /// <summary>Stützpunkte über den Tag, nach Stunde sortiert. Dazwischen wird gemischt.</summary>
        public TageszeitFarbe[] farben = new TageszeitFarbe[0];
        /// <summary>Nebel in der Himmelsfarbe, damit die Sichtweite weich endet.</summary>
        public bool nebel = true;
        public float nebelStart = 350f;
        public float nebelEnde = 1400f;
    }

    [Serializable]
    public class TageszeitFarbe
    {
        public float stunde;
        public string himmel = "#9EBFD9";
        public string sonne = "#FFF2D9";
        public float sonnenStaerke = 1.2f;
        public string umgebungOben = "#B0C4DE";
        public string umgebungHorizont = "#A0A8A8";
        public string umgebungUnten = "#5A5A50";
        /// <summary>0 = Tag, 1 = volle Nacht (Fenster und Laternen leuchten).</summary>
        public float nacht;
    }

    [Serializable]
    public class PostFxData
    {
        public float belichtung = 1f;
        public float kontrast = 1.08f;
        public float saettigung = 1.12f;
        /// <summary>Warmer Ton (positiv) oder kalter Ton (negativ), -1 bis 1.</summary>
        public float waerme = 0.06f;
        public float vignette = 0.28f;
        public float bloomSchwelle = 0.85f;
        public float bloomStaerke = 0.55f;
    }

    [Serializable]
    public class StrassenDekoData
    {
        /// <summary>Abstand der Straßenlaternen in Metern (0 = keine).</summary>
        public float laternenAbstand = 32f;
        /// <summary>Straßentypen mit Laternen.</summary>
        public string[] laternenAn = { "innerorts" };
        /// <summary>Chance auf Bank oder Mülleimer neben einer Laterne.</summary>
        public float moebelChance = 0.35f;
    }

    [Serializable]
    public class ModellData
    {
        /// <summary>
        /// Was ersetzt wird: baum_laub, baum_nadel, laterne, bank, muelleimer, container,
        /// fahrzeug_{id aus world.json}, z. B. fahrzeug_kleinwagen.
        /// </summary>
        public string id;
        /// <summary>Pfad unter Assets/Resources ohne Endung, z. B. "Modelle/Kenney/tree_oak".</summary>
        public string resource;
        /// <summary>Zusätzlicher Faktor nach dem Einpassen in die Spielgröße.</summary>
        public float skala = 1f;
        /// <summary>Drehung um die Hochachse, falls das Modell anders herum schaut.</summary>
        public float drehungY;
        /// <summary>true: auf die Spielgröße einpassen. false: Originalgröße × skala.</summary>
        public bool einpassen = true;
    }

    [Serializable]
    public class AssetPaketData
    {
        public string name;
        public string autor;
        public string lizenz = "CC0";
        public string url;
        public bool aktiv;
    }
}
