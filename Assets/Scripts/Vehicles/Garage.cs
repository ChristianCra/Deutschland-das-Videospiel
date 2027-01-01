using System;
using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Stats;
using UnityEngine;

namespace Deutschland.Vehicles
{
    /// <summary>
    /// Zustand eines einzelnen Fahrzeugs. Für eigene Autos steht es in der Garage und damit im Spielstand,
    /// KI-Autos bekommen einen Wegwerf-Datensatz.
    /// </summary>
    [Serializable]
    public class OwnedVehicle
    {
        public string instanceId;
        public string vehicleId;
        public float fuel;
        /// <summary>0 bis 100. Unter 30 gibt es bei der Polizeikontrolle einen Mängelbericht.</summary>
        public float zustand = 100f;
        public Vector3 position;
        public float rotY;
        /// <summary>ID aus traffic.json → parkedVehicles, wenn das Auto beim Händler gekauft wurde.</summary>
        public string boughtFromParkedId;
        /// <summary>Spielzeit (Bussgeldstelle.Jetzt), bis zu der die TÖV-Plakette gilt (Phase 3).</summary>
        public float toevBis;
        /// <summary>Geliehen (Quest-Auto): keine Versicherung, keine Wartung, verschwindet nach der Quest.</summary>
        public bool leihgabe;
        /// <summary>Lackfarbe aus der Werkstatt (#RRGGBB). Leer = wie ab Werk.</summary>
        public string lack;
        /// <summary>Eingebaute Teile aus stadt.json → tuning. Mehrfach dieselbe ID = höhere Stufe.</summary>
        public List<string> tuning = new List<string>();

        public int Stufe(string teil)
        {
            int n = 0;
            foreach (var t in tuning) if (t == teil) n++;
            return n;
        }
    }

    /// <summary>
    /// Alle Fahrzeuge des Spielers plus Versicherung und Wartung.
    /// Pro Abrechnungszeitraum (settings.costIntervalSeconds) werden die Kosten aus world.json fällig.
    /// </summary>
    [Serializable]
    public class Garage
    {
        public List<OwnedVehicle> vehicles = new List<OwnedVehicle>();
        /// <summary>false, wenn die letzte Versicherungsrate nicht bezahlt werden konnte.</summary>
        public bool insured = true;
        public float costTimer;

        public static Garage CreateNew(GameDatabase db)
        {
            var garage = new Garage();
            var s = db.Traffic.settings;
            var starter = db.GetVehicle(s.starterVehicleId);
            if (starter != null)
            {
                garage.vehicles.Add(new OwnedVehicle
                {
                    instanceId = NewId(),
                    vehicleId = starter.id,
                    fuel = starter.tankLiter * 0.5f,
                    zustand = 80f,
                    position = new Vector3(s.starterX, 0.05f, s.starterZ),
                    rotY = s.starterRotY,
                    // Omas Kleinwagen: TÖV ist bald fällig.
                    toevBis = db.Ordnung.toev.startRestMonate * db.Ordnung.monatSekunden
                });
            }
            return garage;
        }

        public static string NewId() => Guid.NewGuid().ToString("N").Substring(0, 8);

        public OwnedVehicle Get(string instanceId) => vehicles.Find(v => v.instanceId == instanceId);

        public bool BoughtFrom(string parkedId) => vehicles.Exists(v => v.boughtFromParkedId == parkedId);

        /// <summary>Leihgabe zurückgeben (nach der Quest). True, wenn es eine gab.</summary>
        public bool ReturnLoan(string parkedId) => vehicles.RemoveAll(v => v.leihgabe && v.boughtFromParkedId == parkedId) > 0;

        public int CostPerInterval(GameDatabase db, out int versicherung, out int wartung)
        {
            versicherung = 0;
            wartung = 0;
            foreach (var v in vehicles)
            {
                if (v.leihgabe) continue;
                var data = db.GetVehicle(v.vehicleId);
                if (data == null) continue;
                versicherung += data.versicherung;
                wartung += data.wartung;
            }
            return versicherung + wartung;
        }

        public float SecondsUntilBill(GameDatabase db) => Mathf.Max(0f, db.Traffic.settings.costIntervalSeconds - costTimer);

        /// <summary>Läuft jeden Frame. Bucht Versicherung und Wartung ab, wenn der Zeitraum um ist.</summary>
        public void Tick(float deltaTime, GameDatabase db, PlayerStats stats)
        {
            float interval = db.Traffic.settings.costIntervalSeconds;
            if (interval <= 0 || !vehicles.Exists(v => !v.leihgabe)) return;
            costTimer += deltaTime;
            if (costTimer < interval) return;
            costTimer = 0f;
            Bill(db, stats);
        }

        void Bill(GameDatabase db, PlayerStats stats)
        {
            CostPerInterval(db, out int versicherung, out int wartung);

            // Versicherung zuerst, sie ist Pflicht.
            if (stats.kontostand >= versicherung)
            {
                stats.AddMoney(-versicherung);
                if (!insured) GameEvents.RaiseToast("Versicherung wieder aktiv. Der Sachbearbeiter atmet auf.");
                insured = true;
            }
            else
            {
                insured = false;
                GameEvents.RaiseToast($"Versicherung ({versicherung} €) nicht bezahlt! Du fährst jetzt unversichert. Mutig.");
            }

            if (stats.kontostand >= wartung)
            {
                stats.AddMoney(-wartung);
                foreach (var v in vehicles) if (!v.leihgabe) v.zustand = Mathf.Min(100f, v.zustand + 10f);
                GameEvents.RaiseToast($"Monatsabrechnung: Versicherung {versicherung} €, Wartung {wartung} €. Inspektion erledigt.");
            }
            else
            {
                foreach (var v in vehicles) if (!v.leihgabe) v.zustand = Mathf.Max(0f, v.zustand - 15f);
                GameEvents.RaiseToast($"Wartung ({wartung} €) ausgefallen. Irgendwas klappert jetzt.");
            }
        }
    }
}
