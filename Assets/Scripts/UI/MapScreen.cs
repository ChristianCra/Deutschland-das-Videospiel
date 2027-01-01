using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Dialogue;
using Deutschland.Npcs;
using Deutschland.Traffic;
using Deutschland.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Deutschland.UI
{
    /// <summary>Gemeinsamer Stadtplan für Weltkarte und nachführende Minimap.</summary>
    public sealed class MapScreen : MonoBehaviour
    {
        const float MapPixels = 848f;
        const float PlayerSize = 42f;
        const float MiniPlayerSize = 32f;
        const float MiniPixels = 244f;
        const float MiniRange = 245f;

        static readonly Color Ink = new Color32(21, 31, 40, 255);
        static readonly Color Surface = new Color32(43, 61, 68, 255);
        static readonly Color Street = new Color32(222, 222, 204, 255);
        static readonly Color Highway = new Color32(249, 191, 89, 255);
        static readonly Color Landmark = new Color32(136, 209, 241, 255);
        static readonly Color Stop = new Color32(123, 225, 175, 255);
        static readonly Color Workshop = new Color32(242, 151, 110, 255);
        static readonly Color Race = new Color32(240, 120, 190, 255);
        static readonly Color QuestGiver = new Color32(255, 242, 211, 255);
        static readonly Color Route = new Color32(117, 230, 246, 255);
        static readonly Color You = new Color32(255, 219, 104, 255);

        public static MapScreen Instance { get; private set; }
        public bool IsOpen => _canvas != null && _canvas.gameObject.activeSelf;

        sealed class QuestPin
        {
            public RectTransform large, mini, largeLeader, miniLeader;
        }

        readonly List<(RectTransform panel, Vector2 position, bool district)> _mapLabels =
            new List<(RectTransform panel, Vector2 position, bool district)>();
        readonly List<(Text label, int font, Vector2 size)> _zoomText = new List<(Text label, int font, Vector2 size)>();
        readonly Dictionary<NPC, QuestPin> _pins = new Dictionary<NPC, QuestPin>();
        readonly HashSet<string> _giverIds = new HashSet<string>();
        readonly List<NPC> _removed = new List<NPC>();
        readonly List<Rect> _largePinPositions = new List<Rect>(), _miniPinPositions = new List<Rect>();
        readonly List<RectTransform> _largeLines = new List<RectTransform>(), _miniLines = new List<RectTransform>();
        NPC _destination;
        Vector3? _waypoint;
        RectTransform _largeWaypoint, _miniWaypoint;
        Button _clearWaypoint;
        const string ChooseTarget = "Ziel auf der Karte wählen";
        RectTransform _largePinLayer, _miniPinLayer, _largeRouteLayer, _miniRouteLayer;
        Text _routeLabel, _miniRouteLabel;
        Texture2D _baseMap;
        QuestPortraits _portraits;
        float _nextScan, _nextRoute;
        Canvas _canvas, _miniCanvas;

        public bool WantsPointer => IsOpen ||
            (_miniCanvas != null && _miniCanvas.gameObject.activeSelf && InputReader.MapPointerHeld);
        RectTransform _miniShell, _miniContent, _player, _miniPlayer;
        Text _location;
        MapDatabase _data;
        string _lastLocation;
        float _miniScale;
        RectTransform _mapViewport, _mapContent;
        ScrollRect _mapDrag;
        float _zoom = 1f;

        public void Close() => _canvas?.gameObject.SetActive(false);

        float Scale => MapPixels / _data.mapSize;

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_baseMap != null) Destroy(_baseMap);
            _portraits?.Dispose();
        }

        void Start()
        {
            var database = GameManager.Instance?.Database;
            _data = database?.Map;
            if (_data == null || _data.mapSize <= 0f) { enabled = false; return; }
            _portraits = new QuestPortraits(transform);
            foreach (var quest in database.Quests.quests)
                if (!string.IsNullOrEmpty(quest.giverId)) _giverIds.Add(quest.giverId);
            var world = WorldStreamer.Instance;
            if (world?.Landscape != null) _baseMap = LandscapeMap.Create(database, world);
            Build(database);
        }

        void Update()
        {
            if (_canvas == null) return;
            var gm = GameManager.Instance;
            bool playing = gm != null && !gm.InCharacterSelect;
            bool blocked = playing && (gm.Paused || (DialogueManager.Instance != null && DialogueManager.Instance.BlocksInput));
            if (!playing)
                _canvas.gameObject.SetActive(false);
            else if (!blocked && InputReader.MapPressed)
            {
                _canvas.gameObject.SetActive(!_canvas.gameObject.activeSelf);
                Audio.Sfx.Play("karte", 0.8f, 0.3f, 1.2f);
            }

            bool expanded = _canvas.gameObject.activeSelf;
            if (_miniCanvas.gameObject.activeSelf != (playing && !blocked && !expanded))
                _miniCanvas.gameObject.SetActive(playing && !blocked && !expanded);
            if (!playing)
            {
                if (_destination != null || _waypoint.HasValue) SelectQuestGiver(null);
                return;
            }

            var position = WorldStreamer.FocusPosition();
            var mapPosition = ToMap(position.x, position.z);
            var vehicle = Player.PlayerDriver.Instance?.Current;
            var target = vehicle != null ? vehicle.transform : gm.player != null ? gm.player.transform : null;
            var rotation = Quaternion.Euler(0f, 0f, target == null ? 0f : -target.eulerAngles.y);
            _miniShell.anchoredPosition = new Vector2(-24f, vehicle == null ? 24f : 236f);
            _miniContent.anchoredPosition = -mapPosition * _miniScale;
            _miniPlayer.localRotation = rotation;
            _player.anchoredPosition = _mapContent.anchoredPosition + mapPosition * _zoom;
            _player.localRotation = rotation;
            _player.gameObject.SetActive(_mapViewport.rect.Contains(_player.anchoredPosition));
            MitspielerZeigen(mapPosition);
            if (!blocked) UpdateQuestGivers(position);
            if (!expanded) return;

            string district = DistrictTracker.Instance != null ? DistrictTracker.Instance.CurrentName : "Umland";
            if (_lastLocation != district)
            {
                _location.text = district;
                _lastLocation = district;
            }
        }

        void Build(GameDatabase db)
        {
            _canvas = UIFactory.CreateCanvas("Stadtkarte", 50);
            _canvas.transform.SetParent(transform, false);
            var shade = UIFactory.Panel(_canvas.transform, "Hintergrund", Vector2.zero, Vector2.one,
                new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, new Color(0.035f, 0.052f, 0.073f, 0.93f));
            var map = Box(shade, "Karte", new Vector2(-142f, -39f), new Vector2(MapPixels, MapPixels), Surface);
            _mapViewport = map;
            map.GetComponent<Image>().raycastTarget = true;
            map.gameObject.AddComponent<RectMask2D>();
            _mapContent = Box(map, "Kartenausschnitt", Vector2.zero, Vector2.one * MapPixels, Surface);
            _mapDrag = map.gameObject.AddComponent<ScrollRect>();
            _mapDrag.viewport = map;
            _mapDrag.content = _mapContent;
            _mapDrag.movementType = ScrollRect.MovementType.Clamped;
            _mapDrag.inertia = false;
            _mapDrag.scrollSensitivity = 0f;
            var events = map.gameObject.AddComponent<EventTrigger>();
            var wheel = new EventTrigger.Entry { eventID = EventTriggerType.Scroll };
            wheel.callback.AddListener(data =>
            {
                var pointer = (PointerEventData)data;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(map, pointer.position, pointer.enterEventCamera, out var point))
                    Zoom(Mathf.Sign(pointer.scrollDelta.y), point);
            });
            events.triggers.Add(wheel);
            var mapClick = map.gameObject.AddComponent<MapWaypointClick>();
            mapClick.allowLeft = true;
            mapClick.place = PlaceWaypoint;
            var title = CardLabel(shade, "STADTKARTE", new Vector2(-142f, 446f), new Vector2(MapPixels, 48f), 38, Color.white);
            title.fontStyle = FontStyle.Bold;
            var legend = Box(shade, "Legende", new Vector2(424f, 123f), new Vector2(242f, 504f), Ink);
            CardLabel(legend, "DEIN STANDORT", new Vector2(0, 157), new Vector2(208, 24), 17, Landmark);
            _location = CardLabel(legend, "", new Vector2(0, 116), new Vector2(208, 46), 23, Color.white);
            _location.resizeTextForBestFit = true;
            _location.resizeTextMinSize = 16;
            _location.resizeTextMaxSize = 23;
            Marker(legend, 24f).anchoredPosition = new Vector2(-94f, 50f);
            CardLabel(legend, "Du · Blickrichtung", new Vector2(15f, 50f), new Vector2(174f, 26f), 17, Street)
                .alignment = TextAnchor.MiddleLeft;
            LegendRow(legend, "Wahrzeichen", Landmark, 8);
            LegendRow(legend, "Haltestelle", Stop, -25);
            LegendRow(legend, "Werkstatt", Workshop, -58);
            LegendRow(legend, "Autobahn", Highway, -91);
            LegendRow(legend, "Questgeber", QuestGiver, -124);
            LegendRow(legend, "Rennen", Race, -157);
            _routeLabel = CardLabel(legend, ChooseTarget, new Vector2(0, -183), new Vector2(216, 50), 17, Route);
            CardLabel(legend, "[Esc] Karte schließen", new Vector2(0, -232), new Vector2(224, 26), 17, Color.white);
            var zoomBar = Box(shade, "Zoom", new Vector2(424f, -167f), new Vector2(242f, 62f), Ink);
            var zoomButtons = MenuKit.Row(zoomBar, "Zoomregler", 38f, 6f);
            MenuKit.Stretch((RectTransform)zoomButtons.transform, 7f, 6f, 7f, 6f);
            MenuKit.AddButton(zoomButtons, "−", () => Zoom(-1f, Vector2.zero), 38f, 22);
            MenuKit.AddButton(zoomButtons, "+", () => Zoom(1f, Vector2.zero), 38f, 22);
            var centerButton = MenuKit.AddButton(zoomButtons, "Zu mir", CenterOnPlayer, 38f, 17);
            var centerText = centerButton.GetComponentInChildren<Text>();
            centerText.alignment = TextAnchor.MiddleCenter;
            MenuKit.Stretch(centerText.rectTransform, 3f, 0f, 3f, 0f);
            CardLabel(shade, "Mausrad zoomt · Ziehen verschiebt", new Vector2(424f, -218f), new Vector2(280f, 30f), 16, Color.white);

            CardLabel(shade, "Rechtsklick setzt einen Wegpunkt", new Vector2(424f, -250f),
                new Vector2(280f, 30f), 16, Color.white);
            var clearRow = Box(shade, "Wegpunktsteuerung", new Vector2(424f, -297f), new Vector2(242f, 42f), Color.clear);
            _clearWaypoint = MenuKit.AddButton(clearRow, "Wegpunkt entfernen", () => SelectQuestGiver(null), 42f, 17);
            MenuKit.Stretch((RectTransform)_clearWaypoint.transform, 0f, 0f, 0f, 0f);
            _clearWaypoint.gameObject.SetActive(false);

            DrawPlan(_mapContent, db, true);
            _largePinLayer = Box(_mapContent, "Questgeber", Vector2.zero, Vector2.one * MapPixels, Color.clear);
            var compass = CardLabel(map, "N", new Vector2(MapPixels * 0.5f - 20f, MapPixels * 0.5f - 20f),
                new Vector2(25f, 25f), 17, Color.white);
            compass.transform.parent.GetComponent<Image>().color = Ink;
            _player = Marker(map, PlayerSize);

            _miniCanvas = UIFactory.CreateCanvas("Minimap Canvas", 11);
            _miniCanvas.transform.SetParent(transform, false);
            var shell = UIFactory.Panel(_miniCanvas.transform, "Minimap", new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(1f, 0f), new Vector2(-24f, 24f), new Vector2(MiniPixels + 12f, MiniPixels + 12f), Ink, false);
            _miniShell = shell;
            var viewport = Box(shell, "Ausschnitt", Vector2.zero, Vector2.one * MiniPixels, Surface);
            viewport.gameObject.AddComponent<RectMask2D>();
            _miniContent = Box(viewport, "Straßen im Umkreis", Vector2.zero, Vector2.one * MapPixels, Surface);
            _miniScale = MiniPixels / (MiniRange * Scale);
            _miniContent.localScale = Vector3.one * _miniScale;
            DrawPlan(_miniContent, db, false);
            _miniPinLayer = Box(_miniContent, "Questgeber", Vector2.zero, Vector2.one * MapPixels, Color.clear);
            _miniPlayer = Marker(viewport, MiniPlayerSize);
            _miniRouteLabel = CardLabel(shell, "", new Vector2(0f, -MiniPixels * 0.5f + 12f), new Vector2(MiniPixels - 10f, 25f), 14, Route);
            _miniRouteLabel.transform.parent.GetComponent<Image>().color = Ink;
            _miniRouteLabel.transform.parent.gameObject.SetActive(false);
            var north = Box(shell, "Norden", new Vector2(0, MiniPixels * .5f - 14f), new Vector2(23f, 22f), Ink);
            UIFactory.Label(north, "Richtung", 15, TextAnchor.MiddleCenter, Color.white, 0f).text = "N";
            _canvas.gameObject.SetActive(false);
            _miniCanvas.gameObject.SetActive(false);
        }

        void Zoom(float direction, Vector2 anchor)
        {
            float next = Mathf.Clamp(_zoom * Mathf.Pow(1.3f, direction), 1f, 4f);
            if (Mathf.Approximately(next, _zoom)) return;
            var offset = anchor + (_mapContent.anchoredPosition - anchor) * (next / _zoom);
            _zoom = next;
            _mapContent.localScale = Vector3.one * _zoom;
            SetMapOffset(offset);
            RefreshZoomText();
        }

        void CenterOnPlayer()
        {
            var position = WorldStreamer.FocusPosition();
            _zoom = Mathf.Max(2f, _zoom);
            _mapContent.localScale = Vector3.one * _zoom;
            SetMapOffset(-ToMap(position.x, position.z) * _zoom);
            RefreshZoomText();
        }

        void SetMapOffset(Vector2 offset)
        {
            var limit = _mapViewport.rect.size * ((_zoom - 1f) * 0.5f);
            _mapContent.anchoredPosition = new Vector2(Mathf.Clamp(offset.x, -limit.x, limit.x),
                Mathf.Clamp(offset.y, -limit.y, limit.y));
            _mapDrag.StopMovement();
        }

        void DrawPlan(RectTransform root, GameDatabase db, bool expanded)
        {
            if (_baseMap != null)
            {
                var baseLayer = new GameObject("Relief und Gebäude", typeof(RectTransform), typeof(RawImage));
                baseLayer.transform.SetParent(root, false);
                var rect = (RectTransform)baseLayer.transform;
                rect.sizeDelta = Vector2.one * MapPixels;
                var image = baseLayer.GetComponent<RawImage>();
                image.texture = _baseMap;
                image.raycastTarget = false;
            }

            var nodes = new Dictionary<string, Vector2>();
            foreach (var node in db.Traffic.nodes) nodes[node.id] = ToMap(node.x, node.z);
            if (!expanded)
            {
                var layer = new GameObject("Straßen", typeof(RectTransform), typeof(MinimapRoads));
                var roads = layer.GetComponent<MinimapRoads>();
                roads.rectTransform.SetParent(root, false);
                roads.rectTransform.sizeDelta = Vector2.one * MapPixels;
                roads.Build(db.Traffic.edges, nodes, Scale, _miniScale, Street, Highway);
            }
            else
            {
                foreach (var edge in db.Traffic.edges)
                {
                    if (!nodes.TryGetValue(edge.from, out var from) || !nodes.TryGetValue(edge.to, out var to)) continue;
                    bool highway = edge.roadType == "autobahn";
                    var delta = to - from;
                    float width = Mathf.Max(1.3f, edge.width * Scale);
                    var line = Box(root, edge.name, (from + to) * .5f,
                        new Vector2(delta.magnitude + width * 0.4f, width + 1.1f), new Color32(69, 62, 49, 255));
                    line.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                    Box(line, "Fahrbahn", Vector2.zero, new Vector2(delta.magnitude + 0.7f, width), highway ? Highway : Street);
                }
            }

            var route = Box(root, "Route", Vector2.zero, Vector2.one * MapPixels, Color.clear);
            var marker = Box(root, "Eigener Wegpunkt", Vector2.zero, Vector2.one * 10f, Route);
            marker.localRotation = Quaternion.Euler(0f, 0f, 45f);
            marker.gameObject.SetActive(false);
            if (expanded) _largeWaypoint = marker;
            else _miniWaypoint = marker;
            if (expanded) _largeRouteLayer = route;
            else _miniRouteLayer = route;

            if (expanded)
                foreach (var district in _data.districts)
                {
                    var anchor = ToMap((district.minX + district.maxX) * 0.5f, district.maxZ - 25f);
                    AddMapLabel(root, district.name, anchor, true);
                }

            foreach (var l in _data.landmarks)
            {
                if (string.IsNullOrEmpty(l.label) || l.id == "gleise") continue;
                var anchor = ToMap(l.x, l.z);
                Dot(root, l.name, anchor, Landmark, expanded ? 7f : 4f);
                if (expanded) AddMapLabel(root, l.name, anchor, false);
            }

            if (db.Stadt != null)
            {
                foreach (var h in db.Stadt.haltestellen) Dot(root, h.name, ToMap(h.x, h.z), Stop, expanded ? 6f : 4f);
                foreach (var w in db.Stadt.werkstaetten) Dot(root, w.name, ToMap(w.x, w.z), Workshop, expanded ? 7f : 4f);
                foreach (var r in db.Stadt.rennen) Dot(root, r.name, ToMap(r.x, r.z), Race, expanded ? 8f : 4f);
            }
        }

        void UpdateQuestGivers(Vector3 player)
        {
            if (Time.unscaledTime >= _nextScan)
            {
                _nextScan = Time.unscaledTime + 1f;
                foreach (var npc in Object.FindObjectsByType<NPC>())
                {
                    if (!_giverIds.Contains(npc.characterId) || _pins.ContainsKey(npc)) continue;
                    var portrait = _portraits.Get(npc.characterId);
                    _pins.Add(npc, new QuestPin
                    {
                        largeLeader = PinLeader(_largePinLayer),
                        miniLeader = PinLeader(_miniPinLayer),
                        large = MakePin(_largePinLayer, npc, 24f, 13, 1f, portrait),
                        mini = MakePin(_miniPinLayer, npc, 20f, 12, _miniScale, portrait)
                    });
                }
            }

            _largePinPositions.Clear();
            _miniPinPositions.Clear();
            Vector2 playerPoint = ToMap(player.x, player.z);
            var view = _mapViewport.rect;
            var mapBounds = new Rect((view.min - _mapContent.anchoredPosition) / _zoom, view.size / _zoom);
            float miniSide = MiniPixels / _miniScale;
            var miniBounds = new Rect(playerPoint - Vector2.one * (miniSide * 0.5f), Vector2.one * miniSide);
            _largePinPositions.Add(AtCenter(playerPoint, Vector2.one * ((PlayerSize + 10f) / _zoom)));
            _largePinPositions.Add(new Rect(mapBounds.max - Vector2.one * (41f / _zoom), Vector2.one * (41f / _zoom)));
            _miniPinPositions.Add(AtCenter(playerPoint, Vector2.one * ((MiniPlayerSize + 8f) / _miniScale)));
            _miniPinPositions.Add(AtCenter(new Vector2(playerPoint.x, miniBounds.yMax - 14f / _miniScale),
                new Vector2(27f, 28f) / _miniScale));
            if (_waypoint.HasValue)
            {
                Vector2 point = _largeWaypoint.anchoredPosition;
                _largeWaypoint.localScale = Vector3.one / _zoom;
                if (mapBounds.Contains(point)) _largePinPositions.Add(AtCenter(point, Vector2.one * (18f / _zoom)));
                if (miniBounds.Contains(point)) _miniPinPositions.Add(AtCenter(point, Vector2.one * (18f / _miniScale)));
            }
            if (_destination != null || _waypoint.HasValue)
                _miniPinPositions.Add(new Rect(miniBounds.min, new Vector2(miniSide, 27f / _miniScale)));

            float labelScale = (1f + (_zoom - 1f) * 0.55f) / _zoom;
            if (_destination != null && _pins.TryGetValue(_destination, out var selectedPin)) LayoutPin(_destination, selectedPin);
            foreach (var pair in _pins)
            {
                if (pair.Key == null) _removed.Add(pair.Key);
                else if (pair.Key != _destination) LayoutPin(pair.Key, pair.Value);
            }

            void LayoutPin(NPC npc, QuestPin pin)
            {
                Vector3 p = npc.QuestPosition;
                bool active = npc.isActiveAndEnabled && _data.Contains(p.x, p.z);
                var position = ToMap(p.x, p.z);
                Color color = npc == _destination ? Route : QuestGiver;
                if (IsOpen)
                {
                    pin.large.localScale = Vector3.one * labelScale;
                    PositionPin(pin.large, pin.largeLeader, position, _zoom, active && mapBounds.Contains(position),
                        color, mapBounds, _largePinPositions);
                }
                PositionPin(pin.mini, pin.miniLeader, position, _miniScale, active && miniBounds.Contains(position),
                    color, miniBounds, _miniPinPositions);
            }

            if (IsOpen)
                foreach (var label in _mapLabels)
                {
                    var panel = label.panel;
                    panel.localScale = Vector3.one * labelScale;
                    bool visible = (label.district || _zoom >= 1.65f) && mapBounds.Contains(label.position);
                    var anchor = label.position;
                    if (visible)
                        visible = TryPlace(anchor, panel.sizeDelta * labelScale + Vector2.one * (5f / _zoom),
                            mapBounds, _largePinPositions, label.district ? 2 : 1, out anchor);
                    panel.gameObject.SetActive(visible);
                    if (visible) panel.anchoredPosition = anchor;
                }
            foreach (var npc in _removed)
            {
                _zoomText.RemoveAll(entry => entry.label.transform.IsChildOf(_pins[npc].large));
                Destroy(_pins[npc].large.gameObject);
                Destroy(_pins[npc].mini.gameObject);
                Destroy(_pins[npc].largeLeader.gameObject);
                Destroy(_pins[npc].miniLeader.gameObject);
                _pins.Remove(npc);
            }
            _removed.Clear();

            if (!_waypoint.HasValue && (_destination == null || !_destination.isActiveAndEnabled))
            {
                if (_routeLabel.text != ChooseTarget) SelectQuestGiver(null);
                return;
            }
            if (Time.unscaledTime < _nextRoute) return;
            _nextRoute = Time.unscaledTime + 0.6f;
            var path = QuestRoute.Find(TrafficManager.Instance?.Graph, _data, WorldStreamer.Instance,
                player, _waypoint ?? _destination.QuestPosition, out float distance,
                driving: Player.PlayerDriver.Instance?.Current != null);
            DrawRoute(_largeRouteLayer, _largeLines, path, 4f);
            DrawRoute(_miniRouteLayer, _miniLines, path, 4f / _miniScale);
            string length = path == null ? "Keine Route verfügbar" :
                distance >= 1000f ? $"{distance / 1000f:0.00} km" : $"{Mathf.RoundToInt(distance)} m";
            string shortName = _waypoint.HasValue ? "Wegpunkt" : GiverName(_destination);
            string destinationName = !_waypoint.HasValue && _destination.IsIndoors
                ? $"{GiverName(_destination)} · {_destination.HouseName}"
                : shortName;
            _routeLabel.text = destinationName + "\n" + length;
            _miniRouteLabel.text = path == null ? length : $"{shortName} · {length}";
            _miniRouteLabel.transform.parent.gameObject.SetActive(true);
        }

        static RectTransform PinLeader(RectTransform layer)
        {
            var leader = Box(layer, "Position", Vector2.zero, Vector2.zero, QuestGiver);
            leader.SetAsFirstSibling();
            return leader;
        }

        static void PositionPin(RectTransform pin, RectTransform leader, Vector2 position, float scale, bool active,
            Color color, Rect bounds, List<Rect> occupied)
        {
            Vector2 size = pin.sizeDelta * pin.localScale.x + Vector2.one * (4f / scale);
            var anchor = position;
            bool visible = active && TryPlace(position, size, bounds, occupied, 6, out anchor);
            pin.gameObject.SetActive(visible);
            if (!visible)
            {
                leader.gameObject.SetActive(false);
                return;
            }

            pin.anchoredPosition = anchor;
            pin.GetComponent<Image>().color = color;

            Vector2 delta = anchor - position;
            leader.gameObject.SetActive(delta.sqrMagnitude > 0.001f);
            leader.anchoredPosition = (position + anchor) * 0.5f;
            leader.sizeDelta = new Vector2(delta.magnitude + 2.5f / scale, 2f / scale);
            leader.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            leader.GetComponent<Image>().color = color;
        }

        static Rect AtCenter(Vector2 center, Vector2 size) => new Rect(center - size * 0.5f, size);

        static bool TryPlace(Vector2 position, Vector2 size, Rect bounds, List<Rect> occupied, int rings, out Vector2 anchor)
        {
            anchor = position;
            if (size.x > bounds.width || size.y > bounds.height) return false;
            Vector2 half = size * 0.5f;
            Vector2 Clamp(Vector2 p) => new Vector2(Mathf.Clamp(p.x, bounds.xMin + half.x, bounds.xMax - half.x),
                Mathf.Clamp(p.y, bounds.yMin + half.y, bounds.yMax - half.y));
            bool Open(Vector2 p)
            {
                var rect = new Rect(p - half, size);
                foreach (var other in occupied)
                    if (rect.Overlaps(other)) return false;
                return true;
            }

            anchor = Clamp(position);
            float best = Open(anchor) ? (anchor - position).sqrMagnitude : float.PositiveInfinity;
            if (best > 0f)
                for (int dy = -rings; dy <= rings; dy++)
                for (int dx = -rings; dx <= rings; dx++)
                {
                    var candidate = Clamp(position + new Vector2(dx * size.x * 0.55f, dy * size.y));
                    float distance = (candidate - position).sqrMagnitude;
                    if (distance >= best || !Open(candidate)) continue;
                    anchor = candidate;
                    best = distance;
                }
            if (float.IsPositiveInfinity(best)) return false;
            occupied.Add(AtCenter(anchor, size));
            return true;
        }

        static string GiverName(NPC npc) => npc.Data?.name ?? npc.characterId;

        RectTransform MakePin(RectTransform layer, NPC npc, float size, int font, float scale, Texture2D portrait)
        {
            string name = GiverName(npc);
            var pin = Box(layer, "Questgeber " + name, Vector2.zero, Vector2.zero, QuestGiver);
            var image = UiStyle.Shape(pin.GetComponent<Image>(), UiStyle.Pill, QuestGiver);
            image.pixelsPerUnitMultiplier = UiStyle.Pill.rect.height * scale / size;
            image.raycastTarget = true;
            var button = pin.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = image;
            if (layer == _largePinLayer)
                pin.gameObject.AddComponent<MapWaypointClick>().place = PlaceWaypoint;
            button.onClick.AddListener(() => SelectQuestGiver(npc == _destination ? null : npc));

            var label = CardLabel(pin, name, Vector2.zero, Vector2.zero, font, Ink);
            label.fontStyle = FontStyle.Bold;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            float textWidth = Mathf.Clamp(label.preferredWidth + 9f, 39f, scale == 1f ? 145f : 127f);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 9;
            label.resizeTextMaxSize = font;
            var text = (RectTransform)label.transform.parent;
            text.anchoredPosition = new Vector2((portrait != null ? size * 0.5f - 3f : 0f) / scale, 0f);
            text.sizeDelta = new Vector2(textWidth, size);
            text.localScale = Vector3.one / scale;
            if (scale == 1f) RegisterZoomText(label, font, text.sizeDelta);

            var face = new GameObject("Gesicht", typeof(RectTransform), typeof(RawImage));
            var frame = Box(pin, "Porträtrahmen", new Vector2(-textWidth * 0.5f / scale, 0f),
                Vector2.one * ((size - 4f) / scale), Color.white);
            var maskImage = UiStyle.Shape(frame.GetComponent<Image>(), UiStyle.PillPlain, Color.white);
            maskImage.type = Image.Type.Simple;
            frame.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            face.transform.SetParent(frame, false);
            var faceRect = (RectTransform)face.transform;
            faceRect.sizeDelta = frame.sizeDelta;
            var icon = face.GetComponent<RawImage>();
            icon.texture = portrait;
            icon.raycastTarget = false;
            icon.enabled = portrait != null;
            pin.sizeDelta = new Vector2(textWidth + (portrait != null ? size + 6f : 12f), size) / scale;
            return pin;
        }

        void PlaceWaypoint(PointerEventData pointer)
        {
            var camera = pointer.pressEventCamera;
            if (!IsOpen || !RectTransformUtility.RectangleContainsScreenPoint(_mapViewport, pointer.position, camera) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(_mapContent, pointer.position, camera, out var point) ||
                !_mapContent.rect.Contains(point)) return;

            _waypoint = new Vector3(_data.mapOriginX + _data.mapSize * 0.5f + point.x / Scale,
                0f, _data.mapOriginZ + _data.mapSize * 0.5f + point.y / Scale);
            _destination = null;
            _largeWaypoint.anchoredPosition = _miniWaypoint.anchoredPosition = point;
            _miniWaypoint.localScale = Vector3.one / _miniScale;
            _largeWaypoint.gameObject.SetActive(true);
            _miniWaypoint.gameObject.SetActive(true);
            _clearWaypoint.gameObject.SetActive(true);
            _nextRoute = 0f;
            UpdateQuestGivers(WorldStreamer.FocusPosition());
        }

        void SelectQuestGiver(NPC npc)
        {
            _waypoint = null;
            _largeWaypoint.gameObject.SetActive(false);
            _miniWaypoint.gameObject.SetActive(false);
            _clearWaypoint.gameObject.SetActive(false);
            _destination = npc;
            _nextRoute = 0f;
            if (npc != null)
            {
                UpdateQuestGivers(WorldStreamer.FocusPosition());
                return;
            }
            _routeLabel.text = ChooseTarget;
            _miniRouteLabel.transform.parent.gameObject.SetActive(false);
            DrawRoute(_largeRouteLayer, _largeLines, null, 0f);
            DrawRoute(_miniRouteLayer, _miniLines, null, 0f);
        }

        void DrawRoute(RectTransform root, List<RectTransform> lines, List<Vector3> points, float width)
        {
            int used = 0;
            if (points != null)
                for (int i = 1; i < points.Count; i++)
                {
                    Vector2 a = ToMap(points[i - 1].x, points[i - 1].z);
                    Vector2 b = ToMap(points[i].x, points[i].z);
                    Vector2 delta = b - a;
                    if (delta.sqrMagnitude < 0.001f) continue;
                    if (used == lines.Count) lines.Add(Box(root, "Routenabschnitt", Vector2.zero, Vector2.zero, Route));
                    var line = lines[used++];
                    line.gameObject.SetActive(true);
                    line.anchoredPosition = (a + b) * 0.5f;
                    line.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                    line.sizeDelta = new Vector2(delta.magnitude + width * 0.65f, width);
                }
            for (int i = used; i < lines.Count; i++) lines[i].gameObject.SetActive(false);
        }

        void AddMapLabel(RectTransform root, string caption, Vector2 anchor, bool district)
        {
            int font = district ? 16 : 13;
            var label = CardLabel(root, caption, Vector2.zero, Vector2.zero, font, Color.white);
            if (district) label.fontStyle = FontStyle.Bold;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 10;
            label.resizeTextMaxSize = font;
            var panel = (RectTransform)label.transform.parent;
            panel.sizeDelta = new Vector2(Mathf.Min(180f, label.preferredWidth + 18f), district ? 23f : 20f);
            panel.GetComponent<Image>().color = new Color32(21, 31, 40, district ? (byte)229 : (byte)206);
            _mapLabels.Add((panel, anchor, district));
            RegisterZoomText(label, font, panel.sizeDelta);
        }

        void RegisterZoomText(Text label, int font, Vector2 size)
        {
            _zoomText.Add((label, font, size));
            ResizeZoomText(label, font, size);
        }

        void RefreshZoomText()
        {
            foreach (var (label, font, size) in _zoomText) ResizeZoomText(label, font, size);
        }

        void ResizeZoomText(Text label, int font, Vector2 size)
        {
            float factor = 1f + (_zoom - 1f) * 0.55f;
            label.fontSize = label.resizeTextMaxSize = Mathf.RoundToInt(font * factor);
            label.resizeTextMinSize = Mathf.RoundToInt(9f * factor);
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = Vector2.one * 0.5f;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size * factor;
            rect.localScale = Vector3.one / factor;
        }

        readonly List<(RectTransform gross, RectTransform klein)> _mitspieler = new List<(RectTransform, RectTransform)>();
        static readonly Color MitspielerFarbe = new Color(0.35f, 0.8f, 1f);

        /// <summary>Koop: blaue Pfeile für die anderen. Auf der kleinen Karte bleiben sie am Rand stehen und zeigen die Richtung.</summary>
        void MitspielerZeigen(Vector2 ich)
        {
            var spieler = Koop.KoopManager.Instance != null ? Koop.KoopManager.Instance.Spieler : null;
            int anzahl = spieler != null ? spieler.Count : 0;
            while (_mitspieler.Count < anzahl)
            {
                var neu = (Marker(_mapViewport, PlayerSize), Marker(_miniPlayer.parent, MiniPlayerSize));
                neu.Item1.GetComponent<MapDirection>().color = MitspielerFarbe;
                neu.Item2.GetComponent<MapDirection>().color = MitspielerFarbe;
                _mitspieler.Add(neu);
            }
            const float rand = MiniPixels * .5f - 10f;
            for (int i = 0; i < _mitspieler.Count; i++)
            {
                var (gross, klein) = _mitspieler[i];
                bool da = i < anzahl && spieler[i].Stand.imSpiel;
                klein.gameObject.SetActive(da);
                gross.gameObject.SetActive(da);
                if (!da) continue;
                var t = spieler[i].transform;
                var ort = ToMap(t.position.x, t.position.z);
                var weg = (ort - ich) * _miniScale;
                klein.anchoredPosition = new Vector2(Mathf.Clamp(weg.x, -rand, rand), Mathf.Clamp(weg.y, -rand, rand));
                gross.anchoredPosition = _mapContent.anchoredPosition + ort * _zoom;
                gross.gameObject.SetActive(_mapViewport.rect.Contains(gross.anchoredPosition));
                klein.localRotation = gross.localRotation = Quaternion.Euler(0f, 0f, -t.eulerAngles.y);
            }
        }

        static RectTransform Marker(Transform parent, float size)
        {
            var marker = new GameObject("Spieler", typeof(RectTransform), typeof(CanvasRenderer), typeof(MapDirection));
            marker.transform.SetParent(parent, false);
            var arrow = marker.GetComponent<MapDirection>();
            arrow.color = You;
            arrow.raycastTarget = false;
            var rt = (RectTransform)marker.transform;
            rt.sizeDelta = Vector2.one * size;
            return rt;
        }

        static void LegendRow(RectTransform parent, string caption, Color color, float y)
        {
            Dot(parent, "Symbol", new Vector2(-94f, y), color, 10f);
            CardLabel(parent, caption, new Vector2(15f, y), new Vector2(174f, 26f), 17, Street).alignment = TextAnchor.MiddleLeft;
        }

        static void Dot(Transform parent, string name, Vector2 anchor, Color color, float size) =>
            Box(parent, name, anchor, Vector2.one * size, color).localRotation = Quaternion.Euler(0, 0, 45);

        static Text CardLabel(Transform parent, string caption, Vector2 anchor, Vector2 size, int font, Color color)
        {
            var rect = Box(parent, "Beschriftung", anchor, size, Color.clear);
            var text = UIFactory.Label(rect, "Text", font, TextAnchor.MiddleCenter, color, 0f);
            text.text = caption;
            text.raycastTarget = false;
            return text;
        }

        static RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 size, Color color)
        {
            var center = new Vector2(.5f, .5f);
            var rect = UIFactory.Panel(parent, name, center, center, center, anchor, size, color, false);
            rect.GetComponent<Image>().raycastTarget = false;
            return rect;
        }

        Vector2 ToMap(float x, float z) => new Vector2(
            x - _data.mapOriginX - _data.mapSize * .5f,
            z - _data.mapOriginZ - _data.mapSize * .5f) * Scale;
    }
}
