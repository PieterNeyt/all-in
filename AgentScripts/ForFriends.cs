using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build.Reporting;

// The version for friends: always the same folder, over the old one.
public static class ForFriends
{
    const string Folder = "Build/All In", Version = "0.9.11";
    // All that the game can still reach. The menu goes first, because the exe starts there.
    static readonly string[] Scenes = { "Assets/Scenes/Menu.unity", "Assets/Scenes/Start.unity", "Assets/Scenes/Night.unity" };

    public static string Make() => Build(Folder, BuildOptions.CompressWithLz4HC);

    // With the menu of F1 in it, to jump through the game.
    public static string Test() => Build("Build/All In test", BuildOptions.CompressWithLz4HC | BuildOptions.Development);

    static string Build(string folder, BuildOptions options)
    {
        string problem = Problem();
        if (problem != "") return "NOT BUILT\n" + problem;
        (PlayerSettings.productName, PlayerSettings.bundleVersion) = ("All In", Version);
        AssetDatabase.SaveAssets();
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = Scenes,
            locationPathName = folder + "/All In.exe",
            target = BuildTarget.StandaloneWindows64,
            options = options,
        });
        string wrong = string.Join("\n", report.steps.SelectMany(s => s.messages).Where(m => m.type == UnityEngine.LogType.Error).Select(m => m.content).Take(8));
        return $"{Version} {report.summary.result}, {report.summary.totalSize / 1048576} MB, {report.summary.totalTime.TotalMinutes:0.0} min\n{wrong}";
    }

    // Everything that can be seen before a build. Empty: go on.
    public static string Problem()
    {
        string[] parts = Used(Scenes.Concat(Directory.GetFiles("Assets/Resources", "*.prefab").Select(p => p.Replace('\\', '/'))));
        // A component whose class has no file of its own name lands in the scene as a script of its own: the editor plays that, the built game crashes on it.
        var broken = parts.Where(p => (p.EndsWith(".unity") || p.EndsWith(".prefab")) && File.ReadAllText(p).Contains("--- !u!115 ")).Select(p => "script without a file in " + p);
        // Also when NightSetup stopped halfway: then Night is still a copy of the hall, with its old story.
        string[] names = Array.ConvertAll(Scenes, Path.GetFileNameWithoutExtension);
        var gone = parts.Where(p => p.EndsWith(".cs")).SelectMany(p => Regex.Matches(File.ReadAllText(p), @"Session\.(?:Go|Prepare|Take)\(""(\w+)""").Cast<Match>()
            .Where(m => !names.Contains(m.Groups[1].Value)).Select(m => $"{p} goes to {m.Groups[1].Value}, which is not built"));
        return string.Join("\n", broken.Concat(gone));
    }

    // Not through other scenes: the baked light of Night names the scene Hall, which is not built.
    static string[] Used(System.Collections.Generic.IEnumerable<string> roots)
    {
        var found = new System.Collections.Generic.HashSet<string>(roots);
        var open = new System.Collections.Generic.Queue<string>(found);
        while (open.Count > 0)
            foreach (string next in AssetDatabase.GetDependencies(open.Dequeue(), false))
                if (next.StartsWith("Assets/") && !next.EndsWith(".unity") && found.Add(next)) open.Enqueue(next);
        return found.ToArray();
    }
}
