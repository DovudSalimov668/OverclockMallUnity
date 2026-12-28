using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace OverclockMall.EditorTools
{
    // Treasure chests that open. The model is from Poly Haven; its lid is a piece of its own.
    public static partial class StoreSceneBuilder
    {
        const string ChestMeshPath = "Assets/Scenes/ChestMeshes.asset", ChestFile = "PolyHaven/treasure_chest/treasure_chest";
        const int ChestsPerFloor = 2;
        const float ChestsApart = 35;

        /// <summary>Works in the open scene, so it can also add chests to a mall that is already built. Returns how many.</summary>
        public static int BuildChests()
        {
            var data = Object.FindAnyObjectByType<GameData>();
            var parts = Object.FindAnyObjectByType<PartSpawner>();
            var player = Object.FindAnyObjectByType<PlayerMovement>().transform;
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Free + ChestFile + ".fbx");
            if (source == null) return 0;

            // The old ones that were only for looking at.
            foreach (var old in Object.FindObjectsByType<MeshFilter>().Where(f => f.name == "treasure_chest").ToList()) Object.DestroyImmediate(old.gameObject);
            if (GameObject.Find("Chests") is { } before) Object.DestroyImmediate(before);
            Physics.SyncTransforms();

            AssetDatabase.DeleteAsset(ChestMeshPath);
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<MeshFile>(), ChestMeshPath);
            var hinge = source.GetComponentsInChildren<Transform>().First(t => t.name.EndsWith("_lid")).position;
            var bottom = ChestMesh(source, "Chest", Vector3.zero, "_bottom", "_left", "_right");
            var top = ChestMesh(source, "Chest Lid", hinge, "_lid", "_lock");
            var look = materials != null ? materials.ForProp("treasure_chest", "treasure_chest")
                : AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mall/Prop treasure_chest.mat");

            var folder = new GameObject("Chests").transform;
            int count = 0;
            foreach (var (place, turn) in ChestPlaces(player.position))
            {
                var chest = new GameObject("Loot Chest").AddComponent<LootChest>();
                chest.transform.SetParent(folder);
                chest.transform.SetPositionAndRotation(place, Quaternion.Euler(0, turn, 0));
                var box = chest.gameObject.AddComponent<BoxCollider>();
                (box.center, box.size) = (new(0, 0.31f, 0), new(0.96f, 0.62f, 0.52f));
                Piece("Bottom", chest.transform, bottom, Vector3.zero);
                Set(chest, "lid", Piece("Lid", chest.transform, top, hinge));
                Set(chest, "data", data);
                Set(chest, "parts", parts);
                Set(chest, "player", player);
                Set(chest, "sound", Real("heavy_door", null));
                SetVector(chest, "size", Vector3.one);
                foreach (var part in chest.GetComponentsInChildren<Transform>()) part.gameObject.layer = LayerMask.NameToLayer(NearLayer);
                count++;
            }
            AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadMainAssetAtPath(ChestMeshPath));
            return count;

            Transform Piece(string name, Transform parent, Mesh mesh, Vector3 at)
            {
                var piece = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)).transform;
                piece.SetParent(parent, false);
                piece.localPosition = at;
                piece.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = piece.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = look;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                return piece;
            }
        }

        // Several pieces of the model as one mesh. "pivot" becomes its zero point.
        static Mesh ChestMesh(GameObject source, string name, Vector3 pivot, params string[] ends)
        {
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(source.GetComponentsInChildren<MeshFilter>().Where(f => ends.Any(f.name.EndsWith)).Select(f => new CombineInstance
            {
                mesh = f.sharedMesh, transform = Matrix4x4.Translate(-pivot) * f.transform.localToWorldMatrix
            }).ToArray());
            mesh = Lighter(mesh);
            mesh.name = name;
            Simplify(mesh);
            AssetDatabase.AddObjectToAsset(mesh, ChestMeshPath);
            return mesh;
        }

        // With the back to a wall, on free floor, near places where parts lie: there you can surely walk.
        static List<(Vector3 place, float turn)> ChestPlaces(Vector3 start)
        {
            var random = new System.Random(77);
            var found = new List<(Vector3 place, float turn)>();
            var spots = Object.FindObjectsByType<Transform>().Where(t => t.parent != null && t.parent.name == "Loot Spots" && t.name != "serverroom").Select(t => t.position)
                .OrderBy(p => p.x).ThenBy(p => p.y).ThenBy(p => p.z).OrderBy(_ => random.Next()).ToList();
            foreach (var floor in spots.GroupBy(p => Mathf.FloorToInt((p.y + 0.1f) / 5)))
            {
                int here = 0;
                foreach (var spot in floor)
                {
                    if (here == ChestsPerFloor) break;
                    var ground = new Vector3(spot.x, floor.Key * 5, spot.z);
                    if (Vector3.Distance(ground, start) < 12 || found.Any(f => Mathf.Abs(f.place.y - ground.y) < 1 && Vector3.Distance(f.place, ground) < ChestsApart)) continue;
                    if (NearWall(ground) is not { } good) continue;
                    found.Add(good);
                    here++;
                }
            }
            return found;
        }

        static (Vector3 place, float turn)? NearWall(Vector3 ground)
        {
            for (int ring = 1; ring <= 4; ring++)
                for (int side = 0; side < 8; side++)
                {
                    var from = ground + Quaternion.Euler(0, side * 45, 0) * Vector3.forward * ring + Vector3.up * 0.4f;
                    if (Physics.CheckSphere(from, 0.2f)) continue;
                    for (int turn = 0; turn < 360; turn += 90)
                    {
                        var way = Quaternion.Euler(0, turn, 0);
                        if (!Physics.Raycast(from, way * Vector3.back, out var wall, 3) || Mathf.Abs(wall.normal.y) > 0.1f) continue;
                        if (!Physics.Raycast(wall.point + Vector3.up * 1.2f + way * Vector3.forward * 0.3f, way * Vector3.back, 0.5f)) continue; // too low for a wall
                        var place = wall.point + way * Vector3.forward * 0.32f;
                        if (!Physics.Raycast(place, Vector3.down, out var floor, 0.7f) || Mathf.Abs(floor.point.y - ground.y) > 0.1f) continue;
                        place.y = floor.point.y;
                        // Room for the chest with its lid open, and for you in front of it.
                        if (Physics.CheckBox(place + Vector3.up * 0.65f, new(0.52f, 0.58f, 0.27f), way)) continue;
                        if (Physics.CheckBox(place + Vector3.up * 1f + way * Vector3.forward * 1.05f, new(0.75f, 0.9f, 0.7f), way)) continue;
                        return (place, turn);
                    }
                }
            return null;
        }
    }
}
