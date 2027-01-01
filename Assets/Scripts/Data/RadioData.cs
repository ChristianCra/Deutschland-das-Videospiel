using System;

namespace Deutschland.Data
{
    /// <summary>Sendungen im Autoradio (radio.json).</summary>
    [Serializable]
    public class RadioDatabase
    {
        public string sender = "Radio";
        /// <summary>So lange läuft nur Musik, bevor der nächste Beitrag kommt.</summary>
        public float musikSekunden = 40f;
        public RadioSendung[] sendungen = new RadioSendung[0];
    }

    [Serializable]
    public class RadioSendung
    {
        public RadioZeile[] zeilen = new RadioZeile[0];
    }

    [Serializable]
    public class RadioZeile
    {
        public string figur;
        /// <summary>Aufnahme: Stimmen/&lt;figur&gt;/radio_&lt;nr&gt;.mp3.</summary>
        public int nr;
        /// <summary>Stattdessen Stimmen/&lt;datei&gt;.mp3. Fehlt diese Aufnahme, entfällt die ganze Sendung.</summary>
        public string datei;
        /// <summary>Ein Lied: Lautstärke der Musik, Titel nur kurz eingeblendet.</summary>
        public bool lied;
        public string text;
    }
}
