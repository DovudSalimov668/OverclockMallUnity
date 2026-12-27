using System.Linq;
using UnityEngine;
using Posture = OverclockMall.Stance; // this class already has a number with that name

namespace OverclockMall
{
    // Crouching, crawling, sitting and so on.
    public partial class CyborgBody
    {
        const float CrawlPace = 1.1f, CrouchPace = 1.6f;

        Transform[] calves, feet;

        /// <summary>Shows a stance. How high the model must be for it is the answer, in meters.</summary>
        public float Show(Posture stance, float speed, float seat)
        {
            float pace = Mathf.Abs(speed);
            var (move, rate, height) = stance switch
            {
                Posture.Crouch => pace < 0.2f ? ("Crouch_Idle_Loop", 1, 0) : ("Crouch_Fwd_Loop", speed / CrouchPace, 0),
                Posture.Crawl => ("Swim_Fwd_Loop", pace < 0.15f ? 0 : speed / CrawlPace, 0.33f), // the same arms and legs as a swimmer, only on the floor
                Posture.Slide => ("Sitting_Idle_Loop", 0, -0.4f),
                Posture.Sit => ("Sitting_Idle_Loop", 1, seat - 0.45f),
                Posture.Drive => ("Driving_Loop", 1, seat - 0.45f),
                Posture.SitOnFloor => ("Sitting_Idle_Loop", 1, -0.42f),
                Posture.Kneel => ("Fixing_Kneeling", 1, 0),
                Posture.Lie => ("Death01", 1, 0),
                _ => ("Dance_Loop", 1f, 0f)
            };
            if (moves[move] == null) return 0; // a scene from before these moves
            Hold(null);
            moves[move].wrapMode = stance == Posture.Lie ? WrapMode.ClampForever : WrapMode.Loop;
            moves[move].speed = rate * Hurry;
            if (!moves.IsPlaying(move)) moves.CrossFade(move, 0.22f / Hurry);
            if (stance is Posture.SitOnFloor or Posture.Slide) StretchLegs();
            return height;
        }

        // On the floor there is no room below the knees, so the lower legs point forward.
        void StretchLegs()
        {
            calves ??= new[] { "calf_l", "calf_r" }.Select(n => skin.bones.First(b => b.name == n)).ToArray();
            feet ??= new[] { "foot_l", "foot_r" }.Select(n => skin.bones.First(b => b.name == n)).ToArray();
            for (int i = 0; i < 2; i++)
            {
                Vector3 shin = feet[i].position - calves[i].position, thigh = calves[i].position - calves[i].parent.position;
                Vector3 way = new Vector3(thigh.x, 0, thigh.z).normalized + Vector3.down * 0.12f;
                calves[i].rotation = Quaternion.FromToRotation(shin, way) * calves[i].rotation;
            }
        }
    }
}
