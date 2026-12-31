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
        RoadGraph.Edge _exit;
        public float StopLineDistance { get; private set; }
        float _lastFine = -99f;

        readonly System.Collections.Generic.List<(Renderer[] lenses, RoadGraph.Edge incoming)> _lamps =
            new System.Collections.Generic.List<(Renderer[] lenses, RoadGraph.Edge incoming)>();

        public void Init(RoadGraph graph, TrafficLightData lightData, RoadGraph.Node lightNode, RedLightZone pedestrian, float stopLine)
        {
            data = lightData;
            node = lightNode;
            pedestrianLight = pedestrian;
            node.light = this;
            transform.position = node.position;
            _phase = Random.Range(0, 2) * 2;
            StopLineDistance = stopLine;
            if (!string.IsNullOrEmpty(data.exitEdgeId))
                StopLineDistance = data.exitEdgeId.StartsWith("e_kreisel_ausfahrt_")
                    ? Deutschland.World.RoundaboutWalk.StopDistance(node.position) : 3.5f;

            // Pro Zufahrt ein Mast rechts an der Haltelinie.
            foreach (var incoming in graph.edges)
            {
                if (incoming.to != node) continue;
                if (!string.IsNullOrEmpty(data.exitEdgeId))
                {
                    if (incoming.Id != data.exitEdgeId) continue;
                    _exit = incoming;
                }
                Vector3 dir = incoming.direction;
                Vector3 right = Vector3.Cross(Vector3.up, dir);
                float side = incoming.data.width * 0.5f + 0.6f;
                Vector3 line = node.position - dir * StopLineDistance;
                Vector3 pos = line + right * side;
                if (incoming == _exit)
                {
                    var rotation = Quaternion.LookRotation(dir);
                    var white = new Color(0.94f, 0.94f, 0.91f);
                    var lineProp = VehicleFactory.Prop(transform, "Haltelinie", PrimitiveType.Cube,
                        line + right * (incoming.data.width * 0.25f) + Vector3.up * 0.04f,
                        new Vector3(incoming.data.width * 0.5f, 0.02f, 0.24f), white);
                    lineProp.transform.rotation = rotation;
                    var diamond = rotation * Quaternion.Euler(0, 0, 45f);
                    VehicleFactory.Prop(transform, "Vorfahrtstraße · weißer Rand", PrimitiveType.Cube,
                        pos + Vector3.up * 2.45f, new Vector3(0.62f, 0.62f, 0.10f), white).transform.rotation = diamond;
                    VehicleFactory.Prop(transform, "Zeichen 306 · Vorfahrtstraße", PrimitiveType.Cube,
                        pos + Vector3.up * 2.45f - dir * 0.06f,
                        new Vector3(0.46f, 0.46f, 0.04f), SignalHousing.Yellow).transform.rotation = diamond;
                }
                SignalHousing.Pole(transform, pos, 3.2f);
                var lenses = SignalHousing.Vehicle(transform, pos + Vector3.up * 3.53f, -dir);
                _lamps.Add((lenses, incoming));
            }
            UpdateLamps();
        }

        public Signal SignalFor(RoadGraph.Edge approach) =>
            _exit != null && approach != _exit ? Signal.Green : SignalFor(approach.direction);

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
            foreach (var (lenses, incoming) in _lamps)
            {
                Signal active = SignalFor(incoming);
                SignalHousing.SetLens(lenses[(int)Signal.Red], SignalHousing.Red, active == Signal.Red);
                SignalHousing.SetLens(lenses[(int)Signal.Yellow], SignalHousing.Yellow, active == Signal.Yellow);
                SignalHousing.SetLens(lenses[(int)Signal.Green], SignalHousing.Green, active == Signal.Green);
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
            Vector3 direction = car.transform.forward * Mathf.Sign(car.SpeedMs);
            bool inside = _exit == null
                ? Vector3.Distance(p, node.position) < 4.5f
                : Vector3.Dot(direction, _exit.direction) > 0.7f &&
                  Vector3.Dot(p - node.position, Vector3.Cross(Vector3.up, _exit.direction)) > 0f &&
                  Vector3.Distance(p, node.position - _exit.direction * 1.1f) < 2.8f;
            if (inside && !_playerInside && car.SpeedKmh > 10f && Time.time - _lastFine > 3f)
            {
                if (SignalFor(direction) == Signal.Red && tm.Amt != null)
                {
                    _lastFine = Time.time;
                    tm.Amt.Ahnden("rotlicht", TrafficTexts.Pick(tm.Data.texts.rotlicht, "Über Rot gefahren!"));
                }
            }
            _playerInside = inside;
        }
    }
}
