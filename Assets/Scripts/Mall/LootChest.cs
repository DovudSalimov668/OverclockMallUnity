using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>A treasure chest: something finished you can use, two good parts and food. It fills up again after a while.</summary>
    public class LootChest : HoldTarget
    {
        const float RefillSeconds = 300, NotWhileCloserThan = 15, LidSpeed = 150, OpenAngle = 105;

        [SerializeField] GameData data;
        [SerializeField] PartSpawner parts;
        [SerializeField] Transform player;
        [SerializeField, Tooltip("Turns around the hinge at the back")] Transform lid;

        System.Random random;
        bool isOpen;
        float refillAt, angle;

        public override bool IsOpen => isOpen;
        public override string Prompt(Backpack _) => Keys.Tell("Hold <b>E</b> to open the chest");

        void Awake() => random = new System.Random(GetHashCode());

        public override void Open(Backpack _)
        {
            isOpen = enabled = true;
            refillAt = Time.time + RefillSeconds;
            var things = Fill();
            // Side by side on the floor in front of the chest.
            for (int i = 0; i < things.Count; i++)
                parts.Drop(things[i], transform.position + transform.rotation * new Vector3((i - (things.Count - 1) / 2f) * 0.36f, 0.02f, 0.7f));
        }

        List<Item> Fill()
        {
            var useful = data.FusionData.Tables.bases.Where(b => b.category != "junk").ToList();
            var made = data.Fusion.Make(useful[random.Next(useful.Count)], Tier(), new SeededRandom((uint)random.Next(1, int.MaxValue)));
            var food = data.Loot.Food.Values.Where(f => f.tier < 5).ToList();
            return new() { made, Part(), Part(), new FoodItem(food[random.Next(food.Count)]) };
        }

        // Half of them are tier 2, and one in twenty is tier 5.
        int Tier() => random.NextDouble() switch { < 0.5 => 2, < 0.82 => 3, < 0.95 => 4, _ => 5 };

        // Two tries, and the better one counts.
        Item Part()
        {
            Item one = data.Catalog.Roll(random), other = data.Catalog.Roll(random);
            return other.Tier > one.Tier ? other : one;
        }

        // Only runs while the lid moves or the chest waits for new things.
        void Update()
        {
            if (isOpen && Time.time > refillAt && Vector3.Distance(player.position, transform.position) > NotWhileCloserThan) isOpen = false;
            angle = Mathf.MoveTowards(angle, isOpen ? OpenAngle : 0, LidSpeed * Time.deltaTime);
            lid.localRotation = Quaternion.Euler(-angle, 0, 0);
            if (!isOpen && angle == 0) enabled = false;
        }
    }
}
