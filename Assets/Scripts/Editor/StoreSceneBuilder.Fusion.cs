using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace OverclockMall.EditorTools
{
    // Step 2: the data loader, the workbench and its window.
    public static partial class StoreSceneBuilder
    {
        static GameData BuildGameData()
        {
            var data = new GameObject("Game Data").AddComponent<GameData>();
            foreach (string file in new[] { "parts", "rarity", "fusionTables", "affixes", "jackpots", "brands" })
                Set(data, file, Load<TextAsset>($"Assets/Data/{file}.json"));
            Set(data, "shapes", Load<TextAsset>("Assets/Data/part_shapes.json"));
            Set(data, "partMaterial", materials.Part);
            return data;
        }

        // In the back left corner, where the repair shops of the browser game have theirs.
        static Workbench BuildWorkbench(GameData data, PartSpawner spawner, PlayerPickup player)
        {
            const float x0 = -HalfWidth + 0.6f, x1 = x0 + 2, z0 = 16.4f, z1 = z0 + 0.9f, top = 0.95f;
            Box("Bench Top", materials.Metal, new(x0, top - 0.08f, z0), new(x1, top, z1), false);
            Box("Bench Body", materials.Dark, new(x0 + 0.1f, 0, z0 + 0.1f), new(x1 - 0.1f, top - 0.08f, z1 - 0.1f), false);
            Box("Bench Strip", materials.Neon, new(x0 + 0.1f, top - 0.16f, z0 + 0.08f), new(x1 - 0.1f, top - 0.12f, z0 + 0.1f), false);
            Box("Bench Core", materials.Neon, new((x0 + x1) / 2 - 0.2f, top, (z0 + z1) / 2 - 0.2f), new((x0 + x1) / 2 + 0.2f, top + 0.015f, (z0 + z1) / 2 + 0.2f), false);

            var bench = new GameObject("Workbench", typeof(BoxCollider));
            bench.transform.position = new Vector3((x0 + x1) / 2, top / 2, (z0 + z1) / 2);
            bench.GetComponent<BoxCollider>().size = new Vector3(x1 - x0, top, z1 - z0);

            var display = new GameObject("Finished Item", typeof(MeshFilter), typeof(MeshRenderer));
            display.transform.SetParent(bench.transform, false);
            display.transform.localPosition = Vector3.up * (top / 2 + 0.25f);
            display.transform.localScale = Vector3.one * 1.4f;
            display.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            var glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(bench.transform, false);
            glow.transform.localPosition = new Vector3(0, top / 2 + 0.6f, -0.3f);
            glow.range = 5;
            glow.intensity = 0;

            var workbench = bench.AddComponent<Workbench>();
            Set(workbench, "data", data);
            Set(workbench, "spawner", spawner);
            Set(workbench, "player", player);
            Set(workbench, "display", display.GetComponent<MeshFilter>());
            Set(workbench, "glow", glow);
            return workbench;
        }

        static void BuildFusionPanel(GameData data, Workbench bench, PlayerPickup player, PlayerMovement movement, Hud hud)
        {
            // Buttons need these two: one finds what is under the mouse, one passes the clicks on.
            hud.gameObject.AddComponent<GraphicRaycaster>();
            new GameObject("Event System", typeof(EventSystem)).AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

            Vector2 middle = Vector2.one / 2;
            var panel = hud.gameObject.AddComponent<FusionPanel>();
            Set(panel, "hint", Label(hud.transform, "Bench Hint", "<b>[F]</b>  Fusion Workbench", 30, "#ff7ae0", middle, new(0, -190), new(700, 50)));

            var window = Area(hud.transform, "Fusion Window", "#0d1220", Vector2.zero, new(1240, 720));
            Label(window, "Title", "<b>FUSION WORKBENCH</b>", 34, "#ff7ae0", middle, new(0, 315), new(1100, 50));
            Label(window, "Help", "Click parts to choose them  ·  F or Esc closes this window", 20, "#6b7686", middle, new(0, -335), new(1100, 30));

            Set(panel, "rowTemplate", BuildPartList(window));
            Set(panel, "mix", Label(window, "Mix", "", 24, "#ffffff", middle, new(300, 235), new(560, 80)));
            var info = Label(window, "Info", "", 23, "#e6ebf5", middle, new(300, 0), new(560, 380));
            info.resizeTextForBestFit = true; // long descriptions get a smaller font
            info.resizeTextMinSize = 14;
            info.resizeTextMaxSize = 23;
            Set(panel, "info", info);

            var fuse = MakeButton(window, "Fuse", "FUSE", 34, "#c02f9d", new(300, -255), new(560, 76));
            Set(panel, "fuseButton", fuse);
            Set(panel, "fuseLabel", fuse.GetComponentInChildren<Text>());
            Area(window, "Progress Back", "#1f2638", new(300, -205), new(560, 10));
            var bar = Area(window, "Progress", "#ff7ae0", new(20, -205), new(560, 10));
            bar.pivot = new Vector2(0, 0.5f); // so it grows from the left
            bar.localScale = new Vector3(0, 1, 1);

            Set(panel, "window", window.gameObject);
            Set(panel, "progressBar", bar);
            Set(panel, "data", data);
            Set(panel, "bench", bench);
            Set(panel, "player", player);
            Set(panel, "movement", movement);
            Set(panel, "hud", hud);
            window.gameObject.SetActive(false);
        }
    }
}
