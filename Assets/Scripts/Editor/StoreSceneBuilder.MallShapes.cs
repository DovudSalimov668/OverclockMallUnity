using System.Linq;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // The plan only knows boxes. Here, some of them get a better shape: tables with legs, for example.
    public static partial class StoreSceneBuilder
    {
        /// <summary>Returns false if a plain box is good enough.</summary>
        static bool DrawShape(MallPlan.Box box)
        {
            switch (box.kind)
            {
                case "car": return true; // ParkCars() puts real cars there
                case "planter" when box.material == "plant": return true; // and FurnishHalls() real plants
                case "table": OnLegs(box, materials.WoodLight, 0.06f, 0.09f); return true;
                case "seat": OnLegs(box, materials.Wood, 0.06f, 0.07f); return true;
                case "bench": OnLegs(box, materials.Wood, 0.09f, 0.08f); return true;
                case "tapchan": Tapchan(box); return true;
                case "kiosk": KioskRoof(box); return false;
                case "rack": PalletRack(box); return true;
                case "server": ServerLights(box); return false;
                case "pallet" when box.material == "paint": mesher.Add(materials.ForMall("container", box.color), box.min, box.max); return true;
                default: return false;
            }
        }

        static void OnLegs(MallPlan.Box box, Material top, float thick, float leg)
        {
            mesher.Add(top, new(box.min.x, box.max.y - thick, box.min.z), box.max);
            foreach (float x in new[] { box.min.x + 0.06f, box.max.x - 0.06f - leg })
                foreach (float z in new[] { box.min.z + 0.05f, box.max.z - 0.05f - leg })
                    mesher.Add(materials.PlasticDark, new(x, box.min.y, z), new(x + leg, box.max.y - thick, z + leg), only: side => side.y == 0);
        }

        // A tapchan is a wide wooden bed with cushions, where people drink tea.
        static void Tapchan(MallPlan.Box box)
        {
            mesher.Add(materials.WoodDark, box.min, box.max, only: side => side != Vector3.down);
            float y = box.max.y;
            mesher.Add(materials.ForMall("cushion", "#a83246"), new(box.min.x + 0.12f, y, box.min.z + 0.12f), new(box.max.x - 0.12f, y + 0.05f, box.max.z - 0.12f));
            foreach (float z in new[] { box.min.z + 0.02f, box.max.z - 0.1f }) // a low rail on two sides
            {
                mesher.Add(materials.Wood, new(box.min.x, y + 0.32f, z), new(box.max.x, y + 0.4f, z + 0.08f));
                for (float x = box.min.x; x < box.max.x; x += 0.62f) mesher.Add(materials.Wood, new(x, y, z + 0.01f), new(x + 0.06f, y + 0.32f, z + 0.07f));
            }
        }

        // A high rack of posts and beams, full of cartons.
        static void PalletRack(MallPlan.Box box)
        {
            const float post = 0.1f, bay = 3;
            float[] levels = { 0.12f, 1.2f, 2.25f };
            var random = new System.Random(Mathf.RoundToInt(box.min.x * 31 + box.min.z * 7));
            int bays = Mathf.Max(1, Mathf.RoundToInt(box.Size.x / bay));
            var orange = materials.ForMall("paint", box.color);
            var blue = materials.ForMall("paint", "#2b4a86");
            for (int i = 0; i <= bays; i++)
                foreach (float z in new[] { box.min.z, box.max.z - post })
                {
                    float x = Mathf.Lerp(box.min.x, box.max.x - post, i / (float)bays);
                    mesher.Add(blue, new(x, box.min.y, z), new(x + post, box.max.y, z + post));
                }
            foreach (float level in levels)
            {
                float y = box.min.y + level;
                foreach (float z in new[] { box.min.z, box.max.z - 0.06f }) mesher.Add(orange, new(box.min.x, y - 0.12f, z), new(box.max.x, y, z + 0.06f));
                mesher.Add(materials.Metal, new(box.min.x, y - 0.03f, box.min.z + 0.06f), new(box.max.x, y, box.max.z - 0.06f), only: side => side.x == 0 && side.z == 0);
                for (float x = box.min.x + 0.2f; x < box.max.x - 1.1f;)
                {
                    float width = 0.6f + 0.5f * (float)random.NextDouble(), high = 0.45f + 0.4f * (float)random.NextDouble(), gap = 0.1f + 0.12f * (float)random.NextDouble();
                    if (random.NextDouble() < 0.85) mesher.Add(materials.Cardboard, new(x, y, box.min.z + gap), new(x + width, y + high, box.max.z - gap), only: side => side != Vector3.down);
                    x += width + 0.05f + 0.25f * (float)random.NextDouble();
                }
            }
        }

        static void KioskRoof(MallPlan.Box box)
        {
            float bottom = box.min.y + 2.35f;
            foreach (float x in new[] { box.min.x, box.max.x - 0.08f })
                foreach (float z in new[] { box.min.z, box.max.z - 0.08f })
                    mesher.Add(materials.Metal, new(x, box.max.y, z), new(x + 0.08f, bottom, z + 0.08f));
            Vector3 edge = new(0.25f, 0, 0.25f), min = new(box.min.x, bottom, box.min.z), max = new(box.max.x, bottom + 0.14f, box.max.z);
            mesher.Add(materials.Dark, min - edge, max + edge);
            mesher.Add(materials.ForMall("neon", box.color), min - edge * 1.08f + Vector3.up * 0.04f, max + edge * 1.08f - Vector3.up * 0.06f, only: side => side.y == 0);
        }

        // Rows of small lights on both long sides of the computers in the server room.
        static void ServerLights(MallPlan.Box box)
        {
            string[] colors = { "#3dff7a", "#2fb8ff", "#3dff7a", "#ffb02f" };
            int number = 0;
            for (float z = box.min.z + 0.2f; z < box.max.z - 0.2f; z += 0.35f)
                for (float y = box.min.y + 0.3f; y < box.max.y - 0.1f; y += 0.28f, number++)
                    foreach (float x in new[] { box.min.x, box.max.x })
                        mesher.Add(materials.ForMall("neon", colors[number * 7 % 11 % 4]), new Vector3(x, y, z), new Vector3(0.012f, 0.025f, 0.05f + number * 5 % 7 * 0.02f), Quaternion.identity, only: side => side.x != 0);
        }
    }
}
