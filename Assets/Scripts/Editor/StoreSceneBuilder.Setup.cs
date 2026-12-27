using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace OverclockMall.EditorTools
{
    // The second half of the builder: lights, player, parts and the text on the screen.
    public static partial class StoreSceneBuilder
    {
        static void BuildLights()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.30f, 0.34f, 0.42f);

            for (float z = 3.5f; z <= Depth - 2; z += 4)
                for (float x = -HalfWidth + 2; x + 1.6f <= HalfWidth - 1.5f; x += 3.5f)
                    Box("Lamp", materials.Lamp, new(x, Height - 0.05f, z - 0.25f), new(x + 1.6f, Height, z + 0.25f), false);

            // The lamps only look bright. These six lights do the real work, without costly shadows.
            foreach (float z in new[] { 3.5f, 10f, 16.5f })
                foreach (float x in new[] { -4f, 4f })
                    PointLight(new Vector3(x, 3.2f, z), 11, 7);

            BuildPostProcessing();
            NeonSign("ByteForge PC", "#2f9bff", 130, new Vector3(0, 3.5f, Depth - 0.02f), 0);
        }

        // Glow around bright things and nicer contrast, with the profile from Unity's template.
        static void BuildPostProcessing()
        {
            var volume = new GameObject("Post Processing").AddComponent<Volume>();
            volume.sharedProfile = Load<VolumeProfile>("Assets/Settings/SampleSceneProfile.asset");
        }

        static PlayerMovement BuildPlayerAndParts(Vector3 start, float turn, float view)
        {
            var spawner = new GameObject("Parts").AddComponent<PartSpawner>();
            var data = BuildGameData();
            Set(spawner, "data", data);
            Set(spawner, "lootSpots", lootSpots);
            Set(spawner, "glowMaterial", materials.Glow);

            var player = new GameObject("Player") { tag = "Player" };
            // Otherwise your own body blocks the view of parts on the lowest shelf.
            player.layer = LayerMask.NameToLayer("Ignore Raycast");
            player.transform.SetPositionAndRotation(start, Quaternion.Euler(0, turn, 0));
            var body = player.AddComponent<CharacterController>();
            body.height = 1.75f;
            body.radius = 0.35f;
            body.center = Vector3.up * 0.875f;
            body.stepOffset = 0.4f;
            body.skinWidth = 0.035f;
            body.minMoveDistance = 0;

            var eyes = new GameObject("Eyes");
            eyes.transform.SetParent(player.transform, false);
            eyes.transform.localPosition = Vector3.up * 1.62f;
            // The camera is a child, so it can move behind you while the eyes stay in the head.
            var camera = new GameObject("Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }.GetComponent<Camera>();
            camera.transform.SetParent(eyes.transform, false);
            camera.fieldOfView = 70;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = view;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = PartCatalog.ParseColor("#0b1020");
            var urp = camera.GetUniversalAdditionalCameraData();
            urp.renderPostProcessing = true;
            urp.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; // smooth edges, cheap

            var movement = player.AddComponent<PlayerMovement>();
            Set(movement, "eyes", eyes.transform);
            var pickup = player.AddComponent<PlayerPickup>();
            Set(pickup, "spawner", spawner);
            var icons = new GameObject("Item Photo Studio").AddComponent<ItemIcons>();
            Set(icons, "data", data);
            var hud = BuildHud(data, icons);
            Set(pickup, "hud", hud);
            var bench = BuildWorkbench(data, pickup, plan != null ? MallBench(plan.benches[0]) : new Vector3(-HalfWidth + 0.6f, 0, 16.4f));
            if (plan != null)
            {
                var all = bench.gameObject.AddComponent<MallWorkbenches>();
                Set(all, "player", player.transform);
                all.Tables = plan.benches.Select(b => MallBench(b) + new Vector3(BenchLength, BenchTop, BenchDepth) / 2).ToArray();
            }
            BuildWeapon(data, player, eyes.transform, hud, icons, out var health, out var effects);
            BuildThirdPerson(player, eyes.transform, camera);
            BuildCyberware(player, camera, hud);
            var robots = BuildRobots(data, spawner, health, effects);
            BuildGadget(data, player, hud, effects, robots);
            BuildFood(data, player, hud);
            BuildAim(hud, player, robots, bench.transform);
            if (plan != null) BuildBossBar(hud, robots);
            BuildFusionPanel(data, bench, pickup, movement, hud, icons);
            BuildBackpackPanel(data, bench, pickup, movement, hud, icons);
            var creative = BuildCreative(data, pickup, movement, hud, icons);
            if (plan != null) BuildMissions();
            foreach (string news in new[] { "Message Back", "Message" }) hud.transform.Find(news).SetAsLastSibling(); // over the windows
            BuildPauseMenu(movement, hud, robots, creative); // last, so it covers the other windows
            BuildSounds(pickup, movement, bench, hud);
            BuildCombatSounds(player, robots);
            BuildRobotNoise(player.transform, robots);
            BuildMusic(player.transform, robots);
            return movement;
        }

        static Hud BuildHud(GameData data, ItemIcons icons)
        {
            var canvas = Canvas("HUD", RenderMode.ScreenSpaceOverlay);
            canvas.gameObject.AddComponent<AccentPaint>();
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>(); // same size on every screen
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // nothing is cut off, not even in a narrow window

            var hud = canvas.gameObject.AddComponent<Hud>();
            Vector2 middle = Vector2.one / 2, bottomRight = new(1, 0), bottom = new(0.5f, 0);
            Set(hud, "icons", icons);

            var box = Glass(canvas.transform, "Prompt Box", new(0, -150), new(470, 92), "#ffffff", 0.88f, false);
            box.GetComponent<Image>().raycastTarget = false;
            Set(hud, "promptBox", box.gameObject);
            Set(hud, "promptEdge", box.Find("Edge").GetComponent<Image>());
            var photo = new GameObject("Picture").AddComponent<RawImage>();
            photo.transform.SetParent(box, false);
            (photo.rectTransform.anchoredPosition, photo.rectTransform.sizeDelta, photo.raycastTarget) = (new(-182, 0), Vector2.one * 80, false);
            Set(hud, "promptPicture", photo);
            var prompt = Label(box, "Prompt", "", 20, "#ffffff", middle, new(14, 0), new(300, 80), true);
            prompt.alignment = TextAnchor.MiddleLeft;
            ShrinkToFit(prompt);
            Set(hud, "prompt", prompt);
            KeyCap(box, "E", new(200, 0), 38);

            var back = Picture(canvas.transform, "Message Back", UiPictures.Lean, PartCatalog.ParseColor(Red), Vector2.zero, new(760, 54));
            back.rectTransform.anchorMin = back.rectTransform.anchorMax = back.rectTransform.pivot = bottom;
            back.rectTransform.anchoredPosition = new(0, 198);
            Set(hud, "messageBack", back.GetComponent<CanvasRenderer>());
            Set(hud, "message", Label(canvas.transform, "Message", "", 28, "#ffffff", bottom, new(0, 200), new(1200, 50), true));

            // How full the backpack is, in the lower right corner.
            var chip = Glass(canvas.transform, "Backpack Chip", Vector2.zero, new(350, 78), Blue, 0.8f, false);
            chip.GetComponent<Image>().raycastTarget = false;
            chip.anchorMin = chip.anchorMax = chip.pivot = bottomRight;
            chip.anchoredPosition = new(-28, 28);
            Symbol(chip, "Bag", Blue, new(-138, 0), 44);
            var backpack = Label(chip, "Backpack", "", 21, "#ffffff", middle, new(28, 13), new(260, 34), true);
            backpack.alignment = TextAnchor.MiddleLeft;
            Set(hud, "backpackLabel", backpack);
            Set(hud, "weightBar", Meter(chip, "Weight", Blue, new(-101, -16), 200, 8));
            KeyCap(chip, "Tab", new(142, 0), 46);
            return hud;
        }

        static Canvas Canvas(string name, RenderMode mode)
        {
            var canvas = new GameObject(name).AddComponent<Canvas>();
            canvas.renderMode = mode;
            return canvas;
        }

        static Text Label(Transform parent, string name, string text, int size, string color,
            Vector2 anchor, Vector2 position, Vector2 area, bool bold = false)
        {
            var label = new GameObject(name).AddComponent<Text>();
            label.transform.SetParent(parent, false);
            bool isSign = parent.GetComponentInParent<Canvas>().renderMode == RenderMode.WorldSpace;
            label.font = isSign ? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") : UiFont(bold);
            label.text = text;
            label.fontSize = isSign ? size : Mathf.RoundToInt(size * 1.1f); // the letters of this font are small
            label.color = PartCatalog.ParseColor(color);
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = area;
            if (!isSign)
                label.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.6f);
            return label;
        }

        static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new System.IO.FileNotFoundException($"Missing asset: {path}");
            return asset;
        }

        // Fills a [SerializeField] field, like dragging an object into the Inspector.
        static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // The same for a field that is an array.
        static void Set(Object target, string field, Object[] values)
        {
            var serialized = new SerializedObject(target);
            var array = serialized.FindProperty(field);
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
