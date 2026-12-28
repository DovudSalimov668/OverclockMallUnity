using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine.Scripting;

namespace OverclockMall
{
    /// <summary>
    /// What you carry and wear, as text for a file. Only the id of the kind of thing is written, plus
    /// what was rolled for this one: its numbers, brand and special properties. The rest comes from the data files.
    /// </summary>
    [Preserve]
    public class SavedItems
    {
        [Preserve]
        public class One
        {
            public string kind, id, brand, name, serial; // kind: part, food or made
            public int tier, quality;
            public double weight;
            public Dictionary<string, double> baseStats, stats;
            public List<string> affixes;
            public List<One> parts; // what it was made of
        }

        public int version = 1;
        public List<One> backpack = new();
        public Dictionary<string, One> worn = new(); // place -> item

        public string ToText() => JsonConvert.SerializeObject(this, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
        public static SavedItems FromText(string text) => JsonConvert.DeserializeObject<SavedItems>(text);

        public static One Write(Item item) => item switch
        {
            PartInstance part => new() { kind = "part", id = part.Id, tier = part.Tier, quality = part.Quality },
            FoodItem food => new() { kind = "food", id = food.Id },
            FusedItem made => new()
            {
                kind = "made", id = made.Id, tier = made.Tier, brand = made.Brand, name = made.Name, serial = made.Serial, weight = made.WeightKg,
                baseStats = made.BaseStats.ToDictionary(s => s.Key, s => s.Value), stats = new(made.Stats),
                affixes = made.Affixes.Select(a => a.id).ToList(), parts = made.Parts.Select(Write).ToList()
            },
            _ => throw new ArgumentException("Unknown kind of item: " + item.GetType().Name)
        };

        /// <summary>Null if the game doesn't know such a thing any more.</summary>
        public static Item Read(One one, GameData data)
        {
            switch (one.kind)
            {
                case "part":
                    var part = data.Catalog.Parts.FirstOrDefault(p => p.id == one.id);
                    return part == null ? null : new PartInstance(part, one.tier, one.quality);
                case "food":
                    return data.Loot.Food.TryGetValue(one.id, out var food) ? new FoodItem(food) : null;
                case "made":
                    var def = data.FusionData.Tables.bases.Concat(data.FusionData.Jackpots).FirstOrDefault(b => b.id == one.id);
                    if (def == null) return null;
                    var affixes = one.affixes.Select(id => data.FusionData.Affixes.FirstOrDefault(a => a.id == id)).Where(a => a != null).ToList();
                    var parts = one.parts.Select(p => Read(p, data)).Where(p => p != null).ToList();
                    return new FusedItem(def, one.tier, one.brand, one.name, one.weight, one.baseStats, one.stats, affixes, one.serial, parts);
                default:
                    return null;
            }
        }
    }
}
