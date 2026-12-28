using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;

// What made a frame of the trip long? Plays it without pictures and asks the profiler of every frame above 50 ms. trip-spikes.sh [from] [to] [acts] [times]
public static class Spikes
{
    const float Long = 50f;

    public static async Task<string> Run(float from, float to, int acts, int times)
    {
        TripTry trial = Object.FindAnyObjectByType<TripTry>();
        Tripping trip = trial.Plan.Trip;
        var log = new StringBuilder();
        int vsync = QualitySettings.vSyncCount;
        QualitySettings.vSyncCount = 0;
        ProfilerDriver.ClearAllFrames();
        ProfilerDriver.profileEditor = false;
        ProfilerDriver.enabled = true;
        try
        {
            await Task.Delay(3000);
            int count = 0;
            // The second time everything was compiled and loaded: what is left then is the trip itself.
            for (int time = 0; time < times; time++)
            {
                log.AppendLine($"-- time {time + 1}");
                trial.Begin(acts, from);
                int seen = ProfilerDriver.lastFrameIndex;
                while (trip.IsOn && trip.Seconds < to)
                {
                    await Task.Yield();
                    for (int last = ProfilerDriver.lastFrameIndex; seen < last; )
                    {
                        seen++;
                        using HierarchyFrameDataView data = ProfilerDriver.GetHierarchyFrameDataView(seen, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false);
                        if (!data.valid) continue;
                        count++;
                        if (data.frameTimeMs < Long) continue;
                        log.AppendLine($"== {trip.Seconds:0.0} s, {Near(trip)}: {data.frameTimeMs:0} ms");
                        var all = new List<(float own, string path)>();
                        Collect(data, data.GetRootItemID(), "", all);
                        foreach ((float own, string path) in all.OrderByDescending(a => a.own).Take(6)) log.AppendLine($"   {own,6:0.0}  {path}");
                    }
                }
                trial.Plan.Stop();
                await Task.Delay(1000);
            }
            log.AppendLine($"{count} frames looked at");
        }
        finally
        {
            ProfilerDriver.enabled = false;
            trial.Plan.Stop();
            QualitySettings.vSyncCount = vsync;
        }
        System.IO.File.WriteAllText("Temp/Shots/trip_spikes.txt", log.ToString());
        return log.ToString();
    }

    // The part that began last.
    static string Near(Tripping trip)
    {
        string name = "nothing";
        foreach (Tripping.Part part in trip.Parts) if (trip.Seconds >= part.From) name = $"{part.Act.GetType().Name} + {trip.Seconds - part.From:0.0}";
        return name;
    }

    static void Collect(HierarchyFrameDataView data, int item, string path, List<(float, string)> all)
    {
        var children = new List<int>();
        data.GetItemChildren(item, children);
        foreach (int child in children)
        {
            float total = data.GetItemColumnDataAsFloat(child, HierarchyFrameDataView.columnTotalTime);
            if (total < 2f) continue;
            string at = path + "/" + data.GetItemName(child);
            all.Add((data.GetItemColumnDataAsFloat(child, HierarchyFrameDataView.columnSelfTime), at.Length > 230 ? "..." + at.Substring(at.Length - 230) : at));
            Collect(data, child, at, all);
        }
    }
}
