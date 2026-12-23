using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    /// <summary>Music is long, so it is read from the disk while it plays instead of filling the memory.</summary>
    public class MusicImporter : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/ThirdParty/Music/") && !assetPath.StartsWith(HorrorImporter.Folder + "Music/")) return;
            var importer = (AudioImporter)assetImporter;
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.Streaming;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.6f;
            importer.defaultSampleSettings = settings;
        }
    }
}
