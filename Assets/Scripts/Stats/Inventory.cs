using System;
using System.Collections.Generic;
using Deutschland.Core;

namespace Deutschland.Stats
{
    [Serializable]
    public class Inventory
    {
        public List<string> items = new List<string>();

        public bool Has(string itemId) => items.Contains(itemId);

        public void Add(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return;
            items.Add(itemId);
            GameEvents.RaiseItemCollected(itemId);
        }

        public bool Remove(string itemId) => items.Remove(itemId);

        public int Count(string itemId)
        {
            int count = 0;
            foreach (var item in items)
                if (item == itemId) count++;
            return count;
        }

        public bool Remove(string itemId, int count)
        {
            if (count < 1 || Count(itemId) < count) return false;
            for (int i = 0; i < count; i++) items.Remove(itemId);
            return true;
        }
    }
}
