using UnityEditor;

namespace OverclockMall.EditorTools
{
    /// <summary>Settings for the people in Assets/ThirdParty/People. They learn their movements from TerminatorMaker.</summary>
    public class PeopleImporter : AssetPostprocessor
    {
        public const string Folder = "Assets/ThirdParty/People/";

        public override uint GetVersion() => 1;

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Legacy;
            importer.importCameras = importer.importLights = importer.importAnimation = importer.importBlendShapes = false;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (TextureImporter)assetImporter;
            importer.maxTextureSize = 1024;
            PhoneTextures.Limit(importer);
            if (assetPath.Contains("_normal")) importer.textureType = TextureImporterType.NormalMap;
            if (assetPath.Contains("_opacity")) importer.alphaIsTransparency = true;
        }
    }
}
