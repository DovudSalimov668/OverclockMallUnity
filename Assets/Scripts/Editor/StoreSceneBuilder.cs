using System.Collections.Generic;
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
        static readonly Dictionary<string, Mesh> boxes = new();

        [MenuItem("Overclock Mall/Rebuild Store Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            boxes.Clear();
            plan = null; // this is the small store
            materials = new StoreMaterials();
            store = new GameObject("Store", typeof(StaticStore)).transform;
            lootSpots = new GameObject("Loot Spots").transform;

            BuildRoom();
            BuildShopFront();
            BuildMall();
            BuildShelves();
            BuildCounter();
            BuildFurniture();
            DrawWorkbench(new(-HalfWidth + 0.6f, 0, 16.4f), (material, min, max) => Box("Bench", material, min, max, false));
            BuildLights();
            BuildReflections(); // after everything that should be in the photo
            BuildPlayerAndParts(new Vector3(DoorCenter, 0.05f, 1.2f), 0, 60);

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

        // A stretched cube also stretches its picture. This gives it texture coordinates in
        // meters, so that a tile has the same size everywhere. Boxes of the same size share a mesh.
        static void InMeters(GameObject box)
        {
            Vector3 size = box.transform.localScale;
            string name = $"Box {size.x:0.00} x {size.y:0.00} x {size.z:0.00}";
            var filter = box.GetComponent<MeshFilter>();
            if (!boxes.TryGetValue(name, out var mesh))
            {
                mesh = boxes[name] = Object.Instantiate(filter.sharedMesh);
                mesh.name = name;
                var normals = mesh.normals;
                mesh.uv = mesh.vertices.Select((p, i) => UvInMeters(Vector3.Scale(p, size), normals[i])).ToArray();
                mesh.RecalculateTangents(); // the bumps need to know which way the picture runs
            }
            filter.sharedMesh = mesh;
        }

        // Looks at a surface from the front, from the side or from above, whatever fits best.
        // The signs keep text readable: seen from behind, left and right change places.
        public static Vector2 UvInMeters(Vector3 point, Vector3 direction)
        {
            float x = Mathf.Abs(direction.x), y = Mathf.Abs(direction.y), z = Mathf.Abs(direction.z);
            return y >= x && y >= z ? new(point.x, point.z)
                : x >= z ? new(point.z * Mathf.Sign(direction.x), point.y)
                : new(-point.x * Mathf.Sign(direction.z), point.y);
        }

        // The door is open: its shutter is rolled up under the sign.
        static void BuildShopFront()
        {
            float half = WallThickness / 2;
            Box("Sign Band", materials.Dark, new(-HalfWidth, WindowHeight, -half), new(HalfWidth, Height, half));
            Box("Window Left", materials.Glass, new(-HalfWidth, 0, -0.05f), new(DoorLeft - 0.3f, WindowHeight, 0.05f));
            Box("Window Right", materials.Glass, new(DoorRight + 0.3f, 0, -0.05f), new(HalfWidth, WindowHeight, 0.05f));
            Box("Post Left", materials.Metal, new(DoorLeft - 0.3f, 0, -half), new(DoorLeft, WindowHeight, half));
            Box("Post Right", materials.Metal, new(DoorRight, 0, -half), new(DoorRight + 0.3f, WindowHeight, half));
            Box("Shutter", materials.Shutter, new(DoorLeft, WindowHeight - 0.35f, -0.12f), new(DoorRight, WindowHeight, 0.12f));
            Box("Door Mat", materials.Dark, new(DoorLeft + 0.6f, 0, 0.3f), new(DoorRight - 0.6f, 0.012f, 1.7f), false);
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
                float railZ = edgeZ + outward * 0.004f;
                Box("Price Tags", materials.PriceTags,
                    new(x0 + 0.05f, y - 0.04f, Mathf.Min(edgeZ, railZ)), new(x1 - 0.05f, y, Mathf.Max(edgeZ, railZ)), false);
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

        static void LootSpot(Vector3 position, string name = "Spot")
        {
            var spot = new GameObject(name).transform;
            spot.SetParent(lootSpots);
            spot.position = position;
        }

        // Everything in the store is a stretched cube between two corners.
        static GameObject Box(string name, Material material, Vector3 min, Vector3 max, bool solid = true)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(store);
            box.transform.position = (min + max) / 2;
            box.transform.localScale = max - min;
            var renderer = box.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            InMeters(box);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            // Decoration has no collider, so you can't get stuck on it.
            if (!solid) Object.DestroyImmediate(box.GetComponent<BoxCollider>());
            return box;
        }

        static void AddToBuild()
        {
            // The game starts with the first scene: the start menu. The small store is only for quick tests in the Editor.
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(BackroomsScenePath, true), new EditorBuildSettingsScene(MallScenePath, true), new EditorBuildSettingsScene(CampusScenePath, true), new EditorBuildSettingsScene(ScenePath, false) };
        }
    }
}
