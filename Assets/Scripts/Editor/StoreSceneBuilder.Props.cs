using System.Linq;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Where the models stand: cars, arcade machines, freezers, cash registers, tables.
    public static partial class StoreSceneBuilder
    {
        const string Cars = "Kenney/Cars/", Market = "Kenney/Market/", FoodKit = "Kenney/Food/", Arcade = "Arcade/";
        static readonly Quaternion Upright = Quaternion.Euler(0, 180, 0) * Quaternion.Euler(-90, 0, 0); // these models lie on their back

        static KitModel CarKit(string name, float height) => Kit(Cars + name, height, Cars + "CarColors");
        static KitModel MarketKit(string name, float height) => Kit(Market + name, height, Market + "MarketColors");
        static KitModel FoodModel(string name, float height) => Kit(FoodKit + name, height, FoodKit + "FoodColors");

        static void BuildProps()
        {
            StartKits();
            ParkCars();
            FurnishBunker();
            FurnishLounge();
            foreach (var shop in plan.stores) FurnishShop(shop);
            FurnishFoodCourt();
            FurnishHalls();
            FurnishWithRealThings();
        }

        // The plan has two boxes for every car: the body and the cabin. A real car takes their place.
        static void ParkCars()
        {
            string[] kinds = { "sedan", "suv", "hatchback-sports", "taxi", "van", "sedan-sports", "police", "suv-luxury", "delivery", "truck-flat" };
            int next = 0;
            foreach (var body in plan.Boxes.Where(b => b.kind == "car" && b.min.y < -4.9f))
            {
                string kind = kinds[next % kinds.Length];
                float height = kind switch { "delivery" => 2.4f, "van" => 1.95f, "suv" or "suv-luxury" => 1.75f, _ => 1.55f };
                float turn = (body.Size.x > body.Size.z ? 90 : 0) + (next * 7 % 3 == 0 ? 180 : 0);
                Prop(CarKit(kind, height), new(body.Center.x, body.min.y, body.Center.z), turn, false, true);
                next++;
            }
        }

        static KitModel ArcadeMachine(int number) => (number % 7) switch
        {
            0 => Kit(Arcade + "ArcadeStandardFBX", 1.9f, Arcade + "ArcadeStandardAlientox", Upright),
            1 => Kit(Arcade + "ArcadeStandardFBX", 1.9f, Arcade + "ArcadeStandardHotLavaFBX", Upright),
            2 => Kit(Arcade + "GunCadeFBX", 1.9f, Arcade + "GunCadeZap", Upright),
            3 => Kit(Arcade + "ArcadeStandardFBX", 1.9f, Arcade + "ArcadeStandardPSquadFBX", Upright),
            4 => Kit(Arcade + "WideStandardFBX", 1.9f, Arcade + "WideStandardOranges", Upright),
            5 => Kit(Arcade + "ArcadeStandardFBX", 1.9f, Arcade + "ArcadeStandardXOXOXO", Upright),
            _ => Kit(Arcade + "DriverFBX", 1.9f, Arcade + "DriverRageRacer", Upright)
        };

        // What stands along the side walls in the front part of a shop.
        static KitModel ForShop(string zone, int number) => zone switch
        {
            "arcade" => ArcadeMachine(number),
            "pc" => Desk(number),
            "supermarket" => (number % 3) switch { 0 => MarketKit("freezers-standing", 2), 1 => MarketKit("display-fruit", 1), _ => MarketKit("display-bread", 1) },
            "mobile" => MarketKit("gacha-machine", 1.5f),
            "appliances" => (number % 2) == 0 ? MarketKit("freezers-standing", 2) : MarketKit("bottle-return", 1.9f),
            "drones" => (number % 2) == 0 ? MarketKit("gacha-machine", 1.5f) : MarketKit("hand-truck", 1.2f),
            "repair" or "solar" => MarketKit("hand-truck", 1.2f),
            _ => null
        };

        static void FurnishShop(MallPlan.Shop shop)
        {
            float y = shop.floor * plan.floorHeight + Skin;
            float front = shop.facing == 1 ? shop.maxZ : shop.minZ;
            float In(float depth) => front - shop.facing * depth; // so many meters behind the window
            int number = Mathf.Abs(Mathf.RoundToInt(shop.minX)) + shop.floor * 3;

            foreach (bool left in new[] { true, false })
                for (float depth = 0.9f; depth < 4.6f; depth += 0.15f)
                {
                    var kit = RealForShop(shop.zone, number) ?? ForShop(shop.zone, number);
                    if (kit == null) break;
                    float x = left ? shop.minX + 0.2f + kit.size.z / 2 : shop.maxX - 0.2f - kit.size.z / 2;
                    if (!Prop(kit, new(x, y, In(depth)), left == (shop.zone != "pc") ? 90 : -90)) continue;
                    number++;
                }

            var counter = plan.Boxes.FirstOrDefault(b => b.kind == "counter" && plan.FloorOf(b.min.y) == shop.floor
                && b.Center.x > shop.minX && b.Center.x < shop.maxX && b.Center.z > shop.minZ && b.Center.z < shop.maxZ);
            if (counter != null)
                foreach (float x in new[] { counter.max.x - 0.4f, counter.min.x + 0.4f, counter.Center.x })
                    if (Prop(Real("CashRegister_01", 0.5f) ?? MarketKit("cash-register", 0.42f), new(x, counter.max.y, counter.Center.z), shop.facing == 1 ? 180 : 0, false)) break;
        }
    }
}
