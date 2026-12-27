using GLTFast;
using GLTFast.Logging;
using GLTFast.Materials;
using GLTFast.Schema;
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
            var paint = new Material(Load(from.GetAlphaMode() == MaterialBase.AlphaMode.Opaque ? "Solid" : "Holes")) { name = from.name };
            var pbr = from.PbrMetallicRoughness;
            if (pbr != null)
            {
                paint.color = pbr.BaseColor.gamma;
                Wear("_BaseMap", pbr.BaseColorTexture);
                bool hasMap = pbr.MetallicRoughnessTexture is { index: >= 0 };
                paint.SetFloat("_Metallic", hasMap ? 0 : pbr.metallicFactor);
                paint.SetFloat("_Smoothness", hasMap ? 0.35f : Mathf.Min(0.9f, 1 - pbr.roughnessFactor));
            }
            Wear("_BumpMap", from.NormalTexture);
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
    }
}
