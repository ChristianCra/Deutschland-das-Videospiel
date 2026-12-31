using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Deutschland.Law;
using Deutschland.Quests;
using Deutschland.Stats;
using Deutschland.Vehicles;
using UnityEngine;

namespace Deutschland.Save
{
    [Serializable]
    public class SaveData
    {
        /// <summary>
        /// 2 = mit Garage (Phase 2), 3 = mit Führerschein, Flensburg-Akte und TÖV (Phase 3),
        /// 4 = mit Immobilien und Unternehmen (Phase 6).
        /// Ältere Spielstände werden beim Laden ergänzt.
        /// </summary>
        public int version = 4;
        public string savedAt;
        public PlayerStats stats;
        public Inventory inventory;
        public List<QuestRuntime> quests = new List<QuestRuntime>();
        public List<QuestObjectUse> questObjectUses = new List<QuestObjectUse>();
        public Vector3 playerPosition;
        public List<string> metCharacters = new List<string>();
        public Garage garage;
        public DriverRecord fahrer;
        public Economy.WirtschaftState wirtschaft;
        /// <summary>Eigenes Zuhause (wohnen.json). Fehlt in älteren Spielständen, dann leer.</summary>
        public Wohnen.ZuhauseState zuhause;
        /// <summary>Für die Speicherplatz-Liste: Name der Figur und Spielzeit in Sekunden (ab den Menüs).</summary>
        public string figur;
        public Characters.PlayerLook aussehen;
        public float spielzeit;
        /// <summary>Kalender, Wetter, Müll, Nachbarn (Alltag). Fehlt bei älteren Spielständen.</summary>
        public Alltag.AlltagState alltag;
        /// <summary>Uhrzeit 0–24, daraus folgen auch die Orte aller Figuren. -1 bei älteren Spielständen.</summary>
        public float uhrzeit = -1f;
    }

    [Serializable]
    public struct QuestObjectUse
    {
        public string id;
        public int count;
    }

    /// <summary>Was die Speicherplatz-Liste über einen Platz zeigt.</summary>
    public struct SaveSlotInfo
    {
        public int slot;
        public bool exists;
        public string savedAt;
        public string figur;
        public int kontostand;
        public float spielzeit;
        public DateTime geschrieben;
    }

    /// <summary>
    /// Speichert Spielstände als JSON in Application.persistentDataPath.
    /// Platz 0 ist der Schnellspeicher (F5/F9, Datei spielstand.json wie vor den Menüs),
    /// 1 bis 3 sind freie Plätze, 4 ist der automatische Spielstand.
    /// </summary>
    public static class SaveSystem
    {
        public const int QuickSlot = 0;
        public const int FirstManualSlot = 1;
        public const int LastManualSlot = 3;
        public const int AutoSlot = 4;
        public const int SlotCount = 5;

        public static string SlotName(int slot) =>
            slot == QuickSlot ? "Schnellspeicher" : slot == AutoSlot ? "Automatisch" : $"Platz {slot}";

        public static string PathFor(int slot) =>
            Path.Combine(Application.persistentDataPath, slot == QuickSlot ? "spielstand.json" : slot == AutoSlot ? "spielstand_auto.json" : $"spielstand_{slot}.json");

        /// <summary>Alter Name, zeigt auf den Schnellspeicher.</summary>
        public static string SavePath => PathFor(QuickSlot);

        public static bool Exists(int slot) => File.Exists(PathFor(slot));

        public static bool HasSave => Read(QuickSlot, logErrors: false) != null;

        public static bool HasAnySave => LatestSlot >= 0;

        /// <summary>Neuester lesbarer Platz, -1 wenn keiner lesbar ist.</summary>
        public static int LatestSlot
        {
            get
            {
                int best = -1;
                DateTime bestTime = DateTime.MinValue;
                for (int i = 0; i < SlotCount; i++)
                {
                    if (!Exists(i)) continue;
                    var t = File.GetLastWriteTimeUtc(PathFor(i));
                    if (t <= bestTime || Read(i, logErrors: false) == null) continue;
                    bestTime = t;
                    best = i;
                }
                return best;
            }
        }

        public static bool Write(SaveData data, int slot = QuickSlot)
        {
            string path = PathFor(slot);
            string tempPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                data.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                byte[] json = Encoding.UTF8.GetBytes(JsonUtility.ToJson(data, true));
                Directory.CreateDirectory(Application.persistentDataPath);
                using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(json, 0, json.Length);
                    stream.Flush(flushToDisk: true);
                }

                if (File.Exists(path)) File.Replace(tempPath, path, null);
                else File.Move(tempPath, path);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError($"[SaveSystem] {SlotName(slot)} konnte nicht gespeichert werden: {e.Message}");
                return false;
            }
            finally
            {
                try { File.Delete(tempPath); }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    Debug.LogWarning($"[SaveSystem] Temporäre Datei konnte nicht entfernt werden: {e.Message}");
                }
            }
        }

        public static SaveData Read(int slot = QuickSlot) => Read(slot, logErrors: true);

        static SaveData Read(int slot, bool logErrors)
        {
            if (!Exists(slot)) return null;
            try
            {
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(PathFor(slot)));
                return data?.stats != null ? data : null;
            }
            catch (Exception e)
            {
                if (logErrors) Debug.LogError($"[SaveSystem] {SlotName(slot)} konnte nicht gelesen werden: {e.Message}");
                return null;
            }
        }

        public static SaveSlotInfo Info(int slot)
        {
            var info = new SaveSlotInfo { slot = slot };
            var data = Read(slot, logErrors: false);
            if (data == null) return info;
            info.exists = true;
            info.savedAt = data.savedAt;
            info.figur = !string.IsNullOrEmpty(data.figur) ? data.figur : data.stats.playerCharacterId;
            info.kontostand = data.stats.kontostand;
            info.spielzeit = data.spielzeit;
            info.geschrieben = File.GetLastWriteTime(PathFor(slot));
            return info;
        }

        public static void Delete(int slot = QuickSlot)
        {
            if (Exists(slot)) File.Delete(PathFor(slot));
        }
    }
}
