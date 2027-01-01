using System.Collections.Generic;
using Deutschland.Characters;
using Deutschland.Core;
using Deutschland.Traffic;
using Deutschland.Vehicles;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Koop
{
    /// <summary>
    /// Ein anderer Spieler in der eigenen Welt: Figur mit Namensschild oder sein Auto. Bewegt sich leicht
    /// verzögert zwischen den empfangenen Positionen, damit es bei schwankender Leitung nicht ruckelt.
    /// </summary>
    public class Mitspieler : MonoBehaviour
    {
        const float Verzoegerung = 0.12f;
        /// <summary>Fehlt ein Paket, fährt das Auto so lange geradeaus weiter.</summary>
        const float MaxVoraus = 0.2f;
        const float Sprungweite = 15f;
        static readonly Color SchildFarbe = new Color(0.55f, 0.9f, 1f);

        struct Punkt { public float zeit, rotY; public Vector3 position; }

        public KoopPaket Stand { get; private set; }
        public float Zuletzt { get; private set; }
        /// <summary>Das Auto, das er gerade fährt, sonst null.</summary>
        public Vehicle Auto { get; private set; }

        readonly List<Punkt> _spur = new List<Punkt>();
        float _versatz;
        GameObject _figur;
        string _aussehen, _autoArt;

        public void Annehmen(KoopPaket p)
        {
            // Überholte Pakete wegwerfen.
            if (Stand != null && p.nummer <= Stand.nummer) return;
            var alt = Stand;
            Stand = p;
            Zuletzt = Time.unscaledTime;

            float versatz = Time.unscaledTime - p.zeit;
            bool neu = alt == null || alt.faehrt != p.faehrt || !alt.imSpiel || Mathf.Abs(versatz - _versatz) > 0.5f ||
                       (alt.position - p.position).sqrMagnitude > Sprungweite * Sprungweite;
            if (neu)
            {
                _spur.Clear();
                _versatz = versatz;
            }
            else _versatz = Mathf.Lerp(_versatz, versatz, 0.05f);
            _spur.Add(new Punkt { zeit = p.zeit, position = p.position, rotY = p.rotY });
            if (_spur.Count > 40) _spur.RemoveAt(0);

            FigurAnpassen();
            AutoAnpassen();
            if (alt != null && alt.hupe != p.hupe) Audio.Sfx.PlayAt("hupe", p.position, 0.9f, 0.1f);
            if (neu) Bewegen();
        }

        void Update()
        {
            if (Stand != null) Bewegen();
        }

        void Bewegen()
        {
            float jetzt = Time.unscaledTime - _versatz - Verzoegerung;
            while (_spur.Count > 2 && _spur[1].zeit <= jetzt) _spur.RemoveAt(0);
            var a = _spur[0];
            var b = _spur[_spur.Count > 1 ? 1 : 0];
            float dauer = b.zeit - a.zeit;
            float k = dauer > 0.001f ? Mathf.Clamp((jetzt - a.zeit) / dauer, 0f, 1f + MaxVoraus / dauer) : 1f;
            var ort = Vector3.LerpUnclamped(a.position, b.position, k);
            var drehung = Quaternion.Euler(0f, Mathf.LerpAngle(a.rotY, b.rotY, k), 0f);
            transform.SetPositionAndRotation(ort, drehung);
            if (Auto == null) return;
            Auto.transform.SetPositionAndRotation(ort, drehung);
            Auto.Fernsteuern(Stand.tempo, Stand.lenkung, Stand.bremst);
        }

        void FigurAnpassen()
        {
            if (_figur == null)
            {
                var vorbild = GameManager.Instance.player.GetComponent<CharacterController>();
                _figur = new GameObject("Figur");
                _figur.transform.SetParent(transform, false);
                var col = _figur.AddComponent<CapsuleCollider>();
                col.height = vorbild.height;
                col.radius = vorbild.radius;
                col.center = vorbild.center;
                _figur.AddComponent<Rigidbody>().isKinematic = true;
                _figur.AddComponent<TrafficObstacle>();
                VehicleFactory.Label(_figur, Stand.name, 1.5f, SchildFarbe);
            }
            var l = Stand.look;
            string aussehen = $"{Stand.figur}|{l.body}|{l.top}|{l.pants}|{l.shoes}";
            if (Stand.imSpiel && aussehen != _aussehen)
            {
                _aussehen = aussehen;
                string id = GameManager.Instance.Database.GetPlayable(Stand.figur)?.id;
                // player: true lädt die Kleidung, danach gehört die Figur nicht mehr zur eigenen Eingabe.
                FigurRig.Attach(_figur, id, true, l).isPlayer = false;
            }
            _figur.SetActive(Stand.imSpiel && !Stand.versteckt && Stand.beiFahrer == 0 && !Stand.faehrt);
        }

        void AutoAnpassen()
        {
            string art = Stand.imSpiel && Stand.faehrt ? $"{Stand.fahrzeug}|{Stand.kennung}|{Stand.lack}|{Stand.tuning}" : null;
            if (art == _autoArt) return;
            _autoArt = art;
            AutoEntfernen();
            var daten = art != null ? GameManager.Instance.Database.GetVehicle(Stand.fahrzeug) : null;
            if (daten == null) return;
            var akte = new OwnedVehicle
            {
                vehicleId = daten.id,
                instanceId = Stand.kennung != "" ? Stand.kennung : "koop",
                lack = Stand.lack,
                tuning = new List<string>(Stand.tuning.Split(','))
            };
            Auto = VehicleFactory.Create(daten, akte, VehicleMode.Koop, Stand.position, Stand.rotY);
            Auto.Fahrer = this;
            Auto.LabelOverride = Stand.name;
            var rb = Auto.GetComponent<Rigidbody>();
            rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
            rb.interpolation = RigidbodyInterpolation.None;
            rb.isKinematic = true;
        }

        public void AutoEntfernen()
        {
            if (Auto == null) return;
            // Erst den Beifahrer raussetzen, solange das Auto noch da ist.
            if (KoopManager.Instance != null && KoopManager.Instance.FaehrtMitBei(this)) KoopManager.Instance.Aussteigen(force: true);
            Auto.gameObject.SetActive(false);
            Destroy(Auto.gameObject);
            Auto = null;
        }
    }
}
