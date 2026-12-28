using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

public static class Sim
{
    public static void Main(string[] args)
    {
        int seeds = int.Parse(args[0]);
        var ports = new RoomSpot[NightRing.Most][];
        var sizes = new Bounds[NightRing.Most];
        var all = new bool[NightRing.Most];
        foreach (string line in File.ReadAllLines("AgentScripts/web-sim/rooms.txt"))
        {
            float[] n = line.Split(' ').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray();
            int room = (int)n[0];
            all[room] = true;
            sizes[room] = new Bounds(new Vector3(n[1], n[2], n[3]), new Vector3(n[4], n[5], n[6]));
            ports[room] = Enumerable.Range(0, (n.Length - 7) / 4).Select(i => new RoomSpot(room, new Vector3(n[7 + 4 * i], n[8 + 4 * i], n[9 + 4 * i]), n[10 + 4 * i])).ToArray();
        }
        var plan = new HousePlan(ports, sizes);
        Try("as it is", seeds, all, plan);
    }

    static void Try(string name, int seeds, bool[] all, HousePlan plan)
    {
        var lengths = new int[NightRing.Most + 2];
        var different = new HashSet<string>();
        int[] first = new int[NightRing.Most], before = new int[NightRing.Most];
        double took = 0, worst = 0;
        var bad = new List<string>();
        for (uint seed = 1; seed <= seeds; seed++)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            int[] order = NightRoad.Deal(seed * 7919u, all, NightRooms.Free, plan.FitsFar);
            double ms = watch.Elapsed.TotalMilliseconds;
            (took, worst) = (took + ms, seed < 5 ? 0 : Math.Max(worst, ms));
            List<int> road = NightRoad.RoomsOf(order);
            void Must(bool isRight, string what) { if (!isRight) bad.Add($"seed {seed}, {string.Join(" ", road)}: {what}"); }
            Must(road.Count > 2 && road[0] == NightRing.Bedroom && road[1] == NightRing.Hall && road[^1] == NightRing.Mirror, "does not go from the bedroom to the mirror");
            Must(road.Count == NightRoad.Long + 3, "not as long as it has to be");
            Must(NightRing.Behind(order, NightRing.Hall, NightRing.Right, out _) == NightRing.Dining, "no dining hall behind the red doors");
            Must(road.Distinct().Count() == road.Count, "a room twice");
            Must(!road.Contains(NightRing.Throne) || NightRing.Behind(order, NightRing.Throne, NightRing.ToHall, out _) == road[road.IndexOf(NightRing.Throne) - 1], "not over the carpet into the throne room");
            Must(order.Length == road.Count - 1, $"{order.Length} doorways");
            for (int i = 0; i < road.Count; i++)
            {
                IEnumerable<int> behind = Enumerable.Range(0, NightRing.Ports(road[i])).Select(port => NightRing.Behind(order, road[i], port, out _)).Where(b => b != NightRing.Stone && road.Contains(b));
                IEnumerable<int> wanted = new[] { i - 1, i + 1 }.Where(k => k >= 0 && k < road.Count).Select(k => road[k]);
                Must(behind.OrderBy(b => b).SequenceEqual(wanted.OrderBy(b => b)), $"room {road[i]} leads elsewhere");
                Must(plan.FitsFar(order, road[i]), $"rooms stand in each other around {road[i]}");
            }
            lengths[road.Count]++;
            first[road[2]]++;
            before[road[^2]]++;
            different.Add(string.Join(" ", order));
        }
        Console.WriteLine($"{name}: {seeds} seeds, {different.Count} different roads, {took / seeds:0.00} ms each, worst {worst:0} ms, {bad.Count} wrong");
        Console.WriteLine("  rooms from bedroom to mirror: " + string.Join(", ", lengths.Select((count, i) => (count, i)).Where(l => l.count > 0).Select(l => $"{l.i}: {l.count}")));
        Console.WriteLine("  first room: " + string.Join(", ", first.Select((count, i) => $"{i}: {count}")));
        Console.WriteLine("  last before the mirror: " + string.Join(", ", before.Select((count, i) => $"{i}: {count}")));
        foreach (string one in bad.Take(6)) Console.WriteLine("  " + one);
    }
}
