using System.Collections;
using System.Collections.Generic;
using Deutschland.Characters;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Player;
using Deutschland.Vehicles;
using UnityEngine;

namespace Deutschland.Traffic
{
    /// <summary>
    /// Polizeikontrolle am Straßenrand. Ist zeitweise besetzt (activeSeconds / pauseSeconds).
    /// Fährt der Spieler durch, während sie besetzt ist, wird er rausgewunken und kontrolliert:
    /// Versicherung und Zustand des Autos. Wer mit über 60 km/h durchrauscht, hat die Kontrolle durchbrochen.
    /// Führerschein und Flensburg-Punkte kommen laut Roadmap erst in Phase 3.
    /// </summary>
    public class PoliceCheck : MonoBehaviour
    {
        public PoliceCheckData data;
        public RoadGraph.Edge edge;

        public bool Active { get; private set; }

        float _timer;
        bool _checkedThisShift;
        bool _running;
        Vector3 _roadPoint;
        GameObject _officer, _kelle;

        public void Init(PoliceCheckData checkData, RoadGraph.Edge roadEdge)
        {
            data = checkData;
            edge = roadEdge;
            _roadPoint = new Vector3(data.x, 0f, data.z);
            Vector3 right = Vector3.Cross(Vector3.up, edge.direction);
            Vector3 side = _roadPoint + right * (edge.data.width * 0.5f + 1f);
            transform.position = side;

            _officer = new GameObject("Polizist");
            _officer.transform.SetParent(transform, false);
            _officer.transform.SetPositionAndRotation(side + Vector3.up, Quaternion.LookRotation(-right));
            _officer.AddComponent<CapsuleCollider>();
            FigurRig.Attach(_officer, "security", false);
            _kelle = VehicleFactory.Prop(transform, "Kelle", PrimitiveType.Cylinder, side + Vector3.up * 1.9f - right * 0.5f, new Vector3(0.4f, 0.03f, 0.4f), new Color(0.9f, 0.1f, 0.1f));
            _kelle.transform.rotation = Quaternion.LookRotation(Vector3.up, -right);
            VehicleFactory.Label(gameObject, "POLIZEI – KONTROLLE", 2.8f, new Color(0.5f, 0.7f, 1f));

            // Zufällig versetzt, damit nicht alle Kontrollen gleichzeitig besetzt sind.
            _timer = Random.Range(0f, data.activeSeconds + data.pauseSeconds);
            SetActive(_timer < data.activeSeconds);
        }

        void SetActive(bool active)
        {
            if (active && !Active) Audio.Sfx.PlayAt("sirene", transform.position, 0.8f, 5f);
            Active = active;
            if (!active) _checkedThisShift = false;
            if (_officer != null) _officer.SetActive(active);
            if (_kelle != null) _kelle.SetActive(active);
        }

        void Update()
        {
            _timer += Time.deltaTime;
            float cycle = data.activeSeconds + data.pauseSeconds;
            if (_timer >= cycle) _timer -= cycle;
            bool shouldBeActive = _timer < data.activeSeconds;
            if (shouldBeActive != Active && !_running) SetActive(shouldBeActive);

            if (!Active || _running || _checkedThisShift) return;
            var tm = TrafficManager.Instance;
            var car = tm != null ? tm.PlayerVehicle : null;
            if (car == null || Stadt.Rennen.FreieFahrt) return;
            Vector3 p = car.transform.position;
            p.y = 0f;
            if (Vector3.Distance(p, _roadPoint) > 9f) return;

            _checkedThisShift = true;
            if (car.SpeedKmh > 60f)
            {
                tm.Amt?.Ahnden("kontrolle_durchbrochen", "Polizeikontrolle durchbrochen! Der Beamte notiert das Kennzeichen.");
                return;
            }
            // Wer gesucht wird, wird hier nicht kontrolliert, sondern gefasst.
            if (Law.Fahndung.Instance != null && Law.Fahndung.Instance.Stufe > 0)
            {
                if (PlayerDriver.Instance != null) PlayerDriver.Instance.ForceStop(3f);
                Law.Fahndung.Instance.Gefasst(false);
                return;
            }
            StartCoroutine(RunCheck(car, tm));
        }

        IEnumerator RunCheck(Vehicle car, TrafficManager tm)
        {
            _running = true;
            var driver = PlayerDriver.Instance;
            if (driver != null) driver.ForceStop(5f);
            GameEvents.RaiseToast(TrafficTexts.Pick(tm.Data.texts.kontrolleStart, "Allgemeine Verkehrskontrolle."));
            yield return new WaitForSeconds(2.5f);

            var gm = GameManager.Instance;
            var amt = tm.Amt;
            var o = gm != null ? gm.Database.Ordnung : null;
            var findings = new List<string>();

            // Phase 3: zuerst der Führerschein.
            if (amt != null && car != null && !amt.DarfFahren(car.Data, out _))
            {
                amt.FahrerPruefen(car, o.texte.ohneFahrerlaubnisKontrolle);
                findings.Add("Führerschein");
            }
            if (gm != null && gm.Garage != null && !gm.Garage.insured && car != null && !car.IsExamVehicle)
            {
                amt?.Ahnden("ohne_versicherung", "Keine gültige Versicherung!");
                findings.Add("Versicherung");
            }
            if (car != null && car.Zustand < 30f)
            {
                // Kulanz ab hohem Alman-Level oder als Vertrauter der Polizei (Phase 5).
                if (gm != null && o != null && (gm.Stats.almanLevel >= o.fahrschule.almanKulanzAb || Factions.FactionSystem.HasPerk("kontrolle_kulanz")))
                    GameEvents.RaiseToast($"Mängel am Auto. {o.texte.kulanz}");
                else
                    amt?.Ahnden("maengel", "Mängelbericht: Bremsen quietschen, Auspuff hängt am Draht.");
                findings.Add("Mängel");
            }
            // TÖV-Plakette überzogen?
            if (amt != null && car != null && car.Mode == VehicleMode.Owned && !car.IsExamVehicle)
            {
                float monate = Law.ToevStation.MonateUeberzogen(car.Record, amt);
                string verstoss = o.toev.Verstoss(monate);
                if (verstoss != null)
                {
                    string hinweis = string.IsNullOrEmpty(o.texte.toevUeberzogen) ? "TÖV-Plakette abgelaufen!" : string.Format(o.texte.toevUeberzogen, Mathf.FloorToInt(monate));
                    amt.Ahnden(verstoss, hinweis);
                    findings.Add("TÖV");
                }
                else if (monate > 0f)
                {
                    GameEvents.RaiseToast("Ihre TÖV-Plakette ist abgelaufen. Noch ist es nicht teuer. Noch.");
                }
            }
            if (findings.Count == 0)
            {
                string ok = TrafficTexts.Pick(tm.Data.texts.kontrolleOk, "Alles in Ordnung. Gute Fahrt.");
                if (gm != null && gm.Stats != null && gm.Stats.bussgelder > 0)
                    ok += $" Ach, und Sie haben noch {gm.Stats.bussgelder:N0} € offene Bußgelder. [P] bezahlen.";
                GameEvents.RaiseToast(ok);
                if (gm != null && gm.Stats != null) gm.Stats.AddAlman(1);
            }
            yield return new WaitForSeconds(1.5f);
            _running = false;
        }
    }
}
