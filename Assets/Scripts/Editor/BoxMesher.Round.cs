using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Round things: a profile is turned around an axis, like on a lathe. That makes trunks, domes, planets and lollipops.
    public partial class BoxMesher
    {
        /// <summary>"profile" is a list of (radius, height), from the bottom up.</summary>
        public void Turned(Material material, Vector3 foot, Quaternion turn, int around, params (float radius, float height)[] profile)
        {
            float widest = 0, highest = 0;
            foreach (var (radius, height) in profile) (widest, highest) = (Mathf.Max(widest, radius), Mathf.Max(highest, Mathf.Abs(height)));
            var part = PartFor(material, foot, Vector3.one * Mathf.Min(widest * 2, 20));
            int first = part.points.Count;
            float along = 0;
            for (int i = 0; i < profile.Length; i++)
            {
                if (i > 0) along += new Vector2(profile[i].radius - profile[i - 1].radius, profile[i].height - profile[i - 1].height).magnitude;
                // The surface looks away from the line between its neighbors.
                var (r0, h0) = profile[Mathf.Max(0, i - 1)];
                var (r1, h1) = profile[Mathf.Min(profile.Length - 1, i + 1)];
                var outward = new Vector2(h1 - h0, r0 - r1).normalized;
                for (int k = 0; k <= around; k++)
                {
                    float angle = k * Mathf.PI * 2 / around;
                    var side = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    part.points.Add(foot + turn * (side * profile[i].radius + Vector3.up * profile[i].height));
                    part.normals.Add(turn * (side * outward.x + Vector3.up * outward.y).normalized);
                    // UvInMeters gives one picture per meter, so this does too.
                    part.uvs.Add(new Vector2(k / (float)around * widest * Mathf.PI * 2, along));
                    part.colors.Add(Color.white);
                }
            }
            for (int i = 0; i < profile.Length - 1; i++)
                for (int k = 0; k < around; k++)
                {
                    int a = first + i * (around + 1) + k, b = a + around + 1;
                    part.triangles.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
        }

        public void Ball(Material material, Vector3 middle, float radius, float flat = 1, int around = 14)
        {
            int rings = Mathf.Max(4, around / 2);
            var profile = new (float, float)[rings + 1];
            for (int i = 0; i <= rings; i++)
            {
                float angle = Mathf.PI * i / rings;
                profile[i] = (Mathf.Sin(angle) * radius, -Mathf.Cos(angle) * radius * flat);
            }
            Turned(material, middle, Quaternion.identity, around, profile);
        }

        /// <summary>A pole from one point to another, thinner at the end if you want.</summary>
        public void Pole(Material material, Vector3 from, Vector3 to, float radius, float endRadius = -1, int around = 10)
        {
            if (endRadius < 0) endRadius = radius;
            float length = (to - from).magnitude;
            Turned(material, from, Quaternion.FromToRotation(Vector3.up, to - from), around, (0, 0), (radius, 0), (radius, 0.001f), (endRadius, length - 0.001f), (endRadius, length), (0, length));
        }

        /// <summary>A ring, like a donut or the ring of a planet.</summary>
        public void Ring(Material material, Vector3 middle, Quaternion turn, float radius, float thick, float flat = 1, int around = 24)
        {
            var profile = new (float, float)[9];
            for (int i = 0; i <= 8; i++)
            {
                float angle = -i * Mathf.PI / 4;
                profile[i] = (radius - Mathf.Cos(angle) * thick, -Mathf.Sin(angle) * thick * flat);
            }
            System.Array.Reverse(profile);
            Turned(material, middle, turn, around, profile);
        }
    }
}
