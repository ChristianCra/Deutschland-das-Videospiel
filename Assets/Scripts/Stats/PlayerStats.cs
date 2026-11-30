using System;
using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Data;

namespace Deutschland.Stats
{
    /// <summary>
    /// Spielfortschritt laut Design-Dokument: Kontostand, Alman-Level, Flensburg-Punkte,
    /// Ruf, Bußgelder und Fraktionsruf. Wird 1:1 im Spielstand gespeichert.
    /// </summary>
    [Serializable]
    public class PlayerStats
    {
        public string playerCharacterId;
        public string playerFaction;
        public int kontostand;
        public int almanLevel;
        public int flensburgPunkte;
        public int ruf;
        public int bussgelder;
        public int level = 1;
        public List<FactionAmount> factionRep = new List<FactionAmount>();
        public List<string> titles = new List<string>();
        public List<string> unlocks = new List<string>();

        public static PlayerStats CreateNew(WorldDatabase world, PlayableCharacterData character)
        {
            var s = world.startStats;
            var stats = new PlayerStats
            {
                kontostand = s.kontostand,
                almanLevel = s.almanLevel,
                flensburgPunkte = s.flensburgPunkte,
                ruf = s.ruf,
                bussgelder = s.bussgelder,
                level = s.level
            };
            foreach (var rep in world.startFactionRep)
                stats.AddFactionRepSilent(rep.faction, rep.amount);

            if (character != null)
            {
                stats.playerCharacterId = character.id;
                stats.playerFaction = character.faction;
                stats.kontostand += character.kontostandBonus;
                stats.almanLevel += character.almanLevelBonus;
                stats.ruf += character.rufBonus;
                stats.AddFactionRepSilent(character.faction, character.startFactionRep);
            }
            return stats;
        }

        public int GetFactionRep(string faction)
        {
            foreach (var r in factionRep)
                if (r.faction == faction) return r.amount;
            return 0;
        }

        void AddFactionRepSilent(string faction, int amount)
        {
            if (string.IsNullOrEmpty(faction)) return;
            foreach (var r in factionRep)
            {
                if (r.faction == faction) { r.amount += amount; return; }
            }
            factionRep.Add(new FactionAmount { faction = faction, amount = amount });
        }

        public void AddFactionRep(string faction, int amount)
        {
            AddFactionRepSilent(faction, amount);
            GameEvents.RaiseStatsChanged();
        }

        public void AddMoney(int amount) { kontostand += amount; GameEvents.RaiseStatsChanged(); }
        public void AddAlman(int amount) { almanLevel = Math.Max(0, almanLevel + amount); GameEvents.RaiseStatsChanged(); }
        public void AddRuf(int amount) { ruf += amount; GameEvents.RaiseStatsChanged(); }
        public void AddFlensburg(int points) { flensburgPunkte = Math.Max(0, flensburgPunkte + points); GameEvents.RaiseStatsChanged(); }
        public void AddBussgeld(int euro) { bussgelder = Math.Max(0, bussgelder + euro); GameEvents.RaiseStatsChanged(); }

        /// <summary>Offene Bußgelder vom Kontostand bezahlen, soweit das Geld reicht.</summary>
        public int PayFines()
        {
            int paid = Math.Min(bussgelder, Math.Max(0, kontostand));
            kontostand -= paid;
            bussgelder -= paid;
            GameEvents.RaiseStatsChanged();
            return paid;
        }

        public void AddTitle(string title)
        {
            if (!string.IsNullOrEmpty(title) && !titles.Contains(title)) titles.Add(title);
            GameEvents.RaiseStatsChanged();
        }

        public void AddUnlock(string unlock)
        {
            if (!string.IsNullOrEmpty(unlock) && !unlocks.Contains(unlock)) unlocks.Add(unlock);
        }

        /// <summary>Liest einen Wert über seinen Schlüssel, z. B. "kontostand" oder "rep:polizei".</summary>
        public float Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return 0;
            if (key.StartsWith("rep:")) return GetFactionRep(key.Substring(4));
            switch (key)
            {
                case "kontostand": return kontostand;
                case "almanLevel": return almanLevel;
                case "flensburgPunkte": return flensburgPunkte;
                case "ruf": return ruf;
                case "bussgelder": return bussgelder;
                case "level": return level;
                default: return 0;
            }
        }

        public bool Meets(StatCondition c)
        {
            float v = Get(c.stat);
            switch (c.op)
            {
                case ">": return v > c.value;
                case "<": return v < c.value;
                case "<=": return v <= c.value;
                case "==": return Math.Abs(v - c.value) < 0.001f;
                default: return v >= c.value;
            }
        }

        public static string StatLabel(string key)
        {
            if (key != null && key.StartsWith("rep:")) return "Ruf bei " + key.Substring(4);
            switch (key)
            {
                case "kontostand": return "Kontostand";
                case "almanLevel": return "Alman-Level";
                case "flensburgPunkte": return "Flensburg-Punkte";
                case "ruf": return "Ruf";
                case "bussgelder": return "Offene Bußgelder";
                case "level": return "Level";
                default: return key;
            }
        }
    }
}
