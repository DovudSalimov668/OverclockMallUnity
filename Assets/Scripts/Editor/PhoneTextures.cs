using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    /// <summary>
    /// The phone version gets smaller textures than the PC version. Unity keeps a size for every platform, so the PC loses nothing.
    /// The importers of the models call Limit. Textures without an importer of their own get their size from the menu.
    /// </summary>
    public static class PhoneTextures
    {
        const int Usual = 512, Close = 1024;
        static readonly string[] Others = { "Assets/ThirdParty/ambientCG", "Assets/ThirdParty/Arcade" };

        /// <summary>The size for phones: what you see from close up gets more.</summary>
        static int SizeFor(string path)
        {
            if (path.EndsWith("Campus/signs.png")) return 2048; // all writing of the campus is on this one
            if (path.StartsWith(CampusImporter.Folder)) return Close;
            bool isClose = path.StartsWith(PropImporter.Weapons) || path.StartsWith(PropImporter.Surfaces) || path.StartsWith(Others[0]);
            return isClose && path.Contains("_Color") ? Close : Usual;
        }

        /// <summary>Call it after maxTextureSize is set: a phone never gets more than the PC.</summary>
        public static void Limit(TextureImporter importer)
        {
            var phone = importer.GetPlatformTextureSettings("Android");
            phone.overridden = true;
            phone.maxTextureSize = Mathf.Min(importer.maxTextureSize, SizeFor(importer.assetPath));
            phone.format = TextureImporterFormat.ASTC_6x6; // every phone of the last years reads it directly
            importer.SetPlatformTextureSettings(phone);
        }

        [MenuItem("Overclock Mall/Phone: set the other texture sizes")]
        public static void SetOthers()
        {
            var paths = AssetDatabase.FindAssets("t:Texture2D", Others).Select(AssetDatabase.GUIDToAssetPath).Distinct();
            int changed = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string path in paths)
                {
                    if (AssetImporter.GetAtPath(path) is not TextureImporter importer || importer.GetPlatformTextureSettings("Android").overridden) continue;
                    Limit(importer);
                    importer.SaveAndReimport();
                    changed++;
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            Debug.Log($"{changed} textures got a size for phones.");
        }
    }
}
