using System.Linq;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Who lives where in the big mall.
    public static partial class StoreSceneBuilder
    {
        static void MallPosts(RobotSpawner spawner, WalkMap map)
        {
            var whole = new Bounds();
            whole.SetMinMax(new(-plan.width / 2, -plan.floorHeight * 2 - 0.5f, -plan.depth / 2), new(plan.width / 2, plan.floors * plan.floorHeight, plan.depth / 2));
            SetBounds(map, "all", whole);
            var basement = new Bounds(); // only here is enough room for the very big ones
            basement.SetMinMax(new(whole.min.x, -plan.floorHeight - 0.5f, whole.min.z), new(whole.max.x, -1, whole.max.z));
            SetBounds(map, "hall", basement);

            // Vacuums come in threes: floor, x, z.
            foreach (var (floor, x, z) in new[] { (0, -62, 11), (0, 32, -11), (0, 2, 11), (1, -12, -11), (1, 46, 11), (1, -58, -10), (2, -46, -11), (2, 28, 11), (2, 60, -10), (3, 2, -11), (3, 50, 10), (3, -56, 11), (-1, -30, 14), (-1, 22, -8) })
                Post(spawner, "vacuum", 3, new(x, floor * plan.floorHeight, z), x > 0 ? -90 : 90);

            // The worlds above the shops: vacuums in the halls, and one Terminator that walks around.
            for (int floor = plan.ShopFloors; floor < plan.floors; floor++)
            {
                float y = floor * plan.floorHeight, x = floor % 2 == 0 ? 34 : -34;
                Post(spawner, "vacuum", 3, new(x, y, 11), -90);
                Post(spawner, "vacuum", 3, new(-x - 10, y, -11), 90);
                Post(spawner, "terminator", 1, new(-x, y, 12), 90);
            }

            // Two drones fly around every floor, one on each side.
            for (int floor = 0; floor < plan.floors; floor++)
            {
                float y = floor * plan.floorHeight;
                Vector3 a = new(-58, y, -11), b = new(58, y, -11), c = new(58, y, 11), d = new(-58, y, 11);
                Post(spawner, "drone", 1, b, 0, c, d, a, b);
                Post(spawner, "drone", 1, d + Vector3.right * 12, 180, a, b, c, d);
            }

            // Terminators search the shops.
            for (int i = 2; i < plan.stores.Count; i += 5)
            {
                var shop = plan.stores[i];
                float front = shop.facing == 1 ? shop.maxZ : shop.minZ;
                Post(spawner, "terminator", 1, new(shop.maxX - 2.2f, shop.floor * plan.floorHeight, front - shop.facing * 3.8f), shop.facing == 1 ? 0 : 180);
            }

            if (HasBunker)
            {
                Post(spawner, "terminator", 1, new(-55, -plan.floorHeight, -28), 0);
                Post(spawner, "terminator", 1, new(-65, -plan.floorHeight, -24), 90);
            }

            // The boss waits behind the lockers of "Maintenance".
            var lair = plan.areas.First(a => a.kind == "lair");
            Post(spawner, "janitor", 1, lair.Center(-plan.floorHeight), 0);
            Post(spawner, "mech", 1, new(36, -plan.floorHeight, -2), -90);
        }
    }
}
