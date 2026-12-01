using System.Collections.Generic;
using UnityEngine;

namespace Deutschland.Vehicles.Modell
{
    /// <summary>
    /// Macht das gebaute Modell lebendig: Räder drehen und lenken, Bremslicht, Blinker beim Abbiegen,
    /// Blaulicht im Einsatz, Rundumleuchte am Traktor. Passt außerdem Kennzeichen und Aufkleber in ihre Felder ein.
    /// </summary>
    public class AutoLeben : MonoBehaviour
    {
        public class RadInstanz
        {
            public Transform lenkung;
            public Transform drehung;
            public float radius;
            public bool lenkt;
            public float winkel;
        }

        public class LichtInstanz
        {
            public AutoModell.LichtArt art;
            public Renderer renderer;
            public Material aus;
            public Material an;
            public bool istAn;

            public void Setze(bool wert)
            {
                if (wert == istAn || renderer == null) return;
                istAn = wert;
                renderer.sharedMaterial = wert ? an : aus;
            }
        }

        public class SchriftInstanz
        {
            public TextMesh text;
            public Renderer renderer;
            public float maxBreite;
            public float maxHoehe;
            public bool eingepasst;
            public int versuche;
        }

        /// <summary>Polizei: Blaulicht an. Setzt der Verkehr zufällig, später die Fahndung.</summary>
        public bool Einsatz;

        public readonly List<RadInstanz> Raeder = new List<RadInstanz>();
        public readonly List<LichtInstanz> Lichter = new List<LichtInstanz>();
        public readonly List<SchriftInstanz> Schriften = new List<SchriftInstanz>();
        public Renderer Karosserie;

        Vehicle _vehicle;
        float _drehWinkel;
        float _lenkWinkel;
        float _blinkPhase;

        const float MaxLenkWinkel = 28f;

        void Start()
        {
            _vehicle = GetComponent<Vehicle>();
            _blinkPhase = Random.value * 10f;
        }

        void LateUpdate()
        {
            EinpassenFallsNoetig();
            if (_vehicle == null) _vehicle = GetComponent<Vehicle>();
            if (_vehicle == null) return;

            float dt = Time.deltaTime;
            float speed = _vehicle.SpeedMs;
            _blinkPhase += dt;

            // Lichter auch dann schalten, wenn das Auto gerade nicht im Bild ist (sonst springt es beim Hinsehen).
            bool bremst = _vehicle.Brake > 0.05f || _vehicle.Handbrake;
            float lenk = _vehicle.Steer;
            bool blinkTakt = Mathf.Repeat(_blinkPhase * 1.6f, 1f) < 0.5f;
            bool blinkRechts = lenk > 0.35f && Mathf.Abs(speed) > 0.5f && blinkTakt;
            bool blinkLinks = lenk < -0.35f && Mathf.Abs(speed) > 0.5f && blinkTakt;
            bool blauA = Einsatz && Mathf.Repeat(_blinkPhase * 3f, 1f) < 0.5f;
            bool blauB = Einsatz && !blauA;
            bool rundum = Mathf.Abs(speed) > 0.3f && Mathf.Repeat(_blinkPhase * 2.2f, 1f) < 0.35f;

            foreach (var l in Lichter)
            {
                switch (l.art)
                {
                    case AutoModell.LichtArt.Bremslicht: l.Setze(bremst); break;
                    case AutoModell.LichtArt.BlinkerLinks: l.Setze(blinkLinks); break;
                    case AutoModell.LichtArt.BlinkerRechts: l.Setze(blinkRechts); break;
                    case AutoModell.LichtArt.BlaulichtA: l.Setze(blauA); break;
                    case AutoModell.LichtArt.BlaulichtB: l.Setze(blauB); break;
                    case AutoModell.LichtArt.Rundumleuchte: l.Setze(rundum); break;
                    case AutoModell.LichtArt.Dauerlicht: l.Setze(true); break;
                }
            }

            if (Karosserie != null && !Karosserie.isVisible) return;

            // Räder: drehen nach Strecke, Vorderräder schlagen mit der Lenkung ein.
            _lenkWinkel = Mathf.MoveTowards(_lenkWinkel, lenk * MaxLenkWinkel, 140f * dt);
            foreach (var r in Raeder)
            {
                if (r.drehung != null)
                {
                    r.winkel = Mathf.Repeat(r.winkel + speed / Mathf.Max(0.1f, r.radius) * Mathf.Rad2Deg * dt, 360f);
                    r.drehung.localRotation = Quaternion.Euler(r.winkel, 0f, 0f);
                }
                if (r.lenkt && r.lenkung != null) r.lenkung.localRotation = Quaternion.Euler(0f, _lenkWinkel, 0f);
            }
        }

        /// <summary>TextMesh kennt seine Größe erst nach dem Erzeugen. Dann auf das Feld skalieren.</summary>
        void EinpassenFallsNoetig()
        {
            for (int i = 0; i < Schriften.Count; i++)
            {
                var s = Schriften[i];
                if (s.eingepasst || s.text == null) continue;
                var b = s.renderer.localBounds.size;
                // localBounds sind ohne die eigene Skalierung.
                float breite = b.x;
                float hoehe = b.y;
                if (b.x < 1e-5f || b.y < 1e-5f)
                {
                    // Notlösung: Weltgrenzen. Schriften stehen immer längs oder quer zum Auto.
                    if (++s.versuche < 5) continue;
                    var w = s.renderer.bounds.size;
                    breite = Mathf.Max(w.x, w.z) / Mathf.Max(1e-5f, s.text.transform.lossyScale.x);
                    hoehe = w.y / Mathf.Max(1e-5f, s.text.transform.lossyScale.y);
                    if (breite < 1e-5f || hoehe < 1e-5f) { s.eingepasst = true; continue; }
                }
                float k = Mathf.Min(s.maxBreite / breite, s.maxHoehe / hoehe);
                s.text.transform.localScale = Vector3.one * k;
                s.eingepasst = true;
            }
        }
    }
}
