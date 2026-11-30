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
    }
}
