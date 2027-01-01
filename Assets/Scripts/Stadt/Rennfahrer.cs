using Deutschland.Vehicles;
using UnityEngine;

namespace Deutschland.Stadt
{
    /// <summary>
    /// Gegner im Rennen. Fährt die Kontrollpunkte auf der eigenen Spur ab, bremst vor Kurven, weicht stehenden Autos aus
    /// und fährt etwas schneller oder langsamer, je nachdem wie weit der Spieler weg ist.
    /// </summary>
    [RequireComponent(typeof(Vehicle))]
    public class Rennfahrer : MonoBehaviour
    {
        Rennen _rennen;
        Vector3[] _weg;
        int _naechster = 1;
        float _spur, _rueckwaertsBis, _ankerZeit;
        Vector3 _anker;
        Vehicle _auto;

        internal bool ImZiel => _naechster >= _weg.Length;
        internal float Meter => Rennen.Meter(_weg, _naechster, transform.position);

        internal void Init(Rennen rennen, Vector3[] weg, float spur)
        {
            _rennen = rennen;
            _weg = weg;
            _spur = spur;
            _auto = GetComponent<Vehicle>();
            _auto.AllowReverse = true;
        }

        void Update()
        {
            if (_rennen == null || !_rennen.Laeuft || Law.Fahndung.Ruht || ImZiel)
            {
                _ankerZeit = Time.time;
                Fahre(0f, _auto.SpeedMs > 0.6f ? 1f : 0f, 0f);
                return;
            }
            var pos = new Vector3(transform.position.x, 0f, transform.position.z);
            Vector3 a = _weg[_naechster - 1], b = _weg[_naechster], richtung = (b - a).normalized;
            if ((b - pos).magnitude < 8f || Vector3.Dot(pos - b, richtung) > 0f)
            {
                _naechster++;
                return;
            }

            float voraus = Mathf.Clamp(_auto.SpeedMs * 0.7f, 6f, 16f);
            float s = Mathf.Min((b - a).magnitude, Vector3.Dot(pos - a, richtung) + voraus);
            var punkt = a + richtung * s + Vector3.Cross(Vector3.up, richtung) * (HindernisVoraus() ? -_spur : _spur);
            var lokal = transform.InverseTransformPoint(new Vector3(punkt.x, transform.position.y, punkt.z));
            float winkel = Mathf.Atan2(lokal.x, lokal.z) * Mathf.Rad2Deg;
            if (Time.time < _rueckwaertsBis)
            {
                Fahre(0f, 1f, -Mathf.Sign(winkel));
                return;
            }

            // Gummiband: bis zu 12 % langsamer oder schneller, damit es bis zum Ziel spannend bleibt.
            float wunsch = _auto.MaxSpeedMs * (0.88f + 0.12f * Mathf.Clamp((_rennen.SpielerMeter - Meter) / 80f, -1f, 1f));
            if (_naechster < _weg.Length - 1)
            {
                float knick = Vector3.Angle(richtung, _weg[_naechster + 1] - b);
                float kurve = Mathf.Lerp(40f, 7f, Mathf.InverseLerp(5f, 70f, knick));
                wunsch = Mathf.Min(wunsch, Mathf.Sqrt(kurve * kurve + 12f * Mathf.Max(0f, (b - pos).magnitude - 8f)));
            }
            if (Mathf.Abs(winkel) > 30f) wunsch = Mathf.Min(wunsch, 6f);
            float diff = wunsch - _auto.SpeedMs;
            Fahre(Mathf.Clamp01(diff / 2f), _auto.SpeedMs > 0.6f ? Mathf.Clamp01(-diff / 3f) : 0f, Mathf.Clamp(winkel / 28f, -1f, 1f));

            // Festgefahren: erst zurücksetzen, und wenn das nicht hilft, ein Stück weiter wieder auf die Strecke.
            if ((pos - _anker).magnitude > 6f)
            {
                _anker = pos;
                _ankerZeit = Time.time;
            }
            float steht = Time.time - _ankerZeit;
            if (steht > 7f)
            {
                _auto.Teleport(punkt + richtung * 6f + Vector3.up * 0.3f, Quaternion.LookRotation(richtung));
                _ankerZeit = Time.time;
            }
            else if (steht > 2.5f && steht < 4f) _rueckwaertsBis = Time.time + 1.2f;
        }

        void Fahre(float gas, float bremse, float lenkung)
        {
            _auto.Throttle = gas;
            _auto.Brake = bremse;
            _auto.Steer = lenkung;
            _auto.Handbrake = Law.Fahndung.Ruht;
        }

        bool HindernisVoraus()
        {
            var von = transform.position + transform.forward * (_auto.Length * 0.5f + 0.3f) + Vector3.up * 0.8f;
            return Physics.SphereCast(von, 0.8f, transform.forward, out var hit, Mathf.Clamp(_auto.SpeedMs * 1.2f, 8f, 25f), ~0, QueryTriggerInteraction.Ignore)
                && hit.collider.GetComponentInParent<Vehicle>() != null;
        }
    }
}
