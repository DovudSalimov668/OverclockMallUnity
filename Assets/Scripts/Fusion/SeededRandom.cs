using System.Collections.Generic;

namespace OverclockMall
{
    /// <summary>
    /// The same dice as the browser game (mulberry32 from shared/src/rng.ts). The same seed
    /// always gives the same numbers, so results can be repeated and compared.
    /// </summary>
    public class SeededRandom
    {
        uint state;

        public SeededRandom(uint seed) => state = seed;

        /// <summary>A number from 0 up to, but not including, 1.</summary>
        public double Next()
        {
            unchecked // let the numbers wrap around at 32 bits instead of raising an error
            {
                state += 0x6d2b79f5;
                uint t = state;
                t = (t ^ (t >> 15)) * (t | 1);
                t ^= t + (t ^ (t >> 7)) * (t | 61);
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }

        public bool Chance(double probability) => Next() < probability;

        /// <summary>A whole number from min to max. Both ends can come up.</summary>
        public int Int(int min, int max) => min + (int)(Next() * (max - min + 1));

        public T Pick<T>(IReadOnlyList<T> items) => items[(int)(Next() * items.Count)];

        /// <summary>
        /// Picks an index. A weight of 20 is picked twice as often as a weight of 10.
        /// Returns -1 (without rolling) if every weight is 0.
        /// </summary>
        public int PickWeighted(IReadOnlyList<double> weights)
        {
            double total = 0;
            foreach (double weight in weights) total += System.Math.Max(0, weight);
            if (total <= 0) return -1;

            double roll = Next() * total;
            int last = -1;
            for (int i = 0; i < weights.Count; i++)
            {
                if (weights[i] <= 0) continue;
                last = i;
                roll -= weights[i];
                if (roll < 0) return i;
            }
            return last;
        }
    }
}
