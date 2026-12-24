using OverclockMall.Backrooms;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OverclockMall.EditorTools
{
    // Behind the start menu: a platform for your character, with four kinds of scenery around it.
    // The camera stands at +Z and looks to -Z, so "right" on the picture is -X.
    public static partial class StoreSceneBuilder
    {
        static MenuStage BuildMenuStage(Camera gameCamera, BackroomsSound horror)
        {
            var stage = new GameObject("Menu Stage").transform;
            stage.position = new(0, -300, 0);

            var eyes = new GameObject("Menu Camera").AddComponent<Camera>();
            eyes.transform.SetParent(stage, false);
            (eyes.nearClipPlane, eyes.farClipPlane, eyes.fieldOfView, eyes.clearFlags, eyes.depth) = (0.1f, 70, 30, CameraClearFlags.SolidColor, 5);
            var urp = eyes.GetUniversalAdditionalCameraData();
            (urp.renderPostProcessing, urp.antialiasing, urp.antialiasingQuality) = (true, AntialiasingMode.SubpixelMorphologicalAntiAliasing, AntialiasingQuality.High);
            BuildMenuLook(stage);

            // A thick black disc with two rings of light.
            var table = new GameObject("Table").transform;
            table.SetParent(stage, false);
            Disc(stage, "Platform", materials.Plain("#0b0c11", 0.85f, 0.4f), new(0, -0.07f, 0), 1.05f, 0.14f);
            Disc(stage, "Step", materials.Plain("#17181f", 0.7f, 0.3f), new(0, -0.17f, 0), 1.45f, 0.1f);
            var shine = materials.Shine("#e8001c", 3);
            var rings = new Object[] { RingOfLight(stage, shine, new(0, -0.004f, 0), 0.93f, 0.013f), RingOfLight(stage, shine, new(0, -0.125f, 0), 1.4f, 0.016f) };

            BuildCyborg(table);

            Light Lamp(string name, LightType type, Vector3 place, float range, float strength)
            {
                var lamp = new GameObject(name).AddComponent<Light>();
                lamp.transform.SetParent(stage, false);
                lamp.transform.SetLocalPositionAndRotation(place, Quaternion.LookRotation(Vector3.up * 1.1f - place));
                (lamp.type, lamp.range, lamp.intensity) = (type, range, strength);
                return lamp;
            }
            var key = Lamp("Key Light", LightType.Spot, new(2.2f, 3.3f, 3.4f), 14, 60);
            (key.spotAngle, key.innerSpotAngle, key.shadows) = (48, 20, LightShadows.Soft);
            var left = Lamp("Left Edge", LightType.Point, new(1.9f, 1.9f, -1.5f), 6, 9);
            var right = Lamp("Right Edge", LightType.Point, new(-1.9f, 1.5f, -1.3f), 6, 9);

            var menu = stage.gameObject.AddComponent<MenuStage>();
            Transform Things(string name)
            {
                var things = new GameObject(name).transform;
                things.SetParent(stage, false);
                return things;
            }
            var (mall, creative, rooms, studio) = (Things("Mall"), Things("Creative"), Things("Backrooms"), Things("Studio"));
            BuildNeonStreet(mall);
            BuildBlockSky(creative);
            BuildYellowRoom(rooms);
            BuildStudio(studio, shine, out var circle);
            Color Of(string hex) => PartCatalog.ParseColor(hex);
            menu.Sceneries = new[]
            {
                new MenuStage.Scenery { name = "Mall", things = mall.gameObject, air = Of("#0d0718"), ambient = Of("#3a3355"), key = Of("#fff0e6"), sides = Of("#ff3fa4"), fog = 0.035f, keyLight = 60, weapon = "katana" },
                new MenuStage.Scenery { name = "Creative", things = creative.gameObject, air = Of("#7cc4f5"), ambient = Of("#b9c6d4"), key = Of("#fff6df"), sides = Of("#bfe6ff"), fog = 0.018f, keyLight = 75, weapon = "saber" },
                new MenuStage.Scenery { name = "Backrooms", things = rooms.gameObject, air = Of("#3c3517"), ambient = Of("#5a5230"), key = Of("#fff1c4"), sides = Of("#ffd970"), fog = 0.05f, keyLight = 42, weapon = "" },
                new MenuStage.Scenery { name = "Studio", things = studio.gameObject, air = Of("#101117"), ambient = Of("#4d515e"), key = Of("#ffffff"), sides = Of("#dbe6ff"), fog = 0.02f, keyLight = 70, weapon = "" }
            };
            Set(menu, "eyes", eyes);
            Set(menu, "gameEyes", gameCamera);
            Set(menu, "cyborg", table.GetComponentInChildren<CyborgBody>());
            Set(menu, "table", table);
            Set(menu, "key", key);
            Set(menu, "left", left);
            Set(menu, "right", right);
            Set(menu, "rings", new[] { rings[0], rings[1], circle });
            var music = stage.gameObject.AddComponent<AudioSource>();
            (music.clip, music.loop, music.volume) = (File("Music/space_city_bpm115.ogg"), true, 0);
            Set(menu, "music", music);
            Set(menu, "horror", horror);
            Set(menu, "itemMaterial", materials.Part);
            Set(menu, "reflection", AssetDatabase.LoadAssetAtPath<Texture>(MallReflectionsFile));
            return menu;
        }

        // Clearer than the old tape of the Backrooms: strong colors, bright lights that glow, dark corners.
        static void BuildMenuLook(Transform stage)
        {
            const string path = "Assets/Settings/MenuLook.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            T Add<T>() where T : VolumeComponent
            {
                if (profile.TryGet<T>(out var old)) return old;
                var effect = profile.Add<T>(true);
                AssetDatabase.AddObjectToAsset(effect, profile);
                return effect;
            }
            Add<FilmGrain>().intensity.value = 0.12f;
            Add<ChromaticAberration>().intensity.value = 0.06f;
            Add<LensDistortion>().intensity.value = 0;
            var glow = Add<Bloom>();
            (glow.threshold.value, glow.intensity.value, glow.scatter.value) = (0.95f, 0.75f, 0.6f);
            var colors = Add<ColorAdjustments>();
            (colors.contrast.value, colors.saturation.value, colors.postExposure.value) = (14, 14, 0.15f);
            Add<Vignette>().intensity.value = 0.3f;
            Add<Tonemapping>().mode.value = TonemappingMode.ACES;
            EditorUtility.SetDirty(profile);
            var volume = stage.gameObject.AddComponent<Volume>();
            (volume.sharedProfile, volume.priority) = (profile, 10);
        }

        static Renderer Shape(PrimitiveType type, Transform parent, string name, Material material, Vector3 place, Vector3 size, Quaternion turn)
        {
            var thing = GameObject.CreatePrimitive(type);
            thing.name = name;
            Object.DestroyImmediate(thing.GetComponent<Collider>());
            thing.transform.SetParent(parent, false);
            thing.transform.SetLocalPositionAndRotation(place, turn);
            thing.transform.localScale = size;
            var renderer = thing.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        static Renderer Block(Transform parent, string name, Material material, Vector3 place, Vector3 size, float turn = 0)
        {
            var renderer = Shape(PrimitiveType.Cube, parent, name, material, place, size, Quaternion.Euler(0, 0, turn));
            InMeters(renderer.gameObject);
            renderer.shadowCastingMode = ShadowCastingMode.Off; // a ceiling would keep the lamp from the character
            return renderer;
        }

        static void Disc(Transform parent, string name, Material material, Vector3 place, float radius, float height) =>
            Shape(PrimitiveType.Cylinder, parent, name, material, place, new(radius * 2, height / 2, radius * 2), Quaternion.identity);

        static Renderer RingOfLight(Transform parent, Material material, Vector3 place, float radius, float thick, Quaternion? turn = null)
        {
            var sketch = new MeshSketch();
            sketch.Place(Vector3.zero, turn ?? Quaternion.identity, Vector3.one, Color.white, Surface.Plastic);
            sketch.Torus(radius, thick, 96);
            var ring = new GameObject("Ring of Light", typeof(MeshFilter), typeof(MeshRenderer));
            ring.transform.SetParent(parent, false);
            ring.transform.localPosition = place;
            ring.GetComponent<MeshFilter>().sharedMesh = sketch.Build("Ring of Light", true);
            var renderer = ring.GetComponent<MeshRenderer>();
            (renderer.sharedMaterial, renderer.shadowCastingMode) = (material, ShadowCastingMode.Off);
            return renderer;
        }
    }
}
