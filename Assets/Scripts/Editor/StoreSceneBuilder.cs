using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace OverclockMall.EditorTools
{
    /// <summary>
    /// Builds Assets/Scenes/Store.unity. Menu: Overclock Mall > Rebuild Store Scene.
    /// The sizes come from buildStore() in the browser game's generateMall.ts. All in meters:
    /// x = left/right, y = up, z = 0 at the shop window and 20 at the back wall.
    /// Warning: rebuilding replaces the scene, so changes made by hand in it are lost.
    /// </summary>
    [NoAutoStaticsCleanup] // the static fields below are filled again on every build
    public static partial class StoreSceneBuilder
    {
        public const float Width = 16, Depth = 20, Height = 4.7f;
        const string ScenePath = "Assets/Scenes/Store.unity";

        const float HalfWidth = Width / 2, WallThickness = 0.3f, WindowHeight = 3.2f;
        const float DoorLeft = 0, DoorRight = 4, DoorCenter = 2, AisleHalf = 1.4f;
        const float LootFaceOffset = 0.24f, LootSpacing = 1.6f;
        static readonly float[] ShelfLevels = { 0.45f, 1.05f, 1.55f };

        static StoreMaterials materials;
        static Transform store, lootSpots;

        [MenuItem("Overclock Mall/Rebuild Store Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            materials = new StoreMaterials();
            store = new GameObject("Store", typeof(StaticStore)).transform;
            lootSpots = new GameObject("Loot Spots").transform;

            BuildRoom();
            BuildShopFront();
            BuildShelves();
            BuildCounter();
            BuildLights();
            BuildPlayerAndParts();

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuild();
            Debug.Log($"Store built: {store.childCount} boxes, {lootSpots.childCount} places for parts.");
        }

        static void BuildRoom()
        {
            float x = HalfWidth, t = WallThickness;
            Box("Floor", materials.Floor, new(-x, -0.3f, 0), new(x, 0, Depth));
            Box("Ceiling", materials.Ceiling, new(-x, Height, 0), new(x, Height + t, Depth));
            Box("Wall Left", materials.Wall, new(-x - t, 0, 0), new(-x, Height, Depth));
            Box("Wall Right", materials.Wall, new(x, 0, 0), new(x + t, Height, Depth));
            Box("Wall Back", materials.Wall, new(-x - t, 0, Depth), new(x + t, Height, Depth + t));
        }

        // The mall is closed: a shutter blocks the door, so you can't walk out of step 1.
        static void BuildShopFront()
        {
            float half = WallThickness / 2;
            Box("Sign Band", materials.Dark, new(-HalfWidth, WindowHeight, -half), new(HalfWidth, Height, half));
            Box("Window Left", materials.Glass, new(-HalfWidth, 0, -0.05f), new(DoorLeft - 0.3f, WindowHeight, 0.05f));
            Box("Window Right", materials.Glass, new(DoorRight + 0.3f, 0, -0.05f), new(HalfWidth, WindowHeight, 0.05f));
            Box("Post Left", materials.Metal, new(DoorLeft - 0.3f, 0, -half), new(DoorLeft, WindowHeight, half));
            Box("Post Right", materials.Metal, new(DoorRight, 0, -half), new(DoorRight + 0.3f, WindowHeight, half));
            Box("Shutter", materials.Metal, new(DoorLeft, 0, -0.05f), new(DoorRight, WindowHeight, 0.05f));
            for (float y = 0.4f; y < WindowHeight; y += 0.4f)
                Box("Shutter Line", materials.Dark, new(DoorLeft, y, 0.05f), new(DoorRight, y + 0.03f, 0.06f), false);
            Box("Mall Floor", materials.Dark, new(-HalfWidth, -0.3f, -8), new(HalfWidth, 0, 0));
        }

        static void BuildShelves()
        {
            const float innerX = HalfWidth - 1.2f;
            for (float z = 5.5f; z <= Depth - 3; z += 3)
            {
                Shelf(-innerX, DoorCenter - AisleHalf, z - 0.35f, z + 0.35f, 1.9f, true);
                Shelf(DoorCenter + AisleHalf, innerX, z - 0.35f, z + 0.35f, 1.9f, true);
            }
            Shelf(-HalfWidth + 0.5f, HalfWidth - 0.5f, Depth - 0.6f, Depth, 2.4f, false);
        }

        static void Shelf(float x0, float x1, float z0, float z1, float height, bool twoSided)
        {
            Box("Shelf", materials.Shelf, new(x0, 0, z0), new(x1, height, z1));
            ShelfFace(x0, x1, z0, -1);
            if (twoSided) ShelfFace(x0, x1, z1, 1);
        }

        // Boards that stick out of one side of a shelf, with places for parts on them.
        static void ShelfFace(float x0, float x1, float faceZ, int outward)
        {
            float edgeZ = faceZ + outward * (LootFaceOffset + 0.12f);
            foreach (float y in ShelfLevels)
            {
                Box("Board", materials.ShelfBoard,
                    new(x0 + 0.05f, y - 0.04f, Mathf.Min(faceZ, edgeZ)),
                    new(x1 - 0.05f, y, Mathf.Max(faceZ, edgeZ)), false);
                for (float x = x0 + 0.8f; x <= x1 - 0.6f; x += LootSpacing)
                    LootSpot(new(x, y, faceZ + outward * LootFaceOffset));
            }
        }

        static void BuildCounter()
        {
            Box("Counter", materials.Wood, new(-6.5f, 0, 2), new(-3.5f, 1, 3));
            LootSpot(new(-5.9f, 1, 2.5f));
            LootSpot(new(-4.7f, 1, 2.5f));
        }

        static void LootSpot(Vector3 position)
        {
            var spot = new GameObject("Spot").transform;
            spot.SetParent(lootSpots);
            spot.position = position;
        }

        // Everything in the store is a stretched cube between two corners.
        static void Box(string name, Material material, Vector3 min, Vector3 max, bool solid = true)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(store);
            box.transform.position = (min + max) / 2;
            box.transform.localScale = max - min;
            var renderer = box.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            // Decoration has no collider, so you can't get stuck on it.
            if (!solid) Object.DestroyImmediate(box.GetComponent<BoxCollider>());
        }

        static void AddToBuild()
        {
            var others = EditorBuildSettings.scenes.Where(s => s.path != ScenePath);
            EditorBuildSettings.scenes = others.Prepend(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
        }
    }
}
