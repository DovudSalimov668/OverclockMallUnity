using UnityEngine;

namespace OverclockMall
{
    // Fencing. Every cut is a row of poses: swing back, cut, follow through, back to rest. The next cut starts
    // where the last one ended, so quick clicks make one flowing combo out of four different cuts.
    public partial class CyborgBody
    {
        /// <summary>One moment of a cut, seen from the eyes.</summary>
        readonly struct Pose
        {
            public readonly float at; // 0 = start of the cut, 1 = its end
            public readonly Vector3 fist;
            public readonly Quaternion blade;

            /// <param name="point">Where the blade points</param>
            /// <param name="edge">Where its sharp side looks: the way it cuts</param>
            public Pose(float at, Vector3 fist, Vector3 point, Vector3 edge) => (this.at, this.fist, blade) = (at, fist, Quaternion.LookRotation(point, edge));
            Pose(float at, Vector3 fist, Quaternion blade) => (this.at, this.fist, this.blade) = (at, fist, blade);

            public static Pose Mix(Pose a, Pose b, float t) => new(0, Vector3.LerpUnclamped(a.fist, b.fist, t), Quaternion.Slerp(a.blade, b.blade, t));
        }

        static readonly Pose Ready = new(1, new(0.17f, -0.3f, 0.45f), new(-0.3f, 0.9f, 0.5f), new(-0.35f, -0.45f, 1));
        static readonly Pose[][] Cuts =
        {
            new Pose[] // from the right shoulder down to the left
            {
                new(0.2f, new(0.31f, -0.05f, 0.4f), new(0.6f, 0.85f, -0.1f), new(-0.5f, 0.3f, 1)),
                new(0.32f, new(0.08f, -0.14f, 0.6f), new(0, 0.45f, 1), new(-0.8f, -0.8f, 0.2f)),
                new(0.44f, new(-0.17f, -0.25f, 0.54f), new(-0.95f, -0.12f, 0.6f), new(-0.4f, -0.9f, -0.4f)),
                new(0.6f, new(-0.19f, -0.27f, 0.5f), new(-1, -0.1f, 0.42f), new(-0.3f, -0.9f, -0.4f))
            },
            new Pose[] // back from the left, level
            {
                new(0.16f, new(-0.24f, -0.2f, 0.42f), new(-1, 0.15f, 0.15f), new(0.1f, 0.1f, 1)),
                new(0.3f, new(0.05f, -0.17f, 0.62f), new(-0.1f, 0.1f, 1), new(1, 0.1f, 0.1f)),
                new(0.42f, new(0.28f, -0.2f, 0.52f), new(0.9f, 0.16f, 0.6f), new(0.3f, -0.1f, -1)),
                new(0.6f, new(0.3f, -0.22f, 0.48f), new(1, 0.25f, 0.4f), new(0.1f, -0.1f, -1))
            },
            new Pose[] // up from below
            {
                new(0.18f, new(0.27f, -0.4f, 0.4f), new(0.55f, -0.65f, 0.3f), new(-0.2f, 0.2f, 1)),
                new(0.31f, new(0.08f, -0.22f, 0.62f), new(0.1f, 0, 1), new(-0.4f, 1, 0.1f)),
                new(0.43f, new(-0.12f, 0, 0.5f), new(-0.45f, 1, 0.2f), new(-0.4f, 0.4f, -1)),
                new(0.6f, new(-0.12f, 0.03f, 0.44f), new(-0.4f, 1, -0.1f), new(-0.4f, 0.2f, -1))
            },
            new Pose[] // with all your strength from above
            {
                new(0.26f, new(0.03f, 0.06f, 0.38f), new(0.05f, 0.75f, -0.75f), new(0, 0.8f, 0.7f)),
                new(0.38f, new(0.02f, -0.06f, 0.62f), new(0, 0.6f, 1), new(0, -1, 0.5f)),
                new(0.48f, new(0, -0.27f, 0.62f), new(-0.05f, -0.12f, 1), new(0, -1, -0.4f)),
                new(0.66f, new(0, -0.29f, 0.58f), new(-0.06f, -0.16f, 1), new(0, -1, -0.5f))
            }
        };

        Pose now = Ready, from = Ready;
        float cutAge = 9, cutSeconds = 0.5f, frozen, bladeWalk;
        int cut = -1;
        Vector3[] homes; // where the shoulders belong
        Quaternion lag = Quaternion.identity;
        Quaternion lastLook = Quaternion.identity;

        /// <summary>1 is normal. With the Sandevistan you move faster than the world around you.</summary>
        public float Hurry { get; set; } = 1;
        /// <summary>True while the blade is fast: then it leaves a trail.</summary>
        public bool IsCutting => cutAge < cutSeconds * 0.56f && cutAge > cutSeconds * 0.12f;
        /// <summary>0 to 1: how far into the hard part of the cut you are. The camera and the body go along.</summary>
        public float CutForce { get; private set; }
        /// <summary>Where the last cut goes to: -1 left, 1 right.</summary>
        public float CutSide => cut switch { 0 => -1, 1 => 1, 2 => -0.5f, _ => 0 };

        /// <summary>The next cut of the combo. After a break it starts again with the first.</summary>
        public void Slice(float seconds)
        {
            cut = cutAge > cutSeconds + 0.35f ? 0 : (cut + 1) % Cuts.Length;
            (from, cutAge, cutSeconds) = (now, 0, Mathf.Clamp(seconds * 1.15f, 0.3f, 0.75f));
        }

        /// <summary>The shoulders turn into the cut. For the view from behind, before the arms.</summary>
        public void Twist(Vector3 up) => chest.Rotate(up, 14 + CutForce * CutSide * 34, Space.World);

        /// <summary>You hit something: the blade gets stuck for a blink, so you feel it.</summary>
        public void StopBlade(float seconds) => frozen = seconds;

        /// <summary>Holds the sword with both hands. Call it after the animation.</summary>
        /// <param name="stretch">How far a shoulder may come forward to reach the handle, in meters</param>
        public void Fence(Transform eyes, float speed, bool bothHands, float stretch)
        {
            arms ??= new[] { FindArm("_l"), FindArm("_r") };
            float time = Time.deltaTime * Hurry;
            if (frozen > 0) (frozen, time) = (frozen - time, 0);
            cutAge += time;
            now = At(cutAge / cutSeconds);
            float part = cutAge / cutSeconds;
            CutForce = Mathf.Clamp01(1 - Mathf.Abs(part - 0.36f) / 0.2f);

            // The sword is heavy: when you look around it comes a little later. And it sways when you walk.
            lag = Quaternion.Slerp(lag * (Quaternion.Inverse(eyes.rotation) * lastLook), Quaternion.identity, 1 - Mathf.Exp(-13 * Time.deltaTime));
            lastLook = eyes.rotation;
            bladeWalk += speed * time;
            float swing = Mathf.Clamp01(speed / 5) * 0.02f, breath = Mathf.Sin(Time.time * 1.6f) * 0.005f;
            var place = now.fist + new Vector3(Mathf.Sin(bladeWalk * 1.1f) * swing, breath - Mathf.Abs(Mathf.Cos(bladeWalk * 1.1f)) * swing, 0);
            var soft = Quaternion.SlerpUnclamped(Quaternion.identity, lag, 0.35f);
            var blade = eyes.rotation * soft * now.blade * Quaternion.Euler(Mathf.Sin(bladeWalk * 1.1f) * swing * 90, breath * 160, 0);

            Vector3 fist = eyes.TransformPoint(soft * place);
            Grip(1, fist, blade, eyes, stretch);
            if (bothHands)
            {
                Grip(0, fist - blade * Vector3.forward * 0.1f, blade, eyes, stretch);
                return;
            }
            // The free hand keeps the balance.
            Vector3 free = new Vector3(-0.27f, -0.33f - CutForce * 0.05f + breath, 0.4f - CutForce * 0.12f);
            Bend(arms[0], eyes.TransformPoint(free), eyes.TransformDirection(new Vector3(-0.75f, -1, -0.2f)));
        }

        Pose At(float part)
        {
            if (cut < 0 || part >= 1) return Ready;
            var last = from;
            float start = 0;
            foreach (var next in Cuts[cut])
            {
                if (part < next.at)
                {
                    float t = (part - start) / (next.at - start);
                    // The way back is soft, the cut itself is straight and fast.
                    if (start == 0) t = Mathf.Sin(t * Mathf.PI / 2);
                    return Pose.Mix(last, next, t);
                }
                (last, start) = (next, next.at);
            }
            return Pose.Mix(last, Ready, Mathf.SmoothStep(0, 1, (part - start) / (1 - start)));
        }

        // One hand around the handle: the thumb toward the blade, the knuckles toward the edge.
        void Grip(int side, Vector3 goal, Quaternion blade, Transform eyes, float stretch)
        {
            int out_ = side * 2 - 1;
            var arm = arms[side];
            Vector3 knuckles = blade * new Vector3(-out_ * 0.35f, 1, 0), thumb = blade * Vector3.forward;
            // First the wrist, a palm's length behind the handle, then the turn of the hand.
            float palm = (arm.middle.position - arm.hand.position).magnitude * 0.75f;
            homes ??= new[] { arms[0].upper.localPosition, arms[1].upper.localPosition };
            arm.upper.localPosition = homes[side];
            Vector3 wrist = goal - knuckles.normalized * palm, reach = wrist - arm.upper.position;
            float missing = reach.magnitude - 0.97f * ((arm.lower.position - arm.upper.position).magnitude + (arm.hand.position - arm.lower.position).magnitude);
            if (missing > 0) arm.upper.position += reach.normalized * Mathf.Min(missing, stretch);
            Bend(arm, wrist, eyes.TransformDirection(new Vector3(out_ * 0.8f, -1, -0.25f)));
            var held = Quaternion.LookRotation(arm.middle.position - arm.hand.position, arm.index.position - arm.pinky.position);
            arm.hand.rotation = Quaternion.LookRotation(knuckles, thumb) * Quaternion.Inverse(held) * arm.hand.rotation;
        }
    }
}
