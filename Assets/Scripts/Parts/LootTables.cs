using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace OverclockMall
{
    /// <summary>
    /// What you can find where: solar cells in the solar shop, bread at the tandoor.
    /// The numbers come from lootTables.json, the same file the browser game uses.
    /// </summary>
    public class LootTables
    {
        class Zone { public double foodChance; public Dictionary<string, double> parts = new(), food = new(); }
        class Special { public double chance; public Dictionary<string, double> items = new(); }
        class Golden { public double chance; public string item; }
        class Tables
        {
            public double fillRatio;
            public float partRespawnSeconds, foodRespawnSeconds;
            public Special special;
            public Golden golden;
            public Dictionary<string, Zone> zones;
        }

        readonly Tables tables;
        readonly PartCatalog catalog;
        readonly Dictionary<string, FoodDef> food;

        /// <summary>How many of the places have something at the same time, from 0 to 1.</summary>
        public double FillRatio => tables.fillRatio;

        public IReadOnlyDictionary<string, FoodDef> Food => food;

        public LootTables(string lootJson, string foodJson, PartCatalog catalog)
        {
            this.catalog = catalog;
            tables = JsonConvert.DeserializeObject<Tables>(lootJson);
            food = JsonConvert.DeserializeObject<List<FoodDef>>(foodJson).ToDictionary(f => f.id);
        }

        public bool Knows(string zone) => tables.zones.ContainsKey(zone);
        public float SecondsUntilNew(Item taken) => taken is FoodItem ? tables.foodRespawnSeconds : tables.partRespawnSeconds;

        /// <summary>Something that fits this kind of place.</summary>
        public Item Roll(string zone, System.Random random)
        {
            var here = tables.zones[zone];
            if (random.NextDouble() < tables.golden.chance) return new FoodItem(food[tables.golden.item]);
            if (random.NextDouble() < tables.special.chance) return Part(Pick(tables.special.items, random), random);
            bool eat = here.parts.Count == 0 || random.NextDouble() < here.foodChance;
            return eat && here.food.Count > 0 ? new FoodItem(food[Pick(here.food, random)]) : Part(Pick(here.parts, random), random);
        }

        Item Part(string id, System.Random random) => catalog.Roll(catalog.Parts.First(p => p.id == id), random);

        // Something with the number 20 comes twice as often as something with 10.
        static string Pick(Dictionary<string, double> weights, System.Random random)
        {
            double roll = random.NextDouble() * weights.Values.Sum();
            foreach (var (id, weight) in weights)
            {
                roll -= weight;
                if (roll < 0) return id;
            }
            return weights.Keys.Last();
        }
    }
}
