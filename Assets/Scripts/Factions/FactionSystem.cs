using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Stats;
using UnityEngine;

namespace Deutschland.Factions
{
    /// <summary>
    /// Fraktionsruf, Ränge, Vorteile und Rivalen (Phase 5).
    /// Ruf liegt weiter in PlayerStats. Diese Klasse rechnet daraus Ränge und Vorteile
    /// und meldet Aufstiege per Einblendung.
    /// </summary>
    public class FactionSystem
    {
        readonly GameDatabase _db;
        readonly PlayerStats _stats;
        readonly Dictionary<string, int> _lastRank = new Dictionary<string, int>();

        public FactionSystem(GameDatabase db, PlayerStats stats)
        {
            _db = db;
            _stats = stats;
            foreach (var f in db.World.factions) _lastRank[f.id] = RankIndex(f.id);
        }

        public void Bind() => GameEvents.StatsChanged += CheckRankUps;
        public void Unbind() => GameEvents.StatsChanged -= CheckRankUps;

        // ---------- Ränge ----------

        /// <summary>Index des aktuellen Rangs in world.json → factionRanks, -1 ohne Ränge.</summary>
        public int RankIndex(string factionId) => RankIndex(_db, _stats, factionId);

        public static int RankIndex(GameDatabase db, PlayerStats stats, string factionId)
        {
            int rep = stats != null ? stats.GetFactionRep(factionId) : 0;
            int index = -1;
            var ranks = db.World.factionRanks;
            for (int i = 0; i < ranks.Length; i++)
                if (rep >= ranks[i].ab) index = i;
            return index;
        }

        public string RankTitle(string factionId)
        {
            int i = RankIndex(factionId);
            var ranks = _db.World.factionRanks;
            if (i < 0) return "Unerwünscht";
            var f = _db.GetFaction(factionId);
            if (i == ranks.Length - 1 && f != null && !string.IsNullOrEmpty(f.endTitle)) return f.endTitle;
            return ranks[i].titel;
        }

        /// <summary>Ruf, der bis zum nächsten Rang fehlt. 0 = höchster Rang.</summary>
        public int RepToNextRank(string factionId)
        {
            int i = RankIndex(factionId);
            var ranks = _db.World.factionRanks;
            if (i + 1 >= ranks.Length) return 0;
            return Mathf.Max(0, ranks[i + 1].ab - _stats.GetFactionRep(factionId));
        }

        void CheckRankUps()
        {
            foreach (var f in _db.World.factions)
            {
                int now = RankIndex(f.id);
                _lastRank.TryGetValue(f.id, out int before);
                if (now == before) continue;
                _lastRank[f.id] = now;
                if (now < before) continue;
                GameEvents.RaiseToast($"Neuer Rang bei {f.name}: {RankTitle(f.id)}");
                foreach (var p in f.perks)
                    if (p.ab > RepOfRank(before) && p.ab <= _stats.GetFactionRep(f.id))
                        GameEvents.RaiseToast($"Freigeschaltet ({f.name}): {p.text}");
            }
        }

        int RepOfRank(int index)
        {
            var ranks = _db.World.factionRanks;
            if (index < 0 || ranks.Length == 0) return int.MinValue;
            return ranks[Mathf.Min(index, ranks.Length - 1)].ab;
        }

        // ---------- Ruf vergeben ----------

        /// <summary>
        /// Ruf geben. Positive Beträge kosten die Hälfte bei den Rivalen der Fraktion
        /// (Polizei gegen Fußball, Bürokratie gegen Internet-Legenden ...).
        /// </summary>
        public static void GiveRep(GameDatabase db, PlayerStats stats, string factionId, int amount)
        {
            if (stats == null || string.IsNullOrEmpty(factionId) || amount == 0) return;
            stats.AddFactionRep(factionId, amount);
            if (amount <= 0) return;
            var f = db.GetFaction(factionId);
            if (f == null) return;
            int malus = amount / 2;
            if (malus <= 0) return;
            foreach (var rival in f.rivalen)
            {
                if (db.GetFaction(rival) == null) continue;
                stats.AddFactionRep(rival, -malus);
                GameEvents.RaiseToast($"{db.FactionName(rival)} findet das nicht so gut (-{malus} Ruf).");
            }
        }

        // ---------- Vorteile ----------

        /// <summary>Stärkster freigeschalteter Wert eines Vorteils über alle Fraktionen, 0 wenn keiner.</summary>
        public static float Perk(string perkId)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Database == null || gm.Stats == null) return 0f;
            return Perk(gm.Database, gm.Stats, perkId);
        }

        public static float Perk(GameDatabase db, PlayerStats stats, string perkId)
        {
            float best = 0f;
            foreach (var f in db.World.factions)
            {
                int rep = stats.GetFactionRep(f.id);
                foreach (var p in f.perks)
                    if (p.id == perkId && rep >= p.ab && p.wert > best) best = p.wert;
            }
            return best;
        }

        public static bool HasPerk(string perkId) => Perk(perkId) > 0f;

        /// <summary>Freigeschaltete Vorteile einer Fraktion als Texte, für die Übersicht.</summary>
        public List<string> ActivePerks(string factionId, out List<string> locked)
        {
            var active = new List<string>();
            locked = new List<string>();
            var f = _db.GetFaction(factionId);
            if (f == null) return active;
            int rep = _stats.GetFactionRep(factionId);
            foreach (var p in f.perks)
                (rep >= p.ab ? active : locked).Add(rep >= p.ab ? p.text : $"{p.text} (ab {p.ab})");
            return active;
        }

        /// <summary>Quest-Belohnungen steigen mit dem Rang bei der Fraktion der Quest: +10 % pro Rang über dem ersten.</summary>
        public static float QuestMoneyMultiplier(GameDatabase db, PlayerStats stats, string factionId)
        {
            if (string.IsNullOrEmpty(factionId)) return 1f;
            int rank = RankIndex(db, stats, factionId);
            return 1f + 0.1f * Mathf.Max(0, rank);
        }
    }
}
