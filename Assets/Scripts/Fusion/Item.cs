using System.Collections.Generic;

namespace OverclockMall
{
    /// <summary>One thing you can carry: a part from a shelf, or an item made by fusion.</summary>
    public abstract class Item
    {
        public int Tier { get; protected set; }
        public abstract string Id { get; }
        public abstract string Name { get; }
        public abstract double WeightKg { get; }
        public abstract PartModel Model { get; }

        /// <summary>Parts can be fused, and so can junk. Finished items can't.</summary>
        public abstract bool CanFuse { get; }

        /// <summary>How strong it is as an ingredient, from 0 to 1.</summary>
        public abstract double Power { get; }
    }

    public class PartInstance : Item
    {
        public PartDef Def { get; }
        public int Quality { get; } // 0 to 100

        public PartInstance(PartDef def, int tier, int quality)
        {
            Def = def;
            Tier = tier;
            Quality = quality;
        }

        public override string Id => Def.id;
        public override string Name => Def.name;
        public override double WeightKg => System.Math.Round((double)Def.weight, 3);
        public override PartModel Model => Def.model;
        public override bool CanFuse => Def.lootable;
        public override double Power => 0.8 * ((Tier - 1) / 4.0) + 0.2 * (Quality / 100.0);
    }

    public class FusedItem : Item
    {
        public FusedDef Def { get; }
        public Dictionary<string, double> Stats { get; }
        public IReadOnlyList<AffixDef> Affixes { get; }
        public string Serial { get; }

        readonly string name;
        readonly double weight;

        public FusedItem(FusedDef def, int tier, string name, double weight, Dictionary<string, double> stats,
            IReadOnlyList<AffixDef> affixes, string serial)
        {
            Def = def;
            Tier = tier;
            Stats = stats;
            Affixes = affixes;
            Serial = serial;
            this.name = name;
            this.weight = weight;
        }

        public override string Id => Def.id;
        public override string Name => name;
        public override double WeightKg => weight;
        public override PartModel Model => Def.model;
        public override bool CanFuse => Def.category == "junk";
        public override double Power => Def.boosterPower ?? 0.5;
    }
}
