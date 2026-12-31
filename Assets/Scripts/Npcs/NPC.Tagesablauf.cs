using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Dialogue;
using Deutschland.UI;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Npcs
{
    /// <summary>
    /// Tagesablauf aus tagesablauf.json. Der Ort folgt allein aus der Uhrzeit, deshalb reicht die Uhr im Spielstand.
    /// Wer gesehen wird, geht zu Fuß. Wer nicht gesehen wird, wird umgesetzt, das kostet nur einen Vergleich pro Sekunde.
    /// </summary>
    public partial class NPC
    {
        const float WalkSpeed = 1.7f;
        /// <summary>Weiter geht niemand zu Fuß. Solche Wege beginnen erst, wenn keiner hinsieht.</summary>
        const float LongestWalk = 130f;

        Tagesablauf _routine;
        Tagesort _place, _goal;
        List<Vector3> _way;
        int _step;
        float _nextCheck, _nextWay, _lastHour, _patience, _stuck;
        bool _jump = true, _visible = true;

        /// <summary>Im Haus: zu sehen ist nur das Namensschild an der Tür.</summary>
        public bool AtHome => _place != null && _place.zuhause && _way == null;

        string Activity => _way != null ? "unterwegs" : _place?.was;

        void BeginRoutine()
        {
            _routine = IsIndoors || Stationary ? null : GameManager.Instance?.Database?.Tagesablauf.For(characterId);
            if (_routine != null) GameManager.Instance.GameStarted += JumpToSchedule;
        }

        void OnDestroy()
        {
            if (_routine != null && GameManager.Instance != null) GameManager.Instance.GameStarted -= JumpToSchedule;
        }

        void JumpToSchedule() => _jump = true;

        /// <summary>True, wenn der Tagesablauf die Figur gerade führt und sie nicht selbst umherläuft.</summary>
        bool FollowRoutine(Vector3 player)
        {
            if (_routine == null || DayNightCycle.Instance == null) return false;
            if (_way != null && !_jump) { Walk(player); return true; }
            if (!_jump && Time.time < _nextCheck) return AtHome && !_visible;
            _nextCheck = Time.time + Random.Range(.8f, 1.2f);

            float hour = DayNightCycle.Instance.Hour;
            // Geschlafen oder geladen: Alle sind schon dort, wo sie jetzt hingehören.
            if (Mathf.Abs(Mathf.DeltaAngle(_lastHour * 15f, hour * 15f)) > 7f) _jump = true;
            _lastHour = hour;
            bool talking = DialogueManager.Instance != null && DialogueManager.Instance.IsOpen;
            if (_jump)
            {
                _jump = false;
                Arrive(_goal = _routine.At(hour), true);
                return AtHome;
            }
            // Wer auf ein Questgespräch wartet, geht nicht weg.
            if (WaitingQuest == null) _goal = _routine.At(hour);
            if (_goal != _place && !talking)
            {
                var target = At(_goal);
                if (!Seen(transform.position, player) && !Seen(target, player)) Arrive(_goal, true);
                else if (Time.time >= _nextWay)
                {
                    _nextWay = Time.time + 6f;
                    _way = Flat(target - transform.position).magnitude > LongestWalk ? null : QuestRoute.Connect(WorldStreamer.Instance.Map, WorldStreamer.Instance, Flat(transform.position), Flat(target));
                    _step = 1;
                    _stuck = _patience = 0f;
                    if (_way != null) { Show(true); return true; }
                }
            }
            // Wer geöffnet hat, geht wieder hinein, sobald man weg ist.
            else if (AtHome && _visible && !talking && Flat(player - transform.position).sqrMagnitude > 36f) Show(false);
            return AtHome && !_visible;
        }

        void Walk(Vector3 player)
        {
            var target = At(_goal);
            if (!Seen(transform.position, player) && !Seen(target, player)) { Arrive(_goal, true); return; }

            var toPlayer = Flat(player - transform.position);
            bool talking = DialogueManager.Instance != null && DialogueManager.Instance.IsOpen && toPlayer.sqrMagnitude < 64f;
            // Wer nur im Weg steht, hält niemanden länger als acht Sekunden auf.
            _patience = toPlayer.sqrMagnitude < 2.4f * 2.4f ? _patience + Time.deltaTime : 0f;
            if (talking || _patience > 0f && _patience < 8f) { TurnTowards(toPlayer); return; }

            var direction = Flat(_way[_step] - transform.position);
            float step = Mathf.Min(direction.magnitude, WalkSpeed * Time.deltaTime);
            var next = transform.position + direction.normalized * step;
            TurnTowards(direction);
            if (!ClearPath(next))
            {
                _stuck += Time.deltaTime;
                // Etwas steht im Weg: hier warten und später einen neuen Weg suchen.
                if (_stuck > 3f) { _way = null; _place = null; Settle(transform.position); }
                return;
            }
            _stuck = 0f;
            next.y = GroundY(next);
            transform.position = next;
            if (direction.magnitude <= step + .05f && ++_step >= _way.Count) Arrive(_goal, false);
        }

        void Arrive(Tagesort place, bool jump)
        {
            _place = place;
            _way = null;
            Settle(jump ? At(place) : transform.position);
            Show(!place.zuhause);
        }

        void Settle(Vector3 position)
        {
            transform.position = position;
            _home = position;
            _walking = false;
            _nextWalk = Time.time + Random.Range(1.4f, 3.5f);
        }

        void Show(bool visible)
        {
            _visible = visible;
            foreach (Transform child in transform)
                if (child.name != "NameTag") child.gameObject.SetActive(visible);
            if (TryGetComponent<Collider>(out var body)) body.isTrigger = !visible;
            if (TryGetComponent<Zurufe>(out var calls)) calls.enabled = visible;
            if (TryGetComponent<Characters.DauerVape>(out var vape)) vape.enabled = visible;
            GetComponent<NameTag>().SetText(visible ? DisplayName : DisplayName + "\nzu Hause");
        }

        Vector3 At(Tagesort place)
        {
            var position = new Vector3(place.x, 0f, place.z);
            position.y = GroundY(position);
            return position;
        }

        float GroundY(Vector3 position)
        {
            var landscape = WorldStreamer.Instance?.Landscape;
            return landscape == null ? _home.y : _home.y + landscape.Height(position.x, position.z) - landscape.Height(_home.x, _home.z);
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        static bool Seen(Vector3 position, Vector3 player)
        {
            float distance = Flat(position - player).magnitude;
            if (distance < 25f) return true;
            if (distance > 90f || Camera.main == null) return false;
            var view = Camera.main.WorldToViewportPoint(position);
            return view.z > 0f && view.x > -.1f && view.x < 1.1f && view.y > -.2f && view.y < 1.2f;
        }
    }
}
