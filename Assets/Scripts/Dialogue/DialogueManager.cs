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
        public DialogueLine(string speaker, string text) { this.speaker = speaker; this.text = text; }
    }

    public class DialogueChoice
    {
        public string label;
        public Action onChosen;
        public DialogueChoice(string label, Action onChosen) { this.label = label; this.onChosen = onChosen; }
    }

    /// <summary>
    /// Zeigt eine Folge von Dialogzeilen, optional mit Auswahl am Ende (Taste 1, 2, ...).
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

        void Awake() => Instance = this;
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
            string footer;
            if (last && _choices != null && _choices.Count > 0)
            {
                var parts = new List<string>();
                for (int i = 0; i < _choices.Count; i++) parts.Add($"[{i + 1}] {_choices[i].label}");
                footer = string.Join("     ", parts);
            }
            else
            {
                footer = "[E] Weiter";
            }
            if (HUD.Instance != null) HUD.Instance.ShowDialogue(_current.speaker, _current.text, footer);
        }

        void Update()
        {
            if (!IsOpen || Time.frameCount == _openedFrame) return;
            if (GameManager.Instance != null && GameManager.Instance.Paused) return;

            bool last = _lines.Count == 0;
            if (last && _choices != null && _choices.Count > 0)
            {
                int n = InputReader.NumberPressed;
                if (n >= 1 && n <= _choices.Count)
                {
                    var choice = _choices[n - 1];
                    Close();
                    choice.onChosen?.Invoke();
                }
                return;
            }

            if (InputReader.AdvancePressed)
            {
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
        }

        /// <summary>Dialog ohne Auswahl beenden, z. B. beim Wechsel ins Hauptmenü.</summary>
        public void Abort()
        {
            if (IsOpen) Close();
        }

        void Close()
        {
            IsOpen = false;
            LastClosedFrame = Time.frameCount;
            _choices = null;
            _onFinished = null;
            if (HUD.Instance != null) HUD.Instance.HideDialogue();
            SetPlayerLocked(false);
        }

        static void SetPlayerLocked(bool locked)
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.player != null) gm.player.InputLocked = locked;
        }
    }
}
