using System;
using UnityEngine;

namespace OverclockMall.Campus
{
    /// <summary>All doors of the campus. They swing open when you come near. They have no colliders, so you never get stuck.</summary>
    public class CampusDoors : MonoBehaviour
    {
        [Serializable]
        public struct Door
        {
            public Vector3 hinge, middle;
            public float turn, width, height, swing;
        }

        const float Near = 2.6f, OpenDegrees = 86, Seen = 45;

        [SerializeField] Mesh leaf;
        [SerializeField] Material material;
        [SerializeField] AudioSource sound;
        [SerializeField] Door[] doors = { };

        Matrix4x4[] places, shown;
        float[] open;
        Transform player;
        RenderParams how;

        public Door[] Doors { get => doors; set => doors = value; }

        /// <summary>How far a door is open, from 0 to 1.</summary>
        public float HowOpen(int door) => open[door];

        void Start()
        {
            player = FindAnyObjectByType<PlayerMovement>().transform; // not the camera: in third person that is far behind
            (open, places, shown) = (new float[doors.Length], new Matrix4x4[doors.Length], new Matrix4x4[doors.Length]);
            for (int i = 0; i < doors.Length; i++) Place(i);
            how = new RenderParams(material) { worldBounds = new Bounds(transform.position, Vector3.one * 600), receiveShadows = true };
        }

        void Place(int i)
        {
            var door = doors[i];
            float ease = Mathf.SmoothStep(0, 1, open[i]);
            var turn = Quaternion.Euler(0, door.turn - ease * door.swing * OpenDegrees, 0);
            places[i] = transform.localToWorldMatrix * Matrix4x4.TRS(door.hinge, turn, new Vector3(door.width, door.height, 1));
        }

        void Update()
        {
            Vector3 here = transform.InverseTransformPoint(player.position);
            int count = 0;
            for (int i = 0; i < doors.Length; i++)
            {
                Vector3 way = here - doors[i].middle; // the middle lies on the floor
                bool isHere = way.y > -0.5f && way.y < 3;
                way.y = 0;
                float far = way.sqrMagnitude, goal = isHere && far < Near * Near ? 1 : 0;
                if (open[i] != goal)
                {
                    if (open[i] == 0 && sound != null && sound.clip != null)
                    {
                        sound.transform.position = transform.TransformPoint(doors[i].middle + Vector3.up);
                        sound.Play();
                    }
                    open[i] = Mathf.MoveTowards(open[i], goal, Time.deltaTime * 2.4f);
                    Place(i);
                }
                if (far < Seen * Seen) shown[count++] = places[i];
            }
            if (count > 0) Graphics.RenderMeshInstanced(how, leaf, 0, shown, count);
        }
    }
}
