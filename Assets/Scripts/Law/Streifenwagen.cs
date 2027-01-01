using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Npcs;
using Deutschland.Traffic;
using Deutschland.UI;
using Deutschland.Vehicles;
using Deutschland.Vehicles.Modell;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Law
{
    /// <summary>
    /// Streifenwagen auf Verfolgung. Fährt mit Blaulicht über das Straßennetz zum Spieler, rote Ampeln sind ihm egal.
    /// Hält neben dem Spieler an und rammt nicht. In Gassen, Höfe und auf Wiesen kommt er schlecht hinterher.
    /// </summary>
    public class Streifenwagen : Verfolger
    {
        protected override float Sichtweite => 65f;

        Vehicle _auto;
        List<Vector3> _weg;
        int _schritt;
        float _naechsterWeg, _rueckwaertsBis, _naechstesRueck, _ankerZeit;
        Vector3 _anker;

        internal static Streifenwagen Losfahren(Vector3 spieler)
        {
            var tm = TrafficManager.Instance;
            var daten = GameManager.Instance.Database.GetVehicle("polizei");
            if (daten == null || !FreierPlatz(daten.laenge, spieler, out var ort, out var drehung)) return null;
            var auto = VehicleFactory.Create(daten, null, VehicleMode.Ai, ort, drehung.eulerAngles.y);
            auto.name = "Streifenwagen auf Verfolgung";
            auto.AllowReverse = true;
            auto.Fuel = daten.tankLiter;
            if (auto.TryGetComponent<AutoLeben>(out var leben)) leben.Einsatz = true;
            return auto.gameObject.AddComponent<Streifenwagen>();
        }

        static bool FreierPlatz(float laenge, Vector3 spieler, out Vector3 ort, out Quaternion drehung)
        {
            ort = Vector3.zero;
            drehung = Quaternion.identity;
            var tm = TrafficManager.Instance;
            // Auf dem Land liegt die nächste Straße manchmal weiter weg.
            if (!tm.FindFreeSpot(laenge, out var kante, out float t, 60f, 150f) && !tm.FindFreeSpot(laenge, out kante, out t, 60f)) return false;
            ort = kante.LanePoint(t, tm.Graph.Settings.laneOffset) + Vector3.up * 0.05f;
            if (ImBlick(ort, spieler)) return false;
            drehung = Quaternion.LookRotation(kante.direction * (Vector3.Dot(spieler - ort, kante.direction) < 0f && kante.reverse != null ? -1f : 1f));
            return true;
        }

        void Awake() => _auto = GetComponent<Vehicle>();

        internal override bool Greift(Vector3 spieler)
        {
            float d = Flach(transform.position, spieler);
            if (Mathf.Abs(transform.position.y - spieler.y) > 3f || _auto.SpeedKmh > 25f) return false;
            return Zurufe.SpielerZuFuss ? d < 5.5f : d < 9f && TrafficManager.Instance.PlayerVehicle.SpeedKmh < 10f;
        }

        void Update()
        {
            var f = Fahndung.Instance;
            if (f == null) return;
            if (Fahndung.Ruht)
            {
                _ankerZeit = Time.time;
                Fahre(0f, _auto.SpeedMs > 0.6f ? 1f : 0f, 0f);
                return;
            }
            bool fahndung = f.Stufe > 0;
            if (!fahndung && TryGetComponent<AutoLeben>(out var leben)) leben.Einsatz = false;

            var ziel = Ziel();
            float rest = Flach(transform.position, ziel);
            bool direkt = f.Gesehen && rest < 30f && Sieht(ziel);
            var punkt = direkt ? ziel : Wegpunkt(ziel);
            var lokal = transform.InverseTransformPoint(new Vector3(punkt.x, transform.position.y, punkt.z));
            float winkel = Mathf.Atan2(lokal.x, lokal.z) * Mathf.Rad2Deg;

            if (Time.time < _rueckwaertsBis)
            {
                Fahre(0f, 1f, -Mathf.Sign(winkel));
                return;
            }

            float wunsch = (fahndung ? f.Aktuell.maxKmh : 50f) / 3.6f;
            // Vor Kurven bremsen, sonst landet er im Vorgarten.
            if (!direkt) wunsch = Mathf.Min(wunsch, Kurventempo());
            if (Mathf.Abs(winkel) > 30f) wunsch = Mathf.Min(wunsch, 6f);
            if (f.Gesehen)
            {
                // Nicht rammen: auf das Tempo des Spielers herunter, je näher er kommt.
                var auto = TrafficManager.Instance.PlayerVehicle;
                float halt = auto != null ? 6.5f : 4.5f;
                float luft = Flach(transform.position, f.LetzterOrt) - halt;
                wunsch = Mathf.Min(wunsch, Mathf.Max(0f, (auto != null ? Mathf.Abs(auto.SpeedMs) : 0f) + luft * 0.9f));
            }

            // Zielpunkt liegt hinten: auf der Stelle wenden wie die übrige Verkehrs-KI.
            bool wenden = Mathf.Abs(winkel) > 75f && wunsch > 1f;
            _auto.ExtraYawPerSecond = wenden && _auto.SpeedKmh < 15f ? 110f * Mathf.Sign(winkel) : 0f;
            float diff = (wenden ? 0f : wunsch) - _auto.SpeedMs;
            // Bremse nur beim Rollen, im Stand wäre sie der Rückwärtsgang.
            Fahre(Mathf.Clamp01(diff / 3f), _auto.SpeedMs > 0.6f ? Mathf.Clamp01(-diff / 3f) : 0f, Mathf.Clamp(winkel / 28f, -1f, 1f));

            // Fest hängt, wer fahren will und trotzdem nicht vom Fleck kommt.
            if (wunsch < 2f || Flach(transform.position, _anker) > 8f)
            {
                _anker = transform.position;
                _ankerZeit = Time.time;
            }
            float steht = Time.time - _ankerZeit;
            if (transform.position.y < -20f || steht > 7f && !ImBlick(transform.position, f.LetzterOrt))
                Destroy(gameObject);
            else if (steht > 3f && Time.time > _naechstesRueck)
            {
                _rueckwaertsBis = Time.time + 1.3f;
                _naechstesRueck = Time.time + 4f;
            }
        }

        void Fahre(float gas, float bremse, float lenkung)
        {
            _auto.Throttle = gas;
            _auto.Brake = bremse;
            _auto.Steer = lenkung;
            _auto.Handbrake = Fahndung.Ruht;
            if (Fahndung.Ruht) _auto.ExtraYawPerSecond = 0f;
        }

        /// <summary>Punkt ein Stück voraus auf dem Weg, auf der rechten Spur. Steht dort ein Auto, daran vorbei.</summary>
        Vector3 Wegpunkt(Vector3 ziel)
        {
            if (Time.time >= _naechsterWeg)
            {
                _naechsterWeg = Time.time + 1.5f;
                var tm = TrafficManager.Instance;
                _weg = QuestRoute.Find(tm.Graph, GameManager.Instance.Database.Map, WorldStreamer.Instance, transform.position, ziel, out _, true);
                _schritt = 1;
            }
            if (_weg == null || _weg.Count < 2) return ziel;
            var pos = new Vector3(transform.position.x, 0f, transform.position.z);
            while (_schritt < _weg.Count - 1 && ((_weg[_schritt] - pos).magnitude < 7f || Vorbei(pos))) _schritt++;
            Vector3 a = _weg[_schritt - 1], b = _weg[_schritt];
            var richtung = b - a;
            float laenge = richtung.magnitude;
            if (laenge < 0.5f) return b;
            richtung /= laenge;
            float voraus = Mathf.Clamp(_auto.SpeedMs * 0.7f, 6f, 16f);
            float s = Mathf.Min(laenge, Vector3.Dot(pos - a, richtung) + voraus);
            float spur = HindernisVoraus() ? -2.2f : 1.8f;
            return a + richtung * s + Vector3.Cross(Vector3.up, richtung) * spur;
        }

        bool Vorbei(Vector3 pos)
        {
            var abschnitt = _weg[_schritt] - _weg[_schritt - 1];
            return abschnitt.sqrMagnitude > 0.25f && Vector3.Dot(pos - _weg[_schritt], abschnitt) > 0f;
        }

        float Kurventempo()
        {
            if (_weg == null || _schritt >= _weg.Count - 1) return float.MaxValue;
            float knick = Vector3.Angle(_weg[_schritt] - _weg[_schritt - 1], _weg[_schritt + 1] - _weg[_schritt]);
            float kurve = Mathf.Lerp(40f, 6f, Mathf.InverseLerp(5f, 70f, knick));
            float weg = Mathf.Max(0f, Flach(transform.position, _weg[_schritt]) - 8f);
            return Mathf.Sqrt(kurve * kurve + 2f * 6f * weg);
        }

        bool HindernisVoraus()
        {
            var von = transform.position + transform.forward * (_auto.Length * 0.5f + 0.3f) + Vector3.up * 0.8f;
            return Physics.SphereCast(von, 0.8f, transform.forward, out var hit, Mathf.Clamp(_auto.SpeedMs * 1.2f, 8f, 25f), ~0, QueryTriggerInteraction.Ignore)
                && hit.collider.GetComponentInParent<Vehicle>() is { IsPlayerDriven: false };
        }
    }
}
