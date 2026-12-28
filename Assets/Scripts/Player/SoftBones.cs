using System.Collections.Generic;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// Bones that hang behind, for hair and the bottom of a jacket. The end of each one is a small weight on a spring.
    /// It runs after everything else has moved the body.
    /// </summary>
    [DefaultExecutionOrder(5000)]
    public class SoftBones : MonoBehaviour
    {
        const float Step = 1 / 120f, TooFar = 0.5f;

        class Soft
        {
            public Transform bone;
            public Vector3 tip, outward; // both as the parent of the bone sees them
            public float stiff, damp, air, limit;
            public Vector3 at, speed, lastGoal;
            public bool isReady;
        }

        readonly List<Soft> all = new();

        /// <summary>Makes a new bone. All places are in the space of "root", in the pose before the first movement.</summary>
        /// <param name="outward">It never swings the other way, so cloth doesn't go through the leg</param>
        /// <param name="limit">In degrees</param>
        public Transform Add(string name, Transform root, Transform parent, Vector3 top, Vector3 tip, Vector3 outward, float stiff, float damp, float air, float limit)
        {
            var bone = new GameObject(name).transform;
            bone.SetParent(parent, false);
            bone.SetPositionAndRotation(root.TransformPoint(top), parent.rotation);
            all.Add(new Soft
            {
                bone = bone, tip = parent.InverseTransformVector(root.TransformVector(tip - top)),
                outward = parent.InverseTransformDirection(root.TransformDirection(outward)), stiff = stiff, damp = damp, air = air, limit = limit
            });
            return bone;
        }

        void OnEnable()
        {
            foreach (var soft in all) soft.isReady = false;
        }

        void LateUpdate()
        {
            float time = Mathf.Min(Time.deltaTime, 0.05f);
            if (time > 0) foreach (var soft in all) Swing(soft, time);
        }

        static void Swing(Soft s, float time)
        {
            var parent = s.bone.parent;
            Vector3 top = s.bone.position, arm = parent.TransformVector(s.tip), goal = top + arm;
            if (!s.isReady || (goal - s.lastGoal).sqrMagnitude > TooFar * TooFar) // the first moment, or you jumped to another place
            {
                (s.at, s.lastGoal, s.speed, s.isReady) = (goal, goal, Vector3.zero, true);
                s.bone.localRotation = Quaternion.identity;
                return;
            }
            Vector3 from = s.lastGoal, goalSpeed = (goal - from) / time;
            int steps = Mathf.CeilToInt(time / Step);
            float dt = time / steps;
            for (int i = 1; i <= steps; i++)
            {
                // "damp" ends the swinging, "air" lets it trail behind you while you run.
                Vector3 push = (Vector3.Lerp(from, goal, (float)i / steps) - s.at) * s.stiff - (s.speed - goalSpeed) * s.damp - s.speed * s.air;
                s.speed += push * dt;
                s.at += s.speed * dt;
            }
            s.lastGoal = goal;

            Vector3 way = s.at - goal, outward = parent.TransformDirection(s.outward);
            float inside = Vector3.Dot(way, outward);
            if (inside < 0) way -= outward * inside;
            var turn = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(arm, arm + way), s.limit);
            s.bone.rotation = turn * parent.rotation;
            // It can't be farther away than the cloth is long.
            Vector3 real = top + turn * arm;
            if ((s.at - real).sqrMagnitude > 0.0025f) s.at = real + Vector3.ClampMagnitude(s.at - real, 0.05f);
        }
    }
}
