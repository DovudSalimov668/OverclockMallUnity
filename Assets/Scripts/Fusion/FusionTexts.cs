using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace OverclockMall
{
    /// <summary>The words of the fusion screen, from riskText() and powerStars() in fusion.ts.</summary>
    public static class FusionTexts
    {
        public static int Stars(double power) => 1 + (int)Math.Floor(power * 4 + 0.5);

        /// <summary>Depends only on the parts, so it gives nothing away about the result.</summary>
        public static string Risk(IReadOnlyList<Item> parts, double power)
        {
            if (parts.Count == 0) return "Put 2 to 4 parts on the workbench.";
            if (parts.Count == 1) return "One more part and it might just work.";
            if (parts.Any(p => p.Id == "cursed_usb")) return "Something in this mix is whispering. Bad idea? Probably.";
            if (parts.Any(p => p.Id == "golden_cable")) return "The golden cable hums. Feeling lucky?";
            if (parts.Any(p => p is FusedItem)) return "Recycled junk as a booster. Bold.";

            int categories = parts.OfType<PartInstance>().Select(p => p.Def.category).Distinct().Count();
            if (power >= 0.8) return "Top-shelf parts. If this goes wrong, it goes VERY wrong.";
            if (categories >= 4) return "Unstable mix! Results unpredictable…";
            if (categories == 1) return "All the same kind of part. The workbench is not impressed.";
            if (power < 0.25) return "Cheap parts. Lower your expectations. Then lower them again.";
            return "Sparks are likely. Results are not.";
        }

        /// <summary>The details of any item. The tags like &lt;b&gt; are Unity's rich text.</summary>
        public static string Describe(Item item, RarityTier rarity, FusionData data) => item switch
        {
            FusedItem fused => Describe(fused, rarity, data),
            PartInstance part => $"<size=30><b><color={rarity.color}>{part.Name}</color></b></size>\n" +
                                 $"{rarity.name}  ·  {part.Def.category}  ·  {Number(part.WeightKg, 2)} kg\n\n" +
                                 $"Quality:  <b>{part.Quality}</b> of 100\n\n" +
                                 $"<i><color=#a3adb8>{part.Def.flavor}</color></i>",
            FoodItem food => $"<size=30><b><color={rarity.color}>{food.Name}</color></b></size>\n" +
                             $"{rarity.name}  ·  food  ·  {Number(food.WeightKg, 2)} kg\n\n" +
                             string.Join("\n", food.Def.effects.Select(Effect)) + "\n\n" +
                             $"Takes {Number(food.Def.useTime, 1)} s to eat\n\n" +
                             $"<i><color=#a3adb8>{food.Def.flavor}</color></i>",
            _ => item.Name
        };

        /// <summary>The name in the color of its rarity, and what kind of thing it is.</summary>
        public static string Title(Item item, RarityTier rarity)
        {
            string jackpot = item is FusedItem { Def: { jackpot: true } } ? "<color=#ffd700>JACKPOT!</color>  ·  " : "";
            int size = item.Name.Length > 38 ? 24 : 32; // long names must fit in one line
            return $"<size={size}><color={rarity.color}>{item.Name}</color></size>\n" +
                   $"{jackpot}<color={rarity.color}>{rarity.name}</color>  ·  {(item is FoodItem ? "food" : item.Category)}  ·  {Number(item.WeightKg, 2)} kg";
        }

        /// <summary>What an item does besides its numbers, and the joke about it.</summary>
        public static string Story(Item item)
        {
            string text = item switch
            {
                FusedItem fused => (fused.Affixes.Count > 0 ? Affixes(fused) + "\n" : "") +
                                   (fused.Def.special != null ? $"<color=#ffd700>{fused.Def.special}</color>\n" : ""),
                FoodItem food => string.Join("\n", food.Def.effects.Select(Effect)) + $"\nTakes {Number(food.Def.useTime, 1)} s to eat\n",
                _ => ""
            };
            string flavor = item switch { FusedItem fused => fused.Def.flavor, PartInstance part => part.Def.flavor, FoodItem food => food.Def.flavor, _ => "" };
            return $"{text}<i><color=#a3adb8>{flavor}</color></i>" + (item is FusedItem made ? $"\n<size=17><color=#6b7686>{made.Serial}</color></size>" : "");
        }

        static string Effect(FoodEffect effect)
        {
            string time = effect.duration > 0 ? $" for {effect.duration:0} s" : "";
            return "<color=#8ce99a>" + effect.type switch
            {
                "heal" when effect.duration > 0 => $"Heals {effect.amount:0} over {effect.duration:0} s",
                "heal" => $"Heals {effect.amount:0}",
                "fullHeal" => "Heals you completely",
                "energy" => $"+{effect.amount:0} energy",
                "clearHeat" => "Cools your weapon at once",
                "cleanse" => "Ends fire and everything that slows you down",
                "reviveCharge" => "Saves you once when you are knocked out",
                "maxHp" => Boost("maxHp", effect.amount) + time,
                _ => Boost(effect.stat, effect.amount) + time
            } + "</color>";
        }

        /// <summary>What a boost from food does, in a few words.</summary>
        public static string Boost(string stat, float amount) => stat switch
        {
            "heal" => $"+{amount:0.#} health per second",
            "maxHp" => $"+{amount:0} maximum health",
            "speed" => $"+{amount * 100:0}% speed",
            "damage" => $"+{amount * 100:0}% damage",
            "damageResist" => $"-{amount * 100:0}% damage to you",
            "cooldown" => $"-{amount * 100:0}% gadget waiting time",
            "energyRegen" => $"+{amount:0.#} energy per second",
            "staminaRegen" => $"+{amount * 100:0}% running speed",
            _ => stat
        };

        /// <summary>Name, stats and affixes. The tags like &lt;b&gt; are Unity's rich text.</summary>
        public static string Describe(FusedItem item, RarityTier rarity, FusionData data)
        {
            var text = new StringBuilder();
            if (item.Def.jackpot) text.AppendLine("<color=#ffd700><b>LEGENDARY JACKPOT!</b></color>");
            text.AppendLine($"<size=30><b><color={rarity.color}>{item.Name}</color></b></size>");
            text.AppendLine($"{rarity.name}  ·  {item.Def.category}  ·  {Number(item.WeightKg, 2)} kg");
            text.AppendLine();

            foreach (var (id, value) in item.Stats)
            {
                var stat = data.Stat(id);
                text.AppendLine($"{stat.label}:  <b>{Number(value, stat.decimals)}{stat.unit}</b>");
            }
            if (item.Affixes.Count > 0) text.AppendLine(Affixes(item));
            if (item.Def.special != null) text.AppendLine($"<color=#ffd700>{item.Def.special}</color>");
            text.AppendLine();
            text.AppendLine($"<i><color=#a3adb8>{item.Def.flavor}</color></i>");
            text.Append($"<size=18><color=#6b7686>{item.Serial}</color></size>");
            return text.ToString();
        }

        /// <summary>The special properties, one per line: green is good, yellow is mixed, red is cursed.</summary>
        public static string Affixes(FusedItem item) => item.Affixes.Count == 0
            ? "<color=#a3adb8>none</color>"
            : string.Join("\n", item.Affixes.Select(affix =>
            {
                string color = affix.kind == "cursed" ? "#ff6b6b" : affix.kind == "mixed" ? "#ffd43b" : "#51cf66";
                return $"<color={color}>{affix.name}:  {affix.text}</color>";
            }));

        static string Number(double value, int decimals) =>
            value.ToString(decimals == 0 ? "0" : "0." + new string('#', decimals), CultureInfo.InvariantCulture);
    }
}
