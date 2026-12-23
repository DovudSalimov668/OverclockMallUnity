using Newtonsoft.Json.Linq;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // What stands in the bunker: a control room on the right, beds and weapons on the left.
    public static partial class StoreSceneBuilder
    {
        static KitModel SciFi(string name, float height) => Kit("Bunker/" + name, height);

        // Good parts lie around in here. That is why it is guarded.
        static void BunkerLoot()
        {
            if (!HasBunker) return;
            void Lie(string zone, float x, float up, float z) => plan.rawLoot.Add(new JArray(zone, x, Low + up, z));
            foreach (float z in new[] { -32.6f, -30.4f, -23.2f }) Lie("pc", -50.3f, 0.06f, z);
            foreach (float x in new[] { -60.2f, -57.4f, -54.4f }) Lie("repair", x, 0.06f, -33.1f);
            foreach (float z in new[] { -28.4f, -26, -20.6f }) Lie("solar", -68.3f, 0.06f, z);
            Lie("drones", -62.6f, 0.06f, -31);
            Lie("drones", -66, 0.06f, -19.2f);
        }

        static void FurnishBunker()
        {
            if (!HasBunker) return;
            const float y = Low + 0.03f;
            void Put(KitModel kit, float x, float z, float turn, float up = 0, bool solid = true) => Prop(kit, new(x, y + up, z), turn, solid, up > 0);

            // The control room: a row of computers, desks with screens, machines
            for (int i = 0; i < 4; i++) Put(SciFi("Prop_Computer", 1.6f), -58.6f + i * 1.15f, -31.2f, 0);
            foreach (float z in new[] { -29.2f, -26.4f })
            {
                Put(Real("metal_office_desk", 0.79f), -50.4f, z, -90);
                Put(Real("Television_01", 0.46f), -50.4f, z - 0.5f, -90, 0.79f, false);
                Put(Real("classic_laptop", 0.42f), -50.45f, z + 0.35f, -90, 0.79f, false);
                Put(Real("metal_stool_02", 0.46f), -51.4f, z, 20);
            }
            Put(Real("portable_generator", 0.75f), -50.5f, -20.2f, -90);
            Put(Real("barrel_03", 0.93f), -50, -21.5f, 40);
            Put(Real("barrel_03", 0.93f), -50.1f, -22.3f, 160);
            Put(SciFi("Prop_Barrel_Large", 1.1f), -60.4f, -19.2f, 0);
            Put(SciFi("Prop_Barrel_Large", 1.1f), -59.7f, -19, 70);
            foreach (var (x, z) in new[] { (-60.3f, -28f), (-60.3f, -29.2f), (-60.2f, -30.4f) }) Put(SciFi("Prop_Crate4", 1.1f), x, z, 0);
            Put(SciFi("Prop_Crate3", 1), -60.3f, -28.6f, 12, 1.1f, false);
            Put(SciFi("Prop_Chest", 0.73f), -52.6f, -33.4f, 0);
            Put(Real("korean_fire_extinguisher_01", 0.66f), -57.8f, -18.8f, 180);

            // Beds and supplies
            foreach (float z in new[] { -32.6f, -30.4f })
                foreach (float x in new[] { -67.8f, -64.9f }) Put(Real("old_bed_frame", 1.2f), x, z, 90);
            Put(Real("steel_frame_shelves_01", 2.14f), -62, -29.2f, 90);
            Put(Real("steel_frame_shelves_01", 2.14f), -62, -27.6f, 90);
            foreach (float up in new[] { 0.62f, 1.15f })
                foreach (float z in new[] { -29.4f, -28.9f, -27.6f }) Put(Real("long_life_food", 0.24f), -62, z, 90, up, false);
            Put(Real("metal_tool_chest", 0.65f), -62.1f, -21, 90);
            Put(Real("medical_box", 0.12f), -62.1f, -21, 80, 0.66f, false);

            // The weapon corner
            Put(Real("old_military_crate", 0.32f, "_a,_cloth_a,_latch_a,_lid_a,_loop_a"), -68.2f, -24.6f, 90);
            Put(Real("old_military_crate", 0.32f, "_a,_cloth_a,_latch_a,_lid_a,_loop_a"), -68.2f, -23.2f, 90);
            Put(Real("old_military_crate", 0.32f, "_b,_cloth_b,_latch_b,_lid_b,_loop_b"), -68.2f, -23.9f, 84, 0.33f, false);
            foreach (var (x, z, turn) in new[] { (-67.1f, -24.8f, 10f), (-67.1f, -24.4f, -20f), (-67.2f, -23.2f, 75f) }) Put(Real("ammo_box", 0.18f), x, z, turn);
        }
    }
}
