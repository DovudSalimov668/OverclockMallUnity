using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OverclockMall
{
    // Long hair and the bottom of the jacket swing. All numbers are meters on the standing character; it looks along -z.
    public partial class CyborgBody
    {
        const float JacketTop = 1.09f, JacketEnd = 0.915f;
        static readonly Vector3[] Around = { Vector3.back, Vector3.left, Vector3.forward, Vector3.right };

        SoftBones soft;
        int firstJacketBone;

        // Before the cutter takes the list of bones: four more, around the hips.
        Transform[] JacketBones()
        {
            var hips = skin.bones.First(b => b.name == "pelvis");
            return Around.Select(way => soft.Add("Jacket " + way, transform, hips, way * 0.13f + Vector3.up * JacketTop, way * 0.14f + Vector3.up * JacketEnd, way, 260, 13, 1.6f, 15)).ToArray();
        }

        // The lower a point of the cloth is, the more it follows the new bones.
        void SoftenJacket(Mesh mesh)
        {
            var points = mesh.vertices;
            var weights = mesh.boneWeights;
            for (int i = 0; i < points.Length; i++)
            {
                var p = points[i];
                if (p.y > JacketTop || Mathf.Abs(p.x) > 0.3f) continue; // an arm hangs beside it
                float share = Mathf.SmoothStep(0, 0.9f, Mathf.InverseLerp(JacketTop, JacketEnd, p.y));
                var way = new Vector3(p.x, 0, p.z).normalized;
                int a = Enumerable.Range(0, 4).OrderByDescending(n => Vector3.Dot(way, Around[n])).First();
                int b = Enumerable.Range(0, 4).Where(n => n != a).OrderByDescending(n => Vector3.Dot(way, Around[n])).First();
                float toA = Mathf.Pow(Vector3.Dot(way, Around[a]), 2);
                weights[i] = Mix(weights[i], share, firstJacketBone + a, firstJacketBone + b, toA);
            }
            mesh.boneWeights = weights;
        }

        // The two strongest old bones keep the rest.
        static BoneWeight Mix(BoneWeight old, float share, int a, int b, float toA)
        {
            float rest = Mathf.Max(1e-4f, old.weight0 + old.weight1);
            return new()
            {
                boneIndex0 = old.boneIndex0, weight0 = old.weight0 / rest * (1 - share), boneIndex1 = old.boneIndex1, weight1 = old.weight1 / rest * (1 - share),
                boneIndex2 = a, weight2 = share * toA, boneIndex3 = b, weight3 = share * (1 - toA)
            };
        }

        // Long hair and buns are stiff models on the head. Here they get bones: one at the back and one on each side.
        void SoftenHair()
        {
            for (int number = 2; number < hairs.Length; number++)
            {
                var hair = hairs[number].transform;
                if (!hair.TryGetComponent<MeshFilter>(out var filter) || !hair.TryGetComponent<MeshRenderer>(out var stiff)) continue;
                bool isLong = number == 2;
                var mesh = Instantiate(filter.sharedMesh);
                meshes.Add(mesh);
                var toBody = transform.worldToLocalMatrix * hair.localToWorldMatrix;
                Transform Lock(string name, Vector3 top, Vector3 tip, Vector3 outward) =>
                    soft.Add(name, transform, hair, top, tip, outward, isLong ? 170 : 320, isLong ? 9 : 11, isLong ? 1.5f : 0.6f, isLong ? 24 : 9);
                var bones = new List<Transform>
                {
                    hair, Lock("Hair Back", new(0, 1.68f, 0.09f), new(0, 1.49f, 0.12f), Vector3.forward),
                    Lock("Hair Left", new(-0.08f, 1.68f, 0.02f), new(-0.1f, 1.49f, 0.02f), Vector3.left), Lock("Hair Right", new(0.08f, 1.68f, 0.02f), new(0.1f, 1.49f, 0.02f), Vector3.right)
                };
                mesh.boneWeights = System.Array.ConvertAll(mesh.vertices, v =>
                {
                    var p = toBody.MultiplyPoint3x4(v);
                    float share = isLong ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.68f, 1.49f, p.y)) : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.085f, 0.13f, Mathf.Abs(p.x)));
                    float side = isLong ? Mathf.InverseLerp(0.02f, 0.09f, Mathf.Abs(p.x)) : 1;
                    return new BoneWeight { boneIndex0 = 0, weight0 = 1 - share, boneIndex1 = 1, weight1 = share * (1 - side), boneIndex2 = p.x < 0 ? 2 : 3, weight2 = share * side };
                });
                mesh.bindposes = bones.Select(b => b.worldToLocalMatrix * hair.localToWorldMatrix).ToArray();
                bool wasOn = stiff.enabled;
                var (paint, shadows) = (stiff.sharedMaterial, stiff.shadowCastingMode);
                DestroyImmediate(stiff); // one object can only have one renderer
                var renderer = hair.gameObject.AddComponent<SkinnedMeshRenderer>();
                (renderer.bones, renderer.rootBone, renderer.sharedMesh, renderer.sharedMaterial) = (bones.ToArray(), hair, mesh, paint);
                (renderer.updateWhenOffscreen, renderer.shadowCastingMode, renderer.enabled) = (true, shadows, wasOn);
            }
        }
    }
}
