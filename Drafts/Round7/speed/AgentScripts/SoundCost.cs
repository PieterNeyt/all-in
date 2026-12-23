using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEditor;
using UnityEngine;

// What the first time costs that a sound plays: all of them are loaded on the main thread at that moment.
public static class SoundCost
{
    public static string Measure() => Of("Assets/Sounds") + "\n" + Of("Assets/Resources/Voices");

    static IEnumerable<string> Short(string folder) => AssetDatabase.FindAssets("t:AudioClip", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath)
        .Where(p => ((AudioImporter)AssetImporter.GetAtPath(p)).defaultSampleSettings.loadType == AudioClipLoadType.DecompressOnLoad);

    static string Of(string folder)
    {
        var costs = new List<(string name, double ms)>();
        foreach (string path in Short(folder))
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            clip.UnloadAudioData();
            var watch = Stopwatch.StartNew();
            clip.LoadAudioData();
            double ms = watch.Elapsed.TotalMilliseconds;
            if (clip.loadState != AudioDataLoadState.Loaded) return $"{clip.name} is {clip.loadState}: this measures nothing.";
            costs.Add((clip.name, ms));
            clip.UnloadAudioData();
        }
        var worst = costs.OrderByDescending(c => c.ms).ToArray();
        return $"{folder}: {costs.Count} sounds, together {costs.Sum(c => c.ms):0} ms, above 4 ms {costs.Count(c => c.ms > 4)}, worst: {string.Join(", ", worst.Take(8).Select(c => $"{c.name} {c.ms:0.0}"))}";
    }

    // Only after Measure: loads the sounds of Assets/Sounds together with the scene, while the eyes are shut.
    public static string Preload()
    {
        string[] paths = Short("Assets/Sounds").ToArray();
        foreach (string path in paths)
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }
        return $"{paths.Length} sounds come with the scene now";
    }
}
