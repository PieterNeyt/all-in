using UnityEditor;
using UnityEngine;

// How the recordings in Assets/Sounds/Real come into the game. Where they are from: Assets/Sounds/Real/Credits.txt.
public class RealSound : AssetPostprocessor
{
    const string Folder = "Assets/Sounds/Real/";

    void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith(Folder)) return;
        var importer = (AudioImporter)assetImporter;
        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        // Packed, all of them together are 7 MB of memory; unpacked over 80. A handful sounds at once. There before the scene begins, so nothing has to be loaded for a scare.
        settings.loadType = AudioClipLoadType.CompressedInMemory;
        settings.compressionFormat = AudioCompressionFormat.Vorbis;
        settings.quality = assetPath.StartsWith(Folder + "Bed ") ? 0.5f : 0.6f;
        settings.preloadAudioData = true;
        importer.defaultSampleSettings = settings;
    }
}
