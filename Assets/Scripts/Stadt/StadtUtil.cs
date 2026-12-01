using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Dialogue;
using UnityEngine;

namespace Deutschland.Stadt
{
    /// <summary>Kleine Helfer für Werkstatt, Bus und Läden.</summary>
    public static class StadtUtil
    {
        /// <summary>Mehr Antworten passen nicht gut über das Dialogfeld. Der Rest kommt auf "Weiter ...".</summary>
        public const int MaxAntworten = 6;

        public static string Pick(string[] pool, string fallback) =>
            pool == null || pool.Length == 0 ? fallback : pool[Random.Range(0, pool.Length)];

        /// <summary>
        /// Zeigt eine Zeile mit Antworten. Sind es mehr als <see cref="MaxAntworten"/>, wird geblättert.
        /// abbrechen (optional) steht auf jeder Seite als letzte Antwort.
        /// </summary>
        public static void Auswahl(string sprecher, string text, List<DialogueChoice> antworten, DialogueChoice abbrechen, int seite = 0)
        {
            var dm = DialogueManager.Instance;
            if (dm == null) return;
            int proSeite = MaxAntworten - (abbrechen != null ? 1 : 0);
            bool blaettern = antworten.Count > proSeite;
            if (blaettern) proSeite--;
            int start = seite * proSeite;
            if (start >= antworten.Count) start = seite = 0;

            var choices = new List<DialogueChoice>();
            for (int i = start; i < Mathf.Min(antworten.Count, start + proSeite); i++) choices.Add(antworten[i]);
            if (blaettern)
            {
                int naechste = start + proSeite >= antworten.Count ? 0 : seite + 1;
                choices.Add(new DialogueChoice(naechste == 0 ? "Zurück zum Anfang ..." : "Weitere ...", () => Auswahl(sprecher, text, antworten, abbrechen, naechste)));
            }
            if (abbrechen != null) choices.Add(abbrechen);
            dm.Show(new[] { new DialogueLine(sprecher, text) }, choices);
        }

        /// <summary>Kurze Antwort einer Figur ohne Auswahl.</summary>
        public static void Sagen(string sprecher, string text)
        {
            var dm = DialogueManager.Instance;
            if (dm != null && !string.IsNullOrEmpty(text)) dm.Show(new[] { new DialogueLine(sprecher, text) });
            else if (!string.IsNullOrEmpty(text)) GameEvents.RaiseToast(text);
        }

        /// <summary>Zieht Geld ab, wenn es reicht.</summary>
        public static bool Bezahlen(int euro)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Stats == null) return false;
            if (euro <= 0) return true;
            if (gm.Stats.kontostand < euro) return false;
            gm.Stats.AddMoney(-euro);
            return true;
        }

        /// <summary>Anzahl eines Gegenstands im Inventar (Pfandflaschen gibt es mehrfach).</summary>
        public static int Anzahl(string itemId)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Inventory == null || string.IsNullOrEmpty(itemId)) return 0;
            int n = 0;
            foreach (var i in gm.Inventory.items) if (i == itemId) n++;
            return n;
        }

        /// <summary>Schild an einem eigenen, unskalierten Objekt.</summary>
        public static void Schild(Transform parent, string name, Vector3 position, string text, float hoehe, Color farbe)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            Vehicles.VehicleFactory.Label(go, text, hoehe, farbe);
        }
    }
}
