using System;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// The mall has hundreds of lamps, but real lights are expensive. So there are only a few of
    /// them, and they are always at the lamps closest to you. The last ones in the row are dark
    /// already, so you don't see it when they move to another lamp.
    /// </summary>
    public class MallLights : MonoBehaviour
    {
        [Serializable]
        public struct Lamp
        {
            public Vector3 position;
            public Color color;
            public float range, intensity;
        }

        [SerializeField] Transform eyes;
        [SerializeField] Lamp[] lamps = { };
        [SerializeField, Range(4, 60)] int count = 26;
        [SerializeField, Tooltip("How many meters farther away another floor counts")] float otherFloor = 14;
        [SerializeField, Tooltip("Over this distance a light fades out")] float fade = 7;

        const float FloorHeight = 5;

        Light[] lights;
        float[] distances;
        int[] order;

        public Lamp[] Lamps { get => lamps; set => lamps = value; }
        /// <summary>The lights follow these eyes.</summary>
        public Transform Eyes { set => eyes = value; }

        void Awake()
        {
            distances = new float[lamps.Length];
            order = new int[lamps.Length];
            lights = new Light[Mathf.Min(count, Mathf.Max(0, lamps.Length - 1))];
            for (int i = 0; i < lights.Length; i++)
            {
                lights[i] = new GameObject("Light").AddComponent<Light>();
                lights[i].transform.SetParent(transform);
                lights[i].type = LightType.Point;
                lights[i].shadows = LightShadows.None;
            }
        }

        // LateUpdate = after everybody has moved.
        void LateUpdate()
        {
            Vector3 here = eyes.position;
            for (int i = 0; i < lamps.Length; i++)
            {
                Vector3 way = lamps[i].position - here;
                float floors = Mathf.Max(0, Mathf.Abs(way.y) - FloorHeight / 2) / FloorHeight;
                way.y = 0;
                distances[i] = way.magnitude + floors * otherFloor;
                order[i] = i;
            }
            Array.Sort(distances, order);

            float end = distances[lights.Length]; // the first lamp without a light
            for (int i = 0; i < lights.Length; i++)
            {
                var lamp = lamps[order[i]];
                var light = lights[i];
                light.transform.position = lamp.position;
                light.color = lamp.color;
                light.range = lamp.range;
                light.intensity = lamp.intensity * Mathf.Clamp01((end - distances[i]) / fade);
            }
        }
    }
}
