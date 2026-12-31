using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Dialogue;
using Deutschland.Player;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Npcs
{
    /// <summary>
    /// Figur aus characters.json. Entscheidet beim Ansprechen, was gesagt wird:
    /// 1. Questziel "mit mir sprechen" offen → Abschluss-Dialog
    /// 2. Quest verfügbar → Angebot mit Annehmen/Ablehnen
    /// 3. Quest läuft → Erinnerung
    /// 4. Quest gesperrt → Hinweis auf fehlende Voraussetzung
    /// 5. sonst Begrüßung bzw. Smalltalk
    /// </summary>
    public partial class NPC : Interactable
    {
        [Tooltip("ID aus characters.json, z. B. 'tassenbaron'.")]
        public string characterId;

        CharacterData _data;
        int _idleIndex;
        Vector3 _home, _destination;
        float _nextWalk;
        bool _walking;
        bool IsSchradinus => characterId == "schradinus";
        bool _hasScooter;
        float _scooterDistance;
        const float ScooterStraight = 10f, ScooterRadius = .10f;
        const float ScooterHalfLap = ScooterStraight + Mathf.PI * ScooterRadius;

        public string HouseName { get; set; }
        public bool WanderNearby { get; set; }
        public bool Stationary { get; set; }
        public bool IsIndoors => !string.IsNullOrEmpty(HouseName);
        public Vector3 QuestPosition => HouseName == Haus27.Name ? Haus27.QuestPosition(transform.position) : IsIndoors ? _home + Vector3.back * 4.8f : transform.position;

        public CharacterData Data
        {
            get
            {
                if (_data == null && GameManager.Instance != null) _data = GameManager.Instance.Database.GetCharacter(characterId);
                return _data;
            }
        }

        string DisplayName => Data != null ? Data.name : characterId;

        internal QuestData WaitingQuest => GameManager.Instance?.Quests?.QuestWaitingForTalk(characterId);

        public override string Prompt
        {
            get
            {
                if (AtHome && !_visible) return $"Bei {DisplayName} klingeln";
                var waiting = WaitingQuest;
                var prompt = waiting != null ? GameManager.Instance.Quests.CurrentObjective(waiting)?.interactPrompt : null;
                return string.IsNullOrEmpty(prompt) ? $"Sprechen mit {DisplayName}" + (string.IsNullOrEmpty(Activity) ? "" : $" ({Activity})") : prompt;
            }
        }

        void Start()
        {
            _home = transform.position;
            _nextWalk = Time.time + Random.Range(0.7f, 3f);
            var rig = Characters.FigurRig.Attach(gameObject, characterId, false);
            if (characterId == "koenig_xxl") rig.AlignModelToFeet();
            _hasScooter = IsSchradinus && transform.Find("Modell/Senioren-Scooter") != null;
            if (_hasScooter)
            {
                var pose = ScooterPose(0f);
                transform.SetPositionAndRotation(pose.position, pose.rotation);
            }
            var nameTag = GetComponent<NameTag>();
            if (nameTag == null)
            {
                nameTag = gameObject.AddComponent<NameTag>();
                nameTag.height = 1.35f;
            }
            nameTag.text = DisplayName;
            BeginRoutine();
            if (Data == null) Debug.LogWarning($"[NPC] Unbekannte characterId '{characterId}' an {name}.");
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (Data == null || gm == null || gm.Paused || gm.InCharacterSelect || gm.player == null) return;
            if (FollowRoutine(gm.player.transform.position) || (!WanderNearby && Data.questIds.Length == 0)) return;
            if (IsSchradinus)
            {
                if (_hasScooter) DriveScooter(gm.player.transform.position);
                return;
            }

            var toPlayer = gm.player.transform.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.sqrMagnitude;
            if (distance > 85f * 85f) return;
            if (distance < 3.2f * 3.2f)
            {
                if (!IsIndoors || HasLineOfSight(gm.player.transform.position)) TurnTowards(toPlayer);
                return;
            }

            if (Stationary || AtHome || (DialogueManager.Instance != null && DialogueManager.Instance.IsOpen && distance < 8f * 8f)) return;

            if (!_walking)
            {
                if (Time.time < _nextWalk) return;
                var heading = IsIndoors ? Vector2.right * (Random.value < 0.5f ? -1f : 1f) : Random.insideUnitCircle.normalized;
                float radius = IsIndoors ? 1.65f : Random.Range(2f, 3.6f);
                var offset = new Vector3(heading.x, 0f, heading.y) * radius;
                var fromHome = transform.position - _home;
                fromHome.y = 0f;
                bool atHome = fromHome.sqrMagnitude < 0.1f;
                _destination = atHome ? _home + offset : _home;
                _nextWalk = Time.time + Random.Range(1.4f, 3.5f);
                _walking = ClearPath(_destination);
                if (!_walking) return;
            }

            var direction = _destination - transform.position;
            direction.y = 0f;
            TurnTowards(direction);
            float step = Mathf.Min(direction.magnitude, 1.3f * Time.deltaTime);
            var next = transform.position + direction.normalized * step;
            if (!ClearPath(next))
            {
                _walking = false;
                _nextWalk = Time.time + 1.4f;
                return;
            }
            var landscape = WorldStreamer.Instance?.Landscape;
            if (!IsIndoors && landscape != null)
                next.y = _home.y + landscape.Height(next.x, next.z) - landscape.Height(_home.x, _home.z);
            transform.position = next;
            if (direction.sqrMagnitude <= step * step)
            {
                _walking = false;
                _nextWalk = Time.time + Random.Range(1.4f, 3.5f);
            }
        }

        // Two straights and two semicircles fit inside the 2.5 m Hauptstraße sidewalk.
        Vector3 ScooterPoint(float distance)
        {
            distance = Mathf.Repeat(distance, 2f * ScooterHalfLap);
            float side = distance < ScooterHalfLap ? 1f : -1f;
            distance = Mathf.Repeat(distance, ScooterHalfLap);
            if (distance < ScooterStraight)
                return _home + new Vector3(side * (distance - ScooterStraight * .5f), 0f, -side * ScooterRadius);
            float angle = (distance - ScooterStraight) / ScooterRadius;
            return _home + new Vector3(side * (ScooterStraight * .5f + ScooterRadius * Mathf.Sin(angle)),
                0f, -side * ScooterRadius * Mathf.Cos(angle));
        }

        Pose ScooterPose(float distance)
        {
            var point = ScooterPoint(distance);
            var heading = (ScooterPoint(distance + .015f) - point).normalized;
            // The NPC pivot sits under the seat, behind the middle of the scooter.
            return new Pose(point - heading * .4545f, Quaternion.LookRotation(heading));
        }

        void DriveScooter(Vector3 player)
        {
            if (DialogueManager.Instance != null && DialogueManager.Instance.IsOpen) return;
            float straightLeft = ScooterStraight - Mathf.Repeat(_scooterDistance, ScooterHalfLap);
            float speed = straightLeft <= .75f * Time.deltaTime ? .22f : .75f;
            float next = Mathf.Repeat(_scooterDistance + speed * Time.deltaTime, 2f * ScooterHalfLap);
            var pose = ScooterPose(next);
            var position = pose.position;
            player.y = position.y;
            if ((player - position).sqrMagnitude < 1.65f * 1.65f || !ClearPath(position)) return;
            _scooterDistance = next;
            transform.SetPositionAndRotation(position, pose.rotation);
        }

        bool ClearPath(Vector3 destination)
        {
            var direction = destination - transform.position;
            direction.y = 0f;
            float length = direction.magnitude;
            if (length < .001f) return true;
            var center = transform.position;
            return !Physics.CapsuleCast(center + Vector3.down * .47f, center + Vector3.up * .37f, .32f,
                direction / length, length, ~0, QueryTriggerInteraction.Ignore);
        }

        void TurnTowards(Vector3 direction)
        {
            if (direction.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 240f * Time.deltaTime);
        }

        public bool HasLineOfSight(Vector3 from)
        {
            return !Physics.Linecast(from, transform.position, out var hit, ~0, QueryTriggerInteraction.Ignore)
                || hit.collider.transform.IsChildOf(transform);
        }

        public override void Interact(PlayerInteractor player)
        {
            var gm = GameManager.Instance;
            var dm = DialogueManager.Instance;
            if (gm == null || dm == null || Data == null) return;
            if (!_visible) Show(true);

            var quests = gm.Quests;
            quests.ReconcileCollectionProgress();
            quests.NotifyTalkedToGiver(characterId);

            // 1. Ein aktives Questziel wartet auf ein Gespräch mit dieser Figur.
            var waiting = WaitingQuest;
            if (waiting != null)
            {
                bool finishesQuest = quests.GetState(waiting.id).objectiveIndex == waiting.objectives.Length - 1;
                var objective = quests.CurrentObjective(waiting);
                var lines = objective.dialogue.Length > 0
                    ? Lines(objective.dialogue, waiting.id + "_" + objective.id)
                    : finishesQuest && waiting.dialogue.complete.Length > 0
                        ? Lines(waiting.dialogue.complete, waiting.id + "_complete")
                        : new List<DialogueLine> { new DialogueLine(DisplayName, "Ah, gut, dass du da bist.", Voice("allgemein_gut_dass_du_da_bist")) };
                ShowInteraction(dm, lines, onFinished: () => GameEvents.RaiseTalkedTo(characterId));
                gm.MarkMet(characterId);
                return;
            }

            // 2.-4. Quests dieser Figur in der Reihenfolge aus characters.json.
            foreach (var questId in Data.questIds)
            {
                var q = gm.Database.GetQuest(questId);
                var state = quests.GetState(questId);
                if (q == null || state == null) continue;

                if (state.status == Quests.QuestStatus.Active)
                {
                    var reminder = q.dialogue.inProgress.Length > 0
                        ? Lines(q.dialogue.inProgress, q.id + "_inProgress")
                        : new List<DialogueLine> { new DialogueLine(DisplayName, $"Wie läuft es mit \"{q.title}\"?", "-") };
                    ShowInteraction(dm, reminder);
                    return;
                }

                if (state.status == Quests.QuestStatus.Completed) continue;
                if (quests.PrototypeOnly && !q.prototype) break; // Quest hat noch keine Szene.

                if (quests.IsAvailable(q))
                {
                    OfferQuest(q, gm);
                    return;
                }

                string unmet = quests.DescribeUnmet(q);
                if (state.triggered && unmet != null)
                {
                    ShowInteraction(dm, new List<DialogueLine>
                    {
                        new DialogueLine(DisplayName, "Ich hätte da was für dich. Aber noch nicht.", Voice("allgemein_noch_nicht")),
                        new DialogueLine("Hinweis", $"Voraussetzung für \"{q.title}\": {unmet}", "-")
                    });
                    return;
                }
                break; // Spätere Quests sind erst recht noch gesperrt.
            }

            // 5. Begrüßung beim ersten Treffen, danach Smalltalk.
            List<DialogueLine> talk;
            if (!gm.HasMet(characterId) || Data.idleLines.Length == 0)
            {
                talk = Lines(Data.greeting, "greeting");
            }
            else
            {
                int i = _idleIndex % Data.idleLines.Length;
                talk = Lines(new[] { Data.idleLines[i] }, $"idle_{i + 1}", false);
                _idleIndex++;
            }
            gm.MarkMet(characterId);
            ShowInteraction(dm, talk, onFinished: () => GameEvents.RaiseTalkedTo(characterId));
        }

        void ShowInteraction(DialogueManager dm, List<DialogueLine> lines, List<DialogueChoice> choices = null, System.Action onFinished = null)
        {
            if (IsSchradinus)
                lines.Insert(0, new DialogueLine(DisplayName, "Wieviel Q hat das H?", Voice("ansprache")));
            dm.Show(lines, choices, onFinished);
        }

        void OfferQuest(QuestData q, GameManager gm)
        {
            var lines = new List<DialogueLine>();
            if (!gm.HasMet(characterId)) lines.AddRange(Lines(Data.greeting, "greeting"));
            gm.MarkMet(characterId);

            if (q.dialogue.offer.Length > 0)
                lines.AddRange(Lines(q.dialogue.offer, q.id + "_offer"));
            else
                lines.Add(new DialogueLine(DisplayName, q.summary, "-"));
            lines.Add(new DialogueLine("Quest", $"{q.title}: {q.summary}", "-"));

            var choices = new List<DialogueChoice>
            {
                new DialogueChoice(string.IsNullOrEmpty(q.dialogue.acceptAnswer) ? "Annehmen" : q.dialogue.acceptAnswer, () =>
                {
                    gm.Quests.Accept(q.id);
                    if (q.dialogue.accept.Length > 0) DialogueManager.Instance.Show(Lines(q.dialogue.accept, q.id + "_accept"));
                }),
                new DialogueChoice(string.IsNullOrEmpty(q.dialogue.declineAnswer) ? "Ablehnen" : q.dialogue.declineAnswer, () =>
                {
                    if (q.dialogue.decline.Length > 0) DialogueManager.Instance.Show(Lines(q.dialogue.decline, q.id + "_decline"));
                })
            };
            ShowInteraction(DialogueManager.Instance, lines, choices);
        }

        /// <summary>Zeilen mit Sprachdatei "&lt;figur&gt;/&lt;key&gt;_1", "_2", ... (siehe Docs/Sprachzeilen.md).</summary>
        List<DialogueLine> Lines(string[] texts, string key, bool numbered = true)
        {
            var list = new List<DialogueLine>();
            for (int i = 0; i < texts.Length; i++)
            {
                // Rülpser sind eigene Zeilen mit eigener Audiodatei: "<figur>/ruelpser_1" bis "_3", zufällig.
                bool ruelps = texts[i].Trim() == RuelpsMarker;
                list.Add(new DialogueLine(DisplayName, texts[i], Voice(ruelps ? $"ruelpser_{UnityEngine.Random.Range(1, RuelpserAnzahl + 1)}" : numbered ? $"{key}_{i + 1}" : key)));
            }
            return list;
        }

        /// <summary>Eine Dialogzeile, die nur aus diesem Text besteht, spielt einen Rülpser statt einer Sprachzeile.</summary>
        public const string RuelpsMarker = "*rülps*";
        public const int RuelpserAnzahl = 3;

        /// <summary>Pfad der Sprachdatei dieser Figur, relativ zu StreamingAssets/Stimmen, ohne .mp3.</summary>
        string Voice(string key) => characterId + "/" + key;
    }
}

