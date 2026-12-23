using System.Linq;
using UnityEngine;

namespace OverclockMall
{
    // Empty hands in first person: two loose fists that take turns when you hit. No recorded movement
    // fits here, so the arms are bent by code: from the shoulder over the elbow to a place in front of you.
    public partial class CyborgBody
    {
        const float PunchSeconds = 0.34f;
        static readonly Vector3 Rest = new(0.23f, -0.27f, 0.44f), Hit = new(0.05f, -0.1f, 0.8f), Cut = new(-0.12f, -0.16f, 0.62f);

        struct Arm { public Transform upper, lower, hand, index, pinky, middle; }

        Arm[] arms; // left, right
        float punchStart = -1, walked;
        int fist;

        Arm FindArm(string side)
        {
            Transform Bone(string name) => skin.bones.First(b => b.name == name + side);
            return new() { upper = Bone("upperarm"), lower = Bone("lowerarm"), hand = Bone("hand"), index = Bone("index_01"), pinky = Bone("pinky_01"), middle = Bone("middle_01") };
        }

        /// <summary>A blow with the next fist.</summary>
        public void Punch() => (punchStart, fist) = (Time.time, 1 - fist);

        /// <summary>A blow with the blade in the right hand.</summary>
        public void Slash() => (punchStart, fist) = (Time.time, 1);

        /// <summary>Call it after the animation. "speed" makes the hands swing while you walk.</summary>
        public void RaiseFists(Transform eyes, float speed, bool hasBlade)
        {
            arms ??= new[] { FindArm("_l"), FindArm("_r") };
            walked += speed * Time.deltaTime;
            float swing = Mathf.Clamp01(speed / 5) * 0.022f, breath = Mathf.Sin(Time.time * 1.7f) * 0.004f;
            float blow = punchStart < 0 ? 1 : Mathf.Clamp01((Time.time - punchStart) / PunchSeconds);
            blow = blow < 0.35f ? Mathf.Sin(blow / 0.35f * Mathf.PI / 2) : Mathf.SmoothStep(1, 0, (blow - 0.35f) / 0.65f); // fast out, slowly back
            for (int i = 0; i < 2; i++)
            {
                int side = i * 2 - 1;
                float mine = i == fist ? blow : -blow * 0.12f; // the other hand goes back a bit
                Vector3 place = Vector3.LerpUnclamped(Rest, hasBlade && i == 1 ? Cut : Hit, mine);
                place += new Vector3(Mathf.Sin(walked * 1.1f) * swing, breath + Mathf.Sin(walked * 2.2f + i * Mathf.PI) * swing, 0);
                place.x *= side;
                Vector3 goal = eyes.TransformPoint(place);
                Bend(arms[i], goal, eyes.TransformDirection(new Vector3(side * 0.75f, -1, -0.2f)));
                // Knuckles forward and up a little, thumbs on the inside.
                Vector3 forward = eyes.TransformDirection(new Vector3(-side * 0.22f, 0.3f * (1 - mine), 1)), thumb = eyes.TransformDirection(new Vector3(-side * 0.8f, 0.65f, 0));
                if (hasBlade && i == 1)
                {
                    // The blade stands on the fist: upright at first, then it falls forward and to the left.
                    float fall = Mathf.Max(0, mine);
                    thumb = eyes.TransformDirection(Vector3.Lerp(new(-0.18f, 1, 0.35f), new(-0.9f, 0.05f, 0.8f), fall));
                    forward = eyes.TransformDirection(Vector3.Lerp(new(-0.15f, -0.25f, 1), new(-0.4f, -1, -0.1f), fall));
                }
                var hand = arms[i].hand;
                var now = Quaternion.LookRotation(arms[i].middle.position - hand.position, arms[i].index.position - arms[i].pinky.position);
                hand.rotation = Quaternion.LookRotation(forward, thumb) * Quaternion.Inverse(now) * hand.rotation;
            }
        }

        // The elbow lies on a circle around the line from the shoulder to the hand. "down" says where on it.
        static void Bend(Arm arm, Vector3 goal, Vector3 down)
        {
            Vector3 shoulder = arm.upper.position, way = goal - shoulder;
            float a = (arm.lower.position - shoulder).magnitude, b = (arm.hand.position - arm.lower.position).magnitude;
            float far = Mathf.Clamp(way.magnitude, 0.05f, (a + b) * 0.995f);
            way.Normalize();
            float along = (a * a - b * b + far * far) / (2 * far), off = Mathf.Sqrt(Mathf.Max(0, a * a - along * along));
            Vector3 elbow = shoulder + way * along + Vector3.ProjectOnPlane(down, way).normalized * off;
            arm.upper.rotation = Quaternion.FromToRotation(arm.lower.position - shoulder, elbow - shoulder) * arm.upper.rotation;
            arm.lower.rotation = Quaternion.FromToRotation(arm.hand.position - arm.lower.position, shoulder + way * far - arm.lower.position) * arm.lower.rotation;
        }

        // A character that was switched off has forgotten its pose.
        void OnEnable()
        {
            held = null;
            punchStart = -1;
        }
    }
}
