using Deutschland.Vehicles;
using UnityEngine;

namespace Deutschland.Traffic
{
    /// <summary>
    /// Verkehrs-KI. Fährt auf der rechten Spur den Straßengraph ab, hält sich ans Tempolimit,
    /// hält an roten Ampeln und hält Abstand zum Vordermann. Staus entstehen dadurch von selbst,
    /// zum Beispiel hinter einem Traktor oder einer Unfallstelle. Überholen kann sie (noch) nicht.
    /// </summary>
    [RequireComponent(typeof(Vehicle))]
    public class TrafficCar : MonoBehaviour
    {
        public RoadGraph.Edge Edge { get; private set; }
        public RoadGraph.Edge NextEdge { get; private set; }
        public bool Crashed => Time.time < _crashedUntil;
        /// <summary>Steht gerade an einer roten Ampel (zählt nicht als Stau-Grund "hängengeblieben").</summary>
        public bool WaitingAtLight { get; private set; }
        public float StuckSeconds { get; private set; }

        Vehicle _vehicle;
        RoadGraph _graph;
        float _personality;
        float _crashedUntil;
        bool _turning;

        static readonly RaycastHit[] Hits = new RaycastHit[8];

        void Awake() => _vehicle = GetComponent<Vehicle>();

        public void Init(RoadGraph graph, RoadGraph.Edge edge)
        {
            _graph = graph;
            // Manche fahren 10 % drüber, manche 10 % drunter. Wie im echten Leben.
            _personality = Random.Range(0.9f, 1.1f);
            SetEdge(edge);
        }

        void SetEdge(RoadGraph.Edge edge)
        {
            if (Edge != null) Edge.occupants.Remove(_vehicle);
            Edge = edge;
            if (Edge != null) Edge.occupants.Add(_vehicle);
            NextEdge = Edge != null ? _graph.PickNext(Edge) : null;
        }

        void OnDestroy()
        {
            if (Edge != null) Edge.occupants.Remove(_vehicle);
        }

        public void Crash(float seconds) => _crashedUntil = Time.time + seconds;

        /// <summary>Für den Neustart an anderer Stelle (z. B. wenn die KI irgendwo festhängt).</summary>
        public void Respawn(RoadGraph.Edge edge, float t)
        {
            float lane = _graph.Settings.laneOffset;
            _vehicle.Teleport(edge.LanePoint(t, lane) + Vector3.up * 0.05f, Quaternion.LookRotation(edge.direction));
            _crashedUntil = 0f;
            _turning = false;
            _vehicle.ExtraYawPerSecond = 0f;
            StuckSeconds = 0f;
            SetEdge(edge);
        }

        void Update()
        {
            if (Edge == null || _graph == null) return;

            if (Crashed)
            {
                Drive(0f, 1f, 0f);
                _vehicle.Handbrake = true;
                return;
            }
            _vehicle.Handbrake = false;

            float lane = _graph.Settings.laneOffset;
            Vector3 pos = transform.position;
            float t = Edge.Project(pos);
            float distToEnd = (1f - t) * Edge.length;

            // Sackgasse: anhalten und auf der Stelle wenden (in drei Zügen, gefühlt zwölf).
            if (NextEdge != null && NextEdge == Edge.reverse && distToEnd < 5f)
            {
                _turning = true;
            }
            if (_turning)
            {
                Drive(0f, 1f, 0f);
                _vehicle.ExtraYawPerSecond = 70f;
                if (Vector3.Angle(transform.forward, Edge.reverse.direction) < 10f)
                {
                    _vehicle.ExtraYawPerSecond = 0f;
                    _turning = false;
                    SetEdge(Edge.reverse);
                }
                return;
            }

            // Kante wechseln, sobald der Knoten erreicht ist.
            if (distToEnd < 1.5f && NextEdge != null)
            {
                SetEdge(NextEdge);
                t = Edge.Project(pos);
                distToEnd = (1f - t) * Edge.length;
            }

            // Lenkziel: ein Punkt ein Stück voraus auf der rechten Spur, notfalls schon auf der nächsten Kante.
            float speed = Mathf.Max(0f, _vehicle.SpeedMs);
            float look = Mathf.Clamp(speed * 0.8f, 5f, 14f);
            Vector3 target;
            if (t * Edge.length + look <= Edge.length || NextEdge == null || NextEdge == Edge.reverse)
                target = Edge.LanePoint(Mathf.Min(1f, t + look / Mathf.Max(0.1f, Edge.length)), lane);
            else
            {
                float over = t * Edge.length + look - Edge.length;
                target = NextEdge.LanePoint(Mathf.Min(1f, over / Mathf.Max(0.1f, NextEdge.length)), lane);
            }
            Vector3 local = transform.InverseTransformPoint(target);
            float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            float steer = Mathf.Clamp(angle / 30f, -1f, 1f);

            // Wunschtempo: Limit (oder Richtgeschwindigkeit) mal Persönlichkeit, höchstens was das Auto kann.
            float limit = Edge.SpeedLimit;
            if (limit <= 0f) limit = _graph.Settings.autobahnRichtgeschwindigkeit;
            float desired = Mathf.Min(limit / 3.6f * _personality, _vehicle.MaxSpeedMs);

            // Kurven langsam.
            if (NextEdge != null && NextEdge != Edge.reverse && Vector3.Angle(Edge.direction, NextEdge.direction) > 30f)
                desired = Mathf.Min(desired, Mathf.Lerp(4f, desired, Mathf.Clamp01((distToEnd - 4f) / 25f)));

            // Ampel am Ende der Kante.
            WaitingAtLight = false;
            var light = Edge.to.light;
            if (light != null)
            {
                float stopDist = distToEnd - _graph.Settings.stopLineDistance;
                Signal s = light.SignalFor(Edge.direction);
                bool mustStop = s == Signal.Red || (s == Signal.Yellow && stopDist > speed * 1.2f);
                if (mustStop && stopDist > -1f)
                {
                    desired = Mathf.Min(desired, Mathf.Sqrt(2f * 4f * Mathf.Max(0f, stopDist - 0.5f)));
                    WaitingAtLight = stopDist < 15f;
                }
            }

            // Abstand: Fahrzeuge, Fußgänger und Absperrungen voraus.
            float obstacle = ObstacleDistance(speed);
            if (obstacle < float.MaxValue)
                desired = Mathf.Min(desired, Mathf.Max(0f, obstacle - 3f) * 0.9f);

            float diff = desired - speed;
            float throttle = diff > 0.2f ? Mathf.Clamp01(diff / 3f) : 0f;
            float brake = diff < -0.2f ? Mathf.Clamp01(-diff / 3f) : 0f;
            if (desired < 0.2f) brake = 1f;
            Drive(throttle, brake, steer);

            StuckSeconds = speed < 0.3f && !WaitingAtLight ? StuckSeconds + Time.deltaTime : 0f;
        }

        void Drive(float throttle, float brake, float steer)
        {
            _vehicle.Throttle = throttle;
            _vehicle.Brake = brake;
            _vehicle.Steer = steer;
        }

        float ObstacleDistance(float speed)
        {
            float range = Mathf.Max(8f, speed * 1.8f + 4f);
            Vector3 origin = transform.position + transform.forward * (_vehicle.Length * 0.5f - 0.5f) + Vector3.up * 0.8f;
            int count = Physics.SphereCastNonAlloc(origin, 0.9f, transform.forward, Hits, range, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var hit = Hits[i];
                if (hit.collider.transform.IsChildOf(transform)) continue;
                bool relevant = hit.collider.GetComponentInParent<Vehicle>() != null
                                || hit.collider.GetComponentInParent<TrafficObstacle>() != null
                                || hit.collider is CharacterController;
                if (relevant && hit.distance < best) best = hit.distance;
            }
            return best;
        }
    }
}
