using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    /// <summary>Import settings for the pictures of the campus: signs, screens, courts and patterns.</summary>
    public class CampusImporter : AssetPostprocessor
    {
        public const string Folder = "Assets/Textures/Campus/";

        public override uint GetVersion() => 1;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (TextureImporter)assetImporter;
            string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            importer.maxTextureSize = 4096;
            PhoneTextures.Limit(importer);
            // The sign sheet is higher than it is wide. Phones can only shrink pictures with sides like 1024 or 2048.
            importer.npotScale = context.selectedBuildTarget == BuildTarget.Android ? TextureImporterNPOTScale.ToNearest : TextureImporterNPOTScale.None;
            importer.anisoLevel = 8;
            if (name.EndsWith("N")) importer.textureType = TextureImporterType.NormalMap;
            if (name.StartsWith("court") || name is "signs" or "pic" or "flags") importer.wrapMode = TextureWrapMode.Clamp;
            if (name is not ("leaf" or "mesh")) return;
            // Far away, thin leaves and wires would disappear without this.
            importer.alphaIsTransparency = importer.mipMapsPreserveCoverage = true;
            importer.alphaTestReferenceValue = 0.4f;
        }
    }
}
