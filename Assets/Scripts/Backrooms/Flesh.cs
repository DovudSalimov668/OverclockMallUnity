using System.Collections.Generic;
using UnityEngine;

namespace OverclockMall.Backrooms
{
    /// <summary>
    /// Makes a body part out of rings, like a stack of coins with different sizes, and covers them with skin.
    /// Small dents and bumps keep it from looking like a balloon.
    /// </summary>
    public static class Flesh
    {
        const int Sides = 18, Between = 5;

        /// <summary>One coin of the stack: how high, how wide, how deep, and how far forward.</summary>
        public readonly struct Ring
        {
            public readonly float Y, Wide, Deep, Z;
            public Ring(float y, float wide, float deep, float z = 0) => (Y, Wide, Deep, Z) = (y, wide, deep, z);
        }

        /// <param name="bumps">0 = smooth, 0.2 = very uneven</param>
        /// <param name="ribs">How many ribs show under the skin</param>
        public static Mesh Make(Ring[] rings, float bumps, int ribs = 0)
        {
            var points = new List<Vector3>();
            var uvs = new List<Vector2>();
            var corners = new List<int>();
            int rows = (rings.Length - 1) * Between + 1;
            float low = rings[0].Y, tall = rings[^1].Y - low, seed = Random.value * 50;
            for (int row = 0; row < rows; row++)
            {
                int i = Mathf.Min(row / Between, rings.Length - 2);
                float t = Mathf.SmoothStep(0, 1, row / (float)Between - i);
                Ring a = rings[i], b = rings[i + 1];
                float y = Mathf.Lerp(a.Y, b.Y, row / (float)Between - i), part = (y - low) / tall;
                // Ribs only on the chest, between the waist and the shoulders.
                float chest = Mathf.Clamp01(1 - Mathf.Abs(part - 0.62f) * 4.5f);
                float rib = ribs == 0 ? 0 : Mathf.Pow(Mathf.Abs(Mathf.Sin(part * ribs * Mathf.PI * 1.6f)), 0.6f) * 0.17f * chest;
                for (int side = 0; side <= Sides; side++)
                {
                    float angle = side % Sides * Mathf.PI * 2 / Sides, x = Mathf.Sin(angle), z = Mathf.Cos(angle);
                    float bump = 1 + rib - 0.09f * chest * (ribs > 0 ? 1 : 0) + (Mathf.PerlinNoise(seed + x * 1.7f + part * 7, seed + z * 1.7f + part * 3) - 0.5f) * bumps * 2;
                    points.Add(new Vector3(x * Mathf.Lerp(a.Wide, b.Wide, t) * bump, y, z * Mathf.Lerp(a.Deep, b.Deep, t) * bump + Mathf.Lerp(a.Z, b.Z, t)));
                    uvs.Add(new Vector2(side / (float)Sides, part * 2));
                }
            }
            const int step = Sides + 1;
            for (int row = 0; row < rows - 1; row++)
                for (int side = 0; side < Sides; side++)
                {
                    int p = row * step + side;
                    corners.AddRange(new[] { p, p + 1, p + step, p + 1, p + step + 1, p + step });
                }
            var mesh = new Mesh { name = "Flesh" };
            mesh.SetVertices(points);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(corners, 0);
            mesh.RecalculateNormals();
            // The first and the last column are the same place. Without this you would see a seam.
            var normals = mesh.normals;
            for (int row = 0; row < rows; row++)
            {
                int first = row * step;
                normals[first] = normals[first + Sides] = (normals[first] + normals[first + Sides]).normalized;
            }
            mesh.normals = normals;
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>An arm or a leg that hangs down from its joint, thicker at both ends.</summary>
        public static Mesh Limb(float length, float thick) => Make(new Ring[]
        {
            new(-length - thick * 0.5f, 0.001f, 0.001f), new(-length, thick * 0.6f, thick * 0.6f), new(-length * 0.85f, thick * 0.36f, thick * 0.4f),
            new(-length * 0.35f, thick * 0.52f, thick * 0.6f, -thick * 0.1f), new(-length * 0.08f, thick * 0.5f, thick * 0.5f), new(thick * 0.4f, 0.001f, 0.001f)
        }, 0.12f);
    }
}
