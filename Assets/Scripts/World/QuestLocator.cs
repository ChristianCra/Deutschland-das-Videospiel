using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Npcs;
using UnityEngine;

namespace Deutschland.World
{
    /// <summary>
    /// Findet, wo das aktuelle Questziel in der Welt ist (Phase 5), für den Hinweis
    /// "420 m Nordost" im Quest-Tracker. Sucht zuerst echte Objekte in der Szene,
    /// danach Wahrzeichen und Bezirke aus map.json (falls die Kachel gerade nicht geladen ist).
    /// </summary>
    public static class QuestLocator
    {
        public static bool TryFind(QuestObjective obj, Vector3 from, out Vector3 position)
        {
            position = Vector3.zero;
            if (obj == null || string.IsNullOrEmpty(obj.targetId)) return false;
            float best = float.MaxValue;
            bool found = false;
            Vector3 bestPos = Vector3.zero;

            // out-Parameter dürfen nicht in lokalen Funktionen stehen, deshalb bestPos.
            void Consider(Vector3 p)
            {
                float d = (p - from).sqrMagnitude;
                if (d < best) { best = d; bestPos = p; found = true; }
            }

            switch (obj.type)
            {
                case "talk_to":
                    foreach (var npc in Object.FindObjectsByType<NPC>(FindObjectsSortMode.None))
                        if (npc.characterId == obj.targetId) Consider(npc.QuestPosition);
                    break;
                case "interact":
                    // Quest-Autos: zum TÖV oder zur nächsten Tankstelle. Das Auto selbst muss man suchen.
                    if (obj.targetId.StartsWith(QuestVehicleEvents.Repariert))
                    {
                        foreach (var t in Law.ToevStation.All) if (t != null) Consider(t.transform.position);
                        foreach (var w in Stadt.Werkstatt.All) if (w != null) Consider(w.transform.position);
                    }
                    if (obj.targetId.StartsWith(QuestVehicleEvents.Vollgetankt))
                        foreach (var g in Traffic.GasStation.All) if (g != null) Consider(g.transform.position);
                    if (obj.targetId == "gluecksrad")
                        foreach (var w in Object.FindObjectsByType<CasinoWheel>(FindObjectsSortMode.None)) Consider(w.transform.position);
                    foreach (var wi in Object.FindObjectsByType<WorldInteractable>(FindObjectsSortMode.None))
                        if (wi.eventId == obj.targetId && wi.CanInteract) Consider(wi.transform.position);
                    break;
                case "collect_item":
                    foreach (var wi in Object.FindObjectsByType<WorldInteractable>(FindObjectsSortMode.None))
                        if (wi.grantItemId == obj.targetId && wi.CanInteract) Consider(wi.transform.position);
                    if (!found)
                        foreach (var shop in Object.FindObjectsByType<Stadt.Laden>(FindObjectsSortMode.None))
                            if (shop.OffersQuestItem(obj.targetId)) Consider(shop.transform.position);
                    break;
                case "reach_area":
                    foreach (var a in Object.FindObjectsByType<AreaTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                        if (a.areaId == obj.targetId) Consider(a.transform.position);
                    if (!found) FindInMapData(obj.targetId, Consider);
                    break;
            }
            position = bestPos;
            return found;
        }

        static void FindInMapData(string areaId, System.Action<Vector3> consider)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Database == null) return;
            var map = gm.Database.Map;
            foreach (var l in map.landmarks)
                if (l.areaId == areaId) consider(new Vector3(l.x, 0f, l.z));
            var d = map.District(areaId);
            if (d != null) consider(d.Center);
        }

        /// <summary>"420 m Nordost" oder "hier".</summary>
        public static string Describe(Vector3 from, Vector3 to)
        {
            var delta = to - from;
            delta.y = 0f;
            float dist = delta.magnitude;
            if (dist < 12f) return "hier";
            string[] names = { "Nord", "Nordost", "Ost", "Südost", "Süd", "Südwest", "West", "Nordwest" };
            float angle = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg; // 0 = Norden (+Z)
            int index = Mathf.RoundToInt(((angle + 360f) % 360f) / 45f) % 8;
            string distance = dist >= 1000f ? $"{dist / 1000f:0.0} km" : $"{Mathf.RoundToInt(dist / 10f) * 10} m";
            return $"{distance} {names[index]}";
        }
    }
}
