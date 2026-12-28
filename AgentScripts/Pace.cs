using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// How long the frames of a trial took, written when Play Mode stops. Started by trial.sh with PACE=<file>.
public static class Pace
{
    // The trial is still being compiled and the night still comes in.
    const float Settles = 20f;

    static readonly List<float> frames = new List<float>();
    static string file;
    static float began, last;
    static int seen;

    public static string Begin(string path)
    {
        (file, began) = (path, Time.realtimeSinceStartup);
        EditorApplication.update += Look;
        EditorApplication.playModeStateChanged += Stop;
        return "";
    }

    static void Look()
    {
        if (Time.frameCount == seen) return;
        float now = Time.realtimeSinceStartup;
        if (last > began + Settles) frames.Add((now - last) * 1000f);
        (seen, last) = (Time.frameCount, now);
    }

    static void Stop(PlayModeStateChange change)
    {
        if (change != PlayModeStateChange.ExitingPlayMode) return;
        EditorApplication.update -= Look;
        EditorApplication.playModeStateChanged -= Stop;
        if (frames.Count == 0) return;
        frames.Sort();
        File.WriteAllText(file, $"{frames[frames.Count - 1]:0} ({frames[frames.Count * 99 / 100]:0})");
    }
}
