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
            foreach (var affix in item.Affixes)
            {
                string color = affix.kind == "cursed" ? "#ff6b6b" : affix.kind == "mixed" ? "#ffd43b" : "#51cf66";
                text.AppendLine($"<color={color}>{affix.name}:  {affix.text}</color>");
            }
            if (item.Def.special != null) text.AppendLine($"<color=#ffd700>{item.Def.special}</color>");
            text.AppendLine();
            text.AppendLine($"<i><color=#a3adb8>{item.Def.flavor}</color></i>");
            text.Append($"<size=18><color=#6b7686>{item.Serial}</color></size>");
            return text.ToString();
        }

        static string Number(double value, int decimals) =>
            value.ToString(decimals == 0 ? "0" : "0." + new string('#', decimals), CultureInfo.InvariantCulture);
    }
}
