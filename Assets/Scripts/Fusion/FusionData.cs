using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine.Scripting;

namespace OverclockMall
{
    // These classes mirror the JSON files, name by name. [Preserve] keeps Unity from removing
    // them from a finished build, because only the JSON reader creates them.

    /// <summary>Something fusion can make: one of the 44 bases, or one of the 12 jackpots.</summary>
    [Preserve]
    public class FusedDef
    {
        public string id, name, category, flavor, special;
        public double weight;
        public double? boosterPower;
        public Dictionary<string, double[]> stats = new(); // name -> lowest and highest value
        public string[] produces; // the food a maker can make
        public PartModel model;
        [JsonIgnore] public bool jackpot;
    }

    [Preserve]
    public class AffixDef
    {
        public string id, name, position, kind, text, effect;
        public double weight;
        public int minTier = 1;
        public string[] categories;
        public Dictionary<string, double> mods = new(); // name -> change in percent
    }

    [Preserve]
    public class StatInfo
    {
        public string label, unit, better;
        public int decimals;
        [JsonIgnore] public bool HigherIsBetter => better == "higher";
    }

    /// <summary>All the numbers of fusionTables.json.</summary>
    [Preserve]
    public class FusionTables
    {
        [Preserve] public class TierWeights { public double[] lowPower, highPower; }
        [Preserve] public class Jackpot { public double minChance, maxChance, curve; }
        [Preserve] public class SpecialPart { public double jackpotBonus; public double cursedWeightMultiplier = 1; }
        [Preserve] public class Channel { public double @base, perExtraPart, highPowerBonus, highPower; }
        [Preserve] public class Category { public double weight; public string[] tags; }

        public int minParts, maxParts;
        public double flavorBias, statSpread;
        public double[] powerFactor;
        public TierWeights tierWeights;
        public Dictionary<string, double[]> affixCount;
        public Jackpot jackpot;
        public Dictionary<string, SpecialPart> special;
        public Channel channelSeconds;
        public Dictionary<string, Category> categories;
        public Dictionary<string, StatInfo> stats;
        public List<FusedDef> bases;
    }

    /// <summary>Everything fusion needs, read from the same files as the browser game.</summary>
    public class FusionData
    {
        [Preserve] class AffixFile { public List<AffixDef> affixes; }
        [Preserve] class JackpotFile { public List<FusedDef> jackpots; }
        [Preserve] class Brand { public string name; }

        public const string UnknownBrand = "Unknown Origin";

        public FusionTables Tables { get; }
        public IReadOnlyList<AffixDef> Affixes { get; }
        public IReadOnlyList<FusedDef> Jackpots { get; }
        public IReadOnlyList<string> Brands { get; }

        public FusionData(string tablesJson, string affixesJson, string jackpotsJson, string brandsJson)
        {
            Tables = JsonConvert.DeserializeObject<FusionTables>(tablesJson);
            Affixes = JsonConvert.DeserializeObject<AffixFile>(affixesJson).affixes;
            Jackpots = JsonConvert.DeserializeObject<JackpotFile>(jackpotsJson).jackpots;
            Brands = JsonConvert.DeserializeObject<List<Brand>>(brandsJson)
                .Select(b => b.name).Where(name => name != UnknownBrand).ToList();
            foreach (var jackpot in Jackpots) jackpot.jackpot = true;
        }

        public StatInfo Stat(string id) => Tables.stats[id];
    }
}
