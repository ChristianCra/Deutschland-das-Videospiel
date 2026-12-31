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
        internal float Length => _vehicle.Length;
        RoadGraph.Node _leaving;
        /// <summary>Halteabstand der Fahrzeugmitte zum Knoten: Lkw halten entsprechend früher.</summary>
        float StopBefore => Edge.stopBefore + Mathf.Max(0f, Length * .5f - 2.2f);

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
            NextEdge = Edge != null ? _graph.PickNext(Edge, Length) : null;
        }

        void ReleaseCrossing()
        {
            if (_leaving != null && _leaving.crossing == this) _leaving.crossing = null;
            _leaving = null;
        }

        void ClearReservations()
        {
            ReleaseCrossing();
            if (Edge != null && Edge.to.crossing == this) Edge.to.crossing = null;
        }

        void OnDestroy()
        {
            ClearReservations();
            if (Edge != null) Edge.occupants.Remove(_vehicle);
        }

        public void Crash(float seconds) => _crashedUntil = Time.time + seconds;

        /// <summary>Für den Neustart an anderer Stelle (z. B. wenn die KI irgendwo festhängt).</summary>
        public void Respawn(RoadGraph.Edge edge, float t)
        {
            float lane = _graph.Settings.laneOffset;
            ClearReservations();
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

            if (_leaving != null && Vector3.Distance(pos, _leaving.position) > (Edge.IsVillage ? 5f : 5f + Length * .5f)) ReleaseCrossing();
            float speed = Mathf.Max(0f, _vehicle.SpeedMs);
            var light = Edge.to.light;
            bool red = light != null && MustStop(light, StopLine(light, distToEnd), speed);
            bool cityJunction = !Edge.AtVillage && !Edge.IsRing && Edge.to.outgoing.Count > 2;
            bool giveWay = Edge.AtVillage ? MustWait(distToEnd)
                : Edge.EntersRing ? distToEnd < 14f && RingBusy()
                : cityJunction && !red && MustWaitAtJunction(distToEnd);

            // Sackgasse: anhalten und auf der Stelle wenden (in drei Zügen, gefühlt zwölf).
            if (!giveWay && NextEdge != null && NextEdge == Edge.reverse &&
                distToEnd < (Edge.IsDrive ? Length * .5f + 1f : Edge.IsVillage ? 2.5f : 5f))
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
                    LeaveNode();
                }
                return;
            }

            // Außerhalb des Dorfs treffen sich die Spuren vor (rechts) oder hinter (links) dem Knoten.
            bool corner = NextEdge != null && NextEdge != Edge.reverse && !Edge.AtVillage && !NextEdge.IsVillage;
            float shift = corner ? CornerShift(lane) : 0f;
            float along = Vector3.Dot(pos - Edge.from.position, Edge.direction);

            // Kante wechseln, sobald der Knoten erreicht ist.
            if (!giveWay && NextEdge != null && NextEdge != Edge.reverse &&
                (corner ? along > Edge.length - shift - 1.5f : distToEnd < 1.5f || (Edge.AtVillage && distToEnd < 4f &&
                 Vector3.Dot(transform.forward, NextEdge.direction) > .75f && NextEdge.Project(pos) > 0f)))
            {
                LeaveNode();
                t = Edge.Project(pos);
                distToEnd = (1f - t) * Edge.length;
                along = Vector3.Dot(pos - Edge.from.position, Edge.direction);
                corner = NextEdge != null && NextEdge != Edge.reverse && !Edge.AtVillage && !NextEdge.IsVillage;
                shift = corner ? CornerShift(lane) : 0f;
                cityJunction = false;
                light = Edge.to.light;
                red = light != null && MustStop(light, StopLine(light, distToEnd), speed);
            }

            // Lenkziel: ein Punkt ein Stück voraus auf der rechten Spur, notfalls schon auf der nächsten Kante.
            float look = Mathf.Clamp(speed * 0.8f, 5f, 14f);
            if (Edge.AtVillage && distToEnd < 12f) look = Mathf.Min(look, 4f);
            Vector3 target;
            if (corner)
            {
                look = Mathf.Min(look, Mathf.Max(4f, Edge.length - shift - along + 2f));
                float over = along + look - (Edge.length - shift);
                target = over <= 0f || giveWay ? Edge.LanePoint((along + look) / Edge.length, lane)
                    : NextEdge.LanePoint((shift + over) / NextEdge.length, lane);
            }
            else if (giveWay || t * Edge.length + look <= Edge.length || NextEdge == null || NextEdge == Edge.reverse)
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

            // Steht das Auto noch quer zur neuen Straße, erst einlenken, dann Gas geben.
            if (Mathf.Abs(angle) > 25f) desired = Mathf.Min(desired, 4f);

            // Kreuzungen und Kreisel mit höchstens 40 km/h anfahren, damit Anhalten noch möglich ist.
            if (cityJunction || Edge.EntersRing)
                desired = Mathf.Min(desired, Mathf.Sqrt(121f + 7f * Mathf.Max(0f, distToEnd - StopBefore - 13f)));
            if (giveWay && !Edge.AtVillage)
                desired = Mathf.Min(desired, Mathf.Max(0f, distToEnd - StopBefore) * .8f);

            // Vor der ersten Dorfkreuzung auch aus Landstraßentempo rechtzeitig abbremsen.
            if (Edge.AtVillage)
            {
                if (Edge.Id == VillageRoads.Main)
                    desired = Mathf.Min(desired, Mathf.Sqrt(36f + 7f * Mathf.Max(0f, distToEnd - 18f)));
                if (NextEdge != null && NextEdge.IsDrive && !Edge.IsDrive)
                    desired = Mathf.Min(desired, 2f + Mathf.Max(0f, distToEnd - 4f) * .45f);
                if (NextEdge == Edge.reverse)
                    desired = Mathf.Min(desired, Mathf.Max(1.4f, (distToEnd - 3f) * .55f));
                if (giveWay)
                    desired = Mathf.Min(desired, Mathf.Max(0f, distToEnd - 6f) * .8f);
            }

            // Ampel am Ende der Kante.
            WaitingAtLight = false;
            if (red)
            {
                float stopDist = StopLine(light, distToEnd);
                desired = Mathf.Min(desired, Mathf.Sqrt(2f * 4f * Mathf.Max(0f, stopDist - 0.5f)));
                WaitingAtLight = stopDist < 15f;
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

        void LeaveNode()
        {
            // Beim Wenden in einer kurzen Einfahrt ragt das Heck noch in die Kreuzung.
            if (Edge.to.crossing == this)
            {
                ReleaseCrossing();
                _leaving = Edge.to;
            }
            SetEdge(NextEdge);
        }

        // An der kurzen Kreiselausfahrt ist kein Platz für den Zuschlag.
        float StopLine(TrafficLight light, float distToEnd) =>
            distToEnd - light.StopLineDistance - (Edge.length > 15f ? StopBefore - Edge.stopBefore : 0f);

        bool MustStop(TrafficLight light, float stopDist, float speed)
        {
            Signal s = light.SignalFor(Edge);
            return stopDist > -1f && (s == Signal.Red || (s == Signal.Yellow && stopDist > speed * 1.2f));
        }

        /// <summary>Wie weit vor dem Knoten sich die eigene Spur mit der nächsten schneidet. Negativ beim Linksabbiegen.</summary>
        float CornerShift(float lane) =>
            lane * Mathf.Clamp(Mathf.Tan(Vector3.SignedAngle(Edge.direction, NextEdge.direction, Vector3.up) * .5f * Mathf.Deg2Rad), -1f, 2f);

        /// <summary>Der Kreisel hat Vorfahrt und wird nie ganz voll gemacht, sonst kommt niemand mehr heraus.</summary>
        bool RingBusy()
        {
            var node = Edge.to;
            if (Vector3.Distance(transform.position, node.position) < StopBefore - 2f) return false;
            int inside = 0;
            foreach (var e in _graph.Ring)
                foreach (var car in e.occupants)
                {
                    if (car == null) continue;
                    inside++;
                    if (e.from != node && Vector3.Distance(car.transform.position, node.position) < 10f) return true;
                }
            return inside >= 5;
        }

        /// <summary>Kreuzung außerhalb des Dorfs: immer nur ein Auto, und nur wenn die Ausfahrt frei ist.</summary>
        bool MustWaitAtJunction(float distance)
        {
            var node = Edge.to;
            if (distance > StopBefore + 15f || NextEdge == null) return false;
            if (node.crossing == this)
            {
                if (StuckSeconds < 5f || distance < StopBefore - 1f) return false;
                node.crossing = null;
            }
            if (node.crossing != null) return true;
            // Nur das vorderste Auto darf reservieren, sonst wartet es auf seinen eigenen Hintermann.
            foreach (var car in Edge.occupants)
                if (car != null && car != _vehicle && (1f - Edge.Project(car.transform.position)) * Edge.length < distance) return true;
            foreach (var car in NextEdge.occupants)
                if (car != null && car.SpeedMs < 2f && Vector3.Distance(car.transform.position, node.position) < Length + 6f)
                {
                    // Ausfahrt verstopft: nach kurzem Warten eine andere nehmen.
                    if (StuckSeconds > 5f) NextEdge = _graph.PickNext(Edge, Length);
                    return true;
                }
            var player = TrafficManager.Instance?.PlayerVehicle;
            if (player != null && Vector3.Distance(player.transform.position, node.position) < 6f) return true;
            if (distance <= StopBefore + 11f) node.crossing = this;
            return false;
        }

        bool MustWait(float distance)
        {
            var node = Edge.to;
            if (distance > 14f || node.outgoing.Count < 2 || node.crossing == this) return false;
            if (node.crossing != null) return true;
            if (NextEdge != null && NextEdge.IsDrive &&
                (NextEdge.occupants.Count > 0 || NextEdge.reverse.occupants.Count > 0))
                NextEdge = _graph.PickNext(Edge, Length);

            // Landstraße vor Dorfweg, Dorfweg vor Grundstück. Sonst fährt das erste Auto zuerst.
            foreach (var exit in node.outgoing)
            {
                var approach = exit.reverse;
                if (approach == null || approach == Edge) continue;
                if (approach.Priority <= Edge.Priority) continue;
                foreach (var car in approach.occupants)
                    if (car != null && Vector3.Distance(car.transform.position, node.position) < 30f) return true;
            }
            var player = TrafficManager.Instance?.PlayerVehicle;
            if (player != null && Vector3.Distance(player.transform.position, node.position) < 30f)
            {
                var p = player.transform.position;
                var road = _graph.NearestEdge(p, player.transform.forward);
                if (Vector3.Distance(p, node.position) < 5f ||
                    (road != null && road.to == node && road.Priority > Edge.Priority &&
                     road.DistanceTo(p) <= road.data.width * .5f && player.SpeedMs > .5f)) return true;
            }
            if (distance <= 9f) node.crossing = this;
            return false;
        }

        void Drive(float throttle, float brake, float steer)
        {
            _vehicle.Throttle = throttle;
            _vehicle.Brake = brake;
            _vehicle.Steer = steer;
        }

        bool OnMyWay(RoadGraph.Edge other) =>
            other == Edge || other == NextEdge || (other != null && (other.IsRing && Edge.IsRing ||
                NextEdge != null && other.from == NextEdge.to && other != NextEdge.reverse));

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
                // Gegenverkehr und wartende Autos anderer Zufahrten liegen nicht auf dem eigenen Weg.
                var other = hit.collider.GetComponentInParent<TrafficCar>();
                if (other != null && !OnMyWay(other.Edge)) continue;
                bool relevant = hit.collider.GetComponentInParent<Vehicle>() != null
                                || hit.collider.GetComponentInParent<TrafficObstacle>() != null
                                || hit.collider is CharacterController;
                if (relevant && hit.distance < best) best = hit.distance;
            }
            return best;
        }
    }
}
