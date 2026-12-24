using System;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>Small photos of the hairstyles and the headgear, in your colors, for the cards of the customize page.</summary>
    public class LookPhotos : IDisposable
    {
        const int Width = 300, Height = 160;

        readonly CyborgBody model;
        readonly Material itemMaterial;
        readonly RenderTexture[] pictures = new RenderTexture[12];
        PhotoStudio hairStudio, itemStudio;

        public LookPhotos(CyborgBody model, Material itemMaterial) => (this.model, this.itemMaterial) = (model, itemMaterial);

        /// <summary>Null if there is nothing to see, for example for "bald".</summary>
        public Texture Take(LookPart part, int number)
        {
            Mesh mesh;
            Quaternion turn = Quaternion.Euler(-6, 28, 0);
            PhotoStudio studio;
            bool isGear = part == LookPart.HeadGear;
            if (isGear)
            {
                if (number == 0) return null;
                mesh = CyborgParts.Gear(CharacterLook.Of(part)[number].name, CharacterLook.Now(LookPart.Metal).color, CharacterLook.Now(LookPart.Glow).color);
                studio = itemStudio ??= new PhotoStudio(null, Vector3.down * 420, Width * 2, Height * 2, itemMaterial);
            }
            else
            {
                if (model.Sample(part, number) is not { } sample) return null;
                mesh = sample.mesh;
                turn *= sample.turn;
                studio = hairStudio ??= new PhotoStudio(null, Vector3.down * 440, Width * 2, Height * 2, model.HairPaint);
            }
            studio.Take(mesh, turn, PhotoStudio.Reach(mesh, turn, (float)Width / Height) * 1.04f);
            if (isGear) UnityEngine.Object.Destroy(mesh);
            if (pictures[number] == null) pictures[number] = new RenderTexture(Width, Height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(studio.Picture, pictures[number]);
            return pictures[number];
        }

        public void Dispose()
        {
            hairStudio?.Picture.Release();
            itemStudio?.Picture.Release();
            foreach (var picture in pictures) if (picture != null) picture.Release();
        }
    }
}
