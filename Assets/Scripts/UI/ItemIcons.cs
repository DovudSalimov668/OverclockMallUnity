using System.Collections.Generic;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// Takes a small photo of the 3D model of an item, for the windows. Every kind of item is
    /// photographed once, far below the mall, where nobody sees it.
    /// </summary>
    public class ItemIcons : MonoBehaviour
    {
        const int Size = 128;

        [SerializeField] GameData data;

        readonly Dictionary<string, Texture2D> icons = new();
        PhotoStudio studio;

        public Texture2D Get(Item item)
        {
            if (icons.TryGetValue(item.Id, out var icon)) return icon;
            studio ??= new PhotoStudio(transform, Vector3.down * 500, Size, Size, data.Models.Material);
            return icons[item.Id] = Take(data.Models.GetMesh(item), data.Models.MaterialOf(item));
        }

        Texture2D Take(Mesh mesh, Material material)
        {
            var turn = Quaternion.Euler(0, 0, 32) * Quaternion.Euler(-24, 32, 0);
            studio.Take(mesh, turn, PhotoStudio.Reach(mesh, turn) * 1.04f, material);

            var before = RenderTexture.active;
            RenderTexture.active = studio.Picture;
            var icon = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { name = mesh.name, anisoLevel = 0 };
            icon.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            icon.Apply(true, true);
            RenderTexture.active = before;
            return icon;
        }

        void OnDestroy()
        {
            foreach (var icon in icons.Values) Destroy(icon);
            studio?.Picture.Release();
        }
    }
}
