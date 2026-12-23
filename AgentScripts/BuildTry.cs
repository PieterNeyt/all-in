using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

// One scene in an exe of its own, to see whether it loads outside the editor. In Temp, thrown away after.
public static class BuildTry
{
    public static string Make(string scene, bool isClean)
    {
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { $"Assets/Scenes/{scene}.unity" }, locationPathName = $"Temp/Try/{scene}/All In.exe", target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.Development | (isClean ? BuildOptions.CleanBuildCache : 0),
        });
        return $"{report.summary.result}, {report.summary.totalTime.TotalMinutes:0.0} min " + string.Join(" | ", report.steps.SelectMany(s => s.messages).Where(m => m.type != UnityEngine.LogType.Log).Select(m => m.content.Split('\n')[0]).Where(m => !m.Contains("warning UA") && !m.Contains("warning CS")).Distinct().Take(12));
    }
}
