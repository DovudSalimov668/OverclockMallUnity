using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// Finds the bones of a human in any model. Every program has other names for them: "mixamorig:LeftUpLeg",
    /// "J_Bip_L_UpperLeg", "thigh.L" and "Bip01 L Thigh" are all the same bone.
    /// </summary>
    public static class HumanBones
    {
        // Our own name of each bone, and what others call it. Sides are cut off first.
        static readonly (string own, string[] others)[] Middle =
        {
            ("pelvis", new[] { "hips", "pelvis", "hip" }), ("spine_01", new[] { "spine", "spine01", "spine1", "spine0", "waist" }),
            ("spine_02", new[] { "chest", "spine02", "spine2" }), ("spine_03", new[] { "upperchest", "spine03", "spine3" }), ("neck_01", new[] { "neck", "neck01", "neck1" }), ("Head", new[] { "head" })
        };
        static readonly (string own, string[] others)[] Sides =
        {
            ("clavicle", new[] { "shoulder", "clavicle", "collar" }), ("upperarm", new[] { "upperarm", "arm", "uparm" }), ("lowerarm", new[] { "lowerarm", "forearm", "elbow" }), ("hand", new[] { "hand", "wrist" }),
            ("thigh", new[] { "upperleg", "upleg", "thigh" }), ("calf", new[] { "lowerleg", "leg", "calf", "shin", "knee" }), ("foot", new[] { "foot", "ankle" }), ("ball", new[] { "toebase", "toes", "toe", "ball", "toe0" })
        };
        static readonly string[] Needed = { "pelvis", "Head", "upperarm_l", "upperarm_r", "lowerarm_l", "lowerarm_r", "thigh_l", "thigh_r", "calf_l", "calf_r", "foot_l", "foot_r" };

        static readonly Regex Prefix = new(@"^mixamorig\d*[\s:_|.-]*|^(armature|character\d*|bip\d+|bip|jbip[clr]?|def|org|rig|cc_base)(?=[^a-z]|$)[\s:_|.-]*", RegexOptions.IgnoreCase);

        /// <summary>Our names and the bones of the model, or null if it has no human skeleton.</summary>
        public static Dictionary<string, Transform> Find(Transform root)
        {
            var found = new Dictionary<string, Transform>();
            foreach (var bone in root.GetComponentsInChildren<Transform>(true)) // parents come before their children
            {
                var (name, side) = Split(bone.name);
                string own = side == null ? Look(Middle, name) : (Look(Sides, name) ?? Finger(name)) is { } part ? part + side : null;
                if (own != null) found.TryAdd(own, bone);
            }
            // Some skeletons have no bone for the hips. Then it is the one that carries both legs.
            if (!found.ContainsKey("pelvis") && found.TryGetValue("thigh_l", out var left) && found.TryGetValue("thigh_r", out var right))
            {
                var hips = left.parent;
                while (hips != null && !right.IsChildOf(hips)) hips = hips.parent;
                if (hips != null && hips != root) found["pelvis"] = hips;
            }
            return Needed.All(found.ContainsKey) ? found : null;
        }

        // "handindex1", "index01", "findex01" and "indexproximal" are all index_01.
        // 3ds Max counts: "finger1" is index_01, "finger11" index_02 and "finger12" index_03. The thumb is 0.
        static string Finger(string name)
        {
            var counted = Regex.Match(name, "^finger([0-4])([12]?)$");
            if (counted.Success)
                return new[] { "thumb", "index", "middle", "ring", "pinky" }[counted.Groups[1].Value[0] - '0'] + (counted.Groups[2].Value switch { "1" => "_02", "2" => "_03", _ => "_01" });
            var match = Regex.Match(name, "^(?:hand|f)?(thumb|index|middle|ring|pinky|little)(?:finger)?0?(1|2|3|proximal|intermediate|distal)$");
            if (!match.Success) return null;
            string which = match.Groups[1].Value == "little" ? "pinky" : match.Groups[1].Value;
            return which + "_0" + match.Groups[2].Value switch { "proximal" => "1", "intermediate" => "2", "distal" => "3", var number => number };
        }

        static string Look((string own, string[] others)[] list, string name) => list.FirstOrDefault(b => b.others.Contains(name)).own;

        // "mixamorig:LeftUpLeg" becomes "upleg" and "_l".
        static (string name, string side) Split(string full)
        {
            string name = Regex.Replace(full, "^J_Bip_[CLR]_", m => m.Value[6] == 'C' ? "" : m.Value[6] + "_"); // VRM
            for (int i = 0; i < 2; i++) name = Prefix.Replace(name, "");
            string side = null;
            foreach (var (pattern, end) in new[] { (@"^left|left$|^L[\s_.-]|[\s_.-]L$", "_l"), (@"^right|right$|^R[\s_.-]|[\s_.-]R$", "_r") })
            {
                var match = Regex.Match(name, pattern, RegexOptions.IgnoreCase);
                if (!match.Success) continue;
                (name, side) = (name.Remove(match.Index, match.Length), end);
                break;
            }
            return (Regex.Replace(name, @"[\s:_|.-]", "").ToLowerInvariant(), side);
        }
    }
}
