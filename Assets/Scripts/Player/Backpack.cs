using System;
using System.Collections.Generic;
using System.Linq;

namespace OverclockMall
{
    /// <summary>What you carry. A plain C# class: it needs nothing from Unity.</summary>
    public class Backpack
    {
        public const double MaxKg = 30; // BACKPACK_MAX_KG in the browser game

        readonly List<Item> items = new();

        public IReadOnlyList<Item> Items => items;
        // Rounded to grams, so 0.1 + 0.2 isn't shown as 0.30000000000000004.
        public double WeightKg => Math.Round(items.Sum(i => i.WeightKg), 3);

        /// <summary>Raised after something went in or out, so the screen can update.</summary>
        public event Action Changed;

        /// <summary>Returns false, and changes nothing, if the item is too heavy.</summary>
        public bool TryAdd(Item item)
        {
            if (WeightKg + item.WeightKg > MaxKg + 1e-9) return false;
            items.Add(item);
            Changed?.Invoke();
            return true;
        }

        public void Remove(IEnumerable<Item> used)
        {
            foreach (var item in used) items.Remove(item);
            Changed?.Invoke();
        }
    }
}
