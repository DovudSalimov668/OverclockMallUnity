using System.Linq;
using UnityEngine;

namespace OverclockMall
{
    // Empty hands in first person: two loose fists. The arms are bent by code: from the shoulder over
    // the elbow to a place in front of you. The blows themselves are recorded, see CyborgBody.Punches.cs.
    public partial class CyborgBody
    {
        static readonly Vector3 Rest = new(0.23f, -0.27f, 0.44f);

        struct Arm { public Transform upper, lower, hand, index, pinky, middle; }

        Arm[] arms; // left, right
        float walked;

        Arm FindArm(string side)
        {
            Transform Bone(string name) => skin.bones.First(b => b.name == name + side);
            return new() { upper = Bone("upperarm"), lower = Bone("lowerarm"), hand = Bone("hand"), index = Bone("index_01"), pinky = Bone("pinky_01"), middle = Bone("middle_01") };
        }

        /// <summary>Call it after the animation. "speed" makes the hands swing while you walk.</summary>
        public void RaiseFists(Transform eyes, float speed)
        {
            arms ??= new[] { FindArm("_l"), FindArm("_r") };
            walked += speed * Time.deltaTime * Hurry;
            float swing = Mathf.Clamp01(speed / 5) * 0.022f, breath = Mathf.Sin(Time.time * 1.7f) * 0.004f;
            for (int i = 0; i < 2; i++)
            {
                int side = i * 2 - 1;
                var (away, turn, weight) = BlowOf(i);
                Vector3 place = Rest;
                place += new Vector3(Mathf.Sin(walked * 1.1f) * swing, breath + Mathf.Sin(walked * 2.2f + i * Mathf.PI) * swing, 0);
                place.x *= side;
                place += away;
                Vector3 goal = eyes.TransformPoint(place * Tallness);
                // The shoulder comes forward with the blow.
                homes ??= new[] { arms[0].upper.localPosition, arms[1].upper.localPosition };
                arms[i].upper.localPosition = homes[i];
                Vector3 reach = goal - arms[i].upper.position;
                float missing = reach.magnitude - 0.97f * ((arms[i].lower.position - arms[i].upper.position).magnitude + (arms[i].hand.position - arms[i].lower.position).magnitude);
                if (missing > 0) arms[i].upper.position += reach.normalized * Mathf.Min(missing, 0.17f * weight);
                Bend(arms[i], goal, eyes.TransformDirection(new Vector3(side * 0.75f, -1, -0.2f)));
                // Knuckles forward and up a little, thumbs on the inside.
                Vector3 forward = eyes.TransformDirection(new Vector3(-side * 0.22f, 0.3f, 1)), thumb = eyes.TransformDirection(new Vector3(-side * 0.8f, 0.65f, 0));
                var hand = arms[i].hand;
                var now = Quaternion.LookRotation(arms[i].middle.position - hand.position, arms[i].index.position - arms[i].pinky.position);
                var goalTurn = Quaternion.Slerp(Quaternion.LookRotation(forward, thumb), eyes.rotation * turn, weight);
                hand.rotation = goalTurn * Quaternion.Inverse(now) * hand.rotation;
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
            blow = null;
        }
    }
}
