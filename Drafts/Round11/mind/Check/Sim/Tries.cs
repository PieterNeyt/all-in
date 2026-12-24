using System;
using System.Collections.Generic;
using UnityEngine;

// Single situations, each 200 times.
static class Tries
{
    const float Delta = 0.05f;

    public static void Run(string[] lines)
    {
        var world = new World(lines);
        foreach (float danger in new[] { 0.2f, 0.5f, 0.85f })
        {
            int taken = 0, came = 0;
            float walked = 0f;
            for (int seed = 1; seed <= 200; seed++)
            {
                walked += Swap(world, danger, seed, out bool isTaken);
                if (isTaken) taken++;
                if (Noise(world, danger, seed)) came++;
            }
            Console.WriteLine($"at {danger:0%} of the night: two who swap every 1.4 s: he walks {walked / 200f:0} m in 40 s, takes one in {taken / 2f:0}%; a noise of 8 m at 6 m brings him within 3 m in {came / 2f:0}%");
        }
    }

    static HunterRules Start(World world, float danger, int seed)
    {
        world.Deal(new System.Random(seed), 3);
        var him = new HunterRules(world, new HunterState(), World.Bedroom, World.HomePort, seed);
        him.Begin(new HunterPrey[4]);
        for (float t = 0f; t < 46f; t += Delta) him.Step(Delta, danger, new HunterPrey[4]);
        return him;
    }

    static RoomSpot Near(World world, RoomSpot from, float least, float most, System.Random chance)
    {
        for (int i = 0; i < 5000; i++)
        {
            float turn = (float)chance.NextDouble() * 360f, far = least + (most - least) * (float)chance.NextDouble();
            Vector3 at = from.At + Quaternion.Euler(0f, turn, 0f) * Vector3.forward * far;
            if (world.All[from.Room].Ground.Stands(at, 0.35f, out Vector3 floor) && world.IsClear(from.Room, from.At + Vector3.up * 2f, floor + Vector3.up * 1.6f)) return new RoomSpot(from.Room, floor);
        }
        return from;
    }

    // One steps into sight while the other steps out of it.
    static float Swap(World world, float danger, int seed, out bool isTaken)
    {
        HunterRules him = Start(world, danger, seed);
        var chance = new System.Random(seed);
        RoomSpot away = new RoomSpot(World.Bedroom, new Vector3(0.5f, 0f, -3f));
        away.Room = him.State.At.Room == World.Dining ? 2 : World.Dining;
        away.At = world.All[away.Room].Ground.Ports[2] - world.All[away.Room].Ground.PortsOut[2] * 3f;
        RoomSpot a = Near(world, him.State.At, 5f, 6.5f, chance), b = Near(world, him.State.At, 5f, 6.5f, chance);
        float walked = 0f;
        for (float t = 0f; t < 40f; t += Delta)
        {
            bool isFirst = (int)(t / 1.4f) % 2 == 0;
            var prey = new HunterPrey[4];
            for (int i = 0; i < 2; i++) prey[i] = new HunterPrey { IsLoose = true, Eye = 1.6f, HasLight = true, At = i == 0 == isFirst ? i == 0 ? a : b : away };
            Vector3 before = him.State.At.At;
            him.Step(Delta, danger, prey);
            if (him.State.Mood == HunterMood.Drags) { isTaken = true; return walked; }
            walked += Mathf.Min(1f, (him.State.At.At - before).magnitude);
        }
        isTaken = false;
        return walked;
    }

    static bool Noise(World world, float danger, int seed)
    {
        HunterRules him = Start(world, danger, seed);
        RoomSpot at = Near(world, him.State.At, 5.5f, 6.5f, new System.Random(seed));
        him.Noise(at, 8f);
        for (float t = 0f; t < 10f; t += Delta)
        {
            him.Step(Delta, danger, new HunterPrey[4]);
            if (him.State.At.Room == at.Room && (him.State.At.At - at.At).magnitude < 3f) return true;
        }
        return false;
    }
}
