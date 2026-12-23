using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

// The version for friends: always the same folder, over the old one.
public static class ForFriends
{
    const string Folder = "Build/All In";

    public static string Make()
    {
        PlayerSettings.bundleVersion = "0.5.0";
        // A component whose class has no file of its own name lands in the scene as a script of its own: the editor plays that, the built game crashes on it.
        string[] broken = EditorBuildSettings.scenes.Where(s => s.enabled && File.ReadAllText(s.path).Contains("--- !u!115 ")).Select(s => s.path).ToArray();
        if (broken.Length > 0) return "NOT BUILT, script without a file in: " + string.Join(", ", broken);
        if (Directory.Exists(Folder)) Directory.Delete(Folder, true);
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = Folder + "/All In.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.CompressWithLz4HC,
        });
        string wrong = string.Join("\n", report.steps.SelectMany(s => s.messages).Where(m => m.type == UnityEngine.LogType.Error).Select(m => m.content).Take(8));
        return $"{report.summary.result}, {report.summary.totalSize / 1048576} MB, {report.summary.totalTime.TotalMinutes:0.0} min\n{wrong}";
    }
}
