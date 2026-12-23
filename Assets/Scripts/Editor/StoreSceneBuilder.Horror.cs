using System.Linq;
using OverclockMall.Backrooms;
using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // The downloaded monsters. Without the files there are none, and the game uses its own shapes.
    public static partial class StoreSceneBuilder
    {
        /// <param name="body">The file with the skin and the bones</param>
        /// <param name="moves">Files with one movement each, for the same bones</param>
        static MonsterModel BuildMonsterModel(Transform parent, string body, string[] moves, Material[] skins, float walkPace, float runPace)
        {
            var file = AssetDatabase.LoadAssetAtPath<GameObject>(HorrorImporter.Folder + body);
            if (file == null) return null;
            var shape = Object.Instantiate(file, parent);
            shape.name = System.IO.Path.GetFileNameWithoutExtension(body);
            // Movements look for the bones by name, and in the body file they have another first name.
            foreach (var bone in shape.GetComponentsInChildren<Transform>())
                if (bone.name.Contains(':') && bone.GetComponent<Renderer>() == null) bone.name = "mixamorig:" + bone.name.Split(':')[1];
            var skin = shape.GetComponentInChildren<SkinnedMeshRenderer>();
            skin.sharedMaterials = skin.sharedMaterials.Select((_, i) => skins[Mathf.Min(i, skins.Length - 1)]).ToArray();
            var player = shape.TryGetComponent<Animation>(out var old) ? old : shape.AddComponent<Animation>();
            foreach (var clip in player.Cast<AnimationState>().Select(s => s.clip).ToArray()) player.RemoveClip(clip);
            player.playAutomatically = false;
            foreach (string move in moves)
            {
                var clip = AssetDatabase.LoadAllAssetsAtPath(HorrorImporter.Folder + move).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__"));
                if (clip != null) player.AddClip(clip, clip.name);
            }
            var model = shape.AddComponent<MonsterModel>();
            Set(model, "skin", skin);
            Set(model, "hips", skin.bones.Where(b => b != null).OrderBy(b => b.GetComponentsInParent<Transform>().Length).First());
            Set(model, "head", skin.bones.FirstOrDefault(b => b != null && b.name.EndsWith("Head")) ?? skin.bones.Where(b => b != null).OrderByDescending(b => b.position.y).First());
            SetNumber(model, "height", skin.bounds.size.y);
            SetNumber(model, "walkPace", walkPace);
            SetNumber(model, "runPace", runPace);
            shape.SetActive(false);
            return model;
        }

        static MonsterModel BuildFlayed(Transform parent) => BuildMonsterModel(parent, "Flayed/Idle.fbx",
            new[] { "Flayed/Idle.fbx", "Flayed/Walk.fbx", "Flayed/Running.fbx" }, new[] { materials.Horror("Flayed/Blood", 0.45f) }, 1.1f, 3.4f);

        static MonsterModel BuildGuest(Transform parent) => BuildMonsterModel(parent, "Zombie/Zombie.fbx",
            new[] { "Idle", "Walk", "Running", "Scream", "Attack" }.Select(m => $"Zombie/{m}.fbx").ToArray(),
            new[] { materials.Horror("Zombie/Outfit", 0.15f), materials.Horror("Zombie/Body", 0.35f), materials.Horror("Zombie/Body", 0.35f) }, 0.55f, 2.8f);
    }
}
