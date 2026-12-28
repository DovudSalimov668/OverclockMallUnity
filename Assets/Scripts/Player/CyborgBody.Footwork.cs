using UnityEngine;

namespace OverclockMall
{
    // How a swordsman stands and steps: the right foot ahead, the knees soft, and with every cut the hips and the
    // front foot go forward together (fumikomi). While you run, the legs run as always.
    public partial class CyborgBody
    {
        const int Thrust = 3; // in the list of forms

        float stanceShare; // 0 = the usual legs, 1 = the stance
        float reach; // the step as it is now; it never jumps, also when the next cut starts early
        Vector3 lunge; // how far the hips have gone forward

        // 0 = in the guard, 1 = the front foot has landed. It lands just before the blade is through.
        float StepShare()
        {
            float part = cut < 0 ? 1 : cutAge / cutSeconds;
            if (part >= 1) return 0;
            return part < Stopped ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(DrawnBack * 0.7f, 0.36f, part)) : Mathf.SmoothStep(1, 0, Mathf.InverseLerp(Stopped, 1, part));
        }

        /// <summary>Call it after the animation and before PlantFeet.</summary>
        /// <param name="speed">In meters per second</param>
        public void Footwork(Transform player, float speed, bool isGrounded)
        {
            float time = Time.deltaTime * Hurry;
            stanceShare = Mathf.MoveTowards(stanceShare, IsSamurai && isGrounded && speed < 0.8f && !isStepping ? 1 : 0, time * 5);
            lunge = Vector3.zero;
            reach = Mathf.MoveTowards(reach, StepShare() * (cut % Forms.Length == Thrust ? 1.35f : 1), time * 11);
            if (stanceShare <= 0) return;
            FindLegs();
            float share = Mathf.SmoothStep(0, 1, stanceShare), size = transform.lossyScale.y;
            Vector3 up = player.up, front = Quaternion.AngleAxis(HipTurn, up) * player.forward, right = Vector3.Cross(up, front);

            var (leftTurn, rightTurn) = (legs[0].hand.rotation, legs[1].hand.rotation);
            var (leftFoot, rightFoot) = (legs[0].hand.position, legs[1].hand.position);
            lunge = front * (0.17f * reach * size * share);
            hips.position += lunge - up * ((0.075f + 0.075f * reach) * size * share);
            // In the air for a moment while it steps ahead or back.
            float lift = Mathf.Sin(Mathf.Min(1, reach) * Mathf.PI) * 0.05f;
            Put(0, -0.3f, -0.11f, 0, -28);
            Put(1, 0.2f + 0.3f * reach, 0.09f, lift, 4);

            void Put(int leg, float ahead, float aside, float higher, float yaw)
            {
                var usual = leg == 0 ? leftFoot : rightFoot;
                Vector3 floor = player.position + front * (ahead * size) + right * (aside * size);
                floor += up * (Vector3.Dot(usual - player.position, up) + higher * size - Vector3.Dot(floor - player.position, up));
                Bend(legs[leg], Vector3.Lerp(usual, floor, share), front + right * (aside * 1.5f));
                legs[leg].hand.rotation = Quaternion.AngleAxis(yaw * share, up) * (leg == 0 ? leftTurn : rightTurn);
            }
        }
    }
}
