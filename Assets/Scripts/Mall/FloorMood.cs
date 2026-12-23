using System;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>Every floor has its own light and haze. They change softly while you go up or down.</summary>
    [DefaultExecutionOrder(50)] // after the player and the camera have moved
    public class FloorMood : MonoBehaviour
    {
        [Serializable]
        public struct Mood
        {
            public Color above, around, below, haze;
            [Tooltip("How thick the haze is")] public float density;
            [Tooltip("Under the open sky you see the sun")] public bool isOutside;
        }

        [SerializeField] Transform eyes;
        [SerializeField] Camera view;
        [SerializeField, Tooltip("From the lowest floor up")] Mood[] moods = { };
        [SerializeField] int lowestFloor = -2;
        [SerializeField] float floorHeight = 5, seconds = 0.8f;
        [SerializeField] Light sun;

        Mood now;
        int floor = int.MinValue;

        /// <summary>The floor you are on: 0 is the ground floor.</summary>
        public int Floor => floor + lowestFloor;
        public event Action<int> Changed;

        public Mood[] Moods { get => moods; set => moods = value; }

        void Start() => Blend(1);
        void LateUpdate() => Blend(Mathf.Clamp01(Time.deltaTime / seconds * 2.5f));

        void Blend(float amount)
        {
            if (moods.Length == 0) return;
            int here = Mathf.Clamp(Mathf.FloorToInt((eyes.position.y + 0.3f) / floorHeight) - lowestFloor, 0, moods.Length - 1);
            if (here != floor)
            {
                bool isFirst = floor == int.MinValue;
                floor = here;
                view.clearFlags = moods[here].isOutside ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
                if (sun != null) sun.enabled = moods[here].isOutside;
                if (!isFirst) Changed?.Invoke(Floor);
            }
            var goal = moods[here];
            now.above = Color.Lerp(now.above, goal.above, amount);
            now.around = Color.Lerp(now.around, goal.around, amount);
            now.below = Color.Lerp(now.below, goal.below, amount);
            now.haze = Color.Lerp(now.haze, goal.haze, amount);
            now.density = Mathf.Lerp(now.density, goal.density, amount);
            (RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor) = (now.above, now.around, now.below);
            (RenderSettings.fogColor, RenderSettings.fogDensity) = (now.haze, now.density);
            view.backgroundColor = now.haze;
        }
    }
}
