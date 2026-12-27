using System.Collections.Generic;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// Weapons that are real scanned or sculpted models with their own photos, not built by our code. The tool
    /// "Overclock Mall > Make Real Weapons" turns them all the same way: the tip points to +x, the sharp side to +y.
    /// </summary>
    public static class RealWeapons
    {
        public const string Folder = "RealWeapons/";

        static readonly Dictionary<string, (Mesh mesh, Material material)> known = new();

        /// <summary>Null if this shape has no real model.</summary>
        public static Mesh Mesh(string shape) => Find(shape).mesh;
        public static Material Material(string shape) => Find(shape).material;

        static (Mesh mesh, Material material) Find(string shape)
        {
            if (string.IsNullOrEmpty(shape)) return default;
            if (known.TryGetValue(shape, out var found) && (found.mesh != null || ReferenceEquals(found.mesh, null))) return found;
            return known[shape] = (Resources.Load<Mesh>(Folder + shape + " mesh"), Resources.Load<Material>(Folder + shape));
        }
    }
}
