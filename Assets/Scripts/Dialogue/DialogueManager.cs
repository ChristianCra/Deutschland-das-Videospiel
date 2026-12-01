using System;
using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.UI;
using UnityEngine;

namespace Deutschland.Dialogue
{
    public struct DialogueLine
    {
        public string speaker;
        public string text;
        /// <summary>
        /// Sprachdatei ohne Endung, relativ zu StreamingAssets/Stimmen, z. B. "mr_geil/greeting_1".
        /// Leer = automatisch aus Sprecher und Text (siehe <see cref="VoicePlayer.AutoKey"/>).
        /// "-" = stumm (Hinweise, Questtitel).
        /// </summary>
        public string voice;
        public DialogueLine(string speaker, string text) { this.speaker = speaker; this.text = text; voice = null; }
        public DialogueLine(string speaker, string text, string voice) { this.speaker = speaker; this.text = text; this.voice = voice; }
    }

    public class DialogueChoice
    {
        public string label;
        public Action onChosen;
        public DialogueChoice(string label, Action onChosen) { this.label = label; this.onChosen = onChosen; }
    }

    /// <summary>
    /// Zeigt eine Folge von Dialogzeilen, optional mit Auswahl am Ende.
    /// Antworten sind klickbare Felder (oder Taste 1, 2, ...), weiter geht es mit Klick, E, Leertaste oder Enter.
    /// NPC-Zeilen werden vorgelesen, wenn es eine MP3 dazu gibt. Die Spielfigur spricht nicht.
    /// Die Spielfigur ist währenddessen gesperrt.
    /// </summary>
    public class DialogueManager : MonoBehaviour
    {
        public static DialogueManager Instance { get; private set; }

        public bool IsOpen { get; private set; }

        /// <summary>Frame, in dem der letzte Dialog geschlossen wurde. Verhindert, dass dasselbe E sofort neu öffnet.</summary>
        public int LastClosedFrame { get; private set; } = -1;

        /// <summary>True, solange ein Dialog offen ist oder in diesem Frame geschlossen wurde.</summary>
        public bool BlocksInput => IsOpen || LastClosedFrame == Time.frameCount;

        readonly Queue<DialogueLine> _lines = new Queue<DialogueLine>();
        List<DialogueChoice> _choices;
        Action _onFinished;
        DialogueLine _current;
        int _openedFrame;

        VoicePlayer _voice;

        void Awake()
        {
            Instance = this;
            _voice = gameObject.AddComponent<VoicePlayer>();
        }

        void OnEnable() => GameEvents.QuestFinished += OnQuestFinished;
        void OnDisable() => GameEvents.QuestFinished -= OnQuestFinished;

        /// <summary>
        /// Endet eine Quest nicht mit einem Gespräch, meldet sich der Questgeber per Telefon
        /// mit den Abschluss-Zeilen (Sprachdatei &lt;questgeber&gt;/&lt;quest&gt;_complete_N).
        /// </summary>
        void OnQuestFinished(string questId)
        {
            var gm = GameManager.Instance;
            var q = gm != null && gm.Database != null ? gm.Database.GetQuest(questId) : null;
            if (q == null || q.dialogue == null || q.dialogue.complete.Length == 0) return;
            var last = q.objectives.Length > 0 ? q.objectives[q.objectives.Length - 1] : null;
            if (last != null && last.type == "talk_to") return; // Das zeigt schon der NPC.
            var giver = gm.Database.GetCharacter(q.giverId);
            string speaker = (giver != null ? giver.name : q.giverId) + " (am Telefon)";
            var lines = new List<DialogueLine>();
            for (int i = 0; i < q.dialogue.complete.Length; i++)
                lines.Add(new DialogueLine(speaker, q.dialogue.complete[i], $"{q.giverId}/{q.id}_complete_{i + 1}"));
            // Erst im nächsten Frame und erst, wenn kein anderes Gespräch mehr offen ist.
            _pendingCalls.Enqueue(lines);
            ScheduleCall();
        }

        void ScheduleCall()
        {
            if (_pendingCalls.Count == 0 || _callScheduled || !isActiveAndEnabled) return;
            _callScheduled = true;
            StartCoroutine(NextCall());
        }

        readonly Queue<List<DialogueLine>> _pendingCalls = new Queue<List<DialogueLine>>();
        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <param name="choices">Auswahl nach der letzten Zeile, oder null.</param>
        /// <param name="onFinished">Wird aufgerufen, wenn der Dialog ohne Auswahl endet.</param>
        public void Show(IEnumerable<DialogueLine> lines, List<DialogueChoice> choices = null, Action onFinished = null)
        {
            _lines.Clear();
            foreach (var l in lines) _lines.Enqueue(l);
            if (_lines.Count == 0)
            {
                onFinished?.Invoke();
                return;
            }
            _choices = choices;
            _onFinished = onFinished;
            _openedFrame = Time.frameCount;
            IsOpen = true;
            SetPlayerLocked(true);
            Next();
        }

        void Next()
        {
            _current = _lines.Dequeue();
            bool last = _lines.Count == 0;
            List<string> labels = null;
            string footer;
            if (last && _choices != null && _choices.Count > 0)
            {
                labels = new List<string>();
                for (int i = 0; i < _choices.Count; i++) labels.Add($"{i + 1}  {_choices[i].label}");
                footer = "Antwort anklicken oder Zahl drücken";
            }
            else
            {
                footer = "Klick oder [E]  Weiter";
            }
            if (HUD.Instance != null) HUD.Instance.ShowDialogue(_current.speaker, _current.text, footer, labels, Choose, Advance);
            _voice.Play(_current);
        }

        /// <summary>Antwort i (ab 0) wählen, per Klick oder Zahlentaste.</summary>
        public void Choose(int index)
        {
            if (!IsOpen || _lines.Count > 0 || _choices == null || index < 0 || index >= _choices.Count) return;
            var choice = _choices[index];
            Close();
            choice.onChosen?.Invoke();
        }

        /// <summary>Nächste Zeile oder Ende. Bei offener Auswahl passiert nichts, dort muss man antworten.</summary>
        public void Advance()
        {
            if (!IsOpen || Time.frameCount == _openedFrame) return;
            if (GameManager.Instance != null && GameManager.Instance.Paused) return;
            bool last = _lines.Count == 0;
            if (last && _choices != null && _choices.Count > 0) return;
            if (last)
            {
                var done = _onFinished;
                Close();
                done?.Invoke();
            }
            else
            {
                Next();
            }
        }

        void Update()
        {
            if (!IsOpen || Time.frameCount == _openedFrame) return;
            if (GameManager.Instance != null && GameManager.Instance.Paused) return;

            bool last = _lines.Count == 0;
            if (last && _choices != null && _choices.Count > 0)
            {
                int n = InputReader.NumberPressed;
                if (n >= 1 && n <= _choices.Count) Choose(n - 1);
                return;
            }

            if (InputReader.AdvancePressed) Advance();
        }

        /// <summary>Dialog ohne Auswahl beenden, z. B. beim Wechsel ins Hauptmenü.</summary>
        public void Abort()
        {
            _pendingCalls.Clear();
            if (IsOpen) Close();
        }

        void Close()
        {
            IsOpen = false;
            LastClosedFrame = Time.frameCount;
            _choices = null;
            _onFinished = null;
            _voice.Stop();
            if (HUD.Instance != null) HUD.Instance.HideDialogue();
            SetPlayerLocked(false);
            ScheduleCall();
        }

        bool _callScheduled;

        // Einen Frame warten, damit das Ende des vorigen Dialogs (Callbacks, Auswahl) erst durchläuft.
        System.Collections.IEnumerator NextCall()
        {
            yield return null;
            if (IsOpen || _pendingCalls.Count == 0)
            {
                _callScheduled = false;
                yield break;
            }
            // Erst klingelt das Handy, dann ist die Person dran.
            Audio.Sfx.Play("telefon", 0.9f, 1f, 2.2f);
            yield return new WaitForSecondsRealtime(Audio.Sfx.Has("telefon") ? 1.6f : 0f);
            _callScheduled = false;
            if (IsOpen || _pendingCalls.Count == 0)
            {
                ScheduleCall();
                yield break;
            }
            Show(_pendingCalls.Dequeue());
        }

        static void SetPlayerLocked(bool locked)
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.player != null) gm.player.InputLocked = locked;
        }
    }
}
