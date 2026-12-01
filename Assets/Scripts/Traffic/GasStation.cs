using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Vehicles;
using UnityEngine;

namespace Deutschland.Traffic
{
    /// <summary>
    /// Tankstelle. Spieler-Auto anhalten auf dem Gelände, dann [T] volltanken.
    /// Literpreise kommen aus traffic.json und schwanken über die Zeit. Die Preistafel zeigt den aktuellen Stand.
    /// </summary>
    public class GasStation : MonoBehaviour
    {
        public static readonly List<GasStation> All = new List<GasStation>();

        public GasStationData data;
        Bounds _area;
        World.NameTag _board;
        float _nextBoardUpdate;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public void Init(GasStationData stationData)
        {
            data = stationData;
            Vector3 center = new Vector3(data.x, 0f, data.z);
            transform.SetPositionAndRotation(center, Quaternion.Euler(0f, data.rotY, 0f));
            _area = new Bounds(center + Vector3.up, new Vector3(16f, 4f, 12f));

            Color roof = new Color(0.85f, 0.15f, 0.12f);
            Color pillar = new Color(0.9f, 0.9f, 0.9f);
            Color pump = new Color(0.25f, 0.3f, 0.35f);
            Vector3 r = transform.right, f = transform.forward;

            VehicleFactory.Prop(transform, "Boden Tankstelle", PrimitiveType.Cube, center + Vector3.up * 0.02f, new Vector3(16f, 0.04f, 12f), new Color(0.5f, 0.5f, 0.5f));
            var dach = VehicleFactory.Prop(transform, "Dach", PrimitiveType.Cube, center + Vector3.up * 4.6f, new Vector3(14f, 0.4f, 8f), roof);
            dach.transform.rotation = transform.rotation;
            foreach (float x in new[] { -5f, 5f })
            {
                VehicleFactory.Prop(transform, "Säule", PrimitiveType.Cube, center + r * x + Vector3.up * 2.2f, new Vector3(0.5f, 4.4f, 0.5f), pillar, keepCollider: true);
                var zapf = VehicleFactory.Prop(transform, "Zapfsäule", PrimitiveType.Cube, center + r * x * 0.4f + Vector3.up * 0.8f, new Vector3(0.6f, 1.6f, 1f), pump, keepCollider: true);
                zapf.transform.rotation = transform.rotation;
            }
            var shop = VehicleFactory.Prop(transform, "Shop", PrimitiveType.Cube, center + f * 8.5f + Vector3.up * 1.6f, new Vector3(10f, 3.2f, 4f), new Color(0.92f, 0.9f, 0.85f), keepCollider: true);
            shop.transform.rotation = transform.rotation;

            var board = new GameObject("Preistafel");
            board.transform.SetParent(transform, false);
            board.transform.position = center + r * 9f;
            _board = VehicleFactory.Label(board, data.name, 5.5f, new Color(1f, 0.85f, 0.3f));
            UpdateBoard();
        }

        public bool Contains(Vector3 position) => _area.Contains(new Vector3(position.x, _area.center.y, position.z));

        public float PriceFor(string kraftstoff)
        {
            var gm = GameManager.Instance;
            if (gm == null) return 1.8f;
            // Phase 5: Industrie-Ruf drückt den Literpreis (Werksrabatt).
            float preis = gm.Database.FuelPrice(kraftstoff, data.priceOffset, Time.time) - Factions.FactionSystem.Perk("tanken_rabatt");
            return Mathf.Max(0.5f, preis);
        }

        void Update()
        {
            if (Time.time < _nextBoardUpdate) return;
            _nextBoardUpdate = Time.time + 1f;
            UpdateBoard();
        }

        void UpdateBoard()
        {
            var gm = GameManager.Instance;
            if (_board == null || gm == null) return;
            var lines = new System.Text.StringBuilder(data.name);
            foreach (var fuel in gm.Database.Traffic.fuelPrices)
                lines.Append($"\n{fuel.name}: {Format.Price(PriceFor(fuel.kraftstoff))}");
            _board.SetText(lines.ToString());
        }

        public static GasStation At(Vector3 position)
        {
            foreach (var s in All)
                if (s != null && s.Contains(position)) return s;
            return null;
        }

        /// <summary>Quest-Autos melden "vollgetankt:" plus ihre ID aus traffic.json.</summary>
        static void ReportFull(Vehicle car)
        {
            if (!string.IsNullOrEmpty(car.ParkedId)) GameEvents.RaiseInteracted(QuestVehicleEvents.Vollgetankt + car.ParkedId);
        }

        /// <summary>Tankt so viel, wie Tank und Kontostand hergeben. Gibt eine Meldung zurück.</summary>
        public string Refuel(Vehicle car)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Stats == null || car == null || car.Data == null) return null;
            float price = PriceFor(car.Data.kraftstoff);
            float missing = car.Data.tankLiter - car.Fuel;
            if (missing < 0.5f)
            {
                ReportFull(car);
                return "Tank ist schon voll. Scheibe wischen kostet extra.";
            }
            float affordable = Mathf.Max(0, gm.Stats.kontostand) / price;
            float liters = Mathf.Min(missing, affordable);
            if (liters < 0.5f) return "Kein Geld für Sprit. Der Kassierer schaut mitleidig.";
            int cost = Mathf.CeilToInt(liters * price);
            gm.Stats.AddMoney(-cost);
            car.Fuel += liters;
            Audio.Sfx.Play("tanken", 0.9f, 1f);
            if (car.Data.tankLiter - car.Fuel < 0.5f) ReportFull(car);
            string name = gm.Database.FuelName(car.Data.kraftstoff);
            return liters < missing - 0.1f
                ? $"{liters:0.0} L {name} für {cost} €. Mehr gibt das Konto nicht her."
                : $"Vollgetankt: {liters:0.0} L {name} für {cost} €. {data.slogan}";
        }
    }

    /// <summary>Deutsche Zahlenformate für Anzeigen.</summary>
    public static class Format
    {
        /// <summary>1.789 → "1,789 €" (die hochgestellte 9 fehlt in der Standardschrift).</summary>
        public static string Price(float euro) =>
            euro.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') + " €";
    }
}
