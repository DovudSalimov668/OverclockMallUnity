using System.Collections.Generic;

namespace OverclockMall
{
    /// <summary>One thing that food does, for example: heal 40 over 4 seconds.</summary>
    public class FoodEffect
    {
        public string type; // heal, fullHeal, maxHp, buff, energy, clearHeat, cleanse or reviveCharge
        public string stat; // only for a buff: speed, damage, damageResist, cooldown, energyRegen, staminaRegen
        public float amount, duration;
    }

    /// <summary>One entry of consumables.json.</summary>
    public class FoodDef
    {
        public string id, name, flavor;
        public int tier, maxStack;
        public double weight;
        /// <summary>How long you eat, and how fast you walk while you do (1 = normal).</summary>
        public float useTime, useSlow = 1;
        public List<FoodEffect> effects;
        public PartModel model;
    }

    /// <summary>Something to eat or drink. It helps you once, then it is gone.</summary>
    public class FoodItem : Item
    {
        public FoodDef Def { get; }

        public FoodItem(FoodDef def)
        {
            Def = def;
            Tier = def.tier;
        }

        public override string Id => Def.id;
        public override string Name => Def.name;
        public override string Category => "food";
        public override double WeightKg => Def.weight;
        public override PartModel Model => Def.model;
        public override bool CanFuse => false;
        public override double Power => 0;
    }
}
