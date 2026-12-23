using System.Collections.Generic;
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
            foreach (string file in new[] { "parts", "rarity", "fusionTables", "affixes", "jackpots", "brands", "combat", "robots", "lootTables", "consumables" })
                Set(data, file, Load<TextAsset>($"Assets/Data/{file}.json"));
            Set(data, "shapes", Load<TextAsset>("Assets/Data/part_shapes.json"));
            Set(data, "partMaterial", materials.Part);
            return data;
        }

        // In the back left corner, where the repair shops of the browser game have theirs.
        const float BenchTop = 0.95f, BenchLength = 2, BenchDepth = 0.9f;

        // How a workbench looks. "draw" makes one box: a single object in the store, a part of a big mesh in the mall.
        static void DrawWorkbench(Vector3 corner, System.Action<Material, Vector3, Vector3> draw)
        {
            const float x1 = BenchLength, z1 = BenchDepth, top = BenchTop;
            void Part(Material material, Vector3 min, Vector3 max) => draw(material, corner + min, corner + max);
            Part(materials.Metal, new(0, top - 0.08f, 0), new(x1, top, z1));
            Part(materials.Dark, new(0.1f, 0, 0.1f), new(x1 - 0.1f, top - 0.08f, z1 - 0.1f));
            foreach (float z in new[] { 0.096f, z1 - 0.1f }) // drawers on both sides
                Part(materials.Drawer, new(0.1f, 0, z), new(x1 - 0.1f, top - 0.08f, z + 0.004f));
            foreach (float z in new[] { 0.08f, z1 - 0.1f })
                Part(materials.Neon, new(0.1f, top - 0.16f, z), new(x1 - 0.1f, top - 0.12f, z + 0.02f));
            Part(materials.Neon, new(x1 / 2 - 0.2f, top, z1 / 2 - 0.2f), new(x1 / 2 + 0.2f, top + 0.015f, z1 / 2 + 0.2f));
        }

        static Workbench BuildWorkbench(GameData data, PlayerPickup player, Vector3 corner)
        {
            const float top = BenchTop;
            var bench = new GameObject("Workbench", typeof(BoxCollider));
            bench.transform.position = corner + new Vector3(BenchLength, top, BenchDepth) / 2;
            bench.GetComponent<BoxCollider>().size = new Vector3(BenchLength, top, BenchDepth);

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
            Set(workbench, "player", player);
            Set(workbench, "display", display.GetComponent<MeshFilter>());
            Set(workbench, "glow", glow);
            return workbench;
        }

        static void BuildFusionPanel(GameData data, Workbench bench, PlayerPickup player, PlayerMovement movement, Hud hud, ItemIcons icons)
        {
            // Buttons need these two: one finds what is under the mouse, one passes the clicks on.
            hud.gameObject.AddComponent<GraphicRaycaster>();
            new GameObject("Event System", typeof(EventSystem)).AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

            Vector2 middle = Vector2.one / 2;
            var panel = hud.gameObject.AddComponent<FusionPanel>();
            Set(panel, "hint", Label(hud.transform, "Bench Hint", $"<color={Gold}>[F]</color>  Fusion Workbench", 30, Pink, middle, new(0, -190), new(700, 50), true));

            var window = Glass(hud.transform, "Fusion Window", Vector2.zero, WindowSize, Pink);
            Backdrop(window);
            window.gameObject.AddComponent<PopIn>();
            Heading(window, "Fuse", "FUSION WORKBENCH", "Click items to choose them   ·   F or Esc closes this window", Pink);

            Set(panel, "modes", BuildTabs(window, "Fuse:Fuse parts", "Apart:Take apart", "Reroll:Reroll"));
            var list = BuildItemList(window, data, icons, "Nothing here that you can use.");
            list.gameObject.AddComponent<CanvasGroup>();
            Set(panel, "list", list);
            Set(panel, "icons", icons);

            // While you choose: up to four places, the stars, and a warning.
            var mix = new GameObject("Mix Area", typeof(RectTransform)).GetComponent<RectTransform>();
            mix.SetParent(window, false);
            mix.anchoredPosition = new(RightX, 0);
            List<Object> places = new(), stars = new();
            for (int i = 0; i < 4; i++)
            {
                if (i > 0) Label(mix, "Plus", "+", 36, Pink, middle, new(-344 + i * 172, 222), new(30, 40), true);
                var place = Card(mix, $"Place {i + 1}", new(-258 + i * 172, 222), new(146, 196));
                Object.DestroyImmediate(place.GetComponent<HoverGrow>()); // it only shows, it isn't a button
                Object.DestroyImmediate(place.GetComponent<Button>());
                places.Add(place);
            }
            for (int i = 0; i < 5; i++) stars.Add(Symbol(mix, "Star", Gold, new(-116 + i * 58, 74), 46));
            Set(panel, "places", places.ToArray());
            Set(panel, "stars", stars.ToArray());
            Set(panel, "mixArea", mix.gameObject);
            Set(panel, "mix", Label(mix, "Mix", "", 26, "#ffffff", middle, new(0, 6), new(RightWidth, 70), true));
            var info = InfoText(mix, new(0, -130), new(RightWidth - 40, 190));
            info.alignment = TextAnchor.UpperCenter;
            Set(panel, "info", info);
            Set(panel, "details", BuildDetails(window, data, new(RightX, 331), new(RightWidth, 560), 220, 540));

            var go = MakeButton(window, "Go", "FUSE", 34, "#c02f9d", new(RightX, -334), new(RightWidth, 74));
            Set(panel, "goButton", go);
            Set(panel, "goLabel", go.GetComponentInChildren<Text>());
            Set(panel, "progressBar", Meter(window, "Progress", Pink, new(RightX - RightWidth / 2, -276), RightWidth, 14));

            Set(panel, "window", window.gameObject);
            Set(panel, "data", data);
            Set(panel, "bench", bench);
            Set(panel, "player", player);
            Set(panel, "movement", movement);
            Set(panel, "hud", hud);
            window.gameObject.SetActive(false);
        }
    }
}
