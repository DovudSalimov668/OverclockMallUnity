using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OverclockMall
{
    // Your own proportions. First the joints move, then every point of the skin follows its bones. The clothes are
    // cut out of that skin afterwards, so they always fit.
    public partial class CyborgBody
    {
        // Each part of an arm or a leg, and the joint at its other end.
        static readonly (string bone, string end)[] Limbs =
        {
            ("upperarm_l", "lowerarm_l"), ("lowerarm_l", "hand_l"), ("upperarm_r", "lowerarm_r"), ("lowerarm_r", "hand_r"),
            ("thigh_l", "calf_l"), ("calf_l", "foot_l"), ("thigh_r", "calf_r"), ("calf_r", "foot_r"), ("neck_01", "Head")
        };
        // These need a new skin. The others only make a bone larger, see ReadSizes.
        static readonly BodySize[] Forming = ((BodySize[])Enum.GetValues(typeof(BodySize)))
            .Except(new[] { BodySize.Height, BodySize.Build, BodySize.Head, BodySize.Hands, BodySize.Feet }).ToArray();

        float[] form; // what this body was made with
        float longerLegs; // in meters

        static float[] WantedForm() => Array.ConvertAll(Forming, CharacterLook.SizeOf);
        bool HasOldForm => !form.SequenceEqual(WantedForm());

        /// <summary>Moves the joints, before the cutter looks at them.</summary>
        /// <returns>For every point and its bones: where it is now</returns>
        Func<Vector3, BoneWeight, Vector3> MoveJoints()
        {
            form = WantedForm();
            ReadChosen();
            var bones = skin.bones;
            Vector3 Place(Transform bone) => transform.InverseTransformPoint(bone.position);
            var before = Array.ConvertAll(bones, Place);
            var number = Enumerable.Range(0, bones.Length).ToDictionary(i => bones[i].name);

            foreach (var (_, end) in Limbs.Where(l => l.end != "Head"))
                bones[number[end]].localPosition *= CharacterLook.SizeOf(end.StartsWith("lowerarm") || end.StartsWith("hand") ? BodySize.Arms : BodySize.Legs);
            // Broad shoulders, or fat at the sides, push the arms outward.
            foreach (string side in new[] { "_l", "_r" })
            {
                var arm = bones[number["upperarm" + side]];
                float outward = (CharacterLook.SizeOf(BodySize.Shoulders) - 1) * 0.15f + MoreFat * 0.09f + MoreMuscle * 0.03f;
                arm.position += transform.TransformVector(Mathf.Sign(Place(arm).x) * outward, 0, 0);
            }
            var after = Array.ConvertAll(bones, Place);
            longerLegs = before[number["foot_l"]].y - after[number["foot_l"]].y;

            var ends = new int[bones.Length]; // the number of the joint at the other end, or -1
            Array.Fill(ends, -1);
            foreach (var (bone, end) in Limbs) ends[number[bone]] = number[end];

            var girth = Array.ConvertAll(bones, b => LimbGirth(b.name));
            var isTrunk = Array.ConvertAll(bones, b => IsTrunk(b.name));
            int headBone = number["Head"];
            float bodyUp = Usual(Vector3.zero, "spine_02").y, headUp = Usual(Vector3.zero, "Head").y; // to the heights of the usual body
            Vector3 Follow(Vector3 p, int bone)
            {
                Vector3 joint = before[bone], moved = after[bone];
                if (isTrunk[bone]) p = SwellTrunk(p, p.y + bodyUp);
                else if (bone == headBone) p = SwellHead(p, p.y + headUp);
                if (ends[bone] < 0) return p - joint + moved;
                // Along the bone it stretches, around the bone it gets thicker.
                Vector3 way = before[ends[bone]] - joint, newWay = after[ends[bone]] - moved;
                float along = Vector3.Dot(p - joint, way) / way.sqrMagnitude;
                return moved + newWay * along + (p - joint - way * along) * girth[bone];
            }
            Vector3 Part(Vector3 p, int bone, float weight) => weight > 0 ? Follow(p, bone) * weight : Vector3.zero;
            return (p, w) => (Part(p, w.boneIndex0, w.weight0) + Part(p, w.boneIndex1, w.weight1) + Part(p, w.boneIndex2, w.weight2) + Part(p, w.boneIndex3, w.weight3))
                / Mathf.Max(1e-4f, w.weight0 + w.weight1 + w.weight2 + w.weight3);
        }
    }
}
