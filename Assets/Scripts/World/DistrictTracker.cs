using Deutschland.Core;
using Deutschland.Data;
using UnityEngine;

namespace Deutschland.World
{
    /// <summary>
    /// Merkt sich, in welchem Bezirk der Spieler gerade ist. Beim Wechsel gibt es eine Einblendung
    /// und GameEvents.AreaEntered mit der Bezirks-ID, damit Quests mit "reach_area" auf Bezirke
    /// (z. B. "industriehafen", "finanzviertel") funktionieren.
    /// </summary>
    public class DistrictTracker : MonoBehaviour
    {
        public static DistrictTracker Instance { get; private set; }

        /// <summary>Aktueller Bezirk oder null im Umland.</summary>
        public MapDistrict Current { get; private set; }
        public string CurrentName => Current != null ? Current.name : "Umland";

        string _lastId = "";
        float _next;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (Time.time < _next) return;
            _next = Time.time + 0.5f;
            var gm = GameManager.Instance;
            if (gm == null || gm.Database == null || gm.InCharacterSelect) return;

            var pos = WorldStreamer.FocusPosition();
            var district = gm.Database.Map.DistrictAt(pos.x, pos.z);
            string id = district != null ? district.id : "umland";
            if (id == _lastId)
            {
                // Ziel wurde erst aktiv, als der Spieler schon im Bezirk war.
                if (gm.Quests?.WaitsForArea(id) == true) GameEvents.RaiseAreaEntered(id);
                return;
            }
            bool first = _lastId == "";
            _lastId = id;
            Current = district;

            if (!first)
            {
                var info = gm.Database.GetDistrict(id);
                string extra = info != null && info.contents.Length > 0 ? ": " + string.Join(", ", info.contents) : "";
                GameEvents.RaiseToast(district != null ? $"Bezirk {district.name}{extra}" : "Umland. Ab hier riecht es nach Gülle und Freiheit.");
            }
            GameEvents.RaiseAreaEntered(id);
        }
    }
}
