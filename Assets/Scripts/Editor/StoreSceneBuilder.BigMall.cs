using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    /// <summary>
    /// Builds Assets/Scenes/Mall.unity: the mall of the browser game, grown into a tower of ten
    /// themed floors with a basement and the Backrooms below. Menu: Overclock Mall > Rebuild Mall Scene. The plan comes from Assets/Data/mall.json.
    /// </summary>
    public static partial class StoreSceneBuilder
    {
        const string MallScenePath = "Assets/Scenes/Mall.unity", MallMeshPath = "Assets/Scenes/MallMeshes.asset";
        const float Skin = 0.02f; // how thick the colored floor of a shop is

        static MallPlan plan;
        static BoxMesher mesher;

        [MenuItem("Overclock Mall/Rebuild Mall Scene")]
        public static void BuildMallScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            boxes.Clear();
            AddLayer(NearLayer);
            materials = new StoreMaterials();
            plan = MallPlan.Read(Load<TextAsset>("Assets/Data/mall.json").text);
            plan.Boxes.RemoveAll(b => b.kind == "sealedbox"); // those can be opened, so they are objects of their own
            themes = FloorTheme.All();
            plan.Grow(TowerFloors);
            ClearLounge();
            BunkerShell();
            BunkerLoot();
            DigBackrooms();
            HangLamps();
            PaintPlan();
            mesher = new BoxMesher();
            store = new GameObject("Mall").transform;
            lootSpots = new GameObject("Loot Spots").transform;

            StartMeshFile();
            DrawMallBoxes();
            DrawShopFloors();
            DressHalls();
            BuildWorlds();
            foreach (var bench in plan.benches) DrawWorkbench(MallBench(bench), (material, min, max) => mesher.Add(material, min, max));
            BuildRamps();
            BuildMallColliders();
            BuildMallSigns();
            BuildMallLoot();
            BuildBunkerRooms();
            BuildProps();
            int pieces = mesher.Build(store, mesh => AssetDatabase.AddObjectToAsset(mesh, MallMeshPath));
            var lights = BuildMallLights();
            BuildMallReflections(); // after everything that should be in the photo
            BuildMallPlayer();
            Set(lights, "eyes", Camera.main.transform);
            BuildMood(Camera.main);
            PaintSky();
            BuildGate();
            BuildCampusGate();
            SetUpWorlds(Object.FindAnyObjectByType<PlayerMovement>(), Object.FindAnyObjectByType<Hud>());
            TellDoors(Camera.main.transform);
            Camera.main.gameObject.AddComponent<MallView>();
            BuildChests(); // needs the walls and the places for parts
            BuildWeaponRacks();

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, MallScenePath);
            CalculateVisibility();
            AddToBuild();
            Debug.Log($"Mall built: {plan.Boxes.Count} boxes in {pieces} meshes, {plan.stores.Count} shops.");
        }

        static void DrawMallBoxes()
        {
            foreach (var box in plan.Boxes)
            {
                if (box.use == "hidden" || box.kind == "workbench") continue;
                if (DrawShape(box)) continue;
                var material = Painted(box) ?? materials.ForMall(box.material, box.color);
                if (box.kind == "fountain" && box.material == "concrete") material = materials.PoolTiles;
                if (box.kind == "escalator" && box.Size.y > 2) Outline(box);
                if (box.kind == "slab") { DrawSlab(box, material); continue; }
                if (box.kind == "pillar" && box.Size.y > plan.floorHeight) { DrawTallPillar(box); continue; }
                // Nobody sees the side that stands on the floor.
                float above = Mathf.Repeat(box.min.y + 0.001f, plan.floorHeight);
                mesher.Add(material, box.min, box.max, only: above < 0.01f ? side => side != Vector3.down : null);
            }
        }

        // Lines of light along the upright edges of a plain dark box.
        static void Outline(MallPlan.Box box)
        {
            var neon = materials.Shine(ThemeAt(box.min.y).neon2);
            foreach (float x in new[] { box.min.x, box.max.x })
                foreach (float z in new[] { box.min.z, box.max.z })
                    mesher.Add(neon, new(x - 0.025f, box.min.y, z - 0.025f), new(x + 0.025f, box.max.y, z + 0.025f));
        }

        // It goes through all floors, and has their color on each one.
        static void DrawTallPillar(MallPlan.Box box)
        {
            for (float low = box.min.y; low < box.max.y - 0.01f; low += plan.floorHeight)
            {
                float high = Mathf.Min(low + plan.floorHeight, box.max.y);
                var theme = ThemeAt(low + 0.1f);
                mesher.Add(materials.Plain("#141722", 0.8f, 0.55f), new(box.min.x, low, box.min.z), new(box.max.x, high, box.max.z), only: s => s.y == 0);
                // A line of light on every corner, and a ring at the foot.
                Material neon = materials.Shine(theme.neon);
                foreach (float x in new[] { box.min.x, box.max.x })
                    foreach (float z in new[] { box.min.z, box.max.z })
                        mesher.Add(neon, new(x - 0.03f, low + 0.12f, z - 0.03f), new(x + 0.03f, high - 0.35f, z + 0.03f));
                mesher.Add(neon, new(box.min.x - 0.03f, low + 0.08f, box.min.z - 0.03f), new(box.max.x + 0.03f, low + 0.14f, box.max.z + 0.03f));
            }
        }

        // The floor of one level is the ceiling of the level below.
        static void DrawSlab(MallPlan.Box box, Material top)
        {
            mesher.Add(top, box.min, box.max, only: side => side == Vector3.up);
            mesher.Add(materials.ThemeCeiling(ThemeAt(box.min.y - plan.floorHeight)), box.min, box.max, only: side => side == Vector3.down);
            mesher.Add(materials.Dark, box.min, box.max, only: side => side.y == 0);
        }

        const float HalfWall = 0.155f; // the walls are 30 cm thick, the lining lies on top

        static void DrawShopFloors()
        {
            foreach (var shop in plan.stores) DressRoom(shop, shop.floor, shop.zone);
            foreach (var area in plan.areas.Where(a => a.kind == "foodcourt")) DressRoom(area, area.floor, area.kind);

            // The basement: concrete on the outer walls, asphalt where the cars stand.
            float low = -plan.floorHeight, half = plan.width / 2, deep = plan.depth / 2;
            LineWalls(materials.ThemeWall(FloorTheme.Of(themes, -1)), new() { minX = -half, maxX = half, minZ = -deep, maxZ = deep }, 0.01f, low, -0.3f, true, true);
            foreach (var parking in new[] { (-half, -17.7f, 4f, deep), (-half, -deep, -46.3f, -17.7f) })
                mesher.Add(materials.Asphalt, new(parking.Item1, low, parking.Item2), new(parking.Item3, low + 0.012f, parking.Item4), only: side => side == Vector3.up);
        }

        // A wall belongs to two shops. So every shop gets a thin lining of its own on the inside.
        static void DressRoom(MallPlan.Area area, int floor, string zone)
        {
            float y = floor * plan.floorHeight;
            var theme = FloorTheme.Of(themes, floor);
            mesher.Add(materials.ShopFloor(zone), new(area.minX, y, area.minZ), new(area.maxX, y + Skin, area.maxZ), only: side => side == Vector3.up);
            // The front, toward the middle of the mall, is open.
            LineWalls(materials.ThemeShop(theme, Mathf.RoundToInt(area.minX / 7)), area, HalfWall, y, y + plan.floorHeight - 0.3f, area.minZ < -30, area.maxZ > 30);
        }

        static void LineWalls(Material material, MallPlan.Area area, float gap, float low, float high, bool atMinZ, bool atMaxZ)
        {
            const float thin = 0.004f;
            mesher.Add(material, new(area.minX + gap - thin, low, area.minZ), new(area.minX + gap, high, area.maxZ), only: side => side == Vector3.right);
            mesher.Add(material, new(area.maxX - gap, low, area.minZ), new(area.maxX - gap + thin, high, area.maxZ), only: side => side == Vector3.left);
            if (atMinZ) mesher.Add(material, new(area.minX, low, area.minZ + 0.006f), new(area.maxX, high, area.minZ + 0.01f), only: side => side == Vector3.forward);
            if (atMaxZ) mesher.Add(material, new(area.minX, low, area.maxZ - 0.01f), new(area.maxX, high, area.maxZ - 0.006f), only: side => side == Vector3.back);
        }

        // One object per floor carries all its colliders. They are what you bump into.
        static void BuildMallColliders()
        {
            var floors = new Dictionary<int, GameObject>();
            foreach (var box in plan.Boxes)
            {
                if (box.use == "decor" || (box.kind == "escalator" && box.use == "hidden")) continue;
                int floor = plan.FloorOf(box.min.y);
                if (!floors.TryGetValue(floor, out var holder))
                {
                    floors[floor] = holder = new GameObject($"Colliders Floor {floor}") { isStatic = true };
                    holder.transform.SetParent(store);
                }
                var collider = holder.AddComponent<BoxCollider>();
                collider.center = box.Center;
                collider.size = box.Size;
            }
        }

        // All meshes of the mall are in one file. Every build starts with an empty one.
        static void StartMeshFile()
        {
            if (AssetDatabase.LoadAssetAtPath<MeshFile>(MallMeshPath) == null) AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<MeshFile>(), MallMeshPath);
            foreach (var old in AssetDatabase.LoadAllAssetsAtPath(MallMeshPath).OfType<Mesh>()) Object.DestroyImmediate(old, true);
        }
    }
}
