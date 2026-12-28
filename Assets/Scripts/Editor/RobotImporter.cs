using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    /// <summary>
    /// Settings for the animated robots in Assets/ThirdParty/Quaternius. "Legacy" is Unity's simple
    /// way to play animations: a script says "play Walk", and that's it.
    /// </summary>
    public class RobotImporter : AssetPostprocessor
    {
        public const string Folder = "Assets/ThirdParty/Quaternius/";

        public override uint GetVersion() => 4;

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Legacy;
            importer.importCameras = importer.importLights = false;
            importer.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
            importer.meshCompression = ModelImporterMeshCompression.Medium;
            importer.isReadable = assetPath.Contains("/Prop_"); // the scene builder glues those into one mesh
        }

        // The files have every movement twice, once as "RobotArmature|Walk" and once as "Walk".
        void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (ModelImporter)assetImporter;
            string Short(string name) => name.Split('|').Last().Replace("Robot_", "");
            importer.clipAnimations = importer.defaultClipAnimations.GroupBy(c => Short(c.name)).Select(g =>
            {
                var clip = g.OrderByDescending(c => c.name.Length).First();
                clip.name = g.Key;
                bool repeats = g.Key.StartsWith("Walk") || g.Key.StartsWith("Run") || g.Key is "Idle" or "Dance";
                clip.wrapMode = repeats ? WrapMode.Loop : WrapMode.ClampForever;
                clip.loopTime = repeats;
                return clip;
            }).ToArray();
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (TextureImporter)assetImporter;
            importer.maxTextureSize = 1024;
            PhoneTextures.Limit(importer);
            if (assetPath.Contains("_Normal")) importer.textureType = TextureImporterType.NormalMap;
            else if (assetPath.Contains("_Mask")) importer.sRGBTexture = false;
        }
    }
}
