using System.Collections.Generic;
using System.IO;
using System.Text;
using Deutschland.Data;
using UnityEditor;
using UnityEngine;

namespace Deutschland.EditorTools
{
    /// <summary>
    /// Schreibt die Liste aller Sprachzeilen der Figuren nach Docs/Sprachzeilen.md und Docs/Sprachzeilen.csv
    /// und zeigt, welche MP3s schon unter StreamingAssets/Stimmen liegen.
    /// Gleiche Regeln wie im Spiel (NPC.cs): &lt;figur&gt;/greeting_1, idle_1, &lt;quest&gt;_offer_1, _accept_, _decline_, _inProgress_, _complete_.
    /// </summary>
    public static class Sprachzeilen
    {
        public struct Zeile
        {
            public string figur, name, datei, text, zweck;
        }

        [MenuItem("Deutschland/Sprachzeilen-Liste erzeugen", priority = 23)]
        static void Erzeugen()
        {
            var db = GameDatabase.LoadFromStreamingAssets();
            var zeilen = Sammeln(db);
            string root = Path.GetDirectoryName(Application.dataPath);
            string stimmen = Path.Combine(Application.streamingAssetsPath, "Stimmen");
            int vorhanden = 0;

            var md = new StringBuilder();
            md.AppendLine("# Sprachzeilen");
            md.AppendLine();
            md.AppendLine("Erzeugt mit **Deutschland → Sprachzeilen-Liste erzeugen**. MP3s nach `Assets/StreamingAssets/Stimmen/<Datei>` legen. Fehlt eine Datei, bleibt die Zeile stumm. Die Spielfigur spricht nicht.");
            md.AppendLine();
            string figur = null;
            foreach (var z in zeilen)
            {
                if (z.figur != figur)
                {
                    figur = z.figur;
                    md.AppendLine();
                    md.AppendLine($"## {z.name} (`{z.figur}`)");
                    md.AppendLine();
                    md.AppendLine("| Datei | Wofür | Text |");
                    md.AppendLine("| --- | --- | --- |");
                }
                bool da = File.Exists(Path.Combine(stimmen, z.datei));
                if (da) vorhanden++;
                md.AppendLine($"| `{z.datei}`{(da ? " ✓" : "")} | {z.zweck} | {z.text.Replace("|", "/").Replace("\n", " ")} |");
            }

            var csv = new StringBuilder("figur;datei;zweck;text\n");
            foreach (var z in zeilen) csv.AppendLine($"{z.figur};{z.datei};{z.zweck};\"{z.text.Replace("\"", "\"\"")}\"");

            Directory.CreateDirectory(Path.Combine(root, "Docs"));
            File.WriteAllText(Path.Combine(root, "Docs", "Sprachzeilen.md"), md.ToString(), new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(root, "Docs", "Sprachzeilen.csv"), csv.ToString(), new UTF8Encoding(true));
            Debug.Log($"[Stimmen] {zeilen.Count} Zeilen, davon {vorhanden} schon als MP3 vorhanden. Liste: Docs/Sprachzeilen.md und .csv");
        }

        public static List<Zeile> Sammeln(GameDatabase db)
        {
            var list = new List<Zeile>();
            MitRuelpser.Clear();
            foreach (var c in db.Characters.characters)
            {
                Add(list, c, c.greeting, "greeting", "Begrüßung");
                for (int i = 0; i < c.idleLines.Length; i++) list.Add(Make(c, $"idle_{i + 1}", "Smalltalk", c.idleLines[i]));
                for (int i = 0; i < c.ambientLines.Length; i++) list.Add(Make(c, $"ambient_{i + 1}", "Zuruf (Sprechblase in der Welt)", c.ambientLines[i]));
                list.Add(Make(c, "allgemein_gut_dass_du_da_bist", "Questziel bei ihr/ihm", "Ah, gut, dass du da bist."));
                list.Add(Make(c, "allgemein_noch_nicht", "Quest noch gesperrt", "Ich hätte da was für dich. Aber noch nicht."));

                foreach (var q in db.Quests.quests)
                {
                    if (q.giverId == c.id)
                    {
                        Add(list, c, q.dialogue.offer, q.id + "_offer", $"{q.title}: Angebot");
                        Add(list, c, q.dialogue.accept, q.id + "_accept", $"{q.title}: angenommen");
                        Add(list, c, q.dialogue.decline, q.id + "_decline", $"{q.title}: abgelehnt");
                        Add(list, c, q.dialogue.inProgress, q.id + "_inProgress", $"{q.title}: läuft noch");
                    }
                    foreach (var o in q.objectives)
                        if (o.type == "talk_to" && o.targetId == c.id)
                            Add(list, c, o.dialogue, $"{q.id}_{o.id}", $"{q.title}: Zwischenziel");
                    // Der Abschluss kommt von der Figur, mit der man am Ende spricht,
                    // sonst ruft der Questgeber an.
                    var last = q.objectives.Length > 0 ? q.objectives[q.objectives.Length - 1] : null;
                    bool talk = last != null && last.type == "talk_to";
                    if ((talk && last.targetId == c.id) || (!talk && q.giverId == c.id))
                        Add(list, c, q.dialogue.complete, q.id + "_complete", $"{q.title}: Abschluss{(talk ? "" : " (Anruf)")}");
                }
                if (c.id == Deutschland.Law.Fahndung.Zollstock)
                {
                    Add(list, c, db.Ordnung.fahndung.zurufe, "fahndung_zuruf", "Verfolgung: ruft vom Fahrrad");
                    Add(list, c, db.Ordnung.fahndung.gefasstZollstock, "fahndung_gefasst", "Verfolgung: gefasst");
                }
                foreach (var sendung in db.Radio.sendungen)
                    foreach (var z in sendung.zeilen)
                        if (z.figur == c.id && string.IsNullOrEmpty(z.datei)) list.Add(Make(c, "radio_" + z.nr, "Autoradio", z.text));
                if (MitRuelpser.Contains(c.id))
                    for (int r = 1; r <= Deutschland.Npcs.NPC.RuelpserAnzahl; r++)
                        list.Add(Make(c, $"ruelpser_{r}", "Rülpser (nur Geräusch, kein Text)", "*rülps*"));
            }

            // Erzähler im Intro: StreamingAssets/Stimmen/erzaehler/<panel>.mp3
            var intro = Deutschland.UI.IntroDaten.Laden();
            foreach (var p in intro.panels)
                list.Add(new Zeile
                {
                    figur = intro.sprecher,
                    name = "Erzähler (Intro)",
                    datei = $"{intro.sprecher}/{p.id}.mp3",
                    zweck = "Intro: " + p.kapitel,
                    text = p.text ?? ""
                });
            return list;
        }

        static void Add(List<Zeile> list, CharacterData c, string[] texts, string key, string zweck)
        {
            if (texts == null) return;
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i].Trim() == Deutschland.Npcs.NPC.RuelpsMarker) { MitRuelpser.Add(c.id); continue; }
                list.Add(Make(c, $"{key}_{i + 1}", zweck, texts[i]));
            }
        }

        static readonly HashSet<string> MitRuelpser = new HashSet<string>();

        static Zeile Make(CharacterData c, string key, string zweck, string text) => new Zeile
        {
            figur = c.id,
            name = c.name,
            datei = $"{c.id}/{key}.mp3",
            zweck = zweck,
            text = text ?? ""
        };
    }
}
