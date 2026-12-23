using System.Collections.Generic;
using UnityEngine;

namespace OverclockMall.Backrooms
{
    /// <summary>
    /// A level has up to a hundred lamps, but real light is expensive. So only the nearest lamps
    /// get a real light, and these few lights move along with you.
    /// </summary>
    public class LevelLights : MonoBehaviour
    {
        const int Count = 12;
        const float Range = 8.5f, SearchSeconds = 0.25f;

        [SerializeField] LevelMaker level;

        class Spot
        {
            public Light Light;
            public LevelMaker.Lamp Lamp;
            public float Power;
        }

        readonly List<Spot> spots = new();
        readonly List<LevelMaker.Lamp> wanted = new();
        float nextSearch, flicker = 1, flickerGoal = 1, nextFlicker, outUntil, power = 1;

        /// <summary>All lamps go out for a while.</summary>
        public void GoOut(float seconds) => outUntil = Time.time + seconds;
        /// <summary>For the blackout mode: no lamp works at all.</summary>
        public bool StayOut { get; set; }
        public bool AreOut => StayOut || Time.time < outUntil;

        void Awake()
        {
            for (int i = 0; i < Count; i++)
            {
                var light = new GameObject("Lamp Light").AddComponent<Light>();
                light.transform.SetParent(transform, false);
                (light.type, light.range, light.shadows, light.intensity) = (LightType.Point, Range, LightShadows.None, 0);
                spots.Add(new Spot { Light = light });
            }
        }

        public void Restart()
        {
            foreach (var spot in spots) (spot.Lamp, spot.Power, spot.Light.color) = (null, 0, level.Look.lampColor);
            outUntil = nextSearch = 0;
            power = StayOut ? 0 : 1;
        }

        void Update()
        {
            if (level.Maze == null) return;
            if (Time.time >= nextSearch)
            {
                nextSearch = Time.time + SearchSeconds;
                Search(Camera.main.transform.position);
            }
            if (Time.time >= nextFlicker)
            {
                flickerGoal = Random.value < 0.5f ? Random.Range(0.02f, 0.4f) : 1;
                nextFlicker = Time.time + (flickerGoal == 1 ? Random.Range(0.05f, 1.4f) : Random.Range(0.03f, 0.12f));
            }
            flicker = Mathf.MoveTowards(flicker, flickerGoal, Time.deltaTime * 14);
            power = Mathf.MoveTowards(power, AreOut ? 0 : 1, Time.deltaTime * 5);
            level.SetFlicker(flicker * power);
            level.SetPower(power);
            foreach (var spot in spots)
            {
                spot.Power = Mathf.MoveTowards(spot.Power, spot.Lamp != null && wanted.Contains(spot.Lamp) ? 1 : 0, Time.deltaTime * 4);
                float light = spot.Lamp == null ? 0 : spot.Power * power * (spot.Lamp.Flickers ? flicker : 1);
                spot.Light.intensity = level.Look.lampBrightness * light;
                spot.Light.enabled = light > 0.01f;
            }
        }

        // The lamps that need a light, and then a free light for each of them.
        void Search(Vector3 eyes)
        {
            wanted.Clear();
            wanted.AddRange(level.Lamps);
            wanted.Sort((a, b) => (a.Place - eyes).sqrMagnitude.CompareTo((b.Place - eyes).sqrMagnitude));
            if (wanted.Count > Count) wanted.RemoveRange(Count, wanted.Count - Count);
            foreach (var lamp in wanted)
            {
                if (spots.Exists(s => s.Lamp == lamp)) continue;
                var free = spots.Find(s => s.Lamp == null || (s.Power == 0 && !wanted.Contains(s.Lamp)));
                if (free == null) continue; // the next search tries again
                (free.Lamp, free.Power) = (lamp, 0);
                free.Light.transform.position = lamp.Place;
            }
        }
    }
}
