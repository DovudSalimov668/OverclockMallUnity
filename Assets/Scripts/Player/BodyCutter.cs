using System;
using System.Collections.Generic;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// Cuts pieces out of a character's skin, for example a jacket: the same shape, a little bigger
    /// and smoother, and it bends with the same bones. All places are in the space of the character.
    /// </summary>
    public class BodyCutter
    {
        readonly Transform root;
        readonly Vector3[] points, original;
        readonly Vector2[] uvs;
        readonly BoneWeight[] weights;
        readonly int[] triangles, places;
        readonly string[] boneOf;
        readonly int placeCount;

        public Transform[] Bones { get; }
        /// <summary>How the bones stand before the character moves.</summary>
        public Matrix4x4[] Rest { get; }
        public Vector3[] Points => points;
        /// <summary>For a body of another shape: where a point (on this bone) would be on the usual one.</summary>
        public Func<Vector3, string, Vector3> Usual { get; set; }

        /// <param name="more">Bones the skin doesn't have, for cloth that swings</param>
        /// <param name="reshape">Where a point goes if you changed the form of the body. The cuts stay at the old places</param>
        public BodyCutter(Transform root, SkinnedMeshRenderer skin, Func<Vector3, BoneWeight, Vector3> reshape, params Transform[] more)
        {
            this.root = root;
            var mesh = skin.sharedMesh;
            Bones = new Transform[skin.bones.Length + more.Length];
            skin.bones.CopyTo(Bones, 0);
            more.CopyTo(Bones, skin.bones.Length);
            var place = root.worldToLocalMatrix * Bones[0].localToWorldMatrix * mesh.bindposes[0];
            points = mesh.vertices;
            for (int i = 0; i < points.Length; i++) points[i] = place.MultiplyPoint3x4(points[i]);
            (uvs, weights, triangles) = (mesh.uv, mesh.boneWeights, mesh.triangles);
            Rest = Array.ConvertAll(Bones, b => b.worldToLocalMatrix * root.localToWorldMatrix);
            original = (Vector3[])points.Clone();
            if (reshape != null) for (int i = 0; i < points.Length; i++) points[i] = reshape(points[i], weights[i]);
            boneOf = Array.ConvertAll(weights, w => Bones[w.boneIndex0].name);

            // Where two pictures meet, a mesh has several points at the same place. They must move together.
            places = new int[points.Length];
            var known = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < points.Length; i++)
            {
                var key = Vector3Int.RoundToInt(points[i] * 5000);
                if (!known.TryGetValue(key, out places[i])) known[key] = places[i] = known.Count;
            }
            placeCount = known.Count;
        }

        /// <summary>Hangs the points on other bones. The pieces are still cut by the old ones.</summary>
        public void Hang(Func<Vector3, string, BoneWeight, BoneWeight> change)
        {
            for (int i = 0; i < weights.Length; i++) weights[i] = change(original[i], boneOf[i], weights[i]);
        }

        /// <param name="belongs">Tells for a place and its bone if it is part of the piece</param>
        /// <param name="thick">How far the piece stands off the skin, in meters</param>
        /// <param name="smooth">How often it is smoothed. Cloth doesn't show every muscle.</param>
        public Mesh Cut(string name, Func<Vector3, string, bool> belongs, float thick = 0, int smooth = 0)
        {
            var kept = new List<int>();
            for (int i = 0; i < triangles.Length; i += 3)
                if (Has(triangles[i]) && Has(triangles[i + 1]) && Has(triangles[i + 2]))
                    for (int k = 0; k < 3; k++) kept.Add(triangles[i + k]);
            bool Has(int i) => belongs(Usual == null ? original[i] : Usual(original[i], boneOf[i]), boneOf[i]);

            var spots = new Vector3[placeCount];
            for (int i = 0; i < points.Length; i++) spots[places[i]] = points[i];
            for (int round = 0; round < smooth; round++) Smooth(spots, kept);

            var normals = new Vector3[placeCount];
            for (int i = 0; i < kept.Count; i += 3)
            {
                int a = places[kept[i]], b = places[kept[i + 1]], c = places[kept[i + 2]];
                var normal = Vector3.Cross(spots[b] - spots[a], spots[c] - spots[a]);
                normals[a] += normal;
                normals[b] += normal;
                normals[c] += normal;
            }

            // Only the points that are used.
            var number = new Dictionary<int, int>();
            var (outPoints, outNormals, outUvs, outWeights) = (new List<Vector3>(), new List<Vector3>(), new List<Vector2>(), new List<BoneWeight>());
            for (int i = 0; i < kept.Count; i++)
            {
                int old = kept[i];
                if (!number.TryGetValue(old, out int now))
                {
                    number[old] = now = outPoints.Count;
                    var normal = normals[places[old]].normalized;
                    outPoints.Add(spots[places[old]] + normal * thick);
                    outNormals.Add(normal);
                    outUvs.Add(uvs[old]);
                    outWeights.Add(weights[old]);
                }
                kept[i] = now;
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(outPoints);
            mesh.SetNormals(outNormals);
            mesh.SetUVs(0, outUvs);
            mesh.SetTriangles(kept, 0);
            mesh.RecalculateTangents();
            mesh.boneWeights = outWeights.ToArray();
            mesh.bindposes = Rest;
            return mesh;
        }

        // Every point goes halfway to the middle of its neighbors.
        void Smooth(Vector3[] spots, List<int> kept)
        {
            var sum = new Vector3[placeCount];
            var count = new int[placeCount];
            for (int i = 0; i < kept.Count; i++)
            {
                int a = places[kept[i]], b = places[kept[i - i % 3 + (i + 1) % 3]];
                sum[a] += spots[b];
                sum[b] += spots[a];
                count[a]++;
                count[b]++;
            }
            for (int i = 0; i < placeCount; i++)
                if (count[i] > 0) spots[i] = Vector3.Lerp(spots[i], sum[i] / count[i], 0.5f);
        }

        /// <summary>Puts a mesh on the bones.</summary>
        public SkinnedMeshRenderer Wear(Mesh mesh, Material material)
        {
            var piece = new GameObject(mesh.name).AddComponent<SkinnedMeshRenderer>();
            piece.transform.SetParent(root, false);
            piece.gameObject.layer = root.gameObject.layer;
            mesh.RecalculateBounds();
            (piece.bones, piece.rootBone, piece.sharedMesh, piece.sharedMaterial) = (Bones, Bones[0], mesh, material);
            piece.updateWhenOffscreen = true; // the box around it follows the arms and legs
            return piece;
        }
    }
}
