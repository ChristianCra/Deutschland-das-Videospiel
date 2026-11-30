using Deutschland.Data;
using Deutschland.Vehicles;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Traffic
{
    public enum Signal { Green, Yellow, Red }

    /// <summary>
    /// Autoampel an einem Knoten. Zwei Phasen: erst haben die Zufahrten entlang der X-Achse Grün,
    /// dann die entlang der Z-Achse. Mit followPedestrianLight richtet sie sich nach der
    /// Fußgängerampel aus Phase 1: Fußgänger Rot heißt Autos Grün.
    /// Wer mit dem eigenen Auto bei Rot über die Kreuzung fährt, zahlt.
    /// </summary>
    public class TrafficLight : MonoBehaviour
    {
        public TrafficLightData data;
        public RoadGraph.Node node;
        public RedLightZone pedestrianLight;

        float _timer;
        int _phase; // 0: X grün, 1: X gelb, 2: Z grün, 3: Z gelb
        bool _playerInside;
        float _lastFine = -99f;

        readonly System.Collections.Generic.List<(Renderer lamp, bool xAxis)> _lamps = new System.Collections.Generic.List<(Renderer lamp, bool xAxis)>();

        static readonly Color Green = new Color(0.1f, 0.85f, 0.2f);
        static readonly Color Yellow = new Color(1f, 0.75f, 0.1f);
        static readonly Color Red = new Color(0.9f, 0.1f, 0.1f);

        public void Init(RoadGraph graph, TrafficLightData lightData, RoadGraph.Node lightNode, RedLightZone pedestrian, float stopLine)
        {
            data = lightData;
            node = lightNode;
            pedestrianLight = pedestrian;
            node.light = this;
            transform.position = node.position;
            _phase = Random.Range(0, 2) * 2;

            // Pro Zufahrt ein Mast rechts an der Haltelinie.
            foreach (var incoming in graph.edges)
            {
                if (incoming.to != node) continue;
                Vector3 dir = incoming.direction;
                Vector3 right = Vector3.Cross(Vector3.up, dir);
                float side = incoming.data.width * 0.5f + 0.6f;
                Vector3 pos = node.position - dir * stopLine + right * side;
                VehicleFactory.Prop(transform, "Ampelmast", PrimitiveType.Cube, pos + Vector3.up * 1.6f, new Vector3(0.18f, 3.2f, 0.18f), new Color(0.3f, 0.32f, 0.35f));
                var lamp = VehicleFactory.Prop(transform, "Ampel", PrimitiveType.Cube, pos + Vector3.up * 3.3f, new Vector3(0.45f, 0.45f, 0.45f), Red);
                _lamps.Add((lamp.GetComponent<Renderer>(), IsXAxis(dir)));
            }
            UpdateLamps();
        }

        static bool IsXAxis(Vector3 dir) => Mathf.Abs(dir.x) >= Mathf.Abs(dir.z);

        /// <summary>Signal für ein Fahrzeug, das in Richtung approachDirection auf die Kreuzung zufährt.</summary>
        public Signal SignalFor(Vector3 approachDirection)
        {
            if (data == null) return Signal.Green;
            if (data.followPedestrianLight)
            {
                if (pedestrianLight == null) return Signal.Green;
                if (!pedestrianLight.IsRed) return Signal.Red;
                return pedestrianLight.SecondsUntilSwitch < data.yellowSeconds ? Signal.Yellow : Signal.Green;
            }
            bool x = IsXAxis(approachDirection);
            switch (_phase)
            {
                case 0: return x ? Signal.Green : Signal.Red;
                case 1: return x ? Signal.Yellow : Signal.Red;
                case 2: return x ? Signal.Red : Signal.Green;
                default: return x ? Signal.Red : Signal.Yellow;
            }
        }

        void Update()
        {
            if (data != null && !data.followPedestrianLight)
            {
                _timer += Time.deltaTime;
                float limit = _phase % 2 == 0 ? data.greenSeconds : data.yellowSeconds;
                if (_timer >= limit)
                {
                    _timer = 0f;
                    _phase = (_phase + 1) % 4;
                }
            }
            UpdateLamps();
            CheckPlayer();
        }

        void UpdateLamps()
        {
            foreach (var (lamp, xAxis) in _lamps)
            {
                if (lamp == null) continue;
                Signal s = SignalFor(xAxis ? Vector3.right : Vector3.forward);
                lamp.material.color = s == Signal.Green ? Green : s == Signal.Yellow ? Yellow : Red;
            }
        }

        /// <summary>Rotlichtverstoß: Spieler-Auto fährt bei Rot in die Kreuzung ein.</summary>
        void CheckPlayer()
        {
            var tm = TrafficManager.Instance;
            var car = tm != null ? tm.PlayerVehicle : null;
            if (car == null)
            {
                _playerInside = false;
                return;
            }
            Vector3 p = car.transform.position;
            p.y = 0f;
            bool inside = Vector3.Distance(p, node.position) < 4.5f;
            if (inside && !_playerInside && car.SpeedKmh > 10f && Time.time - _lastFine > 3f)
            {
                Vector3 dir = car.transform.forward * Mathf.Sign(car.SpeedMs);
                if (SignalFor(dir) == Signal.Red)
                {
                    _lastFine = Time.time;
                    tm.Fine("rotlicht", tm.Data.fines.rotlicht,
                        $"{TrafficTexts.Pick(tm.Data.texts.rotlicht, "Über Rot gefahren!")} {tm.Data.fines.rotlicht} € Bußgeld.");
                }
            }
            _playerInside = inside;
        }
    }
}
