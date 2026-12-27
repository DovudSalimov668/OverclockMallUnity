using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Realistic props from Poly Haven for the shops, the halls and the basement.
    public static partial class StoreSceneBuilder
    {
        static void FurnishWithRealThings()
        {
            // The halls: sofas with plants, trash cans, wet floors, cameras under the ceiling
            for (int floor = 0; floor < plan.floors; floor++)
            {
                float y = floor * plan.floorHeight;
                foreach (int side in new[] { -1, 1 })
                {
                    FurnishCorners(floor, y, side);
                    float wall = side * 13.9f;
                    for (float x = -62; x < 66; x += 21)
                    {
                        Prop(Real("sofa_02", 0.71f), new(x, y, side * 12.6f), side > 0 ? 180 : 0);
                        Prop(Real("planter_box_01", 0.42f), new(x + 1.6f, y, side * 12.6f), 0);
                        Prop(Real("metal_trash_can", 0.8f, "metal_trash_can,trash_can_lid,can_handle_left,can_handle_right"), new(x + 10.5f, y, side * 13.2f), 30);
                        if (floor < plan.floors - 1) Prop(Real("security_camera_01", 0.3f), new(x + 5, y + 4.1f, wall + side * 0.6f), side > 0 ? 180 : 0, false, true);
                    }
                    Prop(Real("WetFloorSign_01", 0.63f), new(side * 21 - 4 + floor * 5, y, side * 9.2f), 35 * side + floor * 20);
                }
            }
            HideCuriosities();
            FurnishParking();
            MallCars();
            FurnishWarehouse();
        }

        static KitModel Crate(string name, float height) => Kit("Quaternius/SciFi/" + name, height);
        static KitModel TyreFlat => Kit("PolyHaven/old_tyre/old_tyre", 0.17f, null, Quaternion.Euler(90, 0, 0));

        static void FurnishParking()
        {
            for (float x = -44; x < 2; x += 8)
            {
                Prop(Real("utility_box_01", 1.12f), new(x + 2.2f, Low, 34.7f), 180);
                Prop(Real("korean_fire_extinguisher_01", 0.66f), new(x + 3.4f, Low, 34.7f), 180);
                Prop(Real("industrial_wall_lamp", 0.43f), new(x + 4.2f, Low + 2.6f, 34.92f), 180, false, true);
            }
            for (float z = -13; z < 32; z += 9)
            {
                Prop(Real("utility_box_02", 1.12f), new(-69.7f, Low, z), 90);
                Prop(Real("fire_alarm", 0.2f), new(-69.96f, Low + 1.5f, z + 1.5f), 90, false, true);
                Prop(Real("metal_trash_can", 0.8f, "can_rust,rust_handle_left,rust_handle_right,rust_lid"), new(-69.4f, Low, z + 3), 15);
            }
            Pipelines();
            // Lamps on the walls, piles of old tyres, and concrete blocks beside the ways to the warehouse
            for (float x = -62; x < 2; x += 16) Prop(Real("street_lamp_02", 1.68f), new(x, Low, 34.4f), 180);
            foreach (var (x, z) in new[] { (-69.2f, -16.5f), (-69.2f, 25.2f), (1.5f, 34.2f) })
                for (int i = 0; i < 4; i++) Prop(TyreFlat, new(x + 0.03f * (i % 2), Low + i * 0.17f, z), i * 50, i == 0, i > 0);
            foreach (float z in new[] { -6.5f, 6.5f, 10, 23 }) Prop(Real("concrete_road_barrier_02", 1.11f, "_LOD0"), new(2.8f, Low, z), 90);
            // Something is always being repaired
            Prop(Real("WetFloorSign_01", 0.63f), new(-52.6f, Low, -14.6f), 20);
            Prop(Real("rollershutter_door", 2.6f, "rollershutter_door"), new(3.7f, Low, 17), -90, true, true);
            // Air ducts under the ceiling
            foreach (float z in new[] { -14.5f, 27.5f })
                for (float x = -60; x < 0; x += 12) Prop(Real("modular_airduct_rectangular_01", 0.62f, "single_01,brace_01"), new(x, -1.1f, z), 0, false, true);
        }

        // Long pipes under the ceiling: water for the fire brigade, heating, and a bundle of cables.
        static void Pipelines()
        {
            var sketch = new MeshSketch();
            var k = new ModelKit(sketch, Color.white, Color.white);
            Color red = PartCatalog.ParseColor("#b3261e"), silver = PartCatalog.ParseColor("#a8b0ba");
            void Line(Vector3 from, Vector3 to, float radius, Color color, Surface surface)
            {
                k.Pipe(from, to, radius, color, surface, -1, 12);
                Vector3 way = (to - from).normalized;
                for (float at = 1.5f; at < (to - from).magnitude; at += 4)
                {
                    Vector3 here = from + way * at;
                    k.Pipe(here - way * 0.05f, here + way * 0.05f, radius * 1.35f, ModelKit.Dark, Surface.Metal, -1, 12); // where two pipes meet
                    k.Pipe(here + way * 0.4f, new(here.x + way.x * 0.4f, Roof, here.z + way.z * 0.4f), 0.012f, ModelKit.Dark, Surface.Metal, -1, 6); // it hangs on this
                }
            }
            Line(new(-70, -0.75f, 33.9f), new(4, -0.75f, 33.9f), 0.09f, red, Surface.Paint);
            Line(new(-70, -0.7f, 33.5f), new(4, -0.7f, 33.5f), 0.13f, silver, Surface.Steel);
            Line(new(-68.9f, -0.75f, -17), new(-68.9f, -0.75f, 35), 0.09f, red, Surface.Paint);
            Line(new(4.4f, -0.8f, -33.6f), new(70, -0.8f, -33.6f), 0.14f, silver, Surface.Steel);
            Line(new(4.4f, -0.75f, -33.1f), new(70, -0.75f, -33.1f), 0.08f, red, Surface.Paint);
            Line(new(69.2f, -0.75f, -35), new(69.2f, -0.75f, 35), 0.09f, PartCatalog.ParseColor("#d9a21b"), Surface.Paint);
            var mesh = sketch.Build("Pipelines");
            Simplify(mesh);
            UnityEditor.AssetDatabase.AddObjectToAsset(mesh, MallMeshPath);
            var pipes = new GameObject("Pipelines", typeof(MeshFilter), typeof(MeshRenderer)) { isStatic = true };
            pipes.transform.SetParent(props);
            pipes.GetComponent<MeshFilter>().sharedMesh = mesh;
            pipes.GetComponent<MeshRenderer>().sharedMaterial = materials.Part;
            pipes.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static void FurnishWarehouse()
        {
            var random = new System.Random(5);
            string[] heavy = { "industrial_storage_cart", "hand_truck", "Barrel_01", "barrel_03", "propane_tank", "cardboard_box_01", "plastic_crate_02", "metal_tool_chest", "portable_generator" };
            float[] heights = { 1.38f, 1.4f, 0.88f, 0.93f, 0.55f, 0.34f, 0.25f, 0.65f, 0.58f };
            // Full racks along the back wall
            for (float x = 8; x < 58; x += 1.35f)
                Prop(RealForShop(((int)x % 3) switch { 0 => "drones", 1 => "repair", _ => "solar" }, (int)(x * 0.75f)), new(x, Low, 34.3f), 180);
            // Crates of the security company, in small groups between the racks
            foreach (var (x, z, turn) in new[] { (7.2f, -31f, 0f), (8.9f, -31.2f, 90f), (7.4f, 26f, 0f), (66.5f, -31f, 0f), (66.4f, -29.2f, 90f), (66.6f, 27.5f, 0f), (64.8f, 27.7f, 90f) })
                if (Prop(Crate("Prop_Crate", 1.1f), new(x, Low, z), turn) && x > 8) Prop(Crate("Prop_Crate", 0.8f), new(x, Low + 1.1f, z), turn + 90, false, true);
            foreach (var (x, z) in new[] { (11f, -31.5f), (11.7f, -31f), (10f, 26.5f), (63f, -31.4f), (62.2f, -31f), (62.8f, 28f) }) Prop(Crate("Prop_Barrel1", 0.95f), new(x, Low, z), x * 50);
            for (int i = 0; i < 90; i++)
            {
                int kind = random.Next(heavy.Length);
                // Close to the walls, so the ways between the racks stay free.
                bool alongX = random.Next(2) == 0;
                float x = alongX ? 6 + (float)random.NextDouble() * 62 : random.Next(2) == 0 ? 5.2f : 69;
                float z = alongX ? (random.Next(2) == 0 ? 34.1f : -34.1f) : -30 + (float)random.NextDouble() * 60;
                if (!alongX && x < 10 && z is > -4.5f and < 4.5f or > 12 and < 21) continue; // the ways to the parking
                if (!alongX && x > 60 && z is > 3 and < 14) continue; // the stairs
                Prop(Real(heavy[kind], heights[kind]), new(x, Low, z), random.Next(4) * 90);
            }
        }
    }
}
