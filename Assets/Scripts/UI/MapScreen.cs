using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Dialogue;
using Deutschland.World;
using UnityEngine;
using UnityEngine.UI;

namespace Deutschland.UI
{
    /// <summary>
    /// Stadtkarte auf M: Bezirke, Rhein, Straßen aus traffic.json, Wahrzeichen und der Spieler.
    /// Wird einmal aus den Daten gebaut, danach bewegt sich nur noch der Spieler-Punkt.
    /// </summary>
    public class MapScreen : MonoBehaviour
    {
        const float MapPixels = 900f;

        Canvas _canvas;
        RectTransform _map;
        RectTransform _player;
        Text _header;
        MapDatabase _data;

        void Start()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Database == null) { enabled = false; return; }
            _data = gm.Database.Map;
            if (_data.mapSize <= 0f) { enabled = false; return; }
            Build(gm.Database);
            _canvas.gameObject.SetActive(false);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.InCharacterSelect)
            {
                if (_canvas.gameObject.activeSelf) _canvas.gameObject.SetActive(false);
                return;
            }
            bool dialog = gm.Paused || (DialogueManager.Instance != null && DialogueManager.Instance.BlocksInput);
            if (InputReader.MapPressed && !dialog)
                _canvas.gameObject.SetActive(!_canvas.gameObject.activeSelf);
                Audio.Sfx.Play("karte", 0.8f, 0.3f, 1.2f);
            if (!_canvas.gameObject.activeSelf) return;

            var pos = WorldStreamer.FocusPosition();
            _player.anchoredPosition = ToMap(pos.x, pos.z);
            var driver = Player.PlayerDriver.Instance;
            var t = driver != null && driver.Current != null ? driver.Current.transform : gm.player != null ? gm.player.transform : null;
            if (t != null) _player.localRotation = Quaternion.Euler(0f, 0f, -t.eulerAngles.y);
            string where = DistrictTracker.Instance != null ? DistrictTracker.Instance.CurrentName : "?";
            _header.text = $"<b>Stadtkarte</b>   Du bist hier: <color=#FFD24D>{where}</color>   <size=16>(M schließt)</size>";
        }

        Vector2 ToMap(float x, float z) =>
            new Vector2(((x - _data.mapOriginX) / _data.mapSize - 0.5f) * MapPixels, ((z - _data.mapOriginZ) / _data.mapSize - 0.5f) * MapPixels);

        float Scale => MapPixels / _data.mapSize;

        void Build(GameDatabase db)
        {
            _canvas = UIFactory.CreateCanvas("Stadtkarte", 50);
            _canvas.transform.SetParent(transform, false);

            var frame = UIFactory.Panel(_canvas.transform, "Rahmen", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(MapPixels + 40f, MapPixels + 100f), UiStyle.CardStrong);
            var headerRect = UIFactory.Panel(frame, "Kopf", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 60f), new Color(0f, 0f, 0f, 0f));
            _header = UIFactory.Label(headerRect, "Titel", 26, TextAnchor.MiddleLeft, UiStyle.Text, 20f);

            var land = db.Map.Style(db.Map.landStyle);
            var landColor = land != null && land.colors.Length > 0 ? Vehicles.VehicleFactory.ParseColor(land.colors[0], new Color(0.45f, 0.6f, 0.35f)) : new Color(0.45f, 0.6f, 0.35f);
            _map = UIFactory.Panel(frame, "Karte", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(MapPixels, MapPixels), landColor * 0.8f + Color.black * 0.2f);
            _map.gameObject.AddComponent<RectMask2D>();

            foreach (var d in _data.districts)
            {
                var c = Vehicles.VehicleFactory.ParseColor(d.ground, Color.gray);
                var r = Box(_map, "Bezirk " + d.name, (d.minX + d.maxX) * 0.5f, (d.minZ + d.maxZ) * 0.5f, (d.maxX - d.minX) * Scale, (d.maxZ - d.minZ) * Scale, Color.Lerp(c, Color.white, 0.25f));
                var label = UIFactory.Label(r, "Name", 15, TextAnchor.UpperLeft, new Color(0.1f, 0.1f, 0.12f), 4f);
                label.text = "<b>" + d.name + "</b>";
            }

            if (_data.river != null && _data.river.maxX > _data.river.minX)
            {
                var c = Vehicles.VehicleFactory.ParseColor(_data.river.color, new Color(0.15f, 0.33f, 0.42f));
                Box(_map, _data.river.name, (_data.river.minX + _data.river.maxX) * 0.5f, _data.mapOriginZ + _data.mapSize * 0.5f, (_data.river.maxX - _data.river.minX) * Scale, MapPixels, c);
            }

            var nodes = new Dictionary<string, Vector2>();
            foreach (var n in db.Traffic.nodes) nodes[n.id] = new Vector2(n.x, n.z);
            foreach (var e in db.Traffic.edges)
            {
                if (!nodes.TryGetValue(e.from, out var a) || !nodes.TryGetValue(e.to, out var b)) continue;
                bool autobahn = e.roadType == "autobahn";
                var line = Box(_map, e.name, (a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f, Vector2.Distance(a, b) * Scale, autobahn ? 5f : 3f,
                    autobahn ? new Color(0.95f, 0.75f, 0.2f) : new Color(0.95f, 0.95f, 0.92f));
                line.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
            }

            foreach (var l in _data.landmarks)
            {
                if (string.IsNullOrEmpty(l.label) || l.id == "gleise") continue;
                var dot = Box(_map, l.name, l.x, l.z, 7f, 7f, new Color(0.2f, 0.2f, 0.25f));
                var holder = UIFactory.Panel(dot, "Text", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(160f, 18f), new Color(0f, 0f, 0f, 0f));
                var text = UIFactory.Label(holder, "Name", 12, TextAnchor.MiddleLeft, new Color(0.08f, 0.08f, 0.1f), 0f);
                text.text = l.label;
            }

            // Stadt (stadt.json): Haltestellen als gelbes H, Werkstätten als orangefarbene Punkte mit Namen.
            var stadt = db.Stadt;
            if (stadt != null)
            {
                foreach (var h in stadt.haltestellen)
                {
                    var dot = Box(_map, "H " + h.name, h.x, h.z, 9f, 9f, new Color(0.98f, 0.82f, 0.12f));
                    var t = UIFactory.Label(dot, "H", 8, TextAnchor.MiddleCenter, new Color(0.1f, 0.45f, 0.25f), 0f);
                    t.text = "<b>H</b>";
                }
                foreach (var w in stadt.werkstaetten)
                {
                    var dot = Box(_map, w.name, w.x, w.z, 8f, 8f, new Color(0.95f, 0.55f, 0.15f));
                    var holder = UIFactory.Panel(dot, "Text", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(160f, 18f), new Color(0f, 0f, 0f, 0f));
                    var text = UIFactory.Label(holder, "Name", 12, TextAnchor.MiddleLeft, new Color(0.08f, 0.08f, 0.1f), 0f);
                    text.text = w.name;
                }
            }

            _player = Box(_map, "Spieler", 0f, 0f, 12f, 16f, UIFactory.Red);
            var nose = UIFactory.Panel(_player, "Spitze", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(4f, 6f), Color.white, false);
            nose.SetAsLastSibling();
        }

        RectTransform Box(Transform parent, string name, float worldX, float worldZ, float width, float height, Color color) =>
            UIFactory.Panel(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ToMap(worldX, worldZ), new Vector2(width, height), color, false);
    }
}
