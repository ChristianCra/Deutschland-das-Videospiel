using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Player;
using Deutschland.Vehicles;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Traffic
{
    /// <summary>
    /// Baut den Verkehr aus traffic.json auf: Straßengraph, Ampeln, Blitzer, Polizeikontrollen,
    /// Baustellen, Tankstellen, geparkte Autos, KI-Verkehr und die Autos des Spielers.
    /// Kümmert sich außerdem um Unfälle, Staumeldungen (Verkehrsfunk) und Bußgelder.
    /// Alles entsteht zur Laufzeit aus Daten, damit es später pro Kachel gestreamt werden kann (Phase 4).
    /// </summary>
    public class TrafficManager : MonoBehaviour
    {
        public static TrafficManager Instance { get; private set; }

        public RoadGraph Graph { get; private set; }
        public TrafficDatabase Data { get; private set; }

        /// <summary>Das Auto, in dem der Spieler gerade sitzt, sonst null.</summary>
        public Vehicle PlayerVehicle => PlayerDriver.Instance != null ? PlayerDriver.Instance.Current : null;

        readonly List<TrafficCar> _ai = new List<TrafficCar>();
        readonly List<Vehicle> _playerSide = new List<Vehicle>(); // eigene und geparkte Autos
        readonly List<Accident> _accidents = new List<Accident>();
        Transform _vehicleRoot, _propRoot;
        float _lastJamAnnounce = -999f;
        float _nextJamCheck, _nextHousekeeping;
        bool _ready;
        Vehicle _raengaPreview;

        class Accident
        {
            public TrafficCar car;
            public List<RoadGraph.Edge> edges;
            public GameObject marker;
            public GameObject label;
            public float until;
        }

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            var gm = GameManager.Instance;
            if (gm != null) gm.GameStarted -= OnGameStarted;
            GameEvents.QuestFinished -= OnQuestFinished;
            GameEvents.QuestsChanged -= OnQuestsChanged;
        }

        void Start()
        {
            var gm = GameManager.Instance;
            if (gm == null)
            {
                Debug.LogError("[Verkehr] Kein GameManager in der Szene.");
                enabled = false;
                return;
            }
            Data = gm.Database.Traffic;
            Graph = RoadGraph.Build(VillageRoads.Network(Data, WorldStreamer.Instance?.VillageAccess));
            _vehicleRoot = new GameObject("Fahrzeuge").transform;
            _propRoot = new GameObject("Verkehr").transform;

            foreach (var site in Data.constructionSites)
                NewChild<ConstructionSite>(site.name ?? site.id).Init(site, Graph);

            foreach (var l in Data.trafficLights)
            {
                var node = Graph.GetNode(l.nodeId);
                if (node == null) continue;
                NewChild<TrafficLight>("Ampel " + node.data.name).Init(Graph, l, node, l.followPedestrianLight ? FindPedestrianLight(node.position) : null, Data.settings.stopLineDistance);
            }

            foreach (var c in Data.speedCameras)
            {
                var edges = Graph.EdgesById(c.edgeId);
                if (edges.Count > 0) NewChild<SpeedCamera>("Blitzer " + c.id).Init(c, edges[0]);
            }

            foreach (var c in Data.policeChecks)
            {
                var edges = Graph.EdgesById(c.edgeId);
                if (edges.Count > 0) NewChild<PoliceCheck>("Polizeikontrolle " + c.id).Init(c, edges[0]);
            }

            foreach (var s in Data.gasStations)
                NewChild<GasStation>(s.name).Init(s);

            // Bahn: ein Fahrkartenautomat pro Bahnhof.
            if (Data.bahn != null && Data.bahn.stationen != null && Data.bahn.stationen.Length > 1)
                foreach (var st in Data.bahn.stationen)
                    if (st != null) NewChild<BahnAutomat>("Fahrkartenautomat " + st.name).Init(Data.bahn, st);

            // Phase 3: Fahrschule und TÖV aus ordnung.json.
            var ordnung = gm.Database.Ordnung;
            NewChild<Law.Fahrschule>(ordnung.fahrschule.name).Init(ordnung.fahrschule);
            NewChild<Law.ToevStation>(ordnung.toev.name).Init(ordnung.toev);

            NewChild<Law.Fahndung>("Fahndung").Init(ordnung.fahndung);

            SpawnAiTraffic();

            gm.GameStarted += OnGameStarted;
            GameEvents.QuestFinished += OnQuestFinished;
            GameEvents.QuestsChanged += OnQuestsChanged;
            _ready = true;
            // Ohne Charakterauswahl hat das Spiel schon vor diesem Start begonnen.
            if (!gm.InCharacterSelect) OnGameStarted();
        }

        T NewChild<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(_propRoot, false);
            return go.AddComponent<T>();
        }

        static RedLightZone FindPedestrianLight(Vector3 near)
        {
            RedLightZone best = null;
            float bestDist = 12f;
            foreach (var z in FindObjectsByType<RedLightZone>(FindObjectsSortMode.None))
            {
                Vector3 p = z.transform.position;
                p.y = 0f;
                float d = Vector3.Distance(p, near);
                if (d < bestDist) { bestDist = d; best = z; }
            }
            return best;
        }

        // ---------- Spieler-Autos und geparkte Autos ----------

        /// <summary>Neues Spiel oder Spielstand geladen: eigene und geparkte Autos neu aufbauen.</summary>
        void OnGameStarted()
        {
            if (!_ready) return;
            var gm = GameManager.Instance;
            foreach (var v in _playerSide)
                if (v != null) Destroy(v.gameObject);
            _playerSide.Clear();
            _raengaPreview = null;

            var garage = gm.Garage;
            if (garage != null)
            {
                foreach (var rec in garage.vehicles)
                {
                    var data = gm.Database.GetVehicle(rec.vehicleId);
                    if (data == null) continue;
                    var landscape = WorldStreamer.Instance?.Landscape;
                    var position = landscape != null ? landscape.RecoverSavedPosition(rec.position) : rec.position;
                    _playerSide.Add(VehicleFactory.Create(data, rec, VehicleMode.Owned, position, rec.rotY, _vehicleRoot));
                }
            }

            foreach (var p in Data.parkedVehicles)
            {
                if (garage != null && garage.BoughtFrom(p.id)) continue;
                var data = gm.Database.GetVehicle(p.vehicleId);
                if (data == null) continue;
                if (p.mode == "quest")
                {
                    SpawnQuestVehicle(p, data);
                    continue;
                }
                var mode = p.mode == "for_sale" ? VehicleMode.ForSale : VehicleMode.Locked;
                var rec = new OwnedVehicle { vehicleId = data.id, fuel = data.tankLiter * 0.25f, zustand = mode == VehicleMode.ForSale ? Mathf.Clamp(p.verkaufZustand, 0f, 100f) : 100f };
                var parked = VehicleFactory.Create(data, rec, mode, new Vector3(p.x, 0.05f, p.z), p.rotY, _vehicleRoot, p.id);
                if (mode == VehicleMode.ForSale) parked.PreisOverride = p.preis;
                _playerSide.Add(parked);
            }
        }

        /// <summary>
        /// Quest-Auto: vor und während der Quest am Fundort (abgeschlossen, Zustand und Tank aus traffic.json),
        /// nach der Quest am Rückgabeplatz mit Schild. Gefunden wird es über Vehicle.Interact.
        /// </summary>
        void SpawnQuestVehicle(ParkedVehicleData p, VehicleData data)
        {
            var quests = GameManager.Instance.Quests;
            var state = quests != null ? quests.GetState(p.questId) : null;
            bool done = state != null && state.status == Deutschland.Quests.QuestStatus.Completed;
            var rec = new OwnedVehicle
            {
                vehicleId = data.id,
                fuel = done ? data.tankLiter : (p.startFuel >= 0f ? Mathf.Min(p.startFuel, data.tankLiter) : data.tankLiter * 0.25f),
                zustand = done ? 100f : Mathf.Clamp(p.startZustand, 0f, 100f)
            };
            bool preview = p.id == "drachenschanze_pickup" && (state == null || state.status == Deutschland.Quests.QuestStatus.Locked);
            bool atGarage = done || preview;
            var pos = atGarage ? new Vector3(p.rueckgabeX, .05f, p.rueckgabeZ) : new Vector3(p.x, .05f, p.z);
            var v = VehicleFactory.Create(data, rec, VehicleMode.Locked, pos, atGarage ? p.rueckgabeRotY : p.rotY, _vehicleRoot, p.id);
            if (preview) _raengaPreview = v;
            else v.QuestId = p.questId;
            if (atGarage && !string.IsNullOrEmpty(p.rueckgabeLabel)) v.LabelOverride = p.rueckgabeLabel;
            _playerSide.Add(v);
        }

        void OnQuestsChanged()
        {
            if (_raengaPreview == null) return;
            var gm = GameManager.Instance;
            var data = System.Array.Find(Data.parkedVehicles, p => p.id == _raengaPreview.ParkedId);
            if (data == null || gm.Quests?.GetState(data.questId)?.status != Deutschland.Quests.QuestStatus.Active) return;
            var pickup = gm.Database.GetVehicle(data.vehicleId);
            if (pickup == null) return;
            _playerSide.Remove(_raengaPreview);
            _raengaPreview.gameObject.SetActive(false);
            Destroy(_raengaPreview.gameObject);
            _raengaPreview = null;
            SpawnQuestVehicle(data, pickup);
        }

        /// <summary>Quest fertig: geliehenes Quest-Auto aus der Garage nehmen und an den Rückgabeplatz stellen.</summary>
        void OnQuestFinished(string questId)
        {
            if (!_ready) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.Database == null) return;
            foreach (var p in Data.parkedVehicles)
            {
                if (p.mode != "quest" || p.questId != questId) continue;
                var data = gm.Database.GetVehicle(p.vehicleId);
                if (data == null) continue;
                // Sitzt man noch drin, erst aussteigen. Talk-Ziele gehen nur zu Fuß, aber sicher ist sicher.
                var driver = PlayerDriver.Instance;
                if (driver != null && driver.Current != null && driver.Current.ParkedId == p.id) driver.Exit();
                for (int i = _playerSide.Count - 1; i >= 0; i--)
                {
                    var v = _playerSide[i];
                    if (v != null && v.ParkedId == p.id)
                    {
                        Destroy(v.gameObject);
                        _playerSide.RemoveAt(i);
                    }
                }
                gm.Garage?.ReturnLoan(p.id);
                SpawnQuestVehicle(p, data);
            }
        }

        internal bool IsLoanParkedNear(string parkedId, Vector3 position, float radius)
        {
            foreach (var vehicle in _playerSide)
            {
                if (vehicle != null && vehicle.Record?.leihgabe == true && vehicle.ParkedId == parkedId
                    && !vehicle.IsPlayerDriven && (vehicle.transform.position - position).sqrMagnitude <= radius * radius)
                    return true;
            }
            return false;
        }

        public void RegisterOwned(Vehicle v)
        {
            if (!_playerSide.Contains(v)) _playerSide.Add(v);
        }

        /// <summary>Eigenes Auto verkauft (Autohandel): aus Garage und Welt nehmen.</summary>
        public void RemoveOwned(OwnedVehicle record)
        {
            if (record == null) return;
            GameManager.Instance?.Garage?.vehicles.Remove(record);
            for (int i = _playerSide.Count - 1; i >= 0; i--)
            {
                var v = _playerSide[i];
                if (v != null && v.Record == record)
                {
                    Destroy(v.gameObject);
                    _playerSide.RemoveAt(i);
                }
            }
        }

        /// <summary>Vor dem Speichern: Positionen der eigenen Autos in die Garage schreiben.</summary>
        public void WriteBackOwned()
        {
            foreach (var v in _playerSide)
                if (v != null && v.Mode == VehicleMode.Owned) v.WriteBack();
        }

        // ---------- KI-Verkehr ----------

        void SpawnAiTraffic()
        {
            int total = 0;
            foreach (var m in Data.aiMix) total += Mathf.Max(0, m.weight);
            if (total == 0) return;

            for (int i = 0; i < Data.settings.aiCarCount; i++)
            {
                int roll = Random.Range(0, total);
                VehicleData data = null;
                foreach (var m in Data.aiMix)
                {
                    roll -= Mathf.Max(0, m.weight);
                    if (roll < 0) { data = GameManager.Instance.Database.GetVehicle(m.vehicleId); break; }
                }
                if (data == null) continue;
                if (!FindFreeSpot(data.laenge, out var edge, out float t)) continue;

                var v = VehicleFactory.Create(data, null, VehicleMode.Ai, edge.LanePoint(t, Data.settings.laneOffset), Quaternion.LookRotation(edge.direction).eulerAngles.y, _vehicleRoot);
                v.Fuel = data.tankLiter; // Die KI tankt nie. Wie Taxifahrer.
                var ai = v.gameObject.AddComponent<TrafficCar>();
                ai.Init(Graph, edge);
                _ai.Add(ai);
            }
        }

        /// <summary>
        /// Zufällige offene Kante mit Platz: 14 m Abstand zu allen Autos, nicht direkt vor der Nase des Spielers,
        /// aber im Umkreis aiSpawnRadius (sonst verteilt sich der Verkehr über 4 × 4 km und keiner sieht ihn).
        /// </summary>
        internal bool FindFreeSpot(float length, out RoadGraph.Edge edge, out float t, float minDistance = 20f, float maxDistance = 0f)
        {
            edge = null;
            t = 0f;
            var player = WorldStreamer.FocusPosition();
            float radius = maxDistance > 0f ? maxDistance : Mathf.Max(minDistance + 50f, Data.settings.aiSpawnRadius);
            var near = Graph.edges.FindAll(e => !e.Closed && e.length >= 20f && !e.IsDrive && !e.IsPrivate &&
                e.Fits(length) && e.DistanceTo(player) < radius);
            if (near.Count == 0) return false;
            for (int attempt = 0; attempt < 40; attempt++)
            {
                var e = near[Random.Range(0, near.Count)];
                float margin = e.IsVillage || e.Id == VillageRoads.Main ? 9f / e.length : 0.05f;
                float tt = Random.Range(margin, 1f - margin);
                Vector3 p = e.LanePoint(tt, Data.settings.laneOffset);
                float d = Vector3.Distance(p, player);
                if (d < minDistance || d > radius) continue;
                if (HasVehicleNear(p, 14f)) continue;
                edge = e;
                t = tt;
                return true;
            }
            return false;
        }

        /// <summary>Setzt den Verkehr rund um einen Ort woandershin, z. B. vor einem Rennstart.</summary>
        internal void Raeumen(Vector3 ort, float radius)
        {
            foreach (var ai in _ai)
                if (ai != null && !ai.Crashed && Vector3.Distance(ai.transform.position, ort) < radius && FindFreeSpot(ai.Length, out var edge, out float t, radius + 20f))
                    ai.Respawn(edge, t);
        }

        bool HasVehicleNear(Vector3 p, float radius)
        {
            foreach (var a in _ai)
                if (a != null && Vector3.Distance(a.transform.position, p) < radius) return true;
            foreach (var v in _playerSide)
                if (v != null && Vector3.Distance(v.transform.position, p) < radius) return true;
            return false;
        }

        void Update()
        {
            if (!_ready) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.InCharacterSelect) return;

            UpdateAccidents();

            if (Time.time >= _nextJamCheck)
            {
                _nextJamCheck = Time.time + 2f;
                CheckJams();
            }

            if (Time.time >= _nextHousekeeping)
            {
                _nextHousekeeping = Time.time + 1f;
                Housekeeping();
                RollRandomAccident();
            }
        }

        /// <summary>Hängengebliebene oder runtergefallene KI-Autos woanders neu einsetzen.</summary>
        void Housekeeping()
        {
            foreach (var ai in _ai)
            {
                if (ai == null) continue;
                bool fell = ai.transform.position.y < -5f;
                bool stuck = ai.StuckSeconds > 40f && !ai.Crashed;
                // Phase 4: Wer sich zu weit vom Spieler entfernt hat, wird außer Sicht wieder in die Nähe gesetzt.
                bool far = !ai.Crashed && Vector3.Distance(ai.transform.position, WorldStreamer.FocusPosition()) > Data.settings.aiDespawnRadius;
                if ((fell || stuck || far) && FindFreeSpot(ai.Length, out var edge, out float t, Data.settings.aiMinSpawnDistance))
                    ai.Respawn(edge, t);
            }
        }

        // ---------- Unfälle ----------

        void RollRandomAccident()
        {
            float chancePerSecond = Data.settings.accidentChancePerMinute / 60f;
            if (_accidents.Count > 0 || Random.value > chancePerSecond) return;
            var candidates = _ai.FindAll(a => a != null && !a.Crashed && a.Edge != null && a.GetComponent<Vehicle>().SpeedMs > 5f);
            if (candidates.Count == 0) return;
            CreateAccident(candidates[Random.Range(0, candidates.Count)], announce: true);
        }

        void CreateAccident(TrafficCar car, bool announce)
        {
            var edges = Graph.EdgesById(car.Edge.Id);
            float duration = Data.settings.accidentDurationSeconds;
            car.Crash(duration);
            foreach (var e in edges) e.blockingAccidents++;

            // Warndreieck 12 m hinter dem Unfallauto.
            Vector3 behind = car.transform.position - car.transform.forward * 12f;
            behind.y = 0.4f;
            var marker = VehicleFactory.Prop(_propRoot, "Warndreieck", PrimitiveType.Cube, behind, new Vector3(0.6f, 0.6f, 0.1f), new Color(0.95f, 0.15f, 0.1f));
            marker.transform.rotation = car.transform.rotation;
            // Text an einem eigenen Objekt, damit ihn die Skalierung des Dreiecks nicht verzerrt.
            var label = new GameObject("Unfall Schild");
            label.transform.SetParent(_propRoot, false);
            label.transform.position = behind;
            VehicleFactory.Label(label, "UNFALL", 1.8f, new Color(1f, 0.5f, 0.3f));

            _accidents.Add(new Accident { car = car, edges = edges, marker = marker, label = label, until = Time.time + duration });
            if (announce && GameSettings.TrafficReports)
                GameEvents.RaiseSilentToast($"Verkehrsfunk: Unfall auf der {car.Edge.data.name}. {TrafficTexts.Pick(Data.texts.unfall, "")}");
        }

        void UpdateAccidents()
        {
            for (int i = _accidents.Count - 1; i >= 0; i--)
            {
                var a = _accidents[i];
                if (Time.time < a.until && a.car != null) continue;
                foreach (var e in a.edges) e.blockingAccidents = Mathf.Max(0, e.blockingAccidents - 1);
                if (a.marker != null) Destroy(a.marker);
                if (a.label != null) Destroy(a.label);
                _accidents.RemoveAt(i);
            }
        }

        /// <summary>Spieler-Auto ist mit etwas zusammengestoßen (aufgerufen von Vehicle).</summary>
        public void ReportPlayerCollision(Vehicle playerCar, Collision collision)
        {
            float impactKmh = 0f;
            Vector3 velocity = collision.relativeVelocity;
            for (int i = 0; i < collision.contactCount; i++)
            {
                var contact = collision.GetContact(i);
                // ContinuousSpeculative liefert auch Kontakte mit Abstand.
                if (contact.separation > 0f) continue;
                // Nur der Stoß senkrecht zur Fläche zählt, nicht die Fahrt entlang der Straße.
                float normalSpeed = Mathf.Abs(Vector3.Dot(velocity, contact.normal));
                impactKmh = Mathf.Max(impactKmh, normalSpeed * 3.6f);
            }
            if (impactKmh < Data.settings.accidentMinImpactKmh) return;

            playerCar.Zustand -= impactKmh * 0.5f;
            Audio.Sfx.Play("crash", Mathf.Clamp01(0.4f + impactKmh / 60f), 0.4f);
            var other = collision.collider.GetComponentInParent<Vehicle>();
            if (other == null) return;

            // Streifenwagen auf Verfolgung rempeln: Blechschaden ja, aber nicht jedes Mal ein neuer Unfallbericht.
            if (other.GetComponent<Law.Streifenwagen>() != null)
            {
                Law.Fahndung.Instance?.Rempler();
                return;
            }
            // Im Rennen gehört Drängeln dazu, da nimmt niemand die Personalien auf.
            if (other.GetComponent<Stadt.Rennfahrer>() != null) return;
            // Unter Mitspielern bleibt es beim Blechschaden.
            if (other.Mode == VehicleMode.Koop) return;

            var gm = GameManager.Instance;

            var ai = other.GetComponent<TrafficCar>();
            if (ai != null && !ai.Crashed) CreateAccident(ai, announce: false);
            other.Zustand -= impactKmh * 0.5f;

            // Schuld hat, wer schneller war. Grob, aber deutsch genug.
            bool playerAtFault = Mathf.Abs(playerCar.SpeedMs) >= Mathf.Abs(other.SpeedMs);
            string text = TrafficTexts.Pick(Data.texts.unfall, "Unfall!");
            if (!playerAtFault || gm == null || gm.Stats == null)
            {
                GameEvents.RaiseToast($"{text} Die Schuld liegt beim anderen. Glück gehabt.");
                return;
            }
            bool insured = gm.Garage != null && gm.Garage.insured && playerCar.Mode == VehicleMode.Owned;
            int cost = insured ? Data.settings.selbstbeteiligung : Data.settings.schadenOhneVersicherung;
            gm.Stats.AddMoney(-cost);
            GameEvents.RaiseToast(insured
                ? $"{text} Du warst schuld. Selbstbeteiligung: {cost} €."
                : $"{text} Du warst schuld und bist nicht versichert. Schaden: {cost} €. Autsch.");
            // Die Polizei nimmt den Unfall auf: Bußgeld, Punkt und ein Blick auf den Führerschein.
            var amt = Amt;
            if (amt != null)
            {
                amt.Ahnden("unfall", "Die Polizei nimmt den Unfall auf.");
                amt.FahrerPruefen(playerCar, gm.Database.Ordnung.texte.ohneFahrerlaubnisKontrolle);
            }
        }

        // ---------- Staus ----------

        void CheckJams()
        {
            if (!GameSettings.TrafficReports) return;
            if (Time.time - _lastJamAnnounce < Data.settings.jamAnnounceCooldown) return;
            var counted = new HashSet<string>();
            foreach (var e in Graph.edges)
            {
                if (counted.Contains(e.Id)) continue;
                counted.Add(e.Id);

                int slow = 0;
                bool tractor = false;
                var both = Graph.EdgesById(e.Id);
                foreach (var dirEdge in both)
                {
                    foreach (var v in dirEdge.occupants)
                    {
                        if (v == null) continue;
                        // Wer an der roten Ampel wartet, steht nicht im Stau. Offiziell.
                        var ai = v.GetComponent<TrafficCar>();
                        if (ai != null && ai.WaitingAtLight) continue;
                        if (v.SpeedKmh < Data.settings.jamSpeedKmh) slow++;
                        if (v.Data != null && v.Data.id == "traktor") tractor = true;
                    }
                }
                if (slow < Data.settings.jamMinCars) continue;

                string reason;
                if (e.blockingAccidents > 0) reason = "eines Unfalls";
                else if (e.constructionLimit > 0) reason = "einer Baustelle";
                else if (tractor) reason = "Traktor auf der Fahrbahn";
                else reason = TrafficTexts.Pick(Data.texts.stauGruende, "erhöhtem Verkehrsaufkommen");

                string template = TrafficTexts.Pick(Data.texts.stau, "Verkehrsfunk: Stau auf der {0} wegen {1}.");
                GameEvents.RaiseSilentToast(string.Format(template, e.data.name, reason));
                _lastJamAnnounce = Time.time;
                return;
            }
        }

        // ---------- Bußgelder ----------

        /// <summary>Bußgeldstelle (Phase 3): Katalog, Flensburg-Punkte, Führerschein. Null vor Spielstart.</summary>
        public Law.Bussgeldstelle Amt => GameManager.Instance != null ? GameManager.Instance.Ordnung : null;

        /// <summary>Tempolimit an der Position des Spieler-Autos (für die Tacho-Anzeige).</summary>
        public float SpeedLimitAt(Vector3 position, Vector3 direction) => Graph != null ? Graph.SpeedLimitAt(position, direction) : -1f;

        /// <summary>Straßenname an einer Position, leer abseits der Straßen.</summary>
        public string RoadNameAt(Vector3 position)
        {
            var e = Graph != null ? Graph.NearestEdge(position) : null;
            return e != null && e.DistanceTo(position) <= e.data.width ? e.data.name : "";
        }
    }
}
