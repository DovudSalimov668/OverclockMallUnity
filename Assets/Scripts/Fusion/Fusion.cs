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
        readonly RarityTier[] rarities;

        FusionTables Tables => data.Tables;

        public Fusion(FusionData data, IEnumerable<RarityTier> rarities)
        {
            this.data = data;
            this.rarities = rarities.ToArray();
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

        FusedItem Build(FusedDef def, int tier, double power, IReadOnlyList<Item> parts, SeededRandom random)
        {
            var stats = new Dictionary<string, double>();
            foreach (var (id, range) in def.stats) stats[id] = RollStat(def, id, range, tier, power, random);

            double cursed = 1;
            foreach (var part in parts) cursed *= Special(part)?.cursedWeightMultiplier ?? 1;
            var affixes = def.category == "junk" ? new List<AffixDef>() : RollAffixes(def, tier, cursed, stats, random);
            double weight = ApplyAffixes(stats, def.weight, affixes);

            string brand = parts.Any(p => p.Id == "cursed_usb") ? FusionData.UnknownBrand : random.Pick(data.Brands);
            // Food makers come later, but the roll must happen, or the serial number would differ.
            if (def.produces?.Length > 0) random.Pick(def.produces);
            string serial = $"OC-{(int)(random.Next() * 0x10000):X4}-{(int)(random.Next() * 0x10000):X4}";
            return new FusedItem(def, tier, FullName(def, brand, affixes), weight, stats, affixes, serial);
        }

        double RollStat(FusedDef def, string id, double[] range, int tier, double power, SeededRandom random)
        {
            double low = range[0], high = range.Length > 1 ? range[1] : low;
            if (low == high) return low;
            var info = data.Stat(id);
            double spread = 1 + (random.Next() * 2 - 1) * Tables.statSpread;
            double value = (low + (high - low) * random.Next()) * spread;
            double tierFactor = def.jackpot ? 1 : rarities[tier - 1].statMultiplier;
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
        double ApplyAffixes(Dictionary<string, double> stats, double weight, List<AffixDef> affixes)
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
