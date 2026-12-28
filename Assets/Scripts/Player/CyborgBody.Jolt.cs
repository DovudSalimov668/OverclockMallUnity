using UnityEngine;

namespace OverclockMall
{
    // The body gives way when something hits it, and bends when you land. A spring brings it back.
    public partial class CyborgBody
    {
        const float JoltStiff = 190, JoltDamp = 15, MostJolt = 22, MostTwist = 16;

        Vector3 jolt, joltSpeed; // degrees: forward, to the right, twist

        /// <summary>A hit that came from this place. The upper body is pushed away from it.</summary>
        public void TakeHit(Vector3 from, float amount, Transform player)
        {
            Vector3 way = player.InverseTransformDirection(player.position - from);
            way.y = 0;
            way = way.sqrMagnitude < 0.01f ? Vector3.back : way.normalized;
            float strength = Mathf.Lerp(90, 300, amount / 30);
            // One shoulder goes back farther than the other, a different one each time.
            joltSpeed += new Vector3(way.z, way.x, Random.value < 0.5f ? -0.7f : 0.7f) * strength;
        }

        const float SquatStiff = 170, SquatDamp = 15, MostSquat = 0.42f; // a landing: how the knees catch your weight, in meters
        float squat, squatSpeed;

        /// <param name="fall">How fast you came down, in meters per second</param>
        /// <param name="isRecorded">The recorded landing plays too. It already bends the knees, so the spring adds only the hard part</param>
        public void TakeLanding(float fall, bool isRecorded)
        {
            joltSpeed.x += Mathf.Clamp(fall * 17, 0, 260);
            squatSpeed -= Mathf.Min(isRecorded ? Mathf.Max(0, fall - 5) * 0.4f : fall * 0.62f, 9); // the hips fall on, while the feet already stand
        }

        // The hips sink and come back up. PlantFeet keeps the feet on the floor, so the knees have to bend.
        void Squat(float time, bool isGrounded)
        {
            if (!isGrounded) squatSpeed = Mathf.Max(squatSpeed, 0); // in the air there is nothing to press against
            squatSpeed += (-squat * SquatStiff - squatSpeed * SquatDamp) * time;
            squat = Mathf.Clamp(squat + squatSpeed * time, -MostSquat, 0.02f);
            if (squat <= -MostSquat) squatSpeed = Mathf.Max(squatSpeed, 0);
        }

        /// <summary>Call it after the animation, when the upper body already looks where you aim.</summary>
        public void ShowJolt(Transform player)
        {
            float time = Mathf.Min(Time.deltaTime * Hurry, 0.05f);
            if (time <= 0 || jolt.sqrMagnitude < 0.001f && joltSpeed.sqrMagnitude < 0.01f) return;
            int steps = Mathf.CeilToInt(time * 120);
            for (int i = 0; i < steps; i++)
            {
                joltSpeed += (-jolt * JoltStiff - joltSpeed * JoltDamp) * (time / steps);
                jolt += joltSpeed * (time / steps);
            }
            jolt = new(Mathf.Clamp(jolt.x, -MostJolt, MostJolt), Mathf.Clamp(jolt.y, -MostJolt, MostJolt), Mathf.Clamp(jolt.z, -MostTwist, MostTwist));
            chest.Rotate(player.right, jolt.x, Space.World);
            chest.Rotate(player.forward, -jolt.y, Space.World);
            chest.Rotate(player.up, jolt.z, Space.World);
            // The neck holds the head back a little, as if it were heavy.
            skull.Rotate(player.right, -jolt.x * 0.45f, Space.World);
            skull.Rotate(player.forward, jolt.y * 0.45f, Space.World);
        }
    }
}
