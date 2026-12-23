using System;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>Moves the steps of all escalators, and you with them.</summary>
    [DefaultExecutionOrder(-20)] // before the player moves
    public class Escalators : MonoBehaviour
    {
        [Serializable]
        public struct Belt
        {
            public Transform steps;
            public Vector3 way;      // along the slope, one meter long
            public Vector3 middle;
            public Quaternion turn;
            public Vector3 size;     // where you have to stand
            public float stepLength; // after this distance, the next step looks just like the one before
        }

        [SerializeField] PlayerMovement player;
        [SerializeField, Tooltip("Meters per second")] float speed = 0.9f;
        [SerializeField] float drawDistance = 45;
        [SerializeField] Belt[] belts = { };

        Vector3[] starts;

        public Belt[] Belts { get => belts; set => belts = value; }

        void Awake() => starts = Array.ConvertAll(belts, b => b.steps.position);

        void Update()
        {
            Vector3 feet = player.transform.position;
            for (int i = 0; i < belts.Length; i++)
            {
                var belt = belts[i];
                if ((feet - belt.middle).sqrMagnitude > drawDistance * drawDistance) continue; // too far away to see it
                belt.steps.position = starts[i] + belt.way * Mathf.Repeat(Time.time * speed, belt.stepLength);

                Vector3 place = Quaternion.Inverse(belt.turn) * (feet - belt.middle);
                if (Mathf.Abs(place.x) < belt.size.x / 2 && Mathf.Abs(place.z) < belt.size.z / 2 && place.y > -0.3f && place.y < 0.5f)
                    player.Carry(belt.way * (speed * Time.deltaTime));
            }
        }
    }
}
