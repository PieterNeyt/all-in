// The importer of Unity, so that the real sound code runs outside the Editor. Mathf and Vector3 are Unity's own.
using System;
namespace UnityEditor
{
    public class MenuItem : Attribute { public MenuItem(string s) { } }
    public static class AssetDatabase { public static void ImportAsset(string p) { } }
    public struct AudioImporterSampleSettings { public UnityEngine.AudioClipLoadType loadType; public UnityEngine.AudioCompressionFormat compressionFormat; public float quality; }
    public class AssetImporter { public static AssetImporter GetAtPath(string p) => new AudioImporter(); }
    public class AudioImporter : AssetImporter { public AudioImporterSampleSettings defaultSampleSettings { get; set; } public void SaveAndReimport() { } }
}
public static class Program
{
    public static void Main(string[] again) => Console.WriteLine(DemonSound.Make(again));
}
