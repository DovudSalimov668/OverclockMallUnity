using System;
using System.Collections.Generic;
using UnityEngine;

namespace OverclockMall
{
    // [Serializable] lets Unity's JsonUtility fill these classes from JSON.
    // The field names must be exactly the names used in the JSON files.

    [Serializable]
    public class PartModel
    {
        public string shape;
        public string color;
        public string accent;
        public float size = 1f;
    }

    /// <summary>One entry of parts.json: what a kind of part is.</summary>
    [Serializable]
    public class PartDef
    {
        public string id;
        public string name;
        public string category;
        public string[] tags;
        public float weight;
        public int tierMin = 1;
        public int tierMax = 5;
        public PartModel model;
        public string flavor;
        public bool lootable = true;
    }

    /// <summary>One entry of rarity.json (Refurbished ... Quantum).</summary>
    [Serializable]
    public class RarityTier
    {
        public int tier;
        public string name;
        public string color;
        public float dropWeight;
        public double statMultiplier;
    }

    /// <summary>Reads parts.json and rarity.json, the same files the browser game uses.</summary>
    public class PartCatalog
    {
        [Serializable] class PartList { public PartDef[] parts; }
        [Serializable] class RarityList { public RarityTier[] tiers; }

        public IReadOnlyList<PartDef> Parts { get; }
        public IReadOnlyList<RarityTier> Rarities { get; }

        public PartCatalog(string partsJson, string rarityJson)
        {
            // JsonUtility can't read a file that starts with "[", so wrap it in an object.
            Parts = JsonUtility.FromJson<PartList>("{\"parts\":" + partsJson + "}").parts;
            Rarities = JsonUtility.FromJson<RarityList>(rarityJson).tiers;

            if (Parts == null || Parts.Count == 0) throw new FormatException("parts.json has no parts");
            if (Rarities == null || Rarities.Count == 0) throw new FormatException("rarity.json has no tiers");
        }

        public RarityTier Rarity(int tier) => Rarities[Mathf.Clamp(tier, 1, Rarities.Count) - 1];

        /// <summary>Same rule as the browser game: roll the rarity first, then a part that exists at it.</summary>
        public PartInstance Roll(System.Random random)
        {
            var rarity = RollRarity(random);
            var possible = new List<PartDef>();
            foreach (var p in Parts)
                if (p.lootable && p.category != "special" && p.tierMin <= rarity.tier && rarity.tier <= p.tierMax)
                    possible.Add(p);
            return new PartInstance(possible[random.Next(possible.Count)], rarity.tier, random.Next(101));
        }

        /// <summary>One certain part, with a random rarity that it can have.</summary>
        public PartInstance Roll(PartDef part, System.Random random) =>
            new(part, Mathf.Clamp(RollRarity(random).tier, part.tierMin, part.tierMax), random.Next(101));

        RarityTier RollRarity(System.Random random)
        {
            float total = 0;
            foreach (var r in Rarities) total += r.dropWeight;

            float roll = (float)random.NextDouble() * total;
            foreach (var r in Rarities)
            {
                roll -= r.dropWeight;
                if (roll < 0) return r;
            }
            return Rarities[0];
        }

        /// <summary>Turns "#3fa2ff" into a Unity color.</summary>
        public static Color ParseColor(string hex) =>
            ColorUtility.TryParseHtmlString(hex, out var color) ? color : Color.magenta;
    }
}
