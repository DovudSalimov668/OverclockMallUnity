using System;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>Moves fish, planets and balloons on their way around. Only on the floor where you are, so the others cost nothing.</summary>
    public class Drifter : MonoBehaviour
    {
        [Serializable]
        public struct Thing
        {
            public Transform body;
            public Vector3 middle;
            [Tooltip("How far it swims to the sides, and up and down")] public Vector3 way;
            [Tooltip("Rounds per minute; less than 0 turns the other way")] public float speed;
            [Tooltip("Where on its way it starts, from 0 to 1")] public float start;
            [Tooltip("Looks where it goes, like a fish. Otherwise it turns around itself, like a planet.")] public bool looksAhead;
        }

        [SerializeField] FloorMood mood;
        [SerializeField] int floor;
        [SerializeField] Thing[] things = { };

        public Thing[] Things { get => things; set => things = value; }

        void Update()
        {
            if (Mathf.Abs(mood.Floor - floor) > 1) return;
            foreach (var thing in things)
            {
                float angle = (thing.start + Time.time * thing.speed / 60) * Mathf.PI * 2;
                thing.body.position = thing.middle + new Vector3(Mathf.Cos(angle) * thing.way.x, Mathf.Sin(angle * 2.3f) * thing.way.y, Mathf.Sin(angle) * thing.way.z);
                if (thing.looksAhead)
                {
                    var ahead = new Vector3(-Mathf.Sin(angle) * thing.way.x, 0, Mathf.Cos(angle) * thing.way.z) * Mathf.Sign(thing.speed);
                    if (ahead.sqrMagnitude < 0.0001f) continue;
                    // The tail moves from side to side.
                    thing.body.rotation = Quaternion.LookRotation(ahead) * Quaternion.Euler(0, Mathf.Sin(Time.time * 7 + thing.start * 40) * 9, 0);
                }
                else thing.body.Rotate(0, thing.speed * 6 * Time.deltaTime * 3, 0, Space.Self);
            }
        }
    }
}
