using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    /// <summary>
    /// Import settings for the realistic props from Poly Haven and for the bunker. Every material of a model gets the
    /// pictures that carry its name: NAME_Color, NAME_Normal and NAME_Mask.
    /// </summary>
    public class PropImporter : AssetPostprocessor
    {
        public const string Folder = "Assets/ThirdParty/PolyHaven/", Surfaces = Folder + "Surfaces", Weapons = Folder + "Weapons";

        const string Bunker = "Assets/ThirdParty/Bunker/", Cars = "Assets/ThirdParty/Cars/";
        bool IsOurs => assetPath.StartsWith(Folder) || assetPath.StartsWith(Bunker) || assetPath.StartsWith(Cars);

        public override uint GetVersion() => 2;

        void OnPreprocessModel()
        {
            if (!IsOurs) return;
            var importer = (ModelImporter)assetImporter;
            importer.importAnimation = importer.importCameras = importer.importLights = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.isReadable = true; // the scene builder glues many props into one mesh
        }

        void OnPreprocessTexture()
        {
            if (!IsOurs) return;
            var importer = (TextureImporter)assetImporter;
            importer.maxTextureSize = 1024;
            if (assetPath.StartsWith(Surfaces) || assetPath.StartsWith(Weapons)) (importer.maxTextureSize, importer.anisoLevel) = (2048, 8); // floors you look at from a low angle, and what you hold close to your eyes
            PhoneTextures.Limit(importer);
            if (assetPath.Contains("_Normal")) importer.textureType = TextureImporterType.NormalMap;
            else if (assetPath.Contains("_Mask")) importer.sRGBTexture = false;
        }
    }
}
