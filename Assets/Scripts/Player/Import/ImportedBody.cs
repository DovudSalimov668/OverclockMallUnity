using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// Your own model. The cyborg still makes all movements, only invisible, and every bone of your model turns like
    /// the same bone of the cyborg. So every movement of the game works with it. A model without bones stays stiff.
    /// </summary>
    [DefaultExecutionOrder(200)] // after everything that moves the cyborg
    public class ImportedBody : MonoBehaviour
    {
        // From each bone to the next. In the resting pose both must point the same way in both models.
        static readonly (string from, string to)[] Limbs =
        {
            ("upperarm", "lowerarm"), ("lowerarm", "hand"), ("hand", "middle_01"), ("thigh", "calf"), ("calf", "foot"),
            ("thumb_01", "thumb_02"), ("thumb_02", "thumb_03"), ("index_01", "index_02"), ("index_02", "index_03"), ("middle_01", "middle_02"), ("middle_02", "middle_03"),
            ("ring_01", "ring_02"), ("ring_02", "ring_03"), ("pinky_01", "pinky_02"), ("pinky_02", "pinky_03")
        };

        const float WidestThing = 1.1f;

        readonly List<(Transform mine, Transform leader, Quaternion turn)> pairs = new();
        readonly List<(Transform bone, Transform on, Vector3 place)> loose = new(); // feet and hands that don't hang on the leg or arm
        Transform hips, leaderHips, root, hand, middle;
        float legs = 1; // how long the legs are, compared with the cyborg

        public bool HasBones => pairs.Count > 0;
        public Vector3? Palm => hand == null ? null : middle == null ? hand.position : Vector3.Lerp(hand.position, middle.position, 0.75f);

        /// <param name="rest">The bones of the cyborg in the pose of the file, seen from the cyborg</param>
        /// <param name="height">From the feet to the top of the head, in the cyborg's own meters</param>
        public static async Task<ImportedBody> Load(string name, Transform cyborg, Dictionary<string, (Transform bone, Vector3 place, Quaternion turn)> rest, float height)
        {
            var file = await MyModels.Open(name);
            if (file == null || cyborg == null) return null;
            var all = new GameObject("My Model");
            all.transform.SetParent(cyborg, false);
            if (!await file.InstantiateMainSceneAsync(all.transform) || all == null)
            {
                if (all != null) Destroy(all);
                return null;
            }
            foreach (var extra in all.GetComponentsInChildren<Camera>(true)) Destroy(extra.gameObject);
            foreach (var extra in all.GetComponentsInChildren<Light>(true)) Destroy(extra);
            var body = all.AddComponent<ImportedBody>();
            body.root = cyborg;
            body.Fit(rest, height);
            return body;
        }

        void Fit(Dictionary<string, (Transform bone, Vector3 place, Quaternion turn)> rest, float height)
        {
            var skins = GetComponentsInChildren<Renderer>(true);
            foreach (var skin in skins.OfType<SkinnedMeshRenderer>()) skin.updateWhenOffscreen = true; // its size changes with every pose
            var bones = HumanBones.Find(transform);
            Vector3 See(Transform t) => root.InverseTransformPoint(t.position);

            // Turn it to where the cyborg looks. The hips know that: from the left leg to the right one is "right".
            var front = Quaternion.LookRotation(Vector3.Cross(rest["thigh_r"].place - rest["thigh_l"].place, Vector3.up));
            var mine = bones == null ? Quaternion.identity : Quaternion.LookRotation(Vector3.Cross(Vector3.ProjectOnPlane(See(bones["thigh_r"]) - See(bones["thigh_l"]), Vector3.up), Vector3.up));
            transform.localRotation = front * Quaternion.Inverse(mine);

            // As tall as the cyborg, and standing on the floor.
            var (low, high) = Measure(skins);
            float wide = bones == null ? Mathf.Max(high.x - low.x, high.z - low.z) : 0; // a car or a sofa must still fit through a door
            transform.localScale = Vector3.one * Mathf.Min(height / Mathf.Max(0.001f, high.y - low.y), WidestThing / Mathf.Max(0.001f, wide));
            (low, high) = Measure(skins);
            transform.localPosition -= new Vector3((low.x + high.x) / 2, low.y, (low.z + high.z) / 2);
            if (bones == null) return;

            foreach (string side in new[] { "_l", "_r" })
            {
                foreach (var (end, on) in new[] { ("foot", "calf"), ("hand", "lowerarm") })
                    if (bones.TryGetValue(end + side, out var tip) && !tip.IsChildOf(bones[on + side])) loose.Add((tip, bones[on + side], bones[on + side].InverseTransformPoint(tip.position)));
                foreach (var (from, to) in Limbs)
                {
                    if (!bones.TryGetValue(from + side, out var bone) || !bones.TryGetValue(to + side, out var next) || !rest.ContainsKey(from + side) || !rest.ContainsKey(to + side)) continue;
                    var foot = bones["foot" + side];
                    var flat = foot.rotation;
                    Vector3 wanted = root.TransformDirection(rest[to + side].place - rest[from + side].place);
                    bone.rotation = Quaternion.FromToRotation(next.position - bone.position, wanted) * bone.rotation;
                    foot.rotation = flat; // the sole stays on the floor
                }
            }
            foreach (var (name, bone) in bones.OrderBy(b => Depth(b.Value))) // parents first, or a child would be turned twice
                if (rest.TryGetValue(name, out var leader)) pairs.Add((bone, leader.bone, Quaternion.Inverse(root.rotation * leader.turn) * bone.rotation));
            (hips, leaderHips) = (bones["pelvis"], rest["pelvis"].bone);
            legs = See(hips).y / rest["pelvis"].place.y;
            bones.TryGetValue("hand_r", out hand);
            bones.TryGetValue("middle_01_r", out middle);
        }

        static int Depth(Transform bone) => bone.parent == null ? 0 : Depth(bone.parent) + 1;

        // The corners of the whole model in the pose of the file, seen from the cyborg.
        (Vector3 low, Vector3 high) Measure(Renderer[] skins)
        {
            Vector3 low = Vector3.one * 1e6f, high = -low;
            var baked = new Mesh();
            foreach (var skin in skins)
            {
                var (mesh, place) = (baked, skin.transform);
                if (skin is SkinnedMeshRenderer skinned) skinned.BakeMesh(baked, true);
                else if (skin.TryGetComponent<MeshFilter>(out var filter)) mesh = filter.sharedMesh;
                else continue;
                mesh.RecalculateBounds();
                for (int i = 0; i < 8; i++)
                {
                    var corner = mesh.bounds.center + Vector3.Scale(mesh.bounds.extents, new((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    corner = root.InverseTransformPoint(place.TransformPoint(corner));
                    (low, high) = (Vector3.Min(low, corner), Vector3.Max(high, corner));
                }
            }
            Destroy(baked);
            return (low, high);
        }

        void LateUpdate() => Follow();

        /// <summary>Takes over the pose of the cyborg.</summary>
        public void Follow()
        {
            if (!HasBones) return;
            hips.position = root.TransformPoint(root.InverseTransformPoint(leaderHips.position) * legs);
            foreach (var (mine, leader, turn) in pairs) mine.rotation = leader.rotation * turn; // parents are first in the list
            foreach (var (bone, on, place) in loose) bone.position = on.TransformPoint(place);
        }
    }
}
