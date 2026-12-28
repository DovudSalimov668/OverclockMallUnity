using System.Linq;
using UnityEngine;

namespace OverclockMall
{
    // Which points of the body hang on the soft places, and how much. See BouncyBone.
    public partial class CyborgBody
    {
        // Heights and places on the usual standing body; it looks along -z, its left is +x.
        static readonly (string bone, Vector3 middle, float reach, float share)[] SoftPlaces =
        {
            ("spine_01", new(0, 1.05f, -0.11f), 0.2f, 0.95f),
            ("spine_03", new(0.085f, 1.32f, -0.11f), 0.12f, 0.75f), ("spine_03", new(-0.085f, 1.32f, -0.11f), 0.12f, 0.75f),
            ("pelvis", new(0.09f, 0.93f, 0.13f), 0.15f, 0.85f), ("pelvis", new(-0.09f, 0.93f, 0.13f), 0.15f, 0.85f),
            ("thigh_l", new(0.13f, 0.78f, 0.03f), 0.17f, 0.6f), ("thigh_r", new(-0.13f, 0.78f, 0.03f), 0.17f, 0.6f),
            ("upperarm_l", new(0.32f, 1.42f, 0.07f), 0.11f, 0.6f)
        };

        BouncyBone[] fat;

        static float Softness => Mathf.InverseLerp(0.05f, 0.6f, Chosen(BodySize.Fat));

        // After the joints have moved and before the cutter takes the list of bones.
        Transform[] PlaceFat(System.Func<Vector3, BoneWeight, Vector3> reshape)
        {
            // The name starts like that of the parent, so the arm in first person keeps these points.
            fat ??= SoftPlaces.Select(s =>
            {
                var bone = new GameObject(s.bone + " fat").transform;
                bone.SetParent(skin.bones.First(b => b.name == s.bone), false);
                return bone.gameObject.AddComponent<BouncyBone>();
            }).ToArray();
            var names = skin.bones.Select(b => b.name).ToList();
            for (int i = 0; i < SoftPlaces.Length; i++)
            {
                var (bone, middle, _, _) = SoftPlaces[i];
                var place = reshape(middle - Usual(Vector3.zero, bone), new BoneWeight { boneIndex0 = names.IndexOf(bone), weight0 = 1 });
                fat[i].transform.SetPositionAndRotation(transform.TransformPoint(place), fat[i].transform.parent.rotation);
                fat[i].Rest();
                fat[i].Soften(Softness);
            }
            return fat.Select(f => f.transform).ToArray();
        }

        /// <param name="p">Where the point was before the body got its own form</param>
        BoneWeight HangOnFat(Vector3 p, string bone, BoneWeight old, int firstFatBone)
        {
            p = Usual(p, bone);
            (int first, float most, int second, float less) = (-1, 0, -1, 0);
            for (int i = 0; i < SoftPlaces.Length; i++)
            {
                var (on, middle, reach, much) = SoftPlaces[i];
                if (bone is "Head" or "neck_01" || bone.StartsWith("calf") || bone.StartsWith("foot") || bone.StartsWith("lowerarm") || bone.StartsWith("hand")) break;
                float share = much * Mathf.SmoothStep(0, 1, 1.25f * (1 - (p - middle).magnitude / reach));
                if (on.StartsWith("thigh")) share *= Mathf.InverseLerp(0, 0.05f, p.x * Mathf.Sign(middle.x)); // not the other leg
                if (share > most) (first, most, second, less) = (i, share, first, most);
                else if (share > less) (second, less) = (i, share);
            }
            if (first < 0) return old;
            float sum = Mathf.Min(0.95f, most + less);
            (most, less) = (most / (most + less) * sum, less / (most + less) * sum);
            return Strongest(old, 1 - sum, (firstFatBone + first, most), (firstFatBone + Mathf.Max(0, second), less));
        }

        // Unity takes four bones for each point. If there are more, the weakest ones go.
        static BoneWeight Strongest(BoneWeight old, float part, params (int bone, float weight)[] more)
        {
            (int bone, float weight)[] mine = { (bone: old.boneIndex0, weight: old.weight0 * part), (bone: old.boneIndex1, weight: old.weight1 * part), (bone: old.boneIndex2, weight: old.weight2 * part), (bone: old.boneIndex3, weight: old.weight3 * part) };
            var four = mine.Concat(more).OrderByDescending(w => w.weight).Take(4).ToArray();
            float all = four.Sum(w => w.weight);
            return new()
            {
                boneIndex0 = four[0].bone, weight0 = four[0].weight / all, boneIndex1 = four[1].bone, weight1 = four[1].weight / all,
                boneIndex2 = four[2].bone, weight2 = four[2].weight / all, boneIndex3 = four[3].bone, weight3 = four[3].weight / all
            };
        }
    }
}
