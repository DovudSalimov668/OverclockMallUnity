using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // "ByteForge PC" on the ground floor has a gaming lounge at the back. Other PC shops show one or two desks.
    public static partial class StoreSceneBuilder
    {
        const string Lounge = "ByteForge PC";
        const float LoungeStart = 25; // everything behind this line was shelves before

        static readonly (string light, string second)[] deskColors = { ("#3fe0ff", "#ff4bd8"), ("#ff3b3b", "#ffb03b"), ("#7dff5a", "#3fe0ff"), ("#b06bff", "#3f8cff") };

        static bool InLounge(MallPlan.Shop shop, Vector3 p) =>
            p.x > shop.minX && p.x < shop.maxX && p.z > LoungeStart && p.z < shop.maxZ - 1 && plan.FloorOf(p.y) == shop.floor;

        static void ClearLounge()
        {
            var shop = plan.stores.First(s => s.name == Lounge);
            plan.Boxes.RemoveAll(b => b.kind is "shelf" or "decor" && b.material == "shelf" && InLounge(shop, b.Center));
            plan.rawLoot.RemoveAll(l => InLounge(shop, new((float)l[1], (float)l[2], (float)l[3])));
        }

        static void FurnishLounge()
        {
            var shop = plan.stores.First(s => s.name == Lounge);
            float y = shop.floor * plan.floorHeight + Skin;
            int number = 0;
            // Two double rows: the players sit back to back in the middle.
            foreach (var (z, turn) in new[] { (26.3f, 180f), (29.6f, 0f), (31.3f, 180f) })
                for (float x = shop.minX + 2.2f; x < shop.maxX - 1.4f; x += 1.95f)
                {
                    if (Mathf.Abs(x - 2) < 0.9f) continue; // the way through
                    Prop(Desk(number++), new(x, y, z), turn);
                }
            Prop(Real("sofa_02", 0.71f), new(shop.minX + 0.75f, y, 23.6f), 90);
            Prop(Real("planter_box_01", 0.42f), new(shop.maxX - 0.5f, y, 25.2f), 90);
        }

        static KitModel Desk(int number)
        {
            int color = number % deskColors.Length, picture = number * 7 % 3;
            string key = $"desk {color} {picture}";
            if (kitModels.TryGetValue(key, out var done)) return done;
            Mesh furniture = GamingDesk.Furniture(PartCatalog.ParseColor(deskColors[color].light), PartCatalog.ParseColor(deskColors[color].second)), screen = GamingDesk.Screen();
            // Both turn around the middle of the whole desk.
            var bounds = furniture.bounds;
            var middle = new Vector3(bounds.center.x, 0, bounds.center.z);
            foreach (var mesh in new[] { furniture, screen })
            {
                mesh.vertices = mesh.vertices.Select(p => p - middle).ToArray();
                mesh.RecalculateBounds();
            }
            Simplify(furniture);
            AssetDatabase.AddObjectToAsset(furniture, MallMeshPath);
            AssetDatabase.AddObjectToAsset(screen, MallMeshPath);
            return kitModels[key] = new() { mesh = furniture, looks = new[] { materials.Part }, screen = screen, picture = materials.GameScreen(picture), size = bounds.size };
        }
    }
}
