// His heart lies somewhere and beats: does he come, how long does it take, and is he gone after it? The real HunterRules in the rooms of the hunter agent, nobody else in the castle.
using System;
using System.IO;
using System.Linq;
using UnityEngine;

static class Heart
{
    const float Delta = 0.05f;

    static void Main(string[] a)
    {
        var world = new World(File.ReadAllLines(a[0]));
        var chance = new System.Random(5);
        foreach (float danger in new[] { 0.2f, 0.6f, 0.95f })
            foreach (bool beats in new[] { true, false })
            {
                const int Times = 300;
                var took = new System.Collections.Generic.List<float>();
                int fled = 0;
                for (int n = 0; n < Times; n++)
                {
                    world.Deal(chance, 3);
                    var rules = new HunterRules(world, new HunterState(), World.Bedroom, World.HomePort, chance.Next());
                    rules.Begin(new HunterPrey[4]);
                    for (float t = 0f; t < 46f; t += Delta) rules.Step(Delta, danger, new HunterPrey[4]);
                    RoomSpot heart = Somewhere(world, chance);
                    float until = 0f, time = 0f;
                    bool isBack = false;
                    for (; time < 120f && !isBack; time += Delta)
                    {
                        if (beats && (until -= Delta) <= 0f) { until = Quirks.Calls[Good.Heart].Soonest; rules.Noise(heart, Quirks.Calls[Good.Heart].Heard); }
                        rules.Step(Delta, danger, new HunterPrey[4]);
                        isBack = rules.State.At.Room == heart.Room && (rules.State.At.At - heart.At).magnitude <= Quirks.HeartReach;
                    }
                    if (!isBack) continue;
                    took.Add(time);
                    rules.Scare(Quirks.HeartFlees);
                    for (float t = 0f; t < Quirks.HeartFlees; t += Delta) rules.Step(Delta, danger, new HunterPrey[4]);
                    if (rules.State.At.Room != heart.Room || (rules.State.At.At - heart.At).magnitude > 8f) fled++;
                }
                took.Sort();
                Console.WriteLine($"danger {danger}, {(beats ? "it beats" : "it is still")}: he has it within two minutes in {100 * took.Count / Times}%, middle {(took.Count > 0 ? took[took.Count / 2] : 0):0} s; gone after it {100 * fled / Math.Max(1, took.Count)}%");
            }
    }

    static RoomSpot Somewhere(World world, System.Random chance)
    {
        while (true)
        {
            int room = chance.Next(world.Rooms);
            if (room == World.Bedroom || world.Ground(room) == null || world.Way(World.Bedroom, room).Count == 0) continue;
            world.Size(room, out Vector3 low, out Vector3 high);
            float R(float x, float y) => x + (y - x) * (float)chance.NextDouble();
            if (world.Ground(room).Stands(new Vector3(R(low.x, high.x), R(low.y, high.y), R(low.z, high.z)), 0.35f, out Vector3 floor)) return new RoomSpot(room, floor);
        }
    }
}

// Only this of it is asked for here.
public static class CarryRules { public const int Slots = 3; }
