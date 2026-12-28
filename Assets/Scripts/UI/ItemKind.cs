namespace OverclockMall
{
    /// <summary>In plain words: what kind of thing an item is, its color, and where it goes.</summary>
    public readonly struct ItemKind
    {
        public readonly string Name, Color, Use;

        ItemKind(string name, string color, string use) => (Name, Color, Use) = (name, color, use);

        public static ItemKind Of(Item item) => item switch
        {
            FoodItem => new("FOOD", "#8ce99a", "Eat it with E. It heals or helps you."),
            FusedItem fused => fused.Category switch
            {
                "melee" or "ranged" => new("WEAPON", "#ff6b6b", Wear("weapon")),
                "armor" => new(fused.Def.slot.ToUpperInvariant(), "#7cc4ff", Wear(fused.Def.slot)),
                "back" => new("BACK", "#7cc4ff", Wear("back")),
                "gadget" => new("GADGET", "#c792ff", Wear("gadget")),
                "maker" => new("MAKER", "#8ce99a", "Keep it in your backpack. It makes food by itself."),
                "junk" => new("JUNK", "#8a94a6", "Put it on a workbench together with parts."),
                _ => new("TOOL", "#c792ff", "Keep it in your backpack.")
            },
            _ => new("PART", "#ffd23f", "Put 2 to 4 parts on a workbench to make something.")
        };

        static string Wear(string slot) => $"Goes into your {slot.ToUpperInvariant()} place. Equip it with E.";

        /// <summary>Does it belong under this tab of the backpack? 0 = all, weapons, things to wear, parts, food.</summary>
        public static bool IsUnder(int tab, Item item)
        {
            string name = Of(item).Name;
            return tab switch
            {
                1 => name == "WEAPON",
                2 => name is "HEAD" or "CHEST" or "LEGS" or "BACK" or "GADGET",
                3 => name is "PART" or "JUNK",
                4 => name is "FOOD" or "MAKER",
                _ => true
            };
        }
    }
}
