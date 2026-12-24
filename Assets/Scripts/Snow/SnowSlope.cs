using UnityEngine;

namespace OverclockMall.Snow
{
    /// <summary>
    /// The shape of the mountain as a formula: how high the snow is at every place. The picture is made from it,
    /// and the rider asks it too. So the board touches the snow exactly, without a single collider.
    /// z goes down the run, x across it.
    /// </summary>
    public static class SnowSlope
    {
        public const float Length = 1500, SideRoom = 105, VillageStart = 1390, Finish = 1412;

        /// <summary>A jump: it rises over "length" up to its edge at "z" and ends there.</summary>
        public readonly struct Ramp
        {
            public readonly float z, side, width, length, height;
            public Ramp(float z, float side, float width, float length, float height) => (this.z, this.side, this.width, this.length, this.height) = (z, side, width, length, height);
        }

        public static Ramp[] Ramps() => new Ramp[]
        {
            new(150, 0, 9, 9, 1.7f), new(262, -9, 7, 8, 1.6f), new(275, 9, 7, 9, 2.1f), new(405, 0, 10, 12, 2.6f),
            new(520, 8, 7, 8, 1.7f), new(560, -8, 7, 8, 1.7f), new(905, 0, 11, 13, 3), new(1000, -10, 7, 8, 1.8f),
            new(1035, 10, 7, 8, 1.8f), new(1130, 0, 9, 10, 2.2f), new(1265, 0, 14, 16, 3.9f)
        };

        static float Smooth(float from, float to, float value)
        {
            float t = Mathf.Clamp01((value - from) / (to - from));
            return t * t * (3 - 2 * t);
        }

        /// <summary>1 inside the half pipe, 0 far from it.</summary>
        public static float Pipe(float z) => Smooth(620, 660, z) * (1 - Smooth(800, 840, z));

        /// <summary>Where the middle of the run is. It winds down the mountain.</summary>
        public static float Center(float z) =>
            (26 * Mathf.Sin(z / 95) + 14 * Mathf.Sin(z / 41 + 1)) * Smooth(20, 140, z) * (1 - Smooth(1230, 1370, z)) * (1 - 0.6f * Pipe(z));

        public static float HalfWidth(float z) => 20 + 5 * Mathf.Sin(z / 60) + 34 * Smooth(1330, 1400, z);

        // The middle of the run: flat at the start, then steep and less steep in turn, flat again in the village.
        static float Middle(float z)
        {
            const float ease = 24, brakeFrom = 1300, brake = 110;
            float way = z <= 0 ? 0 : z < ease ? z * z / (2 * ease) : z - ease / 2;
            if (z > brakeFrom)
            {
                float t = Mathf.Min(1, (z - brakeFrom) / brake);
                way = brakeFrom - ease / 2 + brake * (t - t * t / 2);
            }
            return -0.37f * way + 9 * (Mathf.Sin(way / 70) - way / 70 * 0.02f);
        }

        /// <summary>The snow without the jumps.</summary>
        public static float Height(float x, float z)
        {
            float away = Mathf.Abs(x - Center(z)), over = away - HalfWidth(z), calm = Smooth(1330, 1400, z);
            float high = Middle(z);
            // The run lies in a valley. Farther out it gets as steep as a wall.
            if (over > 0) high += (over < 20 ? over * over * 0.021f : 8.4f + (over - 20) * 0.84f) * (1 - 0.55f * calm);
            float pipe = Pipe(z);
            if (pipe > 0) high += pipe * 0.034f * Mathf.Min(away, 11.5f) * Mathf.Min(away, 11.5f);
            // Soft bumps, larger beside the run.
            float wild = Mathf.Clamp01(over / 18);
            high += (Mathf.PerlinNoise(x * 0.09f + 50, z * 0.07f + 20) - 0.5f) * Mathf.Lerp(0.55f, 4, wild) * (1 - calm * 0.8f);
            high += (Mathf.PerlinNoise(x * 0.021f + 9, z * 0.019f + 3) - 0.5f) * 16 * wild;
            return high;
        }

        /// <summary>How much a jump adds here.</summary>
        public static float OnRamp(Ramp ramp, float x, float z)
        {
            float t = (z - ramp.z + ramp.length) / ramp.length;
            if (t < 0 || t > 1 || Mathf.Abs(x - Center(ramp.z) - ramp.side) > ramp.width / 2) return 0;
            return ramp.height * t * t;
        }

        public static Vector3 Normal(System.Func<float, float, float> height, float x, float z, float step = 0.4f) =>
            new Vector3(height(x - step, z) - height(x + step, z), 2 * step, height(x, z - step) - height(x, z + step)).normalized;
    }
}
