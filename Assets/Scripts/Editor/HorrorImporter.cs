using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    /// <summary>Settings for the monsters in Assets/ThirdParty/Horror. Every movement is a file of its own there.</summary>
    public class HorrorImporter : AssetPostprocessor
    {
        public const string Folder = "Assets/ThirdParty/Horror/";

        public override uint GetVersion() => 1;

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Legacy;
            importer.importCameras = importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
        }

        // The movement gets the name of its file.
        void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (ModelImporter)assetImporter;
            string name = Path.GetFileNameWithoutExtension(assetPath);
            var clips = importer.defaultClipAnimations.OrderByDescending(c => c.lastFrame - c.firstFrame).Take(1).ToArray();
            foreach (var clip in clips)
            {
                bool repeats = name.StartsWith("Walk") || name.StartsWith("Run") || name.StartsWith("Idle");
                clip.name = name;
                clip.wrapMode = repeats ? WrapMode.Loop : WrapMode.ClampForever;
                clip.loopTime = repeats;
            }
            importer.clipAnimations = clips;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (TextureImporter)assetImporter;
            importer.maxTextureSize = 1024;
            PhoneTextures.Limit(importer);
            if (assetPath.Contains("Normal")) importer.textureType = TextureImporterType.NormalMap;
        }
    }
}
