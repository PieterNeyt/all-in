using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

// The test build for exe.sh: all scenes of the game and ExeTour, in its own folder and under its own name, so that it has its own settings and chapters.
public static class TourBuild
{
    const string Folder = "Temp/TryAll";

    // Not for development: what the players get, apart from ExeTour. Needed because some code is only there in a development build.
    public static string Make(bool isDevelopment)
    {
        string name = PlayerSettings.productName;
        if (Directory.Exists(Folder)) Directory.Delete(Folder, true);
        BuildReport report;
        try
        {
            PlayerSettings.productName = "All In Tour";
            report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = Folder + "/All In Tour.exe",
                target = BuildTarget.StandaloneWindows64,
                options = isDevelopment ? BuildOptions.Development : BuildOptions.CompressWithLz4HC,
                extraScriptingDefines = new[] { "ALLIN_TOUR" },
            });
        }
        finally
        {
            PlayerSettings.productName = name;
            AssetDatabase.SaveAssets();
        }
        string wrong = string.Join("\n", report.steps.SelectMany(s => s.messages).Where(m => m.type == UnityEngine.LogType.Error).Select(m => m.content).Take(8));
        return $"{report.summary.result}, {report.summary.totalSize / 1048576} MB, {report.summary.totalTime.TotalMinutes:0.0} min\n{wrong}";
    }
}
