using System.Collections.Generic;
using System.Linq;
using OverclockMall.Snow;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Slalom gates and rows of coins.
    public static partial class StoreSceneBuilder
    {
        static Vector3[] BuildSnowGates()
        {
            var places = new List<Vector3>();
            float[] rows = { 60, 85, 110, 185, 235, 310, 365, 435, 490, 860, 930, 965, 1095, 1165, 1215 };
            for (int i = 0; i < rows.Length; i++)
            {
                float z = rows[i], side = i % 2 == 0 ? 5 : -5;
                Vector3 middle = OnSnow(SnowSlope.Center(z) + side, z);
                places.Add(middle);
                var color = materials.Shine(i % 2 == 0 ? "#ff3b4e" : "#38c8ff", 1.5f);
                var draw = SnowMesher(z);
                foreach (int end in new[] { -1, 1 })
                {
                    Vector3 foot = OnSnow(middle.x + end * 3.4f, z);
                    draw.Pole(color, foot - Vector3.up * 0.3f, foot + Vector3.up * 2, 0.045f, -1, 6);
                    draw.Add(color, foot + new Vector3(end * 0.42f, 1.5f, 0), new Vector3(0.8f, 0.6f, 0.03f), Quaternion.identity);
                }
            }
            return places.ToArray();
        }

        static Vector3[] PlaceSnowCoins()
        {
            var coins = new List<Vector3>();
            void Row(float from, float to, float side, float swing)
            {
                for (float z = from; z <= to; z += 5)
                    coins.Add(OnSnow(SnowSlope.Center(z) + side + Mathf.Sin((z - from) / 12) * swing, z, 0.9f));
            }
            Row(30, 55, 0, 2);
            Row(195, 225, 0, 6);
            Row(320, 360, 3, 6);
            Row(440, 485, 0, 7);
            Row(660, 800, 0, 9); // from wall to wall through the half pipe
            Row(875, 890, 0, 2);
            Row(1060, 1090, 4, 4);
            Row(1175, 1210, 0, 5);
            Row(1320, 1380, 0, 6);
            // Over every jump the coins follow the way you fly.
            foreach (var ramp in SnowSlope.Ramps())
            {
                float x = SnowSlope.Center(ramp.z) + ramp.side, start = SnowSlope.Height(x, ramp.z) + ramp.height + 1;
                const float fast = 19;
                float steep = (SnowSlope.Height(x, ramp.z) - SnowSlope.Height(x, ramp.z - 1)) + 2 * ramp.height / ramp.length;
                for (int i = 0; i < 5; i++)
                {
                    float z = ramp.z + i * 3.5f, t = (z - ramp.z) / fast;
                    float y = start + steep * fast * t - 5.5f * t * t;
                    coins.Add(new Vector3(x, Mathf.Max(y, SnowSlope.Height(x, z) + 0.9f), z));
                }
            }
            return coins.OrderBy(c => c.z).ToArray();
        }

        // A thick gold coin with a rim.
        static Mesh SnowCoin()
        {
            var draw = new BoxMesher("Coin");
            var gold = SnowGold();
            draw.Turned(gold, Vector3.back * 0.05f, Quaternion.Euler(90, 0, 0), 20, (0, 0.012f), (0.3f, 0.012f), (0.33f, 0), (0.4f, 0), (0.4f, 0.1f), (0.33f, 0.1f), (0.3f, 0.088f), (0, 0.088f));
            Mesh coin = null;
            var holder = new GameObject("Coin");
            draw.Build(holder.transform, mesh => SaveSnowMesh(coin = mesh));
            Object.DestroyImmediate(holder);
            return coin;
        }

        static Material SnowGold() => materials.Shine("#ffb62e", 0.9f);
    }
}
