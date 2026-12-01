using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Vehicles;
using UnityEngine;

namespace Deutschland.Traffic
{
    /// <summary>
    /// Blitzer am Straßenrand. Misst das Spieler-Auto beim Vorbeifahren.
    /// Grenze: eigenes Limit aus traffic.json oder das Tempolimit der Straße (inkl. Baustelle).
    /// Toleranz und Bußgeldstufen (innerorts/außerorts) stehen in ordnung.json.
    /// </summary>
    public class SpeedCamera : MonoBehaviour
    {
        public SpeedCameraData data;
        public RoadGraph.Edge edge;

        Light _flash;
        float _flashUntil;
        bool _playerNear;
        float _lastShot = -99f;
        Vector3 _roadPoint;

        public void Init(SpeedCameraData cameraData, RoadGraph.Edge roadEdge)
        {
            data = cameraData;
            edge = roadEdge;
            _roadPoint = new Vector3(data.x, 0f, data.z);

            Vector3 right = Vector3.Cross(Vector3.up, edge.direction);
            Vector3 pos = _roadPoint + right * (edge.data.width * 0.5f + 1.2f);
            transform.position = pos;

            VehicleFactory.Prop(transform, "Blitzer Säule", PrimitiveType.Cube, pos + Vector3.up * 0.9f, new Vector3(0.5f, 1.8f, 0.5f), new Color(0.75f, 0.75f, 0.72f));
            VehicleFactory.Prop(transform, "Blitzer Linse", PrimitiveType.Cube, pos + Vector3.up * 1.5f - right * 0.26f, new Vector3(0.05f, 0.3f, 0.3f), new Color(0.05f, 0.05f, 0.05f));
            VehicleFactory.Label(gameObject, "BLITZER", 2.4f, new Color(1f, 0.4f, 0.3f));

            var flashGo = new GameObject("Blitz");
            flashGo.transform.SetParent(transform, false);
            flashGo.transform.position = pos + Vector3.up * 1.5f - right * 1f;
            _flash = flashGo.AddComponent<Light>();
            _flash.type = LightType.Point;
            _flash.range = 18f;
            _flash.intensity = 8f;
            _flash.color = new Color(1f, 0.95f, 0.9f);
            _flash.enabled = false;
        }

        float Limit => data.speedLimit > 0 ? data.speedLimit : edge.SpeedLimit;

        void Update()
        {
            if (_flash.enabled && Time.time > _flashUntil) _flash.enabled = false;

            var tm = TrafficManager.Instance;
            var car = tm != null ? tm.PlayerVehicle : null;
            if (car == null) { _playerNear = false; return; }

            Vector3 p = car.transform.position;
            p.y = 0f;
            bool near = Vector3.Distance(p, _roadPoint) < edge.data.width * 0.5f + 2f;
            if (near && !_playerNear && Time.time - _lastShot > 4f)
            {
                var amt = tm.Amt;
                string text = TrafficTexts.Pick(tm.Data.texts.blitzer, "Geblitzt!");
                // Außerorts gilt der mildere Katalog (Landstraße, Autobahn).
                bool innerorts = edge.data.roadType == "innerorts";
                if (amt != null && amt.AhndenTempo(car.SpeedKmh, Limit, innerorts, text))
                {
                    _lastShot = Time.time;
                    _flash.enabled = true;
                    Audio.Sfx.Play("blitzer", 1f, 1f);
                    _flashUntil = Time.time + 0.12f;
                    // Auf dem Foto sieht man auch, wer fährt.
                    amt.FahrerPruefen(car, GameManager.Instance.Database.Ordnung.texte.ohneFahrerlaubnisBlitzer);
                }
            }
            _playerNear = near;
        }
    }
}
