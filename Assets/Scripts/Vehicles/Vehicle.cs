using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Player;
using Deutschland.Quests;
using Deutschland.Traffic;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Vehicles
{
    public enum VehicleMode
    {
        /// <summary>Gehört dem Spieler, Einsteigen mit E.</summary>
        Owned,
        /// <summary>Steht beim Händler, Kaufen mit E.</summary>
        ForSale,
        /// <summary>Fremdes Auto, nur ansehen. Deutschland vor GTA: Autos klauen gibt es nicht.</summary>
        Locked,
        /// <summary>Wird von der Verkehrs-KI gefahren.</summary>
        Ai,
        /// <summary>Fährt ein Mitspieler im Koop. Position und Tempo kommen aus dem Netz, man kann mitfahren.</summary>
        Koop
    }

    /// <summary>
    /// Ein Fahrzeug in der Welt. Arcade-Fahrphysik mit Rigidbody: Gas, Bremse/Rückwärts, Lenken, Handbremse.
    /// Wer fährt (Spieler oder KI), setzt die Eingaben. Boost ist nur für den Spieler.
    /// Verbraucht Sprit nach Strecke und wird bei Unfällen schlechter (Zustand).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Vehicle : Interactable
    {
        public VehicleData Data { get; private set; }
        public OwnedVehicle Record { get; private set; }
        public VehicleMode Mode { get; private set; }
        public string ParkedId { get; private set; }

        // ---------- Eingaben (vom Fahrer gesetzt) ----------
        [Range(0, 1)] public float Throttle;
        [Range(0, 1)] public float Brake;
        [Range(-1, 1)] public float Steer;
        public bool Handbrake;
        public bool BoostHeld { get; set; }
        /// <summary>Bremse im Stand legt den Rückwärtsgang ein. Für die KI aus.</summary>
        public bool AllowReverse = true;
        /// <summary>Zusätzliche Drehung im Stand, z. B. beim Wenden der KI in Sackgassen.</summary>
        public float ExtraYawPerSecond;
        /// <summary>Glätte durch Wetter, 0 = trocken, 1 = Glatteis. Setzt Alltag.Wetter, wirkt nur auf das Spielerauto.</summary>
        public static float Glaette;

        public bool IsPlayerDriven { get; private set; }

        /// <summary>Koop: der Mitspieler am Steuer.</summary>
        public Koop.Mitspieler Fahrer { get; set; }

        /// <summary>Koop: Werte für Räder, Bremslicht und Blinker aus dem Netz.</summary>
        public void Fernsteuern(float tempo, float lenkung, bool bremst)
        {
            SpeedMs = tempo;
            Steer = lenkung;
            Brake = bremst ? 1f : 0f;
        }

        /// <summary>Fahrschulwagen für die Prüfungsfahrt (Phase 3). Gehört nicht in die Garage.</summary>
        public bool IsExamVehicle { get; set; }

        /// <summary>Quest-Auto (traffic.json, mode "quest"): die Quest, in der man es findet.</summary>
        public string QuestId { get; set; }

        int _preisOverride;
        /// <summary>Händlerpreis aus traffic.json (parkedVehicles.preis). 0 = Listenpreis aus world.json.</summary>
        public int PreisOverride
        {
            get => _preisOverride;
            set { _preisOverride = value; UpdateTag(); }
        }

        /// <summary>Was das Auto beim Händler kostet.</summary>
        public int Kaufpreis => _preisOverride > 0 ? _preisOverride : (Data != null ? Data.kaufpreis : 0);

        /// <summary>Eigener Schildtext statt "Dein ..." oder "Zu verkaufen".</summary>
        public string LabelOverride
        {
            get => _labelOverride;
            set { _labelOverride = value; UpdateTag(); }
        }
        string _labelOverride;

        /// <summary>Geschwindigkeit in m/s, positiv = vorwärts.</summary>
        public float SpeedMs { get; private set; }
        public float SpeedKmh => Mathf.Abs(SpeedMs) * 3.6f;

        public float Fuel
        {
            get => Record != null ? Record.fuel : 0f;
            set { if (Record != null) Record.fuel = Mathf.Clamp(value, 0f, Data != null ? Data.tankLiter : value); }
        }

        public float Zustand
        {
            get => Record != null ? Record.zustand : 100f;
            set { if (Record != null) Record.zustand = Mathf.Clamp(value, 0f, 100f); }
        }

        public bool OutOfFuel => Fuel <= 0.001f;

        /// <summary>Höchstgeschwindigkeit in m/s. Ein schlechter Zustand kostet bis zur Hälfte.</summary>
        public float MaxSpeedMs => Data == null ? 0f : Data.maxSpeedKmh / 3.6f * (0.5f + 0.5f * Zustand / 100f) * (1f + 0.06f * Stufe("motor"));

        int Stufe(string teil) => Record != null ? Record.Stufe(teil) : 0;

        public float Length => Data != null ? Data.laenge : 4f;
        public float Width => Data != null ? Data.breite : 1.8f;

        Rigidbody _rb;
        NameTag _tag;
        const float MaxReverseMs = 5f;

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
        }

        public void Setup(VehicleData data, OwnedVehicle record, VehicleMode mode, string parkedId = null)
        {
            Data = data;
            Record = record;
            // Gekaufte und geliehene Autos aus dem Spielstand behalten ihre ID aus traffic.json.
            ParkedId = !string.IsNullOrEmpty(parkedId) ? parkedId : record?.boughtFromParkedId;
            SetMode(mode);
        }

        public void SetMode(VehicleMode mode)
        {
            Mode = mode;
            AllowReverse = mode != VehicleMode.Ai;
            UpdateTag();
        }

        void UpdateTag()
        {
            string text = null;
            if (!string.IsNullOrEmpty(_labelOverride)) text = IsPlayerDriven ? "" : _labelOverride;
            else if (Mode == VehicleMode.ForSale && Data != null) text = $"Zu verkaufen\n{Data.name}: {Kaufpreis:N0} €\nZustand {Zustand:0} %";
            else if (Mode == VehicleMode.Owned && Data != null && !IsPlayerDriven) text = Record != null && Record.leihgabe ? $"Geliehen: {Data.name}" : $"Dein {Data.name}";

            if (string.IsNullOrEmpty(text))
            {
                if (_tag != null) _tag.SetText("");
                return;
            }
            if (_tag == null)
            {
                _tag = gameObject.AddComponent<NameTag>();
                _tag.height = (Data != null ? Data.hoehe : 1.5f) + 1.2f;
                _tag.color = Mode == VehicleMode.ForSale ? new Color(1f, 0.85f, 0.3f) : Color.white;
            }
            _tag.color = Mode == VehicleMode.ForSale ? new Color(1f, 0.85f, 0.3f) : Color.white;
            _tag.SetText(text);
        }

        public void SetPlayerDriven(bool driven)
        {
            IsPlayerDriven = driven;
            if (!driven)
            {
                Throttle = 0;
                Brake = 0;
                Steer = 0;
                Handbrake = true;
                BoostHeld = false;
            }
            else Handbrake = false;
            UpdateTag();
        }

        // ---------- Interaktion ----------

        public override bool CanInteract => base.CanInteract && Mode != VehicleMode.Ai && !IsPlayerDriven;

        public override string Prompt
        {
            get
            {
                if (Data == null) return "Fahrzeug";
                switch (Mode)
                {
                    case VehicleMode.Owned: return $"Einsteigen ({Data.name})";
                    case VehicleMode.Koop: return $"Bei {Fahrer.Stand.name} mitfahren";
                    case VehicleMode.ForSale: return $"{Data.name} kaufen für {Kaufpreis:N0} € (Zustand {Zustand:0} %)";
                    default: return WaitingToBeFound ? $"{Data.name} sicherstellen" : $"{Data.name} ansehen";
                }
            }
        }

        public override void Interact(PlayerInteractor player)
        {
            if (Data == null) return;
            switch (Mode)
            {
                case VehicleMode.Owned:
                    var driver = player.GetComponent<PlayerDriver>();
                    if (driver != null) driver.Enter(this);
                    break;
                case VehicleMode.Koop:
                    Koop.KoopManager.Instance?.Mitfahren(Fahrer);
                    break;
                case VehicleMode.ForSale:
                    TryBuy();
                    break;
                default:
                    if (WaitingToBeFound)
                    {
                        TakeAsLoan();
                        break;
                    }
                    string hint = Data.id == "polizei" ? "Polizeiauto. Finger weg, das gibt nur Ärger." :
                                  Data.id == "taxi" ? "Taxi. Der Fahrer macht gerade Pause. Seit 2017." : Data.beschreibung;
                    GameEvents.RaiseToast($"{Data.name}: {hint}");
                    break;
            }
        }

        /// <summary>True, wenn das Quest-Auto gerade gesucht wird (aktuelles Ziel "gefunden:" + ParkedId).</summary>
        bool WaitingToBeFound
        {
            get
            {
                if (string.IsNullOrEmpty(QuestId) || Mode != VehicleMode.Locked) return false;
                var gm = GameManager.Instance;
                var quest = gm != null && gm.Database != null ? gm.Database.GetQuest(QuestId) : null;
                if (quest == null || gm.Quests == null) return false;
                var state = gm.Quests.GetState(QuestId);
                if (state == null || state.status != QuestStatus.Active) return false;
                var obj = gm.Quests.CurrentObjective(quest);
                return obj != null && obj.type == "interact" && obj.targetId == QuestVehicleEvents.Gefunden + ParkedId;
            }
        }

        /// <summary>
        /// Quest-Auto gefunden: Es kommt als Leihgabe in die Garage (ohne laufende Kosten),
        /// damit man es fahren, reparieren und tanken kann und es im Spielstand bleibt.
        /// </summary>
        void TakeAsLoan()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Garage == null) return;
            var record = new OwnedVehicle
            {
                instanceId = Garage.NewId(),
                vehicleId = Data.id,
                fuel = Record != null ? Record.fuel : 0f,
                zustand = Record != null ? Record.zustand : 100f,
                boughtFromParkedId = ParkedId,
                leihgabe = true,
                // Mr. Geils Plakette gilt noch, sonst zahlt man beim TÖV seine Strafe.
                toevBis = (gm.Ordnung != null ? gm.Ordnung.Jetzt : 0f) + gm.Database.Ordnung.toev.intervallMonate * gm.Database.Ordnung.monatSekunden
            };
            gm.Garage.vehicles.Add(record);
            Record = record;
            SetMode(VehicleMode.Owned);
            LabelOverride = null;
            if (TrafficManager.Instance != null) TrafficManager.Instance.RegisterOwned(this);
            GameEvents.RaiseInteracted(QuestVehicleEvents.Gefunden + ParkedId);
        }

        void TryBuy()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Stats == null || gm.Garage == null) return;
            int preis = Kaufpreis;
            if (gm.Stats.kontostand < preis)
            {
                GameEvents.RaiseToast($"Zu teuer. Dir fehlen {preis - gm.Stats.kontostand:N0} €. Vielleicht erst mal Kleinanzeigen?");
                return;
            }
            gm.Stats.AddMoney(-preis);
            var record = new OwnedVehicle
            {
                instanceId = Garage.NewId(),
                vehicleId = Data.id,
                fuel = Record != null ? Record.fuel : Data.tankLiter * 0.25f,
                zustand = Record != null ? Record.zustand : 100f,
                boughtFromParkedId = ParkedId,
                // Gebrauchtwagen vom Händler: frischer TÖV, sagt der Händler.
                toevBis = (gm.Ordnung != null ? gm.Ordnung.Jetzt : 0f) + gm.Database.Ordnung.toev.intervallMonate * gm.Database.Ordnung.monatSekunden
            };
            gm.Garage.vehicles.Add(record);
            Record = record;
            SetMode(VehicleMode.Owned);
            GameEvents.RaiseToast($"Gekauft: {Data.name}! Laufende Kosten: Versicherung {Data.versicherung} €, Wartung {Data.wartung} € pro Monat.");
            if (TrafficManager.Instance != null) TrafficManager.Instance.RegisterOwned(this);
        }

        // ---------- Physik ----------

        void FixedUpdate()
        {
            if (Data == null || Mode == VehicleMode.Koop) return;
            float dt = Time.fixedDeltaTime;
            Vector3 forward = transform.forward;
            Vector3 velocity = _rb.linearVelocity;
            float speed = Vector3.Dot(velocity, forward);
            bool engine = !OutOfFuel;
            bool boosting = IsPlayerDriven && BoostHeld && engine && Throttle > 0.01f
                && Brake <= 0.01f && !Handbrake && speed >= 0f;
            float maxSpeed = MaxSpeedMs * (boosting ? 1.2f : 1f);
            float acceleration = Data.beschleunigung * (boosting ? 1.5f : 1f) * (1f + 0.15f * Stufe("motor"));
            float bremskraft = 9f * (1f + 0.2f * Stufe("bremsen"));
            // Nach Loslassen des Boosts baut der Rollwiderstand das zusätzliche Tempo ab.
            float speedCap = IsPlayerDriven ? Mathf.Max(maxSpeed, speed) : maxSpeed;

            float accel = 0f;
            float brakeDecel = 0f;

            if (engine && Throttle > 0.01f)
            {
                if (speed < -0.3f) brakeDecel = bremskraft * Throttle; // erst bremsen, dann vorwärts
                else accel = Throttle * acceleration * Mathf.Clamp01(1f - speed / Mathf.Max(0.1f, maxSpeed));
            }
            if (Brake > 0.01f)
            {
                if (speed > 0.5f) brakeDecel = Mathf.Max(brakeDecel, bremskraft * Brake);
                else if (AllowReverse && engine) accel -= Brake * Data.beschleunigung * 0.6f * Mathf.Clamp01(1f + speed / MaxReverseMs);
                else brakeDecel = Mathf.Max(brakeDecel, 9f);
            }
            if (Handbrake)
            {
                brakeDecel = Mathf.Max(brakeDecel, 12f);
                accel = 0f;
            }

            // Glätte: längere Bremswege, schwammige Lenkung, Auto zieht leicht zur Seite.
            int reifen = Stufe("reifen");
            float glatt = IsPlayerDriven ? Mathf.Clamp01(Glaette) * (1f - 0.3f * reifen) : 0f;
            if (glatt > 0f)
            {
                brakeDecel *= 1f - 0.65f * glatt;
                accel *= 1f - 0.3f * glatt;
            }

            speed += accel * dt;
            // Rollwiderstand, wenn niemand Gas gibt, plus Bremse.
            float drop = (brakeDecel + (Mathf.Abs(accel) < 0.001f ? 0.8f : 0f)) * dt;
            if (drop > 0f) speed = Mathf.Abs(speed) <= drop ? 0f : speed - Mathf.Sign(speed) * drop;
            speed = Mathf.Clamp(speed, -MaxReverseMs, Mathf.Max(speedCap, 0.1f));

            // Lenken: langsam wendig, schnell träge. Im Stand dreht nichts (außer beim KI-Wenden).
            float speedFactor = Mathf.Clamp01(Mathf.Abs(speed) / 4f);
            float steerDegPerSecond = Mathf.Lerp(95f, 35f, Mathf.Clamp01(Mathf.Abs(speed) / 30f)) * (1f + 0.1f * reifen);
            float yaw = Steer * steerDegPerSecond * speedFactor * Mathf.Sign(speed) * (1f - 0.45f * glatt) + ExtraYawPerSecond;
            if (glatt > 0.5f && Mathf.Abs(speed) > 8f) yaw += (Mathf.PerlinNoise(Time.time * 0.7f, 0.3f) - 0.5f) * 30f * glatt;
            if (Mathf.Abs(yaw) > 0.01f)
                _rb.MoveRotation(_rb.rotation * Quaternion.Euler(0f, yaw * dt, 0f));

            // Arcade: kein seitliches Rutschen, Schwerkraft bleibt.
            _rb.linearVelocity = forward * speed + Vector3.up * Mathf.Min(velocity.y, 0.5f);
            SpeedMs = speed;

            if (engine && Mathf.Abs(speed) > 0.1f)
            {
                bool wasEmpty = OutOfFuel;
                Fuel -= Mathf.Abs(speed) * dt * Data.verbrauchL100km / 100000f;
                if (!wasEmpty && OutOfFuel && IsPlayerDriven)
                    GameEvents.RaiseToast(TrafficTexts.Pick(GameManager.Instance != null ? GameManager.Instance.Database.Traffic.texts.liegengeblieben : null,
                        $"Tank leer. [{KeyBindings.Label(GameKey.BreakdownHelp)}] Pannenhilfe rufen."));
            }
        }

        void OnCollisionEnter(Collision collision)
        {
            if (!IsPlayerDriven || TrafficManager.Instance == null) return;
            TrafficManager.Instance.ReportPlayerCollision(this, collision);
        }

        /// <summary>Sofort versetzen, z. B. beim Spawnen oder Respawnen.</summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            _rb.position = position;
            _rb.rotation = rotation;
            transform.SetPositionAndRotation(position, rotation);
            SpeedMs = 0f;
        }

        /// <summary>Position und Drehung zurück in den Datensatz schreiben (vor dem Speichern).</summary>
        public void WriteBack()
        {
            if (Record == null) return;
            Record.position = transform.position;
            Record.rotY = transform.eulerAngles.y;
        }
    }
}
