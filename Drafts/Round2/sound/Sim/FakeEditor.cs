using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using UnityEngine;

// Just enough of the editor to run the Make functions as they are. Paths are below the folder where it runs.
namespace UnityEditor
{
    public static class AssetDatabase
    {
        public static void DeleteAsset(string path) { if (Directory.Exists(path)) Directory.Delete(path, true); }
        public static void ImportAsset(string path) { }
        public static void Refresh() { }
    }

    public struct AudioImporterSampleSettings { public AudioClipLoadType loadType; public AudioCompressionFormat compressionFormat; public float quality; }

    public class AssetImporter { public static AssetImporter GetAtPath(string path) => new AudioImporter(); }

    public class AudioImporter : AssetImporter
    {
        public AudioImporterSampleSettings defaultSampleSettings { get; set; }
        public void SaveAndReimport() { }
    }
}

// JsonUtility only works inside Unity.
public static class Lines
{
    public class Entry
    {
        public string id, speaker, text;
        public string[] variants;
        public Speaker Who => (Speaker)Enum.Parse(typeof(Speaker), speaker);
        public int Ways => 1 + (variants == null ? 0 : variants.Length);
        public Line Say(int variant) => new Line { Who = Who, Text = variant == 0 ? text : variants[variant - 1] };
        public string Clip(int variant) => $"Voices/{id} {variant}";
    }

    class Book { public Entry[] lines; }

    public static Entry[] Read(string json) => JsonSerializer.Deserialize<Book>(json, new JsonSerializerOptions { IncludeFields = true }).lines;
}

public static class Unpacking { public const float Pace = 1f, Gate = 1f; public static float Tailgate(float t) => 0f; }
