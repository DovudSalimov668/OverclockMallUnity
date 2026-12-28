using GLTFast;
using GLTFast.Logging;
using GLTFast.Materials;
using GLTFast.Schema;
using System.Collections.Generic;
using UnityEngine;
using Material = UnityEngine.Material;

namespace OverclockMall
{
    /// <summary>
    /// Gives an imported model the same kind of materials as the rest of the game. They are copies of two files in
    /// Resources, so their shaders are also in the finished program.
    /// </summary>
    public class ModelPaint : IMaterialGenerator
    {
        static Material Load(string name) => Resources.Load<Material>("ImportedModel/" + name);

        public Material GetDefaultMaterial(bool pointsSupport = false) => new(Load("Solid"));
        public void SetLogger(ICodeLogger logger) { }

        public Material GenerateMaterial(MaterialBase from, IGltfReadable file, bool pointsSupport = false)
        {
            // Half-transparent parts are drawn with holes: that is what hair and eyelashes need.
            var pbr = from.PbrMetallicRoughness;
            var shine = pbr == null ? null : Shine(pbr, file);
            string kind = (from.GetAlphaMode() == MaterialBase.AlphaMode.Opaque ? "Solid" : "Holes") + (shine != null || Glows(from) ? " Shiny" : "");
            var paint = new Material(Load(kind)) { name = from.name };
            if (pbr != null)
            {
                paint.color = pbr.BaseColor.gamma;
                Wear("_BaseMap", pbr.BaseColorTexture);
                if (shine != null)
                {
                    Wear("_MetallicGlossMap", pbr.MetallicRoughnessTexture);
                    paint.SetTexture("_MetallicGlossMap", shine);
                    paint.SetFloat("_Smoothness", 0.95f); // a perfect mirror looks wrong
                }
                else if (Glows(from)) // these materials always read a picture, so they get one with a single color
                {
                    paint.SetTexture("_MetallicGlossMap", Plain(pbr.metallicFactor, 1 - pbr.roughnessFactor));
                    paint.SetFloat("_Smoothness", 0.95f);
                }
                else
                {
                    paint.SetFloat("_Metallic", pbr.metallicFactor);
                    paint.SetFloat("_Smoothness", Mathf.Min(0.9f, 1 - pbr.roughnessFactor));
                }
            }
            // Real glass needs to be drawn after everything else. Dark and shiny looks close enough, like the windows of a car.
            if (from.Extensions?.KHR_materials_transmission is { transmissionFactor: > 0.3f })
            {
                paint.color = Color.Lerp(Color.black, paint.color, 0.06f);
                paint.SetFloat("_Smoothness", 0.95f);
            }
            // Unity repeats all pictures of a material equally often. So the color decides, or the bumps if there is only one color.
            bool hasColors = pbr?.BaseColorTexture is { index: >= 0 }, hasBumps = from.NormalTexture is { index: >= 0 };
            if (hasBumps && (!hasColors || (Repeat(from.NormalTexture) - Repeat(pbr.BaseColorTexture)).magnitude < 0.01f))
            {
                Wear("_BumpMap", from.NormalTexture);
                paint.SetFloat("_BumpScale", from.NormalTexture.scale);
            }
            else paint.SetFloat("_BumpScale", 0); // bumps of the wrong size look worse than none
            var repeat = hasColors ? Repeat(pbr.BaseColorTexture) : hasBumps ? Repeat(from.NormalTexture) : Vector2.one;
            if (repeat != Vector2.one)
            {
                bool isFlipped = paint.mainTextureScale.y < 0;
                paint.mainTextureScale = new Vector2(repeat.x, isFlipped ? -repeat.y : repeat.y);
                if (isFlipped) paint.mainTextureOffset = Vector2.up;
            }
            if (Glows(from))
            {
                paint.SetColor("_EmissionColor", from.Emissive);
                Wear("_EmissionMap", from.EmissiveTexture);
            }
            if (from.doubleSided) paint.SetFloat("_Cull", 0);
            if (from.GetAlphaMode() == MaterialBase.AlphaMode.Mask) paint.SetFloat("_Cutoff", from.alphaCutoff);
            return paint;

            void Wear(string slot, TextureInfoBase info)
            {
                if (info == null || info.index < 0 || file.GetTexture(info.index) is not { } picture) return;
                paint.SetTexture(slot, picture);
                if (!file.IsTextureYFlipped(info.index)) return;
                paint.SetTextureScale(slot, new Vector2(1, -1));
                paint.SetTextureOffset(slot, Vector2.up);
            }
        }

        static Vector2 Repeat(TextureInfoBase info) => info?.Extensions?.KHR_texture_transform is { scale: { Length: 2 } times } ? new(times[0], times[1]) : Vector2.one;

        static bool Glows(MaterialBase from) => from.Emissive.maxColorComponent > 0.01f;

        // Several materials often share one picture.
        readonly Dictionary<(int, float, float), Texture2D> shines = new();

        // The picture that says where the model is metal and where it is smooth, in the order Unity wants. Null: it has none.
        Texture2D Shine(PbrMetallicRoughnessBase pbr, IGltfReadable file)
        {
            if (pbr.MetallicRoughnessTexture is not { index: >= 0 } info || file.GetTexture(info.index) is not { } picture) return null;
            var key = (info.index, pbr.metallicFactor, pbr.roughnessFactor);
            if (shines.TryGetValue(key, out var done)) return done;
            var tool = new Material(Resources.Load<Shader>("ImportedModel/Shine"));
            tool.SetFloat("_Metal", pbr.metallicFactor);
            tool.SetFloat("_Rough", pbr.roughnessFactor);
            var (width, height) = (Mathf.Min(picture.width, 2048), Mathf.Min(picture.height, 2048));
            var canvas = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Graphics.Blit(picture, canvas, tool);
            var before = RenderTexture.active;
            RenderTexture.active = canvas;
            var result = new Texture2D(width, height, TextureFormat.RGBA32, true, true) { name = picture.name + " shine", anisoLevel = 4 };
            result.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            result.Apply(true, true);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(canvas);
            Object.Destroy(tool);
            return shines[key] = result;
        }

        static Texture2D Plain(float metal, float smooth)
        {
            var picture = new Texture2D(1, 1, TextureFormat.RGBA32, false, true);
            picture.SetPixel(0, 0, new Color(metal, 0, 0, smooth));
            picture.Apply();
            return picture;
        }
    }
}
