using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Your own character for the view from behind. Without the files you only see the weapon.
    public static partial class StoreSceneBuilder
    {
        static readonly string[] CyborgMoves =
        {
            "Idle_Loop", "Walk_Loop", "Jog_Fwd_Loop", "Sprint_Loop", "Jump_Loop", "Death01",
            "Pistol_Idle_Loop", "Pistol_Shoot", "Sword_Idle", "Sword_Attack", "Punch_Cross",
            "Jump_Start", "Jump_Land", "Roll", "Hit_Chest", "Hit_Head", "PickUp_Table", "Pistol_Reload", "Spell_Simple_Shoot", "Interact", "Punch_Jab", "Melee_Hook", "Melee_Hook_Rec",
            "Sword_Regular_A", "Sword_Regular_A_Rec", "Sword_Regular_B", "Sword_Regular_B_Rec", "Sword_Regular_C",
            "Crouch_Idle_Loop", "Crouch_Fwd_Loop", "Swim_Fwd_Loop", "Sitting_Idle_Loop", "Driving_Loop", "Fixing_Kneeling", "Dance_Loop"
        };

        static GameObject BuildCyborg(Transform player)
        {
            T Load<T>(string file) where T : Object => AssetDatabase.LoadAssetAtPath<T>(CyborgImporter.Folder + file);
            var file = Load<GameObject>("Body.fbx");
            if (file == null) return null;
            var body = new GameObject("Character");
            body.transform.SetParent(player, false);
            var model = Object.Instantiate(file, body.transform);
            model.name = "Cyborg";
            model.transform.localRotation = Quaternion.identity;

            var skins = model.GetComponentsInChildren<SkinnedMeshRenderer>();
            var hair = materials.ForCyborg("Hair", 0.35f, "#4a372c");
            foreach (var part in skins)
                part.sharedMaterial = part.name == "Eyes" ? materials.ForCyborg("Eye", 0.85f) : part.name == "Eyebrows" ? hair : materials.ForCyborg("Skin", 0.38f);
            var skin = skins.First(s => s.name.StartsWith("SuperHero"));
            GameObject Grow(string file)
            {
                if (Load<GameObject>(file) is not { } style) return null;
                // The hair looks forward, the body backward.
                var worn = Object.Instantiate(style, model.transform);
                worn.name = System.IO.Path.GetFileNameWithoutExtension(file);
                worn.transform.localRotation = Quaternion.Euler(0, 180, 0) * worn.transform.localRotation;
                worn.GetComponentInChildren<Renderer>().sharedMaterial = hair;
                worn.transform.SetParent(skin.bones.First(b => b.name == "Head"), true);
                worn.SetActive(file == "Hair.fbx");
                return worn;
            }

            var moves = model.TryGetComponent<Animation>(out var old) ? old : model.AddComponent<Animation>();
            moves.playAutomatically = false;
            var clips = new[] { "Moves.fbx", "Moves2.fbx" }.SelectMany(f => AssetDatabase.LoadAllAssetsAtPath(CyborgImporter.Folder + f)).OfType<AnimationClip>().ToList();
            foreach (string name in CyborgMoves) moves.AddClip(clips.First(c => c.name == name), name);

            var cyborg = model.AddComponent<CyborgBody>();
            var hairs = new[] { "Hair.fbx", "HairBuzzed.fbx", "HairLong.fbx", "HairBuns.fbx" }.Select(Grow).Where(h => h != null).ToArray();
            // These two were made for a smaller head. They get larger, and short hair below, so no skin shows through.
            foreach (var style in hairs.Skip(2))
            {
                var middle = model.transform.position + Vector3.up * 1.7f;
                style.transform.position = middle + (style.transform.position - middle) * CyborgBody.HairGrowth + Vector3.up * CyborgBody.HairLift;
                style.transform.localScale *= CyborgBody.HairGrowth;
                var under = Grow("HairBuzzed.fbx");
                under.transform.SetParent(style.transform, true);
                under.SetActive(true);
            }
            Set(cyborg, "hairs", hairs);
            Set(cyborg, "beard", Grow("HairBeard.fbx"));
            Set(cyborg, "lightSkin", Load<Texture2D>("Skin_Color.png"));
            Set(cyborg, "darkSkin", Load<Texture2D>("SkinDark_Color.png"));
            foreach (var (field, end) in new[] { ("clothColors", "Color.jpg"), ("clothBumps", "Normal.jpg"), ("clothMasks", "Mask.png") })
                Set(cyborg, field, System.Enum.GetNames(typeof(Cloth)).Select(c => (Object)AssetDatabase.LoadAssetAtPath<Texture2D>($"{StoreMaterials.Textures}/{c}_{end}")).ToArray());
            Set(cyborg, "skin", skin);
            Set(cyborg, "eyebrows", skins.First(s => s.name == "Eyebrows"));
            Set(cyborg, "jacket", materials.ForCyborg("Jacket", "Fabric", 0.12f, "#4a2f2a", 0.35f));
            Set(cyborg, "trousers", materials.ForCyborg("Trousers", "Fabric", 0.09f, "#3d4a5c", 0.15f));
            Set(cyborg, "boots", materials.ForCyborg("Boots", "Rubber", 0.2f, "#1b1a1c", 0.4f));
            Set(cyborg, "plate", materials.ForCyborg("Plate", "Steel", 0.3f, "#b8c0c9", 0.6f, 0.9f));
            Set(cyborg, "machine", materials.Part);
            // A small lamp behind you, or a dark jacket disappears in a dark mall.
            var lamp = new GameObject("Back Light").AddComponent<Light>();
            lamp.transform.SetParent(body.transform, false);
            lamp.transform.localPosition = new Vector3(-0.7f, 2, 1.1f);
            (lamp.type, lamp.range, lamp.intensity, lamp.color) = (LightType.Point, 2.4f, 2.2f, new Color(0.85f, 0.93f, 1));
            body.transform.localRotation = Quaternion.Euler(0, 180, 0);
            return body;
        }
    }
}
