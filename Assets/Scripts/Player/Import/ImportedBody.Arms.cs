using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace OverclockMall
{
    // Seen through your own eyes there are only the two arms of your model.
    public partial class ImportedBody
    {
        static readonly string[] Knuckles = { "index_01", "middle_01", "ring_01", "pinky_01" };

        // One arm of your model, the bones around its palm, and the same bones of the cyborg.
        readonly List<(Transform arm, Vector3 home, Transform[] palm, Transform[] leaderPalm)> reaches = new();
        readonly Dictionary<Renderer, (Mesh whole, Mesh arms)> pieces = new();
        readonly HashSet<Renderer> stiffArms = new(); // of a robot made of stiff parts
        readonly List<Mesh> cut = new();
        Transform[] rightPalm;
        bool onlyArms;

        public bool HasArms { get; private set; }

        void CutArms(Dictionary<string, Transform> bones, Dictionary<string, (Transform bone, Vector3 place, Quaternion turn)> rest)
        {
            var arms = new HashSet<Transform>();
            foreach (string side in new[] { "_l", "_r" })
            {
                foreach (string part in new[] { "upperarm", "lowerarm", "hand" })
                    if (bones.TryGetValue(part + side, out var bone)) arms.UnionWith(bone.GetComponentsInChildren<Transform>(true));
                // Some robots have fingers but no hand, others a hand without fingers.
                bool Has(string name) => bones.ContainsKey(name + side) && rest.ContainsKey(name + side);
                string[] palm = Has("hand") && Has("middle_01") ? new[] { "hand", "middle_01" } : Has("hand") ? new[] { "hand" } : Knuckles.Where(Has).ToArray();
                if (palm.Length == 0) continue;
                var arm = bones["upperarm" + side];
                reaches.Add((arm, arm.localPosition, palm.Select(p => bones[p + side]).ToArray(), palm.Select(p => rest[p + side].bone).ToArray()));
                if (side == "_r") rightPalm = reaches[^1].palm;
            }
            foreach (var part in GetComponentsInChildren<Renderer>(true))
            {
                if (!part.enabled) continue;
                if (part is SkinnedMeshRenderer { sharedMesh: { isReadable: true } } skin) pieces[part] = (skin.sharedMesh, OnlyArms(skin, arms));
                else pieces[part] = (null, null);
                if (part is MeshRenderer && arms.Contains(part.transform)) stiffArms.Add(part);
                if (pieces[part].arms != null || stiffArms.Contains(part)) HasArms = true;
            }
        }

        // The same mesh, without every triangle that doesn't hang on an arm. Null if nothing is left.
        Mesh OnlyArms(SkinnedMeshRenderer skin, HashSet<Transform> armBones)
        {
            var mesh = skin.sharedMesh;
            bool[] isArmBone = skin.bones.Select(b => b != null && armBones.Contains(b)).ToArray();
            var weights = mesh.boneWeights;
            if (weights.Length == 0) return null;
            bool[] isArm = weights.Select(w =>
            {
                float arm = 0;
                foreach (var (bone, much) in new[] { (w.boneIndex0, w.weight0), (w.boneIndex1, w.weight1), (w.boneIndex2, w.weight2), (w.boneIndex3, w.weight3) })
                    if (much > 0 && isArmBone[bone]) arm += much;
                return arm > 0.5f;
            }).ToArray();
            var kept = new List<int>[mesh.subMeshCount]; // every part keeps its own material
            for (int part = 0; part < kept.Length; part++)
            {
                kept[part] = new List<int>();
                if (mesh.GetTopology(part) != MeshTopology.Triangles) continue;
                int[] all = mesh.GetTriangles(part);
                for (int i = 0; i < all.Length; i += 3)
                    if (isArm[all[i]] && isArm[all[i + 1]] && isArm[all[i + 2]]) kept[part].AddRange(new[] { all[i], all[i + 1], all[i + 2] });
            }
            if (kept.All(k => k.Count == 0)) return null;
            var arms = Instantiate(mesh);
            for (int part = 0; part < kept.Length; part++) arms.SetTriangles(kept[part], part);
            cut.Add(arms);
            return arms;
        }

        public void ShowOnlyArms(bool only)
        {
            onlyArms = only && HasArms;
            foreach (var (part, (whole, arms)) in pieces)
            {
                part.enabled = !onlyArms || arms != null || stiffArms.Contains(part);
                part.shadowCastingMode = onlyArms ? ShadowCastingMode.Off : ShadowCastingMode.On;
                if (part is SkinnedMeshRenderer skin && whole != null) skin.sharedMesh = onlyArms && arms != null ? arms : whole;
            }
            foreach (var reach in reaches) reach.arm.localPosition = reach.home;
        }

        // Your model has other arms than the cyborg. But the weapon is in the cyborg's hand, so each arm moves until the palms meet.
        void ReachPalms()
        {
            foreach (var (arm, home, palm, leaderPalm) in reaches)
            {
                arm.localPosition = home;
                PutLoose();
                arm.position += Center(leaderPalm) - Center(palm);
            }
            PutLoose();
        }

        // From the wrist to the middle finger, the palm is nearer to the finger.
        static Vector3 Center(Transform[] palm)
        {
            if (palm.Length == 2) return Vector3.Lerp(palm[0].position, palm[1].position, 0.75f);
            var sum = Vector3.zero;
            foreach (var bone in palm) sum += bone.position;
            return sum / palm.Length;
        }

        void OnDestroy()
        {
            foreach (var mesh in cut) Destroy(mesh);
        }
    }
}
