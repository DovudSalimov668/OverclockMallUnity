using System.Collections.Generic;

namespace OverclockMall
{
    /// <summary>What you carry. A plain C# class: it needs nothing from Unity.</summary>
    public class Backpack
    {
        public const float MaxKg = 30f; // BACKPACK_MAX_KG in the browser game

        readonly List<(PartDef part, RarityTier rarity)> items = new();

        public int Count => items.Count;
        public float WeightKg { get; private set; }

        /// <summary>Returns false, and changes nothing, if the part is too heavy.</summary>
        public bool TryAdd(PartDef part, RarityTier rarity)
        {
            if (WeightKg + part.weight > MaxKg + 0.0001f) return false;
            items.Add((part, rarity));
            WeightKg += part.weight;
            return true;
        }
    }
}
