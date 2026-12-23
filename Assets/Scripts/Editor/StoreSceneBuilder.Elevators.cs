using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall.EditorTools
{
    // The two glass elevators of the mall. Their shafts are already in the plan.
    public static partial class StoreSceneBuilder
    {
        static void BuildElevators(PlayerMovement player, Hud hud)
        {
            foreach (var lift in plan.elevators)
            {
                var elevator = new GameObject("Elevator").AddComponent<Elevator>();
                elevator.transform.SetParent(store);
                var cabin = BuildCabin(elevator.transform, lift);

                float side = lift.doorSide, wall = side > 0 ? lift.maxZ : lift.minZ;
                var doors = new GameObject("Doors").transform;
                doors.SetParent(elevator.transform);
                doors.position = new((lift.doorMinX + lift.doorMaxX) / 2, 0, wall - side * 0.04f);
                float width = (lift.doorMaxX - lift.doorMinX) / 2;
                var leaves = new List<Transform>();
                var displays = new List<Text>();
                var canvas = Canvas("Elevator Signs", RenderMode.WorldSpace).transform;
                canvas.SetParent(elevator.transform);
                canvas.localScale = Vector3.one * 0.01f;
                for (int floor = lift.minFloor; floor <= lift.maxFloor; floor++)
                {
                    float y = floor * plan.floorHeight;
                    foreach (int half in new[] { -1, 1 })
                        leaves.Add(Moving("Door", doors, materials.Metal, new(half * width / 2, y + 1.25f, 0), new(width, 2.5f, 0.05f), true));
                    var text = Label(canvas, $"Floor {floor}", "G", 40, "#7dffb0", Vector2.one / 2, Vector2.zero, new(120, 80));
                    var font = AssetDatabase.LoadAssetAtPath<Font>(MallFont);
                    if (font != null) text.font = font;
                    text.transform.SetPositionAndRotation(new(doors.position.x, y + 2.78f, wall + side * 0.135f), Quaternion.Euler(0, side > 0 ? 180 : 0, 0));
                    displays.Add(text);
                }
                Set(elevator, "player", player);
                Set(elevator, "hud", hud);
                Set(elevator, "cabin", cabin);
                Set(elevator, "doors", leaves.ToArray());
                Set(elevator, "displays", displays.ToArray());
                var numbers = new SerializedObject(elevator);
                numbers.FindProperty("lowestFloor").intValue = lift.minFloor;
                numbers.ApplyModifiedPropertiesWithoutUndo();
                SetTexts(elevator, "names", Enumerable.Range(lift.minFloor, lift.maxFloor - lift.minFloor + 1).Select(FloorName).ToArray());
            }
        }

        static Transform BuildCabin(Transform parent, MallPlan.Lift lift)
        {
            var cabin = new GameObject("Cabin").transform;
            cabin.SetParent(parent);
            cabin.position = lift.Center(0);
            const float half = 1.34f, high = 2.5f;
            Moving("Floor", cabin, materials.Metal, new(0, -0.1f, 0), new(half * 2, 0.2f, half * 2), true);
            Moving("Ceiling", cabin, materials.Dark, new(0, high, 0), new(half * 2, 0.12f, half * 2), true);
            Moving("Lamp", cabin, materials.Lamp, new(0, high - 0.07f, 0), new(1.4f, 0.03f, 1.4f), false);
            foreach (int x in new[] { -1, 1 })
            {
                foreach (int z in new[] { -1, 1 }) Moving("Post", cabin, materials.Metal, new(x * (half - 0.04f), high / 2, z * (half - 0.04f)), new(0.06f, high, 0.06f), false);
                Moving("Rail", cabin, materials.Wood, new(x * (half - 0.09f), 0.95f, 0), new(0.06f, 0.07f, half * 1.8f), false);
            }
            Moving("Rail", cabin, materials.Wood, new(0, 0.95f, -lift.doorSide * (half - 0.09f)), new(half * 1.8f, 0.07f, 0.06f), false);

            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(cabin, false);
            light.transform.localPosition = Vector3.up * 2.1f;
            light.type = LightType.Point;
            light.range = 4.5f;
            light.intensity = 3;
            light.color = PartCatalog.ParseColor("#dfe8ff");
            return cabin;
        }

        // A box that can move, so it stays an object of its own.
        static Transform Moving(string name, Transform parent, Material material, Vector3 place, Vector3 size, bool solid)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = place;
            box.transform.localScale = size;
            var renderer = box.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (!solid) Object.DestroyImmediate(box.GetComponent<BoxCollider>());
            return box.transform;
        }
    }
}
