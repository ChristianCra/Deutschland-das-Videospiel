using Deutschland.Core;
using Deutschland.Dialogue;
using Deutschland.Law;
using Deutschland.Traffic;
using Deutschland.UI;
using Deutschland.Vehicles;
using UnityEngine;

namespace Deutschland.Player
{
    /// <summary>
    /// Ein- und Aussteigen und das Fahren selbst. Sitzt auf der Spielfigur.
    /// Im Auto: WASD fahren, Leertaste Handbremse, E aussteigen (nur fast im Stand),
    /// Shift für Boost, T tanken an der Tankstelle, R Pannenhilfe bei leerem Tank.
    /// </summary>
    public class PlayerDriver : MonoBehaviour
    {
        public static PlayerDriver Instance { get; private set; }

        public Vehicle Current { get; private set; }
        public bool IsDriving => Current != null;
        /// <summary>True im Frame des Ein- oder Aussteigens, damit E nicht doppelt zählt.</summary>
        public bool ChangedThisFrame => Time.frameCount == _changedFrame;

        PlayerController _controller;
        CharacterController _cc;
        Renderer[] _renderers;
        TopDownCamera _camera;
        int _changedFrame = -1;
        float _forcedStopUntil;
        float _nextHint;

        void Awake()
        {
            Instance = this;
            _controller = GetComponent<PlayerController>();
            _cc = GetComponent<CharacterController>();
            _renderers = GetComponentsInChildren<Renderer>(true);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            if (Camera.main != null) _camera = Camera.main.GetComponent<TopDownCamera>();
        }

        public void Enter(Vehicle vehicle)
        {
            if (vehicle == null || IsDriving || ChangedThisFrame) return;
            Current = vehicle;
            Audio.Sfx.Play("tuer", 0.8f, 0.3f);
            _changedFrame = Time.frameCount;

            if (_controller != null)
            {
                _controller.InputLocked = true;
                _controller.enabled = false;
            }
            if (_cc != null) _cc.enabled = false;
            // Nur sichtbare Teile merken: ein eigenes Figurenmodell versteckt die Platzhalter-Kapsel dauerhaft.
            _renderers = System.Array.FindAll(GetComponentsInChildren<Renderer>(true), r => r != null && r.enabled);
            foreach (var r in _renderers) if (r != null) r.enabled = false;
            transform.SetParent(vehicle.transform, false);
            transform.localPosition = Vector3.up;
            transform.localRotation = Quaternion.identity;

            vehicle.SetPlayerDriven(true);
            if (_camera != null) _camera.target = vehicle.transform;
            if (HUD.Instance != null) HUD.Instance.SetPrompt(null);

            string fuel = vehicle.OutOfFuel ? " Der Tank ist leer." : "";
            GameEvents.RaiseToast($"Eingestiegen: {vehicle.Data.name}. Spiegel einstellen, anschnallen, losfahren.{fuel}");

            // Phase 3: Führerschein. Fahren geht trotzdem, erwischt werden kostet.
            var gm = GameManager.Instance;
            if (gm != null && gm.Ordnung != null && !vehicle.IsExamVehicle && !gm.Ordnung.DarfFahren(vehicle.Data, out _))
            {
                string text = gm.Database.Ordnung.texte.einsteigenOhne;
                GameEvents.RaiseToast(string.IsNullOrEmpty(text) ? "Du hast keinen gültigen Führerschein für dieses Fahrzeug." : text);
            }
        }

        /// <summary>Aussteigen. force = auch in voller Fahrt (beim Laden oder Neustart).</summary>
        public void Exit(bool force = false)
        {
            if (!IsDriving) return;
            if (!force && (Current.SpeedKmh > 8f || ChangedThisFrame))
            {
                if (Time.time > _nextHint)
                {
                    GameEvents.RaiseToast("Erst anhalten. Aus dem fahrenden Auto springen ist hier nicht erlaubt.");
                    _nextHint = Time.time + 2f;
                }
                return;
            }

            var vehicle = Current;
            if (!force) Audio.Sfx.Play("tuer", 0.8f, 0.3f);
            Vector3 exitPos = ExitPosition();
            Current = null;
            _changedFrame = Time.frameCount;

            vehicle.SetPlayerDriven(false);
            transform.SetParent(null, true);
            transform.SetPositionAndRotation(exitPos, Quaternion.Euler(0f, vehicle.transform.eulerAngles.y, 0f));
            foreach (var r in _renderers) if (r != null) r.enabled = true;
            if (_cc != null) _cc.enabled = true;
            if (_controller != null)
            {
                _controller.enabled = true;
                var gm = GameManager.Instance;
                _controller.InputLocked = gm == null || gm.InCharacterSelect;
            }
            if (_camera != null)
            {
                _camera.target = transform;
                _camera.zoom = 1f;
            }
            if (HUD.Instance != null) HUD.Instance.SetVehicleInfo(null);
        }

        public Vector3 ExitPosition() => Current == null ? transform.position : FreierPlatz(Current);

        /// <summary>Freier Platz neben dem Auto: links (Fahrerseite), sonst rechts, sonst dahinter.</summary>
        public static Vector3 FreierPlatz(Vehicle auto)
        {
            var t = auto.transform;
            float side = auto.Width * 0.5f + 0.9f;
            Vector3 basePos = new Vector3(t.position.x, 1.05f, t.position.z);
            Vector3[] candidates =
            {
                basePos - t.right * side,
                basePos + t.right * side,
                basePos - t.forward * (auto.Length * 0.5f + 1f),
                basePos + t.forward * (auto.Length * 0.5f + 1f)
            };
            foreach (var c in candidates)
            {
                if (!Physics.CheckCapsule(c + Vector3.down * 0.5f, c + Vector3.up * 0.5f, 0.45f, ~0, QueryTriggerInteraction.Ignore))
                    return c;
            }
            return basePos + Vector3.up * 2f;
        }

        /// <summary>Hält das Auto für ein paar Sekunden an, z. B. bei einer Polizeikontrolle.</summary>
        public void ForceStop(float seconds) => _forcedStopUntil = Time.time + seconds;

        void Update()
        {
            if (!IsDriving) return;
            var v = Current;

            var gm = GameManager.Instance;
            bool blocked = gm == null || gm.InCharacterSelect || gm.Paused || (DialogueManager.Instance != null && DialogueManager.Instance.BlocksInput);
            bool forced = Time.time < _forcedStopUntil;
            v.BoostHeld = !blocked && !forced && InputReader.VehicleBoostHeld;

            if (blocked || forced)
            {
                v.Throttle = 0f;
                v.Brake = 1f;
                v.Steer = 0f;
                v.Handbrake = forced;
            }
            else
            {
                Vector2 move = InputReader.Move;
                v.Throttle = Mathf.Max(0f, move.y);
                v.Brake = Mathf.Max(0f, -move.y);
                v.Steer = move.x;
                v.Handbrake = InputReader.HandbrakeHeld;

                if (InputReader.InteractPressed && !ChangedThisFrame) Exit();
                if (!IsDriving) return;
                if (InputReader.RefuelPressed) TryRefuel(v);
                if (InputReader.BreakdownHelpPressed) TryBreakdownHelp(v, gm);
            }

            if (_camera != null) _camera.zoom = Mathf.Lerp(_camera.zoom, 1f + Mathf.Clamp01(v.SpeedKmh / 120f) * 0.8f, Time.deltaTime * 2f);
            UpdateHud(v, gm);
        }

        void TryRefuel(Vehicle v)
        {
            // [T] ist die Stations-Taste: an der Tankstelle tanken, beim TÖV prüfen lassen, in der Werkstatt reparieren.
            var werkstatt = Stadt.Werkstatt.At(v.transform.position);
            if (werkstatt != null)
            {
                if (v.SpeedKmh > 2f) GameEvents.RaiseToast("Erst anhalten. Der Meister legt sich nicht vor fahrende Autos.");
                else werkstatt.Reparieren(v);
                return;
            }
            var toev = ToevStation.At(v.transform.position);
            if (toev != null)
            {
                if (v.SpeedKmh > 2f) GameEvents.RaiseToast("Erst anhalten. Der Prüfer springt nicht auf fahrende Autos.");
                else toev.Pruefen(v);
                return;
            }
            var rennen = Stadt.Rennstart.At(v.transform.position);
            if (rennen != null)
            {
                if (v.SpeedKmh > 2f) GameEvents.RaiseToast("Erst anhalten, dann anmelden. Fliegende Starts kosten extra.");
                else rennen.Anmelden(v);
                return;
            }
            var station = GasStation.At(v.transform.position);
            if (station == null)
            {
                GameEvents.RaiseToast("Hier ist keine Tankstelle. Nur ein Schild mit Preisen von gestern.");
                return;
            }
            if (v.SpeedKmh > 2f)
            {
                GameEvents.RaiseToast("Erst anhalten, dann tanken.");
                return;
            }
            string result = station.Refuel(v);
            if (!string.IsNullOrEmpty(result)) GameEvents.RaiseToast(result);
        }

        void TryBreakdownHelp(Vehicle v, GameManager gm)
        {
            if (!v.OutOfFuel)
            {
                GameEvents.RaiseToast("Pannenhilfe? Dein Auto fährt doch. Der Gelbe Engel ist beleidigt.");
                return;
            }
            var s = gm.Database.Traffic.settings;
            gm.Stats.AddMoney(-s.pannenhilfeKosten);
            v.Fuel += s.pannenhilfeLiter;
            GameEvents.RaiseToast($"Pannenhilfe war da: {s.pannenhilfeLiter:0} L im Kanister, {s.pannenhilfeKosten} €. Und ein Vortrag über Tankanzeigen.");
        }

        void UpdateHud(Vehicle v, GameManager gm)
        {
            var hud = HUD.Instance;
            if (hud == null || gm == null) return;
            var tm = TrafficManager.Instance;
            float limit = tm != null ? tm.SpeedLimitAt(v.transform.position, v.transform.forward) : -1f;
            var info = new VehicleHud
            {
                name = v.Data.name,
                speedKmh = v.SpeedKmh,
                limit = limit,
                tooFast = limit > 0 && v.SpeedKmh > limit + 3f,
                fuel01 = v.Data.tankLiter > 0 ? v.Fuel / v.Data.tankLiter : 0f,
                fuelText = $"{v.Fuel:0.0} / {v.Data.tankLiter:0} L",
                zustand01 = v.Zustand / 100f,
                insured = gm.Garage == null || gm.Garage.insured,
                road = tm != null ? tm.RoadNameAt(v.transform.position) : null
            };
            if (gm.Ordnung != null && v.Record != null && v.Mode == VehicleMode.Owned && !v.IsExamVehicle)
            {
                float rest = v.Record.toevBis - gm.Ordnung.Jetzt;
                info.warnToev = rest <= 0;
                info.toevText = rest > 0
                    ? $"TÖV noch {Mathf.FloorToInt(rest / gm.Ordnung.Monat)} Monate"
                    : $"TÖV seit {Mathf.FloorToInt(-rest / gm.Ordnung.Monat)} Monaten fällig";
            }
            if (gm.Ordnung != null && !v.IsExamVehicle && !gm.Ordnung.DarfFahren(v.Data, out _))
                info.warning = "Ohne gültige Fahrerlaubnis!";
            hud.SetVehicle(info);

            var station = GasStation.At(v.transform.position);
            var werkstattHier = Stadt.Werkstatt.At(v.transform.position);
            if (werkstattHier != null)
                hud.SetPrompt($"[{KeyBindings.Label(GameKey.Refuel)}] {werkstattHier.Data.name}: Reparatur und Tuning (Zustand {v.Zustand:0} %)");
            else if (ToevStation.At(v.transform.position) != null)
                hud.SetPrompt($"[{KeyBindings.Label(GameKey.Refuel)}] Hauptuntersuchung beim TÖV ({gm.Database.Ordnung.toev.kosten} €)");
            else if (Stadt.Rennstart.At(v.transform.position) is { } rennen)
                hud.SetPrompt($"[{KeyBindings.Label(GameKey.Refuel)}] {rennen.Prompt}");
            else if (station != null)
            {
                float price = station.PriceFor(v.Data.kraftstoff);
                float missing = v.Data.tankLiter - v.Fuel;
                hud.SetPrompt($"[{KeyBindings.Label(GameKey.Refuel)}] Volltanken: {missing:0.0} L × {Format.Price(price)} ≈ {Mathf.CeilToInt(missing * price)} €");
            }
            else if (v.OutOfFuel) hud.SetPrompt($"[{KeyBindings.Label(GameKey.BreakdownHelp)}] Pannenhilfe rufen ({gm.Database.Traffic.settings.pannenhilfeKosten} €)");
            else hud.SetPrompt(v.SpeedKmh < 8f ? $"[{KeyBindings.Label(GameKey.Interact)}] Aussteigen" : null);
        }
    }
}
