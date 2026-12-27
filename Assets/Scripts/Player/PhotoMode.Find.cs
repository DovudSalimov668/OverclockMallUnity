using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OverclockMall
{
    // Finds every texture on your character, for the list in the photo mode.
    public partial class PhotoMode
    {
        class Picture
        {
            public Texture2D texture;
            public string name, what;
            public float kind; // how the shader has to unpack it
            public bool isCopy;
            public readonly SortedSet<string> parts = new();
        }

        readonly List<Picture> pictures = new();

        void FindPictures()
        {
            ForgetPictures();
            foreach (var part in view.GetComponentsInChildren<Renderer>())
            {
                if (!part.enabled || part.forceRenderingOff) continue;
                foreach (var material in part.sharedMaterials)
                {
                    if (material == null) continue;
                    foreach (string slot in material.GetTexturePropertyNames())
                    {
                        var texture = material.GetTexture(slot);
                        // Smaller ones only fill an empty place.
                        if (texture is Texture2D flat && flat.width > 4) Add(flat, flat.name, slot, part.name);
                        else if (texture is Texture2DArray stack)
                            foreach (int layer in LayersOf(part, stack.depth))
                                if (Copy(stack, layer) is { } copy) Add(copy, $"{stack.name} {(Surface)layer}", slot, part.name, true);
                    }
                }
            }
        }

        void Add(Texture2D texture, string name, string slot, string part, bool isCopy = false)
        {
            foreach (var (what, kind) in KindsOf(slot))
            {
                var known = pictures.Find(p => p.name == name && p.what == what && (isCopy || p.texture == texture));
                if (known == null) pictures.Add(known = new() { texture = texture, name = name, what = what, kind = kind, isCopy = isCopy });
                else if (isCopy && known.texture != texture) Destroy(texture);
                known.parts.Add(part);
            }
        }

        // One mask holds two pictures: where it is metal and where it is smooth.
        static (string what, float kind)[] KindsOf(string slot)
        {
            bool Has(params string[] words) => words.Any(w => slot.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0);
            if (Has("bump", "normal")) return new[] { ("BUMPS", 1f) };
            if (Has("metal", "mask")) return new[] { ("METAL (WHITE)", 2f), ("SMOOTH (WHITE)", 3f) };
            if (Has("occlusion")) return new[] { ("SHADOWS IN THE CORNERS", 4f) };
            return new[] { (Has("emi", "glow") ? "GLOW" : "COLOR", 0f) };
        }

        // The machine parts take their pictures from one big stack. The mesh says from which layers.
        static IEnumerable<int> LayersOf(Renderer part, int most)
        {
            var mesh = part is SkinnedMeshRenderer skin ? skin.sharedMesh : part.TryGetComponent<MeshFilter>(out var filter) ? filter.sharedMesh : null;
            if (mesh == null || !mesh.isReadable) return Enumerable.Empty<int>();
            var places = new List<Vector3>();
            mesh.GetUVs(0, places);
            return places.Select(p => Mathf.RoundToInt(p.z)).Where(l => l >= 0 && l < most).Distinct().OrderBy(l => l).ToArray();
        }

        static Texture2D Copy(Texture2DArray stack, int layer)
        {
            if ((SystemInfo.copyTextureSupport & UnityEngine.Rendering.CopyTextureSupport.DifferentTypes) == 0) return null;
            var flags = stack.mipmapCount > 1 ? UnityEngine.Experimental.Rendering.TextureCreationFlags.MipChain : UnityEngine.Experimental.Rendering.TextureCreationFlags.None;
            var copy = new Texture2D(stack.width, stack.height, stack.graphicsFormat, stack.mipmapCount, flags);
            for (int mip = 0; mip < stack.mipmapCount; mip++) Graphics.CopyTexture(stack, layer, mip, copy, 0, mip);
            return copy;
        }

        void ForgetPictures()
        {
            foreach (var texture in pictures.Where(p => p.isCopy).Select(p => p.texture).Distinct()) Destroy(texture);
            pictures.Clear();
        }
    }
}
