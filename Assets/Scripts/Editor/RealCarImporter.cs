using UnityEditor;

namespace OverclockMall.EditorTools
{
    /// <summary>Settings for the realistic cars in Assets/ThirdParty/Cars/Real.</summary>
    public class RealCarImporter : AssetPostprocessor
    {
        public const string Folder = "Assets/ThirdParty/Cars/Real/";

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (ModelImporter)assetImporter;
            importer.isReadable = true; // the wheels are cut out of the body
            importer.importAnimation = false;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (TextureImporter)assetImporter;
            importer.maxTextureSize = 2048;
            PhoneTextures.Limit(importer);
            // In the concept car these pictures are bumps, see materials.json.
            bool isBump = assetPath.EndsWith("normal.jpg") || assetPath.Contains("/Concept/") && System.IO.Path.GetFileNameWithoutExtension(assetPath) is "image0" or "image4" or "image5" or "image7" or "image9" or "image11" or "image12";
            if (isBump) importer.textureType = TextureImporterType.NormalMap;
            else if (assetPath.EndsWith("mask.png")) importer.sRGBTexture = false;
        }
    }
}
