using System;
using System.Collections.Generic;
using Deutschland.Data;
using Deutschland.Dialogue;
using UnityEngine;

namespace Deutschland.Law
{
    /// <summary>
    /// Multiple-Choice-Prüfung über den DialogueManager (Theorieprüfung, MPU).
    /// Fragen und Antworten werden gemischt. Antworten mit 1, 2, 3 wählen.
    /// </summary>
    public static class Quiz
    {
        public static void Run(string speaker, string title, QuizFrage[] pool, int count, int maxFehler, Action<bool, int> done)
        {
            var dm = DialogueManager.Instance;
            if (dm == null || pool == null || pool.Length == 0)
            {
                done?.Invoke(true, 0);
                return;
            }

            var fragen = new List<QuizFrage>(pool);
            for (int i = fragen.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (fragen[i], fragen[j]) = (fragen[j], fragen[i]);
            }
            count = Mathf.Min(count, fragen.Count);
            int fehler = 0;

            void Ask(int index)
            {
                if (index >= count)
                {
                    bool ok = fehler <= maxFehler;
                    dm.Show(new[] { new DialogueLine(speaker, ok
                        ? $"{title} bestanden! {fehler} Fehler. Glückwunsch, das hätte ich nicht gedacht."
                        : $"{title} nicht bestanden. {fehler} Fehler, erlaubt sind {maxFehler}. Die Gebühr ist weg.") },
                        null, () => done?.Invoke(ok, fehler));
                    return;
                }

                var q = fragen[index];
                // Antworten mischen, damit die richtige nicht immer oben steht.
                var order = new List<int>();
                for (int a = 0; a < q.antworten.Length; a++) order.Add(a);
                for (int a = order.Count - 1; a > 0; a--)
                {
                    int b = UnityEngine.Random.Range(0, a + 1);
                    (order[a], order[b]) = (order[b], order[a]);
                }

                var body = new System.Text.StringBuilder($"Frage {index + 1} von {count}: {q.frage}\n");
                var choices = new List<DialogueChoice>();
                for (int k = 0; k < order.Count; k++)
                {
                    int original = order[k];
                    body.Append($"\n{k + 1}) {q.antworten[original]}");
                    choices.Add(new DialogueChoice($"Antwort {k + 1}", () =>
                    {
                        if (original != q.richtig) fehler++;
                        Ask(index + 1);
                    }));
                }
                dm.Show(new[] { new DialogueLine(speaker, body.ToString()) }, choices);
            }

            Ask(0);
        }
    }
}
