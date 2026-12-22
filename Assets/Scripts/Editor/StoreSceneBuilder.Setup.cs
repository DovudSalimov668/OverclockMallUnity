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
                {
                    var light = new GameObject("Light").AddComponent<Light>();
                    light.transform.SetParent(store);
                    light.transform.position = new Vector3(x, 3.2f, z);
                    light.type = LightType.Point;
                    light.range = 11;
                    light.intensity = 7;
                    light.color = PartCatalog.ParseColor("#cfe2ff");
                    light.shadows = LightShadows.None;
                }

            // Glow around bright things and nicer contrast, with the profile from Unity's template.
            var volume = new GameObject("Post Processing").AddComponent<Volume>();
            volume.sharedProfile = Load<VolumeProfile>("Assets/Settings/SampleSceneProfile.asset");

            var sign = Canvas("Store Name", RenderMode.WorldSpace);
            sign.transform.position = new Vector3(0, 3.5f, Depth - 0.02f);
            sign.transform.localScale = Vector3.one * 0.01f;
            sign.GetComponent<RectTransform>().sizeDelta = new Vector2(1400, 200);
            Label(sign.transform, "Text", "ByteForge PC", 130, "#2f9bff", Vector2.one / 2, Vector2.zero, new(1400, 200));
        }

        static void BuildPlayerAndParts()
        {
            var spawner = new GameObject("Parts").AddComponent<PartSpawner>();
            Set(spawner, "partsJson", Load<TextAsset>("Assets/Data/parts.json"));
            Set(spawner, "rarityJson", Load<TextAsset>("Assets/Data/rarity.json"));
            Set(spawner, "shapesJson", Load<TextAsset>("Assets/Data/part_shapes.json"));
            Set(spawner, "lootSpots", lootSpots);
            Set(spawner, "partMaterial", materials.Part);
            Set(spawner, "glowMaterial", materials.Glow);

            var player = new GameObject("Player") { tag = "Player" };
            // Otherwise your own body blocks the view of parts on the lowest shelf.
            player.layer = LayerMask.NameToLayer("Ignore Raycast");
            player.transform.position = new Vector3(DoorCenter, 0.05f, 1.2f);
            var body = player.AddComponent<CharacterController>();
            body.height = 1.75f;
            body.radius = 0.35f;
            body.center = Vector3.up * 0.875f;
            body.stepOffset = 0.4f;
            body.skinWidth = 0.035f;
            body.minMoveDistance = 0;

            var eyes = new GameObject("Eyes", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            eyes.transform.SetParent(player.transform, false);
            eyes.transform.localPosition = Vector3.up * 1.62f;
            var camera = eyes.GetComponent<Camera>();
            camera.fieldOfView = 70;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 60;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = PartCatalog.ParseColor("#0b1020");
            var urp = camera.GetUniversalAdditionalCameraData();
            urp.renderPostProcessing = true;
            urp.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; // smooth edges, cheap

            Set(player.AddComponent<PlayerMovement>(), "eyes", eyes.transform);
            var pickup = player.AddComponent<PlayerPickup>();
            Set(pickup, "spawner", spawner);
            Set(pickup, "hud", BuildHud());
        }

        static Hud BuildHud()
        {
            var canvas = Canvas("HUD", RenderMode.ScreenSpaceOverlay);
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>(); // same size on every screen
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1;

            var dot = new GameObject("Crosshair").AddComponent<Image>();
            dot.transform.SetParent(canvas.transform, false);
            dot.rectTransform.sizeDelta = new Vector2(6, 6);
            dot.raycastTarget = false;

            var hud = canvas.gameObject.AddComponent<Hud>();
            Vector2 middle = Vector2.one / 2, bottomRight = new(1, 0), bottom = new(0.5f, 0);
            Set(hud, "prompt", Label(canvas.transform, "Prompt", "", 30, "#ffffff", middle, new(0, -110), new(900, 100)));
            Set(hud, "message", Label(canvas.transform, "Message", "", 32, "#ffffff", bottom, new(0, 170), new(1200, 50)));
            var backpack = Label(canvas.transform, "Backpack", "", 26, "#cfe2ff", bottomRight, new(-40, 40), new(800, 40));
            backpack.alignment = TextAnchor.MiddleRight;
            Set(hud, "backpackLabel", backpack);
            return hud;
        }

        static Canvas Canvas(string name, RenderMode mode)
        {
            var canvas = new GameObject(name).AddComponent<Canvas>();
            canvas.renderMode = mode;
            return canvas;
        }

        static Text Label(Transform parent, string name, string text, int size, string color,
            Vector2 anchor, Vector2 position, Vector2 area)
        {
            var label = new GameObject(name).AddComponent<Text>();
            label.transform.SetParent(parent, false);
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.text = text;
            label.fontSize = size;
            label.color = PartCatalog.ParseColor(color);
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = area;
            if (parent.GetComponent<Canvas>().renderMode != RenderMode.WorldSpace)
                label.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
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
    }
}
