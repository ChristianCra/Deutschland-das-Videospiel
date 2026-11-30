using System;
using System.Collections.Generic;
using System.IO;
using Deutschland.Quests;
using Deutschland.Stats;
using UnityEngine;

namespace Deutschland.Save
{
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public string savedAt;
        public PlayerStats stats;
        public Inventory inventory;
        public List<QuestRuntime> quests = new List<QuestRuntime>();
        public Vector3 playerPosition;
        public List<string> metCharacters = new List<string>();
    }

    /// <summary>Speichert den Spielstand als JSON in Application.persistentDataPath.</summary>
    public static class SaveSystem
    {
        const string FileName = "spielstand.json";

        public static string SavePath => Path.Combine(Application.persistentDataPath, FileName);

        public static bool HasSave => File.Exists(SavePath);

        public static void Write(SaveData data)
        {
            data.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
        }

        public static SaveData Read()
        {
            if (!HasSave) return null;
            try
            {
                return JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] Spielstand konnte nicht gelesen werden: {e.Message}");
                return null;
            }
        }

        public static void Delete()
        {
            if (HasSave) File.Delete(SavePath);
        }
    }
}
