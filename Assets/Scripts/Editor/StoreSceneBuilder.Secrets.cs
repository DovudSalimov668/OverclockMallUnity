using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall.EditorTools
{
    // What you open by holding E: the sealed boxes in the shops, and the server room.
    public static partial class StoreSceneBuilder
    {
        static void BuildSecrets(GameData data, PlayerMovement player, PartSpawner parts, RobotSpawner robots, Hud hud)
        {
            var folder = new GameObject("Sealed Boxes").transform;
            int near = LayerMask.NameToLayer(NearLayer);
            foreach (var spot in plan.sealedBoxes)
            {
                Vector3 min = new(spot.box[0], spot.box[1], spot.box[2]), max = new(spot.box[3], spot.box[4], spot.box[5]), size = max - min;
                var box = new GameObject("Sealed Box").AddComponent<SealedBox>();
                box.transform.SetParent(folder);
                box.transform.position = (min + max) / 2;
                Moving("Carton", box.transform, materials.Cardboard, Vector3.zero, size, true);
                Moving("Inside", box.transform, materials.Dark, Vector3.up * (size.y / 2 + 0.003f), new(size.x - 0.06f, 0.004f, size.z - 0.06f), false);
                foreach (int half in new[] { -1, 1 })
                {
                    // The hinge is at the edge, so the lid turns around it.
                    var hinge = new GameObject(half < 0 ? "Left Lid" : "Right Lid").transform;
                    hinge.SetParent(box.transform, false);
                    hinge.localPosition = new(half * size.x / 2, size.y / 2 + 0.012f, 0);
                    Moving("Lid", hinge, materials.Cardboard, new(-half * size.x / 4, 0, 0), new(size.x / 2 - 0.004f, 0.012f, size.z), false);
                    Moving("Tape", hinge, materials.WoodLight, new(-half * (size.x / 2 - 0.035f), 0.008f, 0), new(0.06f, 0.004f, size.z + 0.004f), false);
                    Set(box, half < 0 ? "left" : "right", hinge);
                }
                Set(box, "data", data);
                Set(box, "parts", parts);
                Set(box, "player", player.transform);
                Set(box, "sound", Real("wood_break", File("Workshop/wood_breaking_01.ogg")));
                SetText(box, "zone", spot.zone);
                SetVector(box, "size", size);
                foreach (var part in box.GetComponentsInChildren<Transform>()) part.gameObject.layer = near;
            }
            BuildSecretDoor(data, parts, robots, hud);
            BuildHands(player, parts, hud);
        }

        static void BuildSecretDoor(GameData data, PartSpawner parts, RobotSpawner robots, Hud hud)
        {
            float[] d = plan.secretDoor;
            Vector3 min = new(d[0], d[1], d[2]), max = new(d[3], d[4], d[5]), size = max - min;
            var door = new GameObject("Secret Door").AddComponent<SecretDoor>();
            door.transform.position = (min + max) / 2;
            var slab = Moving("Slab", door.transform, materials.Metal, Vector3.zero, new(size.x * 0.7f, size.y, size.z), true);
            // The card reader on the wall next to it, on the side of the Janitor.
            Moving("Reader", door.transform, materials.Dark, new(-size.x / 2 - 0.03f, 0.1f, size.z / 2 + 0.3f), new(0.06f, 0.3f, 0.18f), false);
            var lamp = Moving("Lamp", door.transform, materials.RobotAngry, new(-size.x / 2 - 0.065f, 0.19f, size.z / 2 + 0.3f), new(0.02f, 0.05f, 0.05f), false);
            Set(door, "data", data);
            Set(door, "parts", parts);
            Set(door, "robots", robots);
            Set(door, "hud", hud);
            Set(door, "door", slab);
            Set(door, "lamp", lamp.GetComponent<MeshRenderer>());
            Set(door, "green", materials.RobotCalm);
            Set(door, "sound", Real("steel_door", File("Workshop/metal_open_01.ogg")));
            SetVector(door, "size", size);
        }

        static void BuildHands(PlayerMovement player, PartSpawner parts, Hud hud)
        {
            var box = Area(hud.transform, "Hold", "#00000000", new(0, -120), new(900, 60));
            var back = Area(box, "Back", "#0d1220", new(0, -14), new(264, 14));
            var bar = Area(back, "Bar", "#7cc4ff", new(-130, 0), new(260, 10));
            bar.pivot = new Vector2(0, 0.5f);
            foreach (var picture in box.GetComponentsInChildren<Image>()) picture.raycastTarget = false;

            var hands = player.gameObject.AddComponent<PlayerHands>();
            Set(hands, "parts", parts);
            Set(hands, "box", box.gameObject);
            Set(hands, "bar", bar);
            Set(hands, "text", Label(box, "Text", "", 26, "#ffffff", Vector2.one / 2, new(0, 14), new(900, 36)));
        }

        static void SetText(Object target, string field, string value)
        {
            var saved = new UnityEditor.SerializedObject(target);
            saved.FindProperty(field).stringValue = value;
            saved.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetVector(Object target, string field, Vector3 value)
        {
            var saved = new UnityEditor.SerializedObject(target);
            saved.FindProperty(field).vector3Value = value;
            saved.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
