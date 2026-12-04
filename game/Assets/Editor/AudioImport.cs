using UnityEditor;
using UnityEngine;

namespace Beets.EditorTools
{
    /// <summary>Music and ambience are streamed from disk as Vorbis. Short sounds stay ready in memory.</summary>
    public class AudioImport : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            var importer = (AudioImporter)assetImporter;
            string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            bool longTrack = name.StartsWith("music") || name.StartsWith("amb") || assetPath.Contains("/Score/");
            var settings = importer.defaultSampleSettings;
            settings.loadType = longTrack ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = longTrack ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            settings.quality = .6f;
            importer.defaultSampleSettings = settings;
            if (!longTrack) return;
            settings.loadType = AudioClipLoadType.CompressedInMemory; // browsers cannot stream
            settings.compressionFormat = AudioCompressionFormat.AAC;
            importer.SetOverrideSampleSettings("WebGL", settings);
        }
    }
}
