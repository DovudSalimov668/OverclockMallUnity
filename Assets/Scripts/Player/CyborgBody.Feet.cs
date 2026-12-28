using System.Linq;
using UnityEngine;

namespace OverclockMall
{
    // The feet stand on what is really below them: each on its own step of the stairs, and never inside the floor.
    public partial class CyborgBody
    {
        const float Reach = 0.45f, Sole = 0.01f; // how far up or down a foot may go; how low the joint of the toes may come

        Transform[] balls;
        readonly float[] floors = new float[2]; // how much higher or lower than the player the floor is
        readonly Vector3[] footPlaces = new Vector3[2], normals = new Vector3[2];
        float sunk;

        /// <summary>Call it last, after the animation and all turning.</summary>
        /// <param name="ground">The height of the floor you stand on</param>
        public void PlantFeet(float ground, bool isGrounded)
        {
            FindLegs();
            balls ??= new[] { "ball_l", "ball_r" }.Select(n => skin.bones.First(b => b.name == n)).ToArray();
            float soft = 1 - Mathf.Exp(-16 * Time.deltaTime * Hurry);
            (normals[0], normals[1]) = (Vector3.up, Vector3.up);
            for (int i = 0; i < 2; i++)
            {
                footPlaces[i] = legs[i].hand.position;
                float height = 0;
                Vector3 from = new(balls[i].position.x, ground + Reach, balls[i].position.z);
                if (isGrounded && Physics.Raycast(from, Vector3.down, out var hit, Reach * 2, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.normal.y > 0.6f)
                    (height, normals[i]) = (hit.point.y - ground, hit.normal);
                floors[i] = Mathf.Lerp(floors[i], height, soft);
            }
            // The hips go down with the lower foot, or its leg would be too short.
            sunk = Mathf.Lerp(sunk, Mathf.Min(0, floors[0], floors[1]), soft);
            float time = Mathf.Min(Time.deltaTime * Hurry, 0.05f);
            for (int i = 0; i < 4; i++) Squat(time / 4, isGrounded);
            float down = sunk + squat * transform.lossyScale.y;
            hips.position += Vector3.up * down;
            for (int i = 0; i < 2; i++)
            {
                float inFloor = Mathf.Max(0, ground + Sole - (balls[i].position.y - down));
                float up = floors[i] + (isGrounded ? inFloor : 0);
                if (Mathf.Abs(up - down) < 0.002f) continue;
                var leg = legs[i];
                var (foot, turn) = (leg.hand, leg.hand.rotation);
                Vector3 knee = leg.lower.position - (leg.upper.position + foot.position) / 2;
                if (knee.sqrMagnitude < 1e-4f) knee = -transform.forward; // the model looks backward
                Bend(leg, footPlaces[i] + Vector3.up * up, knee);
                foot.rotation = Quaternion.FromToRotation(Vector3.up, normals[i]) * turn;
            }
        }
    }
}
