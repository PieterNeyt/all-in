using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

// Time and garbage of what the night asks for in every frame. bash run.sh [folder with Assets]
static class Bench
{
    static void Main()
    {
        var state = new BagsState();
        var rules = new BagRules(state);
        for (int i = 0; i < 55; i++) rules.Lay(Good.Bust, default);
        // A frame of four: what Bags, Tools, Hud and the hunter ask, about 60 times.
        Measure("bags, 60 questions (one frame)", () => { for (int i = 0; i < 20; i++) { rules.IsLaden(i & 3); rules.Held(i & 3); } });
        int[] order = { 6, 3, 2, 9, 5 };
        Measure("one way through the ring", () => NightRing.Way(order, ~0, 6, 2));
        // As large as the hall, 20 by 20 m, with 60 pieces of furniture.
        var chance = new System.Random(1);
        var boxes = new List<NpcBox> { NpcBox.Of(new Vector3(0f, -0.1f, 0f), new Vector3(20f, 0.2f, 20f), Vector3.zero) };
        for (int i = 0; i < 60; i++) boxes.Add(NpcBox.Of(new Vector3((float)chance.NextDouble() * 16f - 8f, 0.5f, (float)chance.NextDouble() * 16f - 8f), Vector3.one, Vector3.zero));
        var ground = new NpcRoomGround("Hall", boxes, new[] { new Vector3(0f, 0f, -9f) }, new[] { Vector3.back });
        var way = new List<Vector3>();
        Vector3 a = new Vector3(-9f, 0f, -9f), b = new Vector3(9f, 0f, 9f);
        Console.WriteLine("found: " + ground.Route(a, b, way));
        Measure("route from corner to corner", () => { way.Clear(); ground.Route(a, b, way); }, 500);
    }

    static void Measure(string name, Action what, int Times = 20000)
    {
        for (int i = 0; i < Times; i++) what();
        long before = GC.GetAllocatedBytesForCurrentThread(), from = Stopwatch.GetTimestamp();
        for (int i = 0; i < Times; i++) what();
        double took = Stopwatch.GetElapsedTime(from).TotalMicroseconds;
        Console.WriteLine($"{name}: {took / Times:0.00} us, {(GC.GetAllocatedBytesForCurrentThread() - before) / Times} bytes");
    }
}
