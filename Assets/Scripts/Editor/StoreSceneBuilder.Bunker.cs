using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace OverclockMall.EditorTools
{
    // "Bunker 13" in the corner of the parking garage. It is made of pieces of 4 x 4 meters.
    public static partial class StoreSceneBuilder
    {
        const float Low = -5, Roof = -0.3f, Piece = 4, Squeeze = 0.94f; // the pieces are 5 m high, the basement only 4.7
        const float DoorScale = 0.825f; // the door frame is a little wider than one piece
        const int Columns = 5, Rows = 4, DividerColumn = 2, InnerDoorRow = 2, GateColumn = 3;

        static readonly Dictionary<Material, List<CombineInstance>> bunker = new();

        static bool HasBunker => AssetDatabase.LoadAssetAtPath<GameObject>(Free + "Bunker/WallBand_Straight.fbx") != null;
        static Vector3 Tile(int column, int row) => new(-67.2f + column * Piece, Low, -32.2f + row * Piece);

        // The concrete around it. This also makes room: two cars have to go.
        static void BunkerShell()
        {
            if (!HasBunker) return;
            plan.Boxes.RemoveAll(b => b.kind == "car" && b.max.y < -1 && b.Center.x < -48 && b.Center.z < -17);
            void Wall(float x1, float z1, float x2, float z2, float low = Low, string use = "solid") => plan.Boxes.Add(new MallPlan.Box
                { kind = "wall", material = "concrete", color = "#ffffff", use = use, min = new(x1, low, z1), max = new(x2, Roof, z2) });
            float gate = Tile(GateColumn, 0).x;
            Wall(-70, -17.95f, gate - 1.75f, -17.6f);
            Wall(gate + 1.75f, -17.95f, -48.6f, -17.6f);
            Wall(gate - 1.75f, -17.95f, gate + 1.75f, -17.6f, Low + 3.4f);
            Wall(-49, -35, -48.6f, -17.95f);
            // You can't walk through the steel walls on the inside.
            Wall(-70, -35, -69.2f, -17.95f, Low, "hidden");
            Wall(-69.2f, -35, -49, -34.2f, Low, "hidden");
            float x = Tile(DividerColumn, 0).x - Piece / 2, door = Tile(0, InnerDoorRow).z;
            Wall(x - 0.12f, -34.2f, x + 0.12f, door - 1.75f, Low, "hidden");
            Wall(x - 0.12f, door + 1.75f, x + 0.12f, -17.95f, Low, "hidden");
            plan.areas.Add(new() { kind = "bunker", name = "Bunker 13", floor = -1, minX = -69.2f, maxX = -49, minZ = -34.2f, maxZ = -18 });
            plan.signs.Add(new() { text = "BUNKER 13", color = "#ffb347", axis = "z", facing = 1, x = gate, y = Low + 3.95f, z = -17.58f, width = 7, height = 0.55f });
        }

        static void BuildBunkerRooms()
        {
            if (!HasBunker) return;
            bunker.Clear();
            for (int column = 0; column < Columns; column++)
                for (int row = 0; row < Rows; row++) BunkerTile(column, row);
            Gate(new(Tile(GateColumn, 0).x, Low, -18.08f), 0);
            Gate(new(Tile(DividerColumn, 0).x - Piece / 2, Low, Tile(0, InnerDoorRow).z), 90);
            WeldBunker();
        }

        static void BunkerTile(int column, int row)
        {
            Vector3 middle = Tile(column, row);
            bool isMain = column >= DividerColumn;
            Add(!isMain ? "Platform_DarkPlates" : column == GateColumn ? "Platform_CenterPlate" : "Platform_Metal2", middle + Vector3.up * 0.02f, Quaternion.identity, Vector3.one);
            Add("Platform_DarkPlates", new(middle.x, Roof - 0.02f, middle.z), Quaternion.Euler(180, 0, 0), Vector3.one);

            bool atDoor = row == InnerDoorRow;
            if (column == 0 || column == DividerColumn && !atDoor) SteelWall(middle, 180, column + row);
            if (column == Columns - 1 || column == DividerColumn - 1 && !atDoor) SteelWall(middle, 0, column + row);
            if (row == 0) SteelWall(middle, 90, column);
            if (row == Rows - 1 && column != GateColumn) SteelWall(middle, 270, column);

            if ((column + row) % 2 != 0) return;
            Add("Prop_Light_Wide", new(middle.x, Roof - 0.06f, middle.z), Quaternion.identity, Vector3.one);
            // The scene gets its light from the lamps in the plan. This one is never drawn.
            plan.Boxes.Add(new() { kind = "decor", material = "light", use = "decor", color = isMain ? "#cfe4ff" : "#ffb070",
                min = new(middle.x - 1.2f, Roof - 0.2f, middle.z - 0.2f), max = new(middle.x + 1.2f, Roof - 0.1f, middle.z + 0.2f) });
        }

        // The wall stands on the +X side of its piece. "turn" brings it to the other sides.
        static void SteelWall(Vector3 middle, float turn, int number)
        {
            var way = Quaternion.Euler(0, turn, 0);
            var size = new Vector3(1, Squeeze, 1);
            Add(number % 3 == 0 ? "WallAstra_Straight_Flat" : "WallBand_Straight", middle, way, size);
            Add(number % 3 == 1 ? "TopAstra_Straight" : "TopCables_Straight", middle, way, size);
        }

        static void Gate(Vector3 place, float turn)
        {
            Add("Door_Frame_Square", place, Quaternion.Euler(0, turn, 0), new(DoorScale, DoorScale, DoorScale));
            var door = new GameObject("Steel Door").AddComponent<SlidingDoor>();
            door.transform.SetParent(store);
            door.transform.SetPositionAndRotation(place, Quaternion.Euler(0, turn, 0));
            Transform Leaf(string name, float side)
            {
                var leaf = new GameObject(name).transform;
                leaf.SetParent(door.transform, false);
                var model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Free + "Bunker/Door_DarkMetal.fbx"), leaf);
                model.transform.localScale *= DoorScale * 0.98f;
                model.transform.localRotation = Quaternion.Euler(0, side, 0) * model.transform.localRotation;
                foreach (var r in model.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => materials.ForBunker(m.name)).ToArray();
                return leaf;
            }
            Set(door, "left", Leaf("Left", 180));
            Set(door, "right", Leaf("Right", 0));
            var sound = door.gameObject.AddComponent<AudioSource>();
            bool isReal = Real("steel_door", null) != null;
            sound.clip = Real("steel_door", File("Workshop/metal_open_01.ogg"));
            (sound.playOnAwake, sound.spatialBlend, sound.maxDistance, sound.pitch) = (false, 1, 20, isReal ? 1 : 0.7f);
            Set(door, "sound", sound);
        }

        // The doors are made before the player, so they learn later whom to wait for.
        static void TellDoors(Transform player)
        {
            foreach (var door in Object.FindObjectsByType<SlidingDoor>(FindObjectsInactive.Include)) Set(door, "player", player);
        }

        static void Add(string piece, Vector3 place, Quaternion turn, Vector3 size)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>($"{Free}Bunker/{piece}.fbx");
            foreach (var filter in source.GetComponentsInChildren<MeshFilter>())
            {
                var looks = filter.GetComponent<MeshRenderer>().sharedMaterials;
                for (int part = 0; part < looks.Length; part++)
                {
                    var material = materials.ForBunker(looks[part].name);
                    if (material == null) continue;
                    if (!bunker.TryGetValue(material, out var list)) bunker[material] = list = new();
                    list.Add(new() { mesh = filter.sharedMesh, subMeshIndex = part, transform = Matrix4x4.TRS(place, turn, size) * filter.transform.localToWorldMatrix });
                }
            }
        }

        // All pieces with the same material become one mesh. That is much cheaper to draw.
        static void WeldBunker()
        {
            foreach (var (material, pieces) in bunker)
            {
                var mesh = new Mesh { name = "Bunker " + material.name, indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(pieces.ToArray());
                AssetDatabase.AddObjectToAsset(mesh, MallMeshPath);
                var thing = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer)) { isStatic = true };
                thing.transform.SetParent(store);
                thing.GetComponent<MeshFilter>().sharedMesh = mesh;
                thing.GetComponent<MeshRenderer>().sharedMaterial = material;
                thing.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }
    }
}
