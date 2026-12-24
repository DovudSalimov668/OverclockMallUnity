using System.Collections.Generic;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// The open edges of clothes: collar, sleeves and bottom. A jacket is cut out of the body triangle by
    /// triangle, so its edges are ragged. Here they are pulled straight, and get a line for a thick seam.
    /// </summary>
    public class Hem
    {
        const float Same = 0.0004f; // points closer than this are one point
        const int Smooth = 7, Shortest = 8;

        public readonly List<Vector3> line = new();
        public readonly List<BoneWeight> weights = new();

        /// <summary>Straightens all edges of the mesh, and returns one line around each opening.</summary>
        public static List<Hem> Straighten(Mesh mesh)
        {
            var points = mesh.vertices;
            var weights = mesh.boneWeights;
            int[] triangles = mesh.triangles;

            // Points at the same place count as one. Unity stores some twice, at the seams of the picture.
            var places = new Dictionary<Vector3Int, List<int>>();
            var place = new Vector3Int[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                place[i] = Vector3Int.RoundToInt(points[i] / Same);
                if (!places.TryGetValue(place[i], out var group)) places[place[i]] = group = new List<int>();
                group.Add(i);
            }
            // An edge that no neighbor walks in the other direction lies at an opening.
            var walked = new HashSet<(Vector3Int, Vector3Int)>();
            for (int i = 0; i < triangles.Length; i++) walked.Add((place[triangles[i]], place[triangles[i % 3 == 2 ? i - 2 : i + 1]]));
            var next = new Dictionary<Vector3Int, Vector3Int>();
            foreach (var (a, b) in walked)
                if (!walked.Contains((b, a))) next[a] = b;

            var hems = new List<Hem>();
            while (next.Count > 0)
            {
                var loop = new List<Vector3Int>();
                using (var first = next.Keys.GetEnumerator())
                {
                    first.MoveNext();
                    for (var here = first.Current; next.TryGetValue(here, out var then); here = then)
                    {
                        loop.Add(here);
                        next.Remove(here);
                    }
                }
                if (loop.Count < Shortest) continue;

                var line = loop.ConvertAll(l => points[places[l][0]]);
                for (int round = 0; round < Smooth; round++)
                {
                    var old = line.ToArray();
                    for (int i = 0; i < old.Length; i++) line[i] = Vector3.Lerp(old[i], (old[(i + 1) % old.Length] + old[(i + old.Length - 1) % old.Length]) / 2, 0.6f);
                }
                var hem = new Hem();
                for (int i = 0; i < loop.Count; i++)
                {
                    foreach (int point in places[loop[i]]) points[point] = line[i];
                    hem.line.Add(line[i]);
                    hem.weights.Add(weights[places[loop[i]][0]]);
                }
                hems.Add(hem);
            }
            mesh.vertices = points;
            return hems;
        }
    }
}
