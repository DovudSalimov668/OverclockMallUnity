using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace OverclockMall.EditorTools
{
    // Boards with real weapons on the walls of the shops.
    public static partial class StoreSceneBuilder
    {
        const int RacksPerFloor = 5, ShopStoreys = 4; // above them there are worlds without walls
        const float RacksApart = 22, RackWidth = 1.3f, RackHeight = 0.95f, RackMiddle = 1.5f;

        // What hangs together, from top to bottom, and in which shops: the ids of fusionTables.json.
        static readonly (string zones, string[] ids)[] rackSets =
        {
            ("repair", new[] { "sledgehammer", "pipe_wrench", "small_hammer" }), ("solar,appliances", new[] { "wood_axe", "crowbar", "hatchet" }),
            ("arcade,pc", new[] { "katana", "saber", "dagger" }), ("audio,mobile", new[] { "bat", "estoc", "machete" }),
            ("drones", new[] { "war_hammer", "war_mace", "hatchet" }), ("supermarket,foodcourt,grill,kazan,tandoor,noodles,chaikhana", new[] { "machete", "pan", "fish_knife" })
        };

        /// <summary>Works in the open scene, like BuildChests. Returns how many.</summary>
        public static int BuildWeaponRacks()
        {
            if (GameObject.Find("Weapon Racks") is { } before) Object.DestroyImmediate(before);
            Physics.SyncTransforms();
            var data = Object.FindAnyObjectByType<GameData>();
            var parts = Object.FindAnyObjectByType<PartSpawner>();
            var player = Object.FindAnyObjectByType<PlayerMovement>().transform;
            var wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mall/Wood FFC38D.mat");
            var metal = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Dark.mat");
            var folder = new GameObject("Weapon Racks").transform;
            var places = RackPlaces();
            var seen = Object.FindObjectsByType<MeshRenderer>().Where(r => r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh != null).ToArray();
            foreach (var (wall, turn, ids) in places)
            {
                var place = wall + Quaternion.Euler(0, turn, 0) * Vector3.forward * InFrontOf(seen, wall, turn);
                var rack = new GameObject("Weapon Rack").AddComponent<WeaponRack>();
                rack.transform.SetParent(folder);
                rack.transform.SetPositionAndRotation(place, Quaternion.Euler(0, turn, 0));
                Moving("Board", rack.transform, wood, Vector3.forward * 0.015f, new(RackWidth, RackHeight, 0.03f), false);
                foreach (int side in new[] { -1, 1 }) // a metal edge above and below
                    Moving("Edge", rack.transform, metal, new(0, side * RackHeight / 2, 0.02f), new(RackWidth + 0.03f, 0.03f, 0.045f), false);
                var shown = new List<Object>();
                for (int i = 0; i < ids.Length; i++)
                {
                    string shape = ids[i] == "saber" ? "cavalry_saber" : ids[i];
                    var mesh = RealWeapons.Mesh(shape);
                    var box = mesh.bounds;
                    float y = (1 - i) * RackHeight / 3;
                    var weapon = new GameObject(shape, typeof(MeshFilter), typeof(MeshRenderer)).transform;
                    weapon.SetParent(rack.transform, false);
                    // Its middle hangs in the middle of the board, just in front of the wood.
                    weapon.localPosition = new(-box.center.x, y - box.center.y, 0.045f - box.min.z);
                    weapon.GetComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = weapon.GetComponent<MeshRenderer>();
                    (renderer.sharedMaterial, renderer.shadowCastingMode) = (RealWeapons.Material(shape), ShadowCastingMode.Off);
                    foreach (float x in new[] { -0.25f, 0.25f }) // two pegs under it
                        Moving("Peg", rack.transform, metal, new(x * box.size.x, y - box.size.y * 0.3f, 0.06f), new(0.014f, 0.014f, 0.07f), false);
                    shown.Add(weapon.gameObject);
                }
                Set(rack, "shown", shown.ToArray());
                Set(rack, "data", data);
                Set(rack, "parts", parts);
                Set(rack, "player", player);
                Set(rack, "sound", Real("clang", null));
                SetVector(rack, "size", turn % 180 == 0 ? new(RackWidth, 1, 0.2f) : new(0.2f, 1, RackWidth));
                var saved = new SerializedObject(rack);
                var list = saved.FindProperty("ids");
                list.arraySize = ids.Length;
                for (int i = 0; i < ids.Length; i++) list.GetArrayElementAtIndex(i).stringValue = ids[i];
                saved.ApplyModifiedPropertiesWithoutUndo();
                foreach (var part in rack.GetComponentsInChildren<Transform>()) part.gameObject.layer = LayerMask.NameToLayer(NearLayer);
            }
            return places.Count;
        }

        static List<(Vector3 place, float turn, string[] ids)> RackPlaces()
        {
            var random = new System.Random(41);
            var found = new List<(Vector3 place, float turn, string[] ids)>();
            var spots = Object.FindObjectsByType<Transform>().Where(t => t.parent != null && t.parent.name == "Loot Spots")
                .OrderBy(t => t.position.x).ThenBy(t => t.position.y).ThenBy(t => t.position.z).OrderBy(_ => random.Next()).ToList();
            foreach (var floor in spots.GroupBy(t => Mathf.FloorToInt((t.position.y + 0.1f) / 5)))
            {
                if (floor.Key >= ShopStoreys) continue;
                int here = 0;
                var used = new HashSet<string[]>(); // first every kind once
                for (int round = 0; round < 2; round++)
                    foreach (var spot in floor)
                    {
                        if (here == RacksPerFloor) break;
                        var ids = rackSets.FirstOrDefault(s => s.zones.Split(',').Contains(spot.name)).ids;
                        if (ids == null || round == 0 && used.Contains(ids)) continue;
                        var ground = new Vector3(spot.position.x, floor.Key * 5, spot.position.z);
                        if (found.Any(f => Mathf.Abs(f.place.y - RackMiddle - ground.y) < 1 && Vector3.Distance(f.place, ground) < RacksApart)) continue;
                        if (FreeWall(ground) is not { } wall) continue;
                        found.Add((wall.place, wall.turn, ids));
                        used.Add(ids);
                        here++;
                    }
            }
            return found;
        }

        // Some walls look thicker than they are for the physics. How far the wall that you see stands in front of this place.
        static float InFrontOf(MeshRenderer[] seen, Vector3 place, float turn)
        {
            const float away = 0.5f;
            var hits = typeof(HandleUtility).GetMethod("IntersectRayMesh", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            if (hits == null) return 0; // not a public part of Unity, so it may go away
            var way = Quaternion.Euler(0, turn, 0) * Vector3.forward;
            var ray = new Ray(place + way * away, -way);
            float best = away;
            foreach (var thing in seen)
            {
                if (!thing.bounds.IntersectRay(ray, out float near) || near > best) continue;
                var values = new object[] { ray, thing.GetComponent<MeshFilter>().sharedMesh, thing.transform.localToWorldMatrix, null };
                if ((bool)hits.Invoke(null, values)) best = Mathf.Min(best, ((RaycastHit)values[3]).distance);
            }
            return away - best;
        }

        // A wall that is flat behind the whole board, with nothing in front of it.
        static (Vector3 place, float turn)? FreeWall(Vector3 ground)
        {
            for (int ring = 0; ring <= 6; ring++)
                for (int side = 0; side < 8; side++)
                {
                    var from = ground + Quaternion.Euler(0, side * 45, 0) * Vector3.forward * ring + Vector3.up * RackMiddle;
                    if (Physics.CheckSphere(from, 0.2f)) continue;
                    for (int turn = 0; turn < 360; turn += 90)
                    {
                        var way = Quaternion.Euler(0, turn, 0);
                        if (!Physics.Raycast(from, way * Vector3.back, out var wall, 6)) continue;
                        var place = wall.point;
                        if (Mathf.Abs(Mathf.Abs(place.z) - 15) < 0.6f && turn % 180 == 0 && ground.y >= 0) continue; // the front of a shop is glass
                        bool IsWall(float x, float y) => Physics.Raycast(place + way * new Vector3(x, y, 0.5f), way * Vector3.back, out var hit, 0.6f) && Mathf.Abs(hit.distance - 0.5f) < 0.01f;
                        if (!new[] { -0.65f, 0, 0.65f }.All(x => new[] { -0.5f, 0, 0.5f, 1.1f }.All(y => IsWall(x, y)))) continue;
                        if (Physics.CheckBox(place + way * Vector3.forward * 0.6f, new(0.8f, RackMiddle - 0.15f, 0.55f), way)) continue;
                        if (!Physics.Raycast(place + way * Vector3.forward * 0.6f, Vector3.down, out var floor, 2) || Mathf.Abs(floor.point.y - ground.y) > 0.1f) continue;
                        return (place, turn);
                    }
                }
            return null;
        }
    }
}
