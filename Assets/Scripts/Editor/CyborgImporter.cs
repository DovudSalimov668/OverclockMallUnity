using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    /// <summary>Settings for your own character in Assets/ThirdParty/Cyborg: a body, hair, and one file with all movements.</summary>
    public class CyborgImporter : AssetPostprocessor
    {
        public const string Folder = "Assets/ThirdParty/Cyborg/";
        /// <summary>The metal skeleton. It uses the same movements.</summary>
        public const string TerminatorFolder = "Assets/ThirdParty/Terminator/";
        /// <summary>The armored boss. Its files have no movements either.</summary>
        public const string BossFolder = "Assets/ThirdParty/ShockBot/";
        bool IsOurs => assetPath.StartsWith(Folder) || assetPath.StartsWith(TerminatorFolder) || assetPath.StartsWith(BossFolder);
        static readonly string[] Repeating = { "Idle", "Walk", "Jog", "Sprint", "Jump_Loop", "Crouch" };

        public override uint GetVersion() => 4;

        void OnPreprocessModel()
        {
            if (!IsOurs) return;
            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Legacy;
            importer.importCameras = importer.importLights = false;
            importer.importAnimation = assetPath.Contains("/Moves");
            importer.isReadable = true; // the clothes and the machine parts are cut out of the body
        }

        void OnPreprocessAnimation()
        {
            if (!IsOurs) return;
            var importer = (ModelImporter)assetImporter;
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.name = clip.name.Split('|').Last();
                clip.loopTime = Repeating.Any(clip.name.StartsWith);
                clip.wrapMode = clip.loopTime ? WrapMode.Loop : WrapMode.ClampForever;
            }
            importer.clipAnimations = clips;
        }

        // The movements were made for a slightly bigger body. Only the hips may move, or the arms get too long.
        void OnPostprocessAnimation(GameObject root, AnimationClip clip)
        {
            if (!IsOurs) return;
            foreach (var curve in AnimationUtility.GetCurveBindings(clip))
                if (!curve.propertyName.Contains("Rotation") && !curve.propertyName.Contains("Euler") && !curve.path.EndsWith("pelvis"))
                    AnimationUtility.SetEditorCurve(clip, curve, null);
        }

        void OnPreprocessTexture()
        {
            if (!IsOurs) return;
            var importer = (TextureImporter)assetImporter;
            importer.maxTextureSize = assetPath.StartsWith(BossFolder) ? 2048 : 1024;
            PhoneTextures.Limit(importer);
            if (assetPath.Contains("Normal")) importer.textureType = TextureImporterType.NormalMap;
            else if (assetPath.Contains("Roughness") || assetPath.Contains("_Mask")) importer.sRGBTexture = false;
        }
    }
}
