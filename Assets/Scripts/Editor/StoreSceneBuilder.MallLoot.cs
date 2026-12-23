using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // What lies on the shelves of the big mall.
    public static partial class StoreSceneBuilder
    {
        static void BuildMallLoot()
        {
            lootSpots.gameObject.layer = LayerMask.NameToLayer(NearLayer);
            foreach (var spot in plan.rawLoot) LootSpot(new((float)spot[1], (float)spot[2], (float)spot[3]), (string)spot[0]);

            var shelves = new GameObject("Products").AddComponent<ProductShelves>();
            shelves.transform.SetParent(store);
            shelves.gameObject.layer = LayerMask.NameToLayer(NearLayer);
            Set(shelves, "material", materials.Products);
            Set(shelves, "lootSpots", lootSpots);
            shelves.Boards = ShelfBoards().OrderBy(b => b.shop).ToArray();
        }

        // Every board sticks out of a shelf. The side where the shelf is, is the back.
        static IEnumerable<ProductShelves.Board> ShelfBoards()
        {
            var bodies = plan.Boxes.Where(b => b.kind is "shelf" or "rack").ToList();
            foreach (var board in plan.Boxes.Where(b => b.kind == "decor" && b.material == "shelf" && b.Size.y < 0.06f && b.Size.x > 1))
            {
                bool Touches(MallPlan.Box body, float z) =>
                    Mathf.Abs(body.Center.z - z) < body.Size.z / 2 + 0.05f && body.min.x < board.Center.x && body.max.x > board.Center.x
                    && body.min.y < board.min.y && body.max.y > board.max.y;
                int outward = bodies.Any(b => Touches(b, board.max.z)) ? -1 : bodies.Any(b => Touches(b, board.min.z)) ? 1 : 0;
                if (outward == 0) continue;

                int floor = plan.FloorOf(board.min.y);
                var middle = board.Center;
                int shop = plan.stores.FindIndex(s => s.floor == floor && middle.x > s.minX && middle.x < s.maxX && middle.z > s.minZ && middle.z < s.maxZ);
                int zone = shop < 0 ? -1 : Array.IndexOf(ProductShelves.Zones, plan.stores[shop].zone);
                yield return new ProductShelves.Board
                {
                    x0 = board.min.x, x1 = board.max.x, y = board.max.y, z = outward < 0 ? board.max.z : board.min.z,
                    outward = outward, shop = shop, zone = zone < 0 ? 4 : zone // the warehouse has tools and cartons
                };
            }
        }
    }
}
