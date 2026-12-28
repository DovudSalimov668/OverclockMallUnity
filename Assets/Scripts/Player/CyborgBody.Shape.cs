using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OverclockMall
{
    // Man or woman. Both have the same bones, only at other places. So the bones move there, the skin is
    // exchanged, and the clothes and machine parts are cut out again. All movements stay the same.
    public partial class CyborgBody
    {
        /// <summary>Long hair and buns were made for the woman. On the usual, larger head they are so much bigger and higher.</summary>
        public const float HairGrowth = 1.07f, HairLift = 0.008f;

        readonly List<SkinnedMeshRenderer> worn = new(); // the clothes and the skin that BuildBody made
        readonly Dictionary<Transform, (Vector3 place, Quaternion turn)> usualBones = new();
        (Mesh skin, Mesh eyes, Mesh eyebrows, Transform[] skinBones, Transform[] eyeBones, Transform[] browBones) usual;
        readonly List<(MeshFilter hair, Mesh mesh, Vector3 size)> shortHairs = new();
        SkinnedMeshRenderer eyes;
        Texture usualBumps;
        Transform[] jacketBones;
        Dictionary<string, Vector3> toUsual; // how far each bone is away from its usual place
        BodyShape shape; // null = the usual one
        bool isWoman;

        /// <summary>From the place of a point on this body to the same point on the usual one. All cuts are measured there.</summary>
        Vector3 Usual(Vector3 point, string bone) => toUsual != null && toUsual.TryGetValue(bone, out var way) ? point + way : point;

        // Before the first movement.
        void RememberShape()
        {
            eyes = GetComponentsInChildren<SkinnedMeshRenderer>(true).First(s => s.name == "Eyes");
            usual = (skin.sharedMesh, eyes.sharedMesh, eyebrows.sharedMesh, skin.bones, eyes.bones, eyebrows.bones);
            usualBumps = skin.sharedMaterial.GetTexture("_BumpMap");
            foreach (var hair in GetComponentsInChildren<MeshFilter>(true))
                if (hair.name.StartsWith("HairBuzzed")) shortHairs.Add((hair, hair.sharedMesh, hair.transform.localScale));
            foreach (var bone in skin.bones[0].parent.GetComponentsInChildren<Transform>(true)) usualBones[bone] = (bone.localPosition, bone.localRotation);
        }

        /// <summary>Puts the bones and the skin of the chosen shape in place. Then the clothes have to be cut again.</summary>
        void TakeShape()
        {
            isWoman = CharacterLook.IsWoman;
            var stored = isWoman ? Resources.Load<GameObject>(BodyShape.Woman) : null;
            shape = stored != null ? stored.GetComponent<BodyShape>() : null;

            foreach (var (bone, _) in sizes) bone.localScale = Vector3.one;
            foreach (var (bone, (place, turn)) in usualBones)
            {
                if (bone == null) continue;
                bone.SetLocalPositionAndRotation(place, turn);
            }
            if (jacketBones != null) foreach (var bone in jacketBones) bone.localRotation = Quaternion.identity;
            foreach (var hair in hairs.Skip(2)) if (toUsual != null) hair.transform.localScale *= HairGrowth;
            foreach (var (hair, mesh, size) in shortHairs) (hair.sharedMesh, hair.transform.localScale) = (mesh, size);
            toUsual = null;
            if (shape == null)
            {
                Give(skin, usual.skin, usual.skinBones);
                Give(eyes, usual.eyes, usual.eyeBones);
                Give(eyebrows, usual.eyebrows, usual.browBones);
                return;
            }
            Vector3 Place(Transform bone) => transform.InverseTransformPoint(bone.position);
            var before = usual.skinBones.ToDictionary(b => b.name, Place);
            var hairPlaces = Hairs.Select(h => (h, place: Place(h), h.rotation)).ToArray();
            var mine = usual.skinBones.ToDictionary(b => b.name);
            foreach (var bone in shape.skin.bones) mine[bone.name].SetLocalPositionAndRotation(bone.localPosition, bone.localRotation);
            toUsual = before.ToDictionary(b => b.Key, b => b.Value - Place(mine[b.Key]));
            toUsual["Head"] = shape.toUsualHead;
            foreach (var (hair, place, turn) in hairPlaces) hair.SetPositionAndRotation(transform.TransformPoint(place - shape.toUsualHead), turn);

            foreach (var hair in hairs.Skip(2))
            {
                var middle = Vector3.up * 1.7f; // see StoreSceneBuilder.Cyborg
                var place = hairPlaces.First(h => h.h == hair.transform).place;
                hair.transform.position = transform.TransformPoint(middle + (place - middle - Vector3.up * HairLift) / HairGrowth);
                hair.transform.localScale /= HairGrowth;
            }
            foreach (var (hair, _, _) in shortHairs)
            {
                if (shape.shortHair == null) break;
                // The same place as in the file of this shape, whatever the hair hangs on.
                var place = transform.localToWorldMatrix * shape.transform.worldToLocalMatrix * shape.shortHair.transform.localToWorldMatrix;
                hair.sharedMesh = shape.shortHair.sharedMesh;
                hair.transform.SetPositionAndRotation(place.GetColumn(3), place.rotation);
                Vector3 now = hair.transform.parent.lossyScale, wanted = place.lossyScale;
                hair.transform.localScale = new(wanted.x / now.x, wanted.y / now.y, wanted.z / now.z);
            }

            Transform[] Mine(SkinnedMeshRenderer s) => System.Array.ConvertAll(s.bones, b => mine[b.name]);
            Give(skin, shape.skin.sharedMesh, Mine(shape.skin));
            Give(eyes, shape.eyes.sharedMesh, Mine(shape.eyes));
            Give(eyebrows, shape.eyebrows.sharedMesh, Mine(shape.eyebrows));

            static void Give(SkinnedMeshRenderer on, Mesh mesh, Transform[] bones) => (on.sharedMesh, on.bones) = (mesh, bones);
        }

        IEnumerable<Transform> Hairs => hairs.Append(beard).Where(h => h != null).Select(h => h.transform);

        // After you chose the other shape: the old clothes go away and new ones are cut.
        void ChangeShape()
        {
            foreach (var (part, (_, arms)) in pieces)
                if (arms != null) Forget(arms);
            pieces.Clear();
            foreach (var piece in worn)
            {
                Forget(piece.sharedMesh);
                DestroyImmediate(piece.gameObject);
            }
            worn.Clear();
            (machinePiece, machineMesh) = (null, null);
            TakeShape();
            RememberRest();
            BuildBody();

            void Forget(Mesh mesh)
            {
                meshes.Remove(mesh);
                Destroy(mesh);
            }
        }
    }
}
