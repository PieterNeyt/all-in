// The little of the Editor that SoundKit asks for, so that TurnSound can be made without it.
using System;
namespace UnityEngine { public static class Debug { public static void Log(object o) => Console.WriteLine(o); } public class AudioClip { } public enum AudioClipLoadType { DecompressOnLoad, CompressedInMemory, Streaming } public enum AudioCompressionFormat { PCM, Vorbis, ADPCM } }
namespace UnityEditor
{
    public class MenuItem : Attribute { public MenuItem(string path) { } }
    public struct AudioImporterSampleSettings { public UnityEngine.AudioClipLoadType loadType; public UnityEngine.AudioCompressionFormat compressionFormat; public float quality; }
    public class AssetImporter { public static AssetImporter GetAtPath(string path) => new AudioImporter(); }
    public class AudioImporter : AssetImporter { public AudioImporterSampleSettings defaultSampleSettings; public void SaveAndReimport() { } }
    public static class AssetDatabase { public static void ImportAsset(string path) { } }
}
