using System;
using System.Collections.Generic;
using System.Linq;

namespace OverclockMall
{
    /// <summary>
    /// Turns 2 to 4 parts into a random item. WHAT you get is random, HOW STRONG it is depends
    /// on the parts. A port of shared/src/logic/fusion.ts: the dice are rolled in the same
    /// order, so the same seed and the same parts give the same item as in the browser game.
    /// </summary>
    public class Fusion
    {
        readonly FusionData data;
        readonly PartCatalog catalog;

        FusionTables Tables => data.Tables;

        public Fusion(FusionData data, PartCatalog catalog)
        {
            this.data = data;
            this.catalog = catalog;
        }

        /// <summary>From 0 to 1: 80% how good the parts are, 20% how many you use.</summary>
        public double PowerScore(IReadOnlyList<Item> parts)
        {
            if (parts.Count == 0) return 0;
            double average = parts.Sum(p => p.Power) / parts.Count;
            double count = (parts.Count - Tables.minParts) / (double)(Tables.maxParts - Tables.minParts);
            return Clamp01(0.8 * average + 0.2 * Clamp01(count));
        }

        /// <summary>How long the workbench needs.</summary>
        public double Seconds(IReadOnlyList<Item> parts)
        {
            var c = Tables.channelSeconds;
            double strong = PowerScore(parts) >= c.highPower ? c.highPowerBonus : 0;
            return c.@base + Math.Max(0, parts.Count - Tables.minParts) * c.perExtraPart + strong;
        }

        public bool IsValid(IReadOnlyList<Item> parts) =>
            parts.Count >= Tables.minParts && parts.Count <= Tables.maxParts &&
            parts.Distinct().Count() == parts.Count && parts.All(p => p.CanFuse);

        public FusedItem Fuse(IReadOnlyList<Item> parts, SeededRandom random)
        {
            if (!IsValid(parts)) throw new ArgumentException("These parts can't be fused.");

            double power = PowerScore(parts);
            FusedDef def;
            int tier;
            if (random.Chance(JackpotChance(power, parts)))
            {
                def = random.Pick(data.Jackpots);
                tier = 5;
            }
            else
            {
                var low = Tables.tierWeights.lowPower;
                var high = Tables.tierWeights.highPower;
                tier = random.PickWeighted(low.Select((w, i) => w + (high[i] - w) * power).ToArray()) + 1;
                string category = PickCategory(parts, random);
                def = random.Pick(Tables.bases.Where(b => b.category == category).ToList());
            }
            return Build(def, tier, power, parts, random);
        }

        /// <summary>
        /// Takes a fused item apart: you get 1 or 2 of its parts back, but worn. Junk that went
        /// in as a booster doesn't come back.
        /// </summary>
        public List<PartInstance> TakeApart(FusedItem item, SeededRandom random)
        {
            var rules = Tables.disassemble;
            var pool = item.Parts.OfType<PartInstance>().ToList();
            int count = Math.Min(random.Int(rules.minParts, rules.maxParts), Math.Max(1, pool.Count));
            var result = new List<PartInstance>();
            for (int i = 0; i < count; i++)
            {
                PartInstance source;
                if (pool.Count > 0)
                {
                    int index = random.Int(0, pool.Count - 1);
                    source = pool[index];
                    pool.RemoveAt(index);
                }
                else // only junk went in: you get one random Refurbished part
                {
                    source = new PartInstance(random.Pick(catalog.Parts.Where(p => p.lootable && p.tierMin == 1).ToList()), 1, 50);
                }

                double low = rules.qualityFactor[0], high = rules.qualityFactor[1];
                int quality = (int)(source.Quality * (low + (high - low) * random.Next()));
                // Parts have no brand here yet, but the roll must happen to stay in step with the browser game.
                var brands = data.BrandsFor(source.Def.category);
                if (brands.Count > 0) random.Pick(brands);
                result.Add(new PartInstance(source.Def, source.Tier, quality));
            }
            return result;
        }

        /// <summary>Junk has no special properties, and the price is one part.</summary>
        public static bool CanReroll(Item item, Item price) =>
            item is FusedItem { Category: not "junk" } && price is PartInstance { CanFuse: true };

        /// <summary>
        /// The same item with new special properties. Kind, rarity, basic stats, brand and serial
        /// number stay. A cursed part as the price makes curses more likely.
        /// </summary>
        public FusedItem Reroll(FusedItem item, PartInstance price, SeededRandom random)
        {
            if (!CanReroll(item, price)) throw new ArgumentException("This can't be rerolled.");
            var stats = new Dictionary<string, double>(item.BaseStats);
            double cursed = Special(price)?.cursedWeightMultiplier ?? 1;
            var affixes = RollAffixes(item.Def, item.Tier, cursed, stats, random);
            double weight = ApplyAffixes(stats, item.Def.weight, affixes);
            return new FusedItem(item.Def, item.Tier, item.Brand, FullName(item.Def, item.Brand, affixes), weight,
                item.BaseStats, stats, affixes, item.Serial, item.Parts);
        }

        /// <summary>Changes the stats of an item a little, for "Spaghetti Code". 0.1 means up to 10% up or down.</summary>
        public void Shuffle(FusedItem item, float amount)
        {
            var stats = item.BaseStats.ToDictionary(s => s.Key, s => s.Value * (1 + UnityEngine.Random.Range(-amount, amount)));
            ApplyAffixes(stats, item.Def.weight, item.Affixes);
            foreach (var (stat, value) in stats) item.Stats[stat] = value;
        }

        double JackpotChance(double power, IReadOnlyList<Item> parts)
        {
            var j = Tables.jackpot;
            double chance = j.minChance + (j.maxChance - j.minChance) * Math.Pow(power, j.curve);
            return Math.Min(1, chance + parts.Sum(p => Special(p)?.jackpotBonus ?? 0));
        }

        FusionTables.SpecialPart Special(Item part) => Tables.special.GetValueOrDefault(part.Id);

        // Every kind of item is about equally likely. Matching parts pull a little: optic parts
        // lean toward ranged weapons, for example.
        string PickCategory(IReadOnlyList<Item> parts, SeededRandom random)
        {
            var tags = parts.OfType<PartInstance>().SelectMany(p => p.Def.tags).ToList();
            var names = Tables.categories.Keys.ToList();
            var weights = names.Select(name =>
            {
                var category = Tables.categories[name];
                return category.weight * (1 + Tables.flavorBias * tags.Count(category.tags.Contains));
            }).ToArray();
            return names[random.PickWeighted(weights)];
        }

        /// <summary>For creative mode: exactly this item in this rarity, without any parts.</summary>
        public FusedItem Make(FusedDef def, int tier, SeededRandom random) => Build(def, tier, 1, Array.Empty<Item>(), random);

        FusedItem Build(FusedDef def, int tier, double power, IReadOnlyList<Item> parts, SeededRandom random)
        {
            var stats = new Dictionary<string, double>();
            foreach (var (id, range) in def.stats) stats[id] = RollStat(def, id, range, tier, power, random);

            var baseStats = new Dictionary<string, double>(stats);
            double cursed = 1;
            foreach (var part in parts) cursed *= Special(part)?.cursedWeightMultiplier ?? 1;
            var affixes = def.category == "junk" ? new List<AffixDef>() : RollAffixes(def, tier, cursed, stats, random);
            double weight = ApplyAffixes(stats, def.weight, affixes);

            string brand = parts.Any(p => p.Id == "cursed_usb") ? FusionData.UnknownBrand : random.Pick(data.Brands);
            // Food makers come later, but the roll must happen, or the serial number would differ.
            if (def.produces?.Length > 0) random.Pick(def.produces);
            string serial = $"OC-{(int)(random.Next() * 0x10000):X4}-{(int)(random.Next() * 0x10000):X4}";
            return new FusedItem(def, tier, brand, FullName(def, brand, affixes), weight, baseStats, stats, affixes, serial, parts.ToList());
        }

        double RollStat(FusedDef def, string id, double[] range, int tier, double power, SeededRandom random)
        {
            double low = range[0], high = range.Length > 1 ? range[1] : low;
            if (low == high) return low;
            var info = data.Stat(id);
            double spread = 1 + (random.Next() * 2 - 1) * Tables.statSpread;
            double value = (low + (high - low) * random.Next()) * spread;
            double tierFactor = def.jackpot ? 1 : catalog.Rarity(tier).statMultiplier;
            double improve = tierFactor * (Tables.powerFactor[0] + (Tables.powerFactor[1] - Tables.powerFactor[0]) * power);
            // "Better" is more damage, but LESS heat. And a smaller minus for a negative stat.
            value = info.HigherIsBetter == value >= 0 ? value * improve : value / improve;
            return Round(value, info.decimals);
        }

        List<AffixDef> RollAffixes(FusedDef def, int tier, double cursed, Dictionary<string, double> stats, SeededRandom random)
        {
            var chosen = new List<AffixDef>();
            int count = Math.Max(0, random.PickWeighted(Tables.affixCount[tier.ToString()]));
            for (int i = 0; i < count; i++)
            {
                var options = data.Affixes.Where(a => !chosen.Contains(a) && a.minTier <= tier
                    && (a.categories.Contains("any") || a.categories.Contains(def.category)) && Fits(a, stats)).ToList();
                int index = random.PickWeighted(options.Select(a => a.weight * (a.kind == "cursed" ? cursed : 1)).ToArray());
                if (index < 0) break;
                chosen.Add(options[index]);
            }
            return chosen;
        }

        // "-30% heat" makes no sense on something that has no heat.
        static bool Fits(AffixDef affix, Dictionary<string, double> stats) =>
            affix.mods.Count == 0 || !string.IsNullOrEmpty(affix.effect) ||
            affix.mods.Keys.Any(m => m == "weight" || stats.ContainsKey(m));

        // Changes the stats and returns the new weight.
        double ApplyAffixes(Dictionary<string, double> stats, double weight, IReadOnlyList<AffixDef> affixes)
        {
            foreach (var affix in affixes)
                foreach (var (stat, percent) in affix.mods)
                    if (stat == "weight") weight *= 1 + percent / 100;
                    else if (stats.TryGetValue(stat, out double value))
                        stats[stat] = Round(value * (1 + percent / 100), data.Stat(stat).decimals);
            return Math.Max(0.05, Round(weight, 2));
        }

        // "[Prefix] [Brand] [Base] [Suffix]". Jackpots keep their own name.
        static string FullName(FusedDef def, string brand, List<AffixDef> affixes)
        {
            if (def.jackpot) return def.name;
            string prefix = affixes.Find(a => a.position == "prefix")?.name;
            string suffix = affixes.Find(a => a.position == "suffix")?.name;
            return string.Join(" ", new[] { prefix, brand, def.name, suffix }.Where(s => !string.IsNullOrEmpty(s)));
        }

        static double Clamp01(double value) => Math.Min(1, Math.Max(0, value));

        // JavaScript rounds .5 up, C# rounds it to the even number. This is the JavaScript way.
        static double Round(double value, int decimals)
        {
            double factor = Math.Pow(10, decimals);
            return Math.Floor(value * factor + 0.5) / factor;
        }
    }
}
