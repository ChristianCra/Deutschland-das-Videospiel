using System.Collections.Generic;
using UnityEngine;

namespace Deutschland.Vehicles.Modell
{
    /// <summary>
    /// Fertig gebackenes Fahrzeugmodell. Wird pro Fahrzeugtyp und Lackfarbe einmal gebaut
    /// und dann für jedes Auto nur noch als Renderer aufgestellt.
    /// </summary>
    public class AutoModell
    {
        public Mesh karosserie;
        public Material[] materialien;
        public Mesh kontur;

        public readonly List<Leuchtgruppe> gruppen = new List<Leuchtgruppe>();
        public readonly List<RadPlatz> raeder = new List<RadPlatz>();
        public readonly List<Schrift> schriften = new List<Schrift>();

        /// <summary>Teile mit Lichtfunktion: eigenes Mesh, damit das Material pro Auto umschalten kann.</summary>
        public class Leuchtgruppe
        {
            public LichtArt art;
            public Mesh mesh;
            public Material aus;
            public Material an;
        }

        public enum LichtArt { Bremslicht, BlinkerLinks, BlinkerRechts, BlaulichtA, BlaulichtB, Rundumleuchte, Dauerlicht }

        public class Rad
        {
            public float radius;
            public Mesh mesh;
            public Material[] materialien;
            public Mesh kontur;
        }

        public class RadPlatz
        {
            public Rad rad;
            /// <summary>Mitte des Rads im Fahrzeug.</summary>
            public Vector3 position;
            public bool links;
            public bool lenkt;
        }

        public enum SchriftArt { Fest, Kennzeichen, Aufkleber }

        /// <summary>Text auf dem Auto. Wird beim Aufstellen in das Feld maxBreite × maxHoehe eingepasst.</summary>
        public class Schrift
        {
            public SchriftArt art;
            public string text;
            public Vector3 position;
            /// <summary>Blickrichtung des Lesers auf den Text (zeigt in das Auto hinein).</summary>
            public Quaternion drehung;
            public float maxBreite;
            public float maxHoehe;
            public Color farbe = Color.black;
            /// <summary>Handschrift-Comicfont aus Resources/Grafik/Schrift statt der Standardschrift.</summary>
            public bool comic;
        }
    }
}
