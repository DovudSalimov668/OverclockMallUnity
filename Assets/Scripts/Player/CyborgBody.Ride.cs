using System.Linq;
using UnityEngine;

namespace OverclockMall
{
    // Standing sideways on a snowboard. Like the fists, this pose is bent by code: the feet stay on the board,
    // the knees give way, and the arms keep the balance.
    public partial class CyborgBody
    {
        const float Ankle = 0.12f, Stance = 0.27f;

        Arm[] legs; // left, right. A leg bends just like an arm
        Transform hips, head;

        void FindLegs()
        {
            if (legs != null) return;
            Transform Bone(string name) => skin.bones.First(b => b.name == name);
            Arm Leg(string side) => new() { upper = Bone("thigh" + side), lower = Bone("calf" + side), hand = Bone("foot" + side) };
            legs = new[] { Leg("_l"), Leg("_r") };
            (hips, head) = (Bone("pelvis"), Bone("Head"));
        }

        /// <param name="board">Its blue arrow points to the front, its green one up</param>
        /// <param name="crouch">0 to 1</param>
        /// <param name="lean">-1 to 1: into the turn</param>
        /// <param name="grab">0 to 1: the back hand holds the board</param>
        public void Ride(Transform board, float crouch, float lean, float grab, bool isFlying)
        {
            arms ??= new[] { FindArm("_l"), FindArm("_r") };
            FindLegs();
            Vector3 up = board.up, front = board.forward, chestWay = board.right;
            float low = Mathf.Lerp(0.8f, 0.5f, Mathf.Max(crouch, grab)), sway = Mathf.Sin(Time.time * 2.1f) * 0.02f;
            hips.position = board.position + up * low - chestWay * (0.1f + crouch * 0.12f) + chestWay * (lean * 0.12f);
            hips.Rotate(chestWay, sway * 40, Space.World);
            chest.Rotate(front, -(12 + crouch * 26 + grab * 22), Space.World); // bent forward over the board
            chest.Rotate(up, -34, Space.World); // the shoulders turn to where you go
            head.Rotate(up, -36, Space.World);
            head.Rotate(front, crouch * 18, Space.World);
            for (int i = 0; i < 2; i++)
            {
                int end = i == 0 ? 1 : -1; // the left foot is in front
                Bend(legs[i], board.position + front * (end * Stance) + up * Ankle, chestWay + front * (end * 0.35f));
            }
            float wide = isFlying ? 1 : 0.6f + Mathf.Abs(lean) * 0.4f;
            Vector3 shoulders = (arms[0].upper.position + arms[1].upper.position) / 2;
            Vector3 leftHand = shoulders + front * (0.42f + wide * 0.16f) + chestWay * 0.24f + up * (-0.34f + wide * 0.26f - lean * 0.2f + sway);
            Vector3 rightHand = shoulders - front * (0.36f + wide * 0.16f) + chestWay * 0.12f + up * (-0.3f + wide * 0.3f + lean * 0.2f - sway);
            rightHand = Vector3.Lerp(rightHand, board.position + chestWay * 0.16f + up * 0.08f, grab);
            Bend(arms[0], leftHand, -up - chestWay * 0.4f);
            Bend(arms[1], rightHand, -up - chestWay * 0.4f);
        }
    }
}
