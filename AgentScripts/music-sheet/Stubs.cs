// The few things of Unity and of the game that the music needs, so that it can be made and heard without the Editor. The sums are in trailer/sound/Shim.cs.
namespace UnityEngine
{
    public enum AudioClipLoadType { DecompressOnLoad, CompressedInMemory, Streaming }
    public enum AudioCompressionFormat { PCM, Vorbis }
}
namespace UnityEditor
{
    using UnityEngine;
    public struct AudioImporterSampleSettings { public AudioClipLoadType loadType; public AudioCompressionFormat compressionFormat; public float quality; }
    public class AssetImporter { public static AssetImporter GetAtPath(string path) => new AudioImporter(); }
    public class AudioImporter : AssetImporter { public AudioImporterSampleSettings defaultSampleSettings; public void SaveAndReimport() { } }
    public static class AssetDatabase { public static void ImportAsset(string path) { } }
}
public static class Mixer { public static string Group(string name) => name.TrimEnd(' ', '0', '1', '2', '3', '4', '5', '6', '7', '8', '9'); }
// As in LastDay.cs.
public enum EndStage : byte { None, Asked, Road, Mirror, Flight, Turning, Slaughter, Chase, Out }
