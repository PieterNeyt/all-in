using System;
using System.Linq;
using UnityEngine;

public static class AlbumSim
{
    public static void Run()
    {
        var state = new AlbumState();
        var rules = new AlbumRules(state);
        Sim.Is(AlbumRules.Review(state).Contains("Nothing happened") && AlbumRules.Stars(state) == 5, "a quiet evening is five stars");
        var chance = new System.Random(2);
        var kinds = (Moment[])Enum.GetValues(typeof(Moment));
        float last = -100f;
        int offered = 0;
        for (float t = 0f; t < 7200f; t += 3f)
        {
            Moment what = kinds[chance.Next(kinds.Length)];
            offered++;
            if (!rules.IsWorth(what, t)) continue;
            Sim.Is(t - last >= AlbumRules.Apart, "not two at once");
            last = t;
            rules.Take(what, chance.Next(2) == 0 ? Speaker.Nerd : Speaker.Driver, Vector3.zero, Vector3.one, true, t);
            Sim.Is(state.Shots.Count <= AlbumRules.Most && state.Shots.Select(s => s.Number).Distinct().Count() == state.Shots.Count, "never more than twelve");
        }
        Sim.Is(state.Counts.Sum() == offered, "everything is counted");
        Sim.Is(state.Shots.Count == AlbumRules.Most && state.Shots.Select(s => s.What).Distinct().Count() >= 4, "not twelve times the same");
        foreach (AlbumShot shot in state.Shots) Console.WriteLine($"  {shot.What}: {AlbumRules.Caption(shot)}");
        foreach (Moment what in kinds)
            foreach (int words in Enumerable.Range(0, 9)) Sim.Is(AlbumRules.Caption(new AlbumShot { What = what, Words = words }).Length < 52, "a caption fits below a picture");
        Console.WriteLine($"  {AlbumRules.Stars(state)} stars. {AlbumRules.Review(state)}");
        Sim.Is(AlbumRules.Stars(state) >= 2 && AlbumRules.Review(state).Length < 620, "the review fits on the page");
    }
}
