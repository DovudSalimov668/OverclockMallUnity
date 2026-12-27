using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace OverclockMall
{
    // Seen through your own eyes there are only two arms: your head and jacket would be in the way.
    public partial class CyborgBody
    {
        static readonly string[] ArmBones = { "upperarm", "lowerarm", "hand", "thumb", "index", "middle", "ring", "pinky" };

        readonly Dictionary<Renderer, (Mesh whole, Mesh arms)> pieces = new();

        void CutArms()
        {
            foreach (var part in GetComponentsInChildren<Renderer>())
            {
                if (!part.enabled) continue;
                var whole = (part as SkinnedMeshRenderer)?.sharedMesh;
                pieces[part] = (whole, whole == null || !whole.isReadable ? null : OnlyArms((SkinnedMeshRenderer)part));
            }
        }

        // The same mesh, without every triangle that doesn't hang on an arm. Null if nothing is left.
        Mesh OnlyArms(SkinnedMeshRenderer part)
        {
            bool[] isArm = part.bones.Select(b => ArmBones.Any(b.name.StartsWith)).ToArray();
            var weights = part.sharedMesh.boneWeights;
            int[] all = part.sharedMesh.triangles;
            var kept = new List<int>();
            for (int i = 0; i < all.Length; i += 3)
                if (isArm[weights[all[i]].boneIndex0] && isArm[weights[all[i + 1]].boneIndex0] && isArm[weights[all[i + 2]].boneIndex0])
                    kept.AddRange(new[] { all[i], all[i + 1], all[i + 2] });
            if (kept.Count == 0) return null;
            var arms = Instantiate(part.sharedMesh);
            arms.subMeshCount = 1;
            arms.SetTriangles(kept, 0);
            meshes.Add(arms);
            return arms;
        }

        /// <summary>True: only the arms, for the view through your own eyes.</summary>
        public void ShowOnlyArms(bool only)
        {
            onlyArms = only;
            ShowGuest();
            foreach (var (part, (whole, arms)) in pieces)
            {
                part.enabled = !only || arms != null;
                part.shadowCastingMode = only ? ShadowCastingMode.Off : ShadowCastingMode.On;
                if (part is SkinnedMeshRenderer skinned && whole != null) skinned.sharedMesh = only && arms != null ? arms : whole;
            }
        }
    }
}
