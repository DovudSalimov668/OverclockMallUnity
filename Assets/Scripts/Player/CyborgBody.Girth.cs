using System;
using UnityEngine;

namespace OverclockMall
{
    // How thick every part of the body is. Heights are meters on the usual standing body; it looks along -z.
    public partial class CyborgBody
    {
        const float SpineDepth = 0.02f; // the middle of the trunk, seen from the side

        // Read once before the forming: asking the saved values for every point would take most of the time.
        static readonly float[] chosen = new float[Enum.GetValues(typeof(BodySize)).Length];
        static float Chosen(BodySize what) => chosen[(int)what];
        static void ReadChosen()
        {
            for (int i = 0; i < chosen.Length; i++) chosen[i] = CharacterLook.SizeOf((BodySize)i);
        }

        /// <summary>Above 0: more fat than usual, up to 0.42.</summary>
        static float MoreFat => Chosen(BodySize.Fat) - CharacterLook.UsualFat;
        static float MoreMuscle => Chosen(BodySize.Muscle) - 1;

        /// <summary>1 = as thick as in the model.</summary>
        static float LimbGirth(string bone)
        {
            float Of(BodySize size, float fat, float muscle) => Mathf.Max(0.55f, Chosen(size) * (1 + MoreFat * fat + MoreMuscle * muscle));
            if (bone.StartsWith("thigh")) return Of(BodySize.Thighs, 0.95f, 0.3f);
            if (bone.StartsWith("calf")) return Of(BodySize.Calves, 0.55f, 0.3f);
            if (bone.StartsWith("upperarm")) return Of(BodySize.UpperArms, 0.95f, 0.55f);
            if (bone.StartsWith("lowerarm")) return Of(BodySize.Forearms, 0.55f, 0.35f);
            return bone == "neck_01" ? Of(BodySize.Neck, 0.6f, 0.3f) : 1;
        }

        static bool IsTrunk(string bone) => bone == "pelvis" || bone.StartsWith("spine") || bone.StartsWith("clavicle");

        // 1 at this height, and softly less above and below.
        static float Near(float y, float height, float reach) => Mathf.Exp(-(y - height) * (y - height) / (reach * reach));

        /// <summary>The trunk has no parts with a border. Everything swells softly around its own height.</summary>
        static Vector3 SwellTrunk(Vector3 p, float height)
        {
            float More(BodySize size) => Chosen(size) - 1;
            float fat = MoreFat, y = height;
            var out_ = new Vector3(p.x, 0, p.z - SpineDepth);
            float far = out_.magnitude;
            if (far < 1e-4f) return p;
            float wide = 1 + More(BodySize.Waist) * 0.6f * Near(y, 1.13f, 0.1f) + More(BodySize.Hips) * 0.55f * Near(y, 0.96f, 0.1f)
                + More(BodySize.Chest) * 0.5f * Near(y, 1.33f, 0.13f) + MoreMuscle * 0.3f * Near(y, 1.36f, 0.13f)
                + fat * (0.85f * Near(y, 1.08f, 0.16f) + 0.55f * Near(y, 0.94f, 0.1f) + 0.45f * Near(y, 1.32f, 0.13f));
            var way = out_ / far;
            float front = Mathf.Pow(Mathf.Max(0, -way.z), 1.5f), behind = Mathf.Pow(Mathf.Max(0, way.z), 1.5f);
            float push = front * ((More(BodySize.Belly) * 0.15f + fat * 0.38f) * Near(y, 1.06f, 0.11f) + fat * 0.08f * Near(y, 1.3f, 0.09f))
                + behind * (More(BodySize.Bottom) * 0.13f + fat * 0.12f) * Near(y, 0.93f, 0.085f);
            float now = Mathf.Max(0.04f, far * Mathf.Max(0.6f, wide) + push);
            return new Vector3(way.x * now, p.y, way.z * now + SpineDepth);
        }

        /// <summary>Cheeks and chin.</summary>
        static Vector3 SwellHead(Vector3 p, float height)
        {
            float round = MoreFat * Near(height, 1.625f, 0.045f);
            return new Vector3(p.x * (1 + round * 0.55f), p.y - round * 0.02f, p.z + (p.z < 0 ? -round * 0.02f : 0));
        }
    }
}
