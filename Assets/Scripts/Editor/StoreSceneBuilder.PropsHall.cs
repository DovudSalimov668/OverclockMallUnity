using System.Linq;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Models for the halls, the food court and the basement.
    public static partial class StoreSceneBuilder
    {
        static void FurnishFoodCourt()
        {
            var counters = plan.Boxes.Where(b => b.kind == "foodcounter").OrderBy(b => b.min.x).ToList();
            // From left to right: tandoor, plov, shashlik, lagman.
            string[][] dishes =
            {
                new[] { "loaf-round", "croissant", "strawberry_chocolate_cake", "croissant", "tajine" },
                new[] { "pot-stew", "plate-deep", "bowl-soup", "pan-stew", "plate-dinner" },
                new[] { "skewer", "cutting-board", "turkey", "whole-ham", "soda-bottle" },
                new[] { "steamer", "bowl-soup", "pot", "bowl-soup", "mug" }
            };
            for (int i = 0; i < counters.Count && i < dishes.Length; i++)
            {
                int next = 0;
                for (float x = counters[i].min.x + 0.4f; x < counters[i].max.x - 0.3f; x += 0.2f)
                {
                    string dish = dishes[i][next % 5];
                    float height = dish switch { "loaf-round" => 0.11f, "cutting-board" => 0.03f, "skewer" => 0.05f, "plate-deep" or "tajine" => 0.06f, "steamer" => 0.3f, "soda-bottle" => 0.28f, "turkey" or "whole-ham" => 0.18f, "mug" => 0.1f, _ => 0.14f };
                    bool isReal = dish is "croissant" or "strawberry_chocolate_cake";
                    if (isReal) height = dish == "croissant" ? 0.07f : 0.09f;
                    if (Prop(isReal ? Real(dish, height) : FoodModel(dish, height), new(x, counters[i].max.y, counters[i].Center.z), next * 37, false)) next++;
                }
            }
            foreach (var grill in plan.Boxes.Where(b => b.kind == "grill"))
            {
                // Glowing coals, with something on top.
                mesher.Add(materials.ForMall("neon", "#ff5a1f"), new(grill.min.x + 0.1f, grill.max.y, grill.min.z + 0.12f), new(grill.max.x - 0.1f, grill.max.y + 0.01f, grill.max.z - 0.12f));
                for (float x = grill.min.x + 0.4f; x < grill.max.x - 0.3f; x += 0.45f)
                    Prop(FoodModel("skewer", 0.05f), new(x, grill.max.y + 0.03f, grill.Center.z), 90, false);
            }
        }

        static void FurnishHalls()
        {
            foreach (var pot in plan.Boxes.Where(b => b.kind == "planter" && b.material == "plant"))
                for (int i = 0; i < 4; i++)
                {
                    var corner = new Vector3(i % 2 == 0 ? -0.33f : 0.33f, -0.35f, i < 2 ? -0.33f : 0.33f);
                    Prop(Kit("Kenney/Models/pottedPlant", 1.15f + 0.2f * (i % 3)), new(pot.Center.x + corner.x, pot.min.y + corner.y, pot.Center.z + corner.z), i * 80, false, true);
                }

            // Two vending machines at every pillar of the atrium, on the side of the shops.
            var machines = Kit("Vending/VendingMachines", 1.95f);
            foreach (var pillar in plan.Boxes.Where(b => b.kind == "pillar" && b.Size.y > 15))
                for (int floor = 0; floor < plan.floors && machines != null; floor++)
                {
                    float side = Mathf.Sign(pillar.Center.z), deep = Mathf.Min(machines.size.x, machines.size.z);
                    float z = (side > 0 ? pillar.max.z : pillar.min.z) + side * (deep / 2 + 0.05f);
                    Prop(machines, new(pillar.Center.x, floor * plan.floorHeight, z), side > 0 ? MachineTurn : -MachineTurn);
                }

            // The parking garage: cones around the ramps, boxes in the corners of the warehouse.
            foreach (var ramp in plan.ramps.Where(r => r.lowY < -4 && r.kind == "escalator"))
                foreach (float z in new[] { -2.6f, 2.6f }) Prop(CarKit("cone", 0.7f), new(ramp.ascending > 0 ? ramp.minX - 0.6f : ramp.maxX + 0.6f, ramp.lowY, z), 0);
            int number = 0;
            foreach (var pallet in plan.Boxes.Where(b => b.kind == "pallet" && b.material == "wood"))
                for (int i = 0; i < 3; i++, number++)
                    Prop(Kit("Kenney/Models/cardboardBoxClosed", 0.45f), pallet.Center + new Vector3(i % 2 * 0.6f - 0.3f, pallet.Size.y / 2 + (i == 2 ? 0.45f : 0), i == 2 ? 0.1f : 0.2f * i), number * 31 % 40, false, true);
        }

        const float MachineTurn = -90; // which way the front of the vending machines looks
    }
}
